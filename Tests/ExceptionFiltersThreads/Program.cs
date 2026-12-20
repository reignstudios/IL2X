using System;
using System.Runtime.CompilerServices;
using System.Threading;

// Exception filters (catch ... when) in a program that starts threads. With the threads of asm.js a method
// returns to a scheduler for every call it makes, a filter included, and comes back into its try blocks and
// into the filter afterwards: an exception of a call the filter made has to end the filter and count as a
// "no", as everywhere else. No finally block prints between a throw and its filter here, so the output does
// not depend on when filters run (ExceptionEdges has that).

internal static class Program
{
	private static int depth;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Throw(Exception e) => throw e;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Say(string text, bool result)
	{
		Console.WriteLine("  filter: " + text);
		return result;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Throws(string text)
	{
		Console.WriteLine("  filter: " + text);
		throw new InvalidOperationException(text);
	}

	// throws a few calls further down
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ThrowsDeep(string text, int calls)
	{
		if (calls != 0) return ThrowsDeep(text, calls - 1);
		return Throws(text);
	}

	// gives the other threads a turn in the middle of the filter
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Waits(string text, bool result)
	{
		Thread.Sleep(5);
		Thread.Yield();
		return Say(text, result);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool CatchesItsOwn(string text)
	{
		try
		{
			Throw(new FormatException(text));
		}
		catch (FormatException e)
		{
			Console.WriteLine("  filter: caught its own " + e.Message);
		}
		return true;
	}

	private static void FilterThrows()
	{
		try
		{
			try
			{
				Throw(new ArgumentException("first"));
			}
			catch (ArgumentException) when (Throws("throws"))
			{
				Console.WriteLine("  never");
			}
			catch (ArgumentException e)
			{
				Console.WriteLine("  next handler: " + e.Message);
			}
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("  never: the exception of a filter is dropped");
		}
	}

	private static void FilterThrowsDeep()
	{
		try
		{
			Throw(new ArgumentException("second"));
		}
		catch (ArgumentException) when (ThrowsDeep("throws three calls down", 3))
		{
			Console.WriteLine("  never");
		}
		catch (Exception e) when (Say("next filter sees " + e.GetType().Name + " " + e.Message, true))
		{
			Console.WriteLine("  handler: " + e.Message);
		}
	}

	private static void NoHandlerTakesIt()
	{
		try
		{
			try
			{
				Throw(new ArgumentException("third"));
			}
			catch (ArgumentException) when (Throws("throws, and there is no other handler"))
			{
				Console.WriteLine("  never");
			}
		}
		catch (Exception e)
		{
			Console.WriteLine("  outer handler: " + e.GetType().Name + " " + e.Message);
		}
	}

	private static void FilterWaits()
	{
		try
		{
			Throw(new ArgumentException("fourth"));
		}
		catch (ArgumentException) when (Waits("waits and says no", false))
		{
			Console.WriteLine("  never");
		}
		catch (ArgumentException e) when (Waits("waits and says yes", true))
		{
			Console.WriteLine("  handler: " + e.Message);
		}
	}

	private static void FilterCatchesItsOwn()
	{
		try
		{
			Throw(new ArgumentException("fifth"));
		}
		catch (ArgumentException e) when (CatchesItsOwn("inner") && Say("still has " + e.Message, true))
		{
			Console.WriteLine("  handler: " + e.Message);
		}
	}

	// the method is inside two of its try blocks and a catch handler when the filter runs
	private static void Nested()
	{
		int state = 1;
		try
		{
			state = 2;
			try
			{
				Throw(new ArgumentException("outer"));
			}
			catch (ArgumentException outer)
			{
				state = 3;
				try
				{
					state = 4;
					Throw(new NotSupportedException("inner"));
				}
				catch (NotSupportedException) when (Throws("throws inside a handler"))
				{
					Console.WriteLine("  never");
				}
				catch (NotSupportedException inner) when (Waits("says yes inside a handler", true))
				{
					Console.WriteLine("  handler: " + inner.Message + " after " + outer.Message + ", state " + state);
					state = 5;
				}
				Throw(new FormatException("from the handler, state " + state));
			}
		}
		catch (FormatException e)
		{
			Console.WriteLine("  outermost handler: " + e.Message);
		}
	}

	// a filter that runs the same method again, with a filter that throws
	private static void Recursive(int level)
	{
		try
		{
			Throw(new ArgumentException("level " + level));
		}
		catch (ArgumentException) when (Deeper(level))
		{
			Console.WriteLine("  handler of level " + level);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("  second handler of level " + level);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Deeper(int level)
	{
		if (level == 3) throw new InvalidOperationException("the last level");
		depth = level + 1;
		Recursive(level + 1);
		return level % 2 == 0;
	}

	private static void All(string who)
	{
		Console.WriteLine(who + ": a filter that throws");
		FilterThrows();
		Console.WriteLine(who + ": a filter that throws further down");
		FilterThrowsDeep();
		Console.WriteLine(who + ": a filter that throws and no other handler");
		NoHandlerTakesIt();
		Console.WriteLine(who + ": a filter that waits");
		FilterWaits();
		Console.WriteLine(who + ": a filter that catches an exception of its own");
		FilterCatchesItsOwn();
		Console.WriteLine(who + ": inside try blocks and a handler");
		Nested();
		Console.WriteLine(who + ": filters in filters");
		Recursive(0);
		Console.WriteLine("  reached level " + depth);
	}

	private static void Main()
	{
		All("main");

		var thread = new Thread(() => All("thread"));
		thread.Start();
		thread.Join();

		// two threads in their filters at the same time; each keeps to its own exception
		var results = new string[2];
		var threads = new Thread[2];
		for (int i = 0; i != threads.Length; ++i)
		{
			int index = i;
			threads[i] = new Thread(() =>
			{
				int taken = 0, dropped = 0;
				for (int round = 0; round != 20; ++round)
				{
					try
					{
						Throw(new ArgumentException("thread " + index + " round " + round));
					}
					catch (ArgumentException) when (Quiet(round))
					{
						taken += 1;
					}
					catch (ArgumentException e) when (e.Message == "thread " + index + " round " + round)
					{
						dropped += 1;
					}
				}
				results[index] = taken + " taken, " + dropped + " passed on";
			});
			threads[i].Start();
		}
		foreach (var other in threads) other.Join();
		Console.WriteLine("two threads: " + results[0] + "; " + results[1]);
		Console.WriteLine("done");
	}

	// yields, then says yes, says no, or throws
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool Quiet(int round)
	{
		Thread.Yield();
		if (round % 3 == 2) throw new InvalidOperationException("round " + round);
		return round % 3 == 0;
	}
}