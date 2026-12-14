using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

// ConcurrentDictionary, used from one thread: what each member does. Threads sharing one are in the Threading test.

internal static class Program
{
	private static string Text<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> pairs) where TKey : notnull =>
		"[" + string.Join(", ", pairs.OrderBy(pair => pair.Key).Select(pair => pair.Key + "=" + pair.Value)) + "]";

	private static void Main()
	{
		Basics();
		Factories();
		Conditional();
		Views();
		Interfaces();
		Errors();
	}

	private static void Basics()
	{
		Console.WriteLine("-- basics");
		var map = new ConcurrentDictionary<string, int>();
		Console.WriteLine(map.IsEmpty + " " + map.Count);
		Console.WriteLine(map.TryAdd("one", 1) + " " + map.TryAdd("two", 2) + " " + map.TryAdd("one", 100));
		map["three"] = 3;
		map["two"] = 22;
		Console.WriteLine(map["two"] + " " + map.Count + " " + map.IsEmpty);
		Console.WriteLine(map.ContainsKey("three") + " " + map.ContainsKey("four"));
		Console.WriteLine(map.TryGetValue("one", out int one) + " " + one + " " + map.TryGetValue("none", out int none) + " " + none);
		Console.WriteLine(map.TryRemove("one", out int removed) + " " + removed + " " + map.TryRemove("one", out removed) + " " + removed);
		Console.WriteLine(Text(map));
		map.Clear();
		Console.WriteLine(map.Count);

		var ignoringCase = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		ignoringCase["Key"] = 1;
		Console.WriteLine(ignoringCase.ContainsKey("KEY") + " " + ReferenceEquals(ignoringCase.Comparer, StringComparer.OrdinalIgnoreCase));

		var copied = new ConcurrentDictionary<int, string>(new[] { new KeyValuePair<int, string>(2, "b"), new KeyValuePair<int, string>(1, "a") });
		Console.WriteLine(Text(copied));
		Console.WriteLine(Text(new ConcurrentDictionary<string, int>(new Dictionary<string, int> { ["A"] = 1 }, StringComparer.OrdinalIgnoreCase)) + " " + new ConcurrentDictionary<int, int>(4, 100).Count);
	}

	private static void Factories()
	{
		Console.WriteLine("-- factories");
		var map = new ConcurrentDictionary<int, List<string>>();
		int made = 0;

		List<string> first = map.GetOrAdd(1, key => { ++made; return new List<string> { "made for " + key }; });
		List<string> again = map.GetOrAdd(1, key => { ++made; return new List<string>(); });
		Console.WriteLine(ReferenceEquals(first, again) + " " + made + " " + first[0]);
		Console.WriteLine(map.GetOrAdd(2, new List<string> { "given" })[0] + " " + map.GetOrAdd(2, new List<string>())[0]);
		Console.WriteLine(map.GetOrAdd(3, (key, prefix) => new List<string> { prefix + key }, "with argument ")[0]);

		var counts = new ConcurrentDictionary<string, int>();
		Console.WriteLine(counts.AddOrUpdate("a", 1, (key, old) => old + 1));
		Console.WriteLine(counts.AddOrUpdate("a", 1, (key, old) => old + 1));
		Console.WriteLine(counts.AddOrUpdate("b", key => key.Length * 10, (key, old) => old + 5));
		Console.WriteLine(counts.AddOrUpdate("b", key => key.Length * 10, (key, old) => old + 5));
		Console.WriteLine(counts.AddOrUpdate("c", (key, step) => step, (key, old, step) => old + step, 7));
		Console.WriteLine(counts.AddOrUpdate("c", (key, step) => step, (key, old, step) => old + step, 7));
		Console.WriteLine(Text(counts));

		// the list of a key is added once and then extended, as code that keeps lists per key does
		var lists = new ConcurrentDictionary<int, List<string>>();
		for (int i = 0; i < 5; ++i)
		{
			string item = "item" + i;
			lists.AddOrUpdate(i % 2, key => new List<string> { item }, (key, list) => { list.Add(item); return list; });
		}

		Console.WriteLine(string.Join(",", lists[0]) + " | " + string.Join(",", lists[1]));
	}

	private static void Conditional()
	{
		Console.WriteLine("-- conditional");
		var map = new ConcurrentDictionary<string, string>();
		map["k"] = "v1";
		Console.WriteLine(map.TryUpdate("k", "v2", "v1") + " " + map["k"]);
		Console.WriteLine(map.TryUpdate("k", "v3", "v1") + " " + map["k"]);
		Console.WriteLine(map.TryUpdate("missing", "v", "v") + " " + map.Count);
		Console.WriteLine(map.TryRemove(new KeyValuePair<string, string>("k", "v1")) + " " + map.Count);
		Console.WriteLine(map.TryRemove(new KeyValuePair<string, string>("k", "v2")) + " " + map.Count);
	}

	private static void Views()
	{
		Console.WriteLine("-- views");
		var map = new ConcurrentDictionary<int, string>();
		for (int i = 5; i > 0; --i) map[i] = "v" + i;

		ICollection<int> keys = map.Keys;
		ICollection<string> values = map.Values;
		map[6] = "v6";
		Console.WriteLine(keys.Count + " " + string.Join(",", keys.OrderBy(key => key)) + " " + keys.IsReadOnly);
		Console.WriteLine(values.Count + " " + string.Join(",", values.OrderBy(value => value)));
		Console.WriteLine(map.Keys.Count + " " + map.ToArray().Length);

		// changing the dictionary while it is enumerated is allowed
		int seen = 0;
		foreach (KeyValuePair<int, string> pair in map)
		{
			++seen;
			map.TryRemove(pair.Key, out _);
		}

		Console.WriteLine(seen + " " + map.Count);
	}

	private static void Interfaces()
	{
		Console.WriteLine("-- interfaces");
		var map = new ConcurrentDictionary<string, int>();
		IDictionary<string, int> dictionary = map;
		dictionary.Add("a", 1);
		dictionary.Add(new KeyValuePair<string, int>("b", 2));
		Console.WriteLine(dictionary.Count + " " + dictionary.IsReadOnly + " " + dictionary["b"] + " " + dictionary.ContainsKey("a"));
		Console.WriteLine(dictionary.Contains(new KeyValuePair<string, int>("a", 1)) + " " + dictionary.Contains(new KeyValuePair<string, int>("a", 2)));
		Console.WriteLine(dictionary.Remove(new KeyValuePair<string, int>("a", 2)) + " " + dictionary.Remove(new KeyValuePair<string, int>("a", 1)) + " " + dictionary.Remove("b") + " " + dictionary.Remove("b"));

		map["x"] = 10;
		map["y"] = 20;
		var copy = new KeyValuePair<string, int>[3];
		dictionary.CopyTo(copy, 1);
		Console.WriteLine((copy[0].Key == null) + " " + Text(copy.Skip(1)));

		IReadOnlyDictionary<string, int> readOnly = map;
		Console.WriteLine(readOnly.Count + " " + readOnly["y"] + " " + string.Join(",", readOnly.Keys.OrderBy(key => key)) + " " + readOnly.Values.Sum());

		try
		{
			dictionary.Add("x", 11);
			Console.WriteLine("added twice");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("Add of a key that exists: ArgumentException");
		}
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		var map = new ConcurrentDictionary<string, int>();
		try
		{
			Console.WriteLine(map["missing"]);
		}
		catch (KeyNotFoundException)
		{
			Console.WriteLine("missing key: KeyNotFoundException");
		}

		try
		{
			map.TryAdd(null!, 1);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("null key: " + exception.ParamName);
		}

		try
		{
			map.GetOrAdd("k", (Func<string, int>)null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("no factory: " + exception.ParamName);
		}

		try
		{
			new ConcurrentDictionary<int, int>(new[] { new KeyValuePair<int, int>(1, 1), new KeyValuePair<int, int>(1, 2) });
		}
		catch (ArgumentException)
		{
			Console.WriteLine("duplicate keys: ArgumentException");
		}

		try
		{
			new ConcurrentDictionary<int, int>(0, 10);
		}
		catch (ArgumentOutOfRangeException exception)
		{
			Console.WriteLine("no concurrency: " + exception.ParamName);
		}
	}
}
