/*
 * IL2X network sockets. See il2x_socket.h.
 *
 * Define IL2X_NO_SOCKETS to build without a network on a platform that would have one.
 */
#include "il2x_socket.h"
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>

#if defined(IL2X_NO_SOCKETS)
#define IL2X_SOCKET_NONE 1
#elif defined(_WIN32)
#define IL2X_SOCKET_WINSOCK 1
#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)
#define IL2X_SOCKET_POSIX 1
#else
#define IL2X_SOCKET_NONE 1
#endif

/* The port of a socket address of the system: two bytes, the high one first, on every machine. */
static void il2x_socket_write_port(void* destination, il2x_i32 port)
{
	il2x_u8 bytes[2];
	bytes[0] = (il2x_u8)((port >> 8) & 0xFF);
	bytes[1] = (il2x_u8)(port & 0xFF);
	memcpy(destination, bytes, 2);
}

static il2x_i32 il2x_socket_read_port(const void* source)
{
	il2x_u8 bytes[2];
	memcpy(bytes, source, 2);
	return (il2x_i32)(((il2x_u32)bytes[0] << 8) | (il2x_u32)bytes[1]);
}

#if defined(IL2X_SOCKET_WINSOCK)

/*
 * ==== Windows ====
 *
 * Winsock is not included and not linked: its header brings <windows.h> along (see il2x_time.c for why the
 * runtime stays away from it), and a program would need ws2_32.lib on the command line of its linker. The
 * library is loaded when the first socket is used instead, and its functions are called through pointers.
 * The types below are the ones of <winsock2.h> and <ws2tcpip.h> under names of their own.
 */

typedef il2x_native_uint il2x_ws_socket; /* SOCKET */
typedef il2x_native_int (__stdcall *il2x_ws_farproc)(void);

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_ws_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_WS_MODULE(library) (library)
#else
#define IL2X_WS_MODULE(library) ((HMODULE)(library))
#endif

#define IL2X_WS_INVALID_SOCKET (~(il2x_ws_socket)0)
#define IL2X_WS_FAMILY_IPV4 2
#define IL2X_WS_FAMILY_IPV6 23
#define IL2X_WS_FIONREAD ((long)0x4004667FL)
#define IL2X_WS_FIONBIO ((long)0x8004667EUL) /* a negative number: long has 32 bits on Windows */

typedef struct il2x_ws_sockaddr_in
{
	il2x_i16 family;
	il2x_u16 port;
	il2x_u8 address[4];
	il2x_u8 zero[8];
} il2x_ws_sockaddr_in;

typedef struct il2x_ws_sockaddr_in6
{
	il2x_i16 family;
	il2x_u16 port;
	il2x_u32 flowInfo;
	il2x_u8 address[16];
	il2x_u32 scope;
} il2x_ws_sockaddr_in6;

/* room for every kind of address, like SOCKADDR_STORAGE */
typedef union il2x_ws_sockaddr
{
	il2x_i16 family;
	il2x_ws_sockaddr_in v4;
	il2x_ws_sockaddr_in6 v6;
	il2x_u8 storage[128];
	void* alignment;
} il2x_ws_sockaddr;

typedef struct il2x_ws_addrinfo
{
	int flags;
	int family;
	int socketType;
	int protocol;
	size_t addressLength;
	char* canonicalName;
	il2x_ws_sockaddr* address;
	struct il2x_ws_addrinfo* next;
} il2x_ws_addrinfo;

typedef struct il2x_ws_fd_set
{
	unsigned int count;
	il2x_ws_socket sockets[64];
} il2x_ws_fd_set;

typedef struct il2x_ws_timeval
{
	long seconds;
	long microseconds;
} il2x_ws_timeval;

static struct il2x_ws_functions
{
	int (__stdcall *startup)(il2x_u16 version, void* data);
	int (__stdcall *lastError)(void);
	il2x_ws_socket (__stdcall *create)(int family, int type, int protocol);
	int (__stdcall *close)(il2x_ws_socket socket);
	int (__stdcall *bind)(il2x_ws_socket socket, const il2x_ws_sockaddr* address, int length);
	int (__stdcall *listen)(il2x_ws_socket socket, int backlog);
	il2x_ws_socket (__stdcall *accept)(il2x_ws_socket socket, il2x_ws_sockaddr* address, int* length);
	int (__stdcall *connect)(il2x_ws_socket socket, const il2x_ws_sockaddr* address, int length);
	int (__stdcall *send)(il2x_ws_socket socket, const char* buffer, int count, int flags);
	int (__stdcall *receive)(il2x_ws_socket socket, char* buffer, int count, int flags);
	int (__stdcall *sendTo)(il2x_ws_socket socket, const char* buffer, int count, int flags, const il2x_ws_sockaddr* address, int length);
	int (__stdcall *receiveFrom)(il2x_ws_socket socket, char* buffer, int count, int flags, il2x_ws_sockaddr* address, int* length);
	int (__stdcall *shutdown)(il2x_ws_socket socket, int how);
	int (__stdcall *localName)(il2x_ws_socket socket, il2x_ws_sockaddr* address, int* length);
	int (__stdcall *remoteName)(il2x_ws_socket socket, il2x_ws_sockaddr* address, int* length);
	int (__stdcall *setOption)(il2x_ws_socket socket, int level, int name, const char* value, int length);
	int (__stdcall *getOption)(il2x_ws_socket socket, int level, int name, char* value, int* length);
	int (__stdcall *control)(il2x_ws_socket socket, long command, unsigned long* argument);
	int (__stdcall *select)(int count, il2x_ws_fd_set* read, il2x_ws_fd_set* write, il2x_ws_fd_set* error, const il2x_ws_timeval* timeout);
	int (__stdcall *resolve)(const char* host, const char* service, const il2x_ws_addrinfo* hints, il2x_ws_addrinfo** result);
	void (__stdcall *freeResolved)(il2x_ws_addrinfo* list);
	int (__stdcall *hostName)(char* buffer, int capacity);
} il2x_ws;

static il2x_bool il2x_ws_started = 0;
static il2x_i32 il2x_ws_start_result = 0;

#if defined(IL2X_THREADS)
static il2x_mutex il2x_ws_mutex = IL2X_MUTEX_INIT;
#endif

/* Stores the address of a function of the library in a member of il2x_ws. Returns 0 when there is no such function. */
static il2x_bool il2x_ws_load(void* library, const char* name, void* member)
{
	il2x_ws_farproc function = (il2x_ws_farproc)GetProcAddress(IL2X_WS_MODULE(library), name);
	memcpy(member, &function, sizeof(function));
	return (il2x_bool)(function != 0);
}

static il2x_i32 il2x_ws_load_library(void)
{
	/* WSADATA: about 400 bytes */
	union
	{
		il2x_u8 bytes[1024];
		void* alignment;
	} data;
	void* library = (void*)LoadLibraryW(L"ws2_32.dll");
	il2x_bool complete;
	int result;

	if (library == 0) return IL2X_SOCKET_ERROR_NOT_SUPPORTED;

	complete = (il2x_bool)(il2x_ws_load(library, "WSAStartup", &il2x_ws.startup)
		&& il2x_ws_load(library, "WSAGetLastError", &il2x_ws.lastError)
		&& il2x_ws_load(library, "socket", &il2x_ws.create)
		&& il2x_ws_load(library, "closesocket", &il2x_ws.close)
		&& il2x_ws_load(library, "bind", &il2x_ws.bind)
		&& il2x_ws_load(library, "listen", &il2x_ws.listen)
		&& il2x_ws_load(library, "accept", &il2x_ws.accept)
		&& il2x_ws_load(library, "connect", &il2x_ws.connect)
		&& il2x_ws_load(library, "send", &il2x_ws.send)
		&& il2x_ws_load(library, "recv", &il2x_ws.receive)
		&& il2x_ws_load(library, "sendto", &il2x_ws.sendTo)
		&& il2x_ws_load(library, "recvfrom", &il2x_ws.receiveFrom)
		&& il2x_ws_load(library, "shutdown", &il2x_ws.shutdown)
		&& il2x_ws_load(library, "getsockname", &il2x_ws.localName)
		&& il2x_ws_load(library, "getpeername", &il2x_ws.remoteName)
		&& il2x_ws_load(library, "setsockopt", &il2x_ws.setOption)
		&& il2x_ws_load(library, "getsockopt", &il2x_ws.getOption)
		&& il2x_ws_load(library, "ioctlsocket", &il2x_ws.control)
		&& il2x_ws_load(library, "select", &il2x_ws.select)
		&& il2x_ws_load(library, "getaddrinfo", &il2x_ws.resolve)
		&& il2x_ws_load(library, "freeaddrinfo", &il2x_ws.freeResolved)
		&& il2x_ws_load(library, "gethostname", &il2x_ws.hostName));
	if (!complete) return IL2X_SOCKET_ERROR_NOT_SUPPORTED;

	/* version 2.2; the library stays in use until the program ends */
	result = il2x_ws.startup((il2x_u16)0x0202, &data);
	return result == 0 ? 0 : (il2x_i32)result;
}

/* Makes Winsock ready. Every function of this file starts with it. */
static il2x_i32 il2x_ws_start(void)
{
	il2x_i32 result;
#if defined(IL2X_THREADS)
	il2x_mutex_lock(&il2x_ws_mutex);
#endif
	if (!il2x_ws_started)
	{
		il2x_ws_start_result = il2x_ws_load_library();
		il2x_ws_started = 1;
	}
	result = il2x_ws_start_result;
#if defined(IL2X_THREADS)
	il2x_mutex_unlock(&il2x_ws_mutex);
#endif
	return result;
}

