using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// What the HTTP server (HttpListener) and the HTTP clients (HttpClient, HttpWebRequest) share: reading the
// head of a message and its body from a connection, HTTP/1.1 only.

namespace System.Net
{
	/// <summary>
	/// A connection that HTTP is spoken on: a stream, and the bytes that were read from it but not used yet.
	/// </summary>
	internal sealed class HttpWire
	{
		/// <summary>The longest head (first line and headers) of a message that is taken.</summary>
		private const int MaxHeadLength = 64 * 1024;

		internal Stream Stream;

		private byte[] _buffer = new byte[4096];
		private int _start;
		private int _end;
		private bool _detached;

		internal HttpWire(Stream stream)
		{
			Stream = stream;
		}

		/// <summary>Bytes that were read past the HTTP head, for a protocol that continues on the same connection.</summary>
		internal byte[] TakeLeftover()
		{
			int count = _end - _start;
			if (count <= 0) return Array.Empty<byte>();
			byte[] leftover = new byte[count];
			Buffer.BlockCopy(_buffer, _start, leftover, 0, count);
			_start = 0;
			_end = 0;
			return leftover;
		}

		/// <summary>Hands the stream to the caller; the wire must not be used afterwards.</summary>
		internal Stream DetachStream()
		{
			_detached = true;
			Stream stream = Stream;
			Stream = Stream.Null;
			return stream;
		}

		internal bool IsDetached => _detached;

		/// <summary>The number of bytes that were read from the stream and not used yet.</summary>
		internal int Buffered => _end - _start;

		private void MakeRoom()
		{
			if (_start == _end)
			{
				_start = 0;
				_end = 0;
			}
			else if (_end == _buffer.Length)
			{
				if (_start != 0)
				{
					Buffer.BlockCopy(_buffer, _start, _buffer, 0, _end - _start);
					_end -= _start;
					_start = 0;
				}
				else
				{
					Array.Resize(ref _buffer, _buffer.Length * 2);
				}
			}
		}

		/// <summary>Reads more bytes from the stream. Returns their number: 0 when the other side has closed the connection.</summary>
		internal int Fill()
		{
			MakeRoom();
			int read = Stream.Read(_buffer, _end, _buffer.Length - _end);
			_end += read;
			return read;
		}

		internal async Task<int> FillAsync(CancellationToken cancellationToken)
		{
			MakeRoom();
			int read = await Stream.ReadAsync(_buffer, _end, _buffer.Length - _end, cancellationToken).ConfigureAwait(false);
			_end += read;
			return read;
		}

		/// <summary>Takes bytes that were read already. Returns their number.</summary>
		internal int Take(byte[] buffer, int offset, int count)
		{
			int available = _end - _start;
			if (count > available) count = available;
			Buffer.BlockCopy(_buffer, _start, buffer, offset, count);
			_start += count;
			return count;
		}

		/// <summary>
		/// Takes the next line, without its end, from the bytes that were read already. Returns null when the
		/// line is not complete yet.
		/// </summary>
		internal string? TakeLine(bool utf8)
		{
			for (int i = _start; i < _end; ++i)
			{
				if (_buffer[i] != (byte)'\n') continue;

				int length = i - _start;
				if (length > 0 && _buffer[i - 1] == (byte)'\r') --length;

				string line;
				if (utf8)
				{
					line = Encoding.UTF8.GetString(_buffer, _start, length);
				}
				else
				{
					// one character for every byte: what is not ASCII in a header has no defined meaning
					char[] chars = new char[length];
					for (int n = 0; n != length; ++n) chars[n] = (char)_buffer[_start + n];
					line = new string(chars);
				}
				_start = i + 1;
				return line;
			}

			if (_end - _start > MaxHeadLength) throw new IOException("The head of the HTTP message is too long.");
			return null;
		}

