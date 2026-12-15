using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// A method's only reference to an object is a local, across a call of native code and across a wait.
// Collections run meanwhile: inside the call, where native code calls the program back and that allocates,
// and on other threads. After the call the method reads its objects again.
//
// Roots.c is the native code that stays away for long: it writes over the stack below it all the time, so
// nothing that functions left there before they returned is of any help.
//
// The locals are many on purpose: a compiler keeps some of them in registers that the called function
// preserves, and those are the ones a collector has to find while the thread is away.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal sealed class Box
{
	public int Value;
	public Box? Other;

	public Box(int value)
	{
		Value = value;
	}
}

internal static unsafe class Program
{
	private const string Library = "Roots";
	private const int Threads = 4;

	private static readonly object gate = new object();
	private static bool signaled;
	private static int paused;

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void roots_set_pause(delegate* unmanaged[Cdecl]<void> pause);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void roots_release(int go);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int roots_wait();

	// what the C function calls between two looks at its flag
	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static void Pause()
	{
		Interlocked.Increment(ref paused);
		Thread.Yield();
	}

	// the same as Hold, across a C function that returns when the main thread says so
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Away(int seed)
	{
		var a = new Box(seed + 1);
		var b = new Box(seed + 2);
		var c = new Box(seed + 3);
		var d = new Box(seed + 4);
		var e = new Box(seed + 5);
		var f = new Box(seed + 6);
		var g = new Box(seed + 7);
		var h = new Box(seed + 8);
		a.Other = b;
		c.Other = d;
		// the collector holds on to the object a thread made last, and none of these is to have that help
		Churn(1);

		int fromCall = roots_wait() - 7;

		return a.Value + b.Value + c.Value + d.Value + e.Value + f.Value + g.Value + h.Value
			+ a.Other.Value + c.Other.Value + fromCall;
	}

	// Makes garbage of the size of a Box with another value in it: memory of a Box that was freed too
	// early is handed out again here, and the method that still uses it reads the other value.
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Churn(int count)
	{
		Box? last = null;
		for (int i = 0; i < count; i++)
		{
			last = new Box(-1000000);
			last.Other = last;
		}
		return last == null ? 0 : 1;
	}

	[UnmanagedCallersOnly]
	private static int Allocate(int count)
	{
		return Churn(count) + count;
	}

	[UnmanagedCallersOnly]
	private static int Collect(int generation)
	{
		GC.Collect();
		return generation;
	}

