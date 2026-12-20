using System.Threading;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Pseudo random numbers, with the generators and the results of .NET:
	///
	/// - <c>new Random(seed)</c> uses the subtractive generator .NET has always used for seeds (Knuth), and
	///   every method returns exactly the numbers .NET returns for the same seed and the same calls.
	/// - <c>new Random()</c> and <see cref="Shared"/> use xoshiro256**, like .NET. Their numbers are different
	///   in every run and every instance.
	/// - A class derived from Random uses the subtractive generator with both constructors and gets its
	///   numbers through the virtual methods (<see cref="Sample"/>, <see cref="Next()"/>, <see cref="Next(int)"/>)
	///   like in .NET, so that overriding those changes the other methods in the same way.
	///
	/// Deviations from .NET:
	/// - Generators without a seed are seeded from the clock and a counter instead of random numbers of the
	///   operating system. The numbers are hard to predict by accident, not by an attacker; like in .NET
	///   this class must not be used for anything that has to be secret.
	/// - <see cref="Shared"/> is one generator guarded by a spin lock instead of one generator per thread.
	///   It can be used from any thread at the same time, but threads wait for each other.
	/// </summary>
	public class Random
	{
		private const byte ModeXoshiro = 0;       // not seeded
		private const byte ModeSeeded = 1;        // exactly Random with a seed
		private const byte ModeDerived = 2;       // a derived class: numbers go through the virtual methods

		// An object that is exactly a Random, to compare the type of other instances with: there is no GetType().
		private static readonly Random s_exactType = new Random(ModeXoshiro, false);

		private static Random? s_shared;
		private static long s_seedCounter;

		private readonly byte _mode;

		// the subtractive generator
		private readonly int[]? _seedArray;
		private int _inext;
		private int _inextp;

		// xoshiro256**
		private ulong _s0, _s1, _s2, _s3;

		/// <summary>A generator whose numbers are different every time.</summary>
		public Random()
		{
			if (InteropNative.SameType(this, s_exactType))
			{
				_mode = ModeXoshiro;
				InitializeXoshiro();
			}
			else
			{
				_mode = ModeDerived;
				_seedArray = CreateSeedArray((int)(NextSeed() >> 33));
				_inextp = 21;
			}
		}

		/// <summary>A generator that returns the same numbers for the same seed, the ones .NET returns.</summary>
		public Random(int Seed)
		{
			_mode = InteropNative.SameType(this, s_exactType) ? ModeSeeded : ModeDerived;
			_seedArray = CreateSeedArray(Seed);
			_inextp = 21;
		}

		/// <summary>An xoshiro generator whatever the type is: <see cref="s_exactType"/> (never used for numbers) and <see cref="Shared"/>.</summary>
		private Random(byte mode, bool initialize)
		{
			_mode = mode;
			if (initialize) InitializeXoshiro();
		}

		/// <summary>A generator that every thread may use at any time.</summary>
		public static Random Shared
		{
			get
			{
				Random? shared = s_shared;
				if (shared == null)
				{
					// when two threads get here at once, one of the two generators wins and both use it
					Interlocked.CompareExchange(ref s_shared, new SharedRandom(), null);
					shared = s_shared;
				}
				return shared;
			}
		}

		// ---- the public methods ----

		/// <summary>A number from 0 up to, but not including, int.MaxValue.</summary>
		public virtual int Next()
		{
			if (_mode != ModeXoshiro) return InternalSample();

			while (true)
			{
				// 31 bits, and again in the one case that is not in the range
				ulong result = NextUInt64() >> 33;
				if (result != int.MaxValue) return (int)result;
			}
		}

		/// <summary>A number from 0 up to, but not including, maxValue (0 when maxValue is 0).</summary>
		public virtual int Next(int maxValue)
		{
			if (maxValue < 0) throw new ArgumentOutOfRangeException("maxValue", "maxValue must be a non-negative value.");

			switch (_mode)
			{
				case ModeXoshiro: return (int)NextUInt32((uint)maxValue);
				case ModeSeeded: return (int)(CompatSample() * maxValue);
				default: return (int)(Sample() * maxValue);
			}
		}

		/// <summary>A number from minValue up to, but not including, maxValue (minValue when both are equal).</summary>
		public virtual int Next(int minValue, int maxValue)
		{
			if (minValue > maxValue) throw new ArgumentOutOfRangeException("minValue", "minValue cannot be greater than maxValue.");

			if (_mode == ModeXoshiro) return (int)NextUInt32((uint)maxValue - (uint)minValue) + minValue;

			long range = (long)maxValue - minValue;
			if (range <= int.MaxValue)
			{
				double sample = _mode == ModeSeeded ? CompatSample() : Sample();
				return (int)(sample * range) + minValue;
			}
			return (int)((long)(GetSampleForLargeRange() * range) + minValue);
		}

		/// <summary>A number from 0 up to, but not including, long.MaxValue.</summary>
		public virtual long NextInt64()
		{
			while (true)
			{
				// 63 bits, and again in the one case that is not in the range
				ulong result = (_mode == ModeXoshiro ? NextUInt64() : CompatNextUInt64()) >> 1;
				if (result != long.MaxValue) return (long)result;
			}
		}

		/// <summary>A number from 0 up to, but not including, maxValue (0 when maxValue is 0).</summary>
		public virtual long NextInt64(long maxValue)
		{
			if (maxValue < 0) throw new ArgumentOutOfRangeException("maxValue", "maxValue must be a non-negative value.");

			if (_mode == ModeXoshiro) return (long)NextUInt64((ulong)maxValue);
			return CompatNextInt64(0, maxValue);
		}

		/// <summary>A number from minValue up to, but not including, maxValue (minValue when both are equal).</summary>
		public virtual long NextInt64(long minValue, long maxValue)
		{
			if (minValue > maxValue) throw new ArgumentOutOfRangeException("minValue", "minValue cannot be greater than maxValue.");

			if (_mode == ModeXoshiro) return (long)NextUInt64((ulong)maxValue - (ulong)minValue) + minValue;
			return CompatNextInt64(minValue, maxValue);
		}

		/// <summary>A number from 0 up to, but not including, 1.</summary>
		public virtual float NextSingle()
		{
			switch (_mode)
			{
				case ModeXoshiro: return (NextUInt64() >> 40) * (1.0f / (1u << 24));
				case ModeSeeded: return (float)CompatSample();
				default: return (float)Sample();
			}
		}

		/// <summary>A number from 0 up to, but not including, 1.</summary>
		public virtual double NextDouble()
		{
			switch (_mode)
			{
				case ModeXoshiro: return (NextUInt64() >> 11) * (1.0 / (1ul << 53));
				case ModeSeeded: return CompatSample();
				default: return Sample();
			}
		}

		/// <summary>Fills the array with random bytes.</summary>
		public virtual void NextBytes(byte[] buffer)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");

			if (_mode == ModeXoshiro)
			{
				XoshiroNextBytes(new Span<byte>(buffer));
				return;
			}

			// like .NET, also a derived class takes these bytes from the generator itself
			for (int i = 0; i < buffer.Length; ++i) buffer[i] = (byte)InternalSample();
		}

		/// <summary>Fills the span with random bytes.</summary>
		public virtual void NextBytes(Span<byte> buffer)
		{
			switch (_mode)
			{
				case ModeXoshiro:
					XoshiroNextBytes(buffer);
					break;

				case ModeSeeded:
					for (int i = 0; i < buffer.Length; ++i) buffer[i] = (byte)InternalSample();
					break;

				default:
					for (int i = 0; i < buffer.Length; ++i) buffer[i] = (byte)Next();
					break;
			}
		}

		/// <summary>A number from 0 up to, but not including, 1. What a derived class overrides to change the distribution.</summary>
		protected virtual double Sample()
		{
			return _mode == ModeXoshiro ? (NextUInt64() >> 11) * (1.0 / (1ul << 53)) : CompatSample();
		}

		/// <summary>An array of length items, each picked at random from the choices.</summary>
		public T[] GetItems<T>(T[] choices, int length)
		{
			if (choices == null) throw new ArgumentNullException("choices");
			return GetItems(new ReadOnlySpan<T>(choices), length);
		}

		public T[] GetItems<T>(ReadOnlySpan<T> choices, int length)
		{
			if (length < 0) throw new ArgumentOutOfRangeException("length", "length must be a non-negative value.");

			T[] items = new T[length];
			GetItems(choices, new Span<T>(items));
			return items;
		}

		/// <summary>Fills the destination with items picked at random from the choices.</summary>
		public void GetItems<T>(ReadOnlySpan<T> choices, Span<T> destination)
		{
			if (choices.IsEmpty) throw new ArgumentException("Span may not be empty.", "choices");

			// With a power of two of at most 256 choices one random byte picks an item without any bias, and
			// bytes are cheaper to get than numbers. Like .NET (9 and later), only generators without a seed
			// do that: the items a seeded generator or a derived class picks stay the ones of Next(int).
			// .NET uses a buffer of 512 bytes on the stack.
			int count = choices.Length;
			if (_mode == ModeXoshiro && count <= 256 && (count & (count - 1)) == 0)
			{
				int mask = count - 1;
				byte[] bytes = new byte[destination.Length < 512 ? destination.Length : 512];
				Span<byte> randomBytes = new Span<byte>(bytes);
				while (!destination.IsEmpty)
				{
					if (destination.Length < randomBytes.Length) randomBytes = randomBytes.Slice(0, destination.Length);

					NextBytes(randomBytes);
					for (int i = 0; i < randomBytes.Length; ++i) destination[i] = choices[randomBytes[i] & mask];

					destination = destination.Slice(randomBytes.Length);
				}
				return;
			}

			for (int i = 0; i < destination.Length; ++i) destination[i] = choices[Next(count)];
		}

		/// <summary>Puts the elements in a random order.</summary>
		public void Shuffle<T>(T[] values)
		{
			if (values == null) throw new ArgumentNullException("values");
			Shuffle(new Span<T>(values));
		}

		public void Shuffle<T>(Span<T> values)
		{
			int n = values.Length;
			for (int i = 0; i < n - 1; ++i)
			{
				int j = Next(i, n);
				if (j != i)
				{
					T temp = values[i];
					values[i] = values[j];
					values[j] = temp;
				}
			}
		}

		// ---- the subtractive generator of .NET (Knuth, Numerical Recipes "ran3") ----
		// Differences are computed with unsigned numbers where they can leave the range of int: the results
		// are those of the wrapping int arithmetic of .NET, and the generated C stays defined.

		private static int[] CreateSeedArray(int seed)
		{
			int[] seedArray = new int[56];

			int subtraction = seed == int.MinValue ? int.MaxValue : (seed < 0 ? -seed : seed);
			int mj = 161803398 - subtraction;
			seedArray[55] = mj;
			int mk = 1;

			int ii = 0;
			for (int i = 1; i < 55; ++i)
			{
				if ((ii += 21) >= 55) ii -= 55;

				seedArray[ii] = mk;
				mk = (int)((uint)mj - (uint)mk);
				if (mk < 0) mk += int.MaxValue;

				mj = seedArray[ii];
			}

			for (int k = 1; k < 5; ++k)
			{
				for (int i = 1; i < 56; ++i)
				{
					int n = i + 30;
					if (n >= 55) n -= 55;

					int value = (int)((uint)seedArray[i] - (uint)seedArray[1 + n]);
					if (value < 0) value += int.MaxValue;
					seedArray[i] = value;
				}
			}

			return seedArray;
		}

		/// <summary>The next number of the generator: from 0 up to, but not including, int.MaxValue.</summary>
		private int InternalSample()
		{
			int[] seedArray = _seedArray!;

			int inext = _inext;
			if (++inext == 56) inext = 1;

			int inextp = _inextp;
			if (++inextp == 56) inextp = 1;

			int result = (int)((uint)seedArray[inext] - (uint)seedArray[inextp]);
			if (result == int.MaxValue) --result;
			if (result < 0) result += int.MaxValue;

			seedArray[inext] = result;
			_inext = inext;
			_inextp = inextp;
			return result;
		}

		private double CompatSample() => InternalSample() * (1.0 / int.MaxValue);

		/// <summary>A sample for ranges larger than int.MaxValue, built from two numbers.</summary>
		private double GetSampleForLargeRange()
		{
			int result = InternalSample();
			bool negative = InternalSample() % 2 == 0;
			if (negative) result = -result;

			double d = result;
			d += int.MaxValue - 1; // now from 0 up to 2 * int.MaxValue - 2
			d /= 2u * int.MaxValue - 1;
			return d;
		}

		/// <summary>64 bits put together from three numbers of 22, 22 and 20 bits.</summary>
		private ulong CompatNextUInt64()
		{
			if (_mode == ModeSeeded)
			{
				return (ulong)(uint)(int)(CompatSample() * (1 << 22)) |
					((ulong)(uint)(int)(CompatSample() * (1 << 22)) << 22) |
					((ulong)(uint)(int)(CompatSample() * (1 << 20)) << 44);
			}

			// the operands of | are evaluated from left to right, which is the order .NET draws the numbers in
			return (ulong)(uint)Next(1 << 22) |
				((ulong)(uint)Next(1 << 22) << 22) |
				((ulong)(uint)Next(1 << 20) << 44);
		}

		private long CompatNextInt64(long minValue, long maxValue)
		{
			ulong exclusiveRange = (ulong)maxValue - (ulong)minValue;
			if (exclusiveRange > 1)
			{
				// numbers of as many bits as the range needs, until one is inside the range
				int bits = Log2Ceiling(exclusiveRange);
				while (true)
				{
					ulong result = CompatNextUInt64() >> (64 - bits);
					if (result < exclusiveRange) return (long)result + minValue;
				}
			}

			return minValue;
		}

		private static int Log2Ceiling(ulong value)
		{
			int log = 0;
			ulong rest = value;
			while ((rest >>= 1) != 0) ++log;

			// rounded up unless the value is a power of two
			if ((value & (value - 1)) != 0) ++log;
			return log;
		}

		// ---- xoshiro256** (Blackman and Vigna), the generator of .NET for instances without a seed ----

		private void InitializeXoshiro()
		{
			do
			{
				_s0 = NextSeed();
				_s1 = NextSeed();
				_s2 = NextSeed();
				_s3 = NextSeed();
			}
			while ((_s0 | _s1 | _s2 | _s3) == 0); // the one state the generator cannot leave
		}

		/// <summary>
		/// A number to seed a generator with: the clock and a counter, so that generators created at the same
		/// time are still different, mixed with the finalizer of splitmix64.
		/// </summary>
		private static ulong NextSeed()
		{
			ulong z = (ulong)RuntimeNative.TimeTicks() + (ulong)Interlocked.Increment(ref s_seedCounter) * 0x9E3779B97F4A7C15UL;
			z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
			z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
			return z ^ (z >> 31);
		}

		private ulong NextUInt64()
		{
			ulong s0 = _s0, s1 = _s1, s2 = _s2, s3 = _s3;

			ulong result = RotateLeft(s1 * 5, 7) * 9;
			ulong t = s1 << 17;

			s2 ^= s0;
			s3 ^= s1;
			s1 ^= s2;
			s0 ^= s3;

			s2 ^= t;
			s3 = RotateLeft(s3, 45);

			_s0 = s0;
			_s1 = s1;
			_s2 = s2;
			_s3 = s3;
			return result;
		}

		private static ulong RotateLeft(ulong value, int offset) => (value << offset) | (value >> (64 - offset));

		private uint NextUInt32() => (uint)(NextUInt64() >> 32);

		/// <summary>A number below maxValue without bias (Lemire: "Fast Random Integer Generation in an Interval").</summary>
		private uint NextUInt32(uint maxValue)
		{
			ulong randomProduct = (ulong)maxValue * NextUInt32();
			uint lowPart = (uint)randomProduct;

			if (lowPart < maxValue)
			{
				uint remainder = (0u - maxValue) % maxValue;
				while (lowPart < remainder)
				{
					randomProduct = (ulong)maxValue * NextUInt32();
					lowPart = (uint)randomProduct;
				}
			}

			return (uint)(randomProduct >> 32);
		}

		private ulong NextUInt64(ulong maxValue)
		{
			ulong randomProduct = BigMul(maxValue, NextUInt64(), out ulong lowPart);

			if (lowPart < maxValue)
			{
				ulong remainder = (0ul - maxValue) % maxValue;
				while (lowPart < remainder)
				{
					randomProduct = BigMul(maxValue, NextUInt64(), out lowPart);
				}
			}

			return randomProduct;
		}

		/// <summary>The upper 64 bits of the product of two 64 bit numbers; the lower 64 bits in low.</summary>
		private static ulong BigMul(ulong a, ulong b, out ulong low)
		{
			ulong al = (uint)a;
			ulong ah = a >> 32;
			ulong bl = (uint)b;
			ulong bh = b >> 32;

			ulong mull = al * bl;
			ulong t = ah * bl + (mull >> 32);
			ulong tl = al * bh + (uint)t;

			low = a * b;
			return ah * bh + (t >> 32) + (tl >> 32);
		}

		private void XoshiroNextBytes(Span<byte> buffer)
		{
			int i = 0;
			while (buffer.Length - i >= 8)
			{
				ulong next = NextUInt64();
				for (int shift = 0; shift < 64; shift += 8) buffer[i++] = (byte)(next >> shift);
			}

			if (i < buffer.Length)
			{
				ulong next = NextUInt64();
				for (; i < buffer.Length; ++i)
				{
					buffer[i] = (byte)next;
					next >>= 8;
				}
			}
		}

		/// <summary>
		/// The generator behind <see cref="Shared"/>: an xoshiro generator whose methods only let one thread in at
		/// a time. There is no lock statement yet, so the lock is a spin lock built on Interlocked; it is held for
		/// the few instructions of one number (or for one whole buffer of bytes).
		/// </summary>
		private sealed class SharedRandom : Random
		{
			private int _lock;

			internal SharedRandom() : base(ModeXoshiro, true) { }

			private void Lock()
			{
				while (Interlocked.CompareExchange(ref _lock, 1, 0) != 0) RuntimeNative.TimeYield();
			}

			private void Unlock() => Interlocked.Exchange(ref _lock, 0);

			public override int Next()
			{
				Lock();
				try { return base.Next(); }
				finally { Unlock(); }
			}

			public override int Next(int maxValue)
			{
				Lock();
				try { return base.Next(maxValue); }
				finally { Unlock(); }
			}

			public override int Next(int minValue, int maxValue)
			{
				Lock();
				try { return base.Next(minValue, maxValue); }
				finally { Unlock(); }
			}

			public override long NextInt64()
			{
				Lock();
				try { return base.NextInt64(); }
				finally { Unlock(); }
			}

			public override long NextInt64(long maxValue)
			{
				Lock();
				try { return base.NextInt64(maxValue); }
				finally { Unlock(); }
			}

			public override long NextInt64(long minValue, long maxValue)
			{
				Lock();
				try { return base.NextInt64(minValue, maxValue); }
				finally { Unlock(); }
			}

			public override float NextSingle()
			{
				Lock();
				try { return base.NextSingle(); }
				finally { Unlock(); }
			}

			public override double NextDouble()
			{
				Lock();
				try { return base.NextDouble(); }
				finally { Unlock(); }
			}

			public override void NextBytes(byte[] buffer)
			{
				Lock();
				try { base.NextBytes(buffer); }
				finally { Unlock(); }
			}

			public override void NextBytes(Span<byte> buffer)
			{
				Lock();
				try { base.NextBytes(buffer); }
				finally { Unlock(); }
			}

			protected override double Sample()
			{
				Lock();
				try { return base.Sample(); }
				finally { Unlock(); }
			}
		}
	}
}
