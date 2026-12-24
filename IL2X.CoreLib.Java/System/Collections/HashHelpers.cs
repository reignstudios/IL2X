namespace System.Collections
{
	/// <summary>
	/// Sizes of hash tables: the same prime numbers .NET uses, so capacities grow in the same steps.
	/// </summary>
	internal static class HashHelpers
	{
		/// <summary>The largest prime that fits an array.</summary>
		internal const int MaxPrimeArrayLength = 0x7FFFFFC3;

		private const int HashPrime = 101;

		private static readonly int[] s_primes =
		{
			3, 7, 11, 17, 23, 29, 37, 47, 59, 71, 89, 107, 131, 163, 197, 239, 293, 353, 431, 521, 631, 761, 919,
			1103, 1327, 1597, 1931, 2333, 2801, 3371, 4049, 4861, 5839, 7013, 8419, 10103, 12143, 14591,
			17519, 21023, 25229, 30293, 36353, 43627, 52361, 62851, 75431, 90523, 108631, 130363, 156437,
			187751, 225307, 270371, 324449, 389357, 467237, 560689, 672827, 807403, 968897, 1162687, 1395263,
			1674319, 2009191, 2411033, 2893249, 3471899, 4166287, 4999559, 5999471, 7199369
		};

		internal static bool IsPrime(int candidate)
		{
			if ((candidate & 1) == 0) return candidate == 2;

			for (int divisor = 3; (long)divisor * divisor <= candidate; divisor += 2)
			{
				if (candidate % divisor == 0) return false;
			}
			return true;
		}

		/// <summary>The smallest prime of the table that is not smaller than min; beyond the table the next suitable prime.</summary>
		internal static int GetPrime(int min)
		{
			if (min < 0) throw new ArgumentException("Hashtable's capacity overflowed and went negative. Check load factor, capacity and the current size of the table.");

			int[] primes = s_primes;
			for (int i = 0; i < primes.Length; ++i)
			{
				if (primes[i] >= min) return primes[i];
			}

			for (int candidate = min | 1; candidate < int.MaxValue; candidate += 2)
			{
				if (IsPrime(candidate) && (candidate - 1) % HashPrime != 0) return candidate;
			}
			return min;
		}

		/// <summary>The size to grow a table of the given size to.</summary>
		internal static int ExpandPrime(int oldSize)
		{
			int newSize = 2 * oldSize;

			// lets tables grow to the largest possible size before the capacity overflows
			if ((uint)newSize > MaxPrimeArrayLength && MaxPrimeArrayLength > oldSize) return MaxPrimeArrayLength;
			return GetPrime(newSize);
		}
	}
}
