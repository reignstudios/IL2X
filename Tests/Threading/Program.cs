using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

// Threads, Interlocked and Parallel. What threads print would come in any order, so they only compute
// and the main thread prints what came out of it.
internal static class Program
{
	private const int ThreadCount = 8;

	private sealed class Node
	{
		public Node? Next;
		public int Value;
	}

	private static class Log
	{
		public static int SlowConstructions;
	}

	// a static constructor that takes long enough for every thread to arrive while it runs
	private static class Slow
	{
		public static readonly int Value = Make();

		private static int Make()
		{
			Interlocked.Increment(ref Log.SlowConstructions);
			Thread.Sleep(50);
			return 42;
		}
	}

	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	/// <summary>Runs the body on several threads at once and waits for all of them.</summary>
	private static void RunThreads(int count, Action<int> body)
	{
		var threads = new Thread[count];
		for (int i = 0; i < count; i++)
		{
			int index = i;
			threads[i] = new Thread(() => body(index));
			threads[i].Start();
		}
		for (int i = 0; i < count; i++) threads[i].Join();
	}

	private static void RaiseMaximum(ref int maximum, int candidate)
	{
		int seen;
		do
		{
			seen = Interlocked.CompareExchange(ref maximum, 0, 0);
		}
		while (seen < candidate && Interlocked.CompareExchange(ref maximum, candidate, seen) != seen);
	}

	private static void Basics()
	{
		Thread main = Thread.CurrentThread;
		Print("main: same object", ReferenceEquals(main, Thread.CurrentThread));
		Print("main: id", main.ManagedThreadId == Environment.CurrentManagedThreadId);
		Print("main: alive", main.IsAlive);
		Print("main: background", main.IsBackground);
		Print("processors", Environment.ProcessorCount >= 1);

		int value = 0;
		int id = 0;
		string? name = null;
		bool same = false;
		bool background = true;
		Thread? thread = null;
		thread = new Thread(() =>
		{
			value = 7;
			id = Environment.CurrentManagedThreadId;
			name = Thread.CurrentThread.Name;
			same = ReferenceEquals(Thread.CurrentThread, thread);
			background = Thread.CurrentThread.IsBackground;
		});
		thread.Name = "worker";
		Print("new: alive", thread.IsAlive);
		thread.Start();
		thread.Join();
		Print("joined: alive", thread.IsAlive);
		Print("value", value);
		Print("own id", id == thread.ManagedThreadId && id != main.ManagedThreadId);
		Console.WriteLine("name: " + name);
		Print("same object", same);
		Print("background", background);

		try
		{
			thread.Start();
			Console.WriteLine("unreachable");
		}
		catch (ThreadStateException)
		{
			Console.WriteLine("threads start once");
		}

		object? received = null;
		var parameterized = new Thread(argument => received = argument);
		parameterized.Start("argument");
		parameterized.Join();
		Console.WriteLine("parameter: " + (string?)received);

		// a thread that runs until it is told to stop
		int release = 0;
		var waiting = new Thread(() =>
		{
			while (Interlocked.CompareExchange(ref release, 0, 0) == 0) Thread.Sleep(1);
		});
		waiting.Start();
		Print("join times out", !waiting.Join(20));
		Print("still alive", waiting.IsAlive);
		Interlocked.Exchange(ref release, 1);
		waiting.Join();
		Print("join after the end", waiting.Join(0));
		Print("ended: alive", waiting.IsAlive);

		// threads that are alive at the same time have different ids
		var ids = new int[ThreadCount];
		int arrived = 0;
		RunThreads(ThreadCount, index =>
		{
			ids[index] = Environment.CurrentManagedThreadId;
			Interlocked.Increment(ref arrived);
			while (Interlocked.CompareExchange(ref arrived, 0, 0) < ThreadCount) Thread.Yield();
		});
		bool distinct = true;
		for (int i = 0; i < ThreadCount; i++)
		{
			if (ids[i] == main.ManagedThreadId) distinct = false;
			for (int j = i + 1; j < ThreadCount; j++)
			{
				if (ids[i] == ids[j]) distinct = false;
			}
		}
		Print("distinct ids", distinct);
	}

