using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// A stream over a block of native memory, which the caller keeps alive and releases. The stream has a
	/// fixed capacity; it can grow up to it when it is written to.
	///
	/// Deviations from .NET: the constructors and Initialize for SafeBuffer are missing (there is no
	/// SafeBuffer), as are the asynchronous operations.
	/// </summary>
	public unsafe class UnmanagedMemoryStream : Stream
	{
		private byte* _mem;
		private long _length;
		private long _capacity;
		private long _position;
		private FileAccess _access;
		private bool _isOpen;

		/// <summary>A stream that is not usable until <see cref="Initialize"/> is called.</summary>
		protected UnmanagedMemoryStream() { }

		/// <summary>A stream for reading length bytes at the pointer.</summary>
		public UnmanagedMemoryStream(byte* pointer, long length)
		{
			Initialize(pointer, length, length, FileAccess.Read);
		}

		/// <summary>A stream over capacity bytes at the pointer, of which the first length are its content.</summary>
		public UnmanagedMemoryStream(byte* pointer, long length, long capacity, FileAccess access)
		{
			Initialize(pointer, length, capacity, access);
		}

		protected void Initialize(byte* pointer, long length, long capacity, FileAccess access)
		{
			if (pointer == null) throw new ArgumentNullException("pointer");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Non-negative number required.");
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "Non-negative number required.");
			if (length > capacity) throw new ArgumentOutOfRangeException("length", "The length cannot be greater than the capacity.");

			// the block must not wrap around the end of the address space
			if ((nuint)pointer + (nuint)(ulong)capacity < (nuint)pointer) throw new ArgumentOutOfRangeException("capacity", "The UnmanagedMemoryStream capacity would wrap around the high end of the address space.");

			if (access < FileAccess.Read || access > FileAccess.ReadWrite) throw new ArgumentOutOfRangeException("access", "Enum value was out of legal range.");
			if (_isOpen) throw new InvalidOperationException("The method cannot be called twice on the same instance.");

			_mem = pointer;
			_length = length;
			_capacity = capacity;
			_access = access;
			_isOpen = true;
		}

		public override bool CanRead => _isOpen && (_access & FileAccess.Read) != 0;
		public override bool CanSeek => _isOpen;
		public override bool CanWrite => _isOpen && (_access & FileAccess.Write) != 0;

		protected override void Dispose(bool disposing)
		{
			// the memory belongs to the caller
			_isOpen = false;
		}

		private void EnsureNotClosed()
		{
			if (!_isOpen) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
		}

		private void EnsureReadable()
		{
			if (!CanRead) throw new NotSupportedException("Stream does not support reading.");
		}

		private void EnsureWriteable()
		{
			if (!CanWrite) throw new NotSupportedException("Stream does not support writing.");
		}

		public override void Flush() => EnsureNotClosed();

		public override long Length
		{
			get
			{
				EnsureNotClosed();
				return _length;
			}
		}

		/// <summary>The size of the block of memory, which the stream cannot grow past.</summary>
		public long Capacity
		{
			get
			{
				EnsureNotClosed();
				return _capacity;
			}
		}

		public override long Position
		{
			get
			{
				if (!CanSeek) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
				return _position;
			}
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
				if (!CanSeek) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
				_position = value;
			}
		}

		/// <summary>The address of the position in the block of memory.</summary>
		public byte* PositionPointer
		{
			get
			{
				EnsureNotClosed();

				long position = _position;
				if (position > _capacity) throw new IndexOutOfRangeException("Unmanaged memory stream position was beyond the capacity of the stream.");
				return _mem + position;
			}
			set
			{
				EnsureNotClosed();
				if (value < _mem) throw new IOException("An attempt was made to move the position before the beginning of the stream.");

				long position = (long)((nuint)value - (nuint)_mem);
				if (position < 0) throw new ArgumentOutOfRangeException("offset", "UnmanagedMemoryStream length must be non-negative and less than 2^63 - 1 - baseAddress.");
				_position = position;
			}
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			return Read(new Span<byte>(buffer, offset, count));
		}

		public override int Read(Span<byte> buffer)
		{
			EnsureNotClosed();
			EnsureReadable();

			long position = _position;
			long n = _length - position;
			if (n > buffer.Length) n = buffer.Length;
			if (n <= 0) return 0;

			new ReadOnlySpan<byte>(_mem + position, (int)n).CopyTo(buffer);
			_position = position + n;
			return (int)n;
		}

		public override int ReadByte()
		{
			EnsureNotClosed();
			EnsureReadable();

			long position = _position;
			if (position >= _length) return -1;

			_position = position + 1;
			return _mem[position];
		}

		public override long Seek(long offset, SeekOrigin loc)
		{
			EnsureNotClosed();

			long start;
			switch (loc)
			{
				case SeekOrigin.Begin: start = 0; break;
				case SeekOrigin.Current: start = _position; break;
				case SeekOrigin.End: start = _length; break;
				default: throw new ArgumentException("Invalid seek origin.");
			}

			if (start + offset < 0) throw new IOException("An attempt was made to move the position before the beginning of the stream.");

			_position = start + offset;
			return _position;
		}

		/// <summary>Changes the length within the capacity. What is added is zeroed; the position moves to the end when it is behind it now.</summary>
		public override void SetLength(long value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			EnsureNotClosed();
			EnsureWriteable();

			if (value > _capacity) throw new IOException("Unable to expand length of this stream beyond its capacity.");

			long length = _length;
			if (value > length) InteropNative.MemorySet(_mem + length, 0, (nuint)(value - length));

			_length = value;
			if (_position > value) _position = value;
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			Write(new ReadOnlySpan<byte>(buffer, offset, count));
		}

		public override void Write(ReadOnlySpan<byte> buffer)
		{
			EnsureNotClosed();
			EnsureWriteable();

			long position = _position;
			long length = _length;
			long end = position + buffer.Length;
			if (end < 0) throw new IOException("Stream was too long.");
			if (end > _capacity) throw new NotSupportedException("Unable to expand length of this stream beyond its capacity.");

			// a gap between the old end and the position (after seeking past the end) is zeroed
			if (position > length) InteropNative.MemorySet(_mem + length, 0, (nuint)(position - length));
			if (end > length) _length = end;

			buffer.CopyTo(new Span<byte>(_mem + position, buffer.Length));
			_position = end;
		}

		public override void WriteByte(byte value)
		{
			EnsureNotClosed();
			EnsureWriteable();

			long position = _position;
			long length = _length;
			long end = position + 1;
			if (position >= length)
			{
				if (end < 0) throw new IOException("Stream was too long.");
				if (end > _capacity) throw new NotSupportedException("Unable to expand length of this stream beyond its capacity.");

				if (position > length) InteropNative.MemorySet(_mem + length, 0, (nuint)(position - length));
				_length = end;
			}

			_mem[position] = value;
			_position = end;
		}
	}
}
