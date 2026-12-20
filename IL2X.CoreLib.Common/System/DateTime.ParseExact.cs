using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Globalization
{
	/// <summary>How text is read as a date and time, see DateTime.ParseExact.</summary>
	[Flags]
	public enum DateTimeStyles
	{
		None = 0,
		AllowLeadingWhite = 1,
		AllowTrailingWhite = 2,
		AllowInnerWhite = 4,
		AllowWhiteSpaces = AllowLeadingWhite | AllowTrailingWhite | AllowInnerWhite,
		NoCurrentDateDefault = 8,
		AdjustToUniversal = 16,
		AssumeLocal = 32,
		AssumeUniversal = 64,
		RoundtripKind = 128
	}
}

namespace System
{
	/// <summary>
	/// Reads text that has to have a given format: the standard and custom formats of DateTime.ToString.
	///
	/// Deviations from .NET: names are the English ones of the invariant culture whatever the provider, and
	/// there are no eras (the specifier g).
	/// </summary>
	internal static class DateTimeExact
	{
		private const long TicksPerMinute = 600000000;
		private const string DayNames = "Sunday   Monday   Tuesday  WednesdayThursday Friday   Saturday ";
		private const string MonthNames = "January  February March    April    May      June     July     August   SeptemberOctober  November December ";

		/// <summary>
		/// The custom format a standard format stands for; the format itself when it is a custom one. Like in
		/// .NET, the "GMT" and "Z" of the formats R and u are only text: what is read has no zone.
		/// </summary>
		private static bool Expand(ref ReadOnlySpan<char> format)
		{
			if (format.Length != 1) return format.Length != 0;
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
				case 'U': format = "dddd, dd MMMM yyyy HH:mm:ss"; break;
				case 'y':
				case 'Y': format = "yyyy MMMM"; break;
				default: throw new FormatException("Input string was not in a correct format.");
			}
			return true;
		}

		/// <summary>Reads digits: exactly <paramref name="count"/> of them, or one or two when count is 1.</summary>
		private static bool Digits(ReadOnlySpan<char> text, ref int position, int count, out int value)
		{
			value = 0;
			int minimum = count, maximum = count == 1 ? 2 : count;
			int read = 0;
			while (read != maximum && position < text.Length && text[position] >= '0' && text[position] <= '9')
			{
				value = value * 10 + (text[position] - '0');
				++position;
				++read;
			}
			return read >= minimum;
		}

		/// <summary>Reads one of the names of a table of names of nine characters; the index of the name or -1.</summary>
		private static int Name(ReadOnlySpan<char> text, ref int position, string names, bool abbreviated)
		{
			int count = names.Length / 9;
			for (int i = 0; i != count; ++i)
			{
				int length = 9;
				if (abbreviated) length = 3;
				else
				{
					while (names[i * 9 + length - 1] == ' ') --length;
				}
				if (position + length > text.Length) continue;
				if (text.Slice(position, length).Equals(names.AsSpan(i * 9, length), StringComparison.OrdinalIgnoreCase))
				{
					position += length;
					return i;
				}
			}
			return -1;
		}

		private static bool Offset(ReadOnlySpan<char> text, ref int position, int tokenLength, out int minutes)
		{
			minutes = 0;
			if (position >= text.Length || (text[position] != '+' && text[position] != '-')) return false;
			bool negative = text[position++] == '-';
			if (!Digits(text, ref position, tokenLength == 1 ? 1 : 2, out int hours)) return false;
			int rest = 0;
			if (tokenLength >= 3)
			{
				if (position < text.Length && text[position] == ':') ++position;
				else if (tokenLength == 3 && (position >= text.Length || text[position] < '0' || text[position] > '9')) return false;
				if (!Digits(text, ref position, 2, out rest)) return false;
			}
			if (hours > 14 || rest > 59) return false;
			minutes = hours * 60 + rest;
			if (negative) minutes = -minutes;
			return true;
		}

