using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Comparer<T>.Default for nullable value types: null is less than every value, values compare like T.

enum Level { Low, Mid, High }

struct Version2 : IComparable<Version2>
{
	public int Major, Minor;
	public Version2(int major, int minor) { Major = major; Minor = minor; }
	public int CompareTo(Version2 other) => Major != other.Major ? Major.CompareTo(other.Major) : Minor.CompareTo(other.Minor);
	public override string ToString() => Major + "." + Minor;
}

struct OldStyle : IComparable
{
	public int Value;
	public OldStyle(int value) { Value = value; }
	public int CompareTo(object? other) => other is OldStyle old ? Value.CompareTo(old.Value) : 1;
	public override string ToString() => "old" + Value;
}

struct Plain
{
	public int Value;
}

sealed class Item
{
	public string Name = "";
	public int? Rank;
	public DateTime? When;
}

static class Program
{
	static string Show<T>(IEnumerable<T?> values) where T : struct
	{
		return string.Join(" ", values.Select(value => value.HasValue ? value.Value.ToString() : "null"));
	}

	static void Compare<T>(string name, T? x, T? y) where T : struct
	{
		var comparer = Comparer<T?>.Default;
		Console.WriteLine(name + ": " + Math.Sign(comparer.Compare(x, y)) + " " + Math.Sign(comparer.Compare(y, x)) + " " + Math.Sign(comparer.Compare(x, x))
			+ " " + Math.Sign(comparer.Compare(null, x)) + " " + Math.Sign(comparer.Compare(x, null)) + " " + comparer.Compare(null, null));
	}

	static void Main()
	{
		Console.WriteLine("-- compare");
		Compare<int>("int", 1, 2);
		Compare<long>("long", long.MinValue, long.MaxValue);
		Compare<byte>("byte", 200, 3);
		Compare<double>("double", 1.5, double.NaN);
		Compare<float>("float", -0.5f, 0.5f);
		Compare<bool>("bool", false, true);
		Compare<char>("char", 'a', 'b');
		Compare<decimal>("decimal", 1.10m, 1.2m);
		Compare<DateTime>("DateTime", new DateTime(2020, 1, 1), new DateTime(2021, 1, 1));
		Compare<TimeSpan>("TimeSpan", TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(4));
		Compare<Guid>("Guid", new Guid("00000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000002"));
		Compare<Level>("enum", Level.High, Level.Low);
		Compare<Version2>("IComparable<T>", new Version2(1, 2), new Version2(1, 10));
		Compare<OldStyle>("IComparable", new OldStyle(3), new OldStyle(2));

		var plain = Comparer<Plain?>.Default;
		Console.WriteLine("plain: " + plain.Compare(null, null) + " " + plain.Compare(null, new Plain()) + " " + plain.Compare(new Plain(), null));
		try
		{
			plain.Compare(new Plain { Value = 1 }, new Plain { Value = 2 });
			Console.WriteLine("plain: compared");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("plain: ArgumentException");
		}

		Console.WriteLine("-- sorting");
		var numbers = new List<int?> { 5, null, 3, 9, null, -1 };
		numbers.Sort();
		Console.WriteLine(Show(numbers));
		numbers.Reverse();
		numbers.Sort(Comparer<int?>.Default);
		Console.WriteLine(Show(numbers));

		double?[] doubles = { 2.5, null, -1.0, double.NaN, 0.0 };
		Array.Sort(doubles);
		Console.WriteLine(Show(doubles));

		Version2?[] versions = { new Version2(2, 0), null, new Version2(1, 5), new Version2(1, 10) };
		Array.Sort(versions);
		Console.WriteLine(Show(versions));

		Level?[] levels = { Level.High, null, Level.Low, Level.Mid };
		Array.Sort(levels);
		Console.WriteLine(Show(levels));

		var items = new List<Item>
		{
			new Item { Name = "c", Rank = 2, When = new DateTime(2022, 5, 1) },
			new Item { Name = "a", Rank = null, When = new DateTime(2021, 5, 1) },
			new Item { Name = "d", Rank = 1, When = null },
			new Item { Name = "b", Rank = 2, When = new DateTime(2020, 5, 1) },
		};
		Console.WriteLine(string.Join(" ", items.OrderBy(item => item.Rank).Select(item => item.Name)));
		Console.WriteLine(string.Join(" ", items.OrderByDescending(item => item.Rank).ThenBy(item => item.When).Select(item => item.Name)));
		Console.WriteLine(string.Join(" ", items.OrderBy(item => item.When).Select(item => item.Name)));
		Console.WriteLine(items.Max(item => item.Rank) + " " + items.Min(item => item.Rank) + " " + items.Select(item => item.When).Max()?.Year);

		Console.WriteLine("-- collections");
		var list = new List<int?> { 1, 3, 5, 7 };
		Console.WriteLine(list.BinarySearch(5) + " " + list.BinarySearch(4) + " " + list.IndexOf(7) + " " + list.Contains(null));

		Console.WriteLine("-- through IComparer");
		IComparer untyped = Comparer<int?>.Default;
		Console.WriteLine(Math.Sign(untyped.Compare(1, 2)) + " " + Math.Sign(untyped.Compare(null, 2)) + " " + Math.Sign(untyped.Compare(2, null)) + " " + untyped.Compare(null, null));
		try
		{
			untyped.Compare(1, "text");
			Console.WriteLine("compared");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}
		Console.WriteLine(ReferenceEquals(Comparer<int?>.Default, Comparer<int?>.Default));
		Console.WriteLine(Comparer<int?>.Default.GetType() == Comparer<long?>.Default.GetType());
		Console.WriteLine(Math.Sign(Comparer<int>.Default.Compare(1, 2)) + " " + Math.Sign(Comparer<string>.Default.Compare("b", "a")) + " " + Math.Sign(Comparer<Version2>.Default.Compare(new Version2(1, 0), new Version2(0, 9))));
	}
}
