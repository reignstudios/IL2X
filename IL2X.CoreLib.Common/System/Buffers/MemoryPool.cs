namespace System.Buffers
{
	/// <summary>The owner of a block of memory, who gives it back by disposing.</summary>
	public interface IMemoryOwner<T> : IDisposable
	{
		Memory<T> Memory { get; }
	}

	/// <summary>
	/// A pool of memory blocks. The shared pool rents its blocks from <see cref="ArrayPool{T}.Shared"/>.
	/// </summary>
	public abstract class MemoryPool<T> : IDisposable
	{
		private static readonly MemoryPool<T> s_shared = new ArrayMemoryPool();

		public static MemoryPool<T> Shared => s_shared;

		/// <summary>A block of at least <paramref name="minBufferSize"/> elements, or of a default size for -1. May be longer.</summary>
		public abstract IMemoryOwner<T> Rent(int minBufferSize = -1);

		public abstract int MaxBufferSize { get; }

		protected MemoryPool()
		{
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected abstract void Dispose(bool disposing);

		private sealed class ArrayMemoryPool : MemoryPool<T>
		{
			public override int MaxBufferSize => Array.MaxLength;

			public override unsafe IMemoryOwner<T> Rent(int minBufferSize = -1)
			{
				if (minBufferSize == -1) minBufferSize = 1 + 4095 / sizeof(T);
				else if ((uint)minBufferSize > (uint)Array.MaxLength) throw new ArgumentOutOfRangeException("minimumBufferSize");
				return new Block(minBufferSize);
			}

			protected override void Dispose(bool disposing)
			{
			}
		}

		private sealed class Block : IMemoryOwner<T>
		{
			private T[]? array;

			public Block(int size)
			{
				array = ArrayPool<T>.Shared.Rent(size);
			}

			public Memory<T> Memory
			{
				get
				{
					T[]? rented = array;
					if (rented == null) throw new ObjectDisposedException("ArrayMemoryPoolBuffer");
					return new Memory<T>(rented);
				}
			}

			public void Dispose()
			{
				T[]? rented = array;
				if (rented != null)
				{
					array = null;
					ArrayPool<T>.Shared.Return(rented);
				}
			}
		}
	}
}
