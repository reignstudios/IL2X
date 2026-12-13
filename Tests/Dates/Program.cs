using System;
using System.Globalization;

// Dates and times as text: written into a buffer of the caller, and read back from a text in a given format.

internal static class Program
{
	private static void Main()
	{
		FormatIntoSpans();
		ParseTimeSpans();
	}

	private static void ParseTimeSpans()
	{
		Console.WriteLine("-- TimeSpan.Parse");
		string?[] texts =
		{
			"00:00:00", "1:02:03", "01:02:03.5", "1.02:03:04", "1.02:03:04.0050000", "5", "-5", "2:30", "1.2:30", "1:2:3:4", "1:2:3:4.5", "-1.02:03:04.5",
			"  12:34:56  ", "23:59:59.9999999", "10675199.02:48:05.4775807", "-10675199.02:48:05.4775808", "0:0:0.0000001", "0:00:00.1234567", "00000001:00",
			"", " ", "abc", "1.2", "1:2:3:4:5", "1:", ":1", "1 :2", "+1:00", "1,5", "1:2:3.", "--1", "1:-2", null,
			"24:00:00", "24:00:00.5", "25:00", "24:59:00", "24:00:60", "24:60:00", "100:23:59", "1:2.5", "1.2:3.4", "1.2.3", "1:2.3:4", "1.2:3:4:5", "1:2:3.4:5", "1:2:3.4.5", "0:0:0.", "1:60", "1:00:60", "10675200", "0:0:0.12345678", "10675199.02:48:05.4775808", "99999999999:00", "1.24:00"
		};
		foreach (string? text in texts)
		{
			string shown = text == null ? "null" : "'" + text + "'";
			bool parsed = TimeSpan.TryParse(text, out TimeSpan tried);
			string outcome;
			try
			{
				TimeSpan span = TimeSpan.Parse(text!, CultureInfo.InvariantCulture);
				outcome = span.ToString() + " (" + span.Ticks + ")";
			}
			catch (Exception exception)
			{
				outcome = exception.GetType().Name;
			}
			Console.WriteLine(shown + ": " + outcome + ", try: " + parsed + " " + tried.Ticks);
		}
		Console.WriteLine(TimeSpan.Parse("1:02:03") == new TimeSpan(1, 2, 3));
		Console.WriteLine(TimeSpan.TryParse("3.04:05:06".AsSpan(), out TimeSpan fromSpan) + " " + fromSpan.TotalSeconds);
		Console.WriteLine(TimeSpan.Parse(TimeSpan.FromMilliseconds(-1234.5).ToString()).TotalMilliseconds);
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
