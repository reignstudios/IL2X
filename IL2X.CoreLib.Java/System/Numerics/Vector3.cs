using IL2X;
using IL2X.Runtime;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A vector of 3 single precision numbers, with the members of .NET.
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
	public struct Vector3 : IEquatable<Vector3>
	{
		public float X;
		public float Y;
		public float Z;

		internal const int ElementCount = 3;

		/// <summary>All elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3(float value)
		{
			X = value;
			Y = value;
			Z = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3(Vector2 value, float z)
		{
			X = value.X;
			Y = value.Y;
			Z = z;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3(float x, float y, float z)
		{
			X = x;
			Y = y;
			Z = z;
		}

		/// <summary>The first 3 values of the span, which must not be shorter.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector3(ReadOnlySpan<float> values)
		{
			if (values.Length < ElementCount) throw new ArgumentOutOfRangeException("values");
			X = values[0];
			Y = values[1];
			Z = values[2];
		}

		// ---- constants ----

		public static Vector3 Zero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => default;
		}

		public static Vector3 One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(1f);
		}

		public static Vector3 UnitX
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(1f, 0f, 0f);
		}

		public static Vector3 UnitY
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(0f, 1f, 0f);
		}

		public static Vector3 UnitZ
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(0f, 0f, 1f);
		}

		/// <summary>All bits of all elements set, which is what the comparison methods return for elements where the comparison holds.</summary>
		public static Vector3 AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(VectorElement.Mask(true));
		}

		public static Vector3 E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(MathF.E);
		}

		public static Vector3 Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(float.Epsilon);
		}

		public static Vector3 NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(float.NaN);
		}

		public static Vector3 NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(float.NegativeInfinity);
		}

		public static Vector3 NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(-0f);
		}

		public static Vector3 Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(MathF.PI);
		}

		public static Vector3 PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(float.PositiveInfinity);
		}

		public static Vector3 Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector3(MathF.Tau);
		}

		// ---- elements ----

		/// <summary>The element at an index, which an ArgumentOutOfRangeException is thrown for when it is not below 3.</summary>
		public float this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get
			{
				if ((uint)index >= (uint)ElementCount) throw new ArgumentOutOfRangeException("index");
				return index == 0 ? X : index == 1 ? Y : Z;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				if ((uint)index >= (uint)ElementCount) throw new ArgumentOutOfRangeException("index");
				if (index == 0) X = value;
				else if (index == 1) Y = value;
				else Z = value;
			}
		}

		// ---- operators ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator +(Vector3 left, Vector3 right) => new Vector3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator -(Vector3 left, Vector3 right) => new Vector3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator *(Vector3 left, Vector3 right) => new Vector3(left.X * right.X, left.Y * right.Y, left.Z * right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator *(Vector3 left, float right) => new Vector3(left.X * right, left.Y * right, left.Z * right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator *(float left, Vector3 right) => new Vector3(right.X * left, right.Y * left, right.Z * left);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator /(Vector3 left, Vector3 right) => new Vector3(left.X / right.X, left.Y / right.Y, left.Z / right.Z);

		/// <summary>Every element is divided, like in .NET: not multiplied by the reciprocal, which rounds differently.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator /(Vector3 value1, float value2) => new Vector3(value1.X / value2, value1.Y / value2, value1.Z / value2);

		/// <summary>Flips the sign bits, so 0 becomes -0 (which 0 - value would not give).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator -(Vector3 value) => new Vector3(-value.X, -value.Y, -value.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator +(Vector3 value) => value;

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector3 left, Vector3 right) => left.X == right.X && left.Y == right.Y && left.Z == right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector3 left, Vector3 right) => !(left == right);

		/// <summary>The operators on bits work on the bits of the elements; they are made for the results of the comparison methods.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator &(Vector3 left, Vector3 right) => new Vector3(VectorElement.And(left.X, right.X), VectorElement.And(left.Y, right.Y), VectorElement.And(left.Z, right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator |(Vector3 left, Vector3 right) => new Vector3(VectorElement.Or(left.X, right.X), VectorElement.Or(left.Y, right.Y), VectorElement.Or(left.Z, right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator ^(Vector3 left, Vector3 right) => new Vector3(VectorElement.Xor(left.X, right.X), VectorElement.Xor(left.Y, right.Y), VectorElement.Xor(left.Z, right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator ~(Vector3 value) => new Vector3(VectorElement.Not(value.X), VectorElement.Not(value.Y), VectorElement.Not(value.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator <<(Vector3 value, int shiftAmount) => new Vector3(VectorElement.ShiftLeft(value.X, shiftAmount), VectorElement.ShiftLeft(value.Y, shiftAmount), VectorElement.ShiftLeft(value.Z, shiftAmount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator >>(Vector3 value, int shiftAmount) => new Vector3(VectorElement.ShiftRightArithmetic(value.X, shiftAmount), VectorElement.ShiftRightArithmetic(value.Y, shiftAmount), VectorElement.ShiftRightArithmetic(value.Z, shiftAmount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 operator >>>(Vector3 value, int shiftAmount) => new Vector3(VectorElement.ShiftRightLogical(value.X, shiftAmount), VectorElement.ShiftRightLogical(value.Y, shiftAmount), VectorElement.ShiftRightLogical(value.Z, shiftAmount));

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Abs(Vector3 value) => new Vector3(MathF.Abs(value.X), MathF.Abs(value.Y), MathF.Abs(value.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Add(Vector3 left, Vector3 right) => new Vector3(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Subtract(Vector3 left, Vector3 right) => new Vector3(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Multiply(Vector3 left, Vector3 right) => new Vector3(left.X * right.X, left.Y * right.Y, left.Z * right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Multiply(Vector3 left, float right) => left * right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Multiply(float left, Vector3 right) => left * right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Divide(Vector3 left, Vector3 right) => new Vector3(left.X / right.X, left.Y / right.Y, left.Z / right.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Divide(Vector3 left, float divisor) => left / divisor;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Negate(Vector3 value) => new Vector3(-value.X, -value.Y, -value.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 SquareRoot(Vector3 value) => new Vector3(MathF.Sqrt(value.X), MathF.Sqrt(value.Y), MathF.Sqrt(value.Z));

		/// <summary>(left * right) + addend, fused: see <see cref="VectorElement.MultiplyAddEstimate"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 MultiplyAddEstimate(Vector3 left, Vector3 right, Vector3 addend) => new Vector3(VectorElement.MultiplyAddEstimate(left.X, right.X, addend.X), VectorElement.MultiplyAddEstimate(left.Y, right.Y, addend.Y), VectorElement.MultiplyAddEstimate(left.Z, right.Z, addend.Z));

		/// <summary>(left * right) + addend where the products are not rounded.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 FusedMultiplyAdd(Vector3 left, Vector3 right, Vector3 addend) => new Vector3(MathF.FusedMultiplyAdd(left.X, right.X, addend.X), MathF.FusedMultiplyAdd(left.Y, right.Y, addend.Y), MathF.FusedMultiplyAdd(left.Z, right.Z, addend.Z));

		/// <summary>The sum of the elements, added in the order of the vector code of .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Sum(Vector3 value) => (value.X + value.Y) + (value.Z + 0f);

		/// <summary>The dot product. The products are added in the order of the vector code of .NET: (x + y) + (z + w), with zeros for the elements the type does not have.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Dot(Vector3 vector1, Vector3 vector2) => (vector1.X * vector2.X + vector1.Y * vector2.Y) + (vector1.Z * vector2.Z + 0f);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Cross(Vector3 vector1, Vector3 vector2)
		{
			return new Vector3(
				(vector1.Y * vector2.Z) - (vector1.Z * vector2.Y),
				(vector1.Z * vector2.X) - (vector1.X * vector2.Z),
				(vector1.X * vector2.Y) - (vector1.Y * vector2.X));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Distance(Vector3 value1, Vector3 value2) => MathF.Sqrt(DistanceSquared(value1, value2));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float DistanceSquared(Vector3 value1, Vector3 value2) => (value1 - value2).LengthSquared();

		/// <summary>The vector divided by its length; all elements are NaN for the zero vector, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Normalize(Vector3 value) => value / value.Length();

		/// <summary>The vector reflected off the surface with the given normal: vector - 2 * Dot(vector, normal) * normal, with the product fused like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Reflect(Vector3 vector, Vector3 normal)
		{
			float tmp = Dot(vector, normal);
			tmp += tmp;
			tmp = -tmp;
			return new Vector3(VectorElement.MultiplyAddEstimate(tmp, normal.X, vector.X), VectorElement.MultiplyAddEstimate(tmp, normal.Y, vector.Y), VectorElement.MultiplyAddEstimate(tmp, normal.Z, vector.Z));
		}

		/// <summary>value1 where amount is 0 and value2 where it is 1; see <see cref="VectorElement.Lerp"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Lerp(Vector3 value1, Vector3 value2, float amount) => new Vector3(VectorElement.Lerp(value1.X, value2.X, amount), VectorElement.Lerp(value1.Y, value2.Y, amount), VectorElement.Lerp(value1.Z, value2.Z, amount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Lerp(Vector3 value1, Vector3 value2, Vector3 amount) => new Vector3(VectorElement.Lerp(value1.X, value2.X, amount.X), VectorElement.Lerp(value1.Y, value2.Y, amount.Y), VectorElement.Lerp(value1.Z, value2.Z, amount.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 DegreesToRadians(Vector3 degrees) => new Vector3(VectorElement.DegreesToRadians(degrees.X), VectorElement.DegreesToRadians(degrees.Y), VectorElement.DegreesToRadians(degrees.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 RadiansToDegrees(Vector3 radians) => new Vector3(VectorElement.RadiansToDegrees(radians.X), VectorElement.RadiansToDegrees(radians.Y), VectorElement.RadiansToDegrees(radians.Z));

		/// <summary>Sqrt(x * x + y * y) for every element, without overflow in between.</summary>
		public static Vector3 Hypot(Vector3 x, Vector3 y) => new Vector3(VectorElement.Hypot(x.X, y.X), VectorElement.Hypot(x.Y, y.Y), VectorElement.Hypot(x.Z, y.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 CopySign(Vector3 value, Vector3 sign) => new Vector3(MathF.CopySign(value.X, sign.X), MathF.CopySign(value.Y, sign.Y), MathF.CopySign(value.Z, sign.Z));

		// ---- rounding ----

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector3 Round(Vector3 vector) => new Vector3(MathF.Round(vector.X), MathF.Round(vector.Y), MathF.Round(vector.Z));

		public static Vector3 Round(Vector3 vector, MidpointRounding mode) => new Vector3(MathF.Round(vector.X, mode), MathF.Round(vector.Y, mode), MathF.Round(vector.Z, mode));

		public static Vector3 Truncate(Vector3 vector) => new Vector3(MathF.Truncate(vector.X), MathF.Truncate(vector.Y), MathF.Truncate(vector.Z));

		// ---- functions of the C library, element by element ----

		public static Vector3 Sin(Vector3 vector) => new Vector3(MathF.Sin(vector.X), MathF.Sin(vector.Y), MathF.Sin(vector.Z));

		public static Vector3 Cos(Vector3 vector) => new Vector3(MathF.Cos(vector.X), MathF.Cos(vector.Y), MathF.Cos(vector.Z));

		public static (Vector3 Sin, Vector3 Cos) SinCos(Vector3 vector) => (Sin(vector), Cos(vector));

		public static Vector3 Exp(Vector3 vector) => new Vector3(MathF.Exp(vector.X), MathF.Exp(vector.Y), MathF.Exp(vector.Z));

		public static Vector3 Log(Vector3 vector) => new Vector3(MathF.Log(vector.X), MathF.Log(vector.Y), MathF.Log(vector.Z));

		public static Vector3 Log2(Vector3 vector) => new Vector3(MathF.Log2(vector.X), MathF.Log2(vector.Y), MathF.Log2(vector.Z));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements: the IEEE 754 minimum, where NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Min(Vector3 value1, Vector3 value2) => new Vector3(MathF.Min(value1.X, value2.X), MathF.Min(value1.Y, value2.Y), MathF.Min(value1.Z, value2.Z));

		/// <summary>The larger elements: the IEEE 754 maximum, where NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Max(Vector3 value1, Vector3 value2) => new Vector3(MathF.Max(value1.X, value2.X), MathF.Max(value1.Y, value2.Y), MathF.Max(value1.Z, value2.Z));

		/// <summary>Min(Max(value1, min), max), so max wins where min is above it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Clamp(Vector3 value1, Vector3 min, Vector3 max) => Min(Max(value1, min), max);

		/// <summary>'value1 &lt; value2 ? value1 : value2' for every element, which is what the instruction of x86 computes.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 MinNative(Vector3 value1, Vector3 value2) => new Vector3(VectorElement.MinNative(value1.X, value2.X), VectorElement.MinNative(value1.Y, value2.Y), VectorElement.MinNative(value1.Z, value2.Z));

		/// <summary>'value1 &gt; value2 ? value1 : value2' for every element, which is what the instruction of x86 computes.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 MaxNative(Vector3 value1, Vector3 value2) => new Vector3(VectorElement.MaxNative(value1.X, value2.X), VectorElement.MaxNative(value1.Y, value2.Y), VectorElement.MaxNative(value1.Z, value2.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 ClampNative(Vector3 value1, Vector3 min, Vector3 max) => MinNative(MaxNative(value1, min), max);

		/// <summary>Like Min, but a number wins over NaN.</summary>
		public static Vector3 MinNumber(Vector3 value1, Vector3 value2) => new Vector3(VectorElement.MinNumber(value1.X, value2.X), VectorElement.MinNumber(value1.Y, value2.Y), VectorElement.MinNumber(value1.Z, value2.Z));

		/// <summary>Like Max, but a number wins over NaN.</summary>
		public static Vector3 MaxNumber(Vector3 value1, Vector3 value2) => new Vector3(VectorElement.MaxNumber(value1.X, value2.X), VectorElement.MaxNumber(value1.Y, value2.Y), VectorElement.MaxNumber(value1.Z, value2.Z));

		/// <summary>The elements with the smaller magnitude.</summary>
		public static Vector3 MinMagnitude(Vector3 value1, Vector3 value2) => new Vector3(MathF.MinMagnitude(value1.X, value2.X), MathF.MinMagnitude(value1.Y, value2.Y), MathF.MinMagnitude(value1.Z, value2.Z));

		/// <summary>The elements with the larger magnitude.</summary>
		public static Vector3 MaxMagnitude(Vector3 value1, Vector3 value2) => new Vector3(MathF.MaxMagnitude(value1.X, value2.X), MathF.MaxMagnitude(value1.Y, value2.Y), MathF.MaxMagnitude(value1.Z, value2.Z));

		public static Vector3 MinMagnitudeNumber(Vector3 value1, Vector3 value2) => new Vector3(VectorElement.MinMagnitudeNumber(value1.X, value2.X), VectorElement.MinMagnitudeNumber(value1.Y, value2.Y), VectorElement.MinMagnitudeNumber(value1.Z, value2.Z));

		public static Vector3 MaxMagnitudeNumber(Vector3 value1, Vector3 value2) => new Vector3(VectorElement.MaxMagnitudeNumber(value1.X, value2.X), VectorElement.MaxMagnitudeNumber(value1.Y, value2.Y), VectorElement.MaxMagnitudeNumber(value1.Z, value2.Z));

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 BitwiseAnd(Vector3 left, Vector3 right) => left & right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 BitwiseOr(Vector3 left, Vector3 right) => left | right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Xor(Vector3 left, Vector3 right) => left ^ right;

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 AndNot(Vector3 left, Vector3 right) => new Vector3(VectorElement.AndNot(left.X, right.X), VectorElement.AndNot(left.Y, right.Y), VectorElement.AndNot(left.Z, right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 OnesComplement(Vector3 value) => ~value;

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 ConditionalSelect(Vector3 condition, Vector3 left, Vector3 right) => new Vector3(VectorElement.Select(condition.X, left.X, right.X), VectorElement.Select(condition.Y, left.Y, right.Y), VectorElement.Select(condition.Z, left.Z, right.Z));

		// ---- comparison: all bits of an element of the result are set where the comparison holds, and none where it does not ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Equals(Vector3 left, Vector3 right) => new Vector3(VectorElement.Mask(left.X == right.X), VectorElement.Mask(left.Y == right.Y), VectorElement.Mask(left.Z == right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll(Vector3 left, Vector3 right) => left.X == right.X && left.Y == right.Y && left.Z == right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny(Vector3 left, Vector3 right) => left.X == right.X || left.Y == right.Y || left.Z == right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 GreaterThan(Vector3 left, Vector3 right) => new Vector3(VectorElement.Mask(left.X > right.X), VectorElement.Mask(left.Y > right.Y), VectorElement.Mask(left.Z > right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll(Vector3 left, Vector3 right) => left.X > right.X && left.Y > right.Y && left.Z > right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny(Vector3 left, Vector3 right) => left.X > right.X || left.Y > right.Y || left.Z > right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 GreaterThanOrEqual(Vector3 left, Vector3 right) => new Vector3(VectorElement.Mask(left.X >= right.X), VectorElement.Mask(left.Y >= right.Y), VectorElement.Mask(left.Z >= right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll(Vector3 left, Vector3 right) => left.X >= right.X && left.Y >= right.Y && left.Z >= right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny(Vector3 left, Vector3 right) => left.X >= right.X || left.Y >= right.Y || left.Z >= right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 LessThan(Vector3 left, Vector3 right) => new Vector3(VectorElement.Mask(left.X < right.X), VectorElement.Mask(left.Y < right.Y), VectorElement.Mask(left.Z < right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll(Vector3 left, Vector3 right) => left.X < right.X && left.Y < right.Y && left.Z < right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny(Vector3 left, Vector3 right) => left.X < right.X || left.Y < right.Y || left.Z < right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 LessThanOrEqual(Vector3 left, Vector3 right) => new Vector3(VectorElement.Mask(left.X <= right.X), VectorElement.Mask(left.Y <= right.Y), VectorElement.Mask(left.Z <= right.Z));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll(Vector3 left, Vector3 right) => left.X <= right.X && left.Y <= right.Y && left.Z <= right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny(Vector3 left, Vector3 right) => left.X <= right.X || left.Y <= right.Y || left.Z <= right.Z;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsNaN(Vector3 vector) => new Vector3(VectorElement.Mask(float.IsNaN(vector.X)), VectorElement.Mask(float.IsNaN(vector.Y)), VectorElement.Mask(float.IsNaN(vector.Z)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsFinite(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsFinite(vector.X)), VectorElement.Mask(VectorElement.IsFinite(vector.Y)), VectorElement.Mask(VectorElement.IsFinite(vector.Z)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsInfinity(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsInfinity(vector.X)), VectorElement.Mask(VectorElement.IsInfinity(vector.Y)), VectorElement.Mask(VectorElement.IsInfinity(vector.Z)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsPositiveInfinity(Vector3 vector) => new Vector3(VectorElement.Mask(vector.X == float.PositiveInfinity), VectorElement.Mask(vector.Y == float.PositiveInfinity), VectorElement.Mask(vector.Z == float.PositiveInfinity));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsNegativeInfinity(Vector3 vector) => new Vector3(VectorElement.Mask(vector.X == float.NegativeInfinity), VectorElement.Mask(vector.Y == float.NegativeInfinity), VectorElement.Mask(vector.Z == float.NegativeInfinity));

		/// <summary>All bits set for the elements whose sign bit is set, which includes -0 and NaNs with the bit.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsNegative(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsNegative(vector.X)), VectorElement.Mask(VectorElement.IsNegative(vector.Y)), VectorElement.Mask(VectorElement.IsNegative(vector.Z)));

		/// <summary>All bits set for the elements whose sign bit is not set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsPositive(Vector3 vector) => new Vector3(VectorElement.Mask(!VectorElement.IsNegative(vector.X)), VectorElement.Mask(!VectorElement.IsNegative(vector.Y)), VectorElement.Mask(!VectorElement.IsNegative(vector.Z)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsZero(Vector3 vector) => new Vector3(VectorElement.Mask(vector.X == 0f), VectorElement.Mask(vector.Y == 0f), VectorElement.Mask(vector.Z == 0f));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsNormal(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsNormal(vector.X)), VectorElement.Mask(VectorElement.IsNormal(vector.Y)), VectorElement.Mask(VectorElement.IsNormal(vector.Z)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 IsSubnormal(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsSubnormal(vector.X)), VectorElement.Mask(VectorElement.IsSubnormal(vector.Y)), VectorElement.Mask(VectorElement.IsSubnormal(vector.Z)));

		public static Vector3 IsInteger(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsInteger(vector.X)), VectorElement.Mask(VectorElement.IsInteger(vector.Y)), VectorElement.Mask(VectorElement.IsInteger(vector.Z)));

		public static Vector3 IsEvenInteger(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsEvenInteger(vector.X)), VectorElement.Mask(VectorElement.IsEvenInteger(vector.Y)), VectorElement.Mask(VectorElement.IsEvenInteger(vector.Z)));

		public static Vector3 IsOddInteger(Vector3 vector) => new Vector3(VectorElement.Mask(VectorElement.IsOddInteger(vector.X)), VectorElement.Mask(VectorElement.IsOddInteger(vector.Y)), VectorElement.Mask(VectorElement.IsOddInteger(vector.Z)));

		// ---- searching ----

		/// <summary>All elements are equal to the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool All(Vector3 vector, float value) => vector.X == value && vector.Y == value && vector.Z == value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Any(Vector3 vector, float value) => vector.X == value || vector.Y == value || vector.Z == value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool None(Vector3 vector, float value) => !Any(vector, value);

		/// <summary>The number of elements that are equal to the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Count(Vector3 vector, float value) => (vector.X == value ? 1 : 0) + (vector.Y == value ? 1 : 0) + (vector.Z == value ? 1 : 0);

		/// <summary>The index of the first element that is equal to the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOf(Vector3 vector, float value) => vector.X == value ? 0 : (vector.Y == value ? 1 : (vector.Z == value ? 2 : -1));

		/// <summary>The index of the last element that is equal to the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOf(Vector3 vector, float value) => vector.Z == value ? 2 : (vector.Y == value ? 1 : (vector.X == value ? 0 : -1));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AllWhereAllBitsSet(Vector3 vector) => VectorElement.IsAllBitsSet(vector.X) && VectorElement.IsAllBitsSet(vector.Y) && VectorElement.IsAllBitsSet(vector.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AnyWhereAllBitsSet(Vector3 vector) => VectorElement.IsAllBitsSet(vector.X) || VectorElement.IsAllBitsSet(vector.Y) || VectorElement.IsAllBitsSet(vector.Z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool NoneWhereAllBitsSet(Vector3 vector) => !AnyWhereAllBitsSet(vector);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int CountWhereAllBitsSet(Vector3 vector) => (VectorElement.IsAllBitsSet(vector.X) ? 1 : 0) + (VectorElement.IsAllBitsSet(vector.Y) ? 1 : 0) + (VectorElement.IsAllBitsSet(vector.Z) ? 1 : 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOfWhereAllBitsSet(Vector3 vector) => VectorElement.IsAllBitsSet(vector.X) ? 0 : (VectorElement.IsAllBitsSet(vector.Y) ? 1 : (VectorElement.IsAllBitsSet(vector.Z) ? 2 : -1));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOfWhereAllBitsSet(Vector3 vector) => VectorElement.IsAllBitsSet(vector.Z) ? 2 : (VectorElement.IsAllBitsSet(vector.Y) ? 1 : (VectorElement.IsAllBitsSet(vector.X) ? 0 : -1));

		// ---- creation ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Create(float value) => new Vector3(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Create(Vector2 vector, float z) => new Vector3(vector.X, vector.Y, z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Create(float x, float y, float z) => new Vector3(x, y, z);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Create(ReadOnlySpan<float> values) => new Vector3(values);

		/// <summary>X set to the value and the other elements to 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 CreateScalar(float x) => new Vector3(x, 0f, 0f);

		/// <summary>Like CreateScalar: the other elements, which .NET leaves undefined, are 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 CreateScalarUnsafe(float x) => new Vector3(x, 0f, 0f);

		/// <summary>The elements at the given indices; an index that is not below 3 gives 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Shuffle(Vector3 vector, byte xIndex, byte yIndex, byte zIndex)
		{
			return new Vector3(ShuffleElement(vector, xIndex), ShuffleElement(vector, yIndex), ShuffleElement(vector, zIndex));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static float ShuffleElement(Vector3 vector, byte index) => index < ElementCount ? vector[index] : 0f;

		// ---- memory ----

		/// <summary>Reads a vector from memory. The Java target: declared, and unsafe code where it is called, like every member with a pointer.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector3 Load(float* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector3 LoadAligned(float* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector3 LoadAlignedNonTemporal(float* source);

		/// <summary>The Java target: the reference has to lead to an element of an array, and the bounds of the array are checked.</summary>
		public static Vector3 LoadUnsafe(ref readonly float source) => LoadUnsafe(in source, 0);

		public static Vector3 LoadUnsafe(ref readonly float source, nuint elementOffset)
		{
			float[] elements = ElementRefs.Elements(in source);
			int index = ElementRefs.IndexOf(in source) + (int)elementOffset;
			return new Vector3(elements[index], elements[index + 1], elements[index + 2]);
		}

		/// <summary>Copies the elements to the start of an array. Like in .NET a null array throws a NullReferenceException.</summary>
		public readonly void CopyTo(float[] array)
		{
			if (array.Length < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			array[0] = X;
			array[1] = Y;
			array[2] = Z;
		}

		public readonly void CopyTo(float[] array, int index)
		{
			if ((uint)index >= (uint)array.Length) throw new ArgumentOutOfRangeException("index");
			if ((array.Length - index) < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			array[index] = X;
			array[index + 1] = Y;
			array[index + 2] = Z;
		}

		public readonly void CopyTo(Span<float> destination)
		{
			if (destination.Length < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			destination[0] = X;
			destination[1] = Y;
			destination[2] = Z;
		}

		public readonly bool TryCopyTo(Span<float> destination)
		{
			if (destination.Length < ElementCount) return false;
			destination[0] = X;
			destination[1] = Y;
			destination[2] = Z;
			return true;
		}

		// ---- transformation ----

		/// <summary>Transforms a point by the matrix, as (x, y, z, 1): the sum of the rows scaled by the elements, with the products fused like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 Transform(Vector3 position, Matrix4x4 matrix)
		{
			return new Vector3(
				VectorElement.MultiplyAddEstimate(matrix.M31, position.Z, VectorElement.MultiplyAddEstimate(matrix.M21, position.Y, matrix.M11 * position.X)) + matrix.M41,
				VectorElement.MultiplyAddEstimate(matrix.M32, position.Z, VectorElement.MultiplyAddEstimate(matrix.M22, position.Y, matrix.M12 * position.X)) + matrix.M42,
				VectorElement.MultiplyAddEstimate(matrix.M33, position.Z, VectorElement.MultiplyAddEstimate(matrix.M23, position.Y, matrix.M13 * position.X)) + matrix.M43);
		}

		/// <summary>Rotates the vector by the quaternion.</summary>
		public static Vector3 Transform(Vector3 value, Quaternion rotation)
		{
			Vector4 result = Vector4.Transform(value, rotation);
			return new Vector3(result.X, result.Y, result.Z);
		}

		/// <summary>Transforms a direction: like Transform without the translation of the matrix.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector3 TransformNormal(Vector3 normal, Matrix4x4 matrix)
		{
			return new Vector3(
				VectorElement.MultiplyAddEstimate(matrix.M31, normal.Z, VectorElement.MultiplyAddEstimate(matrix.M21, normal.Y, matrix.M11 * normal.X)),
				VectorElement.MultiplyAddEstimate(matrix.M32, normal.Z, VectorElement.MultiplyAddEstimate(matrix.M22, normal.Y, matrix.M12 * normal.X)),
				VectorElement.MultiplyAddEstimate(matrix.M33, normal.Z, VectorElement.MultiplyAddEstimate(matrix.M23, normal.Y, matrix.M13 * normal.X)));
		}

		// ---- length, equality and text ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float Length() => MathF.Sqrt(LengthSquared());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float LengthSquared() => Dot(this, this);

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly bool Equals(Vector3 other) => VectorElement.Equals(X, other.X) && VectorElement.Equals(Y, other.Y) && VectorElement.Equals(Z, other.Z);

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Vector3 other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode()
		{
			int hash = VectorElement.HashCode(X);
			hash = (hash * 31) + VectorElement.HashCode(Y);
			hash = (hash * 31) + VectorElement.HashCode(Z);
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3&gt;</c>.</summary>
		public override readonly string ToString() => "<" + X.ToString() + ", " + Y.ToString() + ", " + Z.ToString() + ">";

		/// <summary>Like <see cref="ToString()"/>. Deviation from .NET: only the default formats are known, see <see cref="VectorElement.CheckFormat"/>.</summary>
		public readonly string ToString(string? format)
		{
			VectorElement.CheckFormat(format);
			return ToString();
		}
	}
}
