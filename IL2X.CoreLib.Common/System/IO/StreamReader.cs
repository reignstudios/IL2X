using System.Text;

namespace System.IO
{
	/// <summary>
	/// Reads text from a stream of bytes.
	///
	/// Deviations from .NET:
	/// - A reader that looks for byte order marks looks at the start of the stream only. When its first
	///   read brings a single byte it waits for a second one before it decodes anything. .NET decodes a
	///   single byte at once, and when a first read brings one or two bytes that are no mark it takes the
	///   bytes of the next read for the start of the stream. Like in .NET the marks of other encodings
	///   than the one of the reader are only found when all of the mark comes with the first read of two
	///   bytes or more.
	/// - The asynchronous operations are in AsyncIO.cs.
	/// </summary>
	public partial class StreamReader : TextReader
	{
		/// <summary>A reader without text.</summary>
		public static new readonly StreamReader Null = new StreamReader(Stream.Null, Encoding.UTF8, false, MinBufferSize, true);

		private const int DefaultBufferSize = 1024;
		private const int DefaultFileStreamBufferSize = 4096;
		private const int MinBufferSize = 128;

		private const int KindUtf8 = 0;
		private const int KindUtf16 = 1;
		private const int KindUtf16BigEndian = 2;
		private const int KindUtf32 = 3;
		private const int KindOther = 4;

		private readonly Stream _stream;
		private Encoding _encoding;
		private int _kind;
		private readonly bool _leaveOpen;
		private bool _disposed;

		// Before the first characters are decoded: whether the byte order mark of the encoding is skipped,
		// and whether the byte order mark of another encoding makes the reader change to that encoding.
		private bool _checkPreamble;
		private bool _detectEncoding;

		// Bytes [_bytePos, _byteLen) are read from the stream and not decoded yet: at most the start of
		// one character, whose rest is still in the stream.
		private readonly byte[] _byteBuffer;
		private int _bytePos;
		private int _byteLen;

		// Chars [_charPos, _charLen) are decoded and not handed out yet. No byte becomes more than one char,
		// so a buffer of the same length holds everything the byte buffer decodes to.
		private readonly char[] _charBuffer;
		private int _charPos;
		private int _charLen;

		public StreamReader(Stream stream) : this(stream, Encoding.UTF8, true, -1, false) { }

		public StreamReader(Stream stream, bool detectEncodingFromByteOrderMarks) : this(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks, -1, false) { }

		public StreamReader(Stream stream, Encoding encoding) : this(stream, encoding, true, -1, false) { }

		public StreamReader(Stream stream, Encoding encoding, bool detectEncodingFromByteOrderMarks) : this(stream, encoding, detectEncodingFromByteOrderMarks, -1, false) { }

		public StreamReader(Stream stream, Encoding encoding, bool detectEncodingFromByteOrderMarks, int bufferSize) : this(stream, encoding, detectEncodingFromByteOrderMarks, bufferSize, false) { }

		/// <param name="encoding">The encoding of the text; null is UTF-8.</param>
		/// <param name="detectEncodingFromByteOrderMarks">Whether a byte order mark of UTF-8, UTF-16 or UTF-32 at the start of the stream decides the encoding.</param>
		/// <param name="bufferSize">The size of the buffer in bytes; -1 is the default size.</param>
		/// <param name="leaveOpen">Whether the stream stays open when the reader is disposed.</param>
		public StreamReader(Stream stream, Encoding? encoding = null, bool detectEncodingFromByteOrderMarks = true, int bufferSize = -1, bool leaveOpen = false)
		{
			if (stream == null) throw new ArgumentNullException("stream");
			if (!stream.CanRead) throw new ArgumentException("Stream was not readable.");

			if (bufferSize == -1) bufferSize = DefaultBufferSize;
			else if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize", "Positive number required.");
			if (bufferSize < MinBufferSize) bufferSize = MinBufferSize;

			if (encoding == null) encoding = Encoding.UTF8;

			_stream = stream;
			_encoding = encoding;
			_kind = KindOf(encoding);
			_leaveOpen = leaveOpen;
			_checkPreamble = encoding.GetPreamble().Length != 0;
			_detectEncoding = detectEncodingFromByteOrderMarks;
			_byteBuffer = new byte[bufferSize];
			_charBuffer = new char[bufferSize];
		}

