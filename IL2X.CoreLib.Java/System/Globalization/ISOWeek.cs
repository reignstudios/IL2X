namespace System.Globalization
{
	/// <summary>
	/// Weeks as ISO 8601 counts them: a week starts with Monday, and the first week of a year is the one
	/// that has its Thursday in the year, so the first and last days of a year can belong to a week of the
	/// year before or after.
	/// </summary>
	public static class ISOWeek
	{
		private const int WeeksInLongYear = 53;
		private const int WeeksInShortYear = 52;
		private const int MinWeek = 1;
		private const int MaxWeek = WeeksInLongYear;

		public static int GetWeekOfYear(DateTime date)
		{
			int week = GetWeekNumber(date);

			// week 0 is the last week of the year before
			if (week < MinWeek) return GetWeeksInYear(date.Year - 1);

			// a week 53 the year does not have is the first week of the next year
			if (week > GetWeeksInYear(date.Year)) return MinWeek;
			return week;
		}

		public static int GetWeekOfYear(DateOnly date) => GetWeekOfYear(date.ToDateTime(default));

		/// <summary>The year the week of a date belongs to.</summary>
		public static int GetYear(DateTime date)
		{
			int week = GetWeekNumber(date);
			if (week < MinWeek) return date.Year - 1;
			if (week > GetWeeksInYear(date.Year)) return date.Year + 1;
			return date.Year;
		}

		public static int GetYear(DateOnly date) => GetYear(date.ToDateTime(default));

		/// <summary>The Monday of the first week of a year.</summary>
		public static DateTime GetYearStart(int year) => ToDateTime(year, MinWeek, DayOfWeek.Monday);

		/// <summary>The Sunday of the last week of a year.</summary>
		public static DateTime GetYearEnd(int year) => ToDateTime(year, GetWeeksInYear(year), DayOfWeek.Sunday);

		/// <summary>52, or 53 for a year that starts with a Thursday and a leap year that starts with a Wednesday.</summary>
		public static int GetWeeksInYear(int year)
		{
			if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException("year", "Year must be between 1 and 9999.");

			if (P(year) == 4 || P(year - 1) == 3) return WeeksInLongYear;
			return WeeksInShortYear;
		}

		// the day of the week of December 31 of a year, Sunday being 0
		private static int P(int year) => (year + year / 4 - year / 100 + year / 400) % 7;

		/// <summary>The day of a year, a week and a day of the week. Sunday is the last day of a week; 7 is Sunday as well.</summary>
		public static DateTime ToDateTime(int year, int week, DayOfWeek dayOfWeek)
		{
			if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException("year", "Year must be between 1 and 9999.");
			if (week < MinWeek || week > MaxWeek) throw new ArgumentOutOfRangeException("week", "The week parameter must be in the range 1 through 53.");
			if ((int)dayOfWeek < 0 || (int)dayOfWeek > 7) throw new ArgumentOutOfRangeException("dayOfWeek", "The DayOfWeek enumeration must be in the range 0 through 6.");

			// January 4 is always in the first week
			var january4 = new DateTime(year, 1, 4);
			int correction = GetWeekday(january4.DayOfWeek) + 3;
			int ordinal = week * 7 + GetWeekday(dayOfWeek) - correction;
			return new DateTime(year, 1, 1).AddDays(ordinal - 1);
		}

		public static DateOnly ToDateOnly(int year, int week, DayOfWeek dayOfWeek) => DateOnly.FromDateTime(ToDateTime(year, week, dayOfWeek));

		// the number of the week within the year of the date: 0 and 53 may belong to another year
		private static int GetWeekNumber(DateTime date) => (date.DayOfYear - GetWeekday(date.DayOfWeek) + 10) / 7;

		// 1 for Monday to 7 for Sunday
		private static int GetWeekday(DayOfWeek dayOfWeek) => dayOfWeek == DayOfWeek.Sunday ? 7 : (int)dayOfWeek;
	}
}
