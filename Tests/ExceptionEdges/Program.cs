using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

// Exception handling where the order of things shows: filters against finally blocks, exceptions inside filters
// and finally blocks, and what variables hold after nested handlers. ExpectedOutput.llvm.txt is what .NET prints:
// the LLVM target runs a filter before the finally blocks between the throw and the handler, the C target after
// them (SPEC.md, Exceptions).
internal class FirstException : Exception
{
	public FirstException(string message) : base(message) { }
}

internal class SecondException : FirstException
{
	public SecondException(string message) : base(message) { }
}

internal interface IMarked
{
	int Mark { get; }
}

internal class MarkedException : Exception, IMarked
{
	public MarkedException(string message, int mark) : base(message) { Mark = mark; }
	public int Mark { get; }
}

internal struct Wide
{
	public long A, B, C;
}

internal struct Meter
{
	public int Reading;

	public string Measure(int limit)
	{
		string trace = "";
		try
		{
			Reading += 1;
			Program.Throw(new FirstException("meter"));
		}
		catch (FirstException) when (Reading > limit)
		{
			trace += "over" + Reading;
		}
		catch (FirstException) when (Program.Say("meter filter " + Reading))
		{
			Reading += 10;
			trace += "under" + Reading;
		}
		return trace;
	}
}

