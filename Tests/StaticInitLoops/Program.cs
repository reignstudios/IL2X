using System;
using System.Runtime.CompilerServices;

// Static fields that are read and written in loops.
//
// A class whose static fields have initializers and that has no static constructor written out
// ('beforefieldinit') may be initialized at any time before the first access to one of its static fields.
// The compiler uses that: a loop that touches such a field on every round asks once, in front of the loop,
// whether the class is initialized. A class with a static constructor of its own runs it exactly at the
// first access, loop or not.
//
// What an initializer prints comes in brackets. Every line below is one that .NET prints as well: where
// the two can differ (what a round does ahead of the first access, a loop that makes no round) nothing is
// printed in between.

internal static class Trace
{
	public static int Runs;

	public static int Note(string name, int value)
	{
		Runs += 1;
		Console.WriteLine("  [" + name + "]");
		return value;
	}

	public static int[] NoteArray(string name, int length)
	{
		Runs += 1;
		Console.WriteLine("  [" + name + "]");
		var values = new int[length];
		for (int i = 0; i < length; i++) values[i] = i + 1;
		return values;
	}

	public static int Fail(string name)
	{
		Runs += 1;
		Console.WriteLine("  [" + name + " fails]");
		throw new InvalidOperationException(name + " failed");
	}
}

// ---- classes without a static constructor of their own ----

internal static class InFor { public static int Value = Trace.Note("InFor", 3); }
internal static class InWhile { public static int Total = Trace.Note("InWhile", 100); }
internal static class InDoWhile { public static int Value = Trace.Note("InDoWhile", 5); }
internal static class InForeach { public static long Total = Trace.Note("InForeach", 1000); }
internal static class InNested { public static int Value = Trace.Note("InNested", 2); }
internal static class InBranch { public static int Value = Trace.Note("InBranch", 7); }
internal static class NoRound { public static int Value = Trace.Note("NoRound", 11); }
internal static class LeftEarly { public static int Value = Trace.Note("LeftEarly", 13); }
internal static class InTry { public static int Value = Trace.Note("InTry", 17); }
internal static class InCatch { public static int Value = Trace.Note("InCatch", 19); }
internal static class InFinally { public static int Value = Trace.Note("InFinally", 23); }
internal static class TwoLoops { public static int Value = Trace.Note("TwoLoops", 29); }
internal static class First { public static int Value = Trace.Note("First", 31); }
internal static class Second { public static int Value = Trace.Note("Second", 37); }

internal static class Generic<T>
{
	public static int Value = Trace.Note("Generic of " + typeof(T).Name, 41);
}

internal struct Point
{
	public static int Scale = Trace.Note("Point", 43);
	public int X;
}

// reads and writes its own static fields
internal static class Accumulator
{
	private static readonly int[] s_data = Trace.NoteArray("Accumulator", 16);
	private static int s_total;

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static int Run()
	{
		for (int i = 0; i < s_data.Length; i++) s_total += s_data[i];
		return s_total;
	}
}

// one initializer needs another class
internal static class Needs { public static int Value = Trace.Note("Needs", 47) + Needed.Value; }
internal static class Needed { public static int Value = Trace.Note("Needed", 53); }

// ---- classes with a static constructor of their own ----

internal static class Precise
{
	public static int Value;

	static Precise()
	{
		Value = Trace.Note("Precise", 59);
	}
}

internal static class PreciseWritten
{
	public static int Total;

	static PreciseWritten()
	{
		Total = Trace.Note("PreciseWritten", 61);
	}
}

// ---- initializers that throw ----

internal static class BrokenAround { public static int Value = Trace.Fail("BrokenAround"); }
internal static class BrokenInside { public static int Value = Trace.Fail("BrokenInside"); }
internal static class BrokenNested { public static int Value = Trace.Fail("BrokenNested"); }
internal static class BrokenCalled { public static int Value = Trace.Fail("BrokenCalled"); }

internal static class BrokenPrecise
{
	public static int Value;

	static BrokenPrecise()
	{
		Value = Trace.Fail("BrokenPrecise");
	}
}

