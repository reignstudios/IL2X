using System;
using System.Globalization;

// MemoryExtensions.TryWrite: an interpolated string ($"...") written into a span of characters instead of
// into a new string. The C# compiler turns the string into calls of MemoryExtensions.TryWriteInterpolatedStringHandler.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal struct Point : IFormattable
{
	public int X;
	public int Y;

	public override string ToString() => "(" + X + ", " + Y + ")";

	public string ToString(string? format, IFormatProvider? formatProvider) =>
		format == "x" ? X.ToString() : format == "y" ? Y.ToString() : ToString();
}

internal enum Level
{
	Low,
	High,
}

internal static class Program
{
	private static int calls;

	private static int Counted(int value)
	{
		calls++;
		return value;
	}

	private static void Show(string what, bool written, ReadOnlySpan<char> buffer, int count)
	{
		Console.WriteLine(what + ": " + written + " " + count + " [" + buffer.Slice(0, count).ToString() + "]");
	}

	private static void Fitting()
	{
		Console.WriteLine("-- what fits");

		Span<char> buffer = stackalloc char[64];
		int number = 42;
		string name = "span";
		char letter = 'q';

		bool written = buffer.TryWrite($"plain text", out int count);
		Show("literal", written, buffer, count);

		written = buffer.TryWrite($"", out count);
		Show("empty", written, buffer, count);

		written = buffer.TryWrite($"{number}", out count);
		Show("number", written, buffer, count);

		written = buffer.TryWrite($"a {name} of {number} and {letter}!", out count);
		Show("mixed", written, buffer, count);

		written = buffer.TryWrite($"{number:X4} {number:D5} {-number} {(long)number * 1000000000} {(byte)200} {true}", out count);
		Show("formats", written, buffer, count);

		written = buffer.TryWrite($"[{number,6}] [{number,-6}] [{name,8}] [{name,-8}] [{name,2}]", out count);
		Show("aligned", written, buffer, count);

		written = buffer.TryWrite($"[{number,8:X}] [{number,-8:X2}] [{letter,3}] [{letter,-3}]", out count);
		Show("aligned formats", written, buffer, count);

		string? nothing = null;
		object? noObject = null;
		int? noNumber = null;
		int? someNumber = 7;
		written = buffer.TryWrite($"<{nothing}> <{noObject}> <{noNumber}> <{someNumber}> <{nothing,3}>", out count);
		Show("nulls", written, buffer, count);

		var point = new Point { X = 3, Y = 4 };
		object boxed = point;
		written = buffer.TryWrite($"{point} {point:x} {point:y} {boxed} {Level.High} {Level.Low,5}", out count);
		Show("own types", written, buffer, count);

		written = buffer.TryWrite($"{"abc".AsSpan()} {"defgh".AsSpan(1, 3)} [{"x".AsSpan(),3}] [{"y".AsSpan(),-3}]", out count);
		Show("spans", written, buffer, count);

		written = buffer.TryWrite(CultureInfo.InvariantCulture, $"{1.5} {2.25:F1} {1234.5:F2} {0.5,6:F2} {-3}", out count);
		Show("provider", written, buffer, count);

		// what Avalonia's frame time overlay writes
		string label = "Layout";
		double milliseconds = 3.14159;
		written = buffer.TryWrite(CultureInfo.InvariantCulture, $"{label}: {milliseconds,5:F2}ms", out count);
		Show("frame time", written, buffer, count);
	}

	private static void Limits()
	{
		Console.WriteLine("-- the limits");

		Span<char> buffer = stackalloc char[10];
		int number = 12345;

		bool written = buffer.TryWrite($"0123456789", out int count);
		Show("exactly", written, buffer, count);

		written = buffer.TryWrite($"01234{number}", out count);
		Show("exactly with a value", written, buffer, count);

		written = buffer.TryWrite($"0123456789A", out count);
		Show("literal too long", written, buffer, count);

		written = buffer.TryWrite($"012345{number}", out count);
		Show("value too long", written, buffer, count);

		written = buffer.TryWrite($"{number}{number}!", out count);
		Show("last part too long", written, buffer, count);

		written = buffer.TryWrite($"{number,11}", out count);
		Show("alignment too wide", written, buffer, count);

		written = buffer.TryWrite($"{number,10}", out count);
		Show("alignment fits", written, buffer, count);

		// after a part that does not fit, the values after it are not even computed
		calls = 0;
		written = buffer.TryWrite($"{Counted(1)}{Counted(123456789)}{Counted(2)}{Counted(3)}", out count);
		Console.WriteLine("computed: " + written + " " + count + " " + calls);

		// when the literal parts alone do not fit, no value is computed
		calls = 0;
		written = buffer.TryWrite($"0123456789A{Counted(1)}", out count);
		Console.WriteLine("computed: " + written + " " + count + " " + calls);

		calls = 0;
		written = buffer.TryWrite($"{Counted(1)}-{Counted(2)}", out count);
		Console.WriteLine("computed: " + written + " " + count + " " + calls);

		written = Span<char>.Empty.TryWrite($"", out count);
		Console.WriteLine("nowhere: " + written + " " + count);

		written = Span<char>.Empty.TryWrite($"{number}", out count);
		Console.WriteLine("nowhere: " + written + " " + count);

		// into a part of an array
		char[] array = "................".ToCharArray();
		written = array.AsSpan(4, 8).TryWrite($"<{number}>", out count);
		Console.WriteLine(written + " " + count + " " + new string(array));
	}

	private static void Main()
	{
		Fitting();
		Limits();
	}
}
