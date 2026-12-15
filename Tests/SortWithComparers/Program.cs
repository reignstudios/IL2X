using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

// Sorting and searching where the element type or the comparer is not the usual generic one: Array.Sort of
// an array of unknown type with a comparer that is not generic, spans with a comparer, and the selectors of
// Min and Max that may give null.
internal static class Program
{
	private sealed class Definition
	{
		public string Name = "";
		public double Size;

		public override string ToString() => Name + ":" + Size;
	}

	private sealed class BySize : IComparer
	{
		public int Compare(object? x, object? y) => ((Definition)x!).Size.CompareTo(((Definition)y!).Size);
	}

	private sealed class Backwards : IComparer
	{
		public int Compare(object? x, object? y) => Comparer<int>.Default.Compare((int)y!, (int)x!);
	}

	private struct ByLength : IComparer<string>
	{
		public int Compare(string? x, string? y) => x!.Length != y!.Length ? x.Length.CompareTo(y.Length) : string.CompareOrdinal(x, y);
	}

	private sealed class Descending : IComparer<int>
	{
		public int Compare(int x, int y) => y.CompareTo(x);
	}

	private sealed class Screen
	{
		public int? Frequency;
		public double? Scale;
	}

	private static int Main()
	{
		Console.WriteLine("-- arrays of an unknown type");
		Definition[] definitions =
		{
			new Definition { Name = "c", Size = 30 }, new Definition { Name = "a", Size = 10 }, new Definition { Name = "d", Size = 40 }, new Definition { Name = "b", Size = 20 }
		};
		Array.Sort(definitions, 0, definitions.Length, new BySize());
		Console.WriteLine(string.Join(" ", (object[])definitions));

		Array untyped = new[] { 5, 3, 9, 1, 7, 2 };
		Array.Sort(untyped, 1, 4, new Backwards());
		Console.WriteLine(string.Join(",", (int[])untyped));
		Array.Sort(untyped, new Backwards());
		Console.WriteLine(string.Join(",", (int[])untyped));
		Array.Sort(untyped);
		Console.WriteLine(string.Join(",", (int[])untyped));

		Array texts = new[] { "pear", null, "apple", "fig" };
		Array.Sort(texts, (IComparer?)null);
		Console.WriteLine(string.Join(",", ((string?[])texts).Select(text => text ?? "null")));

		Array doubles = new[] { 2.5, -1.0, 0.0 };
		Array.Sort(doubles, 0, 3);
		Console.WriteLine(string.Join(",", ((double[])doubles).Select(value => value.ToString("F1"))));

		try
		{
			Array.Sort(new int[2, 2]);
		}
		catch (RankException)
		{
			Console.WriteLine("RankException");
		}

		try
		{
			Array.Sort(untyped, 4, 3, null);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}

		Console.WriteLine("-- spans with a comparer");
		Span<string> words = new[] { "ccc", "a", "bb", "aaa", "b" };
		words.Sort(new ByLength());
		Console.WriteLine(string.Join(",", words.ToArray()));

		Span<int> numbers = new[] { 4, 8, 1, 9, 3, 7, 2, 6, 5, 0, 15, 12, 18, 11, 14, 17, 10, 13, 16, 19 };
		numbers.Sort(new Descending());
		Console.WriteLine(string.Join(",", numbers.ToArray()));
		numbers.Sort((IComparer<int>?)null);
		Console.WriteLine(string.Join(",", numbers.ToArray()));

		ReadOnlySpan<int> sorted = numbers;
		Console.WriteLine("search: " + sorted.BinarySearch(7, Comparer<int>.Default) + " " + sorted.BinarySearch(25, Comparer<int>.Default) + " " + sorted.BinarySearch(-1, Comparer<int>.Default));
		numbers.Sort(new Descending());
		Console.WriteLine("search descending: " + numbers.BinarySearch(7, new Descending()) + " " + numbers.BinarySearch(25, new Descending()));
		Console.WriteLine("search words: " + ((ReadOnlySpan<string>)words).BinarySearch("bb", new ByLength()) + " " + ((ReadOnlySpan<string>)words).BinarySearch("zz", new ByLength()));

		Console.WriteLine("-- selectors that may give null");
		var screens = new List<Screen> { new Screen { Frequency = 60, Scale = 1.5 }, new Screen(), new Screen { Frequency = 144, Scale = 1.0 } };
		Console.WriteLine("max: " + screens.Max(screen => screen.Frequency) + " " + screens.Max(screen => screen.Scale) + ", min: " + screens.Min(screen => screen.Frequency) + " " + screens.Min(screen => screen.Scale));

		var unknown = new List<Screen> { new Screen(), new Screen() };
		Console.WriteLine("all null: " + (unknown.Max(screen => screen.Frequency) == null) + " " + (unknown.Min(screen => screen.Scale) == null) + ", empty: " + (new List<Screen>().Max(screen => screen.Frequency) == null));
		Console.WriteLine("long and float: " + screens.Max(screen => (long?)screen.Frequency) + " " + screens.Min(screen => (float?)screen.Scale));

		Console.WriteLine("-- references into a dictionary");
		var counts = new Dictionary<string, int> { { "a", 1 }, { "b", 2 } };
		ref int b = ref CollectionsMarshal.GetValueRefOrNullRef(counts, "b");
		b += 40;
		ref int missing = ref CollectionsMarshal.GetValueRefOrNullRef(counts, "c");
		Console.WriteLine("b: " + counts["b"] + ", null ref: " + System.Runtime.CompilerServices.Unsafe.IsNullRef(ref missing) + " " + System.Runtime.CompilerServices.Unsafe.IsNullRef(ref b) + ", count " + counts.Count);
		return 0;
	}
}
