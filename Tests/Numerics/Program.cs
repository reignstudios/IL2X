using System;
using System.Numerics;
using System.Runtime.Intrinsics;

#pragma warning disable CS1718 // comparisons of a value with itself are what is tested

// System.Numerics (Vector2, Vector3, Vector4, Quaternion, Plane, Matrix3x2, Matrix4x4, BitOperations), their
// conversions, and what Math and MathF have beyond the functions of C.
//
// The expected output is the output of this program on .NET (x64 with FMA). Results of additions, products,
// divisions, square roots and fused multiply-adds are printed with all their bits: IL2X computes them in the
// order .NET does, in every SIMD level. Results of functions like the sine, which are up to the C library,
// and of the estimates of reciprocals are printed rounded to four decimals. Hash codes differ between .NET and
// IL2X (and between runs of .NET), so only their equality is printed. The sign and the payload of a NaN are not
// printed either: all NaN are printed as 7FC00000.
internal static unsafe class Program
{
	// ---- output ----

	private static uint Raw(float value) => (uint)BitConverter.SingleToInt32Bits(value);

	private static uint Bits(float value) => float.IsNaN(value) ? 0x7FC00000u : Raw(value);

	private static ulong Bits(double value) => double.IsNaN(value) ? 0x7FF8000000000000ul : (ulong)BitConverter.DoubleToInt64Bits(value);

	private static void Hex(uint value)
	{
		for (int shift = 28; shift >= 0; shift -= 4) Console.Write("0123456789ABCDEF"[(int)((value >> shift) & 15)]);
	}

	private static void Hex(ulong value)
	{
		Hex((uint)(value >> 32));
		Hex((uint)value);
	}

	private static void Label(string label)
	{
		Console.Write(label);
		Console.Write(" = ");
	}

	private static void P(string label, bool value)
	{
		Label(label);
		Console.WriteLine(value);
	}

	private static void P(string label, int value)
	{
		Label(label);
		Console.WriteLine(value);
	}

	private static void P(string label, uint value)
	{
		Label(label);
		Console.WriteLine(value);
	}

	private static void P(string label, long value)
	{
		Label(label);
		Console.WriteLine(value);
	}

	private static void P(string label, ulong value)
	{
		Label(label);
		Console.WriteLine(value);
	}

	private static void P(string label, string value)
	{
		Label(label);
		Console.WriteLine(value);
	}

	private static void P(string label, float value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(" [");
		Hex(Bits(value));
		Console.WriteLine("]");
	}

	private static void P(string label, double value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(" [");
		Hex(Bits(value));
		Console.WriteLine("]");
	}

	private static void HexList(float* values, int count, bool raw)
	{
		Console.Write("[");
		for (int i = 0; i < count; i++)
		{
			if (i != 0) Console.Write(' ');
			Hex(raw ? Raw(values[i]) : Bits(values[i]));
		}
		Console.WriteLine("]");
	}

	private static void P(string label, Vector2 value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(' ');
		HexList((float*)&value, 2, false);
	}

	private static void P(string label, Vector3 value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(' ');
		HexList((float*)&value, 3, false);
	}

	private static void P(string label, Vector4 value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(' ');
		HexList((float*)&value, 4, false);
	}

	private static void P(string label, Quaternion value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(' ');
		HexList((float*)&value, 4, false);
	}

	private static void P(string label, Plane value)
	{
		Label(label);
		Console.Write(value.ToString());
		Console.Write(' ');
		HexList((float*)&value, 4, false);
	}

	private static void P(string label, Matrix3x2 value)
	{
		Label(label);
		HexList((float*)&value, 6, false);
	}

	private static void P(string label, Matrix4x4 value)
	{
		Label(label);
		HexList((float*)&value, 16, false);
	}

	private static void P(string label, Vector128<float> value)
	{
		Label(label);
		HexList((float*)&value, 4, false);
	}

	// masks: the bits as they are

	private static void M(string label, Vector2 value)
	{
		Label(label);
		HexList((float*)&value, 2, true);
	}

	private static void M(string label, Vector3 value)
	{
		Label(label);
		HexList((float*)&value, 3, true);
	}

	private static void M(string label, Vector4 value)
	{
		Label(label);
		HexList((float*)&value, 4, true);
	}

	// results that are up to the C library: rounded to four decimals

	private static void RoundedList(float* values, int count)
	{
		for (int i = 0; i < count; i++)
		{
			if (i != 0) Console.Write(' ');
			Console.Write((long)MathF.Round(values[i] * 10000f));
		}
		Console.WriteLine();
	}

	private static void A(string label, float value)
	{
		Label(label);
		RoundedList(&value, 1);
	}

	private static void A(string label, double value)
	{
		Label(label);
		Console.WriteLine((long)Math.Round(value * 100000000.0));
	}

	private static void A(string label, Vector2 value)
	{
		Label(label);
		RoundedList((float*)&value, 2);
	}

	private static void A(string label, Vector3 value)
	{
		Label(label);
		RoundedList((float*)&value, 3);
	}

	private static void A(string label, Vector4 value)
	{
		Label(label);
		RoundedList((float*)&value, 4);
	}

	private static void A(string label, Quaternion value)
	{
		Label(label);
		RoundedList((float*)&value, 4);
	}

	private static void A(string label, Matrix3x2 value)
	{
		Label(label);
		RoundedList((float*)&value, 6);
	}

	private static void A(string label, Matrix4x4 value)
	{
		Label(label);
		RoundedList((float*)&value, 16);
	}

	// ---- random values and checksums ----

	private static uint seed;
	private static uint checksum;

	private static uint Next()
	{
		seed = (seed * 1664525u) + 1013904223u;
		return seed;
	}

	/// <summary>A value between -64 and 64 with 23 random bits.</summary>
	private static float NextFloat() => ((int)(Next() >> 9) - (1 << 22)) * (1f / 65536f);

	/// <summary>A value with random bits and an exponent of at most the range away from the one of 1.</summary>
	private static float NextFloatBits(uint range)
	{
		uint bits = Next();
		uint exponent = (127 - range) + ((Next() >> 8) % ((2 * range) + 1));
		return BitConverter.Int32BitsToSingle((int)((bits & 0x807FFFFFu) | (exponent << 23)));
	}

	/// <summary>A value with random bits and an exponent of at most the range away from the one of 1.</summary>
	private static double NextDoubleBits(uint range)
	{
		ulong high = Next();
		ulong low = Next();
		ulong exponent = (1023 - range) + ((Next() >> 8) % ((2 * range) + 1));
		return BitConverter.Int64BitsToDouble((long)((((high << 32) | low) & 0x800FFFFFFFFFFFFFul) | (exponent << 52)));
	}

	private static Vector2 NextVector2()
	{
		float x = NextFloat();
		float y = NextFloat();
		return new Vector2(x, y);
	}

	private static Vector3 NextVector3()
	{
		float x = NextFloat();
		float y = NextFloat();
		float z = NextFloat();
		return new Vector3(x, y, z);
	}

	private static Vector4 NextVector4()
	{
		float x = NextFloat();
		float y = NextFloat();
		float z = NextFloat();
		float w = NextFloat();
		return new Vector4(x, y, z, w);
	}

	private static Quaternion NextQuaternion()
	{
		Vector4 value = NextVector4();
		return new Quaternion(value.X, value.Y, value.Z, value.W);
	}

	private static Matrix3x2 NextMatrix3x2()
	{
		Matrix3x2 result = default;
		for (int i = 0; i < 6; i++) ((float*)&result)[i] = NextFloat() * 0.125f;
		return result;
	}

	private static Matrix4x4 NextMatrix4x4()
	{
		Matrix4x4 result = default;
		for (int i = 0; i < 16; i++) ((float*)&result)[i] = NextFloat() * 0.125f;
		return result;
	}

	private static void Add(uint value)
	{
		checksum = (checksum * 31u) + value;
	}

	private static void Add(float value) => Add(Bits(value));

	private static void Add(double value)
	{
		ulong bits = Bits(value);
		Add((uint)bits);
		Add((uint)(bits >> 32));
	}

	private static void Add(float* values, int count)
	{
		for (int i = 0; i < count; i++) Add(values[i]);
	}

	private static void Add(Vector2 value) => Add((float*)&value, 2);

	private static void Add(Vector3 value) => Add((float*)&value, 3);

	private static void Add(Vector4 value) => Add((float*)&value, 4);

	private static void Add(Quaternion value) => Add((float*)&value, 4);

	private static void Add(Plane value) => Add((float*)&value, 4);

	private static void Add(Matrix3x2 value) => Add((float*)&value, 6);

	private static void Add(Matrix4x4 value) => Add((float*)&value, 16);

	private static void Sum(string label)
	{
		Label(label);
		Hex(checksum);
		Console.WriteLine();
		checksum = 0;
	}

	// ---- BitOperations ----

	private static void BitOps()
	{
		Console.WriteLine("-- BitOperations");

		uint[] values32 = { 0u, 1u, 2u, 3u, 0x80u, 0x1234u, 0x00F00000u, 0x7FFFFFFFu, 0x80000000u, 0x80000001u, 0xFFFFFFFFu };
		for (int i = 0; i < values32.Length; i++)
		{
			uint value = values32[i];
			Hex(value);
			Console.Write(": lzc ");
			Console.Write(BitOperations.LeadingZeroCount(value));
			Console.Write(" tzc ");
			Console.Write(BitOperations.TrailingZeroCount(value));
			Console.Write(" tzc(int) ");
			Console.Write(BitOperations.TrailingZeroCount((int)value));
			Console.Write(" pop ");
			Console.Write(BitOperations.PopCount(value));
			Console.Write(" log2 ");
			Console.Write(BitOperations.Log2(value));
			Console.Write(" pow2 ");
			Console.Write(BitOperations.IsPow2(value));
			Console.Write(' ');
			Console.Write(BitOperations.IsPow2((int)value));
			Console.Write(" up ");
			Hex(BitOperations.RoundUpToPowerOf2(value));
			Console.Write(" rol ");
			Hex(BitOperations.RotateLeft(value, 5));
			Console.Write(' ');
			Hex(BitOperations.RotateLeft(value, 37));
			Console.Write(' ');
			Hex(BitOperations.RotateLeft(value, i * 32));
			Console.Write(" ror ");
			Hex(BitOperations.RotateRight(value, 5));
			Console.Write(' ');
			Hex(BitOperations.RotateRight(value, -3));
			Console.WriteLine();
		}

		ulong[] values64 = { 0ul, 1ul, 6ul, 0x100000000ul, 0x0000F00000000000ul, 0x0123456789ABCDEFul, 0x7FFFFFFFFFFFFFFFul, 0x8000000000000000ul, 0x8000000000000001ul, 0xFFFFFFFFFFFFFFFFul };
		for (int i = 0; i < values64.Length; i++)
		{
			ulong value = values64[i];
			Hex(value);
			Console.Write(": lzc ");
			Console.Write(BitOperations.LeadingZeroCount(value));
			Console.Write(" tzc ");
			Console.Write(BitOperations.TrailingZeroCount(value));
			Console.Write(" tzc(long) ");
			Console.Write(BitOperations.TrailingZeroCount((long)value));
			Console.Write(" pop ");
			Console.Write(BitOperations.PopCount(value));
			Console.Write(" log2 ");
			Console.Write(BitOperations.Log2(value));
			Console.Write(" pow2 ");
			Console.Write(BitOperations.IsPow2(value));
			Console.Write(' ');
			Console.Write(BitOperations.IsPow2((long)value));
			Console.Write(" up ");
			Hex(BitOperations.RoundUpToPowerOf2(value));
			Console.Write(" rol ");
			Hex(BitOperations.RotateLeft(value, 9));
			Console.Write(' ');
			Hex(BitOperations.RotateLeft(value, 73));
			Console.Write(' ');
			Hex(BitOperations.RotateLeft(value, i * 64));
			Console.Write(" ror ");
			Hex(BitOperations.RotateRight(value, 9));
			Console.Write(' ');
			Hex(BitOperations.RotateRight(value, -3));
			Console.WriteLine();
		}

		// pointer sized values: only what does not depend on the size of a pointer
		nuint native = 0xF0F0;
		nint signedNative = 0x100;
		P("PopCount(nuint)", BitOperations.PopCount(native));
		P("TrailingZeroCount(nuint)", BitOperations.TrailingZeroCount(native));
		P("TrailingZeroCount(nint)", BitOperations.TrailingZeroCount(signedNative));
		P("Log2(nuint)", BitOperations.Log2(native));
		P("LeadingZeroCount(nuint)", BitOperations.LeadingZeroCount(native) + BitOperations.Log2(native) == (sizeof(nuint) * 8) - 1);
		P("IsPow2(nuint)", BitOperations.IsPow2(native));
		P("IsPow2(nint)", BitOperations.IsPow2(signedNative));
		P("IsPow2(-nint)", BitOperations.IsPow2(-signedNative));
		P("RoundUpToPowerOf2(nuint)", (ulong)BitOperations.RoundUpToPowerOf2(native));
		P("RotateLeft(nuint)", (ulong)BitOperations.RotateLeft(native, 4));
		P("RotateRight(nuint)", (ulong)BitOperations.RotateRight(native, 4));
		P("RotateRight(RotateLeft(nuint))", (ulong)BitOperations.RotateRight(BitOperations.RotateLeft(native, 61), 61));

		Label("Crc32C");
		Hex(BitOperations.Crc32C(0u, (byte)0x61));
		Console.Write(' ');
		Hex(BitOperations.Crc32C(0xFFFFFFFFu, (ushort)0x1234));
		Console.Write(' ');
		Hex(BitOperations.Crc32C(0xFFFFFFFFu, 0x12345678u));
		Console.Write(' ');
		Hex(BitOperations.Crc32C(0x9ABCDEF0u, 0x0123456789ABCDEFul));
		Console.WriteLine();

		seed = 1;
		uint crc = 0xFFFFFFFFu;
		for (int i = 0; i < 2000; i++)
		{
			uint value = Next() >> (int)(Next() >> 27);
			ulong wide = (((ulong)Next() << 32) | Next()) >> (int)(Next() >> 26);
			Add((uint)BitOperations.LeadingZeroCount(value));
			Add((uint)BitOperations.TrailingZeroCount(value));
			Add((uint)BitOperations.PopCount(value));
			Add((uint)BitOperations.Log2(value));
			Add(BitOperations.RoundUpToPowerOf2(value));
			Add(BitOperations.RotateLeft(value, i));
			Add(BitOperations.RotateRight(value, i));
			Add((uint)BitOperations.LeadingZeroCount(wide));
			Add((uint)BitOperations.TrailingZeroCount(wide));
			Add((uint)BitOperations.PopCount(wide));
			Add((uint)BitOperations.Log2(wide));
			ulong up = BitOperations.RoundUpToPowerOf2(wide);
			Add((uint)up);
			Add((uint)(up >> 32));
			ulong rotated = BitOperations.RotateLeft(wide, i) ^ BitOperations.RotateRight(wide, i * 3);
			Add((uint)rotated);
			Add((uint)(rotated >> 32));
			crc = BitOperations.Crc32C(crc, (byte)value);
			crc = BitOperations.Crc32C(crc, (ushort)value);
			crc = BitOperations.Crc32C(crc, value);
			crc = BitOperations.Crc32C(crc, wide);
		}
		Add(crc);
		Sum("random bit operations");
	}

	// ---- Math ----

