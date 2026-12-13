/*
 * IL2X network interfaces. See il2x_netif.h.
 *
 * Define IL2X_NO_NETIF to build without them on a platform that would have them.
 */
#include "il2x_netif.h"

#include <stdlib.h>
#include <string.h>

#if defined(IL2X_NO_NETIF)
#define IL2X_NETIF_NONE 1
#elif defined(_WIN32)
#define IL2X_NETIF_WINDOWS 1
#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)
#define IL2X_NETIF_POSIX 1
#else
#define IL2X_NETIF_NONE 1
#endif

#if defined(IL2X_NETIF_WINDOWS)

/*
 * ==== Windows ====
 *
 * The library is not linked and its header not included (see il2x_socket.c): it is loaded when the list is
 * first asked for. The types below are the ones of <iptypes.h> under names of their own, up to the last
 * member that is read. Windows only runs on machines that store the low byte of a number first.
 */

typedef il2x_native_int (__stdcall *il2x_netif_farproc)(void);

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_netif_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_NETIF_MODULE(library) (library)
#else
#define IL2X_NETIF_MODULE(library) ((HMODULE)(library))
#endif

#define IL2X_NETIF_WS_IPV4 2
#define IL2X_NETIF_WS_IPV6 23

/* SOCKET_ADDRESS */
typedef struct il2x_ip_socket_address
{
	void* address;
	int length;
} il2x_ip_socket_address;

/* IP_ADAPTER_UNICAST_ADDRESS_LH */
typedef struct il2x_ip_unicast
{
	il2x_u64 header; /* the length of the struct and flags */
	struct il2x_ip_unicast* next;
	il2x_ip_socket_address address;
	int prefixOrigin;
	int suffixOrigin;
	int dadState;
	il2x_u32 validLifetime;
	il2x_u32 preferredLifetime;
	il2x_u32 leaseLifetime;
	il2x_u8 prefixLength;
} il2x_ip_unicast;

/* IP_ADAPTER_DNS_SERVER_ADDRESS_XP and IP_ADAPTER_GATEWAY_ADDRESS_LH */
typedef struct il2x_ip_server
{
	il2x_u64 header;
	struct il2x_ip_server* next;
	il2x_ip_socket_address address;
} il2x_ip_server;

/* IP_ADAPTER_ADDRESSES_LH */
typedef struct il2x_ip_adapter
{
	il2x_u64 header; /* the length of the struct in the low half, the index for IPv4 in the high one */
	struct il2x_ip_adapter* next;
	char* name;
	il2x_ip_unicast* firstUnicast;
	void* firstAnycast;
	void* firstMulticast;
	il2x_ip_server* firstDns;
	wchar_t* dnsSuffix;
	wchar_t* description;
	wchar_t* friendlyName;
	il2x_u8 physical[8];
	il2x_u32 physicalLength;
	il2x_u32 flags;
	il2x_u32 mtu;
	il2x_u32 type;
	il2x_i32 status;
	il2x_u32 index6;
	il2x_u32 zoneIndices[16];
	void* firstPrefix;
	il2x_u64 transmitSpeed;
	il2x_u64 receiveSpeed;
	void* firstWins;
	il2x_ip_server* firstGateway;
} il2x_ip_adapter;

#define IL2X_IP_FLAG_RECEIVE_ONLY 0x0008UL
#define IL2X_IP_FLAG_NO_MULTICAST 0x0010UL
#define IL2X_IP_FLAG_IPV4         0x0080UL
#define IL2X_IP_FLAG_IPV6         0x0100UL

/*
 * GAA_FLAG_INCLUDE_PREFIX, GAA_FLAG_INCLUDE_GATEWAYS and GAA_FLAG_INCLUDE_ALL_INTERFACES: also the interfaces
 * without the internet protocol, as .NET lists them.
 */
#define IL2X_IP_LIST_FLAGS 0x0190UL

#define IL2X_IP_ERROR_BUFFER_OVERFLOW 111UL
#define IL2X_IP_ERROR_NO_DATA         232UL

typedef unsigned long (__stdcall *il2x_ip_get_adapters)(unsigned long family, unsigned long flags, void* reserved, il2x_ip_adapter* adapters, unsigned long* size);

