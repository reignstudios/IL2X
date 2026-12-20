namespace System.Buffers
{
	/// <summary>Something data is written to piece by piece: it hands out memory, and is told how much of it was filled.</summary>
	public interface IBufferWriter<T>
	{
		/// <summary>The given number of items of the memory last handed out were written.</summary>
		void Advance(int count);

		/// <summary>Memory to write to, with room for at least the given number of items (or any amount, for 0).</summary>
		Memory<T> GetMemory(int sizeHint = 0);

		Span<T> GetSpan(int sizeHint = 0);
	}

	/// <summary>An <see cref="IBufferWriter{T}"/> that collects everything in an array that grows.</summary>
	public sealed class ArrayBufferWriter<T> : IBufferWriter<T>
	{
		private const int DefaultCapacity = 256;

		private T[] _buffer;
		private int _index;

		public ArrayBufferWriter()
		{
			_buffer = new T[0];
		}

		public ArrayBufferWriter(int initialCapacity)
		{
			if (initialCapacity <= 0) throw new ArgumentException("The capacity must be positive.", "initialCapacity");
			_buffer = new T[initialCapacity];
		}

		/// <summary>What was written so far.</summary>
		public ReadOnlyMemory<T> WrittenMemory => new ReadOnlyMemory<T>(_buffer, 0, _index);
		public ReadOnlySpan<T> WrittenSpan => new ReadOnlySpan<T>(_buffer, 0, _index);
		public int WrittenCount => _index;
		public int Capacity => _buffer.Length;
		public int FreeCapacity => _buffer.Length - _index;

		/// <summary>Forgets what was written; the memory is cleared.</summary>
		public void Clear()
		{
			Array.Clear(_buffer, 0, _index);
			_index = 0;
		}

		/// <summary>Forgets what was written without clearing the memory.</summary>
		public void ResetWrittenCount() => _index = 0;

		public void Advance(int count)
		{
			if (count < 0) throw new ArgumentException("The count must not be negative.", "count");
			if (_index > _buffer.Length - count) throw new InvalidOperationException("Cannot advance past the end of the buffer, which has a size of " + _buffer.Length + ".");
			_index += count;
		}

		public Memory<T> GetMemory(int sizeHint = 0)
		{
			EnsureRoom(sizeHint);
			return new Memory<T>(_buffer, _index, _buffer.Length - _index);
		}

		public Span<T> GetSpan(int sizeHint = 0)
		{
			EnsureRoom(sizeHint);
			return new Span<T>(_buffer, _index, _buffer.Length - _index);
		}

		private void EnsureRoom(int sizeHint)
		{
			if (sizeHint < 0) throw new ArgumentException("The size must not be negative.", "sizeHint");
			if (sizeHint == 0) sizeHint = 1;
			if (sizeHint <= _buffer.Length - _index) return;

			int growBy = Math.Max(sizeHint, _buffer.Length);
			if (_buffer.Length == 0) growBy = Math.Max(growBy, DefaultCapacity);

			long newSize = (long)_buffer.Length + growBy;
			if (newSize > int.MaxValue) throw new OutOfMemoryException();

			var grown = new T[(int)newSize];
			Array.Copy(_buffer, 0, grown, 0, _index);
			_buffer = grown;
		}
	}
}
