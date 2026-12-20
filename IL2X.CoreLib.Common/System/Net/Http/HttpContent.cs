using System.Collections.Generic;
using System.IO;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace System.Net
{
	/// <summary>Part of the signatures of <see cref="System.Net.Http.HttpContent"/>; there is nothing behind it in this runtime.</summary>
	public abstract class TransportContext
	{
		protected TransportContext()
		{
		}
	}
}

namespace System.Net.Http
{
	/// <summary>
	/// The body of an HTTP message, with the headers that describe it.
	///
	/// Deviations from .NET: no ReadFromJsonAsync and the like, no multipart contents, and a body that is
	/// read as text or bytes is always loaded into memory first (ReadAsStreamAsync of a response that was
	/// asked for with HttpCompletionOption.ResponseHeadersRead reads from the connection).
	/// </summary>
	public abstract class HttpContent : IDisposable
	{
		private HttpContentHeaders? _headers;
		private byte[]? _buffer;
		private bool _disposed;

		protected HttpContent()
		{
		}

		public HttpContentHeaders Headers => _headers ??= new HttpContentHeaders(this);

		/// <summary>Writes the body to a stream.</summary>
		protected abstract Task SerializeToStreamAsync(Stream stream, TransportContext? context);

		protected virtual Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			return SerializeToStreamAsync(stream, context);
		}

		/// <summary>Writes the body to a stream without tasks. Contents of this library can; others have to override this.</summary>
		protected virtual void SerializeToStream(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			throw new NotSupportedException("The synchronous method is not supported by '" + GetType().FullName + "'.");
		}

		/// <summary>The length of the body when it is known without reading it.</summary>
		protected internal abstract bool TryComputeLength(out long length);

