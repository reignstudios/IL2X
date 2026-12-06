using System.Text;
using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// Writes primitive values to a stream in the binary format of .NET: integers and floating point values in
	/// little endian byte order on every target, text as UTF-8, strings prefixed with their length in bytes.
	/// Deviations from .NET: text is written as UTF-8 whatever encoding the writer is created with (the only
	/// other encoding there is, ASCII, differs for characters it cannot represent only), and decimal and Half
	/// values are not supported.
	/// </summary>
	public unsafe class BinaryWriter : IDisposable
	{
		private const int BufferSize = 128;

		/// <summary>The stream that is written to.</summary>
		protected Stream OutStream;

		/// <summary>A writer that writes nowhere.</summary>
		public static readonly BinaryWriter Null = new BinaryWriter();

		private readonly byte[] _buffer = new byte[BufferSize];
		private readonly bool _leaveOpen;

		/// <summary>A writer on <see cref="Stream.Null"/>, for derived classes that set the stream themselves.</summary>
		protected BinaryWriter()
		{
			OutStream = Stream.Null;
		}

		public BinaryWriter(Stream output) : this(output, Encoding.UTF8, false) { }

		public BinaryWriter(Stream output, Encoding encoding) : this(output, encoding, false) { }

		/// <param name="leaveOpen">Whether the stream stays open when the writer is disposed.</param>
		public BinaryWriter(Stream output, Encoding encoding, bool leaveOpen)
		{
			if (output == null) throw new ArgumentNullException("output");
			if (encoding == null) throw new ArgumentNullException("encoding");
			if (!output.CanWrite) throw new ArgumentException("Stream was not writable.");

			OutStream = output;
			_leaveOpen = leaveOpen;
		}

		/// <summary>The stream that is written to, after flushing it.</summary>
		public virtual Stream BaseStream
		{
			get
			{
				Flush();
				return OutStream;
			}
		}

		public virtual void Close() => Dispose(true);

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// Closes the stream, which writes everything that is still buffered. A writer that was told to leave
		/// the stream open only flushes it.
		/// </summary>
		protected virtual void Dispose(bool disposing)
		{
			if (disposing)
			{
				if (_leaveOpen) OutStream.Flush();
				else OutStream.Close();
			}
		}

		public virtual void Flush() => OutStream.Flush();

		public virtual long Seek(int offset, SeekOrigin origin) => OutStream.Seek(offset, origin);

		public virtual void Write(bool value) => OutStream.WriteByte((byte)(value ? 1 : 0));

		public virtual void Write(byte value) => OutStream.WriteByte(value);

		public virtual void Write(sbyte value) => OutStream.WriteByte((byte)value);

		public virtual void Write(byte[] buffer)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			OutStream.Write(buffer, 0, buffer.Length);
		}

		public virtual void Write(byte[] buffer, int index, int count) => OutStream.Write(buffer, index, count);

		public virtual void Write(ReadOnlySpan<byte> buffer) => OutStream.Write(buffer);

		public virtual void Write(short value) => WriteUInt16((ushort)value);

		public virtual void Write(ushort value) => WriteUInt16(value);

		public virtual void Write(int value) => WriteUInt32((uint)value);

		public virtual void Write(uint value) => WriteUInt32(value);

		public virtual void Write(long value) => WriteUInt64((ulong)value);

		public virtual void Write(ulong value) => WriteUInt64(value);

		public virtual void Write(float value) => WriteUInt32((uint)BitConverter.SingleToInt32Bits(value));

		public virtual void Write(double value) => WriteUInt64((ulong)BitConverter.DoubleToInt64Bits(value));

		/// <summary>Writes the character as UTF-8. Half of a surrogate pair cannot be written on its own.</summary>
		public virtual void Write(char ch)
		{
			if (ch >= 0xD800 && ch <= 0xDFFF)
			{
				throw new ArgumentException("Unicode surrogate characters must be written out as pairs together in the same call, not individually. Consider passing in a character array instead.");
			}
			WriteChars(&ch, 1);
		}

		public virtual void Write(char[] chars)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			Write(chars, 0, chars.Length);
		}

		public virtual void Write(char[] chars, int index, int count)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (index > chars.Length - count) throw new ArgumentOutOfRangeException("index", "Index and count must refer to a location within the buffer.");
			if (count == 0) return;

			fixed (char* first = &chars[index])
			{
				WriteChars(first, count);
			}
		}

		/// <summary>Writes the characters as UTF-8, without a length in front of them.</summary>
		public virtual void Write(ReadOnlySpan<char> chars)
		{
			if (chars.Length == 0) return;

			fixed (char* first = &chars[0])
			{
				WriteChars(first, chars.Length);
			}
		}

		/// <summary>Writes the number of UTF-8 bytes of the string as a 7 bit encoded integer, followed by the bytes.</summary>
		public virtual void Write(string value)
		{
			if (value == null) throw new ArgumentNullException("value");

			fixed (char* chars = &value.GetRawStringData())
			{
				Write7BitEncodedInt(Utf8.ByteCount(chars, value.Length));
				WriteChars(chars, value.Length);
			}
		}

		/// <summary>Writes an integer seven bits at a time, lowest first; the high bit of a byte says that more follow.</summary>
		public void Write7BitEncodedInt(int value)
		{
			uint rest = (uint)value;
			while (rest > 0x7Fu)
			{
				OutStream.WriteByte((byte)(rest | 0x80u));
				rest >>= 7;
			}
			OutStream.WriteByte((byte)rest);
		}

		public void Write7BitEncodedInt64(long value)
		{
			ulong rest = (ulong)value;
			while (rest > 0x7Fu)
			{
				OutStream.WriteByte((byte)((uint)rest | 0x80u));
				rest >>= 7;
			}
			OutStream.WriteByte((byte)rest);
		}

		// The values are split with shifts, so the output is little endian whatever the byte order of the target is.

		private void WriteUInt16(ushort value)
		{
			byte[] buffer = _buffer;
			buffer[0] = (byte)value;
			buffer[1] = (byte)(value >> 8);
			OutStream.Write(buffer, 0, 2);
		}

		private void WriteUInt32(uint value)
		{
			byte[] buffer = _buffer;
			buffer[0] = (byte)value;
			buffer[1] = (byte)(value >> 8);
			buffer[2] = (byte)(value >> 16);
			buffer[3] = (byte)(value >> 24);
			OutStream.Write(buffer, 0, 4);
		}

		private void WriteUInt64(ulong value)
		{
			byte[] buffer = _buffer;
			for (int i = 0; i != 8; ++i)
			{
				buffer[i] = (byte)value;
				value >>= 8;
			}
			OutStream.Write(buffer, 0, 8);
		}

		private void WriteChars(char* chars, int count)
		{
			byte[] buffer = _buffer;
			int used = 0;
			int index = 0;
			while (index != count)
			{
				if (used > BufferSize - Utf8.MaxBytesPerCodePoint)
				{
					OutStream.Write(buffer, 0, used);
					used = 0;
				}
				used += Utf8.Encode(chars, count, ref index, buffer, used);
			}
			if (used != 0) OutStream.Write(buffer, 0, used);
		}
	}
}
