using System.Threading;

namespace System.Buffers
{
	/// <summary>
	/// A pool of arrays that can be rented and returned instead of allocating every time.
	/// Deviation from .NET: one shared pool per T; returned arrays are cleared when clearArray is true,
	/// otherwise their contents are left as they were (callers must not assume zeros).
	/// </summary>
	public abstract class ArrayPool<T>
	{
		private static ArrayPool<T>? s_shared;

		/// <summary>The shared pool for this element type.</summary>
		public static ArrayPool<T> Shared
		{
			get
			{
				ArrayPool<T>? pool = s_shared;
				if (pool == null)
				{
					Interlocked.CompareExchange(ref s_shared, new SharedPool(), null);
					pool = s_shared;
				}
				return pool!;
			}
		}

		public static ArrayPool<T> Create() => new SharedPool();

		public static ArrayPool<T> Create(int maxArrayLength, int maxArraysPerBucket) => new SharedPool(maxArrayLength, maxArraysPerBucket);

		/// <summary>An array of at least <paramref name="minimumLength"/> elements. May be longer.</summary>
		public abstract T[] Rent(int minimumLength);

		/// <summary>Returns an array previously rented. When <paramref name="clearArray"/> is true, its elements are cleared first.</summary>
		public abstract void Return(T[] array, bool clearArray = false);

		private sealed class SharedPool : ArrayPool<T>
		{
			private const int DefaultMaxArrayLength = 1024 * 1024;
			private const int DefaultMaxArraysPerBucket = 50;
			private const int BucketCount = 17; // lengths 16, 32, ... up to ~1M

			private readonly int _maxArrayLength;
			private readonly int _maxArraysPerBucket;
			private readonly T[]?[][] _buckets;
			private readonly int[] _counts;

			public SharedPool() : this(DefaultMaxArrayLength, DefaultMaxArraysPerBucket)
			{
			}

			public SharedPool(int maxArrayLength, int maxArraysPerBucket)
			{
				if (maxArrayLength <= 0) throw new ArgumentOutOfRangeException("maxArrayLength");
				if (maxArraysPerBucket <= 0) throw new ArgumentOutOfRangeException("maxArraysPerBucket");
				_maxArrayLength = maxArrayLength;
				_maxArraysPerBucket = maxArraysPerBucket;
				_buckets = new T[]?[BucketCount][];
				_counts = new int[BucketCount];
				for (int i = 0; i != BucketCount; ++i) _buckets[i] = new T[]?[_maxArraysPerBucket];
			}

			public override T[] Rent(int minimumLength)
			{
				if (minimumLength < 0) throw new ArgumentOutOfRangeException("minimumLength");
				if (minimumLength == 0) return Array.Empty<T>();

				int size = NextPowerOfTwo(minimumLength);
				if (size > _maxArrayLength) return new T[minimumLength];

				int bucket = BucketIndex(size);
				lock (_buckets)
				{
					int count = _counts[bucket];
					if (count > 0)
					{
						T[]?[] slot = _buckets[bucket];
						T[] array = slot[--count]!;
						slot[count] = null;
						_counts[bucket] = count;
						return array;
					}
				}

				return new T[size];
			}

			public override void Return(T[] array, bool clearArray = false)
			{
				if (array == null) throw new ArgumentNullException("array");
				if (array.Length == 0) return;

				int size = array.Length;
				if (size > _maxArrayLength || (size & (size - 1)) != 0)
				{
					// not from this pool (wrong length): drop it
					return;
				}

				if (clearArray) Array.Clear(array, 0, array.Length);

				int bucket = BucketIndex(size);
				lock (_buckets)
				{
					int count = _counts[bucket];
					if (count < _maxArraysPerBucket)
					{
						_buckets[bucket][count] = array;
						_counts[bucket] = count + 1;
					}
				}
			}

			private static int NextPowerOfTwo(int value)
			{
				if (value < 16) return 16;
				uint v = (uint)(value - 1);
				v |= v >> 1;
				v |= v >> 2;
				v |= v >> 4;
				v |= v >> 8;
				v |= v >> 16;
				return (int)(v + 1);
			}

			private static int BucketIndex(int size)
			{
				// size is 16, 32, 64, ...
				int index = 0;
				int n = size >> 4;
				while (n > 1)
				{
					n >>= 1;
					++index;
				}
				return index;
			}
		}
	}
}
