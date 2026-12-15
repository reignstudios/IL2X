using System;
using System.Runtime.CompilerServices;
using System.Threading;

// Finalizers in a program with threads: they run on a thread of their own, like in .NET, which is started
// when the first one is due.
//
// A collector may find a stale pointer to a dead object on the stack, so the tests use many objects and
// ask for most of them, not all.
internal sealed class Tracked
{
	public static readonly int[] Ran = new int[8];
	public static int MainThread;
	public static int FinalizerThread;
	public static int OnMainThread;
	public static int OnOtherThreads;
	public static int NotBackground;

	private readonly int group;

	public Tracked(int group)
	{
		this.group = group;
	}

	~Tracked()
	{
		int thread = Environment.CurrentManagedThreadId;
		if (thread == MainThread) OnMainThread++;
		if (FinalizerThread == 0) FinalizerThread = thread;
		else if (FinalizerThread != thread) OnOtherThreads++;
		if (!Thread.CurrentThread.IsBackground || Thread.CurrentThread.IsThreadPoolThread) NotBackground++;
		Ran[group]++;
	}
}

internal sealed class Slow
{
	public static int Ran;

	~Slow()
	{
		Thread.Sleep(1);
		Ran++;
	}
}

internal sealed class Waiting
{
	public static int Returned;

	~Waiting()
	{
		// the thread that runs finalizers does not wait for itself
		GC.WaitForPendingFinalizers();
		Returned++;
	}
}

internal sealed class Guarded
{
	public static readonly object Gate = new object();
	public static bool HalfDone;
	public static int Seen;
	public static int SawHalfDone;

	~Guarded()
	{
		lock (Gate)
		{
			Seen++;
			if (HalfDone) SawHalfDone++;
		}
	}
}

internal static class Program
{
	private const int Count = 200;
	private const int Threads = 4;

	private static string Most(int ran, int of) => ran <= of && ran * 10 >= of * 9 ? "most" : ran + " of " + of;

	private static void Collect()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Make(int group, int count)
	{
		for (int i = 0; i < count; i++) new Tracked(group);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeSlow()
	{
		for (int i = 0; i < 50; i++) new Slow();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeWaiting()
	{
		for (int i = 0; i < Count; i++) new Waiting();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeGuarded()
	{
		for (int i = 0; i < Count; i++) new Guarded();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void MakeOnThreads(int group, bool collect)
	{
		var threads = new Thread[Threads];
		for (int i = 0; i < Threads; i++)
		{
			threads[i] = new Thread(() =>
			{
				for (int round = 0; round < 5; round++)
				{
					Make(group, Count / 5);
					if (collect) Collect();
				}
			});
			threads[i].Start();
		}
		for (int i = 0; i < Threads; i++) threads[i].Join();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Churn(int group)
	{
		// nothing asks for a collection or waits here: the thread is told when the program goes on
		int made = 0;
		while (Volatile.Read(ref Tracked.Ran[group]) == 0 && made < 400000)
		{
			new Tracked(group);
			made++;
			var payload = new byte[16 * 1024];
			payload[made & 1023] = 1;
		}
		return made;
	}

	private static int Main()
	{
		Tracked.MainThread = Environment.CurrentManagedThreadId;

		Make(0, Count);
		Collect();
		Console.WriteLine("finalized: " + Most(Tracked.Ran[0], Count));

		// waiting really waits
		MakeSlow();
		Collect();
		Console.WriteLine("slow ones: " + Most(Slow.Ran, 50));

		MakeWaiting();
		Collect();
		Console.WriteLine("waited inside: " + Most(Waiting.Returned, Count));

		// a finalizer that wants a lock the program holds waits for it
		lock (Guarded.Gate)
		{
			Guarded.HalfDone = true;
			MakeGuarded();
			GC.Collect();
			Thread.Sleep(50);
			MakeGuarded();
			GC.Collect();
			Thread.Sleep(50);
			Guarded.HalfDone = false;
		}
		Collect();
		Console.WriteLine("with a lock: " + Most(Guarded.Seen, Count * 2) + ", saw it half done: " + Guarded.SawHalfDone);

		// objects other threads made, and threads that collect and wait at the same time
		MakeOnThreads(1, false);
		Collect();
		Console.WriteLine("made on threads: " + Most(Tracked.Ran[1], Count * Threads));
		MakeOnThreads(2, true);
		Collect();
		Console.WriteLine("threads that wait: " + Most(Tracked.Ran[2], Count * Threads));

		Console.WriteLine("without being asked: " + (Churn(3) > 0 && Tracked.Ran[3] > 0));

		Collect();
		Console.WriteLine("on the main thread: " + Tracked.OnMainThread);
		Console.WriteLine("on more than one thread: " + Tracked.OnOtherThreads);
		Console.WriteLine("not a background thread: " + Tracked.NotBackground);
		Console.WriteLine("done");
		return 0;
	}
}
