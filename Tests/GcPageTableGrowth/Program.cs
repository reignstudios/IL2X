using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/*
 * PortableGC finds the object an address belongs to through its page directory: a table of chains of pages.
 * The table had 1024 buckets whatever the size of the heap, so a chain was 40 pages long in a heap of
 * 128 MB and a collection spent most of its time walking chains. The table is doubled now when the
 * directory has more pages than it has buckets.
 *
 * The program lets the heap grow over several doublings, among them two at once, and checks after
 * collections that every object it kept is still what it was: a page that is lost when the table grows
 * loses its objects in the next collection. It also takes the memory for a larger table away for a while:
 * the table then stays as it is and stays right, and it grows when it can again.
 *
 * The collector has a second table, of the addresses objects begin at, which the mark asks first for a
 * reference in an object. A collection fills it when it begins, unless it expects to keep few objects or
 * gets no memory for it; it then goes without, and the directory answers. The program has collections
 * with the table and one without it, and asks at every step whether a table that is filled as a
 * collection fills it names every object.
 *
 * The runtime is built with IL2X_GC_TEST_DIRECTORY_OOM (IL2XDefines of the project), which adds the
 * functions below. The negative controls are builds with IL2X_GC_NEG_PAGE_TABLE_GROW as well, in which a
 * grow of the directory loses the pages of every eighth chain (the kept objects are then damaged, or the
 * program ends), and with IL2X_GC_NEG_START_TABLE, in which the table of object starts is not given
 * every eighth object (the program then prints False for the table).
 */
internal static class Program
{
	// how many buckets the table has; with refuse other than 0 it gets no memory to grow until 0 is passed
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_page_table_buckets", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Buckets(int refuse);

	// how many pages the directory has
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_page_table_pages", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Pages();

	// how many slots the table of object starts had in the last collection, 0 when it went without the table;
	// with refuse other than 0 the table gets no memory to grow until 0 is passed
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_start_table_slots", CallingConvention = CallingConvention.Cdecl)]
	private static extern int StartSlots(int refuse);

	// fills a table as a collection does: 1 when it names every object, 0 when not, -1 when there is no memory for it
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_start_table_right", CallingConvention = CallingConvention.Cdecl)]
	private static extern int StartsAreRight();

	// The page directory and the table of object starts are for large objects only (a small one lies in a
	// block of cells: the test GcCells), so what is "small" here is an array of 640 bytes.
	private const int SmallLength = 80;
	private const int MostSmall = 12000;

	private static readonly long[]?[] s_small = new long[]?[MostSmall];
	private static int s_smallCount;

	private sealed class Holder
	{
		public int Index;
		public int[]? Data;
		public Holder? Next;
	}

	private const int DataLength = 4000; // an array of 16 KB lies on four or five pages
	private const int MostHolders = 20000;

	private static Holder? s_first;
	private static Holder? s_last;
	private static int s_count;
	private static byte[]? s_large;

