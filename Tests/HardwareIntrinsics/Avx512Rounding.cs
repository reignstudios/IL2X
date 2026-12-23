using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

// AVX-512: the methods that are given a rounding mode (FloatRoundingMode), the ones that work on the lowest
// element of a vector and keep the others, and the conversions that cut a number to fewer bits. As everywhere in
// this test, plain code computes each result and prints it, and the intrinsic has to agree where the build has
// its instruction set. The plain code rounds on its own: it takes the nearest result, finds out on which side of
// it the exact result lies, and steps to the next number where the mode asks for it.
// This file is generated (the plain code at its head is not).
internal static unsafe partial class Program
{
	private static readonly FloatRoundingMode[] roundingModes = { FloatRoundingMode.ToEven, FloatRoundingMode.ToNegativeInfinity, FloatRoundingMode.ToPositiveInfinity, FloatRoundingMode.ToZero };

	private static float NextFloat(float value, bool up)
	{
		if (value == 0) return up ? float.Epsilon : -float.Epsilon;
		int bits = BitConverter.SingleToInt32Bits(value);
		return BitConverter.Int32BitsToSingle((value > 0) == up ? bits + 1 : bits - 1);
	}

	/// <summary>The result in a rounding mode, from the nearest result and the side of it the exact result lies on (above: 1, below: -1).</summary>
	private static float Directed(float nearest, int side, FloatRoundingMode mode)
	{
		if (side == 0 || mode == FloatRoundingMode.ToEven) return nearest;
		bool up = mode == FloatRoundingMode.ToPositiveInfinity || (mode == FloatRoundingMode.ToZero && nearest < 0);
		if (up) return side > 0 ? NextFloat(nearest, true) : nearest;
		return side < 0 ? NextFloat(nearest, false) : nearest;
	}

	private static double Directed(double nearest, int side, FloatRoundingMode mode)
	{
		if (side == 0 || mode == FloatRoundingMode.ToEven) return nearest;
		bool up = mode == FloatRoundingMode.ToPositiveInfinity || (mode == FloatRoundingMode.ToZero && nearest < 0);
		if (up) return side > 0 ? Math.BitIncrement(nearest) : nearest;
		return side < 0 ? Math.BitDecrement(nearest) : nearest;
	}

	/// <summary>A double as a float. The double is the exact result, or so near to it that it lies on the same side of every float.</summary>
	private static float Rounded(double exact, FloatRoundingMode mode)
	{
		float nearest = (float)exact;
		return Directed(nearest, exact.CompareTo((double)nearest), mode);
	}

	// doubles: the nearest result, and the sign of what it leaves out, which the arithmetic of doubles can compute
	private static double AddRounded(double a, double b, FloatRoundingMode mode)
	{
		double sum = a + b, other = sum - a, error = (a - (sum - other)) + (b - other);
		return Directed(sum, Math.Sign(error), mode);
	}

	private static double MultiplyRounded(double a, double b, FloatRoundingMode mode)
	{
		double product = a * b;
		return Directed(product, Math.Sign(Math.FusedMultiplyAdd(a, b, -product)), mode);
	}

	private static double DivideRounded(double a, double b, FloatRoundingMode mode)
	{
		double quotient = a / b;
		return Directed(quotient, Math.Sign(Math.FusedMultiplyAdd(-quotient, b, a)) * Math.Sign(b), mode);
	}

	private static double SqrtRounded(double a, FloatRoundingMode mode)
	{
		double root = Math.Sqrt(a);
		return Directed(root, Math.Sign(Math.FusedMultiplyAdd(-root, root, a)), mode);
	}

	/// <summary>
	/// A whole number as a floating point number of <paramref name="keep"/> bits (24 for a float, 53 for a
	/// double): the bits that do not fit are cut off, and the mode says whether the rest counts as one more.
	/// </summary>
	private static double FromInteger(ulong magnitude, bool negative, int keep, FloatRoundingMode mode)
	{
		int length = 0;
		while (length < 64 && (magnitude >> length) != 0) length++;
		int shift = length - keep;
		if (shift <= 0) return negative ? -(double)(long)magnitude : (double)(long)magnitude;
		ulong kept = magnitude >> shift, rest = magnitude & ((1UL << shift) - 1), half = 1UL << (shift - 1);
		bool more = mode switch
		{
			FloatRoundingMode.ToEven => rest > half || (rest == half && (kept & 1) != 0),
			FloatRoundingMode.ToNegativeInfinity => negative && rest != 0,
			FloatRoundingMode.ToPositiveInfinity => !negative && rest != 0,
			_ => false,
		};
		double result = Math.ScaleB((double)(long)(more ? kept + 1 : kept), shift);
		return negative ? -result : result;
	}

	private static double FromInteger(long value, int keep, FloatRoundingMode mode) => FromInteger(value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value, value < 0, keep, mode);

	/// <summary>A floating point number as a whole number.</summary>
	private static double ToWhole(double value, FloatRoundingMode mode) => mode switch
	{
		FloatRoundingMode.ToEven => Math.Round(value, MidpointRounding.ToEven),
		FloatRoundingMode.ToNegativeInfinity => Math.Floor(value),
		FloatRoundingMode.ToPositiveInfinity => Math.Ceiling(value),
		_ => Math.Truncate(value),
	};

	/// <summary>RoundScale: a number rounded at the bit the upper half of the control names, in the way its lowest two bits name.</summary>
	private static double RoundScaled(double value, byte control)
	{
		double scale = Math.ScaleB(1.0, control >> 4);
		return ToWhole(value * scale, roundingModes[control & 3]) / scale;
	}

	/// <summary>Range: the smaller or larger of two numbers, by value or by size, and the sign the control asks for.</summary>
	private static double RangeOf(double a, double b, byte control)
	{
		double result = (control & 3) switch
		{
			0 => Math.Min(a, b),
			1 => Math.Max(a, b),
			2 => Math.Abs(a) <= Math.Abs(b) ? a : b,
			_ => Math.Abs(a) >= Math.Abs(b) ? a : b,
		};
		return ((control >> 2) & 3) switch
		{
			0 => Math.CopySign(result, a),
			1 => result,
			2 => Math.Abs(result),
			_ => -Math.Abs(result),
		};
	}

	/// <summary>
	/// Runs checks that .NET 11 does not run: its JIT refuses a method that calls one of the FusedMultiply
	/// methods with FloatRoundingMode.ToEven (InvalidProgramException; .NET 11.0.1 on an AMD 9700X, every one of
	/// the twenty calls here and no other). IL2X compiles them, so here they are checked. Under .NET the method
	/// is left out, and the three other modes say that the operands are in the right order.
	/// </summary>
	private static void UnlessRefused(Action checks)
	{
		try { checks(); }
		catch (Exception refused) when (refused.GetType().Name == "InvalidProgramException") { }
	}

	private static T[] From<T>(T[] values, int start, int count) => Each(count, i => values[start + i]);
	private static T[] With0<T>(T first, T[] rest) => Each(rest.Length, i => i == 0 ? first : rest[i]);

	/// <summary>For the instructions that give 14 bits of a result: the lowest element is near the exact result, and the others are exact.</summary>
	private static void CheckNear(string name, double expected, double actual, bool upperKept)
	{
		if (!(Math.Abs(actual - expected) <= Math.Abs(expected) / 8192) || !upperKept) Fail(name + " " + actual.ToString());
	}

	// what the plain code computed, for the methods below that compare it with the intrinsics
	private static float[] third;
	private static float[] sizes;
	private static float[] steps;
	private static double[] sizesOfDoubles;
	private static double[] stepsOfDoubles;
	private static long[] wholeA;
	private static long[] wholeB;
	private static long[] wholeC;
	private static double[] doubleA;
	private static double[] doubleB;
	private static double[] doubleC;
	private static double[] fractions;
	private static float[] fractionFloats;
	private static double[] positives;
	private static float[] positiveFloats;
	private static double[] longDoubles;
	private static double[] positiveLongDoubles;
	private static float[] longFloats;
	private static float[] positiveLongFloats;
	private static double[] narrowed;
	private static ulong[] unsignedLongs;
	private static long[] longs;
	private static ushort[] unsignedShorts;
	private static int[] floatBits;
	private static long[] doubleBits;
	private static float[] ordinary;
	private static double[] ordinaryDoubles;
	private static float[] addedToEven;
	private static double[] addedOfDoublesToEven;
	private static float[] addedToNegativeInfinity;
	private static double[] addedOfDoublesToNegativeInfinity;
	private static float[] addedToPositiveInfinity;
	private static double[] addedOfDoublesToPositiveInfinity;
	private static float[] addedToZero;
	private static double[] addedOfDoublesToZero;
	private static float[] subtractedToEven;
	private static double[] subtractedOfDoublesToEven;
	private static float[] subtractedToNegativeInfinity;
	private static double[] subtractedOfDoublesToNegativeInfinity;
	private static float[] subtractedToPositiveInfinity;
	private static double[] subtractedOfDoublesToPositiveInfinity;
	private static float[] subtractedToZero;
	private static double[] subtractedOfDoublesToZero;
	private static float[] multipliedToEven;
	private static double[] multipliedOfDoublesToEven;
	private static float[] multipliedToNegativeInfinity;
	private static double[] multipliedOfDoublesToNegativeInfinity;
	private static float[] multipliedToPositiveInfinity;
	private static double[] multipliedOfDoublesToPositiveInfinity;
	private static float[] multipliedToZero;
	private static double[] multipliedOfDoublesToZero;
	private static float[] dividedToEven;
	private static double[] dividedOfDoublesToEven;
	private static float[] dividedToNegativeInfinity;
	private static double[] dividedOfDoublesToNegativeInfinity;
	private static float[] dividedToPositiveInfinity;
	private static double[] dividedOfDoublesToPositiveInfinity;
	private static float[] dividedToZero;
	private static double[] dividedOfDoublesToZero;
	private static float[] rootsToEven;
	private static double[] rootsOfDoublesToEven;
	private static float[] rootsToNegativeInfinity;
	private static double[] rootsOfDoublesToNegativeInfinity;
	private static float[] rootsToPositiveInfinity;
	private static double[] rootsOfDoublesToPositiveInfinity;
	private static float[] rootsToZero;
	private static double[] rootsOfDoublesToZero;
	private static float[] scaledToEven;
	private static double[] scaledOfDoublesToEven;
	private static float[] scaledToNegativeInfinity;
	private static double[] scaledOfDoublesToNegativeInfinity;
	private static float[] scaledToPositiveInfinity;
	private static double[] scaledOfDoublesToPositiveInfinity;
	private static float[] scaledToZero;
	private static double[] scaledOfDoublesToZero;
	private static float[] fusedMultiplyAddToEven;
	private static double[] fusedMultiplyAddOfDoublesToEven;
	private static float[] fusedMultiplyAddToNegativeInfinity;
	private static double[] fusedMultiplyAddOfDoublesToNegativeInfinity;
	private static float[] fusedMultiplyAddToPositiveInfinity;
	private static double[] fusedMultiplyAddOfDoublesToPositiveInfinity;
	private static float[] fusedMultiplyAddToZero;
	private static double[] fusedMultiplyAddOfDoublesToZero;
	private static float[] fusedMultiplySubtractToEven;
	private static double[] fusedMultiplySubtractOfDoublesToEven;
	private static float[] fusedMultiplySubtractToNegativeInfinity;
	private static double[] fusedMultiplySubtractOfDoublesToNegativeInfinity;
	private static float[] fusedMultiplySubtractToPositiveInfinity;
	private static double[] fusedMultiplySubtractOfDoublesToPositiveInfinity;
	private static float[] fusedMultiplySubtractToZero;
	private static double[] fusedMultiplySubtractOfDoublesToZero;
	private static float[] fusedMultiplyAddNegatedToEven;
	private static double[] fusedMultiplyAddNegatedOfDoublesToEven;
	private static float[] fusedMultiplyAddNegatedToNegativeInfinity;
	private static double[] fusedMultiplyAddNegatedOfDoublesToNegativeInfinity;
	private static float[] fusedMultiplyAddNegatedToPositiveInfinity;
	private static double[] fusedMultiplyAddNegatedOfDoublesToPositiveInfinity;
	private static float[] fusedMultiplyAddNegatedToZero;
	private static double[] fusedMultiplyAddNegatedOfDoublesToZero;
	private static float[] fusedMultiplySubtractNegatedToEven;
	private static double[] fusedMultiplySubtractNegatedOfDoublesToEven;
	private static float[] fusedMultiplySubtractNegatedToNegativeInfinity;
	private static double[] fusedMultiplySubtractNegatedOfDoublesToNegativeInfinity;
	private static float[] fusedMultiplySubtractNegatedToPositiveInfinity;
	private static double[] fusedMultiplySubtractNegatedOfDoublesToPositiveInfinity;
	private static float[] fusedMultiplySubtractNegatedToZero;
	private static double[] fusedMultiplySubtractNegatedOfDoublesToZero;
	private static float[] fusedMultiplyAddSubtractToEven;
	private static double[] fusedMultiplyAddSubtractOfDoublesToEven;
	private static float[] fusedMultiplyAddSubtractToNegativeInfinity;
	private static double[] fusedMultiplyAddSubtractOfDoublesToNegativeInfinity;
	private static float[] fusedMultiplyAddSubtractToPositiveInfinity;
	private static double[] fusedMultiplyAddSubtractOfDoublesToPositiveInfinity;
	private static float[] fusedMultiplyAddSubtractToZero;
	private static double[] fusedMultiplyAddSubtractOfDoublesToZero;
	private static float[] fusedMultiplySubtractAddToEven;
	private static double[] fusedMultiplySubtractAddOfDoublesToEven;
	private static float[] fusedMultiplySubtractAddToNegativeInfinity;
	private static double[] fusedMultiplySubtractAddOfDoublesToNegativeInfinity;
	private static float[] fusedMultiplySubtractAddToPositiveInfinity;
	private static double[] fusedMultiplySubtractAddOfDoublesToPositiveInfinity;
	private static float[] fusedMultiplySubtractAddToZero;
	private static double[] fusedMultiplySubtractAddOfDoublesToZero;
	private static float[] exponents;
	private static double[] exponentsOfDoubles;
	private static float[] roundScaled09;
	private static double[] roundScaledDoubles09;
	private static float[] reduced09;
	private static double[] reducedDoubles09;
	private static float[] roundScaled1A;
	private static double[] roundScaledDoubles1A;
	private static float[] reduced1A;
	private static double[] reducedDoubles1A;
	private static float[] roundScaled28;
	private static double[] roundScaledDoubles28;
	private static float[] reduced28;
	private static double[] reducedDoubles28;
	private static float[] roundScaled0B;
	private static double[] roundScaledDoubles0B;
	private static float[] reduced0B;
	private static double[] reducedDoubles0B;
	private static float[] ranged4;
	private static double[] rangedDoubles4;
	private static float[] ranged5;
	private static double[] rangedDoubles5;
	private static float[] ranged6;
	private static double[] rangedDoubles6;
	private static float[] ranged11;
	private static double[] rangedDoubles11;
	private static float[] ranged14;
	private static double[] rangedDoubles14;
	private static float[] ranged1;
	private static double[] rangedDoubles1;
	private static int[] intsOfDoublesToEven;
	private static uint[] unsignedOfDoublesToEven;
	private static int[] intsOfFloatsToEven;
	private static uint[] unsignedOfFloatsToEven;
	private static long[] longsOfDoublesToEven;
	private static ulong[] unsignedLongsOfDoublesToEven;
	private static long[] longsOfFloatsToEven;
	private static ulong[] unsignedLongsOfFloatsToEven;
	private static float[] floatsOfDoublesToEven;
	private static float[] floatsOfIntsToEven;
	private static float[] floatsOfUnsignedToEven;
	private static float[] floatsOfLongsToEven;
	private static float[] floatsOfUnsignedLongsToEven;
	private static double[] doublesOfLongsToEven;
	private static double[] doublesOfUnsignedLongsToEven;
	private static int[] intsOfDoublesToNegativeInfinity;
	private static uint[] unsignedOfDoublesToNegativeInfinity;
	private static int[] intsOfFloatsToNegativeInfinity;
	private static uint[] unsignedOfFloatsToNegativeInfinity;
	private static long[] longsOfDoublesToNegativeInfinity;
	private static ulong[] unsignedLongsOfDoublesToNegativeInfinity;
	private static long[] longsOfFloatsToNegativeInfinity;
	private static ulong[] unsignedLongsOfFloatsToNegativeInfinity;
	private static float[] floatsOfDoublesToNegativeInfinity;
	private static float[] floatsOfIntsToNegativeInfinity;
	private static float[] floatsOfUnsignedToNegativeInfinity;
	private static float[] floatsOfLongsToNegativeInfinity;
	private static float[] floatsOfUnsignedLongsToNegativeInfinity;
	private static double[] doublesOfLongsToNegativeInfinity;
	private static double[] doublesOfUnsignedLongsToNegativeInfinity;
	private static int[] intsOfDoublesToPositiveInfinity;
	private static uint[] unsignedOfDoublesToPositiveInfinity;
	private static int[] intsOfFloatsToPositiveInfinity;
	private static uint[] unsignedOfFloatsToPositiveInfinity;
	private static long[] longsOfDoublesToPositiveInfinity;
	private static ulong[] unsignedLongsOfDoublesToPositiveInfinity;
	private static long[] longsOfFloatsToPositiveInfinity;
	private static ulong[] unsignedLongsOfFloatsToPositiveInfinity;
	private static float[] floatsOfDoublesToPositiveInfinity;
	private static float[] floatsOfIntsToPositiveInfinity;
	private static float[] floatsOfUnsignedToPositiveInfinity;
	private static float[] floatsOfLongsToPositiveInfinity;
	private static float[] floatsOfUnsignedLongsToPositiveInfinity;
	private static double[] doublesOfLongsToPositiveInfinity;
	private static double[] doublesOfUnsignedLongsToPositiveInfinity;
	private static int[] intsOfDoublesToZero;
	private static uint[] unsignedOfDoublesToZero;
	private static int[] intsOfFloatsToZero;
	private static uint[] unsignedOfFloatsToZero;
	private static long[] longsOfDoublesToZero;
	private static ulong[] unsignedLongsOfDoublesToZero;
	private static long[] longsOfFloatsToZero;
	private static ulong[] unsignedLongsOfFloatsToZero;
	private static float[] floatsOfDoublesToZero;
	private static float[] floatsOfIntsToZero;
	private static float[] floatsOfUnsignedToZero;
	private static float[] floatsOfLongsToZero;
	private static float[] floatsOfUnsignedLongsToZero;
	private static double[] doublesOfLongsToZero;
	private static double[] doublesOfUnsignedLongsToZero;
	private static sbyte[] cutUnsigned;
	private static short[] cutUnsignedLongs;
	private static ushort[] cutLongs;
	private static sbyte[] cutUnsignedShorts;
	private static int[] pairs;

