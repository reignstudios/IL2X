using System.Collections.Generic;

namespace System
{
	// The types behind C# tuples: (int, string) is ValueTuple<int, string>.
	// Tuples are equal when their elements are, and are ordered by their first element, then the second and so
	// on, with the default order of each element type.
	// Deviation from .NET: tuples have up to four elements. They do not implement IStructuralEquatable,
	// IStructuralComparable and ITuple (which do not exist here), and ToString is the one of Object.

	public struct ValueTuple<T1> : IEquatable<ValueTuple<T1>>, IComparable, IComparable<ValueTuple<T1>>
	{
		public T1 Item1;

		public ValueTuple(T1 item1)
		{
			Item1 = item1;
		}

		public override bool Equals(object? obj) => obj is ValueTuple<T1> other && Equals(other);

		public bool Equals(ValueTuple<T1> other) => ValueTuple.ElementEquals(Item1, other.Item1);

		public override int GetHashCode() => ValueTuple.ElementHash(Item1);

		public int CompareTo(ValueTuple<T1> other) => ComparerHelpers.DefaultCompare(Item1, other.Item1);

		int IComparable.CompareTo(object? other)
		{
			if (other == null) return 1;
			if (other is ValueTuple<T1> tuple) return CompareTo(tuple);
			throw ValueTuple.WrongType(this);
		}
	}

	public struct ValueTuple<T1, T2> : IEquatable<ValueTuple<T1, T2>>, IComparable, IComparable<ValueTuple<T1, T2>>
	{
		public T1 Item1;
		public T2 Item2;

		public ValueTuple(T1 item1, T2 item2)
		{
			Item1 = item1;
			Item2 = item2;
		}

		public override bool Equals(object? obj) => obj is ValueTuple<T1, T2> other && Equals(other);

		public bool Equals(ValueTuple<T1, T2> other)
		{
			return ValueTuple.ElementEquals(Item1, other.Item1) && ValueTuple.ElementEquals(Item2, other.Item2);
		}

		public override int GetHashCode() => ValueTuple.Combine(ValueTuple.ElementHash(Item1), ValueTuple.ElementHash(Item2));

		public int CompareTo(ValueTuple<T1, T2> other)
		{
			int order = ComparerHelpers.DefaultCompare(Item1, other.Item1);
			return order != 0 ? order : ComparerHelpers.DefaultCompare(Item2, other.Item2);
		}

		int IComparable.CompareTo(object? other)
		{
			if (other == null) return 1;
			if (other is ValueTuple<T1, T2> tuple) return CompareTo(tuple);
			throw ValueTuple.WrongType(this);
		}
	}

	public struct ValueTuple<T1, T2, T3> : IEquatable<ValueTuple<T1, T2, T3>>, IComparable, IComparable<ValueTuple<T1, T2, T3>>
	{
		public T1 Item1;
		public T2 Item2;
		public T3 Item3;

		public ValueTuple(T1 item1, T2 item2, T3 item3)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
		}

		public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3> other && Equals(other);

		public bool Equals(ValueTuple<T1, T2, T3> other)
		{
			return ValueTuple.ElementEquals(Item1, other.Item1) && ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3);
		}

		public override int GetHashCode()
		{
			return ValueTuple.Combine(ValueTuple.Combine(ValueTuple.ElementHash(Item1), ValueTuple.ElementHash(Item2)), ValueTuple.ElementHash(Item3));
		}

		public int CompareTo(ValueTuple<T1, T2, T3> other)
		{
			int order = ComparerHelpers.DefaultCompare(Item1, other.Item1);
			if (order != 0) return order;
			order = ComparerHelpers.DefaultCompare(Item2, other.Item2);
			return order != 0 ? order : ComparerHelpers.DefaultCompare(Item3, other.Item3);
		}

		int IComparable.CompareTo(object? other)
		{
			if (other == null) return 1;
			if (other is ValueTuple<T1, T2, T3> tuple) return CompareTo(tuple);
			throw ValueTuple.WrongType(this);
		}
	}

	public struct ValueTuple<T1, T2, T3, T4> : IEquatable<ValueTuple<T1, T2, T3, T4>>, IComparable, IComparable<ValueTuple<T1, T2, T3, T4>>
	{
		public T1 Item1;
		public T2 Item2;
		public T3 Item3;
		public T4 Item4;

		public ValueTuple(T1 item1, T2 item2, T3 item3, T4 item4)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
			Item4 = item4;
		}

		public override bool Equals(object? obj) => obj is ValueTuple<T1, T2, T3, T4> other && Equals(other);

		public bool Equals(ValueTuple<T1, T2, T3, T4> other)
		{
			return ValueTuple.ElementEquals(Item1, other.Item1) && ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3) && ValueTuple.ElementEquals(Item4, other.Item4);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.Combine(ValueTuple.ElementHash(Item1), ValueTuple.ElementHash(Item2));
			return ValueTuple.Combine(ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3)), ValueTuple.ElementHash(Item4));
		}

		public int CompareTo(ValueTuple<T1, T2, T3, T4> other)
		{
			int order = ComparerHelpers.DefaultCompare(Item1, other.Item1);
			if (order != 0) return order;
			order = ComparerHelpers.DefaultCompare(Item2, other.Item2);
			if (order != 0) return order;
			order = ComparerHelpers.DefaultCompare(Item3, other.Item3);
			return order != 0 ? order : ComparerHelpers.DefaultCompare(Item4, other.Item4);
		}

		int IComparable.CompareTo(object? other)
		{
			if (other == null) return 1;
			if (other is ValueTuple<T1, T2, T3, T4> tuple) return CompareTo(tuple);
			throw ValueTuple.WrongType(this);
		}
	}

	/// <summary>Helpers shared by the tuple types.</summary>
	public struct ValueTuple
	{
		internal static bool ElementEquals<T>(T left, T right)
		{
			if (left == null) return right == null;
			return left.Equals(right);
		}

		internal static int ElementHash<T>(T value) => value == null ? 0 : value.GetHashCode();

		internal static int Combine(int left, int right) => (left * 31) ^ right;

		/// <summary>The exception of comparing a tuple with an object that is not a tuple of its type.</summary>
		internal static ArgumentException WrongType(object tuple)
		{
			return new ArgumentException("Argument must be of type " + tuple.GetType().ToString() + ".", "other");
		}
	}
}
