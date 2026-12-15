using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// A thread that is inside a native function does not hold up a garbage collection, however long the function
// takes, and native code can call back into the program on that thread or on a thread of its own while
// collections run. As in .NET, the thread leaves compiled code for the time of a P/Invoke call or of a call
// through an unmanaged function pointer, and comes back for the time of a call from native code.
//
// The native code is TransitionNative.c of this directory, which the test runner builds with the compiler
// of the run and links into the program. ExpectedOutput.txt is what the same program prints when it runs on
// .NET with the library as a DLL.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int Callback(int value);

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate void WaitFunction();

internal sealed class Item
{
	public int Id;
	public Item? Next;

	public Item(int id)
	{
		Id = id;
	}
}

internal static unsafe class Program
{
	private const string Library = "TransitionNative";
	private const int Rounds = 5;
	private const int PerRound = 50;

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void transition_wait();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int transition_is_inside();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void transition_release();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void transition_reset();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern IntPtr transition_get_wait();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int transition_call(Callback callback, int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "transition_call")]
	private static extern int transition_call_pointer(IntPtr callback, int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int transition_wait_and_call(Callback callback, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int transition_call_on_thread(Callback callback, int count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int transition_threads();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	[SuppressGCTransition]
	private static extern int transition_add(int left, int right);

	// ---- objects that are dropped, and whether a collection freed them ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference<Item>[] Drop(int round)
	{
		var references = new WeakReference<Item>[PerRound];
		for (int i = 0; i < PerRound; i++) references[i] = new WeakReference<Item>(new Item(round * PerRound + i));
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Gone(WeakReference<Item>[] references)
	{
		int gone = 0;
		foreach (WeakReference<Item> reference in references)
		{
			if (!reference.TryGetTarget(out _)) gone++;
		}
		return gone;
	}

	/// <summary>Collections on this thread, and in how many of them what was dropped before was freed.</summary>
	private static int Collect()
	{
		int collected = 0;
		for (int round = 0; round < Rounds; round++)
		{
			WeakReference<Item>[] references = Drop(round);
			GC.Collect();
			if (Gone(references) * 10 >= PerRound * 9) collected++;
		}
		return collected;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Item MakeList(int count)
	{
		Item? list = null;
		for (int i = count; i > 0; i--) list = new Item(i) { Next = list };
		return list!;
	}

	private static int Sum(Item? list)
	{
		int sum = 0;
		for (Item? item = list; item != null; item = item.Next) sum += item.Id;
		return sum;
	}

	// ---- a thread inside a native function ----

	/// <summary>Runs <paramref name="wait"/> on a thread, collects while the thread is inside the native function, then lets it return.</summary>
	private static void CollectWhileInside(string how, Action wait)
	{
		transition_reset();
		int kept = 0;
		var thread = new Thread(() =>
		{
			// only this frame refers to the list while the thread is inside the function
			Item list = MakeList(1000);
			wait();
			kept = Sum(list);
		});
		thread.Start();
		while (transition_is_inside() == 0) Thread.Sleep(1);

		int collected = Collect();
		transition_release();
		thread.Join();
		Console.WriteLine(how + ": " + collected + " of " + Rounds + " collections freed what was dropped, the thread kept " + kept);
	}

	// ---- calls from native code ----

	private static delegate* unmanaged[Cdecl]<void> s_wait;
	private static int s_calls;

	/// <summary>What native code calls: allocates, collects, and gives back a value that depends on both.</summary>
	private static int Work(int value)
	{
		Interlocked.Increment(ref s_calls);
		Item list = MakeList(100 + value);
		for (int i = 0; i < 20; i++) MakeList(50);
		GC.Collect();
		return Sum(list) + value;
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int WorkUnmanaged(int value)
	{
		return Work(value) + 1;
	}

	private static void Callbacks()
	{
		// the caller's objects are still there after a call that collected on the way
		Item mine = MakeList(2000);
		var callback = new Callback(Work);
		int result = transition_call(callback, 5);
		Console.WriteLine("callback: " + result + ", the caller kept " + Sum(mine));

		// a function pointer of an [UnmanagedCallersOnly] method
		delegate* unmanaged[Cdecl]<int, int> pointer = &WorkUnmanaged;
		result = transition_call_pointer((IntPtr)pointer, 6);
		Console.WriteLine("[UnmanagedCallersOnly]: " + result + ", the caller kept " + Sum(mine));

		// nested: the callback calls out again, and that call calls back
		var nested = new Callback(value => value == 0 ? Work(0) : transition_call(callback, value) + Sum(MakeList(10)));
		result = transition_call(nested, 7);
		Console.WriteLine("nested callback: " + result + ", the caller kept " + Sum(mine));

		// a thread that waits in native code, is collected around, and is then called back there
		transition_reset();
		int total = 0;
		var thread = new Thread(() => total = transition_wait_and_call(callback, 10));
		thread.Start();
		while (transition_is_inside() == 0) Thread.Sleep(1);
		int collected = Collect();
		transition_release();
		while (thread.IsAlive)
		{
			GC.Collect();
			Thread.Sleep(1);
		}
		thread.Join();
		Console.WriteLine("callbacks after a wait: " + total + ", " + collected + " of " + Rounds + " collections freed what was dropped");

		// threads that native code starts: each calls back several times and ends
		int calls = s_calls;
		int sum = 0;
		for (int i = 0; i < 10; i++) sum += transition_call_on_thread(callback, 4);
		Console.WriteLine("callbacks on threads of native code: " + sum + " in " + (s_calls - calls) + " calls, the caller kept " + Sum(mine));
		GC.KeepAlive(callback);
		GC.KeepAlive(nested);
	}

	// ---- what a thread of native code is to the program ----

	[ThreadStatic] private static int t_id;
	[ThreadStatic] private static int t_calls;
	private static readonly ThreadLocal<int> s_localCalls = new ThreadLocal<int>();
	private static int s_mainId;
	private static bool s_nativeThreads;
	private static int s_seen;
	private static int s_changed;
	private static int s_unexpected;

	/// <summary>What native code calls on its threads: the thread has an object, a number and values of its own, which stay what they are.</summary>
	private static int Seen(int value)
	{
		Interlocked.Increment(ref s_seen);
		int id = Thread.CurrentThread.ManagedThreadId;
		if (t_calls == 0) t_id = id;
		t_calls++;
		s_localCalls.Value++;

		// nothing here holds on to the Thread object over the collection
		for (int i = 0; i < 20; i++) MakeList(50);
		GC.Collect();

		Thread current = Thread.CurrentThread;
		if (current.ManagedThreadId != t_id || Environment.CurrentManagedThreadId != t_id || s_localCalls.Value != t_calls) Interlocked.Increment(ref s_changed);

		// a thread native code started is not the main thread, is a background thread, and starts without values
		bool main = id == s_mainId;
		bool expected = s_nativeThreads ? !main && current.IsBackground && current.IsAlive && t_calls == value + 1 : main;
		if (!expected) Interlocked.Increment(ref s_unexpected);
		return value;
	}

	private static void NativeThreads()
	{
		s_mainId = Environment.CurrentManagedThreadId;
		s_nativeThreads = transition_threads() != 0;
		Thread mainThread = Thread.CurrentThread;
		var seen = new Callback(Seen);
		int sum = 0;
		for (int i = 0; i < 10; i++) sum += transition_call_on_thread(seen, 4);
		GC.Collect();
		Console.WriteLine("threads of native code: " + s_seen + " calls gave " + sum + ", " + s_changed + " saw their thread change, " + s_unexpected
			+ " were not what such a thread is, the main thread is itself: " + (ReferenceEquals(mainThread, Thread.CurrentThread) && Thread.CurrentThread.ManagedThreadId == s_mainId));
		GC.KeepAlive(seen);
	}

	private static void Main()
	{
		CollectWhileInside("P/Invoke", () => transition_wait());

		s_wait = (delegate* unmanaged[Cdecl]<void>)transition_get_wait();
		CollectWhileInside("function pointer", () => s_wait());

		WaitFunction function = Marshal.GetDelegateForFunctionPointer<WaitFunction>(transition_get_wait());
		CollectWhileInside("delegate", () => function());

		Callbacks();
		NativeThreads();

		// [SuppressGCTransition]: an ordinary call as far as the program can tell
		int added = 0;
		for (int i = 0; i < 1000; i++) added = transition_add(added, i);
		Console.WriteLine("[SuppressGCTransition]: " + added);
	}
}
