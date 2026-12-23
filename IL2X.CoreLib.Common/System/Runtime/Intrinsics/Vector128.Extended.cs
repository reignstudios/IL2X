using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
using IL2X;
using IL2X.Runtime;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// The methods of <see cref="Vector128"/> that are written with its other methods: what kind of number an element is,
	/// searching, the forms of minimum and maximum, saturating arithmetic, functions, sequences, and the methods that
	/// move elements or change their size. They use vector instructions where the methods they are written with do.
	///
	/// Up to the methods that move elements, this file is the same text as <c>Vector64.Extended.cs</c>, <c>Vector256.Extended.cs</c>, <c>Vector512.Extended.cs</c>
	/// with the name of the type replaced: a change to one of them is made in all four. The methods that move elements
	/// are written out here.
	///
	/// Deviations from .NET: the overloads for nint and nuint are missing, see <see cref="Vector128{T}"/>.
	/// </summary>
	public static unsafe partial class Vector128
	{
		// ---- what kind of number an element is ----

		/// <summary>The bits of a floating point number without its sign, as an integer: two of them compare like the magnitudes of the numbers.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector128<int> MagnitudeBits(Vector128<float> vector) => BitwiseAnd(vector.AsInt32(), Create(0x7FFFFFFF));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector128<long> MagnitudeBits(Vector128<double> vector) => BitwiseAnd(vector.AsInt64(), Create(0x7FFFFFFFFFFFFFFF));

		/// <summary>All bits set for the elements that are zero, which for a floating point number is +0 and -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsZero<T>(Vector128<T> vector) => Equals(vector, default);

		/// <summary>All bits set for the elements whose sign bit is clear. A NaN has a sign bit like every other number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsPositive<T>(Vector128<T> vector) => OnesComplement(IsNegative(vector));

		/// <summary>All bits set for the elements that are neither an infinity nor NaN. Every integer is finite.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsFinite<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return Vector128<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an infinity of either sign.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsInfinity<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsPositiveInfinity<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsNegativeInfinity<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(unchecked((int)0xFF800000))).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(unchecked((long)0xFFF0000000000000))).As<long, T>();
			return default;
		}

		/// <summary>All bits set for the floating point elements that are neither zero, subnormal, an infinity nor NaN, and for the integers that are not zero.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsNormal<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float))
			{
				Vector128<int> bits = MagnitudeBits(vector.AsSingle());
				return BitwiseAnd(GreaterThan(bits, Create(0x007FFFFF)), LessThan(bits, Create(0x7F800000))).As<int, T>();
			}
			if (typeof(T) == typeof(double))
			{
				Vector128<long> bits = MagnitudeBits(vector.AsDouble());
				return BitwiseAnd(GreaterThan(bits, Create(0x000FFFFFFFFFFFFF)), LessThan(bits, Create(0x7FF0000000000000))).As<long, T>();
			}
			return OnesComplement(IsZero(vector));
		}

		/// <summary>All bits set for the floating point elements that are smaller than the smallest normal number and not zero. No integer is subnormal.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsSubnormal<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float))
			{
				Vector128<int> bits = MagnitudeBits(vector.AsSingle());
				return BitwiseAnd(GreaterThan(bits, default), LessThan(bits, Create(0x00800000))).As<int, T>();
			}
			if (typeof(T) == typeof(double))
			{
				Vector128<long> bits = MagnitudeBits(vector.AsDouble());
				return BitwiseAnd(GreaterThan(bits, default), LessThan(bits, Create(0x0010000000000000))).As<long, T>();
			}
			return default;
		}

		/// <summary>All bits set for the elements that have no fraction; an infinity and NaN are no integers.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsInteger<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsSingle()).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsDouble()).As<double, T>()));
			return Vector128<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an even integer.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsEvenInteger<T>(Vector128<T> vector)
		{
			// half of an integer is computed without rounding, and it is an integer again exactly when the integer is even
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>()));
			return IsZero(BitwiseAnd(vector, Vector128<T>.One));
		}

		/// <summary>All bits set for the elements that are an odd integer.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> IsOddInteger<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>())));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>())));
			return OnesComplement(IsZero(BitwiseAnd(vector, Vector128<T>.One)));
		}

		// ---- searching ----

		/// <summary>All bits set for the elements that have all bits set. A floating point element with all bits set is a NaN, so its bits are compared and not its value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector128<T> IsAllBitsSet<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Vector128<int>.AllBitsSet).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Vector128<long>.AllBitsSet).As<long, T>();
			return Equals(vector, Vector128<T>.AllBitsSet);
		}

		/// <summary>The index of the first element of a comparison result that is set, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static int FirstSet<T>(Vector128<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.TrailingZeroCount(bits);
		}

		/// <summary>The index of the last element of a comparison result that is set, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static int LastSet<T>(Vector128<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.Log2(bits);
		}

		/// <summary>Every element equals the value. Like every comparison of floating point numbers, NaN equals nothing and -0 equals +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool All<T>(Vector128<T> vector, T value) => EqualsAll(vector, Create(value));

		/// <summary>Every element has all bits set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AllWhereAllBitsSet<T>(Vector128<T> vector) => AllSet(vector);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Any<T>(Vector128<T> vector, T value) => EqualsAny(vector, Create(value));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AnyWhereAllBitsSet<T>(Vector128<T> vector) => AnySet(IsAllBitsSet(vector));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool None<T>(Vector128<T> vector, T value) => !EqualsAny(vector, Create(value));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool NoneWhereAllBitsSet<T>(Vector128<T> vector) => !AnySet(IsAllBitsSet(vector));

		/// <summary>The number of elements that equal the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Count<T>(Vector128<T> vector, T value) => BitOperations.PopCount(Equals(vector, Create(value)).ExtractMostSignificantBits());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int CountWhereAllBitsSet<T>(Vector128<T> vector) => BitOperations.PopCount(IsAllBitsSet(vector).ExtractMostSignificantBits());

		/// <summary>The index of the first element that equals the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOf<T>(Vector128<T> vector, T value) => FirstSet(Equals(vector, Create(value)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOfWhereAllBitsSet<T>(Vector128<T> vector) => FirstSet(IsAllBitsSet(vector));

		/// <summary>The index of the last element that equals the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOf<T>(Vector128<T> vector, T value) => LastSet(Equals(vector, Create(value)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOfWhereAllBitsSet<T>(Vector128<T> vector) => LastSet(IsAllBitsSet(vector));

		// ---- minimum and maximum, the other forms ----

		/// <summary>The larger elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 maximumNumber).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MaxNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(right, left), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(right))), left, right);
			return Max(left, right);
		}

		/// <summary>The smaller elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 minimumNumber).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MinNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(left, right), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(left))), left, right);
			return Min(left, right);
		}

		/// <summary>All bits set where the magnitude of left is the larger one. The smallest number of a signed integer type has the largest magnitude of all.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector128<T> GreaterMagnitude<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(sbyte)) return GreaterThan(Abs(left).AsByte(), Abs(right).AsByte()).As<byte, T>();
			if (typeof(T) == typeof(short)) return GreaterThan(Abs(left).AsUInt16(), Abs(right).AsUInt16()).As<ushort, T>();
			if (typeof(T) == typeof(int)) return GreaterThan(Abs(left).AsUInt32(), Abs(right).AsUInt32()).As<uint, T>();
			if (typeof(T) == typeof(long)) return GreaterThan(Abs(left).AsUInt64(), Abs(right).AsUInt64()).As<ulong, T>();
			return GreaterThan(Abs(left), Abs(right));
		}

		/// <summary>The elements with the larger magnitude; of two with the same magnitude the positive one. A NaN in either operand is the result.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MaxMagnitude<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the larger magnitude, where a NaN counts as a missing number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MaxMagnitudeNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude; of two with the same magnitude the negative one. A NaN in either operand is the result.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MinMagnitude<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude, where a NaN counts as a missing number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> MinMagnitudeNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>
		/// The value held between min and max with <see cref="MinNative{T}(Vector128{T}, Vector128{T})"/> and
		/// <see cref="MaxNative{T}(Vector128{T}, Vector128{T})"/>: a NaN becomes min. Deviation from .NET, where the result for
		/// NaN and for zeros of different sign depends on the CPU.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ClampNative<T>(Vector128<T> value, Vector128<T> min, Vector128<T> max) => MinNative(MaxNative(value, min), max);

		// ---- arithmetic ----

		/// <summary>The sums; where the sum of two integers does not fit the element type, the result is the largest or the smallest number of the type. Floating point numbers are added as always.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> AddSaturate<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Add(left, right);
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Sse2.AddSaturate(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return Sse2.AddSaturate(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return Sse2.AddSaturate(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return Sse2.AddSaturate(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return AdvSimd.AddSaturate(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.AddSaturate(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.AddSaturate(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.AddSaturate(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.AddSaturate(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.AddSaturate(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return AdvSimd.AddSaturate(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return AdvSimd.AddSaturate(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> sum = Add(left, right);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return BitwiseOr(sum, LessThan(sum, left));

			// the sum is wrong where both operands have the sign the sum does not have; the result there is the limit on the side of the operands
			Vector128<T> wrong = IsNegative(BitwiseAnd(Xor(left, sum), Xor(right, sum)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector128<T>.AllBitsSet, 1)), sum);
		}

		/// <summary>The differences; where the difference of two integers does not fit the element type, the result is the largest or the smallest number of the type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> SubtractSaturate<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Subtract(left, right);
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Sse2.SubtractSaturate(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return Sse2.SubtractSaturate(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return Sse2.SubtractSaturate(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return Sse2.SubtractSaturate(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
			}
			if (AdvSimd.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return AdvSimd.SubtractSaturate(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return AdvSimd.SubtractSaturate(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return AdvSimd.SubtractSaturate(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return AdvSimd.SubtractSaturate(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int)) return AdvSimd.SubtractSaturate(left.AsInt32(), right.AsInt32()).As<int, T>();
				if (typeof(T) == typeof(uint)) return AdvSimd.SubtractSaturate(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long)) return AdvSimd.SubtractSaturate(left.AsInt64(), right.AsInt64()).As<long, T>();
				if (typeof(T) == typeof(ulong)) return AdvSimd.SubtractSaturate(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Subtract(left, Min(left, right));

			// the difference is wrong where the operands have different signs and the difference has not the sign of left
			Vector128<T> difference = Subtract(left, right);
			Vector128<T> wrong = IsNegative(BitwiseAnd(Xor(left, right), Xor(left, difference)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector128<T>.AllBitsSet, 1)), difference);
		}

		/// <summary>
		/// The value with the sign of the other operand. For integers the value is negated where the signs differ, without a
		/// check: the smallest number of the type stays what it is, as in .NET.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CopySign<T>(Vector128<T> value, Vector128<T> sign)
		{
			if (typeof(T) == typeof(float)) return ConditionalSelect(Create(-0.0f).As<float, T>(), sign, value);
			if (typeof(T) == typeof(double)) return ConditionalSelect(Create(-0.0).As<double, T>(), sign, value);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			return ConditionalSelect(IsNegative(Xor(value, sign)), Negate(value), value);
		}

		/// <summary>(left * right) + addend with one rounding, of the sum: the product is not rounded.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> FusedMultiplyAdd(Vector128<float> left, Vector128<float> right, Vector128<float> addend)
		{
			if (Fma.IsSupported) return Fma.MultiplyAdd(left, right, addend);
			if (AdvSimd.IsSupported) return AdvSimd.FusedMultiplyAdd(addend, left, right);
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.FusedMultiplyAdd(((float*)&left)[i], ((float*)&right)[i], ((float*)&addend)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> FusedMultiplyAdd(Vector128<double> left, Vector128<double> right, Vector128<double> addend)
		{
			if (Fma.IsSupported) return Fma.MultiplyAdd(left, right, addend);
			if (AdvSimd.Arm64.IsSupported) return AdvSimd.Arm64.FusedMultiplyAdd(addend, left, right);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.FusedMultiplyAdd(((double*)&left)[i], ((double*)&right)[i], ((double*)&addend)[i]);
			return result;
		}

		/// <summary>
		/// (left * right) + addend, always fused. Deviation from .NET, where the product is rounded on a CPU without
		/// the instruction: here the result does not depend on the CPU, see <see cref="VectorElement.MultiplyAddEstimate"/>.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> MultiplyAddEstimate(Vector128<float> left, Vector128<float> right, Vector128<float> addend) => FusedMultiplyAdd(left, right, addend);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> MultiplyAddEstimate(Vector128<double> left, Vector128<double> right, Vector128<double> addend) => FusedMultiplyAdd(left, right, addend);

		/// <summary>x * (1 - amount) + y * amount, with the first product fused like .NET computes it on a CPU with the instruction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Lerp(Vector128<float> x, Vector128<float> y, Vector128<float> amount) => FusedMultiplyAdd(x, Subtract(Vector128<float>.One, amount), Multiply(y, amount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> Lerp(Vector128<double> x, Vector128<double> y, Vector128<double> amount) => FusedMultiplyAdd(x, Subtract(Vector128<double>.One, amount), Multiply(y, amount));

		/// <summary>
		/// (degrees * pi) / 180, the formula of .NET 10 that <see cref="Vector4.DegreesToRadians"/> has here too. .NET 11
		/// computes it in another way, and its result can differ in the last bit.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> DegreesToRadians(Vector128<float> degrees) => Divide(Multiply(degrees, Create(MathF.PI)), Create(180.0f));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> DegreesToRadians(Vector128<double> degrees) => Divide(Multiply(degrees, Create(Math.PI)), Create(180.0));

		/// <summary>(radians * 180) / pi; see <see cref="DegreesToRadians(Vector128{float})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> RadiansToDegrees(Vector128<float> radians) => Divide(Multiply(radians, Create(180.0f)), Create(MathF.PI));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> RadiansToDegrees(Vector128<double> radians) => Divide(Multiply(radians, Create(180.0)), Create(Math.PI));

		/// <summary>The elements rounded to integers in the given way.</summary>
		public static Vector128<float> Round(Vector128<float> vector, MidpointRounding mode)
		{
			switch (mode)
			{
				case MidpointRounding.ToEven: return Round(vector);
				// the largest number below one half is added: one half itself would round 0.49999997 up
				case MidpointRounding.AwayFromZero: return Truncate(Add(vector, CopySign(Create(0.49999997f), vector)));
				case MidpointRounding.ToZero: return Truncate(vector);
				case MidpointRounding.ToNegativeInfinity: return Floor(vector);
				case MidpointRounding.ToPositiveInfinity: return Ceiling(vector);
				default: throw new ArgumentException("The value of the enumeration is not valid.", "mode");
			}
		}

		public static Vector128<double> Round(Vector128<double> vector, MidpointRounding mode)
		{
			switch (mode)
			{
				case MidpointRounding.ToEven: return Round(vector);
				case MidpointRounding.AwayFromZero: return Truncate(Add(vector, CopySign(Create(0.49999999999999994), vector)));
				case MidpointRounding.ToZero: return Truncate(vector);
				case MidpointRounding.ToNegativeInfinity: return Floor(vector);
				case MidpointRounding.ToPositiveInfinity: return Ceiling(vector);
				default: throw new ArgumentException("The value of the enumeration is not valid.", "mode");
			}
		}

		// ---- functions ----
		//
		// These call the function of MathF or Math for every element. .NET has vector implementations of its own, and the last
		// bit of a result can differ from them (the same deviation as in Vector4).

		public static Vector128<float> Sin(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Sin(((float*)&vector)[i]);
			return result;
		}

		public static Vector128<double> Sin(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Sin(((double*)&vector)[i]);
			return result;
		}

		public static Vector128<float> Cos(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Cos(((float*)&vector)[i]);
			return result;
		}

		public static Vector128<double> Cos(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Cos(((double*)&vector)[i]);
			return result;
		}

		public static Vector128<float> Asin(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Asin(((float*)&vector)[i]);
			return result;
		}

		public static Vector128<double> Asin(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Asin(((double*)&vector)[i]);
			return result;
		}

		public static Vector128<float> Exp(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Exp(((float*)&vector)[i]);
			return result;
		}

		public static Vector128<double> Exp(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Exp(((double*)&vector)[i]);
			return result;
		}

		public static Vector128<float> Log(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Log(((float*)&vector)[i]);
			return result;
		}

		public static Vector128<double> Log(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Log(((double*)&vector)[i]);
			return result;
		}

		public static Vector128<float> Log2(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = MathF.Log2(((float*)&vector)[i]);
			return result;
		}

		public static Vector128<double> Log2(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = Math.Log2(((double*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<float> Sin, Vector128<float> Cos) SinCos(Vector128<float> vector) => (Sin(vector), Cos(vector));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<double> Sin, Vector128<double> Cos) SinCos(Vector128<double> vector) => (Sin(vector), Cos(vector));

		/// <summary>The length of the hypotenuse, Sqrt(x * x + y * y) without the overflow of the squares; an infinity in either operand is the result, also beside a NaN.</summary>
		public static Vector128<float> Hypot(Vector128<float> x, Vector128<float> y)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) ((float*)&result)[i] = VectorElement.Hypot(((float*)&x)[i], ((float*)&y)[i]);
			return result;
		}

		public static Vector128<double> Hypot(Vector128<double> x, Vector128<double> y)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = VectorElement.Hypot(((double*)&x)[i], ((double*)&y)[i]);
			return result;
		}

		// ---- creation ----

		/// <summary>A vector whose elements are even, odd, even, odd and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CreateAlternatingSequence<T>(T even, T odd)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = (i & 1) == 0 ? even : odd;
			return result;
		}

		/// <summary>A vector whose elements are initial, initial * multiplier, initial * multiplier * multiplier and so on. As in .NET, every element is initial times a power of the multiplier.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CreateGeometricSequence<T>(T initial, T multiplier)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Multiply(initial, Scalar<T>.Power(multiplier, i));
			return result;
		}

		/// <summary>A vector whose elements are 1 / start, 1 / (start + step), 1 / (start + 2 * step) and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> CreateHarmonicSequence<T>(T start, T step) => Divide(Vector128<T>.One, CreateSequence(start, step));

		// ---- memory ----

		/// <summary>Reads a vector at an aligned address. Deviation from .NET: the hint that the memory is not read again is not passed on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> LoadAlignedNonTemporal<T>(T* source) => LoadAligned(source);

		/// <summary>Writes a vector to an aligned address. Deviation from .NET: the write goes through the cache like every other.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAlignedNonTemporal<T>(this Vector128<T> source, T* destination) => source.StoreAligned(destination);

		// ---- conversion ----

		/// <summary>
		/// The elements as integers, rounded toward zero. A number the type cannot hold, and NaN, becomes the smallest number of
		/// the type, which is what the instruction of x86 gives. Deviation from .NET, where that result depends on the CPU.
		/// </summary>
		public static Vector128<long> ConvertToInt64Native(Vector128<double> vector)
		{
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) ((long*)&result)[i] = Saturating.ToInt64Native(((double*)&vector)[i]);
			return result;
		}

		/// <summary>The same as <see cref="ConvertToUInt32(Vector128{float})"/>, which is what .NET returns on x64. Deviation from .NET, where the result for a number out of range depends on the CPU.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> ConvertToUInt32Native(Vector128<float> vector) => ConvertToUInt32(vector);

		/// <summary>The same as <see cref="ConvertToUInt64(Vector128{double})"/>; see <see cref="ConvertToUInt32Native(Vector128{float})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> ConvertToUInt64Native(Vector128<double> vector) => ConvertToUInt64(vector);

		// ---- shuffle ----
		//
		// Deviation from .NET, where an index out of range gives what the instruction of the CPU gives: here it gives 0, as Shuffle does.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> ShuffleNative(Vector128<sbyte> vector, Vector128<sbyte> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> ShuffleNative(Vector128<byte> vector, Vector128<byte> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> ShuffleNative(Vector128<short> vector, Vector128<short> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> ShuffleNative(Vector128<ushort> vector, Vector128<ushort> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> ShuffleNative(Vector128<int> vector, Vector128<int> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> ShuffleNative(Vector128<uint> vector, Vector128<uint> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> ShuffleNative(Vector128<long> vector, Vector128<long> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> ShuffleNative(Vector128<ulong> vector, Vector128<ulong> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> ShuffleNative(Vector128<float> vector, Vector128<int> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> ShuffleNative(Vector128<double> vector, Vector128<long> indices) => Shuffle(vector, indices);

		// ---- the order of the elements ----

		/// <summary>The elements in the opposite order.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> Reverse<T>(Vector128<T> vector)
		{
			if (Sse2.IsSupported)
			{
				if (sizeof(T) == 4) return Sse2.Shuffle(vector.AsInt32(), 0x1B).As<int, T>();
				if (sizeof(T) == 8) return Sse2.Shuffle(vector.AsInt32(), 0x4E).As<int, T>();
				if (sizeof(T) == 2) return Sse2.Shuffle(Sse2.ShuffleHigh(Sse2.ShuffleLow(vector.AsInt16(), 0x1B), 0x1B).AsInt32(), 0x4E).As<int, T>();
				if (Ssse3.IsSupported) return Ssse3.Shuffle(vector.AsByte(), Create((byte)15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0)).As<byte, T>();
			}
			if (AdvSimd.IsSupported)
			{
				// the elements of each half are reversed, then the halves change places
				Vector128<ulong> halves = vector.AsUInt64();
				if (sizeof(T) == 1) halves = AdvSimd.ReverseElement8(halves);
				if (sizeof(T) == 2) halves = AdvSimd.ReverseElement16(halves);
				if (sizeof(T) == 4) halves = AdvSimd.ReverseElement32(halves);
				return new Vector128<T>(halves._upper, halves._lower);
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = ((T*)&vector)[Vector128<T>.Count - 1 - i];
			return result;
		}

		/// <summary>The lower halves of the two vectors, their elements in turn: left 0, right 0, left 1, right 1 and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ZipLower<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Sse2.UnpackLow(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.UnpackLow(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return Sse2.UnpackLow(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return Sse2.UnpackLow(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Arm64.ZipLow(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Arm64.ZipLow(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return AdvSimd.Arm64.ZipLow(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return AdvSimd.Arm64.ZipLow(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = (i & 1) == 0 ? ((T*)&left)[i / 2] : ((T*)&right)[i / 2];
			return result;
		}

		/// <summary>The upper halves of the two vectors, their elements in turn.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ZipUpper<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return Sse2.UnpackHigh(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return Sse2.UnpackHigh(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return Sse2.UnpackHigh(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return Sse2.UnpackHigh(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Arm64.ZipHigh(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Arm64.ZipHigh(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return AdvSimd.Arm64.ZipHigh(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return AdvSimd.Arm64.ZipHigh(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = (i & 1) == 0 ? ((T*)&left)[Vector128<T>.Count / 2 + i / 2] : ((T*)&right)[Vector128<T>.Count / 2 + i / 2];
			return result;
		}

		/// <summary>The elements 0, 2, 4 and so on of left, then those of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> UnzipEven<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				// the even elements are the lower halves of elements of twice the size (x86 stores the low byte first)
				if (sizeof(T) == 1) return Narrow(left.AsUInt16(), right.AsUInt16()).As<byte, T>();
				if (sizeof(T) == 2) return Narrow(left.AsUInt32(), right.AsUInt32()).As<ushort, T>();
				if (sizeof(T) == 4) return Narrow(left.AsUInt64(), right.AsUInt64()).As<uint, T>();
				return Sse2.UnpackLow(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Arm64.UnzipEven(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Arm64.UnzipEven(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return AdvSimd.Arm64.UnzipEven(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return AdvSimd.Arm64.UnzipEven(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = 2 * i < Vector128<T>.Count ? ((T*)&left)[2 * i] : ((T*)&right)[2 * i - Vector128<T>.Count];
			return result;
		}

		/// <summary>The elements 1, 3, 5 and so on of left, then those of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> UnzipOdd<T>(Vector128<T> left, Vector128<T> right)
		{
			if (Sse2.IsSupported)
			{
				if (sizeof(T) == 1) return Narrow(ShiftRightLogical(left.AsUInt16(), 8), ShiftRightLogical(right.AsUInt16(), 8)).As<byte, T>();
				if (sizeof(T) == 2) return Narrow(ShiftRightLogical(left.AsUInt32(), 16), ShiftRightLogical(right.AsUInt32(), 16)).As<ushort, T>();
				if (sizeof(T) == 4) return Sse.Shuffle(left.AsSingle(), right.AsSingle(), 0xDD).As<float, T>();
				return Sse2.UnpackHigh(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			if (AdvSimd.Arm64.IsSupported)
			{
				if (typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte)) return AdvSimd.Arm64.UnzipOdd(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short) || typeof(T) == typeof(ushort)) return AdvSimd.Arm64.UnzipOdd(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
				if (typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(float)) return AdvSimd.Arm64.UnzipOdd(left.AsUInt32(), right.AsUInt32()).As<uint, T>();
				if (typeof(T) == typeof(long) || typeof(T) == typeof(ulong) || typeof(T) == typeof(double)) return AdvSimd.Arm64.UnzipOdd(left.AsUInt64(), right.AsUInt64()).As<ulong, T>();
			}
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) ((T*)&result)[i] = 2 * i + 1 < Vector128<T>.Count ? ((T*)&left)[2 * i + 1] : ((T*)&right)[2 * i + 1 - Vector128<T>.Count];
			return result;
		}

		/// <summary>The lower half of left and the lower half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ConcatLowerLower<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._lower, right._lower);

		/// <summary>The lower half of left and the upper half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ConcatLowerUpper<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._lower, right._upper);

		/// <summary>The upper half of left and the lower half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ConcatUpperLower<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._upper, right._lower);

		/// <summary>The upper half of left and the upper half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> ConcatUpperUpper<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._upper, right._upper);

		// ---- the size of the elements ----

		/// <summary>The elements of both vectors with half as many bits each: the upper bits are dropped, and a double is rounded to a float.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> Narrow(Vector128<short> lower, Vector128<short> upper)
		{
			// the bytes that are dropped are cleared, so that the instruction, which narrows with saturation, has nothing to saturate
			if (Sse2.IsSupported) return Sse2.PackUnsignedSaturate(BitwiseAnd(lower, Create((short)0x00FF)), BitwiseAnd(upper, Create((short)0x00FF))).AsSByte();
			Vector128<sbyte> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++)
			{
				((sbyte*)&result)[i] = (sbyte)((short*)&lower)[i];
				((sbyte*)&result)[i + Vector128<short>.Count] = (sbyte)((short*)&upper)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> Narrow(Vector128<ushort> lower, Vector128<ushort> upper)
		{
			if (Sse2.IsSupported) return Sse2.PackUnsignedSaturate(BitwiseAnd(lower, Create((ushort)0x00FF)).AsInt16(), BitwiseAnd(upper, Create((ushort)0x00FF)).AsInt16());
			Vector128<byte> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++)
			{
				((byte*)&result)[i] = (byte)((ushort*)&lower)[i];
				((byte*)&result)[i + Vector128<ushort>.Count] = (byte)((ushort*)&upper)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> Narrow(Vector128<int> lower, Vector128<int> upper)
		{
			// the lower half of every element is sign extended, so that the instruction, which narrows with saturation, has nothing to saturate
			if (Sse2.IsSupported) return Sse2.PackSignedSaturate(Sse2.ShiftRightArithmetic(Sse2.ShiftLeftLogical(lower, 16), 16), Sse2.ShiftRightArithmetic(Sse2.ShiftLeftLogical(upper, 16), 16));
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++)
			{
				((short*)&result)[i] = (short)((int*)&lower)[i];
				((short*)&result)[i + Vector128<int>.Count] = (short)((int*)&upper)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> Narrow(Vector128<uint> lower, Vector128<uint> upper)
		{
			if (Sse2.IsSupported) return Sse2.PackSignedSaturate(Sse2.ShiftRightArithmetic(Sse2.ShiftLeftLogical(lower.AsInt32(), 16), 16), Sse2.ShiftRightArithmetic(Sse2.ShiftLeftLogical(upper.AsInt32(), 16), 16)).AsUInt16();
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++)
			{
				((ushort*)&result)[i] = (ushort)((uint*)&lower)[i];
				((ushort*)&result)[i + Vector128<uint>.Count] = (ushort)((uint*)&upper)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> Narrow(Vector128<long> lower, Vector128<long> upper)
		{
			if (Sse2.IsSupported) return Sse.Shuffle(lower.AsSingle(), upper.AsSingle(), 0x88).AsInt32();
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++)
			{
				((int*)&result)[i] = (int)((long*)&lower)[i];
				((int*)&result)[i + Vector128<long>.Count] = (int)((long*)&upper)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> Narrow(Vector128<ulong> lower, Vector128<ulong> upper)
		{
			if (Sse2.IsSupported) return Sse.Shuffle(lower.AsSingle(), upper.AsSingle(), 0x88).AsUInt32();
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++)
			{
				((uint*)&result)[i] = (uint)((ulong*)&lower)[i];
				((uint*)&result)[i + Vector128<ulong>.Count] = (uint)((ulong*)&upper)[i];
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> Narrow(Vector128<double> lower, Vector128<double> upper)
		{
			if (Sse2.IsSupported) return Sse.MoveLowToHigh(Sse2.ConvertToVector128Single(lower), Sse2.ConvertToVector128Single(upper));
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++)
			{
				((float*)&result)[i] = (float)((double*)&lower)[i];
				((float*)&result)[i + Vector128<double>.Count] = (float)((double*)&upper)[i];
			}
			return result;
		}

		/// <summary>The elements of both vectors with half as many bits each: a number the smaller type cannot hold becomes its largest or its smallest number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<sbyte> NarrowWithSaturation(Vector128<short> lower, Vector128<short> upper)
		{
			if (Sse2.IsSupported) return Sse2.PackSignedSaturate(lower, upper);
			Vector128<sbyte> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++)
			{
				short value = ((short*)&lower)[i];
				((sbyte*)&result)[i] = value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value;
				value = ((short*)&upper)[i];
				((sbyte*)&result)[i + Vector128<short>.Count] = value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value;
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<byte> NarrowWithSaturation(Vector128<ushort> lower, Vector128<ushort> upper)
		{
			if (Sse41.IsSupported) return Sse2.PackUnsignedSaturate(Sse41.Min(lower, Create((ushort)0x00FF)).AsInt16(), Sse41.Min(upper, Create((ushort)0x00FF)).AsInt16());
			Vector128<byte> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++)
			{
				ushort value = ((ushort*)&lower)[i];
				((byte*)&result)[i] = value > byte.MaxValue ? byte.MaxValue : (byte)value;
				value = ((ushort*)&upper)[i];
				((byte*)&result)[i + Vector128<ushort>.Count] = value > byte.MaxValue ? byte.MaxValue : (byte)value;
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> NarrowWithSaturation(Vector128<int> lower, Vector128<int> upper)
		{
			if (Sse2.IsSupported) return Sse2.PackSignedSaturate(lower, upper);
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++)
			{
				int value = ((int*)&lower)[i];
				((short*)&result)[i] = value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value;
				value = ((int*)&upper)[i];
				((short*)&result)[i + Vector128<int>.Count] = value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value;
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> NarrowWithSaturation(Vector128<uint> lower, Vector128<uint> upper)
		{
			if (Sse41.IsSupported) return Sse41.PackUnsignedSaturate(Sse41.Min(lower, Create(0xFFFFu)).AsInt32(), Sse41.Min(upper, Create(0xFFFFu)).AsInt32());
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++)
			{
				uint value = ((uint*)&lower)[i];
				((ushort*)&result)[i] = value > ushort.MaxValue ? ushort.MaxValue : (ushort)value;
				value = ((uint*)&upper)[i];
				((ushort*)&result)[i + Vector128<uint>.Count] = value > ushort.MaxValue ? ushort.MaxValue : (ushort)value;
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> NarrowWithSaturation(Vector128<long> lower, Vector128<long> upper)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++)
			{
				long value = ((long*)&lower)[i];
				((int*)&result)[i] = value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value;
				value = ((long*)&upper)[i];
				((int*)&result)[i + Vector128<long>.Count] = value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value;
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> NarrowWithSaturation(Vector128<ulong> lower, Vector128<ulong> upper)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++)
			{
				ulong value = ((ulong*)&lower)[i];
				((uint*)&result)[i] = value > uint.MaxValue ? uint.MaxValue : (uint)value;
				value = ((ulong*)&upper)[i];
				((uint*)&result)[i + Vector128<ulong>.Count] = value > uint.MaxValue ? uint.MaxValue : (uint)value;
			}
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<float> NarrowWithSaturation(Vector128<double> lower, Vector128<double> upper) => Narrow(lower, upper);

		/// <summary>The lower half of the elements with twice as many bits each.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> WidenLower(Vector128<sbyte> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			if (Sse2.IsSupported) return Sse2.UnpackLow(source, Sse2.CompareGreaterThan(Vector128<sbyte>.Zero, source)).AsInt16();
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++) ((short*)&result)[i] = ((sbyte*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> WidenLower(Vector128<byte> source)
		{
			if (Sse2.IsSupported) return Sse2.UnpackLow(source, Vector128<byte>.Zero).AsUInt16();
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++) ((ushort*)&result)[i] = ((byte*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> WidenLower(Vector128<short> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			if (Sse2.IsSupported) return Sse2.UnpackLow(source, Sse2.CompareGreaterThan(Vector128<short>.Zero, source)).AsInt32();
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) ((int*)&result)[i] = ((short*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> WidenLower(Vector128<ushort> source)
		{
			if (Sse2.IsSupported) return Sse2.UnpackLow(source, Vector128<ushort>.Zero).AsUInt32();
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++) ((uint*)&result)[i] = ((ushort*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> WidenLower(Vector128<int> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			if (Sse2.IsSupported) return Sse2.UnpackLow(source, Sse2.CompareGreaterThan(Vector128<int>.Zero, source)).AsInt64();
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) ((long*)&result)[i] = ((int*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> WidenLower(Vector128<uint> source)
		{
			if (Sse2.IsSupported) return Sse2.UnpackLow(source, Vector128<uint>.Zero).AsUInt64();
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++) ((ulong*)&result)[i] = ((uint*)&source)[i];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> WidenLower(Vector128<float> source)
		{
			if (Sse2.IsSupported) return Sse2.ConvertToVector128Double(source);
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = ((float*)&source)[i];
			return result;
		}

		/// <summary>The upper half of the elements with twice as many bits each.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<short> WidenUpper(Vector128<sbyte> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			if (Sse2.IsSupported) return Sse2.UnpackHigh(source, Sse2.CompareGreaterThan(Vector128<sbyte>.Zero, source)).AsInt16();
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++) ((short*)&result)[i] = ((sbyte*)&source)[i + Vector128<short>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ushort> WidenUpper(Vector128<byte> source)
		{
			if (Sse2.IsSupported) return Sse2.UnpackHigh(source, Vector128<byte>.Zero).AsUInt16();
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++) ((ushort*)&result)[i] = ((byte*)&source)[i + Vector128<ushort>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<int> WidenUpper(Vector128<short> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			if (Sse2.IsSupported) return Sse2.UnpackHigh(source, Sse2.CompareGreaterThan(Vector128<short>.Zero, source)).AsInt32();
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) ((int*)&result)[i] = ((short*)&source)[i + Vector128<int>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<uint> WidenUpper(Vector128<ushort> source)
		{
			if (Sse2.IsSupported) return Sse2.UnpackHigh(source, Vector128<ushort>.Zero).AsUInt32();
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++) ((uint*)&result)[i] = ((ushort*)&source)[i + Vector128<uint>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<long> WidenUpper(Vector128<int> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			if (Sse2.IsSupported) return Sse2.UnpackHigh(source, Sse2.CompareGreaterThan(Vector128<int>.Zero, source)).AsInt64();
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) ((long*)&result)[i] = ((int*)&source)[i + Vector128<long>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<ulong> WidenUpper(Vector128<uint> source)
		{
			if (Sse2.IsSupported) return Sse2.UnpackHigh(source, Vector128<uint>.Zero).AsUInt64();
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++) ((ulong*)&result)[i] = ((uint*)&source)[i + Vector128<ulong>.Count];
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<double> WidenUpper(Vector128<float> source)
		{
			if (Sse2.IsSupported) return Sse2.ConvertToVector128Double(Sse.MoveHighToLow(source, source));
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) ((double*)&result)[i] = ((float*)&source)[i + Vector128<double>.Count];
			return result;
		}

		/// <summary>Both halves of the vectors with their elements in turn.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<T> Lower, Vector128<T> Upper) Zip<T>(Vector128<T> left, Vector128<T> right) => (ZipLower(left, right), ZipUpper(left, right));

		/// <summary>The elements with an even index of both vectors, and those with an odd index.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<T> Even, Vector128<T> Odd) Unzip<T>(Vector128<T> left, Vector128<T> right) => (UnzipEven(left, right), UnzipOdd(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<short> Lower, Vector128<short> Upper) Widen(Vector128<sbyte> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<ushort> Lower, Vector128<ushort> Upper) Widen(Vector128<byte> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<int> Lower, Vector128<int> Upper) Widen(Vector128<short> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<uint> Lower, Vector128<uint> Upper) Widen(Vector128<ushort> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<long> Lower, Vector128<long> Upper) Widen(Vector128<int> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<ulong> Lower, Vector128<ulong> Upper) Widen(Vector128<uint> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector128<double> Lower, Vector128<double> Upper) Widen(Vector128<float> source) => (WidenLower(source), WidenUpper(source));
	}
}
