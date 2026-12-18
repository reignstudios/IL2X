namespace System.Globalization
{
	/// <summary>
	/// How dates and times are written: the names of the days and months, the patterns, the calendar.
	///
	/// Deviations from .NET:
	/// - Only the invariant culture exists. Every instance describes it, and formatting and parsing a date
	///   always use these values whatever provider is passed to them. The names are those of English, a week
	///   starts with Sunday, and the first week of a year is the one January 1 is in.
	/// - Of the properties only <see cref="Calendar"/> can be set, and like in .NET only to the one calendar
	///   of the invariant culture, a Gregorian calendar.
	/// - The format of a culture (<see cref="CultureInfo.DateTimeFormat"/>) is always read-only; .NET hands
	///   out one that can be changed for a culture object the program made itself.
	/// </summary>
	public sealed class DateTimeFormatInfo : IFormatProvider, ICloneable
	{
		private static DateTimeFormatInfo? s_invariantInfo;

		private readonly bool _isReadOnly;
		private Calendar? _calendar;

		/// <summary>A format of the invariant culture that can be changed.</summary>
		public DateTimeFormatInfo()
		{
		}

		private DateTimeFormatInfo(bool isReadOnly, Calendar? calendar)
		{
			_isReadOnly = isReadOnly;
			_calendar = calendar;
		}

		// Created on first use. Two threads may both create one; either will do.
		public static DateTimeFormatInfo InvariantInfo => s_invariantInfo ??= new DateTimeFormatInfo(true, null);

		/// <summary>The invariant format: there is no current culture other than the invariant one.</summary>
		public static DateTimeFormatInfo CurrentInfo => InvariantInfo;

		/// <summary>
		/// The format of a provider.
		/// Deviation from .NET: the provider is not asked (see <see cref="IFormatProvider"/>); the result is the
		/// provider when it is a format, and the invariant format otherwise.
		/// </summary>
		public static DateTimeFormatInfo GetInstance(IFormatProvider? provider)
		{
			return provider is DateTimeFormatInfo info ? info : InvariantInfo;
		}

		public bool IsReadOnly => _isReadOnly;

		public Calendar Calendar
		{
			get => _calendar ??= new GregorianCalendar();
			set
			{
				if (_isReadOnly) throw new InvalidOperationException("Instance is read-only.");
				if (value == null) throw new ArgumentNullException("value");
				if (ReferenceEquals(value, _calendar)) return;

				// the one calendar of the invariant culture; like in .NET a Gregorian calendar of another language is not it
				if (!(value is GregorianCalendar gregorian) || gregorian.CalendarType != GregorianCalendarTypes.Localized)
				{
					throw new ArgumentOutOfRangeException("value", "Not a valid calendar for the given culture.");
				}
				_calendar = value;
			}
		}

		public string NativeCalendarName => "Gregorian Calendar";

		public DayOfWeek FirstDayOfWeek => DayOfWeek.Sunday;

		public CalendarWeekRule CalendarWeekRule => CalendarWeekRule.FirstDay;

		public string AMDesignator => "AM";
		public string PMDesignator => "PM";
		public string DateSeparator => "/";
		public string TimeSeparator => ":";

		public string FullDateTimePattern => "dddd, dd MMMM yyyy HH:mm:ss";
		public string LongDatePattern => "dddd, dd MMMM yyyy";
		public string LongTimePattern => "HH:mm:ss";
		public string MonthDayPattern => "MMMM dd";
		public string RFC1123Pattern => "ddd, dd MMM yyyy HH':'mm':'ss 'GMT'";
		public string ShortDatePattern => "MM/dd/yyyy";
		public string ShortTimePattern => "HH:mm";
		public string SortableDateTimePattern => "yyyy'-'MM'-'dd'T'HH':'mm':'ss";
		public string UniversalSortableDateTimePattern => "yyyy'-'MM'-'dd HH':'mm':'ss'Z'";
		public string YearMonthPattern => "yyyy MMMM";

		// A new array every time, like in .NET: the caller may change what it gets.

		public string[] DayNames => new string[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

		public string[] AbbreviatedDayNames => new string[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

		public string[] ShortestDayNames => new string[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };

		/// <summary>The names of the months, and an empty one for the thirteenth month some calendars have.</summary>
		public string[] MonthNames => new string[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December", "" };

		public string[] AbbreviatedMonthNames => new string[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec", "" };

		/// <summary>The names of the months as they are written beside a day; the same as <see cref="MonthNames"/> here.</summary>
		public string[] MonthGenitiveNames => MonthNames;

		public string[] AbbreviatedMonthGenitiveNames => AbbreviatedMonthNames;

		public string GetDayName(DayOfWeek dayofweek)
		{
			if ((uint)dayofweek > (uint)DayOfWeek.Saturday) throw new ArgumentOutOfRangeException("dayofweek");
			return DayNames[(int)dayofweek];
		}

		public string GetAbbreviatedDayName(DayOfWeek dayofweek)
		{
			if ((uint)dayofweek > (uint)DayOfWeek.Saturday) throw new ArgumentOutOfRangeException("dayofweek");
			return AbbreviatedDayNames[(int)dayofweek];
		}

		public string GetShortestDayName(DayOfWeek dayOfWeek)
		{
			if ((uint)dayOfWeek > (uint)DayOfWeek.Saturday) throw new ArgumentOutOfRangeException("dayOfWeek");
			return ShortestDayNames[(int)dayOfWeek];
		}

		/// <summary>The name of a month, 1 to 13.</summary>
		public string GetMonthName(int month)
		{
			if (month < 1 || month > 13) throw new ArgumentOutOfRangeException("month");
			return MonthNames[month - 1];
		}

		public string GetAbbreviatedMonthName(int month)
		{
			if (month < 1 || month > 13) throw new ArgumentOutOfRangeException("month");
			return AbbreviatedMonthNames[month - 1];
		}

		/// <summary>The name of an era of the calendar: the Gregorian calendar has one.</summary>
		public string GetEraName(int era)
		{
			if (era != Calendar.CurrentEra && era != GregorianCalendar.ADEra) throw new ArgumentOutOfRangeException("era", "Era value was not valid.");
			return "A.D.";
		}

		public string GetAbbreviatedEraName(int era)
		{
			if (era != Calendar.CurrentEra && era != GregorianCalendar.ADEra) throw new ArgumentOutOfRangeException("era", "Era value was not valid.");
			return "AD";
		}

		/// <summary>The era of a name, or -1 when it is not the name of one.</summary>
		public int GetEra(string eraName)
		{
			if (eraName == null) throw new ArgumentNullException("eraName");
			if (eraName.Length == 0) return -1;

			if (string.Equals(eraName, "A.D.", StringComparison.OrdinalIgnoreCase) || string.Equals(eraName, "AD", StringComparison.OrdinalIgnoreCase)) return GregorianCalendar.ADEra;
			return -1;
		}

		/// <summary>Deviation from .NET: always null, because type objects do not exist at run time.</summary>
		public object? GetFormat(Type? formatType) => null;

		/// <summary>A copy that can be changed.</summary>
		public object Clone() => new DateTimeFormatInfo(false, (Calendar)Calendar.Clone());

		/// <summary>The format when it is read-only, otherwise a read-only copy of it.</summary>
		public static DateTimeFormatInfo ReadOnly(DateTimeFormatInfo dtfi)
		{
			if (dtfi == null) throw new ArgumentNullException("dtfi");
			return dtfi._isReadOnly ? dtfi : new DateTimeFormatInfo(true, dtfi._calendar);
		}
	}
}
