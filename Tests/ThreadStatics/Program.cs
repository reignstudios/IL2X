using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

// Thread static fields: every thread has its own value of a field marked [ThreadStatic]. A thread that has
// not written the field reads zero or null, whatever the field's initializer says: the initializer is part
// of the static constructor, which runs once, on one thread. Objects that only a thread static field refers
// to stay alive as long as the thread does.

internal struct Pair
{
	public string? Name;
	public int Number;
	public object? Extra;
}

internal static class Fields
{
	[ThreadStatic] public static int Count;
	[ThreadStatic] public static string? Name;
	[ThreadStatic] public static Pair Pair;
	[ThreadStatic] public static long Wide;
	[ThreadStatic] public static double Real;
	[ThreadStatic] public static byte Small;
	[ThreadStatic] public static decimal Money;
	[ThreadStatic] public static Guid Id;
	[ThreadStatic] public static List<int>? List;
	[ThreadStatic] public static object[]? Kept;

	// an ordinary static field between them
	public static int Shared;
}

internal static class Initialized
{
	public static int Runs;

	[ThreadStatic] public static int Value = 42;
	[ThreadStatic] public static string? Text = "set by the static constructor";

	static Initialized()
	{
		Runs++;
	}
}

internal static class Generic<T>
{
	[ThreadStatic] public static T? Value;
	[ThreadStatic] public static int Writes;

	public static void Set(T value)
	{
		Value = value;
		Writes++;
	}
}

internal sealed class Holder
{
	[ThreadStatic] private static Holder? t_current;
	[ThreadStatic] private static int t_depth;

	public readonly string Name;

	private Holder(string name)
	{
		Name = name;
	}

	public static Holder Current => t_current ??= new Holder("holder of thread " + Program.Number);

	public static int Enter() => ++t_depth;

	public static int Leave() => --t_depth;
}

internal static class Program
{
	// what the threads of this program call themselves: the order they were started in
	[ThreadStatic] public static int Number;

	private static void Run(int number, ThreadStart body)
	{
		var thread = new Thread(() =>
		{
			Number = number;
			body();
		});
		thread.Start();
		thread.Join();
	}

	private static string Describe()
	{
		return "count " + Fields.Count + ", name " + (Fields.Name ?? "null") + ", pair (" + (Fields.Pair.Name ?? "null") + ", " + Fields.Pair.Number + ", "
			+ (Fields.Pair.Extra ?? "null") + "), wide " + Fields.Wide + ", real " + Fields.Real + ", small " + Fields.Small + ", money " + Fields.Money
			+ ", id " + Fields.Id + ", list " + (Fields.List == null ? "null" : string.Join("+", Fields.List)) + ", shared " + Fields.Shared;
	}

	private static void Fill(int seed)
	{
		Fields.Count = seed;
		Fields.Name = "name " + seed;
		Fields.Pair = new Pair { Name = "pair " + seed, Number = seed * 2, Extra = seed * 3 };
		Fields.Wide = seed * 10000000000L;
		Fields.Real = seed + 0.5;
		Fields.Small = (byte)seed;
		Fields.Money = seed + 0.25m;
		Fields.Id = new Guid(seed, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);
		Fields.List = new List<int> { seed, seed + 1 };
		Fields.Shared += seed;
	}

	private static void Increment(ref int value)
	{
		value++;
	}

	// ---- one value per thread ----

	private static void Values()
	{
		Fill(1);
		Console.WriteLine("main: " + Describe());
		Run(1, () =>
		{
			Console.WriteLine("thread before it writes: " + Describe());
			Fill(7);
			Console.WriteLine("thread: " + Describe());
		});
		Console.WriteLine("main after the thread: " + Describe());

		// through a reference, and by the atomic operations
		ref int count = ref Fields.Count;
		Increment(ref count);
		Increment(ref Fields.Count);
		Interlocked.Add(ref Fields.Count, 10);
		Fields.Pair.Number += 5;
		Run(2, () =>
		{
			Increment(ref Fields.Count);
			Console.WriteLine("thread by reference: " + Fields.Count + ", " + Volatile.Read(ref Fields.Count));
		});
		Console.WriteLine("main by reference: " + Fields.Count + ", pair number " + Fields.Pair.Number);
	}

	// ---- many threads at once ----

	private static void Together()
	{
		const int Threads = 6;
		const int Rounds = 200000;
		int[] counts = new int[Threads];
		int[] sums = new int[Threads];
		bool[] kept = new bool[Threads];
		var threads = new Thread[Threads];
		var start = new ManualResetEvent(false);
		for (int i = 0; i < Threads; i++)
		{
			int index = i;
			threads[i] = new Thread(() =>
			{
				Number = 10 + index;
				Fields.List = new List<int>();
				Fields.Name = "worker " + index;
				start.WaitOne();
				for (int round = 0; round < Rounds; round++)
				{
					Fields.Count++;
					if (round % 1000 == 0)
					{
						Fields.List.Add(round / 1000 + index);
						Thread.Yield();
					}
				}
				counts[index] = Fields.Count;
				foreach (int value in Fields.List) sums[index] += value;
				kept[index] = Fields.Name == "worker " + index && Number == 10 + index;
			});
			threads[i].Start();
		}
		start.Set();
		foreach (Thread thread in threads) thread.Join();
		Console.WriteLine("counts: " + string.Join(", ", counts));
		Console.WriteLine("sums: " + string.Join(", ", sums));
		Console.WriteLine("kept: " + string.Join(", ", kept));
		Console.WriteLine("main: count " + Fields.Count + ", name " + Fields.Name);
	}

