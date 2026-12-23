using System.Collections;
using System.Collections.Generic;
using System.Threading;

namespace System.Net.Sockets
{
	/// <summary>
	/// A network socket, built on the functions of il2x_socket.h.
	///
	/// Deviations from .NET:
	/// - Only what a program needs for the internet protocol is there: TCP and UDP over IPv4 and IPv6 with
	///   the calls that wait (Bind, Listen, Accept, Connect, Send, Receive, Shutdown, Poll; for datagrams
	///   SendTo and ReceiveFrom, see SocketDatagram.cs) and their asynchronous forms (AcceptAsync,
	///   ConnectAsync, SendAsync, ReceiveAsync, SendToAsync, ReceiveFromAsync; see SocketAsync.cs). There
	///   are no Begin... methods and no SocketAsyncEventArgs, no Select for several sockets, and
	///   SocketFlags other than None are not supported.
	/// - The options are those of <see cref="SocketOptionName"/>; they have integer values, but for the
	///   multicast groups.
	/// - A socket that was not closed stays open until the program ends: the class has no finalizer.
	/// - Closing a socket wakes up threads that wait in Accept or Receive for it where the operating system
	///   can do that (Windows, Linux, and for connections everywhere). Which error their call ends with
	///   depends on the system, as it does in .NET.
	/// - After a Connect that failed the socket may not be usable for another attempt on systems other than
	///   Windows and Linux; .NET replaces the socket of the system behind the object there.
	/// </summary>
	public unsafe partial class Socket : IDisposable
	{
		private const string TypeName = "System.Net.Sockets.Socket";

		private nint _handle;
		private int _closed; // 0 or 1; set once, by the thread that closes the socket of the system
		private readonly AddressFamily _addressFamily;
		private readonly SocketType _socketType;
		private readonly ProtocolType _protocolType;
		private bool _isConnected;
		private bool _isDisconnected; // Shutdown was called
		private bool _isBound;
		private bool _isListening;
		private bool _blocking = true;
		private EndPoint? _remoteEndPoint;

		// Since the first asynchronous operation of the socket, the socket of the system does not wait any
		// more (see SocketAsync.cs). The calls that wait then do so themselves: they wait until the socket
		// is ready and try again.
		private bool _nativeNonBlocking;

		// Tells the engine of the asynchronous operations that a socket is closed. Set when the first such
		// operation of the program starts: programs without them have nothing of the engine.
		private static Action<Socket>? s_abandon;

		private static int s_supportsIPv4; // 0 not known yet, 1 yes, 2 no
		private static int s_supportsIPv6;

		/// <summary>A socket for IPv6 that also takes IPv4 addresses (see <see cref="DualMode"/>); one for IPv4 on systems without IPv6.</summary>
		public Socket(SocketType socketType, ProtocolType protocolType)
			: this(OSSupportsIPv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork, socketType, protocolType)
		{
			if (_addressFamily == AddressFamily.InterNetworkV6) DualMode = true;
		}

		public Socket(AddressFamily addressFamily, SocketType socketType, ProtocolType protocolType)
		{
			nint handle = SocketNative.InvalidHandle;
			int error = SocketNative.Create((int)addressFamily, (int)socketType, (int)protocolType, &handle);
			if (error != 0) throw new SocketException(error);

			_handle = handle;
			_addressFamily = addressFamily;
			_socketType = socketType;
			_protocolType = protocolType;
		}

		/// <summary>The socket of a connection that Accept took.</summary>
		private Socket(nint handle, Socket listener, EndPoint remoteEndPoint)
		{
			_handle = handle;
			_addressFamily = listener._addressFamily;
			_socketType = listener._socketType;
			_protocolType = listener._protocolType;
			_isConnected = true;
			_isBound = true;
			_remoteEndPoint = remoteEndPoint;
		}

		public static bool OSSupportsIPv4 => Supports(ref s_supportsIPv4, AddressFamily.InterNetwork);
		public static bool OSSupportsIPv6 => Supports(ref s_supportsIPv6, AddressFamily.InterNetworkV6);

