using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A 4x4 matrix for transformations in three dimensions. Vectors are rows: the rows X, Y and Z are the images
	/// of the axes, the row W is the translation, and a product of matrices applies the left one first.
	///
	/// The code is scalar and written to return the bits .NET returns on a x64 CPU with FMA, in every SIMD
	/// level: it follows the vector code of .NET element by element, see <see cref="VectorElement"/> for the
	/// order of sums and the fused multiply-add.
	///
	/// Deviations from .NET:
	///  - GetHashCode is not randomized per process: equal matrices have the same hash code in every run.
	///  - CreateFromYawPitchRoll: see <see cref="Quaternion.CreateFromYawPitchRoll"/>.
	/// </summary>
	public struct Matrix4x4 : IEquatable<Matrix4x4>
	{
		internal const int RowCount = 4;
		internal const int ColumnCount = 4;

		private const float BillboardEpsilon = 1e-4f;
		private const float BillboardMinAngle = 1.0f - (0.1f * (MathF.PI / 180.0f)); // 0.1 degrees
		private const float DecomposeEpsilon = 0.0001f;

		/// <summary>The element in row 1, column 1.</summary>
		public float M11;

		/// <summary>The element in row 1, column 2.</summary>
		public float M12;

		/// <summary>The element in row 1, column 3.</summary>
		public float M13;

		/// <summary>The element in row 1, column 4.</summary>
		public float M14;

		/// <summary>The element in row 2, column 1.</summary>
		public float M21;

		/// <summary>The element in row 2, column 2.</summary>
		public float M22;

		/// <summary>The element in row 2, column 3.</summary>
		public float M23;

		/// <summary>The element in row 2, column 4.</summary>
		public float M24;

		/// <summary>The element in row 3, column 1.</summary>
		public float M31;

		/// <summary>The element in row 3, column 2.</summary>
		public float M32;

		/// <summary>The element in row 3, column 3.</summary>
		public float M33;

		/// <summary>The element in row 3, column 4.</summary>
		public float M34;

		/// <summary>The element in row 4, column 1.</summary>
		public float M41;

		/// <summary>The element in row 4, column 2.</summary>
		public float M42;

		/// <summary>The element in row 4, column 3.</summary>
		public float M43;

		/// <summary>The element in row 4, column 4.</summary>
		public float M44;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Matrix4x4(
			float m11, float m12, float m13, float m14,
			float m21, float m22, float m23, float m24,
			float m31, float m32, float m33, float m34,
			float m41, float m42, float m43, float m44)
		{
			M11 = m11;
			M12 = m12;
			M13 = m13;
			M14 = m14;
			M21 = m21;
			M22 = m22;
			M23 = m23;
			M24 = m24;
			M31 = m31;
			M32 = m32;
			M33 = m33;
			M34 = m34;
			M41 = m41;
			M42 = m42;
			M43 = m43;
			M44 = m44;
		}

		/// <summary>The transformation in two dimensions as one in three dimensions that leaves z as it is.</summary>
		public Matrix4x4(Matrix3x2 value)
		{
			M11 = value.M11;
			M12 = value.M12;
			M13 = 0f;
			M14 = 0f;

			M21 = value.M21;
			M22 = value.M22;
			M23 = 0f;
			M24 = 0f;

			M31 = 0f;
			M32 = 0f;
			M33 = 1f;
			M34 = 0f;

			M41 = value.M31;
			M42 = value.M32;
			M43 = 0f;
			M44 = 1f;
		}

		/// <summary>The matrix that does not change what it transforms.</summary>
		public static Matrix4x4 Identity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Matrix4x4(
				1f, 0f, 0f, 0f,
				0f, 1f, 0f, 0f,
				0f, 0f, 1f, 0f,
				0f, 0f, 0f, 1f);
		}

		public readonly bool IsIdentity
		{
			get => M11 == 1f && M12 == 0f && M13 == 0f && M14 == 0f
				&& M21 == 0f && M22 == 1f && M23 == 0f && M24 == 0f
				&& M31 == 0f && M32 == 0f && M33 == 1f && M34 == 0f
				&& M41 == 0f && M42 == 0f && M43 == 0f && M44 == 1f;
		}

		/// <summary>The first three elements of the fourth row.</summary>
		public Vector3 Translation
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector3(M41, M42, M43);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M41 = value.X;
				M42 = value.Y;
				M43 = value.Z;
			}
		}

		/// <summary>The first row.</summary>
		public Vector4 X
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector4(M11, M12, M13, M14);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M11 = value.X;
				M12 = value.Y;
				M13 = value.Z;
				M14 = value.W;
			}
		}

		/// <summary>The second row.</summary>
		public Vector4 Y
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector4(M21, M22, M23, M24);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M21 = value.X;
				M22 = value.Y;
				M23 = value.Z;
				M24 = value.W;
			}
		}

		/// <summary>The third row.</summary>
		public Vector4 Z
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector4(M31, M32, M33, M34);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M31 = value.X;
				M32 = value.Y;
				M33 = value.Z;
				M34 = value.W;
			}
		}

		/// <summary>The fourth row.</summary>
		public Vector4 W
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get => new Vector4(M41, M42, M43, M44);

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				M41 = value.X;
				M42 = value.Y;
				M43 = value.Z;
				M44 = value.W;
			}
		}

		/// <summary>The row at an index, which an ArgumentOutOfRangeException is thrown for when it is not below 4.</summary>
		public Vector4 this[int row]
		{
			readonly get
			{
				if ((uint)row >= RowCount) throw new ArgumentOutOfRangeException("row");
				return row == 0 ? new Vector4(M11, M12, M13, M14) : row == 1 ? new Vector4(M21, M22, M23, M24) : row == 2 ? new Vector4(M31, M32, M33, M34) : new Vector4(M41, M42, M43, M44);
			}

			set
			{
				if ((uint)row >= RowCount) throw new ArgumentOutOfRangeException("row");
				switch (row)
				{
					case 0: M11 = value.X; M12 = value.Y; M13 = value.Z; M14 = value.W; break;
					case 1: M21 = value.X; M22 = value.Y; M23 = value.Z; M24 = value.W; break;
					case 2: M31 = value.X; M32 = value.Y; M33 = value.Z; M34 = value.W; break;
					case 3: M41 = value.X; M42 = value.Y; M43 = value.Z; M44 = value.W; break;
				}
			}
		}

		/// <summary>The element at a row and a column, which an ArgumentOutOfRangeException is thrown for when they are not below 4.</summary>
		public float this[int row, int column]
		{
			readonly get
			{
				if ((uint)row >= RowCount || (uint)column >= ColumnCount) throw new ArgumentOutOfRangeException((uint)row >= RowCount ? "row" : "column");
				return this[row][column];
			}

			set
			{
				if ((uint)row >= RowCount || (uint)column >= ColumnCount) throw new ArgumentOutOfRangeException((uint)row >= RowCount ? "row" : "column");
				Vector4 changed = this[row];
				changed[column] = value;
				this[row] = changed;
			}
		}

		// ---- operators ----

		public static Matrix4x4 operator +(Matrix4x4 value1, Matrix4x4 value2)
		{
			return new Matrix4x4(
				value1.M11 + value2.M11, value1.M12 + value2.M12, value1.M13 + value2.M13, value1.M14 + value2.M14,
				value1.M21 + value2.M21, value1.M22 + value2.M22, value1.M23 + value2.M23, value1.M24 + value2.M24,
				value1.M31 + value2.M31, value1.M32 + value2.M32, value1.M33 + value2.M33, value1.M34 + value2.M34,
				value1.M41 + value2.M41, value1.M42 + value2.M42, value1.M43 + value2.M43, value1.M44 + value2.M44);
		}

		public static Matrix4x4 operator -(Matrix4x4 value1, Matrix4x4 value2)
		{
			return new Matrix4x4(
				value1.M11 - value2.M11, value1.M12 - value2.M12, value1.M13 - value2.M13, value1.M14 - value2.M14,
				value1.M21 - value2.M21, value1.M22 - value2.M22, value1.M23 - value2.M23, value1.M24 - value2.M24,
				value1.M31 - value2.M31, value1.M32 - value2.M32, value1.M33 - value2.M33, value1.M34 - value2.M34,
				value1.M41 - value2.M41, value1.M42 - value2.M42, value1.M43 - value2.M43, value1.M44 - value2.M44);
		}

		public static Matrix4x4 operator -(Matrix4x4 value)
		{
			return new Matrix4x4(
				-value.M11, -value.M12, -value.M13, -value.M14,
				-value.M21, -value.M22, -value.M23, -value.M24,
				-value.M31, -value.M32, -value.M33, -value.M34,
				-value.M41, -value.M42, -value.M43, -value.M44);
		}

		/// <summary>
		/// The transformation value1 followed by the transformation value2. Every row of the result is the row of
		/// value1 transformed by value2, see <see cref="Vector4.Transform(Vector4, Matrix4x4)"/>: the first product
		/// of an element is rounded and the other three are fused onto it, like in .NET.
		/// </summary>
		public static Matrix4x4 operator *(Matrix4x4 value1, Matrix4x4 value2)
		{
			return new Matrix4x4(
				VectorElement.MultiplyAddEstimate(value2.M41, value1.M14, VectorElement.MultiplyAddEstimate(value2.M31, value1.M13, VectorElement.MultiplyAddEstimate(value2.M21, value1.M12, value1.M11 * value2.M11))),
				VectorElement.MultiplyAddEstimate(value2.M42, value1.M14, VectorElement.MultiplyAddEstimate(value2.M32, value1.M13, VectorElement.MultiplyAddEstimate(value2.M22, value1.M12, value1.M11 * value2.M12))),
				VectorElement.MultiplyAddEstimate(value2.M43, value1.M14, VectorElement.MultiplyAddEstimate(value2.M33, value1.M13, VectorElement.MultiplyAddEstimate(value2.M23, value1.M12, value1.M11 * value2.M13))),
				VectorElement.MultiplyAddEstimate(value2.M44, value1.M14, VectorElement.MultiplyAddEstimate(value2.M34, value1.M13, VectorElement.MultiplyAddEstimate(value2.M24, value1.M12, value1.M11 * value2.M14))),
				VectorElement.MultiplyAddEstimate(value2.M41, value1.M24, VectorElement.MultiplyAddEstimate(value2.M31, value1.M23, VectorElement.MultiplyAddEstimate(value2.M21, value1.M22, value1.M21 * value2.M11))),
				VectorElement.MultiplyAddEstimate(value2.M42, value1.M24, VectorElement.MultiplyAddEstimate(value2.M32, value1.M23, VectorElement.MultiplyAddEstimate(value2.M22, value1.M22, value1.M21 * value2.M12))),
				VectorElement.MultiplyAddEstimate(value2.M43, value1.M24, VectorElement.MultiplyAddEstimate(value2.M33, value1.M23, VectorElement.MultiplyAddEstimate(value2.M23, value1.M22, value1.M21 * value2.M13))),
				VectorElement.MultiplyAddEstimate(value2.M44, value1.M24, VectorElement.MultiplyAddEstimate(value2.M34, value1.M23, VectorElement.MultiplyAddEstimate(value2.M24, value1.M22, value1.M21 * value2.M14))),
				VectorElement.MultiplyAddEstimate(value2.M41, value1.M34, VectorElement.MultiplyAddEstimate(value2.M31, value1.M33, VectorElement.MultiplyAddEstimate(value2.M21, value1.M32, value1.M31 * value2.M11))),
				VectorElement.MultiplyAddEstimate(value2.M42, value1.M34, VectorElement.MultiplyAddEstimate(value2.M32, value1.M33, VectorElement.MultiplyAddEstimate(value2.M22, value1.M32, value1.M31 * value2.M12))),
				VectorElement.MultiplyAddEstimate(value2.M43, value1.M34, VectorElement.MultiplyAddEstimate(value2.M33, value1.M33, VectorElement.MultiplyAddEstimate(value2.M23, value1.M32, value1.M31 * value2.M13))),
				VectorElement.MultiplyAddEstimate(value2.M44, value1.M34, VectorElement.MultiplyAddEstimate(value2.M34, value1.M33, VectorElement.MultiplyAddEstimate(value2.M24, value1.M32, value1.M31 * value2.M14))),
				VectorElement.MultiplyAddEstimate(value2.M41, value1.M44, VectorElement.MultiplyAddEstimate(value2.M31, value1.M43, VectorElement.MultiplyAddEstimate(value2.M21, value1.M42, value1.M41 * value2.M11))),
				VectorElement.MultiplyAddEstimate(value2.M42, value1.M44, VectorElement.MultiplyAddEstimate(value2.M32, value1.M43, VectorElement.MultiplyAddEstimate(value2.M22, value1.M42, value1.M41 * value2.M12))),
				VectorElement.MultiplyAddEstimate(value2.M43, value1.M44, VectorElement.MultiplyAddEstimate(value2.M33, value1.M43, VectorElement.MultiplyAddEstimate(value2.M23, value1.M42, value1.M41 * value2.M13))),
				VectorElement.MultiplyAddEstimate(value2.M44, value1.M44, VectorElement.MultiplyAddEstimate(value2.M34, value1.M43, VectorElement.MultiplyAddEstimate(value2.M24, value1.M42, value1.M41 * value2.M14))));
		}

		public static Matrix4x4 operator *(Matrix4x4 value1, float value2)
		{
			return new Matrix4x4(
				value1.M11 * value2, value1.M12 * value2, value1.M13 * value2, value1.M14 * value2,
				value1.M21 * value2, value1.M22 * value2, value1.M23 * value2, value1.M24 * value2,
				value1.M31 * value2, value1.M32 * value2, value1.M33 * value2, value1.M34 * value2,
				value1.M41 * value2, value1.M42 * value2, value1.M43 * value2, value1.M44 * value2);
		}

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		public static bool operator ==(Matrix4x4 value1, Matrix4x4 value2)
		{
			return value1.M11 == value2.M11 && value1.M12 == value2.M12 && value1.M13 == value2.M13 && value1.M14 == value2.M14
				&& value1.M21 == value2.M21 && value1.M22 == value2.M22 && value1.M23 == value2.M23 && value1.M24 == value2.M24
				&& value1.M31 == value2.M31 && value1.M32 == value2.M32 && value1.M33 == value2.M33 && value1.M34 == value2.M34
				&& value1.M41 == value2.M41 && value1.M42 == value2.M42 && value1.M43 == value2.M43 && value1.M44 == value2.M44;
		}

		public static bool operator !=(Matrix4x4 value1, Matrix4x4 value2) => !(value1 == value2);

		public static Matrix4x4 Add(Matrix4x4 value1, Matrix4x4 value2) => value1 + value2;

		public static Matrix4x4 Subtract(Matrix4x4 value1, Matrix4x4 value2) => value1 - value2;

		public static Matrix4x4 Multiply(Matrix4x4 value1, Matrix4x4 value2) => value1 * value2;

		public static Matrix4x4 Multiply(Matrix4x4 value1, float value2) => value1 * value2;

		public static Matrix4x4 Negate(Matrix4x4 value) => -value;

		// ---- creation ----

		/// <summary>All elements set to the same value.</summary>
		public static Matrix4x4 Create(float value) => Create(new Vector4(value));

		public static Matrix4x4 Create(Matrix3x2 value) => new Matrix4x4(value);

		/// <summary>All rows set to the same vector.</summary>
		public static Matrix4x4 Create(Vector4 value) => Create(value, value, value, value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Matrix4x4 Create(Vector4 x, Vector4 y, Vector4 z, Vector4 w)
		{
			return new Matrix4x4(
				x.X, x.Y, x.Z, x.W,
				y.X, y.Y, y.Z, y.W,
				z.X, z.Y, z.Z, z.W,
				w.X, w.Y, w.Z, w.W);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Matrix4x4 Create(
			float m11, float m12, float m13, float m14,
			float m21, float m22, float m23, float m24,
			float m31, float m32, float m33, float m34,
			float m41, float m42, float m43, float m44)
		{
			return new Matrix4x4(
				m11, m12, m13, m14,
				m21, m22, m23, m24,
				m31, m32, m33, m34,
				m41, m42, m43, m44);
		}

		/// <summary>The matrix with the given axes as its first three rows (their W is 0) and a position as its translation.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Matrix4x4 FromAxes(Vector3 axisX, Vector3 axisY, Vector3 axisZ, Vector3 position)
		{
			return new Matrix4x4(
				axisX.X, axisX.Y, axisX.Z, 0f,
				axisY.X, axisY.Y, axisY.Z, 0f,
				axisZ.X, axisZ.Y, axisZ.Z, 0f,
				position.X, position.Y, position.Z, 1f);
		}

		/// <summary>The rotation that makes an object at a position face the camera (a spherical billboard), for right-handed coordinates.</summary>
		public static Matrix4x4 CreateBillboard(Vector3 objectPosition, Vector3 cameraPosition, Vector3 cameraUpVector, Vector3 cameraForwardVector)
		{
			Vector3 axisZ = objectPosition - cameraPosition;

			// object and camera are at about the same position: face where the camera is facing
			if (axisZ.LengthSquared() < BillboardEpsilon) axisZ = -cameraForwardVector;
			else axisZ = Vector3.Normalize(axisZ);

			Vector3 axisX = Vector3.Normalize(Vector3.Cross(cameraUpVector, axisZ));
			Vector3 axisY = Vector3.Cross(axisZ, axisX);

			return FromAxes(axisX, axisY, axisZ, objectPosition);
		}

		/// <summary>The rotation that makes an object at a position face the camera (a spherical billboard), for left-handed coordinates.</summary>
		public static Matrix4x4 CreateBillboardLeftHanded(Vector3 objectPosition, Vector3 cameraPosition, Vector3 cameraUpVector, Vector3 cameraForwardVector)
		{
			Vector3 axisZ = cameraPosition - objectPosition;

			if (axisZ.LengthSquared() < BillboardEpsilon) axisZ = cameraForwardVector;
			else axisZ = Vector3.Normalize(axisZ);

			Vector3 axisX = Vector3.Normalize(Vector3.Cross(cameraUpVector, axisZ));
			Vector3 axisY = Vector3.Cross(axisZ, axisX);

			return FromAxes(axisX, axisY, axisZ, objectPosition);
		}

		/// <summary>The rotation around an axis that makes an object face the camera as far as the axis allows (a cylindrical billboard), for right-handed coordinates.</summary>
		public static Matrix4x4 CreateConstrainedBillboard(Vector3 objectPosition, Vector3 cameraPosition, Vector3 rotateAxis, Vector3 cameraForwardVector, Vector3 objectForwardVector)
		{
			Vector3 faceDir = objectPosition - cameraPosition;

			if (faceDir.LengthSquared() < BillboardEpsilon) faceDir = -cameraForwardVector;
			else faceDir = Vector3.Normalize(faceDir);

			Vector3 axisY = rotateAxis;

			// the direction to face is within 0.1 degrees of the axis: use the forward vector of the object, and
			// one of the coordinate axes when that one is along the axis too
			float dot = Vector3.Dot(axisY, faceDir);

			if (MathF.Abs(dot) > BillboardMinAngle)
			{
				faceDir = objectForwardVector;
				dot = Vector3.Dot(axisY, faceDir);

				if (MathF.Abs(dot) > BillboardMinAngle)
				{
					faceDir = (MathF.Abs(axisY.Z) > BillboardMinAngle) ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, -1f);
				}
			}

			Vector3 axisX = Vector3.Normalize(Vector3.Cross(axisY, faceDir));
			Vector3 axisZ = Vector3.Normalize(Vector3.Cross(axisX, axisY));

			return FromAxes(axisX, axisY, axisZ, objectPosition);
		}

		/// <summary>The rotation around an axis that makes an object face the camera as far as the axis allows (a cylindrical billboard), for left-handed coordinates.</summary>
		public static Matrix4x4 CreateConstrainedBillboardLeftHanded(Vector3 objectPosition, Vector3 cameraPosition, Vector3 rotateAxis, Vector3 cameraForwardVector, Vector3 objectForwardVector)
		{
			Vector3 faceDir = cameraPosition - objectPosition;

			if (faceDir.LengthSquared() < BillboardEpsilon) faceDir = cameraForwardVector;
			else faceDir = Vector3.Normalize(faceDir);

			Vector3 axisY = rotateAxis;
			float dot = Vector3.Dot(axisY, faceDir);

			if (MathF.Abs(dot) > BillboardMinAngle)
			{
				faceDir = -objectForwardVector;
				dot = Vector3.Dot(axisY, faceDir);

				if (MathF.Abs(dot) > BillboardMinAngle)
				{
					faceDir = (MathF.Abs(axisY.Z) > BillboardMinAngle) ? new Vector3(-1f, 0f, 0f) : new Vector3(0f, 0f, -1f);
				}
			}

			Vector3 axisX = Vector3.Normalize(Vector3.Cross(axisY, faceDir));
			Vector3 axisZ = Vector3.Normalize(Vector3.Cross(axisX, axisY));

			return FromAxes(axisX, axisY, axisZ, objectPosition);
		}

		/// <summary>The rotation by an angle (in radians) around an axis, which has to have the length 1.</summary>
		public static Matrix4x4 CreateFromAxisAngle(Vector3 axis, float angle) => CreateFromQuaternion(Quaternion.CreateFromAxisAngle(axis, angle));

		/// <summary>The rotation of a quaternion.</summary>
		public static Matrix4x4 CreateFromQuaternion(Quaternion quaternion)
		{
			float xx = quaternion.X * quaternion.X;
			float yy = quaternion.Y * quaternion.Y;
			float zz = quaternion.Z * quaternion.Z;

			float xy = quaternion.X * quaternion.Y;
			float wz = quaternion.Z * quaternion.W;
			float xz = quaternion.Z * quaternion.X;
			float wy = quaternion.Y * quaternion.W;
			float yz = quaternion.Y * quaternion.Z;
			float wx = quaternion.X * quaternion.W;

			return new Matrix4x4(
				1.0f - 2.0f * (yy + zz), 2.0f * (xy + wz), 2.0f * (xz - wy), 0f,
				2.0f * (xy - wz), 1.0f - 2.0f * (zz + xx), 2.0f * (yz + wx), 0f,
				2.0f * (xz + wy), 2.0f * (yz - wx), 1.0f - 2.0f * (yy + xx), 0f,
				0f, 0f, 0f, 1f);
		}

		/// <summary>The rotation by roll around the z axis, then pitch around the x axis, then yaw around the y axis (all in radians).</summary>
		public static Matrix4x4 CreateFromYawPitchRoll(float yaw, float pitch, float roll) => CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll));

		/// <summary>The view matrix of a camera at a position that looks at a target, for right-handed coordinates.</summary>
		public static Matrix4x4 CreateLookAt(Vector3 cameraPosition, Vector3 cameraTarget, Vector3 cameraUpVector)
		{
			return CreateLookTo(cameraPosition, cameraTarget - cameraPosition, cameraUpVector);
		}

		/// <summary>The view matrix of a camera at a position that looks at a target, for left-handed coordinates.</summary>
		public static Matrix4x4 CreateLookAtLeftHanded(Vector3 cameraPosition, Vector3 cameraTarget, Vector3 cameraUpVector)
		{
			return CreateLookToLeftHanded(cameraPosition, cameraTarget - cameraPosition, cameraUpVector);
		}

		/// <summary>The view matrix of a camera at a position that looks in a direction, for right-handed coordinates.</summary>
		public static Matrix4x4 CreateLookTo(Vector3 cameraPosition, Vector3 cameraDirection, Vector3 cameraUpVector)
		{
			return CreateLookToLeftHanded(cameraPosition, -cameraDirection, cameraUpVector);
		}

		/// <summary>The view matrix of a camera at a position that looks in a direction, for left-handed coordinates.</summary>
		public static Matrix4x4 CreateLookToLeftHanded(Vector3 cameraPosition, Vector3 cameraDirection, Vector3 cameraUpVector)
		{
			Vector3 axisZ = Vector3.Normalize(cameraDirection);
			Vector3 axisX = Vector3.Normalize(Vector3.Cross(cameraUpVector, axisZ));
			Vector3 axisY = Vector3.Cross(axisZ, axisX);

			Vector3 negativeCameraPosition = -cameraPosition;

			// the axes are the columns
			return new Matrix4x4(
				axisX.X, axisY.X, axisZ.X, 0f,
				axisX.Y, axisY.Y, axisZ.Y, 0f,
				axisX.Z, axisY.Z, axisZ.Z, 0f,
				Vector3.Dot(axisX, negativeCameraPosition), Vector3.Dot(axisY, negativeCameraPosition), Vector3.Dot(axisZ, negativeCameraPosition), 1f);
		}

		/// <summary>The orthographic projection of a view volume of the given size around the z axis, for right-handed coordinates.</summary>
		public static Matrix4x4 CreateOrthographic(float width, float height, float zNearPlane, float zFarPlane)
		{
			float range = 1.0f / (zNearPlane - zFarPlane);

			return new Matrix4x4(
				2.0f / width, 0f, 0f, 0f,
				0f, 2.0f / height, 0f, 0f,
				0f, 0f, range, 0f,
				0f, 0f, range * zNearPlane, 1f);
		}

		/// <summary>The orthographic projection of a view volume of the given size around the z axis, for left-handed coordinates.</summary>
		public static Matrix4x4 CreateOrthographicLeftHanded(float width, float height, float zNearPlane, float zFarPlane)
		{
			float range = 1.0f / (zFarPlane - zNearPlane);

			return new Matrix4x4(
				2.0f / width, 0f, 0f, 0f,
				0f, 2.0f / height, 0f, 0f,
				0f, 0f, range, 0f,
				0f, 0f, -range * zNearPlane, 1f);
		}

		/// <summary>The orthographic projection of a view volume with the given bounds, for right-handed coordinates.</summary>
		public static Matrix4x4 CreateOrthographicOffCenter(float left, float right, float bottom, float top, float zNearPlane, float zFarPlane)
		{
			float reciprocalWidth = 1.0f / (right - left);
			float reciprocalHeight = 1.0f / (top - bottom);
			float range = 1.0f / (zNearPlane - zFarPlane);

			return new Matrix4x4(
				reciprocalWidth + reciprocalWidth, 0f, 0f, 0f,
				0f, reciprocalHeight + reciprocalHeight, 0f, 0f,
				0f, 0f, range, 0f,
				-(left + right) * reciprocalWidth, -(top + bottom) * reciprocalHeight, range * zNearPlane, 1f);
		}

		/// <summary>The orthographic projection of a view volume with the given bounds, for left-handed coordinates.</summary>
		public static Matrix4x4 CreateOrthographicOffCenterLeftHanded(float left, float right, float bottom, float top, float zNearPlane, float zFarPlane)
		{
			float reciprocalWidth = 1.0f / (right - left);
			float reciprocalHeight = 1.0f / (top - bottom);
			float range = 1.0f / (zFarPlane - zNearPlane);

			return new Matrix4x4(
				reciprocalWidth + reciprocalWidth, 0f, 0f, 0f,
				0f, reciprocalHeight + reciprocalHeight, 0f, 0f,
				0f, 0f, range, 0f,
				-(left + right) * reciprocalWidth, -(top + bottom) * reciprocalHeight, -range * zNearPlane, 1f);
		}

		/// <summary>The distances of the planes of a perspective projection have to be above 0, and the far plane behind the near plane.</summary>
		private static void CheckPlaneDistances(float nearPlaneDistance, float farPlaneDistance)
		{
			if (nearPlaneDistance <= 0.0f) throw new ArgumentOutOfRangeException("nearPlaneDistance");
			if (farPlaneDistance <= 0.0f) throw new ArgumentOutOfRangeException("farPlaneDistance");
			if (nearPlaneDistance >= farPlaneDistance) throw new ArgumentOutOfRangeException("nearPlaneDistance");
		}

		/// <summary>The field of view of a perspective projection has to be between 0 and Pi.</summary>
		private static void CheckFieldOfView(float fieldOfView)
		{
			if (fieldOfView <= 0.0f) throw new ArgumentOutOfRangeException("fieldOfView");
			if (fieldOfView >= MathF.PI) throw new ArgumentOutOfRangeException("fieldOfView");
		}

		/// <summary>The perspective projection with a near plane of the given size, for right-handed coordinates. The far plane can be at infinity.</summary>
		public static Matrix4x4 CreatePerspective(float width, float height, float nearPlaneDistance, float farPlaneDistance)
		{
			CheckPlaneDistances(nearPlaneDistance, farPlaneDistance);

			float dblNearPlaneDistance = nearPlaneDistance + nearPlaneDistance;
			float range = float.IsPositiveInfinity(farPlaneDistance) ? -1.0f : farPlaneDistance / (nearPlaneDistance - farPlaneDistance);

			return new Matrix4x4(
				dblNearPlaneDistance / width, 0f, 0f, 0f,
				0f, dblNearPlaneDistance / height, 0f, 0f,
				0f, 0f, range, -1.0f,
				0f, 0f, range * nearPlaneDistance, 0f);
		}

		/// <summary>The perspective projection with a near plane of the given size, for left-handed coordinates. The far plane can be at infinity.</summary>
		public static Matrix4x4 CreatePerspectiveLeftHanded(float width, float height, float nearPlaneDistance, float farPlaneDistance)
		{
			CheckPlaneDistances(nearPlaneDistance, farPlaneDistance);

			float dblNearPlaneDistance = nearPlaneDistance + nearPlaneDistance;
			float range = float.IsPositiveInfinity(farPlaneDistance) ? 1.0f : farPlaneDistance / (farPlaneDistance - nearPlaneDistance);

			return new Matrix4x4(
				dblNearPlaneDistance / width, 0f, 0f, 0f,
				0f, dblNearPlaneDistance / height, 0f, 0f,
				0f, 0f, range, 1.0f,
				0f, 0f, -range * nearPlaneDistance, 0f);
		}

		/// <summary>The perspective projection with a vertical field of view (in radians) and an aspect ratio (width / height), for right-handed coordinates.</summary>
		public static Matrix4x4 CreatePerspectiveFieldOfView(float fieldOfView, float aspectRatio, float nearPlaneDistance, float farPlaneDistance)
		{
			CheckFieldOfView(fieldOfView);
			CheckPlaneDistances(nearPlaneDistance, farPlaneDistance);

			float height = 1.0f / MathF.Tan(fieldOfView * 0.5f);
			float width = height / aspectRatio;
			float range = float.IsPositiveInfinity(farPlaneDistance) ? -1.0f : farPlaneDistance / (nearPlaneDistance - farPlaneDistance);

			return new Matrix4x4(
				width, 0f, 0f, 0f,
				0f, height, 0f, 0f,
				0f, 0f, range, -1.0f,
				0f, 0f, range * nearPlaneDistance, 0f);
		}

		/// <summary>The perspective projection with a vertical field of view (in radians) and an aspect ratio (width / height), for left-handed coordinates.</summary>
		public static Matrix4x4 CreatePerspectiveFieldOfViewLeftHanded(float fieldOfView, float aspectRatio, float nearPlaneDistance, float farPlaneDistance)
		{
			CheckFieldOfView(fieldOfView);
			CheckPlaneDistances(nearPlaneDistance, farPlaneDistance);

			float height = 1.0f / MathF.Tan(fieldOfView * 0.5f);
			float width = height / aspectRatio;
			float range = float.IsPositiveInfinity(farPlaneDistance) ? 1.0f : farPlaneDistance / (farPlaneDistance - nearPlaneDistance);

			return new Matrix4x4(
				width, 0f, 0f, 0f,
				0f, height, 0f, 0f,
				0f, 0f, range, 1.0f,
				0f, 0f, -range * nearPlaneDistance, 0f);
		}

		/// <summary>The perspective projection with a near plane with the given bounds, for right-handed coordinates.</summary>
		public static Matrix4x4 CreatePerspectiveOffCenter(float left, float right, float bottom, float top, float nearPlaneDistance, float farPlaneDistance)
		{
			CheckPlaneDistances(nearPlaneDistance, farPlaneDistance);

			float dblNearPlaneDistance = nearPlaneDistance + nearPlaneDistance;
			float reciprocalWidth = 1.0f / (right - left);
			float reciprocalHeight = 1.0f / (top - bottom);
			float range = float.IsPositiveInfinity(farPlaneDistance) ? -1.0f : farPlaneDistance / (nearPlaneDistance - farPlaneDistance);

			return new Matrix4x4(
				dblNearPlaneDistance * reciprocalWidth, 0f, 0f, 0f,
				0f, dblNearPlaneDistance * reciprocalHeight, 0f, 0f,
				(left + right) * reciprocalWidth, (top + bottom) * reciprocalHeight, range, -1.0f,
				0f, 0f, range * nearPlaneDistance, 0f);
		}

		/// <summary>The perspective projection with a near plane with the given bounds, for left-handed coordinates.</summary>
		public static Matrix4x4 CreatePerspectiveOffCenterLeftHanded(float left, float right, float bottom, float top, float nearPlaneDistance, float farPlaneDistance)
		{
			CheckPlaneDistances(nearPlaneDistance, farPlaneDistance);

			float dblNearPlaneDistance = nearPlaneDistance + nearPlaneDistance;
			float reciprocalWidth = 1.0f / (right - left);
			float reciprocalHeight = 1.0f / (top - bottom);
			float range = float.IsPositiveInfinity(farPlaneDistance) ? 1.0f : farPlaneDistance / (farPlaneDistance - nearPlaneDistance);

			return new Matrix4x4(
				dblNearPlaneDistance * reciprocalWidth, 0f, 0f, 0f,
				0f, dblNearPlaneDistance * reciprocalHeight, 0f, 0f,
				-(left + right) * reciprocalWidth, -(top + bottom) * reciprocalHeight, range, 1.0f,
				0f, 0f, -range * nearPlaneDistance, 0f);
		}

		/// <summary>The reflection about a plane. Like in .NET every element is a fused multiply-add of the normalized plane.</summary>
		public static Matrix4x4 CreateReflection(Plane value)
		{
			Plane p = Plane.Normalize(value);

			float sx = p.Normal.X * -2.0f;
			float sy = p.Normal.Y * -2.0f;
			float sz = p.Normal.Z * -2.0f;
			float sw = p.D * 0.0f;

			return new Matrix4x4(
				VectorElement.MultiplyAddEstimate(p.Normal.X, sx, 1f), VectorElement.MultiplyAddEstimate(p.Normal.X, sy, 0f), VectorElement.MultiplyAddEstimate(p.Normal.X, sz, 0f), VectorElement.MultiplyAddEstimate(p.Normal.X, sw, 0f),
				VectorElement.MultiplyAddEstimate(p.Normal.Y, sx, 0f), VectorElement.MultiplyAddEstimate(p.Normal.Y, sy, 1f), VectorElement.MultiplyAddEstimate(p.Normal.Y, sz, 0f), VectorElement.MultiplyAddEstimate(p.Normal.Y, sw, 0f),
				VectorElement.MultiplyAddEstimate(p.Normal.Z, sx, 0f), VectorElement.MultiplyAddEstimate(p.Normal.Z, sy, 0f), VectorElement.MultiplyAddEstimate(p.Normal.Z, sz, 1f), VectorElement.MultiplyAddEstimate(p.Normal.Z, sw, 0f),
				VectorElement.MultiplyAddEstimate(p.D, sx, 0f), VectorElement.MultiplyAddEstimate(p.D, sy, 0f), VectorElement.MultiplyAddEstimate(p.D, sz, 0f), VectorElement.MultiplyAddEstimate(p.D, sw, 1f));
		}

		/// <summary>The rotation by an angle (in radians) around the x axis.</summary>
		public static Matrix4x4 CreateRotationX(float radians)
		{
			float s = MathF.Sin(radians);
			float c = MathF.Cos(radians);

			// [  1  0  0  0 ]
			// [  0  c  s  0 ]
			// [  0 -s  c  0 ]
			// [  0  0  0  1 ]
			return new Matrix4x4(
				1f, 0f, 0f, 0f,
				0f, c, s, 0f,
				0f, -s, c, 0f,
				0f, 0f, 0f, 1f);
		}

		/// <summary>The rotation by an angle (in radians) around the line through a point in the direction of the x axis.</summary>
		public static Matrix4x4 CreateRotationX(float radians, Vector3 centerPoint)
		{
			float s = MathF.Sin(radians);
			float c = MathF.Cos(radians);

			float y = VectorElement.MultiplyAddEstimate(centerPoint.Y, 1 - c, +centerPoint.Z * s);
			float z = VectorElement.MultiplyAddEstimate(centerPoint.Z, 1 - c, -centerPoint.Y * s);

			// [  1  0  0  0 ]
			// [  0  c  s  0 ]
			// [  0 -s  c  0 ]
			// [  0  y  z  1 ]
			return new Matrix4x4(
				1f, 0f, 0f, 0f,
				0f, c, s, 0f,
				0f, -s, c, 0f,
				0f, y, z, 1f);
		}

		/// <summary>The rotation by an angle (in radians) around the y axis.</summary>
		public static Matrix4x4 CreateRotationY(float radians)
		{
			float s = MathF.Sin(radians);
			float c = MathF.Cos(radians);

			// [  c  0 -s  0 ]
			// [  0  1  0  0 ]
			// [  s  0  c  0 ]
			// [  0  0  0  1 ]
			return new Matrix4x4(
				c, 0f, -s, 0f,
				0f, 1f, 0f, 0f,
				s, 0f, c, 0f,
				0f, 0f, 0f, 1f);
		}

		/// <summary>The rotation by an angle (in radians) around the line through a point in the direction of the y axis.</summary>
		public static Matrix4x4 CreateRotationY(float radians, Vector3 centerPoint)
		{
			float s = MathF.Sin(radians);
			float c = MathF.Cos(radians);

			float x = VectorElement.MultiplyAddEstimate(centerPoint.X, 1 - c, -centerPoint.Z * s);
			float z = VectorElement.MultiplyAddEstimate(centerPoint.Z, 1 - c, +centerPoint.X * s);

			// [  c  0 -s  0 ]
			// [  0  1  0  0 ]
			// [  s  0  c  0 ]
			// [  x  0  z  1 ]
			return new Matrix4x4(
				c, 0f, -s, 0f,
				0f, 1f, 0f, 0f,
				s, 0f, c, 0f,
				x, 0f, z, 1f);
		}

		/// <summary>The rotation by an angle (in radians) around the z axis.</summary>
		public static Matrix4x4 CreateRotationZ(float radians)
		{
			float s = MathF.Sin(radians);
			float c = MathF.Cos(radians);

			// [  c  s  0  0 ]
			// [ -s  c  0  0 ]
			// [  0  0  1  0 ]
			// [  0  0  0  1 ]
			return new Matrix4x4(
				c, s, 0f, 0f,
				-s, c, 0f, 0f,
				0f, 0f, 1f, 0f,
				0f, 0f, 0f, 1f);
		}

		/// <summary>The rotation by an angle (in radians) around the line through a point in the direction of the z axis.</summary>
		public static Matrix4x4 CreateRotationZ(float radians, Vector3 centerPoint)
		{
			float s = MathF.Sin(radians);
			float c = MathF.Cos(radians);

			float x = VectorElement.MultiplyAddEstimate(centerPoint.X, 1 - c, +centerPoint.Y * s);
			float y = VectorElement.MultiplyAddEstimate(centerPoint.Y, 1 - c, -centerPoint.X * s);

			// [  c  s  0  0 ]
			// [ -s  c  0  0 ]
			// [  0  0  1  0 ]
			// [  x  y  0  1 ]
			return new Matrix4x4(
				c, s, 0f, 0f,
				-s, c, 0f, 0f,
				0f, 0f, 1f, 0f,
				x, y, 0f, 1f);
		}

		public static Matrix4x4 CreateScale(float xScale, float yScale, float zScale)
		{
			return new Matrix4x4(
				xScale, 0f, 0f, 0f,
				0f, yScale, 0f, 0f,
				0f, 0f, zScale, 0f,
				0f, 0f, 0f, 1f);
		}

		/// <summary>The scale that leaves the center point where it is.</summary>
		public static Matrix4x4 CreateScale(float xScale, float yScale, float zScale, Vector3 centerPoint)
		{
			return new Matrix4x4(
				xScale, 0f, 0f, 0f,
				0f, yScale, 0f, 0f,
				0f, 0f, zScale, 0f,
				centerPoint.X * (1f - xScale), centerPoint.Y * (1f - yScale), centerPoint.Z * (1f - zScale), 1f);
		}

		public static Matrix4x4 CreateScale(Vector3 scales) => CreateScale(scales.X, scales.Y, scales.Z);

		/// <summary>The scale that leaves the center point where it is.</summary>
		public static Matrix4x4 CreateScale(Vector3 scales, Vector3 centerPoint) => CreateScale(scales.X, scales.Y, scales.Z, centerPoint);

		public static Matrix4x4 CreateScale(float scale) => CreateScale(scale, scale, scale);

		/// <summary>The scale that leaves the center point where it is.</summary>
		public static Matrix4x4 CreateScale(float scale, Vector3 centerPoint) => CreateScale(scale, scale, scale, centerPoint);

		/// <summary>The projection onto a plane along the direction of a light: it flattens geometry into its shadow.</summary>
		public static Matrix4x4 CreateShadow(Vector3 lightDirection, Plane plane)
		{
			Plane p = Plane.Normalize(plane);

			float lx = lightDirection.X;
			float ly = lightDirection.Y;
			float lz = lightDirection.Z;
			float lw = 0f;

			float dot = ((p.Normal.X * lx) + (p.Normal.Y * ly)) + ((p.Normal.Z * lz) + (p.D * lw));

			float px = -p.Normal.X;
			float py = -p.Normal.Y;
			float pz = -p.Normal.Z;
			float pw = -p.D;

			return new Matrix4x4(
				VectorElement.MultiplyAddEstimate(lx, px, dot), VectorElement.MultiplyAddEstimate(ly, px, 0f), VectorElement.MultiplyAddEstimate(lz, px, 0f), VectorElement.MultiplyAddEstimate(lw, px, 0f),
				VectorElement.MultiplyAddEstimate(lx, py, 0f), VectorElement.MultiplyAddEstimate(ly, py, dot), VectorElement.MultiplyAddEstimate(lz, py, 0f), VectorElement.MultiplyAddEstimate(lw, py, 0f),
				VectorElement.MultiplyAddEstimate(lx, pz, 0f), VectorElement.MultiplyAddEstimate(ly, pz, 0f), VectorElement.MultiplyAddEstimate(lz, pz, dot), VectorElement.MultiplyAddEstimate(lw, pz, 0f),
				VectorElement.MultiplyAddEstimate(lx, pw, 0f), VectorElement.MultiplyAddEstimate(ly, pw, 0f), VectorElement.MultiplyAddEstimate(lz, pw, 0f), VectorElement.MultiplyAddEstimate(lw, pw, dot));
		}

		public static Matrix4x4 CreateTranslation(Vector3 position) => CreateTranslation(position.X, position.Y, position.Z);

		public static Matrix4x4 CreateTranslation(float xPosition, float yPosition, float zPosition)
		{
			return new Matrix4x4(
				1f, 0f, 0f, 0f,
				0f, 1f, 0f, 0f,
				0f, 0f, 1f, 0f,
				xPosition, yPosition, zPosition, 1f);
		}

		/// <summary>The matrix from clip space to a viewport with the given position, size and depth range, for right-handed coordinates.</summary>
		public static Matrix4x4 CreateViewport(float x, float y, float width, float height, float minDepth, float maxDepth)
		{
			float halfWidth = width * 0.5f;
			float halfHeight = height * 0.5f;

			return new Matrix4x4(
				halfWidth, 0f, 0f, 0f,
				0f, -halfHeight, 0f, 0f,
				0f, 0f, minDepth - maxDepth, 0f,
				halfWidth + x, halfHeight + y, 0f + minDepth, 1f);
		}

		/// <summary>The matrix from clip space to a viewport with the given position, size and depth range, for left-handed coordinates.</summary>
		public static Matrix4x4 CreateViewportLeftHanded(float x, float y, float width, float height, float minDepth, float maxDepth)
		{
			float halfWidth = width * 0.5f;
			float halfHeight = height * 0.5f;

			return new Matrix4x4(
				halfWidth, 0f, 0f, 0f,
				0f, -halfHeight, 0f, 0f,
				0f, 0f, maxDepth - minDepth, 0f,
				halfWidth + x, halfHeight + y, 0f + minDepth, 1f);
		}

		/// <summary>The matrix of an object at a position that faces forward, with the given direction up.</summary>
		public static Matrix4x4 CreateWorld(Vector3 position, Vector3 forward, Vector3 up)
		{
			Vector3 axisZ = Vector3.Normalize(-forward);
			Vector3 axisX = Vector3.Normalize(Vector3.Cross(up, axisZ));
			Vector3 axisY = Vector3.Cross(axisZ, axisX);

			return FromAxes(axisX, axisY, axisZ, position);
		}

		// ---- functions ----

		/// <summary>One of the unit vectors along the axes.</summary>
		private static Vector3 CanonicalBasis(int index)
		{
			Vector3 result = default;
			result[index] = 1f;
			return result;
		}

		/// <summary>
		/// Splits a matrix that scales, then rotates, then translates into these three. False (with the identity
		/// as the rotation) when the matrix is something else, for example one with a skew.
		/// </summary>
		public static bool Decompose(Matrix4x4 matrix, out Vector3 scale, out Quaternion rotation, out Vector3 translation)
		{
			Matrix4x4 matTemp = Identity;

			translation = new Vector3(matrix.M41, matrix.M42, matrix.M43);

			// the axes, which become the first three rows of matTemp
			Vector3[] vectorBasis = new Vector3[3];

			vectorBasis[0] = new Vector3(matrix.M11, matrix.M12, matrix.M13);
			vectorBasis[1] = new Vector3(matrix.M21, matrix.M22, matrix.M23);
			vectorBasis[2] = new Vector3(matrix.M31, matrix.M32, matrix.M33);

			float[] scales = new float[] { vectorBasis[0].Length(), vectorBasis[1].Length(), vectorBasis[2].Length() };

			// the axes ordered by their length: a is the longest
			int a, b, c;

			float x = scales[0];
			float y = scales[1];
			float z = scales[2];

			if (x < y)
			{
				if (y < z)
				{
					a = 2;
					b = 1;
					c = 0;
				}
				else
				{
					a = 1;

					if (x < z)
					{
						b = 2;
						c = 0;
					}
					else
					{
						b = 0;
						c = 2;
					}
				}
			}
			else
			{
				if (x < z)
				{
					a = 2;
					b = 0;
					c = 1;
				}
				else
				{
					a = 0;

					if (y < z)
					{
						b = 2;
						c = 1;
					}
					else
					{
						b = 1;
						c = 2;
					}
				}
			}

			if (scales[a] < DecomposeEpsilon) vectorBasis[a] = CanonicalBasis(a);

			vectorBasis[a] = Vector3.Normalize(vectorBasis[a]);

			if (scales[b] < DecomposeEpsilon)
			{
				// an axis that is not along the longest one
				int cc;
				float fAbsX = MathF.Abs(vectorBasis[a].X);
				float fAbsY = MathF.Abs(vectorBasis[a].Y);
				float fAbsZ = MathF.Abs(vectorBasis[a].Z);

				if (fAbsX < fAbsY)
				{
					if (fAbsY < fAbsZ) cc = 0;
					else if (fAbsX < fAbsZ) cc = 0;
					else cc = 2;
				}
				else
				{
					if (fAbsX < fAbsZ) cc = 1;
					else if (fAbsY < fAbsZ) cc = 1;
					else cc = 2;
				}

				vectorBasis[b] = Vector3.Cross(vectorBasis[a], CanonicalBasis(cc));
			}

			vectorBasis[b] = Vector3.Normalize(vectorBasis[b]);

			if (scales[c] < DecomposeEpsilon) vectorBasis[c] = Vector3.Cross(vectorBasis[a], vectorBasis[b]);

			vectorBasis[c] = Vector3.Normalize(vectorBasis[c]);

			matTemp[0] = new Vector4(vectorBasis[0], 0f);
			matTemp[1] = new Vector4(vectorBasis[1], 0f);
			matTemp[2] = new Vector4(vectorBasis[2], 0f);

			float det = matTemp.GetDeterminant();

			// a negative determinant is a mirrored coordinate system: negate the longest axis and its scale
			if (det < 0.0f)
			{
				scales[a] = -scales[a];
				vectorBasis[a] = -vectorBasis[a];
				matTemp[a] = new Vector4(vectorBasis[a], 0f);
				det = -det;
			}

			det -= 1.0f;
			det *= det;

			bool result;

			if (DecomposeEpsilon < det)
			{
				// the axes are not perpendicular: this is not a scale followed by a rotation
				rotation = Quaternion.Identity;
				result = false;
			}
			else
			{
				rotation = Quaternion.CreateFromRotationMatrix(matTemp);
				result = true;
			}

			scale = new Vector3(scales[0], scales[1], scales[2]);
			return result;
		}

		/// <summary>
		/// The opposite transformation. False, with all elements of the result NaN, for a matrix that cannot be
		/// inverted (its determinant is 0).
		///
		/// This is the vector code of .NET (after XMMatrixInverse of DirectXMath) written out for every element,
		/// which keeps its results: the 2x2 determinants d, the cofactors c computed from them, the determinant
		/// as the dot product of the first column with its cofactors, and the cofactors scaled by 1 / determinant.
		/// </summary>
		public static bool Invert(Matrix4x4 matrix, out Matrix4x4 result)
		{
			float d0x = matrix.M13 * matrix.M34;
			float d0y = matrix.M13 * matrix.M44;
			float d0z = matrix.M23 * matrix.M34;
			float d0w = matrix.M23 * matrix.M44;
			float d1x = matrix.M11 * matrix.M32;
			float d1y = matrix.M11 * matrix.M42;
			float d1z = matrix.M21 * matrix.M32;
			float d1w = matrix.M21 * matrix.M42;
			float d2x = matrix.M13 * matrix.M24;
			float d2y = matrix.M33 * matrix.M44;
			float d2z = matrix.M11 * matrix.M22;
			float d2w = matrix.M31 * matrix.M42;
			float d0x2 = VectorElement.MultiplyAddEstimate(-matrix.M33, matrix.M14, d0x);
			float d0y2 = VectorElement.MultiplyAddEstimate(-matrix.M43, matrix.M14, d0y);
			float d0z2 = VectorElement.MultiplyAddEstimate(-matrix.M33, matrix.M24, d0z);
			float d0w2 = VectorElement.MultiplyAddEstimate(-matrix.M43, matrix.M24, d0w);
			float d1x2 = VectorElement.MultiplyAddEstimate(-matrix.M31, matrix.M12, d1x);
			float d1y2 = VectorElement.MultiplyAddEstimate(-matrix.M41, matrix.M12, d1y);
			float d1z2 = VectorElement.MultiplyAddEstimate(-matrix.M31, matrix.M22, d1z);
			float d1w2 = VectorElement.MultiplyAddEstimate(-matrix.M41, matrix.M22, d1w);
			float d2x2 = VectorElement.MultiplyAddEstimate(-matrix.M23, matrix.M14, d2x);
			float d2y2 = VectorElement.MultiplyAddEstimate(-matrix.M43, matrix.M34, d2y);
			float d2z2 = VectorElement.MultiplyAddEstimate(-matrix.M21, matrix.M12, d2z);
			float d2w2 = VectorElement.MultiplyAddEstimate(-matrix.M41, matrix.M32, d2w);
			float c0x = matrix.M22 * d2y2;
			float c0y = matrix.M32 * d0y2;
			float c0z = matrix.M12 * d0w2;
			float c0w = matrix.M22 * d0x2;
			float c2x = matrix.M31 * d0w2;
			float c2y = matrix.M11 * d2y2;
			float c2z = matrix.M21 * d0y2;
			float c2w = matrix.M11 * d0z2;
			float c4x = matrix.M24 * d2w2;
			float c4y = matrix.M34 * d1y2;
			float c4z = matrix.M14 * d1w2;
			float c4w = matrix.M24 * d1x2;
			float c6x = matrix.M33 * d1w2;
			float c6y = matrix.M13 * d2w2;
			float c6z = matrix.M23 * d1y2;
			float c6w = matrix.M13 * d1z2;
			float c0x2 = VectorElement.MultiplyAddEstimate(-matrix.M32, d0w2, c0x);
			float c0y2 = VectorElement.MultiplyAddEstimate(-matrix.M42, d0x2, c0y);
			float c0z2 = VectorElement.MultiplyAddEstimate(-matrix.M22, d0y2, c0z);
			float c0w2 = VectorElement.MultiplyAddEstimate(-matrix.M32, d2x2, c0w);
			float c2x2 = VectorElement.MultiplyAddEstimate(-matrix.M41, d0z2, c2x);
			float c2y2 = VectorElement.MultiplyAddEstimate(-matrix.M31, d0y2, c2y);
			float c2z2 = VectorElement.MultiplyAddEstimate(-matrix.M41, d2x2, c2z);
			float c2w2 = VectorElement.MultiplyAddEstimate(-matrix.M21, d0x2, c2w);
			float c4x2 = VectorElement.MultiplyAddEstimate(-matrix.M34, d1w2, c4x);
			float c4y2 = VectorElement.MultiplyAddEstimate(-matrix.M44, d1x2, c4y);
			float c4z2 = VectorElement.MultiplyAddEstimate(-matrix.M24, d1y2, c4z);
			float c4w2 = VectorElement.MultiplyAddEstimate(-matrix.M34, d2z2, c4w);
			float c6x2 = VectorElement.MultiplyAddEstimate(-matrix.M43, d1z2, c6x);
			float c6y2 = VectorElement.MultiplyAddEstimate(-matrix.M33, d1y2, c6y);
			float c6z2 = VectorElement.MultiplyAddEstimate(-matrix.M43, d2z2, c6z);
			float c6w2 = VectorElement.MultiplyAddEstimate(-matrix.M23, d1x2, c6w);
			float v0x = matrix.M42 * d0z2;
			float v0y = matrix.M12 * d2y2;
			float v0z = matrix.M42 * d2x2;
			float v0w = matrix.M12 * d0z2;
			float v1x = matrix.M21 * d2y2;
			float v1y = matrix.M41 * d0x2;
			float v1z = matrix.M11 * d0w2;
			float v1w = matrix.M31 * d2x2;
			float v2x = matrix.M44 * d1z2;
			float v2y = matrix.M14 * d2w2;
			float v2z = matrix.M44 * d2z2;
			float v2w = matrix.M14 * d1z2;
			float v3x = matrix.M23 * d2w2;
			float v3y = matrix.M43 * d1x2;
			float v3z = matrix.M13 * d1w2;
			float v3w = matrix.M33 * d2z2;
			float c1y = c0y2 - v0y;
			float c1w = c0w2 - v0w;
			float c0x3 = c0x2 + v0x;
			float c0z3 = c0z2 + v0z;
			float c3y = c2y2 + v1y;
			float c3w = c2w2 + v1w;
			float c2x3 = c2x2 - v1x;
			float c2z3 = c2z2 - v1z;
			float c5y = c4y2 - v2y;
			float c5w = c4w2 - v2w;
			float c4x3 = c4x2 + v2x;
			float c4z3 = c4z2 + v2z;
			float c7y = c6y2 + v3y;
			float c7w = c6w2 + v3w;
			float c6x3 = c6x2 - v3x;
			float c6z3 = c6z2 - v3z;

			float det = ((c0x3 * matrix.M11) + (c1y * matrix.M21)) + ((c0z3 * matrix.M31) + (c1w * matrix.M41));

			if (MathF.Abs(det) < float.Epsilon)
			{
				result = new Matrix4x4(
					float.NaN, float.NaN, float.NaN, float.NaN,
					float.NaN, float.NaN, float.NaN, float.NaN,
					float.NaN, float.NaN, float.NaN, float.NaN,
					float.NaN, float.NaN, float.NaN, float.NaN);
				return false;
			}

			float invDet = 1.0f / det;

			result = new Matrix4x4(
				c0x3 * invDet, c1y * invDet, c0z3 * invDet, c1w * invDet,
				c2x3 * invDet, c3y * invDet, c2z3 * invDet, c3w * invDet,
				c4x3 * invDet, c5y * invDet, c4z3 * invDet, c5w * invDet,
				c6x3 * invDet, c7y * invDet, c6z3 * invDet, c7w * invDet);
			return true;
		}

		/// <summary>Interpolates every element: matrix1 where amount is 0 and matrix2 where it is 1; see <see cref="VectorElement.Lerp"/>.</summary>
		public static Matrix4x4 Lerp(Matrix4x4 matrix1, Matrix4x4 matrix2, float amount)
		{
			return new Matrix4x4(
				VectorElement.Lerp(matrix1.M11, matrix2.M11, amount), VectorElement.Lerp(matrix1.M12, matrix2.M12, amount), VectorElement.Lerp(matrix1.M13, matrix2.M13, amount), VectorElement.Lerp(matrix1.M14, matrix2.M14, amount),
				VectorElement.Lerp(matrix1.M21, matrix2.M21, amount), VectorElement.Lerp(matrix1.M22, matrix2.M22, amount), VectorElement.Lerp(matrix1.M23, matrix2.M23, amount), VectorElement.Lerp(matrix1.M24, matrix2.M24, amount),
				VectorElement.Lerp(matrix1.M31, matrix2.M31, amount), VectorElement.Lerp(matrix1.M32, matrix2.M32, amount), VectorElement.Lerp(matrix1.M33, matrix2.M33, amount), VectorElement.Lerp(matrix1.M34, matrix2.M34, amount),
				VectorElement.Lerp(matrix1.M41, matrix2.M41, amount), VectorElement.Lerp(matrix1.M42, matrix2.M42, amount), VectorElement.Lerp(matrix1.M43, matrix2.M43, amount), VectorElement.Lerp(matrix1.M44, matrix2.M44, amount));
		}

		/// <summary>Rotates the first three columns of a matrix by a quaternion: the transformation of the matrix followed by the rotation.</summary>
		public static Matrix4x4 Transform(Matrix4x4 value, Quaternion rotation)
		{
			// the rotation matrix
			float x2 = rotation.X + rotation.X;
			float y2 = rotation.Y + rotation.Y;
			float z2 = rotation.Z + rotation.Z;

			float wx2 = rotation.W * x2;
			float wy2 = rotation.W * y2;
			float wz2 = rotation.W * z2;

			float xx2 = rotation.X * x2;
			float xy2 = rotation.X * y2;
			float xz2 = rotation.X * z2;

			float yy2 = rotation.Y * y2;
			float yz2 = rotation.Y * z2;
			float zz2 = rotation.Z * z2;

			float q11 = 1.0f - yy2 - zz2;
			float q21 = xy2 - wz2;
			float q31 = xz2 + wy2;

			float q12 = xy2 + wz2;
			float q22 = 1.0f - xx2 - zz2;
			float q32 = yz2 - wx2;

			float q13 = xz2 - wy2;
			float q23 = yz2 + wx2;
			float q33 = 1.0f - xx2 - yy2;

			return new Matrix4x4(
				value.M11 * q11 + value.M12 * q21 + value.M13 * q31,
				value.M11 * q12 + value.M12 * q22 + value.M13 * q32,
				value.M11 * q13 + value.M12 * q23 + value.M13 * q33,
				value.M14,

				value.M21 * q11 + value.M22 * q21 + value.M23 * q31,
				value.M21 * q12 + value.M22 * q22 + value.M23 * q32,
				value.M21 * q13 + value.M22 * q23 + value.M23 * q33,
				value.M24,

				value.M31 * q11 + value.M32 * q21 + value.M33 * q31,
				value.M31 * q12 + value.M32 * q22 + value.M33 * q32,
				value.M31 * q13 + value.M32 * q23 + value.M33 * q33,
				value.M34,

				value.M41 * q11 + value.M42 * q21 + value.M43 * q31,
				value.M41 * q12 + value.M42 * q22 + value.M43 * q32,
				value.M41 * q13 + value.M42 * q23 + value.M43 * q33,
				value.M44);
		}

		/// <summary>The matrix with rows and columns swapped.</summary>
		public static Matrix4x4 Transpose(Matrix4x4 matrix)
		{
			return new Matrix4x4(
				matrix.M11, matrix.M21, matrix.M31, matrix.M41,
				matrix.M12, matrix.M22, matrix.M32, matrix.M42,
				matrix.M13, matrix.M23, matrix.M33, matrix.M43,
				matrix.M14, matrix.M24, matrix.M34, matrix.M44);
		}

		/// <summary>The determinant: the factor by which the matrix scales volumes, negative when it mirrors.</summary>
		public readonly float GetDeterminant()
		{
			// the expansion along the first row, with the 2x2 determinants of the last two rows computed once
			float a = M11, b = M12, c = M13, d = M14;
			float e = M21, f = M22, g = M23, h = M24;
			float i = M31, j = M32, k = M33, l = M34;
			float m = M41, n = M42, o = M43, p = M44;

			float kp_lo = k * p - l * o;
			float jp_ln = j * p - l * n;
			float jo_kn = j * o - k * n;
			float ip_lm = i * p - l * m;
			float io_km = i * o - k * m;
			float in_jm = i * n - j * m;

			return a * (f * kp_lo - g * jp_ln + h * jo_kn) -
				b * (e * kp_lo - g * ip_lm + h * io_km) +
				c * (e * jp_ln - f * ip_lm + h * in_jm) -
				d * (e * jo_kn - f * io_km + g * in_jm);
		}

		public readonly float GetElement(int row, int column) => this[row, column];

		public readonly Vector4 GetRow(int index) => this[index];

		/// <summary>A copy of the matrix with one element replaced.</summary>
		public readonly Matrix4x4 WithElement(int row, int column, float value)
		{
			Matrix4x4 result = this;
			result[row, column] = value;
			return result;
		}

		/// <summary>A copy of the matrix with one row replaced.</summary>
		public readonly Matrix4x4 WithRow(int index, Vector4 value)
		{
			Matrix4x4 result = this;
			result[index] = value;
			return result;
		}

		// ---- equality and text ----

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		public readonly bool Equals(Matrix4x4 other)
		{
			return VectorElement.Equals(M11, other.M11) && VectorElement.Equals(M12, other.M12) && VectorElement.Equals(M13, other.M13) && VectorElement.Equals(M14, other.M14)
				&& VectorElement.Equals(M21, other.M21) && VectorElement.Equals(M22, other.M22) && VectorElement.Equals(M23, other.M23) && VectorElement.Equals(M24, other.M24)
				&& VectorElement.Equals(M31, other.M31) && VectorElement.Equals(M32, other.M32) && VectorElement.Equals(M33, other.M33) && VectorElement.Equals(M34, other.M34)
				&& VectorElement.Equals(M41, other.M41) && VectorElement.Equals(M42, other.M42) && VectorElement.Equals(M43, other.M43) && VectorElement.Equals(M44, other.M44);
		}

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Matrix4x4 other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode()
		{
			int hash = VectorElement.HashCode(M11);
			hash = (hash * 31) + VectorElement.HashCode(M12);
			hash = (hash * 31) + VectorElement.HashCode(M13);
			hash = (hash * 31) + VectorElement.HashCode(M14);
			hash = (hash * 31) + VectorElement.HashCode(M21);
			hash = (hash * 31) + VectorElement.HashCode(M22);
			hash = (hash * 31) + VectorElement.HashCode(M23);
			hash = (hash * 31) + VectorElement.HashCode(M24);
			hash = (hash * 31) + VectorElement.HashCode(M31);
			hash = (hash * 31) + VectorElement.HashCode(M32);
			hash = (hash * 31) + VectorElement.HashCode(M33);
			hash = (hash * 31) + VectorElement.HashCode(M34);
			hash = (hash * 31) + VectorElement.HashCode(M41);
			hash = (hash * 31) + VectorElement.HashCode(M42);
			hash = (hash * 31) + VectorElement.HashCode(M43);
			hash = (hash * 31) + VectorElement.HashCode(M44);
			return hash;
		}

		/// <summary>The elements in the form <c>{ {M11:1 M12:0 M13:0 M14:0} {M21:0 ...} ... }</c>.</summary>
		public override readonly string ToString()
		{
			return "{ " + "{M11:" + M11.ToString() + " M12:" + M12.ToString() + " M13:" + M13.ToString() + " M14:" + M14.ToString() + "} "
				+ "{M21:" + M21.ToString() + " M22:" + M22.ToString() + " M23:" + M23.ToString() + " M24:" + M24.ToString() + "} "
				+ "{M31:" + M31.ToString() + " M32:" + M32.ToString() + " M33:" + M33.ToString() + " M34:" + M34.ToString() + "} "
				+ "{M41:" + M41.ToString() + " M42:" + M42.ToString() + " M43:" + M43.ToString() + " M44:" + M44.ToString() + "} " + "}";
		}
	}
}
