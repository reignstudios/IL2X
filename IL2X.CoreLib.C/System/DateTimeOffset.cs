using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace System
{
	/// <summary>
	/// Dates and times as ISO 8601 writes them ("2024-05-17T08:30:00.25+02:00"): what JSON and
	/// <see cref="DateTimeOffset"/> read and write.
	/// </summary>
	internal static class Iso8601
	{
		internal const int ZoneNone = 0;
		internal const int ZoneUtc = 1;
		internal const int ZoneOffset = 2;

		private const long TicksPerSecond = 10000000;
		private const long TicksPerMinute = 600000000;

		private static bool Digits(ReadOnlySpan<char> text, int start, int count, out int value)
		{
			value = 0;
			if (start + count > text.Length) return false;
			for (int i = 0; i != count; ++i)
			{
				int digit = text[start + i] - '0';
				if (digit < 0 || digit > 9) return false;
				value = value * 10 + digit;
			}
			return true;
		}

		/// <summary>
		/// Reads "YYYY-MM-DD" or "YYYY-MM-DDThh:mm[:ss[.fraction]]" with an optional "Z", "+hh:mm", "+hhmm" or
		/// "+hh" at the end: the forms System.Text.Json accepts. The ticks are the ones of the date and time as
		/// written; the zone says what follows them.
		/// </summary>
		internal static bool TryParse(ReadOnlySpan<char> text, out long ticks, out int zone, out int offsetMinutes)
		{
			ticks = 0;
			zone = ZoneNone;
			offsetMinutes = 0;

			if (text.Length < 10 || text[4] != '-' || text[7] != '-') return false;
			if (!Digits(text, 0, 4, out int year) || !Digits(text, 5, 2, out int month) || !Digits(text, 8, 2, out int day)) return false;
			if (year < 1 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month)) return false;

			int hour = 0;
			int minute = 0;
			int second = 0;
			long fraction = 0;
			int position = 10;

			if (text.Length != 10)
			{
				if (text[10] != 'T' || text.Length < 16 || text[13] != ':') return false;
				if (!Digits(text, 11, 2, out hour) || !Digits(text, 14, 2, out minute) || hour > 23 || minute > 59) return false;
				position = 16;

				if (position < text.Length && text[position] == ':')
				{
					if (!Digits(text, position + 1, 2, out second) || second > 59) return false;
					position += 3;

					if (position < text.Length && text[position] == '.')
					{
						++position;
						int digits = 0;
						long scale = TicksPerSecond / 10;
						while (position < text.Length && text[position] >= '0' && text[position] <= '9')
						{
							// digits beyond the seventh are finer than a tick
							if (digits < 7)
							{
								fraction += (text[position] - '0') * scale;
								scale /= 10;
							}
							++digits;
							++position;
						}
						if (digits == 0 || digits > 16) return false;
					}
				}

				if (position < text.Length)
				{
					char sign = text[position];
					if (sign == 'Z')
					{
						zone = ZoneUtc;
						++position;
					}
					else if (sign == '+' || sign == '-')
					{
						if (!Digits(text, position + 1, 2, out int offsetHours)) return false;
						position += 3;

						int offsetRest = 0;
						if (position < text.Length)
						{
							if (text[position] == ':') ++position;
							if (!Digits(text, position, 2, out offsetRest)) return false;
							position += 2;
						}
						if (offsetHours > 14 || offsetRest > 59 || (offsetHours == 14 && offsetRest != 0)) return false;

						zone = ZoneOffset;
						offsetMinutes = offsetHours * 60 + offsetRest;
						if (sign == '-') offsetMinutes = -offsetMinutes;
					}
					if (position != text.Length) return false;
				}
			}

			ticks = new DateTime(year, month, day, hour, minute, second).Ticks + fraction;
			return true;
		}

		private static void TwoDigits(StringBuilder text, int value) => text.Append((char)('0' + value / 10)).Append((char)('0' + value % 10));

		/// <summary>
		/// "YYYY-MM-DDThh:mm:ss", the fraction of the second when there is one (all seven digits, or without the
		/// zeros at its end), and "Z" or the offset.
		/// </summary>
		internal static string Format(long ticks, int zone, int offsetMinutes, bool wholeFraction)
		{
			var clock = new DateTime(ticks);
			var text = new StringBuilder(33);

			int year = clock.Year;
			text.Append((char)('0' + year / 1000)).Append((char)('0' + year / 100 % 10)).Append((char)('0' + year / 10 % 10)).Append((char)('0' + year % 10)).Append('-');
			TwoDigits(text, clock.Month);
			text.Append('-');
			TwoDigits(text, clock.Day);
			text.Append('T');
			TwoDigits(text, clock.Hour);
			text.Append(':');
			TwoDigits(text, clock.Minute);
			text.Append(':');
			TwoDigits(text, clock.Second);

			int fraction = (int)(ticks % TicksPerSecond);
			if (fraction != 0 || wholeFraction)
			{
				text.Append('.');
				int digits = 7;
				if (!wholeFraction)
				{
					while (fraction % 10 == 0)
					{
						fraction /= 10;
						--digits;
					}
				}

				int divisor = 1;
				for (int i = 1; i < digits; ++i) divisor *= 10;
				for (; divisor != 0; divisor /= 10) text.Append((char)('0' + fraction / divisor % 10));
			}

			if (zone == ZoneUtc) text.Append('Z');
			else if (zone == ZoneOffset) AppendOffset(text, offsetMinutes, true);
			return text.ToString();
		}

		/// <summary>"+hh:mm" or "+hhmm".</summary>
		internal static void AppendOffset(StringBuilder text, int offsetMinutes, bool colon)
		{
			text.Append(offsetMinutes < 0 ? '-' : '+');
			if (offsetMinutes < 0) offsetMinutes = -offsetMinutes;
			TwoDigits(text, offsetMinutes / 60);
			if (colon) text.Append(':');
			TwoDigits(text, offsetMinutes % 60);
		}

		/// <summary>The offset of local time at a moment that is given as a local date and time, in minutes.</summary>
		internal static int LocalOffsetMinutes(DateTime local)
		{
			if (local.Kind == DateTimeKind.Utc) return 0;
			return (int)((local.Ticks - DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime().Ticks) / TicksPerMinute);
		}
	}

	/// <summary>
	/// A moment in time as a date, a time of day and the offset of that clock from UTC.
	///
	/// Deviations from .NET:
	/// - Like DateTime, there are no cultures and no database of time zones: local time is what the C library says.
	/// - Parse and TryParse read ISO 8601 only (see <see cref="Iso8601"/>), the form JSON and HTTP APIs use;
	///   a date and time without an offset is taken as local time, like in .NET.
	/// </summary>
	public readonly partial struct DateTimeOffset : IEquatable<DateTimeOffset>, IComparable, IComparable<DateTimeOffset>, IFormattable, ISpanFormattable
	{
		private const long TicksPerMillisecond = 10000;
		private const long TicksPerSecond = 10000000;
		private const long TicksPerMinute = 600000000;
		private const long UnixEpochTicks = 621355968000000000;
		private const int MaxOffsetMinutes = 14 * 60;

		public static readonly DateTimeOffset MinValue = new DateTimeOffset(0L, TimeSpan.Zero);
		public static readonly DateTimeOffset MaxValue = new DateTimeOffset(DateTime.MaxValue.Ticks, TimeSpan.Zero);
		public static readonly DateTimeOffset UnixEpoch = new DateTimeOffset(UnixEpochTicks, TimeSpan.Zero);

		/// <summary>The moment in UTC.</summary>
		private readonly long _utcTicks;
		private readonly int _offsetMinutes;

		private DateTimeOffset(long utcTicks, int offsetMinutes, bool validated)
		{
			_utcTicks = utcTicks;
			_offsetMinutes = offsetMinutes;
		}

		private static int ValidateOffset(TimeSpan offset)
		{
			long ticks = offset.Ticks;
			if (ticks % TicksPerMinute != 0) throw new ArgumentException("Offset must be specified in whole minutes.", "offset");
			long minutes = ticks / TicksPerMinute;
			if (minutes < -MaxOffsetMinutes || minutes > MaxOffsetMinutes) throw new ArgumentOutOfRangeException("offset", "Offset must be within plus or minus 14 hours.");
			return (int)minutes;
		}

		private static long ValidateUtc(long clockTicks, int offsetMinutes)
		{
			long utc = clockTicks - offsetMinutes * TicksPerMinute;
			if (utc < 0 || utc > DateTime.MaxValue.Ticks) throw new ArgumentOutOfRangeException("offset", "The UTC time represented when the offset is applied must be between year 0 and 10,000.");
			return utc;
		}

		/// <summary>The date and time of a clock with the given offset from UTC.</summary>
		public DateTimeOffset(long ticks, TimeSpan offset)
		{
			_offsetMinutes = ValidateOffset(offset);
			if (ticks < 0 || ticks > DateTime.MaxValue.Ticks) throw new ArgumentOutOfRangeException("ticks", "Ticks must be between DateTime.MinValue.Ticks and DateTime.MaxValue.Ticks.");
			_utcTicks = ValidateUtc(ticks, _offsetMinutes);
		}

		/// <summary>A time in UTC keeps the offset zero; any other time is taken as local time, with the offset of that moment.</summary>
		public DateTimeOffset(DateTime dateTime)
		{
			_offsetMinutes = Iso8601.LocalOffsetMinutes(dateTime);
			_utcTicks = ValidateUtc(dateTime.Ticks, _offsetMinutes);
		}

		public DateTimeOffset(DateTime dateTime, TimeSpan offset)
		{
			_offsetMinutes = ValidateOffset(offset);
			if (dateTime.Kind == DateTimeKind.Utc && _offsetMinutes != 0) throw new ArgumentException("The UTC Offset for Utc DateTime instances must be 0.", "offset");
			if (dateTime.Kind == DateTimeKind.Local && _offsetMinutes != Iso8601.LocalOffsetMinutes(dateTime))
			{
				throw new ArgumentException("The UTC Offset of the local dateTime parameter does not match the offset argument.", "offset");
			}
			_utcTicks = ValidateUtc(dateTime.Ticks, _offsetMinutes);
		}

		public DateTimeOffset(int year, int month, int day, int hour, int minute, int second, TimeSpan offset)
		{
			_offsetMinutes = ValidateOffset(offset);
			_utcTicks = ValidateUtc(new DateTime(year, month, day, hour, minute, second).Ticks, _offsetMinutes);
		}

		public DateTimeOffset(int year, int month, int day, int hour, int minute, int second, int millisecond, TimeSpan offset)
		{
			_offsetMinutes = ValidateOffset(offset);
			_utcTicks = ValidateUtc(new DateTime(year, month, day, hour, minute, second, millisecond).Ticks, _offsetMinutes);
		}

		// ---- the clock ----

		public static DateTimeOffset UtcNow => new DateTimeOffset(DateTime.UtcNow.Ticks, 0, true);

		public static DateTimeOffset Now
		{
			get
			{
				DateTime utc = DateTime.UtcNow;
				DateTime local = utc.ToLocalTime();
				return new DateTimeOffset(utc.Ticks, (int)((local.Ticks - utc.Ticks) / TicksPerMinute), true);
			}
		}

		// ---- parts ----

		private long ClockTicks => _utcTicks + _offsetMinutes * TicksPerMinute;

		/// <summary>The date and time of the clock; its kind is unspecified.</summary>
		public DateTime DateTime => new DateTime(ClockTicks, DateTimeKind.Unspecified);

		public DateTime UtcDateTime => new DateTime(_utcTicks, DateTimeKind.Utc);
		public DateTime LocalDateTime => UtcDateTime.ToLocalTime();
		public TimeSpan Offset => new TimeSpan(_offsetMinutes * TicksPerMinute);
		public long Ticks => ClockTicks;
		public long UtcTicks => _utcTicks;
		public DateTime Date => DateTime.Date;
		public TimeSpan TimeOfDay => DateTime.TimeOfDay;
		public int Year => DateTime.Year;
		public int Month => DateTime.Month;
		public int Day => DateTime.Day;
		public int Hour => DateTime.Hour;
		public int Minute => DateTime.Minute;
		public int Second => DateTime.Second;
		public int Millisecond => DateTime.Millisecond;
		public int Microsecond => DateTime.Microsecond;
		public int Nanosecond => DateTime.Nanosecond;
		public DayOfWeek DayOfWeek => DateTime.DayOfWeek;
		public int DayOfYear => DateTime.DayOfYear;

		// ---- arithmetic ----

		private DateTimeOffset WithClock(DateTime clock) => new DateTimeOffset(ValidateUtc(clock.Ticks, _offsetMinutes), _offsetMinutes, true);

		public DateTimeOffset Add(TimeSpan timeSpan) => WithClock(DateTime.Add(timeSpan));
		public DateTimeOffset AddTicks(long ticks) => WithClock(DateTime.AddTicks(ticks));
		public DateTimeOffset AddMilliseconds(double milliseconds) => WithClock(DateTime.AddMilliseconds(milliseconds));
		public DateTimeOffset AddSeconds(double seconds) => WithClock(DateTime.AddSeconds(seconds));
		public DateTimeOffset AddMinutes(double minutes) => WithClock(DateTime.AddMinutes(minutes));
		public DateTimeOffset AddHours(double hours) => WithClock(DateTime.AddHours(hours));
		public DateTimeOffset AddDays(double days) => WithClock(DateTime.AddDays(days));
		public DateTimeOffset AddMonths(int months) => WithClock(DateTime.AddMonths(months));
		public DateTimeOffset AddYears(int years) => WithClock(DateTime.AddYears(years));
		public DateTimeOffset Subtract(TimeSpan value) => WithClock(DateTime.Subtract(value));
		public TimeSpan Subtract(DateTimeOffset value) => new TimeSpan(_utcTicks - value._utcTicks);

		public static DateTimeOffset operator +(DateTimeOffset dateTimeOffset, TimeSpan timeSpan) => dateTimeOffset.Add(timeSpan);
		public static DateTimeOffset operator -(DateTimeOffset dateTimeOffset, TimeSpan timeSpan) => dateTimeOffset.Subtract(timeSpan);
		public static TimeSpan operator -(DateTimeOffset left, DateTimeOffset right) => new TimeSpan(left._utcTicks - right._utcTicks);

		/// <summary>The same moment on a clock with another offset.</summary>
		public DateTimeOffset ToOffset(TimeSpan offset)
		{
			int minutes = ValidateOffset(offset);
			long clock = _utcTicks + minutes * TicksPerMinute;
			if (clock < 0 || clock > DateTime.MaxValue.Ticks) throw new ArgumentOutOfRangeException("offset", "The UTC time represented when the offset is applied must be between year 0 and 10,000.");
			return new DateTimeOffset(_utcTicks, minutes, true);
		}

		public DateTimeOffset ToUniversalTime() => new DateTimeOffset(_utcTicks, 0, true);

		public DateTimeOffset ToLocalTime()
		{
			DateTime local = UtcDateTime.ToLocalTime();
			return new DateTimeOffset(_utcTicks, (int)((local.Ticks - _utcTicks) / TicksPerMinute), true);
		}

		// ---- Unix time ----

		/// <summary>The seconds since 1970-01-01 00:00:00 UTC; before that, negative.</summary>
		public long ToUnixTimeSeconds()
		{
			long difference = _utcTicks - UnixEpochTicks;
			long seconds = difference / TicksPerSecond;
			if (difference % TicksPerSecond < 0) --seconds;
			return seconds;
		}

		public long ToUnixTimeMilliseconds()
		{
			long difference = _utcTicks - UnixEpochTicks;
			long milliseconds = difference / TicksPerMillisecond;
			if (difference % TicksPerMillisecond < 0) --milliseconds;
			return milliseconds;
		}

		public static DateTimeOffset FromUnixTimeSeconds(long seconds)
		{
			const long min = -UnixEpochTicks / TicksPerSecond;
			const long max = (3155378975999999999 - UnixEpochTicks) / TicksPerSecond;
			if (seconds < min || seconds > max) throw new ArgumentOutOfRangeException("seconds", "Valid values are between " + min + " and " + max + ", inclusive.");
			return new DateTimeOffset(seconds * TicksPerSecond + UnixEpochTicks, 0, true);
		}

		public static DateTimeOffset FromUnixTimeMilliseconds(long milliseconds)
		{
			const long min = -UnixEpochTicks / TicksPerMillisecond;
			const long max = (3155378975999999999 - UnixEpochTicks) / TicksPerMillisecond;
			if (milliseconds < min || milliseconds > max) throw new ArgumentOutOfRangeException("milliseconds", "Valid values are between " + min + " and " + max + ", inclusive.");
			return new DateTimeOffset(milliseconds * TicksPerMillisecond + UnixEpochTicks, 0, true);
		}

		// ---- comparison: by the moment, whatever the offsets are ----

		public static int Compare(DateTimeOffset first, DateTimeOffset second) => first._utcTicks < second._utcTicks ? -1 : first._utcTicks > second._utcTicks ? 1 : 0;
		public int CompareTo(DateTimeOffset other) => Compare(this, other);

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (obj is DateTimeOffset other) return Compare(this, other);
			throw new ArgumentException("Object must be of type DateTimeOffset.");
		}
		public bool Equals(DateTimeOffset other) => _utcTicks == other._utcTicks;
		public static bool Equals(DateTimeOffset first, DateTimeOffset second) => first._utcTicks == second._utcTicks;

		/// <summary>The same moment on a clock with the same offset.</summary>
		public bool EqualsExact(DateTimeOffset other) => _utcTicks == other._utcTicks && _offsetMinutes == other._offsetMinutes;

		public override bool Equals([NotNullWhen(true)] object? obj) => obj is DateTimeOffset other && _utcTicks == other._utcTicks;
		public override int GetHashCode() => UtcDateTime.GetHashCode();

		public static bool operator ==(DateTimeOffset left, DateTimeOffset right) => left._utcTicks == right._utcTicks;
		public static bool operator !=(DateTimeOffset left, DateTimeOffset right) => left._utcTicks != right._utcTicks;
		public static bool operator <(DateTimeOffset left, DateTimeOffset right) => left._utcTicks < right._utcTicks;
		public static bool operator <=(DateTimeOffset left, DateTimeOffset right) => left._utcTicks <= right._utcTicks;
		public static bool operator >(DateTimeOffset left, DateTimeOffset right) => left._utcTicks > right._utcTicks;
		public static bool operator >=(DateTimeOffset left, DateTimeOffset right) => left._utcTicks >= right._utcTicks;

		public static implicit operator DateTimeOffset(DateTime dateTime) => new DateTimeOffset(dateTime);

		// ---- text ----

		/// <summary>Like .NET with the invariant culture: "05/17/2024 08:30:00 +02:00".</summary>
		public override string ToString() => ToString(null, null);

		public string ToString(string? format) => ToString(format, null);
		public string ToString(IFormatProvider? formatProvider) => ToString(null, formatProvider);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? formatProvider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format), formatProvider), destination, out charsWritten);
		}

		/// <summary>
		/// The date and time of the clock in a format of DateTime; 'K' and 'z' in a custom format stand for
		/// the offset of this value. "r" and "u" show the moment in UTC, like in .NET.
		/// </summary>
		public string ToString(string? format, IFormatProvider? formatProvider)
		{
			if (format == null || format.Length == 0)
			{
				var text = new StringBuilder(DateTime.ToString(null, formatProvider));
				text.Append(' ');
				Iso8601.AppendOffset(text, _offsetMinutes, true);
				return text.ToString();
			}

			if (format.Length == 1)
			{
				switch (format[0])
				{
					case 'o':
					case 'O':
						return Iso8601.Format(ClockTicks, Iso8601.ZoneOffset, _offsetMinutes, true);
					case 'r':
					case 'R':
					case 'u':
						return UtcDateTime.ToString(format, formatProvider);
					default:
						return DateTime.ToString(format, formatProvider);
				}
			}

			// a custom format: the offset becomes text DateTime copies
			var custom = new StringBuilder(format.Length + 8);
			for (int i = 0; i < format.Length; ++i)
			{
				char c = format[i];
				if (c == '\\' && i + 1 < format.Length)
				{
					custom.Append(c).Append(format[++i]);
				}
				else if (c == '\'' || c == '"')
				{
					int end = format.IndexOf(c, i + 1);
					if (end < 0) end = format.Length - 1;
					custom.Append(format, i, end - i + 1);
					i = end;
				}
				else if (c == 'K' || c == 'z')
				{
					int count = 1;
					if (c == 'z')
					{
						while (i + 1 < format.Length && format[i + 1] == 'z')
						{
							++count;
							++i;
						}
					}

					custom.Append('\'');
					if (c == 'K' || count >= 3) Iso8601.AppendOffset(custom, _offsetMinutes, true);
					else
					{
						int minutes = _offsetMinutes < 0 ? -_offsetMinutes : _offsetMinutes;
						custom.Append(_offsetMinutes < 0 ? '-' : '+');
						if (count == 2 && minutes / 60 < 10) custom.Append('0');
						custom.Append(minutes / 60);
					}
					custom.Append('\'');
				}
				else
				{
					custom.Append(c);
				}
			}
			return DateTime.ToString(custom.ToString(), formatProvider);
		}

		/// <summary>Reads ISO 8601 (see the type); a text without an offset is local time.</summary>
		public static bool TryParse([NotNullWhen(true)] string? input, out DateTimeOffset result)
		{
			if (input == null)
			{
				result = default;
				return false;
			}
			return TryParse(input.AsSpan(), out result);
		}

		public static bool TryParse(ReadOnlySpan<char> input, out DateTimeOffset result)
		{
			result = default;
			input = input.Trim();
			if (!Iso8601.TryParse(input, out long ticks, out int zone, out int offsetMinutes)) return false;

			if (zone == Iso8601.ZoneNone) offsetMinutes = Iso8601.LocalOffsetMinutes(new DateTime(ticks, DateTimeKind.Local));
			long utc = ticks - offsetMinutes * TicksPerMinute;
			if (utc < 0 || utc > DateTime.MaxValue.Ticks) return false;

			result = new DateTimeOffset(utc, offsetMinutes, true);
			return true;
		}

		public static bool TryParse([NotNullWhen(true)] string? input, IFormatProvider? formatProvider, out DateTimeOffset result) => TryParse(input, out result);

		public static DateTimeOffset Parse(string input)
		{
			if (input == null) throw new ArgumentNullException("input");
			if (!TryParse(input.AsSpan(), out DateTimeOffset result)) throw new FormatException("String '" + input + "' was not recognized as a valid DateTime.");
			return result;
		}

		public static DateTimeOffset Parse(string input, IFormatProvider? formatProvider) => Parse(input);
	}
}
