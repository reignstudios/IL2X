using System.Runtime.InteropServices;
using IL2X;

namespace System.Net.Sockets
{
	/// <summary>
	/// An address with a port the way il2x_socket.h passes it (il2x_socket_address): the bytes of the address
	/// in network order, 4 of them for IPv4 and 16 for IPv6, in four fields because the core library avoids
	/// fixed size buffers.
	/// </summary>
	[StructLayout(LayoutKind.Sequential)]
	internal unsafe struct SocketAddressNative
	{
		internal int Family;
		internal int Port;
		internal uint Scope;
		internal uint Bytes0;
		internal uint Bytes1;
		internal uint Bytes2;
		internal uint Bytes3;

		internal static SocketAddressNative Create(IPAddress address, int port)
		{
			SocketAddressNative native = default;
			native.Family = (int)address.AddressFamily;
			native.Port = port;
			native.Scope = address.AddressFamily == AddressFamily.InterNetworkV6 ? (uint)address.ScopeId : 0;
			address.WriteBytes((byte*)&native.Bytes0);
			return native;
		}

		internal static IPAddress ToAddress(SocketAddressNative* native)
		{
			if (native->Family == (int)AddressFamily.InterNetworkV6) return new IPAddress((byte*)&native->Bytes0, 16, native->Scope);
			return new IPAddress((byte*)&native->Bytes0, 4, 0);
		}

		internal static IPEndPoint ToEndPoint(SocketAddressNative* native) => new IPEndPoint(ToAddress(native), native->Port);
	}

	/// <summary>
	/// The functions of the C runtime behind sockets (il2x_socket.c). Every function that can fail returns 0
	/// or a value of <see cref="SocketError"/>.
	/// </summary>
	internal static unsafe class SocketNative
	{
		/// <summary>The handle of a socket that is closed, or was never created.</summary>
		internal const nint InvalidHandle = -1;

		[NativeExtern(NativeTarget.C, "il2x_socket_create", Header = "il2x_socket.h")]
		internal static extern int Create(int family, int type, int protocol, nint* socket);

		[NativeExtern(NativeTarget.C, "il2x_socket_close", Header = "il2x_socket.h")]
		internal static extern int Close(nint socket);

		[NativeExtern(NativeTarget.C, "il2x_socket_bind", Header = "il2x_socket.h")]
		internal static extern int Bind(nint socket, SocketAddressNative* address);

		[NativeExtern(NativeTarget.C, "il2x_socket_listen", Header = "il2x_socket.h")]
		internal static extern int Listen(nint socket, int backlog);

		[NativeExtern(NativeTarget.C, "il2x_socket_accept", Header = "il2x_socket.h")]
		internal static extern int Accept(nint socket, nint* accepted, SocketAddressNative* remote);

		[NativeExtern(NativeTarget.C, "il2x_socket_connect", Header = "il2x_socket.h")]
		internal static extern int Connect(nint socket, SocketAddressNative* address);

		[NativeExtern(NativeTarget.C, "il2x_socket_send", Header = "il2x_socket.h")]
		internal static extern int Send(nint socket, byte* buffer, int count, int* sent);

		[NativeExtern(NativeTarget.C, "il2x_socket_receive", Header = "il2x_socket.h")]
		internal static extern int Receive(nint socket, byte* buffer, int count, int* received);

		[NativeExtern(NativeTarget.C, "il2x_socket_send_to", Header = "il2x_socket.h")]
		internal static extern int SendTo(nint socket, byte* buffer, int count, SocketAddressNative* address, int* sent);

		[NativeExtern(NativeTarget.C, "il2x_socket_receive_from", Header = "il2x_socket.h")]
		internal static extern int ReceiveFrom(nint socket, byte* buffer, int count, int* received, SocketAddressNative* remote);

		/// <summary>The interface of the multicast datagrams of an IPv4 socket: the 4 bytes of its address.</summary>
		[NativeExtern(NativeTarget.C, "il2x_socket_set_multicast_interface", Header = "il2x_socket.h")]
		internal static extern int SetMulticastInterface(nint socket, byte* address);

		/// <summary>Joins or leaves a multicast group, on the interface with an address (IPv4, 4 bytes or null) or an index (IPv6).</summary>
		[NativeExtern(NativeTarget.C, "il2x_socket_set_membership", Header = "il2x_socket.h")]
		internal static extern int SetMembership(nint socket, SocketAddressNative* group, byte* interfaceAddress, uint interfaceIndex, bool join);

		[NativeExtern(NativeTarget.C, "il2x_socket_shutdown", Header = "il2x_socket.h")]
		internal static extern int Shutdown(nint socket, int how);

		[NativeExtern(NativeTarget.C, "il2x_socket_local_address", Header = "il2x_socket.h")]
		internal static extern int LocalAddress(nint socket, SocketAddressNative* address);

		[NativeExtern(NativeTarget.C, "il2x_socket_remote_address", Header = "il2x_socket.h")]
		internal static extern int RemoteAddress(nint socket, SocketAddressNative* address);

		[NativeExtern(NativeTarget.C, "il2x_socket_set_option", Header = "il2x_socket.h")]
		internal static extern int SetOption(nint socket, int level, int name, int value);

		[NativeExtern(NativeTarget.C, "il2x_socket_get_option", Header = "il2x_socket.h")]
		internal static extern int GetOption(nint socket, int level, int name, int* value);

		[NativeExtern(NativeTarget.C, "il2x_socket_available", Header = "il2x_socket.h")]
		internal static extern int Available(nint socket, int* available);

		[NativeExtern(NativeTarget.C, "il2x_socket_set_blocking", Header = "il2x_socket.h")]
		internal static extern int SetBlocking(nint socket, bool blocking);

		[NativeExtern(NativeTarget.C, "il2x_socket_poll", Header = "il2x_socket.h")]
		internal static extern int Poll(nint socket, int microseconds, int mode, bool* ready);

		/// <summary>Waits for several sockets; events holds what to wait for (1 read, 2 write) and receives what is ready (also 4: an error).</summary>
		[NativeExtern(NativeTarget.C, "il2x_socket_select", Header = "il2x_socket.h")]
		internal static extern int Select(nint* sockets, int* events, int count, int milliseconds, int* ready);

		/// <summary>The host name is zero terminated ASCII text.</summary>
		[NativeExtern(NativeTarget.C, "il2x_socket_resolve", Header = "il2x_socket.h")]
		internal static extern int Resolve(byte* host, SocketAddressNative* addresses, int capacity, int* count);

		[NativeExtern(NativeTarget.C, "il2x_socket_host_name", Header = "il2x_socket.h")]
		internal static extern int HostName(byte* buffer, int capacity);
	}
}