typedef struct il2x_netif_list
{
	il2x_ip_adapter* buffer;
	il2x_ip_adapter** adapters;
	il2x_i32 count;
} il2x_netif_list;

/* Found once; threads that look at the same time find the same. */
static il2x_ip_get_adapters il2x_ip_function = 0;
static il2x_bool il2x_ip_loaded = 0;

static il2x_ip_get_adapters il2x_ip_load(void)
{
	if (!il2x_ip_loaded)
	{
		void* library = (void*)LoadLibraryW(L"iphlpapi.dll");
		if (library != 0)
		{
			il2x_netif_farproc function = (il2x_netif_farproc)GetProcAddress(IL2X_NETIF_MODULE(library), "GetAdaptersAddresses");
			memcpy(&il2x_ip_function, &function, sizeof(function));
		}
		il2x_ip_loaded = 1;
	}
	return il2x_ip_function;
}

/* An address of the system (a sockaddr_in or sockaddr_in6 of Winsock) in the form of this interface. */
static il2x_bool il2x_ip_from_native(const il2x_ip_socket_address* native, il2x_socket_address* address)
{
	const il2x_u8* bytes = (const il2x_u8*)native->address;
	unsigned short family;
	memset(address, 0, sizeof(*address));
	if (bytes == 0 || native->length < 16) return 0;

	memcpy(&family, bytes, sizeof(family));
	if (family == IL2X_NETIF_WS_IPV4)
	{
		address->family = IL2X_SOCKET_FAMILY_IPV4;
		memcpy(address->bytes, bytes + 4, 4);
		return 1;
	}
	if (family == IL2X_NETIF_WS_IPV6 && native->length >= 28)
	{
		address->family = IL2X_SOCKET_FAMILY_IPV6;
		memcpy(address->bytes, bytes + 8, 16);
		memcpy(&address->scope, bytes + 24, 4);
		return 1;
	}
	return 0;
}

il2x_i32 il2x_netif_open(il2x_native_int* list, il2x_i32* count)
{
	il2x_ip_get_adapters get = il2x_ip_load();
	il2x_netif_list* result;
	il2x_ip_adapter* buffer = 0;
	il2x_ip_adapter* adapter;
	unsigned long size = 16384UL;
	unsigned long error = IL2X_IP_ERROR_BUFFER_OVERFLOW;
	il2x_i32 found = 0;
	int attempt;

	*list = 0;
	*count = 0;
	if (get == 0) return IL2X_NETIF_ERROR_NOT_SUPPORTED;

	/* the system says how much room it needs, which can be more the next time */
	for (attempt = 0; attempt < 5 && error == IL2X_IP_ERROR_BUFFER_OVERFLOW; ++attempt)
	{
		if (buffer != 0) free(buffer);
		buffer = (il2x_ip_adapter*)malloc((size_t)size);
		if (buffer == 0) return IL2X_NETIF_ERROR_MEMORY;
		error = get(0UL, IL2X_IP_LIST_FLAGS, 0, buffer, &size);
	}
	if (error == IL2X_IP_ERROR_NO_DATA)
	{
		/* a machine without interfaces */
		free(buffer);
		buffer = 0;
	}
	else if (error != 0)
	{
		free(buffer);
		return (il2x_i32)error;
	}

	for (adapter = buffer; adapter != 0; adapter = adapter->next) ++found;

	result = (il2x_netif_list*)malloc(sizeof(il2x_netif_list));
	if (result == 0)
	{
		if (buffer != 0) free(buffer);
		return IL2X_NETIF_ERROR_MEMORY;
	}
	result->buffer = buffer;
	result->count = found;
	result->adapters = 0;
	if (found != 0)
	{
		result->adapters = (il2x_ip_adapter**)malloc((size_t)found * sizeof(il2x_ip_adapter*));
		if (result->adapters == 0)
		{
			free(buffer);
			free(result);
			return IL2X_NETIF_ERROR_MEMORY;
		}
		found = 0;
		for (adapter = buffer; adapter != 0; adapter = adapter->next) result->adapters[found++] = adapter;
	}

	*list = (il2x_native_int)result;
	*count = found;
	return 0;
}

