using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

// ImmutableDictionary<TKey, TValue>, its builder and the methods that make one.
//
// The pairs are enumerated in the order of the hash codes of their keys, so the keys whose order is printed
// are numbers, which are their own hash codes; text keys are sorted before they are printed.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.
internal static class Program
{
	/// <summary>A key with few hash codes, so that keys share one.</summary>
	private struct Tag : IEquatable<Tag>
	{
		public int Value;

		public Tag(int value) => Value = value;

		public bool Equals(Tag other) => Value == other.Value;
		public override bool Equals(object? obj) => obj is Tag other && Equals(other);
		public override int GetHashCode() => Value % 4;
		public override string ToString() => "#" + Value;
	}

	private static string Show<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> pairs)
	{
		var parts = new List<string>();
		foreach (KeyValuePair<TKey, TValue> pair in pairs) parts.Add(pair.Key + "=" + pair.Value);
		return "{" + string.Join(", ", parts) + "}";
	}

	private static string Sorted<TValue>(IEnumerable<KeyValuePair<string, TValue>> pairs)
	{
		var parts = new List<string>();
		foreach (KeyValuePair<string, TValue> pair in pairs) parts.Add(pair.Key + "=" + pair.Value);
		parts.Sort(StringComparer.Ordinal);
		return "{" + string.Join(", ", parts) + "}";
	}

	private static void Empty()
	{
		Console.WriteLine("-- empty");

		ImmutableDictionary<int, string> empty = ImmutableDictionary<int, string>.Empty;
		Console.WriteLine(empty.Count + " " + empty.IsEmpty + " " + Show(empty));
		Console.WriteLine(ReferenceEquals(empty, ImmutableDictionary.Create<int, string>()) + " " + ReferenceEquals(empty, empty.Clear()) + " " + ReferenceEquals(empty, empty.Remove(1)));
		Console.WriteLine(ReferenceEquals(empty.KeyComparer, EqualityComparer<int>.Default) + " " + ReferenceEquals(empty.ValueComparer, EqualityComparer<string>.Default));

		// what Avalonia does for a font without variations
		IReadOnlyDictionary<int, string> read = empty;
		Console.WriteLine(read.Count + " " + read.ContainsKey(1) + " " + read.TryGetValue(1, out string? value) + " " + (value == null) + " " + read.Keys.Count() + " " + read.Values.Count());
		foreach (KeyValuePair<int, string> pair in read) Console.WriteLine("never " + pair.Key);

		try
		{
			Console.WriteLine(empty[1]);
		}
		catch (KeyNotFoundException)
		{
			Console.WriteLine("KeyNotFoundException");
		}
	}

	private static void Changes()
	{
		Console.WriteLine("-- changes");

		ImmutableDictionary<int, string> one = ImmutableDictionary<int, string>.Empty.Add(5, "five");
		ImmutableDictionary<int, string> three = one.Add(-2, "minus two").Add(9, "nine");
		Console.WriteLine(Show(one) + " " + Show(three) + " " + one.Count + " " + three.Count + " " + three.IsEmpty);

		// the same pair again changes nothing, another value for the key is refused
		Console.WriteLine(ReferenceEquals(three, three.Add(9, "nine")));
		try
		{
			three.Add(9, "NINE");
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("ArgumentException: " + exception.Message);
		}

		ImmutableDictionary<int, string> set = three.SetItem(9, "NINE").SetItem(0, "zero");
		Console.WriteLine(Show(set) + " " + Show(three) + " " + ReferenceEquals(three, three.SetItem(5, "five")));

		ImmutableDictionary<int, string> removed = set.Remove(5);
		Console.WriteLine(Show(removed) + " " + removed.Count + " " + ReferenceEquals(removed, removed.Remove(5)));
		Console.WriteLine(ReferenceEquals(removed.Remove(9).Remove(0).Remove(-2), ImmutableDictionary<int, string>.Empty));

		Console.WriteLine(set[9] + " " + set.ContainsKey(0) + " " + set.ContainsKey(1) + " " + set.TryGetValue(-2, out string? value) + " " + value + " " + set.TryGetValue(7, out value) + " " + (value == null));
		Console.WriteLine(set.Contains(new KeyValuePair<int, string>(0, "zero")) + " " + set.Contains(new KeyValuePair<int, string>(0, "null")) + " " + set.Contains(3, "three") + " " + set.ContainsValue("NINE") + " " + set.ContainsValue("nine"));
		Console.WriteLine(set.GetValueOrDefault(5) + " " + (set.GetValueOrDefault(6) == null) + " " + set.GetValueOrDefault(6, "none"));
		Console.WriteLine(string.Join(",", set.Keys) + " | " + string.Join(",", set.Values));

		ImmutableDictionary<int, string> more = set.AddRange(new[] { new KeyValuePair<int, string>(20, "twenty"), new KeyValuePair<int, string>(5, "five"), new KeyValuePair<int, string>(-30, "minus thirty") });
		Console.WriteLine(Show(more));
		Console.WriteLine(Show(more.SetItems(new[] { new KeyValuePair<int, string>(20, "XX"), new KeyValuePair<int, string>(21, "XXI") })));
		Console.WriteLine(Show(more.RemoveRange(new[] { 20, 5, 77, -2 })) + " " + ReferenceEquals(more, more.RemoveRange(new[] { 77, 78 })) + " " + ReferenceEquals(more, more.AddRange(new KeyValuePair<int, string>[0])));
		Console.WriteLine(ReferenceEquals(more.Clear(), ImmutableDictionary<int, string>.Empty) + " " + ReferenceEquals(ImmutableDictionary<int, string>.Empty.AddRange(more), more));

		try
		{
			ImmutableDictionary<string, int>.Empty.Add(null!, 1);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
	}

	private static void Many()
	{
		Console.WriteLine("-- many keys");

		// every dictionary on the way stays as it was
		var versions = new List<ImmutableDictionary<int, int>>();
		ImmutableDictionary<int, int> numbers = ImmutableDictionary<int, int>.Empty;
		for (int i = 0; i != 2000; ++i)
		{
			int key = i * 7919 % 2003 - 1000;
			numbers = numbers.Add(key, i);
			if (i % 500 == 499) versions.Add(numbers);
		}
		Console.WriteLine(numbers.Count + " " + string.Join(",", versions.Select(version => version.Count)));

		bool ordered = true;
		int previous = int.MinValue;
		long sum = 0;
		int counted = 0;
		foreach (KeyValuePair<int, int> pair in numbers)
		{
			if (counted != 0 && pair.Key <= previous) ordered = false;
			previous = pair.Key;
			sum += pair.Value;
			counted++;
		}
		Console.WriteLine("ordered " + ordered + ", " + counted + " pairs, sum " + sum);
		Console.WriteLine(string.Join(",", numbers.Keys.Take(5)) + " ... " + string.Join(",", numbers.Keys.Skip(1995)));

		bool found = true;
		for (int i = 0; i != 2000; ++i)
		{
			if (numbers[i * 7919 % 2003 - 1000] != i) found = false;
		}
		Console.WriteLine("found " + found + " " + numbers.ContainsKey(1003) + " " + numbers.ContainsKey(-1001));

		ImmutableDictionary<int, int> fewer = numbers;
		for (int i = 0; i < 2000; i += 2) fewer = fewer.Remove(i * 7919 % 2003 - 1000);
		Console.WriteLine(fewer.Count + " " + numbers.Count + " " + fewer.Values.All(value => value % 2 == 1) + " " + fewer.Values.Sum());
		for (int i = 1; i < 2000; i += 2) fewer = fewer.Remove(i * 7919 % 2003 - 1000);
		Console.WriteLine(fewer.Count + " " + ReferenceEquals(fewer, ImmutableDictionary<int, int>.Empty) + " " + versions[0].Count + " " + versions[0].Values.Sum());
	}

	private static void SharedHashCodes()
	{
		Console.WriteLine("-- keys with the same hash code");

		ImmutableDictionary<Tag, string> tags = ImmutableDictionary<Tag, string>.Empty;
		for (int i = 0; i != 12; ++i) tags = tags.Add(new Tag(i), "t" + i);
		Console.WriteLine(tags.Count + " " + Show(tags));
		Console.WriteLine(tags[new Tag(9)] + " " + tags.ContainsKey(new Tag(12)) + " " + tags.ContainsKey(new Tag(11)));

		ImmutableDictionary<Tag, string> changed = tags.SetItem(new Tag(5), "FIVE").Remove(new Tag(0)).Remove(new Tag(10));
		Console.WriteLine(changed.Count + " " + Show(changed));
		Console.WriteLine(Show(changed.Remove(new Tag(4)).Remove(new Tag(8)).Add(new Tag(16), "t16")));
		Console.WriteLine(tags.Count + " " + tags[new Tag(5)]);
	}

	private static void Comparers()
	{
		Console.WriteLine("-- comparers");

		ImmutableDictionary<string, int> words = ImmutableDictionary.Create<string, int>(StringComparer.OrdinalIgnoreCase).Add("One", 1).Add("two", 2);
		Console.WriteLine(words.Count + " " + words["ONE"] + " " + words.ContainsKey("TWO") + " " + ReferenceEquals(words.KeyComparer, StringComparer.OrdinalIgnoreCase));
		Console.WriteLine(words.TryGetKey("one", out string actual) + " " + actual + " " + words.TryGetKey("three", out actual) + " " + actual);
		Console.WriteLine(Sorted(words.SetItem("ONE", 11)) + " " + ReferenceEquals(words, words.Add("ONE", 1)));

		// the empty dictionary keeps the comparers
		ImmutableDictionary<string, int> cleared = words.Clear();
		Console.WriteLine(cleared.Count + " " + ReferenceEquals(cleared.KeyComparer, StringComparer.OrdinalIgnoreCase) + " " + ReferenceEquals(cleared, ImmutableDictionary<string, int>.Empty) + " " + cleared.Add("x", 1).ContainsKey("X"));
		Console.WriteLine(ReferenceEquals(words.Remove("ONE").Remove("TWO").KeyComparer, StringComparer.OrdinalIgnoreCase));

		ImmutableDictionary<string, int> exact = ImmutableDictionary<string, int>.Empty.Add("a", 1).Add("A", 1).Add("b", 2);
		ImmutableDictionary<string, int> loose = exact.WithComparers(StringComparer.OrdinalIgnoreCase);
		Console.WriteLine(exact.Count + " " + loose.Count + " " + loose["B"] + " " + ReferenceEquals(exact, exact.WithComparers(null)) + " " + ReferenceEquals(loose, loose.WithComparers(StringComparer.OrdinalIgnoreCase)));
		try
		{
			exact.Add("B", 3).WithComparers(StringComparer.OrdinalIgnoreCase);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}

		// the comparer of the values decides whether a value is another one
		ImmutableDictionary<int, string> values = ImmutableDictionary.Create<int, string>(null, StringComparer.OrdinalIgnoreCase).Add(1, "one");
		Console.WriteLine(ReferenceEquals(values, values.Add(1, "ONE")) + " " + ReferenceEquals(values, values.SetItem(1, "ONE")) + " " + values.Contains(1, "One") + " " + values.ContainsValue("oNe") + " " + values[1]);
	}

	private static void Builders()
	{
		Console.WriteLine("-- builder");

		ImmutableDictionary<int, string>.Builder builder = ImmutableDictionary.CreateBuilder<int, string>();
		builder.Add(3, "three");
		builder.Add(new KeyValuePair<int, string>(1, "one"));
		builder[2] = "two";
		builder[3] = "THREE";
		builder.AddRange(new[] { new KeyValuePair<int, string>(8, "eight"), new KeyValuePair<int, string>(-8, "minus eight") });
		Console.WriteLine(builder.Count + " " + Show(builder) + " " + builder[3] + " " + builder.ContainsKey(2) + " " + builder.ContainsValue("one") + " " + builder.Contains(new KeyValuePair<int, string>(1, "two")));

		ImmutableDictionary<int, string> first = builder.ToImmutable();
		Console.WriteLine(ReferenceEquals(first, builder.ToImmutable()) + " " + Show(first));

		builder.Add(1, "one");
		Console.WriteLine(ReferenceEquals(first, builder.ToImmutable()));
		try
		{
			builder.Add(1, "uno");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}

		Console.WriteLine(builder.Remove(2) + " " + builder.Remove(2) + " " + builder.Remove(new KeyValuePair<int, string>(1, "uno")) + " " + builder.Remove(new KeyValuePair<int, string>(1, "one")));
		builder.RemoveRange(new[] { 8, 9 });
		ImmutableDictionary<int, string> second = builder.ToImmutable();
		Console.WriteLine(Show(second) + " " + Show(first) + " " + ReferenceEquals(first, second));
		Console.WriteLine(builder.TryGetValue(3, out string? value) + " " + value + " " + builder.GetValueOrDefault(-8) + " " + builder.GetValueOrDefault(100, "none") + " " + builder.TryGetKey(3, out int key) + " " + key);
		Console.WriteLine(string.Join(",", builder.Keys) + " | " + string.Join(",", builder.Values));

		builder.Clear();
		Console.WriteLine(builder.Count + " " + ReferenceEquals(builder.ToImmutable(), ImmutableDictionary<int, string>.Empty) + " " + second.Count);

		// a builder of a dictionary starts with its pairs and leaves it alone
		ImmutableDictionary<int, string>.Builder again = second.ToBuilder();
		Console.WriteLine(ReferenceEquals(again.ToImmutable(), second));
		again[50] = "fifty";
		Console.WriteLine(Show(again.ToImmutable()) + " " + Show(second) + " " + Show(again.ToImmutableDictionary()));

		ImmutableDictionary<string, int>.Builder loose = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.OrdinalIgnoreCase);
		loose["Key"] = 1;
		loose["KEY"] = 2;
		Console.WriteLine(loose.Count + " " + loose["key"] + " " + ReferenceEquals(loose.ToImmutable().KeyComparer, StringComparer.OrdinalIgnoreCase));
	}

	private static void Making()
	{
		Console.WriteLine("-- making one");

		var source = new Dictionary<int, string> { { 4, "four" }, { 2, "two" }, { 6, "six" } };
		ImmutableDictionary<int, string> copied = source.ToImmutableDictionary();
		source[2] = "changed";
		Console.WriteLine(Show(copied) + " " + ReferenceEquals(copied, copied.ToImmutableDictionary()));
		Console.WriteLine(Show(ImmutableDictionary.CreateRange(new[] { new KeyValuePair<int, string>(3, "c"), new KeyValuePair<int, string>(1, "a") })));

		string[] words = { "pear", "fig", "banana", "melon" };
		Console.WriteLine(Show(words.ToImmutableDictionary(word => word.Length)));
		Console.WriteLine(Show(words.ToImmutableDictionary(word => word.Length, word => word.ToUpperInvariant())));
		Console.WriteLine(Sorted(words.ToImmutableDictionary(word => word, word => word.Length, StringComparer.OrdinalIgnoreCase)) + " " + words.ToImmutableDictionary(word => word, StringComparer.OrdinalIgnoreCase).ContainsKey("FIG"));
		try
		{
			new[] { "aa", "bb" }.ToImmutableDictionary(word => word.Length);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException");
		}

		// as a dictionary that could be changed it refuses the changes
		IDictionary<int, string> dictionary = copied;
		Console.WriteLine(dictionary.IsReadOnly + " " + dictionary.Count + " " + dictionary[4] + " " + dictionary.Keys.Count + " " + string.Join(",", dictionary.Values) + " " + dictionary.Contains(new KeyValuePair<int, string>(6, "six")));
		try
		{
			dictionary.Add(1, "one");
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("NotSupportedException");
		}
		try
		{
			dictionary[4] = "FOUR";
		}
		catch (NotSupportedException)
		{
			Console.WriteLine("NotSupportedException");
		}
		var array = new KeyValuePair<int, string>[5];
		dictionary.CopyTo(array, 1);
		Console.WriteLine(Show(array));

		IImmutableDictionary<int, string> general = copied;
		Console.WriteLine(Show(general.Add(8, "eight").Remove(2).SetItem(4, "FOUR")) + " " + general.Clear().Count + " " + general.TryGetKey(6, out int key) + " " + key);

		ImmutableDictionary<int, string>.Enumerator enumerator = copied.GetEnumerator();
		try
		{
			Console.WriteLine(enumerator.Current.Key);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
		Console.WriteLine(enumerator.MoveNext() + " " + enumerator.Current.Key + " " + enumerator.MoveNext() + " " + enumerator.MoveNext() + " " + enumerator.Current.Key + " " + enumerator.MoveNext() + " " + enumerator.MoveNext());
		enumerator.Reset();
		Console.WriteLine(enumerator.MoveNext() + " " + enumerator.Current.Value);
	}

	private static void Main()
	{
		Empty();
		Changes();
		Many();
		SharedHashCodes();
		Comparers();
		Builders();
		Making();
	}
}
