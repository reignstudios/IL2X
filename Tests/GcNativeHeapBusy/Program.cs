using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// Threads that spend their time in malloc and free of native code, inside a function marked
// [SuppressGCTransition], while the main thread collects. Such a call does not tell the collector that the
// thread left compiled code, so a collection meets a thread that may be in the middle of the C library's heap,
// holding its lock. The collector takes memory from that heap and gives memory back to it; when it does either
// at the wrong moment, the program hangs. The program has to end.
//
// The native code is HeapBusyNative.c of this directory, which the test runner builds with the compiler of the
// run and links into the program.
internal static class Program
{
	private const string Library = "HeapBusyNative";
	private const int Collections = 30;
	private const int Workers = 2;
	private const int PerCall = 1000;

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	[SuppressGCTransition]
	private static extern int heap_busy_rounds(int count);

	private static volatile int s_stop;
	private static volatile int s_callsFirst;
	private static volatile int s_callsSecond;
	private static int s_calls;
	private static long s_incomplete;
	private static int s_ended;

	private static void WorkFirst() => Work(0);
	private static void WorkSecond() => Work(1);

	private static void Work(int which)
	{
		int calls = 0;
		long incomplete = 0;
		while (s_stop == 0)
		{
			incomplete += PerCall - heap_busy_rounds(PerCall);
			calls++;
			if (which == 0) s_callsFirst = calls;
			else s_callsSecond = calls;
		}
		Interlocked.Add(ref s_calls, calls);
		Interlocked.Add(ref s_incomplete, incomplete);
		Interlocked.Increment(ref s_ended);
	}

	// objects of many sizes: the collector takes each from the heap of the C library and gives it back
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Garbage(int round)
	{
		int total = 0;
		for (int i = 0; i < 300; i++)
		{
			var bytes = new byte[8 + (i % 61) * 24];
			bytes[0] = (byte)round;
			total += bytes.Length;
		}
		return total;
	}

	private static void Main()
	{
		var threads = new[] { new Thread(WorkFirst), new Thread(WorkSecond) };
		foreach (Thread thread in threads) thread.Start();

		int collections = 0;
		for (int round = 0; round < Collections; round++)
		{
			// both threads have been through the native function since the last collection
			int first = s_callsFirst;
			int second = s_callsSecond;
			while (s_callsFirst == first || s_callsSecond == second) Thread.Sleep(1);

			Garbage(round);
			GC.Collect();
			collections++;
		}

		s_stop = 1;
		foreach (Thread thread in threads) thread.Join();

		Console.WriteLine("collections while " + Workers + " threads were in malloc and free of native code: " + collections);
		Console.WriteLine("each thread called the native function between the collections: " + (s_calls >= Collections * Workers));
		Console.WriteLine("blocks of native memory that did not hold what was written: " + s_incomplete);
		Console.WriteLine("threads that ended: " + s_ended);
	}
}