	private static void InterlockedOperations()
	{
		int single = 5;
		Print("Increment", Interlocked.Increment(ref single));
		Print("Decrement", Interlocked.Decrement(ref single));
		Print("Add", Interlocked.Add(ref single, 10));
		Print("Exchange", Interlocked.Exchange(ref single, 1));
		Print("CompareExchange (equal)", Interlocked.CompareExchange(ref single, 2, 1));
		Print("CompareExchange (different)", Interlocked.CompareExchange(ref single, 3, 1));
		Print("after", single);

		long wide = long.MaxValue - 1;
		Print("Increment (long)", Interlocked.Increment(ref wide));
		Print("Add (long)", Interlocked.Add(ref wide, -long.MaxValue));
		Print("Exchange (long)", Interlocked.Exchange(ref wide, 1L << 40));
		Print("CompareExchange (long)", Interlocked.CompareExchange(ref wide, -1, 1L << 40));
		Print("Read", Interlocked.Read(ref wide));

		string? text = "first";
		Console.WriteLine("Exchange (object): " + Interlocked.Exchange(ref text, "second"));
		Console.WriteLine("CompareExchange (object): " + Interlocked.CompareExchange(ref text, "third", "something else"));
		Console.WriteLine("after: " + text);

		int count = 0;
		long sum = 0;
		int maximum = 0;
		Node? head = null;
		RunThreads(ThreadCount, index =>
		{
			for (int i = 0; i < 100000; i++)
			{
				Interlocked.Increment(ref count);
				Interlocked.Add(ref sum, 3000000000L);
			}
			RaiseMaximum(ref maximum, (index + 1) * 10);

			// a stack without locks
			for (int i = 0; i < 1000; i++)
			{
				var node = new Node { Value = index * 1000 + i };
				Node? seen;
				do
				{
					seen = Interlocked.CompareExchange(ref head, null, null);
					node.Next = seen;
				}
				while (Interlocked.CompareExchange(ref head, node, seen) != seen);
			}
		});
		Print("increments", count);
		Print("additions", sum);
		Print("maximum", maximum);

		int nodes = 0;
		long values = 0;
		for (Node? node = head; node != null; node = node.Next)
		{
			nodes++;
			values += node.Value;
		}
		Print("nodes", nodes);
		Print("node values", values);
	}

	private static void StaticConstructors()
	{
		int sum = 0;
		RunThreads(ThreadCount, index => Interlocked.Add(ref sum, Slow.Value));
		Print("static constructor: values", sum);
		Print("static constructor: runs", Log.SlowConstructions);
	}

	private static void Fail(int index, int round)
	{
		if ((round & 1) == 0) throw new InvalidOperationException("thread " + index.ToString());
	}

	private static void Exceptions()
	{
		int caught = 0;
		int finished = 0;
		int matching = 0;
		RunThreads(ThreadCount, index =>
		{
			string expected = "thread " + index.ToString();
			for (int round = 0; round < 100; round++)
			{
				try
				{
					Fail(index, round);
				}
				catch (InvalidOperationException exception)
				{
					Interlocked.Increment(ref caught);
					if (exception.Message == expected) Interlocked.Increment(ref matching);
				}
				finally
				{
					Interlocked.Increment(ref finished);
				}
			}
		});
		Print("caught", caught);
		Print("own exceptions", matching);
		Print("finally", finished);
	}

	private static void Allocation()
	{
		long total = 0;
		int working = ThreadCount;
		var collector = new Thread(() =>
		{
			while (Interlocked.CompareExchange(ref working, 0, 0) > 0)
			{
				GC.Collect();
				Thread.Sleep(1);
			}
		});
		collector.Start();

		RunThreads(ThreadCount, index =>
		{
			long sum = 0;
			for (int round = 0; round < 100; round++)
			{
				Node? list = null;
				for (int i = 0; i < 500; i++) list = new Node { Next = list, Value = i + index };

				var numbers = new int[64];
				for (int i = 0; i < numbers.Length; i++) numbers[i] = round;
				string text = round.ToString() + ":" + index.ToString();

				for (Node? node = list; node != null; node = node.Next) sum += node.Value;
				sum += numbers[63] + text.Length;
			}
			Interlocked.Add(ref total, sum);
			Interlocked.Decrement(ref working);
		});
		collector.Join();
		Print("allocated", total);
	}

	private static void ParallelLoops()
	{
		var visits = new int[1000];
		ParallelLoopResult result = Parallel.For(0, visits.Length, i => Interlocked.Increment(ref visits[i]));
		bool once = true;
		for (int i = 0; i < visits.Length; i++)
		{
			if (visits[i] != 1) once = false;
		}
		Print("For: every index once", once);
		Print("For: completed", result.IsCompleted);

		long sum = 0;
		Parallel.For(10, 110, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => Interlocked.Add(ref sum, i * i));
		Print("For: sum of squares", sum);

		int running = 0;
		int most = 0;
		Parallel.For(0, 64, new ParallelOptions { MaxDegreeOfParallelism = 2 }, i =>
		{
			RaiseMaximum(ref most, Interlocked.Increment(ref running));
			Thread.Sleep(1);
			Interlocked.Decrement(ref running);
		});
		Print("For: at most 2 at once", most >= 1 && most <= 2);

		int calls = 0;
		Print("For: empty", Parallel.For(5, 5, i => Interlocked.Increment(ref calls)).IsCompleted);
		Parallel.For(5, 0, i => Interlocked.Increment(ref calls));
		Print("For: empty ranges", calls);

		long wide = 0;
		Parallel.For(4000000000L, 4000000100L, i => Interlocked.Add(ref wide, i));
		Print("For: long", wide);

		int nested = 0;
		Parallel.For(0, 4, i => Parallel.For(0, 25, j => Interlocked.Increment(ref nested)));
		Print("For: nested", nested);

		try
		{
			Parallel.For(0, 100, i =>
			{
				if (i == 37) throw new InvalidOperationException("iteration 37 failed");
			});
			Console.WriteLine("unreachable");
		}
		catch (AggregateException exception)
		{
			Print("For: failures", exception.InnerExceptions.Count);
			Console.WriteLine(exception.InnerExceptions[0].Message);
			Console.WriteLine(exception.Message);
			Print("For: inner exception", exception.InnerException is InvalidOperationException);
		}

		int a = 0;
		int b = 0;
		int c = 0;
		Parallel.Invoke(() => a = 1, () => b = 2, () => c = 3);
		Print("Invoke", a + b + c);

		try
		{
			Parallel.Invoke(() => throw new NotSupportedException("first action"), () => a = 4, () => b = 5);
			Console.WriteLine("unreachable");
		}
		catch (AggregateException exception)
		{
			Console.WriteLine(exception.InnerExceptions[0].Message);
			Print("Invoke: the others ran", a + b);
		}

		try
		{
			new ParallelOptions().MaxDegreeOfParallelism = 0;
			Console.WriteLine("unreachable");
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("no threads is not an option");
		}

		try
		{
			Parallel.For(0, 1, (Action<int>)null!);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("a loop needs a body");
		}
	}

