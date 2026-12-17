using System;
using System.Runtime.CompilerServices;

// Protected regions that one call of a method enters a million times, in a program without threads
// (Tests/TryLoopsThreads is the same with a thread, which is another kind of code on asm.js).
//
// The results are checked, but the test is as much about time: entering a region has to cost the same the
// millionth time as the first. On asm.js it once cost more with every entry made by the same call:
// n * n / 2 steps for n entries, 7 seconds for 160,000. With that the loops below run for hours, and the test
// fails by its time limit.
//
// The regions of the long loops call no method, so that a loop stays inside one call of its C function, and
// each of them can throw (the index of an array). The short loops throw for real.
internal static class Program
{
	private const int Entries = 1000000;
	private const int Throws = 2000;

	private static readonly int[] s_data = { 3, 1, 4, 1, 5, 9, 2, 6 };
	private static int s_finally;

	private static int FinallyInLoop(int n)
	{
		int sum = 0;
		for (int i = 0; i < n; ++i)
		{
			try { sum += s_data[i & 7]; }
			finally { ++s_finally; }
		}
		return sum;
	}

	private static int CatchInLoop(int n)
	{
		int sum = 0;
		for (int i = 0; i < n; ++i)
		{
			try { sum += s_data[i & 7]; }
			catch (IndexOutOfRangeException) { sum = -1; }
		}
		return sum;
	}

	private static int FilterInLoop(int n)
	{
		int sum = 0;
		for (int i = 0; i < n; ++i)
		{
			try { sum += s_data[i & 7]; }
			catch (Exception e) when (e is IndexOutOfRangeException) { sum = -1; }
		}
		return sum;
	}

	private static int NestedInLoop(int n)
	{
		int sum = 0;
		int done = 0;
		for (int i = 0; i < n; ++i)
		{
			try
			{
				try { sum += s_data[i & 7]; }
				finally { ++done; }
			}
			catch (IndexOutOfRangeException) { sum = -1; }
		}
		return sum + done;
	}

	private static int TwoRegionsInLoop(int n)
	{
		int sum = 0;
		int done = 0;
		for (int i = 0; i < n; ++i)
		{
			try { sum += s_data[i & 7]; }
			finally { ++done; }

			try { sum -= s_data[(i + 1) & 7]; }
			catch (IndexOutOfRangeException) { sum = -1; }
		}
		return sum + done;
	}

	// the region is left in three ways: at its end, with 'continue' and with 'break'
	private static int LeaveInLoop(int n)
	{
		int sum = 0;
		int done = 0;
		for (int i = 0; ; ++i)
		{
			try
			{
				if (i >= n) break;
				if ((i & 3) == 0) continue;
				sum += s_data[i & 7];
			}
			finally { ++done; }
		}
		return sum + done;
	}

	// every second entry throws, and every entry runs the finally block
	private static int ThrowInLoop(int n)
	{
		int caught = 0;
		int passed = 0;
		int done = 0;
		for (int i = 0; i < n; ++i)
		{
			try
			{
				try
				{
					if ((i & 1) == 0) throw new InvalidOperationException();
					++passed;
				}
				finally { ++done; }
			}
			catch (InvalidOperationException) { ++caught; }
		}
		return caught * 1000000 + passed * 1000 + done / 1000;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Fail(int i)
	{
		if ((i & 1) == 0) throw new ArgumentException(i.ToString());
		return i;
	}

	// the exception comes out of a method the region calls; a filter turns down every fourth
	private static int ThrowFromCallInLoop(int n)
	{
		int caught = 0;
		int turnedDown = 0;
		int sum = 0;
		for (int i = 0; i < n; ++i)
		{
			try
			{
				try { sum += Fail(i) & 1; }
				catch (ArgumentException e) when ((i & 3) == 0 && e.Message.Length != 0) { ++caught; }
			}
			catch (ArgumentException) { ++turnedDown; }
		}
		return caught * 1000000 + turnedDown * 1000 + sum / 1000;
	}

	// a method that is called a million times and enters its region once each time
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int OneEntry(int i)
	{
		try { return s_data[i & 7]; }
		finally { ++s_finally; }
	}

	private static int CallsInLoop(int n)
	{
		int sum = 0;
		for (int i = 0; i < n; ++i) sum += OneEntry(i);
		return sum;
	}

	private static void Main()
	{
		Console.WriteLine("finally " + FinallyInLoop(Entries) + " " + s_finally);
		Console.WriteLine("catch " + CatchInLoop(Entries));
		Console.WriteLine("filter " + FilterInLoop(Entries));
		Console.WriteLine("nested " + NestedInLoop(Entries));
		Console.WriteLine("two regions " + TwoRegionsInLoop(Entries));
		Console.WriteLine("leave " + LeaveInLoop(Entries));
		Console.WriteLine("throw " + ThrowInLoop(Throws));
		Console.WriteLine("throw from a call " + ThrowFromCallInLoop(Throws));
		Console.WriteLine("calls " + CallsInLoop(Entries) + " " + s_finally);
		Console.WriteLine("done");
	}
}
