using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

#pragma warning disable CS8500 // pointers to generic types: the vectors only hold primitive values
#nullable disable // the generic helpers box numbers, which are never null

// The methods of Vector64, Vector128, Vector256, Vector512 and Vector<T> that are written with other methods of those
// classes (VectorN.Extended.cs of the core library): what kind of number an element is, searching, the forms of minimum
// and maximum, saturating arithmetic, functions, sequences, and the methods that move elements or change their size.
//
// Plain code computes every result element by element (Plain.cs), and the method of every vector type has to agree, for
// every element type. What is printed is a number made of the plain results, so the expected output is the same for every
// SIMD level, and a difference between a method and the plain code is a line with MISMATCH and counts in the exit code.
//
// The program is a plain .NET program too: under .NET 11 the plain code is compared with the methods of .NET itself, and
// its output is the expected output line for line. That is how the plain code was checked. Where IL2X computes a result
// in another way than .NET (the functions, degrees, Lerp, the hypotenuse, a geometric sequence of floating point
// numbers), the two are only held to be near each other, and nothing of the result is printed.
internal static partial class Program
{
	private static int failures;

	// 64 numbers of every element type, enough for a vector of 512 bits of bytes: the special ones first
	private static readonly sbyte[] sbytes = new sbyte[64], sbytesOther = new sbyte[64];
	private static readonly byte[] bytes = new byte[64], bytesOther = new byte[64];
	private static readonly short[] shorts = new short[64], shortsOther = new short[64];
	private static readonly ushort[] ushorts = new ushort[64], ushortsOther = new ushort[64];
	private static readonly int[] ints = new int[64], intsOther = new int[64];
	private static readonly uint[] uints = new uint[64], uintsOther = new uint[64];
	private static readonly long[] longs = new long[64], longsOther = new long[64];
	private static readonly ulong[] ulongs = new ulong[64], ulongsOther = new ulong[64];
	private static readonly float[] floats = new float[64], floatsOther = new float[64], floatsThird = new float[64], floatsTame = new float[64];
	private static readonly double[] doubles = new double[64], doublesOther = new double[64], doublesThird = new double[64], doublesTame = new double[64];

	private static uint seed = 12345;

	private static uint Next()
	{
		seed = seed * 1664525 + 1013904223;
		return seed >> 8;
	}

	private static void Fill()
	{
		long[] special = { 0, 1, -1, 2, -2, 3, 127, -128, 128, 255, 256, 32767, -32768, 32768, 65535, 65536, int.MaxValue, int.MinValue, 2147483648, 4294967295, long.MaxValue, long.MinValue, 100, -100 };
		for (int i = 0; i < 64; i++)
		{
			long value = i < special.Length ? special[i] : (long)Next() * Next() * ((Next() & 1) == 0 ? 1 : -1) >> (int)(Next() % 40);
			sbytes[i] = (sbyte)value;
			bytes[i] = (byte)value;
			shorts[i] = (short)value;
			ushorts[i] = (ushort)value;
			ints[i] = (int)value;
			uints[i] = (uint)value;
			longs[i] = value;
			ulongs[i] = (ulong)value;
		}

		float[] specialFloats =
		{
			0f, -0f, 1f, -1f, 0.5f, -0.5f, 1.5f, -1.5f, 2f, -2f, 2.5f, -2.5f, 3f, -3f, float.NaN, BitConverter.Int32BitsToSingle(0x7FC00000),
			float.PositiveInfinity, float.NegativeInfinity, float.Epsilon, -float.Epsilon, 1e-40f, -1e-40f, 1.17549435E-38f, float.MaxValue, float.MinValue,
			16777216f, 8388609f, 0.49999997f, -0.49999997f, 0.99999994f, 2147483648f, -2147483648f, 4294967296f, 1e30f, -1e30f, 65535.5f,
		};
		double[] specialDoubles =
		{
			0.0, -0.0, 1.0, -1.0, 0.5, -0.5, 1.5, -1.5, 2.0, -2.0, 2.5, -2.5, 3.0, -3.0, double.NaN, BitConverter.Int64BitsToDouble(0x7FF8000000000000),
			double.PositiveInfinity, double.NegativeInfinity, double.Epsilon, -double.Epsilon, 1e-310, -1e-310, 2.2250738585072014E-308, double.MaxValue, double.MinValue,
			9007199254740992.0, 4503599627370497.0, 0.49999999999999994, -0.49999999999999994, 0.9999999999999999, 9223372036854775808.0, -9223372036854775808.0, 18446744073709551616.0, 1e300, -1e300, 65535.5,
		};
		for (int i = 0; i < 64; i++)
		{
			// eighths between -125 and 125: integers, halves and fractions
			float number = ((int)(Next() % 2001) - 1000) / 8f;
			floats[i] = i < specialFloats.Length ? specialFloats[i] : number;
			doubles[i] = i < specialDoubles.Length ? specialDoubles[i] : number;
			floatsThird[i] = ((int)(Next() % 2001) - 1000) / 64f;
			doublesThird[i] = floatsThird[i];

			// numbers the functions of every C library agree on up to the last bits
			floatsTame[i] = ((int)(Next() % 2001) - 1000) / 512f;
			doublesTame[i] = floatsTame[i];
		}
		floatsTame[0] = 0f;
		doublesTame[0] = 0.0;

		// the other operand: the same number, its negative, or another number of the list
		for (int i = 0; i < 64; i++)
		{
			int other = (i * 7 + 3) % 64;
			sbytesOther[i] = i % 4 == 0 ? sbytes[i] : i % 4 == 1 ? (sbyte)-sbytes[i] : sbytes[other];
			bytesOther[i] = i % 4 == 0 ? bytes[i] : bytes[other];
			shortsOther[i] = i % 4 == 0 ? shorts[i] : i % 4 == 1 ? (short)-shorts[i] : shorts[other];
			ushortsOther[i] = i % 4 == 0 ? ushorts[i] : ushorts[other];
			intsOther[i] = i % 4 == 0 ? ints[i] : i % 4 == 1 ? -ints[i] : ints[other];
			uintsOther[i] = i % 4 == 0 ? uints[i] : uints[other];
			longsOther[i] = i % 4 == 0 ? longs[i] : i % 4 == 1 ? -longs[i] : longs[other];
			ulongsOther[i] = i % 4 == 0 ? ulongs[i] : ulongs[other];
			floatsOther[i] = i % 4 == 0 ? floats[i] : i % 4 == 1 ? -floats[i] : floats[other];
			doublesOther[i] = i % 4 == 0 ? doubles[i] : i % 4 == 1 ? -doubles[i] : doubles[other];
		}
	}

