using System.Threading;
using System.Threading.Tasks;

// Datagrams (UDP): SendTo and ReceiveFrom with their asynchronous forms, and the multicast options.
//
// DEVIATIONS from .NET:
// - Of a datagram that is longer than the buffer the rest is lost. Windows reports that as a SocketException
//   (MessageSize) like .NET does; the other systems do not report it.
// - There are no Begin... methods, no ReceiveMessageFrom, and SocketFlags other than None are not supported.
// - An interface is given to the multicast options of IPv4 by its address; by its index only on Windows.

namespace System.Net.Sockets
{
	/// <summary>What ReceiveFromAsync received.</summary>
	public struct SocketReceiveFromResult
	{
		public int ReceivedBytes;
		public EndPoint RemoteEndPoint;
	}

	/// <summary>A multicast group of IPv4 to join or leave (SocketOptionName.AddMembership, DropMembership).</summary>
	public class MulticastOption
	{
		private IPAddress _group;
		private IPAddress? _localAddress;
		private int _interfaceIndex;

		public MulticastOption(IPAddress group) : this(group, IPAddress.Any)
		{
		}

		public MulticastOption(IPAddress group, IPAddress mcint)
		{
			if (group == null) throw new ArgumentNullException(nameof(group));
			if (mcint == null) throw new ArgumentNullException(nameof(mcint));
			_group = group;
			_localAddress = mcint;
		}

		public MulticastOption(IPAddress group, int interfaceIndex)
		{
			if (group == null) throw new ArgumentNullException(nameof(group));
			if (interfaceIndex < 0 || interfaceIndex > 0x00FFFFFF) throw new ArgumentOutOfRangeException(nameof(interfaceIndex));
			_group = group;
			_interfaceIndex = interfaceIndex;
		}

		public IPAddress Group
		{
			get => _group;
			set => _group = value;
		}

		/// <summary>The address of the interface the group is joined on.</summary>
		public IPAddress? LocalAddress
		{
			get => _localAddress;
			set
			{
				_interfaceIndex = 0;
				_localAddress = value;
			}
		}

		public int InterfaceIndex
		{
			get => _interfaceIndex;
			set
			{
				if (value < 0 || value > 0x00FFFFFF) throw new ArgumentOutOfRangeException(nameof(value));
				_localAddress = null;
				_interfaceIndex = value;
			}
		}
	}

	/// <summary>A multicast group of IPv6 to join or leave.</summary>
	public class IPv6MulticastOption
	{
		private IPAddress _group;
		private long _interfaceIndex;

		public IPv6MulticastOption(IPAddress group) : this(group, 0)
		{
		}

		public IPv6MulticastOption(IPAddress group, long ifindex)
		{
			if (group == null) throw new ArgumentNullException(nameof(group));
			if (ifindex < 0 || ifindex > 0x00000000FFFFFFFF) throw new ArgumentOutOfRangeException(nameof(ifindex));
			_group = group;
			_interfaceIndex = ifindex;
		}

		public IPAddress Group
		{
			get => _group;
			set
			{
				if (value == null) throw new ArgumentNullException(nameof(value));
				_group = value;
			}
		}

		public long InterfaceIndex
		{
			get => _interfaceIndex;
			set
			{
				if (value < 0 || value > 0x00000000FFFFFFFF) throw new ArgumentOutOfRangeException(nameof(value));
				_interfaceIndex = value;
			}
		}
	}

	internal sealed unsafe class SendToOperation : SocketOperation<int>
	{
		private readonly ReadOnlyMemory<byte> _buffer;
		private SocketAddressNative _address;

		internal SendToOperation(Socket socket, ReadOnlyMemory<byte> buffer, SocketAddressNative address) : base(socket)
		{
			_buffer = buffer;
			_address = address;
		}

		internal override bool TryPerform(nint handle)
		{
			int sent = 0;
			int error;
			fixed (byte* start = _buffer.Span)
			fixed (SocketAddressNative* address = &_address)
			{
				error = SocketNative.SendTo(handle, start, _buffer.Length, address, &sent);
			}
			if (error == (int)SocketError.WouldBlock) return false;

			Error = error;
			Result = sent;
			if (error == 0) Socket.SetBound();
			return true;
		}
	}

