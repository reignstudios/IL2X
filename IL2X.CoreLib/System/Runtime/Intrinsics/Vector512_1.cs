using System.Runtime.CompilerServices;
using IL2X;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 512 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector128"/> for how code using vectors is compiled.
	/// </summary>
	[NativeVector(512)]
	public readonly unsafe struct Vector512<T> : IEquatable<Vector512<T>>
	{
		internal readonly Vector256<T> _lower;
		internal readonly Vector256<T> _upper;

		internal Vector512(Vector256<T> lower, Vector256<T> upper)
		{
			_lower = lower;
			_upper = upper;
		}

		/// <summary>The number of elements.</summary>
		public static extern int Count { [RuntimeIntrinsic(RuntimeIntrinsics.VectorCount)] get; }

		/// <summary>T is one of the types vectors exist for.</summary>
		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsSupported)] get; }

		public static Vector512<T> Zero => default;

		public static Vector512<T> One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.One);
		}

		public static Vector512<T> AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.AllBitsSet);
		}

		/// <summary>The elements 0, 1, 2 and so on.</summary>
		public static Vector512<T> Indices => Vector512.CreateSequence(default(T)!, Scalar<T>.One);

		public T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.GetElement(this, index);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator +(Vector512<T> left, Vector512<T> right) => Vector512.Add(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator -(Vector512<T> left, Vector512<T> right) => Vector512.Subtract(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator *(Vector512<T> left, Vector512<T> right) => Vector512.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator *(Vector512<T> left, T right) => Vector512.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator *(T left, Vector512<T> right) => Vector512.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator /(Vector512<T> left, Vector512<T> right) => Vector512.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator /(Vector512<T> left, T right) => Vector512.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator -(Vector512<T> value) => Vector512.Negate(value);

		public static Vector512<T> operator +(Vector512<T> value) => value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator &(Vector512<T> left, Vector512<T> right) => Vector512.BitwiseAnd(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator |(Vector512<T> left, Vector512<T> right) => Vector512.BitwiseOr(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator ^(Vector512<T> left, Vector512<T> right) => Vector512.Xor(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator ~(Vector512<T> value) => Vector512.OnesComplement(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator <<(Vector512<T> value, int shiftCount) => Vector512.ShiftLeft(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator >>(Vector512<T> value, int shiftCount) => Vector512.ShiftRightArithmetic(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<T> operator >>>(Vector512<T> value, int shiftCount) => Vector512.ShiftRightLogical(value, shiftCount);

		/// <summary>All elements are equal (a NaN is not equal to anything, as with ==).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector512<T> left, Vector512<T> right) => Vector512.EqualsAll(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector512<T> left, Vector512<T> right) => !Vector512.EqualsAll(left, right);

		public override bool Equals(object? obj) => obj is Vector512<T> other && Equals(other);

		/// <summary>All elements are equal as Object.Equals defines it: unlike with ==, a NaN equals a NaN.</summary>
		public bool Equals(Vector512<T> other)
		{
			Vector512<T> self = this;
			for (int i = 0; i < Count; i++)
			{
				if (!Scalar<T>.ObjectEquals(((T*)&self)[i], ((T*)&other)[i])) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector512<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + ((T*)&self)[i]!.GetHashCode();
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3, 4&gt;</c>.</summary>
		public override string ToString()
		{
			Vector512<T> self = this;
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
