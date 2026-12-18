using System.Text;
using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// Writes text to a stream of bytes.
	///
	/// Deviations from .NET:
	/// - Half a surrogate pair without its other half is written as U+FFFD ('?' in ASCII and Latin-1). The
	///   writers .NET creates without an encoding throw an EncoderFallbackException instead, which does not
	///   exist here.
	/// - A writer that is not disposed is not flushed when the program ends: the class has no finalizer.
	/// - No overloads that format. The asynchronous operations are in AsyncIO.cs.
	/// </summary>
	public unsafe partial class StreamWriter : TextWriter
	{
		/// <summary>A writer that writes nowhere.</summary>
		public static new readonly StreamWriter Null = new StreamWriter(Stream.Null, Encoding.Default, MinBufferSize, true);

		private const int DefaultBufferSize = 1024;
		private const int DefaultFileStreamBufferSize = 4096;
		private const int MinBufferSize = 128;

		private readonly Stream _stream;
		private readonly Encoding _encoding;
		private readonly bool _utf8;
		private readonly bool _leaveOpen;
		private readonly char[] _charBuffer;
		private readonly byte[] _byteBuffer;
		private int _charPos;
		private bool _autoFlush;
		private bool _disposed;

		// The byte order mark of the encoding is written before the first bytes, unless the stream is known
		// to have something in it already. Encoding.Default is UTF-8 without one: what a writer writes when
		// it is not given an encoding.
		private bool _preambleWritten;

		public StreamWriter(Stream stream) : this(stream, Encoding.Default, -1, false) { }

		public StreamWriter(Stream stream, Encoding encoding) : this(stream, encoding, -1, false) { }

		public StreamWriter(Stream stream, Encoding encoding, int bufferSize) : this(stream, encoding, bufferSize, false) { }

		/// <param name="encoding">The encoding of the text; null is UTF-8 without a byte order mark.</param>
		/// <param name="bufferSize">The size of the buffer in characters; -1 is the default size.</param>
		/// <param name="leaveOpen">Whether the stream stays open when the writer is disposed.</param>
		public StreamWriter(Stream stream, Encoding? encoding = null, int bufferSize = -1, bool leaveOpen = false)
		{
			if (stream == null) throw new ArgumentNullException("stream");
			if (!stream.CanWrite) throw new ArgumentException("Stream was not writable.");

			if (bufferSize == -1) bufferSize = DefaultBufferSize;
			else if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize", "Positive number required.");
			if (bufferSize < MinBufferSize) bufferSize = MinBufferSize;

			if (encoding == null) encoding = Encoding.Default;

			_stream = stream;
			_encoding = encoding;
			_utf8 = encoding is UTF8Encoding;
			_leaveOpen = leaveOpen;
			_charBuffer = new char[bufferSize];
			_byteBuffer = new byte[_utf8 ? bufferSize + Utf8.MaxBytesPerCodePoint : encoding.GetMaxByteCount(bufferSize)];
			_preambleWritten = stream.CanSeek && stream.Position > 0;
		}

		/// <summary>A writer of UTF-8 text for the file, which is created or replaced.</summary>
		public StreamWriter(string path) : this(path, false, Encoding.Default, DefaultBufferSize) { }

		/// <param name="append">Whether the text is added to the end of an existing file instead of replacing it.</param>
		public StreamWriter(string path, bool append) : this(path, append, Encoding.Default, DefaultBufferSize) { }

		public StreamWriter(string path, bool append, Encoding encoding) : this(path, append, encoding, DefaultBufferSize) { }

		public StreamWriter(string path, bool append, Encoding encoding, int bufferSize)
			: this(OpenFile(path, append, encoding, bufferSize), encoding, bufferSize, false)
		{
		}

		private static Stream OpenFile(string path, bool append, Encoding encoding, int bufferSize)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "path");
			if (encoding == null) throw new ArgumentNullException("encoding");
			if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize", "Positive number required.");

			return new FileStream(path, append ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, DefaultFileStreamBufferSize);
		}

		/// <summary>Whether every call of Write is followed by a Flush, of the stream as well.</summary>
		public virtual bool AutoFlush
		{
			get => _autoFlush;
			set
			{
				ThrowIfDisposed();
				_autoFlush = value;
				if (value) Flush(true, false);
			}
		}

		/// <summary>The stream that is written to.</summary>
		public virtual Stream BaseStream => _stream;

		public override Encoding Encoding => _encoding;

		public override void Close()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>Writes what is buffered and closes the stream, unless the writer was told to leave it open.</summary>
		protected override void Dispose(bool disposing)
		{
			if (_disposed) return;

			try
			{
				if (disposing) Flush(true, true);
			}
			finally
			{
				_disposed = true;
				_charPos = 0;
				if (disposing && !_leaveOpen) _stream.Close();
				base.Dispose(disposing);
			}
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(null, "Cannot write to a closed TextWriter.");
		}

		/// <summary>
		/// Writes what is buffered to the stream and flushes the stream. Like in .NET this ends the text so
		/// far: the first half of a surrogate pair cannot wait for its second half any longer.
		/// </summary>
		public override void Flush()
		{
			ThrowIfDisposed();
			Flush(true, true);
		}

		/// <summary>
		/// Encodes the buffered characters and writes them to the stream. The first half of a surrogate pair
		/// at the end of the buffer waits for its second half (when the buffer is full and with AutoFlush),
		/// unless the text ends here: <see cref="Flush()"/> and closing the writer.
		/// </summary>
		private void Flush(bool flushStream, bool closing)
		{
			char[] chars = _charBuffer;
			byte[] bytes = _byteBuffer;
			int count = _charPos;
			int kept = 0;

			if (count == 0 && !flushStream && !closing) return;

			if (!_preambleWritten)
			{
				_preambleWritten = true;
				byte[] preamble = _encoding.GetPreamble();
				if (preamble.Length != 0) WriteBytes(preamble, preamble.Length);
			}

			if (count != 0)
			{
				if (!closing && chars[count - 1] >= 0xD800 && chars[count - 1] <= 0xDBFF)
				{
					kept = 1;
					--count;
				}

				int used = 0;
				if (_utf8)
				{
					fixed (char* first = &chars[0])
					{
						int index = 0;
						while (index != count)
						{
							if (used > bytes.Length - Utf8.MaxBytesPerCodePoint)
							{
								WriteBytes(bytes, used);
								used = 0;
							}
							used += Utf8.Encode(first, count, ref index, bytes, used);
						}
					}
				}
				else if (count != 0)
				{
					// the byte buffer holds what a full buffer of characters becomes in this encoding
					used = _encoding.GetBytes(chars, 0, count, bytes, 0);
				}
				if (used != 0) WriteBytes(bytes, used);

				if (kept != 0) chars[0] = chars[count];
				_charPos = kept;
			}

			if (flushStream)
			{
				if (_collecting) _collectedFlush = true;
				else _stream.Flush();
			}
		}

		/// <summary>Encoded bytes on their way to the stream; the asynchronous methods collect them (see AsyncIO.cs).</summary>
		private void WriteBytes(byte[] bytes, int count)
		{
			if (_collecting) _collected!.Write(bytes, 0, count);
			else _stream.Write(bytes, 0, count);
		}

		// ---- Write ----

		public override void Write(char value)
		{
			ThrowIfDisposed();

			if (_charPos == _charBuffer.Length) Flush(false, false);
			_charBuffer[_charPos++] = value;
			if (_autoFlush) Flush(true, false);
		}

		public override void Write(char[]? buffer)
		{
			if (buffer != null) WriteSpan(new ReadOnlySpan<char>(buffer), false);
		}

		public override void Write(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			WriteSpan(new ReadOnlySpan<char>(buffer, index, count), false);
		}

		public override void Write(ReadOnlySpan<char> buffer) => WriteSpan(buffer, false);

		public override void Write(string? value)
		{
			if (value != null) WriteString(value, false);
		}

		public override void WriteLine(string? value)
		{
			if (value == null) WriteSpan(default, true);
			else WriteString(value, true);
		}

		public override void WriteLine(ReadOnlySpan<char> buffer) => WriteSpan(buffer, true);

		private void WriteString(string value, bool appendNewLine)
		{
			if (value.Length == 0)
			{
				WriteSpan(default, appendNewLine);
				return;
			}

			fixed (char* chars = &value.GetRawStringData())
			{
				WriteSpan(new ReadOnlySpan<char>(chars, value.Length), appendNewLine);
			}
		}

		private void WriteSpan(ReadOnlySpan<char> buffer, bool appendNewLine)
		{
			ThrowIfDisposed();

			Append(buffer);
			if (appendNewLine) Append(new ReadOnlySpan<char>(CoreNewLine));
			if (_autoFlush) Flush(true, false);
		}

		private void Append(ReadOnlySpan<char> buffer)
		{
			char[] chars = _charBuffer;
			int index = 0;
			int count = buffer.Length;
			while (count > 0)
			{
				if (_charPos == chars.Length) Flush(false, false);

				int n = chars.Length - _charPos;
				if (n > count) n = count;

				buffer.Slice(index, n).CopyTo(new Span<char>(chars, _charPos, n));
				_charPos += n;
				index += n;
				count -= n;
			}
		}
	}
}
