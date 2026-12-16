namespace System.Globalization
{
	/// <summary>Which week is the first one of a year.</summary>
	public enum CalendarWeekRule
	{
		/// <summary>The week January 1 is in.</summary>
		FirstDay = 0,

		/// <summary>The first week that has all of its seven days in the year.</summary>
		FirstFullWeek = 1,

		/// <summary>The first week that has four or more days in the year.</summary>
		FirstFourDayWeek = 2,
	}

	/// <summary>What a calendar counts by.</summary>
	public enum CalendarAlgorithmType
	{
		Unknown = 0,
		SolarCalendar = 1,
		LunarCalendar = 2,
		LunisolarCalendar = 3,
	}

	/// <summary>The languages a Gregorian calendar can be in.</summary>
	public enum GregorianCalendarTypes
	{
		Localized = 1,
		USEnglish = 2,
		MiddleEastFrench = 9,
		Arabic = 10,
		TransliteratedEnglish = 11,
		TransliteratedFrench = 12,
	}

	/// <summary>
	/// A way of dividing time into eras, years, months, weeks and days.
	///
	/// Deviation from .NET: <see cref="GregorianCalendar"/> is the only calendar of this library.
	/// </summary>
	public abstract class Calendar : ICloneable
	{
		/// <summary>The era of today, where a method takes an era.</summary>
		public const int CurrentEra = 0;

		private const long TicksPerMillisecond = 10000;
		private const int MillisPerSecond = 1000;
		private const int MillisPerMinute = MillisPerSecond * 60;
		private const int MillisPerHour = MillisPerMinute * 60;
		private const int MillisPerDay = MillisPerHour * 24;

		// the milliseconds of 10000 years
		private const long MaxMillis = 3652059L * MillisPerDay;

		private int _twoDigitYearMax = -1;

		protected Calendar()
		{
		}

		public virtual DateTime MinSupportedDateTime => DateTime.MinValue;

		public virtual DateTime MaxSupportedDateTime => DateTime.MaxValue;

		public virtual CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.Unknown;

		/// <summary>Deviation from .NET: a calendar is never read-only, there is nobody who hands out read-only ones.</summary>
		public bool IsReadOnly => false;

		public virtual object Clone() => MemberwiseClone();

		public static Calendar ReadOnly(Calendar calendar)
		{
			if (calendar == null) throw new ArgumentNullException("calendar");
			return calendar;
		}

		public abstract int[] Eras { get; }

		/// <summary>The days of the year before the first one the calendar knows, for the weeks at its start.</summary>
		protected virtual int DaysInYearBeforeMinSupportedYear => 365;

		/// <summary>
		/// The last year of the hundred years a year of two digits is taken to be in: with 2049, 30 is 1930
		/// and 29 is 2029.
		/// </summary>
		public virtual int TwoDigitYearMax
		{
			get => _twoDigitYearMax;
			set => _twoDigitYearMax = value;
		}

		// The time moved by a number of units of `scale` milliseconds. The result has no kind, like in .NET.
		private DateTime Add(DateTime time, double value, int scale)
		{
			double milliseconds = value * scale + (value >= 0 ? 0.5 : -0.5);
			if (!(milliseconds > -(double)MaxMillis && milliseconds < (double)MaxMillis)) throw new ArgumentOutOfRangeException("value", "Value to add was out of range.");

			long ticks = time.Ticks + (long)milliseconds * TicksPerMillisecond;
			CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
			return new DateTime(ticks);
		}

		internal static void CheckAddResult(long ticks, DateTime minimum, DateTime maximum)
		{
			if (ticks < minimum.Ticks || ticks > maximum.Ticks) throw new ArgumentException("The result is out of the supported range for this calendar.");
		}

		public virtual DateTime AddMilliseconds(DateTime time, double milliseconds) => Add(time, milliseconds, 1);
		public virtual DateTime AddDays(DateTime time, int days) => Add(time, days, MillisPerDay);
		public virtual DateTime AddHours(DateTime time, int hours) => Add(time, hours, MillisPerHour);
		public virtual DateTime AddMinutes(DateTime time, int minutes) => Add(time, minutes, MillisPerMinute);
		public virtual DateTime AddSeconds(DateTime time, int seconds) => Add(time, seconds, MillisPerSecond);
		public virtual DateTime AddWeeks(DateTime time, int weeks) => AddDays(time, weeks * 7);

		public abstract DateTime AddMonths(DateTime time, int months);
		public abstract DateTime AddYears(DateTime time, int years);

		public abstract int GetDayOfMonth(DateTime time);
		public abstract DayOfWeek GetDayOfWeek(DateTime time);
		public abstract int GetDayOfYear(DateTime time);
		public abstract int GetEra(DateTime time);
		public abstract int GetMonth(DateTime time);
		public abstract int GetYear(DateTime time);

		public virtual int GetDaysInMonth(int year, int month) => GetDaysInMonth(year, month, CurrentEra);
		public abstract int GetDaysInMonth(int year, int month, int era);

		public virtual int GetDaysInYear(int year) => GetDaysInYear(year, CurrentEra);
		public abstract int GetDaysInYear(int year, int era);

		public virtual int GetMonthsInYear(int year) => GetMonthsInYear(year, CurrentEra);
		public abstract int GetMonthsInYear(int year, int era);

		public virtual int GetHour(DateTime time) => (int)(time.Ticks / TicksPerMillisecond / MillisPerHour % 24);
		public virtual int GetMinute(DateTime time) => (int)(time.Ticks / TicksPerMillisecond / MillisPerMinute % 60);
		public virtual int GetSecond(DateTime time) => (int)(time.Ticks / TicksPerMillisecond / MillisPerSecond % 60);
		public virtual double GetMilliseconds(DateTime time) => time.Ticks / TicksPerMillisecond % 1000;

		public virtual bool IsLeapDay(int year, int month, int day) => IsLeapDay(year, month, day, CurrentEra);
		public abstract bool IsLeapDay(int year, int month, int day, int era);

		public virtual bool IsLeapMonth(int year, int month) => IsLeapMonth(year, month, CurrentEra);
		public abstract bool IsLeapMonth(int year, int month, int era);

		/// <summary>The month a leap year has in addition, or 0 when the calendar has no such months.</summary>
		public virtual int GetLeapMonth(int year) => GetLeapMonth(year, CurrentEra);

		public virtual int GetLeapMonth(int year, int era)
		{
			if (!IsLeapYear(year, era)) return 0;

			int months = GetMonthsInYear(year, era);
			for (int month = 1; month <= months; ++month)
			{
				if (IsLeapMonth(year, month, era)) return month;
			}
			return 0;
		}

		public virtual bool IsLeapYear(int year) => IsLeapYear(year, CurrentEra);
		public abstract bool IsLeapYear(int year, int era);

		public virtual DateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond) =>
			ToDateTime(year, month, day, hour, minute, second, millisecond, CurrentEra);

		public abstract DateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era);

		/// <summary>The year of four digits a year of two digits stands for, see <see cref="TwoDigitYearMax"/>.</summary>
		public virtual int ToFourDigitYear(int year)
		{
			if (year < 0) throw new ArgumentOutOfRangeException("year", "Non-negative number required.");
			if (year < 100) return (TwoDigitYearMax / 100 - (year > TwoDigitYearMax % 100 ? 1 : 0)) * 100 + year;
			return year;
		}

		/// <summary>
		/// The number of the week of the year a day is in, for a rule that says which week is the first one
		/// and the day a week starts with.
		/// </summary>
		public virtual int GetWeekOfYear(DateTime time, CalendarWeekRule rule, DayOfWeek firstDayOfWeek)
		{
			if (firstDayOfWeek < DayOfWeek.Sunday || firstDayOfWeek > DayOfWeek.Saturday) throw new ArgumentOutOfRangeException("firstDayOfWeek");

			switch (rule)
			{
				case CalendarWeekRule.FirstDay: return GetFirstDayWeekOfYear(time, (int)firstDayOfWeek);
				case CalendarWeekRule.FirstFullWeek: return GetWeekOfYearFullDays(time, (int)firstDayOfWeek, 7);
				case CalendarWeekRule.FirstFourDayWeek: return GetWeekOfYearFullDays(time, (int)firstDayOfWeek, 4);
				default: throw new ArgumentOutOfRangeException("rule");
			}
		}

		private int GetFirstDayWeekOfYear(DateTime time, int firstDayOfWeek)
		{
			// day 0 is the first day of the year
			int dayOfYear = GetDayOfYear(time) - 1;

			// the day of the week of the first day of the year; it may be negative, which the 14 makes up for
			int dayForJan1 = (int)GetDayOfWeek(time) - dayOfYear % 7;
			int offset = (dayForJan1 - firstDayOfWeek + 14) % 7;
			return (dayOfYear + offset) / 7 + 1;
		}

		private int GetWeekOfYearFullDays(DateTime time, int firstDayOfWeek, int fullDays)
		{
			int dayOfYear = GetDayOfYear(time) - 1;
			int dayForJan1 = (int)GetDayOfWeek(time) - dayOfYear % 7;

			// the days from the first day of the year to the first day of a week
			int offset = (firstDayOfWeek - dayForJan1 + 14) % 7;

			// enough days before it: the week the first day of the year is in is the first week
			if (offset != 0 && offset >= fullDays) offset -= 7;

			int day = dayOfYear - offset;
			if (day >= 0) return day / 7 + 1;

			// the day is in the last week of the year before
			if (time <= MinSupportedDateTime.AddDays(dayOfYear)) return GetWeekOfYearOfMinSupportedDateTime(firstDayOfWeek, fullDays);
			return GetWeekOfYearFullDays(time.AddDays(-(dayOfYear + 1)), firstDayOfWeek, fullDays);
		}

		// the same for the first year of the calendar, whose year before cannot be a DateTime
		private int GetWeekOfYearOfMinSupportedDateTime(int firstDayOfWeek, int minimumDaysInFirstWeek)
		{
			int dayOfYear = GetDayOfYear(MinSupportedDateTime) - 1;
			int dayOfWeekOfFirstOfYear = (int)GetDayOfWeek(MinSupportedDateTime) - dayOfYear % 7;

			int offset = (firstDayOfWeek + 7 - dayOfWeekOfFirstOfYear) % 7;
			if (offset == 0 || offset >= minimumDaysInFirstWeek) return 1;

			int daysInYearBefore = DaysInYearBeforeMinSupportedYear - 1;
			int dayOfWeekOfFirstOfYearBefore = dayOfWeekOfFirstOfYear - 1 - daysInYearBefore % 7;

			int daysInInitialPartialWeek = (firstDayOfWeek - dayOfWeekOfFirstOfYearBefore + 14) % 7;
			int day = daysInYearBefore - daysInInitialPartialWeek;
			if (daysInInitialPartialWeek >= minimumDaysInFirstWeek) day += 7;
			return day / 7 + 1;
		}
	}

	/// <summary>
	/// The calendar of <see cref="DateTime"/>: years of 12 months, a leap year every fourth year except for
	/// three of four hundreds, one era.
	///
	/// Deviation from .NET: <see cref="TwoDigitYearMax"/> starts as 2049 and does not ask the system.
	/// </summary>
	public class GregorianCalendar : Calendar
	{
		/// <summary>The one era of the calendar.</summary>
		public const int ADEra = 1;

		private const int MaxYear = 9999;
		private const int DefaultTwoDigitYearMax = 2049;

		private GregorianCalendarTypes _type;

		public GregorianCalendar() : this(GregorianCalendarTypes.Localized)
		{
		}

		public GregorianCalendar(GregorianCalendarTypes type)
		{
			CheckType(type, "type");
			_type = type;
		}

		private static void CheckType(GregorianCalendarTypes type, string name)
		{
			// like in .NET the numbers between the named types pass
			if (type < GregorianCalendarTypes.Localized || type > GregorianCalendarTypes.TransliteratedFrench) throw new ArgumentOutOfRangeException(name);
		}

		/// <summary>The language of the calendar. It changes nothing in this library, which has the names of one language.</summary>
		public virtual GregorianCalendarTypes CalendarType
		{
			get => _type;
			set
			{
				CheckType(value, "value");
				_type = value;
			}
		}

		public override CalendarAlgorithmType AlgorithmType => CalendarAlgorithmType.SolarCalendar;

		public override int[] Eras => new int[] { ADEra };

		public override int TwoDigitYearMax
		{
			get
			{
				int value = base.TwoDigitYearMax;
				return value < 0 ? DefaultTwoDigitYearMax : value;
			}
			set
			{
				if (value < 99 || value > MaxYear) throw new ArgumentOutOfRangeException("value");
				base.TwoDigitYearMax = value;
			}
		}

		private static void CheckEra(int era)
		{
			if (era != CurrentEra && era != ADEra) throw new ArgumentOutOfRangeException("era", "Era value was not valid.");
		}

		private static void CheckYear(int year)
		{
			if (year < 1 || year > MaxYear) throw new ArgumentOutOfRangeException("year");
		}

		private static void CheckMonth(int month)
		{
			if (month < 1 || month > 12) throw new ArgumentOutOfRangeException("month");
		}

		/// <summary>The same time of day that many months later or earlier; a day the month does not have becomes its last day. The result has no kind, like in .NET.</summary>
		public override DateTime AddMonths(DateTime time, int months)
		{
			if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException("months");

			int year = time.Year;
			int month = time.Month;
			int day = time.Day;

			int index = month - 1 + months;
			if (index >= 0)
			{
				month = index % 12 + 1;
				year += index / 12;
			}
			else
			{
				month = 12 + (index + 1) % 12;
				year += (index - 11) / 12;
			}

			if (year < 1 || year > MaxYear) throw new ArgumentOutOfRangeException(null, "The added or subtracted value results in an un-representable DateTime.");

			int days = DateTime.DaysInMonth(year, month);
			if (day > days) day = days;

			long ticks = new DateTime(year, month, day).Ticks + time.Ticks % TimeSpan.TicksPerDay;
			CheckAddResult(ticks, MinSupportedDateTime, MaxSupportedDateTime);
			return new DateTime(ticks);
		}

		public override DateTime AddYears(DateTime time, int years) => AddMonths(time, years * 12);

		public override int GetDayOfMonth(DateTime time) => time.Day;
		public override DayOfWeek GetDayOfWeek(DateTime time) => time.DayOfWeek;
		public override int GetDayOfYear(DateTime time) => time.DayOfYear;
		public override int GetEra(DateTime time) => ADEra;
		public override int GetMonth(DateTime time) => time.Month;
		public override int GetYear(DateTime time) => time.Year;

		public override int GetDaysInMonth(int year, int month, int era)
		{
			CheckEra(era);
			CheckYear(year);
			CheckMonth(month);
			return DateTime.DaysInMonth(year, month);
		}

		public override int GetDaysInYear(int year, int era)
		{
			CheckEra(era);
			CheckYear(year);
			return DateTime.IsLeapYear(year) ? 366 : 365;
		}

		public override int GetMonthsInYear(int year, int era)
		{
			CheckEra(era);
			CheckYear(year);
			return 12;
		}

		public override bool IsLeapDay(int year, int month, int day, int era)
		{
			CheckMonth(month);
			CheckEra(era);
			CheckYear(year);
			if (day < 1 || day > DateTime.DaysInMonth(year, month)) throw new ArgumentOutOfRangeException("day");

			return DateTime.IsLeapYear(year) && month == 2 && day == 29;
		}

		/// <summary>0: the calendar has no months that only leap years have.</summary>
		public override int GetLeapMonth(int year, int era)
		{
			CheckEra(era);
			CheckYear(year);
			return 0;
		}

		public override bool IsLeapMonth(int year, int month, int era)
		{
			CheckEra(era);
			CheckYear(year);
			CheckMonth(month);
			return false;
		}

		public override bool IsLeapYear(int year, int era)
		{
			CheckEra(era);
			CheckYear(year);
			return DateTime.IsLeapYear(year);
		}

		public override DateTime ToDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, int era)
		{
			CheckEra(era);
			return new DateTime(year, month, day, hour, minute, second, millisecond);
		}

		public override int ToFourDigitYear(int year)
		{
			if (year < 0) throw new ArgumentOutOfRangeException("year", "Non-negative number required.");
			if (year > MaxYear) throw new ArgumentOutOfRangeException("year");
			return base.ToFourDigitYear(year);
		}
	}
}
