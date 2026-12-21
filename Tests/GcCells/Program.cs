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
 * The runtime is built with IL2X_GC_TEST_DIRECTORY_OOM (IL2XDefines of the project), which adds the
 * functions below. The negative control is a build with IL2X_GC_NEG_CELL_LOOKUP as well, in which every
 * eighth cell of a block is not found: its object is freed while the program uses it.
 */
internal static class Program
{
	// how many blocks of cells there are; with refuse other than 0 no new block is made until an
	// allocation has failed because of it, or 0 is passed
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_cell_blocks", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Blocks(int refuse);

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

	private static readonly byte[]?[] s_late = new byte[]?[20000];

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
		int before = Blocks(0);
		for (int i = 0; i < Items; ++i) s_items[i] = NewItem(i);
		GC.Collect();
		Console.WriteLine("3000 objects of one size: " + (ItemsAreIntact(Items) ? "intact" : "DAMAGED") + ", more blocks: " + (Blocks(0) > before));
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

		// 5. no memory for a new block: the cells that are free are handed out, then the allocation fails
		bool thrown = false;
		int late = 0;
		Blocks(1);
		try
		{
			for (; late < s_late.Length; ++late) s_late[late] = NewLate(late);
		}
		catch (OutOfMemoryException)
		{
			thrown = true;
		}
		Blocks(0);
		GC.Collect();
		bool lateIntact = true;
		for (int i = 0; i < late; ++i) lateIntact &= IsLate(s_late[i], i);
		Console.WriteLine("no memory for a new block: OutOfMemoryException " + thrown + ", objects before it: " + (lateIntact ? "intact" : "DAMAGED"));
		Console.WriteLine("everything kept: " + (SizedAreIntact(1, 2) && ItemsAreIntact(2 * Items) ? "intact" : "DAMAGED"));

		// as it was: the same allocations work
		bool works = true;
		for (int i = 0; i < 2000 && late + i < s_late.Length; ++i)
		{
			s_late[late + i] = NewLate(late + i);
		}
		GC.Collect();
		for (int i = 0; i < 2000 && late + i < s_late.Length; ++i) works &= IsLate(s_late[late + i], late + i);
		Console.WriteLine("allocation afterwards: " + (works ? "works" : "FAILS"));
		return 0;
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
	private static byte[] NewLate(int index)
	{
		var array = new byte[24];
		array[0] = (byte)index;
		array[11] = (byte)(index >> 8);
		array[23] = (byte)~index;
		return array;
	}

	private static bool IsLate(byte[]? array, int index)
	{
		return array != null && array.Length == 24 && array[0] == (byte)index && array[11] == (byte)(index >> 8) && array[23] == (byte)~index;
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