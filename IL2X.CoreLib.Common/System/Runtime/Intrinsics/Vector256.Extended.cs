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
	/// The methods of <see cref="Vector256"/> that are written with its other methods: what kind of number an element is,
	/// searching, the forms of minimum and maximum, saturating arithmetic, functions, sequences, and the methods that
	/// move elements or change their size. They use vector instructions where the methods they are written with do.
	///
	/// Up to the methods that move elements, this file is the same text as <c>Vector64.Extended.cs</c>, <c>Vector128.Extended.cs</c>, <c>Vector512.Extended.cs</c>
	/// with the name of the type replaced: a change to one of them is made in all four. The methods that move elements
	/// are put together of the two halves, which are Vector128 vectors.
	///
	/// Deviations from .NET: the overloads for nint and nuint are missing, see <see cref="Vector256{T}"/>.
	/// </summary>
	public static unsafe partial class Vector256
	{
		// ---- what kind of number an element is ----

		/// <summary>The bits of a floating point number without its sign, as an integer: two of them compare like the magnitudes of the numbers.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector256<int> MagnitudeBits(Vector256<float> vector) => BitwiseAnd(vector.AsInt32(), Create(0x7FFFFFFF));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector256<long> MagnitudeBits(Vector256<double> vector) => BitwiseAnd(vector.AsInt64(), Create(0x7FFFFFFFFFFFFFFF));

		/// <summary>All bits set for the elements that are zero, which for a floating point number is +0 and -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsZero<T>(Vector256<T> vector) => Equals(vector, default);

		/// <summary>All bits set for the elements whose sign bit is clear. A NaN has a sign bit like every other number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsPositive<T>(Vector256<T> vector) => OnesComplement(IsNegative(vector));

		/// <summary>All bits set for the elements that are neither an infinity nor NaN. Every integer is finite.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsFinite<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return Vector256<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an infinity of either sign.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsInfinity<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsPositiveInfinity<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsNegativeInfinity<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(unchecked((int)0xFF800000))).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(unchecked((long)0xFFF0000000000000))).As<long, T>();
			return default;
		}

		/// <summary>All bits set for the floating point elements that are neither zero, subnormal, an infinity nor NaN, and for the integers that are not zero.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsNormal<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float))
			{
				Vector256<int> bits = MagnitudeBits(vector.AsSingle());
				return BitwiseAnd(GreaterThan(bits, Create(0x007FFFFF)), LessThan(bits, Create(0x7F800000))).As<int, T>();
			}
			if (typeof(T) == typeof(double))
			{
				Vector256<long> bits = MagnitudeBits(vector.AsDouble());
				return BitwiseAnd(GreaterThan(bits, Create(0x000FFFFFFFFFFFFF)), LessThan(bits, Create(0x7FF0000000000000))).As<long, T>();
			}
			return OnesComplement(IsZero(vector));
		}

		/// <summary>All bits set for the floating point elements that are smaller than the smallest normal number and not zero. No integer is subnormal.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsSubnormal<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float))
			{
				Vector256<int> bits = MagnitudeBits(vector.AsSingle());
				return BitwiseAnd(GreaterThan(bits, default), LessThan(bits, Create(0x00800000))).As<int, T>();
			}
			if (typeof(T) == typeof(double))
			{
				Vector256<long> bits = MagnitudeBits(vector.AsDouble());
				return BitwiseAnd(GreaterThan(bits, default), LessThan(bits, Create(0x0010000000000000))).As<long, T>();
			}
			return default;
		}

		/// <summary>All bits set for the elements that have no fraction; an infinity and NaN are no integers.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsInteger<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsSingle()).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsDouble()).As<double, T>()));
			return Vector256<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an even integer.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsEvenInteger<T>(Vector256<T> vector)
		{
			// half of an integer is computed without rounding, and it is an integer again exactly when the integer is even
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>()));
			return IsZero(BitwiseAnd(vector, Vector256<T>.One));
		}

		/// <summary>All bits set for the elements that are an odd integer.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> IsOddInteger<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>())));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>())));
			return OnesComplement(IsZero(BitwiseAnd(vector, Vector256<T>.One)));
		}

		// ---- searching ----

		/// <summary>All bits set for the elements that have all bits set. A floating point element with all bits set is a NaN, so its bits are compared and not its value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector256<T> IsAllBitsSet<T>(Vector256<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Vector256<int>.AllBitsSet).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Vector256<long>.AllBitsSet).As<long, T>();
			return Equals(vector, Vector256<T>.AllBitsSet);
		}

		/// <summary>The index of the first element of a comparison result that is set, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static int FirstSet<T>(Vector256<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.TrailingZeroCount(bits);
		}

		/// <summary>The index of the last element of a comparison result that is set, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static int LastSet<T>(Vector256<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.Log2(bits);
		}

		/// <summary>Every element equals the value. Like every comparison of floating point numbers, NaN equals nothing and -0 equals +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool All<T>(Vector256<T> vector, T value) => EqualsAll(vector, Create(value));

		/// <summary>Every element has all bits set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AllWhereAllBitsSet<T>(Vector256<T> vector) => AllSet(vector);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Any<T>(Vector256<T> vector, T value) => EqualsAny(vector, Create(value));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AnyWhereAllBitsSet<T>(Vector256<T> vector) => AnySet(IsAllBitsSet(vector));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool None<T>(Vector256<T> vector, T value) => !EqualsAny(vector, Create(value));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool NoneWhereAllBitsSet<T>(Vector256<T> vector) => !AnySet(IsAllBitsSet(vector));

		/// <summary>The number of elements that equal the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Count<T>(Vector256<T> vector, T value) => BitOperations.PopCount(Equals(vector, Create(value)).ExtractMostSignificantBits());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int CountWhereAllBitsSet<T>(Vector256<T> vector) => BitOperations.PopCount(IsAllBitsSet(vector).ExtractMostSignificantBits());

		/// <summary>The index of the first element that equals the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOf<T>(Vector256<T> vector, T value) => FirstSet(Equals(vector, Create(value)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOfWhereAllBitsSet<T>(Vector256<T> vector) => FirstSet(IsAllBitsSet(vector));

		/// <summary>The index of the last element that equals the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOf<T>(Vector256<T> vector, T value) => LastSet(Equals(vector, Create(value)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOfWhereAllBitsSet<T>(Vector256<T> vector) => LastSet(IsAllBitsSet(vector));

		// ---- minimum and maximum, the other forms ----

		/// <summary>The larger elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 maximumNumber).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MaxNumber<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(right, left), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(right))), left, right);
			return Max(left, right);
		}

		/// <summary>The smaller elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 minimumNumber).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MinNumber<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(left, right), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(left))), left, right);
			return Min(left, right);
		}

		/// <summary>All bits set where the magnitude of left is the larger one. The smallest number of a signed integer type has the largest magnitude of all.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector256<T> GreaterMagnitude<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(sbyte)) return GreaterThan(Abs(left).AsByte(), Abs(right).AsByte()).As<byte, T>();
			if (typeof(T) == typeof(short)) return GreaterThan(Abs(left).AsUInt16(), Abs(right).AsUInt16()).As<ushort, T>();
			if (typeof(T) == typeof(int)) return GreaterThan(Abs(left).AsUInt32(), Abs(right).AsUInt32()).As<uint, T>();
			if (typeof(T) == typeof(long)) return GreaterThan(Abs(left).AsUInt64(), Abs(right).AsUInt64()).As<ulong, T>();
			return GreaterThan(Abs(left), Abs(right));
		}

		/// <summary>The elements with the larger magnitude; of two with the same magnitude the positive one. A NaN in either operand is the result.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MaxMagnitude<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the larger magnitude, where a NaN counts as a missing number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MaxMagnitudeNumber<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude; of two with the same magnitude the negative one. A NaN in either operand is the result.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MinMagnitude<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude, where a NaN counts as a missing number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> MinMagnitudeNumber<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>
		/// The value held between min and max with <see cref="MinNative{T}(Vector256{T}, Vector256{T})"/> and
		/// <see cref="MaxNative{T}(Vector256{T}, Vector256{T})"/>: a NaN becomes min. Deviation from .NET, where the result for
		/// NaN and for zeros of different sign depends on the CPU.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ClampNative<T>(Vector256<T> value, Vector256<T> min, Vector256<T> max) => MinNative(MaxNative(value, min), max);

		// ---- arithmetic ----

		/// <summary>The sums; where the sum of two integers does not fit the element type, the result is the largest or the smallest number of the type. Floating point numbers are added as always.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> AddSaturate<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Add(left, right);
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Avx2.AddSaturate(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return Avx2.AddSaturate(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return Avx2.AddSaturate(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return Avx2.AddSaturate(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
			}
			Vector256<T> sum = Add(left, right);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return BitwiseOr(sum, LessThan(sum, left));

			// the sum is wrong where both operands have the sign the sum does not have; the result there is the limit on the side of the operands
			Vector256<T> wrong = IsNegative(BitwiseAnd(Xor(left, sum), Xor(right, sum)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector256<T>.AllBitsSet, 1)), sum);
		}

		/// <summary>The differences; where the difference of two integers does not fit the element type, the result is the largest or the smallest number of the type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> SubtractSaturate<T>(Vector256<T> left, Vector256<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Subtract(left, right);
			if (Avx2.IsSupported)
			{
				if (typeof(T) == typeof(sbyte)) return Avx2.SubtractSaturate(left.AsSByte(), right.AsSByte()).As<sbyte, T>();
				if (typeof(T) == typeof(byte)) return Avx2.SubtractSaturate(left.AsByte(), right.AsByte()).As<byte, T>();
				if (typeof(T) == typeof(short)) return Avx2.SubtractSaturate(left.AsInt16(), right.AsInt16()).As<short, T>();
				if (typeof(T) == typeof(ushort)) return Avx2.SubtractSaturate(left.AsUInt16(), right.AsUInt16()).As<ushort, T>();
			}
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Subtract(left, Min(left, right));

			// the difference is wrong where the operands have different signs and the difference has not the sign of left
			Vector256<T> difference = Subtract(left, right);
			Vector256<T> wrong = IsNegative(BitwiseAnd(Xor(left, right), Xor(left, difference)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector256<T>.AllBitsSet, 1)), difference);
		}

		/// <summary>
		/// The value with the sign of the other operand. For integers the value is negated where the signs differ, without a
		/// check: the smallest number of the type stays what it is, as in .NET.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CopySign<T>(Vector256<T> value, Vector256<T> sign)
		{
			if (typeof(T) == typeof(float)) return ConditionalSelect(Create(-0.0f).As<float, T>(), sign, value);
			if (typeof(T) == typeof(double)) return ConditionalSelect(Create(-0.0).As<double, T>(), sign, value);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			return ConditionalSelect(IsNegative(Xor(value, sign)), Negate(value), value);
		}

		/// <summary>(left * right) + addend with one rounding, of the sum: the product is not rounded.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> FusedMultiplyAdd(Vector256<float> left, Vector256<float> right, Vector256<float> addend)
		{
			if (Fma.IsSupported) return Fma.MultiplyAdd(left, right, addend);
			return Create(Vector128.FusedMultiplyAdd(left._lower, right._lower, addend._lower), Vector128.FusedMultiplyAdd(left._upper, right._upper, addend._upper));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> FusedMultiplyAdd(Vector256<double> left, Vector256<double> right, Vector256<double> addend)
		{
			if (Fma.IsSupported) return Fma.MultiplyAdd(left, right, addend);
			return Create(Vector128.FusedMultiplyAdd(left._lower, right._lower, addend._lower), Vector128.FusedMultiplyAdd(left._upper, right._upper, addend._upper));
		}

		/// <summary>
		/// (left * right) + addend, always fused. Deviation from .NET, where the product is rounded on a CPU without
		/// the instruction: here the result does not depend on the CPU, see <see cref="VectorElement.MultiplyAddEstimate"/>.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> MultiplyAddEstimate(Vector256<float> left, Vector256<float> right, Vector256<float> addend) => FusedMultiplyAdd(left, right, addend);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> MultiplyAddEstimate(Vector256<double> left, Vector256<double> right, Vector256<double> addend) => FusedMultiplyAdd(left, right, addend);

		/// <summary>x * (1 - amount) + y * amount, with the first product fused like .NET computes it on a CPU with the instruction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Lerp(Vector256<float> x, Vector256<float> y, Vector256<float> amount) => FusedMultiplyAdd(x, Subtract(Vector256<float>.One, amount), Multiply(y, amount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> Lerp(Vector256<double> x, Vector256<double> y, Vector256<double> amount) => FusedMultiplyAdd(x, Subtract(Vector256<double>.One, amount), Multiply(y, amount));

		/// <summary>
		/// (degrees * pi) / 180, the formula of .NET 10 that <see cref="Vector4.DegreesToRadians"/> has here too. .NET 11
		/// computes it in another way, and its result can differ in the last bit.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> DegreesToRadians(Vector256<float> degrees) => Divide(Multiply(degrees, Create(MathF.PI)), Create(180.0f));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> DegreesToRadians(Vector256<double> degrees) => Divide(Multiply(degrees, Create(Math.PI)), Create(180.0));

		/// <summary>(radians * 180) / pi; see <see cref="DegreesToRadians(Vector256{float})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> RadiansToDegrees(Vector256<float> radians) => Divide(Multiply(radians, Create(180.0f)), Create(MathF.PI));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> RadiansToDegrees(Vector256<double> radians) => Divide(Multiply(radians, Create(180.0)), Create(Math.PI));

		/// <summary>The elements rounded to integers in the given way.</summary>
		public static Vector256<float> Round(Vector256<float> vector, MidpointRounding mode)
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

		public static Vector256<double> Round(Vector256<double> vector, MidpointRounding mode)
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

		public static Vector256<float> Sin(Vector256<float> vector)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = MathF.Sin(((float*)&vector)[i]);
			return result;
		}

		public static Vector256<double> Sin(Vector256<double> vector)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = Math.Sin(((double*)&vector)[i]);
			return result;
		}

		public static Vector256<float> Cos(Vector256<float> vector)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = MathF.Cos(((float*)&vector)[i]);
			return result;
		}

		public static Vector256<double> Cos(Vector256<double> vector)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = Math.Cos(((double*)&vector)[i]);
			return result;
		}

		public static Vector256<float> Asin(Vector256<float> vector)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = MathF.Asin(((float*)&vector)[i]);
			return result;
		}

		public static Vector256<double> Asin(Vector256<double> vector)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = Math.Asin(((double*)&vector)[i]);
			return result;
		}

		public static Vector256<float> Exp(Vector256<float> vector)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = MathF.Exp(((float*)&vector)[i]);
			return result;
		}

		public static Vector256<double> Exp(Vector256<double> vector)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = Math.Exp(((double*)&vector)[i]);
			return result;
		}

		public static Vector256<float> Log(Vector256<float> vector)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = MathF.Log(((float*)&vector)[i]);
			return result;
		}

		public static Vector256<double> Log(Vector256<double> vector)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = Math.Log(((double*)&vector)[i]);
			return result;
		}

		public static Vector256<float> Log2(Vector256<float> vector)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = MathF.Log2(((float*)&vector)[i]);
			return result;
		}

		public static Vector256<double> Log2(Vector256<double> vector)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = Math.Log2(((double*)&vector)[i]);
			return result;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<float> Sin, Vector256<float> Cos) SinCos(Vector256<float> vector) => (Sin(vector), Cos(vector));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<double> Sin, Vector256<double> Cos) SinCos(Vector256<double> vector) => (Sin(vector), Cos(vector));

		/// <summary>The length of the hypotenuse, Sqrt(x * x + y * y) without the overflow of the squares; an infinity in either operand is the result, also beside a NaN.</summary>
		public static Vector256<float> Hypot(Vector256<float> x, Vector256<float> y)
		{
			Vector256<float> result = default;
			for (int i = 0; i < Vector256<float>.Count; i++) ((float*)&result)[i] = VectorElement.Hypot(((float*)&x)[i], ((float*)&y)[i]);
			return result;
		}

		public static Vector256<double> Hypot(Vector256<double> x, Vector256<double> y)
		{
			Vector256<double> result = default;
			for (int i = 0; i < Vector256<double>.Count; i++) ((double*)&result)[i] = VectorElement.Hypot(((double*)&x)[i], ((double*)&y)[i]);
			return result;
		}

		// ---- creation ----

		/// <summary>A vector whose elements are even, odd, even, odd and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CreateAlternatingSequence<T>(T even, T odd)
		{
			Vector256<T> result = default;
			for (int i = 0; i < Vector256<T>.Count; i++) ((T*)&result)[i] = (i & 1) == 0 ? even : odd;
			return result;
		}

		/// <summary>A vector whose elements are initial, initial * multiplier, initial * multiplier * multiplier and so on. As in .NET, every element is initial times a power of the multiplier.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CreateGeometricSequence<T>(T initial, T multiplier)
		{
			Vector256<T> result = default;
			for (int i = 0; i < Vector256<T>.Count; i++) ((T*)&result)[i] = Scalar<T>.Multiply(initial, Scalar<T>.Power(multiplier, i));
			return result;
		}

		/// <summary>A vector whose elements are 1 / start, 1 / (start + step), 1 / (start + 2 * step) and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> CreateHarmonicSequence<T>(T start, T step) => Divide(Vector256<T>.One, CreateSequence(start, step));

		// ---- memory ----

		/// <summary>Reads a vector at an aligned address. Deviation from .NET: the hint that the memory is not read again is not passed on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> LoadAlignedNonTemporal<T>(T* source) => LoadAligned(source);

		/// <summary>Writes a vector to an aligned address. Deviation from .NET: the write goes through the cache like every other.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static void StoreAlignedNonTemporal<T>(this Vector256<T> source, T* destination) => source.StoreAligned(destination);

		// ---- conversion ----

		/// <summary>
		/// The elements as integers, rounded toward zero. A number the type cannot hold, and NaN, becomes the smallest number of
		/// the type, which is what the instruction of x86 gives. Deviation from .NET, where that result depends on the CPU.
		/// </summary>
		public static Vector256<long> ConvertToInt64Native(Vector256<double> vector)
		{
			Vector256<long> result = default;
			for (int i = 0; i < Vector256<long>.Count; i++) ((long*)&result)[i] = Saturating.ToInt64Native(((double*)&vector)[i]);
			return result;
		}

		/// <summary>The same as <see cref="ConvertToUInt32(Vector256{float})"/>, which is what .NET returns on x64. Deviation from .NET, where the result for a number out of range depends on the CPU.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> ConvertToUInt32Native(Vector256<float> vector) => ConvertToUInt32(vector);

		/// <summary>The same as <see cref="ConvertToUInt64(Vector256{double})"/>; see <see cref="ConvertToUInt32Native(Vector256{float})"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> ConvertToUInt64Native(Vector256<double> vector) => ConvertToUInt64(vector);

		// ---- shuffle ----
		//
		// Deviation from .NET, where an index out of range gives what the instruction of the CPU gives: here it gives 0, as Shuffle does.

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> ShuffleNative(Vector256<sbyte> vector, Vector256<sbyte> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> ShuffleNative(Vector256<byte> vector, Vector256<byte> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> ShuffleNative(Vector256<short> vector, Vector256<short> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> ShuffleNative(Vector256<ushort> vector, Vector256<ushort> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> ShuffleNative(Vector256<int> vector, Vector256<int> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> ShuffleNative(Vector256<uint> vector, Vector256<uint> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> ShuffleNative(Vector256<long> vector, Vector256<long> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> ShuffleNative(Vector256<ulong> vector, Vector256<ulong> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> ShuffleNative(Vector256<float> vector, Vector256<int> indices) => Shuffle(vector, indices);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> ShuffleNative(Vector256<double> vector, Vector256<long> indices) => Shuffle(vector, indices);

		// ---- the order of the elements ----

		/// <summary>The elements in the opposite order.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> Reverse<T>(Vector256<T> vector) => Create(Vector128.Reverse(vector._upper), Vector128.Reverse(vector._lower));

		/// <summary>The lower halves of the two vectors, their elements in turn: left 0, right 0, left 1, right 1 and so on.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ZipLower<T>(Vector256<T> left, Vector256<T> right) => Create(Vector128.ZipLower(left._lower, right._lower), Vector128.ZipUpper(left._lower, right._lower));

		/// <summary>The upper halves of the two vectors, their elements in turn.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ZipUpper<T>(Vector256<T> left, Vector256<T> right) => Create(Vector128.ZipLower(left._upper, right._upper), Vector128.ZipUpper(left._upper, right._upper));

		/// <summary>The elements 0, 2, 4 and so on of left, then those of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> UnzipEven<T>(Vector256<T> left, Vector256<T> right) => Create(Vector128.UnzipEven(left._lower, left._upper), Vector128.UnzipEven(right._lower, right._upper));

		/// <summary>The elements 1, 3, 5 and so on of left, then those of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> UnzipOdd<T>(Vector256<T> left, Vector256<T> right) => Create(Vector128.UnzipOdd(left._lower, left._upper), Vector128.UnzipOdd(right._lower, right._upper));

		/// <summary>The lower half of left and the lower half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ConcatLowerLower<T>(Vector256<T> left, Vector256<T> right) => Create(left._lower, right._lower);

		/// <summary>The lower half of left and the upper half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ConcatLowerUpper<T>(Vector256<T> left, Vector256<T> right) => Create(left._lower, right._upper);

		/// <summary>The upper half of left and the lower half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ConcatUpperLower<T>(Vector256<T> left, Vector256<T> right) => Create(left._upper, right._lower);

		/// <summary>The upper half of left and the upper half of right.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> ConcatUpperUpper<T>(Vector256<T> left, Vector256<T> right) => Create(left._upper, right._upper);

		// ---- the size of the elements ----

		/// <summary>The elements of both vectors with half as many bits each: the upper bits are dropped, and a double is rounded to a float.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> Narrow(Vector256<short> lower, Vector256<short> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> Narrow(Vector256<ushort> lower, Vector256<ushort> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> Narrow(Vector256<int> lower, Vector256<int> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> Narrow(Vector256<uint> lower, Vector256<uint> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> Narrow(Vector256<long> lower, Vector256<long> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> Narrow(Vector256<ulong> lower, Vector256<ulong> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> Narrow(Vector256<double> lower, Vector256<double> upper) => Create(Vector128.Narrow(lower._lower, lower._upper), Vector128.Narrow(upper._lower, upper._upper));

		/// <summary>The elements of both vectors with half as many bits each: a number the smaller type cannot hold becomes its largest or its smallest number.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<sbyte> NarrowWithSaturation(Vector256<short> lower, Vector256<short> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<byte> NarrowWithSaturation(Vector256<ushort> lower, Vector256<ushort> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> NarrowWithSaturation(Vector256<int> lower, Vector256<int> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> NarrowWithSaturation(Vector256<uint> lower, Vector256<uint> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> NarrowWithSaturation(Vector256<long> lower, Vector256<long> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> NarrowWithSaturation(Vector256<ulong> lower, Vector256<ulong> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<float> NarrowWithSaturation(Vector256<double> lower, Vector256<double> upper) => Create(Vector128.NarrowWithSaturation(lower._lower, lower._upper), Vector128.NarrowWithSaturation(upper._lower, upper._upper));

		/// <summary>The lower half of the elements with twice as many bits each.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> WidenLower(Vector256<sbyte> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> WidenLower(Vector256<byte> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> WidenLower(Vector256<short> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> WidenLower(Vector256<ushort> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> WidenLower(Vector256<int> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> WidenLower(Vector256<uint> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> WidenLower(Vector256<float> source) => Create(Vector128.WidenLower(source._lower), Vector128.WidenUpper(source._lower));

		/// <summary>The upper half of the elements with twice as many bits each.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<short> WidenUpper(Vector256<sbyte> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ushort> WidenUpper(Vector256<byte> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<int> WidenUpper(Vector256<short> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<uint> WidenUpper(Vector256<ushort> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<long> WidenUpper(Vector256<int> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<ulong> WidenUpper(Vector256<uint> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<double> WidenUpper(Vector256<float> source) => Create(Vector128.WidenLower(source._upper), Vector128.WidenUpper(source._upper));

		/// <summary>Both halves of the vectors with their elements in turn.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<T> Lower, Vector256<T> Upper) Zip<T>(Vector256<T> left, Vector256<T> right) => (ZipLower(left, right), ZipUpper(left, right));

		/// <summary>The elements with an even index of both vectors, and those with an odd index.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<T> Even, Vector256<T> Odd) Unzip<T>(Vector256<T> left, Vector256<T> right) => (UnzipEven(left, right), UnzipOdd(left, right));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<short> Lower, Vector256<short> Upper) Widen(Vector256<sbyte> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<ushort> Lower, Vector256<ushort> Upper) Widen(Vector256<byte> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<int> Lower, Vector256<int> Upper) Widen(Vector256<short> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<uint> Lower, Vector256<uint> Upper) Widen(Vector256<ushort> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<long> Lower, Vector256<long> Upper) Widen(Vector256<int> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<ulong> Lower, Vector256<ulong> Upper) Widen(Vector256<uint> source) => (WidenLower(source), WidenUpper(source));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (Vector256<double> Lower, Vector256<double> Upper) Widen(Vector256<float> source) => (WidenLower(source), WidenUpper(source));
	}
}
