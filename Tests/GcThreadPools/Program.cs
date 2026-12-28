using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

/*
 * PortableGC gives every thread blocks of cells of its own, one for each size of small objects, and a
 * thread takes its objects from them without the lock of the heap. A thread has such a block only until
 * the next collection, which takes the blocks of every thread back while the threads are stopped, and a
 * thread that ends gives its blocks back itself.
 *
 * The program has threads that end one after the other, each with a few objects that stay: the cells
 * their blocks have left must go to the next thread, so the heap grows by the objects and not by a block
 * for every thread. It has threads that make objects of several sizes at the same time, while the first
 * thread collects: every new object must be cleared, and every object a thread kept must be what the
 * thread wrote (two threads that were handed the same cell would overwrite each other). Collections must
 * come by themselves while threads only allocate. A thread that waits through collections with blocks in
 * its hand goes on with new blocks and finds its objects. And GC.GetTotalMemory must count what a thread
 * that has ended made, though that thread never told the heap about each object.
 *
 * The runtime is built with IL2X_GC_TEST_DIRECTORY_OOM (IL2XDefines of the project), which adds the
 * function below and has the collector compare, before every mark, the bits of its blocks with its
 * counts, and check that no thread has a block and that no block with a free cell is out of the lists.
 * The negative controls are builds with one more define: IL2X_GC_NEG_POOL_DETACH (a thread that ends
 * keeps its blocks: the first line says how many blocks the heap grew by), IL2X_GC_NEG_POOL_KEPT (a
 * collection leaves the threads their blocks) and IL2X_GC_NEG_POOL_COUNTS (a collection forgets what the
 * threads have made since they last told the heap); the last two end the program in the check.
 */
internal static class Program
{
	// how many blocks of cells there are; with refuse other than 0 no new chunk of blocks is asked for
	[DllImport("il2x_gc_portable", EntryPoint = "il2x_gc_test_cell_blocks", CallingConvention = CallingConvention.Cdecl)]
	private static extern int Blocks(int refuse);

	private sealed class Node
	{
		public int Thread;
		public int Number;
		public long Check;
		public byte[]? Bytes;
		public long[]? Longs;
	}

	private static int s_notCleared;
	private static int s_wrong;

	private static long CheckOf(int thread, int number) => ((long)thread << 40) ^ (number * 0x9E3779B1L) ^ 0x5A5A5A5A5AL;

	// A node with two arrays of changing lengths: cells of a dozen sizes. Counts what was not zero when it was new.
	private static Node Make(int thread, int number, ref int notCleared)
	{
		var node = new Node();
		if (node.Thread != 0 || node.Number != 0 || node.Check != 0 || node.Bytes != null || node.Longs != null) notCleared++;
		var bytes = new byte[24 + (number & 3) * 16];
		for (int i = 0; i < bytes.Length; i++)
		{
			if (bytes[i] != 0) notCleared++;
		}
		var longs = new long[6 + (number & 7) * 2];
		for (int i = 0; i < longs.Length; i++)
		{
			if (longs[i] != 0) notCleared++;
		}

		long check = CheckOf(thread, number);
		node.Thread = thread;
		node.Number = number;
		node.Check = check;
		for (int i = 0; i < bytes.Length; i++) bytes[i] = (byte)(check + i);
		for (int i = 0; i < longs.Length; i++) longs[i] = check + i;
		node.Bytes = bytes;
		node.Longs = longs;
		return node;
	}

	private static bool Right(Node? node, int thread, int number)
	{
		if (node == null || node.Thread != thread || node.Number != number) return false;
		long check = CheckOf(thread, number);
		byte[]? bytes = node.Bytes;
		long[]? longs = node.Longs;
		if (node.Check != check || bytes == null || longs == null) return false;
		if (bytes.Length != 24 + (number & 3) * 16 || longs.Length != 6 + (number & 7) * 2) return false;
		for (int i = 0; i < bytes.Length; i++)
		{
			if (bytes[i] != (byte)(check + i)) return false;
		}
		for (int i = 0; i < longs.Length; i++)
		{
			if (longs[i] != check + i) return false;
		}
		return true;
	}

	// Threads that end, one after the other, each with a few objects that stay.

