using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// An HTTP server on the sockets of this library, all of it in C# (what .NET does on systems other than
// Windows, where it uses the HTTP driver of the system).
//
// How it works: a socket listens on every port the prefixes name. Every connection is read by a method that
// waits without a thread (see SocketAsync.cs): it reads the head of a request, hands a context with the
// request and its response to the program (GetContext, GetContextAsync) and, once the program has closed
// the response, reads the next request of the connection.
//
// Deviations from .NET:
// - HTTP/1.1 and HTTP/1.0 only, no HTTPS (a prefix with https is refused), no authentication, no client
//   certificates, no cookies collection, no BeginGetContext/EndGetContext and no timeout manager.
//   WebSockets are supported through HttpListenerContext.AcceptWebSocketAsync (RFC 6455, no wss).
// - The host of a prefix says which addresses of the machine are listened on: "+", "*" and names stand for
//   all of them, "localhost" for the loopback addresses, an address for itself. The Host header of a request
//   is not compared with the prefixes; the port and the path are.
// - No special rights are needed for a prefix (Windows asks for them with the HTTP driver), and a port that
//   another program listens on is an error of Start.
// - Texts of headers are sent as UTF-8.
// - What a program writes to the response of a HEAD request is dropped: the client gets the headers, as
//   HTTP wants it. .NET on Windows refuses the bytes with a ProtocolViolationException.
// - A response that is closed with nothing written and no length set has "Content-Length: 0"; .NET on
//   Windows sends it as an empty chunked body.
// - A request with a header the HTTP driver of Windows finds wrong (a Range that is no range) reaches the
//   program; with .NET on Windows the driver answers it with 400.
// - When a response is closed with fewer bytes written than its length says, the connection is closed
//   (.NET on Windows leaves it open, and the client waits).

namespace System.Net
{
	/// <summary>The versions of HTTP this library knows.</summary>
	public static class HttpVersion
	{
		public static readonly Version Unknown = new Version(0, 0);
		public static readonly Version Version10 = new Version(1, 0);
		public static readonly Version Version11 = new Version(1, 1);
		public static readonly Version Version20 = new Version(2, 0);
		public static readonly Version Version30 = new Version(3, 0);
	}

	/// <summary>An HTTP message that breaks the rules of the protocol.</summary>
	public class ProtocolViolationException : InvalidOperationException
	{
		public ProtocolViolationException()
		{
		}

		public ProtocolViolationException(string? message) : base(message)
		{
		}
	}

	/// <summary>An error of an <see cref="HttpListener"/>.</summary>
	public class HttpListenerException : Win32Exception
	{
		public HttpListenerException() : base(0, "The HTTP listener failed.")
		{
		}

		public HttpListenerException(int errorCode) : base(errorCode)
		{
		}

		public HttpListenerException(int errorCode, string message) : base(errorCode, message)
		{
		}

		public override int ErrorCode => NativeErrorCode;
	}

	/// <summary>The prefixes of the addresses an <see cref="HttpListener"/> answers, like "http://+:8080/".</summary>
	public class HttpListenerPrefixCollection : ICollection<string>
	{
		private readonly HttpListener _listener;
		private readonly List<string> _prefixes = new List<string>();

		internal HttpListenerPrefixCollection(HttpListener listener)
		{
			_listener = listener;
		}

		public int Count => _prefixes.Count;
		public bool IsSynchronized => false;
		public bool IsReadOnly => false;

		public void Add(string uriPrefix)
		{
			_listener.AddPrefix(uriPrefix);
			_prefixes.Add(uriPrefix);
		}

		public bool Contains(string uriPrefix) => _prefixes.Contains(uriPrefix);

		public bool Remove(string uriPrefix)
		{
			if (uriPrefix == null) throw new ArgumentNullException("uriPrefix");
			if (!_prefixes.Remove(uriPrefix)) return false;
			_listener.RemovePrefix(uriPrefix);
			return true;
		}

