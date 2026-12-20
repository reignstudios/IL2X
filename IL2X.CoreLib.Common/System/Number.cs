using System.Globalization;

namespace System
{
	/// <summary>
	/// Culture invariant number formatting and parsing.
	///
	/// Deviations from .NET: there is only the invariant culture, so format providers are ignored. All standard
	/// numeric format strings (C, D, E, F, G, N, P, R, X and B) and custom format strings are supported and
	/// produce the text .NET produces for the invariant culture.
	/// </summary>
	internal static class Number
	{
		internal static string Int32ToString(int value)
		{
			if (value >= 0) return UInt32ToString((uint)value, false);
			// -(value + 1) + 1 avoids overflowing on Int32.MinValue
			return UInt32ToString((uint)(-(value + 1)) + 1u, true);
		}

		internal static string UInt32ToString(uint value) => UInt32ToString(value, false);

		// Kept separate from the 64 bit path so 32 bit targets don't pay for 64 bit division.
		private static string UInt32ToString(uint value, bool negative)
		{
			char[] buffer = new char[11];
			int position = buffer.Length;
			do
			{
				buffer[--position] = (char)('0' + (int)(value % 10u));
				value /= 10u;
			}
			while (value != 0u);
			if (negative) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}

		internal static string Int64ToString(long value)
		{
			if (value >= 0) return UInt64ToString((ulong)value, false);
			return UInt64ToString((ulong)(-(value + 1)) + 1ul, true);
		}

		internal static string UInt64ToString(ulong value, bool negative)
		{
			char[] buffer = new char[21];
			int position = buffer.Length;
			do
			{
				buffer[--position] = (char)('0' + (int)(value % 10ul));
				value /= 10ul;
			}
			while (value != 0ul);
			if (negative) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}

		// ---- integers with a format string ----

		/// <param name="hexMask">The bits of the value that belong to its type (0xFFFF for a short), for the X and B formats.</param>
		internal static string FormatInt32(int value, int hexMask, string? format)
		{
			if (format == null || format.Length == 0) return Int32ToString(value);
			return value < 0
				? FormatInteger(true, (ulong)(-(long)value), (uint)(value & hexMask), format)
				: FormatInteger(false, (ulong)value, (uint)(value & hexMask), format);
		}

		internal static string FormatUInt32(uint value, string? format)
		{
			if (format == null || format.Length == 0) return UInt32ToString(value, false);
			return FormatInteger(false, value, value, format);
		}

		internal static string FormatInt64(long value, string? format)
		{
			if (format == null || format.Length == 0) return Int64ToString(value);
			return value < 0
				? FormatInteger(true, (ulong)(-(value + 1)) + 1ul, (ulong)value, format)
				: FormatInteger(false, (ulong)value, (ulong)value, format);
		}

		internal static string FormatUInt64(ulong value, string? format)
		{
			if (format == null || format.Length == 0) return UInt64ToString(value, false);
			return FormatInteger(false, value, value, format);
		}

		/// <summary>Copies a formatted value into a span, for the TryFormat methods.</summary>
		internal static bool TryCopyTo(string text, Span<char> destination, out int charsWritten)
		{
			if (text.Length > destination.Length)
			{
				charsWritten = 0;
				return false;
			}
			text.AsSpan().CopyTo(destination);
			charsWritten = text.Length;
			return true;
		}

		private static string FormatInteger(bool negative, ulong magnitude, ulong bits, string format)
		{
			char specifier = ParseFormatSpecifier(format, out int digits);
			char upper = (char)(specifier & 0xFFDF);

			if (upper == 'G' ? digits < 1 : upper == 'D') return DecimalToString(negative, magnitude, digits);
			if (upper == 'X') return RadixToString(bits, 4, digits, specifier == 'X' ? 'A' : 'a');
			if (upper == 'B') return RadixToString(bits, 1, digits, 'A');

			NumberBuffer number = default;
			number.Digits = new char[22];
			number.IsNegative = negative;

			// zero has no digits
			if (magnitude != 0)
			{
				int position = 21;
				do
				{
					number.Digits[--position] = (char)('0' + (int)(magnitude % 10ul));
					magnitude /= 10ul;
				}
				while (magnitude != 0ul);

				int count = 21 - position;
				for (int i = 0; i != count; ++i) number.Digits[i] = number.Digits[position + i];
				number.Digits[count] = '\0';
				number.Count = count;
				number.Scale = count;
			}

			var builder = new CharBuilder(32);
			if (specifier != '\0') FormatStandard(ref builder, ref number, specifier, digits);
			else FormatCustom(ref builder, ref number, format);
			return builder.ToString();
		}

		private static string DecimalToString(bool negative, ulong magnitude, int minimumDigits)
		{
			char[] buffer = new char[(minimumDigits > 20 ? minimumDigits : 20) + 1];
			int position = buffer.Length;
			do
			{
				buffer[--position] = (char)('0' + (int)(magnitude % 10ul));
				magnitude /= 10ul;
			}
			while (magnitude != 0ul);

			while (buffer.Length - position < minimumDigits) buffer[--position] = '0';
			if (negative) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}

		/// <summary>Hexadecimal (4 bits per digit) or binary (1 bit per digit) text.</summary>
		private static string RadixToString(ulong bits, int bitsPerDigit, int minimumDigits, char firstLetter)
		{
			if (minimumDigits < 1) minimumDigits = 1;
			char[] buffer = new char[minimumDigits > 64 ? minimumDigits : 64];
			int position = buffer.Length;
			uint mask = (1u << bitsPerDigit) - 1u;

			while (bits != 0 || buffer.Length - position < minimumDigits)
			{
				int digit = (int)((uint)bits & mask);
				buffer[--position] = (char)(digit < 10 ? '0' + digit : firstLetter + digit - 10);
				bits >>= bitsPerDigit;
			}
			return new string(buffer, position, buffer.Length - position);
		}

		/// <summary>
		/// Splits a standard format string ("F2") into its letter and precision (-1 when there is none).
		/// Returns '\0' for a custom format string.
		/// </summary>
		private static char ParseFormatSpecifier(string format, out int digits)
		{
			digits = -1;
			if (format.Length == 0) return 'G';

			char c = format[0];
			if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
			{
				if (format.Length == 1) return c;

				int value = 0;
				int index = 1;
				while (index < format.Length && format[index] >= '0' && format[index] <= '9')
				{
					if (value >= 100000000) throw new FormatException("Format specifier was invalid.");
					value = value * 10 + (format[index++] - '0');
				}

				if (index == format.Length || format[index] == '\0')
				{
					digits = value;
					return c;
				}
			}
			return c == '\0' ? 'G' : '\0';
		}

		// ---- floating point ----
		//
		// Values are written the way .NET (Core 3.0 and later) writes them by default: with the fewest digits
		// that still read back as exactly the same value, in plain notation as long as that stays short and
		// in scientific notation ("1.5E+20", "1E-05") otherwise.

		internal static string DoubleToString(double value)
		{
			long bits = BitConverter.DoubleToInt64Bits(value);
			bool negative = bits < 0;
			int exponent = (int)(bits >> 52) & 0x7FF;
			ulong fraction = (ulong)bits & 0x000FFFFFFFFFFFFFul;

			if (exponent == 0x7FF) return fraction != 0 ? "NaN" : (negative ? "-Infinity" : "Infinity");
			if (exponent == 0)
			{
				if (fraction == 0) return negative ? "-0" : "0";
				return FormatFloatingPoint(negative, fraction, -1074, false, 17);
			}
			return FormatFloatingPoint(negative, fraction | (1ul << 52), exponent - 1075, fraction == 0 && exponent > 1, 17);
		}

		internal static string SingleToString(float value)
		{
			int bits = BitConverter.SingleToInt32Bits(value);
			bool negative = bits < 0;
			int exponent = (bits >> 23) & 0xFF;
			uint fraction = (uint)bits & 0x007FFFFFu;

			if (exponent == 0xFF) return fraction != 0 ? "NaN" : (negative ? "-Infinity" : "Infinity");
			if (exponent == 0)
			{
				if (fraction == 0) return negative ? "-0" : "0";
				return FormatFloatingPoint(negative, fraction, -149, false, 9);
			}
			return FormatFloatingPoint(negative, fraction | (1u << 23), exponent - 150, fraction == 0 && exponent > 1, 9);
		}

		/// <summary>A double with a standard or custom numeric format string.</summary>
		internal static string FormatDouble(double value, string? format)
		{
			if (format == null || format.Length == 0) return DoubleToString(value);

			long bits = BitConverter.DoubleToInt64Bits(value);
			bool negative = bits < 0;
			int exponent = (int)(bits >> 52) & 0x7FF;
			ulong fraction = (ulong)bits & 0x000FFFFFFFFFFFFFul;

			if (exponent == 0x7FF) return fraction != 0 ? "NaN" : (negative ? "-Infinity" : "Infinity");
			if (exponent == 0) return FormatFloatingPoint(negative, fraction, -1074, false, format, 17, 15);
			return FormatFloatingPoint(negative, fraction | (1ul << 52), exponent - 1075, fraction == 0 && exponent > 1, format, 17, 15);
		}

		/// <summary>A float with a standard or custom numeric format string.</summary>
		internal static string FormatSingle(float value, string? format)
		{
			if (format == null || format.Length == 0) return SingleToString(value);

			int bits = BitConverter.SingleToInt32Bits(value);
			bool negative = bits < 0;
			int exponent = (bits >> 23) & 0xFF;
			uint fraction = (uint)bits & 0x007FFFFFu;

			if (exponent == 0xFF) return fraction != 0 ? "NaN" : (negative ? "-Infinity" : "Infinity");
			if (exponent == 0) return FormatFloatingPoint(negative, fraction, -149, false, format, 9, 7);
			return FormatFloatingPoint(negative, fraction | (1u << 23), exponent - 150, fraction == 0 && exponent > 1, format, 9, 7);
		}

