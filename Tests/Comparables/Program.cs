using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// The non generic IComparable of the primitive types, string and the other value types of the library that
// have an order, and the comparison interfaces of the tuples.

enum Level { Low, Mid, High }

struct Plain
{
	public int Value;
}

static class Program
{
	static void Show(string name, object left, object smaller, object wrong)
	{
		var comparable = (IComparable)left;
		string text = name + ": " + comparable.CompareTo(smaller) + " " + ((IComparable)smaller).CompareTo(left) + " " + comparable.CompareTo(left)
			+ " " + comparable.CompareTo(null);
		try
		{
			comparable.CompareTo(wrong);
			text += " compared";
		}
		catch (ArgumentException e)
		{
			text += " [" + e.Message + "]";
		}
		Console.WriteLine(text);
	}

	static int Order<T>(T left, T right) where T : IComparable => Math.Sign(left.CompareTo(right));

	static string Try(Func<int> compare)
	{
		try
		{
			return Math.Sign(compare()).ToString();
		}
		catch (ArgumentException e)
		{
			return "[" + e.Message + "]";
		}
	}

	// One method per part and not all in Main: a method of that length becomes one C function, and the compiler
	// of Firefox for asm.js takes more memory the larger a function is (DOCS.md, "asm.js").
	static void Main()
	{
		NonGeneric();
		TypeTests();
		ObjectComparer();
		SortingObjects();
		Tuples();
		TuplesInCollections();
	}

