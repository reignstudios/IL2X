using System.Text;

namespace System.IO
{
	/// <summary>
	/// Reads primitive values from a stream in the binary format of .NET, the counterpart of
	/// <see cref="BinaryWriter"/>: integers and floating point values in little endian byte order on every
	/// target, text as UTF-8, strings prefixed with their length in bytes.
	///
	/// Deviations from .NET:
	/// - Text is UTF-8, or one byte per character for every other encoding (which is right for ASCII, the
	///   only other encoding there is).
	/// - Bytes that are not valid UTF-8 read as U+FFFD, one for every invalid sequence. .NET does the same
	///   for strings and character arrays; for single characters it throws in some of these cases.
	/// - A 7 bit encoded integer that is too long is reported as IOException: there is no FormatException yet.
	/// - decimal and Half values are not supported.
	/// </summary>
	public class BinaryReader : IDisposable
	{
		private readonly Stream _stream;
		private readonly byte[] _buffer = new byte[16];
		private readonly bool _utf8;
		private readonly Encoding _encoding;
		private readonly bool _leaveOpen;
		private bool _disposed;

		// a byte that was read from a stream that cannot seek and turned out to belong to the next character
		private int _pendingByte = -1;

		public BinaryReader(Stream input) : this(input, Encoding.UTF8, false) { }

		public BinaryReader(Stream input, Encoding encoding) : this(input, encoding, false) { }

		/// <param name="leaveOpen">Whether the stream stays open when the reader is disposed.</param>
		public BinaryReader(Stream input, Encoding encoding, bool leaveOpen)
		{
			if (input == null) throw new ArgumentNullException("input");
			if (encoding == null) throw new ArgumentNullException("encoding");
			if (!input.CanRead) throw new ArgumentException("Stream was not readable.");

			_stream = input;
			_encoding = encoding;
			_utf8 = encoding is UTF8Encoding;
			_leaveOpen = leaveOpen;
		}

		/// <summary>The stream that is read from.</summary>
		public virtual Stream BaseStream => _stream;

		public virtual void Close() => Dispose(true);

		public void Dispose() => Dispose(true);

		/// <summary>Closes the stream, unless the reader was told to leave it open.</summary>
		protected virtual void Dispose(bool disposing)
		{
			if (!_disposed)
			{
				if (disposing && !_leaveOpen) _stream.Close();
				_disposed = true;
			}
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(null, "Cannot access a closed file.");
		}

		// ---- bytes ----

		/// <summary>The next byte of the stream, or -1 at its end.</summary>
		private int NextByte()
		{
			int pending = _pendingByte;
			if (pending >= 0)
			{
				_pendingByte = -1;
				return pending;
			}
			return _stream.ReadByte();
		}

