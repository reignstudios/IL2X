using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

// Inline arrays whose elements hold references, in every place a value can be: the collector has to
// find the references of every element, not only of the first.

[InlineArray(4)]
internal struct Names
{
	private string? _first;
}

internal struct Pair
{
	public string? Name;
	public object? Value;
	public int Number;
}

[InlineArray(5)]
internal struct Pairs
{
	private Pair _first;
}

[InlineArray(3)]
internal struct Entries
{
	private KeyValuePair<string, object?> _first;
}

internal struct Row
{
	public int Before;
	public Pairs Pairs;
	public string? After;
}

[InlineArray(2)]
internal struct Rows
{
	private Row _first;
}

internal sealed class Holder
{
	public int Number;
	public Names Names;
	public Pairs Pairs;
	public Entries Entries;
	public Rows Rows;
}

internal sealed class Box<T>
{
	public T? Value;
}

internal static class Program
{
	private static Pairs s_pairs;
	private static Rows s_rows;
	private static object? s_boxed;

	// strings and boxes made at run time, so that nothing but the inline array holds them
	private static string Text(string prefix, int number) => prefix + number.ToString();

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Churn()
	{
		GC.Collect();
		for (int round = 0; round < 3; ++round)
		{
			var garbage = new object[300];
			for (int i = 0; i < garbage.Length; ++i)
			{
				if (i % 3 == 0) garbage[i] = Text("garbage ", i * 7 + round) + new string('x', i % 23);
				else if (i % 3 == 1) garbage[i] = i * 1000 + round;
				else garbage[i] = new Pair { Name = Text("g", i), Value = (long)i, Number = -1 };
			}

			GC.Collect();
		}
	}

	private static Names MakeNames(string prefix)
	{
		Names names = default;
		for (int i = 0; i < 4; ++i) names[i] = Text(prefix, i);
		return names;
	}

	private static Pairs MakePairs(string prefix)
	{
		Pairs pairs = default;
		for (int i = 0; i < 5; ++i)
		{
			pairs[i].Name = Text(prefix, i);
			pairs[i].Value = i % 2 == 0 ? i * 11 : Text(prefix + " value ", i);
			pairs[i].Number = i;
		}

		return pairs;
	}

	private static Entries MakeEntries(string prefix)
	{
		Entries entries = default;
		for (int i = 0; i < 3; ++i) entries[i] = new KeyValuePair<string, object?>(Text(prefix, i), i == 1 ? null : new int[] { i, i * i });
		return entries;
	}

	private static Rows MakeRows(string prefix)
	{
		Rows rows = default;
		for (int i = 0; i < 2; ++i)
		{
			rows[i].Before = 100 + i;
			rows[i].Pairs = MakePairs(prefix + i.ToString() + ".");
			rows[i].After = Text(prefix + " after ", i);
		}

		return rows;
	}

	private static string Show(in Names names)
	{
		var text = new StringBuilder();
		for (int i = 0; i < 4; ++i) text.Append(i == 0 ? "" : " ").Append(names[i] ?? "null");
		return text.ToString();
	}

	private static string Show(in Pairs pairs)
	{
		var text = new StringBuilder();
		for (int i = 0; i < 5; ++i)
		{
			text.Append(i == 0 ? "" : " ").Append(pairs[i].Name ?? "null").Append('=').Append(pairs[i].Value ?? "null").Append('/').Append(pairs[i].Number);
		}

		return text.ToString();
	}

	private static string Show(in Entries entries)
	{
		var text = new StringBuilder();
		for (int i = 0; i < 3; ++i)
		{
			text.Append(i == 0 ? "" : " ").Append(entries[i].Key ?? "null").Append('=');
			if (entries[i].Value is int[] numbers) text.Append(numbers[0]).Append(',').Append(numbers[1]);
			else text.Append("null");
		}

		return text.ToString();
	}