	private const int PerEnder = 8;
	private static Node?[] s_ended = new Node?[0];

	private static void Ender(int thread)
	{
		int notCleared = 0;
		for (int i = 0; i < PerEnder; i++) s_ended[thread * PerEnder + i] = Make(1000 + thread, i, ref notCleared);
		Interlocked.Add(ref s_notCleared, notCleared);
	}

	private static void RunEnder(int thread)
	{
		var ender = new Thread(() => Ender(thread));
		ender.Start();
		ender.Join();
	}

	private static void ThreadsThatEnd()
	{
		int enders = GC.StressActive ? 40 : 300;
		s_ended = new Node?[enders * PerEnder];
		// the first one outside the count: what starting a thread needs once is there afterwards
		RunEnder(0);
		int before = Blocks(0);
		for (int thread = 1; thread < enders; thread++) RunEnder(thread);
		int grown = Blocks(0) - before;

		int wrong = 0;
		for (int i = 0; i < s_ended.Length; i++)
		{
			if (!Right(s_ended[i], 1000 + i / PerEnder, i % PerEnder)) wrong++;
		}
		// The objects that stay fill about ten blocks. A thread that kept its blocks would leave one of each size it used behind.
		Console.WriteLine("threads that end leave the cells of their blocks to the next: " + (grown <= 64 ? "True" : "False, the heap grew by " + grown + " blocks"));
		Console.WriteLine("their objects are what they wrote: " + (wrong == 0 ? "True" : "False, " + wrong + " are not"));
	}

	// Threads that make objects at the same time, while this thread makes some and collects.

	private const int Workers = 6;
	private static readonly Node?[]?[] s_kept = new Node?[]?[Workers];
	private static int s_rounds;

	private static void Worker(int thread)
	{
		Node?[] kept = s_kept[thread]!;
		int notCleared = 0;
		int wrong = 0;
		for (int number = 0; number < s_rounds; number++)
		{
			Node node = Make(thread + 1, number, ref notCleared);
			if ((number & 7) == 0) kept[number >> 3] = node;
			// read once more a little later: another thread with the same cell would have written by now
			else if ((number & 7) == 5 && !Right(kept[number >> 3], thread + 1, number & ~7)) wrong++;
		}
		for (int i = 0; i < kept.Length; i++)
		{
			if (!Right(kept[i], thread + 1, i << 3)) wrong++;
		}
		Interlocked.Add(ref s_notCleared, notCleared);
		Interlocked.Add(ref s_wrong, wrong);
	}

	private static void ThreadsAtOnce()
	{
		s_rounds = GC.StressActive ? 64 : 24000;
		var workers = new Thread[Workers];
		for (int thread = 0; thread < Workers; thread++)
		{
			s_kept[thread] = new Node?[(s_rounds + 7) >> 3];
			int number = thread;
			workers[thread] = new Thread(() => Worker(number));
		}
		for (int thread = 0; thread < Workers; thread++) workers[thread].Start();

		// this thread: objects of the same sizes, and collections the others have to stop for
		int mine = s_rounds / 4;
		var own = new Node?[mine];
		int notCleared = 0;
		for (int number = 0; number < mine; number++)
		{
			own[number] = Make(100, number, ref notCleared);
			if (number % (mine / 8) == 0) GC.Collect();
		}
		for (int thread = 0; thread < Workers; thread++) workers[thread].Join();
		GC.Collect();

		int wrong = Volatile.Read(ref s_wrong);
		for (int number = 0; number < mine; number++)
		{
			if (!Right(own[number], 100, number)) wrong++;
		}
		for (int thread = 0; thread < Workers; thread++)
		{
			Node?[] kept = s_kept[thread]!;
			for (int i = 0; i < kept.Length; i++)
			{
				if (!Right(kept[i], thread + 1, i << 3)) wrong++;
			}
		}
		notCleared += Volatile.Read(ref s_notCleared);
		Console.WriteLine("new objects of threads that allocate at once are cleared: " + (notCleared == 0 ? "True" : "False, " + notCleared + " values were not zero"));
		Console.WriteLine("the objects they kept are what they wrote: " + (wrong == 0 ? "True" : "False, " + wrong + " are not"));
	}