	private static void MathIntegers()
	{
		Console.WriteLine("-- Math: integers");

		sbyte sb1 = -5, sb2 = 100;
		byte b1 = 7, b2 = 200;
		short s1 = -300, s2 = 20000;
		ushort us1 = 7, us2 = 60000;
		int i1 = -70000, i2 = 5;
		uint ui1 = 7u, ui2 = 4000000000u;
		long l1 = -5000000000L, l2 = 3L;
		ulong ul1 = 7ul, ul2 = 18000000000000000000ul;
		nint n1 = -9, n2 = 4;
		nuint nu1 = 9, nu2 = 4;

		P("Abs(sbyte)", Math.Abs(sb1));
		P("Abs(short)", Math.Abs(s1));
		P("Abs(int)", Math.Abs(i1));
		P("Abs(long)", Math.Abs(l1));
		P("Abs(nint)", (long)Math.Abs(n1));

		P("Min(sbyte)", Math.Min(sb1, sb2));
		P("Max(sbyte)", Math.Max(sb1, sb2));
		P("Min(byte)", Math.Min(b1, b2));
		P("Max(byte)", Math.Max(b1, b2));
		P("Min(short)", Math.Min(s1, s2));
		P("Max(short)", Math.Max(s1, s2));
		P("Min(ushort)", Math.Min(us1, us2));
		P("Max(ushort)", Math.Max(us1, us2));
		P("Min(int)", Math.Min(i1, i2));
		P("Max(int)", Math.Max(i1, i2));
		P("Min(uint)", Math.Min(ui1, ui2));
		P("Max(uint)", Math.Max(ui1, ui2));
		P("Min(long)", Math.Min(l1, l2));
		P("Max(long)", Math.Max(l1, l2));
		P("Min(ulong)", Math.Min(ul1, ul2));
		P("Max(ulong)", Math.Max(ul1, ul2));
		P("Min(nint)", (long)Math.Min(n1, n2));
		P("Max(nint)", (long)Math.Max(n1, n2));
		P("Min(nuint)", (ulong)Math.Min(nu1, nu2));
		P("Max(nuint)", (ulong)Math.Max(nu1, nu2));

		P("Clamp(sbyte)", Math.Clamp(sb2, (sbyte)-10, (sbyte)10));
		P("Clamp(byte)", Math.Clamp(b2, (byte)10, (byte)20));
		P("Clamp(short)", Math.Clamp(s1, (short)-10, (short)10));
		P("Clamp(ushort)", Math.Clamp(us2, (ushort)10, (ushort)20));
		P("Clamp(int)", Math.Clamp(i1, -10, 10));
		P("Clamp(uint)", Math.Clamp(ui2, 10u, 20u));
		P("Clamp(long)", Math.Clamp(l1, -10L, 10L));
		P("Clamp(ulong)", Math.Clamp(ul2, 10ul, 20ul));
		P("Clamp(nint)", (long)Math.Clamp(n1, (nint)(-4), (nint)4));
		P("Clamp(nuint)", (ulong)Math.Clamp(nu1, (nuint)1, (nuint)4));
		try
		{
			P("Clamp(min > max)", Math.Clamp(i2, 10, -10));
		}
		catch (ArgumentException)
		{
			Console.WriteLine("Clamp(min > max) throws ArgumentException");
		}

		P("Sign(sbyte)", Math.Sign(sb1));
		P("Sign(short)", Math.Sign(s2));
		P("Sign(int)", Math.Sign(i1));
		P("Sign(long)", Math.Sign(l1));
		P("Sign(nint)", Math.Sign(n2));
		P("Sign(0)", Math.Sign(i2 - 5));
		P("Sign(float)", Math.Sign(-2.5f));
		P("Sign(double)", Math.Sign(2.5));

		P("BigMul(int, int)", Math.BigMul(i1, 2000000000));
		P("BigMul(uint, uint)", Math.BigMul(ui2, ui2));
		ulong high = Math.BigMul(ul2, 0xFEDCBA9876543210ul, out ulong low);
		Label("BigMul(ulong, ulong)");
		Hex(high);
		Hex(low);
		Console.WriteLine();
		long signedHigh = Math.BigMul(l1, -0x123456789ABCDEFL, out long signedLow);
		Label("BigMul(long, long)");
		Hex((ulong)signedHigh);
		Hex((ulong)signedLow);
		Console.WriteLine();
		signedHigh = Math.BigMul(l1, 0x7EDCBA9876543210L, out signedLow);
		Label("BigMul(-long, long)");
		Hex((ulong)signedHigh);
		Hex((ulong)signedLow);
		Console.WriteLine();

		int quotient = Math.DivRem(i1, 13, out int remainder);
		P("DivRem(int) quotient", quotient);
		P("DivRem(int) remainder", remainder);
		long longQuotient = Math.DivRem(l1, 13L, out long longRemainder);
		P("DivRem(long) quotient", longQuotient);
		P("DivRem(long) remainder", longRemainder);

		(sbyte q1, sbyte r1) = Math.DivRem(sb2, (sbyte)-7);
		(byte q2, byte r2) = Math.DivRem(b2, (byte)7);
		(short q3, short r3) = Math.DivRem(s1, (short)7);
		(ushort q4, ushort r4) = Math.DivRem(us2, (ushort)7);
		(int q5, int r5) = Math.DivRem(i1, 7);
		(uint q6, uint r6) = Math.DivRem(ui2, 7u);
		(long q7, long r7) = Math.DivRem(l1, 7L);
		(ulong q8, ulong r8) = Math.DivRem(ul2, 7ul);
		(nint q9, nint r9) = Math.DivRem(n1, n2);
		(nuint q10, nuint r10) = Math.DivRem(nu1, nu2);
		P("DivRem(sbyte)", q1 * 1000 + r1);
		P("DivRem(byte)", q2 * 1000 + r2);
		P("DivRem(short)", q3 * 1000 + r3);
		P("DivRem(ushort)", q4 * 1000 + r4);
		P("DivRem(int) tuple quotient", q5);
		P("DivRem(int) tuple remainder", r5);
		P("DivRem(uint) tuple quotient", q6);
		P("DivRem(uint) tuple remainder", r6);
		P("DivRem(long) tuple quotient", q7);
		P("DivRem(long) tuple remainder", r7);
		P("DivRem(ulong) tuple quotient", q8);
		P("DivRem(ulong) tuple remainder", r8);
		P("DivRem(nint)", (long)q9 * 1000 + (long)r9);
		P("DivRem(nuint)", (ulong)q10 * 1000 + (ulong)r10);
	}

	private static string ModeName(MidpointRounding mode)
	{
		switch (mode)
		{
			case MidpointRounding.ToEven: return "ToEven";
			case MidpointRounding.AwayFromZero: return "AwayFromZero";
			case MidpointRounding.ToZero: return "ToZero";
			case MidpointRounding.ToNegativeInfinity: return "ToNegativeInfinity";
			default: return "ToPositiveInfinity";
		}
	}

	private static void MathDoubles()
	{
		Console.WriteLine("-- Math: double");

		P("Tau", Math.Tau);

		double[] values = { 2.5, -2.5, 3.5, 2.4, -2.6, 0.5, -0.5, 0.0, 1e300, 4503599627370497.5 };
		for (int mode = 0; mode <= 4; mode++)
		{
			Label("Round " + ModeName((MidpointRounding)mode));
			for (int i = 0; i < values.Length; i++)
			{
				if (i != 0) Console.Write(' ');
				Hex(Bits(Math.Round(values[i], (MidpointRounding)mode)));
			}
			Console.WriteLine();
		}

		// Round(double, int) of IL2X rounds the exact value like .NET 11 does: no values here that .NET 10 rounds differently
		double[] digitValues = { 2.345, -2.345, 1.005, 123.456789, -0.06, 5e-10, 1e20 };
		for (int mode = 0; mode <= 4; mode++)
		{
			Label("Round digits " + ModeName((MidpointRounding)mode));
			for (int i = 0; i < digitValues.Length; i++)
			{
				for (int digits = 0; digits <= 3; digits++)
				{
					if (i != 0 || digits != 0) Console.Write(' ');
					Hex(Bits(Math.Round(digitValues[i], digits, (MidpointRounding)mode)));
				}
			}
			Console.WriteLine();
		}
		P("Round(2.345, 2)", Math.Round(2.345, 2));
		P("Round(123.456789, 15)", Math.Round(123.456789, 15, MidpointRounding.AwayFromZero));

		double zero = 0.0;
		double nan = zero / zero;
		double infinity = 1.0 / zero;

		P("CopySign(3, -0)", Math.CopySign(3.0, -zero));
		P("CopySign(-3, 2)", Math.CopySign(-3.0, 2.0));
		P("CopySign(NaN, -1) is negative", BitConverter.DoubleToInt64Bits(Math.CopySign(nan, -1.0)) < 0);

		double[] steps = { 0.0, -zero, 1.0, -1.0, double.MaxValue, double.MinValue, double.Epsilon, -double.Epsilon, infinity, -infinity, nan, 2.2250738585072014E-308 };
		Label("BitIncrement");
		for (int i = 0; i < steps.Length; i++)
		{
			if (i != 0) Console.Write(' ');
			Hex(Bits(Math.BitIncrement(steps[i])));
		}
		Console.WriteLine();
		Label("BitDecrement");
		for (int i = 0; i < steps.Length; i++)
		{
			if (i != 0) Console.Write(' ');
			Hex(Bits(Math.BitDecrement(steps[i])));
		}
		Console.WriteLine();

		double[] logs = { 0.0, 1.0, 1024.0, 0.1, -3.0, double.Epsilon, 2.2250738585072014E-308, 1e-310, double.MaxValue, infinity, nan };
		Label("ILogB");
		for (int i = 0; i < logs.Length; i++)
		{
			if (i != 0) Console.Write(' ');
			Console.Write(Math.ILogB(logs[i]));
		}
		Console.WriteLine();

		P("ScaleB(1.5, 10)", Math.ScaleB(1.5, 10));
		P("ScaleB(1.5, -10)", Math.ScaleB(1.5, -10));
		P("ScaleB(1, -1074)", Math.ScaleB(1.0, -1074));
		P("ScaleB(1, -1075)", Math.ScaleB(1.0, -1075));
		P("ScaleB(3, -1075)", Math.ScaleB(3.0, -1075));
		P("ScaleB(1, 1023)", Math.ScaleB(1.0, 1023));
		P("ScaleB(1, 1024)", Math.ScaleB(1.0, 1024));
		P("ScaleB(Epsilon, 2000)", Math.ScaleB(double.Epsilon, 2000));
		P("ScaleB(MaxValue, -2000)", Math.ScaleB(double.MaxValue, -2000));
		P("ScaleB(1, 5000)", Math.ScaleB(1.0, 5000));
		P("ScaleB(1, -5000)", Math.ScaleB(1.0, -5000));
		P("ScaleB(NaN, 1)", Math.ScaleB(nan, 1));

		P("MaxMagnitude(3, -4)", Math.MaxMagnitude(3.0, -4.0));
		P("MaxMagnitude(-4, 4)", Math.MaxMagnitude(-4.0, 4.0));
		P("MaxMagnitude(NaN, 1)", Math.MaxMagnitude(nan, 1.0));
		P("MinMagnitude(3, -4)", Math.MinMagnitude(3.0, -4.0));
		P("MinMagnitude(4, -4)", Math.MinMagnitude(4.0, -4.0));
		P("MinMagnitude(1, NaN)", Math.MinMagnitude(1.0, nan));
		P("Max(-0, 0)", Math.Max(-zero, zero));
		P("Min(0, -0)", Math.Min(zero, -zero));
		P("Max(NaN, 1)", Math.Max(nan, 1.0));
		P("Min(1, NaN)", Math.Min(1.0, nan));

		P("IEEERemainder(10, 3)", Math.IEEERemainder(10.0, 3.0));
		P("IEEERemainder(11, 3)", Math.IEEERemainder(11.0, 3.0));
		P("IEEERemainder(5, 2)", Math.IEEERemainder(5.0, 2.0));
		P("IEEERemainder(7, 2)", Math.IEEERemainder(7.0, 2.0));
		P("IEEERemainder(-10, 3)", Math.IEEERemainder(-10.0, 3.0));
		P("IEEERemainder(-6, 3)", Math.IEEERemainder(-6.0, 3.0));
		P("IEEERemainder(6.6, 0.25)", Math.IEEERemainder(6.6, 0.25));
		P("IEEERemainder(1, 0)", Math.IEEERemainder(1.0, zero));
		P("IEEERemainder(inf, 1)", Math.IEEERemainder(infinity, 1.0));

		// exact: 2^-104, which is lost when the product is rounded first
		double a = 1.0 + Math.ScaleB(1.0, -52);
		P("FusedMultiplyAdd exact", Math.FusedMultiplyAdd(a, a, -(1.0 + Math.ScaleB(1.0, -51))));
		P("FusedMultiplyAdd(3, 4, 5)", Math.FusedMultiplyAdd(3.0, 4.0, 5.0));
		P("FusedMultiplyAdd(0.1, 10, -1)", Math.FusedMultiplyAdd(0.1, 10.0, -1.0));
		P("FusedMultiplyAdd(max, 2, -max)", Math.FusedMultiplyAdd(double.MaxValue, 2.0, -double.MaxValue));
		P("FusedMultiplyAdd(max, 2, -inf)", Math.FusedMultiplyAdd(double.MaxValue, 2.0, -infinity));
		P("FusedMultiplyAdd(inf, 0, 1)", Math.FusedMultiplyAdd(infinity, zero, 1.0));
		P("FusedMultiplyAdd(eps, 0.5, 0)", Math.FusedMultiplyAdd(double.Epsilon, 0.5, zero));
		P("FusedMultiplyAdd(eps, 0.5, eps)", Math.FusedMultiplyAdd(double.Epsilon, 0.5, double.Epsilon));
		P("FusedMultiplyAdd(eps, 0.75, eps)", Math.FusedMultiplyAdd(double.Epsilon, 0.75, double.Epsilon));
		P("FusedMultiplyAdd(-0, 1, 0)", Math.FusedMultiplyAdd(-zero, 1.0, zero));
		P("FusedMultiplyAdd(-0, 1, -0)", Math.FusedMultiplyAdd(-zero, 1.0, -zero));
		P("FusedMultiplyAdd(1, 1, -1)", Math.FusedMultiplyAdd(1.0, 1.0, -1.0));
		P("FusedMultiplyAdd(1e-200, -1e-200, 0)", Math.FusedMultiplyAdd(1e-200 + zero, -1e-200, zero));
		P("FusedMultiplyAdd(-1e-200, -1e-200, -0)", Math.FusedMultiplyAdd(-1e-200 + zero, -1e-200, -zero));
		P("FusedMultiplyAdd(1e-160, -1e-160, 0)", Math.FusedMultiplyAdd(1e-160 + zero, -1e-160, zero));
		// just below and just above the middle between two values
		double below = Math.FusedMultiplyAdd(a, (1.0 - Math.ScaleB(1.0, -52)) * Math.ScaleB(1.0, -53), a);
		double above = Math.FusedMultiplyAdd(-a, (1.0 - Math.ScaleB(1.0, -52)) * Math.ScaleB(1.0, -53), a);
		P("FusedMultiplyAdd below the middle", below);
		P("FusedMultiplyAdd above the middle", above);

		seed = 2;
		for (int i = 0; i < 3000; i++)
		{
			double x = NextDoubleBits(3);
			double y = NextDoubleBits(3);
			double z = NextDoubleBits(8);
			Add(Math.FusedMultiplyAdd(x, y, z));
			Add(Math.FusedMultiplyAdd(x, y, -(x * y)));
		}
		Sum("random FusedMultiplyAdd near");
		for (int i = 0; i < 3000; i++)
		{
			double x = NextDoubleBits(60);
			double y = NextDoubleBits(60);
			double z = NextDoubleBits(120);
			Add(Math.FusedMultiplyAdd(x, y, z));
		}
		Sum("random FusedMultiplyAdd far");
		for (int i = 0; i < 3000; i++)
		{
			double x = NextDoubleBits(1023);
			double y = NextDoubleBits(1023);
			double z = NextDoubleBits(1023);
			Add(Math.FusedMultiplyAdd(x, y, z));
			Add(Math.FusedMultiplyAdd(x, y, -(x * y)));
		}
		Sum("random FusedMultiplyAdd all");
		for (int i = 0; i < 3000; i++)
		{
			double x = NextDoubleBits(1023);
			int n = (int)(Next() % 4400) - 2200;
			Add(Math.ScaleB(x, n));
			Add((uint)Math.ILogB(x));
			Add(Math.BitIncrement(x));
			Add(Math.BitDecrement(x));
		}
		Sum("random ScaleB, ILogB, BitIncrement, BitDecrement");

		A("ReciprocalEstimate(4)", Math.ReciprocalEstimate(4.0));
		A("ReciprocalSqrtEstimate(4)", Math.ReciprocalSqrtEstimate(4.0));
		A("Log2(8)", Math.Log2(8.0));
		A("Log2(10)", Math.Log2(10.0));
		A("Log10(1000)", Math.Log10(1000.0));
		A("Log(8, 2)", Math.Log(8.0, 2.0));
		A("Cbrt(27)", Math.Cbrt(27.0));
		A("Cbrt(-2)", Math.Cbrt(-2.0));
		A("Acos(0.5)", Math.Acos(0.5));
		A("Asin(0.5)", Math.Asin(0.5));
		A("Atan(1)", Math.Atan(1.0));
		A("Sinh(1)", Math.Sinh(1.0));
		A("Cosh(1)", Math.Cosh(1.0));
		A("Tanh(1)", Math.Tanh(1.0));
		A("Asinh(1)", Math.Asinh(1.0));
		A("Acosh(2)", Math.Acosh(2.0));
		A("Atanh(0.5)", Math.Atanh(0.5));
		(double sin, double cos) = Math.SinCos(1.0);
		A("SinCos(1) sin", sin);
		A("SinCos(1) cos", cos);
	}

