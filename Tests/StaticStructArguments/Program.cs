using System;
using System.Runtime.CompilerServices;

// A value of a struct type that is read from a static field of one class and passed straight on to a method of
// another class, in code that does not name the struct type otherwise. Each class is a C file of its own, and
// the file of the caller needs the complete struct although it declares no variable of it.
internal struct Interval
{
	public long Ticks;

	public Interval(long ticks) => Ticks = ticks;
}

internal struct Pair
{
	public int Left;
	public string Right;
}

internal static class Defaults
{
	public static Interval Timeout = new Interval(1500);
	public static readonly Pair Names = new Pair { Left = 4, Right = "right" };

	public static Interval Retry { get; } = new Interval(250);
	public static Pair Changing { get; set; }
}

internal sealed class Waiter
{
	private long total;

	[MethodImpl(MethodImplOptions.NoInlining)]
	public long Wait(string what, Interval interval)
	{
		total += interval.Ticks;
		return total + what.Length;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static string Describe(Pair pair, int extra) => pair.Right + (pair.Left + extra);

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static void Fill(ref Pair pair)
	{
		pair.Left++;
		pair.Right += "!";
	}
}

internal static class Caller
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	public static long Run(Waiter waiter)
	{
		long first = waiter.Wait("field", Defaults.Timeout);
		return first + waiter.Wait("property", Defaults.Retry);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static string Text() => Waiter.Describe(Defaults.Names, 1) + " " + Waiter.Describe(Defaults.Changing, 2);

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static void Change(bool spare)
	{
		if (spare) Waiter.Fill(ref Holder.Spare);
		else Waiter.Fill(ref Holder.Current);
	}
}

internal static class Holder
{
	public static Pair Spare;
	public static Pair Current = new Pair { Left = 10, Right = "current" };
}

internal static class Program
{
	private static int Main()
	{
		var waiter = new Waiter();
		Console.WriteLine(Caller.Run(waiter));
		Defaults.Timeout = new Interval(1);
		Console.WriteLine(Caller.Run(waiter));

		Console.WriteLine(Caller.Text());
		Defaults.Changing = new Pair { Left = 7, Right = "changed" };
		Console.WriteLine(Caller.Text());

		Caller.Change(false);
		Caller.Change(true);
		Caller.Change(false);
		Console.WriteLine(Holder.Current.Left + " " + Holder.Current.Right + " " + Holder.Spare.Left + " " + (Holder.Spare.Right ?? "null"));
		return 0;
	}
}