		/// <summary>
		/// Formats mantissa * 2^binaryExponent (a mantissa of zero is the value zero) with a format string.
		/// </summary>
		/// <param name="roundTripDigits">The most digits a value of the type needs to read back as itself: 17 for double, 9 for float.</param>
		/// <param name="customPrecision">The number of significant digits custom format strings work with: 15 for double, 7 for float.</param>
		private static string FormatFloatingPoint(bool negative, ulong mantissa, int binaryExponent, bool unequalMargins, string format, int roundTripDigits, int customPrecision)
		{
			char specifier = ParseFormatSpecifier(format, out int precision);
			int maxDigits = precision;

			// what the digits are needed for: a number of digits behind the decimal point, or of significant digits.
			// A precision of -1 asks for the shortest digits that read back as the same value.
			bool significant = true;
			switch (specifier)
			{
				case '\0':
					precision = customPrecision;
					break;
				case 'C':
				case 'c':
				case 'F':
				case 'f':
				case 'N':
				case 'n':
					if (precision == -1) precision = 2;
					significant = false;
					break;
				case 'E':
				case 'e':
					// one digit in front of the decimal point
					if (precision == -1) precision = 6;
					precision++;
					break;
				case 'G':
				case 'g':
					if (precision == 0) precision = -1;
					break;
				case 'P':
				case 'p':
					// the value is multiplied by 100
					if (precision == -1) precision = 2;
					precision += 2;
					significant = false;
					break;
				case 'R':
				case 'r':
					precision = -1;
					break;
				default:
					throw new FormatException("Format specifier was invalid.");
			}

			NumberBuffer number = default;
			number.IsFloat = true;
			number.IsNegative = negative;

			if (mantissa == 0)
			{
				number.Digits = new char[2];
			}
			else if (precision == -1)
			{
				number.Digits = new char[22];
				number.Count = ShortestDigits(mantissa, binaryExponent, unequalMargins, number.Digits, out number.Scale);
			}
			else
			{
				ExactDigits(mantissa, binaryExponent, precision, significant, ref number);
			}

			var builder = new CharBuilder(32);
			if (specifier != '\0')
			{
				// The shortest digits are written in plain notation as long as a value of the type can need that
				// many digits: "-60" has one digit, and would otherwise become "-6E+01".
				if (precision == -1) maxDigits = number.Count > roundTripDigits ? number.Count : roundTripDigits;
				FormatStandard(ref builder, ref number, specifier, maxDigits);
			}
			else
			{
				FormatCustom(ref builder, ref number, format);
			}
			return builder.ToString();
		}

		/// <summary>
		/// Formats mantissa * 2^binaryExponent.
		/// </summary>
		/// <param name="unequalMargins">The value is a power of two: the next smaller value is only half as far away as the next larger one.</param>
		/// <param name="plainDigits">
		/// Number of digits before the decimal point up to which plain notation is always used. .NET uses the
		/// largest number of digits a value of the type can need: 17 for double, 9 for float.
		/// </param>
		private static string FormatFloatingPoint(bool negative, ulong mantissa, int binaryExponent, bool unequalMargins, int plainDigits)
		{
			// the value is 0.d1d2d3... * 10^scale
			char[] digits = new char[20];
			int count = ShortestDigits(mantissa, binaryExponent, unequalMargins, digits, out int scale);

			char[] buffer = new char[48];
			int length = 0;
			if (negative) buffer[length++] = '-';

			if (scale > (count > plainDigits ? count : plainDigits) || scale < -3)
			{
				// d.dddE+xx
				buffer[length++] = digits[0];
				if (count > 1)
				{
					buffer[length++] = '.';
					for (int i = 1; i < count; ++i) buffer[length++] = digits[i];
				}

				int decimalExponent = scale - 1;
				buffer[length++] = 'E';
				if (decimalExponent < 0)
				{
					buffer[length++] = '-';
					decimalExponent = -decimalExponent;
				}
				else
				{
					buffer[length++] = '+';
				}
				if (decimalExponent >= 100) buffer[length++] = (char)('0' + decimalExponent / 100);
				buffer[length++] = (char)('0' + decimalExponent / 10 % 10);
				buffer[length++] = (char)('0' + decimalExponent % 10);
			}
			else
			{
				int position = 0;
				if (scale > 0)
				{
					for (int i = 0; i < scale; ++i) buffer[length++] = position < count ? digits[position++] : '0';
				}
				else
				{
					buffer[length++] = '0';
				}

				if (position < count)
				{
					buffer[length++] = '.';
					for (int i = scale; i < 0; ++i) buffer[length++] = '0';
					while (position < count) buffer[length++] = digits[position++];
				}
			}

			return new string(buffer, 0, length);
		}

		/// <summary>
		/// Produces the shortest sequence of decimal digits that identifies mantissa * 2^binaryExponent among all
		/// values of its type, and of those the one closest to the value (the free format algorithm of Steele and
		/// White / Dragon4 in the formulation of Burger and Dybvig). Returns the number of digits; the value is
		/// 0.d1d2d3... * 10^scale.
		///
		/// Everything is computed exactly with integers of as many bits as the value needs, kept as arrays of
		/// 32 bit words (least significant first) that all have the same length. Only shifts, additions and
		/// multiplications by small numbers are needed, which keeps this usable on targets without fast 64 bit
		/// or floating point arithmetic.
		/// </summary>
		private static int ShortestDigits(ulong mantissa, int binaryExponent, bool unequalMargins, char[] digits, out int scale)
		{
			// The value is r / s. Halfway to the next smaller value lies mMinus / s below it, halfway to the next
			// larger value mPlus / s above it: every number in between reads back as this value.
			int magnitude = binaryExponent < 0 ? -binaryExponent : binaryExponent;
			int size = (magnitude + 127) / 32 + 1;
			uint[] r = new uint[size];
			uint[] s = new uint[size];
			uint[] mPlus = new uint[size];
			uint[] mMinus = new uint[size];
			uint[] scratch = new uint[size];

			r[0] = (uint)mantissa;
			r[1] = (uint)(mantissa >> 32);
			s[0] = 1;
			mPlus[0] = 1;
			mMinus[0] = 1;

			int shift = unequalMargins ? 2 : 1;
			if (binaryExponent >= 0)
			{
				BigShiftLeft(r, binaryExponent + shift);
				BigShiftLeft(s, shift);
				BigShiftLeft(mPlus, binaryExponent + shift - 1);
				BigShiftLeft(mMinus, binaryExponent);
			}
			else
			{
				BigShiftLeft(r, shift);
				BigShiftLeft(s, shift - binaryExponent);
				BigShiftLeft(mPlus, shift - 1);
			}

			// Values that lie exactly halfway read back as the neighbour with the even mantissa (round to even),
			// so the ends of the interval belong to this value when its own mantissa is even.
			bool inclusive = (mantissa & 1) == 0;

			// estimate the decimal exponent from the binary one: log10(2) is about 78913 / 2^18
			int log2 = binaryExponent - 1;
			for (ulong rest = mantissa; rest != 0; rest >>= 1) ++log2;
			scale = ((log2 * 78913) >> 18) + 1;

			if (scale > 0)
			{
				BigMultiplyPow10(s, scale);
			}
			else if (scale < 0)
			{
				BigMultiplyPow10(r, -scale);
				BigMultiplyPow10(mPlus, -scale);
				BigMultiplyPow10(mMinus, -scale);
			}

			// The estimate can be off by one. What is needed is the smallest scale for which the upper end of
			// the interval is below 1 (as a fraction of 10^scale), so that the first digit is not a zero.
			while (true)
			{
				int upper = BigCompareSum(r, mPlus, s, scratch);
				if (inclusive ? upper < 0 : upper <= 0) break;
				BigMultiply(s, 10);
				++scale;
			}
			while (true)
			{
				BigCompareSum(r, mPlus, s, scratch);
				BigMultiply(scratch, 10);
				int upper = BigCompare(scratch, s);
				if (inclusive ? upper >= 0 : upper > 0) break;
				BigMultiply(r, 10);
				BigMultiply(mPlus, 10);
				BigMultiply(mMinus, 10);
				--scale;
			}

			int count = 0;
			while (true)
			{
				// next digit: the integer part of 10 * r / s
				BigMultiply(r, 10);
				BigMultiply(mPlus, 10);
				BigMultiply(mMinus, 10);

				int digit = 0;
				while (BigCompare(r, s) >= 0)
				{
					BigSubtract(r, s);
					++digit;
				}

				// stop as soon as the digits so far, or the digits so far rounded up, lie inside the interval
				int lower = BigCompare(r, mMinus);
				int upper = BigCompareSum(r, mPlus, s, scratch);
				bool low = inclusive ? lower <= 0 : lower < 0;
				bool high = inclusive ? upper >= 0 : upper > 0;

				if (!low && !high)
				{
					digits[count++] = (char)('0' + digit);
					continue;
				}

				if (high && low)
				{
					// both work: take the closer one, and the even digit when they are equally close
					BigShiftLeft(r, 1);
					int half = BigCompare(r, s);
					if (half > 0 || (half == 0 && (digit & 1) != 0)) ++digit;
				}
				else if (high)
				{
					++digit;
				}

				digits[count++] = (char)('0' + digit);
				return count;
			}
		}

