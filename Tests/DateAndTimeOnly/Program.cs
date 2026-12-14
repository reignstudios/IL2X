using System;
using System.Collections.Generic;
using System.Globalization;

// System.DateOnly and System.TimeOnly: a date without a time of day and a time of day without a date.

static class Program
{
	static string Try(Func<object> action)
	{
		try
		{
			return action().ToString()!;
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	static void Dates()
	{
		Console.WriteLine("-- dates");
		var date = new DateOnly(2024, 2, 29);
		Console.WriteLine(date + " " + date.Year + " " + date.Month + " " + date.Day + " " + date.DayOfWeek + " " + date.DayOfYear + " " + date.DayNumber);
		Console.WriteLine(DateOnly.MinValue + " " + DateOnly.MaxValue + " " + DateOnly.MinValue.DayNumber + " " + DateOnly.MaxValue.DayNumber + " " + default(DateOnly) + " " + DateOnly.FromDayNumber(738000)
			+ " " + DateOnly.FromDateTime(new DateTime(1999, 12, 31, 23, 59, 59)) + " " + DateOnly.MinValue.DayOfWeek + " " + DateOnly.MaxValue.DayOfWeek);
		Console.WriteLine(date.AddDays(1) + " " + date.AddDays(-60) + " " + date.AddMonths(12) + " " + date.AddMonths(-1) + " " + date.AddYears(1) + " " + date.AddYears(4) + " " + new DateOnly(2023, 1, 31).AddMonths(1));
		Console.WriteLine(Try(() => new DateOnly(2023, 2, 29)) + " " + Try(() => new DateOnly(0, 1, 1)) + " " + Try(() => DateOnly.MaxValue.AddDays(1)) + " " + Try(() => DateOnly.MinValue.AddDays(-1))
			+ " " + Try(() => DateOnly.FromDayNumber(-1)) + " " + Try(() => DateOnly.FromDayNumber(3652059)) + " " + Try(() => DateOnly.MinValue.AddMonths(-1)));
		(int year, int month, int day) = date;
		Console.WriteLine(year + " " + month + " " + day);

		DateTime atNoon = date.ToDateTime(new TimeOnly(12, 30));
		DateTime utc = date.ToDateTime(new TimeOnly(1, 2, 3), DateTimeKind.Utc);
		Console.WriteLine(atNoon.ToString("o") + " " + atNoon.Kind + " " + utc.ToString("o") + " " + utc.Kind + " " + date.ToDateTime(TimeOnly.MinValue).Ticks);

		var earlier = new DateOnly(2024, 2, 28);
		Console.WriteLine((date > earlier) + " " + (date < earlier) + " " + (date >= date) + " " + (date <= earlier) + " " + (date == earlier.AddDays(1)) + " " + (date != earlier) + " " + date.CompareTo(earlier)
			+ " " + earlier.CompareTo(date) + " " + date.CompareTo(date) + " " + date.CompareTo((object)earlier) + " " + date.CompareTo(null) + " " + Try(() => date.CompareTo("x")) + " " + date.Equals(earlier.AddDays(1))
			+ " " + date.Equals((object)date) + " " + date.Equals("x") + " " + (date.GetHashCode() == new DateOnly(2024, 2, 29).GetHashCode()));

		Console.WriteLine(date.ToString("d") + "|" + date.ToString("D") + "|" + date.ToString("o") + "|" + date.ToString("O") + "|" + date.ToString("r") + "|" + date.ToString("R") + "|" + date.ToString("m") + "|" + date.ToString("M")
			+ "|" + date.ToString("y") + "|" + date.ToString("Y"));
		Console.WriteLine(date.ToString("yyyy'-'MM'-'dd") + "|" + date.ToString("dd.MM.yy") + "|" + date.ToString("ddd d MMM yyyy") + "|" + date.ToString("dddd, MMMM d") + "|" + date.ToString("%d") + "|" + date.ToString("yyyy 'at' MM")
			+ "|" + date.ToString((string?)null) + "|" + date.ToString("") + "|" + date.ToString(CultureInfo.InvariantCulture) + "|" + date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) + "|" + date.ToShortDateString() + "|" + date.ToLongDateString());
		Console.WriteLine(Try(() => date.ToString("HH:mm")) + " " + Try(() => date.ToString("t")) + " " + Try(() => date.ToString("yyyy-MM-dd HH")) + " " + Try(() => date.ToString("s")) + " " + Try(() => date.ToString("G"))
			+ " " + $"{date:yyyy}|{date,12}|{date:D}");
		Span<char> buffer = stackalloc char[10];
		Console.WriteLine(date.TryFormat(buffer, out int written) + " " + written + " " + new string(buffer.Slice(0, written)) + " " + date.TryFormat(buffer, out written, "D") + " " + written + " " + date.TryFormat(buffer, out written, "yyyy") + " " + written);

		Console.WriteLine(DateOnly.Parse("2024-05-17") + " " + DateOnly.Parse("05/17/2024") + " " + DateOnly.Parse("5/7/2024") + " " + DateOnly.Parse("Friday, 17 May 2024") + " " + DateOnly.Parse("Fri, 17 May 2024")
			+ " " + DateOnly.Parse("2024-05-17", CultureInfo.InvariantCulture) + " " + DateOnly.Parse(" 2024-05-17 ", null, DateTimeStyles.AllowWhiteSpaces) + " " + DateOnly.Parse(date.ToString()) + " " + DateOnly.Parse(date.ToString("O")));
		Console.WriteLine(DateOnly.TryParse("2024-05-17", out DateOnly parsed) + " " + parsed + " " + DateOnly.TryParse("17 o'clock", out parsed) + " " + parsed + " " + DateOnly.TryParse(null, out parsed) + " " + DateOnly.TryParse("", out parsed)
			+ " " + DateOnly.TryParse("2024-13-01", out parsed) + " " + DateOnly.TryParse("2023-02-29", out parsed) + " " + DateOnly.TryParse(" 2024-05-17", out parsed) + " " + DateOnly.TryParse("2024-05-17", CultureInfo.InvariantCulture, out parsed));
		Console.WriteLine(DateOnly.ParseExact("2024-05-17", "yyyy'-'MM'-'dd", CultureInfo.InvariantCulture, DateTimeStyles.None) + " " + DateOnly.ParseExact("17.05.2024", "dd.MM.yyyy") + " " + DateOnly.ParseExact("05/17/2024", "d")
			+ " " + DateOnly.ParseExact("Friday, 17 May 2024", "D") + " " + DateOnly.ParseExact("2024-05-17", "o") + " " + DateOnly.ParseExact("Fri, 17 May 2024", "r") + " " + DateOnly.ParseExact("20240517", new[] { "yyyy-MM-dd", "yyyyMMdd" })
			+ " " + DateOnly.ParseExact(" 17 May 2024 ", "d MMM yyyy", null, DateTimeStyles.AllowWhiteSpaces) + " " + DateOnly.ParseExact("2024 May", "y").Day);
		Console.WriteLine(DateOnly.TryParseExact("2024-05-17", "yyyy-MM-dd", out parsed) + " " + parsed + " " + DateOnly.TryParseExact("2024-05-17", "dd.MM.yyyy", out parsed) + " " + DateOnly.TryParseExact("2024-05-17 10", "yyyy-MM-dd HH", out parsed)
			+ " " + DateOnly.TryParseExact("17/05", new[] { "MM/dd/yyyy", "dd/MM" }, out parsed) + " " + parsed.Month + " " + DateOnly.TryParseExact(null, "d", out parsed) + " " + DateOnly.TryParseExact("x", (string?)null, out parsed)
			+ " " + DateOnly.TryParseExact("Thursday, 17 May 2024", "D", out parsed));
		Console.WriteLine(Try(() => DateOnly.Parse("nothing")) + " " + Try(() => DateOnly.Parse(null!)) + " " + Try(() => DateOnly.ParseExact("2024", "yyyy-MM")) + " " + Try(() => DateOnly.ParseExact("2024", (string)null!))
			+ " " + Try(() => DateOnly.Parse("2024-05-17", null, DateTimeStyles.AssumeUniversal)) + " " + Try(() => DateOnly.ParseExact("2024-05-17", "yyyy-MM-dd", null, DateTimeStyles.RoundtripKind)));

		var dates = new List<DateOnly> { date, earlier, DateOnly.MaxValue, new DateOnly(1970, 1, 1) };
		dates.Sort();
		var seen = new HashSet<DateOnly> { date, earlier.AddDays(1), earlier };
		object boxed = date;
		Console.WriteLine(string.Join(" ", dates) + " " + seen.Count + " " + boxed + " " + boxed.GetType() + " " + ((IFormattable)boxed).ToString("O", null) + " " + ((IComparable)boxed).CompareTo(earlier) + " " + string.Format("{0:yyyy}", boxed));
	}

	static void Times()
	{
		Console.WriteLine("-- times");
		var time = new TimeOnly(13, 5, 9, 123, 456);
		Console.WriteLine(time + " " + time.Hour + " " + time.Minute + " " + time.Second + " " + time.Millisecond + " " + time.Microsecond + " " + time.Nanosecond + " " + time.Ticks);
		Console.WriteLine(TimeOnly.MinValue + " " + TimeOnly.MaxValue + " " + TimeOnly.MaxValue.Ticks + " " + default(TimeOnly) + " " + new TimeOnly(7, 8) + " " + new TimeOnly(7, 8, 9).ToLongTimeString() + " " + new TimeOnly(1, 2, 3, 4).Ticks
			+ " " + new TimeOnly(471234567890).ToString("O") + " " + TimeOnly.FromTimeSpan(new TimeSpan(0, 23, 59, 59, 999)).ToString("O") + " " + TimeOnly.FromDateTime(new DateTime(2024, 5, 17, 8, 30, 15)).ToString("T")
			+ " " + time.ToTimeSpan() + " " + new TimeOnly(0, 0, 0, 0, 1).Nanosecond + " " + new TimeOnly(1).Nanosecond);
		Console.WriteLine(Try(() => new TimeOnly(24, 0)) + " " + Try(() => new TimeOnly(0, 60)) + " " + Try(() => new TimeOnly(0, 0, 60)) + " " + Try(() => new TimeOnly(0, 0, 0, 1000)) + " " + Try(() => new TimeOnly(-1))
			+ " " + Try(() => new TimeOnly(864000000000)) + " " + Try(() => TimeOnly.FromTimeSpan(TimeSpan.FromDays(1))) + " " + Try(() => TimeOnly.FromTimeSpan(TimeSpan.FromSeconds(-1))));
		(int hour, int minute) = time;
		(int h, int m, int s) = time;
		(int h2, int m2, int s2, int ms) = time;
		(int h3, int m3, int s3, int ms3, int us) = time;
		Console.WriteLine(hour + " " + minute + " " + h + m + s + " " + h2 + m2 + s2 + ms + " " + h3 + m3 + s3 + ms3 + us);

		var evening = new TimeOnly(23, 30);
		TimeOnly later = evening.Add(TimeSpan.FromHours(2), out int wrapped);
		TimeOnly before = new TimeOnly(1, 0).Add(TimeSpan.FromHours(-2), out int wrappedBack);
		TimeOnly far = evening.Add(new TimeSpan(3, 1, 0, 0), out int wrappedFar);
		TimeOnly back = evening.Add(new TimeSpan(-2, -23, -45, 0), out int wrappedFarBack);
		Console.WriteLine(later + " " + wrapped + " " + before + " " + wrappedBack + " " + far + " " + wrappedFar + " " + back + " " + wrappedFarBack + " " + evening.Add(TimeSpan.FromMinutes(15)) + " " + evening.Add(TimeSpan.Zero)
			+ " " + evening.AddHours(0.5) + " " + evening.AddHours(-24, out int days) + " " + days + " " + evening.AddMinutes(31) + " " + evening.AddMinutes(-1.5).ToString("T") + " " + evening.AddMinutes(1440, out days) + " " + days);
		Console.WriteLine((evening - new TimeOnly(22, 0)) + " " + (new TimeOnly(1, 0) - evening) + " " + (evening - evening) + " " + new TimeOnly(12, 0).IsBetween(new TimeOnly(9, 0), new TimeOnly(17, 0))
			+ " " + new TimeOnly(17, 0).IsBetween(new TimeOnly(9, 0), new TimeOnly(17, 0)) + " " + new TimeOnly(9, 0).IsBetween(new TimeOnly(9, 0), new TimeOnly(17, 0)) + " " + new TimeOnly(1, 0).IsBetween(new TimeOnly(22, 0), new TimeOnly(2, 0))
			+ " " + new TimeOnly(12, 0).IsBetween(new TimeOnly(22, 0), new TimeOnly(2, 0)) + " " + new TimeOnly(23, 0).IsBetween(new TimeOnly(22, 0), new TimeOnly(2, 0)) + " " + time.IsBetween(time, time));

		var noon = new TimeOnly(12, 0);
		Console.WriteLine((evening > noon) + " " + (evening < noon) + " " + (noon >= noon) + " " + (evening <= noon) + " " + (noon == new TimeOnly(12, 0, 0)) + " " + (noon != evening) + " " + noon.CompareTo(evening) + " " + evening.CompareTo(noon)
			+ " " + noon.CompareTo((object)noon) + " " + noon.CompareTo(null) + " " + Try(() => noon.CompareTo(12)) + " " + noon.Equals(new TimeOnly(432000000000)) + " " + noon.Equals((object)evening) + " " + noon.Equals("12:00")
			+ " " + (noon.GetHashCode() == new TimeOnly(12, 0).GetHashCode()));

		Console.WriteLine(time.ToString("t") + "|" + time.ToString("T") + "|" + time.ToString("o") + "|" + time.ToString("O") + "|" + time.ToString("r") + "|" + time.ToString("R") + "|" + time.ToString((string?)null) + "|" + time.ToString("")
			+ "|" + time.ToString(CultureInfo.InvariantCulture) + "|" + time.ToShortTimeString() + "|" + time.ToLongTimeString());
		Console.WriteLine(time.ToString("HH':'mm':'ss.FFFFFFF") + "|" + new TimeOnly(8, 0).ToString("HH':'mm':'ss.FFFFFFF") + "|" + new TimeOnly(8, 0, 0, 500).ToString("HH':'mm':'ss.FFFFFFF") + "|" + time.ToString("h:mm tt") + "|" + time.ToString("hh.mm.ss.fff")
			+ "|" + time.ToString("H 'h' m 'min'") + "|" + new TimeOnly(0, 5).ToString("h:mm tt") + "|" + time.ToString("%s") + "|" + time.ToString("ss.ffffff", CultureInfo.InvariantCulture) + "|" + $"{time:HH}|{time,8}|{time:T}");
		Console.WriteLine(Try(() => time.ToString("d")) + " " + Try(() => time.ToString("yyyy HH")) + " " + Try(() => time.ToString("G")) + " " + Try(() => time.ToString("HH:mm dd")) + " " + Try(() => time.ToString("s")) + " " + Try(() => time.ToString("HH zzz")));
		Span<char> buffer = stackalloc char[8];
		Console.WriteLine(time.TryFormat(buffer, out int written) + " " + written + " " + new string(buffer.Slice(0, written)) + " " + time.TryFormat(buffer, out written, "T") + " " + written + " " + time.TryFormat(buffer, out written, "O") + " " + written);

		Console.WriteLine(TimeOnly.Parse("08:30").ToString("O") + " " + TimeOnly.Parse("8:30").ToString("O") + " " + TimeOnly.Parse("23:59:59").ToString("O") + " " + TimeOnly.Parse("10:20:30.5").ToString("O")
			+ " " + TimeOnly.Parse("10:20:30.1234567").ToString("O") + " " + TimeOnly.Parse("8:30 PM").ToString("O") + " " + TimeOnly.Parse("12:05 AM").ToString("O") + " " + TimeOnly.Parse("12:05 pm").ToString("O")
			+ " " + TimeOnly.Parse("1:02:03 AM").ToString("O") + " " + TimeOnly.Parse("10:20:30", CultureInfo.InvariantCulture, DateTimeStyles.None).ToString("O") + " " + TimeOnly.Parse(" 10:20 ", null, DateTimeStyles.AllowWhiteSpaces)
			+ " " + TimeOnly.Parse(time.ToString()) + " " + (TimeOnly.Parse(time.ToString("O")) == time) + " " + TimeOnly.Parse("00:00") + " " + TimeOnly.Parse("10:20", CultureInfo.InvariantCulture));
		Console.WriteLine(TimeOnly.TryParse("10:20", out TimeOnly parsed) + " " + parsed + " " + TimeOnly.TryParse("25:00", out parsed) + " " + parsed + " " + TimeOnly.TryParse("10:60", out parsed) + " " + TimeOnly.TryParse("10", out parsed)
			+ " " + TimeOnly.TryParse(null, out parsed) + " " + TimeOnly.TryParse("", out parsed) + " " + TimeOnly.TryParse("10:20:61", out parsed) + " " + TimeOnly.TryParse("13:00 PM", out parsed) + " " + TimeOnly.TryParse("ten", out parsed)
			+ " " + TimeOnly.TryParse(" 10:20", out parsed) + " " + TimeOnly.TryParse("10:20", CultureInfo.InvariantCulture, out parsed));
		Console.WriteLine(TimeOnly.ParseExact("10:20:30", "HH:mm:ss").ToString("O") + " " + TimeOnly.ParseExact("10.20", "HH.mm") + " " + TimeOnly.ParseExact("9:05 PM", "h:mm tt") + " " + TimeOnly.ParseExact("10:20", "t") + " " + TimeOnly.ParseExact("10:20:30", "T").ToString("T")
			+ " " + TimeOnly.ParseExact("10:20:30.1234567", "o").ToString("O") + " " + TimeOnly.ParseExact("10:20:30", "r").ToString("T") + " " + TimeOnly.ParseExact("102030", new[] { "HH:mm:ss", "HHmmss" }).ToString("T")
			+ " " + TimeOnly.ParseExact("10:20:30.25", "HH':'mm':'ss.FFFFFFF", CultureInfo.InvariantCulture, DateTimeStyles.None).ToString("O") + " " + TimeOnly.ParseExact(" 7:08 ", "H:mm", null, DateTimeStyles.AllowWhiteSpaces));
		Console.WriteLine(TimeOnly.TryParseExact("10:20", "HH:mm", out parsed) + " " + parsed + " " + TimeOnly.TryParseExact("10:20", "HH.mm", out parsed) + " " + TimeOnly.TryParseExact("2024 10:20", "yyyy HH:mm", out parsed)
			+ " " + TimeOnly.TryParseExact("1020", new[] { "HH:mm", "HHmm" }, out parsed) + " " + parsed + " " + TimeOnly.TryParseExact(null, "t", out parsed) + " " + TimeOnly.TryParseExact("10:20", (string?)null, out parsed));
		Console.WriteLine(Try(() => TimeOnly.Parse("nothing")) + " " + Try(() => TimeOnly.Parse(null!)) + " " + Try(() => TimeOnly.ParseExact("10", "HH:mm")) + " " + Try(() => TimeOnly.ParseExact("10", (string)null!))
			+ " " + Try(() => TimeOnly.Parse("10:20", null, DateTimeStyles.AssumeLocal)) + " " + Try(() => TimeOnly.ParseExact("10:20", "HH:mm", null, DateTimeStyles.AdjustToUniversal)));

		var times = new List<TimeOnly> { evening, noon, time, TimeOnly.MinValue };
		times.Sort();
		var seen = new HashSet<TimeOnly> { noon, new TimeOnly(12, 0), evening };
		object boxed = time;
		Console.WriteLine(string.Join(" ", times) + " " + seen.Count + " " + boxed + " " + boxed.GetType() + " " + ((IFormattable)boxed).ToString("O", null) + " " + ((IComparable)boxed).CompareTo(noon) + " " + string.Format("{0:HH}", boxed));
	}

	static void Main()
	{
		Dates();
		Times();
	}
}
