using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// The older HTTP client of .NET: WebRequest.Create, HttpWebRequest, HttpWebResponse. See HttpExchange.cs
// for how requests are sent and for what is not supported.
//
// Deviations from .NET:
// - Only "http" and "https" addresses: no FileWebRequest, no FtpWebRequest, no WebRequest.RegisterPrefix.
// - No BeginGetResponse/EndGetResponse and BeginGetRequestStream/EndGetRequestStream (there is no
//   IAsyncResult in this library): use GetResponseAsync and GetRequestStreamAsync.
// - The body of a request is collected in memory and sent, with its length, when the response is asked for.
// - KeepAlive, Pipelined, SendChunked, ProtocolVersion and the like are kept but change nothing: a request
//   is HTTP/1.1 on a connection of its own.
// - The InnerException of a WebException for a failed connection is the SocketException itself (in .NET
//   Framework as well; newer versions of .NET put an HttpRequestException in between).

namespace System.Net
{
	public enum WebExceptionStatus
	{
		Success = 0,
		NameResolutionFailure = 1,
		ConnectFailure = 2,
		ReceiveFailure = 3,
		SendFailure = 4,
		PipelineFailure = 5,
		RequestCanceled = 6,
		ProtocolError = 7,
		ConnectionClosed = 8,
		TrustFailure = 9,
		SecureChannelFailure = 10,
		ServerProtocolViolation = 11,
		KeepAliveFailure = 12,
		Pending = 13,
		Timeout = 14,
		ProxyNameResolutionFailure = 15,
		UnknownError = 16,
		MessageLengthLimitExceeded = 17,
		CacheEntryNotFound = 18,
		RequestProhibitedByCachePolicy = 19,
		RequestProhibitedByProxy = 20
	}

	/// <summary>A request that failed: see <see cref="Status"/>, and <see cref="Response"/> when the server answered with an error.</summary>
	public class WebException : InvalidOperationException
	{
		private readonly WebExceptionStatus _status = WebExceptionStatus.UnknownError;
		private readonly WebResponse? _response;

		public WebException()
		{
		}

		public WebException(string? message) : base(message)
		{
		}

		public WebException(string? message, Exception? innerException) : base(message, innerException)
		{
		}

		public WebException(string? message, WebExceptionStatus status) : base(message)
		{
			_status = status;
		}

		public WebException(string? message, Exception? innerException, WebExceptionStatus status, WebResponse? response) : base(message, innerException)
		{
			_status = status;
			_response = response;
		}

		public WebExceptionStatus Status => _status;
		public WebResponse? Response => _response;
	}

	/// <summary>A request to an address. See the top of this file.</summary>
	public abstract class WebRequest
	{
		protected WebRequest()
		{
		}

		public static WebRequest Create(string requestUriString)
		{
			if (requestUriString == null) throw new ArgumentNullException("requestUriString");
			return Create(new Uri(requestUriString));
		}

		public static WebRequest Create(Uri requestUri)
		{
			if (requestUri == null) throw new ArgumentNullException("requestUri");
			if (requestUri.IsAbsoluteUri && (requestUri.Scheme == Uri.UriSchemeHttp || requestUri.Scheme == Uri.UriSchemeHttps))
			{
				return new HttpWebRequest(requestUri);
			}
			throw new NotSupportedException("The URI prefix is not recognized.");
		}

		public static WebRequest CreateDefault(Uri requestUri) => Create(requestUri);

		public static HttpWebRequest CreateHttp(string requestUriString)
		{
			if (requestUriString == null) throw new ArgumentNullException("requestUriString");
			return CreateHttp(new Uri(requestUriString));
		}

		public static HttpWebRequest CreateHttp(Uri requestUri)
		{
			if (requestUri == null) throw new ArgumentNullException("requestUri");
			if (!requestUri.IsAbsoluteUri || (requestUri.Scheme != Uri.UriSchemeHttp && requestUri.Scheme != Uri.UriSchemeHttps))
			{
				throw new NotSupportedException("The URI prefix is not recognized.");
			}
			return new HttpWebRequest(requestUri);
		}

