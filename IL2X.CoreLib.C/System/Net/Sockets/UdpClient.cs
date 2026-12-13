using System.Threading;
using System.Threading.Tasks;

namespace System.Net.Sockets
{
	/// <summary>What <see cref="UdpClient.ReceiveAsync()"/> received: the bytes of a datagram and where it came from.</summary>
	public struct UdpReceiveResult : IEquatable<UdpReceiveResult>
	{
		private readonly byte[] _buffer;
		private readonly IPEndPoint _remoteEndPoint;

		public UdpReceiveResult(byte[] buffer, IPEndPoint remoteEndPoint)
		{
			if (buffer == null) throw new ArgumentNullException(nameof(buffer));
			if (remoteEndPoint == null) throw new ArgumentNullException(nameof(remoteEndPoint));
			_buffer = buffer;
			_remoteEndPoint = remoteEndPoint;
		}

		public byte[] Buffer => _buffer;

		public IPEndPoint RemoteEndPoint => _remoteEndPoint;

		public override int GetHashCode() => _buffer != null ? _buffer.GetHashCode() ^ _remoteEndPoint.GetHashCode() : 0;

		public override bool Equals(object? obj) => obj is UdpReceiveResult && Equals((UdpReceiveResult)obj);

		public bool Equals(UdpReceiveResult other) => ReferenceEquals(_buffer, other._buffer) && object.Equals(_remoteEndPoint, other._remoteEndPoint);

		public static bool operator ==(UdpReceiveResult left, UdpReceiveResult right) => left.Equals(right);

		public static bool operator !=(UdpReceiveResult left, UdpReceiveResult right) => !left.Equals(right);
	}

	/// <summary>
	/// Datagrams of the user datagram protocol (UDP).
	/// DEVIATIONS from .NET: there are no Begin... and End... methods, and AllowNatTraversal does nothing.
	/// </summary>
	public class UdpClient : IDisposable
	{
		// the longest datagram there can be
		private const int MaxSize = 0x10000;

		private Socket _socket;
		private readonly AddressFamily _family;
		private bool _active;
		private bool _broadcast;
		private bool _disposed;
		private byte[]? _buffer;

		public UdpClient() : this(AddressFamily.InterNetwork)
		{
		}

		public UdpClient(AddressFamily family)
		{
			if (family != AddressFamily.InterNetwork && family != AddressFamily.InterNetworkV6)
			{
				throw new ArgumentException("'UDP' Client can only accept InterNetwork or InterNetworkV6 addresses.", nameof(family));
			}
			_family = family;
			_socket = new Socket(family, SocketType.Dgram, ProtocolType.Udp);
		}

		/// <summary>A client that receives at a port of this machine.</summary>
		public UdpClient(int port) : this(port, AddressFamily.InterNetwork)
		{
		}

		public UdpClient(int port, AddressFamily family) : this(family)
		{
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort)
			{
				_socket.Dispose();
				throw new ArgumentOutOfRangeException(nameof(port));
			}
			Bind(new IPEndPoint(family == AddressFamily.InterNetwork ? IPAddress.Any : IPAddress.IPv6Any, port));
		}

		/// <summary>A client that receives at an address of this machine.</summary>
		public UdpClient(IPEndPoint localEP) : this(localEP != null ? localEP.AddressFamily : throw new ArgumentNullException(nameof(localEP)))
		{
			Bind(localEP);
		}

		/// <summary>A client that sends to one host.</summary>
		public UdpClient(string hostname, int port) : this(AddressFamily.InterNetwork)
		{
			try
			{
				Connect(hostname, port);
			}
			catch
			{
				_socket.Dispose();
				throw;
			}
		}

		private void Bind(IPEndPoint localEP)
		{
			try
			{
				_socket.Bind(localEP);
			}
			catch
			{
				_socket.Dispose();
				throw;
			}
		}