	// ---- what the checks are written with ----

	private static void Fail(string name)
	{
		failures++;
		if (failures <= 200) Console.WriteLine("MISMATCH " + name);
	}

	/// <summary>The bits of a number of any element type.</summary>
	private static long Bits<T>(T value)
	{
		if (typeof(T) == typeof(sbyte)) return (sbyte)(object)value;
		if (typeof(T) == typeof(byte)) return (byte)(object)value;
		if (typeof(T) == typeof(short)) return (short)(object)value;
		if (typeof(T) == typeof(ushort)) return (ushort)(object)value;
		if (typeof(T) == typeof(int)) return (int)(object)value;
		if (typeof(T) == typeof(uint)) return (uint)(object)value;
		if (typeof(T) == typeof(long)) return (long)(object)value;
		if (typeof(T) == typeof(ulong)) return (long)(ulong)(object)value;
		if (typeof(T) == typeof(float)) return BitConverter.SingleToInt32Bits((float)(object)value);
		if (typeof(T) == typeof(double)) return BitConverter.DoubleToInt64Bits((double)(object)value);
		throw new NotSupportedException();
	}

	/// <summary>A number of any element type from its bits.</summary>
	private static T FromBits<T>(long bits)
	{
		if (typeof(T) == typeof(sbyte)) return (T)(object)(sbyte)bits;
		if (typeof(T) == typeof(byte)) return (T)(object)(byte)bits;
		if (typeof(T) == typeof(short)) return (T)(object)(short)bits;
		if (typeof(T) == typeof(ushort)) return (T)(object)(ushort)bits;
		if (typeof(T) == typeof(int)) return (T)(object)(int)bits;
		if (typeof(T) == typeof(uint)) return (T)(object)(uint)bits;
		if (typeof(T) == typeof(long)) return (T)(object)bits;
		if (typeof(T) == typeof(ulong)) return (T)(object)(ulong)bits;
		if (typeof(T) == typeof(float)) return (T)(object)BitConverter.Int32BitsToSingle((int)bits);
		if (typeof(T) == typeof(double)) return (T)(object)BitConverter.Int64BitsToDouble(bits);
		throw new NotSupportedException();
	}

