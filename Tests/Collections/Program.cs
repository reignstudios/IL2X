using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;

// Collections: comparers, List and its storage as a span, the helpers of Array, Dictionary, HashSet, Stack, Queue, LinkedList, the
// read-only wrappers and LINQ. ExpectedOutput.txt is the output of this very program on .NET, so everything
// printed here is behavior IL2X.CoreLib.C shares with it: enumeration orders, capacities, the results of the
// unstable sort and the messages of exceptions.
//
// Arrays are never passed as IEnumerable<T>: IL2X arrays do not implement the generic interfaces yet.

internal enum Color
{
	Red,
	Green,
	Blue
}

/// <summary>A value type key with typed equality.</summary>
internal struct Point : IEquatable<Point>
{
	public static int TypedEqualsCalls;

	public int X;
	public int Y;

	public Point(int x, int y)
	{
		X = x;
		Y = y;
	}

	public bool Equals(Point other)
	{
		++TypedEqualsCalls;
		return X == other.X && Y == other.Y;
	}

	public override bool Equals(object? obj) => obj is Point other && X == other.X && Y == other.Y;
	public override int GetHashCode() => X * 31 + Y;
	public override string ToString() => "(" + X.ToString() + "," + Y.ToString() + ")";
}

/// <summary>A value type key that leaves equality to the runtime.</summary>
internal struct PlainKey
{
	public int Number;
	public byte Flag;

	public PlainKey(int number, byte flag)
	{
		Number = number;
		Flag = flag;
	}

	public override string ToString() => Number.ToString() + "/" + Flag.ToString();
}

/// <summary>A value type with a typed order.</summary>
internal struct Release : IComparable<Release>
{
	public int Major;
	public int Minor;

	public Release(int major, int minor)
	{
		Major = major;
		Minor = minor;
	}

	public int CompareTo(Release other)
	{
		if (Major != other.Major) return Major < other.Major ? -1 : 1;
		if (Minor != other.Minor) return Minor < other.Minor ? -1 : 1;
		return 0;
	}

	public override string ToString() => Major.ToString() + "." + Minor.ToString();
}

/// <summary>A class key with object equality and many hash collisions.</summary>
internal sealed class Label
{
	public readonly string Text;

	public Label(string text)
	{
		Text = text;
	}

	public override bool Equals(object? obj) => obj is Label other && other.Text == Text;
	public override int GetHashCode() => Text.Length;
	public override string ToString() => Text;
}

/// <summary>A class with a typed order that has many ties.</summary>
internal sealed class Person : IComparable<Person>
{
	public readonly string Name;
	public readonly int Age;

	public Person(string name, int age)
	{
		Name = name;
		Age = age;
	}

	public int CompareTo(Person? other) => other == null ? 1 : Age - other.Age;
	public override string ToString() => Name + ":" + Age.ToString();
}

/// <summary>A class that only has the order without generics.</summary>
internal sealed class Legacy : IComparable
{
	public readonly int Value;

	public Legacy(int value)
	{
		Value = value;
	}

	public int CompareTo(object? obj) => obj is Legacy other ? Value - other.Value : 1;
	public override string ToString() => "legacy" + Value.ToString();
}

internal sealed class Unordered
{
}

/// <summary>Numbers are equal when their last digits are.</summary>
internal sealed class LastDigitComparer : IEqualityComparer<int>
{
	public bool Equals(int x, int y) => x % 10 == y % 10;
	public int GetHashCode(int obj) => obj % 10;
}

internal sealed class FirstCharComparer : IEqualityComparer<string>
{
	public bool Equals(string? x, string? y)
	{
		if (x == null || y == null) return x == y;
		return x[0] == y[0];
	}

	public int GetHashCode(string obj) => obj[0];
}

internal sealed class DescendingComparer : IComparer<int>
{
	public int Compare(int x, int y) => x < y ? 1 : x > y ? -1 : 0;
}

internal sealed class LengthComparer : IComparer<string>
{
	public int Compare(string? x, string? y) => x!.Length - y!.Length;
}

/// <summary>A collection that reports what happens to it.</summary>
internal sealed class LetterComparer : IEqualityComparer<char>
{
	public bool Equals(char x, char y) => char.ToUpperInvariant(x) == char.ToUpperInvariant(y);
	public int GetHashCode(char obj) => char.ToUpperInvariant(obj);
}

internal sealed class WordsByFirstLetter : KeyedCollection<char, string>
{
	public WordsByFirstLetter(int threshold) : base(new LetterComparer(), threshold)
	{
	}

	public bool HasDictionary => Dictionary != null;

	protected override char GetKeyForItem(string item) => item[0];
}

internal sealed class LoggingCollection : Collection<string>
{
	protected override void InsertItem(int index, string item)
	{
		Console.WriteLine("  insert " + item + " at " + index.ToString());
		base.InsertItem(index, item);
	}

	protected override void SetItem(int index, string item)
	{
		Console.WriteLine("  set " + index.ToString() + " to " + item);
		base.SetItem(index, item);
	}

	protected override void RemoveItem(int index)
	{
		Console.WriteLine("  remove at " + index.ToString());
		base.RemoveItem(index);
	}

	protected override void ClearItems()
	{
		Console.WriteLine("  clear");
		base.ClearItems();
	}
}

internal static class Program
{
	private static uint seed = 12345;

	/// <summary>The next number of a fixed pseudo random sequence, below max.</summary>
	private static int Next(int max)
	{
		seed = seed * 1103515245 + 12345;
		return (int)((seed >> 16) % (uint)max);
	}

	private static string Text<T>(T value) => value == null ? "null" : value.ToString()!;

	private static string Seq<T>(IEnumerable<T> items)
	{
		string text = "[";
		bool first = true;
		foreach (T item in items)
		{
			if (!first) text += ", ";
			first = false;
			text += Text(item);
		}
		return text + "]";
	}

	private static string Arr<T>(T[] items)
	{
		string text = "[";
		for (int i = 0; i < items.Length; ++i)
		{
			if (i != 0) text += ", ";
			text += Text(items[i]);
		}
		return text + "]";
	}

	private static void Show<T>(string label, IEnumerable<T> items) => Console.WriteLine(label + ": " + Seq(items));

	private static void ShowArray<T>(string label, T[] items) => Console.WriteLine(label + ": " + Arr(items));

	private static void Show(string label, int value) => Console.WriteLine(label + ": " + value.ToString());

	private static void Show(string label, bool value) => Console.WriteLine(label + ": " + (value ? "true" : "false"));

	private static void Show(string label, string? value) => Console.WriteLine(label + ": " + (value ?? "null"));

	private static List<T> ListOf<T>(params T[] items)
	{
		List<T> list = new List<T>();
		for (int i = 0; i < items.Length; ++i) list.Add(items[i]);
		return list;
	}

	private static IEnumerable<int> Countdown(int from)
	{
		for (int i = from; i > 0; --i) yield return i;
	}

	private static int Sign(int value) => value < 0 ? -1 : value > 0 ? 1 : 0;

	/// <summary>A number that depends on the order of the elements.</summary>
	private static int OrderHash(Person[] people)
	{
		uint hash = 17;
		for (int i = 0; i < people.Length; ++i) hash = hash * 31 + (uint)people[i].Name.Length + (uint)people[i].Name[people[i].Name.Length - 1] + (uint)people[i].Age * 7;
		return (int)(hash & 0x7FFFFFFF);
	}

	private static Person[] People(int count, int ages)
	{
		Person[] people = new Person[count];
		for (int i = 0; i < count; ++i) people[i] = new Person("p" + i.ToString(), Next(ages));
		return people;
	}

	private static int Main()
	{
		Comparers();
		Lists();
		ListSearchAndSort();
		ListStorage();
		Arrays();
		Sorting();
		Dictionaries();
		DictionaryKeys();
		NonGenericDictionaries();
		HashSets();
		StacksAndQueues();
		LinkedLists();
		Wrappers();
		LinqBasics();
		LinqElements();
		LinqAggregates();
		LinqByKey();
		LinqSets();
		LinqOrdering();
		LinqGrouping();
		Console.WriteLine("done");
		return 0;
	}

