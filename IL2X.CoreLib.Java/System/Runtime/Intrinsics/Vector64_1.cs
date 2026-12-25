using System.Runtime.CompilerServices;
using IL2X;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 64 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector64"/> for how its operations are compiled.
	///
	/// Deviations from .NET: nint and nuint are not supported as element types, and vectors have no string formats.
	///
	/// The Java target: the vector is its bits, in numbers of 64 bits, and an element is cut out of them and
	/// put together again (<see cref="Get{E}"/>, <see cref="Set{E}"/>). No JVM of the class files this target
	/// writes has vector instructions a program can name, so every operation is plain code, element by element.
	/// The members that read or write memory at an address are declared and are unsafe code where they are called.
	/// </summary>
	[NativeVector(64)]
	public struct Vector64<T> : IEquatable<Vector64<T>>
	{
		internal ulong _value;

		internal Vector64(ulong value)
		{
			_value = value;
		}

		/// <summary>The element at an index, read as a value of the type E, which need not be T.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly E Get<E>(int index) => Scalar<E>.FromBits(_value >> (index * Scalar<E>.Bits));

		/// <summary>Writes the element at an index, as a value of the type E.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void Set<E>(int index, E value)
		{
			int shift = index * Scalar<E>.Bits;
			ulong mask = Scalar<E>.Mask << shift;
			_value = (_value & ~mask) | ((Scalar<E>.ToBits(value) << shift) & mask);
		}

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly Vector64<TTo> Cast<TTo>() => new Vector64<TTo>(_value);

		/// <summary>The number of elements.</summary>
		public static extern int Count { [RuntimeIntrinsic(RuntimeIntrinsics.VectorCount)] get; }

		/// <summary>T is one of the types vectors exist for.</summary>
		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsSupported)] get; }

		public static Vector64<T> Zero => default;

		public static Vector64<T> One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.One);
		}

		public static Vector64<T> AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.AllBitsSet);
		}

		/// <summary>The elements 0, 1, 2 and so on.</summary>
		public static Vector64<T> Indices => Vector64.CreateSequence(default(T)!, Scalar<T>.One);

		// ---- constants ----
		//
		// .NET has each of these for the element types that have the constant. Deviation from .NET: here they exist for every
		// element type, and one the type does not have throws NotSupportedException when it is read.

		/// <summary>Every element is -1; for the signed element types.</summary>
		public static Vector64<T> NegativeOne
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.NegativeOne);
		}

		/// <summary>The elements 1, -1, 1, -1 and so on; for the signed element types.</summary>
		public static Vector64<T> SignSequence => Vector64.CreateAlternatingSequence(Scalar<T>.One, Scalar<T>.NegativeOne);

		/// <summary>Every element is e; for the floating point element types.</summary>
		public static Vector64<T> E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.E);
		}

		/// <summary>Every element is pi; for the floating point element types.</summary>
		public static Vector64<T> Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.Pi);
		}

		/// <summary>Every element is two times pi; for the floating point element types.</summary>
		public static Vector64<T> Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.Tau);
		}

		/// <summary>Every element is the smallest number above zero; for the floating point element types.</summary>
		public static Vector64<T> Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.Epsilon);
		}

		/// <summary>Every element is not a number; for the floating point element types.</summary>
		public static Vector64<T> NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.NaN);
		}

		/// <summary>Every element is the positive infinity; for the floating point element types.</summary>
		public static Vector64<T> PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.PositiveInfinity);
		}

		/// <summary>Every element is the negative infinity; for the floating point element types.</summary>
		public static Vector64<T> NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.NegativeInfinity);
		}

		/// <summary>Every element is -0; for the floating point element types.</summary>
		public static Vector64<T> NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.Create(Scalar<T>.NegativeZero);
		}

		public T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector64.GetElement(this, index);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator +(Vector64<T> left, Vector64<T> right) => Vector64.Add(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator -(Vector64<T> left, Vector64<T> right) => Vector64.Subtract(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator *(Vector64<T> left, Vector64<T> right) => Vector64.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator *(Vector64<T> left, T right) => Vector64.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator *(T left, Vector64<T> right) => Vector64.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator /(Vector64<T> left, Vector64<T> right) => Vector64.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator /(Vector64<T> left, T right) => Vector64.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator -(Vector64<T> value) => Vector64.Negate(value);

		public static Vector64<T> operator +(Vector64<T> value) => value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator &(Vector64<T> left, Vector64<T> right) => Vector64.BitwiseAnd(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator |(Vector64<T> left, Vector64<T> right) => Vector64.BitwiseOr(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator ^(Vector64<T> left, Vector64<T> right) => Vector64.Xor(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator ~(Vector64<T> value) => Vector64.OnesComplement(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator <<(Vector64<T> value, int shiftCount) => Vector64.ShiftLeft(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator >>(Vector64<T> value, int shiftCount) => Vector64.ShiftRightArithmetic(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector64<T> operator >>>(Vector64<T> value, int shiftCount) => Vector64.ShiftRightLogical(value, shiftCount);

		/// <summary>All elements are equal (a NaN is not equal to anything, as with ==).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector64<T> left, Vector64<T> right) => Vector64.EqualsAll(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector64<T> left, Vector64<T> right) => !Vector64.EqualsAll(left, right);

		public override bool Equals(object? obj) => obj is Vector64<T> other && Equals(other);

		/// <summary>All elements are equal as Object.Equals defines it: a NaN equals a NaN.</summary>
		public bool Equals(Vector64<T> other)
		{
			Vector64<T> self = this;
			for (int i = 0; i < Count; i++)
			{
				if (!Scalar<T>.ObjectEquals(self.Get<T>(i), other.Get<T>(i))) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector64<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + self.Get<T>(i)!.GetHashCode();
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3, 4&gt;</c>.</summary>
		public override string ToString()
		{
			Vector64<T> self = this;
			string result = "<";
			for (int i = 0; i < Count; i++)
			{
				if (i != 0) result += ", ";
				result += self.Get<T>(i)!.ToString();
			}
			return result + ">";
		}
	}
}