		/// <summary>Whether a socket of the family can be created; found out once by creating one.</summary>
		private static bool Supports(ref int state, AddressFamily family)
		{
			if (state == 0)
			{
				nint handle = SocketNative.InvalidHandle;
				bool supported = SocketNative.Create((int)family, (int)SocketType.Stream, (int)ProtocolType.Tcp, &handle) == 0;
				if (supported) SocketNative.Close(handle);
				state = supported ? 1 : 2;
			}
			return state == 1;
		}

		// ---- state ----

		public AddressFamily AddressFamily => _addressFamily;
		public SocketType SocketType => _socketType;
		public ProtocolType ProtocolType => _protocolType;

		/// <summary>The socket of the operating system.</summary>
		public IntPtr Handle => _handle;

		/// <summary>
		/// Whether the socket was connected when it was last used. As in .NET, that the other side has
		/// gone is only noticed by sending or receiving.
		/// </summary>
		public bool Connected => _isConnected && _closed == 0;

		public bool IsBound => _isBound;

		/// <summary>The handle, or an ObjectDisposedException when the socket was closed.</summary>
		private nint OpenHandle()
		{
			if (_closed != 0) throw new ObjectDisposedException(TypeName);
			return _handle;
		}

		/// <summary>The exception of a function of the system that failed, after recording what the failure means for the socket.</summary>
		internal SocketException Failure(int error)
		{
			// where the system has no error of its own for a time limit, a call that waits ends as if it could not wait
			if (error == (int)SocketError.WouldBlock && _blocking) error = (int)SocketError.TimedOut;

			if (error != (int)SocketError.WouldBlock && error != (int)SocketError.IOPending
				&& error != (int)SocketError.NoBufferSpaceAvailable && error != (int)SocketError.TimedOut)
			{
				_isConnected = false;
			}
			return new SocketException(error);
		}

		/// <summary>Whether the calls of the socket wait. Without waiting, a call that would have to is a SocketException (WouldBlock).</summary>
		public bool Blocking
		{
			get => _blocking;
			set
			{
				nint handle = OpenHandle();
				if (!_nativeNonBlocking)
				{
					int error = SocketNative.SetBlocking(handle, value);
					if (error != 0) throw Failure(error);
				}
				_blocking = value;
			}
		}

		/// <summary>The number of bytes that can be received without waiting.</summary>
		public int Available
		{
			get
			{
				int available = 0;
				int error = SocketNative.Available(OpenHandle(), &available);
				if (error != 0) throw Failure(error);
				return available;
			}
		}

		/// <summary>The address the socket is bound to: null before Bind, Connect or Accept gave it one.</summary>
		public EndPoint? LocalEndPoint
		{
			get
			{
				nint handle = OpenHandle();
				if (!_isBound && !_isConnected) return null;

				SocketAddressNative address = default;
				int error = SocketNative.LocalAddress(handle, &address);
				if (error != 0) throw Failure(error);
				return SocketAddressNative.ToEndPoint(&address);
			}
		}

		/// <summary>
		/// The address the socket is connected to, as the system reports it (an IPv4 address in its IPv6
		/// form for a dual mode socket); null when the socket is not connected. As in .NET, the address
		/// is asked for when the property is first read and kept from then on.
		/// </summary>
		public EndPoint? RemoteEndPoint
		{
			get
			{
				nint handle = OpenHandle();
				if (_remoteEndPoint == null)
				{
					if (!_isConnected) return null;

					SocketAddressNative address = default;
					int error = SocketNative.RemoteAddress(handle, &address);
					if (error != 0) throw Failure(error);
					_remoteEndPoint = SocketAddressNative.ToEndPoint(&address);
				}
				return _remoteEndPoint;
			}
		}

		// ---- addresses ----

		/// <summary>The address in the form of the family of this socket.</summary>
		private SocketAddressNative ToNative(EndPoint endPoint, string parameterName)
		{
			if (endPoint == null) throw new ArgumentNullException(parameterName);
			IPEndPoint? ipEndPoint = endPoint as IPEndPoint;
			if (ipEndPoint == null) throw new NotSupportedException("Only IPEndPoint addresses are supported.");

			// A socket for both versions of the protocol knows IPv4 addresses in their IPv6 form. Any other
			// address of another family is passed on as it is: the system refuses it, with an error of its own.
			IPAddress address = ipEndPoint.Address;
			if (address.AddressFamily == AddressFamily.InterNetwork && _addressFamily == AddressFamily.InterNetworkV6 && DualMode)
			{
				address = address.MapToIPv6();
			}
			return SocketAddressNative.Create(address, ipEndPoint.Port);
		}

