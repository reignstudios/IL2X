using System;
using System.Globalization;
using System.Text;

// System.Globalization.Calendar, GregorianCalendar, ISOWeek and DateTimeFormatInfo of the invariant culture, and
// CultureInfo.Calendar and CultureInfo.DateTimeFormat.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.
internal static class Program
{
	private static string Show(DateTime time) => time.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + time.Kind;

	private static string Try(Func<object> action)
	{
		try
		{
			return action().ToString()!;
		}
		catch (ArgumentOutOfRangeException exception)
		{
			return "ArgumentOutOfRangeException " + exception.ParamName;
		}
		catch (ArgumentException)
		{
			return "ArgumentException";
		}
	}

	private static void Gregorian()
	{
		Console.WriteLine("-- the Gregorian calendar");

		var calendar = new GregorianCalendar();
		Console.WriteLine(calendar.Eras.Length + " " + calendar.Eras[0] + " " + GregorianCalendar.ADEra + " " + Calendar.CurrentEra + " " + calendar.AlgorithmType + " " + calendar.CalendarType + " " + calendar.IsReadOnly);
		Console.WriteLine(Show(calendar.MinSupportedDateTime) + " | " + Show(calendar.MaxSupportedDateTime));
		Console.WriteLine(new GregorianCalendar(GregorianCalendarTypes.USEnglish).CalendarType + " " + (int)new GregorianCalendar((GregorianCalendarTypes)3).CalendarType + " " + Try(() => new GregorianCalendar((GregorianCalendarTypes)13)) + " " + Try(() => new GregorianCalendar((GregorianCalendarTypes)0)));

		var time = new DateTime(2024, 2, 29, 13, 45, 59, 123, DateTimeKind.Utc);
		Console.WriteLine(calendar.GetYear(time) + " " + calendar.GetMonth(time) + " " + calendar.GetDayOfMonth(time) + " " + calendar.GetDayOfWeek(time) + " " + calendar.GetDayOfYear(time) + " " + calendar.GetEra(time)
			+ " " + calendar.GetHour(time) + " " + calendar.GetMinute(time) + " " + calendar.GetSecond(time) + " " + calendar.GetMilliseconds(time));

		foreach (int year in new[] { 1, 1900, 2000, 2023, 2024, 2100, 9999 })
		{
			var days = new StringBuilder();
			for (int month = 1; month <= calendar.GetMonthsInYear(year); ++month) days.Append(calendar.GetDaysInMonth(year, month)).Append(' ');
			Console.WriteLine(year + ": " + days + calendar.GetDaysInYear(year) + " leap " + calendar.IsLeapYear(year) + " " + calendar.IsLeapYear(year, GregorianCalendar.ADEra) + " " + calendar.GetLeapMonth(year));
		}

		Console.WriteLine(calendar.IsLeapDay(2024, 2, 29) + " " + calendar.IsLeapDay(2024, 2, 28) + " " + calendar.IsLeapDay(2024, 3, 29) + " " + calendar.IsLeapMonth(2024, 2) + " " + calendar.GetDaysInMonth(2024, 2, GregorianCalendar.ADEra));
		Console.WriteLine(Try(() => calendar.GetDaysInMonth(2024, 13)) + " | " + Try(() => calendar.GetDaysInMonth(0, 1)) + " | " + Try(() => calendar.GetDaysInMonth(10000, 1)) + " | " + Try(() => calendar.GetDaysInMonth(2024, 1, 2)));
		Console.WriteLine(Try(() => calendar.GetDaysInYear(0)) + " | " + Try(() => calendar.IsLeapYear(2024, 5)) + " | " + Try(() => calendar.IsLeapDay(2023, 2, 29)) + " | " + Try(() => calendar.GetMonthsInYear(-1)));

		Console.WriteLine(Show(calendar.ToDateTime(2024, 12, 31, 23, 59, 58, 7)) + " | " + Show(calendar.ToDateTime(1, 1, 1, 0, 0, 0, 0, GregorianCalendar.ADEra)));
		Console.WriteLine(Try(() => calendar.ToDateTime(2023, 2, 29, 0, 0, 0, 0)) + " | " + Try(() => calendar.ToDateTime(2023, 2, 28, 0, 0, 0, 0, 3)));

		Console.WriteLine(calendar.TwoDigitYearMax + " " + calendar.ToFourDigitYear(0) + " " + calendar.ToFourDigitYear(49) + " " + calendar.ToFourDigitYear(50) + " " + calendar.ToFourDigitYear(99) + " " + calendar.ToFourDigitYear(1987) + " " + Try(() => calendar.ToFourDigitYear(-1)) + " " + Try(() => calendar.ToFourDigitYear(10000)));
		calendar.TwoDigitYearMax = 2099;
		Console.WriteLine(calendar.TwoDigitYearMax + " " + calendar.ToFourDigitYear(0) + " " + calendar.ToFourDigitYear(50) + " " + calendar.ToFourDigitYear(99) + " " + Try(() => calendar.TwoDigitYearMax = 98));

		var copy = (GregorianCalendar)calendar.Clone();
		copy.TwoDigitYearMax = 2029;
		Console.WriteLine(copy.TwoDigitYearMax + " " + calendar.TwoDigitYearMax + " " + ReferenceEquals(copy, calendar));
	}

