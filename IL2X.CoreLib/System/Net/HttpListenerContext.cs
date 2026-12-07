using System.Collections.Specialized;
using System.IO;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// The requests and responses of HttpListener, see HttpListener.cs.

namespace System.Net
{
	/// <summary>A request an <see cref="HttpListener"/> received, and the response to it.</summary>
	public sealed class HttpListenerContext
	{
		private readonly HttpListenerConnection _connection;

		internal HttpListenerContext(HttpListenerConnection connection, HttpListenerRequest request)
		{
			_connection = connection;
			Request = request;
			Response = new HttpListenerResponse(connection, request);
		}

		public HttpListenerRequest Request { get; }
		public HttpListenerResponse Response { get; }

		/// <summary>
		/// Accepts a WebSocket upgrade: sends 101 Switching Protocols and returns a WebSocket on the same
		/// connection. The response must not have been started. Deviation from .NET: no wss, no extensions.
		/// </summary>
		public Task<HttpListenerWebSocketContext> AcceptWebSocketAsync(string? subProtocol)
		{
			return AcceptWebSocketAsync(subProtocol, keepAliveInterval: Timeout.InfiniteTimeSpan);
		}

		public async Task<HttpListenerWebSocketContext> AcceptWebSocketAsync(string? subProtocol, TimeSpan keepAliveInterval)
		{
			_ = keepAliveInterval;
			if (!Request.IsWebSocketRequest)
			{
				throw new InvalidOperationException("The request is not a valid WebSocket upgrade request.");
			}
			if (Response.HeadSent || Response.Completion.Task.IsCompleted)
			{
				throw new InvalidOperationException("The response has already been started.");
			}

			string? key = Request.Headers.Get("Sec-WebSocket-Key");
			if (string.IsNullOrEmpty(key)) throw new WebSocketException(WebSocketError.HeaderError, "Sec-WebSocket-Key is missing.");

			string? requested = Request.Headers.Get("Sec-WebSocket-Protocol");
			string? chosen = null;
			if (!string.IsNullOrEmpty(subProtocol))
			{
				chosen = subProtocol;
			}
			else if (!string.IsNullOrEmpty(requested))
			{
				// take the first offered protocol when the program does not choose one
				int comma = requested!.IndexOf(',');
				chosen = (comma < 0 ? requested : requested.Substring(0, comma)).Trim();
				if (chosen.Length == 0) chosen = null;
			}

			string accept = ManagedWebSocket.ComputeAccept(key!);
			var head = new StringBuilder(256);
			head.Append("HTTP/1.1 101 Switching Protocols\r\n");
			head.Append("Upgrade: websocket\r\n");
			head.Append("Connection: Upgrade\r\n");
			head.Append("Sec-WebSocket-Accept: ").Append(accept).Append("\r\n");
			if (!string.IsNullOrEmpty(chosen)) head.Append("Sec-WebSocket-Protocol: ").Append(chosen).Append("\r\n");
			head.Append("\r\n");

			byte[] bytes = Encoding.ASCII.GetBytes(head.ToString());
			await _connection.Wire.Stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);

			Stream stream = _connection.HijackStream(out byte[] leftover);
			Response.FinishUpgrade();

