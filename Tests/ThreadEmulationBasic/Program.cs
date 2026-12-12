using System;
using System.Threading;

// Start / Join / identity / Yield under --thread-emulation-emit (no Sleep / Wait).
internal static class Program
{
	private static int Main()
	{
		Thread main = Thread.CurrentThread;
		Console.WriteLine("main: same object = " + ReferenceEquals(main, Thread.CurrentThread));
		Console.WriteLine("main: id = " + (main.ManagedThreadId == Environment.CurrentManagedThreadId));

		int value = 0;
		int id = 0;
		bool same = false;
		Thread? thread = null;
		thread = new Thread(() =>
		{
			value = 7;
			id = Environment.CurrentManagedThreadId;
			same = ReferenceEquals(Thread.CurrentThread, thread);
		});
		thread.Name = "worker";
		thread.Start();
		thread.Join();
		Console.WriteLine("value = " + value);
		Console.WriteLine("own id = " + (id == thread.ManagedThreadId && id != main.ManagedThreadId));
		Console.WriteLine("same object = " + same);
		Console.WriteLine("joined: alive = " + (!thread.IsAlive));

		int a = 0;
		int b = 0;
		var t1 = new Thread(() =>
		{
			for (int i = 0; i < 10; i++) Thread.Yield();
			a = 1;
		});
		var t2 = new Thread(() =>
		{
			for (int i = 0; i < 10; i++) Thread.Yield();
			b = 2;
		});
		t1.Start();
		t2.Start();
		t1.Join();
		t2.Join();
		Console.WriteLine("yield workers = " + (a + b));

		const int n = 4;
		var ids = new int[n];
		int arrived = 0;
		var threads = new Thread[n];
		for (int i = 0; i < n; i++)
		{
			int index = i;
			threads[i] = new Thread(() =>
			{
				ids[index] = Environment.CurrentManagedThreadId;
				Interlocked.Increment(ref arrived);
				while (Interlocked.CompareExchange(ref arrived, 0, 0) < n)
					Thread.Yield();
			});
			threads[i].Start();
		}
		for (int i = 0; i < n; i++) threads[i].Join();
		bool distinct = true;
		for (int i = 0; i < n; i++)
		{
			if (ids[i] == main.ManagedThreadId) distinct = false;
			for (int j = i + 1; j < n; j++)
				if (ids[i] == ids[j]) distinct = false;
		}
		Console.WriteLine("arrived = " + arrived);
		Console.WriteLine("distinct ids = " + distinct);
		return 0;
	}
}