		/// <summary>
		/// Reads the head of a message: its first line and its header lines, up to the empty line. Returns null
		/// when the other side closed the connection before it sent anything.
		/// </summary>
		internal List<string>? ReadHead(bool utf8)
		{
			var lines = new List<string>();
			int length = 0;
			while (true)
			{
				string? line = TakeLine(utf8);
				if (line == null)
				{
					if (Fill() != 0) continue;
					if (lines.Count == 0 && Buffered == 0) return null;
					throw new IOException("The connection was closed in the middle of the head of an HTTP message.");
				}
				if (!AddHeadLine(lines, line, ref length)) return lines;
			}
		}

		internal async Task<List<string>?> ReadHeadAsync(bool utf8, CancellationToken cancellationToken)
		{
			var lines = new List<string>();
			int length = 0;
			while (true)
			{
				string? line = TakeLine(utf8);
				if (line == null)
				{
					if (await FillAsync(cancellationToken).ConfigureAwait(false) != 0) continue;
					if (lines.Count == 0 && Buffered == 0) return null;
					throw new IOException("The connection was closed in the middle of the head of an HTTP message.");
				}
				if (!AddHeadLine(lines, line, ref length)) return lines;
			}
		}

		/// <summary>Returns false when the line ends the head.</summary>
		private static bool AddHeadLine(List<string> lines, string line, ref int length)
		{
			if (line.Length == 0)
			{
				// empty lines before a message are skipped, as the standard asks for
				return lines.Count == 0;
			}

			length += line.Length + 2;
			if (length > MaxHeadLength) throw new IOException("The head of the HTTP message is too long.");
			lines.Add(line);
			return true;
		}

		/// <summary>
		/// Puts the header lines of a head, the ones after its first line, into a collection. Returns false
		/// when a line is not a header.
		/// </summary>
		internal static bool ParseHeaders(List<string> lines, WebHeaderCollection headers)
		{
			string? name = null;
			string value = string.Empty;
			for (int i = 1; i < lines.Count; ++i)
			{
				string line = lines[i];
				if (line[0] == ' ' || line[0] == '\t')
				{
					// a header that goes on in the next line (an old form)
					if (name == null) return false;
					value = value + " " + line.Trim();
					continue;
				}

				if (name != null) headers.AddInternal(name, value);

				int colon = line.IndexOf(':');
				if (colon <= 0) return false;
				name = line.Substring(0, colon).Trim();
				value = line.Substring(colon + 1).Trim();
				if (name.Length == 0) return false;
			}
			if (name != null) headers.AddInternal(name, value);
			return true;
		}

		/// <summary>Whether a header that lists values with commas between them has a value, without regard to case.</summary>
		internal static bool HasToken(string? header, string token)
		{
			if (header == null) return false;
			int start = 0;
			while (start <= header.Length)
			{
				int end = header.IndexOf(',', start);
				if (end < 0) end = header.Length;
				if (string.Equals(header.Substring(start, end - start).Trim(), token, StringComparison.OrdinalIgnoreCase)) return true;
				start = end + 1;
			}
			return false;
		}

		/// <summary>The value of a parameter of a header like "text/html; charset=utf-8", or null.</summary>
		internal static string? GetParameter(string? header, string parameter)
		{
			if (header == null) return null;
			int start = header.IndexOf(';');
			while (start >= 0 && start < header.Length)
			{
				int end = header.IndexOf(';', start + 1);
				if (end < 0) end = header.Length;

				string part = header.Substring(start + 1, end - start - 1);
				int equals = part.IndexOf('=');
				if (equals > 0 && string.Equals(part.Substring(0, equals).Trim(), parameter, StringComparison.OrdinalIgnoreCase))
				{
					string value = part.Substring(equals + 1).Trim();
					if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"') value = value.Substring(1, value.Length - 2);
					return value;
				}
				start = end;
			}
			return null;
		}

		/// <summary>The encoding a Content-Type header names, or null when it names none that is known.</summary>
		internal static Encoding? GetCharset(string? contentType)
		{
			string? charset = GetParameter(contentType, "charset");
			if (string.IsNullOrEmpty(charset)) return null;
			try
			{
				return Encoding.GetEncoding(charset!);
			}
			catch (ArgumentException)
			{
				return null;
			}
		}
	}

