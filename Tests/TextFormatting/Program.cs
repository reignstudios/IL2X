using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// Text and formatting: number formatting and parsing, the static helpers of the primitive types, characters,
// strings, StringBuilder, composite formatting, interpolated strings, Convert, BitConverter, encodings, Guid,
// DateTime and TimeSpan. The expected output is what .NET prints for the same program with the invariant
// culture; nothing in it depends on the clock, on random numbers or on the size of a pointer.
internal static partial class Program
{
	private static void Section(string name)
	{
		Console.WriteLine("== " + name + " ==");
	}

	private static void P(string name, string? value)
	{
		Console.WriteLine(name + ": " + (value ?? "<null>"));
	}

	private static void P(string name, bool value)
	{
		Console.WriteLine(name + ": " + (value ? "True" : "False"));
	}

	private static void P(string name, int value)
	{
		Console.WriteLine(name + ": " + value.ToString());
	}

	private static void P(string name, long value)
	{
		Console.WriteLine(name + ": " + value.ToString());
	}

	/// <summary>The name of the kind of an exception; messages differ between .NET and IL2X and are not printed.</summary>
	private static string Name(Exception e)
	{
		if (e is FormatException) return "FormatException";
		if (e is OverflowException) return "OverflowException";
		if (e is ArithmeticException) return "ArithmeticException";
		if (e is ArgumentNullException) return "ArgumentNullException";
		if (e is ArgumentOutOfRangeException) return "ArgumentOutOfRangeException";
		if (e is ArgumentException) return "ArgumentException";
		if (e is InvalidCastException) return "InvalidCastException";
		if (e is IndexOutOfRangeException) return "IndexOutOfRangeException";
		if (e is NullReferenceException) return "NullReferenceException";
		if (e is InvalidOperationException) return "InvalidOperationException";
		return "Exception";
	}

	/// <summary>The result of a function, or the kind of exception it ended with.</summary>
	private static string? Try(Func<string?> function)
	{
		try
		{
			return function();
		}
		catch (Exception e)
		{
			return Name(e);
		}
	}

	/// <summary>The invariant currency symbol is not ASCII; the output of the tests is.</summary>
	private static string Ascii(string text)
	{
		return text.Replace('\u00A4', '$');
	}

	private static string Show(string[] parts)
	{
		return "[" + string.Join("|", parts) + "] (" + parts.Length.ToString() + ")";
	}

	private static string Hex(byte[] bytes)
	{
		return bytes.Length == 0 ? "(none)" : BitConverter.ToString(bytes);
	}

	/// <summary>The UTF-16 code units of a text as hexadecimal numbers.</summary>
	private static string Codes(string text)
	{
		StringBuilder builder = new StringBuilder();
		for (int i = 0; i < text.Length; ++i)
		{
			if (i != 0) builder.Append(' ');
			builder.Append(((int)text[i]).ToString("X4"));
		}
		return builder.ToString();
	}

	/// <summary>Line ends are "\n" in IL2X and "\r\n" in .NET on Windows; made visible and the same.</summary>
	private static string Lines(string text)
	{
		return text.Replace("\r\n", "\n").Replace("\n", "\\n");
	}

	private static int Sign(int value)
	{
		return value < 0 ? -1 : (value > 0 ? 1 : 0);
	}

	private static int Main()
	{
		IntegerFormatting();
		IntegerParsing();
		IntegerHelpers();
		Pointers();
		FloatingPointFormatting();
		FloatingPointParsing();
		FloatingPointHelpers();
		Characters();
		Strings();
		Comparers();
		Builders();
		CompositeFormatting();
		Interpolation();
		Conversions();
		Bits();
		Encodings();
		Guids();
		Dates();
		TimeSpans();
		Cultures();
		Console.WriteLine("done");
		return 0;
	}
}