		/// <summary>Reads exactly count bytes into the buffer of the reader.</summary>
		private byte[] ReadIntoBuffer(int count)
		{
			ThrowIfDisposed();

			byte[] buffer = _buffer;
			int total = 0;
			if (_pendingByte >= 0)
			{
				buffer[total++] = (byte)_pendingByte;
				_pendingByte = -1;
			}

			while (total < count)
			{
				int read = _stream.Read(buffer, total, count - total);
				if (read == 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
				total += read;
			}
			return buffer;
		}

		/// <summary>Reads the given number of bytes into the internal buffer, for derived classes. At most 16.</summary>
		protected virtual void FillBuffer(int numBytes)
		{
			if (numBytes < 0 || numBytes > _buffer.Length) throw new ArgumentOutOfRangeException("numBytes", "The number of bytes requested does not fit into BinaryReader's internal buffer.");
			ReadIntoBuffer(numBytes);
		}

		public virtual byte ReadByte()
		{
			ThrowIfDisposed();

			int value = NextByte();
			if (value < 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
			return (byte)value;
		}

		public virtual sbyte ReadSByte() => (sbyte)ReadByte();

		public virtual bool ReadBoolean() => ReadByte() != 0;

		/// <summary>Reads up to count bytes into the array; returns how many were read, 0 at the end of the stream.</summary>
		public virtual int Read(byte[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			ThrowIfDisposed();

			if (count != 0 && _pendingByte >= 0)
			{
				buffer[index] = (byte)_pendingByte;
				_pendingByte = -1;
				return 1;
			}
			return _stream.Read(buffer, index, count);
		}

		public virtual int Read(Span<byte> buffer)
		{
			ThrowIfDisposed();

			if (buffer.Length != 0 && _pendingByte >= 0)
			{
				buffer[0] = (byte)_pendingByte;
				_pendingByte = -1;
				return 1;
			}
			return _stream.Read(buffer);
		}

		/// <summary>Reads count bytes; the array is shorter when the stream ends before.</summary>
		public virtual byte[] ReadBytes(int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			ThrowIfDisposed();

			if (count == 0) return Array.Empty<byte>();

			byte[] result = new byte[count];
			int total = 0;
			if (_pendingByte >= 0)
			{
				result[total++] = (byte)_pendingByte;
				_pendingByte = -1;
			}

			while (total < count)
			{
				int read = _stream.Read(result, total, count - total);
				if (read == 0) break;
				total += read;
			}

			if (total != count)
			{
				// the stream ended: only what was read
				byte[] shorter = new byte[total];
				Array.Copy(result, 0, shorter, 0, total);
				result = shorter;
			}
			return result;
		}

		// ---- numbers: put together with shifts, so the format is little endian whatever the target is ----

		public virtual short ReadInt16() => (short)ReadUInt16();

		public virtual ushort ReadUInt16()
		{
			byte[] buffer = ReadIntoBuffer(2);
			return (ushort)(buffer[0] | (buffer[1] << 8));
		}

		public virtual int ReadInt32() => (int)ReadUInt32();

		public virtual uint ReadUInt32()
		{
			byte[] buffer = ReadIntoBuffer(4);
			return buffer[0] | ((uint)buffer[1] << 8) | ((uint)buffer[2] << 16) | ((uint)buffer[3] << 24);
		}

		public virtual long ReadInt64() => (long)ReadUInt64();

		public virtual ulong ReadUInt64()
		{
			byte[] buffer = ReadIntoBuffer(8);
			uint low = buffer[0] | ((uint)buffer[1] << 8) | ((uint)buffer[2] << 16) | ((uint)buffer[3] << 24);
			uint high = buffer[4] | ((uint)buffer[5] << 8) | ((uint)buffer[6] << 16) | ((uint)buffer[7] << 24);
			return ((ulong)high << 32) | low;
		}

		public virtual float ReadSingle() => BitConverter.Int32BitsToSingle(ReadInt32());

		public virtual double ReadDouble() => BitConverter.Int64BitsToDouble(ReadInt64());

		/// <summary>Reads an integer written seven bits at a time, lowest first; the high bit of a byte says that more follow.</summary>
		public int Read7BitEncodedInt()
		{
			// at most 5 bytes: 4 with 7 bits each and one with the last 4 bits
			uint result = 0;
			byte value;
			for (int shift = 0; shift < 28; shift += 7)
			{
				value = ReadByte();
				result |= (value & 0x7Fu) << shift;
				if (value <= 0x7Fu) return (int)result;
			}

			value = ReadByte();
			if (value > 0xFu) throw new IOException("Too many bytes in what should have been a 7-bit encoded integer."); // FormatException in .NET

			result |= (uint)value << 28;
			return (int)result;
		}

		public long Read7BitEncodedInt64()
		{
			// at most 10 bytes: 9 with 7 bits each and one with the last bit
			ulong result = 0;
			byte value;
			for (int shift = 0; shift < 63; shift += 7)
			{
				value = ReadByte();
				result |= (value & 0x7Ful) << shift;
				if (value <= 0x7Fu) return (long)result;
			}

			value = ReadByte();
			if (value > 1u) throw new IOException("Too many bytes in what should have been a 7-bit encoded integer."); // FormatException in .NET

			result |= (ulong)value << 63;
			return (long)result;
		}

		// ---- text ----

		/// <summary>
		/// Reads one character from the stream: a code point (which is more than a char when it is not in the
		/// basic plane), -1 at the end of the stream, also when it ends inside a character.
		/// </summary>
		private int ReadCodePoint()
		{
			int first = NextByte();
			if (first < 0x80) return first;
			if (!_utf8) return '?';

			// each first byte allows its own range for the second byte: that excludes overlong encodings,
			// surrogates and everything past U+10FFFF
			int continuationCount;
			int codePoint;
			int lowest = 0x80;
			int highest = 0xBF;

			if (first < 0xC2) return 0xFFFD;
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
			else if (first < 0xF5)
			{
				continuationCount = 3;
				codePoint = first & 0x07;
				if (first == 0xF0) lowest = 0x90;
				if (first == 0xF4) highest = 0x8F;
			}
			else
			{
				return 0xFFFD;
			}

			for (; continuationCount != 0; --continuationCount)
			{
				int next = NextByte();
				if (next < 0) return -1;
				if (next < lowest || next > highest)
				{
					// the byte does not belong to this character: it starts the next one
					if (_stream.CanSeek) _stream.Seek(-1, SeekOrigin.Current);
					else _pendingByte = next;
					return 0xFFFD;
				}
				codePoint = (codePoint << 6) | (next & 0x3F);
				lowest = 0x80;
				highest = 0xBF;
			}
			return codePoint;
		}

		/// <summary>
		/// Reads the next character; -1 at the end of the stream. A character outside the basic plane (two
		/// chars in UTF-16) cannot be returned: ArgumentException like in .NET, and the stream stays in front
		/// of the character when it can seek.
		/// </summary>
		public virtual int Read()
		{
			ThrowIfDisposed();

			long position = _stream.CanSeek ? _stream.Position : 0;
			int codePoint = ReadCodePoint();
			if (codePoint >= 0x10000)
			{
				if (_stream.CanSeek) _stream.Position = position;
				throw new ArgumentException("The output char buffer is too small to contain the decoded characters.");
			}
			return codePoint;
		}

		public virtual char ReadChar()
		{
			int value = Read();
			if (value < 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
			return (char)value;
		}

		/// <summary>The next character without moving behind it; -1 at the end and for a stream that cannot seek.</summary>
		public virtual int PeekChar()
		{
			ThrowIfDisposed();
			if (!_stream.CanSeek) return -1;

			long position = _stream.Position;
			int value = Read();
			_stream.Position = position;
			return value;
		}

		/// <summary>Reads up to count chars into the array; returns how many were read, 0 at the end of the stream.</summary>
		public virtual int Read(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			ThrowIfDisposed();

			return ReadChars(new Span<char>(buffer, index, count));
		}

		public virtual int Read(Span<char> buffer)
		{
			ThrowIfDisposed();
			return ReadChars(buffer);
		}

		/// <summary>Reads count chars; the array is shorter when the stream ends before.</summary>
		public virtual char[] ReadChars(int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			ThrowIfDisposed();

			if (count == 0) return Array.Empty<char>();

			char[] chars = new char[count];
			int read = ReadChars(new Span<char>(chars));
			if (read != count)
			{
				char[] shorter = new char[read];
				Array.Copy(chars, 0, shorter, 0, read);
				chars = shorter;
			}
			return chars;
		}

		private int ReadChars(Span<char> buffer)
		{
			int count = 0;
			while (count < buffer.Length)
			{
				int codePoint = ReadCodePoint();
				if (codePoint < 0) break;

				if (codePoint < 0x10000)
				{
					buffer[count++] = (char)codePoint;
				}
				else
				{
					// both halves or nothing, like the decoder of .NET
					if (buffer.Length - count < 2) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.");

					codePoint -= 0x10000;
					buffer[count++] = (char)(0xD800 + (codePoint >> 10));
					buffer[count++] = (char)(0xDC00 + (codePoint & 0x3FF));
				}
			}
			return count;
		}

		/// <summary>Reads a string written by <see cref="BinaryWriter.Write(string)"/>: the number of bytes as a 7 bit encoded integer, then the text.</summary>
		public virtual string ReadString()
		{
			ThrowIfDisposed();

			int length = Read7BitEncodedInt();
			if (length < 0) throw new IOException("BinaryReader encountered an invalid string length of " + length.ToString() + " characters.");
			if (length == 0) return string.Empty;

			byte[] bytes = new byte[length];
			int total = 0;
			if (_pendingByte >= 0)
			{
				bytes[total++] = (byte)_pendingByte;
				_pendingByte = -1;
			}

			while (total < length)
			{
				int read = _stream.Read(bytes, total, length - total);
				if (read == 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
				total += read;
			}
			return _encoding.GetString(bytes, 0, length);
		}
	}
}