		public Socket Client
		{
			get => _socket;
			set => _socket = value;
		}

		/// <summary>Whether the client was connected to a host, which is the only one it sends to and receives from.</summary>
		protected bool Active
		{
			get => _active;
			set => _active = value;
		}

		/// <summary>The number of bytes that can be received without waiting.</summary>
		public int Available => _socket.Available;

		public short Ttl
		{
			get => _socket.Ttl;
			set => _socket.Ttl = value;
		}

		public bool DontFragment
		{
			get => _socket.DontFragment;
			set => _socket.DontFragment = value;
		}

		public bool MulticastLoopback
		{
			get => _socket.MulticastLoopback;
			set => _socket.MulticastLoopback = value;
		}

		public bool EnableBroadcast
		{
			get => _socket.EnableBroadcast;
			set => _socket.EnableBroadcast = value;
		}

		public bool ExclusiveAddressUse
		{
			get => _socket.ExclusiveAddressUse;
			set => _socket.ExclusiveAddressUse = value;
		}

		/// <summary>Does nothing: an option of Windows for addresses of IPv6 behind a NAT.</summary>
		public void AllowNatTraversal(bool allowed)
		{
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(GetType().FullName);
		}

		/// <summary>Datagrams to the address of all machines of the network need an option of the socket.</summary>
		private void CheckForBroadcast(IPAddress address)
		{
			if (!_broadcast && address.Equals(IPAddress.Broadcast))
			{
				_broadcast = true;
				_socket.EnableBroadcast = true;
			}
		}

		// ---- Connect ----

		public void Connect(IPEndPoint endPoint)
		{
			ThrowIfDisposed();
			if (endPoint == null) throw new ArgumentNullException(nameof(endPoint));
			CheckForBroadcast(endPoint.Address);
			_socket.Connect(endPoint);
			_active = true;
		}

		public void Connect(IPAddress addr, int port)
		{
			if (addr == null) throw new ArgumentNullException(nameof(addr));
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException(nameof(port));
			Connect(new IPEndPoint(addr, port));
		}

		/// <summary>Connects to the first address of the host that is of the kind of this client.</summary>
		public void Connect(string hostname, int port)
		{
			ThrowIfDisposed();
			Connect(Resolve(hostname, port));
		}

		private IPEndPoint Resolve(string hostname, int port)
		{
			if (hostname == null) throw new ArgumentNullException(nameof(hostname));
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException(nameof(port));

			IPAddress[] addresses = Dns.GetHostAddresses(hostname);
			for (int i = 0; i != addresses.Length; ++i)
			{
				if (addresses[i].AddressFamily == _family) return new IPEndPoint(addresses[i], port);
			}
			throw new SocketException((int)SocketError.AddressFamilyNotSupported);
		}

		// ---- Send ----

		private void CheckSend(byte[] dgram, int bytes, IPEndPoint? endPoint)
		{
			ThrowIfDisposed();
			if (dgram == null) throw new ArgumentNullException(nameof(dgram));
			if (bytes < 0 || bytes > dgram.Length) throw new ArgumentOutOfRangeException(nameof(bytes));
			if (_active && endPoint != null) throw new InvalidOperationException("Cannot send packets to an arbitrary host while connected.");
		}

		/// <summary>Sends a datagram to the host the client is connected to.</summary>
		public int Send(byte[] dgram, int bytes) => Send(dgram, bytes, null);

		/// <summary>Sends a datagram to an address; without one, to the host the client is connected to.</summary>
		public int Send(byte[] dgram, int bytes, IPEndPoint? endPoint)
		{
			CheckSend(dgram, bytes, endPoint);
			if (endPoint == null)
			{
				if (!_active) throw new InvalidOperationException("The operation is not allowed on non-connected sockets.");
				return _socket.Send(dgram, 0, bytes, SocketFlags.None);
			}
			CheckForBroadcast(endPoint.Address);
			return _socket.SendTo(dgram, 0, bytes, SocketFlags.None, endPoint);
		}