		public virtual string Method
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual Uri RequestUri => throw new NotImplementedException();

		public virtual WebHeaderCollection Headers
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual long ContentLength
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual string? ContentType
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual int Timeout
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual bool PreAuthenticate
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual Stream GetRequestStream() => throw new NotImplementedException();
		public virtual WebResponse GetResponse() => throw new NotImplementedException();
		public virtual Task<Stream> GetRequestStreamAsync() => throw new NotImplementedException();
		public virtual Task<WebResponse> GetResponseAsync() => throw new NotImplementedException();
		public virtual void Abort() => throw new NotImplementedException();
	}

	/// <summary>The response to a <see cref="WebRequest"/>.</summary>
	public abstract class WebResponse : IDisposable
	{
		protected WebResponse()
		{
		}

		public virtual long ContentLength
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual string ContentType
		{
			get => throw new NotImplementedException();
			set => throw new NotImplementedException();
		}

		public virtual WebHeaderCollection Headers => throw new NotImplementedException();
		public virtual Uri ResponseUri => throw new NotImplementedException();
		public virtual bool IsFromCache => false;
		public virtual bool IsMutuallyAuthenticated => false;
		public virtual bool SupportsHeaders => false;

		public virtual Stream GetResponseStream() => throw new NotImplementedException();

		public virtual void Close()
		{
		}