		/// <summary>
		/// Produces the digits of mantissa * 2^binaryExponent rounded to a number of digits: of significant digits,
		/// or of digits behind the decimal point. The digits are those of the exact decimal expansion of the
		/// value, rounded once (halfway cases to the even digit), which is what .NET writes for the standard
		/// format strings. Trailing zeros are not part of the result.
		/// </summary>
		private static void ExactDigits(ulong mantissa, int binaryExponent, int cutoff, bool significant, ref NumberBuffer number)
		{
			// the value is r / s
			int magnitude = binaryExponent < 0 ? -binaryExponent : binaryExponent;
			int size = (magnitude + 127) / 32 + 1;
			uint[] r = new uint[size];
			uint[] s = new uint[size];

			r[0] = (uint)mantissa;
			r[1] = (uint)(mantissa >> 32);
			s[0] = 1;
			if (binaryExponent >= 0) BigShiftLeft(r, binaryExponent);
			else BigShiftLeft(s, -binaryExponent);

			// estimate the decimal exponent from the binary one, like ShortestDigits
			int log2 = binaryExponent - 1;
			for (ulong rest = mantissa; rest != 0; rest >>= 1) ++log2;
			int scale = ((log2 * 78913) >> 18) + 1;

			if (scale > 0) BigMultiplyPow10(s, scale);
			else if (scale < 0) BigMultiplyPow10(r, -scale);

			// make the value 0.d1d2d3... * 10^scale with a first digit that is not zero: r / s is brought into
			// [0.1, 1) and then multiplied by ten, which is the first step of producing a digit
			while (BigCompare(r, s) >= 0)
			{
				BigMultiply(s, 10);
				++scale;
			}
			while (true)
			{
				BigMultiply(r, 10);
				if (BigCompare(r, s) >= 0) break;
				--scale;
			}

			int wanted = significant ? cutoff : scale + cutoff;
			if (wanted <= 0)
			{
				// Even the first digit lies behind the position to round at: the result is zero, or one unit
				// of that position when the value (r / s tenths of it) is more than half of it.
				number.Digits = new char[2];
				if (wanted == 0)
				{
					BigMultiply(s, 5);
					if (BigCompare(r, s) > 0)
					{
						number.Digits[0] = '1';
						number.Count = 1;
						number.Scale = scale + 1;
					}
				}
				return;
			}

			// No value has more than 767 significant digits (the smallest subnormal double), after which r is
			// zero. Digits asked for beyond those are zeros, which the caller adds.
			int capacity = wanted < 1100 ? wanted : 1100;
			char[] digits = new char[capacity + 2];
			int count = 0;
			bool exact = false;

			while (true)
			{
				int digit = 0;
				while (BigCompare(r, s) >= 0)
				{
					BigSubtract(r, s);
					++digit;
				}
				digits[count++] = (char)('0' + digit);

				if (BigIsZero(r))
				{
					exact = true;
					break;
				}
				if (count == capacity) break;
				BigMultiply(r, 10);
			}

			if (!exact)
			{
				// r / s is what is left behind the last digit: round up when it is more than one half, and to
				// the even digit when it is exactly one half
				BigShiftLeft(r, 1);
				int half = BigCompare(r, s);
				if (half > 0 || (half == 0 && ((digits[count - 1] - '0') & 1) != 0))
				{
					while (count > 0 && digits[count - 1] == '9') --count;
					if (count > 0)
					{
						digits[count - 1]++;
					}
					else
					{
						digits[0] = '1';
						count = 1;
						++scale;
					}
				}
			}

			while (count > 0 && digits[count - 1] == '0') --count;
			digits[count] = '\0';

			number.Digits = digits;
			number.Count = count;
			number.Scale = scale;
		}

		// ---- the text of a number: its digits put into a format ----

		/// <summary>
		/// The decimal digits of a number: 0.d1d2d3... * 10^Scale. The digits are followed by a '\0', and zero has
		/// no digits.
		/// </summary>
		private struct NumberBuffer
		{
			internal char[] Digits;
			internal int Count;
			internal int Scale;
			internal bool IsNegative;

			/// <summary>A floating point value: zero keeps its sign, and the digits are already rounded as the format needs them.</summary>
			internal bool IsFloat;

			/// <summary>Parsing: digits other than zero were left out because there were too many.</summary>
			internal bool HasNonZeroTail;

			/// <summary>Parsing: how many of the digits that were read, zeros at the end included, are behind the decimal point.</summary>
			internal int DecimalPlaces;
		}

		/// <summary>A growing run of characters.</summary>
		private struct CharBuilder
		{
			private char[] _chars;
			private int _length;

			internal CharBuilder(int capacity)
			{
				_chars = new char[capacity];
				_length = 0;
			}

			internal int Length => _length;

			internal void Append(char c)
			{
				if (_length == _chars.Length) Grow(1);
				_chars[_length++] = c;
			}

			internal void Append(char c, int count)
			{
				if (count <= 0) return;
				if (count > _chars.Length - _length) Grow(count);
				for (int i = 0; i != count; ++i) _chars[_length + i] = c;
				_length += count;
			}

			internal void Append(string text)
			{
				for (int i = 0; i != text.Length; ++i) Append(text[i]);
			}

			internal void InsertFirst(char c)
			{
				if (_length == _chars.Length) Grow(1);
				for (int i = _length; i > 0; --i) _chars[i] = _chars[i - 1];
				_chars[0] = c;
				++_length;
			}

			private void Grow(int additional)
			{
				int needed = _length + additional;
				int capacity = _chars.Length * 2;
				char[] chars = new char[capacity < needed ? needed : capacity];
				Array.Copy(_chars, 0, chars, 0, _length);
				_chars = chars;
			}

			public override string ToString() => new string(_chars, 0, _length);
		}

		/// <summary>
		/// Rounds the digits to the first <paramref name="position"/> ones and drops trailing zeros.
		/// Digits that are already correctly rounded (floating point values with a standard format) are only cut.
		/// </summary>
		private static void RoundNumber(ref NumberBuffer number, int position, bool isCorrectlyRounded)
		{
			char[] digits = number.Digits;

			int i = 0;
			while (i < position && digits[i] != '\0') ++i;

			if (i == position && !isCorrectlyRounded && digits[i] >= '5')
			{
				while (i > 0 && digits[i - 1] == '9') --i;

				if (i > 0)
				{
					digits[i - 1]++;
				}
				else
				{
					number.Scale++;
					digits[0] = '1';
					i = 1;
				}
			}
			else
			{
				while (i > 0 && digits[i - 1] == '0') --i;
			}

			if (i == 0)
			{
				// integers have no negative zero
				if (!number.IsFloat) number.IsNegative = false;
				number.Scale = 0;
			}

			digits[i] = '\0';
			number.Count = i;
		}

		/// <summary>The standard numeric format strings, for the invariant culture.</summary>
		private static void FormatStandard(ref CharBuilder builder, ref NumberBuffer number, char format, int maxDigits)
		{
			bool isCorrectlyRounded = number.IsFloat;

			switch (format)
			{
				case 'C':
				case 'c':
					if (maxDigits < 0) maxDigits = 2;
					RoundNumber(ref number, number.Scale + maxDigits, isCorrectlyRounded);

					// "(\u00A41,234.50)" for negative values
					if (number.IsNegative) builder.Append('(');
					builder.Append('\u00A4');
					FormatFixed(ref builder, ref number, maxDigits, true);
					if (number.IsNegative) builder.Append(')');
					break;

				case 'F':
				case 'f':
					if (maxDigits < 0) maxDigits = 2;
					RoundNumber(ref number, number.Scale + maxDigits, isCorrectlyRounded);
					if (number.IsNegative) builder.Append('-');
					FormatFixed(ref builder, ref number, maxDigits, false);
					break;

				case 'N':
				case 'n':
					if (maxDigits < 0) maxDigits = 2;
					RoundNumber(ref number, number.Scale + maxDigits, isCorrectlyRounded);
					if (number.IsNegative) builder.Append('-');
					FormatFixed(ref builder, ref number, maxDigits, true);
					break;

				case 'E':
				case 'e':
					if (maxDigits < 0) maxDigits = 6;
					maxDigits++;
					RoundNumber(ref number, maxDigits, isCorrectlyRounded);
					if (number.IsNegative) builder.Append('-');
					FormatScientific(ref builder, ref number, maxDigits, format);
					break;

				case 'G':
				case 'g':
				case 'R':
				case 'r':
					if (maxDigits < 1) maxDigits = number.Count;
					RoundNumber(ref number, maxDigits, isCorrectlyRounded);
					if (number.IsNegative) builder.Append('-');
					FormatGeneral(ref builder, ref number, maxDigits, format == 'g' || format == 'r' ? 'e' : 'E');
					break;

				case 'P':
				case 'p':
					if (maxDigits < 0) maxDigits = 2;
					number.Scale += 2;
					RoundNumber(ref number, number.Scale + maxDigits, isCorrectlyRounded);

					// "-12.34 %"
					if (number.IsNegative) builder.Append('-');
					FormatFixed(ref builder, ref number, maxDigits, true);
					builder.Append(' ');
					builder.Append('%');
					break;

				default:
					throw new FormatException("Format specifier was invalid.");
			}
		}

		private static void FormatFixed(ref CharBuilder builder, ref NumberBuffer number, int maxDigits, bool groups)
		{
			char[] digits = number.Digits;
			int position = number.Scale;
			int current = 0;

			if (position > 0)
			{
				do
				{
					builder.Append(digits[current] != '\0' ? digits[current++] : '0');
					--position;

					// groups of three digits
					if (groups && position > 0 && position % 3 == 0) builder.Append(',');
				}
				while (position > 0);
			}
			else
			{
				builder.Append('0');
			}

			if (maxDigits > 0)
			{
				builder.Append('.');
				if (position < 0)
				{
					int zeros = -position < maxDigits ? -position : maxDigits;
					builder.Append('0', zeros);
					maxDigits -= zeros;
				}

				while (maxDigits > 0)
				{
					builder.Append(digits[current] != '\0' ? digits[current++] : '0');
					--maxDigits;
				}
			}
		}

