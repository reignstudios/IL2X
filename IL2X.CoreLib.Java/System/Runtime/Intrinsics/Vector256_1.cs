using System.Runtime.CompilerServices;
using IL2X;

namespace System.Runtime.Intrinsics
{
	/// <summary>
	/// A vector of 256 bits with elements of type T, which is one of the integer types of 8 to 64 bits, float or double.
	/// See <see cref="Vector128"/> for how code using vectors is compiled.
	///
	/// The Java target: the vector is its bits, in two vectors of half the size, and an element is cut out of them and
	/// put together again (<see cref="Get{E}"/>, <see cref="Set{E}"/>). No JVM of the class files this target
	/// writes has vector instructions a program can name, so every operation is plain code, element by element.
	/// The members that read or write memory at an address are declared and are unsafe code where they are called.
	/// </summary>
	[NativeVector(256)]
	public struct Vector256<T> : IEquatable<Vector256<T>>
	{
		internal Vector128<T> _lower;
		internal Vector128<T> _upper;

		internal Vector256(Vector128<T> lower, Vector128<T> upper)
		{
			_lower = lower;
			_upper = upper;
		}

		/// <summary>The element at an index, read as a value of the type E, which need not be T.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly E Get<E>(int index)
		{
			int half = Vector128<E>.Count;
			return index < half ? _lower.Get<E>(index) : _upper.Get<E>(index - half);
		}

		/// <summary>Writes the element at an index, as a value of the type E.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal void Set<E>(int index, E value)
		{
			int half = Vector128<E>.Count;
			if (index < half) _lower.Set<E>(index, value);
			else _upper.Set<E>(index - half, value);
		}

		/// <summary>The same bits as a vector of another element type.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal readonly Vector256<TTo> Cast<TTo>() => new Vector256<TTo>(_lower.Cast<TTo>(), _upper.Cast<TTo>());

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

		// ---- constants ----
		//
		// .NET has each of these for the element types that have the constant. Deviation from .NET: here they exist for every
		// element type, and one the type does not have throws NotSupportedException when it is read.

		/// <summary>Every element is -1; for the signed element types.</summary>
		public static Vector256<T> NegativeOne
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.NegativeOne);
		}

		/// <summary>The elements 1, -1, 1, -1 and so on; for the signed element types.</summary>
		public static Vector256<T> SignSequence => Vector256.CreateAlternatingSequence(Scalar<T>.One, Scalar<T>.NegativeOne);

		/// <summary>Every element is e; for the floating point element types.</summary>
		public static Vector256<T> E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.E);
		}

		/// <summary>Every element is pi; for the floating point element types.</summary>
		public static Vector256<T> Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.Pi);
		}

		/// <summary>Every element is two times pi; for the floating point element types.</summary>
		public static Vector256<T> Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.Tau);
		}

		/// <summary>Every element is the smallest number above zero; for the floating point element types.</summary>
		public static Vector256<T> Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.Epsilon);
		}

		/// <summary>Every element is not a number; for the floating point element types.</summary>
		public static Vector256<T> NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.NaN);
		}

		/// <summary>Every element is the positive infinity; for the floating point element types.</summary>
		public static Vector256<T> PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.PositiveInfinity);
		}

		/// <summary>Every element is the negative infinity; for the floating point element types.</summary>
		public static Vector256<T> NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.NegativeInfinity);
		}

		/// <summary>Every element is -0; for the floating point element types.</summary>
		public static Vector256<T> NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector256.Create(Scalar<T>.NegativeZero);
		}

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
				if (!Scalar<T>.ObjectEquals(self.Get<T>(i), other.Get<T>(i))) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector256<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + self.Get<T>(i)!.GetHashCode();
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
				result += self.Get<T>(i)!.ToString();
			}
			return result + ">";
		}
	}
}