		public void Clear()
		{
			for (int i = 0; i != _prefixes.Count; ++i) _listener.RemovePrefix(_prefixes[i]);
			_prefixes.Clear();
		}

		public void CopyTo(string[] array, int offset) => _prefixes.CopyTo(array, offset);

		public void CopyTo(Array array, int offset)
		{
			// Deviation from .NET: the array must be an array of strings (see Array.Copy)
			Array.Copy(_prefixes.ToArray(), 0, array, offset, _prefixes.Count);
		}

		public IEnumerator<string> GetEnumerator() => _prefixes.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _prefixes.GetEnumerator();
	}

	/// <summary>An HTTP server: see the top of this file.</summary>
	public sealed class HttpListener : IDisposable
	{
		private sealed class Prefix
		{
			internal string Text = string.Empty;
			internal string Host = string.Empty;
			internal int Port;
			internal string Path = string.Empty;
		}

		private sealed class Endpoint
		{
			internal IPAddress Address = IPAddress.Any;
			internal int Port;
			internal Socket? Socket;
		}

		private readonly object _lock = new object();
		private readonly HttpListenerPrefixCollection _prefixCollection;
		private readonly List<Prefix> _prefixes = new List<Prefix>();
		private readonly List<Endpoint> _endpoints = new List<Endpoint>();
		private readonly Queue<HttpListenerContext> _contexts = new Queue<HttpListenerContext>();
		private readonly Queue<TaskCompletionSource<HttpListenerContext>> _waiters = new Queue<TaskCompletionSource<HttpListenerContext>>();
		private readonly List<HttpListenerConnection> _connections = new List<HttpListenerConnection>();

		private bool _listening;
		private bool _disposed;
		private bool _ignoreWriteExceptions;
		private string? _realm;

		public HttpListener()
		{
			_prefixCollection = new HttpListenerPrefixCollection(this);
		}

		/// <summary>Whether the system can run a listener: always, with the sockets of this library.</summary>
		public static bool IsSupported => true;

		public bool IsListening => _listening;

		public HttpListenerPrefixCollection Prefixes
		{
			get
			{
				CheckDisposed();
				return _prefixCollection;
			}
		}

		/// <summary>Whether writing to a response whose client is gone fails silently.</summary>
		public bool IgnoreWriteExceptions
		{
			get
			{
				CheckDisposed();
				return _ignoreWriteExceptions;
			}
			set
			{
				CheckDisposed();
				_ignoreWriteExceptions = value;
			}
		}

		/// <summary>Kept for programs that set it; there is no authentication.</summary>
		public string? Realm
		{
			get => _realm;
			set => _realm = value;
		}

		private void CheckDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(GetType().FullName);
		}

		// ---- prefixes ----