		public void Dispose()
		{
			Dispose(true);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposing) Close();
		}
	}

	/// <summary>An HTTP request. See the top of this file.</summary>
	public class HttpWebRequest : WebRequest
	{
		private readonly Uri _uri;
		private WebHeaderCollection _headers = new WebHeaderCollection();
		private string _method = "GET";
		private long _contentLength = -1;
		private int _timeout = 100000;
		private int _readWriteTimeout = 300000;
		private bool _allowAutoRedirect = true;
		private int _maximumAutomaticRedirections = 50;
		private bool _keepAlive = true;
		private bool _pipelined = true;
		private bool _preAuthenticate;
		private bool _sendChunked;
		private bool _allowWriteStreamBuffering = true;
		private Version _protocolVersion = HttpVersion.Version11;

		private MemoryStream? _requestStream;
		private HttpExchange? _exchange;
		private bool _sent;
		private bool _haveResponse;
		private volatile bool _aborted;
		private CancellationTokenSource? _cancellation;

		internal HttpWebRequest(Uri uri)
		{
			_uri = uri;
		}

		/// <summary>The address the request was created for.</summary>
		public override Uri RequestUri => _uri;

		/// <summary>The address that answered: another one than <see cref="RequestUri"/> when the request was sent on.</summary>
		public Uri Address => _exchange != null ? _exchange.Uri : _uri;

		public override string Method
		{
			get => _method;
			set
			{
				if (string.IsNullOrEmpty(value) || !WebHeaderCollection.IsValidName(value)) throw new ArgumentException("Cannot set null or blank methods on request.", "value");
				_method = value;
			}
		}

		public override WebHeaderCollection Headers
		{
			get => _headers;
			set
			{
				CheckNotSent();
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

		private void CheckNotSent()
		{
			if (_sent) throw new InvalidOperationException("This operation cannot be performed after the request has been submitted.");
		}

		private string? GetHeader(string name) => _headers.Get(name);

		private void SetHeader(string name, string? value)
		{
			CheckNotSent();
			if (string.IsNullOrEmpty(value)) _headers.Remove(name);
			else _headers.Set(name, value);
		}

		/// <summary>The length of the body, -1 when not set. The body is sent with the length it has.</summary>
		public override long ContentLength
		{
			get => _contentLength;
			set
			{
				CheckNotSent();
				if (value < 0) throw new ArgumentOutOfRangeException("value", "The Content-Length value must be greater than or equal to zero.");
				_contentLength = value;
			}
		}

		public override string? ContentType
		{
			get => GetHeader("Content-Type");
			set => SetHeader("Content-Type", value);
		}

		public string? Accept
		{
			get => GetHeader("Accept");
			set => SetHeader("Accept", value);
		}

		public string? UserAgent
		{
			get => GetHeader("User-Agent");
			set => SetHeader("User-Agent", value);
		}

		public string? Referer
		{
			get => GetHeader("Referer");
			set => SetHeader("Referer", value);
		}

		public string? MediaType
		{
			get => GetHeader("Content-Type");
			set => SetHeader("Content-Type", value);
		}

		public string? TransferEncoding
		{
			get => GetHeader("Transfer-Encoding");
			set => SetHeader("Transfer-Encoding", value);
		}

		public string? Connection
		{
			get => GetHeader("Connection");
			set => SetHeader("Connection", value);
		}

		public string? Expect
		{
			get => GetHeader("Expect");
			set => SetHeader("Expect", value);
		}

		/// <summary>The Host header; the host of the address when not set.</summary>
		public string Host
		{
			get => GetHeader("Host") ?? (_uri.IsDefaultPort ? _uri.Host : _uri.Host + ":" + _uri.Port.ToString());
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				SetHeader("Host", value);
			}
		}

		/// <summary>How long the request may take, in milliseconds; -1 without limit.</summary>
		public override int Timeout
		{
			get => _timeout;
			set
			{
				if (value < 0 && value != System.Threading.Timeout.Infinite) throw new ArgumentOutOfRangeException("value", "Timeout can be only be set to 'System.Threading.Timeout.Infinite' or a value >= 0.");
				_timeout = value;
			}
		}

		public int ReadWriteTimeout
		{
			get => _readWriteTimeout;
			set
			{
				if (value <= 0 && value != System.Threading.Timeout.Infinite) throw new ArgumentOutOfRangeException("value", "Timeout can be only be set to 'System.Threading.Timeout.Infinite' or a value > 0.");
				_readWriteTimeout = value;
			}
		}

		public virtual bool AllowAutoRedirect
		{
			get => _allowAutoRedirect;
			set => _allowAutoRedirect = value;
		}

		public int MaximumAutomaticRedirections
		{
			get => _maximumAutomaticRedirections;
			set
			{
				if (value <= 0) throw new ArgumentException("The specified value must be greater than 0.", "value");
				_maximumAutomaticRedirections = value;
			}
		}

		// ---- kept, without effect: see the top of this file ----

		public bool KeepAlive
		{
			get => _keepAlive;
			set => _keepAlive = value;
		}

		public bool Pipelined
		{
			get => _pipelined;
			set => _pipelined = value;
		}

		public override bool PreAuthenticate
		{
			get => _preAuthenticate;
			set => _preAuthenticate = value;
		}

		public bool SendChunked
		{
			get => _sendChunked;
			set
			{
				CheckNotSent();
				_sendChunked = value;
			}
		}

		public virtual bool AllowWriteStreamBuffering
		{
			get => _allowWriteStreamBuffering;
			set => _allowWriteStreamBuffering = value;
		}

		public Version ProtocolVersion
		{
			get => _protocolVersion;
			set
			{
				if (value != HttpVersion.Version10 && value != HttpVersion.Version11) throw new ArgumentException("Only HTTP/1.0 and HTTP/1.1 version requests are currently supported.", "value");
				_protocolVersion = value;
			}
		}

		/// <summary>Whether a response was received.</summary>
		public virtual bool HaveResponse => _haveResponse;

		// ---- sending ----

		/// <summary>A stream for the body of the request; it is sent when the response is asked for.</summary>
		public override Stream GetRequestStream()
		{
			if (_aborted) throw new WebException("The request was aborted: The request was canceled.", WebExceptionStatus.RequestCanceled);
			if (_method == "GET" || _method == "HEAD") throw new ProtocolViolationException("Cannot send a content-body with this verb-type.");
			CheckNotSent();

			if (_requestStream == null) _requestStream = new RequestStream();
			return _requestStream;
		}

		public override Task<Stream> GetRequestStreamAsync()
		{
			return Task.FromResult(GetRequestStream());
		}

		/// <summary>The body of a request: what was written to it is still there when it is closed.</summary>
		private sealed class RequestStream : MemoryStream
		{
			internal byte[]? Written;

			protected override void Dispose(bool disposing)
			{
				if (Written == null) Written = ToArray();
				base.Dispose(disposing);
			}
		}

		private HttpExchange CreateExchange()
		{
			if (_aborted) throw new WebException("The request was aborted: The request was canceled.", WebExceptionStatus.RequestCanceled);
			CheckNotSent();
			_sent = true;

			var exchange = new HttpExchange(_uri);
			exchange.Method = _method;
			exchange.AllowAutoRedirect = _allowAutoRedirect;
			exchange.MaxRedirects = _maximumAutomaticRedirections;
			exchange.Timeout = _timeout;

			for (int i = 0; i != _headers.Count; ++i)
			{
				string[]? values = _headers.GetValues(i);
				if (values == null) continue;
				for (int n = 0; n != values.Length; ++n) exchange.Headers.AddInternal(_headers.GetKey(i)!, values[n]);
			}

			var stream = _requestStream as RequestStream;
			if (stream != null)
			{
				byte[] body = stream.Written ?? stream.ToArray();
				exchange.Body = body;
				exchange.BodyCount = body.Length;
			}

			_exchange = exchange;
			return exchange;
		}

		/// <summary>The exception a failed request ends with, or null for an exception that is passed on as it is.</summary>
		private WebException? Failure(Exception exception, HttpExchange exchange)
		{
			var socketException = exception as SocketException ?? exception.InnerException as SocketException;

			if (exception is OperationCanceledException)
			{
				if (_aborted) return new WebException("The request was aborted: The request was canceled.", exception, WebExceptionStatus.RequestCanceled, null);
				return new WebException("The operation has timed out.", exception, WebExceptionStatus.Timeout, null);
			}

			if (!(exception is IOException) && !(exception is SocketException) && !(exception is ObjectDisposedException)
				&& !(exception is NotSupportedException) && !(exception is System.Security.Authentication.AuthenticationException))
			{
				return null;
			}

			if (_aborted) return new WebException("The request was aborted: The request was canceled.", exception, WebExceptionStatus.RequestCanceled, null);

			WebExceptionStatus status;
			if (socketException != null && socketException.SocketErrorCode == SocketError.TimedOut && exchange.Stage != HttpExchange.Connecting)
			{
				return new WebException("The operation has timed out.", socketException, WebExceptionStatus.Timeout, null);
			}
			else if (exchange.Stage == HttpExchange.Connecting)
			{
				if (socketException == null)
				{
					status = WebExceptionStatus.SecureChannelFailure;
				}
				else
				{
					SocketError error = socketException.SocketErrorCode;
					bool name = error == SocketError.HostNotFound || error == SocketError.TryAgain || error == SocketError.NoData;
					status = name ? WebExceptionStatus.NameResolutionFailure : WebExceptionStatus.ConnectFailure;
				}
			}
			else if (exchange.Stage == HttpExchange.Sending)
			{
				status = WebExceptionStatus.SendFailure;
			}
			else
			{
				status = WebExceptionStatus.ReceiveFailure;
			}

			Exception inner = socketException != null ? socketException : exception;
			return new WebException(inner.Message, inner, status, null);
		}

		private WebResponse CreateResponse(HttpExchange exchange)
		{
			_haveResponse = true;
			var response = new HttpWebResponse(exchange);
			if (exchange.StatusCode >= 400)
			{
				throw new WebException("The remote server returned an error: (" + exchange.StatusCode.ToString() + ") " + response.StatusDescription + ".",
					null, WebExceptionStatus.ProtocolError, response);
			}
			return response;
		}

		/// <summary>
		/// Sends the request and waits for the response. A response that says that the request failed
		/// (status 400 and above) is thrown as a <see cref="WebException"/> that has the response.
		/// </summary>
		public override WebResponse GetResponse()
		{
			HttpExchange exchange = CreateExchange();
			try
			{
				exchange.Send();
			}
			catch (Exception exception)
			{
				WebException? failure = Failure(exception, exchange);
				if (failure == null) throw;
				throw failure;
			}
			return CreateResponse(exchange);
		}

		public override Task<WebResponse> GetResponseAsync()
		{
			HttpExchange exchange = CreateExchange();
			return GetResponseAsync(exchange);
		}

		private async Task<WebResponse> GetResponseAsync(HttpExchange exchange)
		{
			var cancellation = new CancellationTokenSource();
			_cancellation = cancellation;
			if (_timeout > 0) cancellation.CancelAfter(_timeout);

			WebException? failure = null;
			try
			{
				if (_aborted) cancellation.Cancel();
				await exchange.SendAsync(cancellation.Token).ConfigureAwait(false);
			}
			catch (Exception exception)
			{
				failure = Failure(exception, exchange);
				if (failure == null) throw;
			}
			finally
			{
				_cancellation = null;
				cancellation.Dispose();
			}

			if (failure != null) throw failure;
			return CreateResponse(exchange);
		}

		/// <summary>Gives the request up: one that waits for its response fails.</summary>
		public override void Abort()
		{
			_aborted = true;
			CancellationTokenSource? cancellation = _cancellation;
			if (cancellation == null) return;
			try
			{
				cancellation.Cancel();
			}
			catch (ObjectDisposedException)
			{
			}
		}
	}

	/// <summary>The response to an <see cref="HttpWebRequest"/>.</summary>
	public class HttpWebResponse : WebResponse
	{
		private readonly HttpExchange _exchange;
		private bool _closed;

		internal HttpWebResponse(HttpExchange exchange)
		{
			_exchange = exchange;
		}

		public virtual HttpStatusCode StatusCode => (HttpStatusCode)_exchange.StatusCode;

		/// <summary>The text the server sent after the status code.</summary>
		public virtual string StatusDescription => _exchange.ReasonPhrase;

		/// <summary>The length of the body; -1 when the server did not say.</summary>
		public override long ContentLength
		{
			get => _exchange.ContentLength;
			set => throw new NotSupportedException();
		}

		public override string ContentType
		{
			get => _exchange.ResponseHeaders.Get("Content-Type") ?? string.Empty;
			set => throw new NotSupportedException();
		}

		public override WebHeaderCollection Headers => _exchange.ResponseHeaders;
		public override bool SupportsHeaders => true;

		/// <summary>The address that answered.</summary>
		public override Uri ResponseUri => _exchange.Uri;

		public virtual string Method => _exchange.Method;
		public Version ProtocolVersion => _exchange.Version;
		public string Server => _exchange.ResponseHeaders.Get("Server") ?? string.Empty;
		public string? ContentEncoding => _exchange.ResponseHeaders.Get("Content-Encoding") ?? string.Empty;

		/// <summary>The name of the character set of the Content-Type header; "ISO-8859-1" for text without one, like in .NET.</summary>
		public string? CharacterSet
		{
			get
			{
				string? contentType = _exchange.ResponseHeaders.Get("Content-Type");
				if (contentType == null) return null;

				string? charset = HttpWire.GetParameter(contentType, "charset");
				if (!string.IsNullOrEmpty(charset)) return charset;
				return contentType.TrimStart().StartsWith("text/", StringComparison.OrdinalIgnoreCase) ? "ISO-8859-1" : string.Empty;
			}
		}

		public string GetResponseHeader(string headerName)
		{
			return _exchange.ResponseHeaders.Get(headerName) ?? string.Empty;
		}

		/// <summary>The body of the response.</summary>
		public override Stream GetResponseStream()
		{
			if (_closed) throw new ObjectDisposedException(GetType().FullName);
			return _exchange.ResponseStream;
		}

		/// <summary>Closes the body, and with it the connection.</summary>
		public override void Close()
		{
			if (_closed) return;
			_closed = true;
			_exchange.ResponseStream.Dispose();
		}
	}
}