		public int Send(byte[] dgram, int bytes, string? hostname, int port)
		{
			ThrowIfDisposed();
			return Send(dgram, bytes, hostname == null ? null : Resolve(hostname, port));
		}

		public int Send(ReadOnlySpan<byte> datagram) => Send(datagram, null);

		public int Send(ReadOnlySpan<byte> datagram, IPEndPoint? endPoint)
		{
			ThrowIfDisposed();
			if (_active && endPoint != null) throw new InvalidOperationException("Cannot send packets to an arbitrary host while connected.");
			if (endPoint == null)
			{
				if (!_active) throw new InvalidOperationException("The operation is not allowed on non-connected sockets.");
				return _socket.Send(datagram, SocketFlags.None);
			}
			CheckForBroadcast(endPoint.Address);
			return _socket.SendTo(datagram, SocketFlags.None, endPoint);
		}

		public Task<int> SendAsync(byte[] datagram, int bytes) => SendAsync(datagram, bytes, null);

		public Task<int> SendAsync(byte[] datagram, int bytes, IPEndPoint? endPoint)
		{
			CheckSend(datagram, bytes, endPoint);
			if (endPoint == null)
			{
				if (!_active) throw new InvalidOperationException("The operation is not allowed on non-connected sockets.");
				return _socket.SendAsync(new ArraySegment<byte>(datagram, 0, bytes), SocketFlags.None);
			}
			CheckForBroadcast(endPoint.Address);
			return _socket.SendToAsync(new ArraySegment<byte>(datagram, 0, bytes), SocketFlags.None, endPoint);
		}

		public Task<int> SendAsync(byte[] datagram, int bytes, string? hostname, int port)
		{
			ThrowIfDisposed();
			return SendAsync(datagram, bytes, hostname == null ? null : Resolve(hostname, port));
		}

		public ValueTask<int> SendAsync(ReadOnlyMemory<byte> datagram, CancellationToken cancellationToken = default) => SendAsync(datagram, null, cancellationToken);

		public ValueTask<int> SendAsync(ReadOnlyMemory<byte> datagram, IPEndPoint? endPoint, CancellationToken cancellationToken = default)
		{
			ThrowIfDisposed();
			if (_active && endPoint != null) throw new InvalidOperationException("Cannot send packets to an arbitrary host while connected.");
			if (endPoint == null)
			{
				if (!_active) throw new InvalidOperationException("The operation is not allowed on non-connected sockets.");
				return _socket.SendAsync(datagram, SocketFlags.None, cancellationToken);
			}
			CheckForBroadcast(endPoint.Address);
			return _socket.SendToAsync(datagram, SocketFlags.None, endPoint, cancellationToken);
		}

		// ---- Receive ----

		private EndPoint AnyEndPoint => _family == AddressFamily.InterNetwork ? new IPEndPoint(IPAddress.Any, 0) : new IPEndPoint(IPAddress.IPv6Any, 0);

		/// <summary>Waits for a datagram. Returns its bytes and stores where it came from.</summary>
		public byte[] Receive(ref IPEndPoint? remoteEP)
		{
			ThrowIfDisposed();

			byte[] buffer = _buffer ??= new byte[MaxSize];
			EndPoint from = AnyEndPoint;
			int received = _socket.ReceiveFrom(buffer, 0, MaxSize, SocketFlags.None, ref from);
			remoteEP = (IPEndPoint)from;

			byte[] datagram = new byte[received];
			Buffer.BlockCopy(buffer, 0, datagram, 0, received);
			return datagram;
		}

		public Task<UdpReceiveResult> ReceiveAsync() => ReceiveCoreAsync(CancellationToken.None);

		public ValueTask<UdpReceiveResult> ReceiveAsync(CancellationToken cancellationToken) => new ValueTask<UdpReceiveResult>(ReceiveCoreAsync(cancellationToken));

