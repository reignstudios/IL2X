using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

// AVX-512 on floating point numbers as bit patterns: the class of a number (Classify), the table that replaces
// special numbers (Fixup), the mantissa (GetMantissa), the bit operations of three vectors (TernaryLogic), the
// comparisons on 128 and 256 bit vectors, and the sums of differences of bytes (SumAbsoluteDifferencesInBlock32).
// As everywhere in this test, plain code computes each result and prints it, and the intrinsic has to agree
// where the build has its instruction set. The numbers are printed as their bits, so that a NaN is one number.
// This file is generated (the plain code at its head is not).
internal static unsafe partial class Program
{
	// a quiet NaN, a signaling NaN, both zeros, 1, both infinities, and ordinary numbers, a denormal one among them
	private static readonly int[] specialInts =
	{
		0x7FC00000, 0x7F800001, 0x00000000, unchecked((int)0x80000000), 0x3F800000, unchecked((int)0xFF800000), 0x7F800000, unchecked((int)0xC0200000),
		0x40490FDB, 0x00000001, unchecked((int)0xBF800000), unchecked((int)0xFFC00000), 0x42C80000, unchecked((int)0x80000000), 0x7F7FFFFF, unchecked((int)0xC2C80000),
	};
	private static readonly long[] specialLongs =
	{
		0x7FF8000000000000, 0x7FF0000000000001, 0x0000000000000000, unchecked((long)0x8000000000000000),
		0x3FF0000000000000, unchecked((long)0xFFF0000000000000), 0x7FF0000000000000, unchecked((long)0xC004000000000000),
	};

	/// <summary>The classes a number is in, one bit each, as the instruction names them.</summary>
	private static int ClassesOf(long bits, int exponentBits, int fractionBits)
	{
		bool negative = ((bits >> (exponentBits + fractionBits)) & 1) != 0;
		long exponent = (bits >> fractionBits) & ((1L << exponentBits) - 1), fraction = bits & ((1L << fractionBits) - 1);
		bool most = exponent == (1L << exponentBits) - 1;
		if (most && fraction != 0) return ((fraction >> (fractionBits - 1)) & 1) != 0 ? 0x01 : 0x80;   // quiet NaN, signaling NaN
		if (most) return negative ? 0x10 : 0x08;                                                      // the infinities
		if (exponent == 0 && fraction == 0) return negative ? 0x04 : 0x02;                            // the zeros
		return (exponent == 0 ? 0x20 : 0) | (negative ? 0x40 : 0);                                    // denormal, negative
	}

	private static int[] Classify(int[] values, byte control) => Each(values.Length, i => (ClassesOf((uint)values[i], 8, 23) & control) != 0 ? -1 : 0);
	private static long[] Classify(long[] values, byte control) => Each(values.Length, i => (ClassesOf(values[i], 11, 52) & control) != 0 ? -1L : 0L);

	/// <summary>
	/// What Fixup makes of one number: the kind of the second operand picks 4 bits of the table, and those say
	/// which number the result is. The first operand is only one of the choices.
	/// </summary>
	private static long FixupOf(long left, long right, long table, int exponentBits, int fractionBits)
	{
		int width = exponentBits + fractionBits;
		long sign = 1L << width, infinity = ((1L << exponentBits) - 1) << fractionBits, one = ((1L << (exponentBits - 1)) - 1) << fractionBits;
		long quiet = 1L << (fractionBits - 1);
		int classes = ClassesOf(right, exponentBits, fractionBits);
		bool negative = (right & sign) != 0;
		int kind = (classes & 0x01) != 0 ? 0 : (classes & 0x80) != 0 ? 1 : (classes & 0x06) != 0 ? 2 : right == one ? 3
			: (classes & 0x10) != 0 ? 4 : (classes & 0x08) != 0 ? 5 : negative ? 6 : 7;
		switch ((int)(table >> (4 * kind)) & 15)
		{
			case 0: return left;
			case 1: return right;
			case 2: return right | quiet;                      // the NaN of the second operand, made quiet
			case 3: return sign | infinity | quiet;            // the NaN of an invalid operation
			case 4: return sign | infinity;
			case 5: return infinity;
			case 6: return (right & sign) | infinity;
			case 7: return sign;
			case 8: return 0;
			case 9: return sign | one;
			case 10: return one;
			case 11: return one - (1L << fractionBits);       // one half
			case 12: return exponentBits == 8 ? BitConverter.SingleToInt32Bits(90f) : BitConverter.DoubleToInt64Bits(90.0);
			case 13: return exponentBits == 8 ? BitConverter.SingleToInt32Bits((float)(Math.PI / 2)) : BitConverter.DoubleToInt64Bits(Math.PI / 2);
			case 14: return infinity - 1;                      // the largest number
			default: return sign | (infinity - 1);
		}
	}

	private static int[] Fixup(int[] left, int[] right, int table) => Each(left.Length, i => (int)FixupOf((uint)left[i], (uint)right[i], (uint)table, 8, 23));
	private static long[] Fixup(long[] left, long[] right, long table) => Each(left.Length, i => FixupOf(left[i], right[i], table, 11, 52));

	/// <summary>
	/// The mantissa of an ordinary number: its fraction with the exponent of a number in 1 to 2 (control 0),
	/// in 1/2 to 2 by whether the exponent is odd (1), in 1/2 to 1 (2) or in 3/4 to 3/2 (3). Bit 2 of the
	/// control drops the sign.
	/// </summary>
	private static long MantissaOf(long bits, byte control, int exponentBits, int fractionBits)
	{
		long sign = 1L << (exponentBits + fractionBits), fraction = bits & ((1L << fractionBits) - 1);
		long bias = (1L << (exponentBits - 1)) - 1, exponent = ((bits >> fractionBits) & ((1L << exponentBits) - 1)) - bias;
		bool half = (control & 3) switch
		{
			1 => (exponent & 1) != 0,
			2 => true,
			3 => ((fraction >> (fractionBits - 1)) & 1) != 0,
			_ => false,
		};
		return ((control & 4) != 0 ? 0 : bits & sign) | ((half ? bias - 1 : bias) << fractionBits) | fraction;
	}

	private static int[] Mantissas(float[] values, byte control) => Each(values.Length, i => (int)MantissaOf((uint)BitConverter.SingleToInt32Bits(values[i]), control, 8, 23));
	private static long[] Mantissas(double[] values, byte control) => Each(values.Length, i => MantissaOf(BitConverter.DoubleToInt64Bits(values[i]), control, 11, 52));

	/// <summary>Each bit of the result is the bit of the control that the three bits at its place name, the one of <paramref name="a"/> first.</summary>
	private static long TernaryOf(long a, long b, long c, byte control)
	{
		long result = 0;
		for (int bit = 0; bit < 64; bit++)
		{
			int index = (int)(((a >> bit) & 1) << 2 | ((b >> bit) & 1) << 1 | ((c >> bit) & 1));
			result |= (long)((control >> index) & 1) << bit;
		}
		return result;
	}

	/// <summary>
	/// vdbpsadbw: in each 128 bits, the 32 bit numbers of the second operand are picked by the control, and
	/// each 16 bit result is the sum of the differences of four bytes of the first operand and four of those.
	/// </summary>
	private static ushort[] SumsInBlocks(byte[] left, byte[] right, byte control, int count)
	{
		ushort[] result = new ushort[count / 2];
		for (int lane = 0; lane < count; lane += 16)
		{
			byte[] picked = Each(16, i => right[lane + 4 * ((control >> (2 * (i / 4))) & 3) + i % 4]);
			for (int half = 0; half < 16; half += 8)
			{
				for (int word = 0; word < 4; word++)
				{
					int sum = 0;
					for (int i = 0; i < 4; i++) sum += Math.Abs(left[lane + half + (word / 2) * 4 + i] - picked[half + word + i]);
					result[(lane + half) / 2 + word] = (ushort)sum;
				}
			}
		}
		return result;
	}

