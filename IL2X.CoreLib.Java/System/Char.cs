using IL2X;

namespace System
{
	// What a character is. The questions about Unicode are answered by java.lang.Character, whose general
	// categories are those of .NET; the tables are those of the JVM the program runs on.
	public readonly partial struct Char
	{
		[NativeExtern(NativeTarget.Java, "java/lang/Character.getType")]
		private static extern int Category(char c);

		[NativeExtern(NativeTarget.Java, "java/lang/Character.toUpperCase")]
		private static extern char UpperOf(char c);

		[NativeExtern(NativeTarget.Java, "java/lang/Character.toLowerCase")]
		private static extern char LowerOf(char c);

		// the numbers java.lang.Character gives the general categories
		private const int Lu = 1, Ll = 2, Lt = 3, Lm = 4, Lo = 5, Nd = 9, Nl = 10, No = 11, Zs = 12, Zl = 13, Zp = 14, Cc = 15,
			Pd = 20, Ps = 21, Pe = 22, Pc = 23, Po = 24, Sm = 25, Sc = 26, Sk = 27, So = 28, Pi = 29, Pf = 30;

		// the general category of .NET for each number of java.lang.Character (0, not assigned, and 17, which
		// Java does not use, are OtherNotAssigned)
		private static readonly byte[] s_categories =
		{
			29, 0, 1, 2, 3, 4, 5, 7, 6, 8, 9, 10, 11, 12, 13, 14, 15, 29, 17, 16, 19, 20, 21, 18, 24, 25, 26, 27, 28, 22, 23
		};

		public static System.Globalization.UnicodeCategory GetUnicodeCategory(char c)
		{
			int category = Category(c);
			return (System.Globalization.UnicodeCategory)((uint)category < (uint)s_categories.Length ? s_categories[category] : 29);
		}

		public static System.Globalization.UnicodeCategory GetUnicodeCategory(string s, int index) => GetUnicodeCategory(At(s, index));

		public static bool IsWhiteSpace(char c)
		{
			if (c < 0x100) return c == ' ' || (c >= 0x09 && c <= 0x0D) || c == 0x85 || c == 0xA0;
			int category = Category(c);
			return category == Zs || category == Zl || category == Zp;
		}

		public static bool IsDigit(char c) => c < 0x80 ? (uint)(c - '0') <= 9 : Category(c) == Nd;

		public static bool IsLetter(char c)
		{
			if (c < 0x80) return (uint)((c | 0x20) - 'a') <= 25;
			int category = Category(c);
			return category >= Lu && category <= Lo;
		}

		public static bool IsLetterOrDigit(char c) => IsLetter(c) || IsDigit(c);
		public static bool IsUpper(char c) => c < 0x80 ? (uint)(c - 'A') <= 25 : Category(c) == Lu;
		public static bool IsLower(char c) => c < 0x80 ? (uint)(c - 'a') <= 25 : Category(c) == Ll;

		public static bool IsNumber(char c)
		{
			if (c < 0x80) return (uint)(c - '0') <= 9;
			int category = Category(c);
			return category == Nd || category == Nl || category == No;
		}

		public static bool IsPunctuation(char c)
		{
			int category = Category(c);
			return (category >= Pd && category <= Po) || category == Pi || category == Pf;
		}

		public static bool IsSymbol(char c)
		{
			int category = Category(c);
			return category >= Sm && category <= So;
		}

		public static bool IsSeparator(char c)
		{
			int category = Category(c);
			return category == Zs || category == Zl || category == Zp;
		}

		public static bool IsControl(char c) => Category(c) == Cc;

		public static bool IsSurrogate(char c) => c >= 0xD800 && c <= 0xDFFF;
		public static bool IsHighSurrogate(char c) => c >= 0xD800 && c <= 0xDBFF;
		public static bool IsLowSurrogate(char c) => c >= 0xDC00 && c <= 0xDFFF;
		public static bool IsSurrogatePair(char highSurrogate, char lowSurrogate) => IsHighSurrogate(highSurrogate) && IsLowSurrogate(lowSurrogate);

		public static bool IsSurrogatePair(string s, int index)
		{
			if (s == null) throw new ArgumentNullException("s");
			if ((uint)index >= (uint)s.Length) throw new ArgumentOutOfRangeException("index");
			return index + 1 < s.Length && IsSurrogatePair(s[index], s[index + 1]);
		}

		public static bool IsAscii(char c) => c < 0x80;
		public static bool IsAsciiDigit(char c) => (uint)(c - '0') <= 9;
		public static bool IsAsciiLetter(char c) => (uint)((c | 0x20) - 'a') <= 25;
		public static bool IsAsciiLetterUpper(char c) => (uint)(c - 'A') <= 25;
		public static bool IsAsciiLetterLower(char c) => (uint)(c - 'a') <= 25;
		public static bool IsAsciiLetterOrDigit(char c) => IsAsciiLetter(c) || IsAsciiDigit(c);
		public static bool IsAsciiHexDigit(char c) => IsAsciiDigit(c) || (uint)((c | 0x20) - 'a') <= 5;
		public static bool IsAsciiHexDigitUpper(char c) => IsAsciiDigit(c) || (c >= 'A' && c <= 'F');
		public static bool IsAsciiHexDigitLower(char c) => IsAsciiDigit(c) || (c >= 'a' && c <= 'f');
		public static bool IsBetween(char c, char minInclusive, char maxInclusive) => (uint)(c - minInclusive) <= (uint)(maxInclusive - minInclusive);

		public static bool IsWhiteSpace(string s, int index) => IsWhiteSpace(At(s, index));
		public static bool IsDigit(string s, int index) => IsDigit(At(s, index));
		public static bool IsLetter(string s, int index) => IsLetter(At(s, index));
		public static bool IsLetterOrDigit(string s, int index) => IsLetterOrDigit(At(s, index));
		public static bool IsUpper(string s, int index) => IsUpper(At(s, index));
		public static bool IsLower(string s, int index) => IsLower(At(s, index));
		public static bool IsControl(string s, int index) => IsControl(At(s, index));
		public static bool IsNumber(string s, int index) => IsNumber(At(s, index));
		public static bool IsPunctuation(string s, int index) => IsPunctuation(At(s, index));
		public static bool IsSeparator(string s, int index) => IsSeparator(At(s, index));
		public static bool IsSymbol(string s, int index) => IsSymbol(At(s, index));
		public static bool IsSurrogate(string s, int index) => IsSurrogate(At(s, index));
		public static bool IsHighSurrogate(string s, int index) => IsHighSurrogate(At(s, index));
		public static bool IsLowSurrogate(string s, int index) => IsLowSurrogate(At(s, index));
		public static double GetNumericValue(string s, int index) => GetNumericValue(At(s, index));

		private static char At(string s, int index)
		{
			if (s == null) throw new ArgumentNullException(nameof(s));
			if ((uint)index >= (uint)s.Length) throw new ArgumentOutOfRangeException(nameof(index));
			return s[index];
		}

		/// <summary>
		/// The upper case form of the character. Deviation from .NET: the culture is ignored, on every target
		/// of IL2X; the mapping is the simple one of Unicode, from the tables of the JVM.
		/// </summary>
		public static char ToUpper(char c) => c < 0x80 ? ((uint)(c - 'a') <= 25 ? (char)(c - 0x20) : c) : UpperOf(c);
		public static char ToUpperInvariant(char c) => ToUpper(c);
		public static char ToLower(char c) => c < 0x80 ? ((uint)(c - 'A') <= 25 ? (char)(c + 0x20) : c) : LowerOf(c);
		public static char ToLowerInvariant(char c) => ToLower(c);
		public static char ToUpper(char c, System.Globalization.CultureInfo culture) => ToUpper(c);
		public static char ToLower(char c, System.Globalization.CultureInfo culture) => ToLower(c);

		public static char Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (s.Length != 1) throw new FormatException("String must be exactly one character long.");
			return s[0];
		}