void il2x_netif_close(il2x_native_int list)
{
	il2x_netif_list* entries = (il2x_netif_list*)list;
	if (entries == 0) return;
	if (entries->adapters != 0) free(entries->adapters);
	if (entries->buffer != 0) free(entries->buffer);
	free(entries);
}

static il2x_ip_adapter* il2x_ip_adapter_at(il2x_native_int list, il2x_i32 number)
{
	il2x_netif_list* entries = (il2x_netif_list*)list;
	if (entries == 0 || number < 0 || number >= entries->count) return 0;
	return entries->adapters[number];
}

il2x_i32 il2x_netif_get(il2x_native_int list, il2x_i32 number, il2x_netif_info* info)
{
	il2x_ip_adapter* adapter = il2x_ip_adapter_at(list, number);
	il2x_ip_unicast* unicast;
	il2x_ip_server* server;
	il2x_u32 length;

	memset(info, 0, sizeof(*info));
	if (adapter == 0) return IL2X_NETIF_ERROR_ARGUMENT;

	info->index = (il2x_i32)(il2x_u32)(adapter->header >> 32);
	info->index6 = (il2x_i32)adapter->index6;
	info->type = (il2x_i32)adapter->type;
	/*
	 * An interface without the internet protocol (a filter driver, a miniport that is not used) has the state
	 * "not known", which is what .NET 10 tells for them and what programs that pick interfaces by their state
	 * then see.
	 */
	info->status = (adapter->flags & (IL2X_IP_FLAG_IPV4 | IL2X_IP_FLAG_IPV6)) != 0 ? adapter->status : 4;
	if ((adapter->flags & IL2X_IP_FLAG_NO_MULTICAST) == 0) info->flags |= IL2X_NETIF_FLAG_MULTICAST;
	if ((adapter->flags & IL2X_IP_FLAG_RECEIVE_ONLY) != 0) info->flags |= IL2X_NETIF_FLAG_RECEIVE_ONLY;
	if ((adapter->flags & IL2X_IP_FLAG_IPV4) != 0) info->flags |= IL2X_NETIF_FLAG_IPV4;
	if ((adapter->flags & IL2X_IP_FLAG_IPV6) != 0) info->flags |= IL2X_NETIF_FLAG_IPV6;
	info->mtu = (il2x_i32)adapter->mtu;
	info->speed = (il2x_i64)adapter->receiveSpeed;

	length = adapter->physicalLength > 8 ? 8 : adapter->physicalLength;
	info->physicalLength = (il2x_i32)length;
	memcpy(info->physical, adapter->physical, (size_t)length);

	for (unicast = adapter->firstUnicast; unicast != 0; unicast = unicast->next) ++info->unicastCount;
	for (server = adapter->firstDns; server != 0; server = server->next) ++info->dnsCount;
	for (server = adapter->firstGateway; server != 0; server = server->next) ++info->gatewayCount;
	return 0;
}

il2x_i32 il2x_netif_text(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_char* buffer, il2x_i32 capacity)
{
	il2x_ip_adapter* adapter = il2x_ip_adapter_at(list, number);
	const wchar_t* wide = 0;
	il2x_i32 length = 0;
	if (adapter == 0) return 0;

	if (kind == IL2X_NETIF_TEXT_ID)
	{
		/* the only text in bytes: a number in braces */
		const char* name = adapter->name;
		if (name == 0) return 0;
		while (length < capacity && name[length] != 0)
		{
			buffer[length] = (il2x_char)(unsigned char)name[length];
			++length;
		}
		return length;
	}

	if (kind == IL2X_NETIF_TEXT_NAME) wide = adapter->friendlyName;
	else if (kind == IL2X_NETIF_TEXT_DESCRIPTION) wide = adapter->description;
	else if (kind == IL2X_NETIF_TEXT_DNS_SUFFIX) wide = adapter->dnsSuffix;
	if (wide == 0) return 0;

	/* the wide characters of Windows are UTF-16 */
	while (length < capacity && wide[length] != 0)
	{
		buffer[length] = (il2x_char)wide[length];
		++length;
	}
	return length;
}

