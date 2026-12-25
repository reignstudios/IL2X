using System.Runtime.CompilerServices;
using IL2X;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 128 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector128"/> for how code using vectors is compiled.
	///
	/// Deviations from .NET: nint and nuint are not supported as element types, and vectors have no string formats.
	///
	/// The Java target: the vector is its bits, in numbers of 64 bits, and an element is cut out of them and
	/// put together again (<see cref="Get{E}"/>, <see cref="Set{E}"/>). No JVM of the class files this target
	/// writes has vector instructions a program can name, so every operation is plain code, element by element.
	/// The members that read or write memory at an address are declared and are unsafe code where they are called.
	/// </summary>
	[NativeVector(128)]
	public struct Vector128<T> : IEquatable<Vector128<T>>
	{
		internal ulong _lower;
		internal ulong _upper;

		internal Vector128(ulong lower, ulong upper)
		{
			_lower = lower;
			_upper = upper;
		}

		/// <summary>The element at an index, read as a value of the type E, which need not be T.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly E Get<E>(int index)
		{
			int bit = index * Scalar<E>.Bits;
			return Scalar<E>.FromBits((bit < 64 ? _lower : _upper) >> (bit & 63));
		}

		/// <summary>Writes the element at an index, as a value of the type E.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void Set<E>(int index, E value)
		{
			int bit = index * Scalar<E>.Bits;
			int shift = bit & 63;
			ulong mask = Scalar<E>.Mask << shift;
			ulong bits = (Scalar<E>.ToBits(value) << shift) & mask;
			if (bit < 64) _lower = (_lower & ~mask) | bits;
			else _upper = (_upper & ~mask) | bits;
		}

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly Vector128<TTo> Cast<TTo>() => new Vector128<TTo>(_lower, _upper);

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

		// ---- constants ----
		//
		// .NET has each of these for the element types that have the constant. Deviation from .NET: here they exist for every
		// element type, and one the type does not have throws NotSupportedException when it is read.

		/// <summary>Every element is -1; for the signed element types.</summary>
		public static Vector128<T> NegativeOne
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.NegativeOne);
		}

		/// <summary>The elements 1, -1, 1, -1 and so on; for the signed element types.</summary>
		public static Vector128<T> SignSequence => Vector128.CreateAlternatingSequence(Scalar<T>.One, Scalar<T>.NegativeOne);

		/// <summary>Every element is e; for the floating point element types.</summary>
		public static Vector128<T> E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.E);
		}

		/// <summary>Every element is pi; for the floating point element types.</summary>
		public static Vector128<T> Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.Pi);
		}

		/// <summary>Every element is two times pi; for the floating point element types.</summary>
		public static Vector128<T> Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.Tau);
		}

		/// <summary>Every element is the smallest number above zero; for the floating point element types.</summary>
		public static Vector128<T> Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.Epsilon);
		}

		/// <summary>Every element is not a number; for the floating point element types.</summary>
		public static Vector128<T> NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.NaN);
		}

		/// <summary>Every element is the positive infinity; for the floating point element types.</summary>
		public static Vector128<T> PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.PositiveInfinity);
		}

		/// <summary>Every element is the negative infinity; for the floating point element types.</summary>
		public static Vector128<T> NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.NegativeInfinity);
		}

		/// <summary>Every element is -0; for the floating point element types.</summary>
		public static Vector128<T> NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector128.Create(Scalar<T>.NegativeZero);
		}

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
				if (!Scalar<T>.ObjectEquals(self.Get<T>(i), other.Get<T>(i))) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector128<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + self.Get<T>(i)!.GetHashCode();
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
				result += self.Get<T>(i)!.ToString();
			}
			return result + ">";
		}
	}
}
