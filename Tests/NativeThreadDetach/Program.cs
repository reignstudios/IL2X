using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// Native code that starts threads of its own, calls the program on them, and says when such a thread ends.
// .NET is told by the operating system. In IL2X the native code calls il2x_thread_detach of the runtime on
// the thread before it ends: what the thread held in thread static fields and in ThreadLocal objects is
// then let go, and its Thread object is the one of a thread that has ended.
//
// The native code is DetachNative.c of this directory, which the test runner builds with the compiler of
// the run and links into the program. ExpectedOutput.txt is what the same program prints when it runs on
// .NET with the library as a DLL.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int Callback(int value);

internal static class Program
{
	private const string Library = "DetachNative";

	// what a thread of the library does besides calling back, see DetachNative.c
	private const int Before = 1;
	private const int After = 2;
	private const int Twice = 4;
	private const int Again = 8;

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int detach_threads();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int detach_call_on_threads(Callback callback, int count, int steps, int threads);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void detach_here();

	// false on asm.js, where the library has no threads and calls back on the thread it is called on
	private static bool s_nativeThreads;
	private static int s_mainId;

	[ThreadStatic] private static object? t_held;
	[ThreadStatic] private static int t_calls;
	[ThreadStatic] private static int t_inside;
	private static readonly ThreadLocal<object> s_local = new ThreadLocal<object>();
	private static readonly ThreadLocal<int> s_tracked = new ThreadLocal<int>(true);

	private static readonly List<Thread> s_threads = new List<Thread>();
	private static readonly List<WeakReference<object>> s_values = new List<WeakReference<object>>();
	private static int s_wrong;
	private static int s_insideWrong;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Garbage()
	{
		for (int i = 0; i < 50; i++) GC.KeepAlive(new byte[64]);
	}

	// ---- threads that say when they end ----

	/// <summary>The first call on a thread: the thread holds two objects nothing else holds, and is remembered.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Arrive()
	{
		var held = new object();
		var local = new object();
		t_held = held;
		s_local.Value = local;
		lock (s_threads)
		{
			s_threads.Add(Thread.CurrentThread);
			s_values.Add(new WeakReference<object>(held));
			s_values.Add(new WeakReference<object>(local));
		}
	}

	private static int Visit(int value)
	{
		if (t_calls++ == 0) Arrive();
		s_tracked.Value = t_calls;
		Garbage();
		if (value == 1) GC.Collect();

		// what the thread has of its own is there in every later call
		if (t_held == null || !s_local.IsValueCreated || s_tracked.Value != t_calls) Interlocked.Increment(ref s_wrong);
		return value;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Alive()
	{
		int alive = 0;
		lock (s_threads)
		{
			foreach (WeakReference<object> value in s_values)
			{
				if (value.TryGetTarget(out _)) alive++;
			}
		}
		return alive;
	}

	private static bool Gone()
	{
		for (int i = 0; i < 20; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			if (Alive() * 10 <= s_values.Count) return true;
		}
		return false;
	}

	private static void Ended()
	{
		const int Single = 20;
		const int Together = 8;
		const int Threads = Single + Together;

		var visit = new Callback(Visit);
		int sum = 0;
		for (int i = 0; i < Single; i++) sum += detach_call_on_threads(visit, 3, After, 1);
		sum += detach_call_on_threads(visit, 3, After, Together);
		Console.WriteLine("calls gave " + sum + ", wrong " + s_wrong);

		// each of them was a thread of its own to the program, and has ended
		int ended = 0;
		var ids = new HashSet<int>();
		foreach (Thread thread in s_threads)
		{
			if (!thread.IsAlive && thread.Join(0)) ended++;
			ids.Add(thread.ManagedThreadId);
		}
		bool expected = s_nativeThreads
			? s_threads.Count == Threads && ended == Threads && ids.Count == Threads && !ids.Contains(s_mainId)
			: s_threads.Count == 1 && ended == 0 && ids.Contains(s_mainId);
		Console.WriteLine("threads of their own that have ended: " + expected);

		// what they held in a thread static field and in a ThreadLocal is let go
		bool gone = Gone();
		Console.WriteLine("what they held is gone: " + (s_nativeThreads ? gone : !gone));

		// a ThreadLocal that tracks all values keeps theirs
		IList<int> tracked = s_tracked.Values;
		int total = 0;
		foreach (int value in tracked) total += value;
		Console.WriteLine("tracked values: " + total + ", one of each thread: " + (tracked.Count == (s_nativeThreads ? Threads : 1)));
		GC.KeepAlive(visit);
	}

	// ---- saying it at other times ----

	private static int Plain(int value)
	{
		// the thread has what every thread has, also when it comes back after it said that it ends
		t_calls++;
		if (!s_local.IsValueCreated) s_local.Value = new object();
		if (Thread.CurrentThread.ManagedThreadId == 0) Interlocked.Increment(ref s_wrong);
		Garbage();
		if (value == 1) GC.Collect();
		return value * 2;
	}

	private static void OtherTimes()
	{
		var plain = new Callback(Plain);
		int twice = detach_call_on_threads(plain, 5, Before | After | Twice, 4);
		int again = detach_call_on_threads(plain, 5, After | Again, 4);
		int never = detach_call_on_threads(plain, 5, 0, 4);
		Console.WriteLine("said before the first call and twice after the last: " + twice);
		Console.WriteLine("carried on after saying it: " + again);
		Console.WriteLine("never said it: " + never);

		int many = 0;
		for (int i = 0; i < 25; i++) many += detach_call_on_threads(plain, 2, After, 8);
		Console.WriteLine("many threads: " + many + ", wrong " + s_wrong);
		GC.KeepAlive(plain);
	}

	// ---- where it changes nothing ----

	private static int Inside(int value)
	{
		t_held ??= new object();
		object held = t_held;
		Thread current = Thread.CurrentThread;
		int calls = ++t_inside;

		detach_here();
		Garbage();
		GC.Collect();
		if (!ReferenceEquals(t_held, held) || !ReferenceEquals(Thread.CurrentThread, current) || t_inside != calls || !current.IsAlive) Interlocked.Increment(ref s_insideWrong);
		return value + 1;
	}

	private static void NoEffect()
	{
		// the main thread
		var marker = new object();
		t_held = marker;
		Thread me = Thread.CurrentThread;
		detach_here();
		bool main = ReferenceEquals(t_held, marker) && ReferenceEquals(Thread.CurrentThread, me) && me.IsAlive && me.ManagedThreadId == s_mainId;

		// a thread the program started
		bool own = false;
		var thread = new Thread(() =>
		{
			var mine = new object();
			t_held = mine;
			s_local.Value = mine;
			Thread current = Thread.CurrentThread;
			detach_here();
			GC.Collect();
			own = ReferenceEquals(t_held, mine) && ReferenceEquals(s_local.Value, mine) && ReferenceEquals(Thread.CurrentThread, current) && current.IsAlive;
		});
		thread.Start();
		thread.Join();

		// a thread of native code, while the program still runs on it
		var inside = new Callback(Inside);
		int sum = detach_call_on_threads(inside, 3, After, 2);
		Console.WriteLine("nothing changes on the main thread: " + main + ", on a thread of the program: " + own + ", inside a call: " + (s_insideWrong == 0) + " (" + sum + ")");
		GC.KeepAlive(inside);
	}

	private static void Main()
	{
		s_mainId = Environment.CurrentManagedThreadId;
		s_nativeThreads = detach_threads() != 0;

		Ended();
		OtherTimes();
		NoEffect();
		Console.WriteLine("done");
	}
}