		private async Task<UdpReceiveResult> ReceiveCoreAsync(CancellationToken cancellationToken)
		{
			ThrowIfDisposed();

			// a buffer of its own: several of these can wait at the same time
			byte[] buffer = new byte[MaxSize];
			SocketReceiveFromResult result = await _socket.ReceiveFromAsync(new Memory<byte>(buffer), SocketFlags.None, AnyEndPoint, cancellationToken).ConfigureAwait(false);

			byte[] datagram = new byte[result.ReceivedBytes];
			Buffer.BlockCopy(buffer, 0, datagram, 0, datagram.Length);
			return new UdpReceiveResult(datagram, (IPEndPoint)result.RemoteEndPoint);
		}

		// ---- multicast ----

		/// <summary>Joins a multicast group: the client receives the datagrams sent to the address of the group.</summary>
		public void JoinMulticastGroup(IPAddress multicastAddr)
		{
			ThrowIfDisposed();
			CheckGroup(multicastAddr);
			if (_family == AddressFamily.InterNetwork) _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(multicastAddr));
			else _socket.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.AddMembership, new IPv6MulticastOption(multicastAddr));
		}

		public void JoinMulticastGroup(IPAddress multicastAddr, IPAddress localAddress)
		{
			ThrowIfDisposed();
			CheckGroup(multicastAddr);
			if (_family != AddressFamily.InterNetwork) throw new SocketException((int)SocketError.OperationNotSupported);
			_socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(multicastAddr, localAddress));
		}

		public void JoinMulticastGroup(int ifindex, IPAddress multicastAddr)
		{
			ThrowIfDisposed();
			CheckGroup(multicastAddr);
			if (ifindex < 0) throw new ArgumentException("The specified value cannot be negative.", nameof(ifindex));
			if (_family != AddressFamily.InterNetworkV6) throw new SocketException((int)SocketError.OperationNotSupported);
			_socket.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.AddMembership, new IPv6MulticastOption(multicastAddr, ifindex));
		}

		public void JoinMulticastGroup(IPAddress multicastAddr, int timeToLive)
		{
			if (timeToLive < 0 || timeToLive > 255) throw new ArgumentOutOfRangeException(nameof(timeToLive));
			JoinMulticastGroup(multicastAddr);
			_socket.SetSocketOption(_family == AddressFamily.InterNetwork ? SocketOptionLevel.IP : SocketOptionLevel.IPv6, SocketOptionName.MulticastTimeToLive, timeToLive);
		}

		public void DropMulticastGroup(IPAddress multicastAddr)
		{
			ThrowIfDisposed();
			CheckGroup(multicastAddr);
			if (_family == AddressFamily.InterNetwork) _socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.DropMembership, new MulticastOption(multicastAddr));
			else _socket.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.DropMembership, new IPv6MulticastOption(multicastAddr));
		}

		public void DropMulticastGroup(IPAddress multicastAddr, int ifindex)
		{
			ThrowIfDisposed();
			CheckGroup(multicastAddr);
			if (ifindex < 0) throw new ArgumentException("The specified value cannot be negative.", nameof(ifindex));
			if (_family != AddressFamily.InterNetworkV6) throw new SocketException((int)SocketError.OperationNotSupported);
			_socket.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.DropMembership, new IPv6MulticastOption(multicastAddr, ifindex));
		}

		private void CheckGroup(IPAddress multicastAddr)
		{
			if (multicastAddr == null) throw new ArgumentNullException(nameof(multicastAddr));
			if (multicastAddr.AddressFamily != _family)
			{
				throw new ArgumentException("Multicast family is not the same as the family of the 'UDP' client.", nameof(multicastAddr));
			}
		}

		// ---- the end ----

		public void Close() => Dispose(true);

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (_disposed) return;
			_disposed = true;
			if (disposing) _socket.Dispose();
		}
	}
}