	private static void MathFloats()
	{
		Console.WriteLine("-- MathF");

		P("Tau", MathF.Tau);

		float[] values = { 2.5f, -2.5f, 3.5f, 2.4f, -2.6f, 0.5f, -0.5f, 0.0f, 1e30f, 8388609.5f };
		for (int mode = 0; mode <= 4; mode++)
		{
			Label("Round " + ModeName((MidpointRounding)mode));
			for (int i = 0; i < values.Length; i++)
			{
				if (i != 0) Console.Write(' ');
				Hex(Bits(MathF.Round(values[i], (MidpointRounding)mode)));
			}
			Console.WriteLine();
		}

		float[] digitValues = { 2.345f, -2.345f, 1.005f, 123.4567f, -0.05f, 5e-10f, 1e20f };
		for (int mode = 0; mode <= 4; mode++)
		{
			Label("Round digits " + ModeName((MidpointRounding)mode));
			for (int i = 0; i < digitValues.Length; i++)
			{
				for (int digits = 0; digits <= 3; digits++)
				{
					if (i != 0 || digits != 0) Console.Write(' ');
					Hex(Bits(MathF.Round(digitValues[i], digits, (MidpointRounding)mode)));
				}
			}
			Console.WriteLine();
		}
		P("Round(2.345f, 2)", MathF.Round(2.345f, 2));
		P("Round(123.4567f, 6)", MathF.Round(123.4567f, 6, MidpointRounding.AwayFromZero));

		float zero = 0.0f;
		float nan = zero / zero;
		float infinity = 1.0f / zero;

		P("Sign(-2)", MathF.Sign(-2f));
		P("Sign(0)", MathF.Sign(zero));
		P("Truncate(-2.7)", MathF.Truncate(-2.7f));
		P("Truncate(2.7)", MathF.Truncate(2.7f));
		P("CopySign(3, -0)", MathF.CopySign(3.0f, -zero));
		P("CopySign(-3, 2)", MathF.CopySign(-3.0f, 2.0f));

		float[] steps = { 0.0f, -zero, 1.0f, -1.0f, float.MaxValue, float.MinValue, float.Epsilon, -float.Epsilon, infinity, -infinity, nan, 1.17549435E-38f };
		Label("BitIncrement");
		for (int i = 0; i < steps.Length; i++)
		{
			if (i != 0) Console.Write(' ');
			Hex(Bits(MathF.BitIncrement(steps[i])));
		}
		Console.WriteLine();
		Label("BitDecrement");
		for (int i = 0; i < steps.Length; i++)
		{
			if (i != 0) Console.Write(' ');
			Hex(Bits(MathF.BitDecrement(steps[i])));
		}
		Console.WriteLine();

		float[] logs = { 0.0f, 1.0f, 1024.0f, 0.1f, -3.0f, float.Epsilon, 1.17549435E-38f, 1e-40f, float.MaxValue, infinity, nan };
		Label("ILogB");
		for (int i = 0; i < logs.Length; i++)
		{
			if (i != 0) Console.Write(' ');
			Console.Write(MathF.ILogB(logs[i]));
		}
		Console.WriteLine();

		P("ScaleB(1.5, 10)", MathF.ScaleB(1.5f, 10));
		P("ScaleB(1.5, -10)", MathF.ScaleB(1.5f, -10));
		P("ScaleB(1, -149)", MathF.ScaleB(1.0f, -149));
		P("ScaleB(1, -150)", MathF.ScaleB(1.0f, -150));
		P("ScaleB(3, -150)", MathF.ScaleB(3.0f, -150));
		P("ScaleB(1, 127)", MathF.ScaleB(1.0f, 127));
		P("ScaleB(1, 128)", MathF.ScaleB(1.0f, 128));
		P("ScaleB(Epsilon, 270)", MathF.ScaleB(float.Epsilon, 270));
		P("ScaleB(MaxValue, -270)", MathF.ScaleB(float.MaxValue, -270));
		P("ScaleB(1, 5000)", MathF.ScaleB(1.0f, 5000));
		P("ScaleB(1, -5000)", MathF.ScaleB(1.0f, -5000));

		P("MaxMagnitude(3, -4)", MathF.MaxMagnitude(3.0f, -4.0f));
		P("MaxMagnitude(-4, 4)", MathF.MaxMagnitude(-4.0f, 4.0f));
		P("MaxMagnitude(NaN, 1)", MathF.MaxMagnitude(nan, 1.0f));
		P("MinMagnitude(3, -4)", MathF.MinMagnitude(3.0f, -4.0f));
		P("MinMagnitude(4, -4)", MathF.MinMagnitude(4.0f, -4.0f));
		P("MinMagnitude(1, NaN)", MathF.MinMagnitude(1.0f, nan));
		P("Max(-0, 0)", MathF.Max(-zero, zero));
		P("Min(0, -0)", MathF.Min(zero, -zero));
		P("Max(NaN, 1)", MathF.Max(nan, 1.0f));
		P("Min(1, NaN)", MathF.Min(1.0f, nan));

		P("IEEERemainder(10, 3)", MathF.IEEERemainder(10.0f, 3.0f));
		P("IEEERemainder(11, 3)", MathF.IEEERemainder(11.0f, 3.0f));
		P("IEEERemainder(5, 2)", MathF.IEEERemainder(5.0f, 2.0f));
		P("IEEERemainder(7, 2)", MathF.IEEERemainder(7.0f, 2.0f));
		P("IEEERemainder(-10, 3)", MathF.IEEERemainder(-10.0f, 3.0f));
		P("IEEERemainder(-6, 3)", MathF.IEEERemainder(-6.0f, 3.0f));
		P("IEEERemainder(1, 0)", MathF.IEEERemainder(1.0f, zero));

		// exact: 2^-46, which is lost when the product is rounded first
		float a = BitConverter.Int32BitsToSingle(0x3F800001);
		P("FusedMultiplyAdd exact", MathF.FusedMultiplyAdd(a, a, -BitConverter.Int32BitsToSingle(0x3F800002)));
		P("FusedMultiplyAdd(3, 4, 5)", MathF.FusedMultiplyAdd(3.0f, 4.0f, 5.0f));
		P("FusedMultiplyAdd(0.1, 10, -1)", MathF.FusedMultiplyAdd(0.1f, 10.0f, -1.0f));
		P("FusedMultiplyAdd(max, 2, -max)", MathF.FusedMultiplyAdd(float.MaxValue, 2.0f, -float.MaxValue));
		P("FusedMultiplyAdd(max, 2, -inf)", MathF.FusedMultiplyAdd(float.MaxValue, 2.0f, -infinity));
		P("FusedMultiplyAdd(inf, 0, 1)", MathF.FusedMultiplyAdd(infinity, zero, 1.0f));
		P("FusedMultiplyAdd(eps, 0.5, 0)", MathF.FusedMultiplyAdd(float.Epsilon, 0.5f, zero));
		P("FusedMultiplyAdd(eps, 0.5, eps)", MathF.FusedMultiplyAdd(float.Epsilon, 0.5f, float.Epsilon));
		P("FusedMultiplyAdd(eps, 0.75, eps)", MathF.FusedMultiplyAdd(float.Epsilon, 0.75f, float.Epsilon));
		P("FusedMultiplyAdd(-0, 1, 0)", MathF.FusedMultiplyAdd(-zero, 1.0f, zero));
		P("FusedMultiplyAdd(-0, 1, -0)", MathF.FusedMultiplyAdd(-zero, 1.0f, -zero));
		P("FusedMultiplyAdd(1, 1, -1)", MathF.FusedMultiplyAdd(1.0f, 1.0f, -1.0f));
		P("FusedMultiplyAdd(1e-30, -1e-30, 0)", MathF.FusedMultiplyAdd(1e-30f + zero, -1e-30f, zero));
		P("FusedMultiplyAdd(-1e-30, -1e-30, -0)", MathF.FusedMultiplyAdd(-1e-30f + zero, -1e-30f, -zero));
		P("FusedMultiplyAdd(1e-22, -1e-22, 0)", MathF.FusedMultiplyAdd(1e-22f + zero, -1e-22f, zero));
		// just below and just above the middle between two values: rounding the sum twice gets these wrong
		float tiny = BitConverter.Int32BitsToSingle(0x337FFFFE);
		P("FusedMultiplyAdd below the middle", MathF.FusedMultiplyAdd(a, tiny, a));
		P("FusedMultiplyAdd above the middle", MathF.FusedMultiplyAdd(-a, tiny, a));

		seed = 3;
		for (int i = 0; i < 5000; i++)
		{
			float x = NextFloatBits(3);
			float y = NextFloatBits(3);
			float z = NextFloatBits(8);
			Add(MathF.FusedMultiplyAdd(x, y, z));
			Add(MathF.FusedMultiplyAdd(x, y, -(x * y)));
		}
		Sum("random FusedMultiplyAdd near");
		for (int i = 0; i < 5000; i++)
		{
			float x = NextFloatBits(30);
			float y = NextFloatBits(30);
			float z = NextFloatBits(60);
			Add(MathF.FusedMultiplyAdd(x, y, z));
		}
		Sum("random FusedMultiplyAdd far");
		for (int i = 0; i < 5000; i++)
		{
			float x = NextFloatBits(127);
			float y = NextFloatBits(127);
			float z = NextFloatBits(127);
			Add(MathF.FusedMultiplyAdd(x, y, z));
			Add(MathF.FusedMultiplyAdd(x, y, -(x * y)));
		}
		Sum("random FusedMultiplyAdd all");
		for (int i = 0; i < 5000; i++)
		{
			// sums in the middle between two values, where a product is a little more or a little less than it looks
			float x = BitConverter.Int32BitsToSingle((int)(0x3F800000u | (Next() >> 30)));
			float y = BitConverter.Int32BitsToSingle((int)((0x33000000u + ((Next() >> 31) << 23)) | (0x7FFFFFu - (Next() >> 30))));
			float z = BitConverter.Int32BitsToSingle((int)(0x3F800000u | (Next() >> 29) | (Next() & 0x80000000u)));
			Add(MathF.FusedMultiplyAdd(x, y, z));
			Add(MathF.FusedMultiplyAdd(-x, y, z));
		}
		Sum("random FusedMultiplyAdd middle");
		for (int i = 0; i < 5000; i++)
		{
			float x = NextFloatBits(127);
			int n = (int)(Next() % 600) - 300;
			Add(MathF.ScaleB(x, n));
			Add((uint)MathF.ILogB(x));
			Add(MathF.BitIncrement(x));
			Add(MathF.BitDecrement(x));
		}
		Sum("random ScaleB, ILogB, BitIncrement, BitDecrement");

		A("ReciprocalEstimate(4)", MathF.ReciprocalEstimate(4.0f));
		A("ReciprocalSqrtEstimate(4)", MathF.ReciprocalSqrtEstimate(4.0f));
		A("Log2(8)", MathF.Log2(8.0f));
		A("Log2(10)", MathF.Log2(10.0f));
		A("Log10(1000)", MathF.Log10(1000.0f));
		A("Log(8, 2)", MathF.Log(8.0f, 2.0f));
		A("Cbrt(27)", MathF.Cbrt(27.0f));
		A("Cbrt(-2)", MathF.Cbrt(-2.0f));
		A("Acos(0.5)", MathF.Acos(0.5f));
		A("Asin(0.5)", MathF.Asin(0.5f));
		A("Atan(1)", MathF.Atan(1.0f));
		A("Sinh(1)", MathF.Sinh(1.0f));
		A("Cosh(1)", MathF.Cosh(1.0f));
		A("Tanh(1)", MathF.Tanh(1.0f));
		A("Asinh(1)", MathF.Asinh(1.0f));
		A("Acosh(2)", MathF.Acosh(2.0f));
		A("Atanh(0.5)", MathF.Atanh(0.5f));
		(float sin, float cos) = MathF.SinCos(1.0f);
		A("SinCos(1) sin", sin);
		A("SinCos(1) cos", cos);
	}

	// ---- shared values ----

	private static Matrix4x4 SampleMatrix()
	{
		return new Matrix4x4(
			1.1f, 0.2f, -0.3f, 0.4f,
			-0.5f, 1.6f, 0.7f, -0.8f,
			0.9f, -1.0f, 2.1f, 1.2f,
			1.3f, 1.4f, -1.5f, 1.6f);
	}

	private static Matrix3x2 SampleMatrix3x2() => new Matrix3x2(1.1f, 0.2f, -0.5f, 1.6f, 1.3f, 1.4f);

	private static Quaternion SampleQuaternion() => Quaternion.Normalize(new Quaternion(0.3f, -0.5f, 0.2f, 0.8f));

	// The tests of Vector2, Vector3 and Vector4 are one method per group of operations and not one method per type.
	// A method of that length becomes one C function, and the compiler of Firefox for asm.js takes more memory the
	// larger a function is (DOCS.md, "asm.js"): with one method per type, Firefox took 16 GB to compile this test.
	// The indexer with its try blocks and the comparisons stay in the method of the type: on asm.js the elements of
	// a comparison that are "true" keep all their bits there, and in a method without a try block they would read
	// back as the plain NaN (SPEC.md, "Floats on asm.js"), which is not what ExpectedOutput.asmjs.txt has.

	// ---- Vector2 ----