il2x_i32 il2x_netif_address(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_i32 which, il2x_socket_address* address, il2x_i32* prefixLength)
{
	il2x_ip_adapter* adapter = il2x_ip_adapter_at(list, number);
	memset(address, 0, sizeof(*address));
	*prefixLength = 0;
	if (adapter == 0 || which < 0) return IL2X_NETIF_ERROR_ARGUMENT;

	if (kind == IL2X_NETIF_ADDRESS_UNICAST)
	{
		il2x_ip_unicast* unicast = adapter->firstUnicast;
		while (unicast != 0 && which != 0)
		{
			unicast = unicast->next;
			--which;
		}
		if (unicast == 0) return IL2X_NETIF_ERROR_ARGUMENT;
		*prefixLength = (il2x_i32)unicast->prefixLength;
		return il2x_ip_from_native(&unicast->address, address) ? 0 : IL2X_NETIF_ERROR_NOT_SUPPORTED;
	}

	if (kind == IL2X_NETIF_ADDRESS_DNS || kind == IL2X_NETIF_ADDRESS_GATEWAY)
	{
		il2x_ip_server* server = kind == IL2X_NETIF_ADDRESS_DNS ? adapter->firstDns : adapter->firstGateway;
		while (server != 0 && which != 0)
		{
			server = server->next;
			--which;
		}
		if (server == 0) return IL2X_NETIF_ERROR_ARGUMENT;
		return il2x_ip_from_native(&server->address, address) ? 0 : IL2X_NETIF_ERROR_NOT_SUPPORTED;
	}
	return IL2X_NETIF_ERROR_ARGUMENT;
}

#elif defined(IL2X_NETIF_POSIX)

/*
 * ==== POSIX systems ====
 *
 * getifaddrs gives one entry for every address of every interface; the entries of one interface have the
 * same name. The list keeps them and knows the first entry of each interface.
 */
#include <sys/types.h>
#include <sys/socket.h>
#include <netinet/in.h>
#include <arpa/inet.h>
#include <net/if.h>
#include <ifaddrs.h>
#include <stdio.h>
#include <errno.h>

/* The flags of an interface are hidden in strict ISO C mode. They have these numbers everywhere, but for the last one. */
#if !defined(IFF_UP)
#define IFF_UP 0x1
#endif
#if !defined(IFF_LOOPBACK)
#define IFF_LOOPBACK 0x8
#endif
#if !defined(IFF_RUNNING)
#define IFF_RUNNING 0x40
#endif
#if !defined(IFF_MULTICAST)
#if defined(__linux__)
#define IFF_MULTICAST 0x1000
#else
#define IFF_MULTICAST 0x8000
#endif
#endif

#define IL2X_NETIF_MAX_DNS 8

/* values of System.Net.NetworkInformation.NetworkInterfaceType and OperationalStatus */
#define IL2X_NETIF_TYPE_UNKNOWN  1
#define IL2X_NETIF_TYPE_ETHERNET 6
#define IL2X_NETIF_TYPE_PPP      23
#define IL2X_NETIF_TYPE_LOOPBACK 24
#define IL2X_NETIF_TYPE_WIRELESS 71
#define IL2X_NETIF_TYPE_TUNNEL   131
#define IL2X_NETIF_STATUS_UP               1
#define IL2X_NETIF_STATUS_DOWN             2
#define IL2X_NETIF_STATUS_TESTING          3
#define IL2X_NETIF_STATUS_UNKNOWN          4
#define IL2X_NETIF_STATUS_DORMANT          5
#define IL2X_NETIF_STATUS_NOT_PRESENT      6
#define IL2X_NETIF_STATUS_LOWER_LAYER_DOWN 7

typedef struct il2x_netif_list
{
	struct ifaddrs* addresses;
	struct ifaddrs** first; /* the first entry of each interface */
	il2x_i32 count;
	il2x_socket_address dns[IL2X_NETIF_MAX_DNS];
	il2x_i32 dnsCount;
} il2x_netif_list;