		private static void FormatScientific(ref CharBuilder builder, ref NumberBuffer number, int maxDigits, char exponentCharacter)
		{
			char[] digits = number.Digits;
			int current = 0;

			builder.Append(digits[current] != '\0' ? digits[current++] : '0');

			// E0 has no decimal point
			if (maxDigits != 1) builder.Append('.');
			while (--maxDigits > 0) builder.Append(digits[current] != '\0' ? digits[current++] : '0');

			int exponent = digits[0] == '\0' ? 0 : number.Scale - 1;
			FormatExponent(ref builder, exponent, exponentCharacter, 3, true);
		}

		private static void FormatExponent(ref CharBuilder builder, int value, char exponentCharacter, int minimumDigits, bool positiveSign)
		{
			builder.Append(exponentCharacter);
			if (value < 0)
			{
				builder.Append('-');
				value = -value;
			}
			else if (positiveSign)
			{
				builder.Append('+');
			}

			int count = 1;
			for (int rest = value; rest >= 10; rest /= 10) ++count;
			builder.Append('0', minimumDigits - count);

			int divisor = 1;
			for (int i = 1; i < count; ++i) divisor *= 10;
			for (; divisor != 0; divisor /= 10) builder.Append((char)('0' + value / divisor % 10));
		}

		private static void FormatGeneral(ref CharBuilder builder, ref NumberBuffer number, int maxDigits, char exponentCharacter)
		{
			char[] digits = number.Digits;
			int position = number.Scale;
			int current = 0;
			bool scientific = false;

			if (position > maxDigits || position < -3)
			{
				position = 1;
				scientific = true;
			}

			if (position > 0)
			{
				do
				{
					builder.Append(digits[current] != '\0' ? digits[current++] : '0');
				}
				while (--position > 0);
			}
			else
			{
				builder.Append('0');
			}

			if (digits[current] != '\0' || position < 0)
			{
				builder.Append('.');
				while (position < 0)
				{
					builder.Append('0');
					++position;
				}
				while (digits[current] != '\0') builder.Append(digits[current++]);
			}

			if (scientific) FormatExponent(ref builder, number.Scale - 1, exponentCharacter, 2, true);
		}

		/// <summary>The start of a section of a custom format string ("positive;negative;zero"); 0 when it has no such section.</summary>
		private static int FindSection(string format, int section)
		{
			if (section == 0) return 0;

			int index = 0;
			while (true)
			{
				if (index >= format.Length) return 0;

				char ch = format[index++];
				switch (ch)
				{
					case '\'':
					case '"':
						while (index < format.Length && format[index] != '\0' && format[index++] != ch)
						{
						}
						break;
					case '\\':
						if (index < format.Length && format[index] != '\0') ++index;
						break;
					case ';':
						if (--section != 0) break;
						if (index < format.Length && format[index] != '\0' && format[index] != ';') return index;
						return 0;
					case '\0':
						return 0;
				}
			}
		}

		/// <summary>
		/// Custom numeric format strings: digit placeholders (0 and #), the decimal point, group separators and
		/// number scaling (,), percent and per mille, scientific notation (E+0), literals ('text', "text", \c)
		/// and sections (;). Follows the formatter of .NET step by step.
		/// </summary>
		private static void FormatCustom(ref CharBuilder builder, ref NumberBuffer number, string format)
		{
			char[] digits = number.Digits;
			int digitCount;
			int decimalPosition;
			int firstDigit;
			int lastDigit;
			int digitPosition;
			bool scientific;
			int thousandPosition;
			int thousandCount = 0;
			bool thousandSeparators;
			int scaleAdjust;
			int adjust;
			int source;
			char ch;

			int section = FindSection(format, digits[0] == '\0' ? 2 : (number.IsNegative ? 1 : 0));

			while (true)
			{
				digitCount = 0;
				decimalPosition = -1;
				firstDigit = 0x7FFFFFFF;
				lastDigit = 0;
				scientific = false;
				thousandPosition = -1;
				thousandSeparators = false;
				scaleAdjust = 0;
				source = section;

				// first pass: count the placeholders and find out what the section asks for
				while (source < format.Length && (ch = format[source++]) != '\0' && ch != ';')
				{
					switch (ch)
					{
						case '#':
							digitCount++;
							break;
						case '0':
							if (firstDigit == 0x7FFFFFFF) firstDigit = digitCount;
							digitCount++;
							lastDigit = digitCount;
							break;
						case '.':
							if (decimalPosition < 0) decimalPosition = digitCount;
							break;
						case ',':
							if (digitCount > 0 && decimalPosition < 0)
							{
								if (thousandPosition >= 0)
								{
									if (thousandPosition == digitCount)
									{
										thousandCount++;
										break;
									}
									thousandSeparators = true;
								}
								thousandPosition = digitCount;
								thousandCount = 1;
							}
							break;
						case '%':
							scaleAdjust += 2;
							break;
						case '\u2030':
							scaleAdjust += 3;
							break;
						case '\'':
						case '"':
							while (source < format.Length && format[source] != '\0' && format[source++] != ch)
							{
							}
							break;
						case '\\':
							if (source < format.Length && format[source] != '\0') source++;
							break;
						case 'E':
						case 'e':
							if ((source < format.Length && format[source] == '0')
								|| (source + 1 < format.Length && (format[source] == '+' || format[source] == '-') && format[source + 1] == '0'))
							{
								while (++source < format.Length && format[source] == '0')
								{
								}
								scientific = true;
							}
							break;
					}
				}

				if (decimalPosition < 0) decimalPosition = digitCount;

				if (thousandPosition >= 0)
				{
					// separators directly in front of the decimal point divide the number by 1000 each
					if (thousandPosition == decimalPosition) scaleAdjust -= thousandCount * 3;
					else thousandSeparators = true;
				}

				if (digits[0] != '\0')
				{
					number.Scale += scaleAdjust;
					int position = scientific ? digitCount : number.Scale + digitCount - decimalPosition;
					RoundNumber(ref number, position, false);
					if (digits[0] == '\0')
					{
						// rounded to zero: use the section for zero when there is one
						source = FindSection(format, 2);
						if (source != section)
						{
							section = source;
							continue;
						}
					}
				}
				else
				{
					if (!number.IsFloat) number.IsNegative = false;
					number.Scale = 0;
				}

				break;
			}

			firstDigit = firstDigit < decimalPosition ? decimalPosition - firstDigit : 0;
			lastDigit = lastDigit > decimalPosition ? decimalPosition - lastDigit : 0;
			if (scientific)
			{
				digitPosition = decimalPosition;
				adjust = 0;
			}
			else
			{
				digitPosition = number.Scale > decimalPosition ? number.Scale : decimalPosition;
				adjust = number.Scale - decimalPosition;
			}
			source = section;

			// The positions (counted from the decimal point) behind which a group separator goes, largest last:
			// the digits are written front to back.
			int[]? separatorPositions = null;
			int separatorIndex = -1;
			if (thousandSeparators)
			{
				separatorPositions = new int[4];
				int groupTotal = 3;
				int totalDigits = digitPosition + (adjust < 0 ? adjust : 0);
				int numberOfDigits = firstDigit > totalDigits ? firstDigit : totalDigits;
				while (numberOfDigits > groupTotal)
				{
					++separatorIndex;
					if (separatorIndex >= separatorPositions.Length) Array.Resize(ref separatorPositions, separatorPositions.Length * 2);
					separatorPositions[separatorIndex] = groupTotal;
					groupTotal += 3;
				}
			}

			// A negative number that is formatted with the first section because there is no section for negative
			// numbers gets a sign. For a number that is zero after rounding (only floating point numbers keep
			// their sign then) the sign is only written when the section produces any text.
			bool signPending = number.IsNegative && section == 0 && FindSection(format, 1) == 0;
			if (signPending && digits[0] != '\0')
			{
				builder.Append('-');
				signPending = false;
			}

			bool decimalWritten = false;
			int current = 0;

			while (source < format.Length && (ch = format[source++]) != '\0' && ch != ';')
			{
				if (adjust > 0)
				{
					switch (ch)
					{
						case '#':
						case '0':
						case '.':
							// more digits in front of the decimal point than placeholders: they all go here
							while (adjust > 0)
							{
								builder.Append(digits[current] != '\0' ? digits[current++] : '0');
								if (thousandSeparators && digitPosition > 1 && separatorIndex >= 0)
								{
									if (digitPosition == separatorPositions![separatorIndex] + 1)
									{
										builder.Append(',');
										separatorIndex--;
									}
								}
								digitPosition--;
								adjust--;
							}
							break;
					}
				}

				switch (ch)
				{
					case '#':
					case '0':
					{
						if (adjust < 0)
						{
							adjust++;
							ch = digitPosition <= firstDigit ? '0' : '\0';
						}
						else
						{
							ch = digits[current] != '\0' ? digits[current++] : (digitPosition > lastDigit ? '0' : '\0');
						}

						if (ch != '\0')
						{
							builder.Append(ch);
							if (thousandSeparators && digitPosition > 1 && separatorIndex >= 0)
							{
								if (digitPosition == separatorPositions![separatorIndex] + 1)
								{
									builder.Append(',');
									separatorIndex--;
								}
							}
						}

						digitPosition--;
						break;
					}
					case '.':
					{
						// repeated decimal points are not written
						if (digitPosition != 0 || decimalWritten) break;

						// the format has zeros behind the decimal point, or there are digits left for it
						if (lastDigit < 0 || (decimalPosition < digitCount && digits[current] != '\0'))
						{
							builder.Append('.');
							decimalWritten = true;
						}
						break;
					}
					case '\u2030':
						builder.Append('\u2030');
						break;
					case '%':
						builder.Append('%');
						break;
					case ',':
						break;
					case '\'':
					case '"':
						while (source < format.Length && format[source] != '\0' && format[source] != ch) builder.Append(format[source++]);
						if (source < format.Length && format[source] != '\0') source++;
						break;
					case '\\':
						if (source < format.Length && format[source] != '\0') builder.Append(format[source++]);
						break;
					case 'E':
					case 'e':
					{
						bool positiveSign = false;
						int exponentDigits = 0;
						if (scientific)
						{
							if (source < format.Length && format[source] == '0')
							{
								// E0 is written like E-0
								exponentDigits++;
							}
							else if (source + 1 < format.Length && format[source] == '+' && format[source + 1] == '0')
							{
								positiveSign = true;
							}
							else if (source + 1 < format.Length && format[source] == '-' && format[source + 1] == '0')
							{
								// the sign is only written for negative exponents
							}
							else
							{
								builder.Append(ch);
								break;
							}

							while (++source < format.Length && format[source] == '0') exponentDigits++;
							if (exponentDigits > 10) exponentDigits = 10;

							int exponent = digits[0] == '\0' ? 0 : number.Scale - decimalPosition;
							FormatExponent(ref builder, exponent, ch, exponentDigits, positiveSign);
							scientific = false;
						}
						else
						{
							// not an exponent: the characters are literals
							builder.Append(ch);
							if (source < format.Length)
							{
								if (format[source] == '+' || format[source] == '-') builder.Append(format[source++]);
								while (source < format.Length && format[source] == '0') builder.Append(format[source++]);
							}
						}
						break;
					}
					default:
						builder.Append(ch);
						break;
				}
			}

			if (signPending && builder.Length > 0) builder.InsertFirst('-');
		}

