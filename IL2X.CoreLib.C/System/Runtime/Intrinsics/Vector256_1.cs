using System.Runtime.CompilerServices;
using IL2X;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 256 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector128"/> for how code using vectors is compiled.
	/// </summary>
	[NativeVector(256)]
	public readonly unsafe struct Vector256<T> : IEquatable<Vector256<T>>
	{
		internal readonly Vector128<T> _lower;
		internal readonly Vector128<T> _upper;

		internal Vector256(Vector128<T> lower, Vector128<T> upper)
		{
			_lower = lower;
			_upper = upper;
		}

		/// <summary>The number of elements.</summary>
		public static extern int Count { [RuntimeIntrinsic(RuntimeIntrinsics.VectorCount)] get; }

		/// <summary>T is one of the types vectors exist for.</summary>
		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsSupported)] get; }

		public static Vector256<T> Zero => default;

		public static Vector256<T> One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.One);
		}

		public static Vector256<T> AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.AllBitsSet);
		}

		/// <summary>The elements 0, 1, 2 and so on.</summary>
		public static Vector256<T> Indices => Vector256.CreateSequence(default(T)!, Scalar<T>.One);

		public T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.GetElement(this, index);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator +(Vector256<T> left, Vector256<T> right) => Vector256.Add(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator -(Vector256<T> left, Vector256<T> right) => Vector256.Subtract(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator *(Vector256<T> left, Vector256<T> right) => Vector256.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator *(Vector256<T> left, T right) => Vector256.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator *(T left, Vector256<T> right) => Vector256.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator /(Vector256<T> left, Vector256<T> right) => Vector256.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator /(Vector256<T> left, T right) => Vector256.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator -(Vector256<T> value) => Vector256.Negate(value);

		public static Vector256<T> operator +(Vector256<T> value) => value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator &(Vector256<T> left, Vector256<T> right) => Vector256.BitwiseAnd(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator |(Vector256<T> left, Vector256<T> right) => Vector256.BitwiseOr(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator ^(Vector256<T> left, Vector256<T> right) => Vector256.Xor(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator ~(Vector256<T> value) => Vector256.OnesComplement(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator <<(Vector256<T> value, int shiftCount) => Vector256.ShiftLeft(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator >>(Vector256<T> value, int shiftCount) => Vector256.ShiftRightArithmetic(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector256<T> operator >>>(Vector256<T> value, int shiftCount) => Vector256.ShiftRightLogical(value, shiftCount);

		/// <summary>All elements are equal (a NaN is not equal to anything, as with ==).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector256<T> left, Vector256<T> right) => Vector256.EqualsAll(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector256<T> left, Vector256<T> right) => !Vector256.EqualsAll(left, right);

		public override bool Equals(object? obj) => obj is Vector256<T> other && Equals(other);

		/// <summary>All elements are equal as Object.Equals defines it: unlike with ==, a NaN equals a NaN.</summary>
		public bool Equals(Vector256<T> other)
		{
			Vector256<T> self = this;
			for (int i = 0; i < Count; i++)
			{
				if (!Scalar<T>.ObjectEquals(((T*)&self)[i], ((T*)&other)[i])) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector256<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + ((T*)&self)[i]!.GetHashCode();
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3, 4&gt;</c>.</summary>
		public override string ToString()
		{
			Vector256<T> self = this;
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
