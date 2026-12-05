using System.Runtime.CompilerServices;
using IL2X;

namespace System
{
	public static class Math
	{
		public const double PI = 3.14159265358979323846;
		public const double E = 2.7182818284590452354;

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

		public static int Min(int val1, int val2) => val1 <= val2 ? val1 : val2;
		public static int Max(int val1, int val2) => val1 >= val2 ? val1 : val2;
		public static long Min(long val1, long val2) => val1 <= val2 ? val1 : val2;
		public static long Max(long val1, long val2) => val1 >= val2 ? val1 : val2;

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

		public static int Sign(int value) => value < 0 ? -1 : (value > 0 ? 1 : 0);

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
		public static unsafe double Round(double value, int digits)
		{
			if ((uint)digits > 15u) throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 15, inclusive.");

			long bits = *(long*)&value;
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

		// Floating point functions map straight onto the C standard library.

		[NativeExtern(NativeTarget.C, "fabs", Header = "<math.h>")]
		public static extern double Abs(double value);

		[NativeExtern(NativeTarget.C, "sqrt", Header = "<math.h>")]
		public static extern double Sqrt(double d);

		[NativeExtern(NativeTarget.C, "floor", Header = "<math.h>")]
		public static extern double Floor(double d);

		[NativeExtern(NativeTarget.C, "ceil", Header = "<math.h>")]
		public static extern double Ceiling(double a);

		[NativeExtern(NativeTarget.C, "sin", Header = "<math.h>")]
		public static extern double Sin(double a);

		[NativeExtern(NativeTarget.C, "cos", Header = "<math.h>")]
		public static extern double Cos(double d);

		[NativeExtern(NativeTarget.C, "tan", Header = "<math.h>")]
		public static extern double Tan(double a);

		[NativeExtern(NativeTarget.C, "atan2", Header = "<math.h>")]
		public static extern double Atan2(double y, double x);

		[NativeExtern(NativeTarget.C, "pow", Header = "<math.h>")]
		public static extern double Pow(double x, double y);

		[NativeExtern(NativeTarget.C, "exp", Header = "<math.h>")]
		public static extern double Exp(double d);

		[NativeExtern(NativeTarget.C, "log", Header = "<math.h>")]
		public static extern double Log(double d);
	}
}