	private static int Main()
	{
		int atStart = Buckets(0);
		Console.WriteLine("buckets at the start: " + atStart);

		// 0. the table of object starts: a collection that expects to keep most objects fills one
		for (int i = 0; i < 3000; ++i) AddSmall();
		GC.Collect();
		GC.Collect();
		Console.WriteLine("object starts, a collection with the table: " + (StartSlots(0) > 0)
			+ ", small objects: " + (SmallAreIntact() ? "intact" : "DAMAGED") + ", every object in it: " + (StartsAreRight() == 1));

		// no memory for a larger one, and four times the objects: the collection goes without the table
		StartSlots(1);
		for (int i = 0; i < 9000; ++i) AddSmall();
		GC.Collect();
		Console.WriteLine("object starts, no memory to grow: a collection without the table: " + (StartSlots(1) == 0)
			+ ", small objects: " + (SmallAreIntact() ? "intact" : "DAMAGED") + ", no table to fill: " + (StartsAreRight() == -1));

		// memory again
		StartSlots(0);
		GC.Collect();
		Console.WriteLine("object starts, memory again: a collection with the table: " + (StartSlots(0) > 0)
			+ ", small objects: " + (SmallAreIntact() ? "intact" : "DAMAGED") + ", every object in it: " + (StartsAreRight() == 1));

		// an object over hundreds of pages
		s_large = NewLarge();

		// 1. more than 2048 pages: the table has doubled twice
		bool enough = AddUntil(2100);
		GC.Collect();
		int grown = Buckets(0);
		Console.WriteLine("more than 2048 pages: " + enough + ", at least 4096 buckets: " + (grown >= 4096)
			+ ", a bucket for every page: " + (Pages() <= grown));
		Console.WriteLine("kept objects after the table grew: " + (KeptAreIntact() ? "intact" : "DAMAGED") + ", every object in the table of object starts: " + (StartsAreRight() == 1));

		// 2. no memory for a larger table, and more than twice as many pages as it has buckets
		Buckets(1);
		enough = AddUntil(2 * grown + 100);
		GC.Collect();
		Console.WriteLine("more than two pages for each bucket: " + enough + ", the table as it was: " + (Buckets(1) == grown));
		Console.WriteLine("kept objects while the table cannot grow: " + (KeptAreIntact() ? "intact" : "DAMAGED"));

		// 3. memory again: the next allocation doubles the table twice at once
		Buckets(0);
		Add();
		int caughtUp = Buckets(0);
		Console.WriteLine("at least four times the buckets with the next object: " + (caughtUp >= 4 * grown)
			+ ", a bucket for every page: " + (Pages() <= caughtUp));
		GC.Collect();
		Console.WriteLine("kept objects after two doublings at once: " + (KeptAreIntact() ? "intact" : "DAMAGED"));

		// 4. the heap is given back: the table keeps its size, and what is left is still found
		int kept = s_count;
		DropAllButEveryTenth();
		GC.Collect();
		GC.Collect();
		Console.WriteLine("a tenth of the objects left: " + (s_count < kept && s_count * 10 >= kept)
			+ ", fewer pages than buckets: " + (Pages() < caughtUp) + ", the table as large as before: " + (Buckets(0) == caughtUp));
		Console.WriteLine("kept objects after most are gone: " + (KeptAreIntact() && SmallAreIntact() ? "intact" : "DAMAGED") + ", every object in the table of object starts: " + (StartsAreRight() == 1));
		return 0;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void AddSmall()
	{
		var small = new long[SmallLength];
		small[0] = s_smallCount * 7 + 3;
		small[SmallLength - 1] = ~(long)s_smallCount;
		s_small[s_smallCount] = small;
		s_smallCount += 1;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool SmallAreIntact()
	{
		for (int index = 0; index < s_smallCount; ++index)
		{
			long[]? small = s_small[index];
			if (small == null || small.Length != SmallLength) return false;
			if (small[0] != index * 7 + 3 || small[SmallLength - 1] != ~(long)index) return false;
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static byte[] NewLarge()
	{
		var large = new byte[3 * 1024 * 1024];
		for (int i = 0; i < large.Length; i += 1024) large[i] = (byte)(i >> 10);
		return large;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Add()
	{
		var holder = new Holder();
		holder.Index = s_count;
		var data = new int[DataLength];
		data[0] = s_count;
		data[DataLength / 2] = s_count * 3 + 1;
		data[DataLength - 1] = ~s_count;
		holder.Data = data;
		if (s_last == null) s_first = holder;
		else s_last.Next = holder;
		s_last = holder;
		s_count += 1;
	}

	// adds objects until the directory has more than that many pages; false when it never has
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool AddUntil(int pages)
	{
		while (Pages() <= pages)
		{
			if (s_count >= MostHolders) return false;
			Add();
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void DropAllButEveryTenth()
	{
		Holder? first = null;
		Holder? last = null;
		int count = 0;
		for (Holder? holder = s_first; holder != null; )
		{
			Holder? next = holder.Next;
			if (holder.Index % 10 == 0)
			{
				holder.Next = null;
				if (last == null) first = holder;
				else last.Next = holder;
				last = holder;
				count += 1;
			}
			holder = next;
		}
		s_first = first;
		s_last = last;
		s_count = count;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool KeptAreIntact()
	{
		byte[] large = s_large!;
		if (large.Length != 3 * 1024 * 1024) return false;
		for (int i = 0; i < large.Length; i += 1024)
		{
			if (large[i] != (byte)(i >> 10)) return false;
		}

		int count = 0;
		int previous = -1;
		for (Holder? holder = s_first; holder != null; holder = holder.Next)
		{
			int index = holder.Index;
			int[]? data = holder.Data;
			if (index <= previous || data == null || data.Length != DataLength) return false;
			if (data[0] != index || data[DataLength / 2] != index * 3 + 1 || data[DataLength - 1] != ~index) return false;
			previous = index;
			count += 1;
		}
		return count == s_count;
	}
}