		private static int KindOf(Encoding encoding)
		{
			switch (encoding.CodePage)
			{
				case 65001: return KindUtf8;
				case 1200: return KindUtf16;
				case 1201: return KindUtf16BigEndian;
				case 12000:
				case 12001: return KindUtf32;
				default: return KindOther;
			}
		}

		public StreamReader(string path) : this(path, Encoding.UTF8, true, DefaultBufferSize) { }

		public StreamReader(string path, bool detectEncodingFromByteOrderMarks) : this(path, Encoding.UTF8, detectEncodingFromByteOrderMarks, DefaultBufferSize) { }

		public StreamReader(string path, Encoding encoding) : this(path, encoding, true, DefaultBufferSize) { }

		public StreamReader(string path, Encoding encoding, bool detectEncodingFromByteOrderMarks) : this(path, encoding, detectEncodingFromByteOrderMarks, DefaultBufferSize) { }

		public StreamReader(string path, Encoding encoding, bool detectEncodingFromByteOrderMarks, int bufferSize)
			: this(OpenFile(path, encoding, bufferSize), encoding, detectEncodingFromByteOrderMarks, bufferSize, false)
		{
		}

		private static Stream OpenFile(string path, Encoding encoding, int bufferSize)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "path");
			if (encoding == null) throw new ArgumentNullException("encoding");
			if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize", "Positive number required.");

