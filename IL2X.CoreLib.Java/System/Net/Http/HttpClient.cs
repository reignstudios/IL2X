using System.Collections.Generic;
using System.IO;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// HttpClient and what goes with it. See System\Net\HttpExchange.cs for how requests are sent and for what
// is not supported (connections are not used again, no proxies, cookies, credentials or decompression).
//
// Deviations from .NET in this file:
// - HttpClientHandler is the only handler that sends requests (no SocketsHttpHandler, no DelegatingHandler);
//   a handler of the program can derive from HttpMessageHandler.
// - HttpRequestMessage has no Options/Properties and no VersionPolicy; requests are always HTTP/1.1.

namespace System.Net.Http
{
	/// <summary>When a task for a response completes.</summary>
	public enum HttpCompletionOption
	{
		/// <summary>When the body of the response was read into memory.</summary>
		ResponseContentRead = 0,

		/// <summary>When the head of the response was received; the body is read by the program.</summary>
		ResponseHeadersRead = 1
	}

	/// <summary>A request that could not be sent, or a response that says it failed (see <see cref="HttpResponseMessage.EnsureSuccessStatusCode"/>).</summary>
	public class HttpRequestException : Exception
	{
		public HttpRequestException()
		{
		}

		public HttpRequestException(string? message) : base(message)
		{
		}

		public HttpRequestException(string? message, Exception? inner) : base(message, inner)
		{
		}

		public HttpRequestException(string? message, Exception? inner, HttpStatusCode? statusCode) : base(message, inner)
		{
			StatusCode = statusCode;
		}

		/// <summary>The status of the response, when there was one.</summary>
		public HttpStatusCode? StatusCode { get; }
	}

	/// <summary>The method of a request, like GET.</summary>
	public class HttpMethod : IEquatable<HttpMethod>
	{
		private static readonly HttpMethod s_get = new HttpMethod("GET");
		private static readonly HttpMethod s_put = new HttpMethod("PUT");
		private static readonly HttpMethod s_post = new HttpMethod("POST");
		private static readonly HttpMethod s_delete = new HttpMethod("DELETE");
		private static readonly HttpMethod s_head = new HttpMethod("HEAD");
		private static readonly HttpMethod s_options = new HttpMethod("OPTIONS");
		private static readonly HttpMethod s_trace = new HttpMethod("TRACE");
		private static readonly HttpMethod s_patch = new HttpMethod("PATCH");
		private static readonly HttpMethod s_connect = new HttpMethod("CONNECT");

		private readonly string _method;

		public HttpMethod(string method)
		{
			if (string.IsNullOrEmpty(method)) throw new ArgumentException("The value cannot be null or empty.", "method");
			if (!WebHeaderCollection.IsValidName(method)) throw new FormatException("The format of the HTTP method is invalid.");
			_method = method;
		}

		public static HttpMethod Get => s_get;
		public static HttpMethod Put => s_put;
		public static HttpMethod Post => s_post;
		public static HttpMethod Delete => s_delete;
		public static HttpMethod Head => s_head;
		public static HttpMethod Options => s_options;
		public static HttpMethod Trace => s_trace;
		public static HttpMethod Patch => s_patch;
		public static HttpMethod Connect => s_connect;

		public string Method => _method;

		public bool Equals(HttpMethod? other)
		{
			return (object?)other != null && string.Equals(_method, other._method, StringComparison.OrdinalIgnoreCase);
		}

		public override bool Equals(object? obj) => Equals(obj as HttpMethod);
		public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(_method);
		public override string ToString() => _method;

		public static bool operator ==(HttpMethod? left, HttpMethod? right)
		{
			return (object?)left == null ? (object?)right == null : left.Equals(right);
		}

		public static bool operator !=(HttpMethod? left, HttpMethod? right) => !(left == right);
	}

	/// <summary>A request.</summary>
	public class HttpRequestMessage : IDisposable
	{
		private HttpMethod _method;
		private Version _version = HttpVersion.Version11;
		private HttpRequestHeaders? _headers;

		public HttpRequestMessage() : this(HttpMethod.Get, (Uri?)null)
		{
		}

		public HttpRequestMessage(HttpMethod method, string? requestUri) : this(method, string.IsNullOrEmpty(requestUri) ? null : new Uri(requestUri!, UriKind.RelativeOrAbsolute))
		{
		}

