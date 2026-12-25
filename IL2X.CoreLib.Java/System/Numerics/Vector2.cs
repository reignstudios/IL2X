using IL2X;
using IL2X.Runtime;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A vector of 2 single precision numbers, with the members of .NET.
	///
	/// The code is scalar and written to return the bits .NET returns on a x64 CPU with FMA, in every SIMD
	/// level: see <see cref="VectorElement"/> for the order of sums and the fused multiply-add.
	///
	/// Deviations from .NET:
	///  - GetHashCode is not randomized per process: equal vectors have the same hash code in every run.
	///  - ToString only knows the default number format, see <see cref="ToString(string)"/>; there is no
	///    overload with an IFormatProvider and the type is not IFormattable, which CoreLib does not have.
	///  - Sin, Cos, SinCos, Exp, Log and Log2 call the function of <see cref="MathF"/> for every element. .NET has
	///    vector implementations of its own, and the last bit of a result can differ from them.
	///  - MultiplyAddEstimate is always fused, see <see cref="VectorElement.MultiplyAddEstimate"/>.
	///  - LoadAligned and the aligned Store methods do not check the alignment of the address.
	///
	/// The Java target: the methods that read a vector from a pointer (Load, LoadAligned) are unsafe code where
	/// they are called, and LoadUnsafe takes a reference to an element of an array.
	/// </summary>
	public struct Vector2 : IEquatable<Vector2>
	{
		public float X;
		public float Y;

		internal const int ElementCount = 2;

		/// <summary>All elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector2(float value)
		{
			X = value;
			Y = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector2(float x, float y)
		{
			X = x;
			Y = y;
		}

		/// <summary>The first 2 values of the span, which must not be shorter.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector2(ReadOnlySpan<float> values)
		{
			if (values.Length < ElementCount) throw new ArgumentOutOfRangeException("values");
			X = values[0];
			Y = values[1];
		}

		// ---- constants ----

		public static Vector2 Zero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => default;
		}

		public static Vector2 One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(1f);
		}

		public static Vector2 UnitX
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(1f, 0f);
		}

		public static Vector2 UnitY
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(0f, 1f);
		}

		/// <summary>All bits of all elements set, which is what the comparison methods return for elements where the comparison holds.</summary>
		public static Vector2 AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(VectorElement.Mask(true));
		}

		public static Vector2 E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(MathF.E);
		}

		public static Vector2 Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(float.Epsilon);
		}

		public static Vector2 NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(float.NaN);
		}

		public static Vector2 NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(float.NegativeInfinity);
		}

		public static Vector2 NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(-0f);
		}

		public static Vector2 Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(MathF.PI);
		}

		public static Vector2 PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(float.PositiveInfinity);
		}

		public static Vector2 Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector2(MathF.Tau);
		}

		// ---- elements ----

		/// <summary>The element at an index, which an ArgumentOutOfRangeException is thrown for when it is not below 2.</summary>
		public float this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get
			{
				if ((uint)index >= (uint)ElementCount) throw new ArgumentOutOfRangeException("index");
				return index == 0 ? X : Y;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				if ((uint)index >= (uint)ElementCount) throw new ArgumentOutOfRangeException("index");
				if (index == 0) X = value;
				else Y = value;
			}
		}

		// ---- operators ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator +(Vector2 left, Vector2 right) => new Vector2(left.X + right.X, left.Y + right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator -(Vector2 left, Vector2 right) => new Vector2(left.X - right.X, left.Y - right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator *(Vector2 left, Vector2 right) => new Vector2(left.X * right.X, left.Y * right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator *(Vector2 left, float right) => new Vector2(left.X * right, left.Y * right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator *(float left, Vector2 right) => new Vector2(right.X * left, right.Y * left);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator /(Vector2 left, Vector2 right) => new Vector2(left.X / right.X, left.Y / right.Y);

		/// <summary>Every element is divided, like in .NET: not multiplied by the reciprocal, which rounds differently.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator /(Vector2 value1, float value2) => new Vector2(value1.X / value2, value1.Y / value2);

		/// <summary>Flips the sign bits, so 0 becomes -0 (which 0 - value would not give).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator -(Vector2 value) => new Vector2(-value.X, -value.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator +(Vector2 value) => value;

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector2 left, Vector2 right) => left.X == right.X && left.Y == right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector2 left, Vector2 right) => !(left == right);

		/// <summary>The operators on bits work on the bits of the elements; they are made for the results of the comparison methods.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator &(Vector2 left, Vector2 right) => new Vector2(VectorElement.And(left.X, right.X), VectorElement.And(left.Y, right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator |(Vector2 left, Vector2 right) => new Vector2(VectorElement.Or(left.X, right.X), VectorElement.Or(left.Y, right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator ^(Vector2 left, Vector2 right) => new Vector2(VectorElement.Xor(left.X, right.X), VectorElement.Xor(left.Y, right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator ~(Vector2 value) => new Vector2(VectorElement.Not(value.X), VectorElement.Not(value.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator <<(Vector2 value, int shiftAmount) => new Vector2(VectorElement.ShiftLeft(value.X, shiftAmount), VectorElement.ShiftLeft(value.Y, shiftAmount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator >>(Vector2 value, int shiftAmount) => new Vector2(VectorElement.ShiftRightArithmetic(value.X, shiftAmount), VectorElement.ShiftRightArithmetic(value.Y, shiftAmount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 operator >>>(Vector2 value, int shiftAmount) => new Vector2(VectorElement.ShiftRightLogical(value.X, shiftAmount), VectorElement.ShiftRightLogical(value.Y, shiftAmount));

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Abs(Vector2 value) => new Vector2(MathF.Abs(value.X), MathF.Abs(value.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Add(Vector2 left, Vector2 right) => new Vector2(left.X + right.X, left.Y + right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Subtract(Vector2 left, Vector2 right) => new Vector2(left.X - right.X, left.Y - right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Multiply(Vector2 left, Vector2 right) => new Vector2(left.X * right.X, left.Y * right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Multiply(Vector2 left, float right) => left * right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Multiply(float left, Vector2 right) => left * right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Divide(Vector2 left, Vector2 right) => new Vector2(left.X / right.X, left.Y / right.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Divide(Vector2 left, float divisor) => left / divisor;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Negate(Vector2 value) => new Vector2(-value.X, -value.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 SquareRoot(Vector2 value) => new Vector2(MathF.Sqrt(value.X), MathF.Sqrt(value.Y));

		/// <summary>(left * right) + addend, fused: see <see cref="VectorElement.MultiplyAddEstimate"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 MultiplyAddEstimate(Vector2 left, Vector2 right, Vector2 addend) => new Vector2(VectorElement.MultiplyAddEstimate(left.X, right.X, addend.X), VectorElement.MultiplyAddEstimate(left.Y, right.Y, addend.Y));

		/// <summary>(left * right) + addend where the products are not rounded.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 FusedMultiplyAdd(Vector2 left, Vector2 right, Vector2 addend) => new Vector2(MathF.FusedMultiplyAdd(left.X, right.X, addend.X), MathF.FusedMultiplyAdd(left.Y, right.Y, addend.Y));

		/// <summary>The sum of the elements, added in the order of the vector code of .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Sum(Vector2 value) => (value.X + value.Y) + 0f;

		/// <summary>The dot product. The products are added in the order of the vector code of .NET: (x + y) + (z + w), with zeros for the elements the type does not have.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Dot(Vector2 value1, Vector2 value2) => (value1.X * value2.X + value1.Y * value2.Y) + 0f;

		/// <summary>The z element of the cross product of the vectors in the xy plane.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Cross(Vector2 value1, Vector2 value2) => (value1.X * value2.Y) - (value1.Y * value2.X);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Distance(Vector2 value1, Vector2 value2) => MathF.Sqrt(DistanceSquared(value1, value2));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float DistanceSquared(Vector2 value1, Vector2 value2) => (value1 - value2).LengthSquared();

		/// <summary>The vector divided by its length; all elements are NaN for the zero vector, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Normalize(Vector2 value) => value / value.Length();

		/// <summary>The vector reflected off the surface with the given normal: vector - 2 * Dot(vector, normal) * normal, with the product fused like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Reflect(Vector2 vector, Vector2 normal)
		{
			float tmp = Dot(vector, normal);
			tmp += tmp;
			tmp = -tmp;
			return new Vector2(VectorElement.MultiplyAddEstimate(tmp, normal.X, vector.X), VectorElement.MultiplyAddEstimate(tmp, normal.Y, vector.Y));
		}

		/// <summary>value1 where amount is 0 and value2 where it is 1; see <see cref="VectorElement.Lerp"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Lerp(Vector2 value1, Vector2 value2, float amount) => new Vector2(VectorElement.Lerp(value1.X, value2.X, amount), VectorElement.Lerp(value1.Y, value2.Y, amount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Lerp(Vector2 value1, Vector2 value2, Vector2 amount) => new Vector2(VectorElement.Lerp(value1.X, value2.X, amount.X), VectorElement.Lerp(value1.Y, value2.Y, amount.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 DegreesToRadians(Vector2 degrees) => new Vector2(VectorElement.DegreesToRadians(degrees.X), VectorElement.DegreesToRadians(degrees.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 RadiansToDegrees(Vector2 radians) => new Vector2(VectorElement.RadiansToDegrees(radians.X), VectorElement.RadiansToDegrees(radians.Y));

		/// <summary>Sqrt(x * x + y * y) for every element, without overflow in between.</summary>
		public static Vector2 Hypot(Vector2 x, Vector2 y) => new Vector2(VectorElement.Hypot(x.X, y.X), VectorElement.Hypot(x.Y, y.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 CopySign(Vector2 value, Vector2 sign) => new Vector2(MathF.CopySign(value.X, sign.X), MathF.CopySign(value.Y, sign.Y));

		// ---- rounding ----

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector2 Round(Vector2 vector) => new Vector2(MathF.Round(vector.X), MathF.Round(vector.Y));

		public static Vector2 Round(Vector2 vector, MidpointRounding mode) => new Vector2(MathF.Round(vector.X, mode), MathF.Round(vector.Y, mode));

		public static Vector2 Truncate(Vector2 vector) => new Vector2(MathF.Truncate(vector.X), MathF.Truncate(vector.Y));

		// ---- functions of the C library, element by element ----

		public static Vector2 Sin(Vector2 vector) => new Vector2(MathF.Sin(vector.X), MathF.Sin(vector.Y));

		public static Vector2 Cos(Vector2 vector) => new Vector2(MathF.Cos(vector.X), MathF.Cos(vector.Y));

		public static (Vector2 Sin, Vector2 Cos) SinCos(Vector2 vector) => (Sin(vector), Cos(vector));

		public static Vector2 Exp(Vector2 vector) => new Vector2(MathF.Exp(vector.X), MathF.Exp(vector.Y));

		public static Vector2 Log(Vector2 vector) => new Vector2(MathF.Log(vector.X), MathF.Log(vector.Y));

		public static Vector2 Log2(Vector2 vector) => new Vector2(MathF.Log2(vector.X), MathF.Log2(vector.Y));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements: the IEEE 754 minimum, where NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Min(Vector2 value1, Vector2 value2) => new Vector2(MathF.Min(value1.X, value2.X), MathF.Min(value1.Y, value2.Y));

		/// <summary>The larger elements: the IEEE 754 maximum, where NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Max(Vector2 value1, Vector2 value2) => new Vector2(MathF.Max(value1.X, value2.X), MathF.Max(value1.Y, value2.Y));

		/// <summary>Min(Max(value1, min), max), so max wins where min is above it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Clamp(Vector2 value1, Vector2 min, Vector2 max) => Min(Max(value1, min), max);

		/// <summary>'value1 &lt; value2 ? value1 : value2' for every element, which is what the instruction of x86 computes.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 MinNative(Vector2 value1, Vector2 value2) => new Vector2(VectorElement.MinNative(value1.X, value2.X), VectorElement.MinNative(value1.Y, value2.Y));

		/// <summary>'value1 &gt; value2 ? value1 : value2' for every element, which is what the instruction of x86 computes.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 MaxNative(Vector2 value1, Vector2 value2) => new Vector2(VectorElement.MaxNative(value1.X, value2.X), VectorElement.MaxNative(value1.Y, value2.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 ClampNative(Vector2 value1, Vector2 min, Vector2 max) => MinNative(MaxNative(value1, min), max);

		/// <summary>Like Min, but a number wins over NaN.</summary>
		public static Vector2 MinNumber(Vector2 value1, Vector2 value2) => new Vector2(VectorElement.MinNumber(value1.X, value2.X), VectorElement.MinNumber(value1.Y, value2.Y));

		/// <summary>Like Max, but a number wins over NaN.</summary>
		public static Vector2 MaxNumber(Vector2 value1, Vector2 value2) => new Vector2(VectorElement.MaxNumber(value1.X, value2.X), VectorElement.MaxNumber(value1.Y, value2.Y));

		/// <summary>The elements with the smaller magnitude.</summary>
		public static Vector2 MinMagnitude(Vector2 value1, Vector2 value2) => new Vector2(MathF.MinMagnitude(value1.X, value2.X), MathF.MinMagnitude(value1.Y, value2.Y));

		/// <summary>The elements with the larger magnitude.</summary>
		public static Vector2 MaxMagnitude(Vector2 value1, Vector2 value2) => new Vector2(MathF.MaxMagnitude(value1.X, value2.X), MathF.MaxMagnitude(value1.Y, value2.Y));

		public static Vector2 MinMagnitudeNumber(Vector2 value1, Vector2 value2) => new Vector2(VectorElement.MinMagnitudeNumber(value1.X, value2.X), VectorElement.MinMagnitudeNumber(value1.Y, value2.Y));

		public static Vector2 MaxMagnitudeNumber(Vector2 value1, Vector2 value2) => new Vector2(VectorElement.MaxMagnitudeNumber(value1.X, value2.X), VectorElement.MaxMagnitudeNumber(value1.Y, value2.Y));

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 BitwiseAnd(Vector2 left, Vector2 right) => left & right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 BitwiseOr(Vector2 left, Vector2 right) => left | right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Xor(Vector2 left, Vector2 right) => left ^ right;

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 AndNot(Vector2 left, Vector2 right) => new Vector2(VectorElement.AndNot(left.X, right.X), VectorElement.AndNot(left.Y, right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 OnesComplement(Vector2 value) => ~value;

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 ConditionalSelect(Vector2 condition, Vector2 left, Vector2 right) => new Vector2(VectorElement.Select(condition.X, left.X, right.X), VectorElement.Select(condition.Y, left.Y, right.Y));

		// ---- comparison: all bits of an element of the result are set where the comparison holds, and none where it does not ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Equals(Vector2 left, Vector2 right) => new Vector2(VectorElement.Mask(left.X == right.X), VectorElement.Mask(left.Y == right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll(Vector2 left, Vector2 right) => left.X == right.X && left.Y == right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny(Vector2 left, Vector2 right) => left.X == right.X || left.Y == right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 GreaterThan(Vector2 left, Vector2 right) => new Vector2(VectorElement.Mask(left.X > right.X), VectorElement.Mask(left.Y > right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll(Vector2 left, Vector2 right) => left.X > right.X && left.Y > right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny(Vector2 left, Vector2 right) => left.X > right.X || left.Y > right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 GreaterThanOrEqual(Vector2 left, Vector2 right) => new Vector2(VectorElement.Mask(left.X >= right.X), VectorElement.Mask(left.Y >= right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll(Vector2 left, Vector2 right) => left.X >= right.X && left.Y >= right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny(Vector2 left, Vector2 right) => left.X >= right.X || left.Y >= right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 LessThan(Vector2 left, Vector2 right) => new Vector2(VectorElement.Mask(left.X < right.X), VectorElement.Mask(left.Y < right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll(Vector2 left, Vector2 right) => left.X < right.X && left.Y < right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny(Vector2 left, Vector2 right) => left.X < right.X || left.Y < right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 LessThanOrEqual(Vector2 left, Vector2 right) => new Vector2(VectorElement.Mask(left.X <= right.X), VectorElement.Mask(left.Y <= right.Y));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll(Vector2 left, Vector2 right) => left.X <= right.X && left.Y <= right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny(Vector2 left, Vector2 right) => left.X <= right.X || left.Y <= right.Y;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsNaN(Vector2 vector) => new Vector2(VectorElement.Mask(float.IsNaN(vector.X)), VectorElement.Mask(float.IsNaN(vector.Y)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsFinite(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsFinite(vector.X)), VectorElement.Mask(VectorElement.IsFinite(vector.Y)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsInfinity(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsInfinity(vector.X)), VectorElement.Mask(VectorElement.IsInfinity(vector.Y)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsPositiveInfinity(Vector2 vector) => new Vector2(VectorElement.Mask(vector.X == float.PositiveInfinity), VectorElement.Mask(vector.Y == float.PositiveInfinity));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsNegativeInfinity(Vector2 vector) => new Vector2(VectorElement.Mask(vector.X == float.NegativeInfinity), VectorElement.Mask(vector.Y == float.NegativeInfinity));

		/// <summary>All bits set for the elements whose sign bit is set, which includes -0 and NaNs with the bit.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsNegative(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsNegative(vector.X)), VectorElement.Mask(VectorElement.IsNegative(vector.Y)));

		/// <summary>All bits set for the elements whose sign bit is not set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsPositive(Vector2 vector) => new Vector2(VectorElement.Mask(!VectorElement.IsNegative(vector.X)), VectorElement.Mask(!VectorElement.IsNegative(vector.Y)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsZero(Vector2 vector) => new Vector2(VectorElement.Mask(vector.X == 0f), VectorElement.Mask(vector.Y == 0f));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsNormal(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsNormal(vector.X)), VectorElement.Mask(VectorElement.IsNormal(vector.Y)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 IsSubnormal(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsSubnormal(vector.X)), VectorElement.Mask(VectorElement.IsSubnormal(vector.Y)));

		public static Vector2 IsInteger(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsInteger(vector.X)), VectorElement.Mask(VectorElement.IsInteger(vector.Y)));

		public static Vector2 IsEvenInteger(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsEvenInteger(vector.X)), VectorElement.Mask(VectorElement.IsEvenInteger(vector.Y)));

		public static Vector2 IsOddInteger(Vector2 vector) => new Vector2(VectorElement.Mask(VectorElement.IsOddInteger(vector.X)), VectorElement.Mask(VectorElement.IsOddInteger(vector.Y)));

		// ---- searching ----

		/// <summary>All elements are equal to the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool All(Vector2 vector, float value) => vector.X == value && vector.Y == value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Any(Vector2 vector, float value) => vector.X == value || vector.Y == value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool None(Vector2 vector, float value) => !Any(vector, value);

		/// <summary>The number of elements that are equal to the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Count(Vector2 vector, float value) => (vector.X == value ? 1 : 0) + (vector.Y == value ? 1 : 0);

		/// <summary>The index of the first element that is equal to the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOf(Vector2 vector, float value) => vector.X == value ? 0 : (vector.Y == value ? 1 : -1);

		/// <summary>The index of the last element that is equal to the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOf(Vector2 vector, float value) => vector.Y == value ? 1 : (vector.X == value ? 0 : -1);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AllWhereAllBitsSet(Vector2 vector) => VectorElement.IsAllBitsSet(vector.X) && VectorElement.IsAllBitsSet(vector.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AnyWhereAllBitsSet(Vector2 vector) => VectorElement.IsAllBitsSet(vector.X) || VectorElement.IsAllBitsSet(vector.Y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool NoneWhereAllBitsSet(Vector2 vector) => !AnyWhereAllBitsSet(vector);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int CountWhereAllBitsSet(Vector2 vector) => (VectorElement.IsAllBitsSet(vector.X) ? 1 : 0) + (VectorElement.IsAllBitsSet(vector.Y) ? 1 : 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOfWhereAllBitsSet(Vector2 vector) => VectorElement.IsAllBitsSet(vector.X) ? 0 : (VectorElement.IsAllBitsSet(vector.Y) ? 1 : -1);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOfWhereAllBitsSet(Vector2 vector) => VectorElement.IsAllBitsSet(vector.Y) ? 1 : (VectorElement.IsAllBitsSet(vector.X) ? 0 : -1);

		// ---- creation ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Create(float value) => new Vector2(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Create(float x, float y) => new Vector2(x, y);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Create(ReadOnlySpan<float> values) => new Vector2(values);

		/// <summary>X set to the value and the other elements to 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 CreateScalar(float x) => new Vector2(x, 0f);

		/// <summary>Like CreateScalar: the other elements, which .NET leaves undefined, are 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 CreateScalarUnsafe(float x) => new Vector2(x, 0f);

		/// <summary>The elements at the given indices; an index that is not below 2 gives 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Shuffle(Vector2 vector, byte xIndex, byte yIndex)
		{
			return new Vector2(ShuffleElement(vector, xIndex), ShuffleElement(vector, yIndex));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static float ShuffleElement(Vector2 vector, byte index) => index < ElementCount ? vector[index] : 0f;

		// ---- memory ----

		/// <summary>Reads a vector from memory. The Java target: declared, and unsafe code where it is called, like every member with a pointer.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector2 Load(float* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector2 LoadAligned(float* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector2 LoadAlignedNonTemporal(float* source);

		/// <summary>The Java target: the reference has to lead to an element of an array, and the bounds of the array are checked.</summary>
		public static Vector2 LoadUnsafe(ref readonly float source) => LoadUnsafe(in source, 0);

		public static Vector2 LoadUnsafe(ref readonly float source, nuint elementOffset)
		{
			float[] elements = ElementRefs.Elements(in source);
			int index = ElementRefs.IndexOf(in source) + (int)elementOffset;
			return new Vector2(elements[index], elements[index + 1]);
		}

		/// <summary>Copies the elements to the start of an array. Like in .NET a null array throws a NullReferenceException.</summary>
		public readonly void CopyTo(float[] array)
		{
			if (array.Length < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			array[0] = X;
			array[1] = Y;
		}

		public readonly void CopyTo(float[] array, int index)
		{
			if ((uint)index >= (uint)array.Length) throw new ArgumentOutOfRangeException("index");
			if ((array.Length - index) < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			array[index] = X;
			array[index + 1] = Y;
		}

		public readonly void CopyTo(Span<float> destination)
		{
			if (destination.Length < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			destination[0] = X;
			destination[1] = Y;
		}

		public readonly bool TryCopyTo(Span<float> destination)
		{
			if (destination.Length < ElementCount) return false;
			destination[0] = X;
			destination[1] = Y;
			return true;
		}

		// ---- transformation ----

		/// <summary>Transforms a point: position.X * row 1 + position.Y * row 2 + row 3, with the second product fused like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Transform(Vector2 position, Matrix3x2 matrix)
		{
			return new Vector2(
				VectorElement.MultiplyAddEstimate(matrix.M21, position.Y, matrix.M11 * position.X) + matrix.M31,
				VectorElement.MultiplyAddEstimate(matrix.M22, position.Y, matrix.M12 * position.X) + matrix.M32);
		}

		/// <summary>Transforms a point by the matrix, as (x, y, 0, 1).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 Transform(Vector2 position, Matrix4x4 matrix)
		{
			return new Vector2(
				VectorElement.MultiplyAddEstimate(matrix.M21, position.Y, matrix.M11 * position.X) + matrix.M41,
				VectorElement.MultiplyAddEstimate(matrix.M22, position.Y, matrix.M12 * position.X) + matrix.M42);
		}

		/// <summary>Rotates the vector, as (x, y, 0), by the quaternion.</summary>
		public static Vector2 Transform(Vector2 value, Quaternion rotation)
		{
			Vector4 result = Vector4.Transform(value, rotation);
			return new Vector2(result.X, result.Y);
		}

		/// <summary>Transforms a direction: like Transform without the translation of the matrix.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 TransformNormal(Vector2 normal, Matrix3x2 matrix)
		{
			return new Vector2(
				VectorElement.MultiplyAddEstimate(matrix.M21, normal.Y, matrix.M11 * normal.X),
				VectorElement.MultiplyAddEstimate(matrix.M22, normal.Y, matrix.M12 * normal.X));
		}

		/// <summary>Transforms a direction: like Transform without the translation of the matrix.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector2 TransformNormal(Vector2 normal, Matrix4x4 matrix)
		{
			return new Vector2(
				VectorElement.MultiplyAddEstimate(matrix.M21, normal.Y, matrix.M11 * normal.X),
				VectorElement.MultiplyAddEstimate(matrix.M22, normal.Y, matrix.M12 * normal.X));
		}

		// ---- length, equality and text ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float Length() => MathF.Sqrt(LengthSquared());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float LengthSquared() => Dot(this, this);

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly bool Equals(Vector2 other) => VectorElement.Equals(X, other.X) && VectorElement.Equals(Y, other.Y);

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Vector2 other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode()
		{
			int hash = VectorElement.HashCode(X);
			hash = (hash * 31) + VectorElement.HashCode(Y);
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2&gt;</c>.</summary>
		public override readonly string ToString() => "<" + X.ToString() + ", " + Y.ToString() + ">";

		/// <summary>Like <see cref="ToString()"/>. Deviation from .NET: only the default formats are known, see <see cref="VectorElement.CheckFormat"/>.</summary>
		public readonly string ToString(string? format)
		{
			VectorElement.CheckFormat(format);
			return ToString();
		}
	}
}
