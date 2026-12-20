using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System
{
	/// <summary>
	/// UTF-16 code unit.
	///
	/// Deviation from .NET: no Unicode tables are linked in. Classification and case mapping are exact for ASCII
	/// and Latin-1 (U+0000 to U+00FF). Above that range only the white space characters, the surrogates and the
	/// private use area are classified (everything else reports UnicodeCategory.OtherNotAssigned, so IsLetter,
	/// IsDigit, ... are false), and case mapping leaves characters unchanged except for U+0178, the upper case
	/// of U+00FF. Cultures are ignored: ToUpper and ToLower always behave like their invariant versions.
	/// </summary>
	public readonly partial struct Char : IEquatable<char>, IComparable, IComparable<char>, IFormattable, ISpanFormattable
	{
		private readonly char m_value;

		public const char MaxValue = (char)0xFFFF;
		public const char MinValue = (char)0;

		// UnicodeCategory of every Latin-1 character, as 'A' + category
		private const string Latin1Categories =
			@"OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOLYYY[YYYUVYZYTYYIIIIIIIIIIYYZZZY" +
			@"YAAAAAAAAAAAAAAAAAAAAAAAAAAUYV\S\BBBBBBBBBBBBBBBBBBBBBBBBBBUZVZO" +
			@"OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOLY[[[[]Y\]EWZP]\]ZKK\BYY\KEXKKKY" +
			@"AAAAAAAAAAAAAAAAAAAAAAAZAAAAAAABBBBBBBBBBBBBBBBBBBBBBBBZBBBBBBBB";

		public override string ToString() => new string(m_value, 1);
		public string ToString(IFormatProvider? provider) => new string(m_value, 1);
		public static string ToString(char c) => new string(c, 1);

		string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => new string(m_value, 1);

		bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
		{
			return TryFormat(destination, out charsWritten);
		}

		internal bool TryFormat(Span<char> destination, out int charsWritten)
		{
			if (destination.Length == 0)
			{
				charsWritten = 0;
				return false;
			}

			destination[0] = m_value;
			charsWritten = 1;
			return true;
		}

		public override int GetHashCode() => m_value | (m_value << 16);
		public override bool Equals(object? obj) => obj is char other && other == m_value;
		public bool Equals(char obj) => m_value == obj;
		public int CompareTo(char value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is char other) return m_value - other;
			throw new ArgumentException("Object must be of type Char.");
		}

		// ---- parsing ----

		public static char Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (s.Length != 1) throw new FormatException("String must be exactly one character long.");
			return s[0];
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out char result)
		{
			if (s == null || s.Length != 1)
			{
				result = '\0';
				return false;
			}

			result = s[0];
			return true;
		}

		// ---- ASCII ----

		public static bool IsAscii(char c) => c <= '\u007F';
		public static bool IsBetween(char c, char minInclusive, char maxInclusive) => (uint)(c - minInclusive) <= (uint)(maxInclusive - minInclusive);
		public static bool IsAsciiLetter(char c) => (uint)((c | 0x20) - 'a') <= 'z' - 'a';
		public static bool IsAsciiLetterLower(char c) => c >= 'a' && c <= 'z';
		public static bool IsAsciiLetterUpper(char c) => c >= 'A' && c <= 'Z';
		public static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';
		public static bool IsAsciiLetterOrDigit(char c) => IsAsciiLetter(c) || IsAsciiDigit(c);
		public static bool IsAsciiHexDigit(char c) => IsAsciiDigit(c) || (uint)((c | 0x20) - 'a') <= 'f' - 'a';
		public static bool IsAsciiHexDigitUpper(char c) => IsAsciiDigit(c) || (c >= 'A' && c <= 'F');
		public static bool IsAsciiHexDigitLower(char c) => IsAsciiDigit(c) || (c >= 'a' && c <= 'f');

		// ---- classification ----

		public static UnicodeCategory GetUnicodeCategory(char c)
		{
			if (c <= '\u00FF') return (UnicodeCategory)(Latin1Categories[c] - 'A');
			if (c >= '\uD800' && c <= '\uDFFF') return UnicodeCategory.Surrogate;
			if (c >= '\uE000' && c <= '\uF8FF') return UnicodeCategory.PrivateUse;
			if (c == '\u2028') return UnicodeCategory.LineSeparator;
			if (c == '\u2029') return UnicodeCategory.ParagraphSeparator;
			if (c == '\u1680' || (c >= '\u2000' && c <= '\u200A') || c == '\u202F' || c == '\u205F' || c == '\u3000') return UnicodeCategory.SpaceSeparator;
			return UnicodeCategory.OtherNotAssigned;
		}

		public static bool IsControl(char c) => c <= '\u00FF' && (c < '\u0020' || (c >= '\u007F' && c <= '\u009F'));
		public static bool IsDigit(char c) => c >= '0' && c <= '9';

		public static bool IsLetter(char c)
		{
			if (c <= '\u007F') return IsAsciiLetter(c);
			return GetUnicodeCategory(c) <= UnicodeCategory.OtherLetter;
		}

		public static bool IsLetterOrDigit(char c) => IsLetter(c) || IsDigit(c);

		public static bool IsUpper(char c)
		{
			if (c <= '\u007F') return c >= 'A' && c <= 'Z';
			return GetUnicodeCategory(c) == UnicodeCategory.UppercaseLetter;
		}

		public static bool IsLower(char c)
		{
			if (c <= '\u007F') return c >= 'a' && c <= 'z';
			return GetUnicodeCategory(c) == UnicodeCategory.LowercaseLetter;
		}

		public static bool IsNumber(char c)
		{
			if (c <= '\u007F') return c >= '0' && c <= '9';
			UnicodeCategory category = GetUnicodeCategory(c);
			return category >= UnicodeCategory.DecimalDigitNumber && category <= UnicodeCategory.OtherNumber;
		}

		public static bool IsPunctuation(char c)
		{
			UnicodeCategory category = GetUnicodeCategory(c);
			return category >= UnicodeCategory.ConnectorPunctuation && category <= UnicodeCategory.OtherPunctuation;
		}

		public static bool IsSeparator(char c)
		{
			UnicodeCategory category = GetUnicodeCategory(c);
			return category >= UnicodeCategory.SpaceSeparator && category <= UnicodeCategory.ParagraphSeparator;
		}

		public static bool IsSymbol(char c)
		{
			UnicodeCategory category = GetUnicodeCategory(c);
			return category >= UnicodeCategory.MathSymbol && category <= UnicodeCategory.OtherSymbol;
		}

		/// <summary>All the white space characters of Unicode, like in .NET.</summary>
		public static bool IsWhiteSpace(char c)
		{
			if (c <= '\u00FF') return c == ' ' || (c >= '\t' && c <= '\r') || c == '\u00A0' || c == '\u0085';
			return c == '\u1680' || (c >= '\u2000' && c <= '\u200A') || c == '\u2028' || c == '\u2029' || c == '\u202F' || c == '\u205F' || c == '\u3000';
		}

		public static bool IsSurrogate(char c) => c >= '\uD800' && c <= '\uDFFF';
		public static bool IsHighSurrogate(char c) => c >= '\uD800' && c <= '\uDBFF';
		public static bool IsLowSurrogate(char c) => c >= '\uDC00' && c <= '\uDFFF';
		public static bool IsSurrogatePair(char highSurrogate, char lowSurrogate) => IsHighSurrogate(highSurrogate) && IsLowSurrogate(lowSurrogate);

		public static bool IsControl(string s, int index) => IsControl(At(s, index));
		public static bool IsDigit(string s, int index) => IsDigit(At(s, index));
		public static bool IsLetter(string s, int index) => IsLetter(At(s, index));
		public static bool IsLetterOrDigit(string s, int index) => IsLetterOrDigit(At(s, index));
		public static bool IsUpper(string s, int index) => IsUpper(At(s, index));
		public static bool IsLower(string s, int index) => IsLower(At(s, index));
		public static bool IsNumber(string s, int index) => IsNumber(At(s, index));
		public static bool IsPunctuation(string s, int index) => IsPunctuation(At(s, index));
		public static bool IsSeparator(string s, int index) => IsSeparator(At(s, index));
		public static bool IsSymbol(string s, int index) => IsSymbol(At(s, index));
		public static bool IsWhiteSpace(string s, int index) => IsWhiteSpace(At(s, index));
		public static bool IsSurrogate(string s, int index) => IsSurrogate(At(s, index));
		public static bool IsHighSurrogate(string s, int index) => IsHighSurrogate(At(s, index));
		public static bool IsLowSurrogate(string s, int index) => IsLowSurrogate(At(s, index));
		public static UnicodeCategory GetUnicodeCategory(string s, int index) => GetUnicodeCategory(At(s, index));
		public static double GetNumericValue(string s, int index) => GetNumericValue(At(s, index));

		public static bool IsSurrogatePair(string s, int index)
		{
			if (s == null) throw new ArgumentNullException("s");
			if ((uint)index >= (uint)s.Length) throw new ArgumentOutOfRangeException("index");
			return index + 1 < s.Length && IsSurrogatePair(s[index], s[index + 1]);
		}

		private static char At(string s, int index)
		{
			if (s == null) throw new ArgumentNullException("s");
			if ((uint)index >= (uint)s.Length) throw new ArgumentOutOfRangeException("index");
			return s[index];
		}

		/// <summary>The numeric value of a digit or of one of the Latin-1 superscripts and fractions, otherwise -1.</summary>
		public static double GetNumericValue(char c)
		{
			if (c >= '0' && c <= '9') return c - '0';
			switch (c)
			{
				case '\u00B2': return 2;
				case '\u00B3': return 3;
				case '\u00B9': return 1;
				case '\u00BC': return 0.25;
				case '\u00BD': return 0.5;
				case '\u00BE': return 0.75;
				default: return -1;
			}
		}

		// ---- case mapping ----

		public static char ToUpperInvariant(char c)
		{
			if (c < 'a') return c;
			if (c <= 'z') return (char)(c - 0x20);
			if (c < '\u00B5' || c > '\u00FF') return c;
			if (c == '\u00B5') return '\u039C';
			if (c < '\u00E0' || c == '\u00F7') return c;
			if (c == '\u00FF') return '\u0178';
			return (char)(c - 0x20);
		}

		public static char ToLowerInvariant(char c)
		{
			if (c < 'A') return c;
			if (c <= 'Z') return (char)(c + 0x20);
			if (c < '\u00C0') return c;
			if (c <= '\u00DE') return c == '\u00D7' ? c : (char)(c + 0x20);
			return c == '\u0178' ? '\u00FF' : c;
		}

		public static char ToUpper(char c) => ToUpperInvariant(c);
		public static char ToLower(char c) => ToLowerInvariant(c);
		public static char ToUpper(char c, CultureInfo culture) => ToUpperInvariant(c);
		public static char ToLower(char c, CultureInfo culture) => ToLowerInvariant(c);

		// ---- UTF-32 ----

		public static string ConvertFromUtf32(int utf32)
		{
			if ((uint)utf32 > 0x10FFFF || (utf32 >= 0xD800 && utf32 <= 0xDFFF))
			{
				throw new ArgumentOutOfRangeException("utf32", "A valid UTF32 value is between 0x000000 and 0x10ffff, inclusive, and should not include surrogate codepoint values (0x00d800 ~ 0x00dfff).");
			}

			if (utf32 < 0x10000) return new string((char)utf32, 1);

			utf32 -= 0x10000;
			char[] pair = new char[2];
			pair[0] = (char)(0xD800 + (utf32 >> 10));
			pair[1] = (char)(0xDC00 + (utf32 & 0x3FF));
			return new string(pair);
		}

		public static int ConvertToUtf32(char highSurrogate, char lowSurrogate)
		{
			if (!IsHighSurrogate(highSurrogate)) throw new ArgumentOutOfRangeException("highSurrogate", "A valid high surrogate character is between 0xd800 and 0xdbff, inclusive.");
			if (!IsLowSurrogate(lowSurrogate)) throw new ArgumentOutOfRangeException("lowSurrogate", "A valid low surrogate character is between 0xdc00 and 0xdfff, inclusive.");
			return ((highSurrogate - 0xD800) << 10) + (lowSurrogate - 0xDC00) + 0x10000;
		}

		public static int ConvertToUtf32(string s, int index)
		{
			if (s == null) throw new ArgumentNullException("s");
			if ((uint)index >= (uint)s.Length) throw new ArgumentOutOfRangeException("index");

			char c = s[index];
			if (!IsSurrogate(c)) return c;

			if (IsHighSurrogate(c) && index + 1 < s.Length && IsLowSurrogate(s[index + 1]))
			{
				return ((c - 0xD800) << 10) + (s[index + 1] - 0xDC00) + 0x10000;
			}

			throw new ArgumentException("Found a surrogate character without its counterpart at index " + index.ToString() + ".", "s");
		}
	}
}