		public HttpRequestMessage(HttpMethod method, Uri? requestUri)
		{
			if (method == null) throw new ArgumentNullException("method");
			_method = method;
			RequestUri = requestUri;
		}

		public HttpMethod Method
		{
			get => _method;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				_method = value;
			}
		}

		public Uri? RequestUri { get; set; }
		public HttpContent? Content { get; set; }
		public HttpRequestHeaders Headers => _headers ??= new HttpRequestHeaders();

		/// <summary>Kept; requests are sent as HTTP/1.1.</summary>
		public Version Version
		{
			get => _version;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				_version = value;
			}
		}

		public override string ToString()
		{
			var text = new StringBuilder();
			text.Append("Method: ").Append(_method.Method);
			text.Append(", RequestUri: '").Append(RequestUri == null ? "<null>" : RequestUri.ToString());
			text.Append("', Version: ").Append(_version.ToString());
			text.Append(", Content: ").Append(Content == null ? "<null>" : Content.GetType().FullName);
			return text.ToString();
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposing && Content != null) Content.Dispose();
		}

		public void Dispose()
		{
			Dispose(true);
		}
	}

	/// <summary>A response.</summary>
	public class HttpResponseMessage : IDisposable
	{
		private HttpStatusCode _statusCode;
		private string? _reasonPhrase;
		private Version _version = HttpVersion.Version11;
		private HttpResponseHeaders? _headers;
		private HttpContent? _content;

		public HttpResponseMessage() : this(HttpStatusCode.OK)
		{
		}

		public HttpResponseMessage(HttpStatusCode statusCode)
		{
			if ((int)statusCode < 0 || (int)statusCode > 999) throw new ArgumentOutOfRangeException("statusCode");
			_statusCode = statusCode;
		}

		public HttpStatusCode StatusCode
		{
			get => _statusCode;
			set
			{
				if ((int)value < 0 || (int)value > 999) throw new ArgumentOutOfRangeException("value");
				_statusCode = value;
			}
		}

		/// <summary>The text after the status code; the usual text of the code when the server sent none.</summary>
		public string? ReasonPhrase
		{
			get => _reasonPhrase ?? HttpStatusDescription.Get((int)_statusCode);
			set => _reasonPhrase = value;
		}

		public Version Version
		{
			get => _version;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				_version = value;
			}
		}

		public HttpResponseHeaders Headers => _headers ??= new HttpResponseHeaders();

		/// <summary>The body; an empty one when the response has none.</summary>
		public HttpContent Content
		{
			get => _content ??= new ByteArrayContent(Array.Empty<byte>());
			set => _content = value;
		}

		public HttpRequestMessage? RequestMessage { get; set; }

		/// <summary>Whether the status is one of 200 to 299.</summary>
		public bool IsSuccessStatusCode => (int)_statusCode >= 200 && (int)_statusCode <= 299;

		/// <summary>Throws an <see cref="HttpRequestException"/> when the status is not one of 200 to 299.</summary>
		public HttpResponseMessage EnsureSuccessStatusCode()
		{
			if (!IsSuccessStatusCode)
			{
				string reason = ReasonPhrase ?? string.Empty;
				string message = reason.Length == 0
					? "Response status code does not indicate success: " + ((int)_statusCode).ToString() + "."
					: "Response status code does not indicate success: " + ((int)_statusCode).ToString() + " (" + reason + ").";
				throw new HttpRequestException(message, null, _statusCode);
			}
			return this;
		}

		public override string ToString()
		{
			var text = new StringBuilder();
			text.Append("StatusCode: ").Append((int)_statusCode);
			text.Append(", ReasonPhrase: '").Append(ReasonPhrase ?? "<null>");
			text.Append("', Version: ").Append(_version.ToString());
			text.Append(", Content: ").Append(_content == null ? "<null>" : _content.GetType().FullName);
			return text.ToString();
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposing && _content != null) _content.Dispose();
		}

		public void Dispose()
		{
			Dispose(true);
		}
	}

	/// <summary>What sends requests for an <see cref="HttpClient"/>.</summary>
	public abstract class HttpMessageHandler : IDisposable
	{
		protected HttpMessageHandler()
		{
		}

		protected internal abstract Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken);

		protected internal virtual HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			throw new NotSupportedException("The synchronous method is not supported by '" + GetType().FullName + "'.");
		}

		protected virtual void Dispose(bool disposing)
		{
		}

		public void Dispose()
		{
			Dispose(true);
		}
	}

	/// <summary>The body of a response that is read from its connection.</summary>
	internal sealed class HttpResponseContent : HttpContent
	{
		private readonly Stream _stream;
		private bool _consumed;

		internal HttpResponseContent(Stream stream)
		{
			_stream = stream;
		}

		private void Consume()
		{
			if (_consumed) throw new InvalidOperationException("The stream was already consumed. It cannot be read again.");
			_consumed = true;
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
		{
			return SerializeToStreamAsync(stream, context, CancellationToken.None);
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			Consume();
			return _stream.CopyToAsync(stream, 81920, cancellationToken);
		}

		protected override void SerializeToStream(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			Consume();
			_stream.CopyTo(stream);
		}

		protected internal override bool TryComputeLength(out long length)
		{
			length = 0;
			return false;
		}

		protected override Task<Stream> CreateContentReadStreamAsync()
		{
			Consume();
			return Task.FromResult(_stream);
		}

		protected override Stream CreateContentReadStream(CancellationToken cancellationToken)
		{
			Consume();
			return _stream;
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) _stream.Dispose();
			base.Dispose(disposing);
		}
	}

	/// <summary>Sends requests over the sockets of this library. See the top of this file.</summary>
	public class HttpClientHandler : HttpMessageHandler
	{
		private bool _allowAutoRedirect = true;
		private int _maxAutomaticRedirections = 50;

		public HttpClientHandler()
		{
		}

		/// <summary>Whether a response that sends the client to another address is followed.</summary>
		public bool AllowAutoRedirect
		{
			get => _allowAutoRedirect;
			set => _allowAutoRedirect = value;
		}

		public int MaxAutomaticRedirections
		{
			get => _maxAutomaticRedirections;
			set
			{
				if (value <= 0) throw new ArgumentOutOfRangeException("value");
				_maxAutomaticRedirections = value;
			}
		}

		public virtual bool SupportsAutomaticDecompression => false;
		public virtual bool SupportsProxy => false;
		public virtual bool SupportsRedirectConfiguration => true;

		/// <summary>There are no proxies: only false can be set.</summary>
		public bool UseProxy
		{
			get => false;
			set
			{
				if (value) throw new PlatformNotSupportedException("Proxies are not supported.");
			}
		}

		/// <summary>There are no cookies: only false can be set.</summary>
		public bool UseCookies
		{
			get => false;
			set
			{
				if (value) throw new PlatformNotSupportedException("Cookies are not supported.");
			}
		}

		private HttpExchange CreateExchange(HttpRequestMessage request)
		{
			if (request == null) throw new ArgumentNullException("request");
			Uri? uri = request.RequestUri;
			if (uri == null || !uri.IsAbsoluteUri)
			{
				throw new InvalidOperationException("An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set.");
			}

			var exchange = new HttpExchange(uri);
			exchange.Method = request.Method.Method;
			exchange.AllowAutoRedirect = _allowAutoRedirect;
			exchange.MaxRedirects = _maxAutomaticRedirections;
			Copy(request.Headers.Store, exchange.Headers, false);
			return exchange;
		}

		private static void Copy(WebHeaderCollection from, WebHeaderCollection to, bool withoutLength)
		{
			for (int i = 0; i != from.Count; ++i)
			{
				string name = from.GetKey(i)!;
				if (withoutLength && string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase)) continue;

				string[]? values = from.GetValues(i);
				if (values == null) continue;
				for (int n = 0; n != values.Length; ++n) to.AddInternal(name, values[n]);
			}
		}

		private static void SetBody(HttpExchange exchange, HttpContent content)
		{
			byte[] body = content.Buffered!;
			exchange.Body = body;
			exchange.BodyCount = body.Length;
			Copy(content.Headers.Store, exchange.Headers, true);
		}

		private static HttpResponseMessage CreateResponse(HttpExchange exchange, HttpRequestMessage request)
		{
			var response = new HttpResponseMessage((HttpStatusCode)exchange.StatusCode);
			response.ReasonPhrase = exchange.ReasonPhrase;
			response.Version = exchange.Version;
			response.RequestMessage = request;

			// like .NET: the request says where the response came from
			request.RequestUri = exchange.Uri;

			var content = new HttpResponseContent(exchange.ResponseStream);
			WebHeaderCollection headers = exchange.ResponseHeaders;
			for (int i = 0; i != headers.Count; ++i)
			{
				string name = headers.GetKey(i)!;
				string[]? values = headers.GetValues(i);
				if (values == null) continue;

				HttpHeaders target = HttpContentHeaders.IsContentHeader(name) ? content.Headers : response.Headers;
				for (int n = 0; n != values.Length; ++n) target.Store.AddInternal(name, values[n]);
			}
			response.Content = content;
			return response;
		}

		/// <summary>The exception a request that could not be sent ends with, or null for one that is passed on as it is.</summary>
		private static HttpRequestException? Failure(Exception exception, HttpExchange exchange)
		{
			if (!(exception is IOException) && !(exception is SocketException) && !(exception is ObjectDisposedException)
				&& !(exception is NotSupportedException) && !(exception is System.Security.Authentication.AuthenticationException))
			{
				return null;
			}

			string message;
			if (exception is SocketException)
			{
				message = exception.Message + " (" + exchange.Uri.Host + ":" + exchange.Uri.Port.ToString() + ")";
			}
			else if (exchange.Stage == HttpExchange.Connecting)
			{
				message = "The SSL connection could not be established, see inner exception.";
			}
			else if (exchange.Stage == HttpExchange.Sending)
			{
				message = "An error occurred while sending the request.";
			}
			else
			{
				message = exception.Message;
			}
			return new HttpRequestException(message, exception);
		}

		protected internal override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			HttpExchange exchange = CreateExchange(request);
			HttpContent? content = request.Content;
			if (content != null)
			{
				await content.LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
				SetBody(exchange, content);
			}

			HttpRequestException? failure = null;
			try
			{
				await exchange.SendAsync(cancellationToken).ConfigureAwait(false);
			}
			catch (Exception exception)
			{
				failure = Failure(exception, exchange);
				if (failure == null) throw;
			}
			if (failure != null) throw failure;
			return CreateResponse(exchange, request);
		}

		protected internal override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			HttpExchange exchange = CreateExchange(request);
			HttpContent? content = request.Content;
			if (content != null)
			{
				content.LoadIntoBuffer(cancellationToken);
				SetBody(exchange, content);
			}

			try
			{
				exchange.Send();
			}
			catch (Exception exception)
			{
				HttpRequestException? failure = Failure(exception, exchange);
				if (failure == null) throw;
				throw failure;
			}
			return CreateResponse(exchange, request);
		}
	}

	/// <summary>Sends requests with a handler.</summary>
	public class HttpMessageInvoker : IDisposable
	{
		private readonly HttpMessageHandler _handler;
		private readonly bool _disposeHandler;
		private bool _disposed;

		public HttpMessageInvoker(HttpMessageHandler handler) : this(handler, true)
		{
		}

		public HttpMessageInvoker(HttpMessageHandler handler, bool disposeHandler)
		{
			if (handler == null) throw new ArgumentNullException("handler");
			_handler = handler;
			_disposeHandler = disposeHandler;
		}

		private protected void CheckDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(GetType().FullName);
		}

		public virtual Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			if (request == null) throw new ArgumentNullException("request");
			CheckDisposed();
			return _handler.SendAsync(request, cancellationToken);
		}

		public virtual HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			if (request == null) throw new ArgumentNullException("request");
			CheckDisposed();
			return _handler.Send(request, cancellationToken);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposing && !_disposed)
			{
				_disposed = true;
				if (_disposeHandler) _handler.Dispose();
			}
		}

		public void Dispose()
		{
			Dispose(true);
		}
	}

	/// <summary>Sends HTTP requests. See the top of this file.</summary>
	public class HttpClient : HttpMessageInvoker
	{
		private static readonly TimeSpan s_defaultTimeout = TimeSpan.FromSeconds(100.0);

		private Uri? _baseAddress;
		private TimeSpan _timeout = s_defaultTimeout;
		private long _maxResponseContentBufferSize = int.MaxValue;
		private HttpRequestHeaders? _defaultRequestHeaders;
		private CancellationTokenSource _pending = new CancellationTokenSource();

		public HttpClient() : this(new HttpClientHandler(), true)
		{
		}

		public HttpClient(HttpMessageHandler handler) : this(handler, true)
		{
		}

		public HttpClient(HttpMessageHandler handler, bool disposeHandler) : base(handler, disposeHandler)
		{
		}

		/// <summary>The address that addresses of requests that are not complete are taken from.</summary>
		public Uri? BaseAddress
		{
			get => _baseAddress;
			set
			{
				if (value != null && !value.IsAbsoluteUri) throw new ArgumentException("The base address must be an absolute URI.", "value");
				_baseAddress = value;
			}
		}

		/// <summary>How long a request may take; <see cref="System.Threading.Timeout.InfiniteTimeSpan"/> for no limit.</summary>
		public TimeSpan Timeout
		{
			get => _timeout;
			set
			{
				if (value != System.Threading.Timeout.InfiniteTimeSpan && (value <= TimeSpan.Zero || value.TotalMilliseconds > int.MaxValue))
				{
					throw new ArgumentOutOfRangeException("value");
				}
				_timeout = value;
			}
		}

		/// <summary>Kept; the body of a response is not limited.</summary>
		public long MaxResponseContentBufferSize
		{
			get => _maxResponseContentBufferSize;
			set
			{
				if (value <= 0) throw new ArgumentOutOfRangeException("value");
				_maxResponseContentBufferSize = value;
			}
		}

		/// <summary>Headers that every request gets, unless it has them itself.</summary>
		public HttpRequestHeaders DefaultRequestHeaders => _defaultRequestHeaders ??= new HttpRequestHeaders();

		private static Uri? CreateUri(string? uri)
		{
			return string.IsNullOrEmpty(uri) ? null : new Uri(uri!, UriKind.RelativeOrAbsolute);
		}

		// ---- GET ----

		public Task<HttpResponseMessage> GetAsync(string? requestUri) => GetAsync(CreateUri(requestUri));
		public Task<HttpResponseMessage> GetAsync(Uri? requestUri) => GetAsync(requestUri, HttpCompletionOption.ResponseContentRead, CancellationToken.None);
		public Task<HttpResponseMessage> GetAsync(string? requestUri, HttpCompletionOption completionOption) => GetAsync(CreateUri(requestUri), completionOption, CancellationToken.None);
		public Task<HttpResponseMessage> GetAsync(Uri? requestUri, HttpCompletionOption completionOption) => GetAsync(requestUri, completionOption, CancellationToken.None);
		public Task<HttpResponseMessage> GetAsync(string? requestUri, CancellationToken cancellationToken) => GetAsync(CreateUri(requestUri), HttpCompletionOption.ResponseContentRead, cancellationToken);
		public Task<HttpResponseMessage> GetAsync(Uri? requestUri, CancellationToken cancellationToken) => GetAsync(requestUri, HttpCompletionOption.ResponseContentRead, cancellationToken);
		public Task<HttpResponseMessage> GetAsync(string? requestUri, HttpCompletionOption completionOption, CancellationToken cancellationToken) => GetAsync(CreateUri(requestUri), completionOption, cancellationToken);

		public Task<HttpResponseMessage> GetAsync(Uri? requestUri, HttpCompletionOption completionOption, CancellationToken cancellationToken)
		{
			return SendAsync(new HttpRequestMessage(HttpMethod.Get, requestUri), completionOption, cancellationToken);
		}

		/// <summary>The body of the response to a GET request as text; a response that says it failed is an <see cref="HttpRequestException"/>.</summary>
		public Task<string> GetStringAsync(string? requestUri) => GetStringAsync(CreateUri(requestUri), CancellationToken.None);
		public Task<string> GetStringAsync(Uri? requestUri) => GetStringAsync(requestUri, CancellationToken.None);
		public Task<string> GetStringAsync(string? requestUri, CancellationToken cancellationToken) => GetStringAsync(CreateUri(requestUri), cancellationToken);

		public async Task<string> GetStringAsync(Uri? requestUri, CancellationToken cancellationToken)
		{
			using (HttpResponseMessage response = await GetAsync(requestUri, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false))
			{
				response.EnsureSuccessStatusCode();
				return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
			}
		}

		public Task<byte[]> GetByteArrayAsync(string? requestUri) => GetByteArrayAsync(CreateUri(requestUri), CancellationToken.None);
		public Task<byte[]> GetByteArrayAsync(Uri? requestUri) => GetByteArrayAsync(requestUri, CancellationToken.None);
		public Task<byte[]> GetByteArrayAsync(string? requestUri, CancellationToken cancellationToken) => GetByteArrayAsync(CreateUri(requestUri), cancellationToken);

		public async Task<byte[]> GetByteArrayAsync(Uri? requestUri, CancellationToken cancellationToken)
		{
			using (HttpResponseMessage response = await GetAsync(requestUri, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false))
			{
				response.EnsureSuccessStatusCode();
				return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
			}
		}

		/// <summary>A stream of the body of the response to a GET request, read from the connection.</summary>
		public Task<Stream> GetStreamAsync(string? requestUri) => GetStreamAsync(CreateUri(requestUri), CancellationToken.None);
		public Task<Stream> GetStreamAsync(Uri? requestUri) => GetStreamAsync(requestUri, CancellationToken.None);
		public Task<Stream> GetStreamAsync(string? requestUri, CancellationToken cancellationToken) => GetStreamAsync(CreateUri(requestUri), cancellationToken);

		public async Task<Stream> GetStreamAsync(Uri? requestUri, CancellationToken cancellationToken)
		{
			HttpResponseMessage response = await GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
			response.EnsureSuccessStatusCode();
			return await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
		}

		// ---- POST, PUT, PATCH, DELETE ----

		public Task<HttpResponseMessage> PostAsync(string? requestUri, HttpContent? content) => PostAsync(CreateUri(requestUri), content, CancellationToken.None);
		public Task<HttpResponseMessage> PostAsync(Uri? requestUri, HttpContent? content) => PostAsync(requestUri, content, CancellationToken.None);
		public Task<HttpResponseMessage> PostAsync(string? requestUri, HttpContent? content, CancellationToken cancellationToken) => PostAsync(CreateUri(requestUri), content, cancellationToken);

		public Task<HttpResponseMessage> PostAsync(Uri? requestUri, HttpContent? content, CancellationToken cancellationToken)
		{
			var request = new HttpRequestMessage(HttpMethod.Post, requestUri);
			request.Content = content;
			return SendAsync(request, cancellationToken);
		}

		public Task<HttpResponseMessage> PutAsync(string? requestUri, HttpContent? content) => PutAsync(CreateUri(requestUri), content, CancellationToken.None);
		public Task<HttpResponseMessage> PutAsync(Uri? requestUri, HttpContent? content) => PutAsync(requestUri, content, CancellationToken.None);
		public Task<HttpResponseMessage> PutAsync(string? requestUri, HttpContent? content, CancellationToken cancellationToken) => PutAsync(CreateUri(requestUri), content, cancellationToken);

		public Task<HttpResponseMessage> PutAsync(Uri? requestUri, HttpContent? content, CancellationToken cancellationToken)
		{
			var request = new HttpRequestMessage(HttpMethod.Put, requestUri);
			request.Content = content;
			return SendAsync(request, cancellationToken);
		}

		public Task<HttpResponseMessage> PatchAsync(string? requestUri, HttpContent? content) => PatchAsync(CreateUri(requestUri), content, CancellationToken.None);
		public Task<HttpResponseMessage> PatchAsync(Uri? requestUri, HttpContent? content) => PatchAsync(requestUri, content, CancellationToken.None);
		public Task<HttpResponseMessage> PatchAsync(string? requestUri, HttpContent? content, CancellationToken cancellationToken) => PatchAsync(CreateUri(requestUri), content, cancellationToken);

		public Task<HttpResponseMessage> PatchAsync(Uri? requestUri, HttpContent? content, CancellationToken cancellationToken)
		{
			var request = new HttpRequestMessage(HttpMethod.Patch, requestUri);
			request.Content = content;
			return SendAsync(request, cancellationToken);
		}

		public Task<HttpResponseMessage> DeleteAsync(string? requestUri) => DeleteAsync(CreateUri(requestUri), CancellationToken.None);
		public Task<HttpResponseMessage> DeleteAsync(Uri? requestUri) => DeleteAsync(requestUri, CancellationToken.None);
		public Task<HttpResponseMessage> DeleteAsync(string? requestUri, CancellationToken cancellationToken) => DeleteAsync(CreateUri(requestUri), cancellationToken);

		public Task<HttpResponseMessage> DeleteAsync(Uri? requestUri, CancellationToken cancellationToken)
		{
			return SendAsync(new HttpRequestMessage(HttpMethod.Delete, requestUri), cancellationToken);
		}

		// ---- any request ----

		public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request) => SendAsync(request, HttpCompletionOption.ResponseContentRead, CancellationToken.None);

		public override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);

		public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, HttpCompletionOption completionOption) => SendAsync(request, completionOption, CancellationToken.None);

		public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, HttpCompletionOption completionOption, CancellationToken cancellationToken)
		{
			if (request == null) throw new ArgumentNullException("request");
			CheckDisposed();
			Prepare(request);
			return SendCoreAsync(request, completionOption, cancellationToken);
		}

		/// <summary>Sends a request and waits for the response. The time limit is not applied.</summary>
		public HttpResponseMessage Send(HttpRequestMessage request) => Send(request, HttpCompletionOption.ResponseContentRead, CancellationToken.None);

		public override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken) => Send(request, HttpCompletionOption.ResponseContentRead, cancellationToken);

		public HttpResponseMessage Send(HttpRequestMessage request, HttpCompletionOption completionOption) => Send(request, completionOption, CancellationToken.None);

		public HttpResponseMessage Send(HttpRequestMessage request, HttpCompletionOption completionOption, CancellationToken cancellationToken)
		{
			if (request == null) throw new ArgumentNullException("request");
			CheckDisposed();
			Prepare(request);

			HttpResponseMessage response = base.Send(request, cancellationToken);
			if (completionOption == HttpCompletionOption.ResponseContentRead)
			{
				try
				{
					response.Content.LoadIntoBuffer(cancellationToken);
				}
				catch
				{
					response.Dispose();
					throw;
				}
			}
			return response;
		}

		/// <summary>Completes the address of a request and gives it the default headers it does not have.</summary>
		private void Prepare(HttpRequestMessage request)
		{
			Uri? uri = request.RequestUri;
			if (uri == null)
			{
				if (_baseAddress == null) throw new InvalidOperationException("An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set.");
				request.RequestUri = _baseAddress;
			}
			else if (!uri.IsAbsoluteUri)
			{
				if (_baseAddress == null) throw new InvalidOperationException("An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set.");
				request.RequestUri = new Uri(_baseAddress, uri);
			}

			if (_defaultRequestHeaders == null) return;
			WebHeaderCollection defaults = _defaultRequestHeaders.Store;
			WebHeaderCollection headers = request.Headers.Store;
			for (int i = 0; i != defaults.Count; ++i)
			{
				string name = defaults.GetKey(i)!;
				if (headers.GetValues(name) != null) continue;

				string[]? values = defaults.GetValues(i);
				if (values == null) continue;
				for (int n = 0; n != values.Length; ++n) headers.AddInternal(name, values[n]);
			}
		}

		private async Task<HttpResponseMessage> SendCoreAsync(HttpRequestMessage request, HttpCompletionOption completionOption, CancellationToken cancellationToken)
		{
			CancellationTokenSource pending = _pending;
			CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, pending.Token);
			bool limited = _timeout != System.Threading.Timeout.InfiniteTimeSpan;
			if (limited) cancellation.CancelAfter(_timeout);

			HttpResponseMessage? response = null;
			try
			{
				response = await base.SendAsync(request, cancellation.Token).ConfigureAwait(false);
				if (completionOption == HttpCompletionOption.ResponseContentRead)
				{
					await response.Content.LoadIntoBufferAsync(cancellation.Token).ConfigureAwait(false);
				}
				return response;
			}
			catch (OperationCanceledException exception)
			{
				if (response != null) response.Dispose();

				// the time limit, and not the program, ended the request
				if (limited && cancellation.IsCancellationRequested && !cancellationToken.IsCancellationRequested && !pending.IsCancellationRequested)
				{
					throw new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of " + _timeout.TotalSeconds.ToString() + " seconds elapsing.",
						new TimeoutException(exception.Message, exception));
				}
				throw;
			}
			catch
			{
				if (response != null) response.Dispose();
				throw;
			}
			finally
			{
				cancellation.Dispose();
			}
		}

		/// <summary>Ends the requests that are on their way: their tasks are canceled.</summary>
		public void CancelPendingRequests()
		{
			CheckDisposed();
			CancellationTokenSource pending = Interlocked.Exchange(ref _pending, new CancellationTokenSource());
			pending.Cancel();
			pending.Dispose();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				try
				{
					_pending.Cancel();
				}
				catch (ObjectDisposedException)
				{
				}
			}
			base.Dispose(disposing);
		}
	}
}