static il2x_bool il2x_netif_from_native(const struct sockaddr* native, il2x_socket_address* address)
{
	memset(address, 0, sizeof(*address));
	if (native == 0) return 0;
	if (native->sa_family == AF_INET)
	{
		struct sockaddr_in v4;
		memcpy(&v4, native, sizeof(v4));
		address->family = IL2X_SOCKET_FAMILY_IPV4;
		memcpy(address->bytes, &v4.sin_addr, 4);
		return 1;
	}
	if (native->sa_family == AF_INET6)
	{
		struct sockaddr_in6 v6;
		memcpy(&v6, native, sizeof(v6));
		address->family = IL2X_SOCKET_FAMILY_IPV6;
		memcpy(address->bytes, &v6.sin6_addr, 16);
		address->scope = (il2x_u32)v6.sin6_scope_id;
		return 1;
	}
	return 0;
}

/* The servers of the domain name system are the same for every interface: the lines "nameserver address" of /etc/resolv.conf. */
static void il2x_netif_read_dns(il2x_netif_list* list)
{
	char line[256];
	FILE* file = fopen("/etc/resolv.conf", "r");
	if (file == 0) return;

	while (list->dnsCount < IL2X_NETIF_MAX_DNS && fgets(line, (int)sizeof(line), file) != 0)
	{
		il2x_socket_address* address = &list->dns[list->dnsCount];
		char* text = line;
		char* end;

		while (*text == ' ' || *text == '\t') ++text;
		if (strncmp(text, "nameserver", 10) != 0 || (text[10] != ' ' && text[10] != '\t')) continue;
		text += 10;
		while (*text == ' ' || *text == '\t') ++text;

		/* up to the end of the address; an interface after '%' is left out */
		end = text;
		while (*end != 0 && *end != ' ' && *end != '\t' && *end != '\n' && *end != '\r' && *end != '%' && *end != '#') ++end;
		*end = 0;

		memset(address, 0, sizeof(*address));
		if (inet_pton(AF_INET, text, address->bytes) == 1) address->family = IL2X_SOCKET_FAMILY_IPV4;
		else if (inet_pton(AF_INET6, text, address->bytes) == 1) address->family = IL2X_SOCKET_FAMILY_IPV6;
		else continue;
		++list->dnsCount;
	}
	fclose(file);
}

#if defined(__linux__)

/* A number of a file of /sys/class/net/name. */
static long il2x_netif_read_number(const char* name, const char* file, long fallback)
{
	char path[192];
	long value = fallback;
	FILE* stream;
	if (strlen(name) > 64) return fallback;

	sprintf(path, "/sys/class/net/%s/%s", name, file);
	stream = fopen(path, "r");
	if (stream == 0) return fallback;
	if (fscanf(stream, "%ld", &value) != 1) value = fallback;
	fclose(stream);
	return value;
}

/* The first word of a file of /sys/class/net/name; an empty text when it cannot be read. */
static void il2x_netif_read_word(const char* name, const char* file, char* word, size_t capacity)
{
	char path[192];
	FILE* stream;
	size_t length;
	word[0] = 0;
	if (strlen(name) > 64) return;

	sprintf(path, "/sys/class/net/%s/%s", name, file);
	stream = fopen(path, "r");
	if (stream == 0) return;
	if (fgets(word, (int)capacity, stream) == 0) word[0] = 0;
	fclose(stream);

	length = strlen(word);
	while (length != 0 && (word[length - 1] == '\n' || word[length - 1] == '\r' || word[length - 1] == ' ')) word[--length] = 0;
}

/*
 * The gateway with a number from 0 of an interface: the lines of /proc/net/route for all destinations. A
 * line has the name of the interface, the destination, the gateway and flags, the numbers in hexadecimal
 * and the addresses the way their bytes are in memory. IPv4 only.
 */
