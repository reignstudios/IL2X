namespace System.IO
{
	/// <summary>
	/// A stream over an array of bytes: one that grows as it is written to, or one the caller supplies, which
	/// has a fixed size.
	///
	/// Deviations from .NET: TryGetBuffer is missing; the asynchronous operations are the synchronous ones
	/// (see AsyncIO.cs); CopyTo always copies straight from the array, also for a derived class that
	/// overrides Read.
	/// </summary>
	public class MemoryStream : Stream
	{
		private const int MaxLength = int.MaxValue;

		private byte[] _buffer;
		private readonly int _origin;       // where the stream starts in the array
		private int _position;              // index into the array, not into the stream
		private int _length;                // index of the end of the stream in the array
		private int _capacity;              // index of the end of what the stream may use
		private bool _expandable;
		private bool _writable;
		private readonly bool _exposable;   // whether GetBuffer may hand out the array
		private bool _isOpen;

		/// <summary>An empty stream that grows as it is written to.</summary>
		public MemoryStream() : this(0) { }

		/// <summary>An empty stream that grows as it is written to, with room for capacity bytes to start with.</summary>
		public MemoryStream(int capacity)
		{
			if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "Capacity must be positive.");

			_buffer = capacity != 0 ? new byte[capacity] : Array.Empty<byte>();
			_capacity = capacity;
			_expandable = true;
			_writable = true;
			_exposable = true;
			_isOpen = true;
		}

		/// <summary>A stream over the whole array. It can be written to, but cannot grow.</summary>
		public MemoryStream(byte[] buffer) : this(buffer, true) { }

		public MemoryStream(byte[] buffer, bool writable)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");

			_buffer = buffer;
			_length = _capacity = buffer.Length;
			_writable = writable;
			_isOpen = true;
		}

		/// <summary>A stream over a part of the array. It can be written to, but cannot grow.</summary>
		public MemoryStream(byte[] buffer, int index, int count) : this(buffer, index, count, true, false) { }

		public MemoryStream(byte[] buffer, int index, int count, bool writable) : this(buffer, index, count, writable, false) { }

		/// <param name="publiclyVisible">Whether <see cref="GetBuffer"/> returns the array.</param>
		public MemoryStream(byte[] buffer, int index, int count, bool writable, bool publiclyVisible)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0) throw new ArgumentOutOfRangeException("index", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");

			_buffer = buffer;
			_origin = _position = index;
			_length = _capacity = index + count;
			_writable = writable;
			_exposable = publiclyVisible;
			_isOpen = true;
		}

		public override bool CanRead => _isOpen;
		public override bool CanSeek => _isOpen;
		public override bool CanWrite => _writable;

		private void EnsureNotClosed()
		{
			if (!_isOpen) throw new ObjectDisposedException(null, "Cannot access a closed Stream.");
		}

		private void EnsureWriteable()
		{
			if (!CanWrite) throw new NotSupportedException("Stream does not support writing.");
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_isOpen = false;
				_writable = false;
				_expandable = false;

				// the array stays: ToArray and GetBuffer work on a closed stream
			}
		}

		/// <summary>Makes room for value bytes in the array. Returns whether a new array was allocated, which is zeroed.</summary>
		private bool EnsureCapacity(int value)
		{
			if (value < 0) throw new IOException("Stream was too long.");

			if (value > _capacity)
			{
				int newCapacity = value > 256 ? value : 256;

				// at least twice the size, so that writing many small pieces does not copy each time
				if (newCapacity < _capacity * 2) newCapacity = _capacity * 2;

				// past half the largest array doubling overflows: take what is needed
				if ((uint)(_capacity * 2) > 0x7FFFFFC7u) newCapacity = value > 0x7FFFFFC7 ? value : 0x7FFFFFC7;

				Capacity = newCapacity;
				return true;
			}
			return false;
		}

		public override void Flush() { }

		/// <summary>
		/// The array the stream uses, which is usually longer than the stream. Only for streams that own their
		/// array or were created with publiclyVisible; otherwise UnauthorizedAccessException.
		/// </summary>
		public virtual byte[] GetBuffer()
		{
			if (!_exposable) throw new UnauthorizedAccessException("MemoryStream's internal buffer cannot be accessed.");
			return _buffer;
		}

		/// <summary>The number of bytes the stream can hold without allocating a new array.</summary>
		public virtual int Capacity
		{
			get
			{
				EnsureNotClosed();
				return _capacity - _origin;
			}
			set
			{
				if (value < Length) throw new ArgumentOutOfRangeException("value", "capacity was less than the current size.");

				EnsureNotClosed();
				if (!_expandable && value != Capacity) throw new NotSupportedException("Memory stream is not expandable.");

				// a stream that can grow starts at the beginning of its array: the origin is 0
				if (_expandable && value != _capacity)
				{
					if (value > 0)
					{
						byte[] newBuffer = new byte[value];
						if (_length > 0) Array.Copy(_buffer, 0, newBuffer, 0, _length);
						_buffer = newBuffer;
					}
					else
					{
						_buffer = Array.Empty<byte>();
					}
					_capacity = value;
				}
			}
		}

		public override long Length
		{
			get
			{
				EnsureNotClosed();
				return _length - _origin;
			}
		}

		public override long Position
		{
			get
			{
				EnsureNotClosed();
				return _position - _origin;
			}
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
				EnsureNotClosed();
				if (value > MaxLength - _origin) throw new ArgumentOutOfRangeException("value", "Stream length must be non-negative and less than 2^31 - 1 - origin.");

				_position = _origin + (int)value;
			}
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			EnsureNotClosed();

			int n = _length - _position;
			if (n > count) n = count;
			if (n <= 0) return 0;

			Array.Copy(_buffer, _position, buffer, offset, n);
			_position += n;
			return n;
		}

		public override int Read(Span<byte> buffer)
		{
			EnsureNotClosed();

			int n = _length - _position;
			if (n > buffer.Length) n = buffer.Length;
			if (n <= 0) return 0;

			new ReadOnlySpan<byte>(_buffer, _position, n).CopyTo(buffer);
			_position += n;
			return n;
		}

		public override int ReadByte()
		{
			EnsureNotClosed();

			if (_position >= _length) return -1;
			return _buffer[_position++];
		}

		public override void CopyTo(Stream destination, int bufferSize)
		{
			ValidateCopyToArguments(destination, bufferSize);
			EnsureNotClosed();

			int position = _position;
			int remaining = _length - position;
			if (remaining > 0)
			{
				// everything in one piece: the bytes are in memory already
				_position = _length;
				destination.Write(_buffer, position, remaining);
			}
		}

		public override long Seek(long offset, SeekOrigin loc)
		{
			EnsureNotClosed();

			int start;
			switch (loc)
			{
				case SeekOrigin.Begin: start = _origin; break;
				case SeekOrigin.Current: start = _position; break;
				case SeekOrigin.End: start = _length; break;
				default: throw new ArgumentException("Invalid seek origin.");
			}

			if (offset > MaxLength - start) throw new ArgumentOutOfRangeException("offset", "Stream length must be non-negative and less than 2^31 - 1 - origin.");

			long target = start + offset;
			if (target < _origin) throw new IOException("An attempt was made to move the position before the beginning of the stream.");

			_position = (int)target;
			return _position - _origin;
		}

		/// <summary>
		/// Changes the length of the stream. What is added is zeroed; the position moves to the end when it
		/// is behind it now. A stream over a supplied array cannot grow past that array.
		/// </summary>
		public override void SetLength(long value)
		{
			if (value < 0 || value > int.MaxValue) throw new ArgumentOutOfRangeException("value", "Stream length must be non-negative and less than 2^31 - 1 - origin.");

			EnsureWriteable();
			if (value > int.MaxValue - _origin) throw new ArgumentOutOfRangeException("value", "Stream length must be non-negative and less than 2^31 - 1 - origin.");

			int newLength = _origin + (int)value;
			bool allocatedNewArray = EnsureCapacity(newLength);
			if (!allocatedNewArray && newLength > _length) Array.Clear(_buffer, _length, newLength - _length);

			_length = newLength;
			if (_position > newLength) _position = newLength;
		}

		/// <summary>A copy of the content of the stream, whatever its position is. Works on a closed stream.</summary>
		public virtual byte[] ToArray()
		{
			int count = _length - _origin;
			if (count == 0) return Array.Empty<byte>();

			byte[] copy = new byte[count];
			Array.Copy(_buffer, _origin, copy, 0, count);
			return copy;
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			EnsureNotClosed();
			EnsureWriteable();

			int end = PrepareWrite(count);
			if (count != 0) Array.Copy(buffer, offset, _buffer, _position, count);
			_position = end;
		}

		public override void Write(ReadOnlySpan<byte> buffer)
		{
			EnsureNotClosed();
			EnsureWriteable();

			int end = PrepareWrite(buffer.Length);
			buffer.CopyTo(new Span<byte>(_buffer, _position, buffer.Length));
			_position = end;
		}

		/// <summary>
		/// Makes the stream long enough for count bytes at the position and returns where they end. A gap
		/// between the old end and the position (after seeking past the end) is zeroed.
		/// </summary>
		private int PrepareWrite(int count)
		{
			int end = _position + count;
			if (end < 0) throw new IOException("Stream was too long.");

			if (end > _length)
			{
				bool mustZero = _position > _length;
				if (end > _capacity)
				{
					// a new array is zeroed already
					if (EnsureCapacity(end)) mustZero = false;
				}
				if (mustZero) Array.Clear(_buffer, _length, end - _length);
				_length = end;
			}
			return end;
		}

		public override void WriteByte(byte value)
		{
			EnsureNotClosed();
			EnsureWriteable();

			if (_position >= _length)
			{
				int newLength = _position + 1;
				bool mustZero = _position > _length;
				if (newLength >= _capacity)
				{
					if (EnsureCapacity(newLength)) mustZero = false;
				}
				if (mustZero) Array.Clear(_buffer, _length, _position - _length);
				_length = newLength;
			}
			_buffer[_position++] = value;
		}

		/// <summary>Writes the whole content of this stream to another one, whatever the position is.</summary>
		public virtual void WriteTo(Stream stream)
		{
			if (stream == null) throw new ArgumentNullException("stream");
			EnsureNotClosed();

			stream.Write(_buffer, _origin, _length - _origin);
		}
	}
}
