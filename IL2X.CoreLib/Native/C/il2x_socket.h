/*
 * IL2X network sockets (System.Net.Sockets.Socket and System.Net.Dns). Only linked into programs that use them.
 *
 * C89 has no network, so il2x_socket.c talks to the operating system:
 *
 *   Windows        Winsock 2 (ws2_32.dll), loaded when the first socket function is called
 *   POSIX systems  the BSD socket functions
 *   anything else  every function returns IL2X_SOCKET_ERROR_NOT_SUPPORTED. Platforms with a network add
 *                  their own block to il2x_socket.c.
 *
 * The numbers of this interface are those of .NET, which are the ones of Winsock: address families, socket
 * types, protocols, option levels and names, and the error codes (System.Net.Sockets.SocketError). On other
 * systems il2x_socket.c translates them. Every function that can fail returns 0 or one of the error codes.
 *
 * All functions may be called by several threads at the same time, also for the same socket.
 */
#ifndef IL2X_SOCKET_H
#define IL2X_SOCKET_H

#include "il2x_platform.h"

/* Values of System.Net.Sockets.AddressFamily. */
#define IL2X_SOCKET_FAMILY_IPV4 2
#define IL2X_SOCKET_FAMILY_IPV6 23

/* Values of System.Net.Sockets.SocketType. */
#define IL2X_SOCKET_TYPE_STREAM   1
#define IL2X_SOCKET_TYPE_DATAGRAM 2

/* Values of System.Net.Sockets.SocketError the runtime itself produces; others come from the system. */
#define IL2X_SOCKET_ERROR_UNKNOWN            (-1)
#define IL2X_SOCKET_ERROR_OPERATION_ABORTED  995
#define IL2X_SOCKET_ERROR_INTERRUPTED        10004
#define IL2X_SOCKET_ERROR_ACCESS_DENIED      10013
#define IL2X_SOCKET_ERROR_FAULT              10014
#define IL2X_SOCKET_ERROR_INVALID_ARGUMENT   10022
#define IL2X_SOCKET_ERROR_TOO_MANY_SOCKETS   10024
#define IL2X_SOCKET_ERROR_WOULD_BLOCK        10035
#define IL2X_SOCKET_ERROR_IN_PROGRESS        10036
#define IL2X_SOCKET_ERROR_ALREADY            10037
#define IL2X_SOCKET_ERROR_NOT_SOCKET         10038
#define IL2X_SOCKET_ERROR_DESTINATION        10039
#define IL2X_SOCKET_ERROR_MESSAGE_SIZE       10040
#define IL2X_SOCKET_ERROR_PROTOCOL_TYPE      10041
#define IL2X_SOCKET_ERROR_PROTOCOL_OPTION    10042
#define IL2X_SOCKET_ERROR_PROTOCOL           10043
#define IL2X_SOCKET_ERROR_SOCKET_TYPE        10044
#define IL2X_SOCKET_ERROR_NOT_SUPPORTED      10045
#define IL2X_SOCKET_ERROR_FAMILY             10047
#define IL2X_SOCKET_ERROR_ADDRESS_IN_USE     10048
#define IL2X_SOCKET_ERROR_ADDRESS_UNAVAILABLE 10049
#define IL2X_SOCKET_ERROR_NETWORK_DOWN       10050
#define IL2X_SOCKET_ERROR_NETWORK_UNREACHABLE 10051
#define IL2X_SOCKET_ERROR_NETWORK_RESET      10052
#define IL2X_SOCKET_ERROR_CONNECTION_ABORTED 10053
#define IL2X_SOCKET_ERROR_CONNECTION_RESET   10054
#define IL2X_SOCKET_ERROR_NO_BUFFERS         10055
#define IL2X_SOCKET_ERROR_IS_CONNECTED       10056
#define IL2X_SOCKET_ERROR_NOT_CONNECTED      10057
#define IL2X_SOCKET_ERROR_SHUTDOWN           10058
#define IL2X_SOCKET_ERROR_TIMED_OUT          10060
#define IL2X_SOCKET_ERROR_CONNECTION_REFUSED 10061
#define IL2X_SOCKET_ERROR_HOST_DOWN          10064
#define IL2X_SOCKET_ERROR_HOST_UNREACHABLE   10065
#define IL2X_SOCKET_ERROR_HOST_NOT_FOUND     11001
#define IL2X_SOCKET_ERROR_TRY_AGAIN          11002
#define IL2X_SOCKET_ERROR_NO_RECOVERY        11003
#define IL2X_SOCKET_ERROR_NO_DATA            11004