static il2x_bool il2x_netif_gateway(const char* name, il2x_i32 which, il2x_socket_address* address)
{
	char line[512];
	il2x_bool found = 0;
	FILE* file = fopen("/proc/net/route", "r");
	if (file == 0) return 0;

	while (!found && fgets(line, (int)sizeof(line), file) != 0)
	{
		char interfaceName[64];
		unsigned long destination = 0;
		unsigned long gateway = 0;
		unsigned long flags = 0;
		il2x_u32 value;

		/* the line of the titles does not have three numbers */
		if (sscanf(line, "%63s %lx %lx %lx", interfaceName, &destination, &gateway, &flags) != 4) continue;
		if (strcmp(interfaceName, name) != 0 || destination != 0 || gateway == 0 || (flags & 0x2UL) == 0) continue;
		if (which-- != 0) continue;

		value = (il2x_u32)gateway;
		memset(address, 0, sizeof(*address));
		address->family = IL2X_SOCKET_FAMILY_IPV4;
		memcpy(address->bytes, &value, 4);
		found = 1;
	}
	fclose(file);
	return found;
}

#else

static il2x_bool il2x_netif_gateway(const char* name, il2x_i32 which, il2x_socket_address* address)
{
	/* the table of the routes is different on every system */
	(void)name;
	(void)which;
	(void)address;
	return 0;
}

#endif

il2x_i32 il2x_netif_open(il2x_native_int* list, il2x_i32* count)
{
	il2x_netif_list* result;
	struct ifaddrs* addresses = 0;
	struct ifaddrs* entry;
	struct ifaddrs* earlier;
	il2x_i32 found = 0;

	*list = 0;
	*count = 0;
	if (getifaddrs(&addresses) != 0) return errno != 0 ? (il2x_i32)errno : IL2X_NETIF_ERROR_NOT_SUPPORTED;

	result = (il2x_netif_list*)malloc(sizeof(il2x_netif_list));
	if (result == 0)
	{
		freeifaddrs(addresses);
		return IL2X_NETIF_ERROR_MEMORY;
	}
	memset(result, 0, sizeof(*result));
	result->addresses = addresses;

	/* the first entry of every name, twice: to count them and to keep them */
	for (entry = addresses; entry != 0; entry = entry->ifa_next)
	{
		if (entry->ifa_name == 0) continue;
		for (earlier = addresses; earlier != entry; earlier = earlier->ifa_next)
		{
			if (earlier->ifa_name != 0 && strcmp(earlier->ifa_name, entry->ifa_name) == 0) break;
		}
		if (earlier == entry) ++found;
	}

	if (found != 0)
	{
		result->first = (struct ifaddrs**)malloc((size_t)found * sizeof(struct ifaddrs*));
		if (result->first == 0)
		{
			freeifaddrs(addresses);
			free(result);
			return IL2X_NETIF_ERROR_MEMORY;
		}
		for (entry = addresses; entry != 0; entry = entry->ifa_next)
		{
			if (entry->ifa_name == 0) continue;
			for (earlier = addresses; earlier != entry; earlier = earlier->ifa_next)
			{
				if (earlier->ifa_name != 0 && strcmp(earlier->ifa_name, entry->ifa_name) == 0) break;
			}
			if (earlier == entry) result->first[result->count++] = entry;
		}
	}

	il2x_netif_read_dns(result);
	*list = (il2x_native_int)result;
	*count = result->count;
	return 0;
}

void il2x_netif_close(il2x_native_int list)
{
	il2x_netif_list* entries = (il2x_netif_list*)list;
	if (entries == 0) return;
	if (entries->first != 0) free(entries->first);
	if (entries->addresses != 0) freeifaddrs(entries->addresses);
	free(entries);
}

static struct ifaddrs* il2x_netif_at(il2x_native_int list, il2x_i32 number)
{
	il2x_netif_list* entries = (il2x_netif_list*)list;
	if (entries == 0 || number < 0 || number >= entries->count) return 0;
	return entries->first[number];
}

/* Whether an entry is an address of the internet protocol of the interface with a name. */
static il2x_bool il2x_netif_is_address(const struct ifaddrs* entry, const char* name)
{
	if (entry->ifa_name == 0 || entry->ifa_addr == 0 || strcmp(entry->ifa_name, name) != 0) return 0;
	return (il2x_bool)(entry->ifa_addr->sa_family == AF_INET || entry->ifa_addr->sa_family == AF_INET6);
}

