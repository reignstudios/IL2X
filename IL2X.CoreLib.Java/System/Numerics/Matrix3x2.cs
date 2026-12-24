using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A 3x2 matrix for transformations in two dimensions: the rows X and Y are the images of the axes and the
	/// row Z is the translation. Vectors are rows, so a product of matrices applies the left one first.
	///
	/// The code is scalar and follows the operations of .NET one by one, so that it returns the same bits.
	///
	/// Deviation from .NET: GetHashCode is not randomized per process.
	/// </summary>
	public struct Matrix3x2 : IEquatable<Matrix3x2>
	{
		private const int RowCount = 3;
		private const int ColumnCount = 2;

		// 0.1% of a degree: rotations this close to a multiple of 90 degrees get the exact sine and cosine
		private const float RotationEpsilon = 0.001f * MathF.PI / 180f;

		/// <summary>The first element of the first row.</summary>
		public float M11;

		/// <summary>The second element of the first row.</summary>
		public float M12;

		/// <summary>The first element of the second row.</summary>
		public float M21;

		/// <summary>The second element of the second row.</summary>
		public float M22;

		/// <summary>The first element of the third row.</summary>
		public float M31;

		/// <summary>The second element of the third row.</summary>
		public float M32;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Matrix3x2(float m11, float m12, float m21, float m22, float m31, float m32)
		{
			M11 = m11;
			M12 = m12;
			M21 = m21;
			M22 = m22;
			M31 = m31;
			M32 = m32;
		}

		/// <summary>The matrix that does not change what it transforms.</summary>
		public static Matrix3x2 Identity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Matrix3x2(1f, 0f, 0f, 1f, 0f, 0f);
		}

		public readonly bool IsIdentity
		{
			get => M11 == 1f && M12 == 0f && M21 == 0f && M22 == 1f && M31 == 0f && M32 == 0f;
		}

		/// <summary>The third row.</summary>
		public Vector2 Translation
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector2(M31, M32);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M31 = value.X;
				M32 = value.Y;
			}
		}

		/// <summary>The first row.</summary>
		public Vector2 X
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector2(M11, M12);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M11 = value.X;
				M12 = value.Y;
			}
		}

		/// <summary>The second row.</summary>
		public Vector2 Y
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector2(M21, M22);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M21 = value.X;
				M22 = value.Y;
			}
		}

		/// <summary>The third row.</summary>
		public Vector2 Z
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector2(M31, M32);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M31 = value.X;
				M32 = value.Y;
			}
		}

		/// <summary>The row at an index, which an ArgumentOutOfRangeException is thrown for when it is not below 3.</summary>
		public Vector2 this[int row]
		{
			readonly get
			{
				if ((uint)row >= RowCount) throw new ArgumentOutOfRangeException("row");
				return row == 0 ? new Vector2(M11, M12) : row == 1 ? new Vector2(M21, M22) : new Vector2(M31, M32);
			}

			set
			{
				if ((uint)row >= RowCount) throw new ArgumentOutOfRangeException("row");
				switch (row)
				{
					case 0: M11 = value.X; M12 = value.Y; break;
					case 1: M21 = value.X; M22 = value.Y; break;
					case 2: M31 = value.X; M32 = value.Y; break;
				}
			}
		}

		/// <summary>The element at a row and a column, which an ArgumentOutOfRangeException is thrown for when they are not below 3 and 2.</summary>
		public float this[int row, int column]
		{
			readonly get
			{
				if ((uint)row >= RowCount || (uint)column >= ColumnCount) throw new ArgumentOutOfRangeException(row >= RowCount || row < 0 ? "row" : "column");
				return this[row][column];
			}

			set
			{
				if ((uint)row >= RowCount || (uint)column >= ColumnCount) throw new ArgumentOutOfRangeException(row >= RowCount || row < 0 ? "row" : "column");
				Vector2 changed = this[row];
				changed[column] = value;
				this[row] = changed;
			}
		}

		// ---- operators ----

		public static Matrix3x2 operator +(Matrix3x2 value1, Matrix3x2 value2)
		{
			return new Matrix3x2(
				value1.M11 + value2.M11, value1.M12 + value2.M12,
				value1.M21 + value2.M21, value1.M22 + value2.M22,
				value1.M31 + value2.M31, value1.M32 + value2.M32);
		}

		public static Matrix3x2 operator -(Matrix3x2 value1, Matrix3x2 value2)
		{
			return new Matrix3x2(
				value1.M11 - value2.M11, value1.M12 - value2.M12,
				value1.M21 - value2.M21, value1.M22 - value2.M22,
				value1.M31 - value2.M31, value1.M32 - value2.M32);
		}

		public static Matrix3x2 operator -(Matrix3x2 value)
		{
			return new Matrix3x2(
				-value.M11, -value.M12,
				-value.M21, -value.M22,
				-value.M31, -value.M32);
		}

		/// <summary>The transformation value1 followed by the transformation value2.</summary>
		public static Matrix3x2 operator *(Matrix3x2 value1, Matrix3x2 value2)
		{
			return new Matrix3x2(
				value1.M11 * value2.M11 + value1.M12 * value2.M21,
				value1.M11 * value2.M12 + value1.M12 * value2.M22,
				value1.M21 * value2.M11 + value1.M22 * value2.M21,
				value1.M21 * value2.M12 + value1.M22 * value2.M22,
				value1.M31 * value2.M11 + value1.M32 * value2.M21 + value2.M31,
				value1.M31 * value2.M12 + value1.M32 * value2.M22 + value2.M32);
		}

		public static Matrix3x2 operator *(Matrix3x2 value1, float value2)
		{
			return new Matrix3x2(
				value1.M11 * value2, value1.M12 * value2,
				value1.M21 * value2, value1.M22 * value2,
				value1.M31 * value2, value1.M32 * value2);
		}

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		public static bool operator ==(Matrix3x2 value1, Matrix3x2 value2)
		{
			return value1.M11 == value2.M11 && value1.M12 == value2.M12
				&& value1.M21 == value2.M21 && value1.M22 == value2.M22
				&& value1.M31 == value2.M31 && value1.M32 == value2.M32;
		}

		public static bool operator !=(Matrix3x2 value1, Matrix3x2 value2) => !(value1 == value2);

		public static Matrix3x2 Add(Matrix3x2 value1, Matrix3x2 value2) => value1 + value2;

		public static Matrix3x2 Subtract(Matrix3x2 value1, Matrix3x2 value2) => value1 - value2;

		public static Matrix3x2 Multiply(Matrix3x2 value1, Matrix3x2 value2) => value1 * value2;

		public static Matrix3x2 Multiply(Matrix3x2 value1, float value2) => value1 * value2;

		public static Matrix3x2 Negate(Matrix3x2 value) => -value;

		// ---- creation ----

		/// <summary>All elements set to the same value.</summary>
		public static Matrix3x2 Create(float value) => new Matrix3x2(value, value, value, value, value, value);

		/// <summary>All rows set to the same vector.</summary>
		public static Matrix3x2 Create(Vector2 value) => new Matrix3x2(value.X, value.Y, value.X, value.Y, value.X, value.Y);

		public static Matrix3x2 Create(Vector2 x, Vector2 y, Vector2 z) => new Matrix3x2(x.X, x.Y, y.X, y.Y, z.X, z.Y);

		public static Matrix3x2 Create(float m11, float m12, float m21, float m22, float m31, float m32) => new Matrix3x2(m11, m12, m21, m22, m31, m32);

		/// <summary>
		/// The sine and cosine of a rotation. Like in .NET the angle is reduced to [-Pi, Pi] first and angles
		/// within 0.1% of a degree of a multiple of 90 degrees give the exact values 0, 1 and -1.
		/// </summary>
		private static void RotationSinCos(float radians, out float s, out float c)
		{
			radians = MathF.IEEERemainder(radians, MathF.Tau);

			if (radians > -RotationEpsilon && radians < RotationEpsilon)
			{
				c = 1;
				s = 0;
			}
			else if (radians > MathF.PI / 2 - RotationEpsilon && radians < MathF.PI / 2 + RotationEpsilon)
			{
				c = 0;
				s = 1;
			}
			else if (radians < -MathF.PI + RotationEpsilon || radians > MathF.PI - RotationEpsilon)
			{
				c = -1;
				s = 0;
			}
			else if (radians > -MathF.PI / 2 - RotationEpsilon && radians < -MathF.PI / 2 + RotationEpsilon)
			{
				c = 0;
				s = -1;
			}
			else
			{
				s = MathF.Sin(radians);
				c = MathF.Cos(radians);
			}
		}

		/// <summary>The rotation by an angle in radians around the origin.</summary>
		public static Matrix3x2 CreateRotation(float radians)
		{
			RotationSinCos(radians, out float s, out float c);

			// [  c  s ]
			// [ -s  c ]
			// [  0  0 ]
			return new Matrix3x2(c, s, -s, c, 0f, 0f);
		}

		/// <summary>The rotation by an angle in radians around a point.</summary>
		public static Matrix3x2 CreateRotation(float radians, Vector2 centerPoint)
		{
			RotationSinCos(radians, out float s, out float c);

			float x = centerPoint.X * (1 - c) + centerPoint.Y * s;
			float y = centerPoint.Y * (1 - c) - centerPoint.X * s;

			// [  c  s ]
			// [ -s  c ]
			// [  x  y ]
			return new Matrix3x2(c, s, -s, c, x, y);
		}

		public static Matrix3x2 CreateScale(Vector2 scales) => new Matrix3x2(scales.X, 0f, 0f, scales.Y, 0f, 0f);

		public static Matrix3x2 CreateScale(float xScale, float yScale) => new Matrix3x2(xScale, 0f, 0f, yScale, 0f, 0f);

		/// <summary>The scale that leaves the center point where it is.</summary>
		public static Matrix3x2 CreateScale(float xScale, float yScale, Vector2 centerPoint)
		{
			return new Matrix3x2(xScale, 0f, 0f, yScale, centerPoint.X * (1f - xScale), centerPoint.Y * (1f - yScale));
		}

		/// <summary>The scale that leaves the center point where it is.</summary>
		public static Matrix3x2 CreateScale(Vector2 scales, Vector2 centerPoint)
		{
			return new Matrix3x2(scales.X, 0f, 0f, scales.Y, centerPoint.X * (1f - scales.X), centerPoint.Y * (1f - scales.Y));
		}

		public static Matrix3x2 CreateScale(float scale) => new Matrix3x2(scale, 0f, 0f, scale, 0f, 0f);

		/// <summary>The scale that leaves the center point where it is.</summary>
		public static Matrix3x2 CreateScale(float scale, Vector2 centerPoint)
		{
			return new Matrix3x2(scale, 0f, 0f, scale, centerPoint.X * (1f - scale), centerPoint.Y * (1f - scale));
		}

		/// <summary>The skew by the angles (in radians) along the x and the y axis.</summary>
		public static Matrix3x2 CreateSkew(float radiansX, float radiansY)
		{
			return new Matrix3x2(1f, MathF.Tan(radiansY), MathF.Tan(radiansX), 1f, 0f, 0f);
		}

		/// <summary>The skew by the angles (in radians) along the x and the y axis that leaves the center point where it is.</summary>
		public static Matrix3x2 CreateSkew(float radiansX, float radiansY, Vector2 centerPoint)
		{
			float xTan = MathF.Tan(radiansX);
			float yTan = MathF.Tan(radiansY);

			float tx = -centerPoint.Y * xTan;
			float ty = -centerPoint.X * yTan;

			return new Matrix3x2(1f, yTan, xTan, 1f, tx, ty);
		}

		public static Matrix3x2 CreateTranslation(Vector2 position) => new Matrix3x2(1f, 0f, 0f, 1f, position.X, position.Y);

		public static Matrix3x2 CreateTranslation(float xPosition, float yPosition) => new Matrix3x2(1f, 0f, 0f, 1f, xPosition, yPosition);

		// ---- functions ----

		/// <summary>The opposite transformation. False, with all elements of the result NaN, for a matrix that cannot be inverted (its determinant is 0).</summary>
		public static bool Invert(Matrix3x2 matrix, out Matrix3x2 result)
		{
			float det = (matrix.M11 * matrix.M22) - (matrix.M21 * matrix.M12);

			if (MathF.Abs(det) < float.Epsilon)
			{
				result = new Matrix3x2(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN, float.NaN);
				return false;
			}

			float invDet = 1.0f / det;

			result = new Matrix3x2(
				+matrix.M22 * invDet,
				-matrix.M12 * invDet,
				-matrix.M21 * invDet,
				+matrix.M11 * invDet,
				(matrix.M21 * matrix.M32 - matrix.M31 * matrix.M22) * invDet,
				(matrix.M31 * matrix.M12 - matrix.M11 * matrix.M32) * invDet);
			return true;
		}

		/// <summary>Interpolates every element: matrix1 where amount is 0 and matrix2 where it is 1; see <see cref="VectorElement.Lerp"/>.</summary>
		public static Matrix3x2 Lerp(Matrix3x2 matrix1, Matrix3x2 matrix2, float amount)
		{
			return new Matrix3x2(
				VectorElement.Lerp(matrix1.M11, matrix2.M11, amount), VectorElement.Lerp(matrix1.M12, matrix2.M12, amount),
				VectorElement.Lerp(matrix1.M21, matrix2.M21, amount), VectorElement.Lerp(matrix1.M22, matrix2.M22, amount),
				VectorElement.Lerp(matrix1.M31, matrix2.M31, amount), VectorElement.Lerp(matrix1.M32, matrix2.M32, amount));
		}

		/// <summary>The determinant of the matrix as a 3x3 matrix with the third column (0, 0, 1): the factor by which it scales areas.</summary>
		public readonly float GetDeterminant() => (M11 * M22) - (M21 * M12);

		public readonly float GetElement(int row, int column) => this[row, column];

		public readonly Vector2 GetRow(int index) => this[index];

		/// <summary>A copy of the matrix with one element replaced.</summary>
		public readonly Matrix3x2 WithElement(int row, int column, float value)
		{
			Matrix3x2 result = this;
			result[row, column] = value;
			return result;
		}

		/// <summary>A copy of the matrix with one row replaced.</summary>
		public readonly Matrix3x2 WithRow(int index, Vector2 value)
		{
			Matrix3x2 result = this;
			result[index] = value;
			return result;
		}

		// ---- equality and text ----

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		public readonly bool Equals(Matrix3x2 other)
		{
			return VectorElement.Equals(M11, other.M11) && VectorElement.Equals(M12, other.M12)
				&& VectorElement.Equals(M21, other.M21) && VectorElement.Equals(M22, other.M22)
				&& VectorElement.Equals(M31, other.M31) && VectorElement.Equals(M32, other.M32);
		}

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Matrix3x2 other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode()
		{
			int hash = VectorElement.HashCode(M11);
			hash = (hash * 31) + VectorElement.HashCode(M12);
			hash = (hash * 31) + VectorElement.HashCode(M21);
			hash = (hash * 31) + VectorElement.HashCode(M22);
			hash = (hash * 31) + VectorElement.HashCode(M31);
			hash = (hash * 31) + VectorElement.HashCode(M32);
			return hash;
		}

		/// <summary>The elements in the form <c>{ {M11:1 M12:0} {M21:0 M22:1} {M31:0 M32:0} }</c>.</summary>
		public override readonly string ToString()
		{
			return "{ {M11:" + M11.ToString() + " M12:" + M12.ToString() + "} {M21:" + M21.ToString() + " M22:" + M22.ToString() + "} {M31:" + M31.ToString() + " M32:" + M32.ToString() + "} }";
		}
	}
}
