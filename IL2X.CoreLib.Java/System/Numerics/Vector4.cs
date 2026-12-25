using IL2X;
using IL2X.Runtime;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A vector of 4 single precision numbers, with the members of .NET.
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
	public struct Vector4 : IEquatable<Vector4>
	{
		public float X;
		public float Y;
		public float Z;
		public float W;

		internal const int ElementCount = 4;

		/// <summary>All elements set to the same value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector4(float value)
		{
			X = value;
			Y = value;
			Z = value;
			W = value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector4(Vector2 value, float z, float w)
		{
			X = value.X;
			Y = value.Y;
			Z = z;
			W = w;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector4(Vector3 value, float w)
		{
			X = value.X;
			Y = value.Y;
			Z = value.Z;
			W = w;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector4(float x, float y, float z, float w)
		{
			X = x;
			Y = y;
			Z = z;
			W = w;
		}

		/// <summary>The first 4 values of the span, which must not be shorter.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector4(ReadOnlySpan<float> values)
		{
			if (values.Length < ElementCount) throw new ArgumentOutOfRangeException("values");
			X = values[0];
			Y = values[1];
			Z = values[2];
			W = values[3];
		}

		// ---- constants ----

		public static Vector4 Zero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => default;
		}

		public static Vector4 One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(1f);
		}

		public static Vector4 UnitX
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(1f, 0f, 0f, 0f);
		}

		public static Vector4 UnitY
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(0f, 1f, 0f, 0f);
		}

		public static Vector4 UnitZ
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(0f, 0f, 1f, 0f);
		}

		public static Vector4 UnitW
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(0f, 0f, 0f, 1f);
		}

		/// <summary>All bits of all elements set, which is what the comparison methods return for elements where the comparison holds.</summary>
		public static Vector4 AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(VectorElement.Mask(true));
		}

		public static Vector4 E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(MathF.E);
		}

		public static Vector4 Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(float.Epsilon);
		}

		public static Vector4 NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(float.NaN);
		}

		public static Vector4 NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(float.NegativeInfinity);
		}

		public static Vector4 NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(-0f);
		}

		public static Vector4 Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(MathF.PI);
		}

		public static Vector4 PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(float.PositiveInfinity);
		}

		public static Vector4 Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Vector4(MathF.Tau);
		}

		// ---- elements ----

		/// <summary>The element at an index, which an ArgumentOutOfRangeException is thrown for when it is not below 4.</summary>
		public float this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get
			{
				if ((uint)index >= (uint)ElementCount) throw new ArgumentOutOfRangeException("index");
				return index == 0 ? X : index == 1 ? Y : index == 2 ? Z : W;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				if ((uint)index >= (uint)ElementCount) throw new ArgumentOutOfRangeException("index");
				if (index == 0) X = value;
				else if (index == 1) Y = value;
				else if (index == 2) Z = value;
				else W = value;
			}
		}

		// ---- operators ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator +(Vector4 left, Vector4 right) => new Vector4(left.X + right.X, left.Y + right.Y, left.Z + right.Z, left.W + right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator -(Vector4 left, Vector4 right) => new Vector4(left.X - right.X, left.Y - right.Y, left.Z - right.Z, left.W - right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator *(Vector4 left, Vector4 right) => new Vector4(left.X * right.X, left.Y * right.Y, left.Z * right.Z, left.W * right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator *(Vector4 left, float right) => new Vector4(left.X * right, left.Y * right, left.Z * right, left.W * right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator *(float left, Vector4 right) => new Vector4(right.X * left, right.Y * left, right.Z * left, right.W * left);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator /(Vector4 left, Vector4 right) => new Vector4(left.X / right.X, left.Y / right.Y, left.Z / right.Z, left.W / right.W);

		/// <summary>Every element is divided, like in .NET: not multiplied by the reciprocal, which rounds differently.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator /(Vector4 value1, float value2) => new Vector4(value1.X / value2, value1.Y / value2, value1.Z / value2, value1.W / value2);

		/// <summary>Flips the sign bits, so 0 becomes -0 (which 0 - value would not give).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator -(Vector4 value) => new Vector4(-value.X, -value.Y, -value.Z, -value.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator +(Vector4 value) => value;

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector4 left, Vector4 right) => left.X == right.X && left.Y == right.Y && left.Z == right.Z && left.W == right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector4 left, Vector4 right) => !(left == right);

		/// <summary>The operators on bits work on the bits of the elements; they are made for the results of the comparison methods.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator &(Vector4 left, Vector4 right) => new Vector4(VectorElement.And(left.X, right.X), VectorElement.And(left.Y, right.Y), VectorElement.And(left.Z, right.Z), VectorElement.And(left.W, right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator |(Vector4 left, Vector4 right) => new Vector4(VectorElement.Or(left.X, right.X), VectorElement.Or(left.Y, right.Y), VectorElement.Or(left.Z, right.Z), VectorElement.Or(left.W, right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator ^(Vector4 left, Vector4 right) => new Vector4(VectorElement.Xor(left.X, right.X), VectorElement.Xor(left.Y, right.Y), VectorElement.Xor(left.Z, right.Z), VectorElement.Xor(left.W, right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator ~(Vector4 value) => new Vector4(VectorElement.Not(value.X), VectorElement.Not(value.Y), VectorElement.Not(value.Z), VectorElement.Not(value.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator <<(Vector4 value, int shiftAmount) => new Vector4(VectorElement.ShiftLeft(value.X, shiftAmount), VectorElement.ShiftLeft(value.Y, shiftAmount), VectorElement.ShiftLeft(value.Z, shiftAmount), VectorElement.ShiftLeft(value.W, shiftAmount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator >>(Vector4 value, int shiftAmount) => new Vector4(VectorElement.ShiftRightArithmetic(value.X, shiftAmount), VectorElement.ShiftRightArithmetic(value.Y, shiftAmount), VectorElement.ShiftRightArithmetic(value.Z, shiftAmount), VectorElement.ShiftRightArithmetic(value.W, shiftAmount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 operator >>>(Vector4 value, int shiftAmount) => new Vector4(VectorElement.ShiftRightLogical(value.X, shiftAmount), VectorElement.ShiftRightLogical(value.Y, shiftAmount), VectorElement.ShiftRightLogical(value.Z, shiftAmount), VectorElement.ShiftRightLogical(value.W, shiftAmount));

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Abs(Vector4 value) => new Vector4(MathF.Abs(value.X), MathF.Abs(value.Y), MathF.Abs(value.Z), MathF.Abs(value.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Add(Vector4 left, Vector4 right) => new Vector4(left.X + right.X, left.Y + right.Y, left.Z + right.Z, left.W + right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Subtract(Vector4 left, Vector4 right) => new Vector4(left.X - right.X, left.Y - right.Y, left.Z - right.Z, left.W - right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Multiply(Vector4 left, Vector4 right) => new Vector4(left.X * right.X, left.Y * right.Y, left.Z * right.Z, left.W * right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Multiply(Vector4 left, float right) => left * right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Multiply(float left, Vector4 right) => left * right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Divide(Vector4 left, Vector4 right) => new Vector4(left.X / right.X, left.Y / right.Y, left.Z / right.Z, left.W / right.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Divide(Vector4 left, float divisor) => left / divisor;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Negate(Vector4 value) => new Vector4(-value.X, -value.Y, -value.Z, -value.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 SquareRoot(Vector4 value) => new Vector4(MathF.Sqrt(value.X), MathF.Sqrt(value.Y), MathF.Sqrt(value.Z), MathF.Sqrt(value.W));

		/// <summary>(left * right) + addend, fused: see <see cref="VectorElement.MultiplyAddEstimate"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 MultiplyAddEstimate(Vector4 left, Vector4 right, Vector4 addend) => new Vector4(VectorElement.MultiplyAddEstimate(left.X, right.X, addend.X), VectorElement.MultiplyAddEstimate(left.Y, right.Y, addend.Y), VectorElement.MultiplyAddEstimate(left.Z, right.Z, addend.Z), VectorElement.MultiplyAddEstimate(left.W, right.W, addend.W));

		/// <summary>(left * right) + addend where the products are not rounded.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 FusedMultiplyAdd(Vector4 left, Vector4 right, Vector4 addend) => new Vector4(MathF.FusedMultiplyAdd(left.X, right.X, addend.X), MathF.FusedMultiplyAdd(left.Y, right.Y, addend.Y), MathF.FusedMultiplyAdd(left.Z, right.Z, addend.Z), MathF.FusedMultiplyAdd(left.W, right.W, addend.W));

		/// <summary>The sum of the elements, added in the order of the vector code of .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Sum(Vector4 value) => (value.X + value.Y) + (value.Z + value.W);

		/// <summary>The dot product. The products are added in the order of the vector code of .NET: (x + y) + (z + w), with zeros for the elements the type does not have.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Dot(Vector4 vector1, Vector4 vector2) => (vector1.X * vector2.X + vector1.Y * vector2.Y) + (vector1.Z * vector2.Z + vector1.W * vector2.W);

		/// <summary>The cross product of the xyz parts; W is the product of both W. Like in .NET the first product of every element is fused with the subtraction.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Cross(Vector4 vector1, Vector4 vector2)
		{
			return new Vector4(
				VectorElement.MultiplyAddEstimate(vector1.Y, vector2.Z, -(vector1.Z * vector2.Y)),
				VectorElement.MultiplyAddEstimate(vector1.Z, vector2.X, -(vector1.X * vector2.Z)),
				VectorElement.MultiplyAddEstimate(vector1.X, vector2.Y, -(vector1.Y * vector2.X)),
				vector1.W * vector2.W);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Distance(Vector4 value1, Vector4 value2) => MathF.Sqrt(DistanceSquared(value1, value2));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float DistanceSquared(Vector4 value1, Vector4 value2) => (value1 - value2).LengthSquared();

		/// <summary>The vector divided by its length; all elements are NaN for the zero vector, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Normalize(Vector4 vector) => vector / vector.Length();

		/// <summary>value1 where amount is 0 and value2 where it is 1; see <see cref="VectorElement.Lerp"/>.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Lerp(Vector4 value1, Vector4 value2, float amount) => new Vector4(VectorElement.Lerp(value1.X, value2.X, amount), VectorElement.Lerp(value1.Y, value2.Y, amount), VectorElement.Lerp(value1.Z, value2.Z, amount), VectorElement.Lerp(value1.W, value2.W, amount));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Lerp(Vector4 value1, Vector4 value2, Vector4 amount) => new Vector4(VectorElement.Lerp(value1.X, value2.X, amount.X), VectorElement.Lerp(value1.Y, value2.Y, amount.Y), VectorElement.Lerp(value1.Z, value2.Z, amount.Z), VectorElement.Lerp(value1.W, value2.W, amount.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 DegreesToRadians(Vector4 degrees) => new Vector4(VectorElement.DegreesToRadians(degrees.X), VectorElement.DegreesToRadians(degrees.Y), VectorElement.DegreesToRadians(degrees.Z), VectorElement.DegreesToRadians(degrees.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 RadiansToDegrees(Vector4 radians) => new Vector4(VectorElement.RadiansToDegrees(radians.X), VectorElement.RadiansToDegrees(radians.Y), VectorElement.RadiansToDegrees(radians.Z), VectorElement.RadiansToDegrees(radians.W));

		/// <summary>Sqrt(x * x + y * y) for every element, without overflow in between.</summary>
		public static Vector4 Hypot(Vector4 x, Vector4 y) => new Vector4(VectorElement.Hypot(x.X, y.X), VectorElement.Hypot(x.Y, y.Y), VectorElement.Hypot(x.Z, y.Z), VectorElement.Hypot(x.W, y.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 CopySign(Vector4 value, Vector4 sign) => new Vector4(MathF.CopySign(value.X, sign.X), MathF.CopySign(value.Y, sign.Y), MathF.CopySign(value.Z, sign.Z), MathF.CopySign(value.W, sign.W));

		// ---- rounding ----

		/// <summary>Rounds to the nearest integers, halfway cases to the even one.</summary>
		public static Vector4 Round(Vector4 vector) => new Vector4(MathF.Round(vector.X), MathF.Round(vector.Y), MathF.Round(vector.Z), MathF.Round(vector.W));

		public static Vector4 Round(Vector4 vector, MidpointRounding mode) => new Vector4(MathF.Round(vector.X, mode), MathF.Round(vector.Y, mode), MathF.Round(vector.Z, mode), MathF.Round(vector.W, mode));

		public static Vector4 Truncate(Vector4 vector) => new Vector4(MathF.Truncate(vector.X), MathF.Truncate(vector.Y), MathF.Truncate(vector.Z), MathF.Truncate(vector.W));

		// ---- functions of the C library, element by element ----

		public static Vector4 Sin(Vector4 vector) => new Vector4(MathF.Sin(vector.X), MathF.Sin(vector.Y), MathF.Sin(vector.Z), MathF.Sin(vector.W));

		public static Vector4 Cos(Vector4 vector) => new Vector4(MathF.Cos(vector.X), MathF.Cos(vector.Y), MathF.Cos(vector.Z), MathF.Cos(vector.W));

		public static (Vector4 Sin, Vector4 Cos) SinCos(Vector4 vector) => (Sin(vector), Cos(vector));

		public static Vector4 Exp(Vector4 vector) => new Vector4(MathF.Exp(vector.X), MathF.Exp(vector.Y), MathF.Exp(vector.Z), MathF.Exp(vector.W));

		public static Vector4 Log(Vector4 vector) => new Vector4(MathF.Log(vector.X), MathF.Log(vector.Y), MathF.Log(vector.Z), MathF.Log(vector.W));

		public static Vector4 Log2(Vector4 vector) => new Vector4(MathF.Log2(vector.X), MathF.Log2(vector.Y), MathF.Log2(vector.Z), MathF.Log2(vector.W));

		// ---- minimum and maximum ----

		/// <summary>The smaller elements: the IEEE 754 minimum, where NaN wins and -0 is smaller than +0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Min(Vector4 value1, Vector4 value2) => new Vector4(MathF.Min(value1.X, value2.X), MathF.Min(value1.Y, value2.Y), MathF.Min(value1.Z, value2.Z), MathF.Min(value1.W, value2.W));

		/// <summary>The larger elements: the IEEE 754 maximum, where NaN wins and +0 is larger than -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Max(Vector4 value1, Vector4 value2) => new Vector4(MathF.Max(value1.X, value2.X), MathF.Max(value1.Y, value2.Y), MathF.Max(value1.Z, value2.Z), MathF.Max(value1.W, value2.W));

		/// <summary>Min(Max(value1, min), max), so max wins where min is above it.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Clamp(Vector4 value1, Vector4 min, Vector4 max) => Min(Max(value1, min), max);

		/// <summary>'value1 &lt; value2 ? value1 : value2' for every element, which is what the instruction of x86 computes.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 MinNative(Vector4 value1, Vector4 value2) => new Vector4(VectorElement.MinNative(value1.X, value2.X), VectorElement.MinNative(value1.Y, value2.Y), VectorElement.MinNative(value1.Z, value2.Z), VectorElement.MinNative(value1.W, value2.W));

		/// <summary>'value1 &gt; value2 ? value1 : value2' for every element, which is what the instruction of x86 computes.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 MaxNative(Vector4 value1, Vector4 value2) => new Vector4(VectorElement.MaxNative(value1.X, value2.X), VectorElement.MaxNative(value1.Y, value2.Y), VectorElement.MaxNative(value1.Z, value2.Z), VectorElement.MaxNative(value1.W, value2.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 ClampNative(Vector4 value1, Vector4 min, Vector4 max) => MinNative(MaxNative(value1, min), max);

		/// <summary>Like Min, but a number wins over NaN.</summary>
		public static Vector4 MinNumber(Vector4 value1, Vector4 value2) => new Vector4(VectorElement.MinNumber(value1.X, value2.X), VectorElement.MinNumber(value1.Y, value2.Y), VectorElement.MinNumber(value1.Z, value2.Z), VectorElement.MinNumber(value1.W, value2.W));

		/// <summary>Like Max, but a number wins over NaN.</summary>
		public static Vector4 MaxNumber(Vector4 value1, Vector4 value2) => new Vector4(VectorElement.MaxNumber(value1.X, value2.X), VectorElement.MaxNumber(value1.Y, value2.Y), VectorElement.MaxNumber(value1.Z, value2.Z), VectorElement.MaxNumber(value1.W, value2.W));

		/// <summary>The elements with the smaller magnitude.</summary>
		public static Vector4 MinMagnitude(Vector4 value1, Vector4 value2) => new Vector4(MathF.MinMagnitude(value1.X, value2.X), MathF.MinMagnitude(value1.Y, value2.Y), MathF.MinMagnitude(value1.Z, value2.Z), MathF.MinMagnitude(value1.W, value2.W));

		/// <summary>The elements with the larger magnitude.</summary>
		public static Vector4 MaxMagnitude(Vector4 value1, Vector4 value2) => new Vector4(MathF.MaxMagnitude(value1.X, value2.X), MathF.MaxMagnitude(value1.Y, value2.Y), MathF.MaxMagnitude(value1.Z, value2.Z), MathF.MaxMagnitude(value1.W, value2.W));

		public static Vector4 MinMagnitudeNumber(Vector4 value1, Vector4 value2) => new Vector4(VectorElement.MinMagnitudeNumber(value1.X, value2.X), VectorElement.MinMagnitudeNumber(value1.Y, value2.Y), VectorElement.MinMagnitudeNumber(value1.Z, value2.Z), VectorElement.MinMagnitudeNumber(value1.W, value2.W));

		public static Vector4 MaxMagnitudeNumber(Vector4 value1, Vector4 value2) => new Vector4(VectorElement.MaxMagnitudeNumber(value1.X, value2.X), VectorElement.MaxMagnitudeNumber(value1.Y, value2.Y), VectorElement.MaxMagnitudeNumber(value1.Z, value2.Z), VectorElement.MaxMagnitudeNumber(value1.W, value2.W));

		// ---- bits ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 BitwiseAnd(Vector4 left, Vector4 right) => left & right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 BitwiseOr(Vector4 left, Vector4 right) => left | right;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Xor(Vector4 left, Vector4 right) => left ^ right;

		/// <summary>left &amp; ~right</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 AndNot(Vector4 left, Vector4 right) => new Vector4(VectorElement.AndNot(left.X, right.X), VectorElement.AndNot(left.Y, right.Y), VectorElement.AndNot(left.Z, right.Z), VectorElement.AndNot(left.W, right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 OnesComplement(Vector4 value) => ~value;

		/// <summary>The bits of left where the bits of the condition are set and the bits of right where they are not.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 ConditionalSelect(Vector4 condition, Vector4 left, Vector4 right) => new Vector4(VectorElement.Select(condition.X, left.X, right.X), VectorElement.Select(condition.Y, left.Y, right.Y), VectorElement.Select(condition.Z, left.Z, right.Z), VectorElement.Select(condition.W, left.W, right.W));

		// ---- comparison: all bits of an element of the result are set where the comparison holds, and none where it does not ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Equals(Vector4 left, Vector4 right) => new Vector4(VectorElement.Mask(left.X == right.X), VectorElement.Mask(left.Y == right.Y), VectorElement.Mask(left.Z == right.Z), VectorElement.Mask(left.W == right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAll(Vector4 left, Vector4 right) => left.X == right.X && left.Y == right.Y && left.Z == right.Z && left.W == right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool EqualsAny(Vector4 left, Vector4 right) => left.X == right.X || left.Y == right.Y || left.Z == right.Z || left.W == right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 GreaterThan(Vector4 left, Vector4 right) => new Vector4(VectorElement.Mask(left.X > right.X), VectorElement.Mask(left.Y > right.Y), VectorElement.Mask(left.Z > right.Z), VectorElement.Mask(left.W > right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAll(Vector4 left, Vector4 right) => left.X > right.X && left.Y > right.Y && left.Z > right.Z && left.W > right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanAny(Vector4 left, Vector4 right) => left.X > right.X || left.Y > right.Y || left.Z > right.Z || left.W > right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 GreaterThanOrEqual(Vector4 left, Vector4 right) => new Vector4(VectorElement.Mask(left.X >= right.X), VectorElement.Mask(left.Y >= right.Y), VectorElement.Mask(left.Z >= right.Z), VectorElement.Mask(left.W >= right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAll(Vector4 left, Vector4 right) => left.X >= right.X && left.Y >= right.Y && left.Z >= right.Z && left.W >= right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool GreaterThanOrEqualAny(Vector4 left, Vector4 right) => left.X >= right.X || left.Y >= right.Y || left.Z >= right.Z || left.W >= right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 LessThan(Vector4 left, Vector4 right) => new Vector4(VectorElement.Mask(left.X < right.X), VectorElement.Mask(left.Y < right.Y), VectorElement.Mask(left.Z < right.Z), VectorElement.Mask(left.W < right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAll(Vector4 left, Vector4 right) => left.X < right.X && left.Y < right.Y && left.Z < right.Z && left.W < right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanAny(Vector4 left, Vector4 right) => left.X < right.X || left.Y < right.Y || left.Z < right.Z || left.W < right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 LessThanOrEqual(Vector4 left, Vector4 right) => new Vector4(VectorElement.Mask(left.X <= right.X), VectorElement.Mask(left.Y <= right.Y), VectorElement.Mask(left.Z <= right.Z), VectorElement.Mask(left.W <= right.W));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAll(Vector4 left, Vector4 right) => left.X <= right.X && left.Y <= right.Y && left.Z <= right.Z && left.W <= right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool LessThanOrEqualAny(Vector4 left, Vector4 right) => left.X <= right.X || left.Y <= right.Y || left.Z <= right.Z || left.W <= right.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsNaN(Vector4 vector) => new Vector4(VectorElement.Mask(float.IsNaN(vector.X)), VectorElement.Mask(float.IsNaN(vector.Y)), VectorElement.Mask(float.IsNaN(vector.Z)), VectorElement.Mask(float.IsNaN(vector.W)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsFinite(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsFinite(vector.X)), VectorElement.Mask(VectorElement.IsFinite(vector.Y)), VectorElement.Mask(VectorElement.IsFinite(vector.Z)), VectorElement.Mask(VectorElement.IsFinite(vector.W)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsInfinity(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsInfinity(vector.X)), VectorElement.Mask(VectorElement.IsInfinity(vector.Y)), VectorElement.Mask(VectorElement.IsInfinity(vector.Z)), VectorElement.Mask(VectorElement.IsInfinity(vector.W)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsPositiveInfinity(Vector4 vector) => new Vector4(VectorElement.Mask(vector.X == float.PositiveInfinity), VectorElement.Mask(vector.Y == float.PositiveInfinity), VectorElement.Mask(vector.Z == float.PositiveInfinity), VectorElement.Mask(vector.W == float.PositiveInfinity));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsNegativeInfinity(Vector4 vector) => new Vector4(VectorElement.Mask(vector.X == float.NegativeInfinity), VectorElement.Mask(vector.Y == float.NegativeInfinity), VectorElement.Mask(vector.Z == float.NegativeInfinity), VectorElement.Mask(vector.W == float.NegativeInfinity));

		/// <summary>All bits set for the elements whose sign bit is set, which includes -0 and NaNs with the bit.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsNegative(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsNegative(vector.X)), VectorElement.Mask(VectorElement.IsNegative(vector.Y)), VectorElement.Mask(VectorElement.IsNegative(vector.Z)), VectorElement.Mask(VectorElement.IsNegative(vector.W)));

		/// <summary>All bits set for the elements whose sign bit is not set.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsPositive(Vector4 vector) => new Vector4(VectorElement.Mask(!VectorElement.IsNegative(vector.X)), VectorElement.Mask(!VectorElement.IsNegative(vector.Y)), VectorElement.Mask(!VectorElement.IsNegative(vector.Z)), VectorElement.Mask(!VectorElement.IsNegative(vector.W)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsZero(Vector4 vector) => new Vector4(VectorElement.Mask(vector.X == 0f), VectorElement.Mask(vector.Y == 0f), VectorElement.Mask(vector.Z == 0f), VectorElement.Mask(vector.W == 0f));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsNormal(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsNormal(vector.X)), VectorElement.Mask(VectorElement.IsNormal(vector.Y)), VectorElement.Mask(VectorElement.IsNormal(vector.Z)), VectorElement.Mask(VectorElement.IsNormal(vector.W)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 IsSubnormal(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsSubnormal(vector.X)), VectorElement.Mask(VectorElement.IsSubnormal(vector.Y)), VectorElement.Mask(VectorElement.IsSubnormal(vector.Z)), VectorElement.Mask(VectorElement.IsSubnormal(vector.W)));

		public static Vector4 IsInteger(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsInteger(vector.X)), VectorElement.Mask(VectorElement.IsInteger(vector.Y)), VectorElement.Mask(VectorElement.IsInteger(vector.Z)), VectorElement.Mask(VectorElement.IsInteger(vector.W)));

		public static Vector4 IsEvenInteger(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsEvenInteger(vector.X)), VectorElement.Mask(VectorElement.IsEvenInteger(vector.Y)), VectorElement.Mask(VectorElement.IsEvenInteger(vector.Z)), VectorElement.Mask(VectorElement.IsEvenInteger(vector.W)));

		public static Vector4 IsOddInteger(Vector4 vector) => new Vector4(VectorElement.Mask(VectorElement.IsOddInteger(vector.X)), VectorElement.Mask(VectorElement.IsOddInteger(vector.Y)), VectorElement.Mask(VectorElement.IsOddInteger(vector.Z)), VectorElement.Mask(VectorElement.IsOddInteger(vector.W)));

		// ---- searching ----

		/// <summary>All elements are equal to the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool All(Vector4 vector, float value) => vector.X == value && vector.Y == value && vector.Z == value && vector.W == value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Any(Vector4 vector, float value) => vector.X == value || vector.Y == value || vector.Z == value || vector.W == value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool None(Vector4 vector, float value) => !Any(vector, value);

		/// <summary>The number of elements that are equal to the value.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Count(Vector4 vector, float value) => (vector.X == value ? 1 : 0) + (vector.Y == value ? 1 : 0) + (vector.Z == value ? 1 : 0) + (vector.W == value ? 1 : 0);

		/// <summary>The index of the first element that is equal to the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOf(Vector4 vector, float value) => vector.X == value ? 0 : (vector.Y == value ? 1 : (vector.Z == value ? 2 : (vector.W == value ? 3 : -1)));

		/// <summary>The index of the last element that is equal to the value, or -1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOf(Vector4 vector, float value) => vector.W == value ? 3 : (vector.Z == value ? 2 : (vector.Y == value ? 1 : (vector.X == value ? 0 : -1)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AllWhereAllBitsSet(Vector4 vector) => VectorElement.IsAllBitsSet(vector.X) && VectorElement.IsAllBitsSet(vector.Y) && VectorElement.IsAllBitsSet(vector.Z) && VectorElement.IsAllBitsSet(vector.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AnyWhereAllBitsSet(Vector4 vector) => VectorElement.IsAllBitsSet(vector.X) || VectorElement.IsAllBitsSet(vector.Y) || VectorElement.IsAllBitsSet(vector.Z) || VectorElement.IsAllBitsSet(vector.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool NoneWhereAllBitsSet(Vector4 vector) => !AnyWhereAllBitsSet(vector);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int CountWhereAllBitsSet(Vector4 vector) => (VectorElement.IsAllBitsSet(vector.X) ? 1 : 0) + (VectorElement.IsAllBitsSet(vector.Y) ? 1 : 0) + (VectorElement.IsAllBitsSet(vector.Z) ? 1 : 0) + (VectorElement.IsAllBitsSet(vector.W) ? 1 : 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOfWhereAllBitsSet(Vector4 vector) => VectorElement.IsAllBitsSet(vector.X) ? 0 : (VectorElement.IsAllBitsSet(vector.Y) ? 1 : (VectorElement.IsAllBitsSet(vector.Z) ? 2 : (VectorElement.IsAllBitsSet(vector.W) ? 3 : -1)));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOfWhereAllBitsSet(Vector4 vector) => VectorElement.IsAllBitsSet(vector.W) ? 3 : (VectorElement.IsAllBitsSet(vector.Z) ? 2 : (VectorElement.IsAllBitsSet(vector.Y) ? 1 : (VectorElement.IsAllBitsSet(vector.X) ? 0 : -1)));

		// ---- creation ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Create(float value) => new Vector4(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Create(Vector2 vector, float z, float w) => new Vector4(vector.X, vector.Y, z, w);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Create(Vector3 vector, float w) => new Vector4(vector.X, vector.Y, vector.Z, w);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Create(float x, float y, float z, float w) => new Vector4(x, y, z, w);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Create(ReadOnlySpan<float> values) => new Vector4(values);

		/// <summary>X set to the value and the other elements to 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 CreateScalar(float x) => new Vector4(x, 0f, 0f, 0f);

		/// <summary>Like CreateScalar: the other elements, which .NET leaves undefined, are 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 CreateScalarUnsafe(float x) => new Vector4(x, 0f, 0f, 0f);

		/// <summary>The elements at the given indices; an index that is not below 4 gives 0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Shuffle(Vector4 vector, byte xIndex, byte yIndex, byte zIndex, byte wIndex)
		{
			return new Vector4(ShuffleElement(vector, xIndex), ShuffleElement(vector, yIndex), ShuffleElement(vector, zIndex), ShuffleElement(vector, wIndex));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static float ShuffleElement(Vector4 vector, byte index) => index < ElementCount ? vector[index] : 0f;

		// ---- memory ----

		/// <summary>Reads a vector from memory. The Java target: declared, and unsafe code where it is called, like every member with a pointer.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector4 Load(float* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector4 LoadAligned(float* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern unsafe Vector4 LoadAlignedNonTemporal(float* source);

		/// <summary>The Java target: the reference has to lead to an element of an array, and the bounds of the array are checked.</summary>
		public static Vector4 LoadUnsafe(ref readonly float source) => LoadUnsafe(in source, 0);

		public static Vector4 LoadUnsafe(ref readonly float source, nuint elementOffset)
		{
			float[] elements = ElementRefs.Elements(in source);
			int index = ElementRefs.IndexOf(in source) + (int)elementOffset;
			return new Vector4(elements[index], elements[index + 1], elements[index + 2], elements[index + 3]);
		}

		/// <summary>Copies the elements to the start of an array. Like in .NET a null array throws a NullReferenceException.</summary>
		public readonly void CopyTo(float[] array)
		{
			if (array.Length < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			array[0] = X;
			array[1] = Y;
			array[2] = Z;
			array[3] = W;
		}

		public readonly void CopyTo(float[] array, int index)
		{
			if ((uint)index >= (uint)array.Length) throw new ArgumentOutOfRangeException("index");
			if ((array.Length - index) < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			array[index] = X;
			array[index + 1] = Y;
			array[index + 2] = Z;
			array[index + 3] = W;
		}

		public readonly void CopyTo(Span<float> destination)
		{
			if (destination.Length < ElementCount) throw new ArgumentException("Destination is too short.", "destination");
			destination[0] = X;
			destination[1] = Y;
			destination[2] = Z;
			destination[3] = W;
		}

		public readonly bool TryCopyTo(Span<float> destination)
		{
			if (destination.Length < ElementCount) return false;
			destination[0] = X;
			destination[1] = Y;
			destination[2] = Z;
			destination[3] = W;
			return true;
		}

		// ---- transformation ----

		/// <summary>Transforms a point by the matrix, as (x, y, 0, 1).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Transform(Vector2 position, Matrix4x4 matrix)
		{
			return new Vector4(
				VectorElement.MultiplyAddEstimate(matrix.M21, position.Y, matrix.M11 * position.X) + matrix.M41,
				VectorElement.MultiplyAddEstimate(matrix.M22, position.Y, matrix.M12 * position.X) + matrix.M42,
				VectorElement.MultiplyAddEstimate(matrix.M23, position.Y, matrix.M13 * position.X) + matrix.M43,
				VectorElement.MultiplyAddEstimate(matrix.M24, position.Y, matrix.M14 * position.X) + matrix.M44);
		}

		/// <summary>Transforms a point by the matrix, as (x, y, z, 1).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Transform(Vector3 position, Matrix4x4 matrix)
		{
			return new Vector4(
				VectorElement.MultiplyAddEstimate(matrix.M31, position.Z, VectorElement.MultiplyAddEstimate(matrix.M21, position.Y, matrix.M11 * position.X)) + matrix.M41,
				VectorElement.MultiplyAddEstimate(matrix.M32, position.Z, VectorElement.MultiplyAddEstimate(matrix.M22, position.Y, matrix.M12 * position.X)) + matrix.M42,
				VectorElement.MultiplyAddEstimate(matrix.M33, position.Z, VectorElement.MultiplyAddEstimate(matrix.M23, position.Y, matrix.M13 * position.X)) + matrix.M43,
				VectorElement.MultiplyAddEstimate(matrix.M34, position.Z, VectorElement.MultiplyAddEstimate(matrix.M24, position.Y, matrix.M14 * position.X)) + matrix.M44);
		}

		/// <summary>Transforms the vector by the matrix: the sum of the rows scaled by the elements, with the products fused like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector4 Transform(Vector4 vector, Matrix4x4 matrix)
		{
			return new Vector4(
				VectorElement.MultiplyAddEstimate(matrix.M41, vector.W, VectorElement.MultiplyAddEstimate(matrix.M31, vector.Z, VectorElement.MultiplyAddEstimate(matrix.M21, vector.Y, matrix.M11 * vector.X))),
				VectorElement.MultiplyAddEstimate(matrix.M42, vector.W, VectorElement.MultiplyAddEstimate(matrix.M32, vector.Z, VectorElement.MultiplyAddEstimate(matrix.M22, vector.Y, matrix.M12 * vector.X))),
				VectorElement.MultiplyAddEstimate(matrix.M43, vector.W, VectorElement.MultiplyAddEstimate(matrix.M33, vector.Z, VectorElement.MultiplyAddEstimate(matrix.M23, vector.Y, matrix.M13 * vector.X))),
				VectorElement.MultiplyAddEstimate(matrix.M44, vector.W, VectorElement.MultiplyAddEstimate(matrix.M34, vector.Z, VectorElement.MultiplyAddEstimate(matrix.M24, vector.Y, matrix.M14 * vector.X))));
		}

		/// <summary>Rotates the vector, as (x, y, 0, 1), by the quaternion.</summary>
		public static Vector4 Transform(Vector2 value, Quaternion rotation) => Transform(new Vector4(value.X, value.Y, 0.0f, 1.0f), rotation);

		/// <summary>Rotates the vector, as (x, y, z, 1), by the quaternion.</summary>
		public static Vector4 Transform(Vector3 value, Quaternion rotation) => Transform(new Vector4(value.X, value.Y, value.Z, 1.0f), rotation);

		/// <summary>
		/// Rotates the xyz part of the vector by the quaternion. Like in .NET (and DirectXMath) this is the product
		/// rotation * value * Conjugate(rotation) of quaternions, with the element W taking part in it.
		/// </summary>
		public static Vector4 Transform(Vector4 value, Quaternion rotation)
		{
			Quaternion conjugate = Quaternion.Conjugate(rotation);
			Quaternion temp = Quaternion.Concatenate(conjugate, new Quaternion(value.X, value.Y, value.Z, value.W));
			Quaternion result = Quaternion.Concatenate(temp, rotation);
			return new Vector4(result.X, result.Y, result.Z, result.W);
		}

		// ---- length, equality and text ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float Length() => MathF.Sqrt(LengthSquared());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float LengthSquared() => Dot(this, this);

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly bool Equals(Vector4 other) => VectorElement.Equals(X, other.X) && VectorElement.Equals(Y, other.Y) && VectorElement.Equals(Z, other.Z) && VectorElement.Equals(W, other.W);

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Vector4 other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode()
		{
			int hash = VectorElement.HashCode(X);
			hash = (hash * 31) + VectorElement.HashCode(Y);
			hash = (hash * 31) + VectorElement.HashCode(Z);
			hash = (hash * 31) + VectorElement.HashCode(W);
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3, 4&gt;</c>.</summary>
		public override readonly string ToString() => "<" + X.ToString() + ", " + Y.ToString() + ", " + Z.ToString() + ", " + W.ToString() + ">";

		/// <summary>Like <see cref="ToString()"/>. Deviation from .NET: only the default formats are known, see <see cref="VectorElement.CheckFormat"/>.</summary>
		public readonly string ToString(string? format)
		{
			VectorElement.CheckFormat(format);
			return ToString();
		}
	}
}
