using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// Exceptions in methods that native code calls. Such a method can throw and catch as any other. An
// exception that leaves it goes on to the handlers of the code that made the native call, as on .NET on
// Windows, and the thread and the garbage collector carry on as if the calls had returned.
//
// The methods are called through their function pointers, which is a call out of the program and back in.
internal static unsafe class Program
{
	private static delegate* unmanaged[Cdecl]<int, int> s_throws;
	private static volatile bool s_caught;
	private static volatile bool s_done;

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int Guarded(int value)
	{
		try
		{
			if (value > 0) throw new InvalidOperationException("thrown for " + value);
			return 0;
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("caught in the callback: " + e.Message);
			return value * 2;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int Throws(int value)
	{
		if (value < 0) return -value;
		throw new InvalidOperationException("thrown for " + value);
	}

	/// <summary>Calls out and back in again, and catches what comes back for odd values only.</summary>
	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int Nested(int value)
	{
		try
		{
			return s_throws(value);
		}
		catch (InvalidOperationException e) when (value % 2 == 1)
		{
			Console.WriteLine("caught in the outer callback: " + e.Message);
			return 100 + value;
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static WeakReference<object>[] Drop()
	{
		var references = new WeakReference<object>[50];
		for (int i = 0; i < references.Length; i++) references[i] = new WeakReference<object>(new object());
		return references;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Gone(WeakReference<object>[] references)
	{
		int gone = 0;
		foreach (WeakReference<object> reference in references)
		{
			if (!reference.TryGetTarget(out _)) gone++;
		}
		return gone;
	}

	/// <summary>Five collections, and in how many of them what was dropped before was freed.</summary>
	private static int Collect()
	{
		int collected = 0;
		for (int round = 0; round < 5; round++)
		{
			WeakReference<object>[] references = Drop();
			GC.Collect();
			if (Gone(references) * 10 >= references.Length * 9) collected++;
		}
		return collected;
	}

	private static int Main()
	{
		delegate* unmanaged[Cdecl]<int, int> guarded = &Guarded;
		delegate* unmanaged[Cdecl]<int, int> nested = &Nested;
		s_throws = &Throws;

		Console.WriteLine("returned " + guarded(21));
		Console.WriteLine("returned " + s_throws(-7));

		try
		{
			Console.WriteLine("not reached: returned " + s_throws(1));
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("caught by the caller: " + e.Message);
		}
		finally
		{
			Console.WriteLine("finally of the caller");
		}

		// through two calls from native code
		Console.WriteLine("returned " + nested(3));
		try
		{
			Console.WriteLine("not reached: returned " + nested(4));
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("caught by the caller: " + e.Message);
		}

		// many times, with collections on the way
		int caught = 0;
		for (int i = 1; i <= 1000; i++)
		{
			try
			{
				nested(i * 2);
			}
			catch (InvalidOperationException)
			{
				caught++;
			}
			if (i % 100 == 0) GC.Collect();
		}
		Console.WriteLine("caught " + caught + " of 1000, " + Collect() + " of 5 collections freed what was dropped");

		// a thread that caught such an exception is an ordinary thread again: collections do not wait for it while it sleeps
		var thread = new Thread(() =>
		{
			try
			{
				nested(6);
			}
			catch (InvalidOperationException)
			{
				s_caught = true;
			}
			while (!s_done) Thread.Sleep(1);
		});
		thread.Start();
		while (!s_caught) Thread.Sleep(1);
		int collected = Collect();
		s_done = true;
		thread.Join();
		Console.WriteLine("on a thread: " + collected + " of 5 collections freed what was dropped");
		return 0;
	}
}