	private static void TestVector2()
	{
		Console.WriteLine("-- Vector2");

		Vector2 a = new Vector2(1.5f, -2.25f);
		Vector2 b = new Vector2(0.3f, 7.1f);
		Vector2 c = new Vector2(-4.7f, 0.9f);
		float zero = 0f;
		Vector2 special = new Vector2(zero / zero, -zero);
		Vector2 special2 = new Vector2(1f / zero, 1e-40f);
		Matrix4x4 m = SampleMatrix();
		Matrix3x2 m32 = SampleMatrix3x2();
		Quaternion q = SampleQuaternion();

		Create2();

		P("a[0]", a[0]);
		P("a[1]", a[1]);
		Vector2 indexed = a;
		indexed[1] = 5f;
		indexed[0] += 1f;
		P("indexer set", indexed);
		try
		{
			P("a[2]", a[2]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[2] throws ArgumentOutOfRangeException");
		}
		try
		{
			indexed[-1] = 1f;
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[-1] = throws ArgumentOutOfRangeException");
		}
		try
		{
			P("new(short span)", new Vector2(new float[1]));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("new(short span) throws ArgumentOutOfRangeException");
		}

		Operators2(a, b, special, special2);
		Bits2(a, b);
		Arithmetic2(a, b, c);
		Functions2(a, b, c, special);

		M("Equals", Vector2.Equals(a, new Vector2(1.5f, 0f)));
		M("GreaterThan", Vector2.GreaterThan(a, b));
		M("GreaterThanOrEqual", Vector2.GreaterThanOrEqual(a, new Vector2(1.5f, 0f)));
		M("LessThan", Vector2.LessThan(a, b));
		M("LessThanOrEqual", Vector2.LessThanOrEqual(a, new Vector2(1.5f, 0f)));
		P("EqualsAll", Vector2.EqualsAll(a, a));
		P("EqualsAny", Vector2.EqualsAny(a, new Vector2(1.5f, 0f)));
		P("GreaterThanAny", Vector2.GreaterThanAny(a, b));
		P("GreaterThanOrEqualAny", Vector2.GreaterThanOrEqualAny(a, b));
		P("LessThanAll", Vector2.LessThanAll(a, b));
		P("LessThanAny", Vector2.LessThanAny(a, b));
		P("LessThanOrEqualAll", Vector2.LessThanOrEqualAll(a, b));
		P("LessThanOrEqualAny", Vector2.LessThanOrEqualAny(a, b));
		M("IsNaN", Vector2.IsNaN(special));
		M("IsFinite", Vector2.IsFinite(special2));
		M("IsInfinity", Vector2.IsInfinity(special2));
		M("IsPositiveInfinity", Vector2.IsPositiveInfinity(special2));
		M("IsNegativeInfinity", Vector2.IsNegativeInfinity(-special2));
		M("IsNegative", Vector2.IsNegative(new Vector2(-zero, zero)));
		M("IsPositive", Vector2.IsPositive(a));
		M("IsZero", Vector2.IsZero(special));
		M("IsNormal", Vector2.IsNormal(special2));
		M("IsSubnormal", Vector2.IsSubnormal(special2));
		M("IsInteger", Vector2.IsInteger(new Vector2(3f, 3.5f)));
		M("IsEvenInteger", Vector2.IsEvenInteger(new Vector2(4f, 3f)));
		M("IsOddInteger", Vector2.IsOddInteger(new Vector2(4f, 3f)));
		P("All", Vector2.All(new Vector2(2f), 2f));
		P("Any", Vector2.Any(a, 1.5f));
		P("None", Vector2.None(a, 1.5f));
		P("Count", Vector2.Count(new Vector2(2f, 3f), 2f));
		P("IndexOf", Vector2.IndexOf(a, -2.25f));
		P("IndexOf missing", Vector2.IndexOf(a, 9f));
		P("LastIndexOf", Vector2.LastIndexOf(new Vector2(2f), 2f));
		Vector2 mask = Vector2.GreaterThan(a, b);
		P("AllWhereAllBitsSet", Vector2.AllWhereAllBitsSet(mask));
		P("AnyWhereAllBitsSet", Vector2.AnyWhereAllBitsSet(mask));
		P("NoneWhereAllBitsSet", Vector2.NoneWhereAllBitsSet(mask));
		P("CountWhereAllBitsSet", Vector2.CountWhereAllBitsSet(mask));
		P("IndexOfWhereAllBitsSet", Vector2.IndexOfWhereAllBitsSet(mask));
		P("LastIndexOfWhereAllBitsSet", Vector2.LastIndexOfWhereAllBitsSet(mask));
		P("Shuffle", Vector2.Shuffle(a, 1, 0));
		P("Shuffle out of range", Vector2.Shuffle(a, 1, 2));

		Memory2(a, b, c);
		Transform2(a, m, m32, q);
		Random2();
	}

	private static void Create2()
	{
		P("sizeof", sizeof(Vector2));
		P("new(value)", new Vector2(3f));
		P("new(span)", new Vector2(new float[] { 9f, 8f, 7f }));
		P("Create(value)", Vector2.Create(4f));
		P("Create(x, y)", Vector2.Create(4f, 5f));
		P("Create(span)", Vector2.Create(new float[] { 9f, 8f }));
		P("CreateScalar", Vector2.CreateScalar(6f));
		P("CreateScalarUnsafe.X", Vector2.CreateScalarUnsafe(6f).X);
		P("Zero", Vector2.Zero);
		P("One", Vector2.One);
		P("UnitX", Vector2.UnitX);
		P("UnitY", Vector2.UnitY);
		P("E", Vector2.E);
		P("Pi", Vector2.Pi);
		P("Tau", Vector2.Tau);
		P("Epsilon", Vector2.Epsilon);
		P("NaN", Vector2.NaN);
		P("NegativeInfinity", Vector2.NegativeInfinity);
		P("PositiveInfinity", Vector2.PositiveInfinity);
		P("NegativeZero", Vector2.NegativeZero);
		M("AllBitsSet", Vector2.AllBitsSet);
	}

	private static void Operators2(Vector2 a, Vector2 b, Vector2 special, Vector2 special2)
	{
		P("a + b", a + b);
		P("a - b", a - b);
		P("a * b", a * b);
		P("a * 3", a * 3.3f);
		P("3 * a", 3.3f * a);
		P("a / b", a / b);
		P("a / 3", a / 3.3f);
		P("-a", -a);
		P("-Zero", -Vector2.Zero);
		P("+a", +a);
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("NaN == NaN", special == special);
		P("NaN.Equals(NaN)", special.Equals(special));
		P("a.Equals(b)", a.Equals(b));
		P("a.Equals(object)", a.Equals((object)a));
		P("a.Equals(other object)", a.Equals((object)"a"));
		P("0 == -0", Vector2.Zero == Vector2.NegativeZero);
		P("hash codes", a.GetHashCode() == new Vector2(1.5f, -2.25f).GetHashCode());
		P("ToString", a.ToString());
		P("ToString(G)", a.ToString("G"));
		P("ToString special", special.ToString() + " " + special2.ToString());
	}

	private static void Bits2(Vector2 a, Vector2 b)
	{
		M("a & b", a & b);
		M("a | b", a | b);
		M("a ^ b", a ^ b);
		M("~a", ~a);
		M("a << 3", a << 3);
		M("a >> 3", a >> 3);
		M("a >>> 3", a >>> 3);
		M("BitwiseAnd", Vector2.BitwiseAnd(a, b));
		M("BitwiseOr", Vector2.BitwiseOr(a, b));
		M("Xor", Vector2.Xor(a, b));
		M("AndNot", Vector2.AndNot(a, b));
		M("OnesComplement", Vector2.OnesComplement(a));
		P("ConditionalSelect", Vector2.ConditionalSelect(Vector2.GreaterThan(a, b), a, b));
	}

	private static void Arithmetic2(Vector2 a, Vector2 b, Vector2 c)
	{
		P("Abs", Vector2.Abs(a));
		P("Add", Vector2.Add(a, b));
		P("Subtract", Vector2.Subtract(a, b));
		P("Multiply", Vector2.Multiply(a, b));
		P("Multiply(v, s)", Vector2.Multiply(a, 0.7f));
		P("Multiply(s, v)", Vector2.Multiply(0.7f, a));
		P("Divide", Vector2.Divide(a, b));
		P("Divide(v, s)", Vector2.Divide(a, 0.7f));
		P("Negate", Vector2.Negate(a));
		P("SquareRoot", Vector2.SquareRoot(b));
		P("SquareRoot(negative)", Vector2.SquareRoot(a));
		P("MultiplyAddEstimate", Vector2.MultiplyAddEstimate(a, b, c));
		P("FusedMultiplyAdd", Vector2.FusedMultiplyAdd(a, b, c));
		P("Sum", Vector2.Sum(b));
		P("Dot", Vector2.Dot(a, b));
		P("Cross", Vector2.Cross(a, b));
		P("Distance", Vector2.Distance(a, b));
		P("DistanceSquared", Vector2.DistanceSquared(a, b));
		P("Length", b.Length());
		P("LengthSquared", b.LengthSquared());
		P("Normalize", Vector2.Normalize(b));
		P("Normalize(Zero)", Vector2.Normalize(Vector2.Zero));
		P("Reflect", Vector2.Reflect(a, Vector2.Normalize(b)));
		P("Lerp", Vector2.Lerp(a, b, 0.3f));
		P("Lerp(0)", Vector2.Lerp(a, b, 0f));
		P("Lerp(1)", Vector2.Lerp(a, b, 1f));
		P("Lerp(vector)", Vector2.Lerp(a, b, new Vector2(0.25f, 0.9f)));
	}

	private static void Functions2(Vector2 a, Vector2 b, Vector2 c, Vector2 special)
	{
		P("Min", Vector2.Min(a, b));
		P("Max", Vector2.Max(a, b));
		P("Clamp", Vector2.Clamp(c, a, b));
		P("Min(NaN, -0)", Vector2.Min(special, new Vector2(1f, 0f)));
		P("Max(NaN, -0)", Vector2.Max(special, new Vector2(1f, 0f)));
		P("MinNumber", Vector2.MinNumber(special, new Vector2(1f, 0f)));
		P("MaxNumber", Vector2.MaxNumber(special, new Vector2(1f, 0f)));
		P("MinNative", Vector2.MinNative(a, b));
		P("MaxNative", Vector2.MaxNative(a, b));
		P("ClampNative", Vector2.ClampNative(c, a, b));
		P("MinMagnitude", Vector2.MinMagnitude(a, c));
		P("MaxMagnitude", Vector2.MaxMagnitude(a, c));
		P("MinMagnitudeNumber", Vector2.MinMagnitudeNumber(special, c));
		P("MaxMagnitudeNumber", Vector2.MaxMagnitudeNumber(special, c));
		P("CopySign", Vector2.CopySign(a, c));
		P("Round", Vector2.Round(new Vector2(2.5f, -3.5f)));
		P("Round(AwayFromZero)", Vector2.Round(new Vector2(2.5f, -3.5f), MidpointRounding.AwayFromZero));
		P("Round(ToZero)", Vector2.Round(new Vector2(2.7f, -3.7f), MidpointRounding.ToZero));
		P("Truncate", Vector2.Truncate(new Vector2(2.7f, -3.7f)));
		P("DegreesToRadians", Vector2.DegreesToRadians(new Vector2(90f, -37.5f)));
		P("RadiansToDegrees", Vector2.RadiansToDegrees(a));
		P("Hypot", Vector2.Hypot(a, b));
		A("Sin", Vector2.Sin(a));
		A("Cos", Vector2.Cos(a));
		(Vector2 sin, Vector2 cos) = Vector2.SinCos(b);
		A("SinCos sin", sin);
		A("SinCos cos", cos);
		A("Exp", Vector2.Exp(a));
		A("Log", Vector2.Log(b));
		A("Log2", Vector2.Log2(b));
	}

	private static void Memory2(Vector2 a, Vector2 b, Vector2 c)
	{
		float[] array = new float[5];
		a.CopyTo(array);
		b.CopyTo(array, 3);
		Span<float> span = new float[3];
		c.CopyTo(span);
		P("CopyTo", new Vector2(array[0], array[1]) + new Vector2(array[3], array[4]) + new Vector2(span[0], span[1]));
		P("TryCopyTo", a.TryCopyTo(span));
		P("TryCopyTo short", a.TryCopyTo(span.Slice(2)));
		fixed (float* pointer = array)
		{
			P("Load", Vector2.Load(pointer + 3));
		}
		P("LoadUnsafe", Vector2.LoadUnsafe(ref array[0]));
		P("LoadUnsafe offset", Vector2.LoadUnsafe(ref array[0], 3));
	}

	private static void Transform2(Vector2 a, Matrix4x4 m, Matrix3x2 m32, Quaternion q)
	{
		P("Transform(Matrix3x2)", Vector2.Transform(a, m32));
		P("Transform(Matrix4x4)", Vector2.Transform(a, m));
		P("Transform(Quaternion)", Vector2.Transform(a, q));
		P("TransformNormal(Matrix3x2)", Vector2.TransformNormal(a, m32));
		P("TransformNormal(Matrix4x4)", Vector2.TransformNormal(a, m));
	}

	private static void Random2()
	{
		seed = 20;
		for (int i = 0; i < 300; i++)
		{
			Vector2 x = NextVector2();
			Vector2 y = NextVector2();
			Vector2 z = NextVector2();
			float t = NextFloat() * (1f / 64f);
			Matrix4x4 matrix = NextMatrix4x4();
			Matrix3x2 matrix32 = NextMatrix3x2();
			Quaternion rotation = Quaternion.Normalize(NextQuaternion());
			Add(Vector2.Dot(x, y));
			Add(Vector2.Cross(x, y));
			Add(x.Length());
			Add(Vector2.Distance(x, y));
			Add(Vector2.DistanceSquared(x, y));
			Add(Vector2.Normalize(x));
			Add(Vector2.Reflect(x, Vector2.Normalize(y)));
			Add(Vector2.Lerp(x, y, t));
			Add(Vector2.Lerp(x, y, z * (1f / 64f)));
			Add(Vector2.MultiplyAddEstimate(x, y, z));
			Add(Vector2.FusedMultiplyAdd(x, y, z));
			Add(Vector2.Transform(x, matrix32));
			Add(Vector2.TransformNormal(x, matrix32));
			Add(Vector2.Transform(x, matrix));
			Add(Vector2.TransformNormal(x, matrix));
			Add(Vector2.Transform(x, rotation));
			Add(Vector2.Hypot(x, y));
			Add(Vector2.SquareRoot(Vector2.Abs(x)));
			Add(Vector2.Sum(x * y / z));
			Add(Vector2.DegreesToRadians(x));
			Add(Vector2.RadiansToDegrees(x));
		}
		Sum("random Vector2");
	}

	// ---- Vector3 ----

	private static void TestVector3()
	{
		Console.WriteLine("-- Vector3");

		Vector3 a = new Vector3(1.1f, -2.2f, 3.3f);
		Vector3 b = new Vector3(-0.7f, 0.9f, 4.6f);
		Vector3 c = new Vector3(5.5f, 0.25f, -1.3f);
		float zero = 0f;
		Vector3 special = new Vector3(zero / zero, -zero, 1f / zero);
		Vector3 special2 = new Vector3(-1f / zero, 1e-40f, 2f);
		Matrix4x4 m = SampleMatrix();
		Quaternion q = SampleQuaternion();

		Create3();

		P("a[0]", a[0]);
		P("a[1]", a[1]);
		P("a[2]", a[2]);
		Vector3 indexed = a;
		indexed[2] = 5f;
		indexed[0] += 1f;
		P("indexer set", indexed);
		try
		{
			P("a[3]", a[3]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[3] throws ArgumentOutOfRangeException");
		}
		try
		{
			indexed[3] = 1f;
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[3] = throws ArgumentOutOfRangeException");
		}
		try
		{
			P("new(short span)", new Vector3(new float[2]));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("new(short span) throws ArgumentOutOfRangeException");
		}

		Operators3(a, b, special, special2);
		Bits3(a, b);
		Arithmetic3(a, b, c);
		Functions3(a, b, c, special);

		M("Equals", Vector3.Equals(a, new Vector3(1.1f, 0f, 3.3f)));
		M("GreaterThan", Vector3.GreaterThan(a, b));
		M("GreaterThanOrEqual", Vector3.GreaterThanOrEqual(a, new Vector3(1.1f, 0f, 9f)));
		M("LessThan", Vector3.LessThan(a, b));
		M("LessThanOrEqual", Vector3.LessThanOrEqual(a, new Vector3(1.1f, 0f, 9f)));
		P("EqualsAll", Vector3.EqualsAll(a, a));
		P("EqualsAny", Vector3.EqualsAny(a, new Vector3(1.1f, 0f, 0f)));
		P("GreaterThanAny", Vector3.GreaterThanAny(a, b));
		P("GreaterThanOrEqualAny", Vector3.GreaterThanOrEqualAny(a, b));
		P("LessThanAll", Vector3.LessThanAll(a, b));
		P("LessThanAny", Vector3.LessThanAny(a, b));
		P("LessThanOrEqualAll", Vector3.LessThanOrEqualAll(a, b));
		P("LessThanOrEqualAny", Vector3.LessThanOrEqualAny(a, b));
		M("IsNaN", Vector3.IsNaN(special));
		M("IsFinite", Vector3.IsFinite(special2));
		M("IsInfinity", Vector3.IsInfinity(special2));
		M("IsPositiveInfinity", Vector3.IsPositiveInfinity(special));
		M("IsNegativeInfinity", Vector3.IsNegativeInfinity(special2));
		M("IsNegative", Vector3.IsNegative(special2));
		M("IsPositive", Vector3.IsPositive(a));
		M("IsZero", Vector3.IsZero(special));
		M("IsNormal", Vector3.IsNormal(special2));
		M("IsSubnormal", Vector3.IsSubnormal(special2));
		M("IsInteger", Vector3.IsInteger(new Vector3(3f, 3.5f, -2f)));
		M("IsEvenInteger", Vector3.IsEvenInteger(new Vector3(4f, 3f, 2.5f)));
		M("IsOddInteger", Vector3.IsOddInteger(new Vector3(4f, 3f, 2.5f)));
		P("All", Vector3.All(new Vector3(2f), 2f));
		P("Any", Vector3.Any(a, 3.3f));
		P("None", Vector3.None(a, 3.3f));
		P("Count", Vector3.Count(new Vector3(2f, 3f, 2f), 2f));
		P("IndexOf", Vector3.IndexOf(a, 3.3f));
		P("IndexOf missing", Vector3.IndexOf(a, 9f));
		P("LastIndexOf", Vector3.LastIndexOf(new Vector3(2f, 2f, 1f), 2f));
		Vector3 mask = Vector3.GreaterThan(a, b);
		P("AllWhereAllBitsSet", Vector3.AllWhereAllBitsSet(mask));
		P("AnyWhereAllBitsSet", Vector3.AnyWhereAllBitsSet(mask));
		P("NoneWhereAllBitsSet", Vector3.NoneWhereAllBitsSet(mask));
		P("CountWhereAllBitsSet", Vector3.CountWhereAllBitsSet(mask));
		P("IndexOfWhereAllBitsSet", Vector3.IndexOfWhereAllBitsSet(mask));
		P("LastIndexOfWhereAllBitsSet", Vector3.LastIndexOfWhereAllBitsSet(mask));
		P("Shuffle", Vector3.Shuffle(a, 2, 0, 1));
		P("Shuffle out of range", Vector3.Shuffle(a, 1, 3, 0));

		Memory3(a, b, c);
		Transform3(a, m, q);
		Random3();
	}

	private static void Create3()
	{
		P("sizeof", sizeof(Vector3));
		P("new(value)", new Vector3(3f));
		P("new(Vector2, z)", new Vector3(new Vector2(1f, 2f), 3f));
		P("new(span)", new Vector3(new float[] { 9f, 8f, 7f, 6f }));
		P("Create(value)", Vector3.Create(4f));
		P("Create(Vector2, z)", Vector3.Create(new Vector2(1f, 2f), 3f));
		P("Create(x, y, z)", Vector3.Create(4f, 5f, 6f));
		P("Create(span)", Vector3.Create(new float[] { 9f, 8f, 7f }));
		P("CreateScalar", Vector3.CreateScalar(6f));
		P("CreateScalarUnsafe.X", Vector3.CreateScalarUnsafe(6f).X);
		P("Zero", Vector3.Zero);
		P("One", Vector3.One);
		P("UnitX", Vector3.UnitX);
		P("UnitY", Vector3.UnitY);
		P("UnitZ", Vector3.UnitZ);
		P("E", Vector3.E);
		P("Pi", Vector3.Pi);
		P("Tau", Vector3.Tau);
		P("Epsilon", Vector3.Epsilon);
		P("NaN", Vector3.NaN);
		P("NegativeInfinity", Vector3.NegativeInfinity);
		P("PositiveInfinity", Vector3.PositiveInfinity);
		P("NegativeZero", Vector3.NegativeZero);
		M("AllBitsSet", Vector3.AllBitsSet);
	}

	private static void Operators3(Vector3 a, Vector3 b, Vector3 special, Vector3 special2)
	{
		P("a + b", a + b);
		P("a - b", a - b);
		P("a * b", a * b);
		P("a * 3", a * 3.3f);
		P("3 * a", 3.3f * a);
		P("a / b", a / b);
		P("a / 3", a / 3.3f);
		P("-a", -a);
		P("-Zero", -Vector3.Zero);
		P("+a", +a);
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("NaN == NaN", special == special);
		P("NaN.Equals(NaN)", special.Equals(special));
		P("a.Equals(b)", a.Equals(b));
		P("a.Equals(object)", a.Equals((object)a));
		P("a.Equals(other object)", a.Equals((object)"a"));
		P("0 == -0", Vector3.Zero == Vector3.NegativeZero);
		P("hash codes", a.GetHashCode() == new Vector3(1.1f, -2.2f, 3.3f).GetHashCode());
		P("ToString", a.ToString());
		P("ToString(G)", a.ToString("G"));
		P("ToString special", special.ToString() + " " + special2.ToString());
	}

	private static void Bits3(Vector3 a, Vector3 b)
	{
		M("a & b", a & b);
		M("a | b", a | b);
		M("a ^ b", a ^ b);
		M("~a", ~a);
		M("a << 3", a << 3);
		M("a >> 3", a >> 3);
		M("a >>> 3", a >>> 3);
		M("BitwiseAnd", Vector3.BitwiseAnd(a, b));
		M("BitwiseOr", Vector3.BitwiseOr(a, b));
		M("Xor", Vector3.Xor(a, b));
		M("AndNot", Vector3.AndNot(a, b));
		M("OnesComplement", Vector3.OnesComplement(a));
		P("ConditionalSelect", Vector3.ConditionalSelect(Vector3.GreaterThan(a, b), a, b));
	}

	private static void Arithmetic3(Vector3 a, Vector3 b, Vector3 c)
	{
		P("Abs", Vector3.Abs(a));
		P("Add", Vector3.Add(a, b));
		P("Subtract", Vector3.Subtract(a, b));
		P("Multiply", Vector3.Multiply(a, b));
		P("Multiply(v, s)", Vector3.Multiply(a, 0.7f));
		P("Multiply(s, v)", Vector3.Multiply(0.7f, a));
		P("Divide", Vector3.Divide(a, b));
		P("Divide(v, s)", Vector3.Divide(a, 0.7f));
		P("Negate", Vector3.Negate(a));
		P("SquareRoot", Vector3.SquareRoot(Vector3.Abs(a)));
		P("MultiplyAddEstimate", Vector3.MultiplyAddEstimate(a, b, c));
		P("FusedMultiplyAdd", Vector3.FusedMultiplyAdd(a, b, c));
		P("Sum", Vector3.Sum(b));
		P("Dot", Vector3.Dot(a, b));
		P("Cross", Vector3.Cross(a, b));
		P("Cross(UnitX, UnitY)", Vector3.Cross(Vector3.UnitX, Vector3.UnitY));
		P("Distance", Vector3.Distance(a, b));
		P("DistanceSquared", Vector3.DistanceSquared(a, b));
		P("Length", b.Length());
		P("LengthSquared", b.LengthSquared());
		P("Normalize", Vector3.Normalize(b));
		P("Normalize(Zero)", Vector3.Normalize(Vector3.Zero));
		P("Reflect", Vector3.Reflect(a, Vector3.Normalize(b)));
		P("Lerp", Vector3.Lerp(a, b, 0.3f));
		P("Lerp(0)", Vector3.Lerp(a, b, 0f));
		P("Lerp(1)", Vector3.Lerp(a, b, 1f));
		P("Lerp(vector)", Vector3.Lerp(a, b, new Vector3(0.25f, 0.9f, -0.5f)));
	}

	private static void Functions3(Vector3 a, Vector3 b, Vector3 c, Vector3 special)
	{
		P("Min", Vector3.Min(a, b));
		P("Max", Vector3.Max(a, b));
		P("Clamp", Vector3.Clamp(c, Vector3.Min(a, b), Vector3.Max(a, b)));
		P("Min(NaN, -0, inf)", Vector3.Min(special, new Vector3(1f, 0f, 5f)));
		P("Max(NaN, -0, inf)", Vector3.Max(special, new Vector3(1f, 0f, 5f)));
		P("MinNumber", Vector3.MinNumber(special, new Vector3(1f, 0f, 5f)));
		P("MaxNumber", Vector3.MaxNumber(special, new Vector3(1f, 0f, 5f)));
		P("MinNative", Vector3.MinNative(a, b));
		P("MaxNative", Vector3.MaxNative(a, b));
		P("ClampNative", Vector3.ClampNative(c, Vector3.Min(a, b), Vector3.Max(a, b)));
		P("MinMagnitude", Vector3.MinMagnitude(a, c));
		P("MaxMagnitude", Vector3.MaxMagnitude(a, c));
		P("MinMagnitudeNumber", Vector3.MinMagnitudeNumber(special, c));
		P("MaxMagnitudeNumber", Vector3.MaxMagnitudeNumber(special, c));
		P("CopySign", Vector3.CopySign(a, c));
		P("Round", Vector3.Round(new Vector3(2.5f, -3.5f, 0.4f)));
		P("Round(AwayFromZero)", Vector3.Round(new Vector3(2.5f, -3.5f, 0.4f), MidpointRounding.AwayFromZero));
		P("Round(ToPositiveInfinity)", Vector3.Round(new Vector3(2.5f, -3.5f, 0.4f), MidpointRounding.ToPositiveInfinity));
		P("Truncate", Vector3.Truncate(new Vector3(2.7f, -3.7f, 0.4f)));
		P("DegreesToRadians", Vector3.DegreesToRadians(new Vector3(90f, -37.5f, 180f)));
		P("RadiansToDegrees", Vector3.RadiansToDegrees(a));
		P("Hypot", Vector3.Hypot(a, b));
		A("Sin", Vector3.Sin(a));
		A("Cos", Vector3.Cos(a));
		(Vector3 sin, Vector3 cos) = Vector3.SinCos(b);
		A("SinCos sin", sin);
		A("SinCos cos", cos);
		A("Exp", Vector3.Exp(a));
		A("Log", Vector3.Log(Vector3.Abs(b)));
		A("Log2", Vector3.Log2(Vector3.Abs(b)));
	}

	private static void Memory3(Vector3 a, Vector3 b, Vector3 c)
	{
		float[] array = new float[8];
		a.CopyTo(array);
		b.CopyTo(array, 4);
		Span<float> span = new float[4];
		c.CopyTo(span);
		P("CopyTo", new Vector3(array[0], array[1], array[2]) + new Vector3(array[4], array[5], array[6]) + new Vector3(span[0], span[1], span[2]));
		P("TryCopyTo", a.TryCopyTo(span));
		P("TryCopyTo short", a.TryCopyTo(span.Slice(2)));
		fixed (float* pointer = array)
		{
			P("Load", Vector3.Load(pointer + 4));
		}
		P("LoadUnsafe", Vector3.LoadUnsafe(ref array[0]));
		P("LoadUnsafe offset", Vector3.LoadUnsafe(ref array[0], 4));
	}

	private static void Transform3(Vector3 a, Matrix4x4 m, Quaternion q)
	{
		P("Transform(Matrix4x4)", Vector3.Transform(a, m));
		P("Transform(Quaternion)", Vector3.Transform(a, q));
		P("TransformNormal(Matrix4x4)", Vector3.TransformNormal(a, m));
	}

	private static void Random3()
	{
		seed = 30;
		for (int i = 0; i < 300; i++)
		{
			Vector3 x = NextVector3();
			Vector3 y = NextVector3();
			Vector3 z = NextVector3();
			float t = NextFloat() * (1f / 64f);
			Matrix4x4 matrix = NextMatrix4x4();
			Quaternion rotation = Quaternion.Normalize(NextQuaternion());
			Add(Vector3.Dot(x, y));
			Add(Vector3.Cross(x, y));
			Add(x.Length());
			Add(x.LengthSquared());
			Add(Vector3.Distance(x, y));
			Add(Vector3.DistanceSquared(x, y));
			Add(Vector3.Normalize(x));
			Add(Vector3.Reflect(x, Vector3.Normalize(y)));
			Add(Vector3.Lerp(x, y, t));
			Add(Vector3.Lerp(x, y, z * (1f / 64f)));
			Add(Vector3.MultiplyAddEstimate(x, y, z));
			Add(Vector3.FusedMultiplyAdd(x, y, z));
			Add(Vector3.Transform(x, matrix));
			Add(Vector3.TransformNormal(x, matrix));
			Add(Vector3.Transform(x, rotation));
			Add(Vector3.Hypot(x, y));
			Add(Vector3.SquareRoot(Vector3.Abs(x)));
			Add(Vector3.Sum(x * y / z));
			Add(Vector3.DegreesToRadians(x));
			Add(Vector3.RadiansToDegrees(x));
		}
		Sum("random Vector3");
	}

	// ---- Vector4 ----

	private static void TestVector4()
	{
		Console.WriteLine("-- Vector4");

		Vector4 a = new Vector4(1.1f, -2.2f, 3.3f, -4.4f);
		Vector4 b = new Vector4(0.13f, 5.7f, -0.9f, 2.6f);
		Vector4 c = new Vector4(-3.1f, 0.6f, 2.9f, 7.7f);
		float zero = 0f;
		Vector4 special = new Vector4(zero / zero, -zero, 1f / zero, -1f / zero);
		Vector4 special2 = new Vector4(-1f / zero, 1e-40f, 2f, zero);
		Matrix4x4 m = SampleMatrix();
		Quaternion q = SampleQuaternion();

		Create4();

		P("a[0]", a[0]);
		P("a[3]", a[3]);
		Vector4 indexed = a;
		indexed[3] = 5f;
		indexed[1] += 1f;
		P("indexer set", indexed);
		try
		{
			P("a[4]", a[4]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[4] throws ArgumentOutOfRangeException");
		}
		try
		{
			indexed[4] = 1f;
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[4] = throws ArgumentOutOfRangeException");
		}
		try
		{
			P("new(short span)", new Vector4(new float[3]));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("new(short span) throws ArgumentOutOfRangeException");
		}

		Operators4(a, b, special, special2);
		Bits4(a, b);
		Arithmetic4(a, b, c);
		Functions4(a, b, c, special);

		M("Equals", Vector4.Equals(a, new Vector4(1.1f, 0f, 3.3f, 0f)));
		M("GreaterThan", Vector4.GreaterThan(a, b));
		M("GreaterThanOrEqual", Vector4.GreaterThanOrEqual(a, new Vector4(1.1f, 0f, 9f, -9f)));
		M("LessThan", Vector4.LessThan(a, b));
		M("LessThanOrEqual", Vector4.LessThanOrEqual(a, new Vector4(1.1f, 0f, 9f, -9f)));
		P("EqualsAll", Vector4.EqualsAll(a, a));
		P("EqualsAny", Vector4.EqualsAny(a, new Vector4(0f, 0f, 0f, -4.4f)));
		P("GreaterThanAll", Vector4.GreaterThanAll(a, b));
		P("GreaterThanAll true", Vector4.GreaterThanAll(Vector4.Abs(a), Vector4.Zero));
		P("GreaterThanAny", Vector4.GreaterThanAny(a, b));
		P("GreaterThanOrEqualAll", Vector4.GreaterThanOrEqualAll(a, a));
		P("GreaterThanOrEqualAny", Vector4.GreaterThanOrEqualAny(a, b));
		P("LessThanAll", Vector4.LessThanAll(a, b));
		P("LessThanAll true", Vector4.LessThanAll(-Vector4.Abs(a), Vector4.Zero));
		P("LessThanAny", Vector4.LessThanAny(a, b));
		P("LessThanOrEqualAll", Vector4.LessThanOrEqualAll(a, a));
		P("LessThanOrEqualAny", Vector4.LessThanOrEqualAny(a, b));
		M("IsNaN", Vector4.IsNaN(special));
		M("IsFinite", Vector4.IsFinite(special2));
		M("IsInfinity", Vector4.IsInfinity(special2));
		M("IsPositiveInfinity", Vector4.IsPositiveInfinity(special));
		M("IsNegativeInfinity", Vector4.IsNegativeInfinity(special));
		M("IsNegative", Vector4.IsNegative(special2));
		M("IsPositive", Vector4.IsPositive(a));
		M("IsZero", Vector4.IsZero(special2));
		M("IsNormal", Vector4.IsNormal(special2));
		M("IsSubnormal", Vector4.IsSubnormal(special2));
		M("IsInteger", Vector4.IsInteger(new Vector4(3f, 3.5f, -2f, 0f)));
		M("IsEvenInteger", Vector4.IsEvenInteger(new Vector4(4f, 3f, 2.5f, 0f)));
		M("IsOddInteger", Vector4.IsOddInteger(new Vector4(4f, 3f, 2.5f, -1f)));
		P("All", Vector4.All(new Vector4(2f), 2f));
		P("Any", Vector4.Any(a, -4.4f));
		P("None", Vector4.None(a, -4.4f));
		P("Count", Vector4.Count(new Vector4(2f, 3f, 2f, 2f), 2f));
		P("IndexOf", Vector4.IndexOf(a, -4.4f));
		P("IndexOf missing", Vector4.IndexOf(a, 9f));
		P("LastIndexOf", Vector4.LastIndexOf(new Vector4(2f, 2f, 2f, 1f), 2f));
		Vector4 mask = Vector4.GreaterThan(a, b);
		P("AllWhereAllBitsSet", Vector4.AllWhereAllBitsSet(mask));
		P("AnyWhereAllBitsSet", Vector4.AnyWhereAllBitsSet(mask));
		P("NoneWhereAllBitsSet", Vector4.NoneWhereAllBitsSet(mask));
		P("CountWhereAllBitsSet", Vector4.CountWhereAllBitsSet(mask));
		P("IndexOfWhereAllBitsSet", Vector4.IndexOfWhereAllBitsSet(mask));
		P("LastIndexOfWhereAllBitsSet", Vector4.LastIndexOfWhereAllBitsSet(mask));
		P("Shuffle", Vector4.Shuffle(a, 3, 2, 0, 1));
		P("Shuffle out of range", Vector4.Shuffle(a, 1, 4, 0, 200));

		Memory4(a, b, c);
		Transform4(a, m, q);
		Random4();
	}

	private static void Create4()
	{
		P("sizeof", sizeof(Vector4));
		P("new(value)", new Vector4(3f));
		P("new(Vector2, z, w)", new Vector4(new Vector2(1f, 2f), 3f, 4f));
		P("new(Vector3, w)", new Vector4(new Vector3(1f, 2f, 3f), 4f));
		P("new(span)", new Vector4(new float[] { 9f, 8f, 7f, 6f, 5f }));
		P("Create(value)", Vector4.Create(4f));
		P("Create(Vector2, z, w)", Vector4.Create(new Vector2(1f, 2f), 3f, 4f));
		P("Create(Vector3, w)", Vector4.Create(new Vector3(1f, 2f, 3f), 4f));
		P("Create(x, y, z, w)", Vector4.Create(4f, 5f, 6f, 7f));
		P("Create(span)", Vector4.Create(new float[] { 9f, 8f, 7f, 6f }));
		P("CreateScalar", Vector4.CreateScalar(6f));
		P("CreateScalarUnsafe.X", Vector4.CreateScalarUnsafe(6f).X);
		P("Zero", Vector4.Zero);
		P("One", Vector4.One);
		P("UnitX", Vector4.UnitX);
		P("UnitY", Vector4.UnitY);
		P("UnitZ", Vector4.UnitZ);
		P("UnitW", Vector4.UnitW);
		P("E", Vector4.E);
		P("Pi", Vector4.Pi);
		P("Tau", Vector4.Tau);
		P("Epsilon", Vector4.Epsilon);
		P("NaN", Vector4.NaN);
		P("NegativeInfinity", Vector4.NegativeInfinity);
		P("PositiveInfinity", Vector4.PositiveInfinity);
		P("NegativeZero", Vector4.NegativeZero);
		M("AllBitsSet", Vector4.AllBitsSet);
	}

	private static void Operators4(Vector4 a, Vector4 b, Vector4 special, Vector4 special2)
	{
		P("a + b", a + b);
		P("a - b", a - b);
		P("a * b", a * b);
		P("a * 3", a * 3.3f);
		P("3 * a", 3.3f * a);
		P("a / b", a / b);
		P("a / 3", a / 3.3f);
		P("-a", -a);
		P("-Zero", -Vector4.Zero);
		P("+a", +a);
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("NaN == NaN", special == special);
		P("NaN.Equals(NaN)", special.Equals(special));
		P("a.Equals(b)", a.Equals(b));
		P("a.Equals(object)", a.Equals((object)a));
		P("a.Equals(other object)", a.Equals((object)"a"));
		P("0 == -0", Vector4.Zero == Vector4.NegativeZero);
		P("hash codes", a.GetHashCode() == new Vector4(1.1f, -2.2f, 3.3f, -4.4f).GetHashCode());
		P("ToString", a.ToString());
		P("ToString(G)", a.ToString("G"));
		P("ToString special", special.ToString() + " " + special2.ToString());
	}

	private static void Bits4(Vector4 a, Vector4 b)
	{
		M("a & b", a & b);
		M("a | b", a | b);
		M("a ^ b", a ^ b);
		M("~a", ~a);
		M("a << 3", a << 3);
		M("a >> 3", a >> 3);
		M("a >>> 3", a >>> 3);
		M("BitwiseAnd", Vector4.BitwiseAnd(a, b));
		M("BitwiseOr", Vector4.BitwiseOr(a, b));
		M("Xor", Vector4.Xor(a, b));
		M("AndNot", Vector4.AndNot(a, b));
		M("OnesComplement", Vector4.OnesComplement(a));
		P("ConditionalSelect", Vector4.ConditionalSelect(Vector4.GreaterThan(a, b), a, b));
	}

	private static void Arithmetic4(Vector4 a, Vector4 b, Vector4 c)
	{
		P("Abs", Vector4.Abs(a));
		P("Add", Vector4.Add(a, b));
		P("Subtract", Vector4.Subtract(a, b));
		P("Multiply", Vector4.Multiply(a, b));
		P("Multiply(v, s)", Vector4.Multiply(a, 0.7f));
		P("Multiply(s, v)", Vector4.Multiply(0.7f, a));
		P("Divide", Vector4.Divide(a, b));
		P("Divide(v, s)", Vector4.Divide(a, 0.7f));
		P("Negate", Vector4.Negate(a));
		P("SquareRoot", Vector4.SquareRoot(Vector4.Abs(a)));
		P("MultiplyAddEstimate", Vector4.MultiplyAddEstimate(a, b, c));
		P("FusedMultiplyAdd", Vector4.FusedMultiplyAdd(a, b, c));
		P("Sum", Vector4.Sum(b));
		P("Dot", Vector4.Dot(a, b));
		P("Cross", Vector4.Cross(a, b));
		P("Distance", Vector4.Distance(a, b));
		P("DistanceSquared", Vector4.DistanceSquared(a, b));
		P("Length", b.Length());
		P("LengthSquared", b.LengthSquared());
		P("Normalize", Vector4.Normalize(b));
		P("Normalize(Zero)", Vector4.Normalize(Vector4.Zero));
		P("Lerp", Vector4.Lerp(a, b, 0.3f));
		P("Lerp(0)", Vector4.Lerp(a, b, 0f));
		P("Lerp(1)", Vector4.Lerp(a, b, 1f));
		P("Lerp(vector)", Vector4.Lerp(a, b, new Vector4(0.25f, 0.9f, -0.5f, 2f)));
	}

	private static void Functions4(Vector4 a, Vector4 b, Vector4 c, Vector4 special)
	{
		P("Min", Vector4.Min(a, b));
		P("Max", Vector4.Max(a, b));
		P("Clamp", Vector4.Clamp(c, Vector4.Min(a, b), Vector4.Max(a, b)));
		P("Min(special)", Vector4.Min(special, new Vector4(1f, 0f, 5f, 5f)));
		P("Max(special)", Vector4.Max(special, new Vector4(1f, 0f, 5f, 5f)));
		P("MinNumber", Vector4.MinNumber(special, new Vector4(1f, 0f, 5f, 5f)));
		P("MaxNumber", Vector4.MaxNumber(special, new Vector4(1f, 0f, 5f, 5f)));
		P("MinNative", Vector4.MinNative(a, b));
		P("MaxNative", Vector4.MaxNative(a, b));
		P("ClampNative", Vector4.ClampNative(c, Vector4.Min(a, b), Vector4.Max(a, b)));
		P("MinMagnitude", Vector4.MinMagnitude(a, c));
		P("MaxMagnitude", Vector4.MaxMagnitude(a, c));
		P("MinMagnitudeNumber", Vector4.MinMagnitudeNumber(special, c));
		P("MaxMagnitudeNumber", Vector4.MaxMagnitudeNumber(special, c));
		P("CopySign", Vector4.CopySign(a, c));
		P("Round", Vector4.Round(new Vector4(2.5f, -3.5f, 0.4f, -0.6f)));
		P("Round(AwayFromZero)", Vector4.Round(new Vector4(2.5f, -3.5f, 0.4f, -0.5f), MidpointRounding.AwayFromZero));
		P("Round(ToNegativeInfinity)", Vector4.Round(new Vector4(2.5f, -3.5f, 0.4f, -0.5f), MidpointRounding.ToNegativeInfinity));
		P("Truncate", Vector4.Truncate(new Vector4(2.7f, -3.7f, 0.4f, -0.6f)));
		P("DegreesToRadians", Vector4.DegreesToRadians(new Vector4(90f, -37.5f, 180f, 1f)));
		P("RadiansToDegrees", Vector4.RadiansToDegrees(a));
		P("Hypot", Vector4.Hypot(a, b));
		A("Sin", Vector4.Sin(a));
		A("Cos", Vector4.Cos(a));
		(Vector4 sin, Vector4 cos) = Vector4.SinCos(b);
		A("SinCos sin", sin);
		A("SinCos cos", cos);
		A("Exp", Vector4.Exp(a));
		A("Log", Vector4.Log(Vector4.Abs(b)));
		A("Log2", Vector4.Log2(Vector4.Abs(b)));
	}

	private static void Memory4(Vector4 a, Vector4 b, Vector4 c)
	{
		float[] array = new float[9];
		a.CopyTo(array);
		b.CopyTo(array, 5);
		Span<float> span = new float[5];
		c.CopyTo(span);
		P("CopyTo", new Vector4(array[0], array[1], array[2], array[3]) + new Vector4(array[5], array[6], array[7], array[8]) + new Vector4(span[0], span[1], span[2], span[3]));
		P("TryCopyTo", a.TryCopyTo(span));
		P("TryCopyTo short", a.TryCopyTo(span.Slice(2)));
		fixed (float* pointer = array)
		{
			P("Load", Vector4.Load(pointer + 5));
		}
		P("LoadUnsafe", Vector4.LoadUnsafe(ref array[0]));
		P("LoadUnsafe offset", Vector4.LoadUnsafe(ref array[0], 5));
	}

	private static void Transform4(Vector4 a, Matrix4x4 m, Quaternion q)
	{
		P("Transform(Vector2, Matrix4x4)", Vector4.Transform(new Vector2(1.5f, -2.25f), m));
		P("Transform(Vector3, Matrix4x4)", Vector4.Transform(new Vector3(1.1f, -2.2f, 3.3f), m));
		P("Transform(Vector4, Matrix4x4)", Vector4.Transform(a, m));
		P("Transform(Vector2, Quaternion)", Vector4.Transform(new Vector2(1.5f, -2.25f), q));
		P("Transform(Vector3, Quaternion)", Vector4.Transform(new Vector3(1.1f, -2.2f, 3.3f), q));
		P("Transform(Vector4, Quaternion)", Vector4.Transform(a, q));
	}

	private static void Random4()
	{
		seed = 40;
		for (int i = 0; i < 300; i++)
		{
			Vector4 x = NextVector4();
			Vector4 y = NextVector4();
			Vector4 z = NextVector4();
			float t = NextFloat() * (1f / 64f);
			Matrix4x4 matrix = NextMatrix4x4();
			Quaternion rotation = Quaternion.Normalize(NextQuaternion());
			Add(Vector4.Dot(x, y));
			Add(Vector4.Cross(x, y));
			Add(x.Length());
			Add(x.LengthSquared());
			Add(Vector4.Distance(x, y));
			Add(Vector4.DistanceSquared(x, y));
			Add(Vector4.Normalize(x));
			Add(Vector4.Lerp(x, y, t));
			Add(Vector4.Lerp(x, y, z * (1f / 64f)));
			Add(Vector4.MultiplyAddEstimate(x, y, z));
			Add(Vector4.FusedMultiplyAdd(x, y, z));
			Add(Vector4.Transform(x, matrix));
			Add(Vector4.Transform(new Vector3(x.X, x.Y, x.Z), matrix));
			Add(Vector4.Transform(new Vector2(x.X, x.Y), matrix));
			Add(Vector4.Transform(x, rotation));
			Add(Vector4.Transform(new Vector3(x.X, x.Y, x.Z), rotation));
			Add(Vector4.Transform(new Vector2(x.X, x.Y), rotation));
			Add(Vector4.Hypot(x, y));
			Add(Vector4.SquareRoot(Vector4.Abs(x)));
			Add(Vector4.Sum(x * y / z));
			Add(Vector4.DegreesToRadians(x));
			Add(Vector4.RadiansToDegrees(x));
		}
		Sum("random Vector4");
	}

	// ---- Quaternion ----

	private static void TestQuaternion()
	{
		Console.WriteLine("-- Quaternion");

		Quaternion a = new Quaternion(0.3f, -0.5f, 0.2f, 0.8f);
		Quaternion b = new Quaternion(new Vector3(-0.1f, 0.7f, 0.4f), 0.6f);
		float zero = 0f;

		P("sizeof", sizeof(Quaternion));
		P("a", a);
		P("b", b);
		P("Create", Quaternion.Create(1f, 2f, 3f, 4f));
		P("Create(Vector3, w)", Quaternion.Create(new Vector3(1f, 2f, 3f), 4f));
		P("Zero", Quaternion.Zero);
		P("Identity", Quaternion.Identity);
		P("Identity.IsIdentity", Quaternion.Identity.IsIdentity);
		P("a.IsIdentity", a.IsIdentity);
		P("a[0]", a[0]);
		P("a[3]", a[3]);
		Quaternion indexed = a;
		indexed[2] = 9f;
		P("indexer set", indexed);
		try
		{
			P("a[4]", a[4]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[4] throws ArgumentOutOfRangeException");
		}

		P("a + b", a + b);
		P("a - b", a - b);
		P("-a", -a);
		P("a * b", a * b);
		P("a * 2.5", a * 2.5f);
		P("a / b", a / b);
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("Add", Quaternion.Add(a, b));
		P("Subtract", Quaternion.Subtract(a, b));
		P("Multiply", Quaternion.Multiply(a, b));
		P("Multiply(q, s)", Quaternion.Multiply(a, 2.5f));
		P("Divide", Quaternion.Divide(a, b));
		P("Negate", Quaternion.Negate(a));
		P("Concatenate", Quaternion.Concatenate(a, b));
		P("Conjugate", Quaternion.Conjugate(a));
		P("Dot", Quaternion.Dot(a, b));
		P("Inverse", Quaternion.Inverse(a));
		P("Inverse(Zero)", Quaternion.Inverse(Quaternion.Zero));
		P("Normalize", Quaternion.Normalize(a));
		P("Length", a.Length());
		P("LengthSquared", a.LengthSquared());
		P("Lerp", Quaternion.Lerp(a, b, 0.3f));
		P("Lerp(far)", Quaternion.Lerp(a, -b, 0.3f));
		A("Slerp", Quaternion.Slerp(Quaternion.Normalize(a), Quaternion.Normalize(b), 0.3f));
		A("Slerp(far)", Quaternion.Slerp(Quaternion.Normalize(a), Quaternion.Normalize(-b), 0.3f));
		A("Slerp(same)", Quaternion.Slerp(Quaternion.Normalize(a), Quaternion.Normalize(a), 0.3f));
		A("CreateFromAxisAngle", Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1f, 2f, 3f)), 0.7f));
		A("CreateFromYawPitchRoll", Quaternion.CreateFromYawPitchRoll(0.4f, -0.3f, 1.2f));
		P("CreateFromAxisAngle(0)", Quaternion.CreateFromAxisAngle(Vector3.UnitX, zero));
		P("CreateFromYawPitchRoll(0)", Quaternion.CreateFromYawPitchRoll(zero, zero, zero));
		P("CreateFromRotationMatrix", Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(a))));
		P("CreateFromRotationMatrix(Identity)", Quaternion.CreateFromRotationMatrix(Matrix4x4.Identity));
		P("CreateFromRotationMatrix(x)", Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateFromQuaternion(new Quaternion(1f, 0f, 0f, 0f))));
		P("CreateFromRotationMatrix(y)", Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateFromQuaternion(new Quaternion(0f, 1f, 0f, 0f))));
		P("CreateFromRotationMatrix(z)", Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateFromQuaternion(new Quaternion(0f, 0f, 1f, 0f))));
		P("Equals", a.Equals(new Quaternion(0.3f, -0.5f, 0.2f, 0.8f)));
		P("Equals(object)", a.Equals((object)b));
		P("hash codes", a.GetHashCode() == new Quaternion(0.3f, -0.5f, 0.2f, 0.8f).GetHashCode());
		P("ToString", a.ToString());

		seed = 50;
		for (int i = 0; i < 300; i++)
		{
			Quaternion x = NextQuaternion();
			Quaternion y = NextQuaternion();
			float t = NextFloat() * (1f / 64f);
			Add(x * y);
			Add(x / y);
			Add(Quaternion.Concatenate(x, y));
			Add(Quaternion.Normalize(x));
			Add(Quaternion.Inverse(x));
			Add(Quaternion.Lerp(x, y, t));
			Add(Quaternion.Dot(x, y));
			Add(x.Length());
			Add(Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(x))));
			Add(Matrix4x4.CreateFromQuaternion(x));
		}
		Sum("random Quaternion");
	}

	// ---- Plane ----

	private static void TestPlane()
	{
		Console.WriteLine("-- Plane");

		Plane a = new Plane(1.5f, -2.5f, 0.5f, 3f);
		Plane b = new Plane(new Vector3(0.2f, 0.4f, -0.9f), -1.5f);
		Matrix4x4 m = SampleMatrix();
		Quaternion q = SampleQuaternion();

		P("sizeof", sizeof(Plane));
		P("a", a);
		P("b", b);
		P("new(Vector4)", new Plane(new Vector4(1f, 2f, 3f, 4f)));
		P("Create", Plane.Create(1f, 2f, 3f, 4f));
		P("Create(Vector3, d)", Plane.Create(new Vector3(1f, 2f, 3f), 4f));
		P("Create(Vector4)", Plane.Create(new Vector4(1f, 2f, 3f, 4f)));
		P("Normal", a.Normal);
		P("D", a.D);
		P("CreateFromVertices", Plane.CreateFromVertices(new Vector3(1.1f, 0.2f, 0.3f), new Vector3(-0.4f, 2.5f, 0.6f), new Vector3(0.7f, -0.8f, 3.9f)));
		P("Dot", Plane.Dot(a, new Vector4(0.3f, 0.6f, -0.7f, 1.1f)));
		P("DotCoordinate", Plane.DotCoordinate(a, new Vector3(0.3f, 0.6f, -0.7f)));
		P("DotNormal", Plane.DotNormal(a, new Vector3(0.3f, 0.6f, -0.7f)));
		P("Normalize", Plane.Normalize(a));
		P("Normalize(normalized)", Plane.Normalize(new Plane(0f, 1f, 0f, 5f)));
		P("Transform(Matrix4x4)", Plane.Transform(Plane.Normalize(a), m));
		P("Transform(Quaternion)", Plane.Transform(Plane.Normalize(a), q));
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("Equals", a.Equals(new Plane(1.5f, -2.5f, 0.5f, 3f)));
		P("Equals(object)", a.Equals((object)b));
		P("hash codes", a.GetHashCode() == new Plane(1.5f, -2.5f, 0.5f, 3f).GetHashCode());
		P("ToString", a.ToString());

		seed = 60;
		for (int i = 0; i < 300; i++)
		{
			Vector3 x = NextVector3();
			Vector3 y = NextVector3();
			Vector3 z = NextVector3();
			Vector4 w = NextVector4();
			Matrix4x4 matrix = NextMatrix4x4();
			Quaternion rotation = Quaternion.Normalize(NextQuaternion());
			Plane plane = Plane.CreateFromVertices(x, y, z);
			Add(plane);
			Add(Plane.Normalize(new Plane(w)));
			Add(Plane.Dot(plane, w));
			Add(Plane.DotCoordinate(plane, x + y));
			Add(Plane.DotNormal(plane, x + y));
			Add(Plane.Transform(plane, matrix));
			Add(Plane.Transform(plane, rotation));
		}
		Sum("random Plane");
	}

	// ---- Matrix3x2 ----

	private static void TestMatrix3x2()
	{
		Console.WriteLine("-- Matrix3x2");

		Matrix3x2 a = SampleMatrix3x2();
		Matrix3x2 b = new Matrix3x2(0.7f, -0.3f, 0.4f, 0.9f, -2.5f, 3.5f);
		Vector2 center = new Vector2(1.5f, -2.5f);

		P("sizeof", sizeof(Matrix3x2));
		P("a", a);
		P("Identity", Matrix3x2.Identity);
		P("Identity.IsIdentity", Matrix3x2.Identity.IsIdentity);
		P("a.IsIdentity", a.IsIdentity);
		P("Translation", a.Translation);
		Matrix3x2 changed = a;
		changed.Translation = new Vector2(7f, 8f);
		changed.X = new Vector2(1f, 2f);
		changed.Y = new Vector2(3f, 4f);
		P("set rows", changed);
		changed.Z = new Vector2(5f, 6f);
		changed[1] = new Vector2(9f, 10f);
		changed[2, 1] = 11f;
		changed[0, 0] = 12f;
		P("set indexers", changed);
		P("X", a.X);
		P("Y", a.Y);
		P("Z", a.Z);
		P("a[1]", a[1]);
		P("a[2, 0]", a[2, 0]);
		P("GetElement", a.GetElement(1, 1));
		P("GetRow", a.GetRow(2));
		P("WithElement", a.WithElement(0, 1, 9f));
		P("WithRow", a.WithRow(1, new Vector2(8f, 9f)));
		try
		{
			P("a[3]", a[3]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[3] throws ArgumentOutOfRangeException");
		}
		try
		{
			P("a[0, 2]", a[0, 2]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[0, 2] throws ArgumentOutOfRangeException");
		}

		P("a + b", a + b);
		P("a - b", a - b);
		P("-a", -a);
		P("a * b", a * b);
		P("a * 2.5", a * 2.5f);
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("Add", Matrix3x2.Add(a, b));
		P("Subtract", Matrix3x2.Subtract(a, b));
		P("Multiply", Matrix3x2.Multiply(a, b));
		P("Multiply(m, s)", Matrix3x2.Multiply(a, 2.5f));
		P("Negate", Matrix3x2.Negate(a));
		P("Create(value)", Matrix3x2.Create(2f));
		P("Create(Vector2)", Matrix3x2.Create(new Vector2(1f, 2f)));
		P("Create(rows)", Matrix3x2.Create(new Vector2(1f, 2f), new Vector2(3f, 4f), new Vector2(5f, 6f)));
		P("Create(elements)", Matrix3x2.Create(1f, 2f, 3f, 4f, 5f, 6f));
		P("CreateRotation(0)", Matrix3x2.CreateRotation(0f));
		P("CreateRotation(Pi / 2)", Matrix3x2.CreateRotation(MathF.PI / 2f));
		P("CreateRotation(Pi)", Matrix3x2.CreateRotation(MathF.PI));
		P("CreateRotation(-Pi / 2)", Matrix3x2.CreateRotation(-MathF.PI / 2f));
		P("CreateRotation(Pi / 2, center)", Matrix3x2.CreateRotation(MathF.PI / 2f, center));
		A("CreateRotation(0.7)", Matrix3x2.CreateRotation(0.7f));
		A("CreateRotation(0.7, center)", Matrix3x2.CreateRotation(0.7f, center));
		A("CreateRotation(10)", Matrix3x2.CreateRotation(10f));
		P("CreateScale(Vector2)", Matrix3x2.CreateScale(new Vector2(2f, 3f)));
		P("CreateScale(x, y)", Matrix3x2.CreateScale(2f, 3f));
		P("CreateScale(x, y, center)", Matrix3x2.CreateScale(2.2f, 3.3f, center));
		P("CreateScale(Vector2, center)", Matrix3x2.CreateScale(new Vector2(2.2f, 3.3f), center));
		P("CreateScale(scale)", Matrix3x2.CreateScale(2f));
		P("CreateScale(scale, center)", Matrix3x2.CreateScale(2.2f, center));
		A("CreateSkew", Matrix3x2.CreateSkew(0.3f, -0.4f));
		A("CreateSkew(center)", Matrix3x2.CreateSkew(0.3f, -0.4f, center));
		P("CreateSkew(0)", Matrix3x2.CreateSkew(0f, 0f));
		P("CreateTranslation(Vector2)", Matrix3x2.CreateTranslation(center));
		P("CreateTranslation(x, y)", Matrix3x2.CreateTranslation(3f, 4f));
		bool inverted = Matrix3x2.Invert(a, out Matrix3x2 inverse);
		P("Invert", inverted);
		P("inverse", inverse);
		inverted = Matrix3x2.Invert(new Matrix3x2(1f, 2f, 2f, 4f, 0f, 0f), out inverse);
		P("Invert(singular)", inverted);
		P("inverse(singular)", inverse);
		P("Lerp", Matrix3x2.Lerp(a, b, 0.3f));
		P("GetDeterminant", a.GetDeterminant());
		P("Equals", a.Equals(SampleMatrix3x2()));
		P("Equals(object)", a.Equals((object)b));
		P("hash codes", a.GetHashCode() == SampleMatrix3x2().GetHashCode());
		P("ToString", a.ToString());

		seed = 70;
		for (int i = 0; i < 300; i++)
		{
			Matrix3x2 x = NextMatrix3x2();
			Matrix3x2 y = NextMatrix3x2();
			float t = NextFloat() * (1f / 64f);
			Vector2 point = NextVector2();
			Add(x * y);
			Add(x + y);
			Add(x * t);
			Add(Matrix3x2.Lerp(x, y, t));
			Add(x.GetDeterminant());
			Matrix3x2.Invert(x, out Matrix3x2 result);
			Add(result);
			Add(Matrix3x2.CreateScale(t, t + 1f, point));
		}
		Sum("random Matrix3x2");
	}

	// ---- Matrix4x4 ----

	private static void TestMatrix4x4()
	{
		Console.WriteLine("-- Matrix4x4");

		Matrix4x4 a = SampleMatrix();
		Matrix4x4 b = new Matrix4x4(
			0.7f, -0.3f, 0.4f, 0.9f,
			-2.5f, 3.5f, 0.1f, -0.2f,
			0.6f, 0.8f, -1.1f, 1.7f,
			2.3f, -0.4f, 0.5f, 1.9f);
		Vector3 center = new Vector3(1.5f, -2.5f, 0.75f);
		Quaternion q = SampleQuaternion();
		Vector3 position = new Vector3(1.1f, 2.2f, 3.3f);
		Vector3 target = new Vector3(-4.4f, 0.5f, 6.6f);
		Vector3 up = new Vector3(0.1f, 1f, 0.2f);

		P("sizeof", sizeof(Matrix4x4));
		P("a", a);
		P("new(Matrix3x2)", new Matrix4x4(SampleMatrix3x2()));
		P("Identity", Matrix4x4.Identity);
		P("Identity.IsIdentity", Matrix4x4.Identity.IsIdentity);
		P("a.IsIdentity", a.IsIdentity);
		P("Translation", a.Translation);
		Matrix4x4 changed = a;
		changed.Translation = new Vector3(7f, 8f, 9f);
		changed.X = new Vector4(1f, 2f, 3f, 4f);
		changed.Y = new Vector4(5f, 6f, 7f, 8f);
		P("set rows", changed);
		changed.Z = new Vector4(9f, 10f, 11f, 12f);
		changed.W = new Vector4(13f, 14f, 15f, 16f);
		changed[1] = new Vector4(17f, 18f, 19f, 20f);
		changed[2, 1] = 21f;
		changed[3, 3] = 22f;
		changed[0, 0] = 23f;
		P("set indexers", changed);
		P("X", a.X);
		P("Y", a.Y);
		P("Z", a.Z);
		P("W", a.W);
		P("a[1]", a[1]);
		P("a[2, 3]", a[2, 3]);
		P("GetElement", a.GetElement(3, 1));
		P("GetRow", a.GetRow(2));
		P("WithElement", a.WithElement(0, 1, 9f));
		P("WithRow", a.WithRow(1, new Vector4(8f, 9f, 10f, 11f)));
		try
		{
			P("a[4]", a[4]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[4] throws ArgumentOutOfRangeException");
		}
		try
		{
			P("a[0, 4]", a[0, 4]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("a[0, 4] throws ArgumentOutOfRangeException");
		}

		P("a + b", a + b);
		P("a - b", a - b);
		P("-a", -a);
		P("a * b", a * b);
		P("a * 2.5", a * 2.5f);
		P("a == a", a == a);
		P("a == b", a == b);
		P("a != b", a != b);
		P("Add", Matrix4x4.Add(a, b));
		P("Subtract", Matrix4x4.Subtract(a, b));
		P("Multiply", Matrix4x4.Multiply(a, b));
		P("Multiply(m, s)", Matrix4x4.Multiply(a, 2.5f));
		P("Negate", Matrix4x4.Negate(a));
		P("Create(value)", Matrix4x4.Create(2f));
		P("Create(Matrix3x2)", Matrix4x4.Create(SampleMatrix3x2()));
		P("Create(Vector4)", Matrix4x4.Create(new Vector4(1f, 2f, 3f, 4f)));
		P("Create(rows)", Matrix4x4.Create(new Vector4(1f, 2f, 3f, 4f), new Vector4(5f, 6f, 7f, 8f), new Vector4(9f, 10f, 11f, 12f), new Vector4(13f, 14f, 15f, 16f)));
		P("Create(elements)", Matrix4x4.Create(1f, 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f, 13f, 14f, 15f, 16f));

		P("CreateBillboard", Matrix4x4.CreateBillboard(position, target, up, new Vector3(0f, 0f, -1f)));
		P("CreateBillboard(same position)", Matrix4x4.CreateBillboard(position, position, up, new Vector3(0f, 0f, -1f)));
		P("CreateBillboardLeftHanded", Matrix4x4.CreateBillboardLeftHanded(position, target, up, new Vector3(0f, 0f, -1f)));
		P("CreateConstrainedBillboard", Matrix4x4.CreateConstrainedBillboard(position, target, Vector3.UnitY, new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, -1f)));
		P("CreateConstrainedBillboard(along axis)", Matrix4x4.CreateConstrainedBillboard(position, position + new Vector3(0f, 5f, 0f), Vector3.UnitY, new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, -1f)));
		P("CreateConstrainedBillboard(along both)", Matrix4x4.CreateConstrainedBillboard(position, position + new Vector3(0f, 5f, 0f), Vector3.UnitY, new Vector3(0f, 0f, -1f), new Vector3(0f, 1f, 0f)));
		P("CreateConstrainedBillboardLeftHanded", Matrix4x4.CreateConstrainedBillboardLeftHanded(position, target, Vector3.UnitY, new Vector3(0f, 0f, -1f), new Vector3(0f, 0f, -1f)));
		A("CreateFromAxisAngle", Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1f, 2f, 3f)), 0.7f));
		P("CreateFromQuaternion", Matrix4x4.CreateFromQuaternion(q));
		A("CreateFromYawPitchRoll", Matrix4x4.CreateFromYawPitchRoll(0.4f, -0.3f, 1.2f));
		P("CreateLookAt", Matrix4x4.CreateLookAt(position, target, up));
		P("CreateLookAtLeftHanded", Matrix4x4.CreateLookAtLeftHanded(position, target, up));
		P("CreateLookTo", Matrix4x4.CreateLookTo(position, target, up));
		P("CreateLookToLeftHanded", Matrix4x4.CreateLookToLeftHanded(position, target, up));
		P("CreateOrthographic", Matrix4x4.CreateOrthographic(800f, 600f, 0.1f, 100f));
		P("CreateOrthographicLeftHanded", Matrix4x4.CreateOrthographicLeftHanded(800f, 600f, 0.1f, 100f));
		P("CreateOrthographicOffCenter", Matrix4x4.CreateOrthographicOffCenter(-3f, 7f, -2f, 9f, 0.1f, 100f));
		P("CreateOrthographicOffCenterLeftHanded", Matrix4x4.CreateOrthographicOffCenterLeftHanded(-3f, 7f, -2f, 9f, 0.1f, 100f));
		P("CreatePerspective", Matrix4x4.CreatePerspective(1.6f, 0.9f, 0.1f, 100f));
		P("CreatePerspective(infinite)", Matrix4x4.CreatePerspective(1.6f, 0.9f, 0.1f, float.PositiveInfinity));
		P("CreatePerspectiveLeftHanded", Matrix4x4.CreatePerspectiveLeftHanded(1.6f, 0.9f, 0.1f, 100f));
		P("CreatePerspectiveLeftHanded(infinite)", Matrix4x4.CreatePerspectiveLeftHanded(1.6f, 0.9f, 0.1f, float.PositiveInfinity));
		A("CreatePerspectiveFieldOfView", Matrix4x4.CreatePerspectiveFieldOfView(1.2f, 16f / 9f, 0.1f, 100f));
		A("CreatePerspectiveFieldOfViewLeftHanded", Matrix4x4.CreatePerspectiveFieldOfViewLeftHanded(1.2f, 16f / 9f, 0.1f, 100f));
		P("CreatePerspectiveOffCenter", Matrix4x4.CreatePerspectiveOffCenter(-3f, 7f, -2f, 9f, 0.1f, 100f));
		P("CreatePerspectiveOffCenterLeftHanded", Matrix4x4.CreatePerspectiveOffCenterLeftHanded(-3f, 7f, -2f, 9f, 0.1f, 100f));
		string[] invalid = { "near", "far", "near >= far", "field of view", "field of view >= Pi" };
		for (int i = 0; i < invalid.Length; i++)
		{
			try
			{
				switch (i)
				{
					case 0: Matrix4x4.CreatePerspective(1f, 1f, 0f, 100f); break;
					case 1: Matrix4x4.CreatePerspectiveOffCenter(0f, 1f, 0f, 1f, 1f, -1f); break;
					case 2: Matrix4x4.CreatePerspectiveFieldOfView(1f, 1f, 5f, 5f); break;
					case 3: Matrix4x4.CreatePerspectiveFieldOfView(0f, 1f, 1f, 5f); break;
					default: Matrix4x4.CreatePerspectiveFieldOfViewLeftHanded(MathF.PI, 1f, 1f, 5f); break;
				}
				P(invalid[i], "no exception");
			}
			catch (ArgumentOutOfRangeException)
			{
				P(invalid[i], "ArgumentOutOfRangeException");
			}
		}
		P("CreateReflection", Matrix4x4.CreateReflection(new Plane(1.5f, -2.5f, 0.5f, 3f)));
		A("CreateRotationX", Matrix4x4.CreateRotationX(0.7f));
		A("CreateRotationX(center)", Matrix4x4.CreateRotationX(0.7f, center));
		A("CreateRotationY", Matrix4x4.CreateRotationY(0.7f));
		A("CreateRotationY(center)", Matrix4x4.CreateRotationY(0.7f, center));
		A("CreateRotationZ", Matrix4x4.CreateRotationZ(0.7f));
		A("CreateRotationZ(center)", Matrix4x4.CreateRotationZ(0.7f, center));
		P("CreateRotationX(0)", Matrix4x4.CreateRotationX(0f, center));
		P("CreateRotationY(0)", Matrix4x4.CreateRotationY(0f, center));
		P("CreateRotationZ(0)", Matrix4x4.CreateRotationZ(0f, center));
		P("CreateScale(x, y, z)", Matrix4x4.CreateScale(2f, 3f, 4f));
		P("CreateScale(x, y, z, center)", Matrix4x4.CreateScale(2.2f, 3.3f, 4.4f, center));
		P("CreateScale(Vector3)", Matrix4x4.CreateScale(new Vector3(2f, 3f, 4f)));
		P("CreateScale(Vector3, center)", Matrix4x4.CreateScale(new Vector3(2.2f, 3.3f, 4.4f), center));
		P("CreateScale(scale)", Matrix4x4.CreateScale(2f));
		P("CreateScale(scale, center)", Matrix4x4.CreateScale(2.2f, center));
		P("CreateShadow", Matrix4x4.CreateShadow(new Vector3(0.3f, -0.9f, 0.2f), new Plane(1.5f, -2.5f, 0.5f, 3f)));
		P("CreateTranslation(Vector3)", Matrix4x4.CreateTranslation(center));
		P("CreateTranslation(x, y, z)", Matrix4x4.CreateTranslation(3f, 4f, 5f));
		P("CreateViewport", Matrix4x4.CreateViewport(10f, 20f, 800f, 600f, 0.1f, 0.9f));
		P("CreateViewportLeftHanded", Matrix4x4.CreateViewportLeftHanded(10f, 20f, 800f, 600f, 0.1f, 0.9f));
		P("CreateWorld", Matrix4x4.CreateWorld(position, target, up));

		bool inverted = Matrix4x4.Invert(a, out Matrix4x4 inverse);
		P("Invert", inverted);
		P("inverse", inverse);
		inverted = Matrix4x4.Invert(Matrix4x4.CreateFromQuaternion(q) * Matrix4x4.CreateTranslation(center), out inverse);
		P("Invert(affine)", inverted);
		P("inverse(affine)", inverse);
		inverted = Matrix4x4.Invert(Matrix4x4.Identity, out inverse);
		P("Invert(Identity)", inverted);
		P("inverse(Identity)", inverse);
		inverted = Matrix4x4.Invert(Matrix4x4.Create(1f), out inverse);
		P("Invert(singular)", inverted);
		P("inverse(singular)", inverse);
		P("Lerp", Matrix4x4.Lerp(a, b, 0.3f));
		P("Transform", Matrix4x4.Transform(a, q));
		P("Transpose", Matrix4x4.Transpose(a));
		P("GetDeterminant", a.GetDeterminant());
		P("GetDeterminant(Identity)", Matrix4x4.Identity.GetDeterminant());

		Matrix4x4 composed = Matrix4x4.CreateScale(2.2f, 3.3f, 0.5f) * Matrix4x4.CreateFromQuaternion(q) * Matrix4x4.CreateTranslation(center);
		bool decomposed = Matrix4x4.Decompose(composed, out Vector3 scale, out Quaternion rotation, out Vector3 translation);
		P("Decompose", decomposed);
		P("Decompose scale", scale);
		P("Decompose rotation", rotation);
		P("Decompose translation", translation);
		decomposed = Matrix4x4.Decompose(Matrix4x4.CreateScale(-2f, 3f, 0f) * Matrix4x4.CreateFromQuaternion(q), out scale, out rotation, out translation);
		P("Decompose(flat)", decomposed);
		P("Decompose(flat) scale", scale);
		P("Decompose(flat) rotation", rotation);
		decomposed = Matrix4x4.Decompose(a, out scale, out rotation, out translation);
		P("Decompose(skewed)", decomposed);
		P("Decompose(skewed) scale", scale);
		P("Decompose(skewed) rotation", rotation);
		P("Decompose(skewed) translation", translation);

		P("Equals", a.Equals(SampleMatrix()));
		P("Equals(object)", a.Equals((object)b));
		P("hash codes", a.GetHashCode() == SampleMatrix().GetHashCode());
		P("ToString", a.ToString());

		seed = 80;
		for (int i = 0; i < 300; i++)
		{
			Matrix4x4 x = NextMatrix4x4();
			Matrix4x4 y = NextMatrix4x4();
			float t = NextFloat() * (1f / 64f);
			Add(x * y);
			Add(x + y);
			Add(x * t);
			Add(Matrix4x4.Lerp(x, y, t));
			Add(x.GetDeterminant());
			Add(Matrix4x4.Transpose(x));
		}
		Sum("random Matrix4x4 arithmetic");
		for (int i = 0; i < 300; i++)
		{
			Matrix4x4 x = NextMatrix4x4();
			Matrix4x4.Invert(x, out Matrix4x4 result);
			Add(result);
			x.M14 = 0f;
			x.M24 = 0f;
			x.M34 = 0f;
			x.M44 = 1f;
			Matrix4x4.Invert(x, out result);
			Add(result);
		}
		Sum("random Matrix4x4 Invert");
		for (int i = 0; i < 300; i++)
		{
			Matrix4x4 x = NextMatrix4x4();
			Vector3 p1 = NextVector3();
			Vector3 p2 = NextVector3();
			Vector3 p3 = Vector3.Normalize(NextVector3());
			Vector4 p4 = NextVector4();
			Quaternion r = Quaternion.Normalize(NextQuaternion());
			Add(Matrix4x4.Transform(x, r));
			Add(Matrix4x4.CreateLookAt(p1, p2, p3));
			Add(Matrix4x4.CreateLookToLeftHanded(p1, p2, p3));
			Add(Matrix4x4.CreateWorld(p1, p2, p3));
			Add(Matrix4x4.CreateBillboard(p1, p2, p3, p3));
			Add(Matrix4x4.CreateConstrainedBillboard(p1, p2, p3, p3, p3));
			Add(Matrix4x4.CreateReflection(new Plane(p4)));
			Add(Matrix4x4.CreateShadow(p1, new Plane(p4)));
			Add(Matrix4x4.CreateScale(p1, p2));
			Add(Matrix4x4.CreateOrthographicOffCenter(p1.X, p2.X, p1.Y, p2.Y, p1.Z, p2.Z));
			Add(Matrix4x4.CreateViewport(p1.X, p2.X, p1.Y, p2.Y, p1.Z, p2.Z));
			Matrix4x4 world = Matrix4x4.CreateScale(Vector3.Abs(p1) + new Vector3(0.5f)) * Matrix4x4.CreateFromQuaternion(r) * Matrix4x4.CreateTranslation(p2);
			bool ok = Matrix4x4.Decompose(world, out Vector3 s, out Quaternion rr, out Vector3 tt);
			Add(ok ? 1u : 0u);
			Add(s);
			Add(rr);
			Add(tt);
		}
		Sum("random Matrix4x4 creation");
	}

	// ---- conversions ----

	private static void Conversions()
	{
		Console.WriteLine("-- conversions");

		Vector2 v2 = new Vector2(1.5f, -2.25f);
		Vector3 v3 = new Vector3(1.1f, -2.2f, 3.3f);
		Vector4 v4 = new Vector4(1.1f, -2.2f, 3.3f, -4.4f);
		Vector128<float> v128 = Vector128.Create(5f, -6f, 7f, -8f);

		P("Vector2.AsVector128", v2.AsVector128());
		P("Vector3.AsVector128", v3.AsVector128());
		P("Vector4.AsVector128", v4.AsVector128());
		P("Plane.AsVector128", new Plane(1f, 2f, 3f, 4f).AsVector128());
		P("Quaternion.AsVector128", new Quaternion(1f, 2f, 3f, 4f).AsVector128());
		P("Vector2.AsVector128Unsafe", v2.AsVector128Unsafe().AsVector2());
		P("Vector3.AsVector128Unsafe", v3.AsVector128Unsafe().AsVector3());
		P("Vector128.AsVector2", v128.AsVector2());
		P("Vector128.AsVector3", v128.AsVector3());
		P("Vector128.AsVector4", v128.AsVector4());
		P("Vector128.AsPlane", v128.AsPlane());
		P("Vector128.AsQuaternion", v128.AsQuaternion());

		P("Vector2.AsVector3", v2.AsVector3());
		P("Vector2.AsVector3Unsafe", v2.AsVector3Unsafe().AsVector2());
		P("Vector2.AsVector4", v2.AsVector4());
		P("Vector2.AsVector4Unsafe", v2.AsVector4Unsafe().AsVector2());
		P("Vector3.AsVector2", v3.AsVector2());
		P("Vector3.AsVector4", v3.AsVector4());
		P("Vector3.AsVector4Unsafe", v3.AsVector4Unsafe().AsVector3());
		P("Vector4.AsVector2", v4.AsVector2());
		P("Vector4.AsVector3", v4.AsVector3());
		P("Vector4.AsPlane", v4.AsPlane());
		P("Vector4.AsQuaternion", v4.AsQuaternion());
		P("Plane.AsVector4", new Plane(1f, 2f, 3f, 4f).AsVector4());
		P("Quaternion.AsVector4", new Quaternion(1f, 2f, 3f, 4f).AsVector4());

		P("Vector2.ExtractMostSignificantBits", v2.ExtractMostSignificantBits());
		P("Vector3.ExtractMostSignificantBits", v3.ExtractMostSignificantBits());
		P("Vector4.ExtractMostSignificantBits", v4.ExtractMostSignificantBits());
		P("Vector2.GetElement", v2.GetElement(1));
		P("Vector3.GetElement", v3.GetElement(2));
		P("Vector4.GetElement", v4.GetElement(3));
		P("Vector2.WithElement", v2.WithElement(0, 9f));
		P("Vector3.WithElement", v3.WithElement(1, 9f));
		P("Vector4.WithElement", v4.WithElement(3, 9f));
		P("Vector2.ToScalar", v2.ToScalar());
		P("Vector3.ToScalar", v3.ToScalar());
		P("Vector4.ToScalar", v4.ToScalar());
		try
		{
			P("Vector3.GetElement(3)", v3.GetElement(3));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("Vector3.GetElement(3) throws ArgumentOutOfRangeException");
		}
		try
		{
			P("Vector2.WithElement(2)", v2.WithElement(2, 1f));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("Vector2.WithElement(2) throws ArgumentOutOfRangeException");
		}

		// memory aligned to 64 bytes, which is enough for every vector
		byte[] buffer = new byte[192];
		fixed (byte* memory = buffer)
		{
			float* aligned = (float*)(((nuint)memory + 63) & ~(nuint)63);
			for (int i = 0; i < 16; i++) aligned[i] = 100f + i;
			v2.Store(aligned + 1);
			v3.StoreAligned(aligned + 4);
			v4.StoreAlignedNonTemporal(aligned + 8);
			v2.StoreAligned(aligned + 12);
			v2.StoreAlignedNonTemporal(aligned + 14);
			Label("Store");
			HexList(aligned, 16, false);
			for (int i = 0; i < 16; i++) aligned[i] = 100f + i;
			v3.Store(aligned + 1);
			v4.Store(aligned + 5);
			v4.StoreAligned(aligned + 12);
			Label("Store");
			HexList(aligned, 16, false);
			for (int i = 0; i < 16; i++) aligned[i] = 100f + i;
			v2.StoreUnsafe(ref aligned[1]);
			v3.StoreUnsafe(ref aligned[4]);
			v4.StoreUnsafe(ref aligned[8]);
			v2.StoreUnsafe(ref aligned[0], 13);
			Label("StoreUnsafe");
			HexList(aligned, 16, false);
			for (int i = 0; i < 16; i++) aligned[i] = 100f + i;
			v3.StoreUnsafe(ref aligned[0], 1);
			v4.StoreUnsafe(ref aligned[0], 5);
			v3.StoreAlignedNonTemporal(aligned + 12);
			Label("StoreUnsafe offset");
			HexList(aligned, 16, false);
			P("Vector2.LoadAligned", Vector2.LoadAligned(aligned + 4));
			P("Vector3.LoadAligned", Vector3.LoadAligned(aligned + 4));
			P("Vector4.LoadAligned", Vector4.LoadAligned(aligned + 4));
			P("Vector2.LoadAlignedNonTemporal", Vector2.LoadAlignedNonTemporal(aligned + 8));
			P("Vector3.LoadAlignedNonTemporal", Vector3.LoadAlignedNonTemporal(aligned + 8));
			P("Vector4.LoadAlignedNonTemporal", Vector4.LoadAlignedNonTemporal(aligned + 8));
		}
	}

	// ---- Vector<T> ----

	// Vector<T> has as many elements as the SIMD level gives it, so only whether the results are right is printed.
	private static void GenericVectors()
	{
		Console.WriteLine("-- Vector<T>");

		bool ok;

		{
			int n = Vector<byte>.Count;
			byte[] values = new byte[n];
			for (int i = 0; i < n; i++) values[i] = (byte)((i * 37) + 200);
			Vector<byte> source = new Vector<byte>(values);
			Vector.Widen(source, out Vector<ushort> low, out Vector<ushort> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(byte)", ok);
			ok = Vector.Narrow(low, high) == source;
			ok &= Vector.Narrow(low + new Vector<ushort>(0x1200), high + new Vector<ushort>(0xFF00)) == source;
			P("Narrow(ushort)", ok);
		}
		{
			int n = Vector<ushort>.Count;
			ushort[] values = new ushort[n];
			for (int i = 0; i < n; i++) values[i] = (ushort)((i * 3001) + 50000);
			Vector<ushort> source = new Vector<ushort>(values);
			Vector.Widen(source, out Vector<uint> low, out Vector<uint> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(ushort)", ok);
			ok = Vector.Narrow(low, high) == source;
			ok &= Vector.Narrow(low + new Vector<uint>(0x12340000u), high + new Vector<uint>(0xFFFF0000u)) == source;
			P("Narrow(uint)", ok);
		}
		{
			int n = Vector<uint>.Count;
			uint[] values = new uint[n];
			for (int i = 0; i < n; i++) values[i] = ((uint)i * 300000007u) + 4000000000u;
			Vector<uint> source = new Vector<uint>(values);
			Vector.Widen(source, out Vector<ulong> low, out Vector<ulong> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(uint)", ok);
			ok = Vector.Narrow(low, high) == source;
			ok &= Vector.Narrow(low + new Vector<ulong>(0x1234567800000000ul), high + new Vector<ulong>(0xFFFFFFFF00000000ul)) == source;
			P("Narrow(ulong)", ok);
		}
		{
			int n = Vector<sbyte>.Count;
			sbyte[] values = new sbyte[n];
			for (int i = 0; i < n; i++) values[i] = (sbyte)((i * 37) - 100);
			Vector<sbyte> source = new Vector<sbyte>(values);
			Vector.Widen(source, out Vector<short> low, out Vector<short> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(sbyte)", ok);
			ok = Vector.Narrow(low, high) == source;
			ok &= Vector.Narrow(low + new Vector<short>(0x1200), high + new Vector<short>(0x7F00)) == source;
			P("Narrow(short)", ok);
		}
		{
			int n = Vector<short>.Count;
			short[] values = new short[n];
			for (int i = 0; i < n; i++) values[i] = (short)((i * 3001) - 20000);
			Vector<short> source = new Vector<short>(values);
			Vector.Widen(source, out Vector<int> low, out Vector<int> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(short)", ok);
			ok = Vector.Narrow(low, high) == source;
			ok &= Vector.Narrow(low + new Vector<int>(0x12340000), high + new Vector<int>(0x7FFF0000)) == source;
			P("Narrow(int)", ok);
		}
		{
			int n = Vector<int>.Count;
			int[] values = new int[n];
			for (int i = 0; i < n; i++) values[i] = (i * 300000007) - 1000000000;
			Vector<int> source = new Vector<int>(values);
			Vector.Widen(source, out Vector<long> low, out Vector<long> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(int)", ok);
			ok = Vector.Narrow(low, high) == source;
			ok &= Vector.Narrow(low + new Vector<long>(0x1234567800000000L), high + new Vector<long>(0x7FFFFFFF00000000L)) == source;
			P("Narrow(long)", ok);
		}
		{
			int n = Vector<float>.Count;
			float[] values = new float[n];
			for (int i = 0; i < n; i++) values[i] = (i * 1.1f) - 3f;
			Vector<float> source = new Vector<float>(values);
			Vector.Widen(source, out Vector<double> low, out Vector<double> high);
			ok = low == Vector.WidenLower(source) && high == Vector.WidenUpper(source);
			for (int i = 0; i < n / 2; i++) ok &= low[i] == values[i] && high[i] == values[i + (n / 2)];
			P("Widen(float)", ok);
			ok = Vector.Narrow(low, high) == source;
			Vector<float> narrowed = Vector.Narrow(low * new Vector<double>(1.1), high * new Vector<double>(1.1));
			for (int i = 0; i < n; i++) ok &= narrowed[i] == (float)(values[i] * 1.1);
			P("Narrow(double)", ok);
		}

		// the shifts of every element type
		ok = Vector.ShiftLeft(new Vector<byte>(0x81), 1) == new Vector<byte>(0x02);
		ok &= Vector.ShiftLeft(new Vector<sbyte>(0x41), 1) == new Vector<sbyte>(-126);
		ok &= Vector.ShiftLeft(new Vector<short>(0x4001), 1) == new Vector<short>(-32766);
		ok &= Vector.ShiftLeft(new Vector<ushort>(0x8001), 1) == new Vector<ushort>(0x0002);
		ok &= Vector.ShiftLeft(new Vector<int>(0x40000001), 1) == new Vector<int>(-2147483646);
		ok &= Vector.ShiftLeft(new Vector<uint>(0x80000001u), 1) == new Vector<uint>(2u);
		ok &= Vector.ShiftLeft(new Vector<long>(0x4000000000000001L), 1) == new Vector<long>(-9223372036854775806L);
		ok &= Vector.ShiftLeft(new Vector<ulong>(0x8000000000000001ul), 1) == new Vector<ulong>(2ul);
		P("ShiftLeft", ok);
		ok = Vector.ShiftRightArithmetic(new Vector<sbyte>(-128), 2) == new Vector<sbyte>(-32);
		ok &= Vector.ShiftRightArithmetic(new Vector<short>(-32768), 2) == new Vector<short>(-8192);
		ok &= Vector.ShiftRightArithmetic(new Vector<int>(-2147483648), 2) == new Vector<int>(-536870912);
		ok &= Vector.ShiftRightArithmetic(new Vector<long>(-9223372036854775808L), 2) == new Vector<long>(-2305843009213693952L);
		P("ShiftRightArithmetic", ok);
		ok = Vector.ShiftRightLogical(new Vector<byte>(0x80), 2) == new Vector<byte>(0x20);
		ok &= Vector.ShiftRightLogical(new Vector<sbyte>(-128), 2) == new Vector<sbyte>(0x20);
		ok &= Vector.ShiftRightLogical(new Vector<short>(-32768), 2) == new Vector<short>(0x2000);
		ok &= Vector.ShiftRightLogical(new Vector<ushort>(0x8000), 2) == new Vector<ushort>(0x2000);
		ok &= Vector.ShiftRightLogical(new Vector<int>(-2147483648), 2) == new Vector<int>(0x20000000);
		ok &= Vector.ShiftRightLogical(new Vector<uint>(0x80000000u), 2) == new Vector<uint>(0x20000000u);
		ok &= Vector.ShiftRightLogical(new Vector<long>(-9223372036854775808L), 2) == new Vector<long>(0x2000000000000000L);
		ok &= Vector.ShiftRightLogical(new Vector<ulong>(0x8000000000000000ul), 2) == new Vector<ulong>(0x2000000000000000ul);
		P("ShiftRightLogical", ok);

		// pointer sized elements: -20 in every element
		Vector<nint> native = sizeof(nint) == 8 ? Vector.AsVectorNInt(new Vector<long>(-20L)) : Vector.AsVectorNInt(new Vector<int>(-20));
		Vector<nuint> unsignedNative = Vector.AsVectorNUInt(native);
		ok = Vector.AsVectorInt32(Vector.ShiftLeft(native, 2)) == Vector.AsVectorInt32(sizeof(nint) == 8 ? Vector.AsVectorNInt(new Vector<long>(-80L)) : Vector.AsVectorNInt(new Vector<int>(-80)));
		ok &= Vector.AsVectorInt32(Vector.ShiftRightArithmetic(native, 2)) == Vector.AsVectorInt32(sizeof(nint) == 8 ? Vector.AsVectorNInt(new Vector<long>(-5L)) : Vector.AsVectorNInt(new Vector<int>(-5)));
		ok &= Vector.AsVectorInt32(Vector.ShiftLeft(unsignedNative, 2)) == Vector.AsVectorInt32(Vector.ShiftLeft(native, 2));
		ok &= Vector.AsVectorInt32(Vector.ShiftRightLogical(native, 2)) == Vector.AsVectorInt32(Vector.ShiftRightLogical(unsignedNative, 2));
		ok &= Vector.AsVectorInt32(Vector.ShiftRightLogical(native, 2)) != Vector.AsVectorInt32(Vector.ShiftRightArithmetic(native, 2));
		ok &= Vector.AsVectorInt32(Vector.ShiftLeft(Vector.ShiftRightLogical(unsignedNative, 2), 2)) == Vector.AsVectorInt32(sizeof(nint) == 8 ? Vector.AsVectorNInt(new Vector<long>(-20L)) : Vector.AsVectorNInt(new Vector<int>(-20))) ;
		P("shifts of nint and nuint", ok);

		// memory aligned to 64 bytes, which is enough for every vector
		byte[] buffer = new byte[256];
		fixed (byte* memory = buffer)
		{
			float* aligned = (float*)(((nuint)memory + 63) & ~(nuint)63);
			for (int i = 0; i < 32; i++) aligned[i] = i * 1.5f;
			Vector<float> loaded = Vector.LoadAlignedNonTemporal(aligned);
			ok = true;
			for (int i = 0; i < Vector<float>.Count; i++) ok &= loaded[i] == i * 1.5f;
			(loaded + loaded).StoreAlignedNonTemporal(aligned + 16);
			for (int i = 0; i < Vector<float>.Count; i++) ok &= aligned[16 + i] == i * 3f;
			for (int i = Vector<float>.Count; i < 16; i++) ok &= aligned[16 + i] == (16 + i) * 1.5f;
			P("LoadAlignedNonTemporal, StoreAlignedNonTemporal", ok);
		}
	}

	private static int Main()
	{
		BitOps();
		MathIntegers();
		MathDoubles();
		MathFloats();
		TestVector2();
		TestVector3();
		TestVector4();
		TestQuaternion();
		TestPlane();
		TestMatrix3x2();
		TestMatrix4x4();
		Conversions();
		GenericVectors();
		return 0;
	}
}