		private static Prefix ParsePrefix(string text)
		{
			if (text == null) throw new ArgumentNullException("uriPrefix");

			int hostStart;
			if (text.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
			{
				hostStart = 7;
			}
			else if (text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			{
				throw new NotSupportedException("Prefixes with https are not supported: there is no TLS for servers in this runtime.");
			}
			else
			{
				throw new ArgumentException("Only Uri prefixes starting with 'http://' or 'https://' are supported.", "uriPrefix");
			}

			int pathStart = text.IndexOf('/', hostStart);
			if (pathStart < 0 || pathStart == hostStart) throw new ArgumentException("The prefix has no host or no path: '" + text + "'.", "uriPrefix");
			if (text[text.Length - 1] != '/') throw new ArgumentException("Only Uri prefixes ending in '/' are allowed.", "uriPrefix");

			string authority = text.Substring(hostStart, pathStart - hostStart);
			string host = authority;
			int port = 80;

			int colon = authority.LastIndexOf(':');
			int bracket = authority.LastIndexOf(']');
			if (colon >= 0 && colon > bracket)
			{
				host = authority.Substring(0, colon);
				if (!int.TryParse(authority.Substring(colon + 1), out port) || port <= 0 || port > IPEndPoint.MaxPort)
				{
					throw new ArgumentException("The port of the prefix is not valid: '" + text + "'.", "uriPrefix");
				}
			}
			if (host.Length >= 2 && host[0] == '[' && host[host.Length - 1] == ']') host = host.Substring(1, host.Length - 2);
			if (host.Length == 0) throw new ArgumentException("The prefix has no host: '" + text + "'.", "uriPrefix");

			var prefix = new Prefix();
			prefix.Text = text;
			prefix.Host = host;
			prefix.Port = port;
			prefix.Path = text.Substring(pathStart);
			return prefix;
		}

		internal void AddPrefix(string text)
		{
			Prefix prefix = ParsePrefix(text);
			lock (_lock)
			{
				CheckDisposed();
				for (int i = 0; i != _prefixes.Count; ++i)
				{
					if (_prefixes[i].Text == text) throw new HttpListenerException(183, "Failed to listen on prefix '" + text + "' because it conflicts with an existing registration on the machine.");
				}
				if (_listening) Open(prefix);
				_prefixes.Add(prefix);
			}
		}

		internal void RemovePrefix(string text)
		{
			lock (_lock)
			{
				for (int i = 0; i != _prefixes.Count; ++i)
				{
					if (_prefixes[i].Text != text) continue;
					_prefixes.RemoveAt(i);
					break;
				}
				// the sockets stay until the listener stops: requests no prefix is for are answered with 404
			}
		}

		/// <summary>Whether a request is for one of the prefixes.</summary>
		private bool Matches(HttpListenerRequest request)
		{
			Uri? url = request.Url;
			if (url == null) return false;

			string path = url.AbsolutePath;
			for (int i = 0; i != _prefixes.Count; ++i)
			{
				Prefix prefix = _prefixes[i];
				if (prefix.Port != request.LocalEndPoint.Port) continue;
				if (path.StartsWith(prefix.Path, StringComparison.OrdinalIgnoreCase)) return true;

				// "/folder" is for the prefix "/folder/"
				if (path.Length + 1 == prefix.Path.Length && prefix.Path.StartsWith(path, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}

		// ---- sockets ----

		/// <summary>Listens on the addresses and the port of a prefix that are not listened on already. Called with the lock held.</summary>
		private void Open(Prefix prefix)
		{
			IPAddress? address;
			if (string.Equals(prefix.Host, "localhost", StringComparison.OrdinalIgnoreCase))
			{
				Open(prefix, IPAddress.Loopback, true);
				if (Socket.OSSupportsIPv6) Open(prefix, IPAddress.IPv6Loopback, false);
			}
			else if (IPAddress.TryParse(prefix.Host, out address))
			{
				Open(prefix, address!, true);
			}
			else
			{
				// all addresses of the machine: one socket for IPv6 and IPv4 where the system has both
				Open(prefix, Socket.OSSupportsIPv6 ? IPAddress.IPv6Any : IPAddress.Any, true);
			}
		}

		private void Open(Prefix prefix, IPAddress address, bool required)
		{
			for (int i = 0; i != _endpoints.Count; ++i)
			{
				Endpoint existing = _endpoints[i];
				if (existing.Port != prefix.Port) continue;
				if (existing.Address.Equals(address) || existing.Address.Equals(IPAddress.IPv6Any) || existing.Address.Equals(IPAddress.Any)) return;
			}

			Socket? socket = null;
			try
			{
				socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
				if (address.Equals(IPAddress.IPv6Any)) socket.DualMode = true;

				// like the listeners of .NET: systems other than Windows keep a port busy for a while after
				// its listener is gone unless told that the address may be used again
				if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
				{
					socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, 1);
				}
				socket.Bind(new IPEndPoint(address, prefix.Port));
				socket.Listen(int.MaxValue);
			}
			catch (SocketException exception)
			{
				if (socket != null) socket.Dispose();
				if (!required) return;
				throw new HttpListenerException(exception.NativeErrorCode, "Failed to listen on prefix '" + prefix.Text + "': " + exception.Message);
			}

			var endpoint = new Endpoint();
			endpoint.Address = address;
			endpoint.Port = prefix.Port;
			endpoint.Socket = socket;
			_endpoints.Add(endpoint);

			// not awaited: the method ends when the socket is closed
			_ = AcceptAsync(socket);
		}

		/// <summary>Takes the connections of a socket until it is closed.</summary>
		private async Task AcceptAsync(Socket listening)
		{
			while (true)
			{
				Socket? client = null;
				bool wait = false;
				try
				{
					client = await listening.AcceptAsync().ConfigureAwait(false);
				}
				catch (ObjectDisposedException)
				{
					return;
				}
				catch (SocketException)
				{
					if (listening.IsClosed) return;

					// a connection that was gone before it was taken, or the system is out of something
					wait = true;
				}
				catch (InvalidOperationException)
				{
					return;
				}

				if (wait)
				{
					await Task.Delay(10).ConfigureAwait(false);
					continue;
				}

				var connection = new HttpListenerConnection(this, client!);
				bool serve;
				lock (_lock)
				{
					serve = _listening && !listening.IsClosed;
					if (serve) _connections.Add(connection);
				}

				// not awaited: the method ends with the connection
				if (serve) _ = connection.RunAsync();
				else connection.Close();
			}
		}

		internal void Forget(HttpListenerConnection connection)
		{
			lock (_lock) _connections.Remove(connection);
		}

		/// <summary>
		/// Hands a request to the program. Returns 0, or the status the request is to be answered with: no
		/// prefix is for it, or the listener was stopped.
		/// </summary>
		internal int Deliver(HttpListenerContext context)
		{
			TaskCompletionSource<HttpListenerContext>? waiter = null;
			lock (_lock)
			{
				if (!_listening) return 503;
				if (!Matches(context.Request)) return 404;

				if (_waiters.Count != 0) waiter = _waiters.Dequeue();
				else _contexts.Enqueue(context);
			}
			if (waiter != null) waiter.TrySetResult(context);
			return 0;
		}

		// ---- the program's side ----

		/// <summary>Starts taking requests for the prefixes.</summary>
		public void Start()
		{
			lock (_lock)
			{
				CheckDisposed();
				if (_listening) return;

				_listening = true;
				try
				{
					for (int i = 0; i != _prefixes.Count; ++i) Open(_prefixes[i]);
				}
				catch
				{
					_listening = false;
					CloseEndpoints();
					throw;
				}
			}
		}

		private void CloseEndpoints()
		{
			for (int i = 0; i != _endpoints.Count; ++i) _endpoints[i].Socket!.Dispose();
			_endpoints.Clear();
		}

		/// <summary>
		/// Stops taking requests: the sockets are closed, as are the connections, and whoever waits for a
		/// request gets an <see cref="HttpListenerException"/> (an ObjectDisposedException when the listener
		/// is closed for good with Close, Abort or Dispose).
		/// </summary>
		public void Stop()
		{
			CheckDisposed();
			Stop(false);
		}

		/// <param name="dispose">The listener is closed for good: whoever waits for a request gets an ObjectDisposedException, as in .NET.</param>
		private void Stop(bool dispose)
		{
			TaskCompletionSource<HttpListenerContext>[] waiters;
			HttpListenerConnection[] connections;
			lock (_lock)
			{
				if (_disposed) return;
				_disposed = dispose;
				if (!_listening) return;
				_listening = false;

				CloseEndpoints();
				waiters = _waiters.ToArray();
				_waiters.Clear();
				_contexts.Clear();
				connections = _connections.ToArray();
				_connections.Clear();
			}

			for (int i = 0; i != connections.Length; ++i) connections[i].Close();
			for (int i = 0; i != waiters.Length; ++i)
			{
				if (dispose) waiters[i].TrySetException(new ObjectDisposedException(GetType().FullName));
				else waiters[i].TrySetException(new HttpListenerException(995, "The I/O operation has been aborted because of either a thread exit or an application request."));
			}
		}

		/// <summary>Stops the listener for good, without answering the requests that wait.</summary>
		public void Abort() => Stop(true);

		/// <summary>Stops the listener for good.</summary>
		public void Close() => Abort();

		void IDisposable.Dispose() => Abort();

		/// <summary>Waits for the next request.</summary>
		public HttpListenerContext GetContext() => GetContextAsync().GetAwaiter().GetResult();

		/// <summary>A task for the next request.</summary>
		public Task<HttpListenerContext> GetContextAsync()
		{
			lock (_lock)
			{
				CheckDisposed();
				if (!_listening) throw new InvalidOperationException("Please call the Start() method before calling this method.");
				if (_prefixes.Count == 0) throw new InvalidOperationException("Please call AddPrefix() before calling this method.");

				if (_contexts.Count != 0) return Task.FromResult(_contexts.Dequeue());

				// the code that waits never goes on on the thread that reads the connection
				var waiter = new TaskCompletionSource<HttpListenerContext>(TaskCreationOptions.RunContinuationsAsynchronously);
				_waiters.Enqueue(waiter);
				return waiter.Task;
			}
		}
	}

	/// <summary>A connection of a client with an <see cref="HttpListener"/>.</summary>
	internal sealed class HttpListenerConnection
	{
		/// <summary>How long a connection may take to send (the head of) a request, in milliseconds.</summary>
		private const int HeadTimeout = 120000;

		/// <summary>How much of a request body the program did not read is read to get to the next request.</summary>
		private const int DrainLimit = 256 * 1024;

		private static readonly byte[] s_continue = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");

		internal readonly HttpListener Listener;
		internal readonly HttpWire Wire;
		internal readonly IPEndPoint LocalEndPoint;
		internal readonly IPEndPoint RemoteEndPoint;

		private readonly Socket _socket;
		private int _closed;
		private int _hijacked;

		internal HttpListenerConnection(HttpListener listener, Socket socket)
		{
			Listener = listener;
			_socket = socket;
			Wire = new HttpWire(new NetworkStream(socket, true));
			LocalEndPoint = Unmap(socket.LocalEndPoint as IPEndPoint);
			RemoteEndPoint = Unmap(socket.RemoteEndPoint as IPEndPoint);

			try
			{
				// responses are written in the pieces the program writes them in
				socket.NoDelay = true;
			}
			catch (SocketException)
			{
			}
		}

		/// <summary>An IPv4 address a socket for both versions of the protocol gives in its IPv6 form, as it is.</summary>
		private static IPEndPoint Unmap(IPEndPoint? endPoint)
		{
			if (endPoint == null) return new IPEndPoint(IPAddress.Any, 0);
			return endPoint.Address.IsIPv4MappedToIPv6 ? new IPEndPoint(endPoint.Address.MapToIPv4(), endPoint.Port) : endPoint;
		}

		internal bool IsClosed => _closed != 0;

		internal bool IsHijacked => _hijacked != 0;

		/// <summary>The connection is taken by a WebSocket: the stream is no longer closed with the listener.</summary>
		internal Stream HijackStream(out byte[] leftover)
		{
			if (Interlocked.Exchange(ref _hijacked, 1) != 0) throw new InvalidOperationException("The connection has already been upgraded.");
			leftover = Wire.TakeLeftover();
			return Wire.DetachStream();
		}

		internal void Close()
		{
			if (Interlocked.Exchange(ref _closed, 1) != 0) return;
			Listener.Forget(this);
			if (_hijacked != 0) return;
			try
			{
				Wire.Stream.Dispose();
			}
			catch (SocketException)
			{
			}
			catch (IOException)
			{
			}
		}

		/// <summary>Reads the requests of the connection, one after the other, until it is closed.</summary>
		internal async Task RunAsync()
		{
			try
			{
				while (true)
				{
					List<string>? head;
					using (var timeout = new CancellationTokenSource(HeadTimeout))
					{
						head = await Wire.ReadHeadAsync(true, timeout.Token).ConfigureAwait(false);
					}
					if (head == null) break;

					HttpListenerContext? context = CreateContext(head);
					int status = context == null ? 400 : Listener.Deliver(context);
					if (status != 0)
					{
						await RefuseAsync(status).ConfigureAwait(false);
						break;
					}

					HttpListenerRequest request = context!.Request;
					if (request.ExpectsContinue)
					{
						await Wire.Stream.WriteAsync(s_continue, 0, s_continue.Length).ConfigureAwait(false);
					}

					// the program has the request now; the connection goes on when it has closed the response
					bool reuse = await context.Response.Completion.Task.ConfigureAwait(false);
					if (!reuse) break;
					if (!await request.DrainAsync(DrainLimit).ConfigureAwait(false)) break;
				}
			}
			catch (IOException)
			{
			}
			catch (SocketException)
			{
			}
			catch (ObjectDisposedException)
			{
			}
			catch (OperationCanceledException)
			{
			}
			finally
			{
				Close();
			}
		}

		private async Task RefuseAsync(int status)
		{
			string text = HttpStatusDescription.Get(status);
			byte[] body = Encoding.ASCII.GetBytes("<html><head><title>" + text + "</title></head><body><h1>" + text + "</h1></body></html>");
			byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status.ToString() + " " + text
				+ "\r\nContent-Type: text/html\r\nContent-Length: " + body.Length.ToString() + "\r\nConnection: close\r\n\r\n");

			byte[] message = new byte[head.Length + body.Length];
			Buffer.BlockCopy(head, 0, message, 0, head.Length);
			Buffer.BlockCopy(body, 0, message, head.Length, body.Length);
			await Wire.Stream.WriteAsync(message, 0, message.Length).ConfigureAwait(false);
		}

		/// <summary>Makes the request and the response of a head. Returns null when the head is not a valid request.</summary>
		private HttpListenerContext? CreateContext(List<string> head)
		{
			// "GET /path?query HTTP/1.1"
			string first = head[0];
			int methodEnd = first.IndexOf(' ');
			int targetEnd = first.LastIndexOf(' ');
			if (methodEnd <= 0 || targetEnd <= methodEnd + 1) return null;

			string method = first.Substring(0, methodEnd);
			string target = first.Substring(methodEnd + 1, targetEnd - methodEnd - 1).Trim();
			string protocol = first.Substring(targetEnd + 1);
			if (target.Length == 0 || !WebHeaderCollection.IsValidName(method)) return null;

			Version version;
			if (protocol == "HTTP/1.1") version = HttpVersion.Version11;
			else if (protocol == "HTTP/1.0") version = HttpVersion.Version10;
			else return null;

			var headers = new WebHeaderCollection();
			if (!HttpWire.ParseHeaders(head, headers)) return null;

			// where the request is for
			string? host = headers.Get("Host");
			if (string.IsNullOrEmpty(host))
			{
				if (version == HttpVersion.Version11) return null;
				host = LocalEndPoint.ToString();
			}

			string address;
			if (target[0] == '/') address = "http://" + host + target;
			else if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) address = target;
			else return null;

			Uri? url;
			if (!Uri.TryCreate(address, UriKind.Absolute, out url)) return null;

			// its body
			int bodyKind = HttpBody.None;
			long length = 0;
			string? lengthText = headers.Get("Content-Length");
			if (HttpWire.HasToken(headers.Get("Transfer-Encoding"), "chunked"))
			{
				bodyKind = HttpBody.Chunked;
				length = -1;
			}
			else if (lengthText != null)
			{
				if (!long.TryParse(lengthText.Trim(), out length) || length < 0) return null;
				if (length != 0) bodyKind = HttpBody.Length;
			}

			bool keepAlive = version == HttpVersion.Version11
				? !HttpWire.HasToken(headers.Get("Connection"), "close")
				: HttpWire.HasToken(headers.Get("Connection"), "keep-alive");

			var request = new HttpListenerRequest(this, method, target, url!, version, headers, bodyKind, length, keepAlive);
			return new HttpListenerContext(this, request);
		}
	}
}