	static void NonGeneric()
	{
		Console.WriteLine("-- IComparable");
		Show("bool", true, false, 1);
		Show("char", 'd', 'a', "a");
		Show("sbyte", (sbyte)5, (sbyte)-7, 5);
		Show("byte", (byte)200, (byte)3, 200);
		Show("short", (short)300, (short)-300, 300);
		Show("ushort", (ushort)60000, (ushort)1, 60000);
		Show("int", 7, -7, 7L);
		Show("uint", 4000000000u, 1u, 1);
		Show("long", long.MaxValue, long.MinValue, 1);
		Show("ulong", ulong.MaxValue, 1ul, 1L);
		Show("nint", (nint)5, (nint)(-5), 5);
		Show("nuint", (nuint)5, (nuint)1, 5u);
		Show("float", 1.5f, -1.5f, 1.5);
		Show("double", 1.5, -1.5, 1.5f);
		Show("double NaN", 1.0, double.NaN, "NaN");
		Show("decimal", 1.20m, 1.1m, 1.2);
		Show("string", "b", "a", 'a');
		Show("DateTime", new DateTime(2021, 1, 1), new DateTime(2020, 1, 1), 5);
		Show("DateTimeOffset", new DateTimeOffset(2021, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTime(2020, 1, 1));
		Show("TimeSpan", TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(4), 5);
		Show("Guid", new Guid("00000000-0000-0000-0000-000000000002"), new Guid("00000000-0000-0000-0000-000000000001"), "guid");
		Show("enum", Level.High, Level.Low, 2);
		Show("Version", new Version(1, 10), new Version(1, 2), "1.10");
	}

	static void TypeTests()
	{
		Console.WriteLine("-- type tests");
		object[] values = { true, 'a', (sbyte)1, (byte)1, (short)1, (ushort)1, 1, 1u, 1L, 1ul, (nint)1, (nuint)1, 1f, 1.0, 1m, "a", Level.Mid, (1, 2), new Plain(), new object() };
		Console.WriteLine(string.Join(" ", values.Select(value => value is IComparable ? "1" : "0")));
		Console.WriteLine(Order(1, 2) + " " + Order("b", "a") + " " + Order(2.5, 2.5) + " " + Order('a', 'b') + " " + Order(Level.High, Level.Mid) + " " + Order((1, 2), (1, 1)));
	}

	static void ObjectComparer()
	{
		Console.WriteLine("-- Comparer<object>");
		var objects = Comparer<object>.Default;
		Console.WriteLine(objects.Compare(1, 2) + " " + objects.Compare(2, 1) + " " + objects.Compare(2, 2) + " " + objects.Compare(null, 2) + " " + objects.Compare(2, null)
			+ " " + objects.Compare(null, null));
		Console.WriteLine(Math.Sign(objects.Compare("a", "b")) + " " + objects.Compare(1.5, 0.5) + " " + objects.Compare(false, true) + " " + objects.Compare(Level.Low, Level.High)
			+ " " + objects.Compare(5ul, 5ul) + " " + objects.Compare((1, "b"), (1, "a")));
		Console.WriteLine(Try(() => objects.Compare(1, "a")));
		Console.WriteLine(Try(() => objects.Compare("a", 1)));
		Console.WriteLine(Try(() => objects.Compare(1, 1L)));
		Console.WriteLine(Try(() => objects.Compare(new Plain(), 1)));
		Console.WriteLine(Try(() => objects.Compare(new Plain(), new Plain())));
		Console.WriteLine(Try(() => objects.Compare(new object(), new object())));

		IComparer untyped = objects;
		Console.WriteLine(untyped.Compare(3, 4) + " " + Math.Sign(untyped.Compare("d", "c")) + " " + untyped.Compare(null, "c"));
		var strings = StringComparer.Ordinal;
		Console.WriteLine(Math.Sign(strings.Compare((object)"a", "b")) + " " + strings.Compare((object)3, 4) + " " + strings.Compare((object)4.5, 3.5)
			+ " " + Try(() => strings.Compare(new Plain(), 1)));
	}

	static void SortingObjects()
	{
		Console.WriteLine("-- sorting objects");
		object[] numbers = { 5, 3, 9, -1, 4 };
		Array.Sort(numbers);
		Console.WriteLine(string.Join(" ", numbers));
		var words = new List<object> { "pear", "apple", "fig" };
		words.Sort();
		Console.WriteLine(string.Join(" ", words));
		Console.WriteLine(string.Join(" ", new object[] { 2.5, 0.5, 1.5 }.OrderBy(value => value)) + " " + new object[] { 4, 8, 6 }.Max() + " " + new object[] { 'c', 'a', 'b' }.Min());
		var comparables = new List<IComparable> { 3, 1, 2 };
		comparables.Sort();
		Console.WriteLine(string.Join(" ", comparables));
		var mixed = new List<object> { 1, "a" };
		try
		{
			mixed.Sort();
			Console.WriteLine("sorted");
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine(e.GetType().Name);
		}
	}

	static void Tuples()
	{
		Console.WriteLine("-- tuples");
		Console.WriteLine((1, 2).CompareTo((1, 3)) + " " + (2, 0).CompareTo((1, 9)) + " " + (1, 2).CompareTo((1, 2)));
		Console.WriteLine(Math.Sign((1, "b").CompareTo((1, "a"))) + " " + Math.Sign(("a", 1).CompareTo(("b", 0))) + " " + (1, (string?)null).CompareTo((1, "a")));
		Console.WriteLine(new ValueTuple<int>(5).CompareTo(new ValueTuple<int>(6)) + " " + (1, 2, 3).CompareTo((1, 2, 2)) + " " + (1, 2, 3, 4).CompareTo((1, 2, 3, 5))
			+ " " + (1.5, 'a', 2L, true).CompareTo((1.5, 'a', 2L, true)));
		Console.WriteLine((1, (2, 3)).CompareTo((1, (2, 4))) + " " + ((1, 2), 3).CompareTo(((1, 1), 9)) + " " + (Level.High, 1).CompareTo((Level.Low, 2)));

		IComparable boxed = (1, "a");
		Console.WriteLine(Math.Sign(boxed.CompareTo((1, "b"))) + " " + boxed.CompareTo(null) + " " + boxed.CompareTo((1, "a")));
		Console.WriteLine(Try(() => boxed.CompareTo((1, 2))));
		Console.WriteLine(Try(() => boxed.CompareTo("a")));
		Console.WriteLine(Try(() => ((IComparable)new ValueTuple<long>(1)).CompareTo(1L)));
		Console.WriteLine(Try(() => ((IComparable)(1, 2, 3)).CompareTo((1, 2))));
		Console.WriteLine(Try(() => ((IComparable)(1, 2, 3, "d")).CompareTo((1, 2, 3, 4))));
		Console.WriteLine(Try(() => (1, new Plain()).CompareTo((1, new Plain()))));
		Console.WriteLine(Try(() => (1, new Plain()).CompareTo((2, new Plain()))));
		Console.WriteLine(Try(() => (1, new object()).CompareTo((1, new object()))));

		object tuple = (1, "a");
		Console.WriteLine((tuple is IComparable) + " " + (tuple is IComparable<(int, string)>) + " " + (tuple is IEquatable<(int, string)>) + " " + (tuple is IComparable<(int, int)>)
			+ " " + (tuple is IEquatable<(string, int)>));
		Console.WriteLine(((IEquatable<(int, string)>)tuple).Equals((1, "a")) + " " + ((IEquatable<(int, string)>)tuple).Equals((1, "b")) + " " + (1, 2).Equals((1, 2))
			+ " " + (1, 2).Equals((object)(1, 2)) + " " + (1, 2).Equals((object)(1L, 2L)) + " " + new ValueTuple<string>("a").Equals(new ValueTuple<string>("a"))
			+ " " + new ValueTuple<string?>(null).Equals(new ValueTuple<string?>(null)) + " " + (1.0, double.NaN).Equals((1.0, double.NaN)));
		Console.WriteLine(((1, 2).GetHashCode() == (1, 2).GetHashCode()) + " " + (new ValueTuple<int>(7).GetHashCode() == new ValueTuple<int>(7).GetHashCode())
			+ " " + (("a", 1, 2.5).GetHashCode() == ("a", 1, 2.5).GetHashCode()));
	}

	static void TuplesInCollections()
	{
		Console.WriteLine("-- tuples in collections");
		var pairs = new List<(int, string)> { (2, "b"), (1, "c"), (2, "a"), (1, "b"), (0, "z") };
		pairs.Sort();
		Console.WriteLine(string.Join(" ", pairs.Select(pair => pair.Item1 + pair.Item2)));
		var triples = new[] { (1, 2, 3), (1, 1, 9), (0, 5, 5), (1, 2, 1) };
		Array.Sort(triples);
		Console.WriteLine(string.Join(" ", triples.Select(triple => "" + triple.Item1 + triple.Item2 + triple.Item3)));
		var comparer = Comparer<(int, string)>.Default;
		Console.WriteLine(Math.Sign(comparer.Compare((1, "a"), (1, "b"))) + " " + comparer.Compare((3, "a"), (2, "b")) + " " + comparer.Compare((3, "a"), (3, "a")));
		var nullable = Comparer<(int, int)?>.Default;
		Console.WriteLine(nullable.Compare(null, (1, 2)) + " " + nullable.Compare((1, 2), null) + " " + nullable.Compare((1, 2), (1, 1)) + " " + nullable.Compare(null, null));

		string[] names = { "pear", "fig", "apple", "kiwi", "plum" };
		Console.WriteLine(string.Join(" ", names.OrderBy(name => (name.Length, name))));
		Console.WriteLine(string.Join(" ", names.OrderByDescending(name => (name[0] == 'p', name.Length)).ThenBy(name => name)));
		Console.WriteLine(names.Max(name => (name.Length, name)).Item2 + " " + names.Min(name => (name.Length, name)).Item2);
		Console.WriteLine(pairs.BinarySearch((1, "c")) + " " + pairs.BinarySearch((1, "d")) + " " + pairs.IndexOf((2, "a")) + " " + pairs.Contains((2, "c")));

		var counts = new Dictionary<(int, int), string> { [(1, 2)] = "a", [(2, 1)] = "b" };
		counts[(1, 2)] += "c";
		Console.WriteLine(counts[(1, 2)] + " " + counts[(2, 1)] + " " + counts.ContainsKey((2, 2)) + " " + counts.Count);
		var seen = new HashSet<(string, int)> { ("a", 1), ("a", 1), ("b", 1) };
		Console.WriteLine(seen.Count + " " + seen.Contains(("b", 1)) + " " + seen.Contains(("b", 2)));
		Console.WriteLine(EqualityComparer<(int, string)>.Default.Equals((1, "a"), (1, "a")) + " " + EqualityComparer<(int, string)>.Default.Equals((1, "a"), (1, "b"))
			+ " " + new[] { (1, 2), (1, 2), (2, 1) }.Distinct().Count());
	}
}