	private static void Adding()
	{
		Console.WriteLine("-- adding");

		Calendar calendar = new GregorianCalendar();
		var time = new DateTime(2024, 1, 31, 22, 30, 15, 500, DateTimeKind.Local);

		Console.WriteLine(Show(calendar.AddDays(time, 1)) + " | " + Show(calendar.AddDays(time, -31)) + " | " + Show(calendar.AddDays(time, 366)));
		Console.WriteLine(Show(calendar.AddMonths(time, 1)) + " | " + Show(calendar.AddMonths(time, 3)) + " | " + Show(calendar.AddMonths(time, -2)) + " | " + Show(calendar.AddMonths(time, 13)));
		Console.WriteLine(Show(calendar.AddMonths(time, -1)) + " | " + Show(calendar.AddMonths(time, -12)) + " | " + Show(calendar.AddMonths(time, -13)) + " | " + Show(calendar.AddMonths(time, 0)));
		Console.WriteLine(Show(calendar.AddYears(new DateTime(2024, 2, 29), 1)) + " | " + Show(calendar.AddYears(new DateTime(2024, 2, 29), 4)) + " | " + Show(calendar.AddYears(time, -2023)));
		Console.WriteLine(Show(calendar.AddWeeks(time, 2)) + " | " + Show(calendar.AddHours(time, 2)) + " | " + Show(calendar.AddMinutes(time, -31)) + " | " + Show(calendar.AddSeconds(time, 45)) + " | " + Show(calendar.AddMilliseconds(time, 499.6)));

		Console.WriteLine(Try(() => calendar.AddMonths(time, 120001)) + " | " + Try(() => calendar.AddMonths(time, 120000)) + " | " + Try(() => calendar.AddYears(time, -2024)) + " | " + Try(() => calendar.AddDays(new DateTime(1, 1, 1), -1))
			+ " | " + Try(() => calendar.AddDays(new DateTime(9999, 12, 31), 1)) + " | " + Try(() => calendar.AddMilliseconds(time, double.MaxValue)));
	}