/* Values of System.Net.Sockets.SocketOptionLevel and SocketOptionName of the options that are supported. */
#define IL2X_SOCKET_LEVEL_SOCKET 0xFFFF
#define IL2X_SOCKET_LEVEL_IP     0
#define IL2X_SOCKET_LEVEL_TCP    6
#define IL2X_SOCKET_LEVEL_IPV6   41

#define IL2X_SOCKET_OPTION_REUSE_ADDRESS   0x0004
#define IL2X_SOCKET_OPTION_KEEP_ALIVE      0x0008
#define IL2X_SOCKET_OPTION_BROADCAST       0x0020
#define IL2X_SOCKET_OPTION_SEND_BUFFER     0x1001
#define IL2X_SOCKET_OPTION_RECEIVE_BUFFER  0x1002
#define IL2X_SOCKET_OPTION_SEND_TIMEOUT    0x1005 /* milliseconds, 0 for none */
#define IL2X_SOCKET_OPTION_RECEIVE_TIMEOUT 0x1006 /* milliseconds, 0 for none */
#define IL2X_SOCKET_OPTION_ERROR           0x1007 /* read only: the pending error as an error code of this interface */
#define IL2X_SOCKET_OPTION_TYPE            0x1008 /* read only */
#define IL2X_SOCKET_OPTION_EXCLUSIVE       (-5)   /* Windows only */
#define IL2X_SOCKET_OPTION_TCP_NO_DELAY    1
#define IL2X_SOCKET_OPTION_IPV6_ONLY       27

/* Options of IL2X_SOCKET_LEVEL_IP and, but for the last one, of IL2X_SOCKET_LEVEL_IPV6. */
#define IL2X_SOCKET_OPTION_TTL                 4  /* how many routers a packet passes */
#define IL2X_SOCKET_OPTION_MULTICAST_INTERFACE 9  /* IL2X_SOCKET_LEVEL_IPV6 only: the index of the interface. For IPv4 see il2x_socket_set_multicast_interface. */
#define IL2X_SOCKET_OPTION_MULTICAST_TTL       10
#define IL2X_SOCKET_OPTION_MULTICAST_LOOPBACK  11 /* whether this machine receives the multicast packets it sends */
#define IL2X_SOCKET_OPTION_DONT_FRAGMENT       14 /* IL2X_SOCKET_LEVEL_IP only; not on every system */

/* What il2x_socket_poll waits for: the values of System.Net.Sockets.SelectMode. */
#define IL2X_SOCKET_POLL_READ  0
#define IL2X_SOCKET_POLL_WRITE 1
#define IL2X_SOCKET_POLL_ERROR 2

/*
 * An address of the internet protocol with a port. bytes holds the address in network order: 4 bytes for
 * IL2X_SOCKET_FAMILY_IPV4, 16 for IL2X_SOCKET_FAMILY_IPV6. scope is the scope id of an IPv6 address.
 * The core library has the same struct (System.Net.Sockets.SocketAddressNative).
 */
typedef struct il2x_socket_address
{
	il2x_i32 family;
	il2x_i32 port;
	il2x_u32 scope;
	il2x_u8 bytes[16];
} il2x_socket_address;

/* Creates a socket and stores its handle. A handle is never -1. */
il2x_i32 il2x_socket_create(il2x_i32 family, il2x_i32 type, il2x_i32 protocol, il2x_native_int* socket);

/*
 * Closes a socket. Threads that wait in a function of this file for the socket are woken up where the system
 * can do that; their call returns an error.
 */
il2x_i32 il2x_socket_close(il2x_native_int socket);

il2x_i32 il2x_socket_bind(il2x_native_int socket, const il2x_socket_address* address);
il2x_i32 il2x_socket_listen(il2x_native_int socket, il2x_i32 backlog);

/* Waits for a connection. Stores the socket of the connection and the address it comes from. */
il2x_i32 il2x_socket_accept(il2x_native_int socket, il2x_native_int* accepted, il2x_socket_address* remote);

il2x_i32 il2x_socket_connect(il2x_native_int socket, const il2x_socket_address* address);

/*
 * Sends count bytes and stores how many were sent. A socket that blocks sends all of them unless an error
 * occurs; one that does not block sends what the system takes at once.
 */
il2x_i32 il2x_socket_send(il2x_native_int socket, const void* buffer, il2x_i32 count, il2x_i32* sent);

/* Receives up to count bytes and stores how many were received: 0 when the other side has closed the connection. */
il2x_i32 il2x_socket_receive(il2x_native_int socket, void* buffer, il2x_i32 count, il2x_i32* received);

