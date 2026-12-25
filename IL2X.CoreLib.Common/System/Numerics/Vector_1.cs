using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using IL2X;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Numerics
{
	/// <summary>
	/// A vector of the widest size the SIMD level of the build has fast instructions for: 256 bits with
	/// AVX2 and 128 bits otherwise (also with --simd-level none, where the operations are plain code).
	/// As in .NET Native AOT the size is a constant of the compiled program, not of the CPU it runs on.
	///
	/// Deviation from .NET: nint and nuint are not supported as element types.
	/// </summary>
	[NativeVector(0)]
	public readonly unsafe struct Vector<T> : IEquatable<Vector<T>>
	{
		private readonly Vector128<T> _lower;

		/// <summary>Only exists in SIMD levels where the vector has 256 bits.</summary>
		[VectorSizeField(256)]
		private readonly Vector128<T> _upper;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector(T value) => this = Vector.Create(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector(T[] values) : this(values, 0)
		{
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector(T[] values, int index)
		{
			if (values == null) throw new NullReferenceException();
			if ((uint)index > (uint)values.Length || values.Length - index < Count) throw new ArgumentOutOfRangeException("index");
			this = Vector.LoadUnsafe(ref values[index]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector(ReadOnlySpan<T> values) => this = Vector.Create(values);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Vector(Span<T> values)
		{
			if (values.Length < Count) throw new ArgumentOutOfRangeException("values");
			this = Vector.LoadUnsafe(ref values[0]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void CopyTo(T[] destination) => CopyTo(destination, 0);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void CopyTo(T[] destination, int startIndex)
		{
			if (destination == null) throw new NullReferenceException();
			if ((uint)startIndex >= (uint)destination.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (destination.Length - startIndex < Count) throw new ArgumentException("Destination is too short.");
			Vector.StoreUnsafe(this, ref destination[startIndex]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public void CopyTo(Span<T> destination)
		{
			if (destination.Length < Count) throw new ArgumentException("Destination is too short.");
			Vector.StoreUnsafe(this, ref destination[0]);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public bool TryCopyTo(Span<T> destination)
		{
			if (destination.Length < Count) return false;
			Vector.StoreUnsafe(this, ref destination[0]);
			return true;
		}

		/// <summary>The number of elements.</summary>
		public static extern int Count { [RuntimeIntrinsic(RuntimeIntrinsics.VectorCount)] get; }

		/// <summary>T is one of the types vectors exist for.</summary>
		public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.VectorIsSupported)] get; }

		public static Vector<T> Zero => default;

		public static Vector<T> One
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.One);
		}

		public static Vector<T> AllBitsSet
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.AllBitsSet);
		}

		/// <summary>The elements 0, 1, 2 and so on.</summary>
		public static Vector<T> Indices => Vector.CreateSequence(default(T)!, Scalar<T>.One);

		// ---- constants ----
		//
		// .NET has each of these for the element types that have the constant. Deviation from .NET: here they exist for every
		// element type, and one the type does not have throws NotSupportedException when it is read.

		/// <summary>Every element is -1; for the signed element types.</summary>
		public static Vector<T> NegativeOne
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.NegativeOne);
		}

		/// <summary>The elements 1, -1, 1, -1 and so on; for the signed element types.</summary>
		public static Vector<T> SignSequence => Vector.CreateAlternatingSequence(Scalar<T>.One, Scalar<T>.NegativeOne);

		/// <summary>Every element is e; for the floating point element types.</summary>
		public static Vector<T> E
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.E);
		}

		/// <summary>Every element is pi; for the floating point element types.</summary>
		public static Vector<T> Pi
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.Pi);
		}

		/// <summary>Every element is two times pi; for the floating point element types.</summary>
		public static Vector<T> Tau
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.Tau);
		}

		/// <summary>Every element is the smallest number above zero; for the floating point element types.</summary>
		public static Vector<T> Epsilon
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.Epsilon);
		}

		/// <summary>Every element is not a number; for the floating point element types.</summary>
		public static Vector<T> NaN
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.NaN);
		}

		/// <summary>Every element is the positive infinity; for the floating point element types.</summary>
		public static Vector<T> PositiveInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.PositiveInfinity);
		}

		/// <summary>Every element is the negative infinity; for the floating point element types.</summary>
		public static Vector<T> NegativeInfinity
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.NegativeInfinity);
		}

		/// <summary>Every element is -0; for the floating point element types.</summary>
		public static Vector<T> NegativeZero
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.Create(Scalar<T>.NegativeZero);
		}

		public T this[int index]
		{
			[MethodImpl(MethodImplOptions.AggressiveInlining)]
			get => Vector.GetElement(this, index);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator +(Vector<T> left, Vector<T> right) => Vector.Add(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator -(Vector<T> left, Vector<T> right) => Vector.Subtract(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator *(Vector<T> left, Vector<T> right) => Vector.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator *(Vector<T> left, T right) => Vector.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator *(T left, Vector<T> right) => Vector.Multiply(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator /(Vector<T> left, Vector<T> right) => Vector.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator /(Vector<T> left, T right) => Vector.Divide(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator -(Vector<T> value) => Vector.Negate(value);

		public static Vector<T> operator +(Vector<T> value) => value;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator &(Vector<T> left, Vector<T> right) => Vector.BitwiseAnd(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator |(Vector<T> left, Vector<T> right) => Vector.BitwiseOr(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator ^(Vector<T> left, Vector<T> right) => Vector.Xor(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator ~(Vector<T> value) => Vector.OnesComplement(value);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator <<(Vector<T> value, int shiftCount) => Vector.ShiftLeft(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator >>(Vector<T> value, int shiftCount) => Vector.ShiftRightArithmetic(value, shiftCount);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> operator >>>(Vector<T> value, int shiftCount) => Vector.ShiftRightLogical(value, shiftCount);

		/// <summary>All elements are equal (a NaN is not equal to anything, as with ==).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(Vector<T> left, Vector<T> right) => Vector.EqualsAll(left, right);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(Vector<T> left, Vector<T> right) => !Vector.EqualsAll(left, right);

		public override bool Equals(object? obj) => obj is Vector<T> other && Equals(other);

		/// <summary>All elements are equal as Object.Equals defines it: unlike with ==, a NaN equals a NaN.</summary>
		public bool Equals(Vector<T> other)
		{
			Vector<T> self = this;
			for (int i = 0; i < Count; i++)
			{
				if (!Scalar<T>.ObjectEquals(((T*)&self)[i], ((T*)&other)[i])) return false;
			}
			return true;
		}

		/// <summary>Deviation from .NET, where hash codes differ from run to run: the hash code only depends on the elements.</summary>
		public override int GetHashCode()
		{
			Vector<T> self = this;
			int hash = 17;
			for (int i = 0; i < Count; i++) hash = hash * 31 + ((T*)&self)[i]!.GetHashCode();
			return hash;
		}

		/// <summary>The elements in the form <c>&lt;1, 2, 3, 4&gt;</c>.</summary>
		public override string ToString()
		{
			Vector<T> self = this;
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
