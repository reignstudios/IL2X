namespace System.IO
{
	/// <summary>
	/// A sequence of bytes.
	/// Deviations from .NET: there are no asynchronous and no Span based operations, no Stream.Null, and no
	/// finalizer closes a stream that was not disposed (finalizers are never run).
	/// </summary>
	public abstract class Stream : IDisposable
	{
		private const int CopyBufferSize = 81920;

		public abstract bool CanRead { get; }
		public abstract bool CanSeek { get; }
		public abstract bool CanWrite { get; }
		public abstract long Length { get; }
		public abstract long Position { get; set; }

		public abstract void Flush();

		/// <summary>Reads up to <paramref name="count"/> bytes; returns how many were read, 0 at the end of the stream.</summary>
		public abstract int Read(byte[] buffer, int offset, int count);

		public abstract long Seek(long offset, SeekOrigin origin);
		public abstract void SetLength(long value);
		public abstract void Write(byte[] buffer, int offset, int count);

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
			if (destination == null) throw new ArgumentNullException("destination");
			if (bufferSize <= 0) throw new ArgumentOutOfRangeException("bufferSize", "Positive number required.");
			if (!destination.CanWrite)
			{
				if (destination.CanRead) throw new NotSupportedException("Stream does not support writing.");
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
	}
}