	private static void BlockingCollections()
	{
		var bounded = new BlockingCollection<int>(2);
		Print("blocking: added", bounded.TryAdd(1) && bounded.TryAdd(2));
		Print("blocking: full", bounded.TryAdd(3));
		Print("blocking: full after a wait", bounded.TryAdd(3, 20));
		Print("blocking: count", bounded.Count * 10 + bounded.BoundedCapacity);
		Print("blocking: oldest first", bounded.Take());
		bounded.Add(3);
		bounded.CompleteAdding();
		Print("blocking: adding completed", bounded.IsAddingCompleted && !bounded.IsCompleted);
		try
		{
			bounded.Add(4);
			Console.WriteLine("unreachable");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("blocking: closed for adding");
		}
		int rest = 0;
		foreach (int item in bounded.GetConsumingEnumerable()) rest = rest * 10 + item;
		Print("blocking: the rest", rest);
		Print("blocking: completed", bounded.IsCompleted && !bounded.TryTake(out _));
		try
		{
			bounded.Take();
			Console.WriteLine("unreachable");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("blocking: nothing left to take");
		}

		// producers wait while the collection is full, the consumer waits while it is empty
		var queue = new BlockingCollection<int>(4);
		long sum = 0;
		int taken = 0;
		var consumer = new Thread(() =>
		{
			foreach (int item in queue.GetConsumingEnumerable())
			{
				sum += item;
				taken++;
			}
		});
		consumer.Start();
		RunThreads(ThreadCount, index =>
		{
			for (int i = 1; i <= 500; i++) queue.Add(index * 1000 + i);
		});
		queue.CompleteAdding();
		consumer.Join();
		Print("blocking: taken", taken);
		Print("blocking: sum", sum);

		var empty = new BlockingCollection<string>();
		Print("blocking: unbounded", empty.BoundedCapacity);
		Print("blocking: empty after a wait", empty.TryTake(out string? none, 20) || none != null);
		using var source = new CancellationTokenSource();
		var waiting = new Thread(() =>
		{
			try
			{
				empty.Take(source.Token);
				Console.WriteLine("unreachable");
			}
			catch (OperationCanceledException)
			{
				sum = -1;
			}
		});
		waiting.Start();
		Thread.Sleep(20);
		source.Cancel();
		waiting.Join();
		Print("blocking: canceled while waiting", sum);
	}

	// each thread has its own current activity
	private static void CurrentActivities()
	{
		var main = new System.Diagnostics.Activity("main").Start();
		bool sawOwn = false;
		bool restored = false;
		var thread = new Thread(() =>
		{
			var own = new System.Diagnostics.Activity("own").Start();
			sawOwn = ReferenceEquals(System.Diagnostics.Activity.Current, own);
			own.Stop();
			restored = !ReferenceEquals(System.Diagnostics.Activity.Current, own);
		});
		thread.Start();
		thread.Join();
		Console.WriteLine("activities: own = " + sawOwn + ", restored = " + restored + ", main kept = " + ReferenceEquals(System.Diagnostics.Activity.Current, main));
		main.Stop();
	}

	private static int Main()
	{
		Basics();
		InterlockedOperations();
		StaticConstructors();
		Exceptions();
		Allocation();
		ParallelLoops();
		BlockingCollections();
		CurrentActivities();

		// the program lives as long as its foreground threads, and background threads do not keep it
		var background = new Thread(() =>
		{
			while (true) Thread.Sleep(10);
		});
		background.IsBackground = true;
		background.Start();

		var foreground = new Thread(() =>
		{
			Thread.Sleep(100);
			Console.WriteLine("the foreground thread ends after Main");
		});
		foreground.Start();

		Console.WriteLine("Main returns");
		return 7;
	}
}