		// ---- parsing ----
		//
		// Deviation from .NET: the invariant culture is the only one, so the signs are '+' and '-', the decimal
		// point is '.', the group separator is ',' and the currency symbol is U+00A4.

		private const int ParseOk = 0;
		private const int ParseFailed = 1;
		private const int ParseOverflow = 2;

		private static bool IsWhite(char c) => c == ' ' || (c >= '\t' && c <= '\r');

		/// <summary>Parses a signed integer of the given width; false when the text is not a number or does not fit.</summary>
		internal static bool TryParseSigned(ReadOnlySpan<char> text, NumberStyles styles, int bits, out long result)
		{
			return ParseSignedCore(text, styles, bits, out result) == ParseOk;
		}

		/// <summary>Parses a signed integer of the given width; throws FormatException or OverflowException.</summary>
		/// <param name="typeDescription">The type as the message of the OverflowException names it ("an Int32").</param>
		internal static long ParseSigned(ReadOnlySpan<char> text, NumberStyles styles, int bits, string typeDescription)
		{
			int status = ParseSignedCore(text, styles, bits, out long result);
			if (status != ParseOk) ThrowParseFailure(status, text, typeDescription);
			return result;
		}

		internal static bool TryParseUnsigned(ReadOnlySpan<char> text, NumberStyles styles, int bits, out ulong result)
		{
			return ParseUnsignedCore(text, styles, bits, out result) == ParseOk;
		}

		internal static ulong ParseUnsigned(ReadOnlySpan<char> text, NumberStyles styles, int bits, string typeDescription)
		{
			int status = ParseUnsignedCore(text, styles, bits, out ulong result);
			if (status != ParseOk) ThrowParseFailure(status, text, typeDescription);
			return result;
		}

		private static void ThrowParseFailure(int status, ReadOnlySpan<char> text, string typeDescription)
		{
			if (status == ParseOverflow) throw new OverflowException("Value was either too large or too small for " + typeDescription + ".");
			throw new FormatException("The input string '" + new string(text) + "' was not in a correct format.");
		}

		private static void CheckStyles(NumberStyles styles, bool integer)
		{
			const NumberStyles all = NumberStyles.Any | NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier;
			if ((styles & ~all) != 0) throw new ArgumentException("An undefined NumberStyles value is being used.", "style");

			if ((styles & (NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier)) != 0)
			{
				// hexadecimal and binary numbers are digits only, and only integers can be written that way
				if (!integer) throw new ArgumentException("The number style AllowHexSpecifier is not supported on floating point data types.");
				if ((styles & ~NumberStyles.HexNumber) != 0 && (styles & ~NumberStyles.BinaryNumber) != 0)
				{
					throw new ArgumentException("With the AllowHexSpecifier or AllowBinarySpecifier bit set in the enum bit field, the only other valid bits that can be combined into the enum value must be AllowLeadingWhite and AllowTrailingWhite.", "style");
				}
			}
		}

		private static int ParseSignedCore(ReadOnlySpan<char> text, NumberStyles styles, int bits, out long result)
		{
			result = 0;
			CheckStyles(styles, true);

			int status;
			ulong magnitude;
			if ((styles & (NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier)) != 0)
			{
				// the digits are the bits of the value: FFFFFFFF is -1 for an int
				status = ParseRadix(text, styles, (styles & NumberStyles.AllowHexSpecifier) != 0 ? 4 : 1, out magnitude);
				if (status != ParseOk) return status;
				if (bits < 64)
				{
					if (magnitude >> bits != 0) return ParseOverflow;
					result = (long)(magnitude << (64 - bits)) >> (64 - bits);
				}
				else
				{
					result = (long)magnitude;
				}
				return ParseOk;
			}

			bool negative;
			if ((styles & ~NumberStyles.Integer) == 0) status = ParseDecimal(text, styles, out negative, out magnitude);
			else status = ParseGeneral(text, styles, out negative, out magnitude);
			if (status != ParseOk) return status;

			// the magnitude of the smallest value of the type
			ulong limit = 1ul << (bits - 1);
			if (negative)
			{
				if (magnitude > limit) return ParseOverflow;
				result = (long)(0ul - magnitude);
			}
			else
			{
				if (magnitude > limit - 1ul) return ParseOverflow;
				result = (long)magnitude;
			}
			return ParseOk;
		}

		private static int ParseUnsignedCore(ReadOnlySpan<char> text, NumberStyles styles, int bits, out ulong result)
		{
			result = 0;
			CheckStyles(styles, true);

			int status;
			ulong magnitude;
			if ((styles & (NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier)) != 0)
			{
				status = ParseRadix(text, styles, (styles & NumberStyles.AllowHexSpecifier) != 0 ? 4 : 1, out magnitude);
			}
			else
			{
				bool negative;
				if ((styles & ~NumberStyles.Integer) == 0) status = ParseDecimal(text, styles, out negative, out magnitude);
				else status = ParseGeneral(text, styles, out negative, out magnitude);

				// "-0" is a number without a sign
				if (status == ParseOk && negative && magnitude != 0) status = ParseOverflow;
			}
			if (status != ParseOk) return status;

			if (bits < 64 && magnitude >> bits != 0) return ParseOverflow;
			result = magnitude;
			return ParseOk;
		}

		/// <summary>[white space][sign]digits[white space], the common form of an integer.</summary>
		private static int ParseDecimal(ReadOnlySpan<char> text, NumberStyles styles, out bool negative, out ulong magnitude)
		{
			negative = false;
			magnitude = 0;

			int index = 0;
			int length = text.Length;
			if ((styles & NumberStyles.AllowLeadingWhite) != 0)
			{
				while (index < length && IsWhite(text[index])) ++index;
			}
			if (index == length) return ParseFailed;

			if ((styles & NumberStyles.AllowLeadingSign) != 0)
			{
				if (text[index] == '-')
				{
					negative = true;
					++index;
				}
				else if (text[index] == '+')
				{
					++index;
				}
			}

			int start = index;
			bool overflow = false;
			while (index < length)
			{
				uint digit = (uint)(text[index] - '0');
				if (digit > 9u) break;

				// 1844674407370955161 is ulong.MaxValue / 10, and ulong.MaxValue ends in 5
				if (magnitude > 1844674407370955161ul || (magnitude == 1844674407370955161ul && digit > 5u)) overflow = true;
				else magnitude = magnitude * 10ul + digit;
				++index;
			}
			if (index == start) return ParseFailed;

			if ((styles & NumberStyles.AllowTrailingWhite) != 0)
			{
				while (index < length && IsWhite(text[index])) ++index;
			}

			// like .NET, zero characters at the end are ignored
			while (index < length && text[index] == '\0') ++index;
			if (index != length) return ParseFailed;

			return overflow ? ParseOverflow : ParseOk;
		}

		/// <summary>[white space]digits[white space] in base 16 (4 bits per digit) or 2 (1 bit per digit).</summary>
		private static int ParseRadix(ReadOnlySpan<char> text, NumberStyles styles, int bitsPerDigit, out ulong value)
		{
			value = 0;

			int index = 0;
			int length = text.Length;
			if ((styles & NumberStyles.AllowLeadingWhite) != 0)
			{
				while (index < length && IsWhite(text[index])) ++index;
			}

			int start = index;
			bool overflow = false;
			while (index < length)
			{
				int digit = HexDigitValue(text[index]);
				if (digit < 0 || digit >= 1 << bitsPerDigit) break;

				if (value >> (64 - bitsPerDigit) != 0) overflow = true;
				else value = (value << bitsPerDigit) | (uint)digit;
				++index;
			}
			if (index == start) return ParseFailed;

			if ((styles & NumberStyles.AllowTrailingWhite) != 0)
			{
				while (index < length && IsWhite(text[index])) ++index;
			}
			while (index < length && text[index] == '\0') ++index;
			if (index != length) return ParseFailed;

			return overflow ? ParseOverflow : ParseOk;
		}