	internal sealed unsafe class ReceiveFromOperation : SocketOperation<SocketReceiveFromResult>
	{
		private readonly Memory<byte> _buffer;
		private readonly EndPoint _requested;

		internal ReceiveFromOperation(Socket socket, Memory<byte> buffer, EndPoint requested) : base(socket)
		{
			_buffer = buffer;
			_requested = requested;
		}

		internal override bool TryPerform(nint handle)
		{
			int received = 0;
			SocketAddressNative remote = default;
			int error;
			fixed (byte* start = _buffer.Span)
			{
				error = SocketNative.ReceiveFrom(handle, start, _buffer.Length, &received, &remote);
			}
			if (error == (int)SocketError.WouldBlock) return false;

			Error = error;
			if (error == 0)
			{
				SocketReceiveFromResult result = default;
				result.ReceivedBytes = received;
				result.RemoteEndPoint = Socket.FromNative(&remote, _requested);
				Result = result;
			}
			return true;
		}
	}

	public unsafe partial class Socket
	{
		internal void SetBound()
		{
			_isBound = true;
		}

		/// <summary>
		/// The address a datagram came from. A socket for both versions of the protocol reports IPv4
		/// addresses in their IPv6 form; they are given back as IPv4 to a caller that asked with one.
		/// </summary>
		internal static EndPoint FromNative(SocketAddressNative* native, EndPoint requested)
		{
			IPEndPoint endPoint = SocketAddressNative.ToEndPoint(native);
			if (requested.AddressFamily == AddressFamily.InterNetwork && endPoint.Address.IsIPv4MappedToIPv6)
			{
				endPoint = new IPEndPoint(endPoint.Address.MapToIPv4(), endPoint.Port);
			}
			return endPoint;
		}

		// ---- SendTo ----

		private int SendToCore(byte* buffer, int count, EndPoint remoteEP)
		{
			nint handle = OpenHandle();
			SocketAddressNative address = ToNative(remoteEP, "remoteEP");
			int sent = 0;
			int error = SocketNative.SendTo(handle, buffer, count, &address, &sent);
			while (error == (int)SocketError.WouldBlock && WaitsItself)
			{
				error = WaitUntilReady(handle, SelectMode.SelectWrite, SendTimeout);
				if (error == 0) error = SocketNative.SendTo(handle, buffer, count, &address, &sent);
			}
			if (error != 0) throw Failure(error);

			// the system gave the socket an address when it had none
			_isBound = true;
			return sent;
		}

		/// <summary>Sends the bytes as one datagram to an address.</summary>
		public int SendTo(byte[] buffer, EndPoint remoteEP) => SendTo(buffer, 0, buffer != null ? buffer.Length : 0, SocketFlags.None, remoteEP);

		public int SendTo(byte[] buffer, SocketFlags socketFlags, EndPoint remoteEP) => SendTo(buffer, 0, buffer != null ? buffer.Length : 0, socketFlags, remoteEP);

		public int SendTo(byte[] buffer, int size, SocketFlags socketFlags, EndPoint remoteEP) => SendTo(buffer, 0, size, socketFlags, remoteEP);

		public int SendTo(byte[] buffer, int offset, int size, SocketFlags socketFlags, EndPoint remoteEP)
		{
			CheckRange(buffer, offset, size);
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return SendToCore(start + offset, size, remoteEP);
			}
		}

		public int SendTo(ReadOnlySpan<byte> buffer, EndPoint remoteEP) => SendTo(buffer, SocketFlags.None, remoteEP);

