using System.Runtime.CompilerServices;
using IL2X;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 128 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector128"/> for how code using vectors is compiled.
	///
	/// Deviations from .NET: nint and nuint are not supported as element types, and vectors have no string formats.
	/// </summary>
	[NativeVector(128)]
	public readonly unsafe struct Vector128<T> : IEquatable<Vector128<T>>
	{
		internal readonly ulong _lower;
		internal readonly ulong _upper;

		internal Vector128(ulong lower, ulong upper)
		{
			_lower = lower;
			_upper = upper;
		}

		/// <summary>The number of elements.</summary>
		public static extern int Count { [RuntimeIntrinsic(RuntimeIntrinsics.VectorCount)] get; }

		/// <summary>T is one of the types vectors exist for.</summary>
		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsSupported)] get; }

		public static Vector128<T> Zero => default;

		public static Vector128<T> One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.One);
		}

		public static Vector128<T> AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.AllBitsSet);
		}

		/// <summary>The elements 0, 1, 2 and so on.</summary>
		public static Vector128<T> Indices => Vector128.CreateSequence(default(T)!, Scalar<T>.One);

		public T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.GetElement(this, index);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator +(Vector128<T> left, Vector128<T> right) => Vector128.Add(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator -(Vector128<T> left, Vector128<T> right) => Vector128.Subtract(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator *(Vector128<T> left, Vector128<T> right) => Vector128.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator *(Vector128<T> left, T right) => Vector128.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator *(T left, Vector128<T> right) => Vector128.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator /(Vector128<T> left, Vector128<T> right) => Vector128.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator /(Vector128<T> left, T right) => Vector128.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator -(Vector128<T> value) => Vector128.Negate(value);

		public static Vector128<T> operator +(Vector128<T> value) => value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator &(Vector128<T> left, Vector128<T> right) => Vector128.BitwiseAnd(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator |(Vector128<T> left, Vector128<T> right) => Vector128.BitwiseOr(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator ^(Vector128<T> left, Vector128<T> right) => Vector128.Xor(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator ~(Vector128<T> value) => Vector128.OnesComplement(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator <<(Vector128<T> value, int shiftCount) => Vector128.ShiftLeft(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator >>(Vector128<T> value, int shiftCount) => Vector128.ShiftRightArithmetic(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector128<T> operator >>>(Vector128<T> value, int shiftCount) => Vector128.ShiftRightLogical(value, shiftCount);

		/// <summary>All elements are equal (a NaN is not equal to anything, as with ==).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector128<T> left, Vector128<T> right) => Vector128.EqualsAll(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector128<T> left, Vector128<T> right) => !Vector128.EqualsAll(left, right);

		public override bool Equals(object? obj) => obj is Vector128<T> other && Equals(other);

		/// <summary>All elements are equal as Object.Equals defines it: unlike with ==, a NaN equals a NaN.</summary>
		public bool Equals(Vector128<T> other)
		{
			Vector128<T> self = this;
			for (int i = 0; i < Count; i++)
			{
				if (!Scalar<T>.ObjectEquals(((T*)&self)[i], ((T*)&other)[i])) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector128<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + ((T*)&self)[i]!.GetHashCode();
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3, 4&gt;</c>.</summary>
		public override string ToString()
		{
			Vector128<T> self = this;
			string result = "<";
			for (int i = 0; i < Count; i++)
			{
				if (i != 0) result += ", ";
				result += ((T*)&self)[i]!.ToString();
			}
			return result + ">";
		}
	}
}
