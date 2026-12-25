using System.Runtime.CompilerServices;
using IL2X;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 512 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector128"/> for how code using vectors is compiled.
	///
	/// The Java target: the vector is its bits, in two vectors of half the size, and an element is cut out of them and
	/// put together again (<see cref="Get{E}"/>, <see cref="Set{E}"/>). No JVM of the class files this target
	/// writes has vector instructions a program can name, so every operation is plain code, element by element.
	/// The members that read or write memory at an address are declared and are unsafe code where they are called.
	/// </summary>
	[NativeVector(512)]
	public struct Vector512<T> : IEquatable<Vector512<T>>
	{
		internal Vector256<T> _lower;
		internal Vector256<T> _upper;

		internal Vector512(Vector256<T> lower, Vector256<T> upper)
		{
			_lower = lower;
			_upper = upper;
		}

		/// <summary>The element at an index, read as a value of the type E, which need not be T.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly E Get<E>(int index)
		{
			int half = Vector256<E>.Count;
			return index < half ? _lower.Get<E>(index) : _upper.Get<E>(index - half);
		}

		/// <summary>Writes the element at an index, as a value of the type E.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void Set<E>(int index, E value)
		{
			int half = Vector256<E>.Count;
			if (index < half) _lower.Set<E>(index, value);
			else _upper.Set<E>(index - half, value);
		}

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly Vector512<TTo> Cast<TTo>() => new Vector512<TTo>(_lower.Cast<TTo>(), _upper.Cast<TTo>());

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

		// ---- constants ----
		//
		// .NET has each of these for the element types that have the constant. Deviation from .NET: here they exist for every
		// element type, and one the type does not have throws NotSupportedException when it is read.

		/// <summary>Every element is -1; for the signed element types.</summary>
		public static Vector512<T> NegativeOne
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.NegativeOne);
		}

		/// <summary>The elements 1, -1, 1, -1 and so on; for the signed element types.</summary>
		public static Vector512<T> SignSequence => Vector512.CreateAlternatingSequence(Scalar<T>.One, Scalar<T>.NegativeOne);

		/// <summary>Every element is e; for the floating point element types.</summary>
		public static Vector512<T> E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.E);
		}

		/// <summary>Every element is pi; for the floating point element types.</summary>
		public static Vector512<T> Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.Pi);
		}

		/// <summary>Every element is two times pi; for the floating point element types.</summary>
		public static Vector512<T> Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.Tau);
		}

		/// <summary>Every element is the smallest number above zero; for the floating point element types.</summary>
		public static Vector512<T> Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.Epsilon);
		}

		/// <summary>Every element is not a number; for the floating point element types.</summary>
		public static Vector512<T> NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.NaN);
		}

		/// <summary>Every element is the positive infinity; for the floating point element types.</summary>
		public static Vector512<T> PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.PositiveInfinity);
		}

		/// <summary>Every element is the negative infinity; for the floating point element types.</summary>
		public static Vector512<T> NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.NegativeInfinity);
		}

		/// <summary>Every element is -0; for the floating point element types.</summary>
		public static Vector512<T> NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector512.Create(Scalar<T>.NegativeZero);
		}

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
				if (!Scalar<T>.ObjectEquals(self.Get<T>(i), other.Get<T>(i))) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector512<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + self.Get<T>(i)!.GetHashCode();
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
				result += self.Get<T>(i)!.ToString();
			}
			return result + ">";
		}
	}
}