internal static class Program
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int ForLoop(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += InFor.Value + i;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int WhileLoop(int count)
	{
		int i = 0;
		while (i < count)
		{
			InWhile.Total += i;
			i++;
		}
		return InWhile.Total;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int DoWhileLoop(int count)
	{
		int sum = 0, i = 0;
		do
		{
			sum += InDoWhile.Value;
		}
		while (++i < count);
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ForeachLoop(int[] values)
	{
		foreach (int value in values) InForeach.Total += value;
		return InForeach.Total;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int NestedLoops(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++)
		{
			for (int j = 0; j < count; j++) sum += InNested.Value * j;
		}
		return sum;
	}

	// not every round reaches the field: the class is initialized in the round that does
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Branch(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++)
		{
			Console.WriteLine("  round " + i);
			if ((i & 1) == 1) sum += InBranch.Value;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Rounds(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += NoRound.Value;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int LeaveAt(int count, int leave)
	{
		int sum = 0;
		for (int i = 0; i < count; i++)
		{
			if (i == leave) break;
			sum += LeftEarly.Value;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int InHandlers(int count)
	{
		int sum = 0;
		try
		{
			for (int i = 0; i < count; i++) sum += InTry.Value;
			throw new ArgumentException("thrown");
		}
		catch (ArgumentException)
		{
			for (int i = 0; i < count; i++) sum += InCatch.Value;
		}
		finally
		{
			for (int i = 0; i < count; i++) sum += InFinally.Value;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int OneAfterTheOther(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += TwoLoops.Value;
		for (int i = 0; i < count; i++) sum -= TwoLoops.Value / 29;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int TwoClasses(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += First.Value + Second.Value;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int GenericLoop<T>(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += Generic<T>.Value;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int StructLoop(Point[] points)
	{
		int sum = 0;
		for (int i = 0; i < points.Length; i++) sum += points[i].X * Point.Scale;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Chain(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += Needs.Value;
		return sum;
	}

	// a static constructor of its own runs at the first access, after what the round did before
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int PreciseLoop(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++)
		{
			Console.WriteLine("  round " + i);
			sum += Precise.Value;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int PreciseNoRound(int count)
	{
		for (int i = 0; i < count; i++) PreciseWritten.Total += i;
		return count;
	}

	// ---- initializers that throw ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Describe(Exception e)
	{
		string text = e.GetType().Name;
		if (e is TypeInitializationException failure) text += " for " + failure.TypeName;
		if (e.InnerException != null) text += ", inside " + e.InnerException.GetType().Name + ": " + e.InnerException.Message;
		return text;
	}

	// the try block is around the loop
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Exception? Around(int count)
	{
		int sum = 0;
		try
		{
			for (int i = 0; i < count; i++) sum += BrokenAround.Value;
		}
		catch (TypeInitializationException e)
		{
			return e;
		}
		Console.WriteLine("  not reached " + sum);
		return null;
	}

	// the try block is inside the loop: every round fails and the loop goes on
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Inside(int count)
	{
		int sum = 0, caught = 0;
		Exception? first = null;
		bool same = true;
		for (int i = 0; i < count; i++)
		{
			try
			{
				sum += BrokenInside.Value;
			}
			catch (TypeInitializationException e)
			{
				caught += 1;
				first ??= e;
				same &= ReferenceEquals(first, e);
			}
		}
		return caught + " caught, the same exception each time: " + same + ", sum " + sum;
	}

	// a loop in a try block in a loop
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Nested(int count)
	{
		int sum = 0, caught = 0;
		for (int round = 0; round < count; round++)
		{
			try
			{
				for (int i = 0; i < count; i++) sum += BrokenNested.Value;
			}
			catch (TypeInitializationException)
			{
				caught += 1;
			}
		}
		return caught + " caught, sum " + sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int Called(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++) sum += BrokenCalled.Value;
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static int PreciseBroken(int count)
	{
		int sum = 0;
		for (int i = 0; i < count; i++)
		{
			Console.WriteLine("  round " + i);
			sum += BrokenPrecise.Value;
		}
		return sum;
	}

	private static void Main()
	{
		Console.WriteLine("for: " + ForLoop(4));
		Console.WriteLine("for, again: " + ForLoop(4));
		Console.WriteLine("while: " + WhileLoop(5));
		Console.WriteLine("do while: " + DoWhileLoop(3));
		Console.WriteLine("foreach: " + ForeachLoop(new int[] { 1, 2, 3, 4 }));
		Console.WriteLine("nested: " + NestedLoops(4));
		Console.WriteLine("branch: " + Branch(4));
		Console.WriteLine("no round, then a read: " + (Rounds(0) + NoRound.Value));
		Console.WriteLine("left early, then a read: " + (LeaveAt(4, 0) + LeftEarly.Value));
		Console.WriteLine("try, catch and finally: " + InHandlers(2));
		Console.WriteLine("one loop after the other: " + OneAfterTheOther(3));
		Console.WriteLine("two classes: " + TwoClasses(2));
		Console.WriteLine("generic of int: " + GenericLoop<int>(2));
		Console.WriteLine("generic of string: " + GenericLoop<string>(3));
		Console.WriteLine("generic of int, again: " + GenericLoop<int>(4));
		Console.WriteLine("struct: " + StructLoop(new Point[] { new Point { X = 1 }, new Point { X = 2 } }));
		Console.WriteLine("its own fields: " + Accumulator.Run());
		Console.WriteLine("its own fields, again: " + Accumulator.Run());
		Console.WriteLine("chain: " + Chain(2));

		Console.WriteLine("static constructor:");
		Console.WriteLine("static constructor: " + PreciseLoop(3));
		Console.WriteLine("static constructor, no round: " + PreciseNoRound(0));
		Console.WriteLine("static constructor, then a read:");
		Console.WriteLine("static constructor, then a read: " + PreciseWritten.Total);

		var first = Around(3);
		var second = Around(3);
		Console.WriteLine("try around the loop: " + Describe(first!));
		Console.WriteLine("try around the loop, again: the same exception " + ReferenceEquals(first, second));
		Console.WriteLine("try in the loop: " + Inside(3));
		Console.WriteLine("loop in a try in a loop: " + Nested(2));
		try
		{
			Console.WriteLine("not reached " + Called(3));
		}
		catch (TypeInitializationException e)
		{
			Console.WriteLine("try around the call: " + Describe(e));
		}
		try
		{
			Console.WriteLine("not reached " + PreciseBroken(3));
		}
		catch (TypeInitializationException e)
		{
			Console.WriteLine("static constructor that throws: " + Describe(e));
		}

		Console.WriteLine("initializers run: " + Trace.Runs);
	}
}
