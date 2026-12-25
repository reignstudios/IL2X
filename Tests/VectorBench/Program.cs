using System;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

// What the vector types cost: loops written with Vector128 and Vector<T> the way a program writes them, each
// checked against the same loop written element by element and then timed. The times go to the output, in
// picoseconds for one element; the test run does not compare them (there is no ExpectedOutput.txt). A loop
// whose result differs from its plain form is named, and the program ends with exit code 1.
//
// The program is also the measure of a SIMD level: publish it with --simd-level <level>, and once more with
// --simd-vector vector128=software added, to see what the instructions of the level are worth.
internal static class Program
{
	private const int Count = 4096;

	private static readonly float[] floats = new float[Count];
	private static readonly float[] otherFloats = new float[Count];
	private static readonly int[] ints = new int[Count];
	private static readonly int[] otherInts = new int[Count];
	private static readonly int[] intResults = new int[Count];
	private static readonly byte[] bytes = new byte[Count];

	private static int failures;

	// ---- the loops, each with its plain form ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumFloats(int seed)
	{
		Vector128<float> sum = Vector128.Create((float)seed);
		for (int i = 0; i < Count; i += 4) sum += Vector128.Create(floats, i);
		return (long)Vector128.Sum(sum);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumFloatsPlain(int seed)
	{
		// every value is a small whole number, so the order of the additions does not matter
		float sum = 4 * seed;
		for (int i = 0; i < Count; i++) sum += floats[i];
		return (long)sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Dot(int seed)
	{
		Vector128<float> sum = Vector128.Create((float)seed);
		for (int i = 0; i < Count; i += 4) sum += Vector128.Create(floats, i) * Vector128.Create(otherFloats, i);
		return (long)Vector128.Sum(sum);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long DotPlain(int seed)
	{
		float sum = 4 * seed;
		for (int i = 0; i < Count; i++) sum += floats[i] * otherFloats[i];
		return (long)sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long AddInts(int seed)
	{
		Vector128<int> offset = Vector128.Create(seed);
		for (int i = 0; i < Count; i += 4) (Vector128.Create(ints, i) + Vector128.Create(otherInts, i) + offset).CopyTo(intResults, i);
		return (long)intResults[seed & (Count - 1)] + intResults[Count - 1];
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long AddIntsPlain(int seed)
	{
		for (int i = 0; i < Count; i++) intResults[i] = ints[i] + otherInts[i] + seed;
		return (long)intResults[seed & (Count - 1)] + intResults[Count - 1];
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MinMax(int seed)
	{
		Vector128<float> min = Vector128.Create((float)seed);
		Vector128<float> max = min;
		for (int i = 0; i < Count; i += 4)
		{
			Vector128<float> values = Vector128.Create(otherFloats, i);
			min = Vector128.Min(min, values);
			max = Vector128.Max(max, values);
		}
		float low = MathF.Min(MathF.Min(min.GetElement(0), min.GetElement(1)), MathF.Min(min.GetElement(2), min.GetElement(3)));
		float high = MathF.Max(MathF.Max(max.GetElement(0), max.GetElement(1)), MathF.Max(max.GetElement(2), max.GetElement(3)));
		return (long)low * 1000 + (long)high;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MinMaxPlain(int seed)
	{
		float low = seed;
		float high = seed;
		for (int i = 0; i < Count; i++)
		{
			low = MathF.Min(low, otherFloats[i]);
			high = MathF.Max(high, otherFloats[i]);
		}
		return (long)low * 1000 + (long)high;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long CountAbove(int seed)
	{
		Vector128<byte> threshold = Vector128.Create((byte)(100 + (seed & 63)));
		Vector128<byte> zero = Vector128<byte>.Zero;
		int above = 0;
		for (int i = 0; i < Count; i += 16) above += Vector128.Sum(zero - Vector128.GreaterThan(Vector128.Create(bytes, i), threshold));
		return above;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long CountAbovePlain(int seed)
	{
		int threshold = 100 + (seed & 63);
		int above = 0;
		for (int i = 0; i < Count; i++)
		{
			if (bytes[i] > threshold) above++;
		}
		return above;
	}

	/// <summary>The index of the one byte with the value 255, which is among the last 16 bytes.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FindByte(int seed)
	{
		int place = Count - 1 - (seed & 15);
		byte before = bytes[place];
		bytes[place] = 255;
		Vector128<byte> wanted = Vector128.Create((byte)255);
		long found = -1;
		for (int i = 0; i < Count; i += 16)
		{
			uint matches = Vector128.Equals(Vector128.Create(bytes, i), wanted).ExtractMostSignificantBits();
			if (matches != 0)
			{
				found = i + BitOperations.TrailingZeroCount(matches);
				break;
			}
		}
		bytes[place] = before;
		return found;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FindBytePlain(int seed)
	{
		int place = Count - 1 - (seed & 15);
		byte before = bytes[place];
		bytes[place] = 255;
		long found = -1;
		for (int i = 0; i < Count; i++)
		{
			if (bytes[i] == 255)
			{
				found = i;
				break;
			}
		}
		bytes[place] = before;
		return found;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ToInts(int seed)
	{
		Vector128<float> factor = Vector128.Create(1.5f);
		Vector128<int> sum = Vector128.Create(seed);
		for (int i = 0; i < Count; i += 4) sum += Vector128.ConvertToInt32(Vector128.Create(otherFloats, i) * factor);
		return Vector128.Sum(sum);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ToIntsPlain(int seed)
	{
		int sum = 4 * seed;
		for (int i = 0; i < Count; i++) sum += (int)(otherFloats[i] * 1.5f);
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Mix(int seed)
	{
		Vector128<int> hash = Vector128.Create(seed);
		for (int i = 0; i < Count; i += 4) hash = ((hash << 5) ^ (hash >>> 3)) + Vector128.Create(ints, i);
		return Vector128.Sum(hash);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MixPlain(int seed)
	{
		// four values side by side, as the elements of the vector are
		uint h0 = (uint)seed, h1 = (uint)seed, h2 = (uint)seed, h3 = (uint)seed;
		for (int i = 0; i < Count; i += 4)
		{
			h0 = ((h0 << 5) ^ (h0 >> 3)) + (uint)ints[i];
			h1 = ((h1 << 5) ^ (h1 >> 3)) + (uint)ints[i + 1];
			h2 = ((h2 << 5) ^ (h2 >> 3)) + (uint)ints[i + 2];
			h3 = ((h3 << 5) ^ (h3 >> 3)) + (uint)ints[i + 3];
		}
		return (int)(h0 + h1 + h2 + h3);
	}

	/// <summary>Vector&lt;T&gt;, whose size the SIMD level decides.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumInts(int seed)
	{
		Vector<int> sum = new Vector<int>(seed);
		int width = Vector<int>.Count;
		for (int i = 0; i < Count; i += width) sum += new Vector<int>(ints, i);
		return Vector.Sum(sum) - (long)(width - 4) * seed;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumIntsPlain(int seed)
	{
		int sum = 4 * seed;
		for (int i = 0; i < Count; i++) sum += ints[i];
		return sum;
	}

	// ---- checking and timing ----

	private static void Run(string name, Func<int, long> vector, Func<int, long> plain)
	{
		for (int seed = 1; seed <= 40; seed += 13)
		{
			long expected = plain(seed);
			long actual = vector(seed);
			if (actual == expected) continue;
			Console.WriteLine("DIFFERENT " + name + " with " + seed.ToString() + ": " + actual.ToString() + ", the plain loop gives " + expected.ToString());
			failures++;
			return;
		}

		// A round calls the loop often enough to take 20 milliseconds: a shorter one measures the clock and a
		// processor that has not reached its speed yet. The best of five rounds counts.
		int repeats = 64;
		long sink = 0;
		long needed = Stopwatch.Frequency / 50;
		while (true)
		{
			var watch = Stopwatch.StartNew();
			for (int repeat = 0; repeat < repeats; repeat++) sink += vector(repeat);
			watch.Stop();
			if (watch.ElapsedTicks >= needed || repeats >= 1 << 24) break;
			repeats *= 4;
		}

		long best = long.MaxValue;
		for (int round = 0; round < 5; round++)
		{
			var watch = Stopwatch.StartNew();
			for (int repeat = 0; repeat < repeats; repeat++) sink += vector(repeat);
			watch.Stop();
			long ticks = watch.ElapsedTicks;
			if (ticks < best) best = ticks;
		}

		double seconds = (double)best / Stopwatch.Frequency;
		long picoseconds = (long)(seconds * 1e12 / ((double)repeats * Count));
		Console.WriteLine(name + ": " + picoseconds.ToString() + " ps per element" + (sink == long.MinValue ? "." : ""));
	}

	private static int Main()
	{
		uint state = 12345;
		for (int i = 0; i < Count; i++)
		{
			state = state * 1664525 + 1013904223;
			floats[i] = (state >> 8) & 15;
			otherFloats[i] = ((state >> 12) & 15) + 1;
			ints[i] = (int)(state >> 4);
			otherInts[i] = (int)(state >> 9) & 0xFFFF;
			bytes[i] = (byte)((state >> 16) % 200);
		}

		Console.WriteLine("Vector128 accelerated: " + (Vector128.IsHardwareAccelerated ? "yes" : "no") + ", Vector<int>.Count " + Vector<int>.Count.ToString());
		Run("sum of floats", SumFloats, SumFloatsPlain);
		Run("dot product", Dot, DotPlain);
		Run("add ints into an array", AddInts, AddIntsPlain);
		Run("min and max of floats", MinMax, MinMaxPlain);
		Run("count bytes above", CountAbove, CountAbovePlain);
		Run("find a byte", FindByte, FindBytePlain);
		Run("floats to ints", ToInts, ToIntsPlain);
		Run("shift and xor", Mix, MixPlain);
		Run("sum of ints, Vector<T>", SumInts, SumIntsPlain);
		return failures == 0 ? 0 : 1;
	}
}
