using System;
using System.Threading;

// Loops whose only way back to their start is the end of a protected region, on a thread that neither
// allocates nor calls anything, while the main thread collects.
//
// A collection has to stop every thread, and a thread in a loop stops where the loop goes back to its
// start. In these loops that place is a 'leave': the 'continue' in a try block, the end of a catch block,
// and a 'continue' that runs a finally block first. A loop that does not ask there whether a collection
// waits never stops, and the collection, with it the program, never ends. Where threads are emulated
// (asm.js), the same place is where the loop lets the other threads run.
internal static class Program
{
	private sealed class Failure : Exception
	{
	}

	private static readonly Failure s_failure = new Failure();
	private static volatile bool s_stop;
	private static volatile bool s_started;
	private static int s_count;
	private static int s_done;

	// back from the try block
	private static void FromTry()
	{
		int count = 0;
		while (true)
		{
			try
			{
				s_started = true;
				if (s_stop) break;
				count++;
				continue;
			}
			catch (Failure)
			{
				count = -1;
			}
		}
		s_count = count;
	}

	// back from the catch block: the exception is one object, so that throwing it allocates nothing
	private static void FromCatch()
	{
		int count = 0;
		while (true)
		{
			try
			{
				s_started = true;
				if (s_stop) break;
				throw s_failure;
			}
			catch (Failure)
			{
				count++;
			}
		}
		s_count = count;
	}

	// back from the try block through a finally block
	private static void ThroughFinally()
	{
		int count = 0;
		int done = 0;
		while (true)
		{
			try
			{
				s_started = true;
				if (s_stop) break;
				count++;
				continue;
			}
			finally
			{
				done++;
			}
		}
		s_count = count;
		s_done = done;
	}

	private static void Run(string name, ThreadStart loop)
	{
		s_stop = false;
		s_started = false;
		s_count = 0;
		s_done = 0;

		var thread = new Thread(loop);
		thread.Start();
		while (!s_started) Thread.Yield();

		object? kept = null;
		for (int round = 0; round < 10; round++)
		{
			for (int i = 0; i < 1000; i++) kept = new byte[1000];
			GC.Collect();
		}

		s_stop = true;
		thread.Join();
		Console.WriteLine(name + ": collected " + (kept != null) + ", looped " + (s_count > 0) + ", finally blocks " + (s_done == 0 ? "none" : s_done == s_count + 1 ? "all" : "some"));
	}

	private static void Main()
	{
		Run("from try", FromTry);
		Run("from catch", FromCatch);
		Run("through finally", ThroughFinally);
		Console.WriteLine("done");
	}
}
