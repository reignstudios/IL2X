using System.Numerics;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// The methods of <see cref="Vector64"/> that are written with its other methods: what kind of number an element is,
	/// searching, the forms of minimum and maximum, saturating arithmetic, functions, sequences, and the methods that
	/// move elements or change their size.
	///
	/// Up to the methods that move elements, this file is the same text as <c>Vector128.Extended.cs</c>, <c>Vector256.Extended.cs</c>, <c>Vector512.Extended.cs</c>
	/// with the name of the type replaced: a change to one of them is made in all four. The methods that move elements
	/// are written out here.
	///
	/// Deviations from .NET: the overloads for nint and nuint are missing, see <see cref="Vector64{T}"/>.
	/// </summary>
	public static unsafe partial class Vector64
	{
		// ---- what kind of number an element is ----

		/// <summary>The bits of a floating point number without its sign, as an integer: two of them compare like the magnitudes of the numbers.</summary>
		private static Vector64<int> MagnitudeBits(Vector64<float> vector) => BitwiseAnd(vector.AsInt32(), Create(0x7FFFFFFF));

		private static Vector64<long> MagnitudeBits(Vector64<double> vector) => BitwiseAnd(vector.AsInt64(), Create(0x7FFFFFFFFFFFFFFF));

		/// <summary>All bits set for the elements that are zero, which for a floating point number is +0 and -0.</summary>
		public static Vector64<T> IsZero<T>(Vector64<T> vector) => Equals(vector, default);

		/// <summary>All bits set for the elements whose sign bit is clear. A NaN has a sign bit like every other number.</summary>
		public static Vector64<T> IsPositive<T>(Vector64<T> vector) => OnesComplement(IsNegative(vector));

		/// <summary>All bits set for the elements that are neither an infinity nor NaN. Every integer is finite.</summary>
		public static Vector64<T> IsFinite<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return LessThan(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return LessThan(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return Vector64<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an infinity of either sign.</summary>
		public static Vector64<T> IsInfinity<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(MagnitudeBits(vector.AsSingle()), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(MagnitudeBits(vector.AsDouble()), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		public static Vector64<T> IsPositiveInfinity<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(0x7F800000)).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(0x7FF0000000000000)).As<long, T>();
			return default;
		}

		public static Vector64<T> IsNegativeInfinity<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Create(unchecked((int)0xFF800000))).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Create(unchecked((long)0xFFF0000000000000))).As<long, T>();
			return default;
		}

		/// <summary>All bits set for the floating point elements that are neither zero, subnormal, an infinity nor NaN, and for the integers that are not zero.</summary>
		public static Vector64<T> IsNormal<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float))
			{
				Vector64<int> bits = MagnitudeBits(vector.AsSingle());
				return BitwiseAnd(GreaterThan(bits, Create(0x007FFFFF)), LessThan(bits, Create(0x7F800000))).As<int, T>();
			}
			if (typeof(T) == typeof(double))
			{
				Vector64<long> bits = MagnitudeBits(vector.AsDouble());
				return BitwiseAnd(GreaterThan(bits, Create(0x000FFFFFFFFFFFFF)), LessThan(bits, Create(0x7FF0000000000000))).As<long, T>();
			}
			return OnesComplement(IsZero(vector));
		}

		/// <summary>All bits set for the floating point elements that are smaller than the smallest normal number and not zero. No integer is subnormal.</summary>
		public static Vector64<T> IsSubnormal<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float))
			{
				Vector64<int> bits = MagnitudeBits(vector.AsSingle());
				return BitwiseAnd(GreaterThan(bits, default), LessThan(bits, Create(0x00800000))).As<int, T>();
			}
			if (typeof(T) == typeof(double))
			{
				Vector64<long> bits = MagnitudeBits(vector.AsDouble());
				return BitwiseAnd(GreaterThan(bits, default), LessThan(bits, Create(0x0010000000000000))).As<long, T>();
			}
			return default;
		}

		/// <summary>All bits set for the elements that have no fraction; an infinity and NaN are no integers.</summary>
		public static Vector64<T> IsInteger<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsSingle()).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsFinite(vector), Equals(vector, Truncate(vector.AsDouble()).As<double, T>()));
			return Vector64<T>.AllBitsSet;
		}

		/// <summary>All bits set for the elements that are an even integer.</summary>
		public static Vector64<T> IsEvenInteger<T>(Vector64<T> vector)
		{
			// half of an integer is computed without rounding, and it is an integer again exactly when the integer is even
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>()));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>()));
			return IsZero(BitwiseAnd(vector, Vector64<T>.One));
		}

		/// <summary>All bits set for the elements that are an odd integer.</summary>
		public static Vector64<T> IsOddInteger<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsSingle(), Create(0.5f)).As<float, T>())));
			if (typeof(T) == typeof(double)) return BitwiseAnd(IsInteger(vector), OnesComplement(IsInteger(Multiply(vector.AsDouble(), Create(0.5)).As<double, T>())));
			return OnesComplement(IsZero(BitwiseAnd(vector, Vector64<T>.One)));
		}

		// ---- searching ----

		/// <summary>All bits set for the elements that have all bits set. A floating point element with all bits set is a NaN, so its bits are compared and not its value.</summary>
		private static Vector64<T> IsAllBitsSet<T>(Vector64<T> vector)
		{
			if (typeof(T) == typeof(float)) return Equals(vector.AsInt32(), Vector64<int>.AllBitsSet).As<int, T>();
			if (typeof(T) == typeof(double)) return Equals(vector.AsInt64(), Vector64<long>.AllBitsSet).As<long, T>();
			return Equals(vector, Vector64<T>.AllBitsSet);
		}

		/// <summary>The index of the first element of a comparison result that is set, or -1.</summary>
		private static int FirstSet<T>(Vector64<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.TrailingZeroCount(bits);
		}

		/// <summary>The index of the last element of a comparison result that is set, or -1.</summary>
		private static int LastSet<T>(Vector64<T> mask)
		{
			uint bits = mask.ExtractMostSignificantBits();
			return bits == 0 ? -1 : BitOperations.Log2(bits);
		}

		/// <summary>Every element equals the value. Like every comparison of floating point numbers, NaN equals nothing and -0 equals +0.</summary>
		public static bool All<T>(Vector64<T> vector, T value) => EqualsAll(vector, Create(value));

		/// <summary>Every element has all bits set.</summary>
		public static bool AllWhereAllBitsSet<T>(Vector64<T> vector) => AllSet(vector);

		public static bool Any<T>(Vector64<T> vector, T value) => EqualsAny(vector, Create(value));

		public static bool AnyWhereAllBitsSet<T>(Vector64<T> vector) => AnySet(IsAllBitsSet(vector));

		public static bool None<T>(Vector64<T> vector, T value) => !EqualsAny(vector, Create(value));

		public static bool NoneWhereAllBitsSet<T>(Vector64<T> vector) => !AnySet(IsAllBitsSet(vector));

		/// <summary>The number of elements that equal the value.</summary>
		public static int Count<T>(Vector64<T> vector, T value) => BitOperations.PopCount(Equals(vector, Create(value)).ExtractMostSignificantBits());

		public static int CountWhereAllBitsSet<T>(Vector64<T> vector) => BitOperations.PopCount(IsAllBitsSet(vector).ExtractMostSignificantBits());

		/// <summary>The index of the first element that equals the value, or -1.</summary>
		public static int IndexOf<T>(Vector64<T> vector, T value) => FirstSet(Equals(vector, Create(value)));

		public static int IndexOfWhereAllBitsSet<T>(Vector64<T> vector) => FirstSet(IsAllBitsSet(vector));

		/// <summary>The index of the last element that equals the value, or -1.</summary>
		public static int LastIndexOf<T>(Vector64<T> vector, T value) => LastSet(Equals(vector, Create(value)));

		public static int LastIndexOfWhereAllBitsSet<T>(Vector64<T> vector) => LastSet(IsAllBitsSet(vector));

		// ---- minimum and maximum, the other forms ----

		/// <summary>The larger elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 maximumNumber).</summary>
		public static Vector64<T> MaxNumber<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(right, left), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(right))), left, right);
			return Max(left, right);
		}

		/// <summary>The smaller elements, where a NaN counts as a missing number: the other operand is the result (IEEE 754 minimumNumber).</summary>
		public static Vector64<T> MinNumber<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return ConditionalSelect(BitwiseOr(BitwiseOr(LessThan(left, right), IsNaN(right)), BitwiseAnd(Equals(left, right), IsNegative(left))), left, right);
			return Min(left, right);
		}

		/// <summary>All bits set where the magnitude of left is the larger one. The smallest number of a signed integer type has the largest magnitude of all.</summary>
		private static Vector64<T> GreaterMagnitude<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(sbyte)) return GreaterThan(Abs(left).AsByte(), Abs(right).AsByte()).As<byte, T>();
			if (typeof(T) == typeof(short)) return GreaterThan(Abs(left).AsUInt16(), Abs(right).AsUInt16()).As<ushort, T>();
			if (typeof(T) == typeof(int)) return GreaterThan(Abs(left).AsUInt32(), Abs(right).AsUInt32()).As<uint, T>();
			if (typeof(T) == typeof(long)) return GreaterThan(Abs(left).AsUInt64(), Abs(right).AsUInt64()).As<ulong, T>();
			return GreaterThan(Abs(left), Abs(right));
		}

		/// <summary>The elements with the larger magnitude; of two with the same magnitude the positive one. A NaN in either operand is the result.</summary>
		public static Vector64<T> MaxMagnitude<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the larger magnitude, where a NaN counts as a missing number.</summary>
		public static Vector64<T> MaxMagnitudeNumber<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Max(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(left, right), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsPositive(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude; of two with the same magnitude the negative one. A NaN in either operand is the result.</summary>
		public static Vector64<T> MinMagnitude<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(left)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>The elements with the smaller magnitude, where a NaN counts as a missing number.</summary>
		public static Vector64<T> MinMagnitudeNumber<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Min(left, right);
			return ConditionalSelect(BitwiseOr(BitwiseOr(GreaterMagnitude(right, left), IsNaN(right)), BitwiseAnd(Equals(Abs(left), Abs(right)), IsNegative(left))), left, right);
		}

		/// <summary>
		/// The value held between min and max with <see cref="MinNative{T}(Vector64{T}, Vector64{T})"/> and
		/// <see cref="MaxNative{T}(Vector64{T}, Vector64{T})"/>: a NaN becomes min. Deviation from .NET, where the result for
		/// NaN and for zeros of different sign depends on the CPU.
		/// </summary>
		public static Vector64<T> ClampNative<T>(Vector64<T> value, Vector64<T> min, Vector64<T> max) => MinNative(MaxNative(value, min), max);

		// ---- arithmetic ----

		/// <summary>The sums; where the sum of two integers does not fit the element type, the result is the largest or the smallest number of the type. Floating point numbers are added as always.</summary>
		public static Vector64<T> AddSaturate<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Add(left, right);
			Vector64<T> sum = Add(left, right);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return BitwiseOr(sum, LessThan(sum, left));

			// the sum is wrong where both operands have the sign the sum does not have; the result there is the limit on the side of the operands
			Vector64<T> wrong = IsNegative(BitwiseAnd(Xor(left, sum), Xor(right, sum)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector64<T>.AllBitsSet, 1)), sum);
		}

		/// <summary>The differences; where the difference of two integers does not fit the element type, the result is the largest or the smallest number of the type.</summary>
		public static Vector64<T> SubtractSaturate<T>(Vector64<T> left, Vector64<T> right)
		{
			if (typeof(T) == typeof(float) || typeof(T) == typeof(double)) return Subtract(left, right);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return Subtract(left, Min(left, right));

			// the difference is wrong where the operands have different signs and the difference has not the sign of left
			Vector64<T> difference = Subtract(left, right);
			Vector64<T> wrong = IsNegative(BitwiseAnd(Xor(left, right), Xor(left, difference)));
			return ConditionalSelect(wrong, Xor(IsNegative(left), ShiftRightLogical(Vector64<T>.AllBitsSet, 1)), difference);
		}

		/// <summary>
		/// The value with the sign of the other operand. For integers the value is negated where the signs differ, without a
		/// check: the smallest number of the type stays what it is, as in .NET.
		/// </summary>
		public static Vector64<T> CopySign<T>(Vector64<T> value, Vector64<T> sign)
		{
			if (typeof(T) == typeof(float)) return ConditionalSelect(Create(-0.0f).As<float, T>(), sign, value);
			if (typeof(T) == typeof(double)) return ConditionalSelect(Create(-0.0).As<double, T>(), sign, value);
			if (typeof(T) == typeof(byte) || typeof(T) == typeof(ushort) || typeof(T) == typeof(uint) || typeof(T) == typeof(ulong)) return value;
			return ConditionalSelect(IsNegative(Xor(value, sign)), Negate(value), value);
		}

		/// <summary>(left * right) + addend with one rounding, of the sum: the product is not rounded.</summary>
		public static Vector64<float> FusedMultiplyAdd(Vector64<float> left, Vector64<float> right, Vector64<float> addend)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.FusedMultiplyAdd(left.Get<float>(i), right.Get<float>(i), addend.Get<float>(i)));
			return result;
		}

		public static Vector64<double> FusedMultiplyAdd(Vector64<double> left, Vector64<double> right, Vector64<double> addend)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.FusedMultiplyAdd(left.Get<double>(i), right.Get<double>(i), addend.Get<double>(i)));
			return result;
		}

		/// <summary>
		/// (left * right) + addend, always fused. Deviation from .NET, where the product is rounded on a CPU without
		/// the instruction: here the result does not depend on the CPU, see <see cref="VectorElement.MultiplyAddEstimate"/>.
		/// </summary>
		public static Vector64<float> MultiplyAddEstimate(Vector64<float> left, Vector64<float> right, Vector64<float> addend) => FusedMultiplyAdd(left, right, addend);

		public static Vector64<double> MultiplyAddEstimate(Vector64<double> left, Vector64<double> right, Vector64<double> addend) => FusedMultiplyAdd(left, right, addend);

		/// <summary>x * (1 - amount) + y * amount, with the first product fused like .NET computes it on a CPU with the instruction.</summary>
		public static Vector64<float> Lerp(Vector64<float> x, Vector64<float> y, Vector64<float> amount) => FusedMultiplyAdd(x, Subtract(Vector64<float>.One, amount), Multiply(y, amount));

		public static Vector64<double> Lerp(Vector64<double> x, Vector64<double> y, Vector64<double> amount) => FusedMultiplyAdd(x, Subtract(Vector64<double>.One, amount), Multiply(y, amount));

		/// <summary>
		/// (degrees * pi) / 180, the formula of .NET 10 that <see cref="Vector4.DegreesToRadians"/> has here too. .NET 11
		/// computes it in another way, and its result can differ in the last bit.
		/// </summary>
		public static Vector64<float> DegreesToRadians(Vector64<float> degrees) => Divide(Multiply(degrees, Create(MathF.PI)), Create(180.0f));

		public static Vector64<double> DegreesToRadians(Vector64<double> degrees) => Divide(Multiply(degrees, Create(Math.PI)), Create(180.0));

		/// <summary>(radians * 180) / pi; see <see cref="DegreesToRadians(Vector64{float})"/>.</summary>
		public static Vector64<float> RadiansToDegrees(Vector64<float> radians) => Divide(Multiply(radians, Create(180.0f)), Create(MathF.PI));

		public static Vector64<double> RadiansToDegrees(Vector64<double> radians) => Divide(Multiply(radians, Create(180.0)), Create(Math.PI));

		/// <summary>The elements rounded to integers in the given way.</summary>
		public static Vector64<float> Round(Vector64<float> vector, MidpointRounding mode)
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

		public static Vector64<double> Round(Vector64<double> vector, MidpointRounding mode)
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

		public static Vector64<float> Sin(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Sin(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Sin(Vector64<double> vector)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.Sin(vector.Get<double>(i)));
			return result;
		}

		public static Vector64<float> Cos(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Cos(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Cos(Vector64<double> vector)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.Cos(vector.Get<double>(i)));
			return result;
		}

		public static Vector64<float> Asin(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Asin(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Asin(Vector64<double> vector)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.Asin(vector.Get<double>(i)));
			return result;
		}

		public static Vector64<float> Exp(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Exp(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Exp(Vector64<double> vector)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.Exp(vector.Get<double>(i)));
			return result;
		}

		public static Vector64<float> Log(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Log(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Log(Vector64<double> vector)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.Log(vector.Get<double>(i)));
			return result;
		}

		public static Vector64<float> Log2(Vector64<float> vector)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, MathF.Log2(vector.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Log2(Vector64<double> vector)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, Math.Log2(vector.Get<double>(i)));
			return result;
		}

		public static (Vector64<float> Sin, Vector64<float> Cos) SinCos(Vector64<float> vector) => (Sin(vector), Cos(vector));

		public static (Vector64<double> Sin, Vector64<double> Cos) SinCos(Vector64<double> vector) => (Sin(vector), Cos(vector));

		/// <summary>The length of the hypotenuse, Sqrt(x * x + y * y) without the overflow of the squares; an infinity in either operand is the result, also beside a NaN.</summary>
		public static Vector64<float> Hypot(Vector64<float> x, Vector64<float> y)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<float>.Count; i++) result.Set<float>(i, VectorElement.Hypot(x.Get<float>(i), y.Get<float>(i)));
			return result;
		}

		public static Vector64<double> Hypot(Vector64<double> x, Vector64<double> y)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, VectorElement.Hypot(x.Get<double>(i), y.Get<double>(i)));
			return result;
		}

		// ---- creation ----

		/// <summary>A vector whose elements are even, odd, even, odd and so on.</summary>
		public static Vector64<T> CreateAlternatingSequence<T>(T even, T odd)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, (i & 1) == 0 ? even : odd);
			return result;
		}

		/// <summary>A vector whose elements are initial, initial * multiplier, initial * multiplier * multiplier and so on. As in .NET, every element is initial times a power of the multiplier.</summary>
		public static Vector64<T> CreateGeometricSequence<T>(T initial, T multiplier)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, Scalar<T>.Multiply(initial, Scalar<T>.Power(multiplier, i)));
			return result;
		}

		/// <summary>A vector whose elements are 1 / start, 1 / (start + step), 1 / (start + 2 * step) and so on.</summary>
		public static Vector64<T> CreateHarmonicSequence<T>(T start, T step) => Divide(Vector64<T>.One, CreateSequence(start, step));

		// ---- memory ----

		/// <summary>Reads a vector at an aligned address. Deviation from .NET: the hint that the memory is not read again is not passed on.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Vector64<T> LoadAlignedNonTemporal<T>(T* source);

		/// <summary>Writes a vector to an aligned address. Deviation from .NET: the write goes through the cache like every other.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAlignedNonTemporal<T>(this Vector64<T> source, T* destination);

		// ---- conversion ----

		/// <summary>
		/// The elements as integers, rounded toward zero. A number the type cannot hold, and NaN, becomes the smallest number of
		/// the type, which is what the instruction of x86 gives. Deviation from .NET, where that result depends on the CPU.
		/// </summary>
		public static Vector64<long> ConvertToInt64Native(Vector64<double> vector)
		{
			Vector64<long> result = default;
			for (int i = 0; i < Vector64<long>.Count; i++) result.Set<long>(i, Saturating.ToInt64Native(vector.Get<double>(i)));
			return result;
		}

		/// <summary>The same as <see cref="ConvertToUInt32(Vector64{float})"/>, which is what .NET returns on x64. Deviation from .NET, where the result for a number out of range depends on the CPU.</summary>
		public static Vector64<uint> ConvertToUInt32Native(Vector64<float> vector) => ConvertToUInt32(vector);

		/// <summary>The same as <see cref="ConvertToUInt64(Vector64{double})"/>; see <see cref="ConvertToUInt32Native(Vector64{float})"/>.</summary>
		public static Vector64<ulong> ConvertToUInt64Native(Vector64<double> vector) => ConvertToUInt64(vector);

		// ---- shuffle ----
		//
		// Deviation from .NET, where an index out of range gives what the instruction of the CPU gives: here it gives 0, as Shuffle does.

		public static Vector64<sbyte> ShuffleNative(Vector64<sbyte> vector, Vector64<sbyte> indices) => Shuffle(vector, indices);

		public static Vector64<byte> ShuffleNative(Vector64<byte> vector, Vector64<byte> indices) => Shuffle(vector, indices);

		public static Vector64<short> ShuffleNative(Vector64<short> vector, Vector64<short> indices) => Shuffle(vector, indices);

		public static Vector64<ushort> ShuffleNative(Vector64<ushort> vector, Vector64<ushort> indices) => Shuffle(vector, indices);

		public static Vector64<int> ShuffleNative(Vector64<int> vector, Vector64<int> indices) => Shuffle(vector, indices);

		public static Vector64<uint> ShuffleNative(Vector64<uint> vector, Vector64<uint> indices) => Shuffle(vector, indices);

		public static Vector64<float> ShuffleNative(Vector64<float> vector, Vector64<int> indices) => Shuffle(vector, indices);

		// ---- the order of the elements ----

		/// <summary>The elements in the opposite order.</summary>
		public static Vector64<T> Reverse<T>(Vector64<T> vector)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, vector.Get<T>(Vector64<T>.Count - 1 - i));
			return result;
		}

		/// <summary>The lower halves of the two vectors, their elements in turn: left 0, right 0, left 1, right 1 and so on.</summary>
		public static Vector64<T> ZipLower<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, (i & 1) == 0 ? left.Get<T>(i / 2) : right.Get<T>(i / 2));
			return result;
		}

		/// <summary>The upper halves of the two vectors, their elements in turn.</summary>
		public static Vector64<T> ZipUpper<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, (i & 1) == 0 ? left.Get<T>(Vector64<T>.Count / 2 + i / 2) : right.Get<T>(Vector64<T>.Count / 2 + i / 2));
			return result;
		}

		/// <summary>The elements 0, 2, 4 and so on of left, then those of right. A vector of one element has an even element and no odd one, as in .NET.</summary>
		public static Vector64<T> UnzipEven<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, 2 * i < Vector64<T>.Count ? left.Get<T>(2 * i) : right.Get<T>(2 * i - Vector64<T>.Count));
			return result;
		}

		/// <summary>The elements 1, 3, 5 and so on of left, then those of right.</summary>
		public static Vector64<T> UnzipOdd<T>(Vector64<T> left, Vector64<T> right)
		{
			if (Vector64<T>.Count == 1) return default;
			Vector64<T> result = default;
			for (int i = 0; i < Vector64<T>.Count; i++) result.Set<T>(i, 2 * i + 1 < Vector64<T>.Count ? left.Get<T>(2 * i + 1) : right.Get<T>(2 * i + 1 - Vector64<T>.Count));
			return result;
		}

		// The halves of a vector of 64 bits are its two halves of 32 bits, also where it has one element only: that is what .NET returns.

		/// <summary>The lower half of left and the lower half of right.</summary>
		public static Vector64<T> ConcatLowerLower<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			result.Set<uint>(0, left.Get<uint>(0));
			result.Set<uint>(1, right.Get<uint>(0));
			return result;
		}

		/// <summary>The lower half of left and the upper half of right.</summary>
		public static Vector64<T> ConcatLowerUpper<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			result.Set<uint>(0, left.Get<uint>(0));
			result.Set<uint>(1, right.Get<uint>(1));
			return result;
		}

		/// <summary>The upper half of left and the lower half of right.</summary>
		public static Vector64<T> ConcatUpperLower<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			result.Set<uint>(0, left.Get<uint>(1));
			result.Set<uint>(1, right.Get<uint>(0));
			return result;
		}

		/// <summary>The upper half of left and the upper half of right.</summary>
		public static Vector64<T> ConcatUpperUpper<T>(Vector64<T> left, Vector64<T> right)
		{
			Vector64<T> result = default;
			result.Set<uint>(0, left.Get<uint>(1));
			result.Set<uint>(1, right.Get<uint>(1));
			return result;
		}

		// ---- the size of the elements ----

		/// <summary>The elements of both vectors with half as many bits each: the upper bits are dropped, and a double is rounded to a float.</summary>
		public static Vector64<sbyte> Narrow(Vector64<short> lower, Vector64<short> upper)
		{
			Vector64<sbyte> result = default;
			for (int i = 0; i < Vector64<short>.Count; i++)
			{
				result.Set<sbyte>(i, (sbyte)lower.Get<short>(i));
				result.Set<sbyte>(i + Vector64<short>.Count, (sbyte)upper.Get<short>(i));
			}
			return result;
		}

		public static Vector64<byte> Narrow(Vector64<ushort> lower, Vector64<ushort> upper)
		{
			Vector64<byte> result = default;
			for (int i = 0; i < Vector64<ushort>.Count; i++)
			{
				result.Set<byte>(i, (byte)lower.Get<ushort>(i));
				result.Set<byte>(i + Vector64<ushort>.Count, (byte)upper.Get<ushort>(i));
			}
			return result;
		}

		public static Vector64<short> Narrow(Vector64<int> lower, Vector64<int> upper)
		{
			Vector64<short> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++)
			{
				result.Set<short>(i, (short)lower.Get<int>(i));
				result.Set<short>(i + Vector64<int>.Count, (short)upper.Get<int>(i));
			}
			return result;
		}

		public static Vector64<ushort> Narrow(Vector64<uint> lower, Vector64<uint> upper)
		{
			Vector64<ushort> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++)
			{
				result.Set<ushort>(i, (ushort)lower.Get<uint>(i));
				result.Set<ushort>(i + Vector64<uint>.Count, (ushort)upper.Get<uint>(i));
			}
			return result;
		}

		public static Vector64<int> Narrow(Vector64<long> lower, Vector64<long> upper)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<long>.Count; i++)
			{
				result.Set<int>(i, (int)lower.Get<long>(i));
				result.Set<int>(i + Vector64<long>.Count, (int)upper.Get<long>(i));
			}
			return result;
		}

		public static Vector64<uint> Narrow(Vector64<ulong> lower, Vector64<ulong> upper)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<ulong>.Count; i++)
			{
				result.Set<uint>(i, (uint)lower.Get<ulong>(i));
				result.Set<uint>(i + Vector64<ulong>.Count, (uint)upper.Get<ulong>(i));
			}
			return result;
		}

		public static Vector64<float> Narrow(Vector64<double> lower, Vector64<double> upper)
		{
			Vector64<float> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++)
			{
				result.Set<float>(i, (float)lower.Get<double>(i));
				result.Set<float>(i + Vector64<double>.Count, (float)upper.Get<double>(i));
			}
			return result;
		}

		/// <summary>The elements of both vectors with half as many bits each: a number the smaller type cannot hold becomes its largest or its smallest number.</summary>
		public static Vector64<sbyte> NarrowWithSaturation(Vector64<short> lower, Vector64<short> upper)
		{
			Vector64<sbyte> result = default;
			for (int i = 0; i < Vector64<short>.Count; i++)
			{
				short value = lower.Get<short>(i);
				result.Set<sbyte>(i, value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value);
				value = upper.Get<short>(i);
				result.Set<sbyte>(i + Vector64<short>.Count, value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value);
			}
			return result;
		}

		public static Vector64<byte> NarrowWithSaturation(Vector64<ushort> lower, Vector64<ushort> upper)
		{
			Vector64<byte> result = default;
			for (int i = 0; i < Vector64<ushort>.Count; i++)
			{
				ushort value = lower.Get<ushort>(i);
				result.Set<byte>(i, value > byte.MaxValue ? byte.MaxValue : (byte)value);
				value = upper.Get<ushort>(i);
				result.Set<byte>(i + Vector64<ushort>.Count, value > byte.MaxValue ? byte.MaxValue : (byte)value);
			}
			return result;
		}

		public static Vector64<short> NarrowWithSaturation(Vector64<int> lower, Vector64<int> upper)
		{
			Vector64<short> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++)
			{
				int value = lower.Get<int>(i);
				result.Set<short>(i, value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value);
				value = upper.Get<int>(i);
				result.Set<short>(i + Vector64<int>.Count, value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value);
			}
			return result;
		}

		public static Vector64<ushort> NarrowWithSaturation(Vector64<uint> lower, Vector64<uint> upper)
		{
			Vector64<ushort> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++)
			{
				uint value = lower.Get<uint>(i);
				result.Set<ushort>(i, value > ushort.MaxValue ? ushort.MaxValue : (ushort)value);
				value = upper.Get<uint>(i);
				result.Set<ushort>(i + Vector64<uint>.Count, value > ushort.MaxValue ? ushort.MaxValue : (ushort)value);
			}
			return result;
		}

		public static Vector64<int> NarrowWithSaturation(Vector64<long> lower, Vector64<long> upper)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<long>.Count; i++)
			{
				long value = lower.Get<long>(i);
				result.Set<int>(i, value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value);
				value = upper.Get<long>(i);
				result.Set<int>(i + Vector64<long>.Count, value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value);
			}
			return result;
		}

		public static Vector64<uint> NarrowWithSaturation(Vector64<ulong> lower, Vector64<ulong> upper)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<ulong>.Count; i++)
			{
				ulong value = lower.Get<ulong>(i);
				result.Set<uint>(i, value > uint.MaxValue ? uint.MaxValue : (uint)value);
				value = upper.Get<ulong>(i);
				result.Set<uint>(i + Vector64<ulong>.Count, value > uint.MaxValue ? uint.MaxValue : (uint)value);
			}
			return result;
		}

		public static Vector64<float> NarrowWithSaturation(Vector64<double> lower, Vector64<double> upper) => Narrow(lower, upper);

		/// <summary>The lower half of the elements with twice as many bits each.</summary>
		public static Vector64<short> WidenLower(Vector64<sbyte> source)
		{
			Vector64<short> result = default;
			for (int i = 0; i < Vector64<short>.Count; i++) result.Set<short>(i, source.Get<sbyte>(i));
			return result;
		}

		public static Vector64<ushort> WidenLower(Vector64<byte> source)
		{
			Vector64<ushort> result = default;
			for (int i = 0; i < Vector64<ushort>.Count; i++) result.Set<ushort>(i, source.Get<byte>(i));
			return result;
		}

		public static Vector64<int> WidenLower(Vector64<short> source)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++) result.Set<int>(i, source.Get<short>(i));
			return result;
		}

		public static Vector64<uint> WidenLower(Vector64<ushort> source)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++) result.Set<uint>(i, source.Get<ushort>(i));
			return result;
		}

		public static Vector64<long> WidenLower(Vector64<int> source)
		{
			Vector64<long> result = default;
			for (int i = 0; i < Vector64<long>.Count; i++) result.Set<long>(i, source.Get<int>(i));
			return result;
		}

		public static Vector64<ulong> WidenLower(Vector64<uint> source)
		{
			Vector64<ulong> result = default;
			for (int i = 0; i < Vector64<ulong>.Count; i++) result.Set<ulong>(i, source.Get<uint>(i));
			return result;
		}

		public static Vector64<double> WidenLower(Vector64<float> source)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, source.Get<float>(i));
			return result;
		}

		/// <summary>The upper half of the elements with twice as many bits each.</summary>
		public static Vector64<short> WidenUpper(Vector64<sbyte> source)
		{
			Vector64<short> result = default;
			for (int i = 0; i < Vector64<short>.Count; i++) result.Set<short>(i, source.Get<sbyte>(i + Vector64<short>.Count));
			return result;
		}

		public static Vector64<ushort> WidenUpper(Vector64<byte> source)
		{
			Vector64<ushort> result = default;
			for (int i = 0; i < Vector64<ushort>.Count; i++) result.Set<ushort>(i, source.Get<byte>(i + Vector64<ushort>.Count));
			return result;
		}

		public static Vector64<int> WidenUpper(Vector64<short> source)
		{
			Vector64<int> result = default;
			for (int i = 0; i < Vector64<int>.Count; i++) result.Set<int>(i, source.Get<short>(i + Vector64<int>.Count));
			return result;
		}

		public static Vector64<uint> WidenUpper(Vector64<ushort> source)
		{
			Vector64<uint> result = default;
			for (int i = 0; i < Vector64<uint>.Count; i++) result.Set<uint>(i, source.Get<ushort>(i + Vector64<uint>.Count));
			return result;
		}

		public static Vector64<long> WidenUpper(Vector64<int> source)
		{
			Vector64<long> result = default;
			for (int i = 0; i < Vector64<long>.Count; i++) result.Set<long>(i, source.Get<int>(i + Vector64<long>.Count));
			return result;
		}

		public static Vector64<ulong> WidenUpper(Vector64<uint> source)
		{
			Vector64<ulong> result = default;
			for (int i = 0; i < Vector64<ulong>.Count; i++) result.Set<ulong>(i, source.Get<uint>(i + Vector64<ulong>.Count));
			return result;
		}

		public static Vector64<double> WidenUpper(Vector64<float> source)
		{
			Vector64<double> result = default;
			for (int i = 0; i < Vector64<double>.Count; i++) result.Set<double>(i, source.Get<float>(i + Vector64<double>.Count));
			return result;
		}

		/// <summary>Both halves of the vectors with their elements in turn.</summary>
		public static (Vector64<T> Lower, Vector64<T> Upper) Zip<T>(Vector64<T> left, Vector64<T> right) => (ZipLower(left, right), ZipUpper(left, right));

		/// <summary>The elements with an even index of both vectors, and those with an odd index.</summary>
		public static (Vector64<T> Even, Vector64<T> Odd) Unzip<T>(Vector64<T> left, Vector64<T> right) => (UnzipEven(left, right), UnzipOdd(left, right));

		public static (Vector64<short> Lower, Vector64<short> Upper) Widen(Vector64<sbyte> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector64<ushort> Lower, Vector64<ushort> Upper) Widen(Vector64<byte> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector64<int> Lower, Vector64<int> Upper) Widen(Vector64<short> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector64<uint> Lower, Vector64<uint> Upper) Widen(Vector64<ushort> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector64<long> Lower, Vector64<long> Upper) Widen(Vector64<int> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector64<ulong> Lower, Vector64<ulong> Upper) Widen(Vector64<uint> source) => (WidenLower(source), WidenUpper(source));

		public static (Vector64<double> Lower, Vector64<double> Upper) Widen(Vector64<float> source) => (WidenLower(source), WidenUpper(source));
	}
}
