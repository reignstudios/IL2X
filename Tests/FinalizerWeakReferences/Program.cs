using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Weak references to objects with finalizers. A weak reference is empty from the moment the finalizer of
// its target is due. One that tracks resurrection still has the target while the finalizer runs and keeps
// it when the finalizer makes the object reachable again, and so does the entry of a ConditionalWeakTable.
//
// A collector may find a stale pointer to a dead object on the stack, so the tests use many objects and
// ask for most of them, not all. One stale pointer can also lead to all of them: walking the table makes an
// array of its live keys, and the address of that array stays in the part of the stack the methods here
// have used. A collector that reads the stack word by word, from deep inside its own code, finds it there
// (the Boehm collector on Linux did, and kept every object that came back). So the part that walks the
// table runs further down the stack, and the unused stack is overwritten before the collection that
// expects the objects to be gone.
internal sealed class Tag
{
	public int Id;
}

internal sealed class Item
{
	public const int Count = 200;

	public static readonly WeakReference[] Short = new WeakReference[Count];
	public static readonly WeakReference[] Long = new WeakReference[Count];
	public static readonly WeakReference<Item>[] TypedShort = new WeakReference<Item>[Count];
	public static readonly WeakReference<Item>[] TypedLong = new WeakReference<Item>[Count];
	public static readonly GCHandle[] WeakHandles = new GCHandle[Count];
	public static readonly GCHandle[] TrackingHandles = new GCHandle[Count];
	public static readonly ConditionalWeakTable<Item, Tag> Table = new ConditionalWeakTable<Item, Tag>();
	public static readonly List<Item> Kept = new List<Item>();

	public static int Ran;
	public static int ShortGone;
	public static int LongThere;
	public static int TypedShortGone;
	public static int TypedLongThere;
	public static int HandleGone;
	public static int HandleThere;
	public static int TableThere;

	public readonly int Id;

	public Item(int id)
	{
		Id = id;
	}

	~Item()
	{
		Ran++;
		if (Short[Id].Target == null && !Short[Id].IsAlive) ShortGone++;
		if (ReferenceEquals(Long[Id].Target, this)) LongThere++;
		if (!TypedShort[Id].TryGetTarget(out _)) TypedShortGone++;
		if (TypedLong[Id].TryGetTarget(out var typed) && ReferenceEquals(typed, this)) TypedLongThere++;
		if (WeakHandles[Id].Target == null) HandleGone++;
		if (ReferenceEquals(TrackingHandles[Id].Target, this)) HandleThere++;
		if (Table.TryGetValue(this, out var tag) && tag.Id == Id) TableThere++;

		// every second one comes back
		if (Id % 2 == 0) Kept.Add(this);
	}
}

internal static class Program
{
	private const int Count = Item.Count;

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;
	private static string Few(int left, int of) => left * 10 <= of ? "few or none" : left + " of " + of;
	private static string About(int value, int wanted) => Math.Abs(value - wanted) * 10 <= Count ? "about " + wanted : value.ToString();

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	// overwrites what the methods here left on the stack, where a collector reads it word by word
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Scrub()
	{
		Span<long> words = stackalloc long[4096];
		Fill(words);
		return Sum(words);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Fill(Span<long> words)
	{
		for (int i = 0; i < words.Length; ++i) words[i] = i;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Sum(Span<long> words)
	{
		long sum = 0;
		for (int i = 0; i < words.Length; ++i) sum += words[i];
		return sum;
	}

	// Runs the part that walks the table two kilobytes down the stack. Scrub overwrites the words below its
	// own frame, but not every word of that frame, which lies where the frames of a method Main calls lie:
	// a reference such a method left there would keep its objects for good.
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long Below()
	{
		Span<long> room = stackalloc long[256];
		room[255] = Count;
		Report("after the finalizers", Count / 2);
		CheckKept();
		return room[255] - Count;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Make()
	{
		for (int i = 0; i < Count; i++)
		{
			var item = new Item(i);
			Item.Short[i] = new WeakReference(item);
			Item.Long[i] = new WeakReference(item, true);
			Item.TypedShort[i] = new WeakReference<Item>(item);
			Item.TypedLong[i] = new WeakReference<Item>(item, true);
			Item.WeakHandles[i] = GCHandle.Alloc(item, GCHandleType.Weak);
			Item.TrackingHandles[i] = GCHandle.Alloc(item, GCHandleType.WeakTrackResurrection);
			Item.Table.Add(item, new Tag { Id = i });
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Tally(out int shortAlive, out int longAlive, out int typedShortAlive, out int typedLongAlive, out int weakHandles, out int trackingHandles, out int entries)
	{
		shortAlive = longAlive = typedShortAlive = typedLongAlive = weakHandles = trackingHandles = entries = 0;
		for (int i = 0; i < Count; i++)
		{
			if (Item.Short[i].IsAlive) shortAlive++;
			if (Item.Long[i].IsAlive) longAlive++;
			if (Item.TypedShort[i].TryGetTarget(out _)) typedShortAlive++;
			if (Item.TypedLong[i].TryGetTarget(out _)) typedLongAlive++;
			if (Item.WeakHandles[i].Target != null) weakHandles++;
			if (Item.TrackingHandles[i].Target != null) trackingHandles++;
		}
		foreach (var entry in Item.Table)
		{
			if (entry.Value.Id == entry.Key.Id) entries++;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Report(string when, int wanted)
	{
		Tally(out int shortAlive, out int longAlive, out int typedShortAlive, out int typedLongAlive, out int weakHandles, out int trackingHandles, out int entries);
		Console.WriteLine(when + ":");
		Console.WriteLine("  weak: " + Few(shortAlive, Count) + ", " + Few(typedShortAlive, Count) + ", " + Few(weakHandles, Count));
		Console.WriteLine("  tracking: " + About(longAlive, wanted) + ", " + About(typedLongAlive, wanted) + ", " + About(trackingHandles, wanted));
		Console.WriteLine("  table: " + About(entries, wanted));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void CheckKept()
	{
		// the ones that came back are whole, and found through what tracked them
		int good = 0;
		foreach (var item in Item.Kept)
		{
			if (ReferenceEquals(Item.Long[item.Id].Target, item) && Item.Table.TryGetValue(item, out var tag) && tag.Id == item.Id) good++;
		}
		Console.WriteLine("came back: " + About(Item.Kept.Count, Count / 2) + ", found again: " + (good == Item.Kept.Count));
		Item.Kept.Clear();
	}

	private static int Main()
	{
		Make();
		Collect();
		Console.WriteLine("finalized: " + Most(Item.Ran, Count));
		Console.WriteLine("in the finalizer:");
		Console.WriteLine("  weak gone: " + (Item.ShortGone == Item.Ran) + ", " + (Item.TypedShortGone == Item.Ran) + ", " + (Item.HandleGone == Item.Ran));
		Console.WriteLine("  tracking there: " + (Item.LongThere == Item.Ran) + ", " + (Item.TypedLongThere == Item.Ran) + ", " + (Item.HandleThere == Item.Ran));
		Console.WriteLine("  table there: " + (Item.TableThere == Item.Ran));

		// the ones that came back are still tracked; their finalizers do not run again
		Collect();
		Below();
		Scrub();
		Collect();
		Report("after letting go", 0);
		Console.WriteLine("finalizers ran: " + Most(Item.Ran, Count));

		for (int i = 0; i < Count; i++)
		{
			Item.WeakHandles[i].Free();
			Item.TrackingHandles[i].Free();
		}
		Console.WriteLine("done");
		return 0;
	}
}
