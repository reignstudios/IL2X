using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.ConstrainedExecution;
using System.Runtime.InteropServices;

// Small members of the core library that libraries call in passing: none of them does much, and code that
// uses them does not run without them.
internal static class Program
{
	[Flags]
	private enum Style
	{
		Normal = 0,
		Italic = 1,
		Oblique = 2
	}

	private sealed class Handle : CriticalFinalizerObject
	{
		public int Value = 5;
	}

	private static int Depth(int levels)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		return levels == 0 ? 0 : 1 + Depth(levels - 1);
	}

	private static int Main()
	{
		Console.WriteLine("-- time");
		Console.WriteLine(TimeSpan.FromMilliseconds(1500L) + " " + TimeSpan.FromMilliseconds(1500L, 250) + " " + TimeSpan.FromMilliseconds(2.5).Ticks + " " + TimeSpan.FromMilliseconds(-3L).TotalMilliseconds);

		long start = Stopwatch.GetTimestamp();
		TimeSpan fixedSpan = Stopwatch.GetElapsedTime(start, start + Stopwatch.Frequency * 3 / 2);
		Console.WriteLine("elapsed: " + fixedSpan.TotalMilliseconds + ", since now: " + (Stopwatch.GetElapsedTime(start) >= TimeSpan.Zero) + " " + (Stopwatch.GetElapsedTime(start) < TimeSpan.FromMinutes(1)));

		Console.WriteLine("-- the garbage collector and the stack");
		GC.AddMemoryPressure(1024);
		GC.RemoveMemoryPressure(1024);
		try
		{
			GC.AddMemoryPressure(0);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}
		Console.WriteLine("depth: " + Depth(100) + ", enough stack: " + RuntimeHelpers.TryEnsureSufficientExecutionStack());
		Console.WriteLine("critical finalizer object: " + new Handle().Value + " " + (new Handle() is CriticalFinalizerObject));

		Console.WriteLine("-- enums from spans");
		ReadOnlySpan<char> text = "xItalicx".AsSpan(1, 6);
		Console.WriteLine(Enum.TryParse(text, out Style style) + " " + style);
		Console.WriteLine(Enum.TryParse("oblique".AsSpan(), true, out style) + " " + style + ", " + Enum.TryParse("oblique".AsSpan(), false, out style) + " " + style);
		Console.WriteLine(Enum.TryParse("Italic, Oblique".AsSpan(), out style) + " " + style + ", " + Enum.TryParse("3".AsSpan(), out style) + " " + (int)style + ", " + Enum.TryParse(ReadOnlySpan<char>.Empty, out style));
		Console.WriteLine(Enum.TryParse(typeof(Style), "Oblique".AsSpan(), out object? boxed) + " " + boxed + ", " + Enum.TryParse(typeof(Style), "ITALIC".AsSpan(), true, out boxed) + " " + boxed);

		Console.WriteLine("-- memory of a string");
		ReadOnlyMemory<char> memory = "hello world".AsMemory(6, 5);
		Console.WriteLine(MemoryMarshal.TryGetString(memory, out string? whole, out int from, out int length) + " " + whole + " " + from + " " + length);
		ReadOnlyMemory<char> ofArray = new[] { 'a', 'b' };
		Console.WriteLine(MemoryMarshal.TryGetString(ofArray, out whole, out from, out length) + " " + (whole == null) + " " + from + " " + length);

		Console.WriteLine("-- cultures by number");
		Console.WriteLine("invariant: '" + CultureInfo.GetCultureInfo(127).Name + "' " + CultureInfo.GetCultureInfo(127).Equals(CultureInfo.InvariantCulture));
		try
		{
			CultureInfo.GetCultureInfo(0x7FFFF);
		}
		catch (CultureNotFoundException exception)
		{
			Console.WriteLine("CultureNotFoundException, " + exception.InvalidCultureId + ", is ArgumentException: " + (exception is ArgumentException) + ", parameter " + exception.ParamName);
		}
		var notFound = new CultureNotFoundException("name", "xx-YY", "No such culture.");
		Console.WriteLine(notFound.InvalidCultureName + " " + (notFound.InvalidCultureId == null) + " " + notFound.ParamName);
		return 0;
	}
}