	private static void Weeks()
	{
		Console.WriteLine("-- the week of the year");

		Calendar calendar = new GregorianCalendar();
		DateTime[] days =
		{
			new DateTime(2024, 1, 1), new DateTime(2024, 1, 6), new DateTime(2024, 1, 7), new DateTime(2024, 1, 8), new DateTime(2024, 6, 15), new DateTime(2024, 12, 29), new DateTime(2024, 12, 31),
			new DateTime(2021, 1, 1), new DateTime(2021, 1, 3), new DateTime(2021, 1, 4), new DateTime(2020, 12, 31), new DateTime(2023, 1, 1), new DateTime(2022, 12, 31), new DateTime(2016, 1, 3),
			new DateTime(1, 1, 1), new DateTime(1, 1, 7), new DateTime(9999, 12, 31),
		};

		Console.WriteLine("                day   FirstDay  FullWeek  FourDays  (first day of the week Sunday / Monday)");
		foreach (DateTime day in days)
		{
			var line = new StringBuilder();
			line.Append(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(' ').Append(day.DayOfWeek.ToString().PadRight(9));
			foreach (CalendarWeekRule rule in new[] { CalendarWeekRule.FirstDay, CalendarWeekRule.FirstFullWeek, CalendarWeekRule.FirstFourDayWeek })
			{
				line.Append((calendar.GetWeekOfYear(day, rule, DayOfWeek.Sunday) + "/" + calendar.GetWeekOfYear(day, rule, DayOfWeek.Monday)).PadLeft(10));
			}
			Console.WriteLine(line.ToString());
		}

		Console.WriteLine(calendar.GetWeekOfYear(new DateTime(2024, 5, 5), CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Wednesday) + " " + calendar.GetWeekOfYear(new DateTime(2024, 1, 2), CalendarWeekRule.FirstFullWeek, DayOfWeek.Saturday));
		Console.WriteLine(Try(() => calendar.GetWeekOfYear(days[0], (CalendarWeekRule)3, DayOfWeek.Sunday)) + " | " + Try(() => calendar.GetWeekOfYear(days[0], CalendarWeekRule.FirstDay, (DayOfWeek)7)));
	}

	private static void IsoWeeks()
	{
		Console.WriteLine("-- weeks of ISO 8601");

		DateTime[] days =
		{
			new DateTime(2024, 1, 1), new DateTime(2024, 12, 29), new DateTime(2024, 12, 30), new DateTime(2021, 1, 1), new DateTime(2021, 1, 3), new DateTime(2021, 1, 4),
			new DateTime(2020, 12, 31), new DateTime(2023, 1, 1), new DateTime(2026, 12, 31), new DateTime(2027, 1, 3), new DateTime(2024, 6, 15, 23, 59, 59), new DateTime(1, 1, 1), new DateTime(9999, 12, 31),
		};
		foreach (DateTime day in days)
		{
			Console.WriteLine(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + day.DayOfWeek.ToString().PadRight(9) + " week " + ISOWeek.GetWeekOfYear(day).ToString().PadLeft(2) + " of " + ISOWeek.GetYear(day));
		}

		var weeks = new StringBuilder();
		foreach (int year in new[] { 1, 2015, 2019, 2020, 2021, 2024, 2026, 2032, 9999 }) weeks.Append(year).Append(':').Append(ISOWeek.GetWeeksInYear(year)).Append(' ');
		Console.WriteLine(weeks.ToString());

		Console.WriteLine(Show(ISOWeek.GetYearStart(2021)) + " | " + Show(ISOWeek.GetYearEnd(2021)) + " | " + Show(ISOWeek.GetYearStart(2020)) + " | " + Show(ISOWeek.GetYearEnd(2020)));
		Console.WriteLine(Show(ISOWeek.ToDateTime(2024, 1, DayOfWeek.Monday)) + " | " + Show(ISOWeek.ToDateTime(2024, 1, DayOfWeek.Sunday)) + " | " + Show(ISOWeek.ToDateTime(2024, 1, (DayOfWeek)7)) + " | " + Show(ISOWeek.ToDateTime(2020, 53, DayOfWeek.Friday)) + " | " + Show(ISOWeek.ToDateTime(2021, 53, DayOfWeek.Monday)));
		Console.WriteLine(ISOWeek.GetWeekOfYear(new DateOnly(2021, 1, 3)) + " " + ISOWeek.GetYear(new DateOnly(2021, 1, 3)) + " " + ISOWeek.ToDateOnly(2024, 10, DayOfWeek.Wednesday).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
		Console.WriteLine(Try(() => ISOWeek.GetWeeksInYear(0)) + " | " + Try(() => ISOWeek.ToDateTime(2024, 0, DayOfWeek.Monday)) + " | " + Try(() => ISOWeek.ToDateTime(2024, 54, DayOfWeek.Monday)) + " | " + Try(() => ISOWeek.ToDateTime(2024, 1, (DayOfWeek)8)) + " | " + Try(() => ISOWeek.ToDateTime(10000, 1, DayOfWeek.Monday)));
	}

	private static void Formats()
	{
		Console.WriteLine("-- the names and patterns of the invariant culture");

		DateTimeFormatInfo format = DateTimeFormatInfo.InvariantInfo;
		Console.WriteLine(string.Join(",", format.DayNames));
		Console.WriteLine(string.Join(",", format.AbbreviatedDayNames));
		Console.WriteLine(string.Join(",", format.ShortestDayNames));
		Console.WriteLine(format.MonthNames.Length + ": " + string.Join(",", format.MonthNames));
		Console.WriteLine(format.AbbreviatedMonthNames.Length + ": " + string.Join(",", format.AbbreviatedMonthNames));
		Console.WriteLine(string.Join(",", format.MonthGenitiveNames) + " | " + string.Join(",", format.AbbreviatedMonthGenitiveNames));
		Console.WriteLine(format.GetDayName(DayOfWeek.Wednesday) + " " + format.GetAbbreviatedDayName(DayOfWeek.Saturday) + " " + format.GetShortestDayName(DayOfWeek.Sunday) + " " + format.GetMonthName(9) + " " + format.GetAbbreviatedMonthName(12)
			+ " [" + format.GetMonthName(13) + "] " + Try(() => format.GetMonthName(14)) + " " + Try(() => format.GetDayName((DayOfWeek)7)));
		Console.WriteLine(format.AMDesignator + " " + format.PMDesignator + " " + format.DateSeparator + " " + format.TimeSeparator + " " + format.FirstDayOfWeek + " " + format.CalendarWeekRule + " " + (format.Calendar is GregorianCalendar) + " " + format.IsReadOnly);
		Console.WriteLine(format.ShortDatePattern + " | " + format.LongDatePattern + " | " + format.ShortTimePattern + " | " + format.LongTimePattern + " | " + format.FullDateTimePattern);
		Console.WriteLine(format.MonthDayPattern + " | " + format.YearMonthPattern + " | " + format.RFC1123Pattern + " | " + format.SortableDateTimePattern + " | " + format.UniversalSortableDateTimePattern);
		Console.WriteLine(format.GetEraName(1) + " " + format.GetEraName(0) + " " + format.GetAbbreviatedEraName(1) + " " + format.GetEra("A.D.") + " " + format.GetEra("a.d.") + " " + format.GetEra("AD") + " " + format.GetEra("B.C.") + " " + format.GetEra("") + " " + Try(() => format.GetEraName(2)));

		// the arrays belong to the caller
		string[] names = format.DayNames;
		names[0] = "changed";
		Console.WriteLine(format.DayNames[0] + " " + ReferenceEquals(format.MonthNames, format.MonthNames));

		// a date written with the patterns
		var time = new DateTime(2024, 3, 9, 7, 5, 3);
		Console.WriteLine(time.ToString(format.LongDatePattern, CultureInfo.InvariantCulture) + " | " + time.ToString(format.ShortDatePattern, CultureInfo.InvariantCulture) + " | " + time.ToString(format.FullDateTimePattern, CultureInfo.InvariantCulture)
			+ " | " + time.ToString(format.YearMonthPattern, CultureInfo.InvariantCulture) + " | " + time.ToString(format.SortableDateTimePattern, CultureInfo.InvariantCulture));

		// a format of its own can be given another calendar, the one of the invariant culture cannot
		var own = new DateTimeFormatInfo();
		var other = new GregorianCalendar();
		own.Calendar = other;
		Console.WriteLine(own.IsReadOnly + " " + ReferenceEquals(own.Calendar, other) + " " + own.ShortestDayNames[6] + " " + own.FirstDayOfWeek + " " + format.IsReadOnly + " " + CultureInfo.InvariantCulture.DateTimeFormat.IsReadOnly);
		try
		{
			format.Calendar = other;
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
		try
		{
			// a Gregorian calendar of another language is not a calendar of the invariant culture
			own.Calendar = new GregorianCalendar(GregorianCalendarTypes.USEnglish);
		}
		catch (ArgumentOutOfRangeException exception)
		{
			Console.WriteLine("ArgumentOutOfRangeException " + exception.ParamName + " " + ReferenceEquals(own.Calendar, other));
		}
		try
		{
			own.Calendar = null!;
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
		var copy = (DateTimeFormatInfo)format.Clone();
		copy.Calendar = other;
		DateTimeFormatInfo fixedCopy = DateTimeFormatInfo.ReadOnly(copy);
		Console.WriteLine(copy.IsReadOnly + " " + ReferenceEquals(copy.Calendar, other) + " " + ReferenceEquals(copy.Calendar, format.Calendar) + " " + fixedCopy.IsReadOnly + " " + ReferenceEquals(fixedCopy, copy) + " " + ReferenceEquals(DateTimeFormatInfo.ReadOnly(format), format));

		CultureInfo culture = CultureInfo.InvariantCulture;
		Console.WriteLine((culture.Calendar is GregorianCalendar) + " " + culture.DateTimeFormat.FirstDayOfWeek + " " + culture.DateTimeFormat.ShortestDayNames[1] + " " + culture.DateTimeFormat.AbbreviatedMonthNames[4] + " " + culture.OptionalCalendars.Length
			+ " " + ReferenceEquals(DateTimeFormatInfo.GetInstance(format), format) + " " + (DateTimeFormatInfo.GetInstance(culture).AMDesignator == "AM") + " " + (DateTimeFormatInfo.CurrentInfo != null));
	}

	// what a calendar control does: the days of a month in rows of weeks
	private static void Month(int year, int month, DayOfWeek firstDayOfWeek)
	{
		Calendar calendar = new GregorianCalendar();
		DateTimeFormatInfo format = CultureInfo.InvariantCulture.DateTimeFormat;
		var first = new DateTime(year, month, 1);

		Console.WriteLine(first.ToString(format.YearMonthPattern, CultureInfo.InvariantCulture) + ", weeks start with " + format.GetDayName(firstDayOfWeek));

		var line = new StringBuilder("   ");
		for (int i = 0; i != 7; ++i) line.Append(' ').Append(format.ShortestDayNames[((int)firstDayOfWeek + i) % 7]);
		Console.WriteLine(line.ToString());

		// the days of the month before that share the first week
		int before = ((int)calendar.GetDayOfWeek(first) - (int)firstDayOfWeek + 7) % 7;
		DateTime day = calendar.AddDays(first, -before);
		DateTime next = calendar.AddMonths(first, 1);

		while (day < next)
		{
			line.Clear();
			line.Append(calendar.GetWeekOfYear(day, CalendarWeekRule.FirstFourDayWeek, firstDayOfWeek).ToString().PadLeft(2)).Append(':');
			for (int i = 0; i != 7; ++i)
			{
				line.Append(calendar.GetMonth(day) == month ? calendar.GetDayOfMonth(day).ToString().PadLeft(3) : "  .");
				day = calendar.AddDays(day, 1);
			}
			Console.WriteLine(line.ToString());
		}
	}

	private static void Main()
	{
		Gregorian();
		Adding();
		Weeks();
		IsoWeeks();
		Formats();

		Console.WriteLine("-- months");
		Month(2024, 2, DayOfWeek.Sunday);
		Month(2024, 12, DayOfWeek.Monday);
		Month(2021, 1, DayOfWeek.Monday);
	}
}