	private static string Show(in Rows rows)
	{
		var text = new StringBuilder();
		for (int i = 0; i < 2; ++i) text.Append(i == 0 ? "" : " | ").Append(rows[i].Before).Append(" [").Append(Show(rows[i].Pairs)).Append("] ").Append(rows[i].After ?? "null");
		return text.ToString();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Holder MakeHolder(int number)
	{
		return new Holder
		{
			Number = number,
			Names = MakeNames("name" + number.ToString() + "."),
			Pairs = MakePairs("pair" + number.ToString() + "."),
			Entries = MakeEntries("entry" + number.ToString() + "."),
			Rows = MakeRows("row" + number.ToString() + "."),
		};
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string ByValue(Pairs pairs, Rows rows)
	{
		Churn();
		return Show(pairs) + " ; " + Show(rows);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void FieldsOfObjects()
	{
		Console.WriteLine("-- fields of objects");
		Holder holder = MakeHolder(1);
		Churn();
		Console.WriteLine(holder.Number);
		Console.WriteLine(Show(holder.Names));
		Console.WriteLine(Show(holder.Pairs));
		Console.WriteLine(Show(holder.Entries));
		Console.WriteLine(Show(holder.Rows));

		var box = new Box<Pairs> { Value = MakePairs("generic.") };
		Churn();
		Console.WriteLine(Show(box.Value));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Boxes()
	{
		Console.WriteLine("-- boxes");
		object pairs = MakePairs("boxed.");
		object entries = MakeEntries("boxed entry.");
		s_boxed = MakeRows("boxed row.");
		Churn();
		Console.WriteLine(Show((Pairs)pairs));
		Console.WriteLine(Show((Entries)entries));
		Console.WriteLine(Show((Rows)s_boxed));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ElementsOfArrays()
	{
		Console.WriteLine("-- elements of arrays and collections");
		var array = new Pairs[3];
		for (int i = 0; i < array.Length; ++i) array[i] = MakePairs("array" + i.ToString() + ".");
		var list = new List<Entries>();
		for (int i = 0; i < 3; ++i) list.Add(MakeEntries("list" + i.ToString() + "."));
		var table = new Dictionary<int, Names>();
		for (int i = 0; i < 3; ++i) table[i] = MakeNames("table" + i.ToString() + ".");
		Churn();
		for (int i = 0; i < array.Length; ++i) Console.WriteLine(Show(array[i]));
		foreach (Entries entries in list) Console.WriteLine(Show(entries));
		for (int i = 0; i < 3; ++i) Console.WriteLine(Show(table[i]));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void StaticFields()
	{
		Console.WriteLine("-- static fields");
		s_pairs = MakePairs("static.");
		s_rows = MakeRows("static row.");
		Churn();
		Console.WriteLine(Show(s_pairs));
		Console.WriteLine(Show(s_rows));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Locals()
	{
		Console.WriteLine("-- locals, arguments and results");
		Names names = MakeNames("local.");
		Pairs pairs = MakePairs("local pair.");
		Entries entries = MakeEntries("local entry.");
		Rows rows = MakeRows("local row.");
		Churn();
		Console.WriteLine(Show(names));
		Console.WriteLine(Show(pairs));
		Console.WriteLine(Show(entries));
		Console.WriteLine(Show(rows));

		Pairs copy = pairs;
		copy[4].Name = Text("changed ", 4);
		copy[4].Value = Text("changed value ", 4);
		Console.WriteLine(ByValue(copy, MakeRows("argument.")));
		Console.WriteLine(Show(pairs));

		// the elements as a span, and one element by reference
		Span<Pair> span = pairs;
		ref Pair last = ref pairs[4];
		last.Name = Text("by reference ", 4);
		span[0].Value = Text("through the span ", 0);
		Churn();
		Console.WriteLine(span.Length + " " + Show(pairs));

		int count = 0;
		foreach (Pair pair in pairs)
		{
			if (pair.Name != null && pair.Value != null) ++count;
		}

		Console.WriteLine(count);
	}

	private static void Main()
	{
		FieldsOfObjects();
		Boxes();
		ElementsOfArrays();
		StaticFields();
		Locals();
		Churn();
		Console.WriteLine(Show(s_pairs));
		Console.WriteLine(Show((Rows)s_boxed!));
		Console.WriteLine("done");
	}
}