internal static class Program
{
	private static int depthReached;

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static void Throw(Exception exception) => throw exception;

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static bool Say(string text)
	{
		Console.WriteLine("  " + text);
		return true;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool SayNo(string text)
	{
		Console.WriteLine("  " + text);
		return false;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool ThrowingFilter(string text)
	{
		Console.WriteLine("  " + text);
		throw new InvalidOperationException("from a filter");
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static bool CatchingFilter(string text)
	{
		try
		{
			Throw(new SecondException("inside a filter"));
		}
		catch (SecondException e)
		{
			Console.WriteLine("  " + text + " caught " + e.Message);
		}
		return true;
	}

	// ---- the order of filters and finally blocks ----

	private static void OrderInOneMethod()
	{
		try
		{
			try
			{
				Throw(new FirstException("one method"));
			}
			finally
			{
				Console.WriteLine("  inner finally");
			}
		}
		catch (FirstException e) when (Say("filter " + e.Message))
		{
			Console.WriteLine("  handler " + e.Message);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void ThrowsThroughFinally(int depth)
	{
		try
		{
			if (depth == 0) Throw(new SecondException("deep"));
			else ThrowsThroughFinally(depth - 1);
		}
		finally
		{
			Console.WriteLine("  finally " + depth);
		}
	}

	private static void OrderAcrossMethods()
	{
		try
		{
			ThrowsThroughFinally(2);
		}
		catch (FirstException e) when (Say("filter " + e.Message))
		{
			Console.WriteLine("  handler " + e.Message);
		}
	}

	private static void FilterSaysNo()
	{
		try
		{
			try
			{
				try
				{
					Throw(new FirstException("turned down"));
				}
				finally
				{
					Console.WriteLine("  inner finally");
				}
			}
			catch (FirstException) when (SayNo("first filter says no"))
			{
				Console.WriteLine("  never");
			}
			catch (SecondException)
			{
				Console.WriteLine("  never either");
			}
			finally
			{
				Console.WriteLine("  middle finally");
			}
		}
		catch (Exception e) when (Say("outer filter"))
		{
			Console.WriteLine("  outer handler " + e.Message);
		}
	}

	private static void FilterThrows()
	{
		try
		{
			try
			{
				Throw(new FirstException("filter throws"));
			}
			catch (FirstException) when (ThrowingFilter("filter that throws"))
			{
				Console.WriteLine("  never");
			}
			catch (FirstException e)
			{
				Console.WriteLine("  next handler " + e.Message);
			}
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("  never: the exception of a filter is swallowed");
		}
	}

	private static void FilterCatches()
	{
		try
		{
			Throw(new FirstException("filter catches"));
		}
		catch (FirstException e) when (CatchingFilter("filter"))
		{
			Console.WriteLine("  handler " + e.Message);
		}
	}

	private static void FilterReadsAndWrites(int seed)
	{
		int before = seed;
		int inside = 0;
		int filters = 0;
		string trace = "";
		for (int i = 0; i != 3; ++i)
		{
			try
			{
				inside = before + i;
				before += 2;
				Throw(new MarkedException("marked", i));
			}
			catch (Exception e) when (e is IMarked marked && marked.Mark != 1 && ++filters != 0)
			{
				trace += "[" + i + ":" + inside + ":" + before + ":" + filters + "]";
			}
			catch (MarkedException e)
			{
				trace += "(" + e.Mark + ":" + inside + ":" + before + ":" + filters + ")";
			}
		}
		Console.WriteLine("  " + trace + " " + before + " " + inside + " " + filters);
	}

	private static T FilterInGeneric<T>(T first, T second, ref int count)
	{
		T result = first;
		try
		{
			count += 1;
			Throw(new FirstException("generic"));
		}
		catch (FirstException) when (!EqualityComparer<T>.Default.Equals(first, second))
		{
			count += 10;
			result = second;
		}
		catch (FirstException)
		{
			count += 100;
		}
		return result;
	}

	// ---- exceptions inside finally blocks ----

	private static void FinallyThrows()
	{
		try
		{
			try
			{
				try
				{
					Throw(new FirstException("first"));
				}
				finally
				{
					Console.WriteLine("  finally throws");
					Throw(new MarkedException("second", 7));
				}
			}
			finally
			{
				Console.WriteLine("  outer finally");
			}
		}
		catch (FirstException e)
		{
			Console.WriteLine("  wrong: " + e.Message);
		}
		catch (MarkedException e)
		{
			Console.WriteLine("  caught " + e.Message + " " + e.Mark);
		}
	}

	private static void FinallyCatches()
	{
		try
		{
			try
			{
				Throw(new FirstException("kept"));
			}
			finally
			{
				try
				{
					try
					{
						Throw(new SecondException("in finally"));
					}
					finally
					{
						Console.WriteLine("  finally in finally");
					}
				}
				catch (SecondException e) when (Say("filter in finally " + e.Message))
				{
					Console.WriteLine("  handler in finally " + e.Message);
				}
			}
		}
		catch (FirstException e)
		{
			Console.WriteLine("  caught " + e.Message + " " + (e is SecondException));
		}
	}

	private static void HandlerThrows()
	{
		try
		{
			try
			{
				Throw(new FirstException("first"));
			}
			catch (FirstException e)
			{
				Console.WriteLine("  handler throws after " + e.Message);
				Throw(new SecondException("from handler"));
			}
			finally
			{
				Console.WriteLine("  finally of the handler's region");
			}
		}
		catch (SecondException e) when (Say("filter " + e.Message))
		{
			Console.WriteLine("  caught " + e.Message);
		}
	}

	private static void Rethrows()
	{
		try
		{
			try
			{
				Throw(new SecondException("again"));
			}
			catch (FirstException e) when (e.Message.Length == 5)
			{
				Console.WriteLine("  rethrows " + e.Message);
				throw;
			}
			finally
			{
				Console.WriteLine("  finally after rethrow");
			}
		}
		catch (SecondException e)
		{
			Console.WriteLine("  caught " + e.Message);
		}
	}

	// ---- which handler ----

	private static string Which(Exception thrown)
	{
		try
		{
			Throw(thrown);
			return "none";
		}
		catch (SecondException)
		{
			return "second";
		}
		catch (FirstException)
		{
			return "first";
		}
		catch (Exception e) when (e is IMarked)
		{
			return "marked";
		}
		catch (InvalidOperationException)
		{
			return "invalid";
		}
		catch
		{
			return "other";
		}
	}

	// ---- values after handlers ----

	private static string Values(int seed)
	{
		int a = seed, b = 0, c = 0;
		string trace = "";
		for (int round = 0; round != 3; ++round)
		{
			try
			{
				b = a * 2;
				try
				{
					c = b + round;
					try
					{
						if (round != 1) Throw(new FirstException("r" + round));
						c += 100;
					}
					catch (FirstException) when (round == 0)
					{
						trace += "a" + c;
						c += 1;
						Throw(new SecondException("s" + round));
					}
					finally
					{
						trace += "b" + c;
						b += 1;
					}
				}
				catch (SecondException e)
				{
					trace += "c" + b + e.Message;
					a += 1;
					throw;
				}
				finally
				{
					trace += "d" + b;
				}
			}
			catch (FirstException e)
			{
				trace += "e" + a + c + e.Message;
			}
			trace += "|";
		}
		return trace + " " + a + " " + b + " " + c;
	}

	private static int Loops()
	{
		int sum = 0;
		for (int i = 0; i != 50; ++i)
		{
			try
			{
				try
				{
					if (i % 3 == 0) continue;
					if (i % 7 == 0) Throw(new FirstException("x"));
					if (i == 40) break;
					sum += i;
				}
				finally
				{
					sum += 1000;
				}
			}
			catch (FirstException) when (i != 14)
			{
				sum += 100000;
			}
			catch (FirstException)
			{
				sum += 10000000;
			}
		}
		return sum;
	}

	// ---- depth ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Deep(int depth)
	{
		try
		{
			if (depth == 0) Throw(new FirstException("bottom"));
			return Deep(depth - 1) + 1;
		}
		finally
		{
			depthReached += 1;
		}
	}

	// ---- what a filter finds in the method it belongs to ----
	// (on the LLVM target a filter is a function of its own, which reaches the variables of its method through
	// the frame of the method while that method waits in a call)

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static unsafe int FrameWithStackalloc(int count)
	{
		int* buffer = stackalloc int[count];
		for (int i = 0; i != count; ++i) buffer[i] = i * 3;
		int marker = count + 100;
		try
		{
			Throw(new FirstException("stackalloc"));
		}
		catch (FirstException) when (marker == count + 100 && buffer[count - 1] == (count - 1) * 3)
		{
			marker += 1;
		}
		return marker + buffer[1];
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int FrameWithSpans(int count)
	{
		Span<int> values = stackalloc int[count];
		values[count - 1] = 9;
		int result = 0;
		for (int round = 0; round != 3; ++round)
		{
			Span<byte> more = stackalloc byte[round + 1];
			more[round] = (byte)round;
			try
			{
				Throw(new FirstException("span"));
			}
			catch (FirstException) when (values[count - 1] == 9 && more[round] == round)
			{
				result += 1 + more[round];
			}
		}
		return result;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int FrameWithAddresses(in Wide wide, ref int counter, Wide copy)
	{
		try
		{
			Throw(new FirstException("addresses"));
		}
		catch (FirstException) when (wide.B == 2 && copy.C == 3 && ++counter == 1)
		{
			counter += 10;
		}
		return counter;
	}

	// every call on the stack has this filter, and only the one three calls above the throw says yes
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int FrameOfRecursion(int depth)
	{
		int local = depth * 7;
		try
		{
			if (depth == 0) Throw(new FirstException("recursion"));
			return FrameOfRecursion(depth - 1) + 1;
		}
		catch (FirstException) when (local == 21)
		{
			return 1000 + depth;
		}
	}

	private static void Frames()
	{
		Console.WriteLine("  stackalloc " + FrameWithStackalloc(5) + " " + FrameWithStackalloc(900));
		Console.WriteLine("  spans " + FrameWithSpans(4));
		var wide = new Wide { A = 1, B = 2, C = 3 };
		int counter = 0;
		Console.WriteLine("  addresses " + FrameWithAddresses(in wide, ref counter, wide) + " " + counter);
		Console.WriteLine("  recursion " + FrameOfRecursion(5) + " " + FrameOfRecursion(3) + " " + FrameOfRecursion(40));
	}

	private static void Main()
	{
		Console.WriteLine("order in one method:");
		OrderInOneMethod();
		Console.WriteLine("order across methods:");
		OrderAcrossMethods();
		Console.WriteLine("filter says no:");
		FilterSaysNo();
		Console.WriteLine("filter throws:");
		FilterThrows();
		Console.WriteLine("filter catches:");
		FilterCatches();
		Console.WriteLine("filter reads and writes:");
		FilterReadsAndWrites(5);
		int count = 0;
		Console.WriteLine("filter in generic: " + FilterInGeneric(1, 2, ref count) + " " + FilterInGeneric("x", "x", ref count) + " " + count);
		var meter = new Meter();
		Console.WriteLine("filter in struct:");
		Console.WriteLine("  " + meter.Measure(5) + " " + meter.Measure(5) + " " + meter.Reading);

		Console.WriteLine("finally throws:");
		FinallyThrows();
		Console.WriteLine("finally catches:");
		FinallyCatches();
		Console.WriteLine("handler throws:");
		HandlerThrows();
		Console.WriteLine("rethrows:");
		Rethrows();

		Console.WriteLine("which: " + Which(new SecondException("")) + " " + Which(new FirstException("")) + " " + Which(new MarkedException("", 1))
			+ " " + Which(new InvalidOperationException()) + " " + Which(new ArgumentException()));
		Console.WriteLine("values: " + Values(3));
		Console.WriteLine("loops: " + Loops());

		// (the hosted targets that run in a JavaScript engine have a small stack: a deeper recursion ends the program there)
		try
		{
			Deep(200);
		}
		catch (FirstException e) when (depthReached == 0)
		{
			Console.WriteLine("deep: filter ran before the finally blocks, " + e.Message + " " + depthReached);
		}
		catch (FirstException e)
		{
			Console.WriteLine("deep: filter ran after the finally blocks, " + e.Message + " " + depthReached);
		}

		Console.WriteLine("frames:");
		Frames();
	}
}