			return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, DefaultFileStreamBufferSize);
		}

		/// <summary>The stream that is read from.</summary>
		public virtual Stream BaseStream => _stream;

		/// <summary>The encoding of the text: the one the reader was created with, or the one of the byte order mark that was found when the reader first read.</summary>
		public virtual Encoding CurrentEncoding => _encoding;

		/// <summary>Whether everything is read. Reads from the stream when nothing is buffered.</summary>
		public bool EndOfStream
		{
			get
			{
				ThrowIfDisposed();
				if (_charPos < _charLen) return false;
				return ReadBuffer() == 0;
			}
		}

		public override void Close() => Dispose(true);

		/// <summary>Closes the stream, unless the reader was told to leave it open.</summary>
		protected override void Dispose(bool disposing)
		{
			if (_disposed) return;
			_disposed = true;

			if (disposing && !_leaveOpen) _stream.Close();

			_charPos = 0;
			_charLen = 0;
			base.Dispose(disposing);
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(null, "Cannot read from a closed TextReader.");
		}

		/// <summary>
		/// Forgets what is buffered, for after the position of the stream was changed. Like in .NET a byte
		/// order mark is only skipped the first time the reader reads: after going back to the start of the
		/// stream it is read as U+FEFF.
		/// </summary>
		public void DiscardBufferedData()
		{
			_bytePos = 0;
			_byteLen = 0;
			_charPos = 0;
			_charLen = 0;
		}

		// ---- decoding ----

		/// <summary>
		/// Reads from the stream until at least one character is decoded. Returns the number of characters
		/// in the buffer, 0 at the end of the stream.
		/// </summary>
		private int ReadBuffer()
		{
			_charPos = 0;
			_charLen = 0;

			byte[] bytes = _byteBuffer;
			while (true)
			{
				int kept = BeginFill();
				if (EndFill(_stream.Read(bytes, kept, bytes.Length - kept))) return _charLen;
			}
		}

		/// <summary>
		/// Makes room in the byte buffer for a read from the stream, which goes behind the bytes that are
		/// kept: the start of a character whose rest was not there yet. Returns how many those are.
		/// </summary>
		private int BeginFill()
		{
			byte[] bytes = _byteBuffer;
			int kept = _byteLen - _bytePos;
			if (kept != 0 && _bytePos != 0) Array.Copy(bytes, _bytePos, bytes, 0, kept);
			_bytePos = 0;
			_byteLen = kept;
			return kept;
		}

		/// <summary>
		/// Takes in the bytes a read from the stream brought. Returns whether the reading is done: there are
		/// characters, or the stream has ended.
		/// </summary>
		private bool EndFill(int read)
		{
			byte[] bytes = _byteBuffer;
			bool atEnd = read == 0;
			_byteLen += read;

			if (_checkPreamble || _detectEncoding)
			{
				// fewer bytes than a byte order mark has can only be told apart from it when they differ or the stream ends
				if (!SkipByteOrderMark(atEnd)) return false;
				_checkPreamble = false;
				_detectEncoding = false;
			}

			Decode(atEnd);
			return atEnd || _charLen != 0;
		}

		private static readonly byte[] s_utf8Mark = { 0xEF, 0xBB, 0xBF };
		private static readonly byte[] s_utf16Mark = { 0xFF, 0xFE };
		private static readonly byte[] s_utf16BigEndianMark = { 0xFE, 0xFF };
		private static readonly byte[] s_utf32Mark = { 0xFF, 0xFE, 0x00, 0x00 };
		private static readonly byte[] s_utf32BigEndianMark = { 0x00, 0x00, 0xFE, 0xFF };

		/// <summary>
		/// Looks for a byte order mark at the start of the byte buffer, which is the start of the stream:
		/// the one of the encoding, which may come in pieces, and with detection the ones of UTF-8, UTF-16
		/// and UTF-32, which change the encoding. Returns false when more bytes are needed to tell.
		/// </summary>
		private bool SkipByteOrderMark(bool atEnd)
		{
			int length = _byteLen;
			int found = 0;
			Encoding? foundEncoding = null;
			bool undecided = false;

			if (_checkPreamble)
			{
				byte[] preamble = _encoding.GetPreamble();
				int state = MatchMark(preamble, length);
				if (state > 0) found = preamble.Length;
				else if (state == 0) undecided = true;
			}

			if (_detectEncoding)
			{
				for (int i = 0; i < 5; ++i)
				{
					byte[] mark = i == 0 ? s_utf8Mark : i == 1 ? s_utf16Mark : i == 2 ? s_utf16BigEndianMark : i == 3 ? s_utf32Mark : s_utf32BigEndianMark;
					int state = MatchMark(mark, length);
					if (state > 0)
					{
						if (mark.Length > found)
						{
							found = mark.Length;
							foundEncoding = i == 0 ? Encoding.UTF8 : i == 1 ? Encoding.Unicode : i == 2 ? Encoding.BigEndianUnicode : i == 3 ? Encoding.UTF32 : new UTF32Encoding(true, true);
						}
					}
					else if (state == 0 && length < 2)
					{
						// with two bytes or more .NET decides with what is there: FF FE is UTF-16 when the
						// two zeros of UTF-32 did not come with it
						undecided = true;
					}
				}
			}

			if (undecided && !atEnd) return false;

			_bytePos = found;
			if (foundEncoding != null && foundEncoding.CodePage != _encoding.CodePage)
			{
				_encoding = foundEncoding;
				_kind = KindOf(foundEncoding);
			}
			return true;
		}

		/// <summary>1 when the byte buffer starts with the mark, 0 when it may once more bytes are there, -1 when it does not.</summary>
		private int MatchMark(byte[] mark, int length)
		{
			byte[] bytes = _byteBuffer;
			int n = mark.Length < length ? mark.Length : length;
			for (int i = 0; i < n; ++i)
			{
				if (bytes[i] != mark[i]) return -1;
			}
			if (mark.Length == 0) return -1;
			return n == mark.Length ? 1 : 0;
		}

		/// <summary>Decodes the bytes in the buffer; the start of a character at their end is left for the next time unless the stream has ended.</summary>
		private void Decode(bool atEnd)
		{
			byte[] bytes = _byteBuffer;
			char[] chars = _charBuffer;
			int index = _bytePos;
			int end = _byteLen;
			int written = _charLen;

			if (_kind != KindUtf8)
			{
				// whole characters only: the bytes of half a character, and the first half of a surrogate
				// pair, wait for the rest unless the stream has ended
				int count = end - index;
				if (!atEnd)
				{
					if (_kind == KindUtf16 || _kind == KindUtf16BigEndian)
					{
						count &= ~1;
						if (count != 0)
						{
							int high = bytes[index + count - (_kind == KindUtf16 ? 1 : 2)];
							if (high >= 0xD8 && high <= 0xDB) count -= 2;
						}
					}
					else if (_kind == KindUtf32)
					{
						count &= ~3;
					}
				}

				if (count != 0) written += _encoding.GetChars(bytes, index, count, chars, written);
				_bytePos = index + count;
				_charLen = written;
				return;
			}

			while (index < end)
			{
				int first = bytes[index];
				if (first < 0x80)
				{
					chars[written++] = (char)first;
					++index;
					continue;
				}

				// each first byte allows its own range for the second byte: that excludes overlong encodings,
				// surrogates and everything past U+10FFFF
				int continuationCount;
				int codePoint;
				int lowest = 0x80;
				int highest = 0xBF;

				if (first < 0xC2 || first > 0xF4)
				{
					chars[written++] = (char)0xFFFD;
					++index;
					continue;
				}
				if (first < 0xE0)
				{
					continuationCount = 1;
					codePoint = first & 0x1F;
				}
				else if (first < 0xF0)
				{
					continuationCount = 2;
					codePoint = first & 0x0F;
					if (first == 0xE0) lowest = 0xA0;
					if (first == 0xED) highest = 0x9F;
				}
				else
				{
					continuationCount = 3;
					codePoint = first & 0x07;
					if (first == 0xF0) lowest = 0x90;
					if (first == 0xF4) highest = 0x8F;
				}

				int next = index + 1;
				bool valid = true;
				bool complete = true;
				for (; continuationCount != 0; --continuationCount)
				{
					if (next == end)
					{
						complete = false;
						break;
					}

					int value = bytes[next];
					if (value < lowest || value > highest)
					{
						// the byte does not belong to this character: it starts the next one
						valid = false;
						break;
					}
					++next;
					codePoint = (codePoint << 6) | (value & 0x3F);
					lowest = 0x80;
					highest = 0xBF;
				}

				if (!complete)
				{
					// the rest of the character is still in the stream, or will never come
					if (!atEnd) break;
					valid = false;
				}

				index = next;
				if (!valid)
				{
					chars[written++] = (char)0xFFFD;
				}
				else if (codePoint < 0x10000)
				{
					chars[written++] = (char)codePoint;
				}
				else
				{
					codePoint -= 0x10000;
					chars[written++] = (char)(0xD800 + (codePoint >> 10));
					chars[written++] = (char)(0xDC00 + (codePoint & 0x3FF));
				}
			}

			_bytePos = index;
			_charLen = written;
		}

		// ---- reading ----

		public override int Peek()
		{
			ThrowIfDisposed();

			if (_charPos == _charLen && ReadBuffer() == 0) return -1;
			return _charBuffer[_charPos];
		}

		public override int Read()
		{
			ThrowIfDisposed();

			if (_charPos == _charLen && ReadBuffer() == 0) return -1;
			return _charBuffer[_charPos++];
		}

		public override int Read(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			return Read(new Span<char>(buffer, index, count));
		}

		public override int Read(Span<char> buffer)
		{
			ThrowIfDisposed();

			int total = 0;
			while (total < buffer.Length)
			{
				int available = _charLen - _charPos;
				if (available == 0)
				{
					available = ReadBuffer();
					if (available == 0) break;
				}

				int n = buffer.Length - total;
				if (n > available) n = available;

				new ReadOnlySpan<char>(_charBuffer, _charPos, n).CopyTo(buffer.Slice(total));
				_charPos += n;
				total += n;
			}
			return total;
		}

		public override int ReadBlock(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			return Read(new Span<char>(buffer, index, count));
		}

		public override int ReadBlock(Span<char> buffer) => Read(buffer);

		public override string ReadToEnd()
		{
			ThrowIfDisposed();

			CharBuilder builder = default;
			do
			{
				builder.Append(_charBuffer, _charPos, _charLen - _charPos);
				_charPos = _charLen;
			}
			while (ReadBuffer() != 0);
			return builder.ToString();
		}

		public override string? ReadLine()
		{
			ThrowIfDisposed();

			if (_charPos == _charLen && ReadBuffer() == 0) return null;

			CharBuilder builder = default;
			do
			{
				char[] chars = _charBuffer;
				int start = _charPos;
				int end = _charLen;
				int i = start;
				while (i < end && chars[i] != '\r' && chars[i] != '\n') ++i;

				if (i < end)
				{
					char ch = chars[i];
					string line;
					if (builder.Length == 0)
					{
						line = new string(chars, start, i - start);
					}
					else
					{
						builder.Append(chars, start, i - start);
						line = builder.ToString();
					}

					_charPos = i + 1;
					if (ch == '\r')
					{
						// "\r\n" is one end of line; the '\n' may be the next thing in the stream
						if (_charPos < _charLen || ReadBuffer() != 0)
						{
							if (_charBuffer[_charPos] == '\n') ++_charPos;
						}
					}
					return line;
				}

				builder.Append(chars, start, end - start);
				_charPos = end;
			}
			while (ReadBuffer() != 0);

			return builder.ToString();
		}
	}
}
