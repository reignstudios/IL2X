using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;

// ImmutableArray<T>, its builder and the methods that make one.
internal static class Program
{
	private struct Tag : IEquatable<Tag>
	{
		public uint Value;

		public Tag(uint value) => Value = value;

		public bool Equals(Tag other) => Value == other.Value;
		public override bool Equals(object? obj) => obj is Tag other && Equals(other);
		public override int GetHashCode() => (int)Value;
		public override string ToString() => "#" + Value;
	}

	private static string Show<T>(ImmutableArray<T> array)
	{
		if (array.IsDefault) return "default";
		var parts = new List<string>();
		foreach (T item in array) parts.Add(item?.ToString() ?? "null");
		return "[" + string.Join(",", parts) + "]";
	}

	private static int Main()
	{
		Creating();
		Reading();
		Changing();
		Builders();
		Interfaces();
		return 0;
	}

	private static void Creating()
	{
		Console.WriteLine("-- creating");
		ImmutableArray<int> none = default;
		Console.WriteLine("default: " + none.IsDefault + " " + none.IsDefaultOrEmpty);
		Console.WriteLine("empty: " + ImmutableArray<int>.Empty.IsDefault + " " + ImmutableArray<int>.Empty.IsEmpty + " " + ImmutableArray<int>.Empty.IsDefaultOrEmpty + " " + ImmutableArray<int>.Empty.Length);
		Console.WriteLine("create: " + Show(ImmutableArray.Create<int>()) + " " + Show(ImmutableArray.Create(1)) + " " + Show(ImmutableArray.Create(1, 2)) + " " + Show(ImmutableArray.Create(1, 2, 3))
			+ " " + Show(ImmutableArray.Create(1, 2, 3, 4)) + " " + Show(ImmutableArray.Create(1, 2, 3, 4, 5)));

		int[] source = { 7, 8, 9 };
		ImmutableArray<int> copy = ImmutableArray.Create(source);
		source[0] = 70;
		Console.WriteLine("a copy: " + Show(copy) + ", part: " + Show(ImmutableArray.Create(source, 1, 2)) + ", of a span: " + Show(ImmutableArray.Create(new ReadOnlySpan<int>(source, 0, 2))));
		Console.WriteLine("null array: " + Show(ImmutableArray.Create((int[]?)null)));
		Console.WriteLine("range: " + Show(ImmutableArray.CreateRange(Enumerable.Range(1, 4))) + " " + Show(new List<string> { "a", "b" }.ToImmutableArray()) + " " + Show(Enumerable.Empty<string>().ToImmutableArray()));
		Console.WriteLine("empty is shared: " + (ImmutableArray.Create<string>() == ImmutableArray<string>.Empty) + " " + (Enumerable.Empty<string>().ToImmutableArray() == ImmutableArray<string>.Empty));

		ImmutableArray<int> wrapped = ImmutableCollectionsMarshal.AsImmutableArray(source);
		Console.WriteLine("wrapped: " + Show(wrapped) + ", same array: " + ReferenceEquals(ImmutableCollectionsMarshal.AsArray(wrapped), source));
	}

	private static void Reading()
	{
		Console.WriteLine("-- reading");
		ImmutableArray<string> names = ImmutableArray.Create("one", "two", "three", "two");
		Console.WriteLine("length " + names.Length + ", [2] " + names[2] + ", ref " + names.ItemRef(1));
		Console.WriteLine("index of: " + names.IndexOf("two") + " " + names.IndexOf("two", 2) + " " + names.IndexOf("TWO") + " " + names.IndexOf("TWO", 0, 4, StringComparer.OrdinalIgnoreCase) + ", last: " + names.LastIndexOf("two"));
		Console.WriteLine("contains: " + names.Contains("three") + " " + names.Contains("four"));

		ReadOnlySpan<string> span = names.AsSpan();
		Console.WriteLine("span: " + span.Length + " " + span[3] + ", part: " + names.AsSpan(1, 2)[1] + ", memory: " + names.AsMemory().Length);

		var target = new string[5];
		names.CopyTo(target, 1);
		Console.WriteLine("copy: " + string.Join(",", target.Select(text => text ?? "null")));

		ImmutableArray<Tag> tags = ImmutableArray.Create(new Tag(3), new Tag(1), new Tag(2));
		Console.WriteLine("tags: " + Show(tags) + " " + tags.Contains(new Tag(1)) + " " + tags.Contains(new Tag(9)) + " " + tags.IndexOf(new Tag(2)));

		ImmutableArray<int> sorted = ImmutableArray.Create(1, 3, 5, 7);
		Console.WriteLine("search: " + sorted.BinarySearch(5) + " " + sorted.BinarySearch(4));

		ImmutableArray<string> same = names;
		Console.WriteLine("equal: " + (same == names) + " " + same.Equals(names) + " " + (names == ImmutableArray.Create("one", "two", "three", "two")) + " " + (names != same));

		ImmutableArray<int> none = default;
		try
		{
			Console.WriteLine(none.Length);
		}
		catch (NullReferenceException)
		{
			Console.WriteLine("NullReferenceException");
		}
	}