	/// <summary>
	/// Where the body of a message is on a connection: a number of bytes, chunks, or everything up to the end
	/// of the connection.
	/// </summary>
	internal sealed class HttpBody
	{
		internal const int None = 0;
		internal const int Length = 1;
		internal const int Chunked = 2;
		internal const int UntilClose = 3;

		private const int ChunkHead = 0;
		private const int ChunkData = 1;
		private const int ChunkEnd = 2;
		private const int Trailers = 3;

		private readonly HttpWire _wire;
		private readonly int _kind;

		// the bytes left of the body or of the chunk
		private long _remaining;
		private int _chunkState;
		private bool _done;

		internal HttpBody(HttpWire wire, int kind, long length)
		{
			_wire = wire;
			_kind = kind;
			_remaining = length;
			_done = kind == None || (kind == Length && length == 0);
		}

		/// <summary>Whether all of the body was read.</summary>
		internal bool Done => _done;

		/// <summary>
		/// Takes bytes of the body from the ones that were read from the connection already. Returns their
		/// number, 0 at the end of the body, and -1 when more bytes have to be read from the connection first.
		/// </summary>
		internal int TryRead(byte[] buffer, int offset, int count)
		{
			if (_done || count == 0) return 0;

			if (_kind == UntilClose)
			{
				return _wire.Buffered == 0 ? -1 : _wire.Take(buffer, offset, count);
			}

			if (_kind == Length)
			{
				if (_wire.Buffered == 0) return -1;
				int taken = _wire.Take(buffer, offset, (int)Math.Min(count, _remaining));
				_remaining -= taken;
				if (_remaining == 0) _done = true;
				return taken;
			}

			while (true)
			{
				if (_chunkState == ChunkData)
				{
					if (_wire.Buffered == 0) return -1;
					int taken = _wire.Take(buffer, offset, (int)Math.Min(count, _remaining));
					_remaining -= taken;
					if (_remaining == 0) _chunkState = ChunkEnd;
					return taken;
				}

				string? line = _wire.TakeLine(false);
				if (line == null) return -1;

				if (_chunkState == ChunkHead)
				{
					_remaining = ParseChunkSize(line);
					_chunkState = _remaining == 0 ? Trailers : ChunkData;
				}
				else if (_chunkState == ChunkEnd)
				{
					if (line.Length != 0) throw new IOException("The chunked body of the HTTP message is not valid.");
					_chunkState = ChunkHead;
				}
				else if (line.Length == 0)
				{
					// the headers after the last chunk are not used
					_done = true;
					return 0;
				}
			}
		}

		private static long ParseChunkSize(string line)
		{
			long size = 0;
			int digits = 0;
			for (int i = 0; i != line.Length; ++i)
			{
				char c = line[i];
				int digit;
				if (c >= '0' && c <= '9') digit = c - '0';
				else if (c >= 'a' && c <= 'f') digit = c - 'a' + 10;
				else if (c >= 'A' && c <= 'F') digit = c - 'A' + 10;
				else if (c == ';' || c == ' ' || c == '\t') break;
				else throw new IOException("The chunked body of the HTTP message is not valid.");

				if (++digits > 15) throw new IOException("The chunked body of the HTTP message is not valid.");
				size = (size << 4) | (long)digit;
			}
			if (digits == 0) throw new IOException("The chunked body of the HTTP message is not valid.");
			return size;
		}

		/// <summary>
		/// How many bytes of the body can be read from the connection straight to where they are wanted, when
		/// none are left of the ones that were read already; 0 when that is not possible right now.
		/// </summary>
		internal int Direct(int count)
		{
			if (_done || _wire.Buffered != 0) return 0;
			if (_kind == UntilClose) return count;
			if (_kind == Length || (_kind == Chunked && _chunkState == ChunkData)) return (int)Math.Min(count, _remaining);
			return 0;
		}

		/// <summary>Takes note of bytes that were read as <see cref="Direct"/> allows.</summary>
		internal void Advance(int read)
		{
			if (_kind == UntilClose) return;
			_remaining -= read;
			if (_remaining != 0) return;
			if (_kind == Length) _done = true;
			else _chunkState = ChunkEnd;
		}

