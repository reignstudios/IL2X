using System;
using System.Globalization;

// Dates and times as text: written into a buffer of the caller, and read back from a text in a given format.

internal static class Program
{
	private static void Main()
	{
		FormatIntoSpans();
	}

	private static string Format(DateTimeOffset value, string? format, int size)
	{
		Span<char> buffer = stackalloc char[64];
		bool fits = value.TryFormat(buffer.Slice(0, size), out int written, format, CultureInfo.InvariantCulture);
		return fits ? "'" + new string(buffer.Slice(0, written)) + "' (" + written + ")" : "does not fit (" + written + ")";
	}

	private static void FormatIntoSpans()
	{
		Console.WriteLine("-- DateTimeOffset.TryFormat");
		var moment = new DateTimeOffset(2024, 5, 17, 8, 30, 15, 250, TimeSpan.FromHours(2));
		Console.WriteLine(Format(moment, null, 64));
		Console.WriteLine(Format(moment, "o", 64));
		Console.WriteLine(Format(moment, "yyyy-MM-dd HH:mm:ss.fff zzz", 64));
		Console.WriteLine(Format(moment, "HH:mm:ss", 8));
		Console.WriteLine(Format(moment, "HH:mm:ss", 7));
		Console.WriteLine(Format(moment, "u", 64));
		Console.WriteLine(Format(new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.FromMinutes(-330)), "yyyyMMdd'T'HHmmss K", 64));

		// the same through the interface generic code formats with
		ISpanFormattable formattable = moment;
		Span<char> buffer = stackalloc char[32];
		Console.WriteLine(formattable.TryFormat(buffer, out int count, "yyyy/MM/dd", CultureInfo.InvariantCulture) + " " + new string(buffer.Slice(0, count)));
		Console.WriteLine($"interpolated: {moment:HH:mm} and {moment.UtcDateTime:HH:mm}");
	}
}
