using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	/// <summary>
	/// A plane in three dimensions: the points p with Dot(Normal, p) + D = 0.
	///
	/// The code is scalar and written to return the bits .NET returns on a x64 CPU with FMA, in every SIMD
	/// permutation: see <see cref="VectorElement"/> for the order of sums and the fused multiply-add.
	///
	/// Deviation from .NET: GetHashCode is not randomized per process.
	/// </summary>
	public struct Plane : IEquatable<Plane>
	{
		/// <summary>The direction the plane faces.</summary>
		public Vector3 Normal;

		/// <summary>The distance of the plane from the origin along its normal, negated.</summary>
		public float D;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Plane(float x, float y, float z, float d)
		{
			Normal = new Vector3(x, y, z);
			D = d;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Plane(Vector3 normal, float d)
		{
			Normal = normal;
			D = d;
		}

		/// <summary>The normal from the first three elements and D from W.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Plane(Vector4 value)
		{
			Normal = new Vector3(value.X, value.Y, value.Z);
			D = value.W;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Plane Create(Vector4 value) => new Plane(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Plane Create(Vector3 normal, float d) => new Plane(normal, d);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Plane Create(float x, float y, float z, float d) => new Plane(x, y, z, d);

		/// <summary>The plane through three points; it faces the side from which they are seen in clockwise order.</summary>
		public static Plane CreateFromVertices(Vector3 point1, Vector3 point2, Vector3 point3)
		{
			Vector3 normal = Vector3.Normalize(Vector3.Cross(point2 - point1, point3 - point1));
			return new Plane(normal, -Vector3.Dot(normal, point1));
		}

		/// <summary>The dot product of the plane, as (Normal, D), with a vector; the products are added in the order of the vector code of .NET.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float Dot(Plane plane, Vector4 value)
		{
			return ((plane.Normal.X * value.X) + (plane.Normal.Y * value.Y)) + ((plane.Normal.Z * value.Z) + (plane.D * value.W));
		}

		/// <summary>Dot(Normal, value) + D: the signed distance of a point from a normalized plane.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float DotCoordinate(Plane plane, Vector3 value)
		{
			return ((plane.Normal.X * value.X) + (plane.Normal.Y * value.Y)) + ((plane.Normal.Z * value.Z) + plane.D);
		}

		/// <summary>Dot(Normal, value)</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static float DotNormal(Plane plane, Vector3 value) => Vector3.Dot(plane.Normal, value);

		/// <summary>The same plane with a normal of length 1. Like in .NET all elements are 0 when the squared length of the normal is infinite.</summary>
		public static Plane Normalize(Plane value)
		{
			float lengthSquared = value.Normal.LengthSquared();
			if (lengthSquared == float.PositiveInfinity) return default;

			float length = MathF.Sqrt(lengthSquared);
			return new Plane(value.Normal.X / length, value.Normal.Y / length, value.Normal.Z / length, value.D / length);
		}

		/// <summary>Transforms a normalized plane by a matrix (with the transpose of the inverse of the matrix, which keeps the normal perpendicular).</summary>
		public static Plane Transform(Plane plane, Matrix4x4 matrix)
		{
			Matrix4x4.Invert(matrix, out Matrix4x4 inverseMatrix);
			return new Plane(Vector4.Transform(new Vector4(plane.Normal, plane.D), Matrix4x4.Transpose(inverseMatrix)));
		}

		/// <summary>Rotates a normalized plane.</summary>
		public static Plane Transform(Plane plane, Quaternion rotation) => new Plane(Vector4.Transform(new Vector4(plane.Normal, plane.D), rotation));

		/// <summary>Compares like float does: NaN is not equal to anything and 0 is equal to -0.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Plane value1, Plane value2) => value1.Normal == value2.Normal && value1.D == value2.D;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Plane value1, Plane value2) => !(value1 == value2);

		/// <summary>Equality where, unlike with the == operator, a NaN is equal to a NaN.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly bool Equals(Plane other) => Normal.Equals(other.Normal) && VectorElement.Equals(D, other.D);

		public override readonly bool Equals([NotNullWhen(true)] object? obj) => (obj is Plane other) && Equals(other);

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the same elements always give the same hash code.</summary>
		public override readonly int GetHashCode() => (Normal.GetHashCode() * 31) + VectorElement.HashCode(D);

		/// <summary>The plane in the form <c>{Normal:&lt;1, 2, 3&gt; D:4}</c>.</summary>
		public override readonly string ToString() => "{Normal:" + Normal.ToString() + " D:" + D.ToString() + "}";
	}
}
