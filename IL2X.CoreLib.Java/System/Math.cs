using System.Numerics;
using System.Runtime.CompilerServices;
using IL2X;

namespace System
{
	/// <summary>How <see cref="Math.Round(double, MidpointRounding)"/> rounds; the first two only differ for values halfway between two results.</summary>
	public enum MidpointRounding
	{
		/// <summary>To the nearest result, halfway cases to the even one.</summary>
		ToEven = 0,
		/// <summary>To the nearest result, halfway cases away from zero.</summary>
		AwayFromZero = 1,
		/// <summary>Towards zero.</summary>
		ToZero = 2,
		/// <summary>Down.</summary>
		ToNegativeInfinity = 3,
		/// <summary>Up.</summary>
		ToPositiveInfinity = 4
	}

	/// <summary>
	/// Double precision and integer math.
	///
	/// Deviations from .NET:
	///  - There are no overloads for decimal, Int128 and UInt128, types CoreLib does not have.
	///  - The functions of the C library (Sin, Pow, Log, ...) return what the C library of the target returns. .NET
	///    calls the C library of its platform too, so the last bit of these can differ between platforms there as well.
	///  - Asinh, Acosh, Atanh, Log2 and Cbrt are not part of C89. Compilers that are not known to have them (see
	///    il2x_math.h) get them computed from C89 functions, which can differ from .NET in the last bits.
	///  - ReciprocalEstimate and ReciprocalSqrtEstimate are exact (1 / x and 1 / Sqrt(x)); .NET returns the
	///    approximation of the CPU instruction where there is one, which differs between CPUs.
	/// </summary>
	public static class Math
	{
		public const double PI = 3.14159265358979323846;
		public const double E = 2.7182818284590452354;
		public const double Tau = 6.283185307179586476925;

		public static decimal Abs(decimal value) => decimal.Abs(value);
		public static decimal Ceiling(decimal d) => decimal.Ceiling(d);
		public static decimal Floor(decimal d) => decimal.Floor(d);
		public static decimal Truncate(decimal d) => decimal.Truncate(d);
		public static decimal Round(decimal d) => decimal.Round(d, 0);
		public static decimal Round(decimal d, int decimals) => decimal.Round(d, decimals);
		public static decimal Round(decimal d, MidpointRounding mode) => decimal.Round(d, 0, mode);
		public static decimal Round(decimal d, int decimals, MidpointRounding mode) => decimal.Round(d, decimals, mode);
		public static decimal Max(decimal val1, decimal val2) => decimal.Max(val1, val2);
		public static decimal Min(decimal val1, decimal val2) => decimal.Min(val1, val2);
		public static int Sign(decimal value) => decimal.Sign(value);

		public static sbyte Abs(sbyte value)
		{
			if (value >= 0) return value;
			if (value == sbyte.MinValue) throw new OverflowException();
			return (sbyte)-value;
		}

		public static short Abs(short value)
		{
			if (value >= 0) return value;
			if (value == short.MinValue) throw new OverflowException();
			return (short)-value;
		}

		public static int Abs(int value)
		{
			if (value >= 0) return value;
			if (value == int.MinValue) throw new OverflowException();
			return -value;
		}

		public static long Abs(long value)
		{
			if (value >= 0) return value;
			if (value == long.MinValue) throw new OverflowException();
			return -value;
		}

		public static nint Abs(nint value)
		{
			if (value >= 0) return value;
			value = -value;
			if (value < 0) throw new OverflowException();
			return value;
		}