		/// <summary>
		/// Reads the text with one format. The ticks are those of the date and time as written; the zone says
		/// whether the text named UTC or an offset (Iso8601.Zone constants).
		/// </summary>
		internal static bool TryParse(ReadOnlySpan<char> text, ReadOnlySpan<char> format, DateTimeStyles style, out long ticks, out int zone, out int offsetMinutes, out bool roundtripUtc)
		{
			ticks = 0;
			zone = Iso8601.ZoneNone;
			offsetMinutes = 0;
			roundtripUtc = false;
			if (!Expand(ref format)) return false;

			if ((style & DateTimeStyles.AllowLeadingWhite) != 0) text = text.TrimStart();
			if ((style & DateTimeStyles.AllowTrailingWhite) != 0) text = text.TrimEnd();
			bool innerWhite = (style & DateTimeStyles.AllowInnerWhite) != 0;

			int year = -1, month = -1, day = -1, hour = -1, hour12 = -1, minute = -1, second = -1, half = -1, dayOfWeek = -1;
			long fraction = 0;
			int position = 0, i = 0;
			while (i < format.Length)
			{
				char c = format[i];
				int tokenLength = 1;
				while (i + tokenLength < format.Length && format[i + tokenLength] == c) ++tokenLength;

				if (innerWhite)
				{
					while (position < text.Length && char.IsWhiteSpace(text[position])) ++position;
				}

				int value;
				switch (c)
				{
					case 'y':
						if (year >= 0 || !Digits(text, ref position, tokenLength, out value)) return false;
						year = tokenLength <= 2 ? (value < 50 ? 2000 + value : 1900 + value) : value;
						break;
					case 'M':
						if (month >= 0) return false;
						if (tokenLength <= 2)
						{
							if (!Digits(text, ref position, tokenLength, out value)) return false;
						}
						else
						{
							value = Name(text, ref position, MonthNames, tokenLength == 3) + 1;
							if (value == 0) return false;
						}
						month = value;
						break;
					case 'd':
						if (tokenLength <= 2)
						{
							if (day >= 0 || !Digits(text, ref position, tokenLength, out day)) return false;
						}
						else
						{
							if (dayOfWeek >= 0) return false;
							dayOfWeek = Name(text, ref position, DayNames, tokenLength == 3);
							if (dayOfWeek < 0) return false;
						}
						break;
					case 'H':
						if (hour >= 0 || hour12 >= 0 || !Digits(text, ref position, tokenLength >= 2 ? 2 : 1, out hour)) return false;
						break;
					case 'h':
						if (hour >= 0 || hour12 >= 0 || !Digits(text, ref position, tokenLength >= 2 ? 2 : 1, out hour12)) return false;
						if (hour12 > 12) return false;
						break;
					case 'm':
						if (minute >= 0 || !Digits(text, ref position, tokenLength >= 2 ? 2 : 1, out minute)) return false;
						break;
					case 's':
						if (second >= 0 || !Digits(text, ref position, tokenLength >= 2 ? 2 : 1, out second)) return false;
						break;
					case 'f':
					case 'F':
					{
						if (tokenLength > 7) return false;
						int read = 0;
						long digits = 0;
						while (read != tokenLength && position < text.Length && text[position] >= '0' && text[position] <= '9')
						{
							digits = digits * 10 + (text[position] - '0');
							++position;
							++read;
						}
						if (c == 'f' && read != tokenLength) return false;
						for (int n = read; n != 7; ++n) digits *= 10;
						fraction = digits;
						break;
					}
					case 't':
						if (half >= 0 || position >= text.Length) return false;
						// like .NET: the one letter form is read as written, the two letter form in any case
						if (text[position] == 'A' || (tokenLength >= 2 && text[position] == 'a')) half = 0;
						else if (text[position] == 'P' || (tokenLength >= 2 && text[position] == 'p')) half = 1;
						else return false;
						++position;
						if (tokenLength >= 2)
						{
							if (position >= text.Length || (text[position] != 'M' && text[position] != 'm')) return false;
							++position;
						}
						break;
					case 'z':
						if (zone != Iso8601.ZoneNone || !Offset(text, ref position, tokenLength, out offsetMinutes)) return false;
						zone = Iso8601.ZoneOffset;
						break;
					case 'K':
						if (position < text.Length && text[position] == 'Z')
						{
							++position;
							zone = Iso8601.ZoneUtc;
							roundtripUtc = true;
						}
						else if (position < text.Length && (text[position] == '+' || text[position] == '-'))
						{
							if (!Offset(text, ref position, 3, out offsetMinutes)) return false;
							zone = Iso8601.ZoneOffset;
						}
						tokenLength = 1;
						break;
					case '\'':
					case '"':
					{
						int end = i + 1;
						while (end < format.Length && format[end] != c)
						{
							if (position >= text.Length || text[position] != format[end]) return false;
							++position;
							++end;
						}
						if (end >= format.Length) return false;
						tokenLength = end - i + 1;
						break;
					}
					case '\\':
						if (i + 1 >= format.Length || position >= text.Length || text[position] != format[i + 1]) return false;
						++position;
						tokenLength = 2;
						break;
					case '%':
						if (i + 1 >= format.Length || format[i + 1] == '%') return false;
						tokenLength = 1;
						break;
					case 'g':
						return false;
					default:
						tokenLength = 1;
						if (char.IsWhiteSpace(c))
						{
							if (innerWhite) break;
							if (position >= text.Length || !char.IsWhiteSpace(text[position])) return false;
							++position;
							break;
						}
						if (position >= text.Length || text[position] != c) return false;
						++position;
						break;
				}
				i += tokenLength;
			}

			if (innerWhite)
			{
				while (position < text.Length && char.IsWhiteSpace(text[position])) ++position;
			}
			if (position != text.Length) return false;

			if (hour12 >= 0)
			{
				hour = hour12 == 12 ? 0 : hour12;
				if (half == 1) hour += 12;
			}
			else if (hour >= 0 && half >= 0)
			{
				// a 24 hour clock with a designator that contradicts it
				if ((half == 1 && hour < 12) || (half == 0 && hour >= 12)) return false;
			}
			else if (hour < 0) hour = 0;
			if (minute < 0) minute = 0;
			if (second < 0) second = 0;

			if (year < 0 && month < 0 && day < 0)
			{
				if ((style & DateTimeStyles.NoCurrentDateDefault) != 0)
				{
					year = 1;
					month = 1;
					day = 1;
				}
				else
				{
					DateTime today = DateTime.Now;
					year = today.Year;
					month = today.Month;
					day = today.Day;
				}
			}
			else
			{
				if (year < 0) year = DateTime.Now.Year;
				if (month < 0) month = 1;
				if (day < 0) day = 1;
			}

			if (year < 1 || year > 9999 || month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year, month)) return false;
			if (hour > 23 || minute > 59 || second > 59) return false;

