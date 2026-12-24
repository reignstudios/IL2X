using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A rotation in three dimensions as a quaternion: the vector part (X, Y, Z) and the scalar part W.
	///
	/// The code is scalar and written to return the bits .NET returns on a x64 CPU with FMA, in every SIMD
	/// level: see <see cref="VectorElement"/> for the order of sums and the fused multiply-add.
	///
	/// Deviations from .NET:
	///  - GetHashCode is not randomized per process: equal quaternions have the same hash code in every run.
	///  - CreateFromYawPitchRoll takes the sines and cosines from <see cref="MathF"/>. .NET computes them with a
	///    vector implementation of its own, and the last bit of a result can differ from it.
	/// </summary>
	public struct Quaternion : IEquatable<Quaternion>
	{
		public float X;
		public float Y;
		public float Z;
		public float W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Quaternion(float x, float y, float z, float w)
		{
			X = x;
			Y = y;
			Z = z;
			W = w;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Quaternion(Vector3 vectorPart, float scalarPart)
		{
			X = vectorPart.X;
			Y = vectorPart.Y;
			Z = vectorPart.Z;
			W = scalarPart;
		}

		public static Quaternion Zero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => default;
		}

		/// <summary>The quaternion that does not rotate.</summary>
		public static Quaternion Identity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => new Quaternion(0.0f, 0.0f, 0.0f, 1.0f);
		}

		/// <summary>The element at an index, which an ArgumentOutOfRangeException is thrown for when it is not below 4.</summary>
		public float this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			readonly get
			{
				if ((uint)index >= 4u) throw new ArgumentOutOfRangeException("index");
				return index == 0 ? X : index == 1 ? Y : index == 2 ? Z : W;
			}

			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			set
			{
				if ((uint)index >= 4u) throw new ArgumentOutOfRangeException("index");
				if (index == 0) X = value;
				else if (index == 1) Y = value;
				else if (index == 2) Z = value;
				else W = value;
			}
		}

		public readonly bool IsIdentity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => this == Identity;
		}

		// ---- operators ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion operator +(Quaternion value1, Quaternion value2) => new Quaternion(value1.X + value2.X, value1.Y + value2.Y, value1.Z + value2.Z, value1.W + value2.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion operator -(Quaternion value1, Quaternion value2) => new Quaternion(value1.X - value2.X, value1.Y - value2.Y, value1.Z - value2.Z, value1.W - value2.W);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion operator -(Quaternion value) => new Quaternion(-value.X, -value.Y, -value.Z, -value.W);

		/// <summary>
		/// The product of the quaternions: the rotation value2 followed by the rotation value1.
		///
		/// Every element is a sum of four products. They are added in the order of the vector code of .NET
		/// (DirectXMath's XMQuaternionMultiply), starting with the product with value1.W.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion operator *(Quaternion value1, Quaternion value2)
		{
			return new Quaternion(
				(((value2.X * value1.W) + (value2.W * value1.X)) + (value2.Z * value1.Y)) - (value2.Y * value1.Z),
				(((value2.Y * value1.W) - (value2.Z * value1.X)) + (value2.W * value1.Y)) + (value2.X * value1.Z),
				(((value2.Z * value1.W) + (value2.Y * value1.X)) - (value2.X * value1.Y)) + (value2.W * value1.Z),
				(((value2.W * value1.W) - (value2.X * value1.X)) - (value2.Y * value1.Y)) - (value2.Z * value1.Z));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion operator *(Quaternion value1, float value2) => new Quaternion(value1.X * value2, value1.Y * value2, value1.Z * value2, value1.W * value2);

		/// <summary>value1 * Inverse(value2)</summary>
		public static Quaternion operator /(Quaternion value1, Quaternion value2) => value1 * Inverse(value2);

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Quaternion value1, Quaternion value2) => value1.X == value2.X && value1.Y == value2.Y && value1.Z == value2.Z && value1.W == value2.W;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Quaternion value1, Quaternion value2) => !(value1 == value2);

		// ---- arithmetic ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Add(Quaternion value1, Quaternion value2) => value1 + value2;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Subtract(Quaternion value1, Quaternion value2) => value1 - value2;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Multiply(Quaternion value1, Quaternion value2) => value1 * value2;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Multiply(Quaternion value1, float value2) => value1 * value2;

		public static Quaternion Divide(Quaternion value1, Quaternion value2) => value1 / value2;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Negate(Quaternion value) => -value;

		/// <summary>The rotation value1 followed by the rotation value2: value2 * value1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Concatenate(Quaternion value1, Quaternion value2) => value2 * value1;

		/// <summary>The quaternion with the vector part negated: the opposite rotation, for a quaternion of length 1.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Conjugate(Quaternion value) => new Quaternion(-value.X, -value.Y, -value.Z, value.W);

		/// <summary>The sum of the products of the elements, added in the order of the vector code of .NET: (x + y) + (z + w).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Dot(Quaternion quaternion1, Quaternion quaternion2)
		{
			return ((quaternion1.X * quaternion2.X) + (quaternion1.Y * quaternion2.Y)) + ((quaternion1.Z * quaternion2.Z) + (quaternion1.W * quaternion2.W));
		}

		/// <summary>The opposite rotation: the conjugate divided by the squared length. All elements are 0 when the squared length is not above 1.192092896e-7, like in .NET.</summary>
		public static Quaternion Inverse(Quaternion value)
		{
			const float Epsilon = 1.192092896e-7f;

			float lengthSquared = value.LengthSquared();
			if (lengthSquared <= Epsilon) return default;
			return new Quaternion(-value.X / lengthSquared, -value.Y / lengthSquared, -value.Z / lengthSquared, value.W / lengthSquared);
		}

		/// <summary>The quaternion divided by its length; all elements are NaN for the zero quaternion, like in .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Normalize(Quaternion value)
		{
			float length = value.Length();
			return new Quaternion(value.X / length, value.Y / length, value.Z / length, value.W / length);
		}

		/// <summary>
		/// Interpolates linearly between the quaternions, along the shorter way, and normalizes the result. Like
		/// in .NET the elements are quaternion1 * (1 - amount) + quaternion2 * amount with the first product fused.
		/// </summary>
		public static Quaternion Lerp(Quaternion quaternion1, Quaternion quaternion2, float amount)
		{
			// the opposite quaternion is the same rotation: take the one on the side of quaternion1
			if (!(Dot(quaternion1, quaternion2) >= 0.0f)) quaternion2 = -quaternion2;

			float t1 = 1.0f - amount;
			return Normalize(new Quaternion(
				VectorElement.MultiplyAddEstimate(quaternion1.X, t1, quaternion2.X * amount),
				VectorElement.MultiplyAddEstimate(quaternion1.Y, t1, quaternion2.Y * amount),
				VectorElement.MultiplyAddEstimate(quaternion1.Z, t1, quaternion2.Z * amount),
				VectorElement.MultiplyAddEstimate(quaternion1.W, t1, quaternion2.W * amount)));
		}

		/// <summary>Interpolates between the rotations at a constant angular speed (spherical linear interpolation).</summary>
		public static Quaternion Slerp(Quaternion quaternion1, Quaternion quaternion2, float amount)
		{
			const float SlerpEpsilon = 1e-6f;

			float cosOmega = Dot(quaternion1, quaternion2);
			float sign = 1.0f;

			if (cosOmega < 0.0f)
			{
				cosOmega = -cosOmega;
				sign = -1.0f;
			}

			float s1, s2;

			if (cosOmega > (1.0f - SlerpEpsilon))
			{
				// too close: interpolate linearly
				s1 = 1.0f - amount;
				s2 = amount * sign;
			}
			else
			{
				float omega = MathF.Acos(cosOmega);
				float invSinOmega = 1 / MathF.Sin(omega);

				s1 = MathF.Sin((1.0f - amount) * omega) * invSinOmega;
				s2 = MathF.Sin(amount * omega) * invSinOmega * sign;
			}

			return (quaternion1 * s1) + (quaternion2 * s2);
		}

		// ---- creation ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Create(float x, float y, float z, float w) => new Quaternion(x, y, z, w);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Quaternion Create(Vector3 vectorPart, float scalarPart) => new Quaternion(vectorPart, scalarPart);

		/// <summary>The rotation by an angle (in radians) around an axis, which has to have the length 1.</summary>
		public static Quaternion CreateFromAxisAngle(Vector3 axis, float angle)
		{
			float halfAngle = angle * 0.5f;
			float s = MathF.Sin(halfAngle);
			float c = MathF.Cos(halfAngle);
			return new Quaternion(axis.X * s, axis.Y * s, axis.Z * s, c);
		}

		/// <summary>The rotation of the upper left 3x3 part of a matrix, which has to be a rotation without scale.</summary>
		public static Quaternion CreateFromRotationMatrix(Matrix4x4 matrix)
		{
			float trace = matrix.M11 + matrix.M22 + matrix.M33;

			Quaternion q = default;

			if (trace > 0.0f)
			{
				float s = MathF.Sqrt(trace + 1.0f);
				q.W = s * 0.5f;
				s = 0.5f / s;
				q.X = (matrix.M23 - matrix.M32) * s;
				q.Y = (matrix.M31 - matrix.M13) * s;
				q.Z = (matrix.M12 - matrix.M21) * s;
			}
			else
			{
				if (matrix.M11 >= matrix.M22 && matrix.M11 >= matrix.M33)
				{
					float s = MathF.Sqrt(1.0f + matrix.M11 - matrix.M22 - matrix.M33);
					float invS = 0.5f / s;
					q.X = 0.5f * s;
					q.Y = (matrix.M12 + matrix.M21) * invS;
					q.Z = (matrix.M13 + matrix.M31) * invS;
					q.W = (matrix.M23 - matrix.M32) * invS;
				}
				else if (matrix.M22 > matrix.M33)
				{
					float s = MathF.Sqrt(1.0f + matrix.M22 - matrix.M11 - matrix.M33);
					float invS = 0.5f / s;
					q.X = (matrix.M21 + matrix.M12) * invS;
					q.Y = 0.5f * s;
					q.Z = (matrix.M32 + matrix.M23) * invS;
					q.W = (matrix.M31 - matrix.M13) * invS;
				}
				else
				{
					float s = MathF.Sqrt(1.0f + matrix.M33 - matrix.M11 - matrix.M22);
					float invS = 0.5f / s;
					q.X = (matrix.M31 + matrix.M13) * invS;
					q.Y = (matrix.M32 + matrix.M23) * invS;
					q.Z = 0.5f * s;
					q.W = (matrix.M12 - matrix.M21) * invS;
				}
			}

			return q;
		}

		/// <summary>The rotation by roll around the z axis, then pitch around the x axis, then yaw around the y axis (all in radians).</summary>
		public static Quaternion CreateFromYawPitchRoll(float yaw, float pitch, float roll)
		{
			float halfRoll = roll * 0.5f;
			float sr = MathF.Sin(halfRoll);
			float cr = MathF.Cos(halfRoll);

			float halfPitch = pitch * 0.5f;
			float sp = MathF.Sin(halfPitch);
			float cp = MathF.Cos(halfPitch);

			float halfYaw = yaw * 0.5f;
			float sy = MathF.Sin(halfYaw);
			float cy = MathF.Cos(halfYaw);

			Quaternion result;

			result.X = cy * sp * cr + sy * cp * sr;
			result.Y = sy * cp * cr - cy * sp * sr;
			result.Z = cy * cp * sr - sy * sp * cr;
			result.W = cy * cp * cr + sy * sp * sr;

			return result;
		}

		// ---- length, equality and text ----

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float Length() => MathF.Sqrt(LengthSquared());

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly float LengthSquared() => Dot(this, this);

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly bool Equals(Quaternion other) => VectorElement.Equals(X, other.X) && VectorElement.Equals(Y, other.Y) && VectorElement.Equals(Z, other.Z) && VectorElement.Equals(W, other.W);

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Quaternion other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode()
		{
			int hash = VectorElement.HashCode(X);
			hash = (hash * 31) + VectorElement.HashCode(Y);
			hash = (hash * 31) + VectorElement.HashCode(Z);
			hash = (hash * 31) + VectorElement.HashCode(W);
			return hash;
		}

		/// <summary>The elements in the form <c>{X:1 Y:2 Z:3 W:4}</c>.</summary>
		public override readonly string ToString() => "{X:" + X.ToString() + " Y:" + Y.ToString() + " Z:" + Z.ToString() + " W:" + W.ToString() + "}";
	}
}
