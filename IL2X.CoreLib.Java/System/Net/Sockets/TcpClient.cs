namespace System.Net.Sockets
{
	/// <summary>
	/// A TCP connection.
	///
	/// Deviations from .NET:
	/// - There is no BeginConnect; ConnectAsync is in SocketAsync.cs.
	/// - A client that was created without an address family gets its socket when it connects or when
	///   <see cref="Client"/> is first asked for, not when it is created. As in .NET it is a socket for
	///   both versions of the protocol (see <see cref="Socket.DualMode"/>), so an IPv4 address it is
	///   connected to is reported in its IPv6 form. Connecting to a host with several addresses uses a new
	///   socket for every attempt: on some systems a socket is of no use after a connection that failed.
	/// </summary>
	public partial class TcpClient : IDisposable
	{
		private AddressFamily _family;
		private Socket? _clientSocket;
		private NetworkStream? _dataStream;
		private bool _active;
		private bool _disposed;

		public TcpClient()
		{
			_family = AddressFamily.Unknown;
		}

		public TcpClient(AddressFamily family)
		{
			if (family != AddressFamily.InterNetwork && family != AddressFamily.InterNetworkV6 && family != AddressFamily.Unknown)
			{
				throw new ArgumentException("The specified value is not valid in the 'AddressFamily' enumeration.", "family");
			}
			_family = family;
			if (family != AddressFamily.Unknown) _clientSocket = new Socket(family, SocketType.Stream, ProtocolType.Tcp);
		}

		/// <summary>A client whose socket is bound to a local address.</summary>
		public TcpClient(IPEndPoint localEP)
		{
			if (localEP == null) throw new ArgumentNullException("localEP");
			_family = localEP.AddressFamily;
			_clientSocket = new Socket(_family, SocketType.Stream, ProtocolType.Tcp);
			_clientSocket.Bind(localEP);
		}

		/// <summary>A client that is connected to the first address of the host that takes the connection.</summary>
		public TcpClient(string hostname, int port)
		{
			if (hostname == null) throw new ArgumentNullException("hostname");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			_family = AddressFamily.Unknown;
			try
			{
				Connect(hostname, port);
			}
			catch
			{
				if (_clientSocket != null) _clientSocket.Close();
				throw;
			}
		}

		/// <summary>The client of a connection a listener accepted.</summary>
		internal TcpClient(Socket acceptedSocket)
		{
			_clientSocket = acceptedSocket;
			_family = acceptedSocket.AddressFamily;
			_active = true;
		}

		/// <summary>Whether a connection has been made.</summary>
		protected bool Active
		{
			get => _active;
			set => _active = value;
		}

		public Socket Client
		{
			get
			{
				Socket? socket = _clientSocket;
				if (socket == null && !_disposed)
				{
					socket = CreateSocket(_family);
					_clientSocket = socket;
					_family = socket.AddressFamily;
				}
				return socket!;
			}
			set
			{
				_clientSocket = value;
				_family = value != null ? value.AddressFamily : AddressFamily.Unknown;
				_dataStream = null;
			}
		}

		/// <summary>A socket of the family; without a family one for both versions of the protocol, or for IPv4 where there is no IPv6.</summary>
		private static Socket CreateSocket(AddressFamily family)
		{
			if (family == AddressFamily.Unknown) return new Socket(SocketType.Stream, ProtocolType.Tcp);
			return new Socket(family, SocketType.Stream, ProtocolType.Tcp);
		}

		public bool Connected => _clientSocket != null && _clientSocket.Connected;

		public int Available => Client.Available;

		public bool NoDelay
		{
			get => Client.NoDelay;
			set => Client.NoDelay = value;
		}

		public int ReceiveTimeout
		{
			get => Client.ReceiveTimeout;
			set => Client.ReceiveTimeout = value;
		}

		public int SendTimeout
		{
			get => Client.SendTimeout;
			set => Client.SendTimeout = value;
		}

		public int ReceiveBufferSize
		{
			get => Client.ReceiveBufferSize;
			set => Client.ReceiveBufferSize = value;
		}

		public int SendBufferSize
		{
			get => Client.SendBufferSize;
			set => Client.SendBufferSize = value;
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("System.Net.Sockets.TcpClient");
		}

		public void Connect(IPEndPoint remoteEP)
		{
			ThrowIfDisposed();
			if (remoteEP == null) throw new ArgumentNullException("remoteEP");

			if (_clientSocket == null)
			{
				_clientSocket = CreateSocket(_family);
				_family = _clientSocket.AddressFamily;
			}
			_clientSocket.Connect(remoteEP);
			_active = true;
		}

		public void Connect(IPAddress address, int port)
		{
			if (address == null) throw new ArgumentNullException("address");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			Connect(new IPEndPoint(address, port));
		}

		/// <summary>Connects to the first address of the host that takes the connection.</summary>
		public void Connect(string hostname, int port)
		{
			ThrowIfDisposed();
			if (hostname == null) throw new ArgumentNullException("hostname");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			if (_active) throw new SocketException(SocketError.IsConnected);

			IPAddress? literal;
			IPAddress[] addresses = IPAddress.TryParse(hostname, out literal) ? new IPAddress[] { literal! } : Dns.GetHostAddresses(hostname);
			Connect(addresses, port);
		}

		/// <summary>Connects to the first of the addresses that takes the connection.</summary>
		public void Connect(IPAddress[] ipAddresses, int port)
		{
			ThrowIfDisposed();
			if (ipAddresses == null) throw new ArgumentNullException("ipAddresses");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			if (_active) throw new SocketException(SocketError.IsConnected);

			// with a socket: only the addresses it can reach
			if (_clientSocket != null)
			{
				_clientSocket.Connect(ipAddresses, port);
				_active = true;
				return;
			}

			// without one: a socket of its own for every address, kept when the connection is made
			SocketException? last = null;
			for (int i = 0; i < ipAddresses.Length; ++i)
			{
				IPAddress address = ipAddresses[i];
				if (_family != AddressFamily.Unknown && address.AddressFamily != _family) continue;

				Socket? socket = null;
				try
				{
					socket = CreateSocket(_family);
					socket.Connect(new IPEndPoint(address, port));
					_clientSocket = socket;
					_family = socket.AddressFamily;
					_active = true;
					return;
				}
				catch (SocketException exception)
				{
					last = exception;
					if (socket != null) socket.Close();
				}
			}
			throw last ?? new SocketException(SocketError.NotConnected);
		}

		/// <summary>The stream of the connection. It owns the socket: closing the stream closes the connection.</summary>
		public NetworkStream GetStream()
		{
			ThrowIfDisposed();
			if (_clientSocket == null || !_clientSocket.Connected) throw new InvalidOperationException("The operation is not allowed on non-connected sockets.");

			NetworkStream? stream = _dataStream;
			if (stream == null)
			{
				stream = new NetworkStream(_clientSocket, true);
				_dataStream = stream;
			}
			return stream;
		}

		public void Close() => Dispose();

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (_disposed) return;
			_disposed = true;

			// the stream closes the socket; without a stream the socket is closed directly
			NetworkStream? stream = _dataStream;
			if (stream != null)
			{
				stream.Dispose();
			}
			else
			{
				Socket? socket = _clientSocket;
				if (socket != null)
				{
					try
					{
						socket.Shutdown(SocketShutdown.Both);
					}
					catch (SocketException)
					{
					}
					catch (ObjectDisposedException)
					{
					}
					socket.Close();
				}
			}
			_clientSocket = null;
		}
	}
}