		public static sbyte Min(sbyte val1, sbyte val2) => val1 <= val2 ? val1 : val2;
		public static sbyte Max(sbyte val1, sbyte val2) => val1 >= val2 ? val1 : val2;
		public static byte Min(byte val1, byte val2) => val1 <= val2 ? val1 : val2;
		public static byte Max(byte val1, byte val2) => val1 >= val2 ? val1 : val2;
		public static short Min(short val1, short val2) => val1 <= val2 ? val1 : val2;
		public static short Max(short val1, short val2) => val1 >= val2 ? val1 : val2;
		public static ushort Min(ushort val1, ushort val2) => val1 <= val2 ? val1 : val2;
		public static ushort Max(ushort val1, ushort val2) => val1 >= val2 ? val1 : val2;
		public static int Min(int val1, int val2) => val1 <= val2 ? val1 : val2;
		public static int Max(int val1, int val2) => val1 >= val2 ? val1 : val2;
		public static uint Min(uint val1, uint val2) => val1 <= val2 ? val1 : val2;
		public static uint Max(uint val1, uint val2) => val1 >= val2 ? val1 : val2;
		public static long Min(long val1, long val2) => val1 <= val2 ? val1 : val2;
		public static long Max(long val1, long val2) => val1 >= val2 ? val1 : val2;
		public static ulong Min(ulong val1, ulong val2) => val1 <= val2 ? val1 : val2;
		public static ulong Max(ulong val1, ulong val2) => val1 >= val2 ? val1 : val2;
		public static nint Min(nint val1, nint val2) => val1 <= val2 ? val1 : val2;
		public static nint Max(nint val1, nint val2) => val1 >= val2 ? val1 : val2;
		public static nuint Min(nuint val1, nuint val2) => val1 <= val2 ? val1 : val2;
		public static nuint Max(nuint val1, nuint val2) => val1 >= val2 ? val1 : val2;