	// a call from native code that holds objects of its own across a call of native code
	[UnmanagedCallersOnly]
	private static int Deeper(int depth)
	{
		return Hold(depth * 100, depth);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Hold(int seed, int depth)
	{
		delegate* unmanaged<int, int> allocate = &Allocate;
		delegate* unmanaged<int, int> collect = &Collect;
		delegate* unmanaged<int, int> deeper = &Deeper;

		var a = new Box(seed + 1);
		var b = new Box(seed + 2);
		var c = new Box(seed + 3);
		var d = new Box(seed + 4);
		var e = new Box(seed + 5);
		var f = new Box(seed + 6);
		var g = new Box(seed + 7);
		var h = new Box(seed + 8);
		a.Other = b;
		c.Other = d;
		// the collector holds on to the object a thread made last, and none of these is to have that help
		Churn(1);

		int fromCalls = allocate(40) - 41;
		fromCalls += collect(0);
		if (depth > 0) fromCalls += deeper(depth - 1) - Expected((depth - 1) * 100);
		fromCalls += allocate(40) - 41;

		return a.Value + b.Value + c.Value + d.Value + e.Value + f.Value + g.Value + h.Value
			+ a.Other.Value + c.Other.Value + fromCalls;
	}

	private static int Expected(int seed)
	{
		return 8 * seed + 36 + (seed + 2) + (seed + 4);
	}

	// the same across waits: a sleep, a lock that another thread holds, a signal from another thread
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Wait(int seed, int kind)
	{
		var a = new Box(seed + 1);
		var b = new Box(seed + 2);
		var c = new Box(seed + 3);
		var d = new Box(seed + 4);
		var e = new Box(seed + 5);
		var f = new Box(seed + 6);
		var g = new Box(seed + 7);
		var h = new Box(seed + 8);
		a.Other = b;
		c.Other = d;
		// the collector holds on to the object a thread made last, and none of these is to have that help
		Churn(1);

		switch (kind)
		{
			case 0:
				Thread.Sleep(1);
				break;
			case 1:
				lock (gate) { }
				break;
			default:
				lock (gate)
				{
					while (!signaled) Monitor.Wait(gate);
				}
				break;
		}

		return a.Value + b.Value + c.Value + d.Value + e.Value + f.Value + g.Value + h.Value
			+ a.Other.Value + c.Other.Value;
	}

	private static int Run(Func<int, int> body)
	{
		var threads = new Thread[Threads];
		int failures = 0;
		for (int i = 0; i < Threads; i++)
		{
			int index = i;
			threads[i] = new Thread(() => Interlocked.Add(ref failures, body(index)));
		}
		foreach (var thread in threads) thread.Start();
		foreach (var thread in threads) thread.Join();
		return failures;
	}

	private static void Main()
	{
		// one thread: the collections come from the calls themselves
		int wrong = 0;
		for (int i = 0; i < 100; i++)
		{
			if (Hold(i * 10, 0) != Expected(i * 10)) wrong++;
		}
		Console.WriteLine("one thread: wrong " + wrong);

		wrong = 0;
		for (int i = 0; i < 40; i++)
		{
			if (Hold(i * 10, 3) != Expected(i * 10)) wrong++;
		}
		Console.WriteLine("calls inside calls: wrong " + wrong);

		// several threads: every thread is inside a call while the others collect
		wrong = Run(index =>
		{
			int mine = 0;
			for (int i = 0; i < 60; i++)
			{
				int seed = index * 100000 + i * 10;
				if (Hold(seed, 1) != Expected(seed)) mine++;
			}
			return mine;
		});
		Console.WriteLine("several threads: wrong " + wrong);

		// inside a C function: the main thread and others are there, and one more thread makes garbage and
		// collects until it lets them return
		roots_set_pause(&Pause);
		wrong = 0;
		for (int round = 0; round < 5; round++)
		{
			roots_release(0);
			Volatile.Write(ref paused, 0);
			var away = new Thread[Threads];
			for (int t = 1; t < Threads; t++)
			{
				int seed = round * 100000 + t * 1000;
				away[t] = new Thread(() =>
				{
					if (Away(seed) != Expected(seed)) Interlocked.Increment(ref wrong);
				});
			}
			away[0] = new Thread(() =>
			{
				while (Volatile.Read(ref paused) < Threads * 4) Thread.Sleep(1);
				for (int i = 0; i < 30; i++)
				{
					Churn(300);
					GC.Collect();
				}
				roots_release(1);
			});
			foreach (var thread in away) thread.Start();
			if (Away(round * 100000) != Expected(round * 100000)) Interlocked.Increment(ref wrong);
			foreach (var thread in away) thread.Join();
		}
		Console.WriteLine("inside native code: wrong " + wrong);

		// waits: the others make garbage and collect while a thread sleeps
		int waiting = Threads;
		wrong = 0;
		var sleepers = new Thread[Threads];
		for (int t = 0; t < Threads; t++)
		{
			int index = t;
			sleepers[t] = new Thread(() =>
			{
				int mine = 0;
				for (int i = 0; i < 20; i++)
				{
					int seed = index * 100000 + i * 10;
					if (Wait(seed, 0) != Expected(seed)) mine++;
				}
				Interlocked.Add(ref wrong, mine);
				Interlocked.Decrement(ref waiting);
			});
		}
		foreach (var thread in sleepers) thread.Start();
		while (Volatile.Read(ref waiting) > 0)
		{
			Churn(200);
			GC.Collect();
		}
		foreach (var thread in sleepers) thread.Join();
		Console.WriteLine("across a sleep: wrong " + wrong);

		// a lock that the main thread holds while it collects
		wrong = 0;
		var lockers = new Thread[Threads];
		int started = 0;
		Monitor.Enter(gate);
		for (int t = 0; t < Threads; t++)
		{
			int index = t;
			lockers[t] = new Thread(() =>
			{
				Interlocked.Increment(ref started);
				int seed = index * 1000;
				if (Wait(seed, 1) != Expected(seed)) Interlocked.Increment(ref wrong);
			});
		}
		foreach (var thread in lockers) thread.Start();
		while (Volatile.Read(ref started) < Threads) Thread.Sleep(1);
		for (int i = 0; i < 20; i++)
		{
			Churn(200);
			GC.Collect();
			Thread.Sleep(1);
		}
		Monitor.Exit(gate);
		foreach (var thread in lockers) thread.Join();
		Console.WriteLine("across a lock: wrong " + wrong);

		// a signal that the main thread gives after it collected
		wrong = 0;
		started = 0;
		var waiters = new Thread[Threads];
		for (int t = 0; t < Threads; t++)
		{
			int index = t;
			waiters[t] = new Thread(() =>
			{
				Interlocked.Increment(ref started);
				int seed = index * 1000;
				if (Wait(seed, 2) != Expected(seed)) Interlocked.Increment(ref wrong);
			});
		}
		foreach (var thread in waiters) thread.Start();
		while (Volatile.Read(ref started) < Threads) Thread.Sleep(1);
		for (int i = 0; i < 20; i++)
		{
			Churn(200);
			GC.Collect();
			Thread.Sleep(1);
		}
		lock (gate)
		{
			signaled = true;
			Monitor.PulseAll(gate);
		}
		foreach (var thread in waiters) thread.Join();
		Console.WriteLine("across a signal: wrong " + wrong);
	}
}
