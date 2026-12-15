using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

// SortedList<TKey, TValue>, ConcurrentBag<T> and the extension methods of CollectionExtensions.
internal static class Program
{
	private sealed class Descending : IComparer<int>
	{
		public int Compare(int x, int y) => y.CompareTo(x);
	}

	private static int Main()
	{
		SortedLists();
		Views();
		Bags();
		Extensions();
		return 0;
	}

	private static string Show<TKey, TValue>(SortedList<TKey, TValue> list) where TKey : notnull
	{
		return string.Join(" ", list.Select(pair => pair.Key + "=" + pair.Value)) + " (" + list.Count + ")";
	}

	private static void SortedLists()
	{
		Console.WriteLine("-- sorted lists");
		var list = new SortedList<int, string>();
		Console.WriteLine("empty: " + list.Count + ", capacity " + list.Capacity);

		list.Add(30, "thirty");
		list.Add(10, "ten");
		list.Add(20, "twenty");
		list[40] = "forty";
		list[5] = "five";
		Console.WriteLine(Show(list));

		list[20] = "TWENTY";
		Console.WriteLine("set: " + list[20] + ", index of 20: " + list.IndexOfKey(20) + ", of 25: " + list.IndexOfKey(25));
		Console.WriteLine("contains: " + list.ContainsKey(10) + " " + list.ContainsKey(11) + " " + list.ContainsValue("ten") + " " + list.ContainsValue("eleven"));
		Console.WriteLine("index of value: " + list.IndexOfValue("thirty") + " " + list.IndexOfValue("none"));
		Console.WriteLine("at 0: " + list.GetKeyAtIndex(0) + "=" + list.GetValueAtIndex(0));
		Console.WriteLine("try: " + list.TryGetValue(30, out string? thirty) + " " + thirty + ", " + list.TryGetValue(31, out string? none) + " " + (none ?? "null"));
		Console.WriteLine("try add: " + list.TryAdd(10, "again") + " " + list.TryAdd(15, "fifteen"));

		try
		{
			list.Add(10, "again");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}

		try
		{
			Console.WriteLine(list[11]);
		}
		catch (KeyNotFoundException)
		{
			Console.WriteLine("KeyNotFoundException");
		}

		Console.WriteLine("remove: " + list.Remove(10) + " " + list.Remove(11));
		list.RemoveAt(0);
		list.SetValueAtIndex(0, "FIFTEEN");
		Console.WriteLine(Show(list));

		for (int i = 0; i != 20; ++i) list[100 - i] = "n" + i;
		Console.WriteLine("grown: " + list.Count + ", first " + list.GetKeyAtIndex(0) + ", last " + list.GetKeyAtIndex(list.Count - 1) + ", capacity at least count: " + (list.Capacity >= list.Count));
		list.TrimExcess();
		Console.WriteLine("trimmed: " + (list.Capacity == list.Count));

		try
		{
			foreach (KeyValuePair<int, string> pair in list) list.Remove(pair.Key);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}

		list.Clear();
		Console.WriteLine("cleared: " + list.Count);

		var descending = new SortedList<int, string>(new Descending()) { { 1, "one" }, { 3, "three" }, { 2, "two" } };
		Console.WriteLine("descending: " + Show(descending));

		var names = new SortedList<string, int>(StringComparer.OrdinalIgnoreCase) { { "beta", 2 }, { "Alpha", 1 }, { "GAMMA", 3 } };
		Console.WriteLine("names: " + Show(names) + ", gamma " + names["gamma"]);

		var copied = new SortedList<string, int>(new Dictionary<string, int> { { "z", 26 }, { "a", 1 }, { "m", 13 } });
		Console.WriteLine("copied: " + Show(copied));

		IDictionary<string, int> dictionary = copied;
		dictionary.Add(new KeyValuePair<string, int>("b", 2));
		Console.WriteLine("as dictionary: " + dictionary.Contains(new KeyValuePair<string, int>("b", 2)) + " " + dictionary.Contains(new KeyValuePair<string, int>("b", 3))
			+ " " + dictionary.Remove(new KeyValuePair<string, int>("b", 3)) + " " + dictionary.Remove(new KeyValuePair<string, int>("b", 2)) + " " + dictionary.IsReadOnly);
		var pairs = new KeyValuePair<string, int>[4];
		dictionary.CopyTo(pairs, 1);
		Console.WriteLine("copy: " + string.Join(" ", pairs.Select(pair => (pair.Key ?? "null") + "=" + pair.Value)));
	}