		// ---- servers ----

		public void Bind(EndPoint localEP)
		{
			nint handle = OpenHandle();
			SocketAddressNative address = ToNative(localEP, "localEP");
			int error = SocketNative.Bind(handle, &address);
			if (error != 0) throw Failure(error);
			_isBound = true;
		}

		/// <summary>Starts taking connections, with as long a queue of waiting ones as the system allows.</summary>
		public void Listen() => Listen(int.MaxValue);

		public void Listen(int backlog)
		{
			int error = SocketNative.Listen(OpenHandle(), backlog);
			if (error != 0) throw Failure(error);
			_isListening = true;
		}

		/// <summary>Waits for a connection and returns its socket.</summary>
		public Socket Accept()
		{
			nint handle = OpenHandle();
			if (!_isBound) throw new InvalidOperationException("You must call the Bind method before performing this operation.");
			if (!_isListening) throw new InvalidOperationException("You must call the Listen method before performing this operation.");

			nint accepted = SocketNative.InvalidHandle;
			SocketAddressNative remote = default;
			int error = SocketNative.Accept(handle, &accepted, &remote);
			while (error == (int)SocketError.WouldBlock && WaitsItself)
			{
				error = WaitUntilReady(handle, SelectMode.SelectRead, 0);
				if (error == 0) error = SocketNative.Accept(handle, &accepted, &remote);
			}
			if (error != 0) throw Failure(error);
			return _nativeNonBlocking ? CreateAccepted(accepted, &remote) : new Socket(accepted, this, SocketAddressNative.ToEndPoint(&remote));
		}

		/// <summary>Whether a call that waits has to do the waiting: the socket of the system does not wait any more, see <see cref="_nativeNonBlocking"/>.</summary>
		private bool WaitsItself => _nativeNonBlocking && _blocking;

		/// <summary>
		/// Waits until the socket can be read from or written to, for at most the given number of
		/// milliseconds (0: without limit). Returns 0, or the error: TimedOut when the time is over.
		/// </summary>
		private static int WaitUntilReady(nint handle, SelectMode mode, int milliseconds)
		{
			bool ready = false;
			int microseconds = milliseconds <= 0 || milliseconds > int.MaxValue / 1000 ? -1 : milliseconds * 1000;
			int error = SocketNative.Poll(handle, microseconds, (int)mode, &ready);
			if (error != 0) return error;
			return ready ? 0 : (int)SocketError.TimedOut;
		}

		/// <summary>Waits until a connection that is being made is there or has failed. Returns 0 or the error.</summary>
		private static int WaitUntilConnected(nint handle)
		{
			while (true)
			{
				// a connection that could not be made is an error of the socket on some systems, and makes it writable on others
				bool ready = false;
				int error = SocketNative.Poll(handle, 20000, (int)SelectMode.SelectWrite, &ready);
				if (error != 0) return error;
				if (ready) break;
				error = SocketNative.Poll(handle, 0, (int)SelectMode.SelectError, &ready);
				if (error != 0) return error;
				if (ready) break;
			}

			int pending = 0;
			int optionError = SocketNative.GetOption(handle, (int)SocketOptionLevel.Socket, (int)SocketOptionName.Error, &pending);
			return optionError != 0 ? optionError : pending;
		}

		// ---- clients ----

		public void Connect(EndPoint remoteEP)
		{
			nint handle = OpenHandle();
			if (remoteEP == null) throw new ArgumentNullException("remoteEP");
			if (_isDisconnected) throw new InvalidOperationException("Once the socket has been disconnected, it cannot be connected again.");
			if (_isListening) throw new InvalidOperationException("You may not perform this operation after calling the Listen method.");
			if (_isConnected) throw new SocketException(SocketError.IsConnected);

			SocketAddressNative address = ToNative(remoteEP, "remoteEP");
			int error = SocketNative.Connect(handle, &address);
			if (error == (int)SocketError.WouldBlock && WaitsItself) error = WaitUntilConnected(handle);
			if (error != 0) throw Failure(error);

			_isConnected = true;
			_isBound = true;
			_remoteEndPoint = null;
		}

