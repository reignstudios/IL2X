using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// What <see cref="Vector2"/>, <see cref="Vector3"/>, <see cref="Vector4"/>, <see cref="Quaternion"/>,
	/// <see cref="Plane"/> and the matrices do with one element. (IL2X specific, not part of .NET.)
	///
	/// These types are plain scalar code: a handful of float operations per member that C compilers inline and
	/// vectorize themselves. .NET computes them with 128 bit vector instructions, and the code here is written
	/// to return the very bits .NET returns on a x64 CPU with FMA, in every SIMD level:
	///  - Sums are added in the order of the vector code: a dot product is (x*x + y*y) + (z*z + w*w), with zeros
	///    for the elements a type does not have.
	///  - Where .NET uses a fused multiply-add (MultiplyAddEstimate: Lerp, Reflect, Transform, ...) so does this
	///    code, see <see cref="MultiplyAddEstimate"/>.
	///
	/// The .NET these types follow is .NET 10 (Tests/Numerics compares all bits with it). .NET 11 computes a few
	/// members in another way, and their results differ there: among them DegreesToRadians, RadiansToDegrees and
	/// the product of Matrix3x2 (in the last bit), and Matrix4x4.Decompose of a matrix that scales an axis to 0.
	/// </summary>
	internal static class VectorElement
	{
		// ---- bits ----

		/// <summary>The element of a comparison result: all bits set (which is a NaN) or none.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Mask(bool condition)
		{
			int bits = condition ? -1 : 0;
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsAllBitsSet(float value) => BitConverter.SingleToInt32Bits(value) == -1;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float And(float left, float right)
		{
			int bits = BitConverter.SingleToInt32Bits(left) & BitConverter.SingleToInt32Bits(right);
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float AndNot(float left, float right)
		{
			int bits = BitConverter.SingleToInt32Bits(left) & ~BitConverter.SingleToInt32Bits(right);
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Or(float left, float right)
		{
			int bits = BitConverter.SingleToInt32Bits(left) | BitConverter.SingleToInt32Bits(right);
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Xor(float left, float right)
		{
			int bits = BitConverter.SingleToInt32Bits(left) ^ BitConverter.SingleToInt32Bits(right);
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Not(float value)
		{
			int bits = ~BitConverter.SingleToInt32Bits(value);
			return BitConverter.Int32BitsToSingle(bits);
		}

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Select(float condition, float left, float right)
		{
			int mask = BitConverter.SingleToInt32Bits(condition);
			int bits = (BitConverter.SingleToInt32Bits(left) & mask) | (BitConverter.SingleToInt32Bits(right) & ~mask);
			return BitConverter.Int32BitsToSingle(bits);
		}

		/// <summary>Shifts the bits of the element like the operators of int do: only the lowest 5 bits of the count are used.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float ShiftLeft(float value, int count)
		{
			int bits = BitConverter.SingleToInt32Bits(value) << (count & 31);
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float ShiftRightArithmetic(float value, int count)
		{
			int bits = BitConverter.SingleToInt32Bits(value) >> (count & 31);
			return BitConverter.Int32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float ShiftRightLogical(float value, int count)
		{
			uint bits = BitConverter.SingleToUInt32Bits(value) >> (count & 31);
			return BitConverter.UInt32BitsToSingle(bits);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Negate(float value)
		{
			uint bits = BitConverter.SingleToUInt32Bits(value) ^ 0x80000000u;
			return BitConverter.UInt32BitsToSingle(bits);
		}

		// ---- equality ----

		/// <summary>Equality of <see cref="object.Equals(object)"/>: unlike with the == operator a NaN is equal to a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Equals(float left, float right) => left == right || (float.IsNaN(left) && float.IsNaN(right));

		/// <summary>The hash code of float in .NET: the bits, with all NaNs and both zeros made the same.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int HashCode(float value)
		{
			int bits = BitConverter.SingleToInt32Bits(value);
			if (float.IsNaN(value) || value == 0f) bits &= 0x7F800000;
			return bits;
		}

		// ---- classification ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsNegative(float value) => BitConverter.SingleToInt32Bits(value) < 0;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsFinite(float value) => (BitConverter.SingleToUInt32Bits(value) & 0x7FFFFFFFu) < 0x7F800000u;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsInfinity(float value) => (BitConverter.SingleToUInt32Bits(value) & 0x7FFFFFFFu) == 0x7F800000u;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsNormal(float value) => ((BitConverter.SingleToUInt32Bits(value) & 0x7FFFFFFFu) - 0x00800000u) < 0x7F000000u;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsSubnormal(float value) => ((BitConverter.SingleToUInt32Bits(value) & 0x7FFFFFFFu) - 1u) < 0x007FFFFFu;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool IsInteger(float value) => IsFinite(value) && value == MathF.Truncate(value);

		public static bool IsEvenInteger(float value) => IsInteger(value) && MathF.Abs(value % 2f) == 0f;

		public static bool IsOddInteger(float value) => IsInteger(value) && MathF.Abs(value % 2f) == 1f;

		// ---- minimum and maximum ----

		/// <summary>'left &gt; right ? left : right', which is what the maximum instruction of x86 computes: right for NaN and for two zeros.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float MaxNative(float left, float right) => left > right ? left : right;

		/// <summary>'left &lt; right ? left : right', which is what the minimum instruction of x86 computes: right for NaN and for two zeros.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float MinNative(float left, float right) => left < right ? left : right;

		/// <summary>The IEEE 754 maximumNumber: the larger value, where a number wins over NaN and +0 over -0.</summary>
		public static float MaxNumber(float x, float y)
		{
			if (x != y) return float.IsNaN(y) ? x : (y < x ? x : y);
			return IsNegative(y) ? x : y;
		}

		/// <summary>The IEEE 754 minimumNumber: the smaller value, where a number wins over NaN and -0 over +0.</summary>
		public static float MinNumber(float x, float y)
		{
			if (x != y) return float.IsNaN(y) ? x : (x < y ? x : y);
			return IsNegative(x) ? x : y;
		}

		/// <summary>The IEEE 754 maximumMagnitudeNumber: the value with the larger magnitude, where a number wins over NaN.</summary>
		public static float MaxMagnitudeNumber(float x, float y)
		{
			float ax = MathF.Abs(x);
			float ay = MathF.Abs(y);
			if (ax > ay || float.IsNaN(ay)) return x;
			if (ax == ay) return IsNegative(x) ? y : x;
			return y;
		}

		/// <summary>The IEEE 754 minimumMagnitudeNumber: the value with the smaller magnitude, where a number wins over NaN.</summary>
		public static float MinMagnitudeNumber(float x, float y)
		{
			float ax = MathF.Abs(x);
			float ay = MathF.Abs(y);
			if (ax < ay || float.IsNaN(ay)) return x;
			if (ax == ay) return IsNegative(x) ? x : y;
			return y;
		}

		// ---- arithmetic ----

		/// <summary>
		/// (left * right) + addend the way .NET computes MultiplyAddEstimate on a CPU with FMA: fused, the product
		/// is not rounded. Members documented to use it (Lerp, Reflect, Transform, ...) therefore return the bits
		/// they return in .NET on such a CPU, in every SIMD level.
		///
		/// Deviation from .NET: on a CPU without FMA .NET rounds the product, which gives a result that can differ
		/// in the last bit; here the result does not depend on the CPU. SIMD levels without the instruction
		/// (all but x86-64-v3, x86-64-v4 and the ones for ARM) compute the fused result in double
		/// precision, see <see cref="MathF.FusedMultiplyAdd"/>: a product, a sum and a test of its bits.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float MultiplyAddEstimate(float left, float right, float addend) => MathF.FusedMultiplyAdd(left, right, addend);

		/// <summary>value1 + (value2 - value1) * amount, computed like .NET does: value1 * (1 - amount) + value2 * amount with the first product fused.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Lerp(float value1, float value2, float amount) => MathF.FusedMultiplyAdd(value1, 1.0f - amount, value2 * amount);

		/// <summary>The length of the hypotenuse: computed in double precision, where the squares are exact and do not overflow.</summary>
		public static float Hypot(float x, float y)
		{
			float ax = MathF.Abs(x);
			float ay = MathF.Abs(y);

			// an infinity wins over NaN
			if (ax == float.PositiveInfinity || ay == float.PositiveInfinity) return float.PositiveInfinity;
			if (float.IsNaN(ax) || float.IsNaN(ay)) return float.NaN;

			double dx = ax;
			double dy = ay;
			return (float)Math.Sqrt(dx * dx + dy * dy);
		}

		/// <summary>
		/// The length of the hypotenuse of doubles: Sqrt(x * x + y * y), with both numbers scaled by a power of two where a
		/// square would overflow or lose bits. .NET rounds more carefully, and its result can differ in the last bit.
		/// </summary>
		public static double Hypot(double x, double y)
		{
			double large = Math.Abs(x);
			double small = Math.Abs(y);

			// an infinity wins over NaN
			if (large == double.PositiveInfinity || small == double.PositiveInfinity) return double.PositiveInfinity;
			if (double.IsNaN(large) || double.IsNaN(small)) return double.NaN;
			if (large < small)
			{
				double swap = large;
				large = small;
				small = swap;
			}

			// the smaller number changes no bit of the result
			if (small <= large * 1.1102230246251565E-16) return large;

			// 2 to the power of 600 and of -600: multiplying with them rounds nothing, since the two numbers are less than 2 to the power of 53 apart
			if (large > 1E+150)
			{
				large *= 2.409919865102884E-181;
				small *= 2.409919865102884E-181;
				return Math.Sqrt(large * large + small * small) * 4.149515568880993E+180;
			}
			if (large < 1E-150)
			{
				large *= 4.149515568880993E+180;
				small *= 4.149515568880993E+180;
				return Math.Sqrt(large * large + small * small) * 2.409919865102884E-181;
			}
			return Math.Sqrt(large * large + small * small);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float DegreesToRadians(float degrees) => (degrees * MathF.PI) / 180.0f;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float RadiansToDegrees(float radians) => (radians * 180.0f) / MathF.PI;

		// ---- text ----

		/// <summary>
		/// Checks the format of the ToString(string) overloads. Deviation from .NET: CoreLib formats floats in one
		/// way, the shortest text that reads back as the same value, which is what the formats null, "", "G" and
		/// "R" produce in .NET. Other formats throw a NotSupportedException.
		/// </summary>
		public static void CheckFormat(string? format)
		{
			if (format == null || format.Length == 0) return;
			if (format.Length == 1)
			{
				char c = format[0];
				if (c == 'G' || c == 'g' || c == 'R' || c == 'r') return;
			}

			throw new NotSupportedException("Only the formats \"G\" and \"R\" are supported.");
		}
	}
}