	private static void Changing()
	{
		Console.WriteLine("-- changing");
		ImmutableArray<int> start = ImmutableArray.Create(1, 2, 3);
		Console.WriteLine("add: " + Show(start.Add(4)) + ", range: " + Show(start.AddRange(new[] { 4, 5 })) + " " + Show(start.AddRange(ImmutableArray.Create(6))) + " " + Show(start.AddRange(new List<int> { 7, 8 })));
		Console.WriteLine("insert: " + Show(start.Insert(0, 0)) + " " + Show(start.Insert(3, 4)) + ", set: " + Show(start.SetItem(1, 20)));
		Console.WriteLine("remove: " + Show(start.Remove(2)) + " " + Show(start.Remove(9)) + " " + Show(start.RemoveAt(0)) + " " + Show(start.RemoveRange(1, 2)) + " " + Show(start.RemoveAll(value => value % 2 == 1)));
		Console.WriteLine("slice: " + Show(start.Slice(1, 2)) + ", sorted: " + Show(ImmutableArray.Create(3, 1, 2).Sort()) + " " + Show(ImmutableArray.Create(3, 1, 2).Sort((a, b) => b.CompareTo(a))));
		Console.WriteLine("clear: " + Show(start.Clear()) + ", unchanged: " + Show(start));
		Console.WriteLine("nothing to do gives the same array: " + (start.Remove(9) == start) + " " + (start.AddRange(new int[0]) == start) + " " + (start.RemoveRange(1, 0) == start));

		try
		{
			start.Insert(5, 1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
	}

	private static void Builders()
	{
		Console.WriteLine("-- builders");
		ImmutableArray<Tag>.Builder builder = ImmutableArray.CreateBuilder<Tag>(3);
		Console.WriteLine("capacity " + builder.Capacity + ", count " + builder.Count);
		builder.Add(new Tag(1));
		builder.Add(new Tag(2));
		builder.Add(new Tag(3));
		ImmutableArray<Tag> moved = builder.MoveToImmutable();
		Console.WriteLine("moved: " + Show(moved) + ", builder: " + builder.Count + " " + builder.Capacity);

		ImmutableArray<int>.Builder numbers = ImmutableArray.CreateBuilder<int>();
		for (int i = 0; i != 20; ++i) numbers.Add(i);
		numbers.AddRange(new[] { 100, 101 });
		numbers.AddRange(ImmutableArray.Create(102, 103));
		numbers.Insert(0, -1);
		numbers.RemoveAt(1);
		Console.WriteLine("count " + numbers.Count + ", [0] " + numbers[0] + ", last " + numbers[numbers.Count - 1] + ", contains 19: " + numbers.Contains(19) + ", index of 100: " + numbers.IndexOf(100) + ", removed: " + numbers.Remove(5) + " " + numbers.Remove(5));
		numbers[0] = 0;
		numbers.Reverse();
		Console.WriteLine("reversed: " + numbers[0] + " ... " + numbers[numbers.Count - 1]);
		numbers.Sort();
		Console.WriteLine("sorted: " + string.Join(",", numbers.Take(5)) + " ... sum " + numbers.Sum());
		numbers.Sort((a, b) => b.CompareTo(a));
		Console.WriteLine("sorted by a comparison: " + string.Join(",", numbers.Take(3)));
		numbers.Sort(1, 3, Comparer<int>.Default);
		Console.WriteLine("a part sorted: " + string.Join(",", numbers.Take(5)));
		numbers.Sort();

		ImmutableArray<int> first = numbers.ToImmutable();
		numbers.Add(1000);
		Console.WriteLine("immutable: " + first.Length + ", builder: " + numbers.Count + ", via the extension: " + numbers.ToImmutableArray().Length);
		numbers.Count = 3;
		Console.WriteLine("shortened: " + string.Join(",", numbers) + ", drained: " + Show(numbers.DrainToImmutable()) + ", left: " + numbers.Count);

		try
		{
			ImmutableArray<int>.Builder partly = ImmutableArray.CreateBuilder<int>(4);
			partly.Add(1);
			partly.MoveToImmutable();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}

		ImmutableArray<string>.Builder fromArray = ImmutableArray.Create("x", "y").ToBuilder();
		fromArray.Add("z");
		Console.WriteLine("from an array: " + string.Join(",", fromArray) + ", empty: " + (ImmutableArray.CreateBuilder<string>().ToImmutable() == ImmutableArray<string>.Empty));
	}

	private static void Interfaces()
	{
		Console.WriteLine("-- interfaces");
		ImmutableArray<int> array = ImmutableArray.Create(4, 5, 6);
		IReadOnlyList<int> readOnly = array;
		IList<int> list = array;
		IEnumerable<int> sequence = array;
		Console.WriteLine("read-only list: " + readOnly.Count + " " + readOnly[1] + ", list: " + list.Count + " " + list[2] + " " + list.IsReadOnly + " " + list.IndexOf(5) + " " + list.Contains(7));
		Console.WriteLine("linq: " + sequence.Sum() + " " + string.Join(",", sequence.Where(value => value != 5)) + " " + array.Select(value => value * 2).Last());

		try
		{
			list.Add(7);
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("NotSupportedException");
		}

		try
		{
			IEnumerable<int> none = default(ImmutableArray<int>);
			foreach (int value in none) Console.WriteLine(value);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
	}
}
