using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/*
 * PortableGC keeps small objects in blocks of cells: a block is 64 KB of cells of one size, a size for
 * every 16 bytes up to 512 bytes with the header of the collector, and which object an address belongs to
 * is arithmetic on the block. A larger object is memory of its own and is found through the page directory.
 *
 * The program has objects of every size on both sides of that limit, lets half of them die and creates
 * others in their cells, fills several blocks with objects of one size, keeps arrays by an address inside
 * them alone, and takes the memory for new blocks away: every object it kept must be what it was, a new
 * object must be cleared, and an allocation that gets no cell throws OutOfMemoryException.
 *
 * A block whose objects are all dead goes to a pool, where a class of another size takes it, and a chunk
 * of memory all of whose blocks are in the pool at the end of two collections in a row is given back to
 * the C library. The program fills some megabytes with objects of one size, lets them die and fills the
 * same with objects of another size: the blocks must be the same ones, not as many again. Then it lets
 * those die as well: after one collection every chunk is still there, after two most are gone, and an
 * address of a dead object leads to no object, and to nothing at all where the memory is gone. A stress
 * build never uses a cell twice and gives nothing back (so that an address that is used after its object
 * died finds poison), so this part is not run there, and ExpectedOutput.stress.txt says so.
 *
 * The runtime is built with IL2X_GC_TEST_DIRECTORY_OOM (IL2XDefines of the project), which adds the
 * functions below. The negative controls are builds with one more define: IL2X_GC_NEG_CELL_LOOKUP (every
 * eighth cell of a block is not found: its object is freed while the program uses it),
 * IL2X_GC_NEG_BLOCK_GIVE_BACK (a block goes to the pool while one of its objects is alive) and
 * IL2X_GC_NEG_CHUNK_TABLE (the collector still takes the memory of a chunk it gave back for blocks).
 */
internal static class Program
{
	// how many blocks of cells there are, those of the pool included; with refuse other than 0 no new
	// chunk of blocks is asked for until an allocation has failed because of it, or 0 is passed
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_cell_blocks", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Blocks(int refuse);

	// how many of them are in the pool
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_cell_pool", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Pool();

	// how many chunks of memory the blocks are cut from
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_cell_chunks", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Chunks();

	// 1 when empty blocks go to the pool and empty chunks back to the C library: not in a stress build
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_gives_back", CallingConvention = CallingConvention.Cdecl)]
	private static extern int GivesBack();

	// what the collector makes of an address: 0 nothing, 1 an address in a block of cells that belongs to
	// no object, 2 a small object, 3 a large object
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_address", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Address(nint address);

	// 1 when the collector reads the stacks word by word, and an address one past the end of an object keeps it
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_scans_stacks", CallingConvention = CallingConvention.Cdecl)]
	private static extern int ScansStacks();

	private const int MostLength = 700;
	private const int Each = 6;

	private static readonly byte[]?[] s_sized = new byte[]?[(MostLength + 1) * Each];

	private sealed class Item
	{
		public int Index;
		public long Check;
		public Item? Next;
	}

	private const int Items = 3000;
	private static readonly Item?[] s_items = new Item?[2 * Items];

	private sealed class Late
	{
		public int Index;
		public int Check;
		public Late? Next;
		// nearly a whole cell of the largest class, so that the blocks that are free are used up soon
		public long[]? Fill;
	}

	private static Late? s_late;

	// two sizes, 32 bytes apart: two classes of cells on every target
	private const int FirstLength = 2;
	private const int SecondLength = 6;
	private const int Firsts = 60000;
	private const int FirstsKept = 2000;
	// behind those, one in so many of the next ones stays: alone in its block, which must not go to the
	// pool. Only near the front, because one such object keeps its whole chunk from being given back.
	private const int FirstsApart = 3000;
	private const int FirstsApartEnd = 10000;
	private const int Seconds = 44000;
	private const int Samples = 64;

	private static readonly long[]?[] s_first = new long[]?[Firsts];
	private static readonly long[]?[] s_second = new long[]?[Seconds];
	// addresses as numbers, in an array the collector does not read
	private static readonly long[] s_firstAddresses = new long[Samples];
	private static readonly long[] s_secondAddresses = new long[Samples];

