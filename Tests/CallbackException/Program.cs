using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

// Exceptions in methods that native code calls. Such a method can throw and catch as any other, and the
// handlers of the code that made the native call are as they were when the call returns. An exception that
// leaves the method is one nobody catches: the program ends there with the report of an unhandled
// exception, and neither a handler nor a finally block of the code that made the native call runs.
//
// That is what .NET Native AOT does, and the expected output is what this program prints there. .NET with
// its JIT on Windows passes the exception on to the caller instead (see DOCS.md, Native calls and the
// garbage collector).
//
// The methods are called through their function pointers, which is a call out of the program and back in.
internal static unsafe class Program
{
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
			if (value < 100) Console.WriteLine("caught in the callback: " + e.Message);
			return value * 2;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int Throws(int value)
	{
		Console.WriteLine("the callback throws");
		throw new InvalidOperationException("nobody catches this, " + value);
	}

	private static int Main()
	{
		// a program with threads: what is done for the garbage collector around native calls is part of it
		var thread = new Thread(() => Console.WriteLine("a thread ran"));
		thread.Start();
		thread.Join();

		delegate* unmanaged[Cdecl]<int, int> guarded = &Guarded;
		Console.WriteLine("returned " + guarded(21));

		// the handlers of the caller are as they were after a call that called back
		try
		{
			throw new ArgumentException("thrown after the call");
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("caught by the caller: " + e.Message);
		}

		// many times, inside a handler of the caller and with collections on the way
		long sum = 0;
		try
		{
			for (int i = 100; i < 1100; i++)
			{
				sum += guarded(i);
				if (i % 100 == 0) GC.Collect();
			}
			throw new ArgumentException("thrown after " + sum);
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("caught by the caller: " + e.Message);
		}

		delegate* unmanaged[Cdecl]<int, int> throws = &Throws;
		try
		{
			Console.WriteLine("returned " + throws(1));
		}
		catch (Exception e)
		{
			Console.WriteLine("not reached: caught " + e.Message);
		}
		finally
		{
			Console.WriteLine("not reached: finally");
		}
		Console.WriteLine("not reached: end");
		return 0;
	}
}