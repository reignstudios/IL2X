/*
 * IL2X network interfaces (System.Net.NetworkInformation.NetworkInterface). Only linked into programs that
 * use them.
 *
 * C89 knows nothing about the network, so il2x_netif.c asks the operating system:
 *
 *   Windows        GetAdaptersAddresses (iphlpapi.dll), loaded when the list is first asked for
 *   POSIX systems  getifaddrs, which is not part of POSIX but there on Linux, Android, macOS and the BSDs.
 *                  The servers of the domain name system come from /etc/resolv.conf. Gateways, the kind of
 *                  an interface, its speed and its hardware address are only known on Linux (/proc and /sys).
 *   anything else  il2x_netif_open returns IL2X_NETIF_ERROR_NOT_SUPPORTED. Also with IL2X_NO_NETIF defined.
 *
 * A program takes a list, reads its interfaces by their number and gives the list back. Every function that
 * can fail returns 0, one of the errors below or the error code of the system.
 */
#ifndef IL2X_NETIF_H
#define IL2X_NETIF_H

#include "il2x_platform.h"
#include "il2x_socket.h"

#define IL2X_NETIF_ERROR_NOT_SUPPORTED (-1)
#define IL2X_NETIF_ERROR_MEMORY        (-2)
#define IL2X_NETIF_ERROR_ARGUMENT      (-3)

/* il2x_netif_info.flags */
#define IL2X_NETIF_FLAG_MULTICAST    1 /* multicast packets can be sent and received */
#define IL2X_NETIF_FLAG_RECEIVE_ONLY 2
#define IL2X_NETIF_FLAG_IPV4         4 /* the interface has IPv4 */
#define IL2X_NETIF_FLAG_IPV6         8

/* The texts of an interface, for il2x_netif_text. */
#define IL2X_NETIF_TEXT_ID          0 /* what the system knows the interface by */
#define IL2X_NETIF_TEXT_NAME        1 /* the name for people */
#define IL2X_NETIF_TEXT_DESCRIPTION 2
#define IL2X_NETIF_TEXT_DNS_SUFFIX  3

/* The addresses of an interface, for il2x_netif_address. */
#define IL2X_NETIF_ADDRESS_UNICAST 0 /* the addresses of the interface itself */
#define IL2X_NETIF_ADDRESS_DNS     1 /* the servers of the domain name system */
#define IL2X_NETIF_ADDRESS_GATEWAY 2

/* The core library has the same struct (System.Net.NetworkInformation.NetworkInterfaceNative). */
typedef struct il2x_netif_info
{
	il2x_i32 index;          /* the number of the interface for IPv4, 0 without one */
	il2x_i32 index6;         /* and for IPv6 */
	il2x_i32 type;           /* a value of System.Net.NetworkInformation.NetworkInterfaceType; 1 when not known */
	il2x_i32 status;         /* a value of System.Net.NetworkInformation.OperationalStatus */
	il2x_i32 flags;          /* IL2X_NETIF_FLAG values */
	il2x_i32 mtu;            /* the longest packet in bytes, -1 when not known */
	il2x_i64 speed;          /* bits per second, -1 when not known */
	il2x_i32 physicalLength; /* how many bytes the hardware address has: 0 to 8 */
	il2x_u8 physical[8];
	il2x_i32 unicastCount;
	il2x_i32 dnsCount;
	il2x_i32 gatewayCount;
} il2x_netif_info;

/* Takes a list of the network interfaces of this machine as they are now. Stores the list and how many it has. */
il2x_i32 il2x_netif_open(il2x_native_int* list, il2x_i32* count);

/* Gives a list back. */
void il2x_netif_close(il2x_native_int list);

/* Stores what is known about the interface with a number from 0. */
il2x_i32 il2x_netif_get(il2x_native_int list, il2x_i32 number, il2x_netif_info* info);

/*
 * Stores a text of an interface as UTF-16, without an end mark, and returns its length: at most capacity
 * characters, 0 for a text that is not there.
 */
il2x_i32 il2x_netif_text(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_char* buffer, il2x_i32 capacity);

/*
 * Stores one of the addresses of an interface (with port 0) and, for an address of the interface itself, how
 * many bits of it are the network (0 for the others).
 */
il2x_i32 il2x_netif_address(il2x_native_int list, il2x_i32 number, il2x_i32 kind, il2x_i32 which, il2x_socket_address* address, il2x_i32* prefixLength);

#endif