/* The error of the function that just failed. The codes of Winsock are the ones of this interface. */
static il2x_i32 il2x_ws_error(void)
{
	int error = il2x_ws.lastError();
	return error != 0 ? (il2x_i32)error : IL2X_SOCKET_ERROR_UNKNOWN;
}

/* Returns the length of the address of the system, or 0 for a family that is not supported. */
static int il2x_ws_to_native(const il2x_socket_address* address, il2x_ws_sockaddr* native)
{
	memset(native, 0, sizeof(*native));
	if (address->family == IL2X_SOCKET_FAMILY_IPV4)
	{
		native->v4.family = IL2X_WS_FAMILY_IPV4;
		il2x_socket_write_port(&native->v4.port, address->port);
		memcpy(native->v4.address, address->bytes, 4);
		return (int)sizeof(native->v4);
	}
	if (address->family == IL2X_SOCKET_FAMILY_IPV6)
	{
		native->v6.family = IL2X_WS_FAMILY_IPV6;
		il2x_socket_write_port(&native->v6.port, address->port);
		memcpy(native->v6.address, address->bytes, 16);
		native->v6.scope = address->scope;
		return (int)sizeof(native->v6);
	}
	return 0;
}

static il2x_bool il2x_ws_from_native(const il2x_ws_sockaddr* native, il2x_socket_address* address)
{
	memset(address, 0, sizeof(*address));
	if (native->family == IL2X_WS_FAMILY_IPV4)
	{
		address->family = IL2X_SOCKET_FAMILY_IPV4;
		address->port = il2x_socket_read_port(&native->v4.port);
		memcpy(address->bytes, native->v4.address, 4);
		return 1;
	}
	if (native->family == IL2X_WS_FAMILY_IPV6)
	{
		address->family = IL2X_SOCKET_FAMILY_IPV6;
		address->port = il2x_socket_read_port(&native->v6.port);
		memcpy(address->bytes, native->v6.address, 16);
		address->scope = native->v6.scope;
		return 1;
	}
	return 0;
}

il2x_i32 il2x_socket_create(il2x_i32 family, il2x_i32 type, il2x_i32 protocol, il2x_native_int* socket)
{
	il2x_ws_socket handle;
	il2x_i32 result = il2x_ws_start();
	*socket = -1;
	if (result != 0) return result;

	handle = il2x_ws.create((int)family, (int)type, (int)protocol);
	if (handle == IL2X_WS_INVALID_SOCKET) return il2x_ws_error();
	*socket = (il2x_native_int)handle;
	return 0;
}

