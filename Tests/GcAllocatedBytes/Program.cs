using System;
using System.Threading;

// GC.GetAllocatedBytesForCurrentThread: the bytes of all objects the calling thread has created. How many
// bytes an object counts for differs between the collectors, so the test only says what holds for all of
// them: the count grows by at least the bytes of what was created, never falls, and is one for each thread.
internal static class Program
{
	private static byte[][]? s_kept;
	private static object? s_one;

	private static long Create(int count, int size)
	{
		long before = GC.GetAllocatedBytesForCurrentThread();
		var kept = new byte[count][];
		for (int i = 0; i != count; ++i) kept[i] = new byte[size];
		s_kept = kept;
		return GC.GetAllocatedBytesForCurrentThread() - before;
	}

	private static int Main()
	{
		long start = GC.GetAllocatedBytesForCurrentThread();
		Console.WriteLine("at the start: " + (start >= 0));

		// small objects, each in a cell of the collector
		long small = Create(1000, 100);
		Console.WriteLine("1000 arrays of 100 bytes: " + (small >= 1000 * 100) + " " + (small < 1000 * 100 * 4));

		// one object; not the first of its class, which can bring more with it (the Java target loads the class then)
		s_one = new object();
		long before = GC.GetAllocatedBytesForCurrentThread();
		s_one = new object();
		long one = GC.GetAllocatedBytesForCurrentThread() - before;
		Console.WriteLine("one object: " + (one > 0) + " " + (one <= 64));

		// large objects, each in memory of its own
		long large = Create(4, 1 << 20);
		Console.WriteLine("4 arrays of a megabyte: " + (large >= 4 << 20) + " " + (large < 5 << 20));

		// nothing created, nothing counted
		before = GC.GetAllocatedBytesForCurrentThread();
		int sum = 0;
		for (int i = 0; i != 1000; ++i) sum += s_kept![i & 3].Length & 1;
		Console.WriteLine("nothing created: " + (GC.GetAllocatedBytesForCurrentThread() - before) + " " + sum);

		// what a collection frees is not taken off
		before = GC.GetAllocatedBytesForCurrentThread();
		s_kept = null;
		GC.Collect();
		Console.WriteLine("after a collection: " + (GC.GetAllocatedBytesForCurrentThread() >= before));

		// each thread has its own count
		long ofThread = -1, threadStart = -1;
		before = GC.GetAllocatedBytesForCurrentThread();
		var thread = new Thread(() =>
		{
			threadStart = GC.GetAllocatedBytesForCurrentThread();
			ofThread = Create(2000, 1000);
		});
		thread.Start();
		thread.Join();
		long mine = GC.GetAllocatedBytesForCurrentThread() - before;
		Console.WriteLine("the thread: " + (ofThread >= 2000 * 1000) + ", it began below what this thread had: " + (threadStart < before));
		Console.WriteLine("this thread meanwhile: " + (mine < 100 * 1000));

		// and this thread goes on counting
		long again = Create(100, 100);
		Console.WriteLine("100 arrays of 100 bytes: " + (again >= 100 * 100));
		return 0;
	}
}
