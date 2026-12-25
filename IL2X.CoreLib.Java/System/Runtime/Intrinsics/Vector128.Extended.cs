using System.Numerics;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// The methods of <see cref="Vector128"/> that are written with its other methods: what kind of number an element is,
	/// searching, the forms of minimum and maximum, saturating arithmetic, functions, sequences, and the methods that
	/// move elements or change their size.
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
		private static Vector128<int> MagnitudeBits(Vector128<float> vector) => BitwiseAnd(vector.AsInt32(), Create(0x7FFFFFFF));

		private static Vector128<long> MagnitudeBits(Vector128<double> vector) => BitwiseAnd(vector.AsInt64(), Create(0x7FFFFFFFFFFFFFFF));

		/// <summary>All bits set for the elements that are zero, which for a floating point number is +0 and -0.</summary>
		public static Vector128<T> IsZero<T>(Vector128<T> vector) => Equals(vector, default);

		/// <summary>All bits set for the elements whose sign bit is clear. A NaN has a sign bit like every other number.</summary>
		public static Vector128<T> IsPositive<T>(Vector128<T> vector) => OnesComplement(IsNegative(vector));

		/// <summary>All bits set for the elements that are neither an infinity nor NaN. Every integer is finite.</summary>
		public static Vector128<T> IsFinite<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return Vector128<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an infinity of either sign.</summary>
		public static Vector128<T> IsInfinity<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		public static Vector128<T> IsPositiveInfinity<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		public static Vector128<T> IsNegativeInfinity<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(unchecked((int)0xFF800000))).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(unchecked((long)0xFFF0000000000000))).As<long, T>();
			return default;
		}

		/// <summary>All bits set for the floating point elements that are neither zero, subnormal, an infinity nor NaN, and for the integers that are not zero.</summary>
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
		public static Vector128<T> IsInteger<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsSingle()).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsDouble()).As<double, T>()));
			return Vector128<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an even integer.</summary>
		public static Vector128<T> IsEvenInteger<T>(Vector128<T> vector)
		{
			// half of an integer is computed without rounding, and it is an integer again exactly when the integer is even
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>()));
			return IsZero(BitwiseAnd(vector, Vector128<T>.One));
		}

		/// <summary>All bits set for the elements that are an odd integer.</summary>
		public static Vector128<T> IsOddInteger<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>())));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>())));
			return OnesComplement(IsZero(BitwiseAnd(vector, Vector128<T>.One)));
		}

		// ---- searching ----

		/// <summary>All bits set for the elements that have all bits set. A floating point element with all bits set is a NaN, so its bits are compared and not its value.</summary>
		private static Vector128<T> IsAllBitsSet<T>(Vector128<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Vector128<int>.AllBitsSet).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Vector128<long>.AllBitsSet).As<long, T>();
			return Equals(vector, Vector128<T>.AllBitsSet);
		}

		/// <summary>The index of the first element of a comparison result that is set, or -1.</summary>
		private static int FirstSet<T>(Vector128<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.TrailingZeroCount(bits);
		}

		/// <summary>The index of the last element of a comparison result that is set, or -1.</summary>
		private static int LastSet<T>(Vector128<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.Log2(bits);
		}

		/// <summary>Every element equals the value. Like every comparison of floating point numbers, NaN equals nothing and -0 equals +0.</summary>
		public static bool All<T>(Vector128<T> vector, T value) => EqualsAll(vector, Create(value));

		/// <summary>Every element has all bits set.</summary>
		public static bool AllWhereAllBitsSet<T>(Vector128<T> vector) => AllSet(vector);

		public static bool Any<T>(Vector128<T> vector, T value) => EqualsAny(vector, Create(value));

		public static bool AnyWhereAllBitsSet<T>(Vector128<T> vector) => AnySet(IsAllBitsSet(vector));

		public static bool None<T>(Vector128<T> vector, T value) => !EqualsAny(vector, Create(value));

		public static bool NoneWhereAllBitsSet<T>(Vector128<T> vector) => !AnySet(IsAllBitsSet(vector));

		/// <summary>The number of elements that equal the value.</summary>
		public static int Count<T>(Vector128<T> vector, T value) => BitOperations.PopCount(Equals(vector, Create(value)).ExtractMostSignificantBits());

		public static int CountWhereAllBitsSet<T>(Vector128<T> vector) => BitOperations.PopCount(IsAllBitsSet(vector).ExtractMostSignificantBits());

		/// <summary>The index of the first element that equals the value, or -1.</summary>
		public static int IndexOf<T>(Vector128<T> vector, T value) => FirstSet(Equals(vector, Create(value)));

		public static int IndexOfWhereAllBitsSet<T>(Vector128<T> vector) => FirstSet(IsAllBitsSet(vector));

		/// <summary>The index of the last element that equals the value, or -1.</summary>
		public static int LastIndexOf<T>(Vector128<T> vector, T value) => LastSet(Equals(vector, Create(value)));

		public static int LastIndexOfWhereAllBitsSet<T>(Vector128<T> vector) => LastSet(IsAllBitsSet(vector));

		// ---- minimum and maximum, the other forms ----

		/// <summary>The larger elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 maximumNumber).</summary>
		public static Vector128<T> MaxNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(right, left), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(right))), left, right);
			return Max(left, right);
		}

		/// <summary>The smaller elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 minimumNumber).</summary>
		public static Vector128<T> MinNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(left, right), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(left))), left, right);
			return Min(left, right);
		}

		/// <summary>All bits set where the magnitude of left is the larger one. The smallest number of a signed integer type has the largest magnitude of all.</summary>
		private static Vector128<T> GreaterMagnitude<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(sbyte)) return GreaterThan(Abs(left).AsByte(), Abs(right).AsByte()).As<byte, T>();
			if (typeof(T) == typeof(short)) return GreaterThan(Abs(left).AsUInt16(), Abs(right).AsUInt16()).As<ushort, T>();
			if (typeof(T) == typeof(int)) return GreaterThan(Abs(left).AsUInt32(), Abs(right).AsUInt32()).As<uint, T>();
			if (typeof(T) == typeof(long)) return GreaterThan(Abs(left).AsUInt64(), Abs(right).AsUInt64()).As<ulong, T>();
			return GreaterThan(Abs(left), Abs(right));
		}

		/// <summary>The elements with the larger magnitude; of two with the same magnitude the positive one. A NaN in either operand is the result.</summary>
		public static Vector128<T> MaxMagnitude<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the larger magnitude, where a NaN counts as a missing number.</summary>
		public static Vector128<T> MaxMagnitudeNumber<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude; of two with the same magnitude the negative one. A NaN in either operand is the result.</summary>
		public static Vector128<T> MinMagnitude<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude, where a NaN counts as a missing number.</summary>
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
		public static Vector128<T> ClampNative<T>(Vector128<T> value, Vector128<T> min, Vector128<T> max) => MinNative(MaxNative(value, min), max);

		// ---- arithmetic ----

		/// <summary>The sums; where the sum of two integers does not fit the element type, the result is the largest or the smallest number of the type. Floating point numbers are added as always.</summary>
		public static Vector128<T> AddSaturate<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Add(left, right);
			Vector128<T> sum = Add(left, right);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return BitwiseOr(sum, LessThan(sum, left));

			// the sum is wrong where both operands have the sign the sum does not have; the result there is the limit on the side of the operands
			Vector128<T> wrong = IsNegative(BitwiseAnd(Xor(left, sum), Xor(right, sum)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector128<T>.AllBitsSet, 1)), sum);
		}

		/// <summary>The differences; where the difference of two integers does not fit the element type, the result is the largest or the smallest number of the type.</summary>
		public static Vector128<T> SubtractSaturate<T>(Vector128<T> left, Vector128<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Subtract(left, right);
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
		public static Vector128<T> CopySign<T>(Vector128<T> value, Vector128<T> sign)
		{
			if (typeof(T) == typeof(float)) return ConditionalSelect(Create(-0.0f).As<float, T>(), sign, value);
			if (typeof(T) == typeof(double)) return ConditionalSelect(Create(-0.0).As<double, T>(), sign, value);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			return ConditionalSelect(IsNegative(Xor(value, sign)), Negate(value), value);
		}

		/// <summary>(left * right) + addend with one rounding, of the sum: the product is not rounded.</summary>
		public static Vector128<float> FusedMultiplyAdd(Vector128<float> left, Vector128<float> right, Vector128<float> addend)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.FusedMultiplyAdd(left.Get<float>(i), right.Get<float>(i), addend.Get<float>(i)));
			return result;
		}

		public static Vector128<double> FusedMultiplyAdd(Vector128<double> left, Vector128<double> right, Vector128<double> addend)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.FusedMultiplyAdd(left.Get<double>(i), right.Get<double>(i), addend.Get<double>(i)));
			return result;
		}

		/// <summary>
		/// (left * right) + addend, always fused. Deviation from .NET, where the product is rounded on a CPU without
		/// the instruction: here the result does not depend on the CPU, see <see cref="VectorElement.MultiplyAddEstimate"/>.
		/// </summary>
		public static Vector128<float> MultiplyAddEstimate(Vector128<float> left, Vector128<float> right, Vector128<float> addend) => FusedMultiplyAdd(left, right, addend);

		public static Vector128<double> MultiplyAddEstimate(Vector128<double> left, Vector128<double> right, Vector128<double> addend) => FusedMultiplyAdd(left, right, addend);

		/// <summary>x * (1 - amount) + y * amount, with the first product fused like .NET computes it on a CPU with the instruction.</summary>
		public static Vector128<float> Lerp(Vector128<float> x, Vector128<float> y, Vector128<float> amount) => FusedMultiplyAdd(x, Subtract(Vector128<float>.One, amount), Multiply(y, amount));

		public static Vector128<double> Lerp(Vector128<double> x, Vector128<double> y, Vector128<double> amount) => FusedMultiplyAdd(x, Subtract(Vector128<double>.One, amount), Multiply(y, amount));

		/// <summary>
		/// (degrees * pi) / 180, the formula of .NET 10 that <see cref="Vector4.DegreesToRadians"/> has here too. .NET 11
		/// computes it in another way, and its result can differ in the last bit.
		/// </summary>
		public static Vector128<float> DegreesToRadians(Vector128<float> degrees) => Divide(Multiply(degrees, Create(MathF.PI)), Create(180.0f));

		public static Vector128<double> DegreesToRadians(Vector128<double> degrees) => Divide(Multiply(degrees, Create(Math.PI)), Create(180.0));

		/// <summary>(radians * 180) / pi; see <see cref="DegreesToRadians(Vector128{float})"/>.</summary>
		public static Vector128<float> RadiansToDegrees(Vector128<float> radians) => Divide(Multiply(radians, Create(180.0f)), Create(MathF.PI));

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
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Sin(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Sin(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Sin(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Cos(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Cos(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Cos(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Cos(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Asin(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Asin(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Asin(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Asin(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Exp(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Exp(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Exp(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Exp(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Log(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Log(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Log(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Log(vector.Get<double>(i)));
			return result;
		}

		public static Vector128<float> Log2(Vector128<float> vector)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, MathF.Log2(vector.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Log2(Vector128<double> vector)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, Math.Log2(vector.Get<double>(i)));
			return result;
		}

		public static (Vector128<float> Sin, Vector128<float> Cos) SinCos(Vector128<float> vector) => (Sin(vector), Cos(vector));

		public static (Vector128<double> Sin, Vector128<double> Cos) SinCos(Vector128<double> vector) => (Sin(vector), Cos(vector));

		/// <summary>The length of the hypotenuse, Sqrt(x * x + y * y) without the overflow of the squares; an infinity in either operand is the result, also beside a NaN.</summary>
		public static Vector128<float> Hypot(Vector128<float> x, Vector128<float> y)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<float>.Count; i++) result.Set<float>(i, VectorElement.Hypot(x.Get<float>(i), y.Get<float>(i)));
			return result;
		}

		public static Vector128<double> Hypot(Vector128<double> x, Vector128<double> y)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, VectorElement.Hypot(x.Get<double>(i), y.Get<double>(i)));
			return result;
		}

		// ---- creation ----

		/// <summary>A vector whose elements are even, odd, even, odd and so on.</summary>
		public static Vector128<T> CreateAlternatingSequence<T>(T even, T odd)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, (i & 1) == 0 ? even : odd);
			return result;
		}

		/// <summary>A vector whose elements are initial, initial * multiplier, initial * multiplier * multiplier and so on. As in .NET, every element is initial times a power of the multiplier.</summary>
		public static Vector128<T> CreateGeometricSequence<T>(T initial, T multiplier)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, Scalar<T>.Multiply(initial, Scalar<T>.Power(multiplier, i)));
			return result;
		}

		/// <summary>A vector whose elements are 1 / start, 1 / (start + step), 1 / (start + 2 * step) and so on.</summary>
		public static Vector128<T> CreateHarmonicSequence<T>(T start, T step) => Divide(Vector128<T>.One, CreateSequence(start, step));

		// ---- memory ----

		/// <summary>Reads a vector at an aligned address. Deviation from .NET: the hint that the memory is not read again is not passed on.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector128<T> LoadAlignedNonTemporal<T>(T* source);

		/// <summary>Writes a vector to an aligned address. Deviation from .NET: the write goes through the cache like every other.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAlignedNonTemporal<T>(this Vector128<T> source, T* destination);

		// ---- conversion ----

		/// <summary>
		/// The elements as integers, rounded toward zero. A number the type cannot hold, and NaN, becomes the smallest number of
		/// the type, which is what the instruction of x86 gives. Deviation from .NET, where that result depends on the CPU.
		/// </summary>
		public static Vector128<long> ConvertToInt64Native(Vector128<double> vector)
		{
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) result.Set<long>(i, Saturating.ToInt64Native(vector.Get<double>(i)));
			return result;
		}

		/// <summary>The same as <see cref="ConvertToUInt32(Vector128{float})"/>, which is what .NET returns on x64. Deviation from .NET, where the result for a number out of range depends on the CPU.</summary>
		public static Vector128<uint> ConvertToUInt32Native(Vector128<float> vector) => ConvertToUInt32(vector);

		/// <summary>The same as <see cref="ConvertToUInt64(Vector128{double})"/>; see <see cref="ConvertToUInt32Native(Vector128{float})"/>.</summary>
		public static Vector128<ulong> ConvertToUInt64Native(Vector128<double> vector) => ConvertToUInt64(vector);

		// ---- shuffle ----
		//
		// Deviation from .NET, where an index out of range gives what the instruction of the CPU gives: here it gives 0, as Shuffle does.

		public static Vector128<sbyte> ShuffleNative(Vector128<sbyte> vector, Vector128<sbyte> indices) => Shuffle(vector, indices);

		public static Vector128<byte> ShuffleNative(Vector128<byte> vector, Vector128<byte> indices) => Shuffle(vector, indices);

		public static Vector128<short> ShuffleNative(Vector128<short> vector, Vector128<short> indices) => Shuffle(vector, indices);

		public static Vector128<ushort> ShuffleNative(Vector128<ushort> vector, Vector128<ushort> indices) => Shuffle(vector, indices);

		public static Vector128<int> ShuffleNative(Vector128<int> vector, Vector128<int> indices) => Shuffle(vector, indices);

		public static Vector128<uint> ShuffleNative(Vector128<uint> vector, Vector128<uint> indices) => Shuffle(vector, indices);

		public static Vector128<long> ShuffleNative(Vector128<long> vector, Vector128<long> indices) => Shuffle(vector, indices);

		public static Vector128<ulong> ShuffleNative(Vector128<ulong> vector, Vector128<ulong> indices) => Shuffle(vector, indices);

		public static Vector128<float> ShuffleNative(Vector128<float> vector, Vector128<int> indices) => Shuffle(vector, indices);

		public static Vector128<double> ShuffleNative(Vector128<double> vector, Vector128<long> indices) => Shuffle(vector, indices);

		// ---- the order of the elements ----

		/// <summary>The elements in the opposite order.</summary>
		public static Vector128<T> Reverse<T>(Vector128<T> vector)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, vector.Get<T>(Vector128<T>.Count - 1 - i));
			return result;
		}

		/// <summary>The lower halves of the two vectors, their elements in turn: left 0, right 0, left 1, right 1 and so on.</summary>
		public static Vector128<T> ZipLower<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, (i & 1) == 0 ? left.Get<T>(i / 2) : right.Get<T>(i / 2));
			return result;
		}

		/// <summary>The upper halves of the two vectors, their elements in turn.</summary>
		public static Vector128<T> ZipUpper<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, (i & 1) == 0 ? left.Get<T>(Vector128<T>.Count / 2 + i / 2) : right.Get<T>(Vector128<T>.Count / 2 + i / 2));
			return result;
		}

		/// <summary>The elements 0, 2, 4 and so on of left, then those of right.</summary>
		public static Vector128<T> UnzipEven<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, 2 * i < Vector128<T>.Count ? left.Get<T>(2 * i) : right.Get<T>(2 * i - Vector128<T>.Count));
			return result;
		}

		/// <summary>The elements 1, 3, 5 and so on of left, then those of right.</summary>
		public static Vector128<T> UnzipOdd<T>(Vector128<T> left, Vector128<T> right)
		{
			Vector128<T> result = default;
			for (int i = 0; i < Vector128<T>.Count; i++) result.Set<T>(i, 2 * i + 1 < Vector128<T>.Count ? left.Get<T>(2 * i + 1) : right.Get<T>(2 * i + 1 - Vector128<T>.Count));
			return result;
		}

		/// <summary>The lower half of left and the lower half of right.</summary>
		public static Vector128<T> ConcatLowerLower<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._lower, right._lower);

		/// <summary>The lower half of left and the upper half of right.</summary>
		public static Vector128<T> ConcatLowerUpper<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._lower, right._upper);

		/// <summary>The upper half of left and the lower half of right.</summary>
		public static Vector128<T> ConcatUpperLower<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._upper, right._lower);

		/// <summary>The upper half of left and the upper half of right.</summary>
		public static Vector128<T> ConcatUpperUpper<T>(Vector128<T> left, Vector128<T> right) => new Vector128<T>(left._upper, right._upper);

		// ---- the size of the elements ----

		/// <summary>The elements of both vectors with half as many bits each: the upper bits are dropped, and a double is rounded to a float.</summary>
		public static Vector128<sbyte> Narrow(Vector128<short> lower, Vector128<short> upper)
		{
			// the bytes that are dropped are cleared, so that the instruction, which narrows with saturation, has nothing to saturate
			Vector128<sbyte> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++)
			{
				result.Set<sbyte>(i, (sbyte)lower.Get<short>(i));
				result.Set<sbyte>(i + Vector128<short>.Count, (sbyte)upper.Get<short>(i));
			}
			return result;
		}

		public static Vector128<byte> Narrow(Vector128<ushort> lower, Vector128<ushort> upper)
		{
			Vector128<byte> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++)
			{
				result.Set<byte>(i, (byte)lower.Get<ushort>(i));
				result.Set<byte>(i + Vector128<ushort>.Count, (byte)upper.Get<ushort>(i));
			}
			return result;
		}

		public static Vector128<short> Narrow(Vector128<int> lower, Vector128<int> upper)
		{
			// the lower half of every element is sign extended, so that the instruction, which narrows with saturation, has nothing to saturate
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++)
			{
				result.Set<short>(i, (short)lower.Get<int>(i));
				result.Set<short>(i + Vector128<int>.Count, (short)upper.Get<int>(i));
			}
			return result;
		}

		public static Vector128<ushort> Narrow(Vector128<uint> lower, Vector128<uint> upper)
		{
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++)
			{
				result.Set<ushort>(i, (ushort)lower.Get<uint>(i));
				result.Set<ushort>(i + Vector128<uint>.Count, (ushort)upper.Get<uint>(i));
			}
			return result;
		}

		public static Vector128<int> Narrow(Vector128<long> lower, Vector128<long> upper)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++)
			{
				result.Set<int>(i, (int)lower.Get<long>(i));
				result.Set<int>(i + Vector128<long>.Count, (int)upper.Get<long>(i));
			}
			return result;
		}

		public static Vector128<uint> Narrow(Vector128<ulong> lower, Vector128<ulong> upper)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++)
			{
				result.Set<uint>(i, (uint)lower.Get<ulong>(i));
				result.Set<uint>(i + Vector128<ulong>.Count, (uint)upper.Get<ulong>(i));
			}
			return result;
		}

		public static Vector128<float> Narrow(Vector128<double> lower, Vector128<double> upper)
		{
			Vector128<float> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++)
			{
				result.Set<float>(i, (float)lower.Get<double>(i));
				result.Set<float>(i + Vector128<double>.Count, (float)upper.Get<double>(i));
			}
			return result;
		}

		/// <summary>The elements of both vectors with half as many bits each: a number the smaller type cannot hold becomes its largest or its smallest number.</summary>
		public static Vector128<sbyte> NarrowWithSaturation(Vector128<short> lower, Vector128<short> upper)
		{
			Vector128<sbyte> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++)
			{
				short value = lower.Get<short>(i);
				result.Set<sbyte>(i, value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value);
				value = upper.Get<short>(i);
				result.Set<sbyte>(i + Vector128<short>.Count, value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value);
			}
			return result;
		}

		public static Vector128<byte> NarrowWithSaturation(Vector128<ushort> lower, Vector128<ushort> upper)
		{
			Vector128<byte> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++)
			{
				ushort value = lower.Get<ushort>(i);
				result.Set<byte>(i, value > byte.MaxValue ? byte.MaxValue : (byte)value);
				value = upper.Get<ushort>(i);
				result.Set<byte>(i + Vector128<ushort>.Count, value > byte.MaxValue ? byte.MaxValue : (byte)value);
			}
			return result;
		}

		public static Vector128<short> NarrowWithSaturation(Vector128<int> lower, Vector128<int> upper)
		{
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++)
			{
				int value = lower.Get<int>(i);
				result.Set<short>(i, value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value);
				value = upper.Get<int>(i);
				result.Set<short>(i + Vector128<int>.Count, value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value);
			}
			return result;
		}

		public static Vector128<ushort> NarrowWithSaturation(Vector128<uint> lower, Vector128<uint> upper)
		{
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++)
			{
				uint value = lower.Get<uint>(i);
				result.Set<ushort>(i, value > ushort.MaxValue ? ushort.MaxValue : (ushort)value);
				value = upper.Get<uint>(i);
				result.Set<ushort>(i + Vector128<uint>.Count, value > ushort.MaxValue ? ushort.MaxValue : (ushort)value);
			}
			return result;
		}

		public static Vector128<int> NarrowWithSaturation(Vector128<long> lower, Vector128<long> upper)
		{
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++)
			{
				long value = lower.Get<long>(i);
				result.Set<int>(i, value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value);
				value = upper.Get<long>(i);
				result.Set<int>(i + Vector128<long>.Count, value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value);
			}
			return result;
		}

		public static Vector128<uint> NarrowWithSaturation(Vector128<ulong> lower, Vector128<ulong> upper)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++)
			{
				ulong value = lower.Get<ulong>(i);
				result.Set<uint>(i, value > uint.MaxValue ? uint.MaxValue : (uint)value);
				value = upper.Get<ulong>(i);
				result.Set<uint>(i + Vector128<ulong>.Count, value > uint.MaxValue ? uint.MaxValue : (uint)value);
			}
			return result;
		}

		public static Vector128<float> NarrowWithSaturation(Vector128<double> lower, Vector128<double> upper) => Narrow(lower, upper);

		/// <summary>The lower half of the elements with twice as many bits each.</summary>
		public static Vector128<short> WidenLower(Vector128<sbyte> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++) result.Set<short>(i, source.Get<sbyte>(i));
			return result;
		}

		public static Vector128<ushort> WidenLower(Vector128<byte> source)
		{
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++) result.Set<ushort>(i, source.Get<byte>(i));
			return result;
		}

		public static Vector128<int> WidenLower(Vector128<short> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) result.Set<int>(i, source.Get<short>(i));
			return result;
		}

		public static Vector128<uint> WidenLower(Vector128<ushort> source)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++) result.Set<uint>(i, source.Get<ushort>(i));
			return result;
		}

		public static Vector128<long> WidenLower(Vector128<int> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) result.Set<long>(i, source.Get<int>(i));
			return result;
		}

		public static Vector128<ulong> WidenLower(Vector128<uint> source)
		{
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++) result.Set<ulong>(i, source.Get<uint>(i));
			return result;
		}

		public static Vector128<double> WidenLower(Vector128<float> source)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, source.Get<float>(i));
			return result;
		}

		/// <summary>The upper half of the elements with twice as many bits each.</summary>
		public static Vector128<short> WidenUpper(Vector128<sbyte> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			Vector128<short> result = default;
			for (int i = 0; i < Vector128<short>.Count; i++) result.Set<short>(i, source.Get<sbyte>(i + Vector128<short>.Count));
			return result;
		}

		public static Vector128<ushort> WidenUpper(Vector128<byte> source)
		{
			Vector128<ushort> result = default;
			for (int i = 0; i < Vector128<ushort>.Count; i++) result.Set<ushort>(i, source.Get<byte>(i + Vector128<ushort>.Count));
			return result;
		}

		public static Vector128<int> WidenUpper(Vector128<short> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			Vector128<int> result = default;
			for (int i = 0; i < Vector128<int>.Count; i++) result.Set<int>(i, source.Get<short>(i + Vector128<int>.Count));
			return result;
		}

		public static Vector128<uint> WidenUpper(Vector128<ushort> source)
		{
			Vector128<uint> result = default;
			for (int i = 0; i < Vector128<uint>.Count; i++) result.Set<uint>(i, source.Get<ushort>(i + Vector128<uint>.Count));
			return result;
		}

		public static Vector128<long> WidenUpper(Vector128<int> source)
		{
			// the upper half of every element is the sign of the lower one: all bits set where zero is greater
			Vector128<long> result = default;
			for (int i = 0; i < Vector128<long>.Count; i++) result.Set<long>(i, source.Get<int>(i + Vector128<long>.Count));
			return result;
		}

		public static Vector128<ulong> WidenUpper(Vector128<uint> source)
		{
			Vector128<ulong> result = default;
			for (int i = 0; i < Vector128<ulong>.Count; i++) result.Set<ulong>(i, source.Get<uint>(i + Vector128<ulong>.Count));
			return result;
		}

		public static Vector128<double> WidenUpper(Vector128<float> source)
		{
			Vector128<double> result = default;
			for (int i = 0; i < Vector128<double>.Count; i++) result.Set<double>(i, source.Get<float>(i + Vector128<double>.Count));
			return result;
		}

		/// <summary>Both halves of the vectors with their elements in turn.</summary>
		public static (Vector128<T> Lower, Vector128<T> Upper) Zip<T>(Vector128<T> left, Vector128<T> right) => (ZipLower(left, right), ZipUpper(left, right));

		/// <summary>The elements with an even index of both vectors, and those with an odd index.</summary>
		public static (Vector128<T> Even, Vector128<T> Odd) Unzip<T>(Vector128<T> left, Vector128<T> right) => (UnzipEven(left, right), UnzipOdd(left, right));

		public static (Vector128<short> Lower, Vector128<short> Upper) Widen(Vector128<sbyte> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector128<ushort> Lower, Vector128<ushort> Upper) Widen(Vector128<byte> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector128<int> Lower, Vector128<int> Upper) Widen(Vector128<short> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector128<uint> Lower, Vector128<uint> Upper) Widen(Vector128<ushort> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector128<long> Lower, Vector128<long> Upper) Widen(Vector128<int> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector128<ulong> Lower, Vector128<ulong> Upper) Widen(Vector128<uint> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector128<double> Lower, Vector128<double> Upper) Widen(Vector128<float> source) => (WidenLower(source), WidenUpper(source));
	}
}