/*
 * Sends count bytes as one datagram to an address and stores how many were sent. For sockets of
 * IL2X_SOCKET_TYPE_DATAGRAM.
 */
il2x_i32 il2x_socket_send_to(il2x_native_int socket, const void* buffer, il2x_i32 count, const il2x_socket_address* address, il2x_i32* sent);

/*
 * Receives one datagram of up to count bytes. Stores how many bytes were received and where they came from.
 * Of a datagram that is longer than count bytes the rest is lost; Windows reports IL2X_SOCKET_ERROR_MESSAGE_SIZE
 * then, other systems nothing.
 */
il2x_i32 il2x_socket_receive_from(il2x_native_int socket, void* buffer, il2x_i32 count, il2x_i32* received, il2x_socket_address* remote);

/* Ends receiving (0), sending (1) or both (2): the values of System.Net.Sockets.SocketShutdown. */
il2x_i32 il2x_socket_shutdown(il2x_native_int socket, il2x_i32 how);

/* The address the socket is bound to, and the one it is connected to. */
il2x_i32 il2x_socket_local_address(il2x_native_int socket, il2x_socket_address* address);
il2x_i32 il2x_socket_remote_address(il2x_native_int socket, il2x_socket_address* address);

/* Options with an integer value. Options that are not listed above are IL2X_SOCKET_ERROR_PROTOCOL_OPTION. */
il2x_i32 il2x_socket_set_option(il2x_native_int socket, il2x_i32 level, il2x_i32 name, il2x_i32 value);
il2x_i32 il2x_socket_get_option(il2x_native_int socket, il2x_i32 level, il2x_i32 name, il2x_i32* value);

/* The interface the multicast datagrams of an IPv4 socket are sent from: the 4 bytes of its address (zeros: the choice of the system). */
il2x_i32 il2x_socket_set_multicast_interface(il2x_native_int socket, const il2x_u8* address);

/*
 * Joins a multicast group, or leaves it. For a group of IPv4, interfaceAddress has the 4 bytes of the address
 * of the interface to receive on, or is null for the choice of the system; for a group of IPv6,
 * interfaceIndex is the index of the interface, or 0.
 */
il2x_i32 il2x_socket_set_membership(il2x_native_int socket, const il2x_socket_address* group, const il2x_u8* interfaceAddress, il2x_u32 interfaceIndex, il2x_bool join);

/* Stores the number of bytes that can be received without waiting. */
il2x_i32 il2x_socket_available(il2x_native_int socket, il2x_i32* available);

/* Whether the functions wait (the state of a new socket) or return IL2X_SOCKET_ERROR_WOULD_BLOCK instead. */
il2x_i32 il2x_socket_set_blocking(il2x_native_int socket, il2x_bool blocking);

/*
 * Waits up to the given number of microseconds (without limit when it is negative) for the socket to become
 * readable, writable or to have an error, as selected by an IL2X_SOCKET_POLL value. Stores whether it did.
 */
il2x_i32 il2x_socket_poll(il2x_native_int socket, il2x_i32 microseconds, il2x_i32 mode, il2x_bool* ready);

/* What il2x_socket_select waits for and reports, per socket. */
#define IL2X_SOCKET_SELECT_READ  1
#define IL2X_SOCKET_SELECT_WRITE 2
#define IL2X_SOCKET_SELECT_ERROR 4

/*
 * Waits up to the given number of milliseconds (without limit when it is negative) until one of count sockets
 * is ready. events[i] says what to wait for with sockets[i] (IL2X_SOCKET_SELECT_READ, IL2X_SOCKET_SELECT_WRITE
 * or both; 0 leaves the socket out) and receives what the socket is ready for: those values, and
 * IL2X_SOCKET_SELECT_ERROR for a socket with an error (a connection that could not be made or has broken).
 * Stores how many sockets are ready for something. Without a socket to wait for the function returns at once.
 *
 * This is what asynchronous socket operations are built on (System.Net.Sockets.SocketAsyncEngine).
 */
il2x_i32 il2x_socket_select(const il2x_native_int* sockets, il2x_i32* events, il2x_i32 count, il2x_i32 milliseconds, il2x_i32* ready);

/*
 * Looks up the addresses of a host name (zero terminated, ASCII). Stores up to capacity addresses, with
 * port 0, and how many were stored.
 */
il2x_i32 il2x_socket_resolve(const char* host, il2x_socket_address* addresses, il2x_i32 capacity, il2x_i32* count);

/* Stores the name of this machine, zero terminated. */
il2x_i32 il2x_socket_host_name(char* buffer, il2x_i32 capacity);

#endif
