using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

// What a ConditionalWeakTable keeps alive: a value as long as its key is alive, and nothing else. An entry
// goes when its key does, even when the value refers to the key. A collector may find a stale pointer to a
// dead object on the stack, so the tests that expect objects to be collected use many and ask for most.
internal sealed class Key
{
	public int Id;

	public Key(int id)
	{
		Id = id;
	}
}

internal sealed class Value
{
	public int Id;
	public object? Link;

	public Value(int id, object? link)
	{
		Id = id;
		Link = link;
	}
}

internal static class Program
{
	private const int Count = 200;
	private const int PerTable = 5;

	private static string Most(int collected, int of) => collected * 10 >= of * 9 ? "most" : collected + " of " + of;

	// Overwrites what earlier calls left on the stack: one block of 32 KB below the caller, every word of it,
	// which is deeper than a collection goes. Frames that each clear a part leave what lies between the parts,
	// and a collector that scans its own stack found the array of outer keys there when its frame moved.
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Scrub()
	{
		Span<long> words = stackalloc long[4096];
		Fill(words);
		if (Sum(words) != 0) throw new InvalidOperationException("the stack was not overwritten");
	}

	// The block is written and read by methods of their own: a compiler that sees all of it in one method
	// knows what a read gives without the writes, and leaves them out.
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Fill(Span<long> words)
	{
		for (int i = 0; i < words.Length; i++) words[i] = 0;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Sum(Span<long> words)
	{
		long sum = 0;
		for (int i = 0; i < words.Length; i++) sum |= words[i];
		return sum;
	}

	// .NET frees what a dead table held for live keys only once its finalizer has run twice
	private static void Collect()
	{
		Scrub();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int CountAlive(WeakReference[] references)
	{
		int alive = 0;
		for (int i = 0; i < references.Length; i++)
		{
			if (references[i].IsAlive) alive++;
		}
		return alive;
	}

	// fills the table, or without one a new table for every few entries, which nothing refers to afterwards;
	// the keys are handed out only when asked for, the values never
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Fill(ConditionalWeakTable<Key, Value>? table, Key[]? keys, WeakReference[] weakKeys, WeakReference[] weakValues, bool valuesReferToKeys)
	{
		bool ownTables = table == null;
		for (int i = 0; i < weakKeys.Length; i++)
		{
			if (ownTables && i % PerTable == 0) table = new ConditionalWeakTable<Key, Value>();
			var key = new Key(i);
			var value = new Value(i, valuesReferToKeys ? key : null);
			table!.Add(key, value);
			if (keys != null) keys[i] = key;
			weakKeys[i] = new WeakReference(key);
			weakValues[i] = new WeakReference(value);
		}
	}

	// going over a table refers to its keys and values for a while, so it is kept out of the frames that collect
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int CountEntries(ConditionalWeakTable<Key, Value> table)
	{
		int listed = 0;
		foreach (KeyValuePair<Key, Value> pair in table)
		{
			if (pair.Key.Id == pair.Value.Id) listed++;
		}
		return listed;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void KeysThatStay(bool valuesReferToKeys)
	{
		var table = new ConditionalWeakTable<Key, Value>();
		var keys = new Key[Count];
		var weakKeys = new WeakReference[Count];
		var weakValues = new WeakReference[Count];
		Fill(table, keys, weakKeys, weakValues, valuesReferToKeys);
		Collect();

		int found = 0;
		for (int i = 0; i < Count; i++)
		{
			if (table.TryGetValue(keys[i], out Value? value) && value.Id == i && ReferenceEquals(value, weakValues[i].Target)) found++;
		}
		Console.WriteLine("  values of live keys that stay: " + found + " of " + Count);

		// every second key loses its only reference
		for (int i = 0; i < Count; i += 2) keys[i] = null!;
		Collect();

		int stay = 0, keysGone = 0, valuesGone = 0;
		for (int i = 0; i < Count; i++)
		{
			if ((i & 1) != 0)
			{
				if (table.TryGetValue(keys[i], out Value? value) && value.Id == i) stay++;
			}
			else
			{
				if (!weakKeys[i].IsAlive) keysGone++;
				if (!weakValues[i].IsAlive) valuesGone++;
			}
		}
		Console.WriteLine("  after releasing every second key: " + stay + " of " + Count / 2 + " values stay, " + Most(keysGone, Count / 2) + " keys go, " + Most(valuesGone, Count / 2) + " values go");

		int listed = CountEntries(table);
		Console.WriteLine("  entries left: " + (listed >= Count / 2 && listed <= Count / 2 + Count / 20 ? "half" : listed.ToString()));

		GC.KeepAlive(keys);
		GC.KeepAlive(table);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void KeysThatGo(bool valuesReferToKeys)
	{
		var table = new ConditionalWeakTable<Key, Value>();
		var weakKeys = new WeakReference[Count];
		var weakValues = new WeakReference[Count];
		Fill(table, null, weakKeys, weakValues, valuesReferToKeys);
		Collect();
		Console.WriteLine("  unreferenced keys that go: " + Most(Count - CountAlive(weakKeys), Count) + ", their values: " + Most(Count - CountAlive(weakValues), Count));
		GC.KeepAlive(table);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void TablesThatGo()
	{
		var keys = new Key[Count];
		var weakKeys = new WeakReference[Count];
		var weakValues = new WeakReference[Count];
		FillDropped(keys, weakKeys, weakValues);
		Collect();
		Console.WriteLine("values of tables that are gone: " + Most(Count - CountAlive(weakValues), Count) + " go, keys that stay: " + CountAlive(weakKeys) + " of " + Count);
		GC.KeepAlive(keys);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void FillDropped(Key[] keys, WeakReference[] weakKeys, WeakReference[] weakValues)
	{
		Fill(null, keys, weakKeys, weakValues, true);
	}

	private const int ChainLength = 5;

	// each value holds the key of the next entry, in another table: one key keeps a whole chain alive
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeChains(ConditionalWeakTable<Key, Value>[] tables, Key[] firsts, WeakReference[] weakValues)
	{
		for (int chain = 0; chain < firsts.Length; chain++)
		{
			Key key = firsts[chain] = new Key(0);
			for (int i = 0; i < ChainLength; i++)
			{
				var next = new Key(i + 1);
				var value = new Value(i, next);
				tables[i % tables.Length].Add(key, value);
				weakValues[chain * ChainLength + i] = new WeakReference(value);
				key = next;
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference[] LiveChains(ConditionalWeakTable<Key, Value>[] tables)
	{
		var firsts = new Key[Count / ChainLength];
		var weakValues = new WeakReference[Count];
		MakeChains(tables, firsts, weakValues);
		Collect();

		// walks the chains from their first keys
		int length = 0;
		for (int chain = 0; chain < firsts.Length; chain++)
		{
			Key key = firsts[chain];
			for (int i = 0; tables[i % tables.Length].TryGetValue(key, out Value? value) && value.Id == i; i++)
			{
				key = (Key)value.Link!;
				length++;
			}
		}
		Console.WriteLine("chains of " + ChainLength + " behind one live key each: " + length + " values, alive " + CountAlive(weakValues) + " of " + Count);

		// emptied, because a stale pointer to the array itself would keep every chain
		Array.Clear(firsts, 0, firsts.Length);
		return weakValues;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Chains()
	{
		var tables = new ConditionalWeakTable<Key, Value>[3];
		for (int i = 0; i < tables.Length; i++) tables[i] = new ConditionalWeakTable<Key, Value>();
		WeakReference[] weakValues = LiveChains(tables);
		Collect();
		Console.WriteLine("chains behind keys that are gone: " + Most(Count - CountAlive(weakValues), Count) + " go");
		GC.KeepAlive(tables);
	}

	// the value of an outer entry is a table of its own, whose keys are alive: its values live as long as the outer key
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeNested(ConditionalWeakTable<Key, ConditionalWeakTable<Key, Value>> outer, Key[] outerKeys, Key[] innerKeys, WeakReference[] weakValues)
	{
		for (int i = 0; i < innerKeys.Length; i++)
		{
			if (i % PerTable == 0)
			{
				outerKeys[i / PerTable] = new Key(-1);
				outer.Add(outerKeys[i / PerTable], new ConditionalWeakTable<Key, Value>());
			}
			outer.TryGetValue(outerKeys[i / PerTable], out ConditionalWeakTable<Key, Value>? inner);
			innerKeys[i] = new Key(i);
			var value = new Value(i, null);
			inner!.Add(innerKeys[i], value);
			weakValues[i] = new WeakReference(value);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void NestedAlive(ConditionalWeakTable<Key, ConditionalWeakTable<Key, Value>> outer, Key[] innerKeys, WeakReference[] weakValues)
	{
		var outerKeys = new Key[Count / PerTable];
		MakeNested(outer, outerKeys, innerKeys, weakValues);
		Collect();

		int found = 0;
		for (int i = 0; i < innerKeys.Length; i++)
		{
			if (outer.TryGetValue(outerKeys[i / PerTable], out ConditionalWeakTable<Key, Value>? inner)
				&& inner.TryGetValue(innerKeys[i], out Value? value) && value.Id == i) found++;
		}
		Console.WriteLine("tables that are values, their values while the outer keys live: " + found + " of " + Count);
		GC.KeepAlive(outerKeys);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Nested()
	{
		var outer = new ConditionalWeakTable<Key, ConditionalWeakTable<Key, Value>>();
		var innerKeys = new Key[Count];
		var weakValues = new WeakReference[Count];
		NestedAlive(outer, innerKeys, weakValues);
		Collect();
		Console.WriteLine("tables that are values, their values after the outer keys: " + Most(Count - CountAlive(weakValues), Count) + " go");
		GC.KeepAlive(outer);
		GC.KeepAlive(innerKeys);
	}

	// values with many objects behind them that nothing else refers to
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void AddWide(ConditionalWeakTable<Key, Value> table, Key[] keys, int count)
	{
		for (int k = 0; k < keys.Length; k++)
		{
			var items = new Value[count];
			for (int i = 0; i < count; i++) items[i] = new Value(i, null);
			keys[k] = new Key(k);
			table.Add(keys[k], new Value(count, items));
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SumWide(ConditionalWeakTable<Key, Value> table, Key[] keys)
	{
		long sum = 0;
		for (int k = 0; k < keys.Length; k++)
		{
			if (!table.TryGetValue(keys[k], out Value? value)) continue;
			foreach (Value item in (Value[])value.Link!) sum += item.Id;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Wide()
	{
		const int Items = 5000;
		var table = new ConditionalWeakTable<Key, Value>();
		var keys = new Key[4];
		AddWide(table, keys, Items);
		Collect();
		// garbage of the same shape takes the place of anything that was freed by mistake
		for (int i = 0; i < Items; i++) _ = new Value(-1, null);
		Collect();
		Console.WriteLine(keys.Length + " values with " + Items + " objects behind each: " + SumWide(table, keys));
		GC.KeepAlive(keys);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RemoveAndReplace(ConditionalWeakTable<Key, Value> table, List<Key> keys, WeakReference[] weakValues)
	{
		for (int i = 0; i < keys.Count; i++)
		{
			table.TryGetValue(keys[i], out Value? value);
			weakValues[i] = new WeakReference(value);
			if ((i & 1) == 0) table.Remove(keys[i]);
			else table.AddOrUpdate(keys[i], new Value(-keys[i].Id, null));
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Growing()
	{
		// many entries, most of whose keys go while the table is in use
		var table = new ConditionalWeakTable<Key, Value>();
		var keep = new List<Key>();
		for (int round = 0; round < 20; round++)
		{
			for (int i = 0; i < 500; i++)
			{
				var key = new Key(round * 500 + i);
				table.Add(key, new Value(key.Id, key));
				if (i % 50 == 0) keep.Add(key);
			}
			if (round % 4 == 3) GC.Collect();
		}
		Collect();

		int found = 0;
		foreach (Key key in keep)
		{
			if (table.TryGetValue(key, out Value? value) && value.Id == key.Id && ReferenceEquals(value.Link, key)) found++;
		}
		int listed = CountEntries(table);
		Console.WriteLine("of 10000 entries, kept keys found: " + found + " of " + keep.Count + ", entries left: " + (listed >= keep.Count && listed <= keep.Count + 1000 ? "about as many" : listed.ToString()));

		// removed and replaced values go as well
		var weakValues = new WeakReference[keep.Count];
		RemoveAndReplace(table, keep, weakValues);
		Collect();
		Console.WriteLine("values removed or replaced: " + Most(keep.Count - CountAlive(weakValues), keep.Count) + " go");
		GC.KeepAlive(keep);
	}

	private static void Main()
	{
		Console.WriteLine("values that do not refer to their key:");
		KeysThatStay(false);
		KeysThatGo(false);
		Console.WriteLine("values that refer to their key:");
		KeysThatStay(true);
		KeysThatGo(true);
		TablesThatGo();
		Chains();
		Nested();
		Wide();
		Growing();
	}
}