		// Floating point Min and Max are the IEEE 754 minimum and maximum, like in .NET:
		// NaN wins over everything else and -0 is smaller than +0.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Min(float val1, float val2)
		{
			if (val1 != val2) return float.IsNaN(val1) ? val1 : (val1 < val2 ? val1 : val2);
			return float.IsNegative(val1) ? val1 : val2;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Max(float val1, float val2)
		{
			if (val1 != val2) return float.IsNaN(val1) ? val1 : (val2 < val1 ? val1 : val2);
			return float.IsNegative(val2) ? val1 : val2;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static double Min(double val1, double val2)
		{
			if (val1 != val2) return double.IsNaN(val1) ? val1 : (val1 < val2 ? val1 : val2);
			return double.IsNegative(val1) ? val1 : val2;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static double Max(double val1, double val2)
		{
			if (val1 != val2) return double.IsNaN(val1) ? val1 : (val2 < val1 ? val1 : val2);
			return double.IsNegative(val2) ? val1 : val2;
		}

		public static float Abs(float value) => MathF.Abs(value);

		// Clamp behaves like in .NET: the limits are checked first, and a NaN value stays NaN.

		public static sbyte Clamp(sbyte value, sbyte min, sbyte max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static byte Clamp(byte value, byte min, byte max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static short Clamp(short value, short min, short max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static ushort Clamp(ushort value, ushort min, ushort max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static int Clamp(int value, int min, int max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static long Clamp(long value, long min, long max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static uint Clamp(uint value, uint min, uint max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static ulong Clamp(ulong value, ulong min, ulong max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static nint Clamp(nint value, nint min, nint max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static nuint Clamp(nuint value, nuint min, nuint max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static float Clamp(float value, float min, float max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		public static double Clamp(double value, double min, double max)
		{
			if (min > max) ThrowMinMax();
			return value < min ? min : (value > max ? max : value);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void ThrowMinMax() => throw new ArgumentException("'min' cannot be greater than 'max'.");

		public static int Sign(sbyte value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
		public static int Sign(short value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
		public static int Sign(int value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
		public static int Sign(long value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
		public static int Sign(nint value) => value < 0 ? -1 : (value > 0 ? 1 : 0);

		public static int Sign(float value)
		{
			if (value < 0) return -1;
			if (value > 0) return 1;
			if (value == 0) return 0;
			throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");
		}

		public static int Sign(double value)
		{
			if (value < 0) return -1;
			if (value > 0) return 1;
			if (value == 0) return 0;
			throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");
		}

		/// <summary>Rounds towards zero.</summary>
		public static double Truncate(double d) => d < 0 ? Ceiling(d) : Floor(d);

		/// <summary>Rounds to the nearest integer; values halfway between two integers go to the even one, like in .NET.</summary>
		public static double Round(double a)
		{
			// from 2^52 on every value is an integer (this also keeps NaN and the infinities as they are)
			if (!(Abs(a) < 4503599627370496.0)) return a;

			double result = Floor(a);
			double rest = a - result; // exact: both have the same exponent or the difference is tiny
			if (rest > 0.5 || (rest == 0.5 && result - 2.0 * Floor(result / 2.0) != 0.0)) result += 1.0;

			// values between -0.5 and 0 round to negative zero
			return result == 0.0 && double.IsNegative(a) ? -0.0 : result;
		}

		/// <summary>
		/// Rounds to a number of fractional digits (0 to 15), halfway cases to even.
		///
		/// The result is the double closest to the exactly rounded value, which is what .NET 11 returns. The
		/// versions before it multiply, round and divide in floating point and are off by one digit where the
		/// product is not exact: Round(4.555, 2) is 4.55 here and in .NET 11 (the double is slightly less than
		/// 4.555) and 4.56 before.
		///
		/// Deviation from .NET 11, which accepts more than 15 digits: they are rejected, as in the versions before it.
		/// </summary>
		public static double Round(double value, int digits)
		{
			if ((uint)digits > 15u) throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 15, inclusive.");

			long bits = BitConverter.DoubleToInt64Bits(value);
			int exponent = (int)(bits >> 52) & 0x7FF;
			ulong mantissa = (ulong)bits & 0xFFFFFFFFFFFFFUL;

			// from 2^52 on every value is an integer (this also keeps NaN and the infinities as they are)
			if (exponent >= 1023 + 52) return value;

			// the value is mantissa / 2^shift
			if (exponent == 0) exponent = 1;
			else mantissa |= 1UL << 52;
			int shift = 1075 - exponent;

			// powers of ten up to 10^15 fit both a long and a double
			ulong power10 = 1;
			for (int i = 0; i != digits; ++i) power10 *= 10;

			// mantissa * power10 with all of its (up to 103) bits
			ulong mantissaLow = (uint)mantissa;
			ulong mantissaHigh = mantissa >> 32;
			ulong powerLow = (uint)power10;
			ulong powerHigh = power10 >> 32;
			ulong lowLow = mantissaLow * powerLow;
			ulong middle = mantissaHigh * powerLow + (lowLow >> 32);
			ulong middleLow = mantissaLow * powerHigh + (uint)middle;
			ulong high = mantissaHigh * powerHigh + (middle >> 32) + (middleLow >> 32);
			ulong low = (middleLow << 32) | (uint)lowLow;

			// divided by 2^shift: the integer part, and how what is left compares to one half
			ulong integer;
			bool above;
			bool half;
			if (shift >= 128)
			{
				integer = 0;
				above = false;
				half = false;
			}
			else if (shift > 64)
			{
				int highShift = shift - 64;
				ulong rest = high & ((1UL << highShift) - 1);
				ulong halfRest = 1UL << (highShift - 1);
				integer = high >> highShift;
				above = rest > halfRest || (rest == halfRest && low != 0);
				half = rest == halfRest && low == 0;
			}
			else if (shift == 64)
			{
				integer = high;
				above = low > 1UL << 63;
				half = low == 1UL << 63;
			}
			else
			{
				// more than 64 bits before the point: a value that large is not changed by rounding
				if (high >> shift != 0) return value;

				ulong rest = low & ((1UL << shift) - 1);
				ulong halfRest = 1UL << (shift - 1);
				integer = (low >> shift) | (high << (64 - shift));
				above = rest > halfRest;
				half = rest == halfRest;
			}

			// the same holds from 2^53 on, where the fractional digits asked for are beyond what a double holds
			if (integer >= 1UL << 53) return value;
			if (above || (half && (integer & 1) != 0)) ++integer;

			// exact operands, so the division rounds once: to the double closest to the decimal number
			double result = (double)(long)integer / (double)(long)power10;
			return bits < 0 ? -result : result;
		}

		/// <summary>Rounds to an integer in the given way.</summary>
		public static double Round(double value, MidpointRounding mode)
		{
			switch (mode)
			{
				// the largest double below one half: adding it carries exactly the halfway cases over
				case MidpointRounding.AwayFromZero: return Truncate(value + CopySign(0.49999999999999994, value));
				case MidpointRounding.ToEven: return Round(value);
				case MidpointRounding.ToZero: return Truncate(value);
				case MidpointRounding.ToNegativeInfinity: return Floor(value);
				case MidpointRounding.ToPositiveInfinity: return Ceiling(value);
				default: throw new ArgumentException("The value of the enumeration is not valid.", "mode");
			}
		}

		/// <summary>
		/// Rounds to a number of fractional digits (0 to 15) in the given way. ToEven is <see cref="Round(double, int)"/>,
		/// which rounds the exact value like .NET 11 does. The other modes scale, round and scale back in floating
		/// point like .NET 10 and the versions before it do; .NET 11 rounds the exact value in these modes too, and
		/// differs where the scaled value is not exact: Round(2.345, 3, ToPositiveInfinity) is 2.345 here and 2.346
		/// there (the double is slightly more than 2.345).
		/// </summary>
		public static double Round(double value, int digits, MidpointRounding mode)
		{
			if ((uint)digits > 15u) throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 15, inclusive.");
			if (mode == MidpointRounding.ToEven) return Round(value, digits);

			if (Abs(value) < 1e16)
			{
				double power10 = 1.0;
				for (int i = 0; i != digits; ++i) power10 *= 10.0; // exact up to 10^15
				value = Round(value * power10, mode) / power10;
			}
			else if ((uint)mode > (uint)MidpointRounding.ToPositiveInfinity)
			{
				throw new ArgumentException("The value of the enumeration is not valid.", "mode");
			}

			return value;
		}

		// ---- bits of floating point numbers ----

		/// <summary>The magnitude of x with the sign of y.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static double CopySign(double x, double y)
		{
			ulong bits = (BitConverter.DoubleToUInt64Bits(x) & 0x7FFFFFFFFFFFFFFFUL) | (BitConverter.DoubleToUInt64Bits(y) & 0x8000000000000000UL);
			return BitConverter.UInt64BitsToDouble((ulong)bits);
		}

		/// <summary>The next smaller double.</summary>
		public static double BitDecrement(double x)
		{
			ulong bits = BitConverter.DoubleToUInt64Bits(x);
			if ((bits & 0x7FF0000000000000UL) == 0x7FF0000000000000UL)
			{
				// NaN and -Infinity stay what they are
				return bits == 0x7FF0000000000000UL ? double.MaxValue : x;
			}

			if (bits == 0) return -double.Epsilon;

			// the bits of a negative value grow with its magnitude
			if ((long)bits < 0) bits += 1;
			else bits -= 1;
			return BitConverter.UInt64BitsToDouble((ulong)bits);
		}

		/// <summary>The next larger double.</summary>
		public static double BitIncrement(double x)
		{
			ulong bits = BitConverter.DoubleToUInt64Bits(x);
			if ((bits & 0x7FF0000000000000UL) == 0x7FF0000000000000UL)
			{
				// NaN and +Infinity stay what they are
				return bits == 0xFFF0000000000000UL ? double.MinValue : x;
			}

			if (bits == 0x8000000000000000UL) return double.Epsilon;

			if ((long)bits < 0) bits -= 1;
			else bits += 1;
			return BitConverter.UInt64BitsToDouble((ulong)bits);
		}

		/// <summary>The exponent of x as an integer: int.MinValue for zero and int.MaxValue for NaN and the infinities.</summary>
		public static int ILogB(double x)
		{
			ulong bits = BitConverter.DoubleToUInt64Bits(x);
			int exponent = (int)(bits >> 52) & 0x7FF;
			if (exponent == 0x7FF) return int.MaxValue;
			if (exponent != 0) return exponent - 1023;

			ulong mantissa = bits & 0xFFFFFFFFFFFFFUL;
			if (mantissa == 0) return int.MinValue;
			return -1022 - (BitOperations.LeadingZeroCount(mantissa) - 11);
		}

		/// <summary>x * 2^n, rounded once.</summary>
		public static double ScaleB(double x, int n)
		{
			// the algorithm of .NET (which is scalbln of musl): 2^n is built from its exponent bits, and values of n
			// beyond the exponent range are brought into it in steps that do not round a subnormal result twice
			const double C1 = 8.98846567431158E+307; // 2^1023
			const double C2 = 2.2250738585072014E-308; // 2^-1022
			const double C3 = 9007199254740992.0; // 2^53

			double y = x;
			if (n > 1023)
			{
				y *= C1;
				n -= 1023;
				if (n > 1023)
				{
					y *= C1;
					n -= 1023;
					if (n > 1023) n = 1023;
				}
			}
			else if (n < -1022)
			{
				y *= C2 * C3;
				n += 1022 - 53;
				if (n < -1022)
				{
					y *= C2 * C3;
					n += 1022 - 53;
					if (n < -1022) n = -1022;
				}
			}

			long bits = (long)(0x3FF + n) << 52;
			return y * BitConverter.UInt64BitsToDouble((ulong)bits);
		}

		/// <summary>The input with the larger magnitude (IEEE 754 maximumMagnitude): NaN wins, and of +x and -x the positive one.</summary>
		public static double MaxMagnitude(double x, double y)
		{
			double ax = Abs(x);
			double ay = Abs(y);
			if (ax > ay || double.IsNaN(ax)) return x;
			if (ax == ay) return double.IsNegative(x) ? y : x;
			return y;
		}

		/// <summary>The input with the smaller magnitude (IEEE 754 minimumMagnitude): NaN wins, and of +x and -x the negative one.</summary>
		public static double MinMagnitude(double x, double y)
		{
			double ax = Abs(x);
			double ay = Abs(y);
			if (ax < ay || double.IsNaN(ax)) return x;
			if (ax == ay) return double.IsNegative(x) ? x : y;
			return y;
		}

		/// <summary>Deviation from .NET: the exact 1 / d and not the approximation of a CPU instruction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static double ReciprocalEstimate(double d) => 1.0 / d;

		/// <summary>Deviation from .NET: the exact 1 / Sqrt(d) and not the approximation of a CPU instruction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static double ReciprocalSqrtEstimate(double d) => 1.0 / Sqrt(d);

		/// <summary>The remainder of x / y where the quotient is rounded to the nearest integer (halfway cases to even), as IEEE 754 defines it.</summary>
		public static double IEEERemainder(double x, double y)
		{
			if (double.IsNaN(x)) return x;
			if (double.IsNaN(y)) return y;

			double regularMod = x % y;
			if (double.IsNaN(regularMod)) return double.NaN;
			if (regularMod == 0 && double.IsNegative(x)) return -0.0;

			double alternativeResult = regularMod - (Abs(y) * Sign(x));
			if (Abs(alternativeResult) == Abs(regularMod))
			{
				double divisionResult = x / y;
				double roundedResult = Round(divisionResult);
				return Abs(roundedResult) > Abs(divisionResult) ? alternativeResult : regularMod;
			}

			return Abs(alternativeResult) < Abs(regularMod) ? alternativeResult : regularMod;
		}

		/// <summary>The logarithm of a to the given base.</summary>
		public static double Log(double a, double newBase)
		{
			if (double.IsNaN(a)) return a;
			if (double.IsNaN(newBase)) return newBase;
			if (newBase == 1) return double.NaN;
			if (a != 1 && (newBase == 0 || double.IsPositiveInfinity(newBase))) return double.NaN;
			return Log(a) / Log(newBase);
		}

		/// <summary>The sine and the cosine of x.</summary>
		public static (double Sin, double Cos) SinCos(double x) => (Sin(x), Cos(x));

		// ---- fused multiply-add ----

		/// <summary>
		/// (x * y) + z with the product not rounded: the exact result is rounded once. This is the instruction of
		/// the CPU in SIMD levels that have one and computed with integers otherwise, with the same result.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static double FusedMultiplyAdd(double x, double y, double z)
		{
			return SoftwareFusedMultiplyAdd(x, y, z);
		}

		/// <summary>Splits a double for <see cref="SoftwareFusedMultiplyAdd"/>: the mantissa with its top bit at bit 53 and the exponent that goes with it.</summary>
		private static void FusedMultiplyAddNormalize(double value, out ulong mantissa, out int exponent, out bool negative)
		{
			ulong bits = BitConverter.DoubleToUInt64Bits(value);
			int e = (int)(bits >> 52);
			negative = (e & 0x800) != 0;
			e &= 0x7FF;
			if (e == 0)
			{
				// subnormal or zero: scale by 2^63 to make it normal
				double scaled = value * 9223372036854775808.0;
				bits = BitConverter.DoubleToUInt64Bits(scaled);
				e = (int)(bits >> 52) & 0x7FF;
				e = e != 0 ? e - 63 : 0x800;
			}

			bits &= (1UL << 52) - 1;
			bits |= 1UL << 52;
			mantissa = bits << 1;
			exponent = e - (0x3FF + 52 + 1);
		}

		/// <summary>
		/// The fused multiply-add without an instruction for it, after fma of musl libc (MIT license): the 106 bit
		/// product and the addend are added as integers and the sum is rounded once.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private static double SoftwareFusedMultiplyAdd(double x, double y, double z)
		{
			// the normalized exponent of NaN and the infinities; the one of zero is larger
			const int ZeroInfNaN = 0x7FF - 0x3FF - 52 - 1;

			FusedMultiplyAddNormalize(x, out ulong xMantissa, out int xExponent, out bool xNegative);
			FusedMultiplyAddNormalize(y, out ulong yMantissa, out int yExponent, out bool yNegative);
			FusedMultiplyAddNormalize(z, out ulong zMantissa, out int zExponent, out bool zNegative);

			if (xExponent >= ZeroInfNaN || yExponent >= ZeroInfNaN) return x * y + z;
			if (zExponent >= ZeroInfNaN)
			{
				// z is zero: the product is not (it has the sign of the result, also when it underflows to zero)
				if (zExponent > ZeroInfNaN) return x * y;
				return z;
			}

			// r = x * y: the top 20 or 21 bits of the high half and the last 2 bits of the low half are 0
			ulong resultHigh = BigMul(xMantissa, yMantissa, out ulong resultLow);
			ulong zHigh;
			ulong zLow;

			// align the exponents; bits that are shifted out are kept as one sticky bit
			int e = xExponent + yExponent;
			int d = zExponent - e;
			if (d > 0)
			{
				if (d < 64)
				{
					zLow = zMantissa << d;
					zHigh = zMantissa >> (64 - d);
				}
				else
				{
					zLow = 0;
					zHigh = zMantissa;
					e = zExponent - 64;
					d -= 64;
					if (d == 0)
					{
					}
					else if (d < 64)
					{
						resultLow = (resultHigh << (64 - d)) | (resultLow >> d) | ((resultLow << (64 - d)) != 0 ? 1UL : 0UL);
						resultHigh >>= d;
					}
					else
					{
						resultLow = 1;
						resultHigh = 0;
					}
				}
			}
			else
			{
				zHigh = 0;
				d = -d;
				if (d == 0) zLow = zMantissa;
				else if (d < 64) zLow = (zMantissa >> d) | ((zMantissa << (64 - d)) != 0 ? 1UL : 0UL);
				else zLow = 1;
			}

			// add
			bool negative = xNegative != yNegative;
			bool nonzero = true;
			if (negative == zNegative)
			{
				resultLow += zLow;
				resultHigh += zHigh + (resultLow < zLow ? 1UL : 0UL);
			}
			else
			{
				ulong t = resultLow;
				resultLow -= zLow;
				resultHigh = resultHigh - zHigh - (t < resultLow ? 1UL : 0UL);
				if ((resultHigh >> 63) != 0)
				{
					resultLow = 0UL - resultLow;
					resultHigh = 0UL - resultHigh - (resultLow != 0 ? 1UL : 0UL);
					negative = !negative;
				}

				nonzero = resultHigh != 0;
			}

			// the top 63 bits of the result, the last of them sticky
			if (nonzero)
			{
				e += 64;
				d = BitOperations.LeadingZeroCount(resultHigh) - 1; // more than 0
				resultHigh = (resultHigh << d) | (resultLow >> (64 - d)) | ((resultLow << d) != 0 ? 1UL : 0UL);
			}
			else if (resultLow != 0)
			{
				d = BitOperations.LeadingZeroCount(resultLow) - 1;
				if (d < 0) resultHigh = (resultLow >> 1) | (resultLow & 1);
				else resultHigh = resultLow << d;
			}
			else
			{
				// an exact zero: this gets its sign right
				return x * y + z;
			}

			e -= d;

			// to double: the magnitude is in [2^62, 2^63)
			long i = (long)resultHigh;
			if (negative) i = -i;
			double r = i;

			if (e < -1022 - 62)
			{
				// the result is subnormal before rounding
				if (e == -1022 - 63)
				{
					double c = 9223372036854775808.0;
					if (negative) c = -c;
					if (r == c) return negative ? -2.2250738585072014E-308 : 2.2250738585072014E-308; // rounded up to the smallest normal number

					// one bit is lost when scaled: add another top bit to only round once at the conversion
					if ((resultHigh << 53) != 0)
					{
						i = (long)((resultHigh >> 1) | (resultHigh & 1) | (1UL << 62));
						if (negative) i = -i;
						r = i;
						r = 2 * r - c; // remove the top bit
					}
				}
				else
				{
					// only round once when scaled
					i = (long)(((resultHigh >> 10) | ((resultHigh << 54) != 0 ? 1UL : 0UL)) << 10);
					if (negative) i = -i;
					r = i;
				}
			}

			return ScaleB(r, e);
		}

		// ---- wide multiplication and division ----

		/// <summary>The full 64 bit product.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static ulong BigMul(uint a, uint b) => (ulong)a * b;

		/// <summary>The full 64 bit product.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static long BigMul(int a, int b) => (long)a * b;

		/// <summary>The full 128 bit product: the high half is returned.</summary>
		public static ulong BigMul(ulong a, ulong b, out ulong low)
		{
			// the four 32 x 32 bit products (Hacker's Delight, chapter 8)
			uint al = (uint)a;
			uint ah = (uint)(a >> 32);
			uint bl = (uint)b;
			uint bh = (uint)(b >> 32);

			ulong mull = (ulong)al * bl;
			ulong t = (ulong)ah * bl + (mull >> 32);
			ulong tl = (ulong)al * bh + (uint)t;

			low = (tl << 32) | (uint)mull;
			return (ulong)ah * bh + (t >> 32) + (tl >> 32);
		}

		/// <summary>The full 128 bit product: the high half is returned.</summary>
		public static long BigMul(long a, long b, out long low)
		{
			ulong high = BigMul((ulong)a, (ulong)b, out ulong ulow);
			low = (long)ulow;
			return (long)high - ((a >> 63) & b) - ((b >> 63) & a);
		}

		public static int DivRem(int a, int b, out int result)
		{
			int div = a / b;
			result = a - (div * b);
			return div;
		}

		public static long DivRem(long a, long b, out long result)
		{
			long div = a / b;
			result = a - (div * b);
			return div;
		}

		public static (sbyte Quotient, sbyte Remainder) DivRem(sbyte left, sbyte right)
		{
			sbyte quotient = (sbyte)(left / right);
			return (quotient, (sbyte)(left - (quotient * right)));
		}

		public static (byte Quotient, byte Remainder) DivRem(byte left, byte right)
		{
			byte quotient = (byte)(left / right);
			return (quotient, (byte)(left - (quotient * right)));
		}

		public static (short Quotient, short Remainder) DivRem(short left, short right)
		{
			short quotient = (short)(left / right);
			return (quotient, (short)(left - (quotient * right)));
		}

		public static (ushort Quotient, ushort Remainder) DivRem(ushort left, ushort right)
		{
			ushort quotient = (ushort)(left / right);
			return (quotient, (ushort)(left - (quotient * right)));
		}

		public static (int Quotient, int Remainder) DivRem(int left, int right)
		{
			int quotient = left / right;
			return (quotient, left - (quotient * right));
		}

		public static (uint Quotient, uint Remainder) DivRem(uint left, uint right)
		{
			uint quotient = left / right;
			return (quotient, left - (quotient * right));
		}

		public static (long Quotient, long Remainder) DivRem(long left, long right)
		{
			long quotient = left / right;
			return (quotient, left - (quotient * right));
		}

		public static (ulong Quotient, ulong Remainder) DivRem(ulong left, ulong right)
		{
			ulong quotient = left / right;
			return (quotient, left - (quotient * right));
		}

		public static (nint Quotient, nint Remainder) DivRem(nint left, nint right)
		{
			nint quotient = left / right;
			return (quotient, left - (quotient * right));
		}

		public static (nuint Quotient, nuint Remainder) DivRem(nuint left, nuint right)
		{
			nuint quotient = left / right;
			return (quotient, left - (quotient * right));
		}

		// Floating point functions map straight onto the C standard library.

		[NativeExtern(NativeTarget.Java, "java/lang/Math.abs")]
		public static extern double Abs(double value);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.sqrt")]
		public static extern double Sqrt(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.floor")]
		public static extern double Floor(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/Math.ceil")]
		public static extern double Ceiling(double a);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.sin")]
		public static extern double Sin(double a);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.cos")]
		public static extern double Cos(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.tan")]
		public static extern double Tan(double a);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.atan2")]
		public static extern double Atan2(double y, double x);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.pow")]
		private static extern double JavaPow(double x, double y);

		public static double Pow(double x, double y)
		{
			// the two cases in which Java gives NaN and .NET (the pow of C) gives 1
			if (x == 1) return 1;
			if (x == -1 && double.IsInfinity(y)) return 1;
			return JavaPow(x, y);
		}

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.exp")]
		public static extern double Exp(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.log")]
		public static extern double Log(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.log10")]
		public static extern double Log10(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.acos")]
		public static extern double Acos(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.asin")]
		public static extern double Asin(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.atan")]
		public static extern double Atan(double d);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.sinh")]
		public static extern double Sinh(double value);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.cosh")]
		public static extern double Cosh(double value);

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.tanh")]
		public static extern double Tanh(double value);

		// These are not part of C89: il2x_math.h maps them to the C library where the compiler has them.

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.log1p")]
		private static extern double Log1P(double d);

		// Java has no inverse hyperbolic functions: the formulas with log1p, which keep the digits of a small argument
		public static double Asinh(double d)
		{
			if (double.IsNaN(d) || double.IsInfinity(d) || d == 0) return d;
			double x = Abs(d);
			double result = x > 1e150 ? Log(x) + 0.6931471805599453 : Log1P(x + x * x / (1 + Sqrt(x * x + 1)));
			return d < 0 ? -result : result;
		}

		public static double Acosh(double d)
		{
			if (!(d >= 1)) return double.NaN;
			if (d > 1e150) return Log(d) + 0.6931471805599453;
			double t = d - 1;
			return Log1P(t + Sqrt(2 * t + t * t));
		}

		public static double Atanh(double d)
		{
			if (double.IsNaN(d) || d == 0) return d;
			double x = Abs(d);
			if (x > 1) return double.NaN;
			double result = x == 1 ? double.PositiveInfinity : 0.5 * Log1P(2 * x / (1 - x));
			return d < 0 ? -result : result;
		}

		public static double Log2(double x)
		{
			if (!(x > 0) || double.IsInfinity(x)) return x == 0 ? double.NegativeInfinity : x > 0 ? x : double.NaN;

			// a power of two is exact
			long bits = BitConverter.DoubleToInt64Bits(x);
			int exponent = (int)(bits >> 52) & 0x7FF;
			if (exponent != 0 && (bits & 0xFFFFFFFFFFFFFL) == 0) return exponent - 1023;
			return Log(x) * 1.4426950408889634;
		}

		[NativeExtern(NativeTarget.Java, "java/lang/StrictMath.cbrt")]
		public static extern double Cbrt(double d);
	}
}