il2x_i32 il2x_netif_get(il2x_native_int list, il2x_i32 number, il2x_netif_info* info)
{
	il2x_netif_list* entries = (il2x_netif_list*)list;
	struct ifaddrs* first = il2x_netif_at(list, number);
	struct ifaddrs* entry;
	il2x_socket_address gateway;
	unsigned int flags;
	unsigned int index;

	memset(info, 0, sizeof(*info));
	if (first == 0) return IL2X_NETIF_ERROR_ARGUMENT;

	flags = (unsigned int)first->ifa_flags;
	for (entry = first; entry != 0; entry = entry->ifa_next)
	{
		if (!il2x_netif_is_address(entry, first->ifa_name)) continue;
		++info->unicastCount;
		info->flags |= entry->ifa_addr->sa_family == AF_INET ? IL2X_NETIF_FLAG_IPV4 : IL2X_NETIF_FLAG_IPV6;
	}
	if ((flags & IFF_MULTICAST) != 0) info->flags |= IL2X_NETIF_FLAG_MULTICAST;

	index = if_nametoindex(first->ifa_name);
	if ((info->flags & IL2X_NETIF_FLAG_IPV4) != 0) info->index = (il2x_i32)index;
	if ((info->flags & IL2X_NETIF_FLAG_IPV6) != 0) info->index6 = (il2x_i32)index;

	info->type = (flags & IFF_LOOPBACK) != 0 ? IL2X_NETIF_TYPE_LOOPBACK : IL2X_NETIF_TYPE_UNKNOWN;
	info->status = (flags & IFF_UP) != 0 && (flags & IFF_RUNNING) != 0 ? IL2X_NETIF_STATUS_UP : IL2X_NETIF_STATUS_DOWN;
	info->mtu = -1;
	info->speed = -1;

#if defined(__linux__)
	{
		char word[64];
		long value;

		/* the kind of the hardware, as a number of the address resolution protocol */
		value = il2x_netif_read_number(first->ifa_name, "type", -1L);
		if (value == 1) info->type = IL2X_NETIF_TYPE_ETHERNET;
		else if (value == 772) info->type = IL2X_NETIF_TYPE_LOOPBACK;
		else if (value == 512) info->type = IL2X_NETIF_TYPE_PPP;
		else if (value == 768 || value == 769 || value == 776 || value == 778) info->type = IL2X_NETIF_TYPE_TUNNEL;
		else if (value == 801 || value == 802 || value == 803) info->type = IL2X_NETIF_TYPE_WIRELESS;

		il2x_netif_read_word(first->ifa_name, "operstate", word, sizeof(word));
		if (strcmp(word, "up") == 0) info->status = IL2X_NETIF_STATUS_UP;
		else if (strcmp(word, "down") == 0) info->status = IL2X_NETIF_STATUS_DOWN;
		else if (strcmp(word, "testing") == 0) info->status = IL2X_NETIF_STATUS_TESTING;
		else if (strcmp(word, "unknown") == 0) info->status = IL2X_NETIF_STATUS_UNKNOWN;
		else if (strcmp(word, "dormant") == 0) info->status = IL2X_NETIF_STATUS_DORMANT;
		else if (strcmp(word, "notpresent") == 0) info->status = IL2X_NETIF_STATUS_NOT_PRESENT;
		else if (strcmp(word, "lowerlayerdown") == 0) info->status = IL2X_NETIF_STATUS_LOWER_LAYER_DOWN;

		value = il2x_netif_read_number(first->ifa_name, "mtu", -1L);
		info->mtu = value > 0 && value <= 0x7FFFFFFFL ? (il2x_i32)value : -1;

		/* in millions of bits per second; not there for interfaces without a speed */
		value = il2x_netif_read_number(first->ifa_name, "speed", -1L);
		info->speed = value > 0 ? (il2x_i64)value * 1000000 : -1;

		/* the hardware address as bytes in hexadecimal with colons between them */
		il2x_netif_read_word(first->ifa_name, "address", word, sizeof(word));
		{
			const char* text = word;
			while (info->physicalLength < 8)
			{
				unsigned int byte = 0;
				if (sscanf(text, "%2x", &byte) != 1) break;
				info->physical[info->physicalLength++] = (il2x_u8)byte;
				text += 2;
				if (*text != ':') break;
				++text;
			}
		}
	}
#endif

	info->dnsCount = entries->dnsCount;
	while (il2x_netif_gateway(first->ifa_name, info->gatewayCount, &gateway)) ++info->gatewayCount;
	return 0;
}