		/// <summary>The value of a hexadecimal digit, -1 when the character is none.</summary>
		internal static int HexDigitValue(char c)
		{
			if (c >= '0' && c <= '9') return c - '0';
			if (c >= 'a' && c <= 'f') return c - 'a' + 10;
			if (c >= 'A' && c <= 'F') return c - 'A' + 10;
			return -1;
		}

		/// <summary>An integer written with elements beyond a sign: group separators, a decimal point, an exponent, ...</summary>
		private static int ParseGeneral(ReadOnlySpan<char> text, NumberStyles styles, out bool negative, out ulong magnitude)
		{
			negative = false;
			magnitude = 0;

			NumberBuffer number = default;
			if (!TryParseNumber(text, styles, ref number, 40)) return ParseFailed;
			negative = number.IsNegative;

			// digits behind the decimal point that are not zero, or more digits than any integer has
			if (number.Count > number.Scale || number.HasNonZeroTail || number.Scale > 20) return ParseOverflow;

			for (int i = 0; i != number.Scale; ++i)
			{
				uint digit = i < number.Count ? (uint)(number.Digits[i] - '0') : 0u;
				if (magnitude > 1844674407370955161ul || (magnitude == 1844674407370955161ul && digit > 5u)) return ParseOverflow;
				magnitude = magnitude * 10ul + digit;
			}
			return ParseOk;
		}

		/// <summary>
		/// Reads a number in the general form
		/// [white space][sign or (][currency symbol]digits[,digits][.digits][E[sign]digits][sign or )][white space]
		/// as far as the styles allow its parts. The digits are stored without leading and trailing zeros.
		/// </summary>
		private static bool TryParseNumber(ReadOnlySpan<char> text, NumberStyles styles, ref NumberBuffer number, int maximumDigits)
		{
			char[] digits = new char[(text.Length < maximumDigits ? text.Length : maximumDigits) + 2];
			int count = 0;
			int scale = 0;
			bool negative = false;
			bool signSeen = false;
			bool parentheses = false;
			bool tail = false;

			int index = 0;
			int length = text.Length;

			if ((styles & NumberStyles.AllowLeadingWhite) != 0)
			{
				while (index < length && IsWhite(text[index])) ++index;
			}

			if (index < length)
			{
				char c = text[index];
				if ((styles & NumberStyles.AllowLeadingSign) != 0 && (c == '-' || c == '+'))
				{
					negative = c == '-';
					signSeen = true;
					++index;
				}
				else if ((styles & NumberStyles.AllowParentheses) != 0 && c == '(')
				{
					negative = true;
					signSeen = true;
					parentheses = true;
					++index;
				}
			}

			if ((styles & NumberStyles.AllowCurrencySymbol) != 0 && index < length && text[index] == '\u00A4')
			{
				++index;
				if ((styles & NumberStyles.AllowLeadingWhite) != 0)
				{
					while (index < length && IsWhite(text[index])) ++index;
				}
			}

			bool anyDigits = false;
			bool decimalPoint = false;
			while (index < length)
			{
				char c = text[index];
				if (c >= '0' && c <= '9')
				{
					anyDigits = true;
					if (count == 0 && c == '0')
					{
						// leading zeros: behind the decimal point they move the first digit to the right
						if (decimalPoint) --scale;
					}
					else
					{
						if (count < maximumDigits) digits[count++] = c;
						else if (c != '0') tail = true;
						if (!decimalPoint) ++scale;
					}
				}
				else if (c == '.' && (styles & NumberStyles.AllowDecimalPoint) != 0 && !decimalPoint)
				{
					decimalPoint = true;
				}
				else if (c == ',' && (styles & NumberStyles.AllowThousands) != 0 && !decimalPoint && anyDigits)
				{
					// group separators can stand anywhere between the digits in front of the decimal point
				}
				else
				{
					break;
				}
				++index;
			}
			if (!anyDigits) return false;

			if ((styles & NumberStyles.AllowExponent) != 0 && index < length && (text[index] == 'E' || text[index] == 'e'))
			{
				// only an exponent when digits follow
				int next = index + 1;
				bool negativeExponent = false;
				if (next < length && (text[next] == '+' || text[next] == '-'))
				{
					negativeExponent = text[next] == '-';
					++next;
				}

				if (next < length && text[next] >= '0' && text[next] <= '9')
				{
					int exponent = 0;
					while (next < length && text[next] >= '0' && text[next] <= '9')
					{
						// far beyond what any type can hold; the digits still have to be read
						if (exponent < 100000) exponent = exponent * 10 + (text[next] - '0');
						++next;
					}
					scale += negativeExponent ? -exponent : exponent;
					index = next;
				}
			}

			if ((styles & NumberStyles.AllowTrailingWhite) != 0)
			{
				while (index < length && IsWhite(text[index])) ++index;
			}

			if (index < length)
			{
				char c = text[index];
				if (parentheses)
				{
					if (c != ')') return false;
					parentheses = false;
					++index;
				}
				else if ((styles & NumberStyles.AllowTrailingSign) != 0 && !signSeen && (c == '-' || c == '+'))
				{
					negative = c == '-';
					++index;
				}

				if ((styles & NumberStyles.AllowTrailingWhite) != 0)
				{
					while (index < length && IsWhite(text[index])) ++index;
				}
			}
			if (parentheses) return false;

			while (index < length && text[index] == '\0') ++index;
			if (index != length) return false;

			number.DecimalPlaces = count - scale;
			while (count > 0 && digits[count - 1] == '0') --count;
			digits[count] = '\0';

			number.Digits = digits;
			number.Count = count;
			number.Scale = count == 0 ? 0 : scale;
			number.IsNegative = negative;
			number.HasNonZeroTail = tail;
			return true;
		}

		// ---- decimal numbers ----

		/// <summary>
		/// A decimal with a standard or custom numeric format string.
		/// </summary>
		/// <param name="digits">The digits of its integer without leading zeros (none for zero), followed by a '\0'.</param>
		/// <param name="decimals">How many of the digits are behind the decimal point.</param>
		internal static string FormatDecimal(bool negative, char[] digits, int count, int decimals, string? format)
		{
			int precision = -1;
			char specifier = format == null ? 'G' : ParseFormatSpecifier(format, out precision);
			if (specifier == 'R' || specifier == 'r') specifier = (char)(specifier - ('R' - 'G'));
			if (count == 0) negative = false;

			var builder = new CharBuilder(count + decimals + 4);
			if ((specifier == 'G' || specifier == 'g') && precision == -1)
			{
				// every digit, zeros at the end included, and never in scientific notation
				int whole = count - decimals;
				if (negative) builder.Append('-');
				if (whole > 0)
				{
					for (int i = 0; i < whole; ++i) builder.Append(digits[i]);
				}
				else
				{
					builder.Append('0');
				}

				if (decimals > 0)
				{
					builder.Append('.');
					builder.Append('0', -whole);
					for (int i = whole > 0 ? whole : 0; i < count; ++i) builder.Append(digits[i]);
				}
				return builder.ToString();
			}

			NumberBuffer number = default;
			number.Digits = digits;
			number.Count = count;
			number.Scale = count == 0 ? 0 : count - decimals;
			number.IsNegative = negative;

			if (specifier != '\0') FormatStandard(ref builder, ref number, specifier, precision);
			else FormatCustom(ref builder, ref number, format!);
			return builder.ToString();
		}

		/// <summary>
		/// Reads the digits of a decimal number: the value is 0.digits * 10^pointPosition.
		/// </summary>
		/// <param name="decimalPlaces">How many of the digits that were written, zeros at the end included, are behind the decimal point.</param>
		/// <param name="tail">Digits other than zero were left out behind the ones returned.</param>
		internal static bool TryParseDecimalDigits(ReadOnlySpan<char> text, NumberStyles styles, out char[] digits, out int count, out int pointPosition, out int decimalPlaces, out bool negative, out bool tail)
		{
			CheckStyles(styles, false);

			NumberBuffer number = default;
			if (!TryParseNumber(text, styles, ref number, 30))
			{
				digits = Array.Empty<char>();
				count = 0;
				pointPosition = 0;
				decimalPlaces = 0;
				negative = false;
				tail = false;
				return false;
			}

			digits = number.Digits;
			count = number.Count;
			pointPosition = number.Scale;
			decimalPlaces = number.DecimalPlaces;
			negative = number.IsNegative;
			tail = number.HasNonZeroTail;
			return true;
		}

		// ---- parsing floating point numbers ----

		internal static bool TryParseDouble(ReadOnlySpan<char> text, NumberStyles styles, out double result)
		{
			CheckStyles(styles, false);

			NumberBuffer number = default;
			if (!TryParseNumber(text, styles, ref number, 800))
			{
				int symbol = ParseSymbol(text);
				result = symbol == 1 ? double.PositiveInfinity : (symbol == 2 ? double.NegativeInfinity : (symbol == 3 ? double.NaN : 0.0));
				return symbol != 0;
			}

			ulong bits = NumberToFloatingPointBits(ref number, 53, 11);
			if (number.IsNegative) bits |= 1ul << 63;
			result = BitConverter.Int64BitsToDouble((long)bits);
			return true;
		}

		internal static bool TryParseSingle(ReadOnlySpan<char> text, NumberStyles styles, out float result)
		{
			CheckStyles(styles, false);

			NumberBuffer number = default;
			if (!TryParseNumber(text, styles, ref number, 800))
			{
				int symbol = ParseSymbol(text);
				result = symbol == 1 ? float.PositiveInfinity : (symbol == 2 ? float.NegativeInfinity : (symbol == 3 ? float.NaN : 0.0f));
				return symbol != 0;
			}

			uint bits = (uint)NumberToFloatingPointBits(ref number, 24, 8);
			if (number.IsNegative) bits |= 1u << 31;
			result = BitConverter.Int32BitsToSingle((int)bits);
			return true;
		}