	private static void TestAvx512Rounding()
	{
		Console.WriteLine("---- AVX-512: rounding modes, lowest elements, numbers cut to fewer bits ----");
		third = Each(16, i => (i - 7.5f) * 0.25f);
		sizes = Each(16, i => Math.Abs(wf[i]) + 0.1f);
		steps = Each(16, i => (float)(i % 5) - 1.5f);
		sizesOfDoubles = Each(8, i => Math.Abs(wd[i]) + 0.1);
		stepsOfDoubles = Each(8, i => (double)(i % 5) - 1.5);
		// whole numbers whose products do not fit into a double: the exact result of a*b+c is computed with 64 bit numbers
		wholeA = Each(8, i => 134217729L + i * 1048577L);
		wholeB = Each(8, i => (i % 2 == 0 ? 1 : -1) * (134217731L + i * 65537L));
		wholeC = Each(8, i => (i - 3) * 1000003L);
		doubleA = Each(8, i => (double)wholeA[i]);
		doubleB = Each(8, i => (double)wholeB[i]);
		doubleC = Each(8, i => (double)wholeC[i]);
		fractions = new double[] { 2.5, -2.5, 3.5, -0.5, 1.25, -7.75, 1000000.5, -123456.75 };
		fractionFloats = Each(16, i => (float)fractions[i % 8] * (i < 8 ? 1 : 3));
		positives = Each(8, i => Math.Abs(fractions[i]) + (i % 2) * 3e9);
		positiveFloats = Each(16, i => Math.Abs(fractionFloats[i]) + (i % 4 == 3 ? 3e9f : 0f));
		longDoubles = Each(8, i => fractions[i] * (i % 3 == 0 ? 1e12 : 1.0));
		positiveLongDoubles = Each(8, i => Math.Abs(longDoubles[i]) + (i % 4 == 1 ? 1e19 : 0.0));
		longFloats = Each(8, i => fractionFloats[i] * (i % 3 == 0 ? 1e12f : 1f));
		positiveLongFloats = Each(8, i => Math.Abs(longFloats[i]) + (i % 4 == 1 ? 1e19f : 0f));
		narrowed = Each(8, i => wd[i] == 1e100 ? 1e30 * 1.1 : wd[i] * 1.1);
		unsignedLongs = Each(8, i => (ulong)wl[i] * 0x9E3779B97F4A7C15 + (ulong)i);
		longs = Each(8, i => (long)unsignedLongs[i]);
		unsignedShorts = Each(32, i => (ushort)ws[i]);
		floatBits = Each(16, i => BitConverter.SingleToInt32Bits(wf[i]));
		doubleBits = Each(8, i => BitConverter.DoubleToInt64Bits(wd[i]));
		ordinary = Each(16, i => i % 2 == 0 ? wf[i] + 0.375f : -(wg[i] * wg[i]) - 0.1f);
		ordinaryDoubles = Each(8, i => i % 2 == 0 ? wd[i] * 3 + 0.3 : -(we[i] * we[i]) - 0.7);

		addedToEven = Expect("floats, Add, to the nearest", Each(16, i => Rounded((double)wf[i] + wg[i], FloatRoundingMode.ToEven)));
		addedOfDoublesToEven = Expect("doubles, Add, to the nearest", Each(8, i => AddRounded(wd[i], we[i], FloatRoundingMode.ToEven)));
		addedToNegativeInfinity = Expect("floats, Add, down", Each(16, i => Rounded((double)wf[i] + wg[i], FloatRoundingMode.ToNegativeInfinity)));
		addedOfDoublesToNegativeInfinity = Expect("doubles, Add, down", Each(8, i => AddRounded(wd[i], we[i], FloatRoundingMode.ToNegativeInfinity)));
		addedToPositiveInfinity = Expect("floats, Add, up", Each(16, i => Rounded((double)wf[i] + wg[i], FloatRoundingMode.ToPositiveInfinity)));
		addedOfDoublesToPositiveInfinity = Expect("doubles, Add, up", Each(8, i => AddRounded(wd[i], we[i], FloatRoundingMode.ToPositiveInfinity)));
		addedToZero = Expect("floats, Add, toward zero", Each(16, i => Rounded((double)wf[i] + wg[i], FloatRoundingMode.ToZero)));
		addedOfDoublesToZero = Expect("doubles, Add, toward zero", Each(8, i => AddRounded(wd[i], we[i], FloatRoundingMode.ToZero)));
		subtractedToEven = Expect("floats, Subtract, to the nearest", Each(16, i => Rounded((double)wf[i] - wg[i], FloatRoundingMode.ToEven)));
		subtractedOfDoublesToEven = Expect("doubles, Subtract, to the nearest", Each(8, i => AddRounded(wd[i], -we[i], FloatRoundingMode.ToEven)));
		subtractedToNegativeInfinity = Expect("floats, Subtract, down", Each(16, i => Rounded((double)wf[i] - wg[i], FloatRoundingMode.ToNegativeInfinity)));
		subtractedOfDoublesToNegativeInfinity = Expect("doubles, Subtract, down", Each(8, i => AddRounded(wd[i], -we[i], FloatRoundingMode.ToNegativeInfinity)));
		subtractedToPositiveInfinity = Expect("floats, Subtract, up", Each(16, i => Rounded((double)wf[i] - wg[i], FloatRoundingMode.ToPositiveInfinity)));
		subtractedOfDoublesToPositiveInfinity = Expect("doubles, Subtract, up", Each(8, i => AddRounded(wd[i], -we[i], FloatRoundingMode.ToPositiveInfinity)));
		subtractedToZero = Expect("floats, Subtract, toward zero", Each(16, i => Rounded((double)wf[i] - wg[i], FloatRoundingMode.ToZero)));
		subtractedOfDoublesToZero = Expect("doubles, Subtract, toward zero", Each(8, i => AddRounded(wd[i], -we[i], FloatRoundingMode.ToZero)));
		multipliedToEven = Expect("floats, Multiply, to the nearest", Each(16, i => Rounded((double)wf[i] * wg[i], FloatRoundingMode.ToEven)));
		multipliedOfDoublesToEven = Expect("doubles, Multiply, to the nearest", Each(8, i => MultiplyRounded(wd[i], we[i], FloatRoundingMode.ToEven)));
		multipliedToNegativeInfinity = Expect("floats, Multiply, down", Each(16, i => Rounded((double)wf[i] * wg[i], FloatRoundingMode.ToNegativeInfinity)));
		multipliedOfDoublesToNegativeInfinity = Expect("doubles, Multiply, down", Each(8, i => MultiplyRounded(wd[i], we[i], FloatRoundingMode.ToNegativeInfinity)));
		multipliedToPositiveInfinity = Expect("floats, Multiply, up", Each(16, i => Rounded((double)wf[i] * wg[i], FloatRoundingMode.ToPositiveInfinity)));
		multipliedOfDoublesToPositiveInfinity = Expect("doubles, Multiply, up", Each(8, i => MultiplyRounded(wd[i], we[i], FloatRoundingMode.ToPositiveInfinity)));
		multipliedToZero = Expect("floats, Multiply, toward zero", Each(16, i => Rounded((double)wf[i] * wg[i], FloatRoundingMode.ToZero)));
		multipliedOfDoublesToZero = Expect("doubles, Multiply, toward zero", Each(8, i => MultiplyRounded(wd[i], we[i], FloatRoundingMode.ToZero)));
		dividedToEven = Expect("floats, Divide, to the nearest", Each(16, i => Rounded((double)wf[i] / wg[i], FloatRoundingMode.ToEven)));
		dividedOfDoublesToEven = Expect("doubles, Divide, to the nearest", Each(8, i => DivideRounded(wd[i], we[i], FloatRoundingMode.ToEven)));
		dividedToNegativeInfinity = Expect("floats, Divide, down", Each(16, i => Rounded((double)wf[i] / wg[i], FloatRoundingMode.ToNegativeInfinity)));
		dividedOfDoublesToNegativeInfinity = Expect("doubles, Divide, down", Each(8, i => DivideRounded(wd[i], we[i], FloatRoundingMode.ToNegativeInfinity)));
		dividedToPositiveInfinity = Expect("floats, Divide, up", Each(16, i => Rounded((double)wf[i] / wg[i], FloatRoundingMode.ToPositiveInfinity)));
		dividedOfDoublesToPositiveInfinity = Expect("doubles, Divide, up", Each(8, i => DivideRounded(wd[i], we[i], FloatRoundingMode.ToPositiveInfinity)));
		dividedToZero = Expect("floats, Divide, toward zero", Each(16, i => Rounded((double)wf[i] / wg[i], FloatRoundingMode.ToZero)));
		dividedOfDoublesToZero = Expect("doubles, Divide, toward zero", Each(8, i => DivideRounded(wd[i], we[i], FloatRoundingMode.ToZero)));
		rootsToEven = Expect("floats, Sqrt, to the nearest", Each(16, i => Rounded(Math.Sqrt((double)sizes[i]), FloatRoundingMode.ToEven)));
		rootsOfDoublesToEven = Expect("doubles, Sqrt, to the nearest", Each(8, i => SqrtRounded(sizesOfDoubles[i], FloatRoundingMode.ToEven)));
		rootsToNegativeInfinity = Expect("floats, Sqrt, down", Each(16, i => Rounded(Math.Sqrt((double)sizes[i]), FloatRoundingMode.ToNegativeInfinity)));
		rootsOfDoublesToNegativeInfinity = Expect("doubles, Sqrt, down", Each(8, i => SqrtRounded(sizesOfDoubles[i], FloatRoundingMode.ToNegativeInfinity)));
		rootsToPositiveInfinity = Expect("floats, Sqrt, up", Each(16, i => Rounded(Math.Sqrt((double)sizes[i]), FloatRoundingMode.ToPositiveInfinity)));
		rootsOfDoublesToPositiveInfinity = Expect("doubles, Sqrt, up", Each(8, i => SqrtRounded(sizesOfDoubles[i], FloatRoundingMode.ToPositiveInfinity)));
		rootsToZero = Expect("floats, Sqrt, toward zero", Each(16, i => Rounded(Math.Sqrt((double)sizes[i]), FloatRoundingMode.ToZero)));
		rootsOfDoublesToZero = Expect("doubles, Sqrt, toward zero", Each(8, i => SqrtRounded(sizesOfDoubles[i], FloatRoundingMode.ToZero)));
		scaledToEven = Expect("floats, Scale, to the nearest", Each(16, i => Rounded(Math.ScaleB((double)wf[i], (int)Math.Floor(steps[i])), FloatRoundingMode.ToEven)));
		scaledOfDoublesToEven = Expect("doubles, Scale, to the nearest", Each(8, i => Math.ScaleB(wd[i], (int)Math.Floor(stepsOfDoubles[i]))));
		scaledToNegativeInfinity = Expect("floats, Scale, down", Each(16, i => Rounded(Math.ScaleB((double)wf[i], (int)Math.Floor(steps[i])), FloatRoundingMode.ToNegativeInfinity)));
		scaledOfDoublesToNegativeInfinity = Expect("doubles, Scale, down", Each(8, i => Math.ScaleB(wd[i], (int)Math.Floor(stepsOfDoubles[i]))));
		scaledToPositiveInfinity = Expect("floats, Scale, up", Each(16, i => Rounded(Math.ScaleB((double)wf[i], (int)Math.Floor(steps[i])), FloatRoundingMode.ToPositiveInfinity)));
		scaledOfDoublesToPositiveInfinity = Expect("doubles, Scale, up", Each(8, i => Math.ScaleB(wd[i], (int)Math.Floor(stepsOfDoubles[i]))));
		scaledToZero = Expect("floats, Scale, toward zero", Each(16, i => Rounded(Math.ScaleB((double)wf[i], (int)Math.Floor(steps[i])), FloatRoundingMode.ToZero)));
		scaledOfDoublesToZero = Expect("doubles, Scale, toward zero", Each(8, i => Math.ScaleB(wd[i], (int)Math.Floor(stepsOfDoubles[i]))));
		fusedMultiplyAddToEven = Expect("floats, FusedMultiplyAdd, to the nearest", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b + c; }))(), FloatRoundingMode.ToEven)));
		fusedMultiplyAddOfDoublesToEven = Expect("doubles, FusedMultiplyAdd, to the nearest", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b + c, 53, FloatRoundingMode.ToEven); }))()));
		fusedMultiplyAddToNegativeInfinity = Expect("floats, FusedMultiplyAdd, down", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b + c; }))(), FloatRoundingMode.ToNegativeInfinity)));
		fusedMultiplyAddOfDoublesToNegativeInfinity = Expect("doubles, FusedMultiplyAdd, down", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b + c, 53, FloatRoundingMode.ToNegativeInfinity); }))()));
		fusedMultiplyAddToPositiveInfinity = Expect("floats, FusedMultiplyAdd, up", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b + c; }))(), FloatRoundingMode.ToPositiveInfinity)));
		fusedMultiplyAddOfDoublesToPositiveInfinity = Expect("doubles, FusedMultiplyAdd, up", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b + c, 53, FloatRoundingMode.ToPositiveInfinity); }))()));
		fusedMultiplyAddToZero = Expect("floats, FusedMultiplyAdd, toward zero", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b + c; }))(), FloatRoundingMode.ToZero)));
		fusedMultiplyAddOfDoublesToZero = Expect("doubles, FusedMultiplyAdd, toward zero", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b + c, 53, FloatRoundingMode.ToZero); }))()));
		fusedMultiplySubtractToEven = Expect("floats, FusedMultiplySubtract, to the nearest", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b - c; }))(), FloatRoundingMode.ToEven)));
		fusedMultiplySubtractOfDoublesToEven = Expect("doubles, FusedMultiplySubtract, to the nearest", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b - c, 53, FloatRoundingMode.ToEven); }))()));
		fusedMultiplySubtractToNegativeInfinity = Expect("floats, FusedMultiplySubtract, down", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b - c; }))(), FloatRoundingMode.ToNegativeInfinity)));
		fusedMultiplySubtractOfDoublesToNegativeInfinity = Expect("doubles, FusedMultiplySubtract, down", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b - c, 53, FloatRoundingMode.ToNegativeInfinity); }))()));
		fusedMultiplySubtractToPositiveInfinity = Expect("floats, FusedMultiplySubtract, up", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b - c; }))(), FloatRoundingMode.ToPositiveInfinity)));
		fusedMultiplySubtractOfDoublesToPositiveInfinity = Expect("doubles, FusedMultiplySubtract, up", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b - c, 53, FloatRoundingMode.ToPositiveInfinity); }))()));
		fusedMultiplySubtractToZero = Expect("floats, FusedMultiplySubtract, toward zero", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return a * b - c; }))(), FloatRoundingMode.ToZero)));
		fusedMultiplySubtractOfDoublesToZero = Expect("doubles, FusedMultiplySubtract, toward zero", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(a * b - c, 53, FloatRoundingMode.ToZero); }))()));
		fusedMultiplyAddNegatedToEven = Expect("floats, FusedMultiplyAddNegated, to the nearest", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) + c; }))(), FloatRoundingMode.ToEven)));
		fusedMultiplyAddNegatedOfDoublesToEven = Expect("doubles, FusedMultiplyAddNegated, to the nearest", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) + c, 53, FloatRoundingMode.ToEven); }))()));
		fusedMultiplyAddNegatedToNegativeInfinity = Expect("floats, FusedMultiplyAddNegated, down", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) + c; }))(), FloatRoundingMode.ToNegativeInfinity)));
		fusedMultiplyAddNegatedOfDoublesToNegativeInfinity = Expect("doubles, FusedMultiplyAddNegated, down", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) + c, 53, FloatRoundingMode.ToNegativeInfinity); }))()));
		fusedMultiplyAddNegatedToPositiveInfinity = Expect("floats, FusedMultiplyAddNegated, up", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) + c; }))(), FloatRoundingMode.ToPositiveInfinity)));
		fusedMultiplyAddNegatedOfDoublesToPositiveInfinity = Expect("doubles, FusedMultiplyAddNegated, up", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) + c, 53, FloatRoundingMode.ToPositiveInfinity); }))()));
		fusedMultiplyAddNegatedToZero = Expect("floats, FusedMultiplyAddNegated, toward zero", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) + c; }))(), FloatRoundingMode.ToZero)));
		fusedMultiplyAddNegatedOfDoublesToZero = Expect("doubles, FusedMultiplyAddNegated, toward zero", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) + c, 53, FloatRoundingMode.ToZero); }))()));
		fusedMultiplySubtractNegatedToEven = Expect("floats, FusedMultiplySubtractNegated, to the nearest", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) - c; }))(), FloatRoundingMode.ToEven)));
		fusedMultiplySubtractNegatedOfDoublesToEven = Expect("doubles, FusedMultiplySubtractNegated, to the nearest", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) - c, 53, FloatRoundingMode.ToEven); }))()));
		fusedMultiplySubtractNegatedToNegativeInfinity = Expect("floats, FusedMultiplySubtractNegated, down", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) - c; }))(), FloatRoundingMode.ToNegativeInfinity)));
		fusedMultiplySubtractNegatedOfDoublesToNegativeInfinity = Expect("doubles, FusedMultiplySubtractNegated, down", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) - c, 53, FloatRoundingMode.ToNegativeInfinity); }))()));
		fusedMultiplySubtractNegatedToPositiveInfinity = Expect("floats, FusedMultiplySubtractNegated, up", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) - c; }))(), FloatRoundingMode.ToPositiveInfinity)));
		fusedMultiplySubtractNegatedOfDoublesToPositiveInfinity = Expect("doubles, FusedMultiplySubtractNegated, up", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) - c, 53, FloatRoundingMode.ToPositiveInfinity); }))()));
		fusedMultiplySubtractNegatedToZero = Expect("floats, FusedMultiplySubtractNegated, toward zero", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return -(a * b) - c; }))(), FloatRoundingMode.ToZero)));
		fusedMultiplySubtractNegatedOfDoublesToZero = Expect("doubles, FusedMultiplySubtractNegated, toward zero", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(-(a * b) - c, 53, FloatRoundingMode.ToZero); }))()));
		fusedMultiplyAddSubtractToEven = Expect("floats, FusedMultiplyAddSubtract, to the nearest", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b - c : a * b + c; }))(), FloatRoundingMode.ToEven)));
		fusedMultiplyAddSubtractOfDoublesToEven = Expect("doubles, FusedMultiplyAddSubtract, to the nearest", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b - c : a * b + c, 53, FloatRoundingMode.ToEven); }))()));
		fusedMultiplyAddSubtractToNegativeInfinity = Expect("floats, FusedMultiplyAddSubtract, down", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b - c : a * b + c; }))(), FloatRoundingMode.ToNegativeInfinity)));
		fusedMultiplyAddSubtractOfDoublesToNegativeInfinity = Expect("doubles, FusedMultiplyAddSubtract, down", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b - c : a * b + c, 53, FloatRoundingMode.ToNegativeInfinity); }))()));
		fusedMultiplyAddSubtractToPositiveInfinity = Expect("floats, FusedMultiplyAddSubtract, up", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b - c : a * b + c; }))(), FloatRoundingMode.ToPositiveInfinity)));
		fusedMultiplyAddSubtractOfDoublesToPositiveInfinity = Expect("doubles, FusedMultiplyAddSubtract, up", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b - c : a * b + c, 53, FloatRoundingMode.ToPositiveInfinity); }))()));
		fusedMultiplyAddSubtractToZero = Expect("floats, FusedMultiplyAddSubtract, toward zero", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b - c : a * b + c; }))(), FloatRoundingMode.ToZero)));
		fusedMultiplyAddSubtractOfDoublesToZero = Expect("doubles, FusedMultiplyAddSubtract, toward zero", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b - c : a * b + c, 53, FloatRoundingMode.ToZero); }))()));
		fusedMultiplySubtractAddToEven = Expect("floats, FusedMultiplySubtractAdd, to the nearest", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b + c : a * b - c; }))(), FloatRoundingMode.ToEven)));
		fusedMultiplySubtractAddOfDoublesToEven = Expect("doubles, FusedMultiplySubtractAdd, to the nearest", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b + c : a * b - c, 53, FloatRoundingMode.ToEven); }))()));
		fusedMultiplySubtractAddToNegativeInfinity = Expect("floats, FusedMultiplySubtractAdd, down", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b + c : a * b - c; }))(), FloatRoundingMode.ToNegativeInfinity)));
		fusedMultiplySubtractAddOfDoublesToNegativeInfinity = Expect("doubles, FusedMultiplySubtractAdd, down", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b + c : a * b - c, 53, FloatRoundingMode.ToNegativeInfinity); }))()));
		fusedMultiplySubtractAddToPositiveInfinity = Expect("floats, FusedMultiplySubtractAdd, up", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b + c : a * b - c; }))(), FloatRoundingMode.ToPositiveInfinity)));
		fusedMultiplySubtractAddOfDoublesToPositiveInfinity = Expect("doubles, FusedMultiplySubtractAdd, up", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b + c : a * b - c, 53, FloatRoundingMode.ToPositiveInfinity); }))()));
		fusedMultiplySubtractAddToZero = Expect("floats, FusedMultiplySubtractAdd, toward zero", Each(16, i => Rounded(((Func<double>)(() => { double a = wf[i], b = wg[i], c = third[i]; return i % 2 == 0 ? a * b + c : a * b - c; }))(), FloatRoundingMode.ToZero)));
		fusedMultiplySubtractAddOfDoublesToZero = Expect("doubles, FusedMultiplySubtractAdd, toward zero", Each(8, i => ((Func<double>)(() => { long a = wholeA[i], b = wholeB[i], c = wholeC[i]; return FromInteger(i % 2 == 0 ? a * b + c : a * b - c, 53, FloatRoundingMode.ToZero); }))()));
		exponents = Expect("exponents of floats", Each(16, i => (float)Math.ILogB(ordinary[i])));
		exponentsOfDoubles = Expect("exponents of doubles", Each(8, i => (double)Math.ILogB(ordinaryDoubles[i])));
		roundScaled09 = Expect("floats rounded at a bit, control 09", Each(16, i => (float)RoundScaled(ordinary[i], 0x09)));
		roundScaledDoubles09 = Expect("doubles rounded at a bit, control 09", Each(8, i => RoundScaled(ordinaryDoubles[i], 0x09)));
		reduced09 = Expect("what rounding at a bit leaves of floats, control 09", Each(16, i => ordinary[i] - roundScaled09[i]));
		reducedDoubles09 = Expect("what rounding at a bit leaves of doubles, control 09", Each(8, i => ordinaryDoubles[i] - roundScaledDoubles09[i]));
		roundScaled1A = Expect("floats rounded at a bit, control 1A", Each(16, i => (float)RoundScaled(ordinary[i], 0x1A)));
		roundScaledDoubles1A = Expect("doubles rounded at a bit, control 1A", Each(8, i => RoundScaled(ordinaryDoubles[i], 0x1A)));
		reduced1A = Expect("what rounding at a bit leaves of floats, control 1A", Each(16, i => ordinary[i] - roundScaled1A[i]));
		reducedDoubles1A = Expect("what rounding at a bit leaves of doubles, control 1A", Each(8, i => ordinaryDoubles[i] - roundScaledDoubles1A[i]));
		roundScaled28 = Expect("floats rounded at a bit, control 28", Each(16, i => (float)RoundScaled(ordinary[i], 0x28)));
		roundScaledDoubles28 = Expect("doubles rounded at a bit, control 28", Each(8, i => RoundScaled(ordinaryDoubles[i], 0x28)));
		reduced28 = Expect("what rounding at a bit leaves of floats, control 28", Each(16, i => ordinary[i] - roundScaled28[i]));
		reducedDoubles28 = Expect("what rounding at a bit leaves of doubles, control 28", Each(8, i => ordinaryDoubles[i] - roundScaledDoubles28[i]));
		roundScaled0B = Expect("floats rounded at a bit, control 0B", Each(16, i => (float)RoundScaled(ordinary[i], 0x0B)));
		roundScaledDoubles0B = Expect("doubles rounded at a bit, control 0B", Each(8, i => RoundScaled(ordinaryDoubles[i], 0x0B)));
		reduced0B = Expect("what rounding at a bit leaves of floats, control 0B", Each(16, i => ordinary[i] - roundScaled0B[i]));
		reducedDoubles0B = Expect("what rounding at a bit leaves of doubles, control 0B", Each(8, i => ordinaryDoubles[i] - roundScaledDoubles0B[i]));
		ranged4 = Expect("the one of two floats, control 4", Each(16, i => (float)RangeOf(ordinary[i], wg[i], 4)));
		rangedDoubles4 = Expect("the one of two doubles, control 4", Each(8, i => RangeOf(ordinaryDoubles[i], we[i], 4)));
		ranged5 = Expect("the one of two floats, control 5", Each(16, i => (float)RangeOf(ordinary[i], wg[i], 5)));
		rangedDoubles5 = Expect("the one of two doubles, control 5", Each(8, i => RangeOf(ordinaryDoubles[i], we[i], 5)));
		ranged6 = Expect("the one of two floats, control 6", Each(16, i => (float)RangeOf(ordinary[i], wg[i], 6)));
		rangedDoubles6 = Expect("the one of two doubles, control 6", Each(8, i => RangeOf(ordinaryDoubles[i], we[i], 6)));
		ranged11 = Expect("the one of two floats, control 11", Each(16, i => (float)RangeOf(ordinary[i], wg[i], 11)));
		rangedDoubles11 = Expect("the one of two doubles, control 11", Each(8, i => RangeOf(ordinaryDoubles[i], we[i], 11)));
		ranged14 = Expect("the one of two floats, control 14", Each(16, i => (float)RangeOf(ordinary[i], wg[i], 14)));
		rangedDoubles14 = Expect("the one of two doubles, control 14", Each(8, i => RangeOf(ordinaryDoubles[i], we[i], 14)));
		ranged1 = Expect("the one of two floats, control 1", Each(16, i => (float)RangeOf(ordinary[i], wg[i], 1)));
		rangedDoubles1 = Expect("the one of two doubles, control 1", Each(8, i => RangeOf(ordinaryDoubles[i], we[i], 1)));
		intsOfDoublesToEven = Expect("doubles as 32 bit numbers, to the nearest", Each(8, i => (int)ToWhole(fractions[i], FloatRoundingMode.ToEven)));
		unsignedOfDoublesToEven = Expect("doubles as unsigned 32 bit numbers, to the nearest", Each(8, i => (uint)ToWhole(positives[i], FloatRoundingMode.ToEven)));
		intsOfFloatsToEven = Expect("floats as 32 bit numbers, to the nearest", Each(16, i => (int)ToWhole(fractionFloats[i], FloatRoundingMode.ToEven)));
		unsignedOfFloatsToEven = Expect("floats as unsigned 32 bit numbers, to the nearest", Each(16, i => (uint)ToWhole(positiveFloats[i], FloatRoundingMode.ToEven)));
		longsOfDoublesToEven = Expect("doubles as 64 bit numbers, to the nearest", Each(8, i => (long)ToWhole(longDoubles[i], FloatRoundingMode.ToEven)));
		unsignedLongsOfDoublesToEven = Expect("doubles as unsigned 64 bit numbers, to the nearest", Each(8, i => (ulong)ToWhole(positiveLongDoubles[i], FloatRoundingMode.ToEven)));
		longsOfFloatsToEven = Expect("floats as 64 bit numbers, to the nearest", Each(8, i => (long)ToWhole(longFloats[i], FloatRoundingMode.ToEven)));
		unsignedLongsOfFloatsToEven = Expect("floats as unsigned 64 bit numbers, to the nearest", Each(8, i => (ulong)ToWhole(positiveLongFloats[i], FloatRoundingMode.ToEven)));
		floatsOfDoublesToEven = Expect("doubles as floats, to the nearest", Each(8, i => Rounded(narrowed[i], FloatRoundingMode.ToEven)));
		floatsOfIntsToEven = Expect("32 bit numbers as floats, to the nearest", Each(16, i => (float)FromInteger(wi[i], 24, FloatRoundingMode.ToEven)));
		floatsOfUnsignedToEven = Expect("unsigned 32 bit numbers as floats, to the nearest", Each(16, i => (float)FromInteger(wu[i], false, 24, FloatRoundingMode.ToEven)));
		floatsOfLongsToEven = Expect("64 bit numbers as floats, to the nearest", Each(8, i => (float)FromInteger(longs[i], 24, FloatRoundingMode.ToEven)));
		floatsOfUnsignedLongsToEven = Expect("unsigned 64 bit numbers as floats, to the nearest", Each(8, i => (float)FromInteger(unsignedLongs[i], false, 24, FloatRoundingMode.ToEven)));
		doublesOfLongsToEven = Expect("64 bit numbers as doubles, to the nearest", Each(8, i => FromInteger(longs[i], 53, FloatRoundingMode.ToEven)));
		doublesOfUnsignedLongsToEven = Expect("unsigned 64 bit numbers as doubles, to the nearest", Each(8, i => FromInteger(unsignedLongs[i], false, 53, FloatRoundingMode.ToEven)));
		intsOfDoublesToNegativeInfinity = Expect("doubles as 32 bit numbers, down", Each(8, i => (int)ToWhole(fractions[i], FloatRoundingMode.ToNegativeInfinity)));
		unsignedOfDoublesToNegativeInfinity = Expect("doubles as unsigned 32 bit numbers, down", Each(8, i => (uint)ToWhole(positives[i], FloatRoundingMode.ToNegativeInfinity)));
		intsOfFloatsToNegativeInfinity = Expect("floats as 32 bit numbers, down", Each(16, i => (int)ToWhole(fractionFloats[i], FloatRoundingMode.ToNegativeInfinity)));
		unsignedOfFloatsToNegativeInfinity = Expect("floats as unsigned 32 bit numbers, down", Each(16, i => (uint)ToWhole(positiveFloats[i], FloatRoundingMode.ToNegativeInfinity)));
		longsOfDoublesToNegativeInfinity = Expect("doubles as 64 bit numbers, down", Each(8, i => (long)ToWhole(longDoubles[i], FloatRoundingMode.ToNegativeInfinity)));
		unsignedLongsOfDoublesToNegativeInfinity = Expect("doubles as unsigned 64 bit numbers, down", Each(8, i => (ulong)ToWhole(positiveLongDoubles[i], FloatRoundingMode.ToNegativeInfinity)));
		longsOfFloatsToNegativeInfinity = Expect("floats as 64 bit numbers, down", Each(8, i => (long)ToWhole(longFloats[i], FloatRoundingMode.ToNegativeInfinity)));
		unsignedLongsOfFloatsToNegativeInfinity = Expect("floats as unsigned 64 bit numbers, down", Each(8, i => (ulong)ToWhole(positiveLongFloats[i], FloatRoundingMode.ToNegativeInfinity)));
		floatsOfDoublesToNegativeInfinity = Expect("doubles as floats, down", Each(8, i => Rounded(narrowed[i], FloatRoundingMode.ToNegativeInfinity)));
		floatsOfIntsToNegativeInfinity = Expect("32 bit numbers as floats, down", Each(16, i => (float)FromInteger(wi[i], 24, FloatRoundingMode.ToNegativeInfinity)));
		floatsOfUnsignedToNegativeInfinity = Expect("unsigned 32 bit numbers as floats, down", Each(16, i => (float)FromInteger(wu[i], false, 24, FloatRoundingMode.ToNegativeInfinity)));
		floatsOfLongsToNegativeInfinity = Expect("64 bit numbers as floats, down", Each(8, i => (float)FromInteger(longs[i], 24, FloatRoundingMode.ToNegativeInfinity)));
		floatsOfUnsignedLongsToNegativeInfinity = Expect("unsigned 64 bit numbers as floats, down", Each(8, i => (float)FromInteger(unsignedLongs[i], false, 24, FloatRoundingMode.ToNegativeInfinity)));
		doublesOfLongsToNegativeInfinity = Expect("64 bit numbers as doubles, down", Each(8, i => FromInteger(longs[i], 53, FloatRoundingMode.ToNegativeInfinity)));
		doublesOfUnsignedLongsToNegativeInfinity = Expect("unsigned 64 bit numbers as doubles, down", Each(8, i => FromInteger(unsignedLongs[i], false, 53, FloatRoundingMode.ToNegativeInfinity)));
		intsOfDoublesToPositiveInfinity = Expect("doubles as 32 bit numbers, up", Each(8, i => (int)ToWhole(fractions[i], FloatRoundingMode.ToPositiveInfinity)));
		unsignedOfDoublesToPositiveInfinity = Expect("doubles as unsigned 32 bit numbers, up", Each(8, i => (uint)ToWhole(positives[i], FloatRoundingMode.ToPositiveInfinity)));
		intsOfFloatsToPositiveInfinity = Expect("floats as 32 bit numbers, up", Each(16, i => (int)ToWhole(fractionFloats[i], FloatRoundingMode.ToPositiveInfinity)));
		unsignedOfFloatsToPositiveInfinity = Expect("floats as unsigned 32 bit numbers, up", Each(16, i => (uint)ToWhole(positiveFloats[i], FloatRoundingMode.ToPositiveInfinity)));
		longsOfDoublesToPositiveInfinity = Expect("doubles as 64 bit numbers, up", Each(8, i => (long)ToWhole(longDoubles[i], FloatRoundingMode.ToPositiveInfinity)));
		unsignedLongsOfDoublesToPositiveInfinity = Expect("doubles as unsigned 64 bit numbers, up", Each(8, i => (ulong)ToWhole(positiveLongDoubles[i], FloatRoundingMode.ToPositiveInfinity)));
		longsOfFloatsToPositiveInfinity = Expect("floats as 64 bit numbers, up", Each(8, i => (long)ToWhole(longFloats[i], FloatRoundingMode.ToPositiveInfinity)));
		unsignedLongsOfFloatsToPositiveInfinity = Expect("floats as unsigned 64 bit numbers, up", Each(8, i => (ulong)ToWhole(positiveLongFloats[i], FloatRoundingMode.ToPositiveInfinity)));
		floatsOfDoublesToPositiveInfinity = Expect("doubles as floats, up", Each(8, i => Rounded(narrowed[i], FloatRoundingMode.ToPositiveInfinity)));
		floatsOfIntsToPositiveInfinity = Expect("32 bit numbers as floats, up", Each(16, i => (float)FromInteger(wi[i], 24, FloatRoundingMode.ToPositiveInfinity)));
		floatsOfUnsignedToPositiveInfinity = Expect("unsigned 32 bit numbers as floats, up", Each(16, i => (float)FromInteger(wu[i], false, 24, FloatRoundingMode.ToPositiveInfinity)));
		floatsOfLongsToPositiveInfinity = Expect("64 bit numbers as floats, up", Each(8, i => (float)FromInteger(longs[i], 24, FloatRoundingMode.ToPositiveInfinity)));
		floatsOfUnsignedLongsToPositiveInfinity = Expect("unsigned 64 bit numbers as floats, up", Each(8, i => (float)FromInteger(unsignedLongs[i], false, 24, FloatRoundingMode.ToPositiveInfinity)));
		doublesOfLongsToPositiveInfinity = Expect("64 bit numbers as doubles, up", Each(8, i => FromInteger(longs[i], 53, FloatRoundingMode.ToPositiveInfinity)));
		doublesOfUnsignedLongsToPositiveInfinity = Expect("unsigned 64 bit numbers as doubles, up", Each(8, i => FromInteger(unsignedLongs[i], false, 53, FloatRoundingMode.ToPositiveInfinity)));
		intsOfDoublesToZero = Expect("doubles as 32 bit numbers, toward zero", Each(8, i => (int)ToWhole(fractions[i], FloatRoundingMode.ToZero)));
		unsignedOfDoublesToZero = Expect("doubles as unsigned 32 bit numbers, toward zero", Each(8, i => (uint)ToWhole(positives[i], FloatRoundingMode.ToZero)));
		intsOfFloatsToZero = Expect("floats as 32 bit numbers, toward zero", Each(16, i => (int)ToWhole(fractionFloats[i], FloatRoundingMode.ToZero)));
		unsignedOfFloatsToZero = Expect("floats as unsigned 32 bit numbers, toward zero", Each(16, i => (uint)ToWhole(positiveFloats[i], FloatRoundingMode.ToZero)));
		longsOfDoublesToZero = Expect("doubles as 64 bit numbers, toward zero", Each(8, i => (long)ToWhole(longDoubles[i], FloatRoundingMode.ToZero)));
		unsignedLongsOfDoublesToZero = Expect("doubles as unsigned 64 bit numbers, toward zero", Each(8, i => (ulong)ToWhole(positiveLongDoubles[i], FloatRoundingMode.ToZero)));
		longsOfFloatsToZero = Expect("floats as 64 bit numbers, toward zero", Each(8, i => (long)ToWhole(longFloats[i], FloatRoundingMode.ToZero)));
		unsignedLongsOfFloatsToZero = Expect("floats as unsigned 64 bit numbers, toward zero", Each(8, i => (ulong)ToWhole(positiveLongFloats[i], FloatRoundingMode.ToZero)));
		floatsOfDoublesToZero = Expect("doubles as floats, toward zero", Each(8, i => Rounded(narrowed[i], FloatRoundingMode.ToZero)));
		floatsOfIntsToZero = Expect("32 bit numbers as floats, toward zero", Each(16, i => (float)FromInteger(wi[i], 24, FloatRoundingMode.ToZero)));
		floatsOfUnsignedToZero = Expect("unsigned 32 bit numbers as floats, toward zero", Each(16, i => (float)FromInteger(wu[i], false, 24, FloatRoundingMode.ToZero)));
		floatsOfLongsToZero = Expect("64 bit numbers as floats, toward zero", Each(8, i => (float)FromInteger(longs[i], 24, FloatRoundingMode.ToZero)));
		floatsOfUnsignedLongsToZero = Expect("unsigned 64 bit numbers as floats, toward zero", Each(8, i => (float)FromInteger(unsignedLongs[i], false, 24, FloatRoundingMode.ToZero)));
		doublesOfLongsToZero = Expect("64 bit numbers as doubles, toward zero", Each(8, i => FromInteger(longs[i], 53, FloatRoundingMode.ToZero)));
		doublesOfUnsignedLongsToZero = Expect("unsigned 64 bit numbers as doubles, toward zero", Each(8, i => FromInteger(unsignedLongs[i], false, 53, FloatRoundingMode.ToZero)));
		cutUnsigned = Expect("unsigned 32 bit numbers cut to bytes", Each(16, i => (sbyte)wu[i]));
		cutUnsignedLongs = Expect("unsigned 64 bit numbers cut to 16 bits", Each(8, i => (short)unsignedLongs[i]));
		cutLongs = Expect("64 bit numbers cut to unsigned 16 bits", Each(8, i => (ushort)longs[i]));
		cutUnsignedShorts = Expect("unsigned 16 bit numbers cut to bytes", Each(16, i => (sbyte)unsignedShorts[i]));
		pairs = Expect("two 32 bit numbers, again and again", Each(8, i => wi[i % 2]));

		CheckAvx512Rounding1();
		CheckAvx512Rounding2();
		CheckAvx512Rounding3();
		CheckAvx512Rounding4();
		CheckAvx512Rounding5();
		CheckAvx512Rounding6();
		CheckAvx512Rounding7();
		CheckAvx512Rounding8();
		CheckAvx512Rounding9();
		CheckAvx512Rounding10();
		CheckAvx512Rounding11();
		CheckAvx512Rounding12();
		CheckAvx512Rounding13();
		CheckAvx512Rounding14();
		CheckAvx512Rounding15();
		UnlessRefused(CheckAvx512FusedToEven1);
		CheckAvx512RoundingX641();
		CheckAvx512RoundingX642();
		CheckAvx512RoundingX643();
		CheckAvx512RoundingX644();
	}

	private static void CheckAvx512Rounding1()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.Add, floats, ToEven", addedToEven, Avx512F.Add(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToEven));
		Check("Avx512F.Add, doubles, ToEven", addedOfDoublesToEven, Avx512F.Add(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToEven));
		Check("Avx512F.Add, floats, ToNegativeInfinity", addedToNegativeInfinity, Avx512F.Add(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Add, doubles, ToNegativeInfinity", addedOfDoublesToNegativeInfinity, Avx512F.Add(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Add, floats, ToPositiveInfinity", addedToPositiveInfinity, Avx512F.Add(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Add, doubles, ToPositiveInfinity", addedOfDoublesToPositiveInfinity, Avx512F.Add(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Add, floats, ToZero", addedToZero, Avx512F.Add(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToZero));
		Check("Avx512F.Add, doubles, ToZero", addedOfDoublesToZero, Avx512F.Add(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToZero));
		Check("Avx512F.Subtract, floats, ToEven", subtractedToEven, Avx512F.Subtract(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToEven));
		Check("Avx512F.Subtract, doubles, ToEven", subtractedOfDoublesToEven, Avx512F.Subtract(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToEven));
		Check("Avx512F.Subtract, floats, ToNegativeInfinity", subtractedToNegativeInfinity, Avx512F.Subtract(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Subtract, doubles, ToNegativeInfinity", subtractedOfDoublesToNegativeInfinity, Avx512F.Subtract(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Subtract, floats, ToPositiveInfinity", subtractedToPositiveInfinity, Avx512F.Subtract(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Subtract, doubles, ToPositiveInfinity", subtractedOfDoublesToPositiveInfinity, Avx512F.Subtract(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Subtract, floats, ToZero", subtractedToZero, Avx512F.Subtract(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToZero));
		Check("Avx512F.Subtract, doubles, ToZero", subtractedOfDoublesToZero, Avx512F.Subtract(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToZero));
		Check("Avx512F.Multiply, floats, ToEven", multipliedToEven, Avx512F.Multiply(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToEven));
		Check("Avx512F.Multiply, doubles, ToEven", multipliedOfDoublesToEven, Avx512F.Multiply(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToEven));
		Check("Avx512F.Multiply, floats, ToNegativeInfinity", multipliedToNegativeInfinity, Avx512F.Multiply(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Multiply, doubles, ToNegativeInfinity", multipliedOfDoublesToNegativeInfinity, Avx512F.Multiply(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Multiply, floats, ToPositiveInfinity", multipliedToPositiveInfinity, Avx512F.Multiply(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Multiply, doubles, ToPositiveInfinity", multipliedOfDoublesToPositiveInfinity, Avx512F.Multiply(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Multiply, floats, ToZero", multipliedToZero, Avx512F.Multiply(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToZero));
		Check("Avx512F.Multiply, doubles, ToZero", multipliedOfDoublesToZero, Avx512F.Multiply(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToZero));
		Check("Avx512F.Divide, floats, ToEven", dividedToEven, Avx512F.Divide(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToEven));
		Check("Avx512F.Divide, doubles, ToEven", dividedOfDoublesToEven, Avx512F.Divide(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToEven));
		Check("Avx512F.Divide, floats, ToNegativeInfinity", dividedToNegativeInfinity, Avx512F.Divide(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Divide, doubles, ToNegativeInfinity", dividedOfDoublesToNegativeInfinity, Avx512F.Divide(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Divide, floats, ToPositiveInfinity", dividedToPositiveInfinity, Avx512F.Divide(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Divide, doubles, ToPositiveInfinity", dividedOfDoublesToPositiveInfinity, Avx512F.Divide(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Divide, floats, ToZero", dividedToZero, Avx512F.Divide(Vector512.Create(wf), Vector512.Create(wg), FloatRoundingMode.ToZero));
		Check("Avx512F.Divide, doubles, ToZero", dividedOfDoublesToZero, Avx512F.Divide(Vector512.Create(wd), Vector512.Create(we), FloatRoundingMode.ToZero));
		Check("Avx512F.Sqrt, floats, ToEven", rootsToEven, Avx512F.Sqrt(Vector512.Create(sizes), FloatRoundingMode.ToEven));
		Check("Avx512F.Sqrt, doubles, ToEven", rootsOfDoublesToEven, Avx512F.Sqrt(Vector512.Create(sizesOfDoubles), FloatRoundingMode.ToEven));
		Check("Avx512F.Sqrt, floats, ToNegativeInfinity", rootsToNegativeInfinity, Avx512F.Sqrt(Vector512.Create(sizes), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Sqrt, doubles, ToNegativeInfinity", rootsOfDoublesToNegativeInfinity, Avx512F.Sqrt(Vector512.Create(sizesOfDoubles), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Sqrt, floats, ToPositiveInfinity", rootsToPositiveInfinity, Avx512F.Sqrt(Vector512.Create(sizes), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Sqrt, doubles, ToPositiveInfinity", rootsOfDoublesToPositiveInfinity, Avx512F.Sqrt(Vector512.Create(sizesOfDoubles), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Sqrt, floats, ToZero", rootsToZero, Avx512F.Sqrt(Vector512.Create(sizes), FloatRoundingMode.ToZero));
		Check("Avx512F.Sqrt, doubles, ToZero", rootsOfDoublesToZero, Avx512F.Sqrt(Vector512.Create(sizesOfDoubles), FloatRoundingMode.ToZero));
	}

	private static void CheckAvx512Rounding2()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.Scale, floats, ToEven", scaledToEven, Avx512F.Scale(Vector512.Create(wf), Vector512.Create(steps), FloatRoundingMode.ToEven));
		Check("Avx512F.Scale, doubles, ToEven", scaledOfDoublesToEven, Avx512F.Scale(Vector512.Create(wd), Vector512.Create(stepsOfDoubles), FloatRoundingMode.ToEven));
		Check("Avx512F.Scale, floats, ToNegativeInfinity", scaledToNegativeInfinity, Avx512F.Scale(Vector512.Create(wf), Vector512.Create(steps), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Scale, doubles, ToNegativeInfinity", scaledOfDoublesToNegativeInfinity, Avx512F.Scale(Vector512.Create(wd), Vector512.Create(stepsOfDoubles), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.Scale, floats, ToPositiveInfinity", scaledToPositiveInfinity, Avx512F.Scale(Vector512.Create(wf), Vector512.Create(steps), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Scale, doubles, ToPositiveInfinity", scaledOfDoublesToPositiveInfinity, Avx512F.Scale(Vector512.Create(wd), Vector512.Create(stepsOfDoubles), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.Scale, floats, ToZero", scaledToZero, Avx512F.Scale(Vector512.Create(wf), Vector512.Create(steps), FloatRoundingMode.ToZero));
		Check("Avx512F.Scale, doubles, ToZero", scaledOfDoublesToZero, Avx512F.Scale(Vector512.Create(wd), Vector512.Create(stepsOfDoubles), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAdd, floats, ToNegativeInfinity", fusedMultiplyAddToNegativeInfinity, Avx512F.FusedMultiplyAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAdd, doubles, ToNegativeInfinity", fusedMultiplyAddOfDoublesToNegativeInfinity, Avx512F.FusedMultiplyAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAdd, floats, ToPositiveInfinity", fusedMultiplyAddToPositiveInfinity, Avx512F.FusedMultiplyAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAdd, doubles, ToPositiveInfinity", fusedMultiplyAddOfDoublesToPositiveInfinity, Avx512F.FusedMultiplyAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAdd, floats, ToZero", fusedMultiplyAddToZero, Avx512F.FusedMultiplyAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAdd, doubles, ToZero", fusedMultiplyAddOfDoublesToZero, Avx512F.FusedMultiplyAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtract, floats, ToNegativeInfinity", fusedMultiplySubtractToNegativeInfinity, Avx512F.FusedMultiplySubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtract, doubles, ToNegativeInfinity", fusedMultiplySubtractOfDoublesToNegativeInfinity, Avx512F.FusedMultiplySubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtract, floats, ToPositiveInfinity", fusedMultiplySubtractToPositiveInfinity, Avx512F.FusedMultiplySubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtract, doubles, ToPositiveInfinity", fusedMultiplySubtractOfDoublesToPositiveInfinity, Avx512F.FusedMultiplySubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtract, floats, ToZero", fusedMultiplySubtractToZero, Avx512F.FusedMultiplySubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtract, doubles, ToZero", fusedMultiplySubtractOfDoublesToZero, Avx512F.FusedMultiplySubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAddNegated, floats, ToNegativeInfinity", fusedMultiplyAddNegatedToNegativeInfinity, Avx512F.FusedMultiplyAddNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAddNegated, doubles, ToNegativeInfinity", fusedMultiplyAddNegatedOfDoublesToNegativeInfinity, Avx512F.FusedMultiplyAddNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAddNegated, floats, ToPositiveInfinity", fusedMultiplyAddNegatedToPositiveInfinity, Avx512F.FusedMultiplyAddNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAddNegated, doubles, ToPositiveInfinity", fusedMultiplyAddNegatedOfDoublesToPositiveInfinity, Avx512F.FusedMultiplyAddNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAddNegated, floats, ToZero", fusedMultiplyAddNegatedToZero, Avx512F.FusedMultiplyAddNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAddNegated, doubles, ToZero", fusedMultiplyAddNegatedOfDoublesToZero, Avx512F.FusedMultiplyAddNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtractNegated, floats, ToNegativeInfinity", fusedMultiplySubtractNegatedToNegativeInfinity, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtractNegated, doubles, ToNegativeInfinity", fusedMultiplySubtractNegatedOfDoublesToNegativeInfinity, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtractNegated, floats, ToPositiveInfinity", fusedMultiplySubtractNegatedToPositiveInfinity, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtractNegated, doubles, ToPositiveInfinity", fusedMultiplySubtractNegatedOfDoublesToPositiveInfinity, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtractNegated, floats, ToZero", fusedMultiplySubtractNegatedToZero, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtractNegated, doubles, ToZero", fusedMultiplySubtractNegatedOfDoublesToZero, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAddSubtract, floats, ToNegativeInfinity", fusedMultiplyAddSubtractToNegativeInfinity, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAddSubtract, doubles, ToNegativeInfinity", fusedMultiplyAddSubtractOfDoublesToNegativeInfinity, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAddSubtract, floats, ToPositiveInfinity", fusedMultiplyAddSubtractToPositiveInfinity, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAddSubtract, doubles, ToPositiveInfinity", fusedMultiplyAddSubtractOfDoublesToPositiveInfinity, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAddSubtract, floats, ToZero", fusedMultiplyAddSubtractToZero, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAddSubtract, doubles, ToZero", fusedMultiplyAddSubtractOfDoublesToZero, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtractAdd, floats, ToNegativeInfinity", fusedMultiplySubtractAddToNegativeInfinity, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtractAdd, doubles, ToNegativeInfinity", fusedMultiplySubtractAddOfDoublesToNegativeInfinity, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToNegativeInfinity));
	}

	private static void CheckAvx512Rounding3()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.FusedMultiplySubtractAdd, floats, ToPositiveInfinity", fusedMultiplySubtractAddToPositiveInfinity, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtractAdd, doubles, ToPositiveInfinity", fusedMultiplySubtractAddOfDoublesToPositiveInfinity, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtractAdd, floats, ToZero", fusedMultiplySubtractAddToZero, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtractAdd, doubles, ToZero", fusedMultiplySubtractAddOfDoublesToZero, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToZero));
		Check("Avx512F.AddScalar, floats, ToNegativeInfinity", With0(addedToNegativeInfinity[3], From(wf, 3, 4)), Avx512F.AddScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.AddScalar, doubles, ToNegativeInfinity", With0(addedOfDoublesToNegativeInfinity[3], From(wd, 3, 2)), Avx512F.AddScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.AddScalar, floats, ToEven", With0(addedToEven[3], From(wf, 3, 4)), Avx512F.AddScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.AddScalar, doubles, ToEven", With0(addedOfDoublesToEven[3], From(wd, 3, 2)), Avx512F.AddScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.SubtractScalar, floats, ToPositiveInfinity", With0(subtractedToPositiveInfinity[3], From(wf, 3, 4)), Avx512F.SubtractScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.SubtractScalar, doubles, ToPositiveInfinity", With0(subtractedOfDoublesToPositiveInfinity[3], From(wd, 3, 2)), Avx512F.SubtractScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.SubtractScalar, floats, ToEven", With0(subtractedToEven[3], From(wf, 3, 4)), Avx512F.SubtractScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.SubtractScalar, doubles, ToEven", With0(subtractedOfDoublesToEven[3], From(wd, 3, 2)), Avx512F.SubtractScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.MultiplyScalar, floats, ToZero", With0(multipliedToZero[3], From(wf, 3, 4)), Avx512F.MultiplyScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToZero));
		Check("Avx512F.MultiplyScalar, doubles, ToZero", With0(multipliedOfDoublesToZero[3], From(wd, 3, 2)), Avx512F.MultiplyScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToZero));
		Check("Avx512F.MultiplyScalar, floats, ToEven", With0(multipliedToEven[3], From(wf, 3, 4)), Avx512F.MultiplyScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.MultiplyScalar, doubles, ToEven", With0(multipliedOfDoublesToEven[3], From(wd, 3, 2)), Avx512F.MultiplyScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.DivideScalar, floats, ToPositiveInfinity", With0(dividedToPositiveInfinity[3], From(wf, 3, 4)), Avx512F.DivideScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.DivideScalar, doubles, ToPositiveInfinity", With0(dividedOfDoublesToPositiveInfinity[3], From(wd, 3, 2)), Avx512F.DivideScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.DivideScalar, floats, ToEven", With0(dividedToEven[3], From(wf, 3, 4)), Avx512F.DivideScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.DivideScalar, doubles, ToEven", With0(dividedOfDoublesToEven[3], From(wd, 3, 2)), Avx512F.DivideScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(we, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.ScaleScalar, floats, ToNegativeInfinity", With0(scaledToNegativeInfinity[3], From(wf, 3, 4)), Avx512F.ScaleScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(steps, 3, 4)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ScaleScalar, doubles, ToNegativeInfinity", With0(scaledOfDoublesToNegativeInfinity[3], From(wd, 3, 2)), Avx512F.ScaleScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(stepsOfDoubles, 3, 2)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ScaleScalar, floats, ToEven", With0(scaledToEven[3], From(wf, 3, 4)), Avx512F.ScaleScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(steps, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.ScaleScalar, doubles, ToEven", With0(scaledOfDoublesToEven[3], From(wd, 3, 2)), Avx512F.ScaleScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(stepsOfDoubles, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.ScaleScalar, floats", With0(scaledToEven[3], From(wf, 3, 4)), Avx512F.ScaleScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(steps, 3, 4))));
		Check("Avx512F.ScaleScalar, doubles", With0(scaledOfDoublesToEven[3], From(wd, 3, 2)), Avx512F.ScaleScalar(Vector128.Create(From(wd, 3, 2)), Vector128.Create(From(stepsOfDoubles, 3, 2))));
		Check("Avx512F.SqrtScalar, floats, ToNegativeInfinity", With0(rootsToNegativeInfinity[3], From(wg, 3, 4)), Avx512F.SqrtScalar(Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(sizes, 3, 4)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.SqrtScalar, doubles, ToNegativeInfinity", With0(rootsOfDoublesToNegativeInfinity[3], From(we, 3, 2)), Avx512F.SqrtScalar(Vector128.Create(From(we, 3, 2)), Vector128.Create(From(sizesOfDoubles, 3, 2)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.SqrtScalar, floats, ToPositiveInfinity", With0(rootsToPositiveInfinity[3], From(wg, 3, 4)), Avx512F.SqrtScalar(Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(sizes, 3, 4)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.SqrtScalar, doubles, ToPositiveInfinity", With0(rootsOfDoublesToPositiveInfinity[3], From(we, 3, 2)), Avx512F.SqrtScalar(Vector128.Create(From(we, 3, 2)), Vector128.Create(From(sizesOfDoubles, 3, 2)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAddScalar, floats, ToNegativeInfinity", With0(fusedMultiplyAddToNegativeInfinity[3], From(wf, 3, 4)), Avx512F.FusedMultiplyAddScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplyAddScalar, doubles, ToNegativeInfinity", With0(fusedMultiplyAddOfDoublesToNegativeInfinity[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplyAddScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtractScalar, floats, ToPositiveInfinity", With0(fusedMultiplySubtractToPositiveInfinity[3], From(wf, 3, 4)), Avx512F.FusedMultiplySubtractScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplySubtractScalar, doubles, ToPositiveInfinity", With0(fusedMultiplySubtractOfDoublesToPositiveInfinity[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplySubtractScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.FusedMultiplyAddNegatedScalar, floats, ToZero", With0(fusedMultiplyAddNegatedToZero[3], From(wf, 3, 4)), Avx512F.FusedMultiplyAddNegatedScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplyAddNegatedScalar, doubles, ToZero", With0(fusedMultiplyAddNegatedOfDoublesToZero[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplyAddNegatedScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToZero));
		Check("Avx512F.FusedMultiplySubtractNegatedScalar, floats, ToNegativeInfinity", With0(fusedMultiplySubtractNegatedToNegativeInfinity[3], From(wf, 3, 4)), Avx512F.FusedMultiplySubtractNegatedScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FusedMultiplySubtractNegatedScalar, doubles, ToNegativeInfinity", With0(fusedMultiplySubtractNegatedOfDoublesToNegativeInfinity[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplySubtractNegatedScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.FixupScalar A, floats, 0", With0(Fixup(floatBits, specialInts, unchecked((int)0x01459822))[0], From(specialInts, 0, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 0, 4)).AsSingle(), Vector128.Create(From(specialInts, 0, 4)).AsSingle(), Vector128.Create(unchecked((int)0x01459822)), 0).AsInt32());
		Check("Avx512F.FixupScalar A, doubles, 0", With0(Fixup(doubleBits, specialLongs, 0x01459822)[0], From(specialLongs, 0, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 0, 2)).AsDouble(), Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), Vector128.Create(0x01459822L), 0).AsInt64());
	}

	private static void CheckAvx512Rounding4()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.FixupScalar A, floats, 1", With0(Fixup(floatBits, specialInts, unchecked((int)0x01459822))[1], From(specialInts, 1, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 1, 4)).AsSingle(), Vector128.Create(From(specialInts, 1, 4)).AsSingle(), Vector128.Create(unchecked((int)0x01459822)), 0).AsInt32());
		Check("Avx512F.FixupScalar A, doubles, 1", With0(Fixup(doubleBits, specialLongs, 0x01459822)[1], From(specialLongs, 1, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 1, 2)).AsDouble(), Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), Vector128.Create(0x01459822L), 0).AsInt64());
		Check("Avx512F.FixupScalar A, floats, 5", With0(Fixup(floatBits, specialInts, unchecked((int)0x01459822))[5], From(specialInts, 5, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 5, 4)).AsSingle(), Vector128.Create(From(specialInts, 5, 4)).AsSingle(), Vector128.Create(unchecked((int)0x01459822)), 0).AsInt32());
		Check("Avx512F.FixupScalar A, doubles, 5", With0(Fixup(doubleBits, specialLongs, 0x01459822)[5], From(specialLongs, 5, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 5, 2)).AsDouble(), Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), Vector128.Create(0x01459822L), 0).AsInt64());
		Check("Avx512F.FixupScalar B, floats, 0", With0(Fixup(floatBits, specialInts, unchecked((int)0xCB66A703))[0], From(specialInts, 0, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 0, 4)).AsSingle(), Vector128.Create(From(specialInts, 0, 4)).AsSingle(), Vector128.Create(unchecked((int)0xCB66A703)), 0).AsInt32());
		Check("Avx512F.FixupScalar B, doubles, 0", With0(Fixup(doubleBits, specialLongs, 0xCB66A703)[0], From(specialLongs, 0, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 0, 2)).AsDouble(), Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), Vector128.Create(0xCB66A703L), 0).AsInt64());
		Check("Avx512F.FixupScalar B, floats, 1", With0(Fixup(floatBits, specialInts, unchecked((int)0xCB66A703))[1], From(specialInts, 1, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 1, 4)).AsSingle(), Vector128.Create(From(specialInts, 1, 4)).AsSingle(), Vector128.Create(unchecked((int)0xCB66A703)), 0).AsInt32());
		Check("Avx512F.FixupScalar B, doubles, 1", With0(Fixup(doubleBits, specialLongs, 0xCB66A703)[1], From(specialLongs, 1, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 1, 2)).AsDouble(), Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), Vector128.Create(0xCB66A703L), 0).AsInt64());
		Check("Avx512F.FixupScalar B, floats, 5", With0(Fixup(floatBits, specialInts, unchecked((int)0xCB66A703))[5], From(specialInts, 5, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 5, 4)).AsSingle(), Vector128.Create(From(specialInts, 5, 4)).AsSingle(), Vector128.Create(unchecked((int)0xCB66A703)), 0).AsInt32());
		Check("Avx512F.FixupScalar B, doubles, 5", With0(Fixup(doubleBits, specialLongs, 0xCB66A703)[5], From(specialLongs, 5, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 5, 2)).AsDouble(), Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), Vector128.Create(0xCB66A703L), 0).AsInt64());
		Check("Avx512F.FixupScalar C, floats, 0", With0(Fixup(floatBits, specialInts, unchecked((int)0x6C0FED31))[0], From(specialInts, 0, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 0, 4)).AsSingle(), Vector128.Create(From(specialInts, 0, 4)).AsSingle(), Vector128.Create(unchecked((int)0x6C0FED31)), 0).AsInt32());
		Check("Avx512F.FixupScalar C, doubles, 0", With0(Fixup(doubleBits, specialLongs, 0x6C0FED31)[0], From(specialLongs, 0, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 0, 2)).AsDouble(), Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), Vector128.Create(0x6C0FED31L), 0).AsInt64());
		Check("Avx512F.FixupScalar C, floats, 1", With0(Fixup(floatBits, specialInts, unchecked((int)0x6C0FED31))[1], From(specialInts, 1, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 1, 4)).AsSingle(), Vector128.Create(From(specialInts, 1, 4)).AsSingle(), Vector128.Create(unchecked((int)0x6C0FED31)), 0).AsInt32());
		Check("Avx512F.FixupScalar C, doubles, 1", With0(Fixup(doubleBits, specialLongs, 0x6C0FED31)[1], From(specialLongs, 1, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 1, 2)).AsDouble(), Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), Vector128.Create(0x6C0FED31L), 0).AsInt64());
		Check("Avx512F.FixupScalar C, floats, 5", With0(Fixup(floatBits, specialInts, unchecked((int)0x6C0FED31))[5], From(specialInts, 5, 4)), Avx512F.FixupScalar(Vector128.Create(From(floatBits, 5, 4)).AsSingle(), Vector128.Create(From(specialInts, 5, 4)).AsSingle(), Vector128.Create(unchecked((int)0x6C0FED31)), 0).AsInt32());
		Check("Avx512F.FixupScalar C, doubles, 5", With0(Fixup(doubleBits, specialLongs, 0x6C0FED31)[5], From(specialLongs, 5, 2)), Avx512F.FixupScalar(Vector128.Create(From(doubleBits, 5, 2)).AsDouble(), Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), Vector128.Create(0x6C0FED31L), 0).AsInt64());
		Check("Avx512F.GetExponentScalar, floats, 1", With0(exponents[1], From(ordinary, 1, 4)), Avx512F.GetExponentScalar(Vector128.Create(From(ordinary, 1, 4))));
		Check("Avx512F.GetExponentScalar with upper elements, floats, 1", With0(exponents[1], From(wg, 1, 4)), Avx512F.GetExponentScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4))));
		Check("Avx512F.GetExponentScalar, doubles, 1", With0(exponentsOfDoubles[1], From(ordinaryDoubles, 1, 2)), Avx512F.GetExponentScalar(Vector128.Create(From(ordinaryDoubles, 1, 2))));
		Check("Avx512F.GetExponentScalar with upper elements, doubles, 1", With0(exponentsOfDoubles[1], From(we, 1, 2)), Avx512F.GetExponentScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2))));
		Check("Avx512F.GetMantissaScalar 0, floats, 1", With0(Mantissas(ordinary, 0)[1], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 1, 4)), 0).AsInt32());
		Check("Avx512F.GetMantissaScalar 0 with upper elements, floats, 1", With0(Mantissas(ordinary, 0)[1], Each(4, i => BitConverter.SingleToInt32Bits(wg[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0).AsInt32());
		Check("Avx512F.GetMantissaScalar 0, doubles, 1", With0(Mantissas(ordinaryDoubles, 0)[1], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0).AsInt64());
		Check("Avx512F.GetMantissaScalar 0 with upper elements, doubles, 1", With0(Mantissas(ordinaryDoubles, 0)[1], Each(2, i => BitConverter.DoubleToInt64Bits(we[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0).AsInt64());
		Check("Avx512F.GetMantissaScalar 1, floats, 1", With0(Mantissas(ordinary, 1)[1], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 1, 4)), 1).AsInt32());
		Check("Avx512F.GetMantissaScalar 1 with upper elements, floats, 1", With0(Mantissas(ordinary, 1)[1], Each(4, i => BitConverter.SingleToInt32Bits(wg[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 1).AsInt32());
		Check("Avx512F.GetMantissaScalar 1, doubles, 1", With0(Mantissas(ordinaryDoubles, 1)[1], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 1).AsInt64());
		Check("Avx512F.GetMantissaScalar 1 with upper elements, doubles, 1", With0(Mantissas(ordinaryDoubles, 1)[1], Each(2, i => BitConverter.DoubleToInt64Bits(we[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 1).AsInt64());
		Check("Avx512F.GetMantissaScalar 2, floats, 1", With0(Mantissas(ordinary, 2)[1], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 1, 4)), 2).AsInt32());
		Check("Avx512F.GetMantissaScalar 2 with upper elements, floats, 1", With0(Mantissas(ordinary, 2)[1], Each(4, i => BitConverter.SingleToInt32Bits(wg[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 2).AsInt32());
		Check("Avx512F.GetMantissaScalar 2, doubles, 1", With0(Mantissas(ordinaryDoubles, 2)[1], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 2).AsInt64());
		Check("Avx512F.GetMantissaScalar 2 with upper elements, doubles, 1", With0(Mantissas(ordinaryDoubles, 2)[1], Each(2, i => BitConverter.DoubleToInt64Bits(we[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 2).AsInt64());
		Check("Avx512F.GetMantissaScalar 3, floats, 1", With0(Mantissas(ordinary, 3)[1], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 1, 4)), 3).AsInt32());
		Check("Avx512F.GetMantissaScalar 3 with upper elements, floats, 1", With0(Mantissas(ordinary, 3)[1], Each(4, i => BitConverter.SingleToInt32Bits(wg[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 3).AsInt32());
		Check("Avx512F.GetMantissaScalar 3, doubles, 1", With0(Mantissas(ordinaryDoubles, 3)[1], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 3).AsInt64());
		Check("Avx512F.GetMantissaScalar 3 with upper elements, doubles, 1", With0(Mantissas(ordinaryDoubles, 3)[1], Each(2, i => BitConverter.DoubleToInt64Bits(we[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 3).AsInt64());
		Check("Avx512F.GetMantissaScalar 4, floats, 1", With0(Mantissas(ordinary, 4)[1], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 1, 4)), 4).AsInt32());
		Check("Avx512F.GetMantissaScalar 4 with upper elements, floats, 1", With0(Mantissas(ordinary, 4)[1], Each(4, i => BitConverter.SingleToInt32Bits(wg[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 4).AsInt32());
		Check("Avx512F.GetMantissaScalar 4, doubles, 1", With0(Mantissas(ordinaryDoubles, 4)[1], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 4).AsInt64());
		Check("Avx512F.GetMantissaScalar 4 with upper elements, doubles, 1", With0(Mantissas(ordinaryDoubles, 4)[1], Each(2, i => BitConverter.DoubleToInt64Bits(we[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 4).AsInt64());
	}

	private static void CheckAvx512Rounding5()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.GetMantissaScalar 7, floats, 1", With0(Mantissas(ordinary, 7)[1], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 1, 4)), 7).AsInt32());
		Check("Avx512F.GetMantissaScalar 7 with upper elements, floats, 1", With0(Mantissas(ordinary, 7)[1], Each(4, i => BitConverter.SingleToInt32Bits(wg[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 7).AsInt32());
		Check("Avx512F.GetMantissaScalar 7, doubles, 1", With0(Mantissas(ordinaryDoubles, 7)[1], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 7).AsInt64());
		Check("Avx512F.GetMantissaScalar 7 with upper elements, doubles, 1", With0(Mantissas(ordinaryDoubles, 7)[1], Each(2, i => BitConverter.DoubleToInt64Bits(we[1 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 7).AsInt64());
		{
			Vector128<float> one = Avx512F.Reciprocal14Scalar(Vector128.Create(From(sizes, 1, 4))), two = Avx512F.Reciprocal14Scalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(sizes, 1, 4)));
			CheckNear("Avx512F.Reciprocal14Scalar, floats, 1", 1.0 / sizes[1], one.GetElement(0), one.GetElement(1) == sizes[2] && one.GetElement(3) == sizes[4]);
			CheckNear("Avx512F.Reciprocal14Scalar with upper elements, floats, 1", 1.0 / sizes[1], two.GetElement(0), two.GetElement(1) == wg[2] && two.GetElement(3) == wg[4]);
			Vector128<double> oneDouble = Avx512F.Reciprocal14Scalar(Vector128.Create(From(sizesOfDoubles, 1, 2))), twoDoubles = Avx512F.Reciprocal14Scalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(sizesOfDoubles, 1, 2)));
			CheckNear("Avx512F.Reciprocal14Scalar, doubles, 1", 1.0 / sizesOfDoubles[1], oneDouble.GetElement(0), oneDouble.GetElement(1) == sizesOfDoubles[2]);
			CheckNear("Avx512F.Reciprocal14Scalar with upper elements, doubles, 1", 1.0 / sizesOfDoubles[1], twoDoubles.GetElement(0), twoDoubles.GetElement(1) == we[2]);
		}
		{
			Vector128<float> one = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(sizes, 1, 4))), two = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(sizes, 1, 4)));
			CheckNear("Avx512F.ReciprocalSqrt14Scalar, floats, 1", 1.0 / Math.Sqrt(sizes[1]), one.GetElement(0), one.GetElement(1) == sizes[2] && one.GetElement(3) == sizes[4]);
			CheckNear("Avx512F.ReciprocalSqrt14Scalar with upper elements, floats, 1", 1.0 / Math.Sqrt(sizes[1]), two.GetElement(0), two.GetElement(1) == wg[2] && two.GetElement(3) == wg[4]);
			Vector128<double> oneDouble = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(sizesOfDoubles, 1, 2))), twoDoubles = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(sizesOfDoubles, 1, 2)));
			CheckNear("Avx512F.ReciprocalSqrt14Scalar, doubles, 1", 1.0 / Math.Sqrt(sizesOfDoubles[1]), oneDouble.GetElement(0), oneDouble.GetElement(1) == sizesOfDoubles[2]);
			CheckNear("Avx512F.ReciprocalSqrt14Scalar with upper elements, doubles, 1", 1.0 / Math.Sqrt(sizesOfDoubles[1]), twoDoubles.GetElement(0), twoDoubles.GetElement(1) == we[2]);
		}
		Check("Avx512F.GetExponentScalar, floats, 4", With0(exponents[4], From(ordinary, 4, 4)), Avx512F.GetExponentScalar(Vector128.Create(From(ordinary, 4, 4))));
		Check("Avx512F.GetExponentScalar with upper elements, floats, 4", With0(exponents[4], From(wg, 4, 4)), Avx512F.GetExponentScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4))));
		Check("Avx512F.GetExponentScalar, doubles, 4", With0(exponentsOfDoubles[4], From(ordinaryDoubles, 4, 2)), Avx512F.GetExponentScalar(Vector128.Create(From(ordinaryDoubles, 4, 2))));
		Check("Avx512F.GetExponentScalar with upper elements, doubles, 4", With0(exponentsOfDoubles[4], From(we, 4, 2)), Avx512F.GetExponentScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2))));
		Check("Avx512F.GetMantissaScalar 0, floats, 4", With0(Mantissas(ordinary, 0)[4], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 4, 4)), 0).AsInt32());
		Check("Avx512F.GetMantissaScalar 0 with upper elements, floats, 4", With0(Mantissas(ordinary, 0)[4], Each(4, i => BitConverter.SingleToInt32Bits(wg[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0).AsInt32());
		Check("Avx512F.GetMantissaScalar 0, doubles, 4", With0(Mantissas(ordinaryDoubles, 0)[4], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0).AsInt64());
		Check("Avx512F.GetMantissaScalar 0 with upper elements, doubles, 4", With0(Mantissas(ordinaryDoubles, 0)[4], Each(2, i => BitConverter.DoubleToInt64Bits(we[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0).AsInt64());
		Check("Avx512F.GetMantissaScalar 1, floats, 4", With0(Mantissas(ordinary, 1)[4], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 4, 4)), 1).AsInt32());
		Check("Avx512F.GetMantissaScalar 1 with upper elements, floats, 4", With0(Mantissas(ordinary, 1)[4], Each(4, i => BitConverter.SingleToInt32Bits(wg[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 1).AsInt32());
		Check("Avx512F.GetMantissaScalar 1, doubles, 4", With0(Mantissas(ordinaryDoubles, 1)[4], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 1).AsInt64());
		Check("Avx512F.GetMantissaScalar 1 with upper elements, doubles, 4", With0(Mantissas(ordinaryDoubles, 1)[4], Each(2, i => BitConverter.DoubleToInt64Bits(we[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 1).AsInt64());
		Check("Avx512F.GetMantissaScalar 2, floats, 4", With0(Mantissas(ordinary, 2)[4], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 4, 4)), 2).AsInt32());
		Check("Avx512F.GetMantissaScalar 2 with upper elements, floats, 4", With0(Mantissas(ordinary, 2)[4], Each(4, i => BitConverter.SingleToInt32Bits(wg[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 2).AsInt32());
		Check("Avx512F.GetMantissaScalar 2, doubles, 4", With0(Mantissas(ordinaryDoubles, 2)[4], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 2).AsInt64());
		Check("Avx512F.GetMantissaScalar 2 with upper elements, doubles, 4", With0(Mantissas(ordinaryDoubles, 2)[4], Each(2, i => BitConverter.DoubleToInt64Bits(we[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 2).AsInt64());
		Check("Avx512F.GetMantissaScalar 3, floats, 4", With0(Mantissas(ordinary, 3)[4], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 4, 4)), 3).AsInt32());
		Check("Avx512F.GetMantissaScalar 3 with upper elements, floats, 4", With0(Mantissas(ordinary, 3)[4], Each(4, i => BitConverter.SingleToInt32Bits(wg[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 3).AsInt32());
		Check("Avx512F.GetMantissaScalar 3, doubles, 4", With0(Mantissas(ordinaryDoubles, 3)[4], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 3).AsInt64());
		Check("Avx512F.GetMantissaScalar 3 with upper elements, doubles, 4", With0(Mantissas(ordinaryDoubles, 3)[4], Each(2, i => BitConverter.DoubleToInt64Bits(we[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 3).AsInt64());
	}

	private static void CheckAvx512Rounding6()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.GetMantissaScalar 4, floats, 4", With0(Mantissas(ordinary, 4)[4], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 4, 4)), 4).AsInt32());
		Check("Avx512F.GetMantissaScalar 4 with upper elements, floats, 4", With0(Mantissas(ordinary, 4)[4], Each(4, i => BitConverter.SingleToInt32Bits(wg[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 4).AsInt32());
		Check("Avx512F.GetMantissaScalar 4, doubles, 4", With0(Mantissas(ordinaryDoubles, 4)[4], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 4).AsInt64());
		Check("Avx512F.GetMantissaScalar 4 with upper elements, doubles, 4", With0(Mantissas(ordinaryDoubles, 4)[4], Each(2, i => BitConverter.DoubleToInt64Bits(we[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 4).AsInt64());
		Check("Avx512F.GetMantissaScalar 7, floats, 4", With0(Mantissas(ordinary, 7)[4], Each(4, i => BitConverter.SingleToInt32Bits(ordinary[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinary, 4, 4)), 7).AsInt32());
		Check("Avx512F.GetMantissaScalar 7 with upper elements, floats, 4", With0(Mantissas(ordinary, 7)[4], Each(4, i => BitConverter.SingleToInt32Bits(wg[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 7).AsInt32());
		Check("Avx512F.GetMantissaScalar 7, doubles, 4", With0(Mantissas(ordinaryDoubles, 7)[4], Each(2, i => BitConverter.DoubleToInt64Bits(ordinaryDoubles[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 7).AsInt64());
		Check("Avx512F.GetMantissaScalar 7 with upper elements, doubles, 4", With0(Mantissas(ordinaryDoubles, 7)[4], Each(2, i => BitConverter.DoubleToInt64Bits(we[4 + i]))), Avx512F.GetMantissaScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 7).AsInt64());
		{
			Vector128<float> one = Avx512F.Reciprocal14Scalar(Vector128.Create(From(sizes, 4, 4))), two = Avx512F.Reciprocal14Scalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(sizes, 4, 4)));
			CheckNear("Avx512F.Reciprocal14Scalar, floats, 4", 1.0 / sizes[4], one.GetElement(0), one.GetElement(1) == sizes[5] && one.GetElement(3) == sizes[7]);
			CheckNear("Avx512F.Reciprocal14Scalar with upper elements, floats, 4", 1.0 / sizes[4], two.GetElement(0), two.GetElement(1) == wg[5] && two.GetElement(3) == wg[7]);
			Vector128<double> oneDouble = Avx512F.Reciprocal14Scalar(Vector128.Create(From(sizesOfDoubles, 4, 2))), twoDoubles = Avx512F.Reciprocal14Scalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(sizesOfDoubles, 4, 2)));
			CheckNear("Avx512F.Reciprocal14Scalar, doubles, 4", 1.0 / sizesOfDoubles[4], oneDouble.GetElement(0), oneDouble.GetElement(1) == sizesOfDoubles[5]);
			CheckNear("Avx512F.Reciprocal14Scalar with upper elements, doubles, 4", 1.0 / sizesOfDoubles[4], twoDoubles.GetElement(0), twoDoubles.GetElement(1) == we[5]);
		}
		{
			Vector128<float> one = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(sizes, 4, 4))), two = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(sizes, 4, 4)));
			CheckNear("Avx512F.ReciprocalSqrt14Scalar, floats, 4", 1.0 / Math.Sqrt(sizes[4]), one.GetElement(0), one.GetElement(1) == sizes[5] && one.GetElement(3) == sizes[7]);
			CheckNear("Avx512F.ReciprocalSqrt14Scalar with upper elements, floats, 4", 1.0 / Math.Sqrt(sizes[4]), two.GetElement(0), two.GetElement(1) == wg[5] && two.GetElement(3) == wg[7]);
			Vector128<double> oneDouble = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(sizesOfDoubles, 4, 2))), twoDoubles = Avx512F.ReciprocalSqrt14Scalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(sizesOfDoubles, 4, 2)));
			CheckNear("Avx512F.ReciprocalSqrt14Scalar, doubles, 4", 1.0 / Math.Sqrt(sizesOfDoubles[4]), oneDouble.GetElement(0), oneDouble.GetElement(1) == sizesOfDoubles[5]);
			CheckNear("Avx512F.ReciprocalSqrt14Scalar with upper elements, doubles, 4", 1.0 / Math.Sqrt(sizesOfDoubles[4]), twoDoubles.GetElement(0), twoDoubles.GetElement(1) == we[5]);
		}
		Check("Avx512F.RoundScaleScalar 09, floats, 1", With0(roundScaled09[1], From(ordinary, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 1, 4)), 0x09));
		Check("Avx512F.RoundScaleScalar 09 with upper elements, floats, 1", With0(roundScaled09[1], From(wg, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x09));
		Check("Avx512F.RoundScaleScalar 09, doubles, 1", With0(roundScaledDoubles09[1], From(ordinaryDoubles, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x09));
		Check("Avx512F.RoundScaleScalar 09 with upper elements, doubles, 1", With0(roundScaledDoubles09[1], From(we, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x09));
		Check("Avx512DQ.ReduceScalar 09, floats, 1", With0(reduced09[1], From(ordinary, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 1, 4)), 0x09));
		Check("Avx512DQ.ReduceScalar 09 with upper elements, floats, 1", With0(reduced09[1], From(wg, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x09));
		Check("Avx512DQ.ReduceScalar 09, doubles, 1", With0(reducedDoubles09[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x09));
		Check("Avx512DQ.ReduceScalar 09 with upper elements, doubles, 1", With0(reducedDoubles09[1], From(we, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x09));
		Check("Avx512F.RoundScaleScalar 09, floats, 4", With0(roundScaled09[4], From(ordinary, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 4, 4)), 0x09));
		Check("Avx512F.RoundScaleScalar 09 with upper elements, floats, 4", With0(roundScaled09[4], From(wg, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x09));
		Check("Avx512F.RoundScaleScalar 09, doubles, 4", With0(roundScaledDoubles09[4], From(ordinaryDoubles, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x09));
		Check("Avx512F.RoundScaleScalar 09 with upper elements, doubles, 4", With0(roundScaledDoubles09[4], From(we, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x09));
		Check("Avx512DQ.ReduceScalar 09, floats, 4", With0(reduced09[4], From(ordinary, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 4, 4)), 0x09));
		Check("Avx512DQ.ReduceScalar 09 with upper elements, floats, 4", With0(reduced09[4], From(wg, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x09));
		Check("Avx512DQ.ReduceScalar 09, doubles, 4", With0(reducedDoubles09[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x09));
		Check("Avx512DQ.ReduceScalar 09 with upper elements, doubles, 4", With0(reducedDoubles09[4], From(we, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x09));
	}

	private static void CheckAvx512Rounding7()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.RoundScaleScalar 1A, floats, 1", With0(roundScaled1A[1], From(ordinary, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 1, 4)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A with upper elements, floats, 1", With0(roundScaled1A[1], From(wg, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A, doubles, 1", With0(roundScaledDoubles1A[1], From(ordinaryDoubles, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A with upper elements, doubles, 1", With0(roundScaledDoubles1A[1], From(we, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A, floats, 1", With0(reduced1A[1], From(ordinary, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 1, 4)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A with upper elements, floats, 1", With0(reduced1A[1], From(wg, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A, doubles, 1", With0(reducedDoubles1A[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A with upper elements, doubles, 1", With0(reducedDoubles1A[1], From(we, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A, floats, 4", With0(roundScaled1A[4], From(ordinary, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 4, 4)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A with upper elements, floats, 4", With0(roundScaled1A[4], From(wg, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A, doubles, 4", With0(roundScaledDoubles1A[4], From(ordinaryDoubles, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x1A));
		Check("Avx512F.RoundScaleScalar 1A with upper elements, doubles, 4", With0(roundScaledDoubles1A[4], From(we, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A, floats, 4", With0(reduced1A[4], From(ordinary, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 4, 4)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A with upper elements, floats, 4", With0(reduced1A[4], From(wg, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A, doubles, 4", With0(reducedDoubles1A[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x1A));
		Check("Avx512DQ.ReduceScalar 1A with upper elements, doubles, 4", With0(reducedDoubles1A[4], From(we, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x1A));
		Check("Avx512F.RoundScaleScalar 28, floats, 1", With0(roundScaled28[1], From(ordinary, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 1, 4)), 0x28));
		Check("Avx512F.RoundScaleScalar 28 with upper elements, floats, 1", With0(roundScaled28[1], From(wg, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x28));
		Check("Avx512F.RoundScaleScalar 28, doubles, 1", With0(roundScaledDoubles28[1], From(ordinaryDoubles, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x28));
		Check("Avx512F.RoundScaleScalar 28 with upper elements, doubles, 1", With0(roundScaledDoubles28[1], From(we, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x28));
		Check("Avx512DQ.ReduceScalar 28, floats, 1", With0(reduced28[1], From(ordinary, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 1, 4)), 0x28));
		Check("Avx512DQ.ReduceScalar 28 with upper elements, floats, 1", With0(reduced28[1], From(wg, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x28));
		Check("Avx512DQ.ReduceScalar 28, doubles, 1", With0(reducedDoubles28[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x28));
		Check("Avx512DQ.ReduceScalar 28 with upper elements, doubles, 1", With0(reducedDoubles28[1], From(we, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x28));
		Check("Avx512F.RoundScaleScalar 28, floats, 4", With0(roundScaled28[4], From(ordinary, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 4, 4)), 0x28));
		Check("Avx512F.RoundScaleScalar 28 with upper elements, floats, 4", With0(roundScaled28[4], From(wg, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x28));
		Check("Avx512F.RoundScaleScalar 28, doubles, 4", With0(roundScaledDoubles28[4], From(ordinaryDoubles, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x28));
		Check("Avx512F.RoundScaleScalar 28 with upper elements, doubles, 4", With0(roundScaledDoubles28[4], From(we, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x28));
		Check("Avx512DQ.ReduceScalar 28, floats, 4", With0(reduced28[4], From(ordinary, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 4, 4)), 0x28));
		Check("Avx512DQ.ReduceScalar 28 with upper elements, floats, 4", With0(reduced28[4], From(wg, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x28));
		Check("Avx512DQ.ReduceScalar 28, doubles, 4", With0(reducedDoubles28[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x28));
		Check("Avx512DQ.ReduceScalar 28 with upper elements, doubles, 4", With0(reducedDoubles28[4], From(we, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x28));
		Check("Avx512F.RoundScaleScalar 0B, floats, 1", With0(roundScaled0B[1], From(ordinary, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 1, 4)), 0x0B));
		Check("Avx512F.RoundScaleScalar 0B with upper elements, floats, 1", With0(roundScaled0B[1], From(wg, 1, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x0B));
		Check("Avx512F.RoundScaleScalar 0B, doubles, 1", With0(roundScaledDoubles0B[1], From(ordinaryDoubles, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x0B));
		Check("Avx512F.RoundScaleScalar 0B with upper elements, doubles, 1", With0(roundScaledDoubles0B[1], From(we, 1, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B, floats, 1", With0(reduced0B[1], From(ordinary, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 1, 4)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B with upper elements, floats, 1", With0(reduced0B[1], From(wg, 1, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 1, 4)), Vector128.Create(From(ordinary, 1, 4)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B, doubles, 1", With0(reducedDoubles0B[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B with upper elements, doubles, 1", With0(reducedDoubles0B[1], From(we, 1, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 1, 2)), Vector128.Create(From(ordinaryDoubles, 1, 2)), 0x0B));
	}

	private static void CheckAvx512Rounding8()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.RoundScaleScalar 0B, floats, 4", With0(roundScaled0B[4], From(ordinary, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinary, 4, 4)), 0x0B));
		Check("Avx512F.RoundScaleScalar 0B with upper elements, floats, 4", With0(roundScaled0B[4], From(wg, 4, 4)), Avx512F.RoundScaleScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x0B));
		Check("Avx512F.RoundScaleScalar 0B, doubles, 4", With0(roundScaledDoubles0B[4], From(ordinaryDoubles, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x0B));
		Check("Avx512F.RoundScaleScalar 0B with upper elements, doubles, 4", With0(roundScaledDoubles0B[4], From(we, 4, 2)), Avx512F.RoundScaleScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B, floats, 4", With0(reduced0B[4], From(ordinary, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinary, 4, 4)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B with upper elements, floats, 4", With0(reduced0B[4], From(wg, 4, 4)), Avx512DQ.ReduceScalar(Vector128.Create(From(wg, 4, 4)), Vector128.Create(From(ordinary, 4, 4)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B, doubles, 4", With0(reducedDoubles0B[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x0B));
		Check("Avx512DQ.ReduceScalar 0B with upper elements, doubles, 4", With0(reducedDoubles0B[4], From(we, 4, 2)), Avx512DQ.ReduceScalar(Vector128.Create(From(we, 4, 2)), Vector128.Create(From(ordinaryDoubles, 4, 2)), 0x0B));
		Check("Avx512DQ.RangeScalar 4, floats, 1", With0(ranged4[1], From(ordinary, 1, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 1, 4)), Vector128.Create(From(wg, 1, 4)), 4));
		Check("Avx512DQ.RangeScalar 4, doubles, 1", With0(rangedDoubles4[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), Vector128.Create(From(we, 1, 2)), 4));
		Check("Avx512DQ.RangeScalar 4, floats, 4", With0(ranged4[4], From(ordinary, 4, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 4, 4)), Vector128.Create(From(wg, 4, 4)), 4));
		Check("Avx512DQ.RangeScalar 4, doubles, 4", With0(rangedDoubles4[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), Vector128.Create(From(we, 4, 2)), 4));
		Check("Avx512DQ.RangeScalar 5, floats, 1", With0(ranged5[1], From(ordinary, 1, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 1, 4)), Vector128.Create(From(wg, 1, 4)), 5));
		Check("Avx512DQ.RangeScalar 5, doubles, 1", With0(rangedDoubles5[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), Vector128.Create(From(we, 1, 2)), 5));
		Check("Avx512DQ.RangeScalar 5, floats, 4", With0(ranged5[4], From(ordinary, 4, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 4, 4)), Vector128.Create(From(wg, 4, 4)), 5));
		Check("Avx512DQ.RangeScalar 5, doubles, 4", With0(rangedDoubles5[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), Vector128.Create(From(we, 4, 2)), 5));
		Check("Avx512DQ.RangeScalar 6, floats, 1", With0(ranged6[1], From(ordinary, 1, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 1, 4)), Vector128.Create(From(wg, 1, 4)), 6));
		Check("Avx512DQ.RangeScalar 6, doubles, 1", With0(rangedDoubles6[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), Vector128.Create(From(we, 1, 2)), 6));
		Check("Avx512DQ.RangeScalar 6, floats, 4", With0(ranged6[4], From(ordinary, 4, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 4, 4)), Vector128.Create(From(wg, 4, 4)), 6));
		Check("Avx512DQ.RangeScalar 6, doubles, 4", With0(rangedDoubles6[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), Vector128.Create(From(we, 4, 2)), 6));
		Check("Avx512DQ.RangeScalar 11, floats, 1", With0(ranged11[1], From(ordinary, 1, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 1, 4)), Vector128.Create(From(wg, 1, 4)), 11));
		Check("Avx512DQ.RangeScalar 11, doubles, 1", With0(rangedDoubles11[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), Vector128.Create(From(we, 1, 2)), 11));
		Check("Avx512DQ.RangeScalar 11, floats, 4", With0(ranged11[4], From(ordinary, 4, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 4, 4)), Vector128.Create(From(wg, 4, 4)), 11));
		Check("Avx512DQ.RangeScalar 11, doubles, 4", With0(rangedDoubles11[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), Vector128.Create(From(we, 4, 2)), 11));
		Check("Avx512DQ.RangeScalar 14, floats, 1", With0(ranged14[1], From(ordinary, 1, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 1, 4)), Vector128.Create(From(wg, 1, 4)), 14));
		Check("Avx512DQ.RangeScalar 14, doubles, 1", With0(rangedDoubles14[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), Vector128.Create(From(we, 1, 2)), 14));
		Check("Avx512DQ.RangeScalar 14, floats, 4", With0(ranged14[4], From(ordinary, 4, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 4, 4)), Vector128.Create(From(wg, 4, 4)), 14));
		Check("Avx512DQ.RangeScalar 14, doubles, 4", With0(rangedDoubles14[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), Vector128.Create(From(we, 4, 2)), 14));
		Check("Avx512DQ.RangeScalar 1, floats, 1", With0(ranged1[1], From(ordinary, 1, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 1, 4)), Vector128.Create(From(wg, 1, 4)), 1));
		Check("Avx512DQ.RangeScalar 1, doubles, 1", With0(rangedDoubles1[1], From(ordinaryDoubles, 1, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 1, 2)), Vector128.Create(From(we, 1, 2)), 1));
		Check("Avx512DQ.RangeScalar 1, floats, 4", With0(ranged1[4], From(ordinary, 4, 4)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinary, 4, 4)), Vector128.Create(From(wg, 4, 4)), 1));
		Check("Avx512DQ.RangeScalar 1, doubles, 4", With0(rangedDoubles1[4], From(ordinaryDoubles, 4, 2)), Avx512DQ.RangeScalar(Vector128.Create(From(ordinaryDoubles, 4, 2)), Vector128.Create(From(we, 4, 2)), 1));
		Check("Avx512DQ.ClassifyScalar 01, floats, 0", With0(Classify(specialInts, 0x01)[0], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 0, 4)).AsSingle(), 0x01).AsInt32());
		Check("Avx512DQ.ClassifyScalar 01, floats, 1", With0(Classify(specialInts, 0x01)[1], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 1, 4)).AsSingle(), 0x01).AsInt32());
		Check("Avx512DQ.ClassifyScalar 01, floats, 2", With0(Classify(specialInts, 0x01)[2], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 2, 4)).AsSingle(), 0x01).AsInt32());
		Check("Avx512DQ.ClassifyScalar 01, floats, 5", With0(Classify(specialInts, 0x01)[5], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 5, 4)).AsSingle(), 0x01).AsInt32());
		Check("Avx512DQ.ClassifyScalar 01, floats, 7", With0(Classify(specialInts, 0x01)[7], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 7, 4)).AsSingle(), 0x01).AsInt32());
		Check("Avx512DQ.ClassifyScalar 01, doubles, 0", With0(Classify(specialLongs, 0x01)[0], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), 0x01).AsInt64());
		Check("Avx512DQ.ClassifyScalar 01, doubles, 1", With0(Classify(specialLongs, 0x01)[1], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), 0x01).AsInt64());
		Check("Avx512DQ.ClassifyScalar 01, doubles, 2", With0(Classify(specialLongs, 0x01)[2], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 2, 2)).AsDouble(), 0x01).AsInt64());
	}

	private static void CheckAvx512Rounding9()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512DQ.ClassifyScalar 01, doubles, 5", With0(Classify(specialLongs, 0x01)[5], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), 0x01).AsInt64());
		Check("Avx512DQ.ClassifyScalar 01, doubles, 6", With0(Classify(specialLongs, 0x01)[6], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 6, 2)).AsDouble(), 0x01).AsInt64());
		Check("Avx512DQ.ClassifyScalar 18, floats, 0", With0(Classify(specialInts, 0x18)[0], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 0, 4)).AsSingle(), 0x18).AsInt32());
		Check("Avx512DQ.ClassifyScalar 18, floats, 1", With0(Classify(specialInts, 0x18)[1], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 1, 4)).AsSingle(), 0x18).AsInt32());
		Check("Avx512DQ.ClassifyScalar 18, floats, 2", With0(Classify(specialInts, 0x18)[2], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 2, 4)).AsSingle(), 0x18).AsInt32());
		Check("Avx512DQ.ClassifyScalar 18, floats, 5", With0(Classify(specialInts, 0x18)[5], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 5, 4)).AsSingle(), 0x18).AsInt32());
		Check("Avx512DQ.ClassifyScalar 18, floats, 7", With0(Classify(specialInts, 0x18)[7], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 7, 4)).AsSingle(), 0x18).AsInt32());
		Check("Avx512DQ.ClassifyScalar 18, doubles, 0", With0(Classify(specialLongs, 0x18)[0], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), 0x18).AsInt64());
		Check("Avx512DQ.ClassifyScalar 18, doubles, 1", With0(Classify(specialLongs, 0x18)[1], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), 0x18).AsInt64());
		Check("Avx512DQ.ClassifyScalar 18, doubles, 2", With0(Classify(specialLongs, 0x18)[2], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 2, 2)).AsDouble(), 0x18).AsInt64());
		Check("Avx512DQ.ClassifyScalar 18, doubles, 5", With0(Classify(specialLongs, 0x18)[5], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), 0x18).AsInt64());
		Check("Avx512DQ.ClassifyScalar 18, doubles, 6", With0(Classify(specialLongs, 0x18)[6], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 6, 2)).AsDouble(), 0x18).AsInt64());
		Check("Avx512DQ.ClassifyScalar 26, floats, 0", With0(Classify(specialInts, 0x26)[0], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 0, 4)).AsSingle(), 0x26).AsInt32());
		Check("Avx512DQ.ClassifyScalar 26, floats, 1", With0(Classify(specialInts, 0x26)[1], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 1, 4)).AsSingle(), 0x26).AsInt32());
		Check("Avx512DQ.ClassifyScalar 26, floats, 2", With0(Classify(specialInts, 0x26)[2], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 2, 4)).AsSingle(), 0x26).AsInt32());
		Check("Avx512DQ.ClassifyScalar 26, floats, 5", With0(Classify(specialInts, 0x26)[5], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 5, 4)).AsSingle(), 0x26).AsInt32());
		Check("Avx512DQ.ClassifyScalar 26, floats, 7", With0(Classify(specialInts, 0x26)[7], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 7, 4)).AsSingle(), 0x26).AsInt32());
		Check("Avx512DQ.ClassifyScalar 26, doubles, 0", With0(Classify(specialLongs, 0x26)[0], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), 0x26).AsInt64());
		Check("Avx512DQ.ClassifyScalar 26, doubles, 1", With0(Classify(specialLongs, 0x26)[1], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), 0x26).AsInt64());
		Check("Avx512DQ.ClassifyScalar 26, doubles, 2", With0(Classify(specialLongs, 0x26)[2], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 2, 2)).AsDouble(), 0x26).AsInt64());
		Check("Avx512DQ.ClassifyScalar 26, doubles, 5", With0(Classify(specialLongs, 0x26)[5], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), 0x26).AsInt64());
		Check("Avx512DQ.ClassifyScalar 26, doubles, 6", With0(Classify(specialLongs, 0x26)[6], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 6, 2)).AsDouble(), 0x26).AsInt64());
		Check("Avx512DQ.ClassifyScalar C0, floats, 0", With0(Classify(specialInts, 0xC0)[0], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 0, 4)).AsSingle(), 0xC0).AsInt32());
		Check("Avx512DQ.ClassifyScalar C0, floats, 1", With0(Classify(specialInts, 0xC0)[1], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 1, 4)).AsSingle(), 0xC0).AsInt32());
		Check("Avx512DQ.ClassifyScalar C0, floats, 2", With0(Classify(specialInts, 0xC0)[2], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 2, 4)).AsSingle(), 0xC0).AsInt32());
		Check("Avx512DQ.ClassifyScalar C0, floats, 5", With0(Classify(specialInts, 0xC0)[5], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 5, 4)).AsSingle(), 0xC0).AsInt32());
		Check("Avx512DQ.ClassifyScalar C0, floats, 7", With0(Classify(specialInts, 0xC0)[7], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 7, 4)).AsSingle(), 0xC0).AsInt32());
		Check("Avx512DQ.ClassifyScalar C0, doubles, 0", With0(Classify(specialLongs, 0xC0)[0], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), 0xC0).AsInt64());
		Check("Avx512DQ.ClassifyScalar C0, doubles, 1", With0(Classify(specialLongs, 0xC0)[1], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), 0xC0).AsInt64());
		Check("Avx512DQ.ClassifyScalar C0, doubles, 2", With0(Classify(specialLongs, 0xC0)[2], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 2, 2)).AsDouble(), 0xC0).AsInt64());
		Check("Avx512DQ.ClassifyScalar C0, doubles, 5", With0(Classify(specialLongs, 0xC0)[5], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), 0xC0).AsInt64());
		Check("Avx512DQ.ClassifyScalar C0, doubles, 6", With0(Classify(specialLongs, 0xC0)[6], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 6, 2)).AsDouble(), 0xC0).AsInt64());
		Check("Avx512DQ.ClassifyScalar 5A, floats, 0", With0(Classify(specialInts, 0x5A)[0], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 0, 4)).AsSingle(), 0x5A).AsInt32());
		Check("Avx512DQ.ClassifyScalar 5A, floats, 1", With0(Classify(specialInts, 0x5A)[1], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 1, 4)).AsSingle(), 0x5A).AsInt32());
		Check("Avx512DQ.ClassifyScalar 5A, floats, 2", With0(Classify(specialInts, 0x5A)[2], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 2, 4)).AsSingle(), 0x5A).AsInt32());
		Check("Avx512DQ.ClassifyScalar 5A, floats, 5", With0(Classify(specialInts, 0x5A)[5], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 5, 4)).AsSingle(), 0x5A).AsInt32());
		Check("Avx512DQ.ClassifyScalar 5A, floats, 7", With0(Classify(specialInts, 0x5A)[7], new int[4]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialInts, 7, 4)).AsSingle(), 0x5A).AsInt32());
		Check("Avx512DQ.ClassifyScalar 5A, doubles, 0", With0(Classify(specialLongs, 0x5A)[0], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 0, 2)).AsDouble(), 0x5A).AsInt64());
		Check("Avx512DQ.ClassifyScalar 5A, doubles, 1", With0(Classify(specialLongs, 0x5A)[1], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 1, 2)).AsDouble(), 0x5A).AsInt64());
		Check("Avx512DQ.ClassifyScalar 5A, doubles, 2", With0(Classify(specialLongs, 0x5A)[2], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 2, 2)).AsDouble(), 0x5A).AsInt64());
	}

	private static void CheckAvx512Rounding10()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512DQ.ClassifyScalar 5A, doubles, 5", With0(Classify(specialLongs, 0x5A)[5], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 5, 2)).AsDouble(), 0x5A).AsInt64());
		Check("Avx512DQ.ClassifyScalar 5A, doubles, 6", With0(Classify(specialLongs, 0x5A)[6], new long[2]), Avx512DQ.ClassifyScalar(Vector128.Create(From(specialLongs, 6, 2)).AsDouble(), 0x5A).AsInt64());
		Check("Avx512F.ConvertToVector256Int32, ToEven", intsOfDoublesToEven, Avx512F.ConvertToVector256Int32(Vector512.Create(fractions), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector256UInt32, ToEven", unsignedOfDoublesToEven, Avx512F.ConvertToVector256UInt32(Vector512.Create(positives), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector512Int32, ToEven", intsOfFloatsToEven, Avx512F.ConvertToVector512Int32(Vector512.Create(fractionFloats), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector512UInt32, ToEven", unsignedOfFloatsToEven, Avx512F.ConvertToVector512UInt32(Vector512.Create(positiveFloats), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector256Single, ToEven", floatsOfDoublesToEven, Avx512F.ConvertToVector256Single(Vector512.Create(narrowed), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector512Single, ints, ToEven", floatsOfIntsToEven, Avx512F.ConvertToVector512Single(Vector512.Create(wi), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector512Single, unsigned ints, ToEven", floatsOfUnsignedToEven, Avx512F.ConvertToVector512Single(Vector512.Create(wu), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector512Int64, doubles, ToEven", longsOfDoublesToEven, Avx512DQ.ConvertToVector512Int64(Vector512.Create(longDoubles), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector512UInt64, doubles, ToEven", unsignedLongsOfDoublesToEven, Avx512DQ.ConvertToVector512UInt64(Vector512.Create(positiveLongDoubles), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector512Int64, floats, ToEven", longsOfFloatsToEven, Avx512DQ.ConvertToVector512Int64(Vector256.Create(longFloats), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector512UInt64, floats, ToEven", unsignedLongsOfFloatsToEven, Avx512DQ.ConvertToVector512UInt64(Vector256.Create(positiveLongFloats), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector256Single, longs, ToEven", floatsOfLongsToEven, Avx512DQ.ConvertToVector256Single(Vector512.Create(longs), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector256Single, unsigned longs, ToEven", floatsOfUnsignedLongsToEven, Avx512DQ.ConvertToVector256Single(Vector512.Create(unsignedLongs), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector512Double, longs, ToEven", doublesOfLongsToEven, Avx512DQ.ConvertToVector512Double(Vector512.Create(longs), FloatRoundingMode.ToEven));
		Check("Avx512DQ.ConvertToVector512Double, unsigned longs, ToEven", doublesOfUnsignedLongsToEven, Avx512DQ.ConvertToVector512Double(Vector512.Create(unsignedLongs), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, double, ToEven, 0", intsOfDoublesToEven[0], Avx512F.ConvertToInt32(Vector128.Create(fractions[0], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, double, ToEven, 0", unsignedOfDoublesToEven[0], Avx512F.ConvertToUInt32(Vector128.Create(positives[0], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, float, ToEven, 0", intsOfFloatsToEven[0], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, float, ToEven, 0", unsignedOfFloatsToEven[0], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToEven, 0", With0(floatsOfIntsToEven[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[0], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToEven, 0", With0(floatsOfUnsignedToEven[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[0], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToEven, 0", With0(floatsOfDoublesToEven[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[0], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, double, ToEven, 3", intsOfDoublesToEven[3], Avx512F.ConvertToInt32(Vector128.Create(fractions[3], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, double, ToEven, 3", unsignedOfDoublesToEven[3], Avx512F.ConvertToUInt32(Vector128.Create(positives[3], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, float, ToEven, 3", intsOfFloatsToEven[3], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, float, ToEven, 3", unsignedOfFloatsToEven[3], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToEven, 3", With0(floatsOfIntsToEven[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[3], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToEven, 3", With0(floatsOfUnsignedToEven[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[3], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToEven, 3", With0(floatsOfDoublesToEven[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[3], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, double, ToEven, 5", intsOfDoublesToEven[5], Avx512F.ConvertToInt32(Vector128.Create(fractions[5], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, double, ToEven, 5", unsignedOfDoublesToEven[5], Avx512F.ConvertToUInt32(Vector128.Create(positives[5], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, float, ToEven, 5", intsOfFloatsToEven[5], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, float, ToEven, 5", unsignedOfFloatsToEven[5], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToEven, 5", With0(floatsOfIntsToEven[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[5], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToEven, 5", With0(floatsOfUnsignedToEven[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[5], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToEven, 5", With0(floatsOfDoublesToEven[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[5], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToInt32, double, ToEven, 6", intsOfDoublesToEven[6], Avx512F.ConvertToInt32(Vector128.Create(fractions[6], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, double, ToEven, 6", unsignedOfDoublesToEven[6], Avx512F.ConvertToUInt32(Vector128.Create(positives[6], 9.0), FloatRoundingMode.ToEven));
	}

	private static void CheckAvx512Rounding11()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.ConvertToInt32, float, ToEven, 6", intsOfFloatsToEven[6], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToUInt32, float, ToEven, 6", unsignedOfFloatsToEven[6], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToEven, 6", With0(floatsOfIntsToEven[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[6], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToEven, 6", With0(floatsOfUnsignedToEven[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[6], FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToEven, 6", With0(floatsOfDoublesToEven[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[6], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.ConvertToVector256Int32, ToNegativeInfinity", intsOfDoublesToNegativeInfinity, Avx512F.ConvertToVector256Int32(Vector512.Create(fractions), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector256UInt32, ToNegativeInfinity", unsignedOfDoublesToNegativeInfinity, Avx512F.ConvertToVector256UInt32(Vector512.Create(positives), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector512Int32, ToNegativeInfinity", intsOfFloatsToNegativeInfinity, Avx512F.ConvertToVector512Int32(Vector512.Create(fractionFloats), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector512UInt32, ToNegativeInfinity", unsignedOfFloatsToNegativeInfinity, Avx512F.ConvertToVector512UInt32(Vector512.Create(positiveFloats), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector256Single, ToNegativeInfinity", floatsOfDoublesToNegativeInfinity, Avx512F.ConvertToVector256Single(Vector512.Create(narrowed), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector512Single, ints, ToNegativeInfinity", floatsOfIntsToNegativeInfinity, Avx512F.ConvertToVector512Single(Vector512.Create(wi), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector512Single, unsigned ints, ToNegativeInfinity", floatsOfUnsignedToNegativeInfinity, Avx512F.ConvertToVector512Single(Vector512.Create(wu), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector512Int64, doubles, ToNegativeInfinity", longsOfDoublesToNegativeInfinity, Avx512DQ.ConvertToVector512Int64(Vector512.Create(longDoubles), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector512UInt64, doubles, ToNegativeInfinity", unsignedLongsOfDoublesToNegativeInfinity, Avx512DQ.ConvertToVector512UInt64(Vector512.Create(positiveLongDoubles), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector512Int64, floats, ToNegativeInfinity", longsOfFloatsToNegativeInfinity, Avx512DQ.ConvertToVector512Int64(Vector256.Create(longFloats), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector512UInt64, floats, ToNegativeInfinity", unsignedLongsOfFloatsToNegativeInfinity, Avx512DQ.ConvertToVector512UInt64(Vector256.Create(positiveLongFloats), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector256Single, longs, ToNegativeInfinity", floatsOfLongsToNegativeInfinity, Avx512DQ.ConvertToVector256Single(Vector512.Create(longs), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector256Single, unsigned longs, ToNegativeInfinity", floatsOfUnsignedLongsToNegativeInfinity, Avx512DQ.ConvertToVector256Single(Vector512.Create(unsignedLongs), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector512Double, longs, ToNegativeInfinity", doublesOfLongsToNegativeInfinity, Avx512DQ.ConvertToVector512Double(Vector512.Create(longs), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512DQ.ConvertToVector512Double, unsigned longs, ToNegativeInfinity", doublesOfUnsignedLongsToNegativeInfinity, Avx512DQ.ConvertToVector512Double(Vector512.Create(unsignedLongs), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, double, ToNegativeInfinity, 0", intsOfDoublesToNegativeInfinity[0], Avx512F.ConvertToInt32(Vector128.Create(fractions[0], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToNegativeInfinity, 0", unsignedOfDoublesToNegativeInfinity[0], Avx512F.ConvertToUInt32(Vector128.Create(positives[0], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, float, ToNegativeInfinity, 0", intsOfFloatsToNegativeInfinity[0], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToNegativeInfinity, 0", unsignedOfFloatsToNegativeInfinity[0], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToNegativeInfinity, 0", With0(floatsOfIntsToNegativeInfinity[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[0], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToNegativeInfinity, 0", With0(floatsOfUnsignedToNegativeInfinity[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[0], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToNegativeInfinity, 0", With0(floatsOfDoublesToNegativeInfinity[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[0], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, double, ToNegativeInfinity, 3", intsOfDoublesToNegativeInfinity[3], Avx512F.ConvertToInt32(Vector128.Create(fractions[3], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToNegativeInfinity, 3", unsignedOfDoublesToNegativeInfinity[3], Avx512F.ConvertToUInt32(Vector128.Create(positives[3], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, float, ToNegativeInfinity, 3", intsOfFloatsToNegativeInfinity[3], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToNegativeInfinity, 3", unsignedOfFloatsToNegativeInfinity[3], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToNegativeInfinity, 3", With0(floatsOfIntsToNegativeInfinity[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[3], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToNegativeInfinity, 3", With0(floatsOfUnsignedToNegativeInfinity[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[3], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToNegativeInfinity, 3", With0(floatsOfDoublesToNegativeInfinity[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[3], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, double, ToNegativeInfinity, 5", intsOfDoublesToNegativeInfinity[5], Avx512F.ConvertToInt32(Vector128.Create(fractions[5], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToNegativeInfinity, 5", unsignedOfDoublesToNegativeInfinity[5], Avx512F.ConvertToUInt32(Vector128.Create(positives[5], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, float, ToNegativeInfinity, 5", intsOfFloatsToNegativeInfinity[5], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToNegativeInfinity, 5", unsignedOfFloatsToNegativeInfinity[5], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToNegativeInfinity, 5", With0(floatsOfIntsToNegativeInfinity[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[5], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToNegativeInfinity, 5", With0(floatsOfUnsignedToNegativeInfinity[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[5], FloatRoundingMode.ToNegativeInfinity));
	}

	private static void CheckAvx512Rounding12()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.ConvertScalarToVector128Single, double, ToNegativeInfinity, 5", With0(floatsOfDoublesToNegativeInfinity[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[5], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, double, ToNegativeInfinity, 6", intsOfDoublesToNegativeInfinity[6], Avx512F.ConvertToInt32(Vector128.Create(fractions[6], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToNegativeInfinity, 6", unsignedOfDoublesToNegativeInfinity[6], Avx512F.ConvertToUInt32(Vector128.Create(positives[6], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToInt32, float, ToNegativeInfinity, 6", intsOfFloatsToNegativeInfinity[6], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToNegativeInfinity, 6", unsignedOfFloatsToNegativeInfinity[6], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToNegativeInfinity, 6", With0(floatsOfIntsToNegativeInfinity[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[6], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToNegativeInfinity, 6", With0(floatsOfUnsignedToNegativeInfinity[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[6], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToNegativeInfinity, 6", With0(floatsOfDoublesToNegativeInfinity[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[6], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.ConvertToVector256Int32, ToPositiveInfinity", intsOfDoublesToPositiveInfinity, Avx512F.ConvertToVector256Int32(Vector512.Create(fractions), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector256UInt32, ToPositiveInfinity", unsignedOfDoublesToPositiveInfinity, Avx512F.ConvertToVector256UInt32(Vector512.Create(positives), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector512Int32, ToPositiveInfinity", intsOfFloatsToPositiveInfinity, Avx512F.ConvertToVector512Int32(Vector512.Create(fractionFloats), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector512UInt32, ToPositiveInfinity", unsignedOfFloatsToPositiveInfinity, Avx512F.ConvertToVector512UInt32(Vector512.Create(positiveFloats), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector256Single, ToPositiveInfinity", floatsOfDoublesToPositiveInfinity, Avx512F.ConvertToVector256Single(Vector512.Create(narrowed), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector512Single, ints, ToPositiveInfinity", floatsOfIntsToPositiveInfinity, Avx512F.ConvertToVector512Single(Vector512.Create(wi), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector512Single, unsigned ints, ToPositiveInfinity", floatsOfUnsignedToPositiveInfinity, Avx512F.ConvertToVector512Single(Vector512.Create(wu), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector512Int64, doubles, ToPositiveInfinity", longsOfDoublesToPositiveInfinity, Avx512DQ.ConvertToVector512Int64(Vector512.Create(longDoubles), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector512UInt64, doubles, ToPositiveInfinity", unsignedLongsOfDoublesToPositiveInfinity, Avx512DQ.ConvertToVector512UInt64(Vector512.Create(positiveLongDoubles), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector512Int64, floats, ToPositiveInfinity", longsOfFloatsToPositiveInfinity, Avx512DQ.ConvertToVector512Int64(Vector256.Create(longFloats), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector512UInt64, floats, ToPositiveInfinity", unsignedLongsOfFloatsToPositiveInfinity, Avx512DQ.ConvertToVector512UInt64(Vector256.Create(positiveLongFloats), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector256Single, longs, ToPositiveInfinity", floatsOfLongsToPositiveInfinity, Avx512DQ.ConvertToVector256Single(Vector512.Create(longs), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector256Single, unsigned longs, ToPositiveInfinity", floatsOfUnsignedLongsToPositiveInfinity, Avx512DQ.ConvertToVector256Single(Vector512.Create(unsignedLongs), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector512Double, longs, ToPositiveInfinity", doublesOfLongsToPositiveInfinity, Avx512DQ.ConvertToVector512Double(Vector512.Create(longs), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512DQ.ConvertToVector512Double, unsigned longs, ToPositiveInfinity", doublesOfUnsignedLongsToPositiveInfinity, Avx512DQ.ConvertToVector512Double(Vector512.Create(unsignedLongs), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, double, ToPositiveInfinity, 0", intsOfDoublesToPositiveInfinity[0], Avx512F.ConvertToInt32(Vector128.Create(fractions[0], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToPositiveInfinity, 0", unsignedOfDoublesToPositiveInfinity[0], Avx512F.ConvertToUInt32(Vector128.Create(positives[0], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, float, ToPositiveInfinity, 0", intsOfFloatsToPositiveInfinity[0], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToPositiveInfinity, 0", unsignedOfFloatsToPositiveInfinity[0], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToPositiveInfinity, 0", With0(floatsOfIntsToPositiveInfinity[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[0], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToPositiveInfinity, 0", With0(floatsOfUnsignedToPositiveInfinity[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[0], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToPositiveInfinity, 0", With0(floatsOfDoublesToPositiveInfinity[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[0], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, double, ToPositiveInfinity, 3", intsOfDoublesToPositiveInfinity[3], Avx512F.ConvertToInt32(Vector128.Create(fractions[3], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToPositiveInfinity, 3", unsignedOfDoublesToPositiveInfinity[3], Avx512F.ConvertToUInt32(Vector128.Create(positives[3], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, float, ToPositiveInfinity, 3", intsOfFloatsToPositiveInfinity[3], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToPositiveInfinity, 3", unsignedOfFloatsToPositiveInfinity[3], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToPositiveInfinity, 3", With0(floatsOfIntsToPositiveInfinity[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[3], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToPositiveInfinity, 3", With0(floatsOfUnsignedToPositiveInfinity[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[3], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToPositiveInfinity, 3", With0(floatsOfDoublesToPositiveInfinity[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[3], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, double, ToPositiveInfinity, 5", intsOfDoublesToPositiveInfinity[5], Avx512F.ConvertToInt32(Vector128.Create(fractions[5], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToPositiveInfinity, 5", unsignedOfDoublesToPositiveInfinity[5], Avx512F.ConvertToUInt32(Vector128.Create(positives[5], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, float, ToPositiveInfinity, 5", intsOfFloatsToPositiveInfinity[5], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
	}

	private static void CheckAvx512Rounding13()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.ConvertToUInt32, float, ToPositiveInfinity, 5", unsignedOfFloatsToPositiveInfinity[5], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToPositiveInfinity, 5", With0(floatsOfIntsToPositiveInfinity[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[5], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToPositiveInfinity, 5", With0(floatsOfUnsignedToPositiveInfinity[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[5], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToPositiveInfinity, 5", With0(floatsOfDoublesToPositiveInfinity[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[5], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, double, ToPositiveInfinity, 6", intsOfDoublesToPositiveInfinity[6], Avx512F.ConvertToInt32(Vector128.Create(fractions[6], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, double, ToPositiveInfinity, 6", unsignedOfDoublesToPositiveInfinity[6], Avx512F.ConvertToUInt32(Vector128.Create(positives[6], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToInt32, float, ToPositiveInfinity, 6", intsOfFloatsToPositiveInfinity[6], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToUInt32, float, ToPositiveInfinity, 6", unsignedOfFloatsToPositiveInfinity[6], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToPositiveInfinity, 6", With0(floatsOfIntsToPositiveInfinity[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[6], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToPositiveInfinity, 6", With0(floatsOfUnsignedToPositiveInfinity[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[6], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToPositiveInfinity, 6", With0(floatsOfDoublesToPositiveInfinity[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[6], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.ConvertToVector256Int32, ToZero", intsOfDoublesToZero, Avx512F.ConvertToVector256Int32(Vector512.Create(fractions), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector256UInt32, ToZero", unsignedOfDoublesToZero, Avx512F.ConvertToVector256UInt32(Vector512.Create(positives), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector512Int32, ToZero", intsOfFloatsToZero, Avx512F.ConvertToVector512Int32(Vector512.Create(fractionFloats), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector512UInt32, ToZero", unsignedOfFloatsToZero, Avx512F.ConvertToVector512UInt32(Vector512.Create(positiveFloats), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector256Single, ToZero", floatsOfDoublesToZero, Avx512F.ConvertToVector256Single(Vector512.Create(narrowed), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector512Single, ints, ToZero", floatsOfIntsToZero, Avx512F.ConvertToVector512Single(Vector512.Create(wi), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector512Single, unsigned ints, ToZero", floatsOfUnsignedToZero, Avx512F.ConvertToVector512Single(Vector512.Create(wu), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector512Int64, doubles, ToZero", longsOfDoublesToZero, Avx512DQ.ConvertToVector512Int64(Vector512.Create(longDoubles), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector512UInt64, doubles, ToZero", unsignedLongsOfDoublesToZero, Avx512DQ.ConvertToVector512UInt64(Vector512.Create(positiveLongDoubles), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector512Int64, floats, ToZero", longsOfFloatsToZero, Avx512DQ.ConvertToVector512Int64(Vector256.Create(longFloats), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector512UInt64, floats, ToZero", unsignedLongsOfFloatsToZero, Avx512DQ.ConvertToVector512UInt64(Vector256.Create(positiveLongFloats), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector256Single, longs, ToZero", floatsOfLongsToZero, Avx512DQ.ConvertToVector256Single(Vector512.Create(longs), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector256Single, unsigned longs, ToZero", floatsOfUnsignedLongsToZero, Avx512DQ.ConvertToVector256Single(Vector512.Create(unsignedLongs), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector512Double, longs, ToZero", doublesOfLongsToZero, Avx512DQ.ConvertToVector512Double(Vector512.Create(longs), FloatRoundingMode.ToZero));
		Check("Avx512DQ.ConvertToVector512Double, unsigned longs, ToZero", doublesOfUnsignedLongsToZero, Avx512DQ.ConvertToVector512Double(Vector512.Create(unsignedLongs), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, double, ToZero, 0", intsOfDoublesToZero[0], Avx512F.ConvertToInt32(Vector128.Create(fractions[0], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, double, ToZero, 0", unsignedOfDoublesToZero[0], Avx512F.ConvertToUInt32(Vector128.Create(positives[0], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, float, ToZero, 0", intsOfFloatsToZero[0], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, float, ToZero, 0", unsignedOfFloatsToZero[0], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToZero, 0", With0(floatsOfIntsToZero[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[0], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToZero, 0", With0(floatsOfUnsignedToZero[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[0], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToZero, 0", With0(floatsOfDoublesToZero[0], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[0], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, double, ToZero, 3", intsOfDoublesToZero[3], Avx512F.ConvertToInt32(Vector128.Create(fractions[3], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, double, ToZero, 3", unsignedOfDoublesToZero[3], Avx512F.ConvertToUInt32(Vector128.Create(positives[3], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, float, ToZero, 3", intsOfFloatsToZero[3], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, float, ToZero, 3", unsignedOfFloatsToZero[3], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToZero, 3", With0(floatsOfIntsToZero[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[3], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToZero, 3", With0(floatsOfUnsignedToZero[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[3], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToZero, 3", With0(floatsOfDoublesToZero[3], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[3], 9.0), FloatRoundingMode.ToZero));
	}

	private static void CheckAvx512Rounding14()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512F.ConvertToInt32, double, ToZero, 5", intsOfDoublesToZero[5], Avx512F.ConvertToInt32(Vector128.Create(fractions[5], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, double, ToZero, 5", unsignedOfDoublesToZero[5], Avx512F.ConvertToUInt32(Vector128.Create(positives[5], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, float, ToZero, 5", intsOfFloatsToZero[5], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, float, ToZero, 5", unsignedOfFloatsToZero[5], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToZero, 5", With0(floatsOfIntsToZero[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[5], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToZero, 5", With0(floatsOfUnsignedToZero[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[5], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToZero, 5", With0(floatsOfDoublesToZero[5], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[5], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, double, ToZero, 6", intsOfDoublesToZero[6], Avx512F.ConvertToInt32(Vector128.Create(fractions[6], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, double, ToZero, 6", unsignedOfDoublesToZero[6], Avx512F.ConvertToUInt32(Vector128.Create(positives[6], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToInt32, float, ToZero, 6", intsOfFloatsToZero[6], Avx512F.ConvertToInt32(Vector128.Create(fractionFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToUInt32, float, ToZero, 6", unsignedOfFloatsToZero[6], Avx512F.ConvertToUInt32(Vector128.Create(positiveFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, int, ToZero, 6", With0(floatsOfIntsToZero[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wi[6], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, uint, ToZero, 6", With0(floatsOfUnsignedToZero[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), wu[6], FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertScalarToVector128Single, double, ToZero, 6", With0(floatsOfDoublesToZero[6], From(wg, 0, 4)), Avx512F.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), Vector128.Create(narrowed[6], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.ConvertToVector128Int16, ulong, 512", Each(8, i => i < 8 ? (short)unsignedLongs[i] : (short)0), Avx512F.ConvertToVector128Int16(Vector512.Create(unsignedLongs)));
		Check("Avx512F.ConvertToVector128SByte, uint, 512", Each(16, i => i < 16 ? (sbyte)wu[i] : (sbyte)0), Avx512F.ConvertToVector128SByte(Vector512.Create(wu)));
		Check("Avx512F.ConvertToVector128SByte, ulong, 512", Each(16, i => i < 8 ? (sbyte)unsignedLongs[i] : (sbyte)0), Avx512F.ConvertToVector128SByte(Vector512.Create(unsignedLongs)));
		Check("Avx512F.ConvertToVector128UInt16, long, 512", Each(8, i => i < 8 ? (ushort)longs[i] : (ushort)0), Avx512F.ConvertToVector128UInt16(Vector512.Create(longs)));
		Check("Avx512F.VL.ConvertToVector128Int16, uint, 128", Each(8, i => i < 4 ? (short)wu[i] : (short)0), Avx512F.VL.ConvertToVector128Int16(Vector128.Create(First(wu, 4))));
		Check("Avx512F.VL.ConvertToVector128Int16, ulong, 128", Each(8, i => i < 2 ? (short)unsignedLongs[i] : (short)0), Avx512F.VL.ConvertToVector128Int16(Vector128.Create(First(unsignedLongs, 2))));
		Check("Avx512F.VL.ConvertToVector128Int32, ulong, 128", Each(4, i => i < 2 ? (int)unsignedLongs[i] : (int)0), Avx512F.VL.ConvertToVector128Int32(Vector128.Create(First(unsignedLongs, 2))));
		Check("Avx512F.VL.ConvertToVector128SByte, uint, 128", Each(16, i => i < 4 ? (sbyte)wu[i] : (sbyte)0), Avx512F.VL.ConvertToVector128SByte(Vector128.Create(First(wu, 4))));
		Check("Avx512F.VL.ConvertToVector128SByte, ulong, 128", Each(16, i => i < 2 ? (sbyte)unsignedLongs[i] : (sbyte)0), Avx512F.VL.ConvertToVector128SByte(Vector128.Create(First(unsignedLongs, 2))));
		Check("Avx512F.VL.ConvertToVector128UInt16, int, 128", Each(8, i => i < 4 ? (ushort)wi[i] : (ushort)0), Avx512F.VL.ConvertToVector128UInt16(Vector128.Create(First(wi, 4))));
		Check("Avx512F.VL.ConvertToVector128UInt16, long, 128", Each(8, i => i < 2 ? (ushort)longs[i] : (ushort)0), Avx512F.VL.ConvertToVector128UInt16(Vector128.Create(First(longs, 2))));
		Check("Avx512F.VL.ConvertToVector128UInt32, long, 128", Each(4, i => i < 2 ? (uint)longs[i] : (uint)0), Avx512F.VL.ConvertToVector128UInt32(Vector128.Create(First(longs, 2))));
		Check("Avx512BW.VL.ConvertToVector128SByte, ushort, 128", Each(16, i => i < 8 ? (sbyte)unsignedShorts[i] : (sbyte)0), Avx512BW.VL.ConvertToVector128SByte(Vector128.Create(First(unsignedShorts, 8))));
		Check("Avx512F.VL.ConvertToVector128Int16, uint, 256", Each(8, i => i < 8 ? (short)wu[i] : (short)0), Avx512F.VL.ConvertToVector128Int16(Vector256.Create(First(wu, 8))));
		Check("Avx512F.VL.ConvertToVector128Int16, ulong, 256", Each(8, i => i < 4 ? (short)unsignedLongs[i] : (short)0), Avx512F.VL.ConvertToVector128Int16(Vector256.Create(First(unsignedLongs, 4))));
		Check("Avx512F.VL.ConvertToVector128Int32, ulong, 256", Each(4, i => i < 4 ? (int)unsignedLongs[i] : (int)0), Avx512F.VL.ConvertToVector128Int32(Vector256.Create(First(unsignedLongs, 4))));
		Check("Avx512F.VL.ConvertToVector128SByte, uint, 256", Each(16, i => i < 8 ? (sbyte)wu[i] : (sbyte)0), Avx512F.VL.ConvertToVector128SByte(Vector256.Create(First(wu, 8))));
		Check("Avx512F.VL.ConvertToVector128SByte, ulong, 256", Each(16, i => i < 4 ? (sbyte)unsignedLongs[i] : (sbyte)0), Avx512F.VL.ConvertToVector128SByte(Vector256.Create(First(unsignedLongs, 4))));
		Check("Avx512F.VL.ConvertToVector128UInt16, int, 256", Each(8, i => i < 8 ? (ushort)wi[i] : (ushort)0), Avx512F.VL.ConvertToVector128UInt16(Vector256.Create(First(wi, 8))));
		Check("Avx512F.VL.ConvertToVector128UInt16, long, 256", Each(8, i => i < 4 ? (ushort)longs[i] : (ushort)0), Avx512F.VL.ConvertToVector128UInt16(Vector256.Create(First(longs, 4))));
		Check("Avx512F.VL.ConvertToVector128UInt32, long, 256", Each(4, i => i < 4 ? (uint)longs[i] : (uint)0), Avx512F.VL.ConvertToVector128UInt32(Vector256.Create(First(longs, 4))));
		Check("Avx512BW.VL.ConvertToVector128SByte, ushort, 256", Each(16, i => i < 16 ? (sbyte)unsignedShorts[i] : (sbyte)0), Avx512BW.VL.ConvertToVector128SByte(Vector256.Create(First(unsignedShorts, 16))));
		Check("Avx512DQ.VL.BroadcastPairScalarToVector128, ints", First(pairs, 4), Avx512DQ.VL.BroadcastPairScalarToVector128(Vector128.Create(First(wi, 4))));
		Check("Avx512DQ.VL.BroadcastPairScalarToVector128, unsigned ints", Each(4, i => wu[i % 2]), Avx512DQ.VL.BroadcastPairScalarToVector128(Vector128.Create(First(wu, 4))));
		Check("Avx512DQ.VL.BroadcastPairScalarToVector256, ints", pairs, Avx512DQ.VL.BroadcastPairScalarToVector256(Vector128.Create(First(wi, 4))));
		Check("Avx512DQ.VL.BroadcastPairScalarToVector256, unsigned ints", Each(8, i => wu[i % 2]), Avx512DQ.VL.BroadcastPairScalarToVector256(Vector128.Create(First(wu, 4))));
	}

	private static void CheckAvx512Rounding15()
	{
		if (!(Avx512F.IsSupported && Avx512F.VL.IsSupported && Avx512BW.VL.IsSupported && Avx512DQ.IsSupported && Avx512DQ.VL.IsSupported)) return;
		Check("Avx512DQ.VL.BroadcastPairScalarToVector256, floats", Each(8, i => wf[i % 2]), Avx512DQ.VL.BroadcastPairScalarToVector256(Vector128.Create(First(wf, 4))));
	}

	private static void CheckAvx512FusedToEven1()
	{
		if (!(Avx512F.IsSupported)) return;
		Check("Avx512F.FusedMultiplyAdd, floats, ToEven", fusedMultiplyAddToEven, Avx512F.FusedMultiplyAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAdd, doubles, ToEven", fusedMultiplyAddOfDoublesToEven, Avx512F.FusedMultiplyAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtract, floats, ToEven", fusedMultiplySubtractToEven, Avx512F.FusedMultiplySubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtract, doubles, ToEven", fusedMultiplySubtractOfDoublesToEven, Avx512F.FusedMultiplySubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddNegated, floats, ToEven", fusedMultiplyAddNegatedToEven, Avx512F.FusedMultiplyAddNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddNegated, doubles, ToEven", fusedMultiplyAddNegatedOfDoublesToEven, Avx512F.FusedMultiplyAddNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractNegated, floats, ToEven", fusedMultiplySubtractNegatedToEven, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractNegated, doubles, ToEven", fusedMultiplySubtractNegatedOfDoublesToEven, Avx512F.FusedMultiplySubtractNegated(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddSubtract, floats, ToEven", fusedMultiplyAddSubtractToEven, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddSubtract, doubles, ToEven", fusedMultiplyAddSubtractOfDoublesToEven, Avx512F.FusedMultiplyAddSubtract(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractAdd, floats, ToEven", fusedMultiplySubtractAddToEven, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(wf), Vector512.Create(wg), Vector512.Create(third), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractAdd, doubles, ToEven", fusedMultiplySubtractAddOfDoublesToEven, Avx512F.FusedMultiplySubtractAdd(Vector512.Create(doubleA), Vector512.Create(doubleB), Vector512.Create(doubleC), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddScalar, floats, ToEven", With0(fusedMultiplyAddToEven[3], From(wf, 3, 4)), Avx512F.FusedMultiplyAddScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddScalar, doubles, ToEven", With0(fusedMultiplyAddOfDoublesToEven[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplyAddScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractScalar, floats, ToEven", With0(fusedMultiplySubtractToEven[3], From(wf, 3, 4)), Avx512F.FusedMultiplySubtractScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractScalar, doubles, ToEven", With0(fusedMultiplySubtractOfDoublesToEven[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplySubtractScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddNegatedScalar, floats, ToEven", With0(fusedMultiplyAddNegatedToEven[3], From(wf, 3, 4)), Avx512F.FusedMultiplyAddNegatedScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplyAddNegatedScalar, doubles, ToEven", With0(fusedMultiplyAddNegatedOfDoublesToEven[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplyAddNegatedScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractNegatedScalar, floats, ToEven", With0(fusedMultiplySubtractNegatedToEven[3], From(wf, 3, 4)), Avx512F.FusedMultiplySubtractNegatedScalar(Vector128.Create(From(wf, 3, 4)), Vector128.Create(From(wg, 3, 4)), Vector128.Create(From(third, 3, 4)), FloatRoundingMode.ToEven));
		Check("Avx512F.FusedMultiplySubtractNegatedScalar, doubles, ToEven", With0(fusedMultiplySubtractNegatedOfDoublesToEven[3], From(doubleA, 3, 2)), Avx512F.FusedMultiplySubtractNegatedScalar(Vector128.Create(From(doubleA, 3, 2)), Vector128.Create(From(doubleB, 3, 2)), Vector128.Create(From(doubleC, 3, 2)), FloatRoundingMode.ToEven));
	}

	private static void CheckAvx512RoundingX641()
	{
		if (!(Avx512F.X64.IsSupported)) return;
		Check("Avx512F.X64.ConvertToInt64, double, ToEven, 0", longsOfDoublesToEven[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[0], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, double, ToEven, 0", (long)unsignedLongsOfDoublesToEven[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[0], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, float, ToEven, 0", longsOfFloatsToEven[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, float, ToEven, 0", (long)unsignedLongsOfFloatsToEven[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToEven, 0", With0(floatsOfLongsToEven[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[0], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToEven, 0", With0(floatsOfUnsignedLongsToEven[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[0], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToEven, 0", With0(doublesOfLongsToEven[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[0], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToEven, 0", With0(doublesOfUnsignedLongsToEven[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[0], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, double, ToEven, 3", longsOfDoublesToEven[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[3], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, double, ToEven, 3", (long)unsignedLongsOfDoublesToEven[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[3], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, float, ToEven, 3", longsOfFloatsToEven[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, float, ToEven, 3", (long)unsignedLongsOfFloatsToEven[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToEven, 3", With0(floatsOfLongsToEven[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[3], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToEven, 3", With0(floatsOfUnsignedLongsToEven[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[3], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToEven, 3", With0(doublesOfLongsToEven[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[3], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToEven, 3", With0(doublesOfUnsignedLongsToEven[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[3], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, double, ToEven, 5", longsOfDoublesToEven[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[5], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, double, ToEven, 5", (long)unsignedLongsOfDoublesToEven[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[5], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, float, ToEven, 5", longsOfFloatsToEven[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, float, ToEven, 5", (long)unsignedLongsOfFloatsToEven[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToEven, 5", With0(floatsOfLongsToEven[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[5], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToEven, 5", With0(floatsOfUnsignedLongsToEven[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[5], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToEven, 5", With0(doublesOfLongsToEven[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[5], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToEven, 5", With0(doublesOfUnsignedLongsToEven[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[5], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, double, ToEven, 6", longsOfDoublesToEven[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[6], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, double, ToEven, 6", (long)unsignedLongsOfDoublesToEven[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[6], 9.0), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, float, ToEven, 6", longsOfFloatsToEven[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToUInt64, float, ToEven, 6", (long)unsignedLongsOfFloatsToEven[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToEven, 6", With0(floatsOfLongsToEven[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[6], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToEven, 6", With0(floatsOfUnsignedLongsToEven[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[6], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToEven, 6", With0(doublesOfLongsToEven[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[6], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToEven, 6", With0(doublesOfUnsignedLongsToEven[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[6], FloatRoundingMode.ToEven));
		Check("Avx512F.X64.ConvertToInt64, double, ToNegativeInfinity, 0", longsOfDoublesToNegativeInfinity[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[0], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToNegativeInfinity, 0", (long)unsignedLongsOfDoublesToNegativeInfinity[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[0], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToNegativeInfinity, 0", longsOfFloatsToNegativeInfinity[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToNegativeInfinity, 0", (long)unsignedLongsOfFloatsToNegativeInfinity[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToNegativeInfinity, 0", With0(floatsOfLongsToNegativeInfinity[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[0], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToNegativeInfinity, 0", With0(floatsOfUnsignedLongsToNegativeInfinity[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[0], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToNegativeInfinity, 0", With0(doublesOfLongsToNegativeInfinity[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[0], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToNegativeInfinity, 0", With0(doublesOfUnsignedLongsToNegativeInfinity[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[0], FloatRoundingMode.ToNegativeInfinity));
	}

	private static void CheckAvx512RoundingX642()
	{
		if (!(Avx512F.X64.IsSupported)) return;
		Check("Avx512F.X64.ConvertToInt64, double, ToNegativeInfinity, 3", longsOfDoublesToNegativeInfinity[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[3], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToNegativeInfinity, 3", (long)unsignedLongsOfDoublesToNegativeInfinity[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[3], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToNegativeInfinity, 3", longsOfFloatsToNegativeInfinity[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToNegativeInfinity, 3", (long)unsignedLongsOfFloatsToNegativeInfinity[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToNegativeInfinity, 3", With0(floatsOfLongsToNegativeInfinity[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[3], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToNegativeInfinity, 3", With0(floatsOfUnsignedLongsToNegativeInfinity[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[3], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToNegativeInfinity, 3", With0(doublesOfLongsToNegativeInfinity[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[3], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToNegativeInfinity, 3", With0(doublesOfUnsignedLongsToNegativeInfinity[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[3], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, double, ToNegativeInfinity, 5", longsOfDoublesToNegativeInfinity[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[5], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToNegativeInfinity, 5", (long)unsignedLongsOfDoublesToNegativeInfinity[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[5], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToNegativeInfinity, 5", longsOfFloatsToNegativeInfinity[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToNegativeInfinity, 5", (long)unsignedLongsOfFloatsToNegativeInfinity[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToNegativeInfinity, 5", With0(floatsOfLongsToNegativeInfinity[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[5], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToNegativeInfinity, 5", With0(floatsOfUnsignedLongsToNegativeInfinity[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[5], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToNegativeInfinity, 5", With0(doublesOfLongsToNegativeInfinity[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[5], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToNegativeInfinity, 5", With0(doublesOfUnsignedLongsToNegativeInfinity[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[5], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, double, ToNegativeInfinity, 6", longsOfDoublesToNegativeInfinity[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[6], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToNegativeInfinity, 6", (long)unsignedLongsOfDoublesToNegativeInfinity[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[6], 9.0), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToNegativeInfinity, 6", longsOfFloatsToNegativeInfinity[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToNegativeInfinity, 6", (long)unsignedLongsOfFloatsToNegativeInfinity[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToNegativeInfinity, 6", With0(floatsOfLongsToNegativeInfinity[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[6], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToNegativeInfinity, 6", With0(floatsOfUnsignedLongsToNegativeInfinity[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[6], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToNegativeInfinity, 6", With0(doublesOfLongsToNegativeInfinity[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[6], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToNegativeInfinity, 6", With0(doublesOfUnsignedLongsToNegativeInfinity[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[6], FloatRoundingMode.ToNegativeInfinity));
		Check("Avx512F.X64.ConvertToInt64, double, ToPositiveInfinity, 0", longsOfDoublesToPositiveInfinity[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[0], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToPositiveInfinity, 0", (long)unsignedLongsOfDoublesToPositiveInfinity[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[0], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToPositiveInfinity, 0", longsOfFloatsToPositiveInfinity[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToPositiveInfinity, 0", (long)unsignedLongsOfFloatsToPositiveInfinity[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToPositiveInfinity, 0", With0(floatsOfLongsToPositiveInfinity[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[0], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToPositiveInfinity, 0", With0(floatsOfUnsignedLongsToPositiveInfinity[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[0], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToPositiveInfinity, 0", With0(doublesOfLongsToPositiveInfinity[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[0], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToPositiveInfinity, 0", With0(doublesOfUnsignedLongsToPositiveInfinity[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[0], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, double, ToPositiveInfinity, 3", longsOfDoublesToPositiveInfinity[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[3], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToPositiveInfinity, 3", (long)unsignedLongsOfDoublesToPositiveInfinity[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[3], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToPositiveInfinity, 3", longsOfFloatsToPositiveInfinity[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToPositiveInfinity, 3", (long)unsignedLongsOfFloatsToPositiveInfinity[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToPositiveInfinity, 3", With0(floatsOfLongsToPositiveInfinity[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[3], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToPositiveInfinity, 3", With0(floatsOfUnsignedLongsToPositiveInfinity[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[3], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToPositiveInfinity, 3", With0(doublesOfLongsToPositiveInfinity[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[3], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToPositiveInfinity, 3", With0(doublesOfUnsignedLongsToPositiveInfinity[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[3], FloatRoundingMode.ToPositiveInfinity));
	}

	private static void CheckAvx512RoundingX643()
	{
		if (!(Avx512F.X64.IsSupported)) return;
		Check("Avx512F.X64.ConvertToInt64, double, ToPositiveInfinity, 5", longsOfDoublesToPositiveInfinity[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[5], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToPositiveInfinity, 5", (long)unsignedLongsOfDoublesToPositiveInfinity[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[5], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToPositiveInfinity, 5", longsOfFloatsToPositiveInfinity[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToPositiveInfinity, 5", (long)unsignedLongsOfFloatsToPositiveInfinity[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToPositiveInfinity, 5", With0(floatsOfLongsToPositiveInfinity[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[5], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToPositiveInfinity, 5", With0(floatsOfUnsignedLongsToPositiveInfinity[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[5], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToPositiveInfinity, 5", With0(doublesOfLongsToPositiveInfinity[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[5], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToPositiveInfinity, 5", With0(doublesOfUnsignedLongsToPositiveInfinity[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[5], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, double, ToPositiveInfinity, 6", longsOfDoublesToPositiveInfinity[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[6], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, double, ToPositiveInfinity, 6", (long)unsignedLongsOfDoublesToPositiveInfinity[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[6], 9.0), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, float, ToPositiveInfinity, 6", longsOfFloatsToPositiveInfinity[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToUInt64, float, ToPositiveInfinity, 6", (long)unsignedLongsOfFloatsToPositiveInfinity[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToPositiveInfinity, 6", With0(floatsOfLongsToPositiveInfinity[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[6], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToPositiveInfinity, 6", With0(floatsOfUnsignedLongsToPositiveInfinity[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[6], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToPositiveInfinity, 6", With0(doublesOfLongsToPositiveInfinity[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[6], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToPositiveInfinity, 6", With0(doublesOfUnsignedLongsToPositiveInfinity[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[6], FloatRoundingMode.ToPositiveInfinity));
		Check("Avx512F.X64.ConvertToInt64, double, ToZero, 0", longsOfDoublesToZero[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[0], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, double, ToZero, 0", (long)unsignedLongsOfDoublesToZero[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[0], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToInt64, float, ToZero, 0", longsOfFloatsToZero[0], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, float, ToZero, 0", (long)unsignedLongsOfFloatsToZero[0], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[0], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToZero, 0", With0(floatsOfLongsToZero[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[0], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToZero, 0", With0(floatsOfUnsignedLongsToZero[0], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[0], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToZero, 0", With0(doublesOfLongsToZero[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[0], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToZero, 0", With0(doublesOfUnsignedLongsToZero[0], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[0], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToInt64, double, ToZero, 3", longsOfDoublesToZero[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[3], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, double, ToZero, 3", (long)unsignedLongsOfDoublesToZero[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[3], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToInt64, float, ToZero, 3", longsOfFloatsToZero[3], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, float, ToZero, 3", (long)unsignedLongsOfFloatsToZero[3], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[3], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToZero, 3", With0(floatsOfLongsToZero[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[3], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToZero, 3", With0(floatsOfUnsignedLongsToZero[3], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[3], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToZero, 3", With0(doublesOfLongsToZero[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[3], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToZero, 3", With0(doublesOfUnsignedLongsToZero[3], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[3], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToInt64, double, ToZero, 5", longsOfDoublesToZero[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[5], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, double, ToZero, 5", (long)unsignedLongsOfDoublesToZero[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[5], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToInt64, float, ToZero, 5", longsOfFloatsToZero[5], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, float, ToZero, 5", (long)unsignedLongsOfFloatsToZero[5], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[5], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToZero, 5", With0(floatsOfLongsToZero[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[5], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToZero, 5", With0(floatsOfUnsignedLongsToZero[5], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[5], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToZero, 5", With0(doublesOfLongsToZero[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[5], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToZero, 5", With0(doublesOfUnsignedLongsToZero[5], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[5], FloatRoundingMode.ToZero));
	}

	private static void CheckAvx512RoundingX644()
	{
		if (!(Avx512F.X64.IsSupported)) return;
		Check("Avx512F.X64.ConvertToInt64, double, ToZero, 6", longsOfDoublesToZero[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longDoubles[6], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, double, ToZero, 6", (long)unsignedLongsOfDoublesToZero[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongDoubles[6], 9.0), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToInt64, float, ToZero, 6", longsOfFloatsToZero[6], Avx512F.X64.ConvertToInt64(Vector128.Create(longFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertToUInt64, float, ToZero, 6", (long)unsignedLongsOfFloatsToZero[6], (long)Avx512F.X64.ConvertToUInt64(Vector128.Create(positiveLongFloats[6], 9f, 9f, 9f), FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, long, ToZero, 6", With0(floatsOfLongsToZero[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), longs[6], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Single, ulong, ToZero, 6", With0(floatsOfUnsignedLongsToZero[6], From(wg, 0, 4)), Avx512F.X64.ConvertScalarToVector128Single(Vector128.Create(From(wg, 0, 4)), unsignedLongs[6], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, long, ToZero, 6", With0(doublesOfLongsToZero[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), longs[6], FloatRoundingMode.ToZero));
		Check("Avx512F.X64.ConvertScalarToVector128Double, ulong, ToZero, 6", With0(doublesOfUnsignedLongsToZero[6], From(we, 0, 2)), Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(From(we, 0, 2)), unsignedLongs[6], FloatRoundingMode.ToZero));
	}
}
