using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/*
 * PortableGC finds an object through its page directory only: a node for every page the object lies on.
 * The nodes come from the C library. An allocation that gets no memory for one used to hand out the object
 * all the same; the collector never marked it and freed it while the program used it. Such an allocation
 * throws OutOfMemoryException now, after a collection (which sets nodes free) and a second try.
 *
 * The program cannot make the C library run out of memory, so its runtime is built with
 * IL2X_GC_TEST_DIRECTORY_OOM (IL2XDefines of the project), which adds the function below.
 * The negative control is a build with IL2X_GC_NEG_DIRECTORY_OOM as well, which keeps the object as before:
 * no exception, and under --gc-stress the objects read as poison after the next collection.
 *
 * Only a large object is in the page directory: a small one lies in a block of cells (the test GcCells),
 * so every object of this program is an array of more than 512 bytes.
 */
internal static class Program
{
	/*
	 * nth above 0: from the nth node on that an allocation asks for, it gets none. nth below 0: it gets none
	 * whenever no node is free, which is when the C library would be asked. Both until an allocation has
	 * failed because of it. 0 switches it off. Returns how many allocations got their nodes only after the
	 * collection that is made for them.
	 */
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_directory_oom", CallingConvention = CallingConvention.Cdecl)]
	private static extern int RefuseNodes(int nth);

	// 640 bytes of elements: a large object on one page, or on two
	private const int NodeLength = 80;

	private const int KeptNodes = 1000;
	private const int KeptArrays = 4;
	private const int ArrayLength = 20000;
	private const int GarbageNodes = 4000;
	private const int LateNodes = 1000;

	private static readonly long[]?[] s_nodes = new long[]?[KeptNodes];
	private static readonly byte[]?[] s_arrays = new byte[]?[KeptArrays];
	private static readonly long[]?[] s_late = new long[]?[LateNodes];
	private static readonly long[]?[] s_garbage = new long[]?[GarbageNodes];

	// what an allocation handed out although it should have thrown: only in the negative control
	private static long[]? s_handedOut;
	private static byte[]? s_handedOutArray;

	private static int Main()
	{
		Fill();
		Console.WriteLine("kept objects before: " + (KeptAreIntact() ? "intact" : "DAMAGED"));

		// 1. an object of one page or two, and not even the first node for it
		bool thrown = false;
		RefuseNodes(1);
		try
		{
			s_handedOut = NewNode(12345);
		}
		catch (OutOfMemoryException)
		{
			thrown = true;
		}
		RefuseNodes(0);
		Console.WriteLine("object of 640 bytes, no node for it: OutOfMemoryException " + thrown);

		// 2. an array over 17 pages: it is in the directory under its first page when the third node is refused
		thrown = false;
		RefuseNodes(3);
		try
		{
			s_handedOutArray = NewArray(64 * 1024, 0xAB);
		}
		catch (OutOfMemoryException)
		{
			thrown = true;
		}
		RefuseNodes(0);
		Console.WriteLine("large array, no third node for it: OutOfMemoryException " + thrown);

		// 3. no node from the C library, but garbage whose nodes a collection sets free. The garbage is held
		// until here, so that its nodes are still in the directory: without --gc-stress the first allocation
		// finds no node, collects and tries again; with it every allocation collects before it begins.
		// Each object is let go by itself: a stale word on the stack can then keep one of them, not all.
		GC.Collect();
		for (int i = 0; i < GarbageNodes; i++) s_garbage[i] = NewNode(i);
		for (int i = 0; i < GarbageNodes; i++) s_garbage[i] = null;
		thrown = false;
		int allocated = 0;
		int retriedBefore = RefuseNodes(-1);
		try
		{
			for (; allocated < LateNodes; allocated++) s_late[allocated] = NewNode(allocated * 3 + 2);
		}
		catch (OutOfMemoryException)
		{
			thrown = true;
		}
		int retried = RefuseNodes(0) - retriedBefore;
		Console.WriteLine("objects while the C library has no node: " + allocated + " of " + LateNodes + ", OutOfMemoryException " + thrown);
		Console.WriteLine("allocations that needed a collection and a second try: " + (retried > 0 ? "some" : "none"));

		GC.Collect();
		bool lateIntact = true;
		for (int i = 0; i < allocated; i++)
		{
			if (!IsNode(s_late[i], i * 3 + 2)) lateIntact = false;
		}
		Console.WriteLine("kept objects after: " + (KeptAreIntact() && lateIntact ? "intact" : "DAMAGED"));

		// everything is as it was: the same allocations work
		long[] again = NewNode(777);
		byte[] arrayAgain = NewArray(64 * 1024, 0x5C);
		GC.Collect();
		bool works = IsNode(again, 777) && arrayAgain.Length == 64 * 1024 && arrayAgain[0] == 0x5C && arrayAgain[64 * 1024 - 1] == 0x5C;
		Console.WriteLine("allocation afterwards: " + (works ? "works" : "FAILS"));

		if (s_handedOut != null || s_handedOutArray != null)
		{
			// other objects of the same sizes, so that memory that was freed is used again
			for (int round = 0; round < 4; round++)
			{
				for (int i = 0; i < LateNodes; i++) s_late[i] = NewNode(-1);
				s_arrays[round] = NewArray(64 * 1024, 0x11);
			}
			GC.Collect();
			bool intact = s_handedOut == null || IsNode(s_handedOut, 12345);
			if (s_handedOutArray != null)
			{
				for (int i = 0; i < s_handedOutArray.Length; i++)
					if (s_handedOutArray[i] != 0xAB) intact = false;
			}
			Console.WriteLine("objects that were handed out without a node: " + (intact ? "intact" : "LOST"));
		}
		return 0;
	}

	private static void Fill()
	{
		for (int i = 0; i < KeptNodes; i++) s_nodes[i] = NewNode(i * 7 + 1);
		for (int i = 0; i < KeptArrays; i++) s_arrays[i] = NewArray(ArrayLength, (byte)(i + 1));
	}

	private static bool KeptAreIntact()
	{
		for (int i = 0; i < KeptNodes; i++)
		{
			if (!IsNode(s_nodes[i], i * 7 + 1)) return false;
		}
		for (int i = 0; i < KeptArrays; i++)
		{
			byte[]? array = s_arrays[i];
			if (array == null || array.Length != ArrayLength) return false;
			for (int k = 0; k < array.Length; k++)
				if (array[k] != (byte)(i + 1)) return false;
		}
		return true;
	}


	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long[] NewNode(int value)
	{
		var node = new long[NodeLength];
		node[0] = value;
		node[NodeLength - 1] = ~(long)value;
		return node;
	}

	private static bool IsNode(long[]? node, int value)
	{
		return node != null && node.Length == NodeLength && node[0] == value && node[NodeLength - 1] == ~(long)value;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static byte[] NewArray(int length, byte value)
	{
		var array = new byte[length];
		for (int i = 0; i < array.Length; i++) array[i] = value;
		return array;
	}
}
