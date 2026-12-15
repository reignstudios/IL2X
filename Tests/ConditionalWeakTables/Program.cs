using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

// ConditionalWeakTable<TKey, TValue> as a table: values attached to objects, which are compared as references.
internal static class Program
{
	private sealed class Key
	{
		public readonly string Name;

		public Key(string name) => Name = name;

		// two keys with the same name are equal, and are still different keys of a table
		public override bool Equals(object? obj) => obj is Key other && other.Name == Name;
		public override int GetHashCode() => Name.GetHashCode();
	}

	private sealed class Extra
	{
		public int Number;
	}

	private static int s_created;

	private static int Main()
	{
		var table = new ConditionalWeakTable<Key, Extra>();
		var first = new Key("key");
		var second = new Key("key");

		Console.WriteLine("empty: " + table.TryGetValue(first, out Extra? missing) + " " + (missing == null));

		table.Add(first, new Extra { Number = 1 });
		Console.WriteLine("first: " + table.TryGetValue(first, out Extra? found) + " " + found!.Number);
		Console.WriteLine("an equal key is another key: " + first.Equals(second) + " " + table.TryGetValue(second, out _));

		try
		{
			table.Add(first, new Extra());
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}

		Console.WriteLine("try add: " + table.TryAdd(first, new Extra { Number = 10 }) + " " + table.TryAdd(second, new Extra { Number = 2 }));
		table.TryGetValue(first, out found);
		table.TryGetValue(second, out Extra? other);
		Console.WriteLine("values: " + found!.Number + " " + other!.Number);

		table.AddOrUpdate(first, new Extra { Number = 100 });
		table.TryGetValue(first, out found);
		Console.WriteLine("updated: " + found!.Number);

		var third = new Key("third");
		Extra created = table.GetValue(third, key => new Extra { Number = key.Name.Length + ++s_created });
		Extra again = table.GetValue(third, key => new Extra { Number = -1 + ++s_created });
		Console.WriteLine("get value: " + created.Number + ", same value: " + ReferenceEquals(created, again) + ", callbacks: " + s_created);

		var fourth = new Key("fourth");
		Extra added = table.GetOrAdd(fourth, new Extra { Number = 4 });
		Console.WriteLine("get or add: " + added.Number + " " + table.GetOrAdd(fourth, new Extra { Number = 40 }).Number + " " + table.GetOrAdd(fourth, key => new Extra { Number = 400 }).Number);

		var numbers = new List<int>();
		foreach (KeyValuePair<Key, Extra> pair in table) numbers.Add(pair.Value.Number);
		numbers.Sort();
		Console.WriteLine("entries: " + string.Join(",", numbers));

		Console.WriteLine("remove: " + table.Remove(first) + " " + table.Remove(first) + " " + table.TryGetValue(first, out _) + " " + table.TryGetValue(second, out _));
		Console.WriteLine("remove with value: " + table.Remove(second, out Extra? removed) + " " + removed!.Number + " " + table.Remove(second, out removed) + " " + (removed == null));

		table.Clear();
		Console.WriteLine("cleared: " + table.TryGetValue(third, out _) + " " + table.TryGetValue(fourth, out _));

		try
		{
			table.TryGetValue(null!, out _);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("ArgumentNullException");
		}

		// a value can be null, and objects of any class can be keys
		var texts = new ConditionalWeakTable<object, string?>();
		object boxed = 5;
		texts.Add(boxed, null);
		texts.Add("text", "a string");
		Console.WriteLine("null value: " + texts.TryGetValue(boxed, out string? nothing) + " " + (nothing == null) + ", string key: " + texts.TryGetValue("text", out string? text) + " " + text);

		GC.KeepAlive(first);
		GC.KeepAlive(second);
		GC.KeepAlive(third);
		GC.KeepAlive(fourth);
		GC.KeepAlive(boxed);
		return 0;
	}
}