		/// <summary>The connection ended: that is the end of the body, or an error when more of it was to come.</summary>
		internal void ConnectionEnded()
		{
			if (_done) return;
			if (_kind != UntilClose) throw new IOException("The connection was closed before all of the body of the HTTP message was received.");
			_done = true;
		}
	}

	/// <summary>The body of a message as a stream to read from.</summary>
	internal sealed class HttpBodyStream : Stream
	{
		private readonly HttpWire _wire;
		private readonly HttpBody _body;

		// Called once: when the body was read to its end (true), or when the stream is closed before (false)
		private Action<bool>? _ended;
		private bool _closed;

		internal HttpBodyStream(HttpWire wire, HttpBody body, Action<bool>? ended)
		{
			_wire = wire;
			_body = body;
			_ended = ended;
			if (body.Done) End(true);
		}

		private void End(bool complete)
		{
			Action<bool>? ended = _ended;
			_ended = null;
			if (ended != null) ended(complete);
		}

		public override bool CanRead => !_closed;
		public override bool CanSeek => false;
		public override bool CanWrite => false;
		public override long Length => throw new NotSupportedException("This stream does not support seek operations.");

		public override long Position
		{
			get => throw new NotSupportedException("This stream does not support seek operations.");
			set => throw new NotSupportedException("This stream does not support seek operations.");
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");
		public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");
		public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException("The stream does not support writing.");
		public override void Flush() { }

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			if (_closed) throw new ObjectDisposedException(GetType().FullName);

			while (true)
			{
				int read = _body.TryRead(buffer, offset, count);
				if (read < 0)
				{
					int direct = _body.Direct(count);
					if (direct > 0)
					{
						read = _wire.Stream.Read(buffer, offset, direct);
						if (read == 0) _body.ConnectionEnded();
						else _body.Advance(read);
					}
					else
					{
						if (_wire.Fill() == 0) _body.ConnectionEnded();
						continue;
					}
				}

				if (_body.Done) End(true);
				return read;
			}
		}

		public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			if (_closed) throw new ObjectDisposedException(GetType().FullName);
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);

			// without waiting when the bytes are there
			int read = _body.TryRead(buffer, offset, count);
			if (read >= 0)
			{
				if (_body.Done) End(true);
				return Task.FromResult(read);
			}
			return ReadMoreAsync(buffer, offset, count, cancellationToken);
		}

		public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			ArraySegment<byte> segment;
			if (System.Runtime.InteropServices.MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)buffer, out segment))
			{
				return new ValueTask<int>(ReadAsync(segment.Array!, segment.Offset, segment.Count, cancellationToken));
			}
			return base.ReadAsync(buffer, cancellationToken);
		}

		private async Task<int> ReadMoreAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			while (true)
			{
				int read = _body.TryRead(buffer, offset, count);
				if (read < 0)
				{
					int direct = _body.Direct(count);
					if (direct > 0)
					{
						read = await _wire.Stream.ReadAsync(buffer, offset, direct, cancellationToken).ConfigureAwait(false);
						if (read == 0) _body.ConnectionEnded();
						else _body.Advance(read);
					}
					else
					{
						if (await _wire.FillAsync(cancellationToken).ConfigureAwait(false) == 0) _body.ConnectionEnded();
						continue;
					}
				}

				if (_body.Done) End(true);
				return read;
			}
		}

		/// <summary>
		/// Reads what is left of the body and throws it away, up to a number of bytes. Returns whether the
		/// end of the body was reached.
		/// </summary>
		internal async Task<bool> DrainAsync(int limit)
		{
			if (_body.Done) return true;

			byte[] scratch = new byte[4096];
			while (limit > 0)
			{
				int read = await ReadMoreAsync(scratch, 0, scratch.Length, CancellationToken.None).ConfigureAwait(false);
				if (_body.Done) return true;
				if (read == 0) return false;
				limit -= read;
			}
			return false;
		}

		protected override void Dispose(bool disposing)
		{
			if (_closed) return;
			_closed = true;
			End(_body.Done);
		}
	}
}
