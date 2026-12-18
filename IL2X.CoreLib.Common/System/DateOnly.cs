using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System
{
	/// <summary>
	/// A date in the Gregorian calendar without a time of day, kept as the number of days since 0001-01-01.
	///
	/// Deviations from .NET, the ones of <see cref="DateTime"/>:
	/// - There are no cultures: text is written and read with the invariant culture (English names,
	///   "MM/dd/yyyy" by default) and format providers are ignored.
	/// - Parse and TryParse read ISO 8601 ("2024-05-17") and what ToString writes with the formats d, D, R and
	///   O; any other form is read with ParseExact and its format.
	/// </summary>
	public readonly struct DateOnly : IComparable, IComparable<DateOnly>, IEquatable<DateOnly>, IFormattable, ISpanFormattable
	{
		private const int MaxDayNumber = 3652058;
		private const long TicksPerDay = 864000000000;

		private readonly int _dayNumber;

		private DateOnly(int dayNumber)
		{
			_dayNumber = dayNumber;
		}

		public DateOnly(int year, int month, int day)
		{
			_dayNumber = (int)(new DateTime(year, month, day).Ticks / TicksPerDay);
		}

		public static DateOnly MinValue => new DateOnly(0);

		public static DateOnly MaxValue => new DateOnly(MaxDayNumber);

		public static DateOnly FromDayNumber(int dayNumber)
		{
			if ((uint)dayNumber > MaxDayNumber) throw new ArgumentOutOfRangeException("dayNumber", "Day number must be between 0 and DateOnly.MaxValue.DayNumber.");
			return new DateOnly(dayNumber);
		}

		public static DateOnly FromDateTime(DateTime dateTime) => new DateOnly((int)(dateTime.Ticks / TicksPerDay));

		private DateTime Midnight => new DateTime(_dayNumber * TicksPerDay);

		public int Year => Midnight.Year;

		public int Month => Midnight.Month;

		public int Day => Midnight.Day;

		public DayOfWeek DayOfWeek => (DayOfWeek)((_dayNumber + 1) % 7);

		public int DayOfYear => Midnight.DayOfYear;

		/// <summary>The days since 0001-01-01.</summary>
		public int DayNumber => _dayNumber;

		public void Deconstruct(out int year, out int month, out int day)
		{
			DateTime date = Midnight;
			year = date.Year;
			month = date.Month;
			day = date.Day;
		}

		public DateOnly AddDays(int value)
		{
			int dayNumber = _dayNumber + value;
			if ((uint)dayNumber > MaxDayNumber) throw new ArgumentOutOfRangeException("value", "The added or subtracted value results in an un-representable DateOnly.");
			return new DateOnly(dayNumber);
		}

		public DateOnly AddMonths(int value) => FromDateTime(Midnight.AddMonths(value));

		public DateOnly AddYears(int value) => FromDateTime(Midnight.AddYears(value));

		public DateTime ToDateTime(TimeOnly time) => new DateTime(_dayNumber * TicksPerDay + time.Ticks);

		public DateTime ToDateTime(TimeOnly time, DateTimeKind kind) => new DateTime(_dayNumber * TicksPerDay + time.Ticks, kind);

		// ---- comparing ----

		public int CompareTo(DateOnly value) => _dayNumber.CompareTo(value._dayNumber);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is DateOnly other) return CompareTo(other);
			throw new ArgumentException("Object must be of type DateOnly.");
		}

		public bool Equals(DateOnly value) => _dayNumber == value._dayNumber;

		public override bool Equals([NotNullWhen(true)] object? value) => value is DateOnly other && _dayNumber == other._dayNumber;

		public override int GetHashCode() => _dayNumber;

		public static bool operator ==(DateOnly left, DateOnly right) => left._dayNumber == right._dayNumber;
		public static bool operator !=(DateOnly left, DateOnly right) => left._dayNumber != right._dayNumber;
		public static bool operator <(DateOnly left, DateOnly right) => left._dayNumber < right._dayNumber;
		public static bool operator <=(DateOnly left, DateOnly right) => left._dayNumber <= right._dayNumber;
		public static bool operator >(DateOnly left, DateOnly right) => left._dayNumber > right._dayNumber;
		public static bool operator >=(DateOnly left, DateOnly right) => left._dayNumber >= right._dayNumber;

		// ---- text ----

		public override string ToString() => ToString("d", null);

		public string ToString(string? format) => ToString(format, null);

		public string ToString(IFormatProvider? provider) => ToString("d", provider);

		public string ToShortDateString() => ToString("d", null);

		public string ToLongDateString() => ToString("D", null);

		/// <summary>
		/// The standard formats d, D, M, O, R and Y and custom formats of the specifiers for days, months and
		/// years; a format that asks for a part of a time of day throws FormatException.
		/// </summary>
		public string ToString(string? format, IFormatProvider? provider)
		{
			return Midnight.ToString(DateAndTimeFormats.OfDate(format), null);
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

		public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style, out DateOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			string? custom = DateAndTimeFormats.TryOfDate(format, true);
			if (custom == null) return false;
			if (!DateTimeExact.TryParse(s, custom.AsSpan(), style, out long ticks, out _, out _, out _)) return false;
			result = new DateOnly((int)(ticks / TicksPerDay));
			return true;
		}

		public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, out DateOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string? format, out DateOnly result) => TryParseExact(s, format, null, DateTimeStyles.None, out result);

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string? format, IFormatProvider? provider, DateTimeStyles style, out DateOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			return s != null && format != null && TryParseExact(s.AsSpan(), format.AsSpan(), provider, style, out result);
		}

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string?[]? formats, out DateOnly result) => TryParseExact(s, formats, null, DateTimeStyles.None, out result);

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out DateOnly result)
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

		public static DateOnly ParseExact(string s, string format) => ParseExact(s, format, null, DateTimeStyles.None);

		public static DateOnly ParseExact(string s, string format, IFormatProvider? provider, DateTimeStyles style = DateTimeStyles.None)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (format == null) throw new ArgumentNullException("format");
			if (!TryParseExact(s, format, provider, style, out DateOnly result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateOnly.");
			return result;
		}

		public static DateOnly ParseExact(string s, string[] formats) => ParseExact(s, formats, null, DateTimeStyles.None);

		public static DateOnly ParseExact(string s, string[] formats, IFormatProvider? provider, DateTimeStyles style = DateTimeStyles.None)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (formats == null) throw new ArgumentNullException("formats");
			if (!TryParseExact(s, formats, provider, style, out DateOnly result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateOnly.");
			return result;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles style, out DateOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			s = s.Trim();
			return TryParseExact(s, "yyyy-M-d", provider, style, out result)
				|| TryParseExact(s, "M/d/yyyy", provider, style, out result)
				|| TryParseExact(s, "D", provider, style, out result)
				|| TryParseExact(s, "R", provider, style, out result);
		}

		public static bool TryParse(ReadOnlySpan<char> s, out DateOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out DateOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

		public static bool TryParse([NotNullWhen(true)] string? s, out DateOnly result) => TryParse(s, null, DateTimeStyles.None, out result);

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out DateOnly result) => TryParse(s, provider, DateTimeStyles.None, out result);

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, DateTimeStyles style, out DateOnly result)
		{
			DateAndTimeFormats.CheckStyle(style);
			result = default;
			return s != null && TryParse(s.AsSpan(), provider, style, out result);
		}

		public static DateOnly Parse(string s) => Parse(s, null, DateTimeStyles.None);

		public static DateOnly Parse(string s, IFormatProvider? provider) => Parse(s, provider, DateTimeStyles.None);

		public static DateOnly Parse(string s, IFormatProvider? provider, DateTimeStyles style = DateTimeStyles.None)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (!TryParse(s.AsSpan(), provider, style, out DateOnly result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateOnly.");
			return result;
		}

		public static DateOnly Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null, DateTimeStyles style = DateTimeStyles.None)
		{
			if (!TryParse(s, provider, style, out DateOnly result)) throw new FormatException("String '" + new string(s) + "' was not recognized as a valid DateOnly.");
			return result;
		}
	}

	/// <summary>The formats of <see cref="DateOnly"/> and <see cref="TimeOnly"/> as the custom formats of DateTime they stand for.</summary>
	internal static class DateAndTimeFormats
	{
		/// <summary>The custom format of a format of DateOnly; FormatException for one that is not of a date alone.</summary>
		internal static string OfDate(string? format)
		{
			if (string.IsNullOrEmpty(format)) return "MM/dd/yyyy";
			return TryOfDate(format.AsSpan()) ?? throw new FormatException("The format '" + format + "' is not valid for a DateOnly: it is not one of the standard formats d, D, M, O, R and Y and asks for more than a date.");
		}

		internal static string? TryOfDate(ReadOnlySpan<char> format, bool reading = false)
		{
			if (format.Length == 1)
			{
				switch (format[0])
				{
					case 'd': return "MM/dd/yyyy";
					case 'D': return "dddd, dd MMMM yyyy";
					case 'm':
					case 'M': return "MMMM dd";
					case 'o':
					case 'O': return "yyyy'-'MM'-'dd";
					case 'r':
					case 'R': return "ddd, dd MMM yyyy";
					case 'y':
					case 'Y': return "yyyy MMMM";
				}
				return null;
			}
			return format.Length != 0 && (reading || IsCustom(format, ":fFhHKmstz")) ? new string(format) : null;
		}

		/// <summary>The custom format of a format of TimeOnly; FormatException for one that is not of a time of day alone.</summary>
		internal static string OfTime(string? format)
		{
			if (string.IsNullOrEmpty(format)) return "HH:mm";
			return TryOfTime(format.AsSpan()) ?? throw new FormatException("The format '" + format + "' is not valid for a TimeOnly: it is not one of the standard formats t, T, O and R and asks for more than a time of day.");
		}

		internal static string? TryOfTime(ReadOnlySpan<char> format, bool reading = false)
		{
			if (format.Length == 1)
			{
				switch (format[0])
				{
					case 't': return "HH:mm";
					case 'T': return "HH:mm:ss";
					case 'o':
					case 'O': return "HH':'mm':'ss'.'fffffff";
					case 'r':
					case 'R': return "HH':'mm':'ss";
				}
				return null;
			}
			return format.Length != 0 && (reading || IsCustom(format, "dgkKMyz/")) ? new string(format) : null;
		}

		/// <summary>Whether a custom format uses none of the given specifiers; text in quotes and characters behind a backslash do not count.</summary>
		private static bool IsCustom(ReadOnlySpan<char> format, string excluded)
		{
			for (int i = 0; i < format.Length; ++i)
			{
				char c = format[i];
				if (c == '\\')
				{
					++i;
				}
				else if (c == '\'' || c == '"')
				{
					++i;
					while (i < format.Length && format[i] != c) ++i;
				}
				else if (excluded.IndexOf(c) >= 0)
				{
					return false;
				}
			}
			return true;
		}

		/// <summary>Only white space can be allowed where a date or a time alone is read.</summary>
		internal static void CheckStyle(DateTimeStyles style)
		{
			if ((style & ~DateTimeStyles.AllowWhiteSpaces) != 0)
			{
				throw new ArgumentException("The supplied DateTimeStyles value is not valid here: only the values that allow white space are.", "style");
			}
		}
	}
}
