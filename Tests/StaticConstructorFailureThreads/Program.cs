using System;
using System.Threading;

// A static constructor that throws while other threads wait for it: the thread that ran it and the threads
// that waited all get the same TypeInitializationException, and so does every access afterwards, on any thread.
// The constructor runs once.

internal static class Log
{
	public static int Runs;
	public static volatile bool Started;
}

internal class Slow
{
	public static int Value;

	static Slow()
	{
		Interlocked.Increment(ref Log.Runs);
		Value = 9;
		Log.Started = true;
		// long enough for the other threads to come and wait. The constructor waits for nothing they or the
		// main thread do: with the threads of asm.js a static constructor cannot (SPEC.md, Thread emulation).
		Thread.Sleep(200);
		throw new InvalidOperationException("slow constructor failed");
	}
}

internal static class Program
{
	private static object? Access()
	{
		try
		{
			return Slow.Value;
		}
		catch (Exception e)
		{
			return e;
		}
	}

	private static void Main()
	{
		var results = new object?[3];

		// these need the type as soon as its constructor runs, which the main thread starts below
		var waiters = new Thread[2];
		for (int i = 0; i != waiters.Length; ++i)
		{
			int index = i;
			waiters[i] = new Thread(() =>
			{
				while (!Log.Started) Thread.Sleep(1);
				results[index] = Access();
			});
			waiters[i].Start();
		}

		object? first = Access();
		foreach (var waiter in waiters) waiter.Join();

		var late = new Thread(() => results[2] = Access());
		late.Start();
		late.Join();

		var failure = first as TypeInitializationException;
		Console.WriteLine("the thread that ran the constructor: " + Describe(first));
		Console.WriteLine("inner: " + failure?.InnerException?.GetType().Name + ": " + failure?.InnerException?.Message);
		Console.WriteLine("the threads that waited get the same object: " + ReferenceEquals(results[0], first) + " " + ReferenceEquals(results[1], first));
		Console.WriteLine("a thread started afterwards: " + ReferenceEquals(results[2], first));
		Console.WriteLine("this thread again: " + ReferenceEquals(Access(), first));
		Console.WriteLine("the constructor ran " + Log.Runs + " time(s)");
	}

	private static string Describe(object? result)
	{
		if (result is TypeInitializationException e) return e.GetType().Name + " [" + e.TypeName + "]";
		return result is Exception other ? other.GetType().Name : "value " + result;
	}
}