il2x_i32 il2x_netif_text(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_char* buffer, il2x_i32 capacity)
{
	struct ifaddrs* first = il2x_netif_at(list, number);
	il2x_i32 length = 0;
	if (first == 0 || kind == IL2X_NETIF_TEXT_DNS_SUFFIX) return 0;

	/* an interface has its name and nothing else; names are ASCII */
	while (length < capacity && first->ifa_name[length] != 0)
	{
		buffer[length] = (il2x_char)(unsigned char)first->ifa_name[length];
		++length;
	}
	return length;
}

il2x_i32 il2x_netif_address(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_i32 which, il2x_socket_address* address, il2x_i32* prefixLength)
{
	il2x_netif_list* entries = (il2x_netif_list*)list;
	struct ifaddrs* first = il2x_netif_at(list, number);
	struct ifaddrs* entry;

	memset(address, 0, sizeof(*address));
	*prefixLength = 0;
	if (first == 0 || which < 0) return IL2X_NETIF_ERROR_ARGUMENT;

	if (kind == IL2X_NETIF_ADDRESS_UNICAST)
	{
		for (entry = first; entry != 0; entry = entry->ifa_next)
		{
			il2x_socket_address mask;
			il2x_i32 i;
			if (!il2x_netif_is_address(entry, first->ifa_name)) continue;
			if (which-- != 0) continue;

			if (!il2x_netif_from_native(entry->ifa_addr, address)) return IL2X_NETIF_ERROR_NOT_SUPPORTED;

			/* the bits of the mask that are set, which are its first ones */
			if (il2x_netif_from_native(entry->ifa_netmask, &mask))
			{
				for (i = 0; i < 16; ++i)
				{
					il2x_u8 byte = mask.bytes[i];
					while (byte != 0)
					{
						*prefixLength += (il2x_i32)(byte & 1);
						byte = (il2x_u8)(byte >> 1);
					}
				}
			}
			return 0;
		}
		return IL2X_NETIF_ERROR_ARGUMENT;
	}

	if (kind == IL2X_NETIF_ADDRESS_DNS)
	{
		if (which >= entries->dnsCount) return IL2X_NETIF_ERROR_ARGUMENT;
		*address = entries->dns[which];
		return 0;
	}

	if (kind == IL2X_NETIF_ADDRESS_GATEWAY)
	{
		return il2x_netif_gateway(first->ifa_name, which, address) ? 0 : IL2X_NETIF_ERROR_ARGUMENT;
	}
	return IL2X_NETIF_ERROR_ARGUMENT;
}

#else

/*
 * ==== no network interfaces ====
 */

il2x_i32 il2x_netif_open(il2x_native_int* list, il2x_i32* count)
{
	*list = 0;
	*count = 0;
	return IL2X_NETIF_ERROR_NOT_SUPPORTED;
}

void il2x_netif_close(il2x_native_int list)
{
	(void)list;
}

il2x_i32 il2x_netif_get(il2x_native_int list, il2x_i32 number, il2x_netif_info* info)
{
	(void)list;
	(void)number;
	memset(info, 0, sizeof(*info));
	return IL2X_NETIF_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_netif_text(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_char* buffer, il2x_i32 capacity)
{
	(void)list;
	(void)number;
	(void)kind;
	(void)buffer;
	(void)capacity;
	return 0;
}

il2x_i32 il2x_netif_address(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_i32 which, il2x_socket_address* address, il2x_i32* prefixLength)
{
	(void)list;
	(void)number;
	(void)kind;
	(void)which;
	memset(address, 0, sizeof(*address));
	*prefixLength = 0;
	return IL2X_NETIF_ERROR_NOT_SUPPORTED;
}

#endif