			DateTime date = new DateTime(year, month, day, hour, minute, second);
			if (dayOfWeek >= 0 && (int)date.DayOfWeek != dayOfWeek) return false;
			ticks = date.Ticks + fraction;
			return true;
		}

		/// <summary>What DateTime.ParseExact returns for what was read, or false when it is out of range.</summary>
		internal static bool ToDateTime(long ticks, int zone, int offsetMinutes, bool roundtripUtc, DateTimeStyles style, out DateTime result)
		{
			result = default;
			bool toUniversal = (style & DateTimeStyles.AdjustToUniversal) != 0;

			if (zone == Iso8601.ZoneNone)
			{
				if ((style & DateTimeStyles.AssumeLocal) != 0)
				{
					result = new DateTime(ticks, DateTimeKind.Local);
					if (toUniversal) result = result.ToUniversalTime();
				}
				else if ((style & DateTimeStyles.AssumeUniversal) != 0)
				{
					result = new DateTime(ticks, DateTimeKind.Utc);
					if (!toUniversal) result = result.ToLocalTime();
				}
				else result = new DateTime(ticks, DateTimeKind.Unspecified);
				return true;
			}

			long utc = ticks - offsetMinutes * TicksPerMinute;
			if (utc < 0 || utc > DateTime.MaxValue.Ticks) return false;
			result = new DateTime(utc, DateTimeKind.Utc);
			if (!toUniversal && !((style & DateTimeStyles.RoundtripKind) != 0 && roundtripUtc)) result = result.ToLocalTime();
			return true;
		}

		internal static void CheckStyle(DateTimeStyles style)
		{
			if ((style & ~(DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.NoCurrentDateDefault | DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeLocal | DateTimeStyles.AssumeUniversal | DateTimeStyles.RoundtripKind)) != 0)
			{
				throw new ArgumentException("An undefined DateTimeStyles value is being used.", "style");
			}
			if ((style & DateTimeStyles.AssumeLocal) != 0 && (style & DateTimeStyles.AssumeUniversal) != 0)
			{
				throw new ArgumentException("The DateTimeStyles values AssumeLocal and AssumeUniversal cannot be used together.", "style");
			}
			if ((style & DateTimeStyles.RoundtripKind) != 0 && (style & (DateTimeStyles.AssumeLocal | DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)) != 0)
			{
				throw new ArgumentException("The DateTimeStyles value RoundtripKind cannot be used with the values AssumeLocal, AssumeUniversal or AdjustToUniversal.", "style");
			}
		}
	}

	public readonly partial struct DateTime
	{
		public static bool TryParseExact(ReadOnlySpan<char> s, ReadOnlySpan<char> format, IFormatProvider? provider, DateTimeStyles style, out DateTime result)
		{
			DateTimeExact.CheckStyle(style);
			result = default;
			return DateTimeExact.TryParse(s, format, style, out long ticks, out int zone, out int offsetMinutes, out bool roundtripUtc)
				&& DateTimeExact.ToDateTime(ticks, zone, offsetMinutes, roundtripUtc, style, out result);
		}

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string? format, IFormatProvider? provider, DateTimeStyles style, out DateTime result)
		{
			DateTimeExact.CheckStyle(style);
			result = default;
			return s != null && format != null && TryParseExact(s.AsSpan(), format.AsSpan(), provider, style, out result);
		}

		public static bool TryParseExact([NotNullWhen(true)] string? s, [NotNullWhen(true)] string?[]? formats, IFormatProvider? provider, DateTimeStyles style, out DateTime result)
		{
			DateTimeExact.CheckStyle(style);
			result = default;
			if (s == null || formats == null) return false;
			for (int i = 0; i != formats.Length; ++i)
			{
				if (formats[i] != null && TryParseExact(s.AsSpan(), formats[i].AsSpan(), provider, style, out result)) return true;
			}
			return false;
		}

		public static DateTime ParseExact(string s, string format, IFormatProvider? provider) => ParseExact(s, format, provider, DateTimeStyles.None);

		public static DateTime ParseExact(string s, string format, IFormatProvider? provider, DateTimeStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (format == null) throw new ArgumentNullException("format");
			if (format.Length == 0) throw new FormatException("Format specifier was invalid.");
			if (!TryParseExact(s, format, provider, style, out DateTime result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateTime.");
			return result;
		}

		public static DateTime ParseExact(string s, string[] formats, IFormatProvider? provider, DateTimeStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (formats == null) throw new ArgumentNullException("formats");
			if (!TryParseExact(s, formats, provider, style, out DateTime result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateTime.");
			return result;
		}

		/// <summary>Reads ISO 8601 like <see cref="TryParse(ReadOnlySpan{char}, out DateTime)"/>, with what the styles say about zones and white space.</summary>
		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, DateTimeStyles styles, out DateTime result)
		{
			DateTimeExact.CheckStyle(styles);
			result = default;
			if (!Iso8601.TryParse(s.Trim(), out long ticks, out int zone, out int offsetMinutes)) return false;
			return DateTimeExact.ToDateTime(ticks, zone, offsetMinutes, zone == Iso8601.ZoneUtc, styles, out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, DateTimeStyles styles, out DateTime result)
		{
			DateTimeExact.CheckStyle(styles);
			result = default;
			return s != null && TryParse(s.AsSpan(), provider, styles, out result);
		}

		public static DateTime Parse(string s, IFormatProvider? provider, DateTimeStyles styles)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (!TryParse(s.AsSpan(), provider, styles, out DateTime result)) throw new FormatException("String '" + s + "' was not recognized as a valid DateTime.");
			return result;
		}
	}

	public readonly partial struct DateTimeOffset
	{
		private static bool FromParsed(long ticks, int zone, int offsetMinutes, DateTimeStyles style, out DateTimeOffset result)
		{
			result = default;
			if (zone == Iso8601.ZoneNone)
			{
				offsetMinutes = (style & DateTimeStyles.AssumeUniversal) != 0 ? 0 : Iso8601.LocalOffsetMinutes(new DateTime(ticks, DateTimeKind.Local));
			}
			long utc = ticks - offsetMinutes * TicksPerMinute;
			if (utc < 0 || utc > DateTime.MaxValue.Ticks) return false;
			if ((style & DateTimeStyles.AdjustToUniversal) != 0) offsetMinutes = 0;
			result = new DateTimeOffset(utc, offsetMinutes, true);
			return true;
		}

		private static void CheckStyle(DateTimeStyles style)
		{
			DateTimeExact.CheckStyle(style & ~DateTimeStyles.RoundtripKind);
			if ((style & DateTimeStyles.NoCurrentDateDefault) != 0) throw new ArgumentException("The DateTimeStyles value 'NoCurrentDateDefault' is not allowed when parsing DateTimeOffset.", "styles");
		}

		public static bool TryParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, IFormatProvider? formatProvider, DateTimeStyles styles, out DateTimeOffset result)
		{
			CheckStyle(styles);
			result = default;
			return DateTimeExact.TryParse(input, format, styles, out long ticks, out int zone, out int offsetMinutes, out _)
				&& FromParsed(ticks, zone, offsetMinutes, styles, out result);
		}

		public static bool TryParseExact([NotNullWhen(true)] string? input, [NotNullWhen(true)] string? format, IFormatProvider? formatProvider, DateTimeStyles styles, out DateTimeOffset result)
		{
			CheckStyle(styles);
			result = default;
			return input != null && format != null && TryParseExact(input.AsSpan(), format.AsSpan(), formatProvider, styles, out result);
		}

		public static DateTimeOffset ParseExact(string input, string format, IFormatProvider? formatProvider) => ParseExact(input, format, formatProvider, DateTimeStyles.None);

		public static DateTimeOffset ParseExact(string input, string format, IFormatProvider? formatProvider, DateTimeStyles styles)
		{
			if (input == null) throw new ArgumentNullException("input");
			if (format == null) throw new ArgumentNullException("format");
			if (format.Length == 0) throw new FormatException("Format specifier was invalid.");
			if (!TryParseExact(input, format, formatProvider, styles, out DateTimeOffset result)) throw new FormatException("String '" + input + "' was not recognized as a valid DateTime.");
			return result;
		}

		public static bool TryParse(ReadOnlySpan<char> input, IFormatProvider? formatProvider, DateTimeStyles styles, out DateTimeOffset result)
		{
			CheckStyle(styles);
			result = default;
			return Iso8601.TryParse(input.Trim(), out long ticks, out int zone, out int offsetMinutes) && FromParsed(ticks, zone, offsetMinutes, styles, out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? input, IFormatProvider? formatProvider, DateTimeStyles styles, out DateTimeOffset result)
		{
			CheckStyle(styles);
			result = default;
			return input != null && TryParse(input.AsSpan(), formatProvider, styles, out result);
		}

		public static DateTimeOffset Parse(string input, IFormatProvider? formatProvider, DateTimeStyles styles)
		{
			if (input == null) throw new ArgumentNullException("input");
			if (!TryParse(input.AsSpan(), formatProvider, styles, out DateTimeOffset result)) throw new FormatException("String '" + input + "' was not recognized as a valid DateTime.");
			return result;
		}
	}
}
