using System.Collections.Generic;
using System.Text;

namespace System
{
	// The tuple classes: objects on the heap with read-only elements, as opposed to the ValueTuple structs
	// behind the tuples of C#. They are equal when their elements are, are ordered by their first element,
	// then the second and so on, and print as (1, two, 3).
	// Deviation from .NET: tuples have up to seven elements (there is no Tuple with a TRest), and they do not
	// implement IStructuralEquatable, IStructuralComparable and ITuple, which do not exist here.

	/// <summary>Creates tuples without naming the types of their elements.</summary>
	public static class Tuple
	{
		public static Tuple<T1> Create<T1>(T1 item1) => new Tuple<T1>(item1);
		public static Tuple<T1, T2> Create<T1, T2>(T1 item1, T2 item2) => new Tuple<T1, T2>(item1, item2);
		public static Tuple<T1, T2, T3> Create<T1, T2, T3>(T1 item1, T2 item2, T3 item3) => new Tuple<T1, T2, T3>(item1, item2, item3);
		public static Tuple<T1, T2, T3, T4> Create<T1, T2, T3, T4>(T1 item1, T2 item2, T3 item3, T4 item4) => new Tuple<T1, T2, T3, T4>(item1, item2, item3, item4);
		public static Tuple<T1, T2, T3, T4, T5> Create<T1, T2, T3, T4, T5>(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5) => new Tuple<T1, T2, T3, T4, T5>(item1, item2, item3, item4, item5);
		public static Tuple<T1, T2, T3, T4, T5, T6> Create<T1, T2, T3, T4, T5, T6>(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6) => new Tuple<T1, T2, T3, T4, T5, T6>(item1, item2, item3, item4, item5, item6);
		public static Tuple<T1, T2, T3, T4, T5, T6, T7> Create<T1, T2, T3, T4, T5, T6, T7>(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6, T7 item7) => new Tuple<T1, T2, T3, T4, T5, T6, T7>(item1, item2, item3, item4, item5, item6, item7);
		internal static string Text(object?[] items)
		{
			var builder = new StringBuilder();
			builder.Append('(');
			for (int i = 0; i < items.Length; i++)
			{
				if (i > 0) builder.Append(", ");
				builder.Append(items[i]);
			}
			builder.Append(')');
			return builder.ToString();
		}
	}

	public class Tuple<T1> : IComparable
	{
		public Tuple(T1 item1)
		{
			Item1 = item1;
		}