	private static void TestAvx512Numbers()
	{
		Console.WriteLine("---- AVX-512: classes, fixups, mantissas and comparisons of floating point numbers ----");
		int[] floatBits = Each(16, i => BitConverter.SingleToInt32Bits(wf[i])), otherFloatBits = Each(16, i => BitConverter.SingleToInt32Bits(wg[i]));
		long[] doubleBits = Each(8, i => BitConverter.DoubleToInt64Bits(wd[i])), otherDoubleBits = Each(8, i => BitConverter.DoubleToInt64Bits(we[i]));
		float[] ordinary = Each(16, i => i % 2 == 0 ? wf[i] + 0.375f : -(wg[i] * wg[i]) - 0.1f);
		double[] ordinaryDoubles = Each(8, i => i % 2 == 0 ? wd[i] * 3 + 0.3 : -(we[i] * we[i]) - 0.7);
		// what the comparisons see: the special numbers against ordinary ones, and each against itself in the upper half
		int[] leftBits = specialInts, rightBits = Each(16, i => i < 8 ? floatBits[i] : specialInts[i]);
		long[] leftLongs = specialLongs, rightLongs = Each(8, i => i < 4 ? doubleBits[i] : specialLongs[i]);

		int[] classes01 = Expect("floats in the classes 01", Classify(specialInts, 0x01));
		long[] classesOfDoubles01 = Expect("doubles in the classes 01", Classify(specialLongs, 0x01));
		int[] classes18 = Expect("floats in the classes 18", Classify(specialInts, 0x18));
		long[] classesOfDoubles18 = Expect("doubles in the classes 18", Classify(specialLongs, 0x18));
		int[] classes26 = Expect("floats in the classes 26", Classify(specialInts, 0x26));
		long[] classesOfDoubles26 = Expect("doubles in the classes 26", Classify(specialLongs, 0x26));
		int[] classesC0 = Expect("floats in the classes C0", Classify(specialInts, 0xC0));
		long[] classesOfDoublesC0 = Expect("doubles in the classes C0", Classify(specialLongs, 0xC0));
		int[] classes5A = Expect("floats in the classes 5A", Classify(specialInts, 0x5A));
		long[] classesOfDoubles5A = Expect("doubles in the classes 5A", Classify(specialLongs, 0x5A));
		int[] fixedA = Expect("floats replaced by the table 01459822", Fixup(floatBits, specialInts, unchecked((int)0x01459822)));
		long[] fixedDoublesA = Expect("doubles replaced by the table 01459822", Fixup(doubleBits, specialLongs, 0x01459822));
		int[] fixedB = Expect("floats replaced by the table CB66A703", Fixup(floatBits, specialInts, unchecked((int)0xCB66A703)));
		long[] fixedDoublesB = Expect("doubles replaced by the table CB66A703", Fixup(doubleBits, specialLongs, 0xCB66A703));
		int[] fixedC = Expect("floats replaced by the table 6C0FED31", Fixup(floatBits, specialInts, unchecked((int)0x6C0FED31)));
		long[] fixedDoublesC = Expect("doubles replaced by the table 6C0FED31", Fixup(doubleBits, specialLongs, 0x6C0FED31));
		int[] mantissas0 = Expect("mantissas of floats, control 0", Mantissas(ordinary, 0));
		long[] mantissasOfDoubles0 = Expect("mantissas of doubles, control 0", Mantissas(ordinaryDoubles, 0));
		int[] mantissas1 = Expect("mantissas of floats, control 1", Mantissas(ordinary, 1));
		long[] mantissasOfDoubles1 = Expect("mantissas of doubles, control 1", Mantissas(ordinaryDoubles, 1));
		int[] mantissas2 = Expect("mantissas of floats, control 2", Mantissas(ordinary, 2));
		long[] mantissasOfDoubles2 = Expect("mantissas of doubles, control 2", Mantissas(ordinaryDoubles, 2));
		int[] mantissas3 = Expect("mantissas of floats, control 3", Mantissas(ordinary, 3));
		long[] mantissasOfDoubles3 = Expect("mantissas of doubles, control 3", Mantissas(ordinaryDoubles, 3));
		int[] mantissas4 = Expect("mantissas of floats, control 4", Mantissas(ordinary, 4));
		long[] mantissasOfDoubles4 = Expect("mantissas of doubles, control 4", Mantissas(ordinaryDoubles, 4));
		int[] mantissas7 = Expect("mantissas of floats, control 7", Mantissas(ordinary, 7));
		long[] mantissasOfDoubles7 = Expect("mantissas of doubles, control 7", Mantissas(ordinaryDoubles, 7));
		int[] ternaryCA = Expect("three floats, bit by bit, control CA", Each(16, i => (int)TernaryOf(floatBits[i], otherFloatBits[i], specialInts[i], 0xCA)));
		long[] ternaryOfDoublesCA = Expect("three doubles, bit by bit, control CA", Each(8, i => TernaryOf(doubleBits[i], otherDoubleBits[i], specialLongs[i], 0xCA)));
		int[] ternary96 = Expect("three floats, bit by bit, control 96", Each(16, i => (int)TernaryOf(floatBits[i], otherFloatBits[i], specialInts[i], 0x96)));
		long[] ternaryOfDoubles96 = Expect("three doubles, bit by bit, control 96", Each(8, i => TernaryOf(doubleBits[i], otherDoubleBits[i], specialLongs[i], 0x96)));
		int[] ternary1B = Expect("three floats, bit by bit, control 1B", Each(16, i => (int)TernaryOf(floatBits[i], otherFloatBits[i], specialInts[i], 0x1B)));
		long[] ternaryOfDoubles1B = Expect("three doubles, bit by bit, control 1B", Each(8, i => TernaryOf(doubleBits[i], otherDoubleBits[i], specialLongs[i], 0x1B)));
		float[] leftFloats = Each(16, i => BitConverter.Int32BitsToSingle(leftBits[i])), rightFloats = Each(16, i => BitConverter.Int32BitsToSingle(rightBits[i]));
		double[] leftDoubles = Each(8, i => BitConverter.Int64BitsToDouble(leftLongs[i])), rightDoubles = Each(8, i => BitConverter.Int64BitsToDouble(rightLongs[i]));
		int[] comparedEqual = Expect("floats compared, Equal", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return a == b ? -1 : 0; }));
		long[] comparedDoublesEqual = Expect("doubles compared, Equal", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return a == b ? -1L : 0L; }));
		int[] comparedNotEqual = Expect("floats compared, NotEqual", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return !(a == b) ? -1 : 0; }));
		long[] comparedDoublesNotEqual = Expect("doubles compared, NotEqual", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return !(a == b) ? -1L : 0L; }));
		int[] comparedLessThan = Expect("floats compared, LessThan", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return a < b ? -1 : 0; }));
		long[] comparedDoublesLessThan = Expect("doubles compared, LessThan", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return a < b ? -1L : 0L; }));
		int[] comparedLessThanOrEqual = Expect("floats compared, LessThanOrEqual", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return a <= b ? -1 : 0; }));
		long[] comparedDoublesLessThanOrEqual = Expect("doubles compared, LessThanOrEqual", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return a <= b ? -1L : 0L; }));
		int[] comparedGreaterThan = Expect("floats compared, GreaterThan", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return a > b ? -1 : 0; }));
		long[] comparedDoublesGreaterThan = Expect("doubles compared, GreaterThan", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return a > b ? -1L : 0L; }));
		int[] comparedGreaterThanOrEqual = Expect("floats compared, GreaterThanOrEqual", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return a >= b ? -1 : 0; }));
		long[] comparedDoublesGreaterThanOrEqual = Expect("doubles compared, GreaterThanOrEqual", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return a >= b ? -1L : 0L; }));
		int[] comparedNotLessThan = Expect("floats compared, NotLessThan", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return !(a < b) ? -1 : 0; }));
		long[] comparedDoublesNotLessThan = Expect("doubles compared, NotLessThan", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return !(a < b) ? -1L : 0L; }));
		int[] comparedNotLessThanOrEqual = Expect("floats compared, NotLessThanOrEqual", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return !(a <= b) ? -1 : 0; }));
		long[] comparedDoublesNotLessThanOrEqual = Expect("doubles compared, NotLessThanOrEqual", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return !(a <= b) ? -1L : 0L; }));
		int[] comparedNotGreaterThan = Expect("floats compared, NotGreaterThan", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return !(a > b) ? -1 : 0; }));
		long[] comparedDoublesNotGreaterThan = Expect("doubles compared, NotGreaterThan", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return !(a > b) ? -1L : 0L; }));
		int[] comparedNotGreaterThanOrEqual = Expect("floats compared, NotGreaterThanOrEqual", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return !(a >= b) ? -1 : 0; }));
		long[] comparedDoublesNotGreaterThanOrEqual = Expect("doubles compared, NotGreaterThanOrEqual", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return !(a >= b) ? -1L : 0L; }));
		int[] comparedOrdered = Expect("floats compared, Ordered", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return !float.IsNaN(a) && !float.IsNaN(b) ? -1 : 0; }));
		long[] comparedDoublesOrdered = Expect("doubles compared, Ordered", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return !double.IsNaN(a) && !double.IsNaN(b) ? -1L : 0L; }));
		int[] comparedUnordered = Expect("floats compared, Unordered", Each(16, i => { float a = leftFloats[i], b = rightFloats[i]; return float.IsNaN(a) || float.IsNaN(b) ? -1 : 0; }));
		long[] comparedDoublesUnordered = Expect("doubles compared, Unordered", Each(8, i => { double a = leftDoubles[i], b = rightDoubles[i]; return double.IsNaN(a) || double.IsNaN(b) ? -1L : 0L; }));
		ushort[] sumsE4 = Expect("sums of differences in blocks, control E4", SumsInBlocks(wb, wc, 0xE4, 64));
		ushort[] sums1B = Expect("sums of differences in blocks, control 1B", SumsInBlocks(wb, wc, 0x1B, 64));
		ushort[] sums4E = Expect("sums of differences in blocks, control 4E", SumsInBlocks(wb, wc, 0x4E, 64));

		if (Avx512F.IsSupported && Avx512DQ.IsSupported)
		{
			Check("Avx512DQ.Classify 01, floats, 512", classes01, Avx512DQ.Classify(Vector512.Create(specialInts).AsSingle(), 0x01).AsInt32());
			Check("Avx512DQ.Classify 18, floats, 512", classes18, Avx512DQ.Classify(Vector512.Create(specialInts).AsSingle(), 0x18).AsInt32());
			Check("Avx512DQ.Classify 26, floats, 512", classes26, Avx512DQ.Classify(Vector512.Create(specialInts).AsSingle(), 0x26).AsInt32());
			Check("Avx512DQ.Classify C0, floats, 512", classesC0, Avx512DQ.Classify(Vector512.Create(specialInts).AsSingle(), 0xC0).AsInt32());
			Check("Avx512DQ.Classify 5A, floats, 512", classes5A, Avx512DQ.Classify(Vector512.Create(specialInts).AsSingle(), 0x5A).AsInt32());
			Check("Avx512F.Fixup A, floats, 512", fixedA, Avx512F.Fixup(Vector512.Create(floatBits).AsSingle(), Vector512.Create(specialInts).AsSingle(), Vector512.Create(unchecked((int)0x01459822)), 0).AsInt32());
			Check("Avx512F.Fixup B, floats, 512", fixedB, Avx512F.Fixup(Vector512.Create(floatBits).AsSingle(), Vector512.Create(specialInts).AsSingle(), Vector512.Create(unchecked((int)0xCB66A703)), 0).AsInt32());
			Check("Avx512F.Fixup C, floats, 512", fixedC, Avx512F.Fixup(Vector512.Create(floatBits).AsSingle(), Vector512.Create(specialInts).AsSingle(), Vector512.Create(unchecked((int)0x6C0FED31)), 0).AsInt32());
			Check("Avx512F.GetMantissa 0, floats, 512", mantissas0, Avx512F.GetMantissa(Vector512.Create(ordinary), 0).AsInt32());
			Check("Avx512F.GetMantissa 1, floats, 512", mantissas1, Avx512F.GetMantissa(Vector512.Create(ordinary), 1).AsInt32());
			Check("Avx512F.GetMantissa 2, floats, 512", mantissas2, Avx512F.GetMantissa(Vector512.Create(ordinary), 2).AsInt32());
			Check("Avx512F.GetMantissa 3, floats, 512", mantissas3, Avx512F.GetMantissa(Vector512.Create(ordinary), 3).AsInt32());
			Check("Avx512F.GetMantissa 4, floats, 512", mantissas4, Avx512F.GetMantissa(Vector512.Create(ordinary), 4).AsInt32());
			Check("Avx512F.GetMantissa 7, floats, 512", mantissas7, Avx512F.GetMantissa(Vector512.Create(ordinary), 7).AsInt32());
			Check("Avx512F.TernaryLogic CA, floats, 512", ternaryCA, Avx512F.TernaryLogic(Vector512.Create(floatBits).AsSingle(), Vector512.Create(otherFloatBits).AsSingle(), Vector512.Create(specialInts).AsSingle(), 0xCA).AsInt32());
			Check("Avx512F.TernaryLogic 96, floats, 512", ternary96, Avx512F.TernaryLogic(Vector512.Create(floatBits).AsSingle(), Vector512.Create(otherFloatBits).AsSingle(), Vector512.Create(specialInts).AsSingle(), 0x96).AsInt32());
			Check("Avx512F.TernaryLogic 1B, floats, 512", ternary1B, Avx512F.TernaryLogic(Vector512.Create(floatBits).AsSingle(), Vector512.Create(otherFloatBits).AsSingle(), Vector512.Create(specialInts).AsSingle(), 0x1B).AsInt32());
			Check("Avx512DQ.Classify 01, doubles, 512", classesOfDoubles01, Avx512DQ.Classify(Vector512.Create(specialLongs).AsDouble(), 0x01).AsInt64());
			Check("Avx512DQ.Classify 18, doubles, 512", classesOfDoubles18, Avx512DQ.Classify(Vector512.Create(specialLongs).AsDouble(), 0x18).AsInt64());
			Check("Avx512DQ.Classify 26, doubles, 512", classesOfDoubles26, Avx512DQ.Classify(Vector512.Create(specialLongs).AsDouble(), 0x26).AsInt64());
			Check("Avx512DQ.Classify C0, doubles, 512", classesOfDoublesC0, Avx512DQ.Classify(Vector512.Create(specialLongs).AsDouble(), 0xC0).AsInt64());
			Check("Avx512DQ.Classify 5A, doubles, 512", classesOfDoubles5A, Avx512DQ.Classify(Vector512.Create(specialLongs).AsDouble(), 0x5A).AsInt64());
			Check("Avx512F.Fixup A, doubles, 512", fixedDoublesA, Avx512F.Fixup(Vector512.Create(doubleBits).AsDouble(), Vector512.Create(specialLongs).AsDouble(), Vector512.Create(0x01459822L), 0).AsInt64());
			Check("Avx512F.Fixup B, doubles, 512", fixedDoublesB, Avx512F.Fixup(Vector512.Create(doubleBits).AsDouble(), Vector512.Create(specialLongs).AsDouble(), Vector512.Create(0xCB66A703L), 0).AsInt64());
			Check("Avx512F.Fixup C, doubles, 512", fixedDoublesC, Avx512F.Fixup(Vector512.Create(doubleBits).AsDouble(), Vector512.Create(specialLongs).AsDouble(), Vector512.Create(0x6C0FED31L), 0).AsInt64());
			Check("Avx512F.GetMantissa 0, doubles, 512", mantissasOfDoubles0, Avx512F.GetMantissa(Vector512.Create(ordinaryDoubles), 0).AsInt64());
			Check("Avx512F.GetMantissa 1, doubles, 512", mantissasOfDoubles1, Avx512F.GetMantissa(Vector512.Create(ordinaryDoubles), 1).AsInt64());
			Check("Avx512F.GetMantissa 2, doubles, 512", mantissasOfDoubles2, Avx512F.GetMantissa(Vector512.Create(ordinaryDoubles), 2).AsInt64());
			Check("Avx512F.GetMantissa 3, doubles, 512", mantissasOfDoubles3, Avx512F.GetMantissa(Vector512.Create(ordinaryDoubles), 3).AsInt64());
			Check("Avx512F.GetMantissa 4, doubles, 512", mantissasOfDoubles4, Avx512F.GetMantissa(Vector512.Create(ordinaryDoubles), 4).AsInt64());
			Check("Avx512F.GetMantissa 7, doubles, 512", mantissasOfDoubles7, Avx512F.GetMantissa(Vector512.Create(ordinaryDoubles), 7).AsInt64());
			Check("Avx512F.TernaryLogic CA, doubles, 512", ternaryOfDoublesCA, Avx512F.TernaryLogic(Vector512.Create(doubleBits).AsDouble(), Vector512.Create(otherDoubleBits).AsDouble(), Vector512.Create(specialLongs).AsDouble(), 0xCA).AsInt64());
			Check("Avx512F.TernaryLogic 96, doubles, 512", ternaryOfDoubles96, Avx512F.TernaryLogic(Vector512.Create(doubleBits).AsDouble(), Vector512.Create(otherDoubleBits).AsDouble(), Vector512.Create(specialLongs).AsDouble(), 0x96).AsInt64());
			Check("Avx512F.TernaryLogic 1B, doubles, 512", ternaryOfDoubles1B, Avx512F.TernaryLogic(Vector512.Create(doubleBits).AsDouble(), Vector512.Create(otherDoubleBits).AsDouble(), Vector512.Create(specialLongs).AsDouble(), 0x1B).AsInt64());
		}

		if (Avx512F.VL.IsSupported && Avx512DQ.VL.IsSupported)
		{
			Check("Avx512DQ.VL.Classify 01, floats, 256", First(classes01, 8), Avx512DQ.VL.Classify(Vector256.Create(First(specialInts, 8)).AsSingle(), 0x01).AsInt32());
			Check("Avx512DQ.VL.Classify 18, floats, 256", First(classes18, 8), Avx512DQ.VL.Classify(Vector256.Create(First(specialInts, 8)).AsSingle(), 0x18).AsInt32());
			Check("Avx512DQ.VL.Classify 26, floats, 256", First(classes26, 8), Avx512DQ.VL.Classify(Vector256.Create(First(specialInts, 8)).AsSingle(), 0x26).AsInt32());
			Check("Avx512DQ.VL.Classify C0, floats, 256", First(classesC0, 8), Avx512DQ.VL.Classify(Vector256.Create(First(specialInts, 8)).AsSingle(), 0xC0).AsInt32());
			Check("Avx512DQ.VL.Classify 5A, floats, 256", First(classes5A, 8), Avx512DQ.VL.Classify(Vector256.Create(First(specialInts, 8)).AsSingle(), 0x5A).AsInt32());
			Check("Avx512F.VL.Fixup A, floats, 256", First(fixedA, 8), Avx512F.VL.Fixup(Vector256.Create(First(floatBits, 8)).AsSingle(), Vector256.Create(First(specialInts, 8)).AsSingle(), Vector256.Create(unchecked((int)0x01459822)), 0).AsInt32());
			Check("Avx512F.VL.Fixup B, floats, 256", First(fixedB, 8), Avx512F.VL.Fixup(Vector256.Create(First(floatBits, 8)).AsSingle(), Vector256.Create(First(specialInts, 8)).AsSingle(), Vector256.Create(unchecked((int)0xCB66A703)), 0).AsInt32());
			Check("Avx512F.VL.Fixup C, floats, 256", First(fixedC, 8), Avx512F.VL.Fixup(Vector256.Create(First(floatBits, 8)).AsSingle(), Vector256.Create(First(specialInts, 8)).AsSingle(), Vector256.Create(unchecked((int)0x6C0FED31)), 0).AsInt32());
			Check("Avx512F.VL.GetMantissa 0, floats, 256", First(mantissas0, 8), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinary, 8)), 0).AsInt32());
			Check("Avx512F.VL.GetMantissa 1, floats, 256", First(mantissas1, 8), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinary, 8)), 1).AsInt32());
			Check("Avx512F.VL.GetMantissa 2, floats, 256", First(mantissas2, 8), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinary, 8)), 2).AsInt32());
			Check("Avx512F.VL.GetMantissa 3, floats, 256", First(mantissas3, 8), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinary, 8)), 3).AsInt32());
			Check("Avx512F.VL.GetMantissa 4, floats, 256", First(mantissas4, 8), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinary, 8)), 4).AsInt32());
			Check("Avx512F.VL.GetMantissa 7, floats, 256", First(mantissas7, 8), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinary, 8)), 7).AsInt32());
			Check("Avx512F.VL.TernaryLogic CA, floats, 256", First(ternaryCA, 8), Avx512F.VL.TernaryLogic(Vector256.Create(First(floatBits, 8)).AsSingle(), Vector256.Create(First(otherFloatBits, 8)).AsSingle(), Vector256.Create(First(specialInts, 8)).AsSingle(), 0xCA).AsInt32());
			Check("Avx512F.VL.TernaryLogic 96, floats, 256", First(ternary96, 8), Avx512F.VL.TernaryLogic(Vector256.Create(First(floatBits, 8)).AsSingle(), Vector256.Create(First(otherFloatBits, 8)).AsSingle(), Vector256.Create(First(specialInts, 8)).AsSingle(), 0x96).AsInt32());
			Check("Avx512F.VL.TernaryLogic 1B, floats, 256", First(ternary1B, 8), Avx512F.VL.TernaryLogic(Vector256.Create(First(floatBits, 8)).AsSingle(), Vector256.Create(First(otherFloatBits, 8)).AsSingle(), Vector256.Create(First(specialInts, 8)).AsSingle(), 0x1B).AsInt32());
			Check("Avx512F.VL.CompareEqual, floats, 256", First(comparedEqual, 8), Avx512F.VL.CompareEqual(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareEqual, floats, 256, upper", Each(8, i => comparedEqual[i + 8]), Avx512F.VL.CompareEqual(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotEqual, floats, 256", First(comparedNotEqual, 8), Avx512F.VL.CompareNotEqual(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotEqual, floats, 256, upper", Each(8, i => comparedNotEqual[i + 8]), Avx512F.VL.CompareNotEqual(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThan, floats, 256", First(comparedLessThan, 8), Avx512F.VL.CompareLessThan(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThan, floats, 256, upper", Each(8, i => comparedLessThan[i + 8]), Avx512F.VL.CompareLessThan(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThanOrEqual, floats, 256", First(comparedLessThanOrEqual, 8), Avx512F.VL.CompareLessThanOrEqual(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThanOrEqual, floats, 256, upper", Each(8, i => comparedLessThanOrEqual[i + 8]), Avx512F.VL.CompareLessThanOrEqual(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThan, floats, 256", First(comparedGreaterThan, 8), Avx512F.VL.CompareGreaterThan(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThan, floats, 256, upper", Each(8, i => comparedGreaterThan[i + 8]), Avx512F.VL.CompareGreaterThan(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, floats, 256", First(comparedGreaterThanOrEqual, 8), Avx512F.VL.CompareGreaterThanOrEqual(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, floats, 256, upper", Each(8, i => comparedGreaterThanOrEqual[i + 8]), Avx512F.VL.CompareGreaterThanOrEqual(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThan, floats, 256", First(comparedNotLessThan, 8), Avx512F.VL.CompareNotLessThan(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThan, floats, 256, upper", Each(8, i => comparedNotLessThan[i + 8]), Avx512F.VL.CompareNotLessThan(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, floats, 256", First(comparedNotLessThanOrEqual, 8), Avx512F.VL.CompareNotLessThanOrEqual(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, floats, 256, upper", Each(8, i => comparedNotLessThanOrEqual[i + 8]), Avx512F.VL.CompareNotLessThanOrEqual(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThan, floats, 256", First(comparedNotGreaterThan, 8), Avx512F.VL.CompareNotGreaterThan(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThan, floats, 256, upper", Each(8, i => comparedNotGreaterThan[i + 8]), Avx512F.VL.CompareNotGreaterThan(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, floats, 256", First(comparedNotGreaterThanOrEqual, 8), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, floats, 256, upper", Each(8, i => comparedNotGreaterThanOrEqual[i + 8]), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareOrdered, floats, 256", First(comparedOrdered, 8), Avx512F.VL.CompareOrdered(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareOrdered, floats, 256, upper", Each(8, i => comparedOrdered[i + 8]), Avx512F.VL.CompareOrdered(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareUnordered, floats, 256", First(comparedUnordered, 8), Avx512F.VL.CompareUnordered(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareUnordered, floats, 256, upper", Each(8, i => comparedUnordered[i + 8]), Avx512F.VL.CompareUnordered(Vector256.Create(Each(8, i => leftBits[i + 8])).AsSingle(), Vector256.Create(Each(8, i => rightBits[i + 8])).AsSingle()).AsInt32());
			Check("Avx512F.VL.Compare, floats, 256", First(comparedLessThan, 8), Avx512F.VL.Compare(Vector256.Create(First(leftBits, 8)).AsSingle(), Vector256.Create(First(rightBits, 8)).AsSingle(), FloatComparisonMode.OrderedLessThanNonSignaling).AsInt32());
			Check("Avx512DQ.VL.Classify 01, doubles, 256", First(classesOfDoubles01, 4), Avx512DQ.VL.Classify(Vector256.Create(First(specialLongs, 4)).AsDouble(), 0x01).AsInt64());
			Check("Avx512DQ.VL.Classify 18, doubles, 256", First(classesOfDoubles18, 4), Avx512DQ.VL.Classify(Vector256.Create(First(specialLongs, 4)).AsDouble(), 0x18).AsInt64());
			Check("Avx512DQ.VL.Classify 26, doubles, 256", First(classesOfDoubles26, 4), Avx512DQ.VL.Classify(Vector256.Create(First(specialLongs, 4)).AsDouble(), 0x26).AsInt64());
			Check("Avx512DQ.VL.Classify C0, doubles, 256", First(classesOfDoublesC0, 4), Avx512DQ.VL.Classify(Vector256.Create(First(specialLongs, 4)).AsDouble(), 0xC0).AsInt64());
			Check("Avx512DQ.VL.Classify 5A, doubles, 256", First(classesOfDoubles5A, 4), Avx512DQ.VL.Classify(Vector256.Create(First(specialLongs, 4)).AsDouble(), 0x5A).AsInt64());
			Check("Avx512F.VL.Fixup A, doubles, 256", First(fixedDoublesA, 4), Avx512F.VL.Fixup(Vector256.Create(First(doubleBits, 4)).AsDouble(), Vector256.Create(First(specialLongs, 4)).AsDouble(), Vector256.Create(0x01459822L), 0).AsInt64());
			Check("Avx512F.VL.Fixup B, doubles, 256", First(fixedDoublesB, 4), Avx512F.VL.Fixup(Vector256.Create(First(doubleBits, 4)).AsDouble(), Vector256.Create(First(specialLongs, 4)).AsDouble(), Vector256.Create(0xCB66A703L), 0).AsInt64());
			Check("Avx512F.VL.Fixup C, doubles, 256", First(fixedDoublesC, 4), Avx512F.VL.Fixup(Vector256.Create(First(doubleBits, 4)).AsDouble(), Vector256.Create(First(specialLongs, 4)).AsDouble(), Vector256.Create(0x6C0FED31L), 0).AsInt64());
			Check("Avx512F.VL.GetMantissa 0, doubles, 256", First(mantissasOfDoubles0, 4), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinaryDoubles, 4)), 0).AsInt64());
			Check("Avx512F.VL.GetMantissa 1, doubles, 256", First(mantissasOfDoubles1, 4), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinaryDoubles, 4)), 1).AsInt64());
			Check("Avx512F.VL.GetMantissa 2, doubles, 256", First(mantissasOfDoubles2, 4), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinaryDoubles, 4)), 2).AsInt64());
			Check("Avx512F.VL.GetMantissa 3, doubles, 256", First(mantissasOfDoubles3, 4), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinaryDoubles, 4)), 3).AsInt64());
			Check("Avx512F.VL.GetMantissa 4, doubles, 256", First(mantissasOfDoubles4, 4), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinaryDoubles, 4)), 4).AsInt64());
			Check("Avx512F.VL.GetMantissa 7, doubles, 256", First(mantissasOfDoubles7, 4), Avx512F.VL.GetMantissa(Vector256.Create(First(ordinaryDoubles, 4)), 7).AsInt64());
			Check("Avx512F.VL.TernaryLogic CA, doubles, 256", First(ternaryOfDoublesCA, 4), Avx512F.VL.TernaryLogic(Vector256.Create(First(doubleBits, 4)).AsDouble(), Vector256.Create(First(otherDoubleBits, 4)).AsDouble(), Vector256.Create(First(specialLongs, 4)).AsDouble(), 0xCA).AsInt64());
			Check("Avx512F.VL.TernaryLogic 96, doubles, 256", First(ternaryOfDoubles96, 4), Avx512F.VL.TernaryLogic(Vector256.Create(First(doubleBits, 4)).AsDouble(), Vector256.Create(First(otherDoubleBits, 4)).AsDouble(), Vector256.Create(First(specialLongs, 4)).AsDouble(), 0x96).AsInt64());
			Check("Avx512F.VL.TernaryLogic 1B, doubles, 256", First(ternaryOfDoubles1B, 4), Avx512F.VL.TernaryLogic(Vector256.Create(First(doubleBits, 4)).AsDouble(), Vector256.Create(First(otherDoubleBits, 4)).AsDouble(), Vector256.Create(First(specialLongs, 4)).AsDouble(), 0x1B).AsInt64());
			Check("Avx512F.VL.CompareEqual, doubles, 256", First(comparedDoublesEqual, 4), Avx512F.VL.CompareEqual(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareEqual, doubles, 256, upper", Each(4, i => comparedDoublesEqual[i + 4]), Avx512F.VL.CompareEqual(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotEqual, doubles, 256", First(comparedDoublesNotEqual, 4), Avx512F.VL.CompareNotEqual(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotEqual, doubles, 256, upper", Each(4, i => comparedDoublesNotEqual[i + 4]), Avx512F.VL.CompareNotEqual(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThan, doubles, 256", First(comparedDoublesLessThan, 4), Avx512F.VL.CompareLessThan(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThan, doubles, 256, upper", Each(4, i => comparedDoublesLessThan[i + 4]), Avx512F.VL.CompareLessThan(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThanOrEqual, doubles, 256", First(comparedDoublesLessThanOrEqual, 4), Avx512F.VL.CompareLessThanOrEqual(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThanOrEqual, doubles, 256, upper", Each(4, i => comparedDoublesLessThanOrEqual[i + 4]), Avx512F.VL.CompareLessThanOrEqual(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThan, doubles, 256", First(comparedDoublesGreaterThan, 4), Avx512F.VL.CompareGreaterThan(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThan, doubles, 256, upper", Each(4, i => comparedDoublesGreaterThan[i + 4]), Avx512F.VL.CompareGreaterThan(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, doubles, 256", First(comparedDoublesGreaterThanOrEqual, 4), Avx512F.VL.CompareGreaterThanOrEqual(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, doubles, 256, upper", Each(4, i => comparedDoublesGreaterThanOrEqual[i + 4]), Avx512F.VL.CompareGreaterThanOrEqual(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThan, doubles, 256", First(comparedDoublesNotLessThan, 4), Avx512F.VL.CompareNotLessThan(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThan, doubles, 256, upper", Each(4, i => comparedDoublesNotLessThan[i + 4]), Avx512F.VL.CompareNotLessThan(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, doubles, 256", First(comparedDoublesNotLessThanOrEqual, 4), Avx512F.VL.CompareNotLessThanOrEqual(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, doubles, 256, upper", Each(4, i => comparedDoublesNotLessThanOrEqual[i + 4]), Avx512F.VL.CompareNotLessThanOrEqual(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThan, doubles, 256", First(comparedDoublesNotGreaterThan, 4), Avx512F.VL.CompareNotGreaterThan(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThan, doubles, 256, upper", Each(4, i => comparedDoublesNotGreaterThan[i + 4]), Avx512F.VL.CompareNotGreaterThan(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, doubles, 256", First(comparedDoublesNotGreaterThanOrEqual, 4), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, doubles, 256, upper", Each(4, i => comparedDoublesNotGreaterThanOrEqual[i + 4]), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareOrdered, doubles, 256", First(comparedDoublesOrdered, 4), Avx512F.VL.CompareOrdered(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareOrdered, doubles, 256, upper", Each(4, i => comparedDoublesOrdered[i + 4]), Avx512F.VL.CompareOrdered(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareUnordered, doubles, 256", First(comparedDoublesUnordered, 4), Avx512F.VL.CompareUnordered(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareUnordered, doubles, 256, upper", Each(4, i => comparedDoublesUnordered[i + 4]), Avx512F.VL.CompareUnordered(Vector256.Create(Each(4, i => leftLongs[i + 4])).AsDouble(), Vector256.Create(Each(4, i => rightLongs[i + 4])).AsDouble()).AsInt64());
			Check("Avx512F.VL.Compare, doubles, 256", First(comparedDoublesNotLessThanOrEqual, 4), Avx512F.VL.Compare(Vector256.Create(First(leftLongs, 4)).AsDouble(), Vector256.Create(First(rightLongs, 4)).AsDouble(), FloatComparisonMode.UnorderedNotLessThanOrEqualNonSignaling).AsInt64());
			Check("Avx512DQ.VL.Classify 01, floats, 128", First(classes01, 4), Avx512DQ.VL.Classify(Vector128.Create(First(specialInts, 4)).AsSingle(), 0x01).AsInt32());
			Check("Avx512DQ.VL.Classify 18, floats, 128", First(classes18, 4), Avx512DQ.VL.Classify(Vector128.Create(First(specialInts, 4)).AsSingle(), 0x18).AsInt32());
			Check("Avx512DQ.VL.Classify 26, floats, 128", First(classes26, 4), Avx512DQ.VL.Classify(Vector128.Create(First(specialInts, 4)).AsSingle(), 0x26).AsInt32());
			Check("Avx512DQ.VL.Classify C0, floats, 128", First(classesC0, 4), Avx512DQ.VL.Classify(Vector128.Create(First(specialInts, 4)).AsSingle(), 0xC0).AsInt32());
			Check("Avx512DQ.VL.Classify 5A, floats, 128", First(classes5A, 4), Avx512DQ.VL.Classify(Vector128.Create(First(specialInts, 4)).AsSingle(), 0x5A).AsInt32());
			Check("Avx512F.VL.Fixup A, floats, 128", First(fixedA, 4), Avx512F.VL.Fixup(Vector128.Create(First(floatBits, 4)).AsSingle(), Vector128.Create(First(specialInts, 4)).AsSingle(), Vector128.Create(unchecked((int)0x01459822)), 0).AsInt32());
			Check("Avx512F.VL.Fixup B, floats, 128", First(fixedB, 4), Avx512F.VL.Fixup(Vector128.Create(First(floatBits, 4)).AsSingle(), Vector128.Create(First(specialInts, 4)).AsSingle(), Vector128.Create(unchecked((int)0xCB66A703)), 0).AsInt32());
			Check("Avx512F.VL.Fixup C, floats, 128", First(fixedC, 4), Avx512F.VL.Fixup(Vector128.Create(First(floatBits, 4)).AsSingle(), Vector128.Create(First(specialInts, 4)).AsSingle(), Vector128.Create(unchecked((int)0x6C0FED31)), 0).AsInt32());
			Check("Avx512F.VL.GetMantissa 0, floats, 128", First(mantissas0, 4), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinary, 4)), 0).AsInt32());
			Check("Avx512F.VL.GetMantissa 1, floats, 128", First(mantissas1, 4), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinary, 4)), 1).AsInt32());
			Check("Avx512F.VL.GetMantissa 2, floats, 128", First(mantissas2, 4), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinary, 4)), 2).AsInt32());
			Check("Avx512F.VL.GetMantissa 3, floats, 128", First(mantissas3, 4), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinary, 4)), 3).AsInt32());
			Check("Avx512F.VL.GetMantissa 4, floats, 128", First(mantissas4, 4), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinary, 4)), 4).AsInt32());
			Check("Avx512F.VL.GetMantissa 7, floats, 128", First(mantissas7, 4), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinary, 4)), 7).AsInt32());
			Check("Avx512F.VL.TernaryLogic CA, floats, 128", First(ternaryCA, 4), Avx512F.VL.TernaryLogic(Vector128.Create(First(floatBits, 4)).AsSingle(), Vector128.Create(First(otherFloatBits, 4)).AsSingle(), Vector128.Create(First(specialInts, 4)).AsSingle(), 0xCA).AsInt32());
			Check("Avx512F.VL.TernaryLogic 96, floats, 128", First(ternary96, 4), Avx512F.VL.TernaryLogic(Vector128.Create(First(floatBits, 4)).AsSingle(), Vector128.Create(First(otherFloatBits, 4)).AsSingle(), Vector128.Create(First(specialInts, 4)).AsSingle(), 0x96).AsInt32());
			Check("Avx512F.VL.TernaryLogic 1B, floats, 128", First(ternary1B, 4), Avx512F.VL.TernaryLogic(Vector128.Create(First(floatBits, 4)).AsSingle(), Vector128.Create(First(otherFloatBits, 4)).AsSingle(), Vector128.Create(First(specialInts, 4)).AsSingle(), 0x1B).AsInt32());
			Check("Avx512F.VL.CompareEqual, floats, 128", First(comparedEqual, 4), Avx512F.VL.CompareEqual(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareEqual, floats, 128, upper", Each(4, i => comparedEqual[i + 12]), Avx512F.VL.CompareEqual(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotEqual, floats, 128", First(comparedNotEqual, 4), Avx512F.VL.CompareNotEqual(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotEqual, floats, 128, upper", Each(4, i => comparedNotEqual[i + 12]), Avx512F.VL.CompareNotEqual(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThan, floats, 128", First(comparedLessThan, 4), Avx512F.VL.CompareLessThan(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThan, floats, 128, upper", Each(4, i => comparedLessThan[i + 12]), Avx512F.VL.CompareLessThan(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThanOrEqual, floats, 128", First(comparedLessThanOrEqual, 4), Avx512F.VL.CompareLessThanOrEqual(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareLessThanOrEqual, floats, 128, upper", Each(4, i => comparedLessThanOrEqual[i + 12]), Avx512F.VL.CompareLessThanOrEqual(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThan, floats, 128", First(comparedGreaterThan, 4), Avx512F.VL.CompareGreaterThan(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThan, floats, 128, upper", Each(4, i => comparedGreaterThan[i + 12]), Avx512F.VL.CompareGreaterThan(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, floats, 128", First(comparedGreaterThanOrEqual, 4), Avx512F.VL.CompareGreaterThanOrEqual(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, floats, 128, upper", Each(4, i => comparedGreaterThanOrEqual[i + 12]), Avx512F.VL.CompareGreaterThanOrEqual(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThan, floats, 128", First(comparedNotLessThan, 4), Avx512F.VL.CompareNotLessThan(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThan, floats, 128, upper", Each(4, i => comparedNotLessThan[i + 12]), Avx512F.VL.CompareNotLessThan(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, floats, 128", First(comparedNotLessThanOrEqual, 4), Avx512F.VL.CompareNotLessThanOrEqual(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, floats, 128, upper", Each(4, i => comparedNotLessThanOrEqual[i + 12]), Avx512F.VL.CompareNotLessThanOrEqual(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThan, floats, 128", First(comparedNotGreaterThan, 4), Avx512F.VL.CompareNotGreaterThan(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThan, floats, 128, upper", Each(4, i => comparedNotGreaterThan[i + 12]), Avx512F.VL.CompareNotGreaterThan(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, floats, 128", First(comparedNotGreaterThanOrEqual, 4), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, floats, 128, upper", Each(4, i => comparedNotGreaterThanOrEqual[i + 12]), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareOrdered, floats, 128", First(comparedOrdered, 4), Avx512F.VL.CompareOrdered(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareOrdered, floats, 128, upper", Each(4, i => comparedOrdered[i + 12]), Avx512F.VL.CompareOrdered(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareUnordered, floats, 128", First(comparedUnordered, 4), Avx512F.VL.CompareUnordered(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle()).AsInt32());
			Check("Avx512F.VL.CompareUnordered, floats, 128, upper", Each(4, i => comparedUnordered[i + 12]), Avx512F.VL.CompareUnordered(Vector128.Create(Each(4, i => leftBits[i + 12])).AsSingle(), Vector128.Create(Each(4, i => rightBits[i + 12])).AsSingle()).AsInt32());
			Check("Avx512F.VL.Compare, floats, 128", First(comparedLessThan, 4), Avx512F.VL.Compare(Vector128.Create(First(leftBits, 4)).AsSingle(), Vector128.Create(First(rightBits, 4)).AsSingle(), FloatComparisonMode.OrderedLessThanNonSignaling).AsInt32());
			Check("Avx512DQ.VL.Classify 01, doubles, 128", First(classesOfDoubles01, 2), Avx512DQ.VL.Classify(Vector128.Create(First(specialLongs, 2)).AsDouble(), 0x01).AsInt64());
			Check("Avx512DQ.VL.Classify 18, doubles, 128", First(classesOfDoubles18, 2), Avx512DQ.VL.Classify(Vector128.Create(First(specialLongs, 2)).AsDouble(), 0x18).AsInt64());
			Check("Avx512DQ.VL.Classify 26, doubles, 128", First(classesOfDoubles26, 2), Avx512DQ.VL.Classify(Vector128.Create(First(specialLongs, 2)).AsDouble(), 0x26).AsInt64());
			Check("Avx512DQ.VL.Classify C0, doubles, 128", First(classesOfDoublesC0, 2), Avx512DQ.VL.Classify(Vector128.Create(First(specialLongs, 2)).AsDouble(), 0xC0).AsInt64());
			Check("Avx512DQ.VL.Classify 5A, doubles, 128", First(classesOfDoubles5A, 2), Avx512DQ.VL.Classify(Vector128.Create(First(specialLongs, 2)).AsDouble(), 0x5A).AsInt64());
			Check("Avx512F.VL.Fixup A, doubles, 128", First(fixedDoublesA, 2), Avx512F.VL.Fixup(Vector128.Create(First(doubleBits, 2)).AsDouble(), Vector128.Create(First(specialLongs, 2)).AsDouble(), Vector128.Create(0x01459822L), 0).AsInt64());
			Check("Avx512F.VL.Fixup B, doubles, 128", First(fixedDoublesB, 2), Avx512F.VL.Fixup(Vector128.Create(First(doubleBits, 2)).AsDouble(), Vector128.Create(First(specialLongs, 2)).AsDouble(), Vector128.Create(0xCB66A703L), 0).AsInt64());
			Check("Avx512F.VL.Fixup C, doubles, 128", First(fixedDoublesC, 2), Avx512F.VL.Fixup(Vector128.Create(First(doubleBits, 2)).AsDouble(), Vector128.Create(First(specialLongs, 2)).AsDouble(), Vector128.Create(0x6C0FED31L), 0).AsInt64());
			Check("Avx512F.VL.GetMantissa 0, doubles, 128", First(mantissasOfDoubles0, 2), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinaryDoubles, 2)), 0).AsInt64());
			Check("Avx512F.VL.GetMantissa 1, doubles, 128", First(mantissasOfDoubles1, 2), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinaryDoubles, 2)), 1).AsInt64());
			Check("Avx512F.VL.GetMantissa 2, doubles, 128", First(mantissasOfDoubles2, 2), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinaryDoubles, 2)), 2).AsInt64());
			Check("Avx512F.VL.GetMantissa 3, doubles, 128", First(mantissasOfDoubles3, 2), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinaryDoubles, 2)), 3).AsInt64());
			Check("Avx512F.VL.GetMantissa 4, doubles, 128", First(mantissasOfDoubles4, 2), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinaryDoubles, 2)), 4).AsInt64());
			Check("Avx512F.VL.GetMantissa 7, doubles, 128", First(mantissasOfDoubles7, 2), Avx512F.VL.GetMantissa(Vector128.Create(First(ordinaryDoubles, 2)), 7).AsInt64());
			Check("Avx512F.VL.TernaryLogic CA, doubles, 128", First(ternaryOfDoublesCA, 2), Avx512F.VL.TernaryLogic(Vector128.Create(First(doubleBits, 2)).AsDouble(), Vector128.Create(First(otherDoubleBits, 2)).AsDouble(), Vector128.Create(First(specialLongs, 2)).AsDouble(), 0xCA).AsInt64());
			Check("Avx512F.VL.TernaryLogic 96, doubles, 128", First(ternaryOfDoubles96, 2), Avx512F.VL.TernaryLogic(Vector128.Create(First(doubleBits, 2)).AsDouble(), Vector128.Create(First(otherDoubleBits, 2)).AsDouble(), Vector128.Create(First(specialLongs, 2)).AsDouble(), 0x96).AsInt64());
			Check("Avx512F.VL.TernaryLogic 1B, doubles, 128", First(ternaryOfDoubles1B, 2), Avx512F.VL.TernaryLogic(Vector128.Create(First(doubleBits, 2)).AsDouble(), Vector128.Create(First(otherDoubleBits, 2)).AsDouble(), Vector128.Create(First(specialLongs, 2)).AsDouble(), 0x1B).AsInt64());
			Check("Avx512F.VL.CompareEqual, doubles, 128", First(comparedDoublesEqual, 2), Avx512F.VL.CompareEqual(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareEqual, doubles, 128, upper", Each(2, i => comparedDoublesEqual[i + 6]), Avx512F.VL.CompareEqual(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotEqual, doubles, 128", First(comparedDoublesNotEqual, 2), Avx512F.VL.CompareNotEqual(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotEqual, doubles, 128, upper", Each(2, i => comparedDoublesNotEqual[i + 6]), Avx512F.VL.CompareNotEqual(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThan, doubles, 128", First(comparedDoublesLessThan, 2), Avx512F.VL.CompareLessThan(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThan, doubles, 128, upper", Each(2, i => comparedDoublesLessThan[i + 6]), Avx512F.VL.CompareLessThan(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThanOrEqual, doubles, 128", First(comparedDoublesLessThanOrEqual, 2), Avx512F.VL.CompareLessThanOrEqual(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareLessThanOrEqual, doubles, 128, upper", Each(2, i => comparedDoublesLessThanOrEqual[i + 6]), Avx512F.VL.CompareLessThanOrEqual(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThan, doubles, 128", First(comparedDoublesGreaterThan, 2), Avx512F.VL.CompareGreaterThan(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThan, doubles, 128, upper", Each(2, i => comparedDoublesGreaterThan[i + 6]), Avx512F.VL.CompareGreaterThan(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, doubles, 128", First(comparedDoublesGreaterThanOrEqual, 2), Avx512F.VL.CompareGreaterThanOrEqual(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareGreaterThanOrEqual, doubles, 128, upper", Each(2, i => comparedDoublesGreaterThanOrEqual[i + 6]), Avx512F.VL.CompareGreaterThanOrEqual(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThan, doubles, 128", First(comparedDoublesNotLessThan, 2), Avx512F.VL.CompareNotLessThan(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThan, doubles, 128, upper", Each(2, i => comparedDoublesNotLessThan[i + 6]), Avx512F.VL.CompareNotLessThan(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, doubles, 128", First(comparedDoublesNotLessThanOrEqual, 2), Avx512F.VL.CompareNotLessThanOrEqual(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotLessThanOrEqual, doubles, 128, upper", Each(2, i => comparedDoublesNotLessThanOrEqual[i + 6]), Avx512F.VL.CompareNotLessThanOrEqual(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThan, doubles, 128", First(comparedDoublesNotGreaterThan, 2), Avx512F.VL.CompareNotGreaterThan(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThan, doubles, 128, upper", Each(2, i => comparedDoublesNotGreaterThan[i + 6]), Avx512F.VL.CompareNotGreaterThan(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, doubles, 128", First(comparedDoublesNotGreaterThanOrEqual, 2), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareNotGreaterThanOrEqual, doubles, 128, upper", Each(2, i => comparedDoublesNotGreaterThanOrEqual[i + 6]), Avx512F.VL.CompareNotGreaterThanOrEqual(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareOrdered, doubles, 128", First(comparedDoublesOrdered, 2), Avx512F.VL.CompareOrdered(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareOrdered, doubles, 128, upper", Each(2, i => comparedDoublesOrdered[i + 6]), Avx512F.VL.CompareOrdered(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareUnordered, doubles, 128", First(comparedDoublesUnordered, 2), Avx512F.VL.CompareUnordered(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble()).AsInt64());
			Check("Avx512F.VL.CompareUnordered, doubles, 128, upper", Each(2, i => comparedDoublesUnordered[i + 6]), Avx512F.VL.CompareUnordered(Vector128.Create(Each(2, i => leftLongs[i + 6])).AsDouble(), Vector128.Create(Each(2, i => rightLongs[i + 6])).AsDouble()).AsInt64());
			Check("Avx512F.VL.Compare, doubles, 128", First(comparedDoublesNotLessThanOrEqual, 2), Avx512F.VL.Compare(Vector128.Create(First(leftLongs, 2)).AsDouble(), Vector128.Create(First(rightLongs, 2)).AsDouble(), FloatComparisonMode.UnorderedNotLessThanOrEqualNonSignaling).AsInt64());
		}

		if (Avx512BW.IsSupported)
		{
			Check("Avx512BW.SumAbsoluteDifferencesInBlock32 E4, 512", sumsE4, Avx512BW.SumAbsoluteDifferencesInBlock32(Vector512.Create(wb), Vector512.Create(wc), 0xE4));
			Check("Avx512BW.SumAbsoluteDifferencesInBlock32 1B, 512", sums1B, Avx512BW.SumAbsoluteDifferencesInBlock32(Vector512.Create(wb), Vector512.Create(wc), 0x1B));
			Check("Avx512BW.SumAbsoluteDifferencesInBlock32 4E, 512", sums4E, Avx512BW.SumAbsoluteDifferencesInBlock32(Vector512.Create(wb), Vector512.Create(wc), 0x4E));
		}

		if (Avx512BW.VL.IsSupported)
		{
			Check("Avx512BW.VL.SumAbsoluteDifferencesInBlock32 E4, 256", First(sumsE4, 16), Avx512BW.VL.SumAbsoluteDifferencesInBlock32(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0xE4));
			Check("Avx512BW.VL.SumAbsoluteDifferencesInBlock32 1B, 256", First(sums1B, 16), Avx512BW.VL.SumAbsoluteDifferencesInBlock32(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x1B));
			Check("Avx512BW.VL.SumAbsoluteDifferencesInBlock32 4E, 256", First(sums4E, 16), Avx512BW.VL.SumAbsoluteDifferencesInBlock32(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x4E));
			Check("Avx512BW.VL.SumAbsoluteDifferencesInBlock32 E4, 128", First(sumsE4, 8), Avx512BW.VL.SumAbsoluteDifferencesInBlock32(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 0xE4));
			Check("Avx512BW.VL.SumAbsoluteDifferencesInBlock32 1B, 128", First(sums1B, 8), Avx512BW.VL.SumAbsoluteDifferencesInBlock32(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 0x1B));
			Check("Avx512BW.VL.SumAbsoluteDifferencesInBlock32 4E, 128", First(sums4E, 8), Avx512BW.VL.SumAbsoluteDifferencesInBlock32(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 0x4E));
		}
	}
}