	private static int Main()
	{
		int atStart = Blocks(0);

		// 1. every size, on both sides of the limit
		bool cleared = true;
		for (int length = 0; length <= MostLength; ++length)
		{
			for (int k = 0; k < Each; ++k) cleared &= NewSized(length, k, 1);
		}
		GC.Collect();
		Console.WriteLine("arrays of 0 to 700 bytes: new ones cleared: " + cleared + ", after a collection: " + (SizedAreIntact(1, 1) ? "intact" : "DAMAGED")
			+ ", more blocks than at the start: " + (Blocks(0) > atStart));

		// 2. every second one dies, and others take the cells
		for (int i = 1; i < s_sized.Length; i += 2) s_sized[i] = null;
		GC.Collect();
		GC.Collect();
		cleared = true;
		for (int length = 0; length <= MostLength; ++length)
		{
			for (int k = 1; k < Each; k += 2) cleared &= NewSized(length, k, 2);
		}
		GC.Collect();
		Console.WriteLine("every second array replaced: new ones cleared: " + cleared + ", after a collection: " + (SizedAreIntact(1, 2) ? "intact" : "DAMAGED"));

		// 3. more objects of one size than a block holds
		int before = Blocks(0) - Pool();
		for (int i = 0; i < Items; ++i) s_items[i] = NewItem(i);
		GC.Collect();
		Console.WriteLine("3000 objects of one size: " + (ItemsAreIntact(Items) ? "intact" : "DAMAGED") + ", more blocks in use: " + (Blocks(0) - Pool() > before));
		for (int i = 0; i < Items; i += 2) s_items[i] = null;
		GC.Collect();
		for (int i = 0; i < Items; i += 2) s_items[i] = NewItem(i);
		for (int i = Items; i < 2 * Items; ++i) s_items[i] = NewItem(i);
		GC.Collect();
		Console.WriteLine("half of them replaced and 3000 more: " + (ItemsAreIntact(2 * Items) ? "intact" : "DAMAGED"));

		// 4. an array that only an address inside it keeps
		bool inside = true;
		bool onePast = true;
		int[] lengths = { 1, 2, 7, 24, 40, 100, 200, 333, 450, 470, 500, 520, 600, 5000, 70000 };
		bool scans = ScansStacks() == 1;
		for (int i = 0; i < lengths.Length; ++i)
		{
			inside &= KeptByAddressInside(lengths[i]);
			if (scans) onePast &= KeptByAddressOnePast(lengths[i]);
		}
		Console.WriteLine("arrays kept by an address inside them: " + (inside ? "intact" : "DAMAGED"));
		Console.WriteLine("arrays kept by the address one past their end, where stacks are scanned: " + (onePast ? "intact" : "DAMAGED"));

		// 5. blocks that change their size, and memory that is given back
		if (GivesBack() == 1) GiveBack();
		else
		{
			Console.WriteLine("a second size in the blocks of the first: not in a stress build");
			Console.WriteLine("one collection after the second size died: not in a stress build");
			Console.WriteLine("two collections after it died: not in a stress build");
		}

		// 6. no memory for a new chunk: the blocks and cells that are free are handed out, then the allocation fails
		bool thrown = false;
		int late = 0;
		Blocks(1);
		try
		{
			for (; late < 4000000; ++late) s_late = NewLate(late, s_late);
		}
		catch (OutOfMemoryException)
		{
			thrown = true;
		}
		Blocks(0);
		GC.Collect();
		Console.WriteLine("no memory for a new chunk: OutOfMemoryException " + thrown + ", objects before it: " + (LateAreIntact(late) ? "intact" : "DAMAGED"));
		Console.WriteLine("everything kept: " + (SizedAreIntact(1, 2) && ItemsAreIntact(2 * Items) ? "intact" : "DAMAGED"));

		// as it was: the same allocations work
		for (int i = 0; i < 2000; ++i) s_late = NewLate(late + i, s_late);
		GC.Collect();
		Console.WriteLine("allocation afterwards: " + (LateAreIntact(late + 2000) ? "works" : "FAILS"));
		return 0;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void GiveBack()
	{
		// some megabytes of one size
		for (int i = 0; i < Firsts; ++i) s_first[i] = NewLongs(FirstLength, i);
		GC.Collect();
		int blocksFirst = Blocks(0);
		NoteAddresses(s_first, FirstsKept, s_firstAddresses);

		// all but the first 2000 and a few that are left alone in their blocks die, and as many bytes of
		// another size take the blocks that are empty
		for (int i = FirstsKept; i < Firsts; ++i)
		{
			if (i % FirstsApart != 0 || i >= FirstsApartEnd) s_first[i] = null;
		}
		GC.Collect();
		for (int i = 0; i < Seconds; ++i) s_second[i] = NewLongs(SecondLength, i);
		GC.Collect();
		int blocksSecond = Blocks(0);
		bool intact = LongsAreIntact(s_first, FirstsKept, FirstLength) && LongsAreIntact(s_second, Seconds, SecondLength) && ApartAreIntact();
		// an address of a dead object of the first size: in a block still, whatever is there now
		int inBlocks = Samples - Count(s_firstAddresses, 0);
		Console.WriteLine("a second size in the blocks of the first: both " + (intact ? "intact" : "DAMAGED")
			+ ", no more than a quarter more blocks: " + (blocksSecond <= blocksFirst + blocksFirst / 4 + 16)
			+ ", addresses of the dead lead into blocks: " + (inBlocks >= Samples - 8));

		// the second size dies. Chunks that were empty before go first, so that only its own are counted.
		GC.Collect();
		GC.Collect();
		NoteAddresses(s_second, 0, s_secondAddresses);
		int chunks = Chunks();
		for (int i = 0; i < Seconds; ++i) s_second[i] = null;
		Scrub();
		GC.Collect();
		int chunksAfterOne = Chunks();
		int holdNothing = Count(s_secondAddresses, 1);
		Console.WriteLine("one collection after the second size died: every chunk still there: " + (chunksAfterOne == chunks)
			+ ", its addresses lead into blocks that hold nothing: " + (holdNothing >= Samples - 8));

		GC.Collect();
		int chunksAfterTwo = Chunks();
		int noObject = Samples - Count(s_secondAddresses, 2);
		int gone = Count(s_secondAddresses, 0);
		Console.WriteLine("two collections after it died: chunks given back: " + (chunks - chunksAfterTwo >= 2)
			+ ", its addresses lead to no object: " + (noObject >= Samples - 8) + ", a quarter of them to nothing at all: " + (gone >= Samples / 4)
			+ ", what was kept of the first size: " + (LongsAreIntact(s_first, FirstsKept, FirstLength) && ApartAreIntact() ? "intact" : "DAMAGED"));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ApartAreIntact()
	{
		for (int i = FirstsApart; i < FirstsApartEnd; i += FirstsApart)
		{
			long[]? longs = s_first[i];
			if (longs == null || longs.Length != FirstLength || longs[0] != i * 5L + FirstLength || longs[FirstLength - 1] != ~(long)i << 20) return false;
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long[] NewLongs(int length, int index)
	{
		var longs = new long[length];
		longs[0] = index * 5L + length;
		longs[length - 1] ^= ~(long)index << 20;
		return longs;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool LongsAreIntact(long[]?[] all, int count, int length)
	{
		for (int i = 0; i < count; ++i)
		{
			long[]? longs = all[i];
			if (longs == null || longs.Length != length) return false;
			long first = i * 5L + length;
			if (length == 1 ? longs[0] != (first ^ (~(long)i << 20)) : (longs[0] != first || longs[length - 1] != ~(long)i << 20)) return false;
		}
		return true;
	}

	// the addresses of 64 of the objects from that index on, evenly spread
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static unsafe void NoteAddresses(long[]?[] all, int from, long[] addresses)
	{
		int step = (all.Length - from) / Samples;
		for (int i = 0; i < Samples; ++i)
		{
			addresses[i] = (long)(nint)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(all[from + i * step]!));
		}
	}

	// how many of the addresses the collector answers that way
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Count(long[] addresses, int answer)
	{
		int count = 0;
		for (int i = 0; i < addresses.Length; ++i)
		{
			if (Address((nint)addresses[i]) == answer) count += 1;
		}
		return count;
	}

	// overwrites what the methods above left on the stack, where the collector reads it word by word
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

	private static byte Pattern(int length, int k, int round, int at)
	{
		return (byte)(length * 31 + k * 7 + round * 101 + at * 13 + 5);
	}

	// false when the new array is not all zero
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool NewSized(int length, int k, int round)
	{
		var array = new byte[length];
		bool cleared = true;
		for (int at = 0; at < length; ++at)
		{
			if (array[at] != 0) cleared = false;
			array[at] = Pattern(length, k, round, at);
		}
		s_sized[length * Each + k] = array;
		return cleared;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool SizedAreIntact(int evenRound, int oddRound)
	{
		for (int length = 0; length <= MostLength; ++length)
		{
			for (int k = 0; k < Each; ++k)
			{
				byte[]? array = s_sized[length * Each + k];
				int round = (length * Each + k) % 2 == 0 ? evenRound : oddRound;
				if (array == null || array.Length != length) return false;
				for (int at = 0; at < length; ++at)
				{
					if (array[at] != Pattern(length, k, round, at)) return false;
				}
			}
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Item NewItem(int index)
	{
		var item = new Item();
		item.Index = index;
		item.Check = ~(long)index * 3;
		item.Next = index == 0 ? null : s_items[index - 1];
		return item;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ItemsAreIntact(int count)
	{
		for (int i = 0; i < count; ++i)
		{
			Item? item = s_items[i];
			if (item == null || item.Index != i || item.Check != ~(long)i * 3) return false;
			// the neighbour as it was when the item was made, which may be dead for everyone else
			if (i != 0 && (item.Next == null || item.Next.Index != i - 1)) return false;
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Late NewLate(int index, Late? next)
	{
		var fill = new long[50];
		fill[49] = index;
		var late = new Late();
		late.Fill = fill;
		late.Index = index;
		late.Check = ~index;
		late.Next = next;
		return late;
	}

	// the list from its newest object down to the first
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool LateAreIntact(int count)
	{
		int index = count;
		for (Late? late = s_late; late != null; late = late.Next)
		{
			index -= 1;
			if (late.Index != index || late.Check != ~index || late.Fill == null || late.Fill.Length != 50 || late.Fill[49] != index) return false;
		}
		return index == 0;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ref byte MiddleOfNew(int length)
	{
		var array = new byte[length];
		for (int at = 0; at < length; ++at) array[at] = Pattern(length, 3, 9, at);
		return ref array[length / 2];
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ref byte OnePastNew(int length)
	{
		var array = new byte[length];
		for (int at = 0; at < length; ++at) array[at] = Pattern(length, 4, 9, at);
		return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(array), length);
	}

	// other arrays of the same size come and go, so that a cell that was given up is used again
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Churn(int length)
	{
		int sum = 0;
		for (int round = 0; round < 3; ++round)
		{
			for (int i = 0; i < 40; ++i)
			{
				var other = new byte[length];
				for (int at = 0; at < length; at += 64) other[at] = 0xEE;
				sum += other.Length;
			}
			GC.Collect();
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool KeptByAddressInside(int length)
	{
		ref byte middle = ref MiddleOfNew(length);
		Churn(length);
		for (int at = 0; at < length; ++at)
		{
			if (Unsafe.Add(ref middle, at - length / 2) != Pattern(length, 3, 9, at)) return false;
		}
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool KeptByAddressOnePast(int length)
	{
		ref byte end = ref OnePastNew(length);
		Churn(length);
		for (int at = 0; at < length; ++at)
		{
			if (Unsafe.Add(ref end, at - length) != Pattern(length, 4, 9, at)) return false;
		}
		return true;
	}
}