	/// <summary>The two numbers are equal as a comparison of vectors sees them: NaN equals nothing, and -0 equals +0.</summary>
	private static bool AreEqual<T>(T left, T right)
	{
		if (typeof(T) == typeof(float)) return (float)(object)left == (float)(object)right;
		if (typeof(T) == typeof(double)) return (double)(object)left == (double)(object)right;
		return Bits(left) == Bits(right);
	}

	/// <summary>The same bits, or two floating point numbers that are a few of the smallest steps apart: for results .NET and IL2X compute in different ways.</summary>
	private static bool Near<T>(T got, T expected)
	{
		long gotBits = Bits(got), expectedBits = Bits(expected);
		if (gotBits == expectedBits) return true;
		if (typeof(T) == typeof(float))
		{
			float a = (float)(object)got, b = (float)(object)expected;
			if (float.IsNaN(a) || float.IsNaN(b)) return float.IsNaN(a) && float.IsNaN(b);
			return (gotBits < 0) == (expectedBits < 0) ? Math.Abs(gotBits - expectedBits) <= 4 : Math.Abs(a - b) <= 1e-37f;
		}
		if (typeof(T) == typeof(double))
		{
			double a = (double)(object)got, b = (double)(object)expected;
			if (double.IsNaN(a) || double.IsNaN(b)) return double.IsNaN(a) && double.IsNaN(b);
			return (gotBits < 0) == (expectedBits < 0) ? Math.Abs(gotBits - expectedBits) <= 4 : Math.Abs(a - b) <= 1e-300;
		}
		return false;
	}

	// how a result is compared with the plain one
	private const int Bitwise = 0;	// the same bits
	private const int Number = 1;	// the same bits, or both not a number: which NaN an operation gives is left to the processor
	private const int Close = 2;	// near each other

	private static bool IsNaN<T>(T value)
	{
		if (typeof(T) == typeof(float)) return float.IsNaN((float)(object)value);
		if (typeof(T) == typeof(double)) return double.IsNaN((double)(object)value);
		return false;
	}

	private static bool Same<T>(T got, T expected, int how)
	{
		if (how == Close) return Near(got, expected);
		if (Bits(got) == Bits(expected)) return true;
		return how == Number && IsNaN(got) && IsNaN(expected);
	}

	private static T[] Each<T>(T[] values, Func<T, T> plain)
	{
		T[] result = new T[values.Length];
		for (int i = 0; i < values.Length; i++) result[i] = plain(values[i]);
		return result;
	}

	private static T[] Each<T>(T[] left, T[] right, Func<T, T, T> plain)
	{
		T[] result = new T[left.Length];
		for (int i = 0; i < left.Length; i++) result[i] = plain(left[i], right[i]);
		return result;
	}

	private static T[] Each<T>(T[] first, T[] second, T[] third, Func<T, T, T, T> plain)
	{
		T[] result = new T[first.Length];
		for (int i = 0; i < first.Length; i++) result[i] = plain(first[i], second[i], third[i]);
		return result;
	}

	/// <summary>The result of a test of every element: all bits set where it holds.</summary>
	private static T[] Where<T>(T[] values, Func<T, bool> plain)
	{
		T[] result = new T[values.Length];
		for (int i = 0; i < values.Length; i++) result[i] = FromBits<T>(plain(values[i]) ? -1 : 0);
		return result;
	}

	private static TTo[] Convert<TFrom, TTo>(TFrom[] values, Func<TFrom, TTo> plain)
	{
		TTo[] result = new TTo[values.Length];
		for (int i = 0; i < values.Length; i++) result[i] = plain(values[i]);
		return result;
	}

	/// <summary>Prints a number made of all the plain results of a method, which is the same in every build.</summary>
	private static void Print<T>(string name, T[] expected)
	{
		ulong sum = 14695981039346656037;
		for (int i = 0; i < expected.Length; i++)
		{
			// every NaN counts as the same number: which one an operation gives is left to the processor
			ulong bits = IsNaN(expected[i]) ? 0x7FF8000000000000 : (ulong)Bits(expected[i]);
			sum = (sum ^ bits) * 1099511628211;
		}
		Console.WriteLine(name + ": " + sum.ToString("X16"));
	}

	private static int Main()
	{
		Fill();
		CheckKinds();
		CheckSearches();
		CheckNumbers();
		CheckArithmetic();
		CheckFunctions();
		CheckOrder();
		CheckSizes();
		CheckSequences();
		CheckRest();
		Console.WriteLine(failures == 0 ? "all methods agree with the plain code" : failures.ToString() + " results differ from the plain code");
		return failures > 100 ? 100 : failures;
	}
}