		public void Connect(IPAddress address, int port)
		{
			if (address == null) throw new ArgumentNullException("address");
			Connect(new IPEndPoint(address, port));
		}

		/// <summary>Connects to the first address of the host that takes the connection.</summary>
		public void Connect(string host, int port)
		{
			if (host == null) throw new ArgumentNullException("host");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");

			IPAddress? address;
			if (IPAddress.TryParse(host, out address)) Connect(new IPEndPoint(address!, port));
			else Connect(Dns.GetHostAddresses(host), port);
		}

		/// <summary>Connects to the first of the addresses that takes the connection; addresses this socket cannot reach are left out.</summary>
		public void Connect(IPAddress[] addresses, int port)
		{
			if (addresses == null) throw new ArgumentNullException("addresses");
			if (addresses.Length == 0) throw new ArgumentException("The number of specified IP addresses has to be greater than 0.", "addresses");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");

			SocketException? last = null;
			bool dualMode = _addressFamily == AddressFamily.InterNetworkV6 && DualMode;
			for (int i = 0; i < addresses.Length; ++i)
			{
				IPAddress address = addresses[i];
				if (address.AddressFamily != _addressFamily && !(dualMode && address.AddressFamily == AddressFamily.InterNetwork)) continue;
				try
				{
					Connect(new IPEndPoint(address, port));
					return;
				}
				catch (SocketException exception)
				{
					last = exception;
				}
			}
			throw last ?? new SocketException(SocketError.AddressFamilyNotSupported);
		}

		// ---- data ----

		private static void CheckFlags(SocketFlags socketFlags)
		{
			if (socketFlags != SocketFlags.None) throw new NotSupportedException("Socket flags are not supported.");
		}

		private static void CheckRange(byte[] buffer, int offset, int size)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException("offset");
			if (size < 0 || size > buffer.Length - offset) throw new ArgumentOutOfRangeException("size");
		}

		private int SendCore(byte* buffer, int count, out SocketError errorCode)
		{
			nint handle = OpenHandle();
			int sent = 0;
			int error = SocketNative.Send(handle, buffer, count, &sent);
			if (WaitsItself)
			{
				// all of the bytes are sent, however many the system takes at a time
				int total = sent;
				while (error == (int)SocketError.WouldBlock || (error == 0 && total < count))
				{
					error = WaitUntilReady(handle, SelectMode.SelectWrite, SendTimeout);
					if (error != 0) break;
					error = SocketNative.Send(handle, buffer + total, count - total, &sent);
					total += sent;
				}
				sent = total;
			}
			if (error != 0)
			{
				errorCode = Failure(error).SocketErrorCode;
				return sent;
			}
			errorCode = SocketError.Success;
			return sent;
		}

		private int ReceiveCore(byte* buffer, int count, out SocketError errorCode)
		{
			nint handle = OpenHandle();
			int received = 0;
			int error = SocketNative.Receive(handle, buffer, count, &received);
			while (error == (int)SocketError.WouldBlock && WaitsItself)
			{
				error = WaitUntilReady(handle, SelectMode.SelectRead, ReceiveTimeout);
				if (error == 0) error = SocketNative.Receive(handle, buffer, count, &received);
			}
			if (error != 0)
			{
				errorCode = Failure(error).SocketErrorCode;
				return 0;
			}
			errorCode = SocketError.Success;
			return received;
		}

		/// <summary>
		/// Sends the bytes and returns how many were sent: all of them when the socket waits (the default),
		/// what the system took at once when it does not.
		/// </summary>
		public int Send(byte[] buffer) => Send(buffer, 0, buffer != null ? buffer.Length : 0, SocketFlags.None);

		public int Send(byte[] buffer, SocketFlags socketFlags) => Send(buffer, 0, buffer != null ? buffer.Length : 0, socketFlags);

		public int Send(byte[] buffer, int size, SocketFlags socketFlags) => Send(buffer, 0, size, socketFlags);

