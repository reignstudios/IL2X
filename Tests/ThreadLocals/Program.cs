using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// ThreadLocal<T>: every thread has its own value, made by the value factory on the first read. Values of all
// threads, Dispose, what happens to the values of a thread that has ended.
internal static class Program
{
	private struct Point
	{
		public int X;
		public string? Label;
	}

	private static void Run(ThreadStart body)
	{
		var thread = new Thread(body);
		thread.Start();
		thread.Join();
	}

	private static string Try(Action action)
	{
		try
		{
			action();
			return "no exception";
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	// ---- the value factory runs once per thread ----

	private static void Factory()
	{
		int calls = 0;
		var local = new ThreadLocal<string>(() => "value " + Interlocked.Increment(ref calls));
		Console.WriteLine("created before the first read: " + local.IsValueCreated);
		Console.WriteLine("main: " + local.Value + ", " + local.Value + ", created " + local.IsValueCreated);
		Run(() =>
		{
			Console.WriteLine("thread before: created " + local.IsValueCreated);
			Console.WriteLine("thread: " + local.Value + ", " + local.Value);
			local.Value = "set by the thread";
			Console.WriteLine("thread: " + local.Value);
		});
		Run(() =>
		{
			local.Value = "set first";
			Console.WriteLine("thread that sets first: " + local.Value + ", created " + local.IsValueCreated);
		});
		Console.WriteLine("main: " + local.Value + ", factory calls " + calls);
		Console.WriteLine("ToString: " + local);
		local.Dispose();
	}

	// ---- without a factory the first value is the default ----

	private static void Defaults()
	{
		var number = new ThreadLocal<int>();
		var text = new ThreadLocal<string?>();
		var point = new ThreadLocal<Point>();
		Console.WriteLine("main: " + number.Value + ", " + (text.Value ?? "null") + ", (" + point.Value.X + ", " + (point.Value.Label ?? "null") + ")");
		number.Value = 5;
		text.Value = "five";
		point.Value = new Point { X = 55, Label = "fifty five" };
		Run(() =>
		{
			Console.WriteLine("thread: " + number.Value + ", " + (text.Value ?? "null") + ", (" + point.Value.X + ", " + (point.Value.Label ?? "null") + ")");
			number.Value = 6;
			text.Value = "six";
			point.Value = new Point { X = 66, Label = "sixty six" };
			Console.WriteLine("thread: " + number.Value + ", " + text.Value + ", (" + point.Value.X + ", " + point.Value.Label + ")");
		});
		Console.WriteLine("main: " + number.Value + ", " + text.Value + ", (" + point.Value.X + ", " + point.Value.Label + ")");
		Console.WriteLine("null factory: " + Try(() => new ThreadLocal<int>(null!)));
	}

	// ---- many ThreadLocal objects: the table of a thread grows ----

	private static void Many()
	{
		const int Count = 100;
		var locals = new ThreadLocal<int>[Count];
		for (int i = 0; i < Count; i++)
		{
			int number = i;
			locals[i] = new ThreadLocal<int>(() => number * 2);
		}

		long main = 0;
		for (int i = 0; i < Count; i++)
		{
			locals[i].Value += 1;
			main += locals[i].Value;
		}

		long[] sums = new long[4];
		var threads = new Thread[4];
		for (int t = 0; t < threads.Length; t++)
		{
			int index = t;
			threads[t] = new Thread(() =>
			{
				// from the last to the first: the table grows in one step on these threads
				for (int i = Count - 1; i >= 0; i--) locals[i].Value += index * 1000;
				for (int round = 0; round < 200; round++)
				{
					for (int i = 0; i < Count; i++) locals[i].Value++;
				}
				for (int i = 0; i < Count; i++) sums[index] += locals[i].Value;
			});
			threads[t].Start();
		}
		foreach (Thread thread in threads) thread.Join();

		for (int i = 0; i < Count; i++) main += locals[i].Value;
		Console.WriteLine("main: " + main + ", threads: " + string.Join(", ", sums));
		foreach (ThreadLocal<int> local in locals) local.Dispose();
	}

	// ---- Values: the values of all threads ----

	private static string Sorted(IList<int> values)
	{
		var list = new List<int>(values);
		list.Sort();
		return list.Count + " values: " + string.Join(" ", list);
	}

	private static void AllValues()
	{
		var tracked = new ThreadLocal<int>(() => -1, true);
		Console.WriteLine("at first: " + Sorted(tracked.Values));
		tracked.Value = 100;
		var threads = new Thread[5];
		using var go = new ManualResetEvent(false);
		using var ready = new CountdownEvent(threads.Length);
		for (int t = 0; t < threads.Length; t++)
		{
			int number = t + 1;
			threads[t] = new Thread(() =>
			{
				if (number != 3) tracked.Value = number;
				else number = tracked.Value;
				ready.Signal();
				go.WaitOne();
			});
			threads[t].Start();
		}
		ready.Wait();
		Console.WriteLine("while the threads run: " + Sorted(tracked.Values));
		go.Set();
		foreach (Thread thread in threads) thread.Join();
		Console.WriteLine("after the threads ended: " + Sorted(tracked.Values));
		tracked.Value = 200;
		Console.WriteLine("after main set it: " + Sorted(tracked.Values));

		var plain = new ThreadLocal<int>(() => 1);
		Console.WriteLine("not tracking: " + Try(() => Console.WriteLine(plain.Values.Count)));
		plain.Dispose();
		tracked.Dispose();
	}

	// ---- Dispose ----

	private static void Disposed()
	{
		var local = new ThreadLocal<string>(() => "made", true);
		Console.WriteLine("before: " + local.Value);
		local.Dispose();
		local.Dispose();
		Console.WriteLine("Value: " + Try(() => Console.WriteLine(local.Value)));
		Console.WriteLine("set Value: " + Try(() => local.Value = "again"));
		Console.WriteLine("IsValueCreated: " + Try(() => Console.WriteLine(local.IsValueCreated)));
		Console.WriteLine("Values: " + Try(() => Console.WriteLine(local.Values.Count)));
		Console.WriteLine("ToString: " + Try(() => Console.WriteLine(local.ToString())));

		// a thread that has a value while another thread disposes the ThreadLocal, and a new one takes its place
		var first = new ThreadLocal<string>(() => "first");
		using var has = new ManualResetEvent(false);
		using var replaced = new ManualResetEvent(false);
		ThreadLocal<string>? second = null;
		var thread = new Thread(() =>
		{
			first.Value = "the thread's value in first";
			has.Set();
			replaced.WaitOne();
			Console.WriteLine("thread, first: " + Try(() => Console.WriteLine(first.Value)));
			Console.WriteLine("thread, second: created " + second!.IsValueCreated + ", " + second.Value);
		});
		thread.Start();
		has.WaitOne();
		first.Dispose();
		second = new ThreadLocal<string>(() => "second");
		replaced.Set();
		thread.Join();
		Console.WriteLine("main, second: " + second.Value);
		second.Dispose();

		// the numbers of disposed ThreadLocal objects are used again: nothing is left of the old values
		int stale = 0;
		for (int i = 0; i < 2000; i++)
		{
			using var each = new ThreadLocal<int>();
			if (each.IsValueCreated || each.Value != 0) stale++;
			each.Value = i + 1;
		}
		Console.WriteLine("stale values: " + stale);
	}

	// ---- a factory that fails, and one that sets the value of its own ThreadLocal ----

	private static void Failing()
	{
		int calls = 0;
		var local = new ThreadLocal<int>(() =>
		{
			if (++calls < 3) throw new FormatException("call " + calls);
			return calls * 10;
		});
		Console.WriteLine("first read: " + Try(() => Console.WriteLine(local.Value)) + ", created " + local.IsValueCreated);
		Console.WriteLine("second read: " + Try(() => Console.WriteLine(local.Value)) + ", created " + local.IsValueCreated);
		Console.WriteLine("third read: " + local.Value + ", created " + local.IsValueCreated + ", calls " + calls);

		ThreadLocal<int>? setter = null;
		setter = new ThreadLocal<int>(() =>
		{
			setter!.Value = 7;
			return 8;
		});
		Console.WriteLine("sets itself: " + Try(() => Console.WriteLine(setter.Value)) + ", then " + setter.Value);
	}

	// ---- the values of a thread live as long as the thread, or as long as the ThreadLocal when it tracks all values ----

	private const int Objects = 50;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Alive(WeakReference<object>[] references)
	{
		int alive = 0;
		foreach (WeakReference<object> reference in references)
		{
			if (reference.TryGetTarget(out _)) alive++;
		}
		return alive;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void KeepOnThread(ThreadLocal<object[]> local, WeakReference<object>[] references)
	{
		using var filled = new ManualResetEvent(false);
		using var done = new ManualResetEvent(false);
		var thread = new Thread(() =>
		{
			var kept = new object[Objects];
			for (int i = 0; i < Objects; i++)
			{
				kept[i] = new object();
				references[i] = new WeakReference<object>(kept[i]);
			}
			local.Value = kept;
			kept = null;
			filled.Set();
			done.WaitOne();
		});
		thread.Start();
		filled.WaitOne();
		for (int i = 0; i < 3; i++) GC.Collect();
		Console.WriteLine("alive while the thread waits: " + Alive(references) + " of " + Objects);
		done.Set();
		thread.Join();
	}

	private static bool Gone(WeakReference<object>[] references)
	{
		bool gone = false;
		for (int i = 0; i < 20 && !gone; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			gone = Alive(references) * 10 <= Objects;
		}
		return gone;
	}

	private static void Lifetime()
	{
		var plain = new ThreadLocal<object[]>();
		var references = new WeakReference<object>[Objects];
		KeepOnThread(plain, references);
		Console.WriteLine("gone after the thread ended: " + Gone(references));

		var tracked = new ThreadLocal<object[]>(true);
		var trackedReferences = new WeakReference<object>[Objects];
		KeepOnThread(tracked, trackedReferences);
		for (int i = 0; i < 3; i++) GC.Collect();
		Console.WriteLine("tracked, alive after the thread ended: " + Alive(trackedReferences) + " of " + Objects + ", values " + tracked.Values.Count);
		tracked.Dispose();
		GC.KeepAlive(plain);
	}

	// ---- a ThreadLocal that is dropped without Dispose lets go of the values, also of threads that still run ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Fill(ThreadLocal<object>[] locals, WeakReference<object>[] references)
	{
		for (int i = 0; i < Objects; i++)
		{
			var value = new object();
			locals[i].Value = value;
			references[i] = new WeakReference<object>(value);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void FillAndDrop(WeakReference<object>[] mine, WeakReference<object>[] theirs, ManualResetEvent done, out Thread thread)
	{
		var locals = new ThreadLocal<object>[Objects];
		for (int i = 0; i < Objects; i++) locals[i] = new ThreadLocal<object>();

		using var filled = new ManualResetEvent(false);
		thread = new Thread(() =>
		{
			Fill(locals, theirs);
			filled.Set();
			done.WaitOne();
		});
		thread.Start();
		filled.WaitOne();
		Fill(locals, mine);

		// emptied, because a stale pointer to the array itself would keep all of them
		Array.Clear(locals, 0, locals.Length);
	}

	private static void Dropped()
	{
		var mine = new WeakReference<object>[Objects];
		var theirs = new WeakReference<object>[Objects];
		using var done = new ManualResetEvent(false);
		FillAndDrop(mine, theirs, done, out Thread thread);
		Console.WriteLine("values of the main thread gone: " + Gone(mine));
		Console.WriteLine("values of a thread that still runs gone: " + Gone(theirs));
		done.Set();
		thread.Join();
	}

	// ---- the thread pool and tasks ----

	private static void Pool()
	{
		const int Items = 60;
		var counter = new ThreadLocal<int>(true);
		var builder = new ThreadLocal<StringBuilder>(() => new StringBuilder());
		int wrong = 0;
		var tasks = new Task[Items];
		for (int i = 0; i < Items; i++)
		{
			int item = i;
			tasks[i] = Task.Run(() =>
			{
				StringBuilder text = builder.Value!;
				text.Clear();
				text.Append("item ").Append(item);
				for (int round = 0; round < 100; round++) counter.Value++;
				for (int spin = 0; spin < 20; spin++) Thread.Yield();
				if (text.ToString() != "item " + item || !ReferenceEquals(text, builder.Value)) Interlocked.Increment(ref wrong);
			});
		}
		Task.WaitAll(tasks);

		int sum = 0;
		foreach (int value in counter.Values) sum += value;
		Console.WriteLine("pool: counted " + sum + ", wrong " + wrong + ", main has a value: " + counter.IsValueCreated);
	}

	private static void Main()
	{
		Console.WriteLine("-- factory");
		Factory();
		Console.WriteLine("-- defaults");
		Defaults();
		Console.WriteLine("-- many");
		Many();
		Console.WriteLine("-- values");
		AllValues();
		Console.WriteLine("-- dispose");
		Disposed();
		Console.WriteLine("-- failing factories");
		Failing();
		Console.WriteLine("-- lifetime");
		Lifetime();
		Console.WriteLine("-- dropped without Dispose");
		Dropped();
		Console.WriteLine("-- thread pool");
		Pool();
	}
}
