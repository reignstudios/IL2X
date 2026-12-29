using System;
using System.Runtime.InteropServices;
using System.Threading;

// Threads that come back from native code all the time while the main thread collects. Between two calls a
// thread moves the one reference to an object from one end of an array of holders to the other end, through
// a local, and it creates nothing there. A thread that comes back just when a collection begins has to stop
// before it moves anything: one that goes on while the collection marks takes the reference out of a holder
// the collection has not looked at yet and puts it into one it has looked at, and the object is freed while
// the program still uses it.
//
// The native code is ReturnsNative.c of this directory, which the test runner builds with the compiler of the
// run and links into the program.
internal sealed class Holder
{
	public int Value;
	public Holder? Held;
}

internal static class Program
{
	private const string Library = "ReturnsNative";
	private const int Workers = 4;
	private const int Holders = 1024;
	private const int Collections = 2000;

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int returns_add(int a, int b);

	private static volatile int s_stop;
	private static int s_started;
	private static int s_lost;
	private static int s_idle;
	private static int s_ended;

	private static void Work(object? state)
	{
		int seed = (int)state!;
		var holders = new Holder[Holders];
		for (int i = 0; i != Holders; ++i) holders[i] = new Holder { Value = i };
		holders[0].Held = new Holder { Value = seed };
		int from = 0, to = Holders - 1;
		long rounds = 0;
		while (s_stop == 0)
		{
			int value = returns_add(seed, 0);
			Holder? moved = holders[from].Held;
			holders[from].Held = null;
			holders[to].Held = moved;
			if (moved == null || moved.Value != value)
			{
				Interlocked.Increment(ref s_lost);
				break;
			}
			int next = from;
			from = to;
			to = next;
			rounds += 1;
			if (rounds == 1) Interlocked.Increment(ref s_started);
			// now and then an object that takes the place of one that was freed
			if ((rounds & 63) == 0) holders[1 + (int)(rounds & 511)].Held = new Holder { Value = -1 };
		}
		if (rounds == 0) Interlocked.Increment(ref s_idle);
		Interlocked.Increment(ref s_ended);
		GC.KeepAlive(holders);
	}

	private static int Main()
	{
		var threads = new Thread[Workers];
		for (int i = 0; i != Workers; ++i)
		{
			threads[i] = new Thread(Work);
			threads[i].Start(1000 * (i + 1));
		}
		// a collection that comes before the threads run would show nothing
		while (Volatile.Read(ref s_started) + Volatile.Read(ref s_ended) != Workers) Thread.Sleep(1);

		for (int i = 0; i != Collections; ++i)
		{
			GC.Collect();
			Thread.SpinWait(2000);
		}
		s_stop = 1;
		foreach (Thread thread in threads) thread.Join();

		Console.WriteLine("collections while " + Workers + " threads came back from native code: " + Collections);
		Console.WriteLine("threads that moved nothing: " + s_idle);
		Console.WriteLine("objects that were lost: " + s_lost);
		Console.WriteLine("threads that ended: " + s_ended);
		return s_lost == 0 && s_idle == 0 ? 0 : 1;
	}
}