		internal static double ParseDouble(ReadOnlySpan<char> text, NumberStyles styles)
		{
			if (!TryParseDouble(text, styles, out double result)) ThrowParseFailure(ParseFailed, text, "");
			return result;
		}

		internal static float ParseSingle(ReadOnlySpan<char> text, NumberStyles styles)
		{
			if (!TryParseSingle(text, styles, out float result)) ThrowParseFailure(ParseFailed, text, "");
			return result;
		}

		/// <summary>Infinity (1), -Infinity (2) and NaN (3) in any case, with white space around them; 0 for anything else.</summary>
		private static int ParseSymbol(ReadOnlySpan<char> text)
		{
			int start = 0;
			int end = text.Length;
			while (start < end && char.IsWhiteSpace(text[start])) ++start;
			while (end > start && char.IsWhiteSpace(text[end - 1])) --end;
			text = text.Slice(start, end - start);

			if (EqualsIgnoreCase(text, "Infinity")) return 1;
			if (EqualsIgnoreCase(text, "-Infinity")) return 2;
			if (EqualsIgnoreCase(text, "NaN")) return 3;
			if (EqualsIgnoreCase(text, "+Infinity")) return 1;
			if (EqualsIgnoreCase(text, "+NaN") || EqualsIgnoreCase(text, "-NaN")) return 3;
			return 0;
		}

		private static bool EqualsIgnoreCase(ReadOnlySpan<char> text, string symbol)
		{
			if (text.Length != symbol.Length) return false;
			for (int i = 0; i != symbol.Length; ++i)
			{
				if (char.ToUpperInvariant(text[i]) != char.ToUpperInvariant(symbol[i])) return false;
			}
			return true;
		}

		/// <summary>
		/// The bits (without the sign) of the floating point value closest to a decimal number, halfway cases
		/// going to the even mantissa: the IEEE 754 conversion .NET performs.
		///
		/// The number is a fraction of two integers, which are divided with as many bits as the mantissa needs
		/// plus enough to round. Like the formatting code this only uses integers, so the result does not depend
		/// on how the target rounds floating point operations.
		/// </summary>
		/// <param name="precision">Bits of the mantissa including the implicit one: 53 for double, 24 for float.</param>
		/// <param name="exponentBits">Bits of the exponent: 11 for double, 8 for float.</param>
		private static ulong NumberToFloatingPointBits(ref NumberBuffer number, int precision, int exponentBits)
		{
			int count = number.Count;
			if (count == 0) return 0;

			int maximumBiasedExponent = (1 << exponentBits) - 1;
			int bias = maximumBiasedExponent >> 1;
			int minimumExponent = 1 - bias;
			ulong infinity = (ulong)maximumBiasedExponent << (precision - 1);

			// far outside of what even a double holds
			if (number.Scale > 400) return infinity;
			if (number.Scale < -400) return 0;

			// the value is the digits read as an integer, times 10^exponent10
			int exponent10 = number.Scale - count;
			int digitBits = count * 10 / 3 + 4;
			int powerBits = (exponent10 < 0 ? -exponent10 : exponent10) * 10 / 3 + 4;
			int size = (digitBits + powerBits + 192) / 32 + 1;
			uint[] numerator = new uint[size];
			uint[] denominator = new uint[size];

			char[] digits = number.Digits;
			for (int i = 0; i < count;)
			{
				// nine digits at a time
				uint chunk = 0;
				uint factor = 1;
				for (int j = 0; j < 9 && i < count; ++j, ++i)
				{
					chunk = chunk * 10 + (uint)(digits[i] - '0');
					factor *= 10;
				}
				BigMultiplyAdd(numerator, factor, chunk);
			}

			denominator[0] = 1;
			if (exponent10 > 0) BigMultiplyPow10(numerator, exponent10);
			else if (exponent10 < 0) BigMultiplyPow10(denominator, -exponent10);

			// scale the fraction so that the integer part of the quotient has 62 or 63 bits
			int shift = 62 - (BigBitLength(numerator) - BigBitLength(denominator));
			if (shift > 0) BigShiftLeft(numerator, shift);
			else if (shift < 0) BigShiftLeft(denominator, -shift);

			// long division, one bit at a time
			BigShiftLeft(denominator, 63);
			ulong quotient = 0;
			for (int bit = 63; bit >= 0; --bit)
			{
				if (BigCompare(numerator, denominator) >= 0)
				{
					BigSubtract(numerator, denominator);
					quotient |= 1ul << bit;
				}
				if (bit != 0) BigShiftRightOne(denominator);
			}
			bool sticky = number.HasNonZeroTail || !BigIsZero(numerator);

			// the value is quotient / 2^shift (and a bit more when sticky is set), in [2^exponent, 2^(exponent + 1))
			int quotientBits = 64 - LeadingZeroCount(quotient);
			int exponent = quotientBits - 1 - shift;

			// the bits of the quotient below one unit in the last place of the result; more for subnormal values
			int unitExponent = (exponent < minimumExponent ? minimumExponent : exponent) - (precision - 1);
			int drop = unitExponent + shift;

			ulong mantissa = 0;
			if (drop < 64)
			{
				mantissa = quotient >> drop;
				ulong rest = quotient & ((1ul << drop) - 1ul);
				ulong half = 1ul << (drop - 1);
				if (rest > half || (rest == half && (sticky || (mantissa & 1ul) != 0))) ++mantissa;
			}

			// subnormal values have no implicit bit; one that rounds up to the smallest normal value comes out right as it is
			if (exponent < minimumExponent) return mantissa;

			// a mantissa that was rounded up to the next power of two carries into the exponent
			ulong bits = ((ulong)(exponent + bias) << (precision - 1)) + (mantissa - (1ul << (precision - 1)));
			return bits >= infinity ? infinity : bits;
		}

		// ---- exact fused multiply-add ----

		/// <summary>
		/// x * y + z computed exactly and rounded once, on the bits of finite values of which x and y are not
		/// zero. C89 has no fma function, so this is done with integers: the 128 bit product of the mantissas and
		/// the mantissa of z are added exactly (bits that are shifted out are kept as a sticky bit) and the sum is
		/// rounded to the nearest value, halfway cases to the even mantissa.
		/// </summary>
		/// <param name="precision">Bits of the mantissa including the implicit one: 53 for double, 24 for float.</param>
		/// <param name="exponentBits">Bits of the exponent: 11 for double, 8 for float.</param>
		internal static ulong FusedMultiplyAdd(ulong x, ulong y, ulong z, int precision, int exponentBits)
		{
			int maximumBiasedExponent = (1 << exponentBits) - 1;
			int bias = maximumBiasedExponent >> 1;
			int minimumExponent = 1 - bias;
			int signShift = precision - 1 + exponentBits;
			ulong fractionMask = (1ul << (precision - 1)) - 1ul;
			ulong signMask = 1ul << signShift;

			// every value is mantissa * 2^exponent
			int exponentX = (int)(x >> (precision - 1)) & maximumBiasedExponent;
			int exponentY = (int)(y >> (precision - 1)) & maximumBiasedExponent;
			int exponentZ = (int)(z >> (precision - 1)) & maximumBiasedExponent;
			ulong mantissaX = exponentX == 0 ? x & fractionMask : (x & fractionMask) | (1ul << (precision - 1));
			ulong mantissaY = exponentY == 0 ? y & fractionMask : (y & fractionMask) | (1ul << (precision - 1));
			ulong mantissaZ = exponentZ == 0 ? z & fractionMask : (z & fractionMask) | (1ul << (precision - 1));
			if (exponentX == 0) exponentX = 1;
			if (exponentY == 0) exponentY = 1;
			if (exponentZ == 0) exponentZ = 1;

			bool negativeProduct = ((x ^ y) & signMask) != 0;
			bool negativeZ = (z & signMask) != 0;

			// the product, moved up so that its highest bit is bit 125: two bits are left for the sum
			Multiply64(mantissaX, mantissaY, out ulong productHigh, out ulong productLow);
			int productShift = (productHigh != 0 ? LeadingZeroCount(productHigh) : 64 + LeadingZeroCount(productLow)) - 2;
			ShiftLeft128(ref productHigh, ref productLow, productShift);
			int exponent = exponentX + exponentY - 2 * (bias + precision - 1) - productShift;

			ulong sumHigh = productHigh;
			ulong sumLow = productLow;
			bool negative = negativeProduct;

			if (mantissaZ != 0)
			{
				ulong addendHigh = 0;
				ulong addendLow = mantissaZ;
				int addendShift = 64 + LeadingZeroCount(mantissaZ) - 2;
				ShiftLeft128(ref addendHigh, ref addendLow, addendShift);
				int addendExponent = exponentZ - (bias + precision - 1) - addendShift;

				// Bring the smaller one to the exponent of the larger one. Whatever is shifted out is kept as the
				// lowest bit; the other operand ends in zeros, so the sum is then odd and cannot be mistaken
				// for a halfway case or an exact result when it is rounded.
				if (exponent >= addendExponent)
				{
					ShiftRightSticky128(ref addendHigh, ref addendLow, exponent - addendExponent);
				}
				else
				{
					ShiftRightSticky128(ref productHigh, ref productLow, addendExponent - exponent);
					exponent = addendExponent;
				}

				if (negativeProduct == negativeZ)
				{
					sumLow = productLow + addendLow;
					sumHigh = productHigh + addendHigh + (sumLow < productLow ? 1ul : 0ul);
				}
				else if (productHigh > addendHigh || (productHigh == addendHigh && productLow >= addendLow))
				{
					sumLow = productLow - addendLow;
					sumHigh = productHigh - addendHigh - (productLow < addendLow ? 1ul : 0ul);
				}
				else
				{
					sumLow = addendLow - productLow;
					sumHigh = addendHigh - productHigh - (addendLow < productLow ? 1ul : 0ul);
					negative = negativeZ;
				}

				// an exact zero is positive when rounding to nearest
				if ((sumHigh | sumLow) == 0) return 0;
			}

			// the sum is in [2^resultExponent, 2^(resultExponent + 1))
			int highestBit = sumHigh != 0 ? 127 - LeadingZeroCount(sumHigh) : 63 - LeadingZeroCount(sumLow);
			int resultExponent = highestBit + exponent;

			// the bits of the sum below one unit in the last place of the result; more for subnormal values
			int unitExponent = (resultExponent < minimumExponent ? minimumExponent : resultExponent) - (precision - 1);
			int drop = unitExponent - exponent;

			ulong mantissa;
			if (drop <= 0)
			{
				// few bits are left after a cancellation: the sum is exact
				mantissa = sumLow << -drop;
			}
			else if (drop >= 128)
			{
				mantissa = 0;
			}
			else
			{
				// what is dropped, moved to the top of 128 bits, is compared with one half
				ulong restHigh = sumHigh;
				ulong restLow = sumLow;
				ShiftLeft128(ref restHigh, ref restLow, 128 - drop);

				ulong keptHigh = sumHigh;
				ulong keptLow = sumLow;
				ShiftRight128(ref keptHigh, ref keptLow, drop);
				mantissa = keptLow;

				const ulong half = 1ul << 63;
				if (restHigh > half || (restHigh == half && (restLow != 0 || (mantissa & 1ul) != 0))) ++mantissa;
			}

			ulong bits;
			if (resultExponent < minimumExponent)
			{
				bits = mantissa;
			}
			else
			{
				ulong infinity = (ulong)maximumBiasedExponent << (precision - 1);
				bits = ((ulong)(resultExponent + bias) << (precision - 1)) + (mantissa - (1ul << (precision - 1)));
				if (bits >= infinity) bits = infinity;
			}
			return negative ? bits | signMask : bits;
		}

