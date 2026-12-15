using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// Several threads are inside a call from native code at the same time: each calls a managed method through
// a function pointer, the way native code calls back, and the method finds its object through a GC handle,
// as such a method does with the pointer native code hands it, and takes a lock.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal sealed class Tally
{
	private int value;

	public int Value => value;

	public int Add(int amount)
	{
		lock (this) return value += amount;
	}
}

internal static unsafe class Program
{
	private const int Threads = 4;
	private const int Rounds = 2000;

	private static readonly object gate = new object();
	private static int entered;

	[UnmanagedCallersOnly]
	private static int Add(IntPtr handle, int amount)
	{
		return ((Tally)GCHandle.FromIntPtr(handle).Target!).Add(amount);
	}

	// a call from native code that makes a call from native code
	[UnmanagedCallersOnly]
	private static int AddDeep(IntPtr handle, int depth)
	{
		if (depth == 0) return ((Tally)GCHandle.FromIntPtr(handle).Target!).Add(1);

		delegate* unmanaged<IntPtr, int, int> deeper = &AddDeep;
		lock (gate) entered++;
		return deeper(handle, depth - 1);
	}

	// makes handles of its own while it is called
	[UnmanagedCallersOnly]
	private static int AddWithHandle(IntPtr handle, int amount)
	{
		var tally = (Tally)GCHandle.FromIntPtr(handle).Target!;
		GCHandle own = GCHandle.Alloc(tally);
		try
		{
			return ((Tally)own.Target!).Add(amount);
		}
		finally
		{
			own.Free();
		}
	}

	private static void Run(string what, Action<int> body)
	{
		var threads = new Thread[Threads];
		int failures = 0;
		for (int i = 0; i < Threads; i++)
		{
			int index = i;
			threads[i] = new Thread(() =>
			{
				try
				{
					body(index);
				}
				catch (Exception e)
				{
					Interlocked.Increment(ref failures);
					Console.WriteLine(e);
				}
			});
		}
		foreach (var thread in threads) thread.Start();
		foreach (var thread in threads) thread.Join();
		Console.WriteLine(what + ": failures " + failures);
	}

	private static void Main()
	{
		delegate* unmanaged<IntPtr, int, int> add = &Add;
		delegate* unmanaged<IntPtr, int, int> addDeep = &AddDeep;
		delegate* unmanaged<IntPtr, int, int> addWithHandle = &AddWithHandle;

		// one object behind one handle
		var shared = new Tally();
		GCHandle sharedHandle = GCHandle.Alloc(shared);
		IntPtr sharedPointer = GCHandle.ToIntPtr(sharedHandle);
		Run("one object", index =>
		{
			for (int i = 0; i < Rounds; i++) add(sharedPointer, 1);
		});
		Console.WriteLine("total: " + shared.Value);

		// an object and a handle of its own for every call
		long sum = 0;
		Run("an object per call", index =>
		{
			long mine = 0;
			for (int i = 0; i < Rounds; i++)
			{
				var tally = new Tally();
				GCHandle handle = GCHandle.Alloc(tally);
				mine += add(GCHandle.ToIntPtr(handle), index + 1);
				mine += add(GCHandle.ToIntPtr(handle), i);
				handle.Free();
			}
			Interlocked.Add(ref sum, mine);
		});
		Console.WriteLine("sum: " + sum);

		// calls inside calls
		var deep = new Tally();
		GCHandle deepHandle = GCHandle.Alloc(deep);
		IntPtr deepPointer = GCHandle.ToIntPtr(deepHandle);
		Run("calls inside calls", index =>
		{
			for (int i = 0; i < Rounds / 4; i++) addDeep(deepPointer, 3);
		});
		Console.WriteLine("total: " + deep.Value + ", entered: " + entered);
		deepHandle.Free();

		// handles made inside the calls
		var busy = new Tally();
		GCHandle busyHandle = GCHandle.Alloc(busy);
		IntPtr busyPointer = GCHandle.ToIntPtr(busyHandle);
		Run("handles inside the calls", index =>
		{
			for (int i = 0; i < Rounds; i++) addWithHandle(busyPointer, 2);
		});
		Console.WriteLine("total: " + busy.Value);
		busyHandle.Free();

		// the main thread makes and frees handles while the others are called
		var watched = new Tally();
		GCHandle watchedHandle = GCHandle.Alloc(watched);
		IntPtr watchedPointer = GCHandle.ToIntPtr(watchedHandle);
		int running = Threads;
		var threads = new Thread[Threads];
		for (int i = 0; i < Threads; i++)
		{
			threads[i] = new Thread(() =>
			{
				for (int round = 0; round < Rounds; round++) add(watchedPointer, 1);
				Interlocked.Decrement(ref running);
			});
		}
		foreach (var thread in threads) thread.Start();
		int made = 0;
		do
		{
			GCHandle handle = GCHandle.Alloc(watched);
			if (ReferenceEquals(handle.Target, watched)) made++;
			handle.Free();
		}
		while (Volatile.Read(ref running) > 0);
		foreach (var thread in threads) thread.Join();
		Console.WriteLine("while the main thread works: total " + watched.Value + ", the main thread made handles: " + (made > 0));
		watchedHandle.Free();

		sharedHandle.Free();
	}
}
