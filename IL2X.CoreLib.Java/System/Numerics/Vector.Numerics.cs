using IL2X;
using IL2X.Runtime;
using System.Runtime.CompilerServices;

namespace System.Numerics
{
	// The extension methods of Vector for Vector2, Vector3, Vector4, Plane and Quaternion.
	public static unsafe partial class Vector
	{
		// ---- Vector2 ----

		/// <summary>The vector with a Z that is 0.</summary>
		public static Vector3 AsVector3(this Vector2 value) => new Vector3(value.X, value.Y, 0f);

		/// <summary>The vector with a Z .NET leaves undefined. Deviation from .NET: here it is always 0.</summary>
		public static Vector3 AsVector3Unsafe(this Vector2 value) => new Vector3(value.X, value.Y, 0f);

		/// <summary>The vector with a Z and a W that are 0.</summary>
		public static Vector4 AsVector4(this Vector2 value) => new Vector4(value.X, value.Y, 0f, 0f);

		/// <summary>The vector with a Z and a W .NET leaves undefined. Deviation from .NET: here they are always 0.</summary>
		public static Vector4 AsVector4Unsafe(this Vector2 value) => new Vector4(value.X, value.Y, 0f, 0f);

		/// <summary>The sign bits of the elements: bit 0 is the one of X.</summary>
		public static uint ExtractMostSignificantBits(this Vector2 vector)
		{
			return (BitConverter.SingleToUInt32Bits(vector.X) >> 31) | ((BitConverter.SingleToUInt32Bits(vector.Y) >> 31) << 1);
		}

		public static float GetElement(this Vector2 vector, int index)
		{
			if ((uint)index >= Vector2.ElementCount) throw new ArgumentOutOfRangeException("index");
			return vector[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector2 WithElement(this Vector2 vector, int index, float value)
		{
			if ((uint)index >= Vector2.ElementCount) throw new ArgumentOutOfRangeException("index");
			Vector2 result = vector;
			result[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		public static float ToScalar(this Vector2 vector) => vector.X;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store(this Vector2 source, float* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned(this Vector2 source, float* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAlignedNonTemporal(this Vector2 source, float* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, and the bounds of the array are checked.</summary>
		public static void StoreUnsafe(this Vector2 source, ref float destination) => source.CopyTo(ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe(this Vector2 source, ref float destination, nuint elementOffset) => source.CopyTo(ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		// ---- Vector3 ----

		/// <summary>The first two elements.</summary>
		public static Vector2 AsVector2(this Vector3 value) => new Vector2(value.X, value.Y);

		/// <summary>The vector with a W that is 0.</summary>
		public static Vector4 AsVector4(this Vector3 value) => new Vector4(value.X, value.Y, value.Z, 0f);

		/// <summary>The vector with a W .NET leaves undefined. Deviation from .NET: here it is always 0.</summary>
		public static Vector4 AsVector4Unsafe(this Vector3 value) => new Vector4(value.X, value.Y, value.Z, 0f);

		/// <summary>The sign bits of the elements: bit 0 is the one of X.</summary>
		public static uint ExtractMostSignificantBits(this Vector3 vector)
		{
			return (BitConverter.SingleToUInt32Bits(vector.X) >> 31) | ((BitConverter.SingleToUInt32Bits(vector.Y) >> 31) << 1) | ((BitConverter.SingleToUInt32Bits(vector.Z) >> 31) << 2);
		}

		public static float GetElement(this Vector3 vector, int index)
		{
			if ((uint)index >= Vector3.ElementCount) throw new ArgumentOutOfRangeException("index");
			return vector[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector3 WithElement(this Vector3 vector, int index, float value)
		{
			if ((uint)index >= Vector3.ElementCount) throw new ArgumentOutOfRangeException("index");
			Vector3 result = vector;
			result[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		public static float ToScalar(this Vector3 vector) => vector.X;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store(this Vector3 source, float* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned(this Vector3 source, float* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAlignedNonTemporal(this Vector3 source, float* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, and the bounds of the array are checked.</summary>
		public static void StoreUnsafe(this Vector3 source, ref float destination) => source.CopyTo(ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe(this Vector3 source, ref float destination, nuint elementOffset) => source.CopyTo(ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		// ---- Vector4 ----

		/// <summary>The first two elements.</summary>
		public static Vector2 AsVector2(this Vector4 value) => new Vector2(value.X, value.Y);

		/// <summary>The first three elements.</summary>
		public static Vector3 AsVector3(this Vector4 value) => new Vector3(value.X, value.Y, value.Z);

		/// <summary>The plane with the first three elements as its normal and W as its distance.</summary>
		public static Plane AsPlane(this Vector4 value) => new Plane(value.X, value.Y, value.Z, value.W);

		public static Quaternion AsQuaternion(this Vector4 value) => new Quaternion(value.X, value.Y, value.Z, value.W);

		/// <summary>The sign bits of the elements: bit 0 is the one of X.</summary>
		public static uint ExtractMostSignificantBits(this Vector4 vector)
		{
			return (BitConverter.SingleToUInt32Bits(vector.X) >> 31) | ((BitConverter.SingleToUInt32Bits(vector.Y) >> 31) << 1) | ((BitConverter.SingleToUInt32Bits(vector.Z) >> 31) << 2) | ((BitConverter.SingleToUInt32Bits(vector.W) >> 31) << 3);
		}

		public static float GetElement(this Vector4 vector, int index)
		{
			if ((uint)index >= Vector4.ElementCount) throw new ArgumentOutOfRangeException("index");
			return vector[index];
		}

		/// <summary>A copy of the vector with one element replaced.</summary>
		public static Vector4 WithElement(this Vector4 vector, int index, float value)
		{
			if ((uint)index >= Vector4.ElementCount) throw new ArgumentOutOfRangeException("index");
			Vector4 result = vector;
			result[index] = value;
			return result;
		}

		/// <summary>The first element.</summary>
		public static float ToScalar(this Vector4 vector) => vector.X;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Store(this Vector4 source, float* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAligned(this Vector4 source, float* destination);

		/// <summary>Deviation from .NET: the alignment of the address is not checked.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StoreAlignedNonTemporal(this Vector4 source, float* destination);

		/// <summary>The Java target: the reference has to lead to an element of an array, and the bounds of the array are checked.</summary>
		public static void StoreUnsafe(this Vector4 source, ref float destination) => source.CopyTo(ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination));

		public static void StoreUnsafe(this Vector4 source, ref float destination, nuint elementOffset) => source.CopyTo(ElementRefs.Elements(ref destination), ElementRefs.IndexOf(ref destination) + (int)elementOffset);

		// ---- Plane and Quaternion ----

		/// <summary>The normal of the plane as the first three elements and its distance as W.</summary>
		public static Vector4 AsVector4(this Plane value) => new Vector4(value.Normal.X, value.Normal.Y, value.Normal.Z, value.D);

		public static Vector4 AsVector4(this Quaternion value) => new Vector4(value.X, value.Y, value.Z, value.W);
	}
}