		private static void Multiply64(ulong a, ulong b, out ulong high, out ulong low)
		{
			ulong aLow = (uint)a;
			ulong aHigh = a >> 32;
			ulong bLow = (uint)b;
			ulong bHigh = b >> 32;
			ulong lowLow = aLow * bLow;
			ulong middle = aHigh * bLow + (lowLow >> 32);
			ulong middleLow = aLow * bHigh + (uint)middle;
			high = aHigh * bHigh + (middle >> 32) + (middleLow >> 32);
			low = (middleLow << 32) | (uint)lowLow;
		}

		/// <summary>Shifts by 0 to 128 bits.</summary>
		private static void ShiftLeft128(ref ulong high, ref ulong low, int count)
		{
			if (count >= 128)
			{
				high = 0;
				low = 0;
			}
			else if (count >= 64)
			{
				high = low << (count - 64);
				low = 0;
			}
			else if (count > 0)
			{
				high = (high << count) | (low >> (64 - count));
				low <<= count;
			}
		}

		/// <summary>Shifts by 0 to 127 bits.</summary>
		private static void ShiftRight128(ref ulong high, ref ulong low, int count)
		{
			if (count >= 64)
			{
				low = high >> (count - 64);
				high = 0;
			}
			else if (count > 0)
			{
				low = (low >> count) | (high << (64 - count));
				high >>= count;
			}
		}

		/// <summary>Shifts by any number of bits; the lowest bit of the result is set when a set bit was shifted out.</summary>
		private static void ShiftRightSticky128(ref ulong high, ref ulong low, int count)
		{
			if (count <= 0) return;

			bool lost;
			if (count >= 128)
			{
				lost = (high | low) != 0;
				high = 0;
				low = 0;
			}
			else if (count >= 64)
			{
				lost = low != 0 || (count > 64 && high << (128 - count) != 0);
				low = high >> (count - 64);
				high = 0;
			}
			else
			{
				lost = low << (64 - count) != 0;
				low = (low >> count) | (high << (64 - count));
				high >>= count;
			}
			if (lost) low |= 1ul;
		}

		// ---- bit counting ----
		// Counterparts of System.Numerics.BitOperations, in plain C# so that they work on every target.

		internal static int LeadingZeroCount(uint value)
		{
			if (value == 0) return 32;

			int count = 0;
			if ((value & 0xFFFF0000u) == 0) { count += 16; value <<= 16; }
			if ((value & 0xFF000000u) == 0) { count += 8; value <<= 8; }
			if ((value & 0xF0000000u) == 0) { count += 4; value <<= 4; }
			if ((value & 0xC0000000u) == 0) { count += 2; value <<= 2; }
			if ((value & 0x80000000u) == 0) count += 1;
			return count;
		}

		internal static int LeadingZeroCount(ulong value)
		{
			uint high = (uint)(value >> 32);
			return high != 0 ? LeadingZeroCount(high) : 32 + LeadingZeroCount((uint)value);
		}

		internal static int TrailingZeroCount(uint value)
		{
			if (value == 0) return 32;

			int count = 0;
			if ((value & 0x0000FFFFu) == 0) { count += 16; value >>= 16; }
			if ((value & 0x000000FFu) == 0) { count += 8; value >>= 8; }
			if ((value & 0x0000000Fu) == 0) { count += 4; value >>= 4; }
			if ((value & 0x00000003u) == 0) { count += 2; value >>= 2; }
			if ((value & 0x00000001u) == 0) count += 1;
			return count;
		}

		internal static int TrailingZeroCount(ulong value)
		{
			uint low = (uint)value;
			return low != 0 ? TrailingZeroCount(low) : 32 + TrailingZeroCount((uint)(value >> 32));
		}

		internal static int PopCount(uint value)
		{
			value -= (value >> 1) & 0x55555555u;
			value = (value & 0x33333333u) + ((value >> 2) & 0x33333333u);
			value = (value + (value >> 4)) & 0x0F0F0F0Fu;
			return (int)((value * 0x01010101u) >> 24);
		}

		internal static int PopCount(ulong value) => PopCount((uint)value) + PopCount((uint)(value >> 32));

		/// <summary>The position of the highest set bit; 0 for zero, like BitOperations.Log2.</summary>
		internal static int Log2(uint value) => 31 - LeadingZeroCount(value | 1u);

		internal static int Log2(ulong value) => 63 - LeadingZeroCount(value | 1ul);

		// ---- integers of any size: arrays of 32 bit words, least significant first ----

		private static void BigMultiply(uint[] number, uint factor)
		{
			ulong carry = 0;
			for (int i = 0; i < number.Length; ++i)
			{
				ulong product = (ulong)number[i] * factor + carry;
				number[i] = (uint)product;
				carry = product >> 32;
			}
		}

		/// <summary>number = number * factor + addend.</summary>
		private static void BigMultiplyAdd(uint[] number, uint factor, uint addend)
		{
			ulong carry = addend;
			for (int i = 0; i < number.Length; ++i)
			{
				ulong product = (ulong)number[i] * factor + carry;
				number[i] = (uint)product;
				carry = product >> 32;
			}
		}

		private static void BigMultiplyPow10(uint[] number, int exponent)
		{
			for (; exponent >= 9; exponent -= 9) BigMultiply(number, 1000000000u);

			uint factor = 1;
			for (; exponent > 0; --exponent) factor *= 10;
			if (factor != 1) BigMultiply(number, factor);
		}

		private static void BigShiftLeft(uint[] number, int bits)
		{
			int words = bits >> 5;
			int rest = bits & 31;

			for (int i = number.Length - 1; i >= 0; --i)
			{
				uint value = 0;
				int source = i - words;
				if (source >= 0)
				{
					value = number[source] << rest;
					if (rest != 0 && source > 0) value |= number[source - 1] >> (32 - rest);
				}
				number[i] = value;
			}
		}

		private static void BigShiftRightOne(uint[] number)
		{
			int last = number.Length - 1;
			for (int i = 0; i < last; ++i) number[i] = (number[i] >> 1) | (number[i + 1] << 31);
			number[last] >>= 1;
		}

		private static bool BigIsZero(uint[] number)
		{
			for (int i = 0; i < number.Length; ++i)
			{
				if (number[i] != 0) return false;
			}
			return true;
		}

		/// <summary>The number of bits up to and including the highest set one.</summary>
		private static int BigBitLength(uint[] number)
		{
			for (int i = number.Length - 1; i >= 0; --i)
			{
				if (number[i] != 0) return i * 32 + 32 - LeadingZeroCount(number[i]);
			}
			return 0;
		}

		private static int BigCompare(uint[] left, uint[] right)
		{
			for (int i = left.Length - 1; i >= 0; --i)
			{
				if (left[i] != right[i]) return left[i] < right[i] ? -1 : 1;
			}
			return 0;
		}

		/// <summary>Compares left + addend with right. The sum is left in scratch.</summary>
		private static int BigCompareSum(uint[] left, uint[] addend, uint[] right, uint[] scratch)
		{
			ulong carry = 0;
			for (int i = 0; i < left.Length; ++i)
			{
				ulong sum = (ulong)left[i] + addend[i] + carry;
				scratch[i] = (uint)sum;
				carry = sum >> 32;
			}
			return BigCompare(scratch, right);
		}

		/// <summary>number -= amount, which must not be larger than number.</summary>
		private static void BigSubtract(uint[] number, uint[] amount)
		{
			ulong borrow = 0;
			for (int i = 0; i < number.Length; ++i)
			{
				ulong difference = (ulong)number[i] - amount[i] - borrow;
				number[i] = (uint)difference;
				borrow = difference >> 63;
			}
		}
	}
}
