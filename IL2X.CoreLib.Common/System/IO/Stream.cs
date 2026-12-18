namespace System.IO
{
	/// <summary>
	/// A sequence of bytes.
	/// Deviations from .NET: there is no Stream.Synchronized, no finalizer closes a stream that was not
	/// disposed (the streams of the core library have none), and the asynchronous operations of a stream that has none of
	/// its own are the synchronous ones (see AsyncIO.cs).
	/// </summary>
	public abstract partial class Stream : IDisposable
	{
		private const int CopyBufferSize = 81920;

		/// <summary>A stream without data: reading finds the end at once, writing does nothing.</summary>
		public static readonly Stream Null = new NullStream();

		public abstract bool CanRead { get; }
		public abstract bool CanSeek { get; }
		public abstract bool CanWrite { get; }
		public abstract long Length { get; }
		public abstract long Position { get; set; }

		/// <summary>Whether reading and writing can time out: only streams of connections (NetworkStream) can.</summary>
		public virtual bool CanTimeout => false;

		/// <summary>How long a read waits, in milliseconds. Streams that cannot time out throw, like in .NET.</summary>
		public virtual int ReadTimeout
		{
			get => throw new InvalidOperationException("Timeouts are not supported on this stream.");
			set => throw new InvalidOperationException("Timeouts are not supported on this stream.");
		}

		/// <summary>How long a write waits, in milliseconds. Streams that cannot time out throw, like in .NET.</summary>
		public virtual int WriteTimeout
		{
			get => throw new InvalidOperationException("Timeouts are not supported on this stream.");
			set => throw new InvalidOperationException("Timeouts are not supported on this stream.");
		}

		public abstract void Flush();

		/// <summary>Reads up to <paramref name="count"/> bytes; returns how many were read, 0 at the end of the stream.</summary>
		public abstract int Read(byte[] buffer, int offset, int count);

		public abstract long Seek(long offset, SeekOrigin origin);
		public abstract void SetLength(long value);
		public abstract void Write(byte[] buffer, int offset, int count);

		/// <summary>
		/// Reads up to as many bytes as the span holds; returns how many were read, 0 at the end of the stream.
		/// Streams should override this: it reads into an array first and copies.
		/// </summary>
		public virtual int Read(Span<byte> buffer)
		{
			if (buffer.Length == 0) return Read(Array.Empty<byte>(), 0, 0);

			byte[] array = new byte[buffer.Length];
			int read = Read(array, 0, array.Length);
			if ((uint)read > (uint)buffer.Length) throw new IOException("Stream was too long.");

			new ReadOnlySpan<byte>(array, 0, read).CopyTo(buffer);
			return read;
		}

		/// <summary>Writes the bytes. Streams should override this: it copies into an array first.</summary>
		public virtual void Write(ReadOnlySpan<byte> buffer)
		{
			byte[] array = buffer.ToArray();
			Write(array, 0, array.Length);
		}

		/// <summary>Reads exactly count bytes, in as many steps as the stream needs. EndOfStreamException when it ends before.</summary>
		public void ReadExactly(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);

			int total = 0;
			while (total < count)
			{
				int read = Read(buffer, offset + total, count - total);
				if (read == 0) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
				total += read;
			}
		}

		/// <summary>Fills the span, in as many steps as the stream needs. EndOfStreamException when it ends before.</summary>
		public void ReadExactly(Span<byte> buffer)
		{
			ReadAtLeast(buffer, buffer.Length, true);
		}

		/// <summary>
		/// Reads until at least minimumBytes bytes are there and returns how many were read. When the stream
		/// ends before, that is an EndOfStreamException or, with throwOnEndOfStream false, a smaller result.
		/// </summary>
		public int ReadAtLeast(Span<byte> buffer, int minimumBytes, bool throwOnEndOfStream = true)
		{
			if (minimumBytes < 0) throw new ArgumentOutOfRangeException("minimumBytes", "Non-negative number required.");
			if (buffer.Length < minimumBytes) throw new ArgumentOutOfRangeException("minimumBytes", "Must not be greater than the length of the buffer.");

			int total = 0;
			while (total < minimumBytes)
			{
				int read = Read(buffer.Slice(total));
				if (read == 0)
				{
					if (throwOnEndOfStream) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
					return total;
				}
				total += read;
			}
			return total;
		}

		/// <summary>The next byte, or -1 at the end of the stream. Streams should override this: it allocates.</summary>
		public virtual int ReadByte()
		{
			byte[] oneByte = new byte[1];
			return Read(oneByte, 0, 1) == 0 ? -1 : oneByte[0];
		}

		/// <summary>Writes one byte. Streams should override this: it allocates.</summary>
		public virtual void WriteByte(byte value)
		{
			byte[] oneByte = new byte[1];
			oneByte[0] = value;
			Write(oneByte, 0, 1);
		}

		public void CopyTo(Stream destination) => CopyTo(destination, CopyBufferSize);

		public virtual void CopyTo(Stream destination, int bufferSize)
		{
			ValidateCopyToArguments(destination, bufferSize);
			if (!CanRead)
			{
				if (CanWrite) throw new NotSupportedException("Stream does not support reading.");
				throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
			}

			byte[] buffer = new byte[bufferSize];
			int read;
			while ((read = Read(buffer, 0, buffer.Length)) != 0) destination.Write(buffer, 0, read);
		}

		public virtual void Close()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		public void Dispose() => Close();

		/// <summary>Releases the stream. Called more than once when the stream is closed or disposed repeatedly.</summary>
		protected virtual void Dispose(bool disposing) { }

		protected static void ValidateCopyToArguments(Stream destination, int bufferSize)
		{
			if (destination == null) throw new ArgumentNullException("destination");
			if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize", "Positive number required.");
			if (!destination.CanWrite)
			{
				if (destination.CanRead) throw new NotSupportedException("Stream does not support writing.");
				throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
			}
		}

		protected static void ValidateBufferArguments(byte[] buffer, int offset, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Non-negative number required.");
			// compared as 64 bit values: a negative count is too large, and so is any count when offset is past the end
			if ((uint)count > buffer.Length - offset)
			{
				throw new ArgumentOutOfRangeException("count", "Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			}
		}

		/// <summary>The stream behind <see cref="Null"/>. It has no state, so every thread may use it.</summary>
		private sealed class NullStream : Stream
		{
			public override bool CanRead => true;
			public override bool CanSeek => true;
			public override bool CanWrite => true;
			public override long Length => 0;

			public override long Position
			{
				get => 0;
				set { }
			}

			public override void CopyTo(Stream destination, int bufferSize) { }
			public override void Flush() { }
			public override int Read(byte[] buffer, int offset, int count) => 0;
			public override int Read(Span<byte> buffer) => 0;
			public override int ReadByte() => -1;
			public override long Seek(long offset, SeekOrigin origin) => 0;
			public override void SetLength(long value) { }
			public override void Write(byte[] buffer, int offset, int count) { }
			public override void Write(ReadOnlySpan<byte> buffer) { }
			public override void WriteByte(byte value) { }
		}
	}
}