		public int Send(byte[] buffer, int offset, int size, SocketFlags socketFlags)
		{
			SocketError errorCode;
			int sent = Send(buffer, offset, size, socketFlags, out errorCode);
			if (errorCode != SocketError.Success) throw new SocketException(errorCode);
			return sent;
		}

		public int Send(byte[] buffer, int offset, int size, SocketFlags socketFlags, out SocketError errorCode)
		{
			CheckRange(buffer, offset, size);
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return SendCore(start + offset, size, out errorCode);
			}
		}

		public int Send(ReadOnlySpan<byte> buffer) => Send(buffer, SocketFlags.None);

		public int Send(ReadOnlySpan<byte> buffer, SocketFlags socketFlags)
		{
			SocketError errorCode;
			int sent = Send(buffer, socketFlags, out errorCode);
			if (errorCode != SocketError.Success) throw new SocketException(errorCode);
			return sent;
		}

		public int Send(ReadOnlySpan<byte> buffer, SocketFlags socketFlags, out SocketError errorCode)
		{
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return SendCore(start, buffer.Length, out errorCode);
			}
		}

		/// <summary>
		/// Waits for data and returns how many bytes were received: at least one, and 0 when the other side
		/// has closed the connection.
		/// </summary>
		public int Receive(byte[] buffer) => Receive(buffer, 0, buffer != null ? buffer.Length : 0, SocketFlags.None);

		public int Receive(byte[] buffer, SocketFlags socketFlags) => Receive(buffer, 0, buffer != null ? buffer.Length : 0, socketFlags);

		public int Receive(byte[] buffer, int size, SocketFlags socketFlags) => Receive(buffer, 0, size, socketFlags);

		public int Receive(byte[] buffer, int offset, int size, SocketFlags socketFlags)
		{
			SocketError errorCode;
			int received = Receive(buffer, offset, size, socketFlags, out errorCode);
			if (errorCode != SocketError.Success) throw new SocketException(errorCode);
			return received;
		}

		public int Receive(byte[] buffer, int offset, int size, SocketFlags socketFlags, out SocketError errorCode)
		{
			CheckRange(buffer, offset, size);
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return ReceiveCore(start + offset, size, out errorCode);
			}
		}

		public int Receive(Span<byte> buffer) => Receive(buffer, SocketFlags.None);

		public int Receive(Span<byte> buffer, SocketFlags socketFlags)
		{
			SocketError errorCode;
			int received = Receive(buffer, socketFlags, out errorCode);
			if (errorCode != SocketError.Success) throw new SocketException(errorCode);
			return received;
		}

		public int Receive(Span<byte> buffer, SocketFlags socketFlags, out SocketError errorCode)
		{
			CheckFlags(socketFlags);
			fixed (byte* start = buffer)
			{
				return ReceiveCore(start, buffer.Length, out errorCode);
			}
		}

		/// <summary>Whether the socket can be read from or written to, or has an error, within the given time in microseconds (negative: no limit).</summary>
		public bool Poll(int microSeconds, SelectMode mode)
		{
			bool ready = false;
			int error = SocketNative.Poll(OpenHandle(), microSeconds, (int)mode, &ready);
			if (error != 0) throw Failure(error);
			return ready;
		}

		public bool Poll(TimeSpan timeout, SelectMode mode)
		{
			long microseconds = timeout.Ticks / 10;
			if (microseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout");
			return Poll(microseconds < 0 ? -1 : (int)microseconds, mode);
		}

		/// <summary>
		/// Waits until at least one of the sockets is ready. Each list is replaced with the sockets that are
		/// ready for that kind of event. <paramref name="microSeconds"/> is the time to wait (negative: no limit).
		/// </summary>
		public static void Select(IList? checkRead, IList? checkWrite, IList? checkError, int microSeconds)
		{
			int count = 0;
			if (checkRead != null) count += checkRead.Count;
			if (checkWrite != null) count += checkWrite.Count;
			if (checkError != null) count += checkError.Count;
			if (count == 0) throw new ArgumentNullException("checkRead");

			nint* handles = stackalloc nint[count];
			int* events = stackalloc int[count];
			Socket?[] sockets = new Socket[count];
			int index = 0;

			if (checkRead != null)
			{
				for (int i = 0; i != checkRead.Count; ++i)
				{
					Socket? socket = checkRead[i] as Socket;
					if (socket == null) throw new ArgumentException("The list may only contain Socket instances.");
					handles[index] = socket.OpenHandle();
					events[index] = 1;
					sockets[index] = socket;
					++index;
				}
			}
			if (checkWrite != null)
			{
				for (int i = 0; i != checkWrite.Count; ++i)
				{
					Socket? socket = checkWrite[i] as Socket;
					if (socket == null) throw new ArgumentException("The list may only contain Socket instances.");
					handles[index] = socket.OpenHandle();
					events[index] = 2;
					sockets[index] = socket;
					++index;
				}
			}
			if (checkError != null)
			{
				for (int i = 0; i != checkError.Count; ++i)
				{
					Socket? socket = checkError[i] as Socket;
					if (socket == null) throw new ArgumentException("The list may only contain Socket instances.");
					handles[index] = socket.OpenHandle();
					events[index] = 4;
					sockets[index] = socket;
					++index;
				}
			}

			int milliseconds = microSeconds < 0 ? -1 : microSeconds / 1000;
			int ready = 0;
			int error = SocketNative.Select(handles, events, count, milliseconds, &ready);
			if (error != 0) throw new SocketException(error);

			List<Socket> readReady = new List<Socket>();
			List<Socket> writeReady = new List<Socket>();
			List<Socket> errorReady = new List<Socket>();
			for (int i = 0; i != count; ++i)
			{
				int found = events[i];
				if (found == 0) continue;
				Socket socket = sockets[i]!;
				if ((found & 1) != 0) readReady.Add(socket);
				if ((found & 2) != 0) writeReady.Add(socket);
				if ((found & 4) != 0) errorReady.Add(socket);
			}

			if (checkRead != null)
			{
				checkRead.Clear();
				for (int i = 0; i != readReady.Count; ++i) checkRead.Add(readReady[i]);
			}
			if (checkWrite != null)
			{
				checkWrite.Clear();
				for (int i = 0; i != writeReady.Count; ++i) checkWrite.Add(writeReady[i]);
			}
			if (checkError != null)
			{
				checkError.Clear();
				for (int i = 0; i != errorReady.Count; ++i) checkError.Add(errorReady[i]);
			}
		}

		/// <summary>
		/// Low-level control of the socket. Deviation from .NET: only the Windows SIO_UDP_CONNRESET
		/// request (-1744830452) is accepted (as a no-op); other codes throw <see cref="SocketException"/>.
		/// </summary>
		public int IOControl(int ioControlCode, byte[]? optionInValue, byte[]? optionOutValue)
		{
			_ = optionInValue;
			_ = optionOutValue;
			OpenHandle();
			if (ioControlCode == -1744830452) return 0;
			throw new SocketException(SocketError.InvalidArgument);
		}

		// ---- options ----

		public void SetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName, int optionValue)
		{
			nint handle = OpenHandle();
			int error;
			if (optionLevel == SocketOptionLevel.IP && optionName == SocketOptionName.MulticastInterface)
			{
				// the address of the interface in the order of the network, the way its bytes are in memory
				error = SocketNative.SetMulticastInterface(handle, (byte*)&optionValue);
			}
			else error = SocketNative.SetOption(handle, (int)optionLevel, (int)optionName, optionValue);
			if (error != 0) throw Failure(error);
			if (optionLevel == SocketOptionLevel.Socket)
			{
				if (optionName == SocketOptionName.ReceiveTimeout) receiveTimeout = optionValue;
				else if (optionName == SocketOptionName.SendTimeout) sendTimeout = optionValue;
			}
		}

		// The two timeouts as the program set them, -1 while it has not. They are what it reads back, as in
		// .NET: Linux keeps such a time in ticks of its clock and gives 252 for 250 where a tick is 4 ms.
		private int receiveTimeout = -1;
		private int sendTimeout = -1;

		public void SetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName, bool optionValue)
		{
			SetSocketOption(optionLevel, optionName, optionValue ? 1 : 0);
		}

		/// <summary>The value of an option, as a boxed int.</summary>
		public object? GetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName)
		{
			return GetOption(optionLevel, optionName);
		}

		private int GetOption(SocketOptionLevel optionLevel, SocketOptionName optionName)
		{
			if (optionLevel == SocketOptionLevel.Socket)
			{
				if (optionName == SocketOptionName.ReceiveTimeout && receiveTimeout >= 0) { OpenHandle(); return receiveTimeout; }
				if (optionName == SocketOptionName.SendTimeout && sendTimeout >= 0) { OpenHandle(); return sendTimeout; }
			}
			int value = 0;
			int error = SocketNative.GetOption(OpenHandle(), (int)optionLevel, (int)optionName, &value);
			if (error != 0) throw Failure(error);
			return value;
		}

		/// <summary>Whether small pieces of data are sent at once instead of being collected (the Nagle algorithm is off).</summary>
		public bool NoDelay
		{
			get => GetOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay) != 0;
			set => SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, value);
		}

		/// <summary>
		/// How long Receive waits, in milliseconds; 0 or -1 for no limit. A Receive that takes longer is a
		/// SocketException with SocketError.TimedOut.
		/// </summary>
		public int ReceiveTimeout
		{
			get => GetOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout);
			set
			{
				if (value < -1) throw new ArgumentOutOfRangeException("value");
				SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout, value == -1 ? 0 : value);
			}
		}

		/// <summary>How long Send waits, in milliseconds; 0 or -1 for no limit.</summary>
		public int SendTimeout
		{
			get => GetOption(SocketOptionLevel.Socket, SocketOptionName.SendTimeout);
			set
			{
				if (value < -1) throw new ArgumentOutOfRangeException("value");
				SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendTimeout, value == -1 ? 0 : value);
			}
		}

		public int ReceiveBufferSize
		{
			get => GetOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer);
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value");
				SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveBuffer, value);
			}
		}

		public int SendBufferSize
		{
			get => GetOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer);
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value");
				SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendBuffer, value);
			}
		}

		public bool EnableBroadcast
		{
			get => GetOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast) != 0;
			set => SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, value);
		}

		/// <summary>Deviation from .NET: stored only; the native runtime has no SO_DONTROUTE.</summary>
		public bool DontRoute
		{
			get => false;
			set { _ = value; }
		}

		/// <summary>Whether no other socket can be bound to the same port. An option of Windows; elsewhere a SocketException.</summary>
		public bool ExclusiveAddressUse
		{
			get => GetOption(SocketOptionLevel.Socket, SocketOptionName.ExclusiveAddressUse) != 0;
			set
			{
				if (_isBound) throw new InvalidOperationException("The socket must not be bound or connected.");
				SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ExclusiveAddressUse, value);
			}
		}

		/// <summary>Whether a socket for IPv6 also works with IPv4 addresses, which it knows in their IPv6 form (::ffff:a.b.c.d).</summary>
		public bool DualMode
		{
			get
			{
				if (_addressFamily != AddressFamily.InterNetworkV6) return false;
				return GetOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only) == 0;
			}
			set
			{
				if (_addressFamily != AddressFamily.InterNetworkV6) throw new NotSupportedException("This protocol version is not supported.");
				SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only, value ? 0 : 1);
			}
		}

		// ---- the end ----

		/// <summary>Ends receiving, sending or both. Ending sending tells the other side that no more data follows.</summary>
		public void Shutdown(SocketShutdown how)
		{
			int error = SocketNative.Shutdown(OpenHandle(), (int)how);
			if (error != 0) throw Failure(error);
			_isConnected = false;
			_isDisconnected = true;
		}

		public void Close() => Dispose();

		/// <summary>Closes the socket. Deviation from .NET: the time to wait for unsent data is the one of the system.</summary>
		public void Close(int timeout)
		{
			if (timeout < -1) throw new ArgumentOutOfRangeException("timeout");
			Dispose();
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			// only one thread closes the socket of the system: its number can be given to a new socket right away
			if (Interlocked.Exchange(ref _closed, 1) != 0) return;
			_isConnected = false;
			_isListening = false;

			// asynchronous operations that wait for the socket end first
			Action<Socket>? abandon = Volatile.Read(ref s_abandon);
			if (abandon != null) abandon(this);

			SocketNative.Close(_handle);
		}
	}
}