	// ---- initializers, generic classes, private fields ----

	private static void Initializers()
	{
		Console.WriteLine("main: " + Initialized.Value + ", " + (Initialized.Text ?? "null"));
		Run(3, () => Console.WriteLine("thread: " + Initialized.Value + ", " + (Initialized.Text ?? "null")));
		Console.WriteLine("static constructor ran " + Initialized.Runs + " time(s)");
	}

	private static void Generics()
	{
		Generic<int>.Set(5);
		Generic<string>.Set("five");
		Generic<string>.Set("six");
		Generic<List<string>>.Set(new List<string> { "a", "b" });
		Run(4, () =>
		{
			Console.WriteLine("thread before: " + Generic<int>.Value + "/" + Generic<int>.Writes + ", " + (Generic<string>.Value ?? "null") + "/" + Generic<string>.Writes
				+ ", " + (Generic<List<string>>.Value == null ? "null" : "a list"));
			Generic<int>.Set(50);
			Generic<string>.Set("fifty");
			Console.WriteLine("thread: " + Generic<int>.Value + "/" + Generic<int>.Writes + ", " + Generic<string>.Value + "/" + Generic<string>.Writes);
		});
		Console.WriteLine("main: " + Generic<int>.Value + "/" + Generic<int>.Writes + ", " + Generic<string>.Value + "/" + Generic<string>.Writes
			+ ", " + string.Join("", Generic<List<string>>.Value!));

		Console.WriteLine("main: " + Holder.Current.Name + ", same again " + ReferenceEquals(Holder.Current, Holder.Current) + ", depth " + Holder.Enter() + " " + Holder.Enter());
		Run(5, () => Console.WriteLine("thread: " + Holder.Current.Name + ", depth " + Holder.Enter()));
		Console.WriteLine("main: depth " + Holder.Leave());
	}

	// ---- reflection ----

	private static void Reflected()
	{
		FieldInfo field = typeof(Fields).GetField("Count")!;
		Fields.Count = 77;
		Console.WriteLine("main: " + field.GetValue(null));
		Run(6, () =>
		{
			Console.WriteLine("thread: " + field.GetValue(null));
			field.SetValue(null, 88);
			Console.WriteLine("thread after it set: " + Fields.Count);
		});
		Console.WriteLine("main: " + Fields.Count);
	}

	// ---- what a thread static field refers to lives as long as the thread ----

	private const int Objects = 50;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Keep(WeakReference<object>[] references)
	{
		var kept = new object[Objects];
		for (int i = 0; i < Objects; i++)
		{
			kept[i] = new object();
			references[i] = new WeakReference<object>(kept[i]);
		}
		Fields.Kept = kept;
		Fields.Pair.Extra = kept[0];
	}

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
	private static void KeepOnThread(WeakReference<object>[] references)
	{
		var filled = new ManualResetEvent(false);
		var done = new ManualResetEvent(false);
		var thread = new Thread(() =>
		{
			Keep(references);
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

	private static void Lifetime()
	{
		var mine = new WeakReference<object>[Objects];
		Keep(mine);
		var theirs = new WeakReference<object>[Objects];
		KeepOnThread(theirs);

		// the thread has ended: nothing refers to its objects any more
		bool gone = false;
		for (int i = 0; i < 20 && !gone; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			gone = Alive(theirs) * 10 <= Objects;
		}
		Console.WriteLine("gone after the thread ended: " + gone);
		Console.WriteLine("alive on the main thread: " + Alive(mine) + " of " + Objects + ", " + (Fields.Kept!.Length + (ReferenceEquals(Fields.Pair.Extra, Fields.Kept[0]) ? 1 : 0)));
	}

	// ---- the threads of the thread pool ----

	private static void Pool()
	{
		const int Items = 40;
		int wrong = 0;
		int ran = 0;
		using var all = new ManualResetEvent(false);
		for (int i = 0; i < Items; i++)
		{
			int item = i + 1;
			ThreadPool.QueueUserWorkItem(_ =>
			{
				// a pool thread keeps what an earlier item left; this item's own value is there until it ends
				Fields.Wide = item * 1000L + Environment.CurrentManagedThreadId;
				Fields.Name = "item " + item;
				for (int spin = 0; spin < 50; spin++) Thread.Yield();
				if (Fields.Wide != item * 1000L + Environment.CurrentManagedThreadId || Fields.Name != "item " + item) Interlocked.Increment(ref wrong);
				if (Interlocked.Increment(ref ran) == Items) all.Set();
			});
		}
		all.WaitOne();
		Console.WriteLine("pool: " + ran + " items, " + wrong + " saw the value of another thread");
	}

	private static void Main()
	{
		Console.WriteLine("-- values");
		Values();
		Console.WriteLine("-- together");
		Together();
		Console.WriteLine("-- initializers");
		Initializers();
		Console.WriteLine("-- generic classes");
		Generics();
		Console.WriteLine("-- reflection");
		Reflected();
		Console.WriteLine("-- lifetime");
		Lifetime();
		Console.WriteLine("-- thread pool");
		Pool();
		Console.WriteLine("main at the end: number " + Number + ", name " + Fields.Name + ", wide " + Fields.Wide);
	}
}