		public T1 Item1 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1> other
				&& ValueTuple.ElementEquals(Item1, other.Item1);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1 });
	}

	public class Tuple<T1, T2> : IComparable
	{
		public Tuple(T1 item1, T2 item2)
		{
			Item1 = item1;
			Item2 = item2;
		}

		public T1 Item1 { get; }
		public T2 Item2 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1, T2> other
				&& ValueTuple.ElementEquals(Item1, other.Item1)
				&& ValueTuple.ElementEquals(Item2, other.Item2);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item2));
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1, T2> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			if (order != 0) return order;
			order = Comparer<T2>.Default.Compare(Item2, other.Item2);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1, Item2 });
	}

	public class Tuple<T1, T2, T3> : IComparable
	{
		public Tuple(T1 item1, T2 item2, T3 item3)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
		}

		public T1 Item1 { get; }
		public T2 Item2 { get; }
		public T3 Item3 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1, T2, T3> other
				&& ValueTuple.ElementEquals(Item1, other.Item1)
				&& ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item2));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3));
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1, T2, T3> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			if (order != 0) return order;
			order = Comparer<T2>.Default.Compare(Item2, other.Item2);
			if (order != 0) return order;
			order = Comparer<T3>.Default.Compare(Item3, other.Item3);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1, Item2, Item3 });
	}

	public class Tuple<T1, T2, T3, T4> : IComparable
	{
		public Tuple(T1 item1, T2 item2, T3 item3, T4 item4)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
			Item4 = item4;
		}

		public T1 Item1 { get; }
		public T2 Item2 { get; }
		public T3 Item3 { get; }
		public T4 Item4 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1, T2, T3, T4> other
				&& ValueTuple.ElementEquals(Item1, other.Item1)
				&& ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3)
				&& ValueTuple.ElementEquals(Item4, other.Item4);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item2));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item4));
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1, T2, T3, T4> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			if (order != 0) return order;
			order = Comparer<T2>.Default.Compare(Item2, other.Item2);
			if (order != 0) return order;
			order = Comparer<T3>.Default.Compare(Item3, other.Item3);
			if (order != 0) return order;
			order = Comparer<T4>.Default.Compare(Item4, other.Item4);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1, Item2, Item3, Item4 });
	}

	public class Tuple<T1, T2, T3, T4, T5> : IComparable
	{
		public Tuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
			Item4 = item4;
			Item5 = item5;
		}

		public T1 Item1 { get; }
		public T2 Item2 { get; }
		public T3 Item3 { get; }
		public T4 Item4 { get; }
		public T5 Item5 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1, T2, T3, T4, T5> other
				&& ValueTuple.ElementEquals(Item1, other.Item1)
				&& ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3)
				&& ValueTuple.ElementEquals(Item4, other.Item4)
				&& ValueTuple.ElementEquals(Item5, other.Item5);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item2));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item4));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item5));
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1, T2, T3, T4, T5> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			if (order != 0) return order;
			order = Comparer<T2>.Default.Compare(Item2, other.Item2);
			if (order != 0) return order;
			order = Comparer<T3>.Default.Compare(Item3, other.Item3);
			if (order != 0) return order;
			order = Comparer<T4>.Default.Compare(Item4, other.Item4);
			if (order != 0) return order;
			order = Comparer<T5>.Default.Compare(Item5, other.Item5);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1, Item2, Item3, Item4, Item5 });
	}

	public class Tuple<T1, T2, T3, T4, T5, T6> : IComparable
	{
		public Tuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
			Item4 = item4;
			Item5 = item5;
			Item6 = item6;
		}

		public T1 Item1 { get; }
		public T2 Item2 { get; }
		public T3 Item3 { get; }
		public T4 Item4 { get; }
		public T5 Item5 { get; }
		public T6 Item6 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1, T2, T3, T4, T5, T6> other
				&& ValueTuple.ElementEquals(Item1, other.Item1)
				&& ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3)
				&& ValueTuple.ElementEquals(Item4, other.Item4)
				&& ValueTuple.ElementEquals(Item5, other.Item5)
				&& ValueTuple.ElementEquals(Item6, other.Item6);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item2));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item4));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item5));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item6));
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1, T2, T3, T4, T5, T6> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			if (order != 0) return order;
			order = Comparer<T2>.Default.Compare(Item2, other.Item2);
			if (order != 0) return order;
			order = Comparer<T3>.Default.Compare(Item3, other.Item3);
			if (order != 0) return order;
			order = Comparer<T4>.Default.Compare(Item4, other.Item4);
			if (order != 0) return order;
			order = Comparer<T5>.Default.Compare(Item5, other.Item5);
			if (order != 0) return order;
			order = Comparer<T6>.Default.Compare(Item6, other.Item6);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1, Item2, Item3, Item4, Item5, Item6 });
	}

	public class Tuple<T1, T2, T3, T4, T5, T6, T7> : IComparable
	{
		public Tuple(T1 item1, T2 item2, T3 item3, T4 item4, T5 item5, T6 item6, T7 item7)
		{
			Item1 = item1;
			Item2 = item2;
			Item3 = item3;
			Item4 = item4;
			Item5 = item5;
			Item6 = item6;
			Item7 = item7;
		}

		public T1 Item1 { get; }
		public T2 Item2 { get; }
		public T3 Item3 { get; }
		public T4 Item4 { get; }
		public T5 Item5 { get; }
		public T6 Item6 { get; }
		public T7 Item7 { get; }

		public override bool Equals(object? obj)
		{
			return obj is Tuple<T1, T2, T3, T4, T5, T6, T7> other
				&& ValueTuple.ElementEquals(Item1, other.Item1)
				&& ValueTuple.ElementEquals(Item2, other.Item2)
				&& ValueTuple.ElementEquals(Item3, other.Item3)
				&& ValueTuple.ElementEquals(Item4, other.Item4)
				&& ValueTuple.ElementEquals(Item5, other.Item5)
				&& ValueTuple.ElementEquals(Item6, other.Item6)
				&& ValueTuple.ElementEquals(Item7, other.Item7);
		}

		public override int GetHashCode()
		{
			int hash = ValueTuple.ElementHash(Item1);
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item2));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item3));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item4));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item5));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item6));
			hash = ValueTuple.Combine(hash, ValueTuple.ElementHash(Item7));
			return hash;
		}

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (!(obj is Tuple<T1, T2, T3, T4, T5, T6, T7> other)) throw ValueTuple.WrongType(this);
			int order = Comparer<T1>.Default.Compare(Item1, other.Item1);
			if (order != 0) return order;
			order = Comparer<T2>.Default.Compare(Item2, other.Item2);
			if (order != 0) return order;
			order = Comparer<T3>.Default.Compare(Item3, other.Item3);
			if (order != 0) return order;
			order = Comparer<T4>.Default.Compare(Item4, other.Item4);
			if (order != 0) return order;
			order = Comparer<T5>.Default.Compare(Item5, other.Item5);
			if (order != 0) return order;
			order = Comparer<T6>.Default.Compare(Item6, other.Item6);
			if (order != 0) return order;
			order = Comparer<T7>.Default.Compare(Item7, other.Item7);
			return order;
		}

		public override string ToString() => Tuple.Text(new object?[] { Item1, Item2, Item3, Item4, Item5, Item6, Item7 });
	}
}
