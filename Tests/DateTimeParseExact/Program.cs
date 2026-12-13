using System;
using System.Globalization;

// DateTime.ParseExact and TryParseExact with the standard and custom formats, and the styles.
// Nothing here depends on the time zone of the machine: results that would are turned into UTC.

static class Program
{
	static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

	static string Show(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss.fffffff", Invariant) + " " + value.Kind;

	static void Exact(string text, string format, DateTimeStyles style = DateTimeStyles.None)
	{
		string result = DateTime.TryParseExact(text, format, Invariant, style, out DateTime value) ? Show(value) : "no";
		Console.WriteLine("[" + text + "] [" + format + "]" + (style == DateTimeStyles.None ? "" : " " + style) + ": " + result);
	}

	/// <summary>A text without a year is read as a date of the current year.</summary>
	static void ThisYear(string text, string format)
	{
		bool read = DateTime.TryParseExact(text, format, Invariant, DateTimeStyles.None, out DateTime value);
		Console.WriteLine("[" + text + "] [" + format + "]: " + (read ? value.ToString("MM-dd HH:mm", Invariant) + " " + (value.Year == DateTime.Now.Year) : "no"));
	}

	static void Main()
	{
		Console.WriteLine("-- custom formats");
		Exact("2026121309", "yyyyMMddHH");
		Exact("20261213", "yyyyMMdd");
		Exact("2026-12-13 09:08:07", "yyyy-MM-dd HH:mm:ss");
		Exact("2026-12-13 09:08:07.125", "yyyy-MM-dd HH:mm:ss.fff");
		Exact("2026-12-13 09:08:07.1234567", "yyyy-MM-dd HH:mm:ss.fffffff");
		Exact("2026-12-13 09:08:07.12", "yyyy-MM-dd HH:mm:ss.FFFF");
		Exact("2026-12-13 09:08:07.12", "yyyy-MM-dd HH:mm:ss.fff");
		Exact("13/12/2026", "dd/MM/yyyy");
		Exact("3/2/2026", "d/M/yyyy");
		Exact("03/02/26", "dd/MM/yy");
		Exact("03/02/75", "dd/MM/yy");
		Exact("3.2.5", "d.M.y");
		Exact("Dec 13, 2026", "MMM dd, yyyy");
		Exact("december 13, 2026", "MMMM dd, yyyy");
		Exact("Sun, 13 Dec 2026", "ddd, dd MMM yyyy");
		Exact("Mon, 13 Dec 2026", "ddd, dd MMM yyyy");
		Exact("Sunday 13 December 2026", "dddd dd MMMM yyyy");
		Exact("09:08 PM", "hh:mm tt", DateTimeStyles.NoCurrentDateDefault);
		Exact("12:08 AM", "hh:mm tt", DateTimeStyles.NoCurrentDateDefault);
		Exact("12:08 PM", "hh:mm tt", DateTimeStyles.NoCurrentDateDefault);
		Exact("9:08 p", "h:mm t", DateTimeStyles.NoCurrentDateDefault);
		Exact("9:08 P", "h:mm t", DateTimeStyles.NoCurrentDateDefault);
		Exact("9:08 pm", "h:mm tt", DateTimeStyles.NoCurrentDateDefault);
		Exact("2026-12-13T21:08", "yyyy-MM-dd'T'HH:mm");
		Exact("2026-12-13 at 21:08", "yyyy-MM-dd \"at\" HH:mm");
		Exact("2026-12-13 h21", "yyyy-MM-dd \\hHH");
		ThisYear("5", "%d");
		ThisYear("December 13", "M");
		ThisYear("13 Dec", "dd MMM");
		Exact("21:08:07", "HH:mm:ss", DateTimeStyles.NoCurrentDateDefault);
		Exact("2026-12", "yyyy-MM");

		Console.WriteLine("-- rejected");
		Exact("2026-13-01", "yyyy-MM-dd");
		Exact("2026-02-30", "yyyy-MM-dd");
		Exact("2026-12-13 24:00", "yyyy-MM-dd HH:mm");
		Exact("2026-12-13 10:60", "yyyy-MM-dd HH:mm");
		Exact("2026-12-13", "yyyy-MM-dd HH");
		Exact("2026-12-13 10", "yyyy-MM-dd");
		Exact("202612", "yyyyMMdd");
		Exact("2026-1-3", "yyyy-MM-dd");
		Exact(" 2026-12-13", "yyyy-MM-dd");
		Exact("2026-12-13 ", "yyyy-MM-dd");
		Exact("2026 12 13", "yyyy-MM-dd");
		Exact("13:08 PM", "hh:mm tt", DateTimeStyles.NoCurrentDateDefault);
		Exact("", "yyyy");
		Exact("2026", "");

		Console.WriteLine("-- white space");
		Exact("  2026-12-13", "yyyy-MM-dd", DateTimeStyles.AllowLeadingWhite);
		Exact("2026-12-13  ", "yyyy-MM-dd", DateTimeStyles.AllowTrailingWhite);
		Exact(" 2026-12-13 ", "yyyy-MM-dd", DateTimeStyles.AllowWhiteSpaces);
		Exact("2026-12-13    10:00", "yyyy-MM-dd HH:mm", DateTimeStyles.AllowInnerWhite);
		Exact("2026-12-13 10:00", "yyyy-MM-dd HH:mm", DateTimeStyles.AllowTrailingWhite);

		Console.WriteLine("-- zones");
		Exact("2026-12-13T10:00:00Z", "yyyy-MM-dd'T'HH:mm:ssK", DateTimeStyles.AdjustToUniversal);
		Exact("2026-12-13T10:00:00Z", "yyyy-MM-dd'T'HH:mm:ssK", DateTimeStyles.RoundtripKind);
		Exact("2026-12-13T10:00:00", "yyyy-MM-dd'T'HH:mm:ssK", DateTimeStyles.RoundtripKind);
		Exact("2026-12-13T10:00:00+02:00", "yyyy-MM-dd'T'HH:mm:ssK", DateTimeStyles.AdjustToUniversal);
		Exact("2026-12-13T10:00:00-05:30", "yyyy-MM-dd'T'HH:mm:sszzz", DateTimeStyles.AdjustToUniversal);
		Exact("2026-12-13T10:00:00+02", "yyyy-MM-dd'T'HH:mm:sszz", DateTimeStyles.AdjustToUniversal);
		Exact("2026-12-13T10:00:00+2", "yyyy-MM-dd'T'HH:mm:ssz", DateTimeStyles.AdjustToUniversal);
		Exact("2026-12-13T10:00:00", "yyyy-MM-dd'T'HH:mm:ss", DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
		Exact("2026-12-13T10:00:00", "yyyy-MM-dd'T'HH:mm:ss", DateTimeStyles.AssumeLocal);
		Console.WriteLine(DateTime.ParseExact("2026-12-13T10:00:00+02:00", "yyyy-MM-dd'T'HH:mm:ssK", Invariant).Kind);
		Console.WriteLine(Show(DateTime.ParseExact("2026-12-13T10:00:00+02:00", "yyyy-MM-dd'T'HH:mm:ssK", Invariant).ToUniversalTime()));

		Console.WriteLine("-- standard formats");
		var moment = new DateTime(2026, 12, 13, 21, 8, 7, 125, DateTimeKind.Utc);
		foreach (string format in new[] { "d", "D", "f", "F", "g", "G", "o", "s", "t", "T", "Y" })
		{
			string text = moment.ToString(format, Invariant);
			Exact(text, format, format == "o" ? DateTimeStyles.RoundtripKind : DateTimeStyles.NoCurrentDateDefault);
		}
		foreach (string format in new[] { "R", "u" })
		{
			string text = moment.ToString(format, Invariant);
			Exact(text, format);
			Exact(text, format, DateTimeStyles.AdjustToUniversal);
			Exact(text, format, DateTimeStyles.RoundtripKind);
			Exact(text, format, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
		}
		try
		{
			Exact("2026", "q");
		}
		catch (FormatException exception)
		{
			Console.WriteLine("q: FormatException: " + exception.Message);
		}

		Console.WriteLine("-- several formats, exceptions");
		string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "yyyyMMdd'T'HHmm" };
		foreach (string text in new[] { "2026-12-13", "13/12/2026", "20261213T2108", "12-13-2026" })
		{
			Console.WriteLine(text + ": " + (DateTime.TryParseExact(text, formats, Invariant, DateTimeStyles.None, out DateTime value) ? Show(value) : "no"));
		}
		Console.WriteLine(Show(DateTime.ParseExact("2026-12-13", "yyyy-MM-dd", Invariant)));
		Console.WriteLine(Show(DateTime.ParseExact("13/12/2026", formats, Invariant, DateTimeStyles.None)));
		try
		{
			DateTime.ParseExact("nonsense", "yyyy-MM-dd", Invariant);
		}
		catch (FormatException exception)
		{
			Console.WriteLine("FormatException: " + exception.Message);
		}
		try
		{
			DateTime.TryParseExact("2026", "yyyy", Invariant, DateTimeStyles.AssumeLocal | DateTimeStyles.AssumeUniversal, out _);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("ArgumentException: " + exception.ParamName);
		}
		Console.WriteLine(DateTime.TryParseExact(null, "yyyy", Invariant, DateTimeStyles.None, out _));

		Console.WriteLine("-- TryParse with styles");
		Console.WriteLine(DateTime.TryParse("2026-12-13T10:00:00Z", Invariant, DateTimeStyles.RoundtripKind, out DateTime roundtrip) ? Show(roundtrip) : "no");
		Console.WriteLine(DateTime.TryParse("2026-12-13T10:00:00+02:00", Invariant, DateTimeStyles.AdjustToUniversal, out DateTime adjusted) ? Show(adjusted) : "no");
		Console.WriteLine(DateTime.TryParse("2026-12-13T10:00:00", Invariant, DateTimeStyles.RoundtripKind, out DateTime plain) ? Show(plain) : "no");
		Console.WriteLine(Show(DateTime.Parse("2026-12-13T10:00:00", Invariant, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)));

		Console.WriteLine("-- DateTimeOffset");
		Console.WriteLine(DateTimeOffset.ParseExact("2026-12-13T10:00:00+02:00", "yyyy-MM-dd'T'HH:mm:sszzz", Invariant).ToString("o", Invariant));
		Console.WriteLine(DateTimeOffset.ParseExact("2026-12-13 10:00", "yyyy-MM-dd HH:mm", Invariant, DateTimeStyles.AssumeUniversal).ToString("o", Invariant));
		Console.WriteLine(DateTimeOffset.TryParseExact("2026-12-13T10:00:00-08:00", "yyyy-MM-dd'T'HH:mm:ssK", Invariant, DateTimeStyles.AdjustToUniversal, out DateTimeOffset offset) ? offset.ToString("o", Invariant) : "no");
		Console.WriteLine(DateTimeOffset.TryParseExact("13.12.2026", "yyyy-MM-dd", Invariant, DateTimeStyles.None, out _));
		Console.WriteLine(DateTimeOffset.TryParse("2026-12-13T10:00:00+05:00", Invariant, DateTimeStyles.None, out DateTimeOffset parsed) ? parsed.ToString("o", Invariant) : "no");
		Console.WriteLine(DateTimeOffset.Parse("2026-12-13T10:00:00", Invariant, DateTimeStyles.AssumeUniversal).ToString("o", Invariant));
	}
}