		public int SendTo(ReadOnlySpan<byte> buffer, SocketFlags socketFlags, EndPoint remoteEP)
		{
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return SendToCore(start, buffer.Length, remoteEP);
			}
		}

		// ---- ReceiveFrom ----

		private int ReceiveFromCore(byte* buffer, int count, ref EndPoint remoteEP)
		{
			nint handle = OpenHandle();
			if (remoteEP == null) throw new ArgumentNullException("remoteEP");
			if (!_isBound) throw new InvalidOperationException("You must call the Bind method before performing this operation.");

			int received = 0;
			SocketAddressNative remote = default;
			int error = SocketNative.ReceiveFrom(handle, buffer, count, &received, &remote);
			while (error == (int)SocketError.WouldBlock && WaitsItself)
			{
				error = WaitUntilReady(handle, SelectMode.SelectRead, ReceiveTimeout);
				if (error == 0) error = SocketNative.ReceiveFrom(handle, buffer, count, &received, &remote);
			}
			if (error != 0) throw Failure(error);

			remoteEP = FromNative(&remote, remoteEP);
			return received;
		}

		/// <summary>
		/// Waits for a datagram and returns how many bytes it had. <paramref name="remoteEP"/> says which kind
		/// of address is expected and receives the one the datagram came from.
		/// </summary>
		public int ReceiveFrom(byte[] buffer, ref EndPoint remoteEP) => ReceiveFrom(buffer, 0, buffer != null ? buffer.Length : 0, SocketFlags.None, ref remoteEP);

		public int ReceiveFrom(byte[] buffer, SocketFlags socketFlags, ref EndPoint remoteEP) => ReceiveFrom(buffer, 0, buffer != null ? buffer.Length : 0, socketFlags, ref remoteEP);

		public int ReceiveFrom(byte[] buffer, int size, SocketFlags socketFlags, ref EndPoint remoteEP) => ReceiveFrom(buffer, 0, size, socketFlags, ref remoteEP);

		public int ReceiveFrom(byte[] buffer, int offset, int size, SocketFlags socketFlags, ref EndPoint remoteEP)
		{
			CheckRange(buffer, offset, size);
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return ReceiveFromCore(start + offset, size, ref remoteEP);
			}
		}

		public int ReceiveFrom(Span<byte> buffer, ref EndPoint remoteEP) => ReceiveFrom(buffer, SocketFlags.None, ref remoteEP);

		public int ReceiveFrom(Span<byte> buffer, SocketFlags socketFlags, ref EndPoint remoteEP)
		{
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return ReceiveFromCore(start, buffer.Length, ref remoteEP);
			}
		}

		/// <summary>Receives a datagram and writes the remote address into <paramref name="socketAddress"/>.</summary>
		public int ReceiveFrom(Span<byte> buffer, SocketFlags socketFlags, SocketAddress socketAddress)
		{
			if (socketAddress == null) throw new ArgumentNullException("socketAddress");
			CheckFlags(socketFlags);
			nint handle = OpenHandle();
			if (!_isBound) throw new InvalidOperationException("You must call the Bind method before performing this operation.");

			int received = 0;
			SocketAddressNative remote = default;
			fixed (byte* start = buffer)
			{
				int error = SocketNative.ReceiveFrom(handle, start, buffer.Length, &received, &remote);
				while (error == (int)SocketError.WouldBlock && WaitsItself)
				{
					error = WaitUntilReady(handle, SelectMode.SelectRead, ReceiveTimeout);
					if (error == 0) error = SocketNative.ReceiveFrom(handle, start, buffer.Length, &received, &remote);
				}
				if (error != 0) throw Failure(error);
			}
			socketAddress.CopyFromNative(remote);
			return received;
		}

		public int SendTo(ReadOnlySpan<byte> buffer, SocketFlags socketFlags, SocketAddress socketAddress)
		{
			if (socketAddress == null) throw new ArgumentNullException("socketAddress");
			CheckFlags(socketFlags);
			nint handle = OpenHandle();
			SocketAddressNative address = socketAddress.ToNative();
			int sent = 0;
			fixed (byte* start = buffer)
			{
				int error = SocketNative.SendTo(handle, start, buffer.Length, &address, &sent);
				while (error == (int)SocketError.WouldBlock && WaitsItself)
				{
					error = WaitUntilReady(handle, SelectMode.SelectWrite, SendTimeout);
					if (error == 0) error = SocketNative.SendTo(handle, start, buffer.Length, &address, &sent);
				}
				if (error != 0) throw Failure(error);
			}
			return sent;
		}

		// ---- asynchronous ----

		/// <summary>A task for the number of bytes sent as one datagram to an address.</summary>
		public Task<int> SendToAsync(ArraySegment<byte> buffer, EndPoint remoteEP) => SendToAsync(buffer, SocketFlags.None, remoteEP);

		public Task<int> SendToAsync(ArraySegment<byte> buffer, SocketFlags socketFlags, EndPoint remoteEP)
		{
			if (buffer.Array == null) throw new ArgumentNullException("buffer.Array");
			CheckFlags(socketFlags);
			OpenHandle();
			return SocketAsyncEngine.Start(new SendToOperation(this, buffer, ToNative(remoteEP, "remoteEP")), true, CancellationToken.None);
		}

		public ValueTask<int> SendToAsync(ReadOnlyMemory<byte> buffer, EndPoint remoteEP, CancellationToken cancellationToken = default) => SendToAsync(buffer, SocketFlags.None, remoteEP, cancellationToken);

		public ValueTask<int> SendToAsync(ReadOnlyMemory<byte> buffer, SocketFlags socketFlags, EndPoint remoteEP, CancellationToken cancellationToken = default)
		{
			CheckFlags(socketFlags);
			OpenHandle();
			Task<int> task = SocketAsyncEngine.Start(new SendToOperation(this, buffer, ToNative(remoteEP, "remoteEP")), true, cancellationToken);
			return task.IsCompletedSuccessfully ? new ValueTask<int>(task.Result) : new ValueTask<int>(task);
		}

		/// <summary>A task for the next datagram: how many bytes it had and where it came from.</summary>
		public Task<SocketReceiveFromResult> ReceiveFromAsync(ArraySegment<byte> buffer, EndPoint remoteEndPoint) => ReceiveFromAsync(buffer, SocketFlags.None, remoteEndPoint);

		public Task<SocketReceiveFromResult> ReceiveFromAsync(ArraySegment<byte> buffer, SocketFlags socketFlags, EndPoint remoteEndPoint)
		{
			if (buffer.Array == null) throw new ArgumentNullException("buffer.Array");
			return ReceiveFromAsyncCore(buffer, socketFlags, remoteEndPoint, CancellationToken.None);
		}

		public ValueTask<SocketReceiveFromResult> ReceiveFromAsync(Memory<byte> buffer, EndPoint remoteEndPoint, CancellationToken cancellationToken = default) => ReceiveFromAsync(buffer, SocketFlags.None, remoteEndPoint, cancellationToken);

		public ValueTask<SocketReceiveFromResult> ReceiveFromAsync(Memory<byte> buffer, SocketFlags socketFlags, EndPoint remoteEndPoint, CancellationToken cancellationToken = default)
		{
			return new ValueTask<SocketReceiveFromResult>(ReceiveFromAsyncCore(buffer, socketFlags, remoteEndPoint, cancellationToken));
		}

		private Task<SocketReceiveFromResult> ReceiveFromAsyncCore(Memory<byte> buffer, SocketFlags socketFlags, EndPoint remoteEndPoint, CancellationToken cancellationToken)
		{
			CheckFlags(socketFlags);
			OpenHandle();
			if (remoteEndPoint == null) throw new ArgumentNullException("remoteEndPoint");
			if (!_isBound) throw new InvalidOperationException("You must call the Bind method before performing this operation.");
			return SocketAsyncEngine.Start(new ReceiveFromOperation(this, buffer, remoteEndPoint), false, cancellationToken);
		}

		// ---- options ----

		/// <summary>
		/// An option with a value in bytes: the interface of multicast datagrams (the 4 bytes of its address for
		/// IPv4, of its index for IPv6), a multicast group in the form of the system, or an integer value.
		/// </summary>
		public void SetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName, byte[] optionValue)
		{
			nint handle = OpenHandle();
			if (optionValue == null) throw new ArgumentNullException("optionValue");

			bool membership = optionName == SocketOptionName.AddMembership || optionName == SocketOptionName.DropMembership;
			int error;
			if (optionLevel == SocketOptionLevel.IP && optionName == SocketOptionName.MulticastInterface && optionValue.Length >= 4)
			{
				fixed (byte* address = optionValue)
				{
					error = SocketNative.SetMulticastInterface(handle, address);
				}
			}
			else if (optionLevel == SocketOptionLevel.IP && membership && optionValue.Length == 8)
			{
				// struct ip_mreq: the group and the address of the interface
				fixed (byte* bytes = optionValue)
				{
					SocketAddressNative group = SocketAddressNative.Create(new IPAddress(bytes, 4, 0), 0);
					error = SocketNative.SetMembership(handle, &group, bytes + 4, 0, optionName == SocketOptionName.AddMembership);
				}
			}
			else if (optionLevel == SocketOptionLevel.IPv6 && membership && optionValue.Length == 20)
			{
				// struct ipv6_mreq: the group and the index of the interface
				fixed (byte* bytes = optionValue)
				{
					SocketAddressNative group = SocketAddressNative.Create(new IPAddress(bytes, 16, 0), 0);
					error = SocketNative.SetMembership(handle, &group, null, BitConverter.ToUInt32(optionValue, 16), optionName == SocketOptionName.AddMembership);
				}
			}
			else if (optionValue.Length == 4) error = SocketNative.SetOption(handle, (int)optionLevel, (int)optionName, BitConverter.ToInt32(optionValue, 0));
			else if (optionValue.Length == 1) error = SocketNative.SetOption(handle, (int)optionLevel, (int)optionName, optionValue[0]);
			else error = (int)SocketError.ProtocolOption;

			if (error != 0) throw Failure(error);
		}

		/// <summary>An option with an object as its value: a <see cref="MulticastOption"/> or an <see cref="IPv6MulticastOption"/> to join or leave a group.</summary>
		public void SetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName, object optionValue)
		{
			nint handle = OpenHandle();
			if (optionValue == null) throw new ArgumentNullException("optionValue");

			bool join = optionName == SocketOptionName.AddMembership;
			if (!join && optionName != SocketOptionName.DropMembership) throw new ArgumentException("The specified value is not valid.", "optionValue");

			int error;
			if (optionLevel == SocketOptionLevel.IP)
			{
				MulticastOption? option = optionValue as MulticastOption;
				if (option == null) throw new ArgumentException("The specified value is not a valid 'MulticastOption'.", "optionValue");

				SocketAddressNative group = SocketAddressNative.Create(option.Group, 0);
				IPAddress? local = option.LocalAddress;
				if (local != null && local.AddressFamily == AddressFamily.InterNetwork)
				{
					uint address = 0;
					local.WriteBytes((byte*)&address);
					error = SocketNative.SetMembership(handle, &group, (byte*)&address, 0, join);
				}
				else error = SocketNative.SetMembership(handle, &group, null, (uint)option.InterfaceIndex, join);
			}
			else if (optionLevel == SocketOptionLevel.IPv6)
			{
				IPv6MulticastOption? option = optionValue as IPv6MulticastOption;
				if (option == null) throw new ArgumentException("The specified value is not a valid 'IPv6MulticastOption'.", "optionValue");

				SocketAddressNative group = SocketAddressNative.Create(option.Group, 0);
				error = SocketNative.SetMembership(handle, &group, null, (uint)option.InterfaceIndex, join);
			}
			else throw new ArgumentException("The specified value is not valid.", "optionValue");

			if (error != 0) throw Failure(error);
		}

		/// <summary>How many routers the packets of the socket pass.</summary>
		public short Ttl
		{
			get => (short)GetOption(_addressFamily == AddressFamily.InterNetworkV6 ? SocketOptionLevel.IPv6 : SocketOptionLevel.IP, SocketOptionName.IpTimeToLive);
			set
			{
				if (value < 0 || value > 255) throw new ArgumentOutOfRangeException("value");
				SetSocketOption(_addressFamily == AddressFamily.InterNetworkV6 ? SocketOptionLevel.IPv6 : SocketOptionLevel.IP, SocketOptionName.IpTimeToLive, (int)value);
			}
		}

		/// <summary>Whether this machine receives the multicast datagrams the socket sends.</summary>
		public bool MulticastLoopback
		{
			get => GetOption(_addressFamily == AddressFamily.InterNetworkV6 ? SocketOptionLevel.IPv6 : SocketOptionLevel.IP, SocketOptionName.MulticastLoopback) != 0;
			set => SetSocketOption(_addressFamily == AddressFamily.InterNetworkV6 ? SocketOptionLevel.IPv6 : SocketOptionLevel.IP, SocketOptionName.MulticastLoopback, value);
		}

		/// <summary>Whether datagrams must not be split on their way. An option of IPv4 that not every system has.</summary>
		public bool DontFragment
		{
			get
			{
				if (_addressFamily != AddressFamily.InterNetwork) throw new NotSupportedException("This protocol version is not supported.");
				return GetOption(SocketOptionLevel.IP, SocketOptionName.DontFragment) != 0;
			}
			set
			{
				if (_addressFamily != AddressFamily.InterNetwork) throw new NotSupportedException("This protocol version is not supported.");
				SetSocketOption(SocketOptionLevel.IP, SocketOptionName.DontFragment, value);
			}
		}
	}
}
