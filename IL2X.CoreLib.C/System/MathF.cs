using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System
{
	/// <summary>
	/// Single precision math. Like in .NET the functions are the single precision functions of the C library
	/// (sinf, powf, ...), so programs produce the same values as on .NET with the same C library.
	///
	/// Deviations from .NET:
	///  - C89 does not have these functions. For compilers that are not known to provide them anyway (see
	///    il2x_math.h) the double precision function is used and its result rounded, which is exact for Abs, Sqrt,
	///    Floor and Ceiling and can differ in the last bit for the others.
	///  - ReciprocalEstimate and ReciprocalSqrtEstimate are exact (1 / x and 1 / Sqrt(x)); .NET returns the
	///    approximation of the CPU instruction where there is one, which differs between CPUs.
	/// </summary>
	public static class MathF
	{
		public const float PI = 3.14159265f;
		public const float E = 2.71828183f;
		public const float Tau = 6.283185307f;

		[NativeExtern(NativeTarget.C, "il2x_f32_abs", Header = "il2x_math.h")]
		public static extern float Abs(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_sqrt", Header = "il2x_math.h")]
		public static extern float Sqrt(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_floor", Header = "il2x_math.h")]
		public static extern float Floor(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_ceil", Header = "il2x_math.h")]
		public static extern float Ceiling(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_sin", Header = "il2x_math.h")]
		public static extern float Sin(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_cos", Header = "il2x_math.h")]
		public static extern float Cos(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_tan", Header = "il2x_math.h")]
		public static extern float Tan(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_asin", Header = "il2x_math.h")]
		public static extern float Asin(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_acos", Header = "il2x_math.h")]
		public static extern float Acos(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_atan", Header = "il2x_math.h")]
		public static extern float Atan(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_atan2", Header = "il2x_math.h")]
		public static extern float Atan2(float y, float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_sinh", Header = "il2x_math.h")]
		public static extern float Sinh(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_cosh", Header = "il2x_math.h")]
		public static extern float Cosh(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_tanh", Header = "il2x_math.h")]
		public static extern float Tanh(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_asinh", Header = "il2x_math.h")]
		public static extern float Asinh(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_acosh", Header = "il2x_math.h")]
		public static extern float Acosh(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_atanh", Header = "il2x_math.h")]
		public static extern float Atanh(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_pow", Header = "il2x_math.h")]
		public static extern float Pow(float x, float y);

		[NativeExtern(NativeTarget.C, "il2x_f32_exp", Header = "il2x_math.h")]
		public static extern float Exp(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_log", Header = "il2x_math.h")]
		public static extern float Log(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_log2", Header = "il2x_math.h")]
		public static extern float Log2(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_log10", Header = "il2x_math.h")]
		public static extern float Log10(float x);

		[NativeExtern(NativeTarget.C, "il2x_f32_cbrt", Header = "il2x_math.h")]
		public static extern float Cbrt(float x);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Min(float x, float y) => Math.Min(x, y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Max(float x, float y) => Math.Max(x, y);

		/// <summary>-1, 0 or 1 for the sign of x; throws an ArithmeticException for NaN.</summary>
		public static int Sign(float x) => Math.Sign(x);

		/// <summary>Rounds towards zero.</summary>
		public static float Truncate(float x) => x < 0 ? Ceiling(x) : Floor(x);

		/// <summary>Rounds to the nearest integer; values halfway between two integers go to the even one.</summary>
		public static float Round(float x) => (float)Math.Round((double)x);

		/// <summary>Rounds to an integer in the given way.</summary>
		public static float Round(float x, MidpointRounding mode)
		{
			switch (mode)
			{
				// the largest float below one half: adding it carries exactly the halfway cases over
				case MidpointRounding.AwayFromZero: return Truncate(x + CopySign(0.49999997f, x));
				case MidpointRounding.ToEven: return Round(x);
				case MidpointRounding.ToZero: return Truncate(x);
				case MidpointRounding.ToNegativeInfinity: return Floor(x);
				case MidpointRounding.ToPositiveInfinity: return Ceiling(x);
				default: throw new ArgumentException("The value of the enumeration is not valid.", "mode");
			}
		}

		/// <summary>
		/// Rounds to a number of fractional digits (0 to 6), halfway cases to even.
		///
		/// Like .NET 10 and the versions before it, this scales, rounds and scales back in floating point, which is
		/// off by one digit where the scaled value is not exact: Round(2.345f, 2) is 2.34. .NET 11 rounds the exact
		/// value (2.35), which is also what <see cref="Math.Round(double, int)"/> does.
		/// </summary>
		public static float Round(float x, int digits) => Round(x, digits, MidpointRounding.ToEven);

		/// <summary>
		/// Rounds to a number of fractional digits (0 to 6) in the given way. Like in .NET the value is scaled,
		/// rounded and scaled back in single precision, so the result is off by one digit where the scaled
		/// value is not exact.
		/// </summary>
		public static float Round(float x, int digits, MidpointRounding mode)
		{
			if ((uint)digits > 6u) throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 6, inclusive.");

			if (Abs(x) < 1e8f)
			{
				float power10 = 1f;
				for (int i = 0; i != digits; ++i) power10 *= 10f; // exact up to 10^6
				x = Round(x * power10, mode) / power10;
			}
			else if ((uint)mode > (uint)MidpointRounding.ToPositiveInfinity)
			{
				throw new ArgumentException("The value of the enumeration is not valid.", "mode");
			}

			return x;
		}

		// ---- bits of floating point numbers ----

		/// <summary>The magnitude of x with the sign of y.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static unsafe float CopySign(float x, float y)
		{
			uint bits = (*(uint*)&x & 0x7FFFFFFFu) | (*(uint*)&y & 0x80000000u);
			return *(float*)&bits;
		}

		/// <summary>The next smaller float.</summary>
		public static unsafe float BitDecrement(float x)
		{
			uint bits = *(uint*)&x;
			if ((bits & 0x7F800000u) == 0x7F800000u)
			{
				// NaN and -Infinity stay what they are
				return bits == 0x7F800000u ? float.MaxValue : x;
			}

			if (bits == 0) return -float.Epsilon;

			// the bits of a negative value grow with its magnitude
			if ((int)bits < 0) bits += 1;
			else bits -= 1;
			return *(float*)&bits;
		}

		/// <summary>The next larger float.</summary>
		public static unsafe float BitIncrement(float x)
		{
			uint bits = *(uint*)&x;
			if ((bits & 0x7F800000u) == 0x7F800000u)
			{
				// NaN and +Infinity stay what they are
				return bits == 0xFF800000u ? float.MinValue : x;
			}

			if (bits == 0x80000000u) return float.Epsilon;

			if ((int)bits < 0) bits -= 1;
			else bits += 1;
			return *(float*)&bits;
		}

		/// <summary>The exponent of x as an integer: int.MinValue for zero and int.MaxValue for NaN and the infinities.</summary>
		public static unsafe int ILogB(float x)
		{
			uint bits = *(uint*)&x;
			int exponent = (int)(bits >> 23) & 0xFF;
			if (exponent == 0xFF) return int.MaxValue;
			if (exponent != 0) return exponent - 127;

			uint mantissa = bits & 0x7FFFFFu;
			if (mantissa == 0) return int.MinValue;
			return -126 - (BitOperations.LeadingZeroCount(mantissa) - 8);
		}

		/// <summary>x * 2^n, rounded once.</summary>
		public static unsafe float ScaleB(float x, int n)
		{
			// the algorithm of .NET (which is scalblnf of musl): 2^n is built from its exponent bits, and values of n
			// beyond the exponent range are brought into it in steps that do not round a subnormal result twice
			const float C1 = 1.7014118E+38f; // 2^127
			const float C2 = 1.1754944E-38f; // 2^-126
			const float C3 = 16777216f; // 2^24

			float y = x;
			if (n > 127)
			{
				y *= C1;
				n -= 127;
				if (n > 127)
				{
					y *= C1;
					n -= 127;
					if (n > 127) n = 127;
				}
			}
			else if (n < -126)
			{
				y *= C2 * C3;
				n += 126 - 24;
				if (n < -126)
				{
					y *= C2 * C3;
					n += 126 - 24;
					if (n < -126) n = -126;
				}
			}

			int bits = (0x7F + n) << 23;
			return y * *(float*)&bits;
		}

		/// <summary>The input with the larger magnitude (IEEE 754 maximumMagnitude): NaN wins, and of +x and -x the positive one.</summary>
		public static float MaxMagnitude(float x, float y)
		{
			float ax = Abs(x);
			float ay = Abs(y);
			if (ax > ay || float.IsNaN(ax)) return x;
			if (ax == ay) return float.IsNegative(x) ? y : x;
			return y;
		}

		/// <summary>The input with the smaller magnitude (IEEE 754 minimumMagnitude): NaN wins, and of +x and -x the negative one.</summary>
		public static float MinMagnitude(float x, float y)
		{
			float ax = Abs(x);
			float ay = Abs(y);
			if (ax < ay || float.IsNaN(ax)) return x;
			if (ax == ay) return float.IsNegative(x) ? x : y;
			return y;
		}

		/// <summary>Deviation from .NET: the exact 1 / x and not the approximation of a CPU instruction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float ReciprocalEstimate(float x) => 1.0f / x;

		/// <summary>Deviation from .NET: the exact 1 / Sqrt(x) and not the approximation of a CPU instruction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float ReciprocalSqrtEstimate(float x) => 1.0f / Sqrt(x);

		/// <summary>The remainder of x / y where the quotient is rounded to the nearest integer (halfway cases to even), as IEEE 754 defines it.</summary>
		public static float IEEERemainder(float x, float y)
		{
			if (float.IsNaN(x)) return x;
			if (float.IsNaN(y)) return y;

			float regularMod = x % y;
			if (float.IsNaN(regularMod)) return float.NaN;
			if (regularMod == 0 && float.IsNegative(x)) return -0.0f;

			float alternativeResult = regularMod - (Abs(y) * Sign(x));
			if (Abs(alternativeResult) == Abs(regularMod))
			{
				float divisionResult = x / y;
				float roundedResult = Round(divisionResult);
				return Abs(roundedResult) > Abs(divisionResult) ? alternativeResult : regularMod;
			}

			return Abs(alternativeResult) < Abs(regularMod) ? alternativeResult : regularMod;
		}

		/// <summary>The logarithm of x to the base y.</summary>
		public static float Log(float x, float y)
		{
			if (float.IsNaN(x)) return x;
			if (float.IsNaN(y)) return y;
			if (y == 1) return float.NaN;
			if (x != 1 && (y == 0 || float.IsPositiveInfinity(y))) return float.NaN;
			return Log(x) / Log(y);
		}

		/// <summary>The sine and the cosine of x.</summary>
		public static (float Sin, float Cos) SinCos(float x) => (Sin(x), Cos(x));

		// ---- fused multiply-add ----

		/// <summary>
		/// (x * y) + z with the product not rounded: the exact result is rounded once. This is the instruction of
		/// the CPU in SIMD levels that have one and computed in double precision otherwise, with the same
		/// result.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float FusedMultiplyAdd(float x, float y, float z)
		{
			if (Fma.IsSupported) return Fma.MultiplyAddScalar(Vector128.CreateScalarUnsafe(x), Vector128.CreateScalarUnsafe(y), Vector128.CreateScalarUnsafe(z)).ToScalar();
			if (AdvSimd.IsSupported) return AdvSimd.FusedMultiplyAdd(Vector128.CreateScalarUnsafe(z), Vector128.CreateScalarUnsafe(x), Vector128.CreateScalarUnsafe(y)).ToScalar();
			return SoftwareFusedMultiplyAdd(x, y, z);
		}

		/// <summary>
		/// The fused multiply-add without an instruction for it. The product of two floats is exact in double
		/// precision; its sum with z is rounded to double precision, and then to single precision. Rounding twice
		/// only gives another result than rounding the exact sum once where the double is exactly in the middle
		/// between two floats, so everything else (almost every call) is done after one product, one sum and a
		/// test of the bits, see <see cref="SoftwareFusedMultiplyAddMiddle"/> for the rest.
		///
		/// This needs double arithmetic that rounds to double precision, which every target with SSE2 or a
		/// comparable FPU has; code for the x87 FPU computes with more bits and can be off in the last bit.
		///
		/// A call, not a copy, on the hosted targets: what looks like three lines is a lot of code there (the
		/// test of the bits of a double is 64 bit arithmetic in 32 bit pieces on asm.js), and the vector and
		/// matrix code calls it up to 48 times in one method.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining), InlineForSpeed]
		private static unsafe float SoftwareFusedMultiplyAdd(float x, float y, float z)
		{
			double product = (double)x * y;
			double sum = product + z;
			long bits = *(long*)&sum;

			// The middle between two floats has the bit below the 23 bits of a float set and the 28 bits below it
			// clear. Results below the smallest normal float (but not 0, which is exact) have fewer bits and their
			// middles elsewhere.
			if ((bits & 0x1FFFFFFF) == 0x10000000 || (ulong)((bits & long.MaxValue) - 1) < 0x380FFFFFFFFFFFFFul) return SoftwareFusedMultiplyAddMiddle(product, z, sum);
			return (float)sum;
		}

		/// <summary>
		/// The sum of the product and z rounded to single precision where it matters whether the sum in double
		/// precision was exact: the sum is rounded to odd (the last bit of the double is set when it is not exact),
		/// which makes the rounding to single precision round like the exact sum.
		/// </summary>
		private static unsafe float SoftwareFusedMultiplyAddMiddle(double product, double z, double sum)
		{
			// the rounding error of the sum (the two sum of Knuth); NaN where an operand is not finite
			double addendPart = sum - product;
			double error = (product - (sum - addendPart)) + (z - addendPart);
			if (error < 0 || error > 0)
			{
				long bits = *(long*)&sum;
				if ((bits & 1) == 0)
				{
					// the neighbour of the sum on the side of the exact value; its last bit is set
					bits += (error > 0) == (sum > 0) ? 1 : -1;
					sum = *(double*)&bits;
				}
			}

			return (float)sum;
		}
	}
}