	private static void Views()
	{
		Console.WriteLine("-- keys and values");
		var list = new SortedList<int, string> { { 3, "c" }, { 1, "a" }, { 2, "b" } };
		IList<int> keys = list.Keys;
		IList<string> values = list.Values;
		Console.WriteLine("keys: " + string.Join(",", keys) + " (" + keys.Count + "), values: " + string.Join(",", values) + " (" + values.Count + ")");

		// the views follow the list
		list.Add(0, "zero");
		Console.WriteLine("keys: " + string.Join(",", keys) + ", first " + keys[0] + ", values: " + string.Join(",", values) + ", last " + values[values.Count - 1]);
		Console.WriteLine("index: " + keys.IndexOf(2) + " " + keys.IndexOf(7) + " " + values.IndexOf("b") + " " + values.IndexOf("x") + ", contains: " + keys.Contains(3) + " " + values.Contains("x"));
		Console.WriteLine("read-only: " + keys.IsReadOnly + " " + values.IsReadOnly);

		var keyArray = new int[5];
		keys.CopyTo(keyArray, 1);
		Console.WriteLine("copy: " + string.Join(",", keyArray));

		try
		{
			keys.Add(9);
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("NotSupportedException");
		}

		try
		{
			values[0] = "changed";
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("NotSupportedException");
		}

		IReadOnlyDictionary<int, string> readOnly = list;
		Console.WriteLine("read-only keys: " + string.Join(",", readOnly.Keys) + ", values: " + string.Join(",", readOnly.Values));
	}

	private static void Bags()
	{
		Console.WriteLine("-- bags");
		var bag = new ConcurrentBag<int>();
		Console.WriteLine("empty: " + bag.IsEmpty + " " + bag.Count + " " + bag.TryTake(out int nothing) + " " + nothing + " " + bag.TryPeek(out _));

		for (int i = 1; i <= 5; ++i) bag.Add(i * 10);
		Console.WriteLine("count: " + bag.Count + ", empty: " + bag.IsEmpty);

		int[] items = bag.ToArray();
		Array.Sort(items);
		Console.WriteLine("items: " + string.Join(",", items) + ", sum of the enumeration: " + bag.Sum());

		Console.WriteLine("peek: " + bag.TryPeek(out int peeked) + ", in the bag: " + (Array.IndexOf(items, peeked) >= 0) + ", count " + bag.Count);

		var taken = new List<int>();
		while (bag.TryTake(out int item)) taken.Add(item);
		taken.Sort();
		Console.WriteLine("taken: " + string.Join(",", taken) + ", left: " + bag.Count);

		var filled = new ConcurrentBag<string>(new[] { "a", "b", "c" });
		var target = new string[4];
		filled.CopyTo(target, 1);
		Array.Sort(target, 1, 3);
		Console.WriteLine("filled: " + filled.Count + ", copy: " + string.Join(",", target.Select(text => text ?? "null")));
		filled.Clear();
		Console.WriteLine("cleared: " + filled.IsEmpty);

		// several threads add and take; nothing is lost and nothing is taken twice
		var shared = new ConcurrentBag<int>();
		var threads = new System.Threading.Thread[4];
		long sum = 0;
		int count = 0;
		for (int t = 0; t != threads.Length; ++t)
		{
			int first = t * 1000;
			threads[t] = new System.Threading.Thread(() =>
			{
				for (int i = 1; i <= 1000; ++i) shared.Add(first + i);
				for (int i = 0; i != 500; ++i)
				{
					if (!shared.TryTake(out int value)) continue;
					System.Threading.Interlocked.Add(ref sum, value);
					System.Threading.Interlocked.Increment(ref count);
				}
			});
		}
		foreach (System.Threading.Thread thread in threads) thread.Start();
		foreach (System.Threading.Thread thread in threads) thread.Join();
		while (shared.TryTake(out int value))
		{
			sum += value;
			++count;
		}
		Console.WriteLine("threads: " + count + " items, sum " + sum);
	}

	private static void Extensions()
	{
		Console.WriteLine("-- extensions");
		var dictionary = new Dictionary<string, int> { { "one", 1 }, { "two", 2 } };
		IReadOnlyDictionary<string, int> readOnly = dictionary;
		Console.WriteLine("value or default: " + readOnly.GetValueOrDefault("one") + " " + readOnly.GetValueOrDefault("three") + " " + readOnly.GetValueOrDefault("three", -1));

		IReadOnlyDictionary<string, string> texts = new Dictionary<string, string> { { "a", "A" } };
		Console.WriteLine("texts: " + texts.GetValueOrDefault("a") + " " + (texts.GetValueOrDefault("b") ?? "null") + " " + texts.GetValueOrDefault("b", "none"));

		IDictionary<string, int> changing = new SortedList<string, int>();
		Console.WriteLine("try add: " + changing.TryAdd("x", 1) + " " + changing.TryAdd("x", 2) + " " + changing["x"]);
		Console.WriteLine("remove: " + changing.Remove("x", out int removed) + " " + removed + " " + changing.Remove("x", out removed) + " " + removed + " " + changing.Count);

		IList<int> numbers = new List<int> { 1, 2, 3 };
		var view = numbers.AsReadOnly();
		numbers.Add(4);
		Console.WriteLine("read-only view: " + string.Join(",", view) + " (" + view.Count + ")");
	}
}