			var webSocket = new ManagedWebSocket(stream, isServer: true, leftover, chosen, ownsStream: true);
			return new HttpListenerWebSocketContext(webSocket, Request, chosen);
		}
	}

	/// <summary>What <see cref="HttpListenerContext.AcceptWebSocketAsync"/> returns.</summary>
	public sealed class HttpListenerWebSocketContext
	{
		internal HttpListenerWebSocketContext(WebSocket webSocket, HttpListenerRequest request, string? secWebSocketProtocol)
		{
			WebSocket = webSocket;
			Request = request;
			SecWebSocketProtocol = secWebSocketProtocol ?? string.Empty;
		}

		public WebSocket WebSocket { get; }
		public string SecWebSocketProtocol { get; }
		public string SecWebSocketKey => Request.Headers.Get("Sec-WebSocket-Key") ?? string.Empty;
		public string SecWebSocketVersion => Request.Headers.Get("Sec-WebSocket-Version") ?? string.Empty;
		public System.Collections.Specialized.NameValueCollection Headers => Request.Headers;
		public Uri? RequestUri => Request.Url;
		public bool IsLocal => Request.IsLocal;
		public string UserAgent => Request.UserAgent ?? string.Empty;

		private HttpListenerRequest Request { get; }
	}

	/// <summary>A request of a client.</summary>
	public sealed class HttpListenerRequest
	{
		private readonly HttpListenerConnection _connection;
		private readonly WebHeaderCollection _headers;
		private readonly HttpBodyStream? _body;
		private NameValueCollection? _queryString;

		internal HttpListenerRequest(HttpListenerConnection connection, string method, string rawUrl, Uri url, Version version,
			WebHeaderCollection headers, int bodyKind, long length, bool keepAlive)
		{
			_connection = connection;
			_headers = headers;
			HttpMethod = method;
			RawUrl = rawUrl;
			Url = url;
			ProtocolVersion = version;
			ContentLength64 = length;
			KeepAlive = keepAlive;
			if (bodyKind != HttpBody.None) _body = new HttpBodyStream(connection.Wire, new HttpBody(connection.Wire, bodyKind, length), null);
		}

		/// <summary>The method of the request, like "GET".</summary>
		public string HttpMethod { get; }

		/// <summary>What the first line of the request asks for, as it was sent.</summary>
		public string? RawUrl { get; }

		/// <summary>The address the request is for, made of its Host header and <see cref="RawUrl"/>.</summary>
		public Uri? Url { get; }

		public Version ProtocolVersion { get; }

		public NameValueCollection Headers => _headers;

		/// <summary>The length of the body; -1 when it is sent in chunks, 0 without one.</summary>
		public long ContentLength64 { get; }

		public bool KeepAlive { get; }

		public bool HasEntityBody => _body != null;

		/// <summary>The body of the request.</summary>
		public Stream InputStream => _body != null ? _body : Stream.Null;

		public string? ContentType => _headers.Get("Content-Type");

		/// <summary>The encoding the Content-Type header names; the default encoding without one.</summary>
		public Encoding ContentEncoding => HttpWire.GetCharset(ContentType) ?? Encoding.Default;

		public string? UserAgent => _headers.Get("User-Agent");

		/// <summary>The Host header.</summary>
		public string UserHostName => _headers.Get("Host") ?? string.Empty;

		/// <summary>The address and port of this machine the request arrived at.</summary>
		public string UserHostAddress => _connection.LocalEndPoint.ToString();

		public IPEndPoint RemoteEndPoint => _connection.RemoteEndPoint;
		public IPEndPoint LocalEndPoint => _connection.LocalEndPoint;

		/// <summary>Whether the request comes from this machine.</summary>
		public bool IsLocal => IPAddress.IsLoopback(RemoteEndPoint.Address) || RemoteEndPoint.Address.Equals(LocalEndPoint.Address);

		public bool IsSecureConnection => false;
		public bool IsAuthenticated => false;

		/// <summary>Whether the request asks to upgrade to a WebSocket (RFC 6455).</summary>
		public bool IsWebSocketRequest
		{
			get
			{
				if (!string.Equals(HttpMethod, "GET", StringComparison.OrdinalIgnoreCase)) return false;
				if (ProtocolVersion < HttpVersion.Version11) return false;
				if (!HttpWire.HasToken(_headers.Get("Connection"), "Upgrade")) return false;
				string? upgrade = _headers.Get("Upgrade");
				if (upgrade == null || upgrade.IndexOf("websocket", StringComparison.OrdinalIgnoreCase) < 0) return false;
				if (string.IsNullOrEmpty(_headers.Get("Sec-WebSocket-Key"))) return false;
				string? version = _headers.Get("Sec-WebSocket-Version");
				return version != null && version.Trim() == "13";
			}
		}

		public Uri? UrlReferrer
		{
			get
			{
				string? referrer = _headers.Get("Referer");
				Uri? result;
				return referrer != null && Uri.TryCreate(referrer, UriKind.RelativeOrAbsolute, out result) ? result : null;
			}
		}

		public string[]? AcceptTypes => SplitHeader("Accept");
		public string[]? UserLanguages => SplitHeader("Accept-Language");

		private string[]? SplitHeader(string name)
		{
			string? value = _headers.Get(name);
			if (value == null) return null;

			string[] parts = value.Split(',');
			for (int i = 0; i != parts.Length; ++i) parts[i] = parts[i].Trim();
			return parts;
		}

		/// <summary>
		/// The names and values of the query of the address ("?name=value&amp;other=value"), decoded. A part
		/// without "=" is a value of the name null, like in .NET.
		/// </summary>
		public NameValueCollection QueryString
		{
			get
			{
				NameValueCollection? result = _queryString;
				if (result == null)
				{
					result = new NameValueCollection();
					if (Url != null) ParseQuery(Url.Query, result);
					_queryString = result;
				}
				return result;
			}
		}

		private static void ParseQuery(string query, NameValueCollection result)
		{
			int length = query.Length;
			int i = length > 0 && query[0] == '?' ? 1 : 0;
			while (i < length)
			{
				int start = i;
				int equals = -1;
				while (i < length)
				{
					char c = query[i];
					if (c == '=')
					{
						if (equals < 0) equals = i;
					}
					else if (c == '&')
					{
						break;
					}
					++i;
				}

				string? name = null;
				string value;
				if (equals >= 0)
				{
					name = query.Substring(start, equals - start);
					value = query.Substring(equals + 1, i - equals - 1);
				}
				else
				{
					value = query.Substring(start, i - start);
				}
				result.Add(name == null ? null : Uri.Unescape(name, false, true), Uri.Unescape(value, false, true));

				// a query that ends with "&" has an empty value at its end
				if (i == length - 1 && query[i] == '&') result.Add(null, string.Empty);
				++i;
			}
		}

		/// <summary>Whether the client waits for a go-ahead before it sends the body.</summary>
		internal bool ExpectsContinue => _body != null && ProtocolVersion == HttpVersion.Version11 && HttpWire.HasToken(_headers.Get("Expect"), "100-continue");

		/// <summary>Reads what the program left of the body. Returns false when the connection cannot take another request.</summary>
		internal Task<bool> DrainAsync(int limit)
		{
			return _body == null ? Task.FromResult(true) : _body.DrainAsync(limit);
		}
	}

	/// <summary>
	/// The response to a request. Its head (status and headers) is sent with the first bytes written to
	/// <see cref="OutputStream"/>, or when the response is closed. With <see cref="ContentLength64"/> set the
	/// body is sent as it is, otherwise in chunks (to clients of HTTP/1.0: up to the end of the connection).
	/// </summary>
	public sealed class HttpListenerResponse : IDisposable
	{
		private readonly HttpListenerConnection _connection;
		private readonly HttpListenerRequest _request;
		private readonly HttpResponseStream _stream;

		private WebHeaderCollection _headers = new WebHeaderCollection();
		private int _statusCode = 200;
		private string? _statusDescription;
		private long _contentLength;
		private bool _lengthSet;
		private bool _keepAlive = true;
		private Version _version = HttpVersion.Version11;
		private Encoding? _contentEncoding;
		private bool _headSent;
		private bool _closed;

		// completed when the response is closed: whether the connection can take another request
		internal readonly TaskCompletionSource<bool> Completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

		internal HttpListenerResponse(HttpListenerConnection connection, HttpListenerRequest request)
		{
			_connection = connection;
			_request = request;
			_stream = new HttpResponseStream(this, connection);
		}

		private void CheckDisposed()
		{
			if (_closed) throw new ObjectDisposedException(GetType().FullName);
		}

		private void CheckSentHeaders()
		{
			if (_headSent) throw new InvalidOperationException("This operation cannot be performed after the response has been submitted.");
		}

		public int StatusCode
		{
			get => _statusCode;
			set
			{
				CheckDisposed();
				if (value < 100 || value > 999) throw new ProtocolViolationException("The status code must be exactly three digits.");
				_statusCode = value;
			}
		}

		/// <summary>The text after the status code; the usual text of the code when not set.</summary>
		public string StatusDescription
		{
			get => _statusDescription ?? HttpStatusDescription.Get(_statusCode);
			set
			{
				CheckDisposed();
				if (value == null) throw new ArgumentNullException("value");
				for (int i = 0; i != value.Length; ++i)
				{
					char c = value[i];
					if ((c < ' ' && c != '\t') || c == (char)127) throw new ArgumentException("Specified value has invalid Control characters.", "value");
				}
				_statusDescription = value;
			}
		}

		public WebHeaderCollection Headers
		{
			get => _headers;
			set
			{
				var headers = new WebHeaderCollection();
				if (value != null)
				{
					for (int i = 0; i != value.Count; ++i)
					{
						string[]? values = value.GetValues(i);
						if (values == null) continue;
						for (int n = 0; n != values.Length; ++n) headers.Add(value.GetKey(i), values[n]);
					}
				}
				_headers = headers;
			}
		}

		/// <summary>Sets a header, in place of the value it has.</summary>
		public void AddHeader(string name, string value)
		{
			_headers.Set(name, value);
		}

		/// <summary>Adds a value to the ones a header has.</summary>
		public void AppendHeader(string name, string value)
		{
			_headers.Add(name, value);
		}

		public string? ContentType
		{
			get => _headers.Get("Content-Type");
			set
			{
				CheckDisposed();
				if (string.IsNullOrEmpty(value)) _headers.Remove("Content-Type");
				else _headers.Set("Content-Type", value);
			}
		}

		/// <summary>Kept for the program; the Content-Type header is not changed by it.</summary>
		public Encoding? ContentEncoding
		{
			get => _contentEncoding;
			set => _contentEncoding = value;
		}

		/// <summary>The number of bytes of the body. When set, exactly as many have to be written.</summary>
		public long ContentLength64
		{
			get => _contentLength;
			set
			{
				CheckDisposed();
				CheckSentHeaders();
				if (value < 0) throw new ArgumentOutOfRangeException("value", "The value specified for ContentLength64 is less than zero.");
				_contentLength = value;
				_lengthSet = true;
			}
		}

		/// <summary>Whether the body is sent in chunks: what happens without a length.</summary>
		public bool SendChunked
		{
			get => !_lengthSet;
			set
			{
				CheckDisposed();
				CheckSentHeaders();
				if (value) _lengthSet = false;
			}
		}

		/// <summary>Whether the connection may be used for another request after this response.</summary>
		public bool KeepAlive
		{
			get => _keepAlive;
			set
			{
				CheckDisposed();
				_keepAlive = value;
			}
		}

		public Version ProtocolVersion
		{
			get => _version;
			set
			{
				CheckDisposed();
				if (value == null) throw new ArgumentNullException("value");
				if (value != HttpVersion.Version10 && value != HttpVersion.Version11) throw new ArgumentException("Only HTTP/1.0 and HTTP/1.1 version requests are currently supported.", "value");
				_version = value;
			}
		}

		public string? RedirectLocation
		{
			get => _headers.Get("Location");
			set
			{
				CheckDisposed();
				if (string.IsNullOrEmpty(value)) _headers.Remove("Location");
				else _headers.Set("Location", value);
			}
		}

		/// <summary>Makes the response send the client to another address (status 302).</summary>
		public void Redirect(string url)
		{
			_headers.Set("Location", url);
			StatusCode = 302;
			_statusDescription = "Found";
		}

		/// <summary>The body of the response.</summary>
		public Stream OutputStream
		{
			get
			{
				CheckDisposed();
				return _stream;
			}
		}

		/// <summary>
		/// Sends what is left to send and ends the response. Throws InvalidOperationException when fewer
		/// bytes were written than <see cref="ContentLength64"/> says; the connection is closed then.
		/// </summary>
		public void Close()
		{
			if (_closed) return;
			_closed = true;
			_stream.Close();
		}

		/// <summary>Sends a body and ends the response.</summary>
		public void Close(byte[] responseEntity, bool willBlock)
		{
			CheckDisposed();
			if (responseEntity == null) throw new ArgumentNullException("responseEntity");

			if (!_headSent && !_lengthSet) ContentLength64 = responseEntity.Length;
			_stream.Write(responseEntity, 0, responseEntity.Length);
			Close();
		}

		/// <summary>Ends the response by closing the connection.</summary>
		public void Abort()
		{
			if (_closed) return;
			_closed = true;
			_stream.Abort();
		}

		void IDisposable.Dispose() => Close();

		// ---- for the stream ----

		internal bool HeadSent => _headSent;

		/// <summary>Whether the response has no body whatever is written: the request was HEAD, or the status allows none.</summary>
		internal bool HasNoBody => _request.HttpMethod == "HEAD" || _statusCode < 200 || _statusCode == 204 || _statusCode == 304;

		/// <summary>
		/// The head of the response as it is sent, and how its body follows (see <see cref="HttpBody"/>).
		/// Called once, by the stream.
		/// </summary>
		/// <param name="closing">The response is closed without anything written: its body is empty.</param>
		/// <param name="reuse">Whether the connection can take another request after the response.</param>
		internal byte[] CreateHead(bool closing, out int bodyKind, out long length, out bool reuse)
		{
			_headSent = true;

			// headers of the program that say how the body is sent are used that way
			string? lengthHeader = _headers.Get("Content-Length");
			long parsed;
			if (!_lengthSet && lengthHeader != null && long.TryParse(lengthHeader.Trim(), out parsed) && parsed >= 0)
			{
				_contentLength = parsed;
				_lengthSet = true;
			}

			bool chunkedClient = _request.ProtocolVersion == HttpVersion.Version11 && _version == HttpVersion.Version11;
			if (_lengthSet)
			{
				bodyKind = HttpBody.Length;
				length = _contentLength;
			}
			else if (closing || HasNoBody)
			{
				bodyKind = HttpBody.Length;
				length = 0;
			}
			else if (chunkedClient)
			{
				bodyKind = HttpBody.Chunked;
				length = -1;
			}
			else
			{
				bodyKind = HttpBody.UntilClose;
				length = -1;
			}

			reuse = _keepAlive && _request.KeepAlive && bodyKind != HttpBody.UntilClose
				&& !HttpWire.HasToken(_headers.Get("Connection"), "close") && _connection.Listener.IsListening;

			var head = new StringBuilder(256);
			head.Append("HTTP/").Append(_version.Major).Append('.').Append(_version.Minor).Append(' ');
			head.Append(_statusCode).Append(' ').Append(StatusDescription).Append("\r\n");

			bool hasServer = false;
			bool hasDate = false;
			for (int i = 0; i != _headers.Count; ++i)
			{
				string? name = _headers.GetKey(i);
				if (name == null) continue;
				if (string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Transfer-Encoding", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Connection", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Keep-Alive", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Server", StringComparison.OrdinalIgnoreCase)) hasServer = true;
				if (string.Equals(name, "Date", StringComparison.OrdinalIgnoreCase)) hasDate = true;

				// one line for every value: some headers (Set-Cookie) cannot be put together
				string[]? values = _headers.GetValues(i);
				if (values == null) continue;
				for (int n = 0; n != values.Length; ++n) head.Append(name).Append(": ").Append(values[n]).Append("\r\n");
			}

			if (bodyKind == HttpBody.Chunked) head.Append("Transfer-Encoding: chunked\r\n");
			else if (bodyKind == HttpBody.Length && (_lengthSet || !HasNoBody)) head.Append("Content-Length: ").Append(length).Append("\r\n");

			if (!reuse) head.Append("Connection: close\r\n");
			else if (_request.ProtocolVersion == HttpVersion.Version10) head.Append("Connection: keep-alive\r\n");

			if (!hasServer) head.Append("Server: IL2X-HttpListener/1.0\r\n");
			if (!hasDate) head.Append("Date: ").Append(DateTime.UtcNow.ToString("r")).Append("\r\n");
			head.Append("\r\n");

			return Encoding.UTF8.GetBytes(head.ToString());
		}

		/// <summary>The stream has ended the response.</summary>
		internal void Finished(bool reuse)
		{
			_closed = true;
			Completion.TrySetResult(reuse);
		}

		/// <summary>The connection was upgraded to a WebSocket: the HTTP response is done without closing the stream.</summary>
		internal void FinishUpgrade()
		{
			_closed = true;
			_headSent = true;
			Completion.TrySetResult(false);
		}

		internal bool CompletionCompleted => Completion.Task.IsCompleted;
	}

	/// <summary>The body of a response, to write to.</summary>
	internal sealed class HttpResponseStream : Stream
	{
		/// <summary>Up to this many bytes are sent in one piece with what goes before and after them.</summary>
		private const int JoinLimit = 16 * 1024;

		private static readonly byte[] s_chunkEnd = new byte[] { (byte)'\r', (byte)'\n' };
		private static readonly byte[] s_lastChunk = new byte[] { (byte)'0', (byte)'\r', (byte)'\n', (byte)'\r', (byte)'\n' };

		private readonly HttpListenerResponse _response;
		private readonly HttpListenerConnection _connection;

		private int _closed;
		private bool _headCreated;
		private int _bodyKind;
		private long _left;
		private bool _reuse;
		private bool _noBody;
		private bool _failed;

		internal HttpResponseStream(HttpListenerResponse response, HttpListenerConnection connection)
		{
			_response = response;
			_connection = connection;
		}

		public override bool CanRead => false;
		public override bool CanSeek => false;
		public override bool CanWrite => true;
		public override long Length => throw new NotSupportedException("This stream does not support seek operations.");

		public override long Position
		{
			get => throw new NotSupportedException("This stream does not support seek operations.");
			set => throw new NotSupportedException("This stream does not support seek operations.");
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");
		public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");
		public override int Read(byte[] buffer, int offset, int count) => throw new InvalidOperationException("The stream does not support reading.");

		/// <summary>Does nothing: what is written is sent at once.</summary>
		public override void Flush() { }

		public override Task FlushAsync(CancellationToken cancellationToken)
		{
			return cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
		}

		private byte[]? TakeHead(bool closing)
		{
			if (_headCreated) return null;
			_headCreated = true;
			_noBody = _response.HasNoBody;
			byte[] head = _response.CreateHead(closing, out _bodyKind, out _left, out _reuse);
			return head;
		}

		private static byte[]? Join(byte[]? first, byte[]? second)
		{
			if (first == null) return second;
			if (second == null) return first;

			byte[] joined = new byte[first.Length + second.Length];
			Buffer.BlockCopy(first, 0, joined, 0, first.Length);
			Buffer.BlockCopy(second, 0, joined, first.Length, second.Length);
			return joined;
		}

		/// <summary>
		/// Gets what a Write has to send: the bytes to send before the ones written (null: none), whether the
		/// ones written are to be sent themselves (otherwise they are part of what goes before, or not sent at
		/// all), and the bytes to send after them.
		/// </summary>
		private void Prepare(byte[] buffer, int offset, int count, out byte[]? before, out bool separate, out byte[]? after)
		{
			before = null;
			separate = false;
			after = null;

			// like .NET: what is written to a response that is closed, or whose client is gone, is dropped
			// without a word
			if (_closed != 0 || _failed) return;

			before = TakeHead(false);

			// a response without a body, and chunks without bytes (which would end the body): nothing of the bytes is sent
			if (_noBody || count == 0) return;

			byte[]? chunkStart = null;
			if (_bodyKind == HttpBody.Length)
			{
				if (count > _left) throw new ProtocolViolationException("Bytes to be written to the stream exceed the Content-Length bytes size specified.");
				_left -= count;
			}
			else if (_bodyKind == HttpBody.Chunked)
			{
				chunkStart = Encoding.ASCII.GetBytes(count.ToString("x") + "\r\n");
				after = s_chunkEnd;
			}
			before = Join(before, chunkStart);

			if (count > JoinLimit)
			{
				separate = true;
				return;
			}

			// a small write goes out in one piece
			int beforeLength = before == null ? 0 : before.Length;
			int afterLength = after == null ? 0 : after.Length;
			if (beforeLength + afterLength == 0)
			{
				separate = true;
				return;
			}

			byte[] all = new byte[beforeLength + count + afterLength];
			if (before != null) Buffer.BlockCopy(before, 0, all, 0, beforeLength);
			Buffer.BlockCopy(buffer, offset, all, beforeLength, count);
			if (after != null) Buffer.BlockCopy(after, 0, all, beforeLength + count, afterLength);
			before = all;
			after = null;
		}

		/// <summary>The connection is gone. Returns the exception for the program, or null when it does not want one.</summary>
		private Exception? Failed(Exception exception)
		{
			_failed = true;
			_connection.Close();
			if (_connection.Listener.IgnoreWriteExceptions) return null;

			var socketException = exception.InnerException as SocketException;
			int code = socketException != null ? socketException.NativeErrorCode : 1229;
			return new HttpListenerException(code, exception.Message);
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			byte[]? before;
			bool separate;
			byte[]? after;
			Prepare(buffer, offset, count, out before, out separate, out after);
			if (_failed) return;

			Exception? failure = null;
			try
			{
				Stream stream = _connection.Wire.Stream;
				if (before != null) stream.Write(before, 0, before.Length);
				if (separate) stream.Write(buffer, offset, count);
				if (after != null) stream.Write(after, 0, after.Length);
			}
			catch (IOException exception)
			{
				failure = Failed(exception);
			}
			catch (ObjectDisposedException exception)
			{
				failure = Failed(exception);
			}
			if (failure != null) throw failure;
		}

		public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);

			byte[]? before;
			bool separate;
			byte[]? after;
			Prepare(buffer, offset, count, out before, out separate, out after);
			if (_failed || (before == null && !separate && after == null)) return Task.CompletedTask;
			return SendAsync(before, separate ? buffer : null, offset, count, after, cancellationToken);
		}

		public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
		{
			ArraySegment<byte> segment;
			if (System.Runtime.InteropServices.MemoryMarshal.TryGetArray(buffer, out segment))
			{
				return new ValueTask(WriteAsync(segment.Array!, segment.Offset, segment.Count, cancellationToken));
			}

			byte[] copy = buffer.ToArray();
			return new ValueTask(WriteAsync(copy, 0, copy.Length, cancellationToken));
		}

		private async Task SendAsync(byte[]? before, byte[]? buffer, int offset, int count, byte[]? after, CancellationToken cancellationToken)
		{
			Exception? failure = null;
			try
			{
				Stream stream = _connection.Wire.Stream;
				if (before != null) await stream.WriteAsync(before, 0, before.Length, cancellationToken).ConfigureAwait(false);
				if (buffer != null) await stream.WriteAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
				if (after != null) await stream.WriteAsync(after, 0, after.Length, cancellationToken).ConfigureAwait(false);
			}
			catch (IOException exception)
			{
				failure = Failed(exception);
			}
			catch (ObjectDisposedException exception)
			{
				failure = Failed(exception);
			}
			if (failure != null) throw failure;
		}

		/// <summary>Ends the response without sending anything more: the connection is closed.</summary>
		internal void Abort()
		{
			if (Interlocked.Exchange(ref _closed, 1) != 0) return;
			_connection.Close();
			_response.Finished(false);
		}

		/// <summary>Sends what is left to send (the head when nothing was written, the end of the chunks) and ends the response.</summary>
		protected override void Dispose(bool disposing)
		{
			if (Interlocked.Exchange(ref _closed, 1) != 0) return;

			bool incomplete = false;
			try
			{
				byte[]? last = TakeHead(true);
				if (!_noBody)
				{
					if (_bodyKind == HttpBody.Chunked) last = Join(last, s_lastChunk);
					else if (_bodyKind == HttpBody.Length && _left != 0) incomplete = true;
				}

				if (!_failed && !_connection.IsClosed && last != null)
				{
					_connection.Wire.Stream.Write(last, 0, last.Length);
				}
			}
			catch (IOException)
			{
				_failed = true;
			}
			catch (ObjectDisposedException)
			{
				_failed = true;
			}

			bool reuse = _reuse && !_failed && !incomplete && !_connection.IsClosed;
			if (!reuse) _connection.Close();
			_response.Finished(reuse);

			if (incomplete && !_failed) throw new InvalidOperationException("Cannot close stream until all bytes are written.");
		}
	}
}