	private static void ListStorage()
	{
		Console.WriteLine("-- the storage of a list");

		var numbers = new List<int> { 1, 2, 3, 4, 5 };
		Span<int> span = CollectionsMarshal.AsSpan(numbers);
		Show("length", span.Length);
		for (int i = 0; i < span.Length; ++i) span[i] *= 10;
		span.Slice(1, 2).Reverse();
		Show("written through the span", string.Join(" ", numbers));

		ref int first = ref span[0];
		first = 7;
		Show("through a reference", numbers[0]);

		Show("of null", CollectionsMarshal.AsSpan<string>(null).Length);
		Show("of empty", CollectionsMarshal.AsSpan(new List<string>()).IsEmpty);

		var points = new List<(float X, float Y)> { (1, 2), (3, 4) };
		foreach (ref var point in CollectionsMarshal.AsSpan(points)) point.X += point.Y;
		Show("structs in place", points[0].X + " " + points[1].X);

		CollectionsMarshal.SetCount(numbers, 2);
		Show("shrunk", string.Join(" ", numbers));
		CollectionsMarshal.SetCount(numbers, 40);
		Show("grown", numbers.Count);
		CollectionsMarshal.AsSpan(numbers).Slice(2).Fill(9);
		Show("filled", numbers[2] + numbers[39]);

		var names = new List<string> { "a", "b", "c" };
		CollectionsMarshal.SetCount(names, 1);
		CollectionsMarshal.SetCount(names, 3);
		Show("references are cleared", names[1] == null && names[2] == null);
		try
		{
			CollectionsMarshal.SetCount(names, -1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Show("negative count", "ArgumentOutOfRangeException");
		}
	}

	private static void Comparers()
	{
		Console.WriteLine("-- comparers");

		EqualityComparer<int> ints = EqualityComparer<int>.Default;
		Show("int equal", ints.Equals(3, 3));
		Show("int different", ints.Equals(3, 4));
		Show("same default", ReferenceEquals(ints, EqualityComparer<int>.Default));

		string ab = "a";
		ab += "b";
		EqualityComparer<string> strings = EqualityComparer<string>.Default;
		Show("string equal", strings.Equals("ab", ab));
		Show("string hash equal", strings.GetHashCode("ab") == strings.GetHashCode(ab));
		Show("string null null", strings.Equals(null, null));
		Show("string null", strings.Equals(ab, null));
		Show("string null hash", strings.GetHashCode(null!));

		Point.TypedEqualsCalls = 0;
		EqualityComparer<Point> points = EqualityComparer<Point>.Default;
		Show("point equal", points.Equals(new Point(1, 2), new Point(1, 2)));
		Show("point different", points.Equals(new Point(1, 2), new Point(2, 1)));
		Show("point typed calls", Point.TypedEqualsCalls);
		Show("point hash", points.GetHashCode(new Point(1, 2)));

		EqualityComparer<PlainKey> plain = EqualityComparer<PlainKey>.Default;
		Show("plain equal", plain.Equals(new PlainKey(5, 1), new PlainKey(5, 1)));
		Show("plain different", plain.Equals(new PlainKey(5, 1), new PlainKey(5, 2)));
		Show("plain hash equal", plain.GetHashCode(new PlainKey(5, 1)) == plain.GetHashCode(new PlainKey(5, 1)));

		EqualityComparer<Label> labels = EqualityComparer<Label>.Default;
		Show("label equal", labels.Equals(new Label("x"), new Label("x")));
		Show("label different", labels.Equals(new Label("x"), new Label("y")));
		Show("label null", labels.Equals(null, new Label("y")));

		EqualityComparer<Color> colors = EqualityComparer<Color>.Default;
		Show("enum equal", colors.Equals(Color.Green, Color.Green));
		Show("enum different", colors.Equals(Color.Green, Color.Blue));

		EqualityComparer<double> doubles = EqualityComparer<double>.Default;
		Show("nan equals nan", doubles.Equals(double.NaN, double.NaN));
		Show("double equal", doubles.Equals(1.5, 1.5));

		EqualityComparer<int> parity = EqualityComparer<int>.Create((x, y) => (x & 1) == (y & 1), x => x & 1);
		Show("created equal", parity.Equals(3, 7));
		Show("created different", parity.Equals(3, 8));
		Show("created hash", parity.GetHashCode(7));

		Show("int order", Comparer<int>.Default.Compare(3, 4));
		Show("int order min", Comparer<int>.Default.Compare(int.MinValue, int.MaxValue));
		Show("long order", Comparer<long>.Default.Compare(5000000000L, -5000000000L));
		Show("uint order", Comparer<uint>.Default.Compare(0xFFFFFFFF, 1));
		Show("byte order", Sign(Comparer<byte>.Default.Compare(200, 100)));
		Show("char order", Sign(Comparer<char>.Default.Compare('a', 'z')));
		Show("bool order", Sign(Comparer<bool>.Default.Compare(false, true)));
		Show("double order", Comparer<double>.Default.Compare(1.5, 0.5));
		Show("nan first", Comparer<double>.Default.Compare(double.NaN, -1.0));
		Show("nan last", Comparer<double>.Default.Compare(-1.0, double.NaN));
		Show("nan nan", Comparer<double>.Default.Compare(double.NaN, double.NaN));
		Show("string order", Sign(Comparer<string>.Default.Compare("apple", "banana")));
		Show("string null order", Sign(Comparer<string>.Default.Compare(null, "banana")));
		Show("string order null", Sign(Comparer<string>.Default.Compare("apple", null)));
		Show("release order", Comparer<Release>.Default.Compare(new Release(1, 2), new Release(1, 10)));
		Show("person order", Sign(Comparer<Person>.Default.Compare(new Person("a", 30), new Person("b", 20))));
		Show("person null", Sign(Comparer<Person>.Default.Compare(null, new Person("b", 20))));
		Show("legacy order", Sign(Comparer<Legacy>.Default.Compare(new Legacy(1), new Legacy(2))));

		try
		{
			Comparer<Unordered>.Default.Compare(new Unordered(), new Unordered());
			Console.WriteLine("unordered: no exception");
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("unordered: " + e.Message);
		}

		Comparer<string> byLength = Comparer<string>.Create((x, y) => x.Length - y.Length);
		Show("created order", byLength.Compare("ccc", "dd"));

		KeyValuePair<string, int> pair = new KeyValuePair<string, int>("one", 1);
		Console.WriteLine("pair: " + pair.ToString() + " " + pair.Key + " " + pair.Value.ToString());
		(string key, int value) = KeyValuePair.Create("two", 2);
		Console.WriteLine("deconstructed: " + key + " " + value.ToString());
	}

	private static void Lists()
	{
		Console.WriteLine("-- list");

		List<int> list = new List<int>();
		string capacities = "0";
		int capacity = 0;
		for (int i = 0; i < 40; ++i)
		{
			list.Add(i * 3);
			if (list.Capacity != capacity)
			{
				capacity = list.Capacity;
				capacities += " " + capacity.ToString();
			}
		}
		Show("capacities", capacities);
		Show("count", list.Count);
		Show("ensure", list.EnsureCapacity(100));
		Show("ensure less", list.EnsureCapacity(10));
		list.TrimExcess();
		Show("trimmed", list.Capacity);

		list = ListOf(1, 2, 3, 4, 5);
		list.Insert(0, 0);
		list.Insert(6, 6);
		list.Insert(3, 99);
		Show("insert", list);

		list.AddRange(ListOf(7, 8));
		list.AddRange(Countdown(3));
		Show("add range", list);

		list.InsertRange(2, ListOf(-1, -2));
		Show("insert range", list);
		list.InsertRange(1, Countdown(2));
		Show("insert iterator", list);

		List<int> self = ListOf(1, 2, 3);
		self.InsertRange(1, self);
		Show("insert self", self);
		self.AddRange(self);
		Show("add self", self);

		Show("remove", list.Remove(99));
		Show("remove missing", list.Remove(12345));
		list.RemoveAt(0);
		Show("removed", list);
		Show("remove all", list.RemoveAll(x => x < 0 || x > 6));
		Show("after remove all", list);
		list.RemoveRange(1, 3);
		Show("after remove range", list);

		List<int> range = ListOf(10, 11, 12, 13, 14, 15);
		Show("get range", range.GetRange(2, 3));
		Show("slice", range.Slice(4, 2));
		range.Reverse();
		Show("reverse", range);
		range.Reverse(1, 4);
		Show("reverse part", range);
		ShowArray("to array", range.ToArray());

		int[] target = new int[8];
		range.CopyTo(target);
		ShowArray("copy", target);
		range.CopyTo(target, 2);
		ShowArray("copy at", target);
		range.CopyTo(1, target, 0, 2);
		ShowArray("copy part", target);

		List<string> converted = range.ConvertAll(x => "#" + x.ToString());
		Show("convert", converted);

		List<int> fromList = new List<int>(range);
		List<int> fromIterator = new List<int>(Countdown(5));
		Show("from list", fromList);
		Show("from iterator", fromIterator);
		Show("from iterator capacity", fromIterator.Capacity);
		Show("from list capacity", fromList.Capacity);

		int sum = 0;
		range.ForEach(x => sum += x);
		Show("for each", sum);

		try
		{
			foreach (int item in range) range.Add(item);
			Console.WriteLine("modified: no exception");
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified: " + e.Message);
		}

		try
		{
			range.ForEach(x => range.Remove(x));
			Console.WriteLine("modified in ForEach: no exception");
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified in ForEach: " + e.Message);
		}

		try
		{
			Console.WriteLine(range[100]);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("index: ArgumentOutOfRangeException");
		}

		try
		{
			range.Insert(100, 1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("insert: ArgumentOutOfRangeException");
		}

		try
		{
			range.GetRange(3, 100);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("get range: ArgumentException");
		}

		IList<string> names = new List<string>();
		names.Add("b");
		names.Add("c");
		names.Insert(0, "a");
		names[2] = "z";
		Show("interface", names);
		Show("interface count", names.Count);
		Show("interface index", names.IndexOf("z"));
		Show("interface contains", names.Contains("b"));
		Show("interface read only", names.IsReadOnly);
		names.RemoveAt(1);
		Show("interface remove", names.Remove("a"));
		Show("interface after", names);

		IReadOnlyList<string> readOnly = ListOf("x", "y");
		Show("read only list", readOnly[1] + readOnly.Count.ToString());

		IList nonGeneric = new List<string>();
		Show("non generic add", nonGeneric.Add("first"));
		Show("non generic add", nonGeneric.Add("second"));
		Show("non generic contains", nonGeneric.Contains("second"));
		Show("non generic index", nonGeneric.IndexOf("second"));
		Show("non generic item", (string?)nonGeneric[0]);

		List<Point> points = ListOf(new Point(1, 1), new Point(2, 2), new Point(3, 3));
		Show("struct contains", points.Contains(new Point(2, 2)));
		Show("struct index", points.IndexOf(new Point(3, 3)));
		Show("struct remove", points.Remove(new Point(1, 1)));
		Show("structs", points);

		List<string?> withNull = ListOf<string?>("a", null, "b", null);
		Show("null index", withNull.IndexOf(null));
		Show("null last index", withNull.LastIndexOf(null));
		Show("null contains", withNull.Contains(null));
		Show("null remove", withNull.Remove(null));
		Show("nulls", withNull);

		list.Clear();
		Show("cleared", list.Count);
		Show("cleared capacity", list.Capacity > 0);
	}

	private static void ListSearchAndSort()
	{
		Console.WriteLine("-- list search and sort");

		List<int> list = ListOf(5, 3, 8, 3, 9, 1, 8, 2);
		Show("contains", list.Contains(9));
		Show("contains missing", list.Contains(7));
		Show("index of", list.IndexOf(8));
		Show("index of from", list.IndexOf(8, 3));
		Show("index of range", list.IndexOf(8, 3, 3));
		Show("last index of", list.LastIndexOf(3));
		Show("last index of from", list.LastIndexOf(3, 2));
		Show("last index of range", list.LastIndexOf(8, 5, 3));
		Show("find", list.Find(x => x > 5));
		Show("find missing", list.Find(x => x > 50));
		Show("find last", list.FindLast(x => x > 5));
		Show("find index", list.FindIndex(x => x == 3));
		Show("find index from", list.FindIndex(2, x => x == 3));
		Show("find index range", list.FindIndex(4, 2, x => x == 3));
		Show("find last index", list.FindLastIndex(x => x == 3));
		Show("find last index from", list.FindLastIndex(2, x => x == 3));
		Show("find last index range", list.FindLastIndex(7, 3, x => x == 3));
		Show("find all", list.FindAll(x => (x & 1) == 1));
		Show("exists", list.Exists(x => x == 2));
		Show("true for all", list.TrueForAll(x => x > 0));
		Show("true for all not", list.TrueForAll(x => x > 1));

		list.Sort();
		Show("sorted", list);
		Show("binary search", list.BinarySearch(8));
		Show("binary search missing", list.BinarySearch(4));
		Show("binary search above", list.BinarySearch(100));
		Show("binary search below", list.BinarySearch(-5));

		list.Sort((x, y) => y - x);
		Show("sorted by comparison", list);
		Show("binary search comparer", list.BinarySearch(5, new DescendingComparer()));

		list.Sort(1, 5, null);
		Show("sorted part", list);
		list.Sort(new DescendingComparer());
		Show("sorted by comparer", list);
		list.Sort(2, 4, new DescendingComparer());
		Show("sorted part by comparer", list);

		List<string> words = ListOf("pear", "fig", "banana", "kiwi", "apple", "date");
		words.Sort();
		Show("words", words);
		words.Sort(new LengthComparer());
		Show("words by length", words);
		Show("word search", words.BinarySearch("banana", new LengthComparer()));

		List<int> big = new List<int>();
		for (int i = 0; i < 200; ++i) big.Add(Next(1000));
		big.Sort();
		bool ordered = true;
		for (int i = 1; i < big.Count; ++i) ordered &= big[i - 1] <= big[i];
		Show("big sorted", ordered);
		Show("big first", big[0]);
		Show("big middle", big[100]);
		Show("big last", big[199]);

		ReadOnlyCollection<int> readOnly = list.AsReadOnly();
		list[0] = 1000;
		Show("as read only", readOnly);
	}

	private static void Arrays()
	{
		Console.WriteLine("-- array");

		int[] numbers = { 4, 7, 1, 9, 4, 2, 7, 5 };
		Show("index of", Array.IndexOf(numbers, 7));
		Show("index of from", Array.IndexOf(numbers, 7, 2));
		Show("index of range", Array.IndexOf(numbers, 7, 2, 3));
		Show("index of missing", Array.IndexOf(numbers, 8));
		Show("last index of", Array.LastIndexOf(numbers, 4));
		Show("last index of from", Array.LastIndexOf(numbers, 4, 3));
		Show("last index of range", Array.LastIndexOf(numbers, 7, 5, 3));
		Show("find", Array.Find(numbers, x => x > 4));
		Show("find last", Array.FindLast(numbers, x => x > 4));
		Show("find index", Array.FindIndex(numbers, x => x == 4));
		Show("find index from", Array.FindIndex(numbers, 1, x => x == 4));
		Show("find index range", Array.FindIndex(numbers, 1, 3, x => x == 4));
		Show("find last index", Array.FindLastIndex(numbers, x => x == 7));
		Show("find last index from", Array.FindLastIndex(numbers, 5, x => x == 7));
		ShowArray("find all", Array.FindAll(numbers, x => x >= 5));
		Show("exists", Array.Exists(numbers, x => x == 9));
		Show("true for all", Array.TrueForAll(numbers, x => x < 10));
		ShowArray("convert", Array.ConvertAll(numbers, x => x * 0.5));

		int total = 0;
		Array.ForEach(numbers, x => total += x);
		Show("for each", total);

		int[] copy = (int[])numbers.Clone();
		Array.Reverse(copy);
		ShowArray("reverse", copy);
		Array.Reverse(copy, 2, 4);
		ShowArray("reverse part", copy);
		Array.Reverse((Array)copy);
		ShowArray("reverse untyped", copy);
		Array.Reverse((Array)copy, 0, 3);
		ShowArray("reverse untyped part", copy);

		string[] letters = { "a", "b", "c", "d", "e" };
		Array.Reverse((Array)letters, 1, 4);
		ShowArray("reverse strings", letters);

		Array.Sort(copy);
		ShowArray("sort", copy);
		Show("binary search", Array.BinarySearch(copy, 5));
		Show("binary search missing", Array.BinarySearch(copy, 6));
		Show("binary search range", Array.BinarySearch(copy, 2, 4, 9));
		Show("binary search comparer", Array.BinarySearch(copy, 3, Comparer<int>.Default));

		copy = (int[])numbers.Clone();
		Array.Sort(copy, 2, 5);
		ShowArray("sort part", copy);
		Array.Sort(copy, new DescendingComparer());
		ShowArray("sort comparer", copy);
		Array.Sort(copy, (x, y) => (x % 4) - (y % 4));
		ShowArray("sort comparison", copy);
		Array.Sort(copy, 1, 6, new DescendingComparer());
		ShowArray("sort part comparer", copy);

		int[] keys = { 3, 1, 2, 5, 4 };
		string[] items = { "three", "one", "two", "five", "four" };
		Array.Sort(keys, items);
		ShowArray("sorted keys", keys);
		ShowArray("sorted items", items);
		Array.Sort(keys, items, new DescendingComparer());
		ShowArray("sorted items descending", items);

		int[] filled = new int[6];
		Array.Fill(filled, 7);
		ShowArray("fill", filled);
		Array.Fill(filled, 1, 2, 3);
		ShowArray("fill part", filled);

		int[] source = { 1, 2, 3, 4, 5, 6 };
		Array.Copy(source, filled, 3);
		ShowArray("copy", filled);
		Array.Copy(source, 1, source, 2, 4);
		ShowArray("copy overlapping", source);
		Array.Copy(source, 2L, filled, 0L, 2L);
		ShowArray("copy long", filled);
		Array.ConstrainedCopy(source, 0, filled, 4, 2);
		ShowArray("constrained copy", filled);
		source.CopyTo(filled, 0);
		ShowArray("copy to", filled);
		Array.Clear(filled);
		ShowArray("clear", filled);
		Array.Resize(ref filled, 3);
		Show("resize", filled.Length);
		Show("long length", (int)filled.LongLength);
		Show("rank", filled.Rank);
		Show("get length", filled.GetLength(0));
		Show("upper bound", filled.GetUpperBound(0));
		Show("empty", Array.Empty<string>().Length);

		ReadOnlyCollection<int> readOnly = Array.AsReadOnly(source);
		Show("as read only", readOnly);
		Show("as read only count", readOnly.Count);
		Show("as read only index", readOnly.IndexOf(6));

		Point[] points = { new Point(1, 2), new Point(3, 4), new Point(1, 2) };
		Show("struct index", Array.IndexOf(points, new Point(3, 4)));
		Show("struct last index", Array.LastIndexOf(points, new Point(1, 2)));
		string?[] strings = { "x", null, "y" };
		Show("null index", Array.IndexOf(strings, null));
		Show("string index", Array.IndexOf(strings, "y"));

		try
		{
			Array.Copy(source, 0, filled, 0, 10);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("copy: ArgumentException");
		}
	}

	private static void Sorting()
	{
		Console.WriteLine("-- sorting");

		// the sort is not stable: which of the elements with equal keys comes first shows the algorithm
		Person[] people = People(40, 5);
		Array.Sort(people, (x, y) => x.Age - y.Age);
		ShowArray("by comparison", people);

		people = People(40, 4);
		Array.Sort(people);
		ShowArray("by default order", people);

		people = People(17, 2);
		Array.Sort(people, Comparer<Person>.Create((x, y) => y.Age - x.Age));
		ShowArray("by comparer", people);

		List<Person> list = new List<Person>();
		Person[] more = People(33, 3);
		for (int i = 0; i < more.Length; ++i) list.Add(more[i]);
		list.Sort();
		Show("list by default order", list);
		list.Sort((x, y) => y.Age - x.Age);
		Show("list by comparison", list);

		people = People(1000, 10);
		Array.Sort(people, (x, y) => x.Age - y.Age);
		Show("thousand by comparison", OrderHash(people));
		people = People(1000, 50);
		Array.Sort(people);
		Show("thousand by default order", OrderHash(people));
		people = People(3000, 3);
		Array.Sort(people, 100, 2500, null);
		Show("part of many", OrderHash(people));

		int[] sortedKeys = new int[300];
		Person[] sortedItems = People(300, 6);
		for (int i = 0; i < sortedKeys.Length; ++i) sortedKeys[i] = sortedItems[i].Age;
		Array.Sort(sortedKeys, sortedItems);
		Show("keys and items", OrderHash(sortedItems));

		int[] ascending = new int[100];
		for (int i = 0; i < ascending.Length; ++i) ascending[i] = i;
		Array.Sort(ascending, (x, y) => (x / 10) - (y / 10));
		ShowArray("ascending in tens", ascending);

		int[] descending = new int[100];
		for (int i = 0; i < descending.Length; ++i) descending[i] = 99 - i;
		Array.Sort(descending, (x, y) => (x / 10) - (y / 10));
		ShowArray("descending in tens", descending);

		Release[] releases = { new Release(2, 1), new Release(1, 10), new Release(1, 2), new Release(3, 0), new Release(2, 0) };
		Array.Sort(releases);
		ShowArray("releases", releases);
		Show("release search", Array.BinarySearch(releases, new Release(2, 0)));

		double[] doubles = { 2.5, double.NaN, -1.0, 100.0, double.NaN, 0.25 };
		Array.Sort(doubles);
		ShowArray("doubles", doubles);

		string[] words = { "pear", "fig", "banana", "kiwi", "apple", "date", "cherry", "elderberry", "grape", "lemon", "mango", "nectarine", "orange", "papaya", "quince", "raspberry", "strawberry", "tangerine", "ugli", "vanilla" };
		Array.Sort(words);
		ShowArray("words", words);
		Array.Sort(words, new LengthComparer());
		ShowArray("words by length", words);

		long[] longs = { 5000000000L, -1, 3, -5000000000L, 0 };
		Array.Sort(longs);
		ShowArray("longs", longs);
		char[] chars = { 'q', 'a', 'z', 'm' };
		Array.Sort(chars);
		ShowArray("chars", chars);
		byte[] bytes = { 200, 3, 255, 0, 17 };
		Array.Sort(bytes);
		ShowArray("bytes", bytes);

		try
		{
			Array.Sort(new Unordered[] { new Unordered(), new Unordered() });
			Console.WriteLine("unordered: no exception");
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("unordered: " + e.Message);
		}
	}

	private static string Pairs<TKey, TValue>(Dictionary<TKey, TValue> dictionary) where TKey : notnull
	{
		string text = "{";
		bool first = true;
		foreach (KeyValuePair<TKey, TValue> pair in dictionary)
		{
			if (!first) text += ", ";
			first = false;
			text += Text(pair.Key) + "=" + Text(pair.Value);
		}
		return text + "} " + dictionary.Count.ToString();
	}

	private static void Dictionaries()
	{
		Console.WriteLine("-- dictionary");

		Dictionary<int, string> numbers = new Dictionary<int, string>();
		for (int i = 0; i < 10; ++i) numbers.Add(i * 7, "v" + i.ToString());
		Show("added", Pairs(numbers));
		Show("capacity", numbers.EnsureCapacity(0));

		Show("remove", numbers.Remove(14));
		Show("remove", numbers.Remove(49));
		Show("remove", numbers.Remove(0));
		Show("remove missing", numbers.Remove(1));
		Show("removed", Pairs(numbers));

		// freed entries are reused, the one freed last first
		numbers.Add(100, "a");
		numbers[200] = "b";
		Show("try add", numbers.TryAdd(300, "c"));
		Show("try add", numbers.TryAdd(400, "d"));
		Show("try add existing", numbers.TryAdd(7, "x"));
		Show("added again", Pairs(numbers));

		numbers[7] = "seven";
		Show("overwritten", numbers[7]);
		Show("contains key", numbers.ContainsKey(63));
		Show("contains key missing", numbers.ContainsKey(64));
		Show("contains value", numbers.ContainsValue("b"));
		Show("contains value missing", numbers.ContainsValue("q"));
		Show("try get", numbers.TryGetValue(21, out string? found));
		Show("try get value", found);
		Show("try get missing", numbers.TryGetValue(22, out found));
		Show("try get missing value", found);
		Show("remove with value", numbers.Remove(28, out string? removed));
		Show("removed value", removed);
		Show("remove missing with value", numbers.Remove(28, out removed));
		Show("removed missing value", removed);

		Show("keys", numbers.Keys);
		Show("values", numbers.Values);
		Show("keys count", numbers.Keys.Count);
		int[] keys = new int[numbers.Count + 1];
		numbers.Keys.CopyTo(keys, 1);
		ShowArray("keys copied", keys);
		string[] values = new string[numbers.Count];
		numbers.Values.CopyTo(values, 0);
		ShowArray("values copied", values);
		Show("keys contain", ((ICollection<int>)numbers.Keys).Contains(300));
		Show("values contain", ((ICollection<string>)numbers.Values).Contains("nothing"));

		try
		{
			Console.WriteLine(numbers[5]);
		}
		catch (KeyNotFoundException e)
		{
			Console.WriteLine("missing: " + e.Message);
		}

		try
		{
			numbers.Add(7, "again");
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("duplicate: " + e.Message);
		}

		try
		{
			foreach (KeyValuePair<int, string> pair in numbers) numbers.Add(pair.Key + 1000, pair.Value);
			Console.WriteLine("modified: no exception");
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified: " + e.Message);
		}
		Show("after modification", Pairs(numbers));

		// removing and overwriting do not disturb an enumeration
		foreach (KeyValuePair<int, string> pair in numbers)
		{
			if ((pair.Key & 1) == 1) numbers.Remove(pair.Key);
			else numbers[pair.Key] = pair.Value + "!";
		}
		Show("removed while enumerating", Pairs(numbers));

		Dictionary<int, string> copy = new Dictionary<int, string>(numbers);
		Show("copy", Pairs(copy));
		copy.Add(5, "five");
		copy.Add(6, "six");
		Show("copy added", Pairs(copy));
		Show("original", Pairs(numbers));

		List<KeyValuePair<int, string>> pairs = new List<KeyValuePair<int, string>>();
		pairs.Add(new KeyValuePair<int, string>(3, "c"));
		pairs.Add(new KeyValuePair<int, string>(1, "a"));
		pairs.Add(new KeyValuePair<int, string>(2, "b"));
		Dictionary<int, string> fromPairs = new Dictionary<int, string>(pairs);
		Show("from pairs", Pairs(fromPairs));

		Dictionary<int, int> squares = new Dictionary<int, int>();
		string capacities = "";
		int capacity = 0;
		for (int i = 0; i < 500; ++i)
		{
			squares.Add(i, i * i);
			int now = squares.EnsureCapacity(0);
			if (now != capacity)
			{
				capacity = now;
				capacities += " " + capacity.ToString();
			}
		}
		Show("capacities", capacities);
		long sum = 0;
		int position = 0;
		bool inOrder = true;
		foreach (KeyValuePair<int, int> pair in squares)
		{
			inOrder &= pair.Key == position++;
			sum += pair.Value;
		}
		Show("in order", inOrder);
		Show("sum", (int)sum);

		for (int i = 0; i < 500; ++i)
		{
			if (i % 5 != 0) squares.Remove(i);
		}
		Show("left", squares.Count);
		squares.TrimExcess();
		Show("trimmed", squares.EnsureCapacity(0));
		squares.Add(-1, 1);
		squares.Add(-2, 4);
		int index = 0;
		string ends = "";
		foreach (int key in squares.Keys)
		{
			if (index < 3 || index >= squares.Count - 3) ends += " " + key.ToString();
			++index;
		}
		Show("after trim", ends);
		Show("ensure", squares.EnsureCapacity(1000));
		squares.TrimExcess(200);
		Show("trimmed to", squares.EnsureCapacity(0));
		Show("still there", squares[495]);

		squares.Clear();
		Show("cleared", squares.Count);
		Show("cleared lookup", squares.ContainsKey(5));
		squares.Add(9, 81);
		squares.Add(8, 64);
		Show("after clear", Pairs(squares));

		Dictionary<int, int> sized = new Dictionary<int, int>(10);
		Show("sized", sized.EnsureCapacity(0));
		Show("sized ensure", sized.EnsureCapacity(12));
		Dictionary<int, int> empty = new Dictionary<int, int>();
		Show("empty", empty.EnsureCapacity(0));
		Show("empty lookup", empty.ContainsKey(1));
		Show("empty remove", empty.Remove(1));
		Show("empty", Pairs(empty));

		IDictionary<string, int> byInterface = new Dictionary<string, int>();
		byInterface.Add("one", 1);
		byInterface["two"] = 2;
		byInterface.Add(new KeyValuePair<string, int>("three", 3));
		Show("interface count", byInterface.Count);
		Show("interface contains", byInterface.Contains(new KeyValuePair<string, int>("two", 2)));
		Show("interface contains other value", byInterface.Contains(new KeyValuePair<string, int>("two", 3)));
		Show("interface remove other value", byInterface.Remove(new KeyValuePair<string, int>("one", 5)));
		Show("interface remove", byInterface.Remove(new KeyValuePair<string, int>("one", 1)));
		Show("interface keys", byInterface.Keys);
		Show("interface values", byInterface.Values);
		Show("interface pairs", byInterface);
		KeyValuePair<string, int>[] copied = new KeyValuePair<string, int>[2];
		byInterface.CopyTo(copied, 0);
		ShowArray("interface copied", copied);

		IReadOnlyDictionary<string, int> readOnly = (Dictionary<string, int>)byInterface;
		Show("read only", readOnly["three"]);
		Show("read only keys", readOnly.Keys);
		Show("read only try get", readOnly.TryGetValue("four", out int four));
		Show("read only value", four);
	}

	private static void DictionaryKeys()
	{
		Console.WriteLine("-- dictionary keys");

		Dictionary<string, int> counts = new Dictionary<string, int>();
		string[] words = { "the", "quick", "brown", "fox", "jumps", "over", "the", "lazy", "dog", "the", "fox" };
		foreach (string word in words)
		{
			counts.TryGetValue(word, out int count);
			counts[word] = count + 1;
		}
		Show("words", Pairs(counts));
		string built = "f";
		built += "ox";
		Show("built key", counts[built]);
		counts.Remove("quick");
		counts.Remove("the");
		counts["cat"] = 9;
		Show("words changed", Pairs(counts));

		Point.TypedEqualsCalls = 0;
		Dictionary<Point, string> points = new Dictionary<Point, string>();
		for (int i = 0; i < 20; ++i) points[new Point(i % 5, i / 5)] = "p" + i.ToString();
		points[new Point(2, 2)] = "center";
		Show("points", points.Count);
		Show("point", points[new Point(2, 2)]);
		Show("point other", points[new Point(4, 3)]);
		Show("point missing", points.ContainsKey(new Point(5, 5)));
		Show("point typed equality", Point.TypedEqualsCalls > 0);
		Show("point remove", points.Remove(new Point(0, 0)));
		Show("point keys", points.Keys);

		Dictionary<PlainKey, int> plain = new Dictionary<PlainKey, int>();
		for (int i = 0; i < 12; ++i) plain[new PlainKey(i / 2, (byte)(i % 3))] = i;
		Show("plain", Pairs(plain));
		Show("plain lookup", plain[new PlainKey(3, 0)]);
		Show("plain missing", plain.ContainsKey(new PlainKey(3, 1)));

		// all labels of a length share a hash code
		Dictionary<Label, int> labels = new Dictionary<Label, int>();
		for (int i = 0; i < 30; ++i) labels.Add(new Label("label" + (i % 10).ToString() + (i / 10 == 0 ? "" : i / 10 == 1 ? "x" : "yy")), i);
		Show("labels", labels.Count);
		Show("label", labels[new Label("label7")]);
		Show("label", labels[new Label("label3x")]);
		Show("label", labels[new Label("label9yy")]);
		Show("label remove", labels.Remove(new Label("label5")));
		Show("label remove", labels.Remove(new Label("label0")));
		Show("label removed", labels.ContainsKey(new Label("label5")));
		Show("label other", labels[new Label("label6")]);
		labels.Add(new Label("label5"), 500);
		Show("label keys", labels.Keys);

		Dictionary<Color, string> colors = new Dictionary<Color, string>();
		colors[Color.Blue] = "blue";
		colors[Color.Red] = "red";
		colors[Color.Blue] = "navy";
		Show("colors", colors.Count);
		Show("color", colors[Color.Blue]);
		Show("color missing", colors.ContainsKey(Color.Green));

		LastDigitComparer lastDigit = new LastDigitComparer();
		Dictionary<int, string> digits = new Dictionary<int, string>(lastDigit);
		digits[13] = "a";
		digits[23] = "b";
		digits[4] = "c";
		digits.TryAdd(104, "d");
		Show("digits", Pairs(digits));
		Show("digit lookup", digits[1003]);
		Show("digit comparer", ReferenceEquals(digits.Comparer, lastDigit));
		Show("default comparer", ReferenceEquals(new Dictionary<int, int>().Comparer, EqualityComparer<int>.Default));

		// a copy with another comparer hashes the keys again
		Dictionary<int, string> plainDigits = new Dictionary<int, string>(digits);
		plainDigits[24] = "x";
		Show("copy default comparer", Pairs(plainDigits));
		Dictionary<int, string> sameDigits = new Dictionary<int, string>(digits, lastDigit);
		sameDigits[33] = "y";
		Show("copy with comparer", Pairs(sameDigits));

		try
		{
			Dictionary<int, string> failed = new Dictionary<int, string>(plainDigits, lastDigit);
			Console.WriteLine("clash: no exception");
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("clash: " + e.Message);
		}

		Dictionary<string, List<int>> lists = new Dictionary<string, List<int>>(new FirstCharComparer());
		for (int i = 0; i < words.Length; ++i)
		{
			if (!lists.TryGetValue(words[i], out List<int>? positions))
			{
				positions = new List<int>();
				lists.Add(words[i], positions);
			}
			positions.Add(i);
		}
		foreach (KeyValuePair<string, List<int>> pair in lists) Show(pair.Key, pair.Value);

		try
		{
			counts.ContainsKey(null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null key: ArgumentNullException");
		}

		Dictionary<long, long> longs = new Dictionary<long, long>();
		for (long i = 0; i < 100; ++i) longs[i << 32] = i;
		Show("longs", longs.Count);
		Show("long", (int)longs[42L << 32]);
		Dictionary<char, int> chars = new Dictionary<char, int>();
		foreach (char c in "hello world") chars[c] = chars.TryGetValue(c, out int seen) ? seen + 1 : 1;
		Show("chars", Pairs(chars));
		Dictionary<double, int> doubles = new Dictionary<double, int>();
		doubles[double.NaN] = 1;
		doubles[double.NaN] = 2;
		doubles[0.5] = 3;
		Show("doubles", doubles.Count);
		Show("nan", doubles[double.NaN]);
		Dictionary<bool, string> bools = new Dictionary<bool, string>();
		bools[true] = "yes";
		bools[false] = "no";
		Show("bools", Pairs(bools));
	}

	/// <summary>Compares text keys without looking at their case.</summary>
	private sealed class IgnoreCase : IEqualityComparer
	{
		public new bool Equals(object? x, object? y) => string.Equals((string?)x, (string?)y, StringComparison.OrdinalIgnoreCase);

		public int GetHashCode(object obj) => ((string)obj).Length;
	}

	private static void NonGenericDictionaries()
	{
		Console.WriteLine("-- non generic dictionary");

		Dictionary<string, int> ages = new Dictionary<string, int>();
		ages.Add("ann", 31);
		IDictionary dictionary = ages;
		dictionary.Add("bob", 27);
		dictionary["cy"] = 45;
		dictionary["ann"] = 32;
		Show("count", dictionary.Count);
		Show("typed", Pairs(ages));
		Show("value", (int)dictionary["bob"]!);
		Show("missing is null", dictionary["dan"] == null);
		Show("a key of another type is null", dictionary[5] == null);
		Show("contains", dictionary.Contains("cy"));
		Show("contains a key of another type", dictionary.Contains(5));
		Show("fixed or read-only", dictionary.IsFixedSize || dictionary.IsReadOnly);

		string text = "";
		IDictionaryEnumerator enumerator = dictionary.GetEnumerator();
		while (enumerator.MoveNext())
		{
			DictionaryEntry entry = enumerator.Entry;
			text += (string)entry.Key + "=" + ((int)entry.Value!).ToString() + (enumerator.Current is DictionaryEntry ? " " : "? ");
			if (!ReferenceEquals(entry.Key, enumerator.Key) || (int)enumerator.Value! != (int)entry.Value) text += "! ";
		}
		Show("entries", text);

		text = "";
		foreach (object item in (IEnumerable)ages) text += item is KeyValuePair<string, int> pair ? pair.Key + " " : "? ";
		Show("the plain enumeration gives pairs", text);

		text = "";
		foreach (object key in dictionary.Keys) text += (string)key + " ";
		foreach (object value in dictionary.Values) text += ((int)value).ToString() + " ";
		Show("keys and values", text);

		dictionary.Remove("bob");
		dictionary.Remove(5);
		Show("removed", Pairs(ages));

		DictionaryEntry[] entries = new DictionaryEntry[3];
		dictionary.CopyTo(entries, 1);
		Show("copied", (entries[0].Key == null ? "-" : "?") + " " + (string)entries[1].Key + " " + ((int)entries[2].Value!).ToString());

		try
		{
			dictionary.Add(5, 1);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("a key of another type is refused");
		}

		try
		{
			dictionary.Add("eve", "old");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("a value of another type is refused");
		}

		try
		{
			dictionary.Add("ann", 1);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("a key that is there is refused");
		}

		try
		{
			dictionary.Contains(null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("no key is refused");
		}

		dictionary.Clear();
		Show("cleared", ages.Count);

		Console.WriteLine("-- hashtable");

		Hashtable table = new Hashtable();
		table.Add("one", 1);
		table["two"] = 2.5;
		table[3] = "three";
		table["one"] = 11;
		Show("count", table.Count);
		Show("values", ((int)table["one"]!).ToString() + " " + ((double)table["two"]!).ToString() + " " + (string)table[3]!);
		Show("missing is null", table["four"] == null);
		Show("contains", table.Contains("two") && table.ContainsKey(3) && !table.ContainsKey(4));
		Show("contains value", table.ContainsValue("three") && !table.ContainsValue("four"));

		try
		{
			table.Add(3, "again");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("a key that is there is refused");
		}

		table.Remove("two");
		table.Remove("nothing");

		// the order of the entries is not the same as in .NET
		List<string> keys = new List<string>();
		foreach (DictionaryEntry entry in table) keys.Add(entry.Key.ToString() + "=" + entry.Value!.ToString());
		keys.Sort(string.CompareOrdinal);
		Show("entries", keys);
		Show("keys and values", table.Keys.Count * 10 + table.Values.Count);

		Hashtable copy = (Hashtable)table.Clone();
		table.Clear();
		Show("the copy stays", copy.Count * 10 + table.Count);

		Hashtable names = new Hashtable(new IgnoreCase());
		names["Key"] = 1;
		names["KEY"] = 2;
		Show("one key in any case", names.Count * 10 + (int)names["key"]!);

		ages.Add("dan", 50);
		Hashtable fromDictionary = new Hashtable(ages);
		Show("from a dictionary", (int)fromDictionary["dan"]!);

		DictionaryEntry single = new DictionaryEntry("k", 9);
		single.Value = 10;
		Show("entry", (string)single.Key + " " + ((int)single.Value).ToString());
	}
	private static void HashSets()
	{
		Console.WriteLine("-- hash set");

		HashSet<int> set = new HashSet<int>();
		for (int i = 0; i < 10; ++i) Show("add", set.Add(i * 3 % 8));
		Show("set", set);
		Show("count", set.Count);
		Show("contains", set.Contains(6));
		Show("contains missing", set.Contains(8));
		Show("remove", set.Remove(3));
		Show("remove", set.Remove(1));
		Show("remove missing", set.Remove(100));
		set.Add(50);
		set.Add(60);
		set.Add(70);
		Show("reused", set);
		Show("remove where", set.RemoveWhere(x => x % 2 == 0));
		Show("odd", set);
		Show("try get", set.TryGetValue(5, out int actual));
		Show("try get value", actual);
		Show("try get missing", set.TryGetValue(6, out actual));

		HashSet<int> a = new HashSet<int>(ListOf(1, 2, 3, 4, 5, 3, 1));
		HashSet<int> b = new HashSet<int>(ListOf(4, 5, 6, 7));
		Show("a", a);
		Show("b", b);

		HashSet<int> union = new HashSet<int>(a);
		union.UnionWith(b);
		Show("union", union);
		union.UnionWith(Countdown(9));
		Show("union iterator", union);

		HashSet<int> intersection = new HashSet<int>(a);
		intersection.IntersectWith(b);
		Show("intersection", intersection);
		intersection = new HashSet<int>(a);
		intersection.IntersectWith(ListOf(5, 5, 1, 9));
		Show("intersection list", intersection);
		intersection.IntersectWith(new List<int>());
		Show("intersection empty", intersection);

		HashSet<int> difference = new HashSet<int>(a);
		difference.ExceptWith(b);
		Show("difference", difference);
		difference.ExceptWith(difference);
		Show("difference self", difference);

		HashSet<int> symmetric = new HashSet<int>(a);
		symmetric.SymmetricExceptWith(b);
		Show("symmetric", symmetric);
		symmetric = new HashSet<int>(a);
		symmetric.SymmetricExceptWith(ListOf(5, 9, 5, 9, 8, 1));
		Show("symmetric list", symmetric);

		HashSet<int> small = new HashSet<int>(ListOf(2, 3));
		Show("subset", small.IsSubsetOf(a));
		Show("subset list", small.IsSubsetOf(ListOf(3, 3, 2)));
		Show("subset not", a.IsSubsetOf(small));
		Show("subset self", a.IsSubsetOf(a));
		Show("proper subset", small.IsProperSubsetOf(a));
		Show("proper subset list", small.IsProperSubsetOf(ListOf(3, 2, 2)));
		Show("proper subset bigger list", small.IsProperSubsetOf(ListOf(3, 2, 1)));
		Show("proper subset self", a.IsProperSubsetOf(a));
		Show("superset", a.IsSupersetOf(small));
		Show("superset list", a.IsSupersetOf(ListOf(1, 1, 5)));
		Show("superset not", a.IsSupersetOf(b));
		Show("proper superset", a.IsProperSupersetOf(small));
		Show("proper superset list", a.IsProperSupersetOf(ListOf(5, 4, 3, 2, 1)));
		Show("proper superset self", a.IsProperSupersetOf(a));
		Show("overlaps", a.Overlaps(b));
		Show("overlaps not", small.Overlaps(b));
		Show("set equals", a.SetEquals(ListOf(5, 4, 3, 2, 1, 1)));
		Show("set equals set", a.SetEquals(new HashSet<int>(ListOf(5, 4, 3, 2, 1))));
		Show("set equals not", a.SetEquals(b));
		Show("empty subset", new HashSet<int>().IsSubsetOf(a));
		Show("empty proper superset", a.IsProperSupersetOf(new List<int>()));

		int[] copied = new int[7];
		a.CopyTo(copied);
		ShowArray("copy", copied);
		a.CopyTo(copied, 2);
		ShowArray("copy at", copied);
		a.CopyTo(copied, 0, 2);
		ShowArray("copy some", copied);

		HashSet<string> words = new HashSet<string>();
		foreach (string word in new string[] { "the", "quick", "brown", "fox", "jumps", "over", "the", "lazy", "dog" }) words.Add(word);
		Show("words", words);
		string built = "qu";
		built += "ick";
		Show("word", words.Contains(built));
		Show("word stored", words.TryGetValue(built, out string? stored) && ReferenceEquals(stored, "quick"));
		words.Remove("the");
		words.Remove("fox");
		words.Add("cat");
		Show("words changed", words);

		HashSet<string> initials = new HashSet<string>(new FirstCharComparer());
		foreach (string word in words) initials.Add(word);
		Show("initials", initials);
		Show("initials comparer", initials.Comparer is FirstCharComparer);
		Show("initial", initials.Contains("zebra"));
		Show("initial", initials.Contains("cow"));

		// sets with different comparers are compared element by element
		HashSet<string> plain = new HashSet<string>(ListOf("quiet", "brown", "java", "o", "lake", "dig", "cow"));
		Show("other comparer equals", initials.SetEquals(plain));
		Show("other comparer subset", initials.IsSubsetOf(plain));
		initials.IntersectWith(ListOf("dawn", "jam"));
		Show("other comparer intersection", initials);

		HashSet<Point> points = new HashSet<Point>();
		for (int i = 0; i < 12; ++i) points.Add(new Point(i % 4, i % 3));
		for (int i = 0; i < 12; ++i) points.Add(new Point(i % 2, i % 3));
		Show("points", points.Count);
		Show("point", points.Contains(new Point(3, 2)));
		Show("point missing", points.Contains(new Point(3, 3)));

		HashSet<Label> labels = new HashSet<Label>();
		for (int i = 0; i < 20; ++i) labels.Add(new Label("l" + (i % 12).ToString()));
		Show("labels", labels);

		HashSet<int> growing = new HashSet<int>();
		string capacities = "";
		int capacity = 0;
		for (int i = 0; i < 300; ++i)
		{
			growing.Add(i * 17);
			int now = growing.EnsureCapacity(0);
			if (now != capacity)
			{
				capacity = now;
				capacities += " " + capacity.ToString();
			}
		}
		Show("capacities", capacities);
		growing.RemoveWhere(x => x % 3 != 0);
		Show("left", growing.Count);
		growing.TrimExcess();
		Show("trimmed", growing.EnsureCapacity(0));
		growing.Add(1);
		int index = 0;
		string ends = "";
		foreach (int item in growing)
		{
			if (index < 3 || index >= growing.Count - 3) ends += " " + item.ToString();
			++index;
		}
		Show("after trim", ends);
		Show("ensure", growing.EnsureCapacity(500));

		// a copy of a set with holes
		HashSet<int> holes = new HashSet<int>(ListOf(1, 2, 3, 4, 5, 6, 7, 8));
		holes.Remove(2);
		holes.Remove(7);
		HashSet<int> copy = new HashSet<int>(holes);
		copy.Add(20);
		copy.Add(30);
		copy.Add(40);
		Show("copy of holes", copy);
		holes.Add(20);
		holes.Add(30);
		holes.Add(40);
		Show("holes", holes);

		holes.Clear();
		Show("cleared", holes.Count);
		holes.Add(3);
		Show("after clear", holes);

		try
		{
			foreach (int item in a) a.Add(item + 100);
			Console.WriteLine("modified: no exception");
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified: " + e.Message);
		}

		ISet<int> bySet = new HashSet<int>();
		Show("interface add", bySet.Add(1));
		Show("interface add again", bySet.Add(1));
		ICollection<int> byCollection = bySet;
		byCollection.Add(2);
		byCollection.Add(2);
		Show("interface count", byCollection.Count);
		Show("interface read only", byCollection.IsReadOnly);
	}

	private static void StacksAndQueues()
	{
		Console.WriteLine("-- stack");

		Stack<int> stack = new Stack<int>();
		for (int i = 1; i <= 6; ++i) stack.Push(i * i);
		Show("stack", stack);
		Show("count", stack.Count);
		Show("peek", stack.Peek());
		Show("pop", stack.Pop());
		Show("pop", stack.Pop());
		Show("contains", stack.Contains(9));
		Show("contains popped", stack.Contains(36));
		ShowArray("to array", stack.ToArray());
		int[] copied = new int[6];
		stack.CopyTo(copied, 1);
		ShowArray("copy", copied);
		Show("try pop", stack.TryPop(out int popped));
		Show("popped", popped);
		Show("try peek", stack.TryPeek(out int peeked));
		Show("peeked", peeked);
		stack.Clear();
		Show("cleared", stack.Count);
		Show("try pop empty", stack.TryPop(out popped));
		Show("try peek empty", stack.TryPeek(out peeked));

		try
		{
			stack.Pop();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("pop empty: " + e.Message);
		}

		try
		{
			stack.Peek();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("peek empty: " + e.Message);
		}

		Stack<string> fromList = new Stack<string>(ListOf("a", "b", "c"));
		Show("from list", fromList);
		Show("from list pop", fromList.Pop());
		Stack<int> fromIterator = new Stack<int>(Countdown(5));
		Show("from iterator", fromIterator);
		Show("ensure", new Stack<int>().EnsureCapacity(10));
		Show("ensure", fromIterator.EnsureCapacity(9));
		fromIterator.TrimExcess();
		Show("after trim", fromIterator);

		try
		{
			foreach (int item in fromIterator) fromIterator.Push(item);
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified: " + e.Message);
		}

		Console.WriteLine("-- queue");

		Queue<int> queue = new Queue<int>();
		for (int i = 1; i <= 5; ++i) queue.Enqueue(i * 10);
		Show("queue", queue);
		Show("count", queue.Count);
		Show("peek", queue.Peek());
		Show("dequeue", queue.Dequeue());
		Show("dequeue", queue.Dequeue());

		// the elements wrap around the end of the array
		for (int i = 6; i <= 8; ++i) queue.Enqueue(i * 10);
		Show("wrapped", queue);
		Show("contains", queue.Contains(80));
		Show("contains first", queue.Contains(30));
		Show("contains dequeued", queue.Contains(10));
		ShowArray("to array", queue.ToArray());
		copied = new int[8];
		queue.CopyTo(copied, 1);
		ShowArray("copy", copied);

		// growing unwraps them
		for (int i = 9; i <= 12; ++i) queue.Enqueue(i * 10);
		Show("grown", queue);
		Show("try dequeue", queue.TryDequeue(out int dequeued));
		Show("dequeued", dequeued);
		Show("try peek", queue.TryPeek(out peeked));
		Show("peeked", peeked);

		int sum = 0;
		while (queue.Count > 2) sum += queue.Dequeue();
		Show("sum", sum);
		queue.TrimExcess();
		queue.Enqueue(1);
		Show("after trim", queue);
		Show("ensure", queue.EnsureCapacity(20));
		queue.Clear();
		Show("cleared", queue.Count);
		Show("try dequeue empty", queue.TryDequeue(out dequeued));
		Show("try peek empty", queue.TryPeek(out peeked));
		Show("ensure empty", new Queue<int>().EnsureCapacity(3));

		try
		{
			queue.Dequeue();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("dequeue empty: " + e.Message);
		}

		try
		{
			queue.Peek();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("peek empty: " + e.Message);
		}

		Queue<string> fromWords = new Queue<string>(ListOf("x", "y", "z"));
		fromWords.Enqueue("w");
		Show("from list", fromWords);
		Show("from list dequeue", fromWords.Dequeue());
		Queue<int> fromCountdown = new Queue<int>(Countdown(6));
		fromCountdown.Enqueue(0);
		fromCountdown.Dequeue();
		fromCountdown.Enqueue(-1);
		fromCountdown.Enqueue(-2);
		Show("from iterator", fromCountdown);

		// a queue as work list
		Queue<int> work = new Queue<int>();
		work.Enqueue(1);
		string visited = "";
		while (work.Count > 0)
		{
			int node = work.Dequeue();
			visited += " " + node.ToString();
			if (node * 2 <= 20) work.Enqueue(node * 2);
			if (node * 2 + 1 <= 20) work.Enqueue(node * 2 + 1);
		}
		Show("breadth first", visited);

		try
		{
			foreach (int item in fromCountdown) fromCountdown.Enqueue(item);
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified: " + e.Message);
		}
	}

	private static void LinkedLists()
	{
		Console.WriteLine("-- linked list");

		LinkedList<int> list = new LinkedList<int>();
		list.AddLast(2);
		list.AddLast(3);
		list.AddFirst(1);
		LinkedListNode<int> four = list.AddLast(4);
		Show("list", list);
		Show("count", list.Count);
		Show("first", list.First!.Value);
		Show("last", list.Last!.Value);

		LinkedListNode<int> two = list.Find(2)!;
		list.AddAfter(two, 25);
		list.AddBefore(two, 15);
		Show("inserted", list);
		Show("next", two.Next!.Value);
		Show("previous", two.Previous!.Value);
		Show("owner", ReferenceEquals(two.List, list));
		Show("first has previous", list.First.Previous != null);
		Show("last has next", four.Next != null);

		Show("remove", list.Remove(25));
		Show("remove missing", list.Remove(99));
		list.Remove(two);
		Show("removed node owner", two.List == null);
		list.RemoveFirst();
		list.RemoveLast();
		Show("removed", list);
		Show("contains", list.Contains(3));
		Show("contains removed", list.Contains(4));

		list.AddLast(15);
		list.AddLast(3);
		Show("find", list.Find(15) == list.First);
		Show("find last", list.FindLast(15) == list.Last!.Previous);
		Show("find missing", list.Find(1000) == null);

		int[] copied = new int[6];
		list.CopyTo(copied, 1);
		ShowArray("copy", copied);

		string backwards = "";
		for (LinkedListNode<int>? node = list.Last; node != null; node = node.Previous) backwards += " " + node.Value.ToString();
		Show("backwards", backwards);

		LinkedListNode<int> moved = list.First!;
		list.RemoveFirst();
		list.AddLast(moved);
		Show("moved", list);

		try
		{
			list.AddFirst(moved);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("node in list: InvalidOperationException");
		}

		try
		{
			foreach (int item in list) list.AddLast(item);
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("modified: " + e.Message);
		}

		LinkedList<string> words = new LinkedList<string>(ListOf("a", "b", "c"));
		words.First!.Value = "z";
		Show("from list", words);
		words.Clear();
		Show("cleared", words.Count);
		Show("cleared first", words.First == null);

		try
		{
			words.RemoveFirst();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("remove empty: " + e.Message);
		}
	}

	private static void Wrappers()
	{
		Console.WriteLine("-- wrappers");

		List<string> list = ListOf("a", "b", "c");
		ReadOnlyCollection<string> readOnly = new ReadOnlyCollection<string>(list);
		Show("read only", readOnly);
		Show("count", readOnly.Count);
		Show("item", readOnly[1]);
		Show("contains", readOnly.Contains("c"));
		Show("index", readOnly.IndexOf("c"));
		list.Add("d");
		Show("follows the list", readOnly);
		string[] copied = new string[5];
		readOnly.CopyTo(copied, 1);
		ShowArray("copy", copied);
		Show("empty", ReadOnlyCollection<int>.Empty.Count);

		IList<string> asList = readOnly;
		Show("is read only", asList.IsReadOnly);

		try
		{
			asList.Add("e");
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("add: NotSupportedException");
		}

		try
		{
			asList[0] = "e";
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("set: NotSupportedException");
		}

		try
		{
			asList.Clear();
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("clear: NotSupportedException");
		}

		Collection<int> collection = new Collection<int>();
		collection.Add(3);
		collection.Add(4);
		collection.Insert(0, 2);
		collection[2] = 5;
		Show("collection", collection);
		Show("collection remove", collection.Remove(3));
		Show("collection index", collection.IndexOf(5));
		Show("collection contains", collection.Contains(2));
		collection.RemoveAt(0);
		Show("collection count", collection.Count);

		List<int> wrappedList = ListOf(1, 2);
		Collection<int> wrapping = new Collection<int>(wrappedList);
		wrapping.Add(3);
		Show("wrapped list", wrappedList);

		LoggingCollection logging = new LoggingCollection();
		Console.WriteLine("logging:");
		logging.Add("x");
		logging.Add("y");
		logging.Insert(1, "z");
		logging[0] = "w";
		logging.Remove("y");
		logging.Remove("missing");
		Show("logged", logging);
		logging.Clear();
		Show("logged count", logging.Count);

		// a dictionary that cannot be changed through the wrapper
		Dictionary<string, int> ages = new Dictionary<string, int> { ["ann"] = 31, ["bob"] = 27 };
		ReadOnlyDictionary<string, int> readOnlyAges = new ReadOnlyDictionary<string, int>(ages);
		Show("read only dictionary", readOnlyAges.Count + " " + readOnlyAges["ann"] + " " + readOnlyAges.ContainsKey("bob") + " " + readOnlyAges.ContainsKey("cid"));
		Show("read only try", readOnlyAges.TryGetValue("bob", out int age) + " " + age + " " + readOnlyAges.TryGetValue("cid", out age) + " " + age);
		ages["cid"] = 45;
		Show("follows the dictionary", readOnlyAges.Count + " " + readOnlyAges["cid"]);
		Show("read only keys", readOnlyAges.Keys.OrderBy(key => key));
		Show("read only values", readOnlyAges.Values.OrderBy(value => value));
		Show("read only pairs", readOnlyAges.OrderBy(pair => pair.Key).Select(pair => pair.Key + "=" + pair.Value));
		Show("read only keys contain", readOnlyAges.Keys.Contains("ann") + " " + readOnlyAges.Keys.Count + " " + readOnlyAges.Values.Count);
		IDictionary<string, int> asDictionary = readOnlyAges;
		IDictionary asPlainDictionary = readOnlyAges;
		IReadOnlyDictionary<string, int> asReadOnly = readOnlyAges;
		Show("read only views", asDictionary.IsReadOnly + " " + asPlainDictionary.IsReadOnly + " " + asPlainDictionary.IsFixedSize + " " + asPlainDictionary["ann"] + " " + (asPlainDictionary["zed"] ?? "null")
			+ " " + asPlainDictionary.Contains("bob") + " " + asReadOnly.Keys.Count() + " " + asDictionary.Keys.Count + " " + asPlainDictionary.Values.Count);
		Show("read only empty", ReadOnlyDictionary<int, int>.Empty.Count);
		foreach (Action change in new Action[] { () => asDictionary.Add("dee", 1), () => asDictionary["ann"] = 1, () => asDictionary.Remove("ann"), () => asDictionary.Clear(), () => asPlainDictionary.Remove("ann"), () => asDictionary.Keys.Add("x") })
		{
			try
			{
				change();
				Console.WriteLine("changed");
			}
			catch (NotSupportedException)
			{
				Console.WriteLine("read only dictionary: NotSupportedException");
			}
		}
		Show("wrapped dictionary", ages.Count);

		// items that are found by a key that is part of them, with and without the dictionary
		foreach (int threshold in new[] { 0, 2, -1 })
		{
			WordsByFirstLetter words = new WordsByFirstLetter(threshold);
			words.Add("apple");
			words.Add("Banana");
			words.Insert(0, "cherry");
			Console.WriteLine("keyed, threshold " + threshold + ": has dictionary " + words.HasDictionary);
			Show("keyed", words);
			Show("keyed by key", words['B'] + " " + words['a'] + " " + words[0]);
			Show("keyed contains", words.Contains('c') + " " + words.Contains('C') + " " + words.Contains('d') + " " + words.Contains("apple"));
			Show("keyed try", words.TryGetValue('A', out string? found) + " " + found + " " + words.TryGetValue('x', out found) + " " + (found ?? "null"));
			try
			{
				words.Add("avocado");
			}
			catch (ArgumentException)
			{
				Console.WriteLine("keyed duplicate: ArgumentException");
			}
			try
			{
				Console.WriteLine(words['x']);
			}
			catch (KeyNotFoundException)
			{
				Console.WriteLine("keyed missing: KeyNotFoundException");
			}
			words[1] = "date";
			words[0] = "Cocoa";
			Show("keyed set", words);
			Show("keyed after set", words.Contains('a') + " " + words['d'] + " " + words['c']);
			Show("keyed remove", words.Remove('b') + " " + words.Remove('b') + " " + words.Remove("date") + " " + words.Count);
			words.Add("elder");
			words.RemoveAt(0);
			Show("keyed removed", words);
			Show("keyed comparer", words.Comparer.Equals('e', 'E'));
			words.Clear();
			words.Add("again");
			Show("keyed cleared", words.Count + " " + words['A']);
		}
	}

	private static void LinqBasics()
	{
		Console.WriteLine("-- linq");

		List<int> numbers = ListOf(5, 3, 8, 1, 9, 2, 8);
		Show("select", numbers.Select(x => x * 2));
		Show("select index", numbers.Select((x, i) => x * i));
		Show("select strings", numbers.Select(x => "n" + x.ToString()));
		Show("where", numbers.Where(x => x > 4));
		Show("where index", numbers.Where((x, i) => (i & 1) == 0));
		Show("where select", numbers.Where(x => (x & 1) == 1).Select(x => x * x));
		Show("select many", numbers.Take(3).SelectMany(x => Enumerable.Repeat(x, 2)));
		Show("select many index", numbers.Take(3).SelectMany((x, i) => Enumerable.Range(x, i)));
		Show("select many result", numbers.Take(2).SelectMany(x => Enumerable.Range(0, 2), (x, y) => x * 10 + y));
		Show("take", numbers.Take(3));
		Show("take more", numbers.Take(100));
		Show("take none", numbers.Take(0));
		Show("skip", numbers.Skip(4));
		Show("skip more", numbers.Skip(100));
		Show("skip none", numbers.Skip(-1));
		Show("take last", numbers.TakeLast(2));
		Show("skip last", numbers.SkipLast(2));
		Show("take while", numbers.TakeWhile(x => x != 1));
		Show("take while index", numbers.TakeWhile((x, i) => i < 2));
		Show("skip while", numbers.SkipWhile(x => x != 1));
		Show("skip while index", numbers.SkipWhile((x, i) => i < 5));
		Show("concat", numbers.Take(2).Concat(numbers.Skip(5)));
		Show("append", numbers.Take(2).Append(100).Prepend(-100));
		Show("reverse", Enumerable.Reverse(numbers));
		Show("range", Enumerable.Range(-2, 5));
		Show("repeat", Enumerable.Repeat("ab", 3));
		Show("empty", Enumerable.Empty<int>());
		Show("zip", numbers.Zip(ListOf("a", "b", "c"), (x, y) => y + x.ToString()));
		Show("zip tuples", numbers.Zip(Countdown(3)).Select(pair => pair.First * pair.Second));
		Show("default if empty", numbers.Where(x => x > 100).DefaultIfEmpty());
		Show("default if empty value", numbers.Where(x => x > 100).DefaultIfEmpty(-1));
		Show("default if not empty", numbers.Where(x => x > 8).DefaultIfEmpty(-1));
		Show("iterator source", Countdown(5).Where(x => x != 3).Select(x => x * 10));

		ShowArray("to array", numbers.Where(x => x < 5).ToArray());
		ShowArray("to array of list", numbers.ToArray());
		ShowArray("to array empty", numbers.Where(x => x > 100).ToArray());
		List<int> asList = numbers.Select(x => x + 1).ToList();
		asList.Add(0);
		Show("to list", asList);
		Show("to hash set", numbers.ToHashSet());
		Dictionary<int, string> dictionary = numbers.Distinct().ToDictionary(x => x, x => "v" + x.ToString());
		Show("to dictionary", Pairs(dictionary));
		Dictionary<string, int> byName = numbers.Distinct().ToDictionary(x => "k" + x.ToString());
		Show("to dictionary keys", Pairs(byName));

		try
		{
			numbers.ToDictionary(x => x);
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("to dictionary duplicate: " + e.Message);
		}

		// nothing runs before the result is enumerated, and everything runs again each time
		int calls = 0;
		IEnumerable<int> query = numbers.Where(x => { ++calls; return x > 4; }).Select(x => x + 1);
		Show("calls before", calls);
		Show("query", query);
		Show("calls after", calls);
		numbers.Add(100);
		Show("query again", query);
		Show("calls after again", calls);
		Show("calls of first", calls - calls + query.First());
		numbers.RemoveAt(numbers.Count - 1);

		calls = 0;
		Show("take stops", numbers.Select(x => { ++calls; return x; }).Take(2));
		Show("take calls", calls);

		List<object> objects = new List<object>();
		objects.Add("text");
		objects.Add(42);
		objects.Add("more");
		objects.Add(new Label("label"));
		objects.Add(7);
		Show("of type string", objects.OfType<string>());
		Show("of type int", objects.OfType<int>());
		Show("of type label", objects.OfType<Label>());
		Show("cast", objects.Where(x => x is string).Cast<string>().Select(x => x.Length));

		try
		{
			Show("cast wrong", objects.Cast<string>());
		}
		catch (InvalidCastException)
		{
			Console.WriteLine("cast: InvalidCastException");
		}

		Show("query syntax", from x in numbers where x > 2 orderby x descending select x * 100);
		Show("query syntax many", from x in numbers.Take(2) from y in Enumerable.Range(1, 2) select x * y);

		try
		{
			Enumerable.Select<int, int>(null!, x => x);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null source: ArgumentNullException");
		}

		try
		{
			Enumerable.Range(0, -1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("range: ArgumentOutOfRangeException");
		}
	}

	private static void LinqElements()
	{
		Console.WriteLine("-- linq elements");

		List<int> numbers = ListOf(5, 3, 8, 1, 9, 2, 8);
		List<int> none = new List<int>();
		IEnumerable<int> lazy = numbers.Where(x => true);
		IEnumerable<int> lazyNone = numbers.Where(x => false);

		Show("first", numbers.First());
		Show("first lazy", lazy.First());
		Show("first match", numbers.First(x => x > 5));
		Show("first or default", none.FirstOrDefault());
		Show("first or default lazy", lazyNone.FirstOrDefault());
		Show("first or default value", none.FirstOrDefault(-1));
		Show("first or default match", numbers.FirstOrDefault(x => x > 50));
		Show("first or default match value", numbers.FirstOrDefault(x => x > 50, -2));
		Show("last", numbers.Last());
		Show("last lazy", lazy.Last());
		Show("last match", numbers.Last(x => x < 5));
		Show("last match lazy", lazy.Last(x => x < 5));
		Show("last or default", none.LastOrDefault());
		Show("last or default lazy", lazyNone.LastOrDefault(-3));
		Show("last or default match", numbers.LastOrDefault(x => x > 50));
		Show("single", numbers.Where(x => x == 9).Single());
		Show("single list", ListOf(4).Single());
		Show("single match", numbers.Single(x => x == 1));
		Show("single or default", none.SingleOrDefault());
		Show("single or default lazy", lazyNone.SingleOrDefault(-4));
		Show("single or default match", numbers.SingleOrDefault(x => x > 50));
		Show("element at", numbers.ElementAt(2));
		Show("element at lazy", lazy.ElementAt(6));
		Show("element at or default", numbers.ElementAtOrDefault(20));
		Show("element at or default lazy", lazy.ElementAtOrDefault(-1));
		Show("first string", ListOf("x", "y").FirstOrDefault(x => x == "z"));
		Show("last string", ListOf("x", "y").LastOrDefault());

		try
		{
			none.First();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("first: " + e.Message);
		}

		try
		{
			numbers.First(x => x > 50);
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("first match: " + e.Message);
		}

		try
		{
			lazyNone.Last();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("last: " + e.Message);
		}

		try
		{
			numbers.Single();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("single: " + e.Message);
		}

		try
		{
			lazy.SingleOrDefault();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("single or default: " + e.Message);
		}

		try
		{
			numbers.Single(x => x == 8);
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("single match: " + e.Message);
		}

		try
		{
			lazyNone.Single();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("single none: " + e.Message);
		}

		try
		{
			lazy.ElementAt(7);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("element at: ArgumentOutOfRangeException");
		}

		Show("any", numbers.Any());
		Show("any none", none.Any());
		Show("any lazy", lazyNone.Any());
		Show("any match", numbers.Any(x => x == 9));
		Show("any match none", numbers.Any(x => x == 10));
		Show("all", numbers.All(x => x > 0));
		Show("all not", numbers.All(x => x > 1));
		Show("all none", none.All(x => x > 100));
		Show("count", numbers.Count());
		Show("count lazy", lazy.Count());
		Show("count match", numbers.Count(x => x == 8));
		Show("long count", (int)lazy.LongCount());
		Show("contains", numbers.Contains(9));
		Show("contains lazy", lazy.Contains(4));
		Show("contains comparer", lazy.Contains(18, new LastDigitComparer()));
		Show("contains string", ListOf("a", "b").Select(x => x + "!").Contains("b!"));
		Show("sequence equal", numbers.SequenceEqual(lazy));
		Show("sequence equal shorter", numbers.SequenceEqual(lazy.Take(6)));
		Show("sequence equal longer", lazy.Take(6).SequenceEqual(numbers));
		Show("sequence equal different", numbers.SequenceEqual(numbers.Select(x => x == 9 ? 0 : x)));
		Show("sequence equal comparer", numbers.SequenceEqual(numbers.Select(x => x + 10), new LastDigitComparer()));
		Show("non enumerated count", numbers.TryGetNonEnumeratedCount(out int known));
		Show("known count", known);
		Show("non enumerated count lazy", lazy.TryGetNonEnumeratedCount(out known));
	}

	private static void LinqByKey()
	{
		Console.WriteLine("-- linq by key");

		List<string> words = ListOf("pear", "fig", "banana", "kiwi", "apple", "date");
		Show("longest", words.MaxBy(word => word.Length));
		Show("shortest", words.MinBy(word => word.Length));
		Show("first of equals max", words.MaxBy(word => word[word.Length - 1]));
		Show("first of equals min", words.MinBy(word => word.Length > 3));
		Show("max by comparer", words.MaxBy(word => word, Comparer<string>.Create((a, b) => string.CompareOrdinal(b, a))));
		Show("min by comparer", words.MinBy(word => word, Comparer<string>.Create((a, b) => string.CompareOrdinal(b, a))));

		// keys that are null are no candidates, unless there is nothing else
		List<string?> some = ListOf<string?>(null, "bb", null, "a", "ccc");
		Show("max skipping null keys", some.MaxBy(word => word));
		Show("min skipping null keys", some.MinBy(word => word));
		Show("only null keys", ListOf("x", "y").MaxBy(word => (string?)null));

		Show("empty of a class", new List<string>().MaxBy(word => word.Length));
		try
		{
			new List<int>().MinBy(number => number);
			Console.WriteLine("no exception");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("empty of a struct: InvalidOperationException");
		}
	}

	private static void LinqAggregates()
	{
		Console.WriteLine("-- linq aggregates");

		List<int> ints = ListOf(5, 3, 8, 1, 9, 2, 8);
		List<long> longs = ListOf(5000000000L, -3L, 8L);
		List<float> floats = ListOf(1.5f, 0.25f, -2f);
		List<double> doubles = ListOf(2.5, 0.5, -1.0, 8.0);
		List<string> words = ListOf("pear", "fig", "banana", "kiwi");

		Show("sum", ints.Sum());
		Console.WriteLine("sum long: " + longs.Sum().ToString());
		Console.WriteLine("sum float: " + floats.Sum().ToString());
		Console.WriteLine("sum double: " + doubles.Sum().ToString());
		Show("sum selector", words.Sum(x => x.Length));
		Console.WriteLine("sum long selector: " + ints.Sum(x => x * 1000000000L).ToString());
		Console.WriteLine("sum float selector: " + ints.Sum(x => x * 0.5f).ToString());
		Console.WriteLine("sum double selector: " + ints.Sum(x => x * 0.25).ToString());
		Show("sum empty", new List<int>().Sum());

		Show("min", ints.Min());
		Show("max", ints.Max());
		Console.WriteLine("min long: " + longs.Min().ToString());
		Console.WriteLine("max long: " + longs.Max().ToString());
		Console.WriteLine("min float: " + floats.Min().ToString());
		Console.WriteLine("max float: " + floats.Max().ToString());
		Console.WriteLine("min double: " + doubles.Min().ToString());
		Console.WriteLine("max double: " + doubles.Max().ToString());
		Show("min selector", words.Min(x => x.Length));
		Show("max selector", words.Max(x => x.Length));
		Console.WriteLine("max double selector: " + ints.Max(x => x / 4.0).ToString());
		Console.WriteLine("min long selector: " + ints.Min(x => -x * 1000000000L).ToString());
		Show("min string", words.Min());
		Show("max string", words.Max());
		Show("max generic selector", words.Max(x => x.Substring(1)));
		Console.WriteLine("min release: " + ListOf(new Release(2, 1), new Release(1, 7), new Release(1, 3)).Min().ToString());
		Console.WriteLine("max release: " + ListOf(new Release(2, 1), new Release(1, 7), new Release(2, 0)).Max().ToString());
		Show("max comparer", ints.Max(new DescendingComparer()));
		Show("min comparer", words.Min(new LengthComparer()));
		Show("max of nulls", ListOf<string?>(null, "b", null, "a").Max());
		Show("min of nothing", new List<string>().Min());

		List<double> withNaN = ListOf(1.0, double.NaN, -5.0);
		Show("min nan", double.IsNaN(withNaN.Min()));
		Console.WriteLine("max nan: " + withNaN.Max().ToString());
		Show("max only nan", double.IsNaN(ListOf(double.NaN, double.NaN).Max()));
		Show("min float nan", float.IsNaN(ListOf(1f, float.NaN).Min()));
		Console.WriteLine("max float nan: " + ListOf(float.NaN, 1f, 3f).Max().ToString());

		Console.WriteLine("average: " + ListOf(1, 2, 3, 4).Average().ToString());
		Console.WriteLine("average long: " + ListOf(10L, 20L, 60L).Average().ToString());
		Console.WriteLine("average float: " + floats.Average().ToString());
		Console.WriteLine("average double: " + doubles.Average().ToString());
		Console.WriteLine("average selector: " + words.Average(x => x.Length).ToString());
		Console.WriteLine("average big: " + ListOf(int.MaxValue, int.MaxValue, int.MaxValue - 3).Average().ToString());

		Show("aggregate", ints.Aggregate((x, y) => x * 2 + y));
		Show("aggregate seed", words.Aggregate("", (text, word) => text + word.Substring(0, 1)));
		Show("aggregate result", ints.Aggregate(0, (x, y) => x + y, x => "total " + x.ToString()));
		Show("aggregate seed empty", new List<int>().Aggregate(7, (x, y) => x + y));

		try
		{
			ListOf(int.MaxValue, 1).Sum();
			Console.WriteLine("sum overflow: no exception");
		}
		catch (OverflowException)
		{
			Console.WriteLine("sum overflow: OverflowException");
		}

		try
		{
			ListOf(long.MinValue, -1L).Sum();
			Console.WriteLine("sum long overflow: no exception");
		}
		catch (OverflowException)
		{
			Console.WriteLine("sum long overflow: OverflowException");
		}

		Console.WriteLine("sum to the limit: " + ListOf(long.MaxValue - 1, 1L, -5L).Sum().ToString());
		Show("sum int to the limit", ListOf(int.MinValue + 1, -1, 3).Sum());

		try
		{
			new List<int>().Min();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("min empty: " + e.Message);
		}

		try
		{
			new List<double>().Average();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("average empty: " + e.Message);
		}

		try
		{
			new List<Release>().Max();
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("max empty: " + e.Message);
		}

		try
		{
			new List<int>().Aggregate((x, y) => x + y);
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("aggregate empty: " + e.Message);
		}
	}

	private static void LinqSets()
	{
		Console.WriteLine("-- linq sets");

		List<int> first = ListOf(5, 3, 8, 3, 1, 5, 9);
		List<int> second = ListOf(9, 4, 3, 4, 7);

		Show("distinct", first.Distinct());
		Show("distinct comparer", ListOf(15, 25, 3, 13, 4).Distinct(new LastDigitComparer()));
		Show("union", first.Union(second));
		Show("union comparer", first.Union(ListOf(13, 14), new LastDigitComparer()));
		Show("intersect", first.Intersect(second));
		Show("intersect comparer", first.Intersect(ListOf(13, 19, 20), new LastDigitComparer()));
		Show("except", first.Except(second));
		Show("except comparer", first.Except(ListOf(13, 19, 20), new LastDigitComparer()));
		Show("distinct strings", ListOf("b", "a", "b", "c", "a").Distinct());
		Show("distinct points", ListOf(new Point(1, 1), new Point(2, 2), new Point(1, 1)).Distinct());
		Show("distinct lazy", first.Select(x => x % 3).Distinct());
		Show("distinct nulls", ListOf<string?>("a", null, "a", null).Distinct());
		Show("union strings", ListOf("b", "a").Union(ListOf("a", "c")).Count());
	}

	private static void LinqOrdering()
	{
		Console.WriteLine("-- linq ordering");

		List<int> numbers = ListOf(5, 3, 8, 1, 9, 2, 8);
		Show("order by", numbers.OrderBy(x => x));
		Show("order by descending", numbers.OrderByDescending(x => x));
		Show("order", numbers.Order());
		Show("order descending", numbers.OrderDescending());
		Show("order by comparer", numbers.OrderBy(x => x, new DescendingComparer()));
		Show("order by descending comparer", numbers.OrderByDescending(x => x, new DescendingComparer()));
		Show("order by key", numbers.OrderBy(x => x % 3));
		Show("order by key descending", numbers.OrderByDescending(x => x % 3));
		Show("then by", numbers.OrderBy(x => x % 3).ThenBy(x => x));
		Show("then by descending", numbers.OrderBy(x => x % 3).ThenByDescending(x => x));
		Show("then by twice", numbers.OrderBy(x => x % 2).ThenBy(x => x % 3).ThenByDescending(x => x));
		Show("descending then by", numbers.OrderByDescending(x => x % 2).ThenBy(x => x, new DescendingComparer()));

		// the order of elements with equal keys is the one of the source
		List<Person> people = new List<Person>();
		Person[] generated = People(40, 4);
		for (int i = 0; i < generated.Length; ++i) people.Add(generated[i]);
		Show("stable", people.OrderBy(x => x.Age));
		Show("stable descending", people.OrderByDescending(x => x.Age));
		Show("stable then by", people.OrderBy(x => x.Age % 2).ThenBy(x => x.Name.Length));
		Show("by name", people.Take(12).OrderBy(x => x.Name).Select(x => x.Name));
		Show("by default order", people.Take(10).OrderBy(x => x).Select(x => x.Age));

		List<string> words = ListOf("pear", "fig", "banana", "kiwi", "apple", "date");
		Show("words", words.OrderBy(x => x));
		Show("words by length", words.OrderBy(x => x.Length));
		Show("words by length then name", words.OrderBy(x => x.Length).ThenBy(x => x));
		Show("words by length descending then name", words.OrderByDescending(x => x.Length).ThenBy(x => x));
		Show("words by comparer", words.OrderBy(x => x, new LengthComparer()));
		Show("ordered first", words.OrderBy(x => x).First());
		Show("ordered last", words.OrderBy(x => x).Last());
		Show("ordered take", words.OrderBy(x => x.Length).Take(2));
		ShowArray("ordered to array", words.OrderByDescending(x => x).ToArray());
		Show("ordered count", words.OrderBy(x => x).Count());
		Show("ordered empty", new List<int>().OrderBy(x => x));
		Show("ordered doubles", ListOf(2.5, double.NaN, -1.0).OrderBy(x => x).Select(x => double.IsNaN(x) ? "nan" : x.ToString()));

		// the keys are computed once per element
		int calls = 0;
		IOrderedEnumerable<int> ordered = numbers.OrderBy(x => { ++calls; return -x; });
		Show("key calls before", calls);
		Show("ordered", ordered);
		Show("key calls", calls);
	}

	private static void LinqGrouping()
	{
		Console.WriteLine("-- linq grouping");

		List<string> words = ListOf("pear", "fig", "banana", "plum", "kiwi", "peach", "blueberry", "fennel", "kale");
		foreach (IGrouping<char, string> group in words.GroupBy(x => x[0])) Show(group.Key.ToString(), group);
		foreach (IGrouping<int, string> group in words.GroupBy(x => x.Length)) Show(group.Key.ToString() + " (" + group.Count().ToString() + ")", group);
		foreach (IGrouping<bool, int> group in words.GroupBy(x => x.Length > 4, x => x.Length)) Show(group.Key ? "long" : "short", group);
		Show("group result", words.GroupBy(x => x[0], (key, group) => key.ToString() + group.Count().ToString()));
		Show("group element result", words.GroupBy(x => x[0], x => x.Length, (key, lengths) => key.ToString() + lengths.Sum().ToString()));
		Show("group comparer", words.GroupBy(x => x, new FirstCharComparer()).Select(x => x.Key + "+" + (x.Count() - 1).ToString()));
		Show("group keys", ListOf(7, 14, 3, 24, 13).GroupBy(x => x, new LastDigitComparer()).Select(x => x.Key));
		Show("group sizes", Enumerable.Range(0, 100).GroupBy(x => x % 7).Select(x => x.Count()));
		Show("group max", Enumerable.Range(0, 100).GroupBy(x => x % 7).Select(x => x.Max()));
		Show("group null key", ListOf<string?>("a", null, "b", null).GroupBy(x => x).Select(x => (x.Key ?? "null") + x.Count().ToString()));
		Show("group empty", new List<int>().GroupBy(x => x).Count());
		Show("query syntax", from word in words group word.Length by word[0] into g where g.Count() > 1 select g.Key.ToString() + g.Max().ToString());

		ILookup<int, string> lookup = words.ToLookup(x => x.Length);
		Show("lookup count", lookup.Count);
		Show("lookup", lookup[4]);
		Show("lookup missing", lookup[100]);
		Show("lookup contains", lookup.Contains(9));
		Show("lookup contains missing", lookup.Contains(8));
		foreach (IGrouping<int, string> group in lookup) Show("lookup " + group.Key.ToString(), group);
		ILookup<char, int> lengths = words.ToLookup(x => x[0], x => x.Length);
		Show("lookup elements", lengths['p']);

		// many keys make the table grow
		ILookup<int, int> many = Enumerable.Range(0, 1000).ToLookup(x => x % 250);
		Show("many groups", many.Count);
		Show("many group", many[249]);
		Show("many in order", many.Select(x => x.Key).SequenceEqual(Enumerable.Range(0, 250)));
	}
}
