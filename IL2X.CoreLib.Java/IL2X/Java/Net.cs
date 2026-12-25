namespace IL2X.Java.Net
{
	// Classes of java.net and java.nio, as far as the core library uses them (see JavaClassAttribute).
	// Nothing here is newer than Java 7, but for the two methods that open a channel of a connection for
	// one version of the internet protocol (Java 15), and the sockets that are files of the machine, which
	// the named pipes are made of (Java 16).

	/// <summary><c>java.net.InetAddress</c>: an address of the internet protocol, 4 or 16 bytes.</summary>
	[JavaClass("java/net/InetAddress")]
	internal class InetAddress
	{
		private protected InetAddress() { }

		/// <summary>The address with these 4 or 16 bytes. 16 bytes that are an IPv4 address in its IPv6 form give the IPv4 address.</summary>
		[NativeExtern(NativeTarget.Java, "java/net/InetAddress.getByAddress([B)Ljava/net/InetAddress;")]
		internal static extern InetAddress GetByAddress(byte[] address);

		/// <summary>The addresses of a host, asked of the resolver of the system.</summary>
		[NativeExtern(NativeTarget.Java, "java/net/InetAddress.getAllByName")]
		internal static extern InetAddress[] GetAllByName(string host);

		[NativeExtern(NativeTarget.Java, "java/net/InetAddress.getLocalHost")]
		internal static extern InetAddress GetLocalHost();

		[NativeExtern(NativeTarget.Java, "getHostName")]
		internal extern string GetHostName();

		[NativeExtern(NativeTarget.Java, "getAddress")]
		internal extern byte[] GetAddress();
	}

	[JavaClass("java/net/Inet6Address")]
	internal sealed class Inet6Address : InetAddress
	{
		private Inet6Address() { }

		[NativeExtern(NativeTarget.Java, "java/net/Inet6Address.getByAddress(Ljava/lang/String;[BI)Ljava/net/Inet6Address;")]
		internal static extern Inet6Address GetByAddress(string? host, byte[] address, int scopeId);

		[NativeExtern(NativeTarget.Java, "getScopeId")]
		internal extern int GetScopeId();
	}

	[JavaClass("java/net/SocketAddress")]
	internal abstract class JavaSocketAddress
	{
		private protected JavaSocketAddress() { }
	}

	[JavaClass("java/net/InetSocketAddress")]
	internal sealed class InetSocketAddress : JavaSocketAddress
	{
		private InetSocketAddress() { }

		[NativeExtern(NativeTarget.Java, "new java/net/InetSocketAddress(Ljava/net/InetAddress;I)V")]
		internal static extern InetSocketAddress Create(InetAddress address, int port);

		[NativeExtern(NativeTarget.Java, "getAddress")]
		internal extern InetAddress GetAddress();

		[NativeExtern(NativeTarget.Java, "getPort")]
		internal extern int GetPort();
	}

	/// <summary><c>java.net.UnixDomainSocketAddress</c>: the file of a socket of the machine (Java 16).</summary>
	[JavaClass("java/net/UnixDomainSocketAddress")]
	internal sealed class UnixDomainSocketAddress : JavaSocketAddress
	{
		private UnixDomainSocketAddress() { }

		[NativeExtern(NativeTarget.Java, "java/net/UnixDomainSocketAddress.of(Ljava/lang/String;)Ljava/net/UnixDomainSocketAddress;")]
		internal static extern UnixDomainSocketAddress Of(string path);
	}

	/// <summary><c>java.net.NetworkInterface</c>: a network interface of the machine.</summary>
	[JavaClass("java/net/NetworkInterface")]
	internal sealed class JavaNetworkInterface
	{
		private JavaNetworkInterface() { }

		/// <summary>All interfaces of the machine; null when it has none.</summary>
		[NativeExtern(NativeTarget.Java, "java/net/NetworkInterface.getNetworkInterfaces()Ljava/util/Enumeration;")]
		internal static extern IL2X.Java.Util.Enumeration? GetNetworkInterfaces();

		/// <summary>The interface that has the address; null when none has.</summary>
		[NativeExtern(NativeTarget.Java, "java/net/NetworkInterface.getByInetAddress")]
		internal static extern JavaNetworkInterface? GetByInetAddress(InetAddress address);

		[NativeExtern(NativeTarget.Java, "java/net/NetworkInterface.getByIndex")]
		internal static extern JavaNetworkInterface? GetByIndex(int index);

		[NativeExtern(NativeTarget.Java, "getName")]
		internal extern string GetName();

		[NativeExtern(NativeTarget.Java, "getDisplayName")]
		internal extern string? GetDisplayName();

		[NativeExtern(NativeTarget.Java, "getIndex")]
		internal extern int GetIndex();

		[NativeExtern(NativeTarget.Java, "isUp")]
		internal extern bool IsUp();

		[NativeExtern(NativeTarget.Java, "isLoopback")]
		internal extern bool IsLoopback();

		[NativeExtern(NativeTarget.Java, "isPointToPoint")]
		internal extern bool IsPointToPoint();

		[NativeExtern(NativeTarget.Java, "supportsMulticast")]
		internal extern bool SupportsMulticast();

		[NativeExtern(NativeTarget.Java, "getMTU")]
		internal extern int GetMtu();

		/// <summary>The hardware address; null when the interface has none or the program may not see it.</summary>
		[NativeExtern(NativeTarget.Java, "getHardwareAddress")]
		internal extern byte[]? GetHardwareAddress();

		/// <summary>A list of <see cref="InterfaceAddress"/>.</summary>
		[NativeExtern(NativeTarget.Java, "getInterfaceAddresses()Ljava/util/List;")]
		internal extern IL2X.Java.Util.JavaList GetInterfaceAddresses();
	}

	[JavaClass("java/net/InterfaceAddress")]
	internal sealed class InterfaceAddress
	{
		private InterfaceAddress() { }

		[NativeExtern(NativeTarget.Java, "getAddress")]
		internal extern InetAddress? GetAddress();

		[NativeExtern(NativeTarget.Java, "getNetworkPrefixLength")]
		internal extern short GetNetworkPrefixLength();
	}

	/// <summary><c>java.net.SocketOption</c> with the options of <c>java.net.StandardSocketOptions</c>.</summary>
	[JavaClass("java/net/SocketOption")]
	internal interface SocketOption
	{
	}

	internal static class SocketOptions
	{
		internal static extern SocketOption Broadcast { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.SO_BROADCAST")] get; }
		internal static extern SocketOption KeepAlive { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.SO_KEEPALIVE")] get; }
		internal static extern SocketOption SendBuffer { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.SO_SNDBUF")] get; }
		internal static extern SocketOption ReceiveBuffer { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.SO_RCVBUF")] get; }
		internal static extern SocketOption ReuseAddress { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.SO_REUSEADDR")] get; }
		internal static extern SocketOption Linger { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.SO_LINGER")] get; }
		internal static extern SocketOption TypeOfService { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.IP_TOS")] get; }
		internal static extern SocketOption MulticastInterface { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.IP_MULTICAST_IF")] get; }
		internal static extern SocketOption MulticastTimeToLive { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.IP_MULTICAST_TTL")] get; }
		internal static extern SocketOption MulticastLoopback { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.IP_MULTICAST_LOOP")] get; }
		internal static extern SocketOption NoDelay { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardSocketOptions.TCP_NODELAY")] get; }
	}

	/// <summary><c>java.net.StandardProtocolFamily</c>: the version of the internet protocol a datagram channel is opened for.</summary>
	[JavaClass("java/net/StandardProtocolFamily")]
	internal sealed class ProtocolFamily
	{
		private ProtocolFamily() { }

		internal static extern ProtocolFamily IPv4 { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardProtocolFamily.INET")] get; }
		internal static extern ProtocolFamily IPv6 { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardProtocolFamily.INET6")] get; }

		/// <summary>Sockets that are files of the machine (Java 16).</summary>
		internal static extern ProtocolFamily Unix { [NativeExtern(NativeTarget.Java, "getstatic java/net/StandardProtocolFamily.UNIX")] get; }
	}

	/// <summary><c>java.net.Socket</c>, which a socket channel has for what the channel itself does not say.</summary>
	[JavaClass("java/net/Socket")]
	internal sealed class JavaSocket
	{
		private JavaSocket() { }

		[NativeExtern(NativeTarget.Java, "getInputStream")]
		internal extern IL2X.Java.IO.InputStream GetInputStream();
	}

	// The exceptions of sockets, for the test which one an object is.

	[JavaClass("java/net/ConnectException")]
	internal sealed class ConnectException { private ConnectException() { } }

	[JavaClass("java/net/BindException")]
	internal sealed class BindException { private BindException() { } }

	[JavaClass("java/net/NoRouteToHostException")]
	internal sealed class NoRouteToHostException { private NoRouteToHostException() { } }

	[JavaClass("java/net/PortUnreachableException")]
	internal sealed class PortUnreachableException { private PortUnreachableException() { } }

	[JavaClass("java/net/UnknownHostException")]
	internal sealed class UnknownHostException { private UnknownHostException() { } }

	[JavaClass("java/net/SocketTimeoutException")]
	internal sealed class SocketTimeoutException { private SocketTimeoutException() { } }

	[JavaClass("java/nio/channels/ClosedChannelException")]
	internal class ClosedChannelException { private protected ClosedChannelException() { } }

	[JavaClass("java/nio/channels/NotYetConnectedException")]
	internal sealed class NotYetConnectedException { private NotYetConnectedException() { } }

	[JavaClass("java/nio/channels/AlreadyConnectedException")]
	internal sealed class AlreadyConnectedException { private AlreadyConnectedException() { } }

	[JavaClass("java/nio/channels/ConnectionPendingException")]
	internal sealed class ConnectionPendingException { private ConnectionPendingException() { } }

	[JavaClass("java/nio/channels/AlreadyBoundException")]
	internal sealed class AlreadyBoundException { private AlreadyBoundException() { } }

	[JavaClass("java/nio/channels/NotYetBoundException")]
	internal sealed class NotYetBoundException { private NotYetBoundException() { } }

	[JavaClass("java/nio/channels/UnresolvedAddressException")]
	internal sealed class UnresolvedAddressException { private UnresolvedAddressException() { } }

	[JavaClass("java/nio/channels/UnsupportedAddressTypeException")]
	internal sealed class UnsupportedAddressTypeException { private UnsupportedAddressTypeException() { } }

	[JavaClass("java/lang/IllegalArgumentException")]
	internal sealed class IllegalArgumentException { private IllegalArgumentException() { } }

	[JavaClass("java/lang/IllegalStateException")]
	internal sealed class IllegalStateException { private IllegalStateException() { } }

	// ---- java.nio ----

	/// <summary><c>java.nio.ByteBuffer</c>: a part of an array of bytes with a position that reading and writing move.</summary>
	[JavaClass("java/nio/ByteBuffer")]
	internal sealed class ByteBuffer
	{
		private ByteBuffer() { }

		/// <summary>A buffer over <paramref name="count"/> bytes of the array from <paramref name="offset"/> on, with its position at the first of them.</summary>
		[NativeExtern(NativeTarget.Java, "java/nio/ByteBuffer.wrap([BII)Ljava/nio/ByteBuffer;")]
		internal static extern ByteBuffer Wrap(byte[] array, int offset, int count);

		/// <summary>The index in the array of the next byte to read or write.</summary>
		[NativeExtern(NativeTarget.Java, "position()I")]
		internal extern int Position();
	}

	/// <summary><c>java.nio.channels.SelectableChannel</c>: what the three kinds of channels of sockets have in common.</summary>
	[JavaClass("java/nio/channels/SelectableChannel")]
	internal abstract class SelectableChannel
	{
		private protected SelectableChannel() { }

		/// <summary>Whether the calls of the channel wait. A channel a selector waits for must not.</summary>
		[NativeExtern(NativeTarget.Java, "configureBlocking(Z)Ljava/nio/channels/SelectableChannel;")]
		internal extern SelectableChannel ConfigureBlocking(bool block);

		/// <summary>Has the selector wait for the channel; <paramref name="operations"/> is of the numbers of <see cref="SelectionKey"/>.</summary>
		[NativeExtern(NativeTarget.Java, "register(Ljava/nio/channels/Selector;I)Ljava/nio/channels/SelectionKey;")]
		internal extern SelectionKey Register(Selector selector, int operations);

		[NativeExtern(NativeTarget.Java, "close")]
		internal extern void Close();

		[NativeExtern(NativeTarget.Java, "isOpen")]
		internal extern bool IsOpen();
	}

	/// <summary><c>java.nio.channels.SocketChannel</c>: a connection, or what becomes one.</summary>
	[JavaClass("java/nio/channels/SocketChannel")]
	internal sealed class SocketChannel : SelectableChannel
	{
		private SocketChannel() { }

		/// <summary>
		/// A channel for one version of the internet protocol (Java 15). The one for IPv4 is a socket for IPv4
		/// alone; the one without a family, which older releases have, is a socket for both versions.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "java/nio/channels/SocketChannel.open(Ljava/net/ProtocolFamily;)Ljava/nio/channels/SocketChannel;")]
		internal static extern SocketChannel Open(ProtocolFamily family);

		[NativeExtern(NativeTarget.Java, "bind(Ljava/net/SocketAddress;)Ljava/nio/channels/SocketChannel;")]
		internal extern SocketChannel Bind(JavaSocketAddress? local);

		/// <summary>False when the channel does not wait and the connection is not there yet.</summary>
		[NativeExtern(NativeTarget.Java, "connect(Ljava/net/SocketAddress;)Z")]
		internal extern bool Connect(JavaSocketAddress remote);

		/// <summary>False while the connection is not there yet; an exception when it could not be made, which also closes the channel.</summary>
		[NativeExtern(NativeTarget.Java, "finishConnect")]
		internal extern bool FinishConnect();

		[NativeExtern(NativeTarget.Java, "isConnected")]
		internal extern bool IsConnected();

		/// <summary>The number of bytes read, 0 when none are there and the channel does not wait, -1 at the end of the data.</summary>
		[NativeExtern(NativeTarget.Java, "read(Ljava/nio/ByteBuffer;)I")]
		internal extern int Read(ByteBuffer buffer);

		[NativeExtern(NativeTarget.Java, "write(Ljava/nio/ByteBuffer;)I")]
		internal extern int Write(ByteBuffer buffer);

		[NativeExtern(NativeTarget.Java, "getLocalAddress()Ljava/net/SocketAddress;")]
		internal extern JavaSocketAddress? GetLocalAddress();

		[NativeExtern(NativeTarget.Java, "getRemoteAddress()Ljava/net/SocketAddress;")]
		internal extern JavaSocketAddress? GetRemoteAddress();

		[NativeExtern(NativeTarget.Java, "setOption(Ljava/net/SocketOption;Ljava/lang/Object;)Ljava/nio/channels/SocketChannel;")]
		internal extern SocketChannel SetOption(SocketOption option, object value);

		[NativeExtern(NativeTarget.Java, "getOption(Ljava/net/SocketOption;)Ljava/lang/Object;")]
		internal extern object GetOption(SocketOption option);

		[NativeExtern(NativeTarget.Java, "shutdownInput()Ljava/nio/channels/SocketChannel;")]
		internal extern SocketChannel ShutdownInput();

		[NativeExtern(NativeTarget.Java, "shutdownOutput()Ljava/nio/channels/SocketChannel;")]
		internal extern SocketChannel ShutdownOutput();

		[NativeExtern(NativeTarget.Java, "socket()Ljava/net/Socket;")]
		internal extern JavaSocket Socket();
	}

	/// <summary><c>java.nio.channels.ServerSocketChannel</c>: a socket that takes connections.</summary>
	[JavaClass("java/nio/channels/ServerSocketChannel")]
	internal sealed class ServerSocketChannel : SelectableChannel
	{
		private ServerSocketChannel() { }

		/// <summary>A channel for one version of the internet protocol (Java 15); see <see cref="SocketChannel.Open"/>.</summary>
		[NativeExtern(NativeTarget.Java, "java/nio/channels/ServerSocketChannel.open(Ljava/net/ProtocolFamily;)Ljava/nio/channels/ServerSocketChannel;")]
		internal static extern ServerSocketChannel Open(ProtocolFamily family);

		/// <summary>Binds the socket and starts taking connections.</summary>
		[NativeExtern(NativeTarget.Java, "bind(Ljava/net/SocketAddress;I)Ljava/nio/channels/ServerSocketChannel;")]
		internal extern ServerSocketChannel Bind(JavaSocketAddress? local, int backlog);

		/// <summary>The next connection; null when there is none and the channel does not wait.</summary>
		[NativeExtern(NativeTarget.Java, "accept()Ljava/nio/channels/SocketChannel;")]
		internal extern SocketChannel? Accept();

		[NativeExtern(NativeTarget.Java, "getLocalAddress()Ljava/net/SocketAddress;")]
		internal extern JavaSocketAddress? GetLocalAddress();

		[NativeExtern(NativeTarget.Java, "setOption(Ljava/net/SocketOption;Ljava/lang/Object;)Ljava/nio/channels/ServerSocketChannel;")]
		internal extern ServerSocketChannel SetOption(SocketOption option, object value);

		[NativeExtern(NativeTarget.Java, "getOption(Ljava/net/SocketOption;)Ljava/lang/Object;")]
		internal extern object GetOption(SocketOption option);
	}

	/// <summary><c>java.nio.channels.DatagramChannel</c>: a socket for datagrams.</summary>
	[JavaClass("java/nio/channels/DatagramChannel")]
	internal sealed class DatagramChannel : SelectableChannel
	{
		private DatagramChannel() { }

		[NativeExtern(NativeTarget.Java, "java/nio/channels/DatagramChannel.open(Ljava/net/ProtocolFamily;)Ljava/nio/channels/DatagramChannel;")]
		internal static extern DatagramChannel Open(ProtocolFamily family);

		[NativeExtern(NativeTarget.Java, "bind(Ljava/net/SocketAddress;)Ljava/nio/channels/DatagramChannel;")]
		internal extern DatagramChannel Bind(JavaSocketAddress? local);

		[NativeExtern(NativeTarget.Java, "connect(Ljava/net/SocketAddress;)Ljava/nio/channels/DatagramChannel;")]
		internal extern DatagramChannel Connect(JavaSocketAddress remote);

		[NativeExtern(NativeTarget.Java, "isConnected")]
		internal extern bool IsConnected();

		[NativeExtern(NativeTarget.Java, "disconnect()Ljava/nio/channels/DatagramChannel;")]
		internal extern DatagramChannel Disconnect();

		/// <summary>The number of bytes sent: all of them, or 0 when the channel does not wait and the system has no room.</summary>
		[NativeExtern(NativeTarget.Java, "send(Ljava/nio/ByteBuffer;Ljava/net/SocketAddress;)I")]
		internal extern int Send(ByteBuffer buffer, JavaSocketAddress target);

		/// <summary>Reads the next datagram into the buffer and returns where it came from; null when there is none and the channel does not wait. What does not fit is lost.</summary>
		[NativeExtern(NativeTarget.Java, "receive(Ljava/nio/ByteBuffer;)Ljava/net/SocketAddress;")]
		internal extern JavaSocketAddress? Receive(ByteBuffer buffer);

		/// <summary>Sends a datagram to the address the channel is connected to.</summary>
		[NativeExtern(NativeTarget.Java, "write(Ljava/nio/ByteBuffer;)I")]
		internal extern int Write(ByteBuffer buffer);

		[NativeExtern(NativeTarget.Java, "getLocalAddress()Ljava/net/SocketAddress;")]
		internal extern JavaSocketAddress? GetLocalAddress();

		[NativeExtern(NativeTarget.Java, "getRemoteAddress()Ljava/net/SocketAddress;")]
		internal extern JavaSocketAddress? GetRemoteAddress();

		[NativeExtern(NativeTarget.Java, "setOption(Ljava/net/SocketOption;Ljava/lang/Object;)Ljava/nio/channels/DatagramChannel;")]
		internal extern DatagramChannel SetOption(SocketOption option, object value);

		[NativeExtern(NativeTarget.Java, "getOption(Ljava/net/SocketOption;)Ljava/lang/Object;")]
		internal extern object GetOption(SocketOption option);

		/// <summary>Joins a multicast group on an interface.</summary>
		[NativeExtern(NativeTarget.Java, "join(Ljava/net/InetAddress;Ljava/net/NetworkInterface;)Ljava/nio/channels/MembershipKey;")]
		internal extern MembershipKey Join(InetAddress group, JavaNetworkInterface networkInterface);
	}

	/// <summary><c>java.nio.channels.MembershipKey</c>: the membership of a datagram channel in a multicast group.</summary>
	[JavaClass("java/nio/channels/MembershipKey")]
	internal abstract class MembershipKey
	{
		private protected MembershipKey() { }

		/// <summary>Leaves the group.</summary>
		[NativeExtern(NativeTarget.Java, "drop")]
		internal extern void Drop();
	}

	/// <summary><c>java.nio.channels.Selector</c>: waits for several channels at once.</summary>
	[JavaClass("java/nio/channels/Selector")]
	internal abstract class Selector
	{
		private protected Selector() { }

		[NativeExtern(NativeTarget.Java, "java/nio/channels/Selector.open()Ljava/nio/channels/Selector;")]
		internal static extern Selector Open();

		/// <summary>Waits until a channel is ready, the time is over or <see cref="Wakeup"/> is called. 0 waits without a limit.</summary>
		[NativeExtern(NativeTarget.Java, "select(J)I")]
		internal extern int Select(long milliseconds);

		/// <summary>Looks which channels are ready, without waiting. Also forgets the keys that were cancelled.</summary>
		[NativeExtern(NativeTarget.Java, "selectNow")]
		internal extern int SelectNow();

		/// <summary>Ends the wait of the selector, or its next one when it does not wait right now.</summary>
		[NativeExtern(NativeTarget.Java, "wakeup()Ljava/nio/channels/Selector;")]
		internal extern Selector Wakeup();

		[NativeExtern(NativeTarget.Java, "close")]
		internal extern void Close();
	}

	/// <summary><c>java.nio.channels.SelectionKey</c>: one channel a selector waits for.</summary>
	[JavaClass("java/nio/channels/SelectionKey")]
	internal abstract class SelectionKey
	{
		internal const int Read = 1;
		internal const int Write = 4;
		internal const int Connect = 8;
		internal const int Accept = 16;

		private protected SelectionKey() { }

		/// <summary>What the channel is ready for, of what was asked.</summary>
		[NativeExtern(NativeTarget.Java, "readyOps")]
		internal extern int ReadyOperations();

		[NativeExtern(NativeTarget.Java, "cancel")]
		internal extern void Cancel();
	}
}

namespace IL2X.Java.Util
{
	/// <summary><c>java.util.Enumeration</c>: the objects of a collection, one after the other.</summary>
	[JavaClass("java/util/Enumeration")]
	internal interface Enumeration
	{
		[NativeExtern(NativeTarget.Java, "hasMoreElements")]
		bool HasMoreElements();

		[NativeExtern(NativeTarget.Java, "nextElement()Ljava/lang/Object;")]
		object NextElement();
	}

	/// <summary><c>java.util.List</c>.</summary>
	[JavaClass("java/util/List")]
	internal interface JavaList
	{
		[NativeExtern(NativeTarget.Java, "size")]
		int Size();

		[NativeExtern(NativeTarget.Java, "get(I)Ljava/lang/Object;")]
		object Get(int index);
	}
}

namespace IL2X.Java.Lang
{
	/// <summary><c>java.lang.Integer</c>: the object Java has for an int where it takes objects.</summary>
	[JavaClass("java/lang/Integer")]
	internal sealed class JavaInteger
	{
		private JavaInteger() { }

		[NativeExtern(NativeTarget.Java, "java/lang/Integer.valueOf(I)Ljava/lang/Integer;")]
		internal static extern JavaInteger ValueOf(int value);

		[NativeExtern(NativeTarget.Java, "intValue")]
		internal extern int IntValue();
	}

	/// <summary><c>java.lang.Boolean</c>: the object Java has for a boolean where it takes objects.</summary>
	[JavaClass("java/lang/Boolean")]
	internal sealed class JavaBoolean
	{
		private JavaBoolean() { }

		[NativeExtern(NativeTarget.Java, "java/lang/Boolean.valueOf(Z)Ljava/lang/Boolean;")]
		internal static extern JavaBoolean ValueOf(bool value);

		[NativeExtern(NativeTarget.Java, "booleanValue")]
		internal extern bool BooleanValue();
	}
}
