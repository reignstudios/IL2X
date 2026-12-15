using System.Diagnostics.CodeAnalysis;
using System.Text;
using IL2X;

namespace System
{
	/// <summary>The clock functions of the native runtime that DateTime needs (il2x_time).</summary>
	internal static class DateTimeNative
	{
		/// <summary>The wall clock in units of 100 nanoseconds since 1970-01-01 00:00:00 UTC.</summary>
		[NativeExtern(NativeTarget.C, "il2x_time_utc_now", Header = "il2x_time.h")]
		internal static extern long UtcNow();

		/// <summary>Local time minus UTC in seconds at a moment given in seconds since 1970-01-01 00:00:00 UTC.</summary>
		[NativeExtern(NativeTarget.C, "il2x_time_utc_offset", Header = "il2x_time.h")]
		internal static extern int UtcOffset(long unixSeconds);
	}

	/// <summary>
	/// A date and a time of day in the Gregorian calendar, counted in ticks of 100 nanoseconds since
	/// 0001-01-01 00:00:00, together with whether that is a local time or a time in UTC.
	///
	/// Deviations from .NET:
	/// - There are no cultures: text is always produced with the invariant culture (English names,
	///   "MM/dd/yyyy HH:mm:ss" by default) and format providers are ignored.
	/// - There is no database of time zones (see <see cref="TimeZoneInfo"/>). Local time is UTC plus the offset
	///   the C library reports for the moment in question (localtime and gmtime), which includes daylight saving
	///   time where the C library knows the rules. Where it cannot tell, for instance for dates before 1970 on
	///   Windows, local time is UTC.
	///   ToUniversalTime of a local time that exists twice or not at all, at a change of the offset, returns
	///   one of the candidates.
	/// - Parse and TryParse read ISO 8601 only ("2024-05-17", "2024-05-17T08:30:00.25+02:00"); any other form
	///   is read with ParseExact and its format.
	/// - There is no ToBinary, FromBinary and FromFileTime and their counterparts, and no calendar other than
	///   the Gregorian.
	/// </summary>
	public readonly partial struct DateTime : IEquatable<DateTime>, IComparable, IComparable<DateTime>, IFormattable, ISpanFormattable
	{
		private const long TicksPerMillisecond = 10000;
		private const long TicksPerSecond = 10000000;
		private const long TicksPerMinute = 600000000;
		private const long TicksPerHour = 36000000000;
		private const long TicksPerDay = 864000000000;

		private const int DaysPerYear = 365;
		private const int DaysPer4Years = 1461;
		private const int DaysPer100Years = 36524;
		private const int DaysPer400Years = 146097;
		private const int DaysTo10000 = 3652059;

		private const long MaxTicks = DaysTo10000 * TicksPerDay - 1;
		private const long UnixEpochTicks = 621355968000000000;

		private const ulong TicksMask = 0x3FFFFFFFFFFFFFFFUL;
		private const int KindShift = 62;

		private const string DayNames = "Sunday   Monday   Tuesday  WednesdayThursday Friday   Saturday ";
		private const string MonthNames = "January  February March    April    May      June     July     August   SeptemberOctober  November December ";

		public static readonly DateTime MinValue;
		public static readonly DateTime MaxValue = new DateTime(MaxTicks, DateTimeKind.Unspecified);
		public static readonly DateTime UnixEpoch = new DateTime(UnixEpochTicks, DateTimeKind.Utc);

		/// <summary>The ticks in the lower 62 bits and the kind in the upper two, like in .NET.</summary>
		private readonly ulong _dateData;

		public DateTime(long ticks)
		{
			if (ticks < 0 || ticks > MaxTicks) throw new ArgumentOutOfRangeException("ticks", "Ticks must be between DateTime.MinValue.Ticks and DateTime.MaxValue.Ticks.");
			_dateData = (ulong)ticks;
		}

		public DateTime(long ticks, DateTimeKind kind)
		{
			if (ticks < 0 || ticks > MaxTicks) throw new ArgumentOutOfRangeException("ticks", "Ticks must be between DateTime.MinValue.Ticks and DateTime.MaxValue.Ticks.");
			if (kind < DateTimeKind.Unspecified || kind > DateTimeKind.Local) throw new ArgumentException("Invalid DateTimeKind value.", "kind");
			_dateData = (ulong)ticks | ((ulong)(uint)kind << KindShift);
		}

		public DateTime(int year, int month, int day)
		{
			_dateData = (ulong)DateToTicks(year, month, day);
		}

		public DateTime(int year, int month, int day, int hour, int minute, int second)
		{
			_dateData = (ulong)(DateToTicks(year, month, day) + TimeToTicks(hour, minute, second));
		}

		public DateTime(int year, int month, int day, int hour, int minute, int second, DateTimeKind kind)
		{
			if (kind < DateTimeKind.Unspecified || kind > DateTimeKind.Local) throw new ArgumentException("Invalid DateTimeKind value.", "kind");
			_dateData = (ulong)(DateToTicks(year, month, day) + TimeToTicks(hour, minute, second)) | ((ulong)(uint)kind << KindShift);
		}

		public DateTime(int year, int month, int day, int hour, int minute, int second, int millisecond)
		{
			if (millisecond < 0 || millisecond >= 1000) throw new ArgumentOutOfRangeException("millisecond", "Valid values are between 0 and 999, inclusive.");
			_dateData = (ulong)(DateToTicks(year, month, day) + TimeToTicks(hour, minute, second) + millisecond * TicksPerMillisecond);
		}

		public DateTime(int year, int month, int day, int hour, int minute, int second, int millisecond, DateTimeKind kind)
		{
			if (millisecond < 0 || millisecond >= 1000) throw new ArgumentOutOfRangeException("millisecond", "Valid values are between 0 and 999, inclusive.");
			if (kind < DateTimeKind.Unspecified || kind > DateTimeKind.Local) throw new ArgumentException("Invalid DateTimeKind value.", "kind");
			_dateData = (ulong)(DateToTicks(year, month, day) + TimeToTicks(hour, minute, second) + millisecond * TicksPerMillisecond) | ((ulong)(uint)kind << KindShift);
		}

		private DateTime(ulong dateData)
		{
			_dateData = dateData;
		}

		// ---- the dates of OLE Automation: days since 30 December 1899, the time of day as the fraction ----

		private const long MillisecondsPerDay = 86400000;
		private const long OADateOffset = 693593 * TicksPerDay; // 30 December 1899
		private const long OADateMinTicks = (DaysPer100Years - DaysPerYear) * TicksPerDay; // 1 January 100

		public static DateTime FromOADate(double d)
		{
			// written this way, the check also refuses NaN
			if (!(d < 2958466.0) || !(d > -657435.0)) throw new ArgumentException("Not a legal OleAut date.");

			long milliseconds = (long)(d * MillisecondsPerDay + (d >= 0 ? 0.5 : -0.5));

			// before the first day the fraction still counts forward
			if (milliseconds < 0) milliseconds -= (milliseconds % MillisecondsPerDay) * 2;
			milliseconds += OADateOffset / TicksPerMillisecond;
			if (milliseconds < 0 || milliseconds >= DaysTo10000 * MillisecondsPerDay) throw new ArgumentException("OleAut date did not convert to a DateTime correctly.");
			return new DateTime(milliseconds * TicksPerMillisecond, DateTimeKind.Unspecified);
		}

		public double ToOADate()
		{
			long ticks = Ticks;
			if (ticks == 0) return 0.0;

			// like .NET: a time without a date is a time of the first day of OLE Automation
			if (ticks < TicksPerDay) ticks += OADateOffset;
			if (ticks < OADateMinTicks) throw new OverflowException("Not a legal OleAut date.");

			long milliseconds = (ticks - OADateOffset) / TicksPerMillisecond;
			if (milliseconds < 0)
			{
				long fraction = milliseconds % MillisecondsPerDay;
				if (fraction != 0) milliseconds -= (MillisecondsPerDay + fraction) * 2;
			}
			return (double)milliseconds / MillisecondsPerDay;
		}

		private ulong KindBits => _dateData & ~TicksMask;

		// ---- the clock ----

		/// <summary>The time of the system clock in UTC.</summary>
		public static DateTime UtcNow
		{
			get
			{
				long ticks = UnixEpochTicks + DateTimeNative.UtcNow();
				if (ticks < 0) ticks = 0;
				if (ticks > MaxTicks) ticks = MaxTicks;
				return new DateTime((ulong)ticks | ((ulong)DateTimeKind.Utc << KindShift));
			}
		}

		/// <summary>The time of the system clock as local time, see the type for what local time is.</summary>
		public static DateTime Now => UtcNow.ToLocalTime();

		/// <summary>The local date of today, at midnight.</summary>
		public static DateTime Today => Now.Date;

		/// <summary>Local time minus UTC, in ticks, at a moment given in ticks of UTC.</summary>
		internal static long UtcOffsetTicks(long utcTicks)
		{
			long difference = utcTicks - UnixEpochTicks;
			long seconds = difference / TicksPerSecond;
			if (difference % TicksPerSecond < 0) --seconds;
			return DateTimeNative.UtcOffset(seconds) * TicksPerSecond;
		}

		/// <summary>This time as local time. A time that is not told to be local is taken as UTC, like in .NET.</summary>
		/// <summary>
		/// Reads ISO 8601. A time with "Z" or an offset becomes that moment in local time; one without is taken
		/// as written, of unspecified kind.
		/// </summary>
		public static bool TryParse(ReadOnlySpan<char> s, out DateTime result)
		{
			result = default;
			if (!Iso8601.TryParse(s.Trim(), out long ticks, out int zone, out int offsetMinutes)) return false;

			if (zone == Iso8601.ZoneNone)
			{
				result = new DateTime(ticks, DateTimeKind.Unspecified);
				return true;
			}

			long utc = ticks - offsetMinutes * TicksPerMinute;
			if (utc < 0 || utc > MaxTicks) return false;
			result = new DateTime(utc, DateTimeKind.Utc).ToLocalTime();
			return true;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out DateTime result)
		{
			if (s == null)
			{
				result = default;
				return false;
			}
			return TryParse(s.AsSpan(), out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out DateTime result) => TryParse(s, out result);

		public static DateTime Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (!TryParse(s.AsSpan(), out DateTime result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateTime.");
			return result;
		}

		public static DateTime Parse(string s, IFormatProvider? provider) => Parse(s);

		public DateTime ToLocalTime()
		{
			if (Kind == DateTimeKind.Local) return this;

			long ticks = Ticks;
			ticks += UtcOffsetTicks(ticks);
			if (ticks < 0) ticks = 0;
			if (ticks > MaxTicks) ticks = MaxTicks;
			return new DateTime((ulong)ticks | ((ulong)DateTimeKind.Local << KindShift));
		}

		/// <summary>This time in UTC. A time that is not told to be in UTC is taken as local time, like in .NET.</summary>
		public DateTime ToUniversalTime()
		{
			if (Kind == DateTimeKind.Utc) return this;

			// the offset depends on the moment in UTC, which is not known yet: guess with the local time and correct once
			long local = Ticks;
			long ticks = local - UtcOffsetTicks(local);
			ticks = local - UtcOffsetTicks(ticks);
			if (ticks < 0) ticks = 0;
			if (ticks > MaxTicks) ticks = MaxTicks;
			return new DateTime((ulong)ticks | ((ulong)DateTimeKind.Utc << KindShift));
		}

		/// <summary>Whether this time is in the daylight saving time of the local zone; a time in UTC never is.</summary>
		public bool IsDaylightSavingTime() => Kind != DateTimeKind.Utc && TimeZoneInfo.Local.IsDaylightSavingTime(this);

		public static DateTime SpecifyKind(DateTime value, DateTimeKind kind)
		{
			if (kind < DateTimeKind.Unspecified || kind > DateTimeKind.Local) throw new ArgumentException("Invalid DateTimeKind value.", "kind");
			return new DateTime((value._dateData & TicksMask) | ((ulong)(uint)kind << KindShift));
		}

		// ---- parts ----

		public long Ticks => (long)(_dateData & TicksMask);
		public DateTimeKind Kind => (DateTimeKind)(int)(_dateData >> KindShift);

		/// <summary>The date at midnight, of the same kind.</summary>
		public DateTime Date
		{
			get
			{
				long ticks = Ticks;
				return new DateTime((ulong)(ticks - ticks % TicksPerDay) | KindBits);
			}
		}

		public TimeSpan TimeOfDay => new TimeSpan(Ticks % TicksPerDay);

		public int Year
		{
			get
			{
				GetDate(out int year, out int month, out int day, out int dayOfYear);
				return year;
			}
		}

		public int Month
		{
			get
			{
				GetDate(out int year, out int month, out int day, out int dayOfYear);
				return month;
			}
		}

		public int Day
		{
			get
			{
				GetDate(out int year, out int month, out int day, out int dayOfYear);
				return day;
			}
		}

		public int DayOfYear
		{
			get
			{
				GetDate(out int year, out int month, out int day, out int dayOfYear);
				return dayOfYear;
			}
		}

		public DayOfWeek DayOfWeek => (DayOfWeek)(int)((Ticks / TicksPerDay + 1) % 7);
		public int Hour => (int)(Ticks / TicksPerHour % 24);
		public int Minute => (int)(Ticks / TicksPerMinute % 60);
		public int Second => (int)(Ticks / TicksPerSecond % 60);
		public int Millisecond => (int)(Ticks / TicksPerMillisecond % 1000);
		public int Microsecond => (int)(Ticks / 10 % 1000);
		public int Nanosecond => (int)(Ticks % 10) * 100;

		public static bool IsLeapYear(int year)
		{
			if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException("year", "Year must be between 1 and 9999.");
			return IsLeap(year);
		}

		public static int DaysInMonth(int year, int month)
		{
			if (month < 1 || month > 12) throw new ArgumentOutOfRangeException("month", "Month must be between one and twelve.");
			if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException("year", "Year must be between 1 and 9999.");
			return DaysOfMonth(year, month);
		}

		private static bool IsLeap(int year) => (year & 3) == 0 && (year % 100 != 0 || year % 400 == 0);

		private static int DaysOfMonth(int year, int month)
		{
			if (month == 2) return IsLeap(year) ? 29 : 28;
			return month == 4 || month == 6 || month == 9 || month == 11 ? 30 : 31;
		}

		/// <summary>Number of days of the year that lie before a month (1 to 13).</summary>
		private static int DaysBeforeMonth(int month, bool leapYear)
		{
			// the formula counts 30 days for February
			int days = (month * 367 - 362) / 12;
			if (month > 2) days -= leapYear ? 1 : 2;
			return days;
		}

		private static long DateToTicks(int year, int month, int day)
		{
			if (year < 1 || year > 9999 || month < 1 || month > 12 || day < 1 || day > DaysOfMonth(year, month))
			{
				throw new ArgumentOutOfRangeException(null, "Year, Month, and Day parameters describe an un-representable DateTime.");
			}

			int previous = year - 1;
			int days = previous * 365 + previous / 4 - previous / 100 + previous / 400 + DaysBeforeMonth(month, IsLeap(year)) + day - 1;
			return days * TicksPerDay;
		}

		private static long TimeToTicks(int hour, int minute, int second)
		{
			if (hour < 0 || hour >= 24 || minute < 0 || minute >= 60 || second < 0 || second >= 60)
			{
				throw new ArgumentOutOfRangeException(null, "Hour, Minute, and Second parameters describe an un-representable DateTime.");
			}
			return hour * TicksPerHour + minute * TicksPerMinute + second * TicksPerSecond;
		}

		private void GetDate(out int year, out int month, out int day, out int dayOfYear)
		{
			// days since 0001-01-01, split into periods of 400, 100, 4 and 1 years
			int days = (int)(Ticks / TicksPerDay);
			int periods400 = days / DaysPer400Years;
			days -= periods400 * DaysPer400Years;

			// the last day of a period of 400 years belongs to its fourth century, and likewise below
			int periods100 = days / DaysPer100Years;
			if (periods100 == 4) periods100 = 3;
			days -= periods100 * DaysPer100Years;

			int periods4 = days / DaysPer4Years;
			days -= periods4 * DaysPer4Years;

			int years = days / DaysPerYear;
			if (years == 4) years = 3;
			days -= years * DaysPerYear;

			year = periods400 * 400 + periods100 * 100 + periods4 * 4 + years + 1;
			dayOfYear = days + 1;

			bool leapYear = years == 3 && (periods4 != 24 || periods100 == 3);
			month = (days >> 5) + 1;
			while (days >= DaysBeforeMonth(month + 1, leapYear)) ++month;
			day = days - DaysBeforeMonth(month, leapYear) + 1;
		}

		// ---- arithmetic ----

		public DateTime AddTicks(long value)
		{
			long ticks = Ticks;
			if (value > MaxTicks - ticks || value < -ticks) throw new ArgumentOutOfRangeException("value", "The added or subtracted value results in an un-representable DateTime.");
			return new DateTime((ulong)(ticks + value) | KindBits);
		}

		public DateTime Add(TimeSpan value) => AddTicks(value.Ticks);
		public DateTime AddDays(double value) => AddUnits(value, TicksPerDay);
		public DateTime AddHours(double value) => AddUnits(value, TicksPerHour);
		public DateTime AddMinutes(double value) => AddUnits(value, TicksPerMinute);
		public DateTime AddSeconds(double value) => AddUnits(value, TicksPerSecond);
		public DateTime AddMilliseconds(double value) => AddUnits(value, TicksPerMillisecond);
		public DateTime AddMicroseconds(double value) => AddUnits(value, 10);

		private DateTime AddUnits(double value, long ticksPerUnit)
		{
			// the whole units and the fraction are converted separately, which keeps whole units exact
			if (!(Math.Abs(value) <= (double)(MaxTicks / ticksPerUnit))) throw new ArgumentOutOfRangeException("value", "Value to add was out of range.");

			double whole = Math.Truncate(value);
			double fraction = value - whole;
			long ticks = (long)whole * ticksPerUnit;
			ticks += (long)(fraction * ticksPerUnit);
			return AddTicks(ticks);
		}

		/// <summary>The same day some months later or earlier, or the last day of that month when it has fewer days.</summary>
		public DateTime AddMonths(int months)
		{
			if (months < -120000 || months > 120000) throw new ArgumentOutOfRangeException("months", "Months value must be between +/-120000.");

			GetDate(out int year, out int month, out int day, out int dayOfYear);
			int total = month - 1 + months;
			int years = total >= 0 ? total / 12 : -((11 - total) / 12);
			year += years;
			month = total - years * 12 + 1;
			if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException("months", "The added or subtracted value results in an un-representable DateTime.");

			int days = DaysOfMonth(year, month);
			if (day > days) day = days;
			return new DateTime((ulong)(DateToTicks(year, month, day) + Ticks % TicksPerDay) | KindBits);
		}

		public DateTime AddYears(int value)
		{
			if (value < -10000 || value > 10000) throw new ArgumentOutOfRangeException("years", "Years value must be between +/-10000.");

			GetDate(out int year, out int month, out int day, out int dayOfYear);
			year += value;
			if (year < 1 || year > 9999) throw new ArgumentOutOfRangeException("years", "The added or subtracted value results in an un-representable DateTime.");

			int days = DaysOfMonth(year, month);
			if (day > days) day = days;
			return new DateTime((ulong)(DateToTicks(year, month, day) + Ticks % TicksPerDay) | KindBits);
		}

		public TimeSpan Subtract(DateTime value) => new TimeSpan(Ticks - value.Ticks);
		public DateTime Subtract(TimeSpan value) => AddTicks(-value.Ticks);

		public static DateTime operator +(DateTime d, TimeSpan t) => d.AddTicks(t.Ticks);
		public static DateTime operator -(DateTime d, TimeSpan t) => d.AddTicks(-t.Ticks);
		public static TimeSpan operator -(DateTime d1, DateTime d2) => new TimeSpan(d1.Ticks - d2.Ticks);

		// ---- equality and order: by the ticks alone, whatever the kind ----

		public static bool operator ==(DateTime d1, DateTime d2) => d1.Ticks == d2.Ticks;
		public static bool operator !=(DateTime d1, DateTime d2) => d1.Ticks != d2.Ticks;
		public static bool operator <(DateTime t1, DateTime t2) => t1.Ticks < t2.Ticks;
		public static bool operator <=(DateTime t1, DateTime t2) => t1.Ticks <= t2.Ticks;
		public static bool operator >(DateTime t1, DateTime t2) => t1.Ticks > t2.Ticks;
		public static bool operator >=(DateTime t1, DateTime t2) => t1.Ticks >= t2.Ticks;

		public static int Compare(DateTime t1, DateTime t2)
		{
			long ticks1 = t1.Ticks;
			long ticks2 = t2.Ticks;
			return ticks1 > ticks2 ? 1 : (ticks1 < ticks2 ? -1 : 0);
		}

		public int CompareTo(DateTime value) => Compare(this, value);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is DateTime other) return Compare(this, other);
			throw new ArgumentException("Object must be of type DateTime.");
		}

		public bool Equals(DateTime value) => Ticks == value.Ticks;
		public static bool Equals(DateTime t1, DateTime t2) => t1.Ticks == t2.Ticks;
		public override bool Equals([NotNullWhen(true)] object? value) => value is DateTime other && Ticks == other.Ticks;

		public override int GetHashCode()
		{
			long ticks = Ticks;
			return (int)ticks ^ (int)(ticks >> 32);
		}

		// ---- text ----

		/// <summary>"MM/dd/yyyy HH:mm:ss", the general format of the invariant culture.</summary>
		public override string ToString() => ToString(null, null);

		public string ToString(IFormatProvider? provider) => ToString(null, provider);
		public string ToString(string? format) => ToString(format, null);

		/// <summary>"MM/dd/yyyy"</summary>
		public string ToShortDateString() => ToString("d", null);

		/// <summary>"dddd, dd MMMM yyyy"</summary>
		public string ToLongDateString() => ToString("D", null);

		/// <summary>"HH:mm"</summary>
		public string ToShortTimeString() => ToString("t", null);

		/// <summary>"HH:mm:ss"</summary>
		public string ToLongTimeString() => ToString("T", null);

		/// <summary>
		/// Formats with a standard format (one of the letters d, D, f, F, g, G, m, M, o, O, r, R, s, t, T, u, U,
		/// y and Y) or with a custom one made of the specifiers of .NET: d, dd, ddd, dddd, f to fffffff, F to
		/// FFFFFFF, g, h, hh, H, HH, K, m, mm, M, MM, MMM, MMMM, s, ss, t, tt, y, yy, yyy, yyyy, yyyyy, z, zz,
		/// zzz, ':', '/', text in quotes, and '\' and '%' in front of a character. The provider is ignored.
		/// </summary>
		public string ToString(string? format, IFormatProvider? provider)
		{
			DateTime value = this;
			if (string.IsNullOrEmpty(format)) format = "G";

			if (format.Length == 1)
			{
				switch (format[0])
				{
					case 'd': format = "MM/dd/yyyy"; break;
					case 'D': format = "dddd, dd MMMM yyyy"; break;
					case 'f': format = "dddd, dd MMMM yyyy HH:mm"; break;
					case 'F': format = "dddd, dd MMMM yyyy HH:mm:ss"; break;
					case 'g': format = "MM/dd/yyyy HH:mm"; break;
					case 'G': format = "MM/dd/yyyy HH:mm:ss"; break;
					case 'm':
					case 'M': format = "MMMM dd"; break;
					case 'o':
					case 'O': format = "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffffK"; break;
					case 'r':
					case 'R': format = "ddd, dd MMM yyyy HH':'mm':'ss 'GMT'"; break;
					case 's': format = "yyyy'-'MM'-'dd'T'HH':'mm':'ss"; break;
					case 't': format = "HH:mm"; break;
					case 'T': format = "HH:mm:ss"; break;
					case 'u': format = "yyyy'-'MM'-'dd HH':'mm':'ss'Z'"; break;
					case 'U':
						value = ToUniversalTime();
						format = "dddd, dd MMMM yyyy HH:mm:ss";
						break;
					case 'y':
					case 'Y': format = "yyyy MMMM"; break;
					default: throw new FormatException("Input string was not in a correct format.");
				}
			}

			StringBuilder builder = new StringBuilder(format.Length + 16);
			value.AppendCustom(builder, format);
			return builder.ToString();
		}

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format), provider), destination, out charsWritten);
		}

		private static void AppendDigits(StringBuilder builder, int value, int minimumDigits)
		{
			int digits = 1;
			for (int rest = value; rest >= 10; rest /= 10) ++digits;
			for (int i = digits; i < minimumDigits; ++i) builder.Append('0');
			builder.Append(value);
		}

		/// <summary>Appends one of the names of a table with entries of nine characters, or its first three characters.</summary>
		private static void AppendName(StringBuilder builder, string names, int index, bool abbreviated)
		{
			int start = index * 9;
			int length = 9;
			if (abbreviated) length = 3;
			else
			{
				while (names[start + length - 1] == ' ') --length;
			}
			builder.Append(names, start, length);
		}

		/// <summary>Appends the difference to UTC as +h, +hh or +hh:mm; zero for a time in UTC.</summary>
		private void AppendOffset(StringBuilder builder, int tokenLength)
		{
			long offset = 0;
			if (Kind != DateTimeKind.Utc)
			{
				offset = ToUniversalTime().Ticks;
				offset = Ticks - offset;
			}

			if (offset < 0)
			{
				builder.Append('-');
				offset = -offset;
			}
			else
			{
				builder.Append('+');
			}

			int minutes = (int)(offset / TicksPerMinute);
			AppendDigits(builder, minutes / 60, tokenLength == 1 ? 1 : 2);
			if (tokenLength >= 3)
			{
				builder.Append(':');
				AppendDigits(builder, minutes % 60, 2);
			}
		}

		private void AppendCustom(StringBuilder builder, string format)
		{
			GetDate(out int year, out int month, out int day, out int dayOfYear);
			long ticks = Ticks;
			int hour = (int)(ticks / TicksPerHour % 24);

			int position = 0;
			while (position < format.Length)
			{
				char c = format[position];
				int tokenLength = 1;
				while (position + tokenLength < format.Length && format[position + tokenLength] == c) ++tokenLength;

				switch (c)
				{
					case 'd':
						if (tokenLength <= 2) AppendDigits(builder, day, tokenLength);
						else AppendName(builder, DayNames, (int)DayOfWeek, tokenLength == 3);
						break;

					case 'M':
						if (tokenLength <= 2) AppendDigits(builder, month, tokenLength);
						else AppendName(builder, MonthNames, month - 1, tokenLength == 3);
						break;

					case 'y':
						if (tokenLength <= 2) AppendDigits(builder, year % 100, tokenLength);
						else AppendDigits(builder, year, tokenLength);
						break;

					case 'g':
						builder.Append("A.D.");
						break;

					case 'h':
					{
						int hour12 = hour % 12;
						if (hour12 == 0) hour12 = 12;
						AppendDigits(builder, hour12, tokenLength >= 2 ? 2 : 1);
						break;
					}

					case 'H':
						AppendDigits(builder, hour, tokenLength >= 2 ? 2 : 1);
						break;

					case 'm':
						AppendDigits(builder, (int)(ticks / TicksPerMinute % 60), tokenLength >= 2 ? 2 : 1);
						break;

					case 's':
						AppendDigits(builder, (int)(ticks / TicksPerSecond % 60), tokenLength >= 2 ? 2 : 1);
						break;

					case 'f':
					case 'F':
					{
						if (tokenLength > 7) throw new FormatException("Input string was not in a correct format.");

						int fraction = (int)(ticks % TicksPerSecond);
						for (int i = tokenLength; i < 7; ++i) fraction /= 10;

						if (c == 'f')
						{
							AppendDigits(builder, fraction, tokenLength);
						}
						else
						{
							// without the zeros at the end, and without the decimal point when nothing is left
							int digits = tokenLength;
							while (digits > 0 && fraction % 10 == 0)
							{
								fraction /= 10;
								--digits;
							}

							if (digits > 0) AppendDigits(builder, fraction, digits);
							else if (builder.Length > 0 && builder[builder.Length - 1] == '.') builder.Length = builder.Length - 1;
						}
						break;
					}

					case 't':
						builder.Append(hour < 12 ? 'A' : 'P');
						if (tokenLength >= 2) builder.Append('M');
						break;

					case 'z':
						AppendOffset(builder, tokenLength);
						break;

					case 'K':
						// one K each, unlike the other specifiers
						tokenLength = 1;
						if (Kind == DateTimeKind.Utc) builder.Append('Z');
						else if (Kind == DateTimeKind.Local) AppendOffset(builder, 3);
						break;

					case ':':
					case '/':
						tokenLength = 1;
						builder.Append(c);
						break;

					case '\'':
					case '"':
					{
						// text up to the same quote; a backslash keeps the character after it
						int index = position + 1;
						bool closed = false;
						while (index < format.Length)
						{
							char quoted = format[index++];
							if (quoted == c)
							{
								closed = true;
								break;
							}

							if (quoted == '\\')
							{
								if (index >= format.Length) throw new FormatException("Input string was not in a correct format.");
								quoted = format[index++];
							}
							builder.Append(quoted);
						}

						if (!closed) throw new FormatException("Input string was not in a correct format.");
						tokenLength = index - position;
						break;
					}

					case '%':
						// the next character is a custom specifier, even when it is the only one
						if (position + 1 >= format.Length || format[position + 1] == '%') throw new FormatException("Input string was not in a correct format.");
						AppendCustom(builder, format.Substring(position + 1, 1));
						tokenLength = 2;
						break;

					case '\\':
						if (position + 1 >= format.Length) throw new FormatException("Input string was not in a correct format.");
						builder.Append(format[position + 1]);
						tokenLength = 2;
						break;

					default:
						tokenLength = 1;
						builder.Append(c);
						break;
				}

				position += tokenLength;
			}
		}
	}
}
