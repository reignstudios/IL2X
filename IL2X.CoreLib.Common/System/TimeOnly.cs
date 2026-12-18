using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System
{
	/// <summary>
	/// A time of day without a date, kept in ticks of 100 nanoseconds since midnight.
	///
	/// Deviations from .NET, the ones of <see cref="DateTime"/>:
	/// - There are no cultures: text is written and read with the invariant culture ("HH:mm" by default) and
	///   format providers are ignored.
	/// - Parse and TryParse read hours and minutes, optionally followed by seconds, a fraction of a second and
	///   AM or PM ("8:30", "08:30:15.25", "8:30 PM"); any other form is read with ParseExact and its format.
	/// </summary>
	public readonly struct TimeOnly : IComparable, IComparable<TimeOnly>, IEquatable<TimeOnly>, IFormattable, ISpanFormattable
	{
		private const long TicksPerMicrosecond = 10;
		private const long TicksPerMillisecond = 10000;
		private const long TicksPerSecond = 10000000;
		private const long TicksPerMinute = 600000000;
		private const long TicksPerHour = 36000000000;
		private const long TicksPerDay = 864000000000;

		private readonly long _ticks;

		public TimeOnly(long ticks)
		{
			if ((ulong)ticks >= TicksPerDay) throw new ArgumentOutOfRangeException("ticks", "Ticks must be between 0 and TimeOnly.MaxValue.Ticks.");
			_ticks = ticks;
		}

		public TimeOnly(int hour, int minute) : this(hour, minute, 0, 0, 0)
		{
		}

		public TimeOnly(int hour, int minute, int second) : this(hour, minute, second, 0, 0)
		{
		}

		public TimeOnly(int hour, int minute, int second, int millisecond) : this(hour, minute, second, millisecond, 0)
		{
		}

		public TimeOnly(int hour, int minute, int second, int millisecond, int microsecond)
		{
			if ((uint)hour >= 24 || (uint)minute >= 60 || (uint)second >= 60) throw new ArgumentOutOfRangeException(null, "Hour, Minute, and Second parameters describe an un-representable DateTime.");
			if ((uint)millisecond >= 1000) throw new ArgumentOutOfRangeException("millisecond", "Valid values are between 0 and 999, inclusive.");
			if ((uint)microsecond >= 1000) throw new ArgumentOutOfRangeException("microsecond", "Valid values are between 0 and 999, inclusive.");
			_ticks = hour * TicksPerHour + minute * TicksPerMinute + second * TicksPerSecond + millisecond * TicksPerMillisecond + microsecond * TicksPerMicrosecond;
		}

		public static TimeOnly MinValue => new TimeOnly(0);

		public static TimeOnly MaxValue => new TimeOnly(TicksPerDay - 1);

		public int Hour => (int)(_ticks / TicksPerHour);

		public int Minute => (int)(_ticks / TicksPerMinute % 60);

		public int Second => (int)(_ticks / TicksPerSecond % 60);

		public int Millisecond => (int)(_ticks / TicksPerMillisecond % 1000);

		public int Microsecond => (int)(_ticks / TicksPerMicrosecond % 1000);

		public int Nanosecond => (int)(_ticks % TicksPerMicrosecond * 100);

		public long Ticks => _ticks;

		public void Deconstruct(out int hour, out int minute)
		{
			hour = Hour;
			minute = Minute;
		}

		public void Deconstruct(out int hour, out int minute, out int second)
		{
			hour = Hour;
			minute = Minute;
			second = Second;
		}

		public void Deconstruct(out int hour, out int minute, out int second, out int millisecond)
		{
			hour = Hour;
			minute = Minute;
			second = Second;
			millisecond = Millisecond;
		}

		public void Deconstruct(out int hour, out int minute, out int second, out int millisecond, out int microsecond)
		{
			hour = Hour;
			minute = Minute;
			second = Second;
			millisecond = Millisecond;
			microsecond = Microsecond;
		}

		public static TimeOnly FromTimeSpan(TimeSpan timeSpan) => new TimeOnly(timeSpan.Ticks);

		public static TimeOnly FromDateTime(DateTime dateTime) => new TimeOnly(dateTime.Ticks % TicksPerDay);

		public TimeSpan ToTimeSpan() => new TimeSpan(_ticks);

		/// <summary>The time that much later, around the clock.</summary>
		public TimeOnly Add(TimeSpan value) => Add(value, out _);

		/// <summary>The time that much later, and the number of days the clock went around (negative for an earlier time).</summary>
		public TimeOnly Add(TimeSpan value, out int wrappedDays)
		{
			long total = _ticks + value.Ticks % TicksPerDay;
			long days = value.Ticks / TicksPerDay;
			if (total < 0)
			{
				total += TicksPerDay;
				--days;
			}
			else if (total >= TicksPerDay)
			{
				total -= TicksPerDay;
				++days;
			}
			wrappedDays = (int)days;
			return new TimeOnly(total);
		}

		public TimeOnly AddHours(double value) => Add(TimeSpan.FromHours(value), out _);

		public TimeOnly AddHours(double value, out int wrappedDays) => Add(TimeSpan.FromHours(value), out wrappedDays);

		public TimeOnly AddMinutes(double value) => Add(TimeSpan.FromMinutes(value), out _);

		public TimeOnly AddMinutes(double value, out int wrappedDays) => Add(TimeSpan.FromMinutes(value), out wrappedDays);

		/// <summary>Whether this time is in a range that includes its start but not its end; a range whose end is before its start goes over midnight.</summary>
		public bool IsBetween(TimeOnly start, TimeOnly end)
		{
			return start._ticks <= end._ticks
				? start._ticks <= _ticks && end._ticks > _ticks
				: start._ticks <= _ticks || end._ticks > _ticks;
		}

		/// <summary>The time from the second to the first, going forward around the clock.</summary>
		public static TimeSpan operator -(TimeOnly t1, TimeOnly t2) => new TimeSpan((t1._ticks - t2._ticks + TicksPerDay) % TicksPerDay);

		// ---- comparing ----

		public int CompareTo(TimeOnly value) => _ticks.CompareTo(value._ticks);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is TimeOnly other) return CompareTo(other);
			throw new ArgumentException("Object must be of type TimeOnly.");
		}

		public bool Equals(TimeOnly value) => _ticks == value._ticks;

		public override bool Equals([NotNullWhen(true)] object? value) => value is TimeOnly other && _ticks == other._ticks;

		public override int GetHashCode() => _ticks.GetHashCode();

		public static bool operator ==(TimeOnly left, TimeOnly right) => left._ticks == right._ticks;
		public static bool operator !=(TimeOnly left, TimeOnly right) => left._ticks != right._ticks;
		public static bool operator <(TimeOnly left, TimeOnly right) => left._ticks < right._ticks;
		public static bool operator <=(TimeOnly left, TimeOnly right) => left._ticks <= right._ticks;
		public static bool operator >(TimeOnly left, TimeOnly right) => left._ticks > right._ticks;
		public static bool operator >=(TimeOnly left, TimeOnly right) => left._ticks >= right._ticks;

		// ---- text ----

		public override string ToString() => ToString("t", null);

		public string ToString(string? format) => ToString(format, null);

		public string ToString(IFormatProvider? provider) => ToString("t", provider);

		public string ToShortTimeString() => ToString("t", null);

		public string ToLongTimeString() => ToString("T", null);

		/// <summary>
		/// The standard formats t, T, O and R and custom formats of the specifiers for hours, minutes, seconds
		/// and their fractions; a format that asks for a part of a date throws FormatException.
		/// </summary>
		public string ToString(string? format, IFormatProvider? provider)
		{
			return new DateTime(_ticks).ToString(DateAndTimeFormats.OfTime(format), null);
		}

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			string text = ToString(format.Length == 0 ? null : new string(format), provider);
			if (text.Length > destination.Length)
			{
				charsWritten = 0;
				return false;
			}
			text.AsSpan().CopyTo(destination);
			charsWritten = text.Length;
			return true;
		}

		public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style, out TimeOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			string? custom = DateAndTimeFormats.TryOfTime(format, true);
			if (custom == null) return false;

			// without a date in the text, the ticks that are read are those of the time of day
			if (!DateTimeExact.TryParse(s, custom.AsSpan(), style | DateTimeStyles.NoCurrentDateDefault, out long ticks, out _, out _, out _)) return false;
			result = new TimeOnly(ticks % TicksPerDay);
			return true;
		}

		public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, out TimeOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string? format, out TimeOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string? format, IFormatProvider? provider, DateTimeStyles style, out TimeOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			return s != null && format != null && TryParseExact(s.AsSpan(), format.AsSpan(), provider, style, out result);
		}

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string?[]? formats, out TimeOnly result) => TryParseExact(s, formats, null, DateTimeStyles.None, out result);

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out TimeOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			if (s == null || formats == null) return false;
			for (int i = 0; i != formats.Length; ++i)
			{
				if (formats[i] != null && TryParseExact(s.AsSpan(), formats[i].AsSpan(), provider, style, out result)) return true;
			}
			return false;
		}

		public static TimeOnly ParseExact(string s, string format) => ParseExact(s, format, null, DateTimeStyles.None);

		public static TimeOnly ParseExact(string s, string format, IFormatProvider? provider, DateTimeStyles style = DateTimeStyles.None)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (format == null) throw new ArgumentNullException("format");
			if (!TryParseExact(s, format, provider, style, out TimeOnly result)) throw new FormatException("String '" + s + "' was not recognized as a valid TimeOnly.");
			return result;
		}

		public static TimeOnly ParseExact(string s, string[] formats) => ParseExact(s, formats, null, DateTimeStyles.None);

		public static TimeOnly ParseExact(string s, string[] formats, IFormatProvider? provider, DateTimeStyles style = DateTimeStyles.None)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (formats == null) throw new ArgumentNullException("formats");
			if (!TryParseExact(s, formats, provider, style, out TimeOnly result)) throw new FormatException("String '" + s + "' was not recognized as a valid TimeOnly.");
			return result;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles style, out TimeOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			s = s.Trim();

			int position = 0;
			if (!Digits(s, ref position, 2, out int hour, out _) || position == s.Length || s[position++] != ':') return false;
			if (!Digits(s, ref position, 2, out int minute, out _)) return false;

			int second = 0;
			long fraction = 0;
			if (position != s.Length && s[position] == ':')
			{
				++position;
				if (!Digits(s, ref position, 2, out second, out _)) return false;
				if (position != s.Length && s[position] == '.')
				{
					++position;
					if (!Digits(s, ref position, 7, out int digits, out int count)) return false;
					fraction = digits;
					for (; count != 7; ++count) fraction *= 10;
				}
			}

			// AM or PM, with or without a space in front
			if (position != s.Length)
			{
				if (s[position] == ' ') ++position;
				if (position + 2 != s.Length || (s[position + 1] != 'M' && s[position + 1] != 'm')) return false;
				char half = s[position];
				bool afternoon = half == 'P' || half == 'p';
				if (!afternoon && half != 'A' && half != 'a') return false;
				if (afternoon)
				{
					if (hour < 12) hour += 12;
				}
				else if (hour == 12)
				{
					hour = 0;
				}
				else if (hour > 12)
				{
					return false;
				}
			}

			if (hour > 23 || minute > 59 || second > 59) return false;
			result = new TimeOnly(hour * TicksPerHour + minute * TicksPerMinute + second * TicksPerSecond + fraction);
			return true;
		}

		/// <summary>Reads up to a number of digits, at least one.</summary>
		private static bool Digits(ReadOnlySpan<char> text, ref int position, int maximum, out int value, out int count)
		{
			value = 0;
			count = 0;
			while (count != maximum && position != text.Length && text[position] >= '0' && text[position] <= '9')
			{
				value = value * 10 + (text[position] - '0');
				++position;
				++count;
			}
			return count != 0;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out TimeOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TimeOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

		public static bool TryParse([NotNullWhen(true)] string? s, out TimeOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out TimeOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, DateTimeStyles style, out TimeOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			return s != null && TryParse(s.AsSpan(), provider, style, out result);
		}

		public static TimeOnly Parse(string s) => Parse(s, null, DateTimeStyles.None);

		public static TimeOnly Parse(string s, IFormatProvider? provider) => Parse(s, provider, DateTimeStyles.None);

		public static TimeOnly Parse(string s, IFormatProvider? provider, DateTimeStyles style = DateTimeStyles.None)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (!TryParse(s.AsSpan(), provider, style, out TimeOnly result)) throw new FormatException("String '" + s + "' was not recognized as a valid TimeOnly.");
			return result;
		}

		public static TimeOnly Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null, DateTimeStyles style = DateTimeStyles.None)
		{
			if (!TryParse(s, provider, style, out TimeOnly result)) throw new FormatException("String '" + new string(s) + "' was not recognized as a valid TimeOnly.");
			return result;
		}
	}
}
