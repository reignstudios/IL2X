using System;
using System.Runtime.InteropServices;
using System.Threading;

// il2x_thread_detach, which native code calls on a thread it started before that thread ends (see the
// NativeThreadDetach test), in a program that never starts a thread: the program has its main thread only,
// and the call changes nothing, whether native code calls the program or not.
//
// The native code is NoThreadsNative.c of this directory, which the test runner builds with the compiler
// of the run and links into the program. ExpectedOutput.txt is what the same program prints when it runs on
// .NET with the library as a DLL.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate int Callback(int value);

internal static class Program
{
	private const string Library = "NoThreadsNative";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern void no_threads_detach();

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	private static extern int no_threads_call(Callback callback, int value);

	[ThreadStatic] private static object? t_held;
	[ThreadStatic] private static int t_calls;
	private static readonly ThreadLocal<string> s_local = new ThreadLocal<string>(() => "local");

	private static bool Intact(object held, Thread thread, int calls)
	{
		for (int i = 0; i < 100; i++) GC.KeepAlive(new byte[256]);
		GC.Collect();
		return ReferenceEquals(t_held, held) && ReferenceEquals(Thread.CurrentThread, thread) && t_calls == calls && s_local.Value == "local";
	}

	private static void Main()
	{
		var held = new object();
		t_held = held;
		t_calls = 1;
		Thread thread = Thread.CurrentThread;
		int id = thread.ManagedThreadId;
		Console.WriteLine("before: " + Intact(held, thread, 1));

		no_threads_detach();
		Console.WriteLine("after the call: " + Intact(held, thread, 1));

		var callback = new Callback(value =>
		{
			t_calls++;
			no_threads_detach();
			return Intact(held, thread, 2) ? value * 3 : -1;
		});
		int result = no_threads_call(callback, 14);
		Console.WriteLine("around and inside a call from native code: " + result + ", " + Intact(held, thread, 2));
		Console.WriteLine("the main thread: " + (Environment.CurrentManagedThreadId == id));
		GC.KeepAlive(callback);
	}
}