il2x_i32 il2x_socket_close(il2x_native_int socket)
{
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;

	/* a thread that waits in accept or recv for this socket is woken up by the system */
	return il2x_ws.close((il2x_ws_socket)socket) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_bind(il2x_native_int socket, const il2x_socket_address* address)
{
	il2x_ws_sockaddr native;
	int length;
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;

	length = il2x_ws_to_native(address, &native);
	if (length == 0) return IL2X_SOCKET_ERROR_FAMILY;
	return il2x_ws.bind((il2x_ws_socket)socket, &native, length) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_listen(il2x_native_int socket, il2x_i32 backlog)
{
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;
	return il2x_ws.listen((il2x_ws_socket)socket, (int)backlog) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_accept(il2x_native_int socket, il2x_native_int* accepted, il2x_socket_address* remote)
{
	il2x_ws_sockaddr native;
	il2x_ws_socket handle;
	int length = (int)sizeof(native);
	il2x_i32 result = il2x_ws_start();
	*accepted = -1;
	if (result != 0) return result;

	memset(&native, 0, sizeof(native));
	il2x_gc_blocking_enter();
	handle = il2x_ws.accept((il2x_ws_socket)socket, &native, &length);
	il2x_gc_blocking_leave();
	if (handle == IL2X_WS_INVALID_SOCKET) return il2x_ws_error();

	*accepted = (il2x_native_int)handle;
	il2x_ws_from_native(&native, remote);
	return 0;
}

il2x_i32 il2x_socket_connect(il2x_native_int socket, const il2x_socket_address* address)
{
	il2x_ws_sockaddr native;
	int length;
	il2x_i32 result = il2x_ws_start();
	int connected;
	if (result != 0) return result;

	length = il2x_ws_to_native(address, &native);
	if (length == 0) return IL2X_SOCKET_ERROR_FAMILY;
	il2x_gc_blocking_enter();
	connected = il2x_ws.connect((il2x_ws_socket)socket, &native, length);
	il2x_gc_blocking_leave();
	return connected == 0 ? 0 : il2x_ws_error();
}

/* The most bytes that are handed to the system in one call of send. */
#define IL2X_WS_SEND_PIECE (256L * 1024L)

il2x_i32 il2x_socket_send(il2x_native_int socket, const void* buffer, il2x_i32 count, il2x_i32* sent)
{
	il2x_i32 total = 0;
	il2x_i32 result = il2x_ws_start();
	volatile const void* keep = buffer;
	*sent = 0;
	if (result != 0) return result;

	do
	{
		/*
		 * In pieces: a socket of Windows that does not block takes all of a buffer at once whatever its
		 * size, when less than its send buffer is waiting. It would keep megabytes in the system, and a
		 * program that sends a large buffer would be told that all is well when the other side has gone.
		 */
		il2x_i32 piece = count - total;
		int step;
		if (piece > IL2X_WS_SEND_PIECE) piece = IL2X_WS_SEND_PIECE;
		/* Hazard 3: re-publish each piece — outermost leave clears blocking_root. */
		il2x_gc_set_blocking_root((void*)keep);
		il2x_gc_blocking_enter();
		step = il2x_ws.send((il2x_ws_socket)socket, (const char*)keep + total, (int)piece, 0);
		il2x_gc_blocking_leave();
		if (step < 0)
		{
			result = il2x_ws_error();

			/* a socket that does not block took a part of the data */
			if (result == IL2X_SOCKET_ERROR_WOULD_BLOCK && total != 0) break;
			*sent = total;
			return result;
		}
		total += (il2x_i32)step;
	}
	while (total < count);

	*sent = total;
	(void)keep;
	return 0;
}

il2x_i32 il2x_socket_receive(il2x_native_int socket, void* buffer, il2x_i32 count, il2x_i32* received)
{
	int step;
	il2x_i32 result = il2x_ws_start();
	volatile void* keep = buffer;
	*received = 0;
	if (result != 0) return result;

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	step = il2x_ws.receive((il2x_ws_socket)socket, (char*)keep, (int)count, 0);
	il2x_gc_blocking_leave();
	(void)keep;
	if (step < 0) return il2x_ws_error();
	*received = (il2x_i32)step;
	return 0;
}

il2x_i32 il2x_socket_send_to(il2x_native_int socket, const void* buffer, il2x_i32 count, const il2x_socket_address* address, il2x_i32* sent)
{
	il2x_ws_sockaddr native;
	int length;
	int step;
	il2x_i32 result = il2x_ws_start();
	volatile const void* keep = buffer;
	*sent = 0;
	if (result != 0) return result;

	length = il2x_ws_to_native(address, &native);
	if (length == 0) return IL2X_SOCKET_ERROR_FAMILY;
	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	step = il2x_ws.sendTo((il2x_ws_socket)socket, (const char*)keep, (int)count, 0, &native, length);
	il2x_gc_blocking_leave();
	(void)keep;
	if (step < 0) return il2x_ws_error();
	*sent = (il2x_i32)step;
	return 0;
}

il2x_i32 il2x_socket_receive_from(il2x_native_int socket, void* buffer, il2x_i32 count, il2x_i32* received, il2x_socket_address* remote)
{
	il2x_ws_sockaddr native;
	int length = (int)sizeof(native);
	int step;
	il2x_i32 result = il2x_ws_start();
	volatile void* keep = buffer;
	*received = 0;
	memset(remote, 0, sizeof(*remote));
	if (result != 0) return result;

	memset(&native, 0, sizeof(native));
	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	step = il2x_ws.receiveFrom((il2x_ws_socket)socket, (char*)keep, (int)count, 0, &native, &length);
	il2x_gc_blocking_leave();
	(void)keep;
	if (step < 0) return il2x_ws_error();
	*received = (il2x_i32)step;
	il2x_ws_from_native(&native, remote);
	return 0;
}

il2x_i32 il2x_socket_shutdown(il2x_native_int socket, il2x_i32 how)
{
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;
	return il2x_ws.shutdown((il2x_ws_socket)socket, (int)how) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_local_address(il2x_native_int socket, il2x_socket_address* address)
{
	il2x_ws_sockaddr native;
	int length = (int)sizeof(native);
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;

	memset(&native, 0, sizeof(native));
	if (il2x_ws.localName((il2x_ws_socket)socket, &native, &length) != 0) return il2x_ws_error();
	return il2x_ws_from_native(&native, address) ? 0 : IL2X_SOCKET_ERROR_FAMILY;
}

il2x_i32 il2x_socket_remote_address(il2x_native_int socket, il2x_socket_address* address)
{
	il2x_ws_sockaddr native;
	int length = (int)sizeof(native);
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;

	memset(&native, 0, sizeof(native));
	if (il2x_ws.remoteName((il2x_ws_socket)socket, &native, &length) != 0) return il2x_ws_error();
	return il2x_ws_from_native(&native, address) ? 0 : IL2X_SOCKET_ERROR_FAMILY;
}

/* The options of il2x_socket.h; Winsock has all of them under the same numbers, with a 32 bit value. */
static il2x_bool il2x_ws_option_known(il2x_i32 level, il2x_i32 name)
{
	switch (level)
	{
		case IL2X_SOCKET_LEVEL_SOCKET:
			return (il2x_bool)(name == IL2X_SOCKET_OPTION_REUSE_ADDRESS || name == IL2X_SOCKET_OPTION_KEEP_ALIVE
				|| name == IL2X_SOCKET_OPTION_BROADCAST || name == IL2X_SOCKET_OPTION_SEND_BUFFER
				|| name == IL2X_SOCKET_OPTION_RECEIVE_BUFFER || name == IL2X_SOCKET_OPTION_SEND_TIMEOUT
				|| name == IL2X_SOCKET_OPTION_RECEIVE_TIMEOUT || name == IL2X_SOCKET_OPTION_ERROR
				|| name == IL2X_SOCKET_OPTION_TYPE || name == IL2X_SOCKET_OPTION_EXCLUSIVE);
		case IL2X_SOCKET_LEVEL_TCP: return (il2x_bool)(name == IL2X_SOCKET_OPTION_TCP_NO_DELAY);
		case IL2X_SOCKET_LEVEL_IP:
			return (il2x_bool)(name == IL2X_SOCKET_OPTION_TTL || name == IL2X_SOCKET_OPTION_MULTICAST_TTL
				|| name == IL2X_SOCKET_OPTION_MULTICAST_LOOPBACK || name == IL2X_SOCKET_OPTION_DONT_FRAGMENT);
		case IL2X_SOCKET_LEVEL_IPV6:
			return (il2x_bool)(name == IL2X_SOCKET_OPTION_IPV6_ONLY || name == IL2X_SOCKET_OPTION_TTL
				|| name == IL2X_SOCKET_OPTION_MULTICAST_INTERFACE || name == IL2X_SOCKET_OPTION_MULTICAST_TTL
				|| name == IL2X_SOCKET_OPTION_MULTICAST_LOOPBACK);
		default: return 0;
	}
}

il2x_i32 il2x_socket_set_multicast_interface(il2x_native_int socket, const il2x_u8* address)
{
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;

	/* IP_MULTICAST_IF: the address as it is on the network */
	return il2x_ws.setOption((il2x_ws_socket)socket, IL2X_SOCKET_LEVEL_IP, 9, (const char*)address, 4) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_set_membership(il2x_native_int socket, const il2x_socket_address* group, const il2x_u8* interfaceAddress, il2x_u32 interfaceIndex, il2x_bool join)
{
	/* IP_ADD_MEMBERSHIP and IP_DROP_MEMBERSHIP, IPV6_ADD_MEMBERSHIP and IPV6_DROP_MEMBERSHIP */
	int name = join ? 12 : 13;
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;

	if (group->family == IL2X_SOCKET_FAMILY_IPV4)
	{
		/* struct ip_mreq: the address of the group and the one of the interface */
		il2x_u8 request[8];
		memcpy(request, group->bytes, 4);
		memset(request + 4, 0, 4);
		if (interfaceAddress != 0) memcpy(request + 4, interfaceAddress, 4);
		else if (interfaceIndex != 0)
		{
			/* an address 0.x.x.x is the index of an interface */
			request[5] = (il2x_u8)((interfaceIndex >> 16) & 0xFF);
			request[6] = (il2x_u8)((interfaceIndex >> 8) & 0xFF);
			request[7] = (il2x_u8)(interfaceIndex & 0xFF);
		}
		return il2x_ws.setOption((il2x_ws_socket)socket, IL2X_SOCKET_LEVEL_IP, name, (const char*)request, (int)sizeof(request)) == 0 ? 0 : il2x_ws_error();
	}
	if (group->family == IL2X_SOCKET_FAMILY_IPV6)
	{
		/* struct ipv6_mreq */
		struct
		{
			il2x_u8 address[16];
			il2x_u32 index;
		} request;
		memcpy(request.address, group->bytes, 16);
		request.index = interfaceIndex;
		return il2x_ws.setOption((il2x_ws_socket)socket, IL2X_SOCKET_LEVEL_IPV6, name, (const char*)&request, (int)sizeof(request)) == 0 ? 0 : il2x_ws_error();
	}
	return IL2X_SOCKET_ERROR_FAMILY;
}

il2x_i32 il2x_socket_set_option(il2x_native_int socket, il2x_i32 level, il2x_i32 name, il2x_i32 value)
{
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;
	if (!il2x_ws_option_known(level, name)) return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
	return il2x_ws.setOption((il2x_ws_socket)socket, (int)level, (int)name, (const char*)&value, (int)sizeof(value)) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_get_option(il2x_native_int socket, il2x_i32 level, il2x_i32 name, il2x_i32* value)
{
	int length = (int)sizeof(*value);
	il2x_i32 result = il2x_ws_start();
	*value = 0;
	if (result != 0) return result;
	if (!il2x_ws_option_known(level, name)) return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
	return il2x_ws.getOption((il2x_ws_socket)socket, (int)level, (int)name, (char*)value, &length) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_available(il2x_native_int socket, il2x_i32* available)
{
	unsigned long count = 0;
	il2x_i32 result = il2x_ws_start();
	*available = 0;
	if (result != 0) return result;

	if (il2x_ws.control((il2x_ws_socket)socket, IL2X_WS_FIONREAD, &count) != 0) return il2x_ws_error();
	*available = count > 0x7FFFFFFFUL ? 0x7FFFFFFF : (il2x_i32)count;
	return 0;
}

il2x_i32 il2x_socket_set_blocking(il2x_native_int socket, il2x_bool blocking)
{
	unsigned long nonBlocking = blocking ? 0UL : 1UL;
	il2x_i32 result = il2x_ws_start();
	if (result != 0) return result;
	return il2x_ws.control((il2x_ws_socket)socket, IL2X_WS_FIONBIO, &nonBlocking) == 0 ? 0 : il2x_ws_error();
}

il2x_i32 il2x_socket_poll(il2x_native_int socket, il2x_i32 microseconds, il2x_i32 mode, il2x_bool* ready)
{
	il2x_ws_fd_set set;
	il2x_ws_timeval timeout;
	int count;
	il2x_i32 result = il2x_ws_start();
	*ready = 0;
	if (result != 0) return result;

	set.count = 1;
	set.sockets[0] = (il2x_ws_socket)socket;
	timeout.seconds = (long)(microseconds / 1000000);
	timeout.microseconds = (long)(microseconds % 1000000);

	/* the first argument is there for other systems and ignored */
	il2x_gc_blocking_enter();
	count = il2x_ws.select(0,
		mode == IL2X_SOCKET_POLL_READ ? &set : 0,
		mode == IL2X_SOCKET_POLL_WRITE ? &set : 0,
		mode == IL2X_SOCKET_POLL_ERROR ? &set : 0,
		microseconds < 0 ? 0 : &timeout);
	il2x_gc_blocking_leave();
	if (count < 0) return il2x_ws_error();
	*ready = (il2x_bool)(count > 0);
	return 0;
}

/* Whether the set, which select has reduced to the sockets that are ready, has the socket. */
static il2x_bool il2x_ws_set_has(const il2x_ws_fd_set* set, il2x_ws_socket socket)
{
	unsigned int i;
	for (i = 0; i < set->count; ++i)
	{
		if (set->sockets[i] == socket) return 1;
	}
	return 0;
}

il2x_i32 il2x_socket_select(const il2x_native_int* sockets, il2x_i32* events, il2x_i32 count, il2x_i32 milliseconds, il2x_i32* ready)
{
	il2x_ws_fd_set fixedSets[3];
	il2x_ws_fd_set* sets[3];
	void* memory = 0;
	il2x_ws_timeval timeout;
	size_t size;
	int selected;
	il2x_i32 i;
	il2x_i32 result = il2x_ws_start();
	*ready = 0;
	if (result != 0) return result;
	if (count <= 0) return 0;

	/* the sets of Winsock are arrays of sockets with their number in front, of any length */
	if (count <= 64)
	{
		sets[0] = &fixedSets[0];
		sets[1] = &fixedSets[1];
		sets[2] = &fixedSets[2];
	}
	else
	{
		size = sizeof(il2x_ws_fd_set) + ((size_t)count - 64) * sizeof(il2x_ws_socket);
		memory = malloc(size * 3);
		if (memory == 0) return IL2X_SOCKET_ERROR_NO_BUFFERS;
		sets[0] = (il2x_ws_fd_set*)memory;
		sets[1] = (il2x_ws_fd_set*)((char*)memory + size);
		sets[2] = (il2x_ws_fd_set*)((char*)memory + size * 2);
	}
	sets[0]->count = 0;
	sets[1]->count = 0;
	sets[2]->count = 0;

	for (i = 0; i < count; ++i)
	{
		il2x_ws_socket handle = (il2x_ws_socket)sockets[i];
		if ((events[i] & IL2X_SOCKET_SELECT_READ) != 0) sets[0]->sockets[sets[0]->count++] = handle;
		if ((events[i] & IL2X_SOCKET_SELECT_WRITE) != 0) sets[1]->sockets[sets[1]->count++] = handle;

		/* a connection that could not be made is reported here only */
		if ((events[i] & (IL2X_SOCKET_SELECT_READ | IL2X_SOCKET_SELECT_WRITE)) != 0) sets[2]->sockets[sets[2]->count++] = handle;
	}
	if (sets[2]->count == 0)
	{
		if (memory != 0) free(memory);
		return 0;
	}

	timeout.seconds = (long)(milliseconds / 1000);
	timeout.microseconds = (long)(milliseconds % 1000) * 1000;

	/* the first argument is there for other systems and ignored */
	il2x_gc_blocking_enter();
	selected = il2x_ws.select(0,
		sets[0]->count != 0 ? sets[0] : 0,
		sets[1]->count != 0 ? sets[1] : 0,
		sets[2],
		milliseconds < 0 ? 0 : &timeout);
	il2x_gc_blocking_leave();
	if (selected < 0)
	{
		result = il2x_ws_error();
		for (i = 0; i < count; ++i) events[i] = 0;
	}
	else
	{
		for (i = 0; i < count; ++i)
		{
			il2x_ws_socket handle = (il2x_ws_socket)sockets[i];
			il2x_i32 wanted = events[i];
			il2x_i32 found = 0;
			if (selected != 0 && wanted != 0)
			{
				if ((wanted & IL2X_SOCKET_SELECT_READ) != 0 && il2x_ws_set_has(sets[0], handle)) found |= IL2X_SOCKET_SELECT_READ;
				if ((wanted & IL2X_SOCKET_SELECT_WRITE) != 0 && il2x_ws_set_has(sets[1], handle)) found |= IL2X_SOCKET_SELECT_WRITE;
				if (il2x_ws_set_has(sets[2], handle)) found |= IL2X_SOCKET_SELECT_ERROR;
			}
			events[i] = found;
			if (found != 0) ++*ready;
		}
	}

	if (memory != 0) free(memory);
	return result;
}

il2x_i32 il2x_socket_resolve(const char* host, il2x_socket_address* addresses, il2x_i32 capacity, il2x_i32* count)
{
	il2x_ws_addrinfo hints;
	il2x_ws_addrinfo* list = 0;
	il2x_ws_addrinfo* entry;
	int error;
	il2x_i32 result = il2x_ws_start();
	*count = 0;
	if (result != 0) return result;

	/* one entry per address: without a socket type there is one for every type */
	memset(&hints, 0, sizeof(hints));
	hints.socketType = IL2X_SOCKET_TYPE_STREAM;

	/* the result is the error code */
	/* the lookup waits for the network: a collection does not wait for this thread meanwhile */
	il2x_gc_blocking_enter();
	error = il2x_ws.resolve(host, 0, &hints, &list);
	il2x_gc_blocking_leave();
	if (error != 0) return (il2x_i32)error;

	for (entry = list; entry != 0 && *count < capacity; entry = entry->next)
	{
		if (entry->address != 0 && il2x_ws_from_native(entry->address, &addresses[*count]))
		{
			addresses[*count].port = 0;
			++*count;
		}
	}
	il2x_ws.freeResolved(list);
	return 0;
}

il2x_i32 il2x_socket_host_name(char* buffer, il2x_i32 capacity)
{
	il2x_i32 result = il2x_ws_start();
	if (capacity > 0) buffer[0] = 0;
	if (result != 0) return result;

	if (il2x_ws.hostName(buffer, (int)capacity) != 0) return il2x_ws_error();
	buffer[capacity - 1] = 0;
	return 0;
}

#elif defined(IL2X_SOCKET_POSIX)

/*
 * ==== POSIX systems ====
 *
 * il2x_platform.h asks for the declarations of POSIX.1-2001 when the compiler runs in strict ISO C mode.
 */
#include <sys/types.h>
#include <sys/socket.h>
#include <sys/time.h>
#include <sys/ioctl.h>
#include <netinet/in.h>
#include <netinet/tcp.h>
#include <netdb.h>
#include <unistd.h>
#include <fcntl.h>
#include <poll.h>
#include <errno.h>

/*
 * Writing to a connection the other side has closed raises a signal that ends the program unless told
 * otherwise: per call where the system has a flag for that (Linux), per socket where it has an option
 * (macOS, the BSDs). The option is not declared in strict ISO C mode.
 */
#if defined(MSG_NOSIGNAL)
#define IL2X_SOCKET_SEND_FLAGS MSG_NOSIGNAL
#else
#define IL2X_SOCKET_SEND_FLAGS 0
#if defined(__APPLE__) && !defined(SO_NOSIGPIPE)
#define SO_NOSIGPIPE 0x1022
#endif
#endif

/*
 * The multicast options of IPv4 are not part of POSIX, and macOS hides them in strict ISO C mode. They have
 * the numbers of BSD there.
 */
#if defined(__APPLE__) && !defined(IP_MULTICAST_IF)
#define IP_MULTICAST_IF 9
#define IP_MULTICAST_TTL 10
#define IP_MULTICAST_LOOP 11
#define IP_ADD_MEMBERSHIP 12
#define IP_DROP_MEMBERSHIP 13
#endif

/* the names of POSIX and the older ones */
#if !defined(IPV6_JOIN_GROUP) && defined(IPV6_ADD_MEMBERSHIP)
#define IPV6_JOIN_GROUP IPV6_ADD_MEMBERSHIP
#endif
#if !defined(IPV6_LEAVE_GROUP) && defined(IPV6_DROP_MEMBERSHIP)
#define IPV6_LEAVE_GROUP IPV6_DROP_MEMBERSHIP
#endif

typedef union il2x_posix_sockaddr
{
	struct sockaddr any;
	struct sockaddr_in v4;
	struct sockaddr_in6 v6;
	struct sockaddr_storage storage;
} il2x_posix_sockaddr;

/* Translates an error number of the system into an error code of this interface. Numbers can be the same, so no switch. */
static il2x_i32 il2x_socket_map_error(int error)
{
	if (error == 0) return 0;
	if (error == EINTR) return IL2X_SOCKET_ERROR_INTERRUPTED;
	if (error == EAGAIN) return IL2X_SOCKET_ERROR_WOULD_BLOCK;
#if defined(EWOULDBLOCK)
	if (error == EWOULDBLOCK) return IL2X_SOCKET_ERROR_WOULD_BLOCK;
#endif
	if (error == ECONNREFUSED) return IL2X_SOCKET_ERROR_CONNECTION_REFUSED;
	if (error == ECONNRESET) return IL2X_SOCKET_ERROR_CONNECTION_RESET;
	if (error == ECONNABORTED) return IL2X_SOCKET_ERROR_CONNECTION_ABORTED;
	if (error == ETIMEDOUT) return IL2X_SOCKET_ERROR_TIMED_OUT;
	if (error == EPIPE) return IL2X_SOCKET_ERROR_SHUTDOWN;
	if (error == ENOTCONN) return IL2X_SOCKET_ERROR_NOT_CONNECTED;
	if (error == EISCONN) return IL2X_SOCKET_ERROR_IS_CONNECTED;
	if (error == EADDRINUSE) return IL2X_SOCKET_ERROR_ADDRESS_IN_USE;
	if (error == EADDRNOTAVAIL) return IL2X_SOCKET_ERROR_ADDRESS_UNAVAILABLE;
	if (error == EAFNOSUPPORT) return IL2X_SOCKET_ERROR_FAMILY;
	if (error == EACCES) return IL2X_SOCKET_ERROR_ACCESS_DENIED;
	if (error == EFAULT) return IL2X_SOCKET_ERROR_FAULT;
	if (error == EINVAL) return IL2X_SOCKET_ERROR_INVALID_ARGUMENT;
	if (error == EMFILE || error == ENFILE) return IL2X_SOCKET_ERROR_TOO_MANY_SOCKETS;
	if (error == EINPROGRESS) return IL2X_SOCKET_ERROR_IN_PROGRESS;
	if (error == EALREADY) return IL2X_SOCKET_ERROR_ALREADY;
	if (error == ENOTSOCK) return IL2X_SOCKET_ERROR_NOT_SOCKET;
	if (error == EDESTADDRREQ) return IL2X_SOCKET_ERROR_DESTINATION;
	if (error == EMSGSIZE) return IL2X_SOCKET_ERROR_MESSAGE_SIZE;
	if (error == EPROTOTYPE) return IL2X_SOCKET_ERROR_PROTOCOL_TYPE;
	if (error == ENOPROTOOPT) return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
	if (error == EPROTONOSUPPORT) return IL2X_SOCKET_ERROR_PROTOCOL;
	if (error == EOPNOTSUPP) return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
#if defined(ENOTSUP)
	if (error == ENOTSUP) return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
#endif
#if defined(ESOCKTNOSUPPORT)
	if (error == ESOCKTNOSUPPORT) return IL2X_SOCKET_ERROR_SOCKET_TYPE;
#endif
	if (error == ENETDOWN) return IL2X_SOCKET_ERROR_NETWORK_DOWN;
	if (error == ENETUNREACH) return IL2X_SOCKET_ERROR_NETWORK_UNREACHABLE;
	if (error == ENETRESET) return IL2X_SOCKET_ERROR_NETWORK_RESET;
	if (error == ENOBUFS) return IL2X_SOCKET_ERROR_NO_BUFFERS;
	if (error == EHOSTUNREACH) return IL2X_SOCKET_ERROR_HOST_UNREACHABLE;
#if defined(EHOSTDOWN)
	if (error == EHOSTDOWN) return IL2X_SOCKET_ERROR_HOST_DOWN;
#endif

	/* a socket that was closed by another thread of the program */
	if (error == EBADF) return IL2X_SOCKET_ERROR_OPERATION_ABORTED;
#if defined(ECANCELED)
	if (error == ECANCELED) return IL2X_SOCKET_ERROR_OPERATION_ABORTED;
#endif
	return IL2X_SOCKET_ERROR_UNKNOWN;
}

static il2x_i32 il2x_socket_last_error(void)
{
	il2x_i32 error = il2x_socket_map_error(errno);
	return error != 0 ? error : IL2X_SOCKET_ERROR_UNKNOWN;
}

/*
 * The end of a call that waits (il2x_gc_blocking_enter before it). Every call of the system that can wait
 * is between the two: a collection does not wait for a thread that says it waits, and gives up after two
 * seconds on one that does not. Waiting out a collection calls into the system, and the caller is about to
 * read the error of its own call, so that is kept.
 */
static void il2x_posix_wait_end(void)
{
	int error = errno;
	il2x_gc_blocking_leave();
	errno = error;
}

/* Returns the length of the address of the system, or 0 for a family that is not supported. */
static socklen_t il2x_posix_to_native(const il2x_socket_address* address, il2x_posix_sockaddr* native)
{
	memset(native, 0, sizeof(*native));
	if (address->family == IL2X_SOCKET_FAMILY_IPV4)
	{
		native->v4.sin_family = AF_INET;
		il2x_socket_write_port(&native->v4.sin_port, address->port);
		memcpy(&native->v4.sin_addr, address->bytes, 4);
		return (socklen_t)sizeof(native->v4);
	}
	if (address->family == IL2X_SOCKET_FAMILY_IPV6)
	{
		native->v6.sin6_family = AF_INET6;
		il2x_socket_write_port(&native->v6.sin6_port, address->port);
		memcpy(&native->v6.sin6_addr, address->bytes, 16);
		native->v6.sin6_scope_id = address->scope;
		return (socklen_t)sizeof(native->v6);
	}
	return 0;
}

static il2x_bool il2x_posix_from_native(const struct sockaddr* native, il2x_socket_address* address)
{
	memset(address, 0, sizeof(*address));
	if (native->sa_family == AF_INET)
	{
		struct sockaddr_in v4;
		memcpy(&v4, native, sizeof(v4));
		address->family = IL2X_SOCKET_FAMILY_IPV4;
		address->port = il2x_socket_read_port(&v4.sin_port);
		memcpy(address->bytes, &v4.sin_addr, 4);
		return 1;
	}
	if (native->sa_family == AF_INET6)
	{
		struct sockaddr_in6 v6;
		memcpy(&v6, native, sizeof(v6));
		address->family = IL2X_SOCKET_FAMILY_IPV6;
		address->port = il2x_socket_read_port(&v6.sin6_port);
		memcpy(address->bytes, &v6.sin6_addr, 16);
		address->scope = (il2x_u32)v6.sin6_scope_id;
		return 1;
	}
	return 0;
}

/* What every socket of the program gets: it is not passed on to programs this one starts, and writing raises no signal. */
static void il2x_posix_prepare(int handle)
{
	int flags = fcntl(handle, F_GETFD);
	if (flags != -1) fcntl(handle, F_SETFD, flags | FD_CLOEXEC);
#if defined(SO_NOSIGPIPE)
	{
		int on = 1;
		setsockopt(handle, SOL_SOCKET, SO_NOSIGPIPE, &on, (socklen_t)sizeof(on));
	}
#endif
}

il2x_i32 il2x_socket_create(il2x_i32 family, il2x_i32 type, il2x_i32 protocol, il2x_native_int* socketHandle)
{
	int nativeFamily;
	int nativeType;
	int handle;
	*socketHandle = -1;

	if (family == IL2X_SOCKET_FAMILY_IPV4) nativeFamily = AF_INET;
	else if (family == IL2X_SOCKET_FAMILY_IPV6) nativeFamily = AF_INET6;
	else return IL2X_SOCKET_ERROR_FAMILY;

	if (type == IL2X_SOCKET_TYPE_STREAM) nativeType = SOCK_STREAM;
	else if (type == IL2X_SOCKET_TYPE_DATAGRAM) nativeType = SOCK_DGRAM;
	else return IL2X_SOCKET_ERROR_SOCKET_TYPE;

	/* the numbers of the protocols are those of the internet, the same everywhere */
	handle = socket(nativeFamily, nativeType, (int)protocol);
	if (handle < 0) return il2x_socket_last_error();

	il2x_posix_prepare(handle);
	*socketHandle = (il2x_native_int)handle;
	return 0;
}

il2x_i32 il2x_socket_close(il2x_native_int socketHandle)
{
	int handle = (int)socketHandle;

	/*
	 * Closing alone does not wake up a thread that waits for the socket. Ending both directions does: of a
	 * connection everywhere, and of a listening socket on Linux. It fails for sockets that are not
	 * connected, which does not matter.
	 */
	shutdown(handle, SHUT_RDWR);

	/* not repeated when a signal interrupts it: the handle is gone either way */
	if (close(handle) != 0 && errno != EINTR) return il2x_socket_last_error();
	return 0;
}

il2x_i32 il2x_socket_bind(il2x_native_int socketHandle, const il2x_socket_address* address)
{
	il2x_posix_sockaddr native;
	socklen_t length = il2x_posix_to_native(address, &native);
	if (length == 0) return IL2X_SOCKET_ERROR_FAMILY;
	return bind((int)socketHandle, &native.any, length) == 0 ? 0 : il2x_socket_last_error();
}

il2x_i32 il2x_socket_listen(il2x_native_int socketHandle, il2x_i32 backlog)
{
	return listen((int)socketHandle, (int)backlog) == 0 ? 0 : il2x_socket_last_error();
}

il2x_i32 il2x_socket_accept(il2x_native_int socketHandle, il2x_native_int* accepted, il2x_socket_address* remote)
{
	il2x_posix_sockaddr native;
	socklen_t length;
	int handle;
	*accepted = -1;

	/* signals interrupt waiting calls: the garbage collector stops threads with one */
	il2x_gc_blocking_enter();
	do
	{
		length = (socklen_t)sizeof(native);
		memset(&native, 0, sizeof(native));
		handle = accept((int)socketHandle, &native.any, &length);
	}
	while (handle < 0 && errno == EINTR);
	il2x_posix_wait_end();
	if (handle < 0) return il2x_socket_last_error();

	il2x_posix_prepare(handle);
	*accepted = (il2x_native_int)handle;
	il2x_posix_from_native(&native.any, remote);
	return 0;
}

il2x_i32 il2x_socket_connect(il2x_native_int socketHandle, const il2x_socket_address* address)
{
	il2x_posix_sockaddr native;
	int handle = (int)socketHandle;
	int connected;
	socklen_t length = il2x_posix_to_native(address, &native);
	if (length == 0) return IL2X_SOCKET_ERROR_FAMILY;

	/* a socket that blocks waits here until the connection is made or refused */
	il2x_gc_blocking_enter();
	connected = connect(handle, &native.any, length);
	il2x_posix_wait_end();
	if (connected == 0) return 0;

	if (errno == EINTR)
	{
		/* the connection is still being made: wait for its end and ask how it went */
		struct pollfd entry;
		int pending = 0;
		socklen_t pendingLength = (socklen_t)sizeof(pending);
		int count;
		il2x_gc_blocking_enter();
		do
		{
			entry.fd = handle;
			entry.events = POLLOUT;
			entry.revents = 0;
			count = poll(&entry, 1, -1);
		}
		while (count < 0 && errno == EINTR);
		il2x_posix_wait_end();
		if (count < 0) return il2x_socket_last_error();
		if (getsockopt(handle, SOL_SOCKET, SO_ERROR, &pending, &pendingLength) != 0) return il2x_socket_last_error();
		return il2x_socket_map_error(pending);
	}

	/* what Winsock reports for a socket that does not block */
	if (errno == EINPROGRESS) return IL2X_SOCKET_ERROR_WOULD_BLOCK;
	return il2x_socket_last_error();
}

il2x_i32 il2x_socket_send(il2x_native_int socketHandle, const void* buffer, il2x_i32 count, il2x_i32* sent)
{
	il2x_i32 total = 0;
	volatile const void* keep = buffer;
	*sent = 0;

	do
	{
		long step;
		il2x_gc_set_blocking_root((void*)keep);
		il2x_gc_blocking_enter();
		step = (long)send((int)socketHandle, (const char*)keep + total, (size_t)(count - total), IL2X_SOCKET_SEND_FLAGS);
		il2x_posix_wait_end();
		if (step < 0)
		{
			il2x_i32 error;
			if (errno == EINTR) continue;
			error = il2x_socket_last_error();

			/* a socket that does not block took a part of the data */
			if (error == IL2X_SOCKET_ERROR_WOULD_BLOCK && total != 0) break;
			*sent = total;
			return error;
		}
		total += (il2x_i32)step;
	}
	while (total < count);

	*sent = total;
	(void)keep;
	return 0;
}

/*
 * Receives once. A datagram that is longer than the buffer is cut by the system, which gives the part that
 * fits and says so in the flags of the message only (MSG_TRUNC); recv and recvfrom do not show them. Windows
 * fails such a call with WSAEMSGSIZE and .NET reports MessageSize on every system, so it is an error here.
 * A stream socket never sets the flag.
 */
static long il2x_posix_receive_message(int handle, void* buffer, size_t count, struct sockaddr* address, socklen_t* length, int* truncated)
{
	struct msghdr message;
	struct iovec part;
	long step;

	memset(&message, 0, sizeof(message));
	part.iov_base = buffer;
	part.iov_len = count;
	message.msg_iov = &part;
	message.msg_iovlen = 1;
	if (address != NULL)
	{
		message.msg_name = address;
		message.msg_namelen = *length;
	}

	step = (long)recvmsg(handle, &message, 0);
	if (step >= 0)
	{
		if (address != NULL) *length = message.msg_namelen;
		*truncated = (message.msg_flags & MSG_TRUNC) != 0;
	}
	return step;
}

il2x_i32 il2x_socket_receive(il2x_native_int socketHandle, void* buffer, il2x_i32 count, il2x_i32* received)
{
	long step;
	int truncated = 0;
	volatile void* keep = buffer;
	*received = 0;

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	do
	{
		step = il2x_posix_receive_message((int)socketHandle, (void*)keep, (size_t)count, NULL, NULL, &truncated);
	}
	while (step < 0 && errno == EINTR);
	il2x_posix_wait_end();
	(void)keep;
	if (step < 0) return il2x_socket_last_error();
	if (truncated) return IL2X_SOCKET_ERROR_MESSAGE_SIZE;

	*received = (il2x_i32)step;
	return 0;
}

il2x_i32 il2x_socket_send_to(il2x_native_int socketHandle, const void* buffer, il2x_i32 count, const il2x_socket_address* address, il2x_i32* sent)
{
	il2x_posix_sockaddr native;
	long step;
	volatile const void* keep = buffer;
	socklen_t length = il2x_posix_to_native(address, &native);
	*sent = 0;
	if (length == 0) return IL2X_SOCKET_ERROR_FAMILY;

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	do
	{
		step = (long)sendto((int)socketHandle, (const char*)keep, (size_t)count, IL2X_SOCKET_SEND_FLAGS, &native.any, length);
	}
	while (step < 0 && errno == EINTR);
	il2x_posix_wait_end();
	(void)keep;
	if (step < 0) return il2x_socket_last_error();

	*sent = (il2x_i32)step;
	return 0;
}

il2x_i32 il2x_socket_receive_from(il2x_native_int socketHandle, void* buffer, il2x_i32 count, il2x_i32* received, il2x_socket_address* remote)
{
	il2x_posix_sockaddr native;
	socklen_t length;
	long step;
	int truncated = 0;
	volatile void* keep = buffer;
	*received = 0;
	memset(remote, 0, sizeof(*remote));

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	do
	{
		length = (socklen_t)sizeof(native);
		memset(&native, 0, sizeof(native));
		step = il2x_posix_receive_message((int)socketHandle, (void*)keep, (size_t)count, &native.any, &length, &truncated);
	}
	while (step < 0 && errno == EINTR);
	il2x_posix_wait_end();
	(void)keep;
	if (step < 0) return il2x_socket_last_error();
	if (truncated) return IL2X_SOCKET_ERROR_MESSAGE_SIZE;

	*received = (il2x_i32)step;
	il2x_posix_from_native(&native.any, remote);
	return 0;
}

il2x_i32 il2x_socket_shutdown(il2x_native_int socketHandle, il2x_i32 how)
{
	int nativeHow = how == 0 ? SHUT_RD : (how == 1 ? SHUT_WR : SHUT_RDWR);
	return shutdown((int)socketHandle, nativeHow) == 0 ? 0 : il2x_socket_last_error();
}

il2x_i32 il2x_socket_local_address(il2x_native_int socketHandle, il2x_socket_address* address)
{
	il2x_posix_sockaddr native;
	socklen_t length = (socklen_t)sizeof(native);
	memset(&native, 0, sizeof(native));
	if (getsockname((int)socketHandle, &native.any, &length) != 0) return il2x_socket_last_error();
	return il2x_posix_from_native(&native.any, address) ? 0 : IL2X_SOCKET_ERROR_FAMILY;
}

il2x_i32 il2x_socket_remote_address(il2x_native_int socketHandle, il2x_socket_address* address)
{
	il2x_posix_sockaddr native;
	socklen_t length = (socklen_t)sizeof(native);
	memset(&native, 0, sizeof(native));
	if (getpeername((int)socketHandle, &native.any, &length) != 0) return il2x_socket_last_error();
	return il2x_posix_from_native(&native.any, address) ? 0 : IL2X_SOCKET_ERROR_FAMILY;
}

/* What an option is for the system: 0 when there is no such option here. */
#define IL2X_POSIX_OPTION_INT     1
#define IL2X_POSIX_OPTION_TIMEOUT 2 /* a struct timeval */
#define IL2X_POSIX_OPTION_ERROR   3 /* an error number */
#define IL2X_POSIX_OPTION_BYTE    4 /* an unsigned char: the multicast options of IPv4 on the systems that come from BSD */
#define IL2X_POSIX_OPTION_PATH_MTU 5 /* DontFragment where the system has IP_MTU_DISCOVER in its place */
#if !defined(IP_DONTFRAG) && defined(IP_MTU_DISCOVER) && defined(IP_PMTUDISC_DO) && defined(IP_PMTUDISC_DONT)
#define IL2X_POSIX_HAS_PATH_MTU 1
#endif

static int il2x_posix_option(il2x_i32 level, il2x_i32 name, int* nativeLevel, int* nativeName)
{
	if (level == IL2X_SOCKET_LEVEL_SOCKET)
	{
		*nativeLevel = SOL_SOCKET;
		switch (name)
		{
			case IL2X_SOCKET_OPTION_REUSE_ADDRESS: *nativeName = SO_REUSEADDR; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_KEEP_ALIVE: *nativeName = SO_KEEPALIVE; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_BROADCAST: *nativeName = SO_BROADCAST; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_SEND_BUFFER: *nativeName = SO_SNDBUF; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_RECEIVE_BUFFER: *nativeName = SO_RCVBUF; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_SEND_TIMEOUT: *nativeName = SO_SNDTIMEO; return IL2X_POSIX_OPTION_TIMEOUT;
			case IL2X_SOCKET_OPTION_RECEIVE_TIMEOUT: *nativeName = SO_RCVTIMEO; return IL2X_POSIX_OPTION_TIMEOUT;
			case IL2X_SOCKET_OPTION_ERROR: *nativeName = SO_ERROR; return IL2X_POSIX_OPTION_ERROR;
			case IL2X_SOCKET_OPTION_TYPE: *nativeName = SO_TYPE; return IL2X_POSIX_OPTION_INT;
			default: return 0;
		}
	}
	if (level == IL2X_SOCKET_LEVEL_TCP && name == IL2X_SOCKET_OPTION_TCP_NO_DELAY)
	{
		*nativeLevel = IPPROTO_TCP;
		*nativeName = TCP_NODELAY;
		return IL2X_POSIX_OPTION_INT;
	}
	if (level == IL2X_SOCKET_LEVEL_IPV6)
	{
		*nativeLevel = IPPROTO_IPV6;
		switch (name)
		{
			case IL2X_SOCKET_OPTION_IPV6_ONLY: *nativeName = IPV6_V6ONLY; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_TTL: *nativeName = IPV6_UNICAST_HOPS; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_MULTICAST_INTERFACE: *nativeName = IPV6_MULTICAST_IF; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_MULTICAST_TTL: *nativeName = IPV6_MULTICAST_HOPS; return IL2X_POSIX_OPTION_INT;
			case IL2X_SOCKET_OPTION_MULTICAST_LOOPBACK: *nativeName = IPV6_MULTICAST_LOOP; return IL2X_POSIX_OPTION_INT;
			default: return 0;
		}
	}
	if (level == IL2X_SOCKET_LEVEL_IP)
	{
		*nativeLevel = IPPROTO_IP;
		switch (name)
		{
#if defined(IP_TTL)
			case IL2X_SOCKET_OPTION_TTL: *nativeName = IP_TTL; return IL2X_POSIX_OPTION_INT;
#endif
#if defined(IP_MULTICAST_TTL)
			case IL2X_SOCKET_OPTION_MULTICAST_TTL: *nativeName = IP_MULTICAST_TTL; return IL2X_POSIX_OPTION_BYTE;
#endif
#if defined(IP_MULTICAST_LOOP)
			case IL2X_SOCKET_OPTION_MULTICAST_LOOPBACK: *nativeName = IP_MULTICAST_LOOP; return IL2X_POSIX_OPTION_BYTE;
#endif
#if defined(IP_DONTFRAG)
			case IL2X_SOCKET_OPTION_DONT_FRAGMENT: *nativeName = IP_DONTFRAG; return IL2X_POSIX_OPTION_INT;
#elif defined(IP_MTU_DISCOVER) && defined(IP_PMTUDISC_DO) && defined(IP_PMTUDISC_DONT)
			/* Linux has no option of that name: there a socket is told how to find the size a path takes */
			case IL2X_SOCKET_OPTION_DONT_FRAGMENT: *nativeName = IP_MTU_DISCOVER; return IL2X_POSIX_OPTION_PATH_MTU;
#endif
			default: return 0;
		}
	}
	return 0;
}

il2x_i32 il2x_socket_set_option(il2x_native_int socketHandle, il2x_i32 level, il2x_i32 name, il2x_i32 value)
{
	int nativeLevel = 0;
	int nativeName = 0;
	int kind = il2x_posix_option(level, name, &nativeLevel, &nativeName);
	int result;

	if (kind == IL2X_POSIX_OPTION_INT)
	{
		int nativeValue = (int)value;
#if defined(__APPLE__) && defined(IPV6_MULTICAST_IF)
		/*
		 * Interface 0 is "the one the system chooses" on Windows and Linux. macOS refuses the number, and a
		 * socket that was never given an interface has that choice already.
		 */
		if (nativeLevel == IPPROTO_IPV6 && nativeName == IPV6_MULTICAST_IF && nativeValue == 0) return 0;
#endif
		result = setsockopt((int)socketHandle, nativeLevel, nativeName, &nativeValue, (socklen_t)sizeof(nativeValue));
	}
#if defined(IL2X_POSIX_HAS_PATH_MTU)
	else if (kind == IL2X_POSIX_OPTION_PATH_MTU)
	{
		int nativeValue = value != 0 ? IP_PMTUDISC_DO : IP_PMTUDISC_DONT;
		result = setsockopt((int)socketHandle, nativeLevel, nativeName, &nativeValue, (socklen_t)sizeof(nativeValue));
	}
#endif
	else if (kind == IL2X_POSIX_OPTION_BYTE)
	{
		unsigned char nativeValue = (unsigned char)(value < 0 ? 0 : (value > 255 ? 255 : value));
		result = setsockopt((int)socketHandle, nativeLevel, nativeName, &nativeValue, (socklen_t)sizeof(nativeValue));
	}
	else if (kind == IL2X_POSIX_OPTION_TIMEOUT)
	{
		struct timeval timeout;
		timeout.tv_sec = value > 0 ? value / 1000 : 0;
		timeout.tv_usec = value > 0 ? (value % 1000) * 1000 : 0;
		result = setsockopt((int)socketHandle, nativeLevel, nativeName, &timeout, (socklen_t)sizeof(timeout));
	}
	else
	{
		/* unknown here, or read only */
		return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
	}
	return result == 0 ? 0 : il2x_socket_last_error();
}

il2x_i32 il2x_socket_get_option(il2x_native_int socketHandle, il2x_i32 level, il2x_i32 name, il2x_i32* value)
{
	int nativeLevel = 0;
	int nativeName = 0;
	int kind = il2x_posix_option(level, name, &nativeLevel, &nativeName);
	*value = 0;

	if (kind == IL2X_POSIX_OPTION_INT || kind == IL2X_POSIX_OPTION_ERROR)
	{
		int nativeValue = 0;
		socklen_t length = (socklen_t)sizeof(nativeValue);
		if (getsockopt((int)socketHandle, nativeLevel, nativeName, &nativeValue, &length) != 0) return il2x_socket_last_error();

		if (kind == IL2X_POSIX_OPTION_ERROR) *value = il2x_socket_map_error(nativeValue);
		else if (nativeName == SO_TYPE) *value = nativeValue == SOCK_STREAM ? IL2X_SOCKET_TYPE_STREAM : (nativeValue == SOCK_DGRAM ? IL2X_SOCKET_TYPE_DATAGRAM : 0);
		else *value = (il2x_i32)nativeValue;
		return 0;
	}
#if defined(IL2X_POSIX_HAS_PATH_MTU)
	if (kind == IL2X_POSIX_OPTION_PATH_MTU)
	{
		int nativeValue = 0;
		socklen_t length = (socklen_t)sizeof(nativeValue);
		if (getsockopt((int)socketHandle, nativeLevel, nativeName, &nativeValue, &length) != 0) return il2x_socket_last_error();
		*value = nativeValue == IP_PMTUDISC_DO;
		return 0;
	}
#endif
	if (kind == IL2X_POSIX_OPTION_BYTE)
	{
		/* some systems store one byte, others an int */
		union
		{
			int number;
			unsigned char byte;
		} nativeValue;
		socklen_t length = (socklen_t)sizeof(nativeValue);
		nativeValue.number = 0;
		if (getsockopt((int)socketHandle, nativeLevel, nativeName, &nativeValue, &length) != 0) return il2x_socket_last_error();
		*value = length == (socklen_t)sizeof(nativeValue.byte) ? (il2x_i32)nativeValue.byte : (il2x_i32)nativeValue.number;
		return 0;
	}
	if (kind == IL2X_POSIX_OPTION_TIMEOUT)
	{
		struct timeval timeout;
		socklen_t length = (socklen_t)sizeof(timeout);
		timeout.tv_sec = 0;
		timeout.tv_usec = 0;
		if (getsockopt((int)socketHandle, nativeLevel, nativeName, &timeout, &length) != 0) return il2x_socket_last_error();
		*value = (il2x_i32)(timeout.tv_sec * 1000 + timeout.tv_usec / 1000);
		return 0;
	}
	return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
}

il2x_i32 il2x_socket_set_multicast_interface(il2x_native_int socketHandle, const il2x_u8* address)
{
#if defined(IP_MULTICAST_IF)
	/* a struct in_addr: the address as it is on the network */
	struct in_addr native;
	memcpy(&native, address, 4);
	return setsockopt((int)socketHandle, IPPROTO_IP, IP_MULTICAST_IF, &native, (socklen_t)sizeof(native)) == 0 ? 0 : il2x_socket_last_error();
#else
	(void)socketHandle;
	(void)address;
	return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
#endif
}

il2x_i32 il2x_socket_set_membership(il2x_native_int socketHandle, const il2x_socket_address* group, const il2x_u8* interfaceAddress, il2x_u32 interfaceIndex, il2x_bool join)
{
	if (group->family == IL2X_SOCKET_FAMILY_IPV4)
	{
#if defined(IP_ADD_MEMBERSHIP) && defined(IP_DROP_MEMBERSHIP)
		/*
		 * struct ip_mreq, which strict ISO C mode hides on some systems: the address of the group and the
		 * one of the interface. An interface cannot be given by its index here; the system chooses then.
		 */
		struct in_addr request[2];
		memcpy(&request[0], group->bytes, 4);
		memset(&request[1], 0, sizeof(request[1]));
		if (interfaceAddress != 0) memcpy(&request[1], interfaceAddress, 4);
		/* an address that is no group (224.0.0.0 to 239.255.255.255): Linux calls that an invalid argument, Windows and so .NET an address that is not available */
		if ((group->bytes[0] & 0xF0) != 0xE0) return IL2X_SOCKET_ERROR_ADDRESS_UNAVAILABLE;
		return setsockopt((int)socketHandle, IPPROTO_IP, join ? IP_ADD_MEMBERSHIP : IP_DROP_MEMBERSHIP, request, (socklen_t)sizeof(request)) == 0 ? 0 : il2x_socket_last_error();
#else
		(void)socketHandle;
		(void)interfaceAddress;
		(void)join;
		return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
#endif
	}
	if (group->family == IL2X_SOCKET_FAMILY_IPV6)
	{
#if defined(IPV6_JOIN_GROUP) && defined(IPV6_LEAVE_GROUP)
		struct ipv6_mreq request;
		memset(&request, 0, sizeof(request));
		memcpy(&request.ipv6mr_multiaddr, group->bytes, 16);
		request.ipv6mr_interface = (unsigned int)interfaceIndex;
		return setsockopt((int)socketHandle, IPPROTO_IPV6, join ? IPV6_JOIN_GROUP : IPV6_LEAVE_GROUP, &request, (socklen_t)sizeof(request)) == 0 ? 0 : il2x_socket_last_error();
#else
		(void)socketHandle;
		(void)interfaceIndex;
		(void)join;
		return IL2X_SOCKET_ERROR_PROTOCOL_OPTION;
#endif
	}
	return IL2X_SOCKET_ERROR_FAMILY;
}

il2x_i32 il2x_socket_available(il2x_native_int socketHandle, il2x_i32* available)
{
#if defined(__APPLE__) && defined(SO_NREAD)
	/*
	 * macOS counts the address of the sender with every datagram that waits when it is asked with FIONREAD
	 * (30 for one datagram of 14 bytes). SO_NREAD is the data of the next datagram, or of the stream.
	 */
	int count = 0;
	socklen_t length = (socklen_t)sizeof(count);
	*available = 0;
	if (getsockopt((int)socketHandle, SOL_SOCKET, SO_NREAD, &count, &length) != 0) return il2x_socket_last_error();
	*available = (il2x_i32)count;
	return 0;
#elif defined(FIONREAD)
	int count = 0;
	*available = 0;
	if (ioctl((int)socketHandle, FIONREAD, &count) != 0) return il2x_socket_last_error();
	*available = (il2x_i32)count;
	return 0;
#else
	(void)socketHandle;
	*available = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
#endif
}

il2x_i32 il2x_socket_set_blocking(il2x_native_int socketHandle, il2x_bool blocking)
{
	int flags = fcntl((int)socketHandle, F_GETFL);
	if (flags == -1) return il2x_socket_last_error();
	flags = blocking ? (flags & ~O_NONBLOCK) : (flags | O_NONBLOCK);
	return fcntl((int)socketHandle, F_SETFL, flags) != -1 ? 0 : il2x_socket_last_error();
}

il2x_i32 il2x_socket_poll(il2x_native_int socketHandle, il2x_i32 microseconds, il2x_i32 mode, il2x_bool* ready)
{
	struct pollfd entry;
	int timeout = microseconds < 0 ? -1 : (int)(microseconds / 1000 + (microseconds % 1000 != 0 ? 1 : 0));
	int count;
	*ready = 0;

	/* a signal starts the wait over with the whole time */
	il2x_gc_blocking_enter();
	do
	{
		entry.fd = (int)socketHandle;
		entry.events = (short)(mode == IL2X_SOCKET_POLL_READ ? POLLIN : (mode == IL2X_SOCKET_POLL_WRITE ? POLLOUT : POLLPRI));
		entry.revents = 0;
		count = poll(&entry, 1, timeout);
	}
	while (count < 0 && errno == EINTR);
	il2x_posix_wait_end();
	if (count < 0) return il2x_socket_last_error();

	if (count > 0)
	{
		/* like select: a connection that ended is readable, one that failed has an error */
		if (mode == IL2X_SOCKET_POLL_READ) *ready = (il2x_bool)((entry.revents & (POLLIN | POLLHUP | POLLERR)) != 0);
		else if (mode == IL2X_SOCKET_POLL_WRITE) *ready = (il2x_bool)((entry.revents & POLLOUT) != 0 && (entry.revents & POLLERR) == 0);
		else *ready = (il2x_bool)((entry.revents & (POLLPRI | POLLERR)) != 0);
	}
	return 0;
}

il2x_i32 il2x_socket_select(const il2x_native_int* sockets, il2x_i32* events, il2x_i32 count, il2x_i32 milliseconds, il2x_i32* ready)
{
	struct pollfd fixedEntries[64];
	struct pollfd* entries = fixedEntries;
	il2x_i32 result = 0;
	il2x_i32 i;
	int selected;
	*ready = 0;
	if (count <= 0) return 0;

	if (count > 64)
	{
		entries = (struct pollfd*)malloc((size_t)count * sizeof(struct pollfd));
		if (entries == 0) return IL2X_SOCKET_ERROR_NO_BUFFERS;
	}

	selected = 0;
	for (i = 0; i < count; ++i)
	{
		/* an entry with a negative number is left out by the system */
		entries[i].fd = events[i] != 0 ? (int)sockets[i] : -1;
		entries[i].events = (short)(((events[i] & IL2X_SOCKET_SELECT_READ) != 0 ? POLLIN : 0) | ((events[i] & IL2X_SOCKET_SELECT_WRITE) != 0 ? POLLOUT : 0));
		entries[i].revents = 0;
		if (events[i] != 0) ++selected;
	}

	if (selected != 0)
	{
		/* a signal starts the wait over with the whole time */
		il2x_gc_blocking_enter();
		do
		{
			selected = poll(entries, (nfds_t)count, milliseconds < 0 ? -1 : (int)milliseconds);
		}
		while (selected < 0 && errno == EINTR);
		il2x_posix_wait_end();
	}

	if (selected < 0)
	{
		result = il2x_socket_last_error();
		for (i = 0; i < count; ++i) events[i] = 0;
	}
	else
	{
		for (i = 0; i < count; ++i)
		{
			il2x_i32 wanted = events[i];
			short got = entries[i].revents;
			il2x_i32 found = 0;
			if (wanted != 0 && got != 0)
			{
				/* a connection that has ended can be read: the read finds the end */
				if ((wanted & IL2X_SOCKET_SELECT_READ) != 0 && (got & (POLLIN | POLLHUP)) != 0) found |= IL2X_SOCKET_SELECT_READ;
				if ((wanted & IL2X_SOCKET_SELECT_WRITE) != 0 && (got & POLLOUT) != 0) found |= IL2X_SOCKET_SELECT_WRITE;
				if ((got & (POLLERR | POLLNVAL)) != 0) found |= IL2X_SOCKET_SELECT_ERROR;
				if ((wanted & IL2X_SOCKET_SELECT_WRITE) != 0 && (got & POLLHUP) != 0) found |= IL2X_SOCKET_SELECT_ERROR;
			}
			events[i] = found;
			if (found != 0) ++*ready;
		}
	}

	if (entries != fixedEntries) free(entries);
	return result;
}

il2x_i32 il2x_socket_resolve(const char* host, il2x_socket_address* addresses, il2x_i32 capacity, il2x_i32* count)
{
	struct addrinfo hints;
	struct addrinfo* list = 0;
	struct addrinfo* entry;
	int error;
	*count = 0;

	/* one entry per address: without a socket type there is one for every type */
	memset(&hints, 0, sizeof(hints));
	hints.ai_family = AF_UNSPEC;
	hints.ai_socktype = SOCK_STREAM;

	/* the lookup waits for the network */
	il2x_gc_blocking_enter();
	error = getaddrinfo(host, 0, &hints, &list);
	il2x_posix_wait_end();
	if (error != 0)
	{
		if (error == EAI_AGAIN) return IL2X_SOCKET_ERROR_TRY_AGAIN;
		if (error == EAI_FAIL) return IL2X_SOCKET_ERROR_NO_RECOVERY;
#if defined(EAI_NODATA)
		if (error == EAI_NODATA) return IL2X_SOCKET_ERROR_NO_DATA;
#endif
		return IL2X_SOCKET_ERROR_HOST_NOT_FOUND;
	}

	for (entry = list; entry != 0 && *count < capacity; entry = entry->ai_next)
	{
		if (entry->ai_addr != 0 && il2x_posix_from_native(entry->ai_addr, &addresses[*count]))
		{
			addresses[*count].port = 0;
			++*count;
		}
	}
	freeaddrinfo(list);
	return 0;
}

il2x_i32 il2x_socket_host_name(char* buffer, il2x_i32 capacity)
{
	if (capacity <= 0) return IL2X_SOCKET_ERROR_INVALID_ARGUMENT;
	buffer[0] = 0;
	if (gethostname(buffer, (size_t)capacity) != 0) return il2x_socket_last_error();
	buffer[capacity - 1] = 0;
	return 0;
}

#else

/*
 * ==== no network ====
 */

il2x_i32 il2x_socket_create(il2x_i32 family, il2x_i32 type, il2x_i32 protocol, il2x_native_int* socket)
{
	(void)family;
	(void)type;
	(void)protocol;
	(void)il2x_socket_write_port;
	(void)il2x_socket_read_port;
	*socket = -1;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_close(il2x_native_int socket)
{
	(void)socket;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_bind(il2x_native_int socket, const il2x_socket_address* address)
{
	(void)socket;
	(void)address;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_listen(il2x_native_int socket, il2x_i32 backlog)
{
	(void)socket;
	(void)backlog;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_accept(il2x_native_int socket, il2x_native_int* accepted, il2x_socket_address* remote)
{
	(void)socket;
	(void)remote;
	*accepted = -1;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_connect(il2x_native_int socket, const il2x_socket_address* address)
{
	(void)socket;
	(void)address;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_send(il2x_native_int socket, const void* buffer, il2x_i32 count, il2x_i32* sent)
{
	(void)socket;
	(void)buffer;
	(void)count;
	*sent = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_receive(il2x_native_int socket, void* buffer, il2x_i32 count, il2x_i32* received)
{
	(void)socket;
	(void)buffer;
	(void)count;
	*received = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_send_to(il2x_native_int socket, const void* buffer, il2x_i32 count, const il2x_socket_address* address, il2x_i32* sent)
{
	(void)socket;
	(void)buffer;
	(void)count;
	(void)address;
	*sent = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_receive_from(il2x_native_int socket, void* buffer, il2x_i32 count, il2x_i32* received, il2x_socket_address* remote)
{
	(void)socket;
	(void)buffer;
	(void)count;
	*received = 0;
	memset(remote, 0, sizeof(*remote));
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_shutdown(il2x_native_int socket, il2x_i32 how)
{
	(void)socket;
	(void)how;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_set_multicast_interface(il2x_native_int socket, const il2x_u8* address)
{
	(void)socket;
	(void)address;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_set_membership(il2x_native_int socket, const il2x_socket_address* group, const il2x_u8* interfaceAddress, il2x_u32 interfaceIndex, il2x_bool join)
{
	(void)socket;
	(void)group;
	(void)interfaceAddress;
	(void)interfaceIndex;
	(void)join;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_local_address(il2x_native_int socket, il2x_socket_address* address)
{
	(void)socket;
	memset(address, 0, sizeof(*address));
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_remote_address(il2x_native_int socket, il2x_socket_address* address)
{
	(void)socket;
	memset(address, 0, sizeof(*address));
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_set_option(il2x_native_int socket, il2x_i32 level, il2x_i32 name, il2x_i32 value)
{
	(void)socket;
	(void)level;
	(void)name;
	(void)value;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_get_option(il2x_native_int socket, il2x_i32 level, il2x_i32 name, il2x_i32* value)
{
	(void)socket;
	(void)level;
	(void)name;
	*value = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_available(il2x_native_int socket, il2x_i32* available)
{
	(void)socket;
	*available = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_set_blocking(il2x_native_int socket, il2x_bool blocking)
{
	(void)socket;
	(void)blocking;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_poll(il2x_native_int socket, il2x_i32 microseconds, il2x_i32 mode, il2x_bool* ready)
{
	(void)socket;
	(void)microseconds;
	(void)mode;
	*ready = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_select(const il2x_native_int* sockets, il2x_i32* events, il2x_i32 count, il2x_i32 milliseconds, il2x_i32* ready)
{
	(void)sockets;
	(void)events;
	(void)count;
	(void)milliseconds;
	*ready = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_resolve(const char* host, il2x_socket_address* addresses, il2x_i32 capacity, il2x_i32* count)
{
	(void)host;
	(void)addresses;
	(void)capacity;
	*count = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_socket_host_name(char* buffer, il2x_i32 capacity)
{
	if (capacity > 0) buffer[0] = 0;
	return IL2X_SOCKET_ERROR_NOT_SUPPORTED;
}

#endif