	// Threads that only allocate: nobody asks for a collection.

	private static void Waster()
	{
		int notCleared = 0;
		int rounds = s_rounds * 4;
		for (int number = 0; number < rounds; number++) Make(200, number, ref notCleared);
		Interlocked.Add(ref s_notCleared, notCleared);
	}

	private static void CollectionsByThemselves()
	{
		ulong before = GC.CollectionCount();
		var wasters = new Thread[4];
		for (int i = 0; i < wasters.Length; i++)
		{
			wasters[i] = new Thread(Waster);
			wasters[i].Start();
		}
		for (int i = 0; i < wasters.Length; i++) wasters[i].Join();
		ulong collections = GC.CollectionCount() - before;
		// four threads make some 80 MB together, and nothing of it stays
		Console.WriteLine("collections come while threads allocate: " + (collections >= 8 ? "True" : "False, there were " + collections));
	}

	// A thread that waits through collections with blocks in its hand.

	private static readonly ManualResetEvent s_holds = new ManualResetEvent(false);
	private static readonly ManualResetEvent s_goOn = new ManualResetEvent(false);
	private const int Held = 400;
	private static readonly Node?[] s_held = new Node?[2 * Held];
	private static int s_heldWrong;

	private static void Holder()
	{
		int notCleared = 0;
		for (int number = 0; number < Held; number++) s_held[number] = Make(300, number, ref notCleared);
		s_holds.Set();
		s_goOn.WaitOne();
		for (int number = Held; number < 2 * Held; number++) s_held[number] = Make(300, number, ref notCleared);
		int wrong = 0;
		for (int number = 0; number < 2 * Held; number++)
		{
			if (!Right(s_held[number], 300, number)) wrong++;
		}
		Interlocked.Add(ref s_notCleared, notCleared);
		Volatile.Write(ref s_heldWrong, wrong);
	}

	private static void ThreadThatWaits()
	{
		int clearedBefore = Volatile.Read(ref s_notCleared);
		var holder = new Thread(Holder);
		holder.Start();
		s_holds.WaitOne();
		GC.Collect();
		GC.Collect();
		// objects of the same sizes, which may go into the blocks the waiting thread had
		var own = new Node?[Held];
		int notCleared = 0;
		for (int number = 0; number < Held; number++) own[number] = Make(301, number, ref notCleared);
		GC.Collect();
		s_goOn.Set();
		holder.Join();

		int wrong = Volatile.Read(ref s_heldWrong);
		for (int number = 0; number < Held; number++)
		{
			if (!Right(own[number], 301, number)) wrong++;
		}
		for (int number = 0; number < 2 * Held; number++)
		{
			if (!Right(s_held[number], 300, number)) wrong++;
		}
		notCleared += Volatile.Read(ref s_notCleared) - clearedBefore;
		Console.WriteLine("a thread that waits through collections finds its objects: " + (wrong == 0 && notCleared == 0 ? "True" : "False, " + wrong + " objects are wrong and " + notCleared + " values were not zero"));
	}

	// What a thread that has ended made is part of the heap.

	private static long[]?[] s_counted = new long[]?[0];

	private static void Counted()
	{
		long[]?[] counted = s_counted;
		for (int i = 0; i < counted.Length; i++) counted[i] = new long[8];
	}

	private static void HeapCounts()
	{
		int arrays = GC.StressActive ? 400 : 20000;
		s_counted = new long[]?[arrays];
		var counter = new Thread(Counted);
		GC.Collect();
		GC.Collect();
		long before = GC.GetTotalMemory(false);
		counter.Start();
		counter.Join();
		long grown = GC.GetTotalMemory(false) - before;
		// 64 bytes of numbers in each array; half of that as the limit, since a collection in between may free something else
		Console.WriteLine("the heap counts what a thread that has ended made: " + (grown >= arrays * 32L ? "True" : "False, it grew by " + grown + " bytes for " + arrays + " arrays"));
	}

	private static void Main()
	{
		ThreadsThatEnd();
		ThreadsAtOnce();
		CollectionsByThemselves();
		ThreadThatWaits();
		HeapCounts();
	}
}