		private void CheckDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(GetType().FullName);
		}

		/// <summary>The bytes of the body when it is in memory.</summary>
		internal byte[]? Buffered => _buffer;

		/// <summary>Reads the body into memory, once.</summary>
		public Task LoadIntoBufferAsync() => LoadIntoBufferAsync(CancellationToken.None);

		public Task LoadIntoBufferAsync(long maxBufferSize) => LoadIntoBufferAsync(CancellationToken.None);

		public Task LoadIntoBufferAsync(CancellationToken cancellationToken)
		{
			CheckDisposed();
			return _buffer != null ? Task.CompletedTask : LoadAsync(cancellationToken);
		}

		private async Task LoadAsync(CancellationToken cancellationToken)
		{
			var stream = new MemoryStream();
			await SerializeToStreamAsync(stream, null, cancellationToken).ConfigureAwait(false);
			_buffer = stream.ToArray();
		}

		/// <summary>Reads the body into memory without tasks.</summary>
		internal void LoadIntoBuffer(CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (_buffer != null) return;

			var stream = new MemoryStream();
			SerializeToStream(stream, null, cancellationToken);
			_buffer = stream.ToArray();
		}

		public Task<byte[]> ReadAsByteArrayAsync() => ReadAsByteArrayAsync(CancellationToken.None);

		public async Task<byte[]> ReadAsByteArrayAsync(CancellationToken cancellationToken)
		{
			await LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
			return (byte[])_buffer!.Clone();
		}

		/// <summary>
		/// The body as text: in the character set its Content-Type header names, otherwise in what its first
		/// bytes say (a byte order mark), otherwise UTF-8.
		/// </summary>
		public Task<string> ReadAsStringAsync() => ReadAsStringAsync(CancellationToken.None);

		public async Task<string> ReadAsStringAsync(CancellationToken cancellationToken)
		{
			await LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
			return Decode(_buffer!);
		}

		private string Decode(byte[] bytes)
		{
			Encoding? encoding = HttpWire.GetCharset(_headers == null ? null : _headers.GetText("Content-Type"));
			int start = 0;
			if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
			{
				if (encoding == null || encoding.CodePage == 65001)
				{
					encoding = Encoding.UTF8;
					start = 3;
				}
			}
			else if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
			{
				if (encoding == null || encoding.CodePage == 1200)
				{
					encoding = Encoding.Unicode;
					start = 2;
				}
			}
			else if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
			{
				if (encoding == null || encoding.CodePage == 1201)
				{
					encoding = Encoding.BigEndianUnicode;
					start = 2;
				}
			}
			return (encoding ?? Encoding.UTF8).GetString(bytes, start, bytes.Length - start);
		}

		/// <summary>A stream to read the body from.</summary>
		public Task<Stream> ReadAsStreamAsync() => ReadAsStreamAsync(CancellationToken.None);

		public Task<Stream> ReadAsStreamAsync(CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (_buffer != null) return Task.FromResult<Stream>(new MemoryStream(_buffer, false));
			return CreateContentReadStreamAsync(cancellationToken);
		}

		public Stream ReadAsStream() => ReadAsStream(CancellationToken.None);

		public Stream ReadAsStream(CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (_buffer != null) return new MemoryStream(_buffer, false);
			return CreateContentReadStream(cancellationToken);
		}

		protected virtual Task<Stream> CreateContentReadStreamAsync()
		{
			return LoadAndCreateStreamAsync(CancellationToken.None);
		}

		protected virtual Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
		{
			return CreateContentReadStreamAsync();
		}

		protected virtual Stream CreateContentReadStream(CancellationToken cancellationToken)
		{
			LoadIntoBuffer(cancellationToken);
			return new MemoryStream(_buffer!, false);
		}

		private async Task<Stream> LoadAndCreateStreamAsync(CancellationToken cancellationToken)
		{
			await LoadIntoBufferAsync(cancellationToken).ConfigureAwait(false);
			return new MemoryStream(_buffer!, false);
		}

		/// <summary>Writes the body to a stream.</summary>
		public Task CopyToAsync(Stream stream) => CopyToAsync(stream, null, CancellationToken.None);

		public Task CopyToAsync(Stream stream, CancellationToken cancellationToken) => CopyToAsync(stream, null, cancellationToken);

		public Task CopyToAsync(Stream stream, TransportContext? context) => CopyToAsync(stream, context, CancellationToken.None);

		public Task CopyToAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (stream == null) throw new ArgumentNullException("stream");
			if (_buffer != null) return stream.WriteAsync(_buffer, 0, _buffer.Length, cancellationToken);
			return SerializeToStreamAsync(stream, context, cancellationToken);
		}

		public void CopyTo(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (stream == null) throw new ArgumentNullException("stream");
			if (_buffer != null) stream.Write(_buffer, 0, _buffer.Length);
			else SerializeToStream(stream, context, cancellationToken);
		}

		protected virtual void Dispose(bool disposing)
		{
			_disposed = true;
		}

		public void Dispose()
		{
			Dispose(true);
		}
	}

	/// <summary>A body of bytes.</summary>
	public class ByteArrayContent : HttpContent
	{
		private readonly byte[] _content;
		private readonly int _offset;
		private readonly int _count;

		public ByteArrayContent(byte[] content)
		{
			if (content == null) throw new ArgumentNullException("content");
			_content = content;
			_count = content.Length;
		}

		public ByteArrayContent(byte[] content, int offset, int count)
		{
			if (content == null) throw new ArgumentNullException("content");
			if (offset < 0 || offset > content.Length) throw new ArgumentOutOfRangeException("offset");
			if (count < 0 || count > content.Length - offset) throw new ArgumentOutOfRangeException("count");
			_content = content;
			_offset = offset;
			_count = count;
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
		{
			return stream.WriteAsync(_content, _offset, _count);
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			return stream.WriteAsync(_content, _offset, _count, cancellationToken);
		}

		protected override void SerializeToStream(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			stream.Write(_content, _offset, _count);
		}

		protected internal override bool TryComputeLength(out long length)
		{
			length = _count;
			return true;
		}

		protected override Task<Stream> CreateContentReadStreamAsync()
		{
			return Task.FromResult<Stream>(new MemoryStream(_content, _offset, _count, false));
		}

		protected override Stream CreateContentReadStream(CancellationToken cancellationToken)
		{
			return new MemoryStream(_content, _offset, _count, false);
		}
	}

	/// <summary>A body of text; UTF-8 "text/plain" unless said otherwise.</summary>
	public class StringContent : ByteArrayContent
	{
		public StringContent(string content) : this(content, null, (string?)null)
		{
		}

		public StringContent(string content, Encoding? encoding) : this(content, encoding, (string?)null)
		{
		}

		public StringContent(string content, Encoding? encoding, string? mediaType) : base(GetBytes(content, encoding))
		{
			Encoding used = encoding ?? Encoding.UTF8;
			Headers.ContentType = new MediaTypeHeaderValue(mediaType ?? "text/plain", used.WebName);
		}

		public StringContent(string content, MediaTypeHeaderValue? mediaType) : base(GetBytes(content, null))
		{
			Headers.ContentType = mediaType;
		}

		public StringContent(string content, Encoding? encoding, MediaTypeHeaderValue? mediaType) : base(GetBytes(content, encoding))
		{
			Headers.ContentType = mediaType;
		}

		private static byte[] GetBytes(string content, Encoding? encoding)
		{
			if (content == null) throw new ArgumentNullException("content");
			return (encoding ?? Encoding.UTF8).GetBytes(content);
		}
	}

	/// <summary>Names and values the way a form of a web page sends them.</summary>
	public class FormUrlEncodedContent : ByteArrayContent
	{
		public FormUrlEncodedContent(IEnumerable<KeyValuePair<string, string>> nameValueCollection) : base(GetBytes(nameValueCollection))
		{
			Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
		}

		private static byte[] GetBytes(IEnumerable<KeyValuePair<string, string>> pairs)
		{
			if (pairs == null) throw new ArgumentNullException("nameValueCollection");

			var text = new StringBuilder();
			foreach (KeyValuePair<string, string> pair in pairs)
			{
				if (text.Length != 0) text.Append('&');
				text.Append(Encode(pair.Key)).Append('=').Append(Encode(pair.Value));
			}
			return Encoding.ASCII.GetBytes(text.ToString());
		}

		private static string Encode(string? text)
		{
			if (string.IsNullOrEmpty(text)) return string.Empty;
			return Uri.EscapeDataString(text!).Replace("%20", "+");
		}
	}

	/// <summary>A body that is read from a stream.</summary>
	public class StreamContent : HttpContent
	{
		private readonly Stream _content;
		private readonly int _bufferSize;
		private readonly long _start;
		private bool _consumed;

		public StreamContent(Stream content) : this(content, 81920)
		{
		}

		public StreamContent(Stream content, int bufferSize)
		{
			if (content == null) throw new ArgumentNullException("content");
			if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize");
			_content = content;
			_bufferSize = bufferSize;
			if (content.CanSeek) _start = content.Position;
		}

		private void Prepare()
		{
			if (_consumed)
			{
				if (!_content.CanSeek) throw new InvalidOperationException("The stream was already consumed. It cannot be read again.");
				_content.Position = _start;
			}
			_consumed = true;
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
		{
			Prepare();
			return _content.CopyToAsync(stream, _bufferSize, CancellationToken.None);
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			Prepare();
			return _content.CopyToAsync(stream, _bufferSize, cancellationToken);
		}

		protected override void SerializeToStream(Stream stream, TransportContext? context, CancellationToken cancellationToken)
		{
			Prepare();
			_content.CopyTo(stream, _bufferSize);
		}

		protected internal override bool TryComputeLength(out long length)
		{
			if (_content.CanSeek)
			{
				length = _content.Length - _start;
				return true;
			}
			length = 0;
			return false;
		}

		protected override Task<Stream> CreateContentReadStreamAsync()
		{
			return Task.FromResult(_content);
		}

		protected override Stream CreateContentReadStream(CancellationToken cancellationToken)
		{
			return _content;
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) _content.Dispose();
			base.Dispose(disposing);
		}
	}
}