		public static bool TryParse([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s, out char result)
		{
			if (s == null || s.Length != 1)
			{
				result = '\0';
				return false;
			}

			result = s[0];
			return true;
		}

		public static string ToString(char c) => c.ToString();

		public string ToString(IFormatProvider? provider) => ToString();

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

		public static string ConvertFromUtf32(int utf32)
		{
			if ((uint)utf32 > 0x10FFFF || (utf32 >= 0xD800 && utf32 <= 0xDFFF)) throw new ArgumentOutOfRangeException(nameof(utf32), "A valid UTF32 value is between 0x000000 and 0x10ffff, inclusive, and should not include surrogate codepoint values (0x00d800 ~ 0x00dfff).");
			if (utf32 < 0x10000) return ((char)utf32).ToString();
			utf32 -= 0x10000;
			return new string(new char[] { (char)(0xD800 + (utf32 >> 10)), (char)(0xDC00 + (utf32 & 0x3FF)) });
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

		public static int ConvertToUtf32(char highSurrogate, char lowSurrogate)
		{
			if (!IsHighSurrogate(highSurrogate)) throw new ArgumentOutOfRangeException(nameof(highSurrogate));
			if (!IsLowSurrogate(lowSurrogate)) throw new ArgumentOutOfRangeException(nameof(lowSurrogate));
			return ((highSurrogate - 0xD800) << 10) + (lowSurrogate - 0xDC00) + 0x10000;
		}
	}
}
