using System.Runtime.InteropServices;

namespace System.Net.Sockets
{
	/// <summary>
	/// Waits for TCP connections on an address and a port.
	///
	/// Deviations from .NET: there are no Begin... methods (the Accept...Async methods are in
	/// SocketAsync.cs), and AllowNatTraversal is not there.
	/// </summary>
	public partial class TcpListener : IDisposable
	{
		private readonly IPEndPoint _serverSocketEP;
		private Socket? _serverSocket;
		private bool _active;
		private bool _exclusiveAddressUse;

		public TcpListener(IPEndPoint localEP)
		{
			if (localEP == null) throw new ArgumentNullException("localEP");
			_serverSocketEP = localEP;
			_serverSocket = new Socket(localEP.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		}

		/// <param name="port">The port to listen on; 0 lets the system pick a free one, see <see cref="LocalEndpoint"/>.</param>
		public TcpListener(IPAddress localaddr, int port)
		{
			if (localaddr == null) throw new ArgumentNullException("localaddr");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			_serverSocketEP = new IPEndPoint(localaddr, port);
			_serverSocket = new Socket(_serverSocketEP.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
		}

		/// <summary>A listener for the port on all addresses of the machine, IPv6 and IPv4 ones where the system has both.</summary>
		public static TcpListener Create(int port)
		{
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");

			if (!Socket.OSSupportsIPv6) return new TcpListener(IPAddress.Any, port);
			var listener = new TcpListener(IPAddress.IPv6Any, port);
			listener.Server.DualMode = true;
			return listener;
		}

		/// <summary>The socket connections arrive at. A new one after <see cref="Stop"/>.</summary>
		public Socket Server
		{
			get
			{
				Socket? socket = _serverSocket;
				if (socket == null)
				{
					socket = new Socket(_serverSocketEP.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
					_serverSocket = socket;
				}
				return socket;
			}
		}

		/// <summary>Whether the listener was started and not stopped since.</summary>
		protected bool Active => _active;

		/// <summary>The address the listener was created for; once started, the one it listens on, with the port the system picked.</summary>
		public EndPoint LocalEndpoint => _active ? _serverSocket!.LocalEndPoint! : _serverSocketEP;

		public bool ExclusiveAddressUse
		{
			get => _exclusiveAddressUse;
			set
			{
				if (_active) throw new InvalidOperationException("The TcpListener must not be listening before performing this operation.");
				Server.ExclusiveAddressUse = value;
				_exclusiveAddressUse = value;
			}
		}

		public void Start() => Start(int.MaxValue);

		/// <param name="backlog">How many connections can wait to be accepted.</param>
		public void Start(int backlog)
		{
			if (backlog < 0) throw new ArgumentOutOfRangeException("backlog");
			if (_active) return;

			Socket socket = Server;

			// Like .NET: systems other than Windows keep a port busy for a while after its listener is gone
			// unless told that the address may be used again, which is what a server that restarts needs.
			if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
				socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
			}

			socket.Bind(_serverSocketEP);
			try
			{
				socket.Listen(backlog);
			}
			catch (SocketException)
			{
				Stop();
				throw;
			}
			_active = true;
		}

		/// <summary>
		/// Stops listening and closes the socket. A thread that waits in an Accept method gets a
		/// SocketException where the system can wake it up, see <see cref="Socket"/>.
		/// </summary>
		public void Stop()
		{
			Socket? socket = _serverSocket;
			_active = false;
			_serverSocket = null;
			if (socket != null) socket.Dispose();
		}

		public void Dispose() => Stop();

		/// <summary>Whether a connection waits to be accepted.</summary>
		public bool Pending()
		{
			if (!_active) throw new InvalidOperationException("Not listening. You must call the Start() method before calling this method.");
			return _serverSocket!.Poll(0, SelectMode.SelectRead);
		}

		/// <summary>Waits for a connection and returns its socket.</summary>
		public Socket AcceptSocket()
		{
			if (!_active) throw new InvalidOperationException("Not listening. You must call the Start() method before calling this method.");
			return _serverSocket!.Accept();
		}

		/// <summary>Waits for a connection.</summary>
		public TcpClient AcceptTcpClient()
		{
			if (!_active) throw new InvalidOperationException("Not listening. You must call the Start() method before calling this method.");
			return new TcpClient(_serverSocket!.Accept());
		}
	}
}
