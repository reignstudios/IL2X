using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Numerics
{
	// BigInteger as text.
	//
	// Formats: "G", "R" and "D" (the digits, with a "-" in front of a negative number; a precision behind "D"
	// is the least number of digits), "X" and "x" (two's complement in hexadecimal, as .NET writes it: a
	// positive number whose first digit is 8 or more gets a 0 in front), "N" (groups of three digits and
	// decimal places, 2 unless a precision says otherwise) and "F" (decimal places only).
	// Deviations from .NET: a precision behind "G" or "R" is ignored (.NET switches to an exponent when the
	// number has more digits), and "C", "E" and "P" throw FormatException.
	//
	// Styles: white space around the number, a sign in front of or behind it, "," between the digits and
	// hexadecimal digits (two's complement: a first digit of 8 or more makes the number negative).
	// Deviation from .NET: text with a decimal point, an exponent, parentheses or a currency symbol is not a
	// number, whatever the style allows.
	public readonly partial struct BigInteger
	{
		private const uint TenToNine = 1000000000;

		public override string ToString() => ToString(null, null);

		public string ToString(string? format) => ToString(format, null);

		public string ToString(IFormatProvider? provider) => ToString(null, provider);

		public string ToString(string? format, IFormatProvider? provider)
		{
			char kind = 'G';
			int precision = -1;
			if (!string.IsNullOrEmpty(format))
			{
				kind = format[0];
				if (format.Length > 1)
				{
					precision = 0;
					for (int i = 1; i != format.Length; ++i)
					{
						char digit = format[i];
						if (digit < '0' || digit > '9' || precision > 100000000) throw new FormatException("Format specifier was invalid.");
						precision = precision * 10 + (digit - '0');
					}
				}
			}

			switch (kind)
			{
				case 'G':
				case 'g':
				case 'R':
				case 'r':
					return _sign < 0 ? "-" + Digits() : Digits();

				case 'D':
				case 'd':
				{
					string digits = Digits();
					if (digits.Length < precision) digits = new string('0', precision - digits.Length) + digits;
					return _sign < 0 ? "-" + digits : digits;
				}

				case 'X':
				case 'x':
					return Hexadecimal(kind == 'x', precision);

				case 'N':
				case 'n':
				case 'F':
				case 'f':
				{
					string digits = Digits();
					if (kind == 'N' || kind == 'n') digits = Grouped(digits);
					if (precision < 0) precision = 2;
					if (precision != 0) digits = digits + "." + new string('0', precision);
					return _sign < 0 ? "-" + digits : digits;
				}
			}
			throw new FormatException("Format specifier was invalid.");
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

		/// <summary>The decimal digits of the magnitude.</summary>
		private string Digits()
		{
			if (_sign == 0) return "0";

			// the magnitude is divided by 10^9 until nothing is left; what is left over each time are nine digits
			uint[] work = (uint[])_bits!.Clone();
			int length = work.Length;
			uint[] groups = new uint[length + length / 8 + 2];
			int count = 0;
			while (length != 0)
			{
				ulong rest = 0;
				for (int i = length - 1; i >= 0; --i)
				{
					ulong current = (rest << 32) | work[i];
					work[i] = (uint)(current / TenToNine);
					rest = current % TenToNine;
				}
				groups[count++] = (uint)rest;
				while (length != 0 && work[length - 1] == 0) --length;
			}

			char[] text = new char[count * 9];
			int position = text.Length;
			for (int i = 0; i != count; ++i)
			{
				uint group = groups[i];
				for (int digit = 0; digit != 9; ++digit)
				{
					text[--position] = (char)('0' + group % 10);
					group /= 10;
				}
			}

			int start = 0;
			while (start < text.Length - 1 && text[start] == '0') ++start;
			return new string(text, start, text.Length - start);
		}

		private static string Grouped(string digits)
		{
			if (digits.Length <= 3) return digits;

			char[] text = new char[digits.Length + (digits.Length - 1) / 3];
			int position = text.Length;
			for (int i = 0; i != digits.Length; ++i)
			{
				if (i != 0 && i % 3 == 0) text[--position] = ',';
				text[--position] = digits[digits.Length - 1 - i];
			}
			return new string(text);
		}

		private string Hexadecimal(bool lowerCase, int precision)
		{
			const string upper = "0123456789ABCDEF";
			const string lower = "0123456789abcdef";
			string symbols = lowerCase ? lower : upper;

			byte[] bytes = ToByteArray(false, false);
			char[] text = new char[bytes.Length * 2];
			int length = 0;
			int current = bytes.Length - 1;

			// the first byte is written with one digit when its other digit only repeats the sign
			byte head = bytes[current];
			bool negativeHead = head > 0xF7;
			if (negativeHead) head -= 0xF0;
			if (head < 0x08 || negativeHead)
			{
				text[length++] = symbols[head];
				--current;
			}
			for (; current >= 0; --current)
			{
				text[length++] = symbols[bytes[current] >> 4];
				text[length++] = symbols[bytes[current] & 0xF];
			}

			string result = new string(text, 0, length);
			if (precision > length) result = new string(_sign >= 0 ? '0' : symbols[15], precision - length) + result;
			return result;
		}

		// ---- parsing ----

		public static BigInteger Parse(string value) => Parse(value, NumberStyles.Integer, null);

		public static BigInteger Parse(string value, NumberStyles style) => Parse(value, style, null);

		public static BigInteger Parse(string value, IFormatProvider? provider) => Parse(value, NumberStyles.Integer, provider);

		public static BigInteger Parse(string value, NumberStyles style, IFormatProvider? provider)
		{
			if (value == null) throw new ArgumentNullException("value");
			return Parse(value.AsSpan(), style, provider);
		}

		public static BigInteger Parse(ReadOnlySpan<char> value, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			if (!TryParse(value, style, provider, out BigInteger result)) throw new FormatException("The value could not be parsed.");
			return result;
		}

		public static bool TryParse([NotNullWhen(true)] string? value, out BigInteger result) => TryParse(value, NumberStyles.Integer, null, out result);

		public static bool TryParse([NotNullWhen(true)] string? value, NumberStyles style, IFormatProvider? provider, out BigInteger result)
		{
			if (value == null)
			{
				result = default;
				return false;
			}
			return TryParse(value.AsSpan(), style, provider, out result);
		}

		public static bool TryParse(ReadOnlySpan<char> value, out BigInteger result) => TryParse(value, NumberStyles.Integer, null, out result);

		public static bool TryParse(ReadOnlySpan<char> value, NumberStyles style, IFormatProvider? provider, out BigInteger result)
		{
			result = default;
			int position = 0;
			int end = value.Length;
			if ((style & NumberStyles.AllowLeadingWhite) != 0)
			{
				while (position != end && IsWhite(value[position])) ++position;
			}
			if ((style & NumberStyles.AllowTrailingWhite) != 0)
			{
				while (end != position && IsWhite(value[end - 1])) --end;
			}

			if ((style & NumberStyles.AllowHexSpecifier) != 0) return TryParseHexadecimal(value.Slice(position, end - position), out result);

			bool negative = false;
			bool signed = false;
			if ((style & NumberStyles.AllowLeadingSign) != 0 && position != end && (value[position] == '-' || value[position] == '+'))
			{
				negative = value[position] == '-';
				signed = true;
				++position;
			}
			if (!signed && (style & NumberStyles.AllowTrailingSign) != 0 && position != end && (value[end - 1] == '-' || value[end - 1] == '+'))
			{
				negative = value[end - 1] == '-';
				--end;
			}
			if (position == end) return false;

			// nine digits at a time: magnitude = magnitude * 10^9 + digits
			uint[] magnitude = new uint[(end - position) / 9 + 2];
			int length = 0;
			uint group = 0;
			uint scale = 1;
			bool anyDigit = false;
			for (; position != end; ++position)
			{
				char c = value[position];
				if (c == ',' && anyDigit && (style & NumberStyles.AllowThousands) != 0) continue;
				if (c < '0' || c > '9') return false;

				anyDigit = true;
				group = group * 10 + (uint)(c - '0');
				scale *= 10;
				if (scale == TenToNine)
				{
					MultiplyAdd(magnitude, ref length, scale, group);
					group = 0;
					scale = 1;
				}
			}
			if (!anyDigit) return false;
			if (scale != 1) MultiplyAdd(magnitude, ref length, scale, group);

			result = new BigInteger(negative ? -1 : 1, magnitude);
			return true;
		}

		private static bool IsWhite(char c) => c == ' ' || (c >= '\t' && c <= '\r');

		/// <summary>bits = bits * factor + addend, in place; the array has room for the result.</summary>
		private static void MultiplyAdd(uint[] bits, ref int length, uint factor, uint addend)
		{
			ulong carry = addend;
			for (int i = 0; i != length; ++i)
			{
				carry += (ulong)bits[i] * factor;
				bits[i] = (uint)carry;
				carry >>= 32;
			}
			if (carry != 0) bits[length++] = (uint)carry;
		}

		private static bool TryParseHexadecimal(ReadOnlySpan<char> digits, out BigInteger result)
		{
			result = default;
			if (digits.Length == 0) return false;

			uint[] bits = new uint[digits.Length / 8 + 1];
			int first = 0;
			for (int i = 0; i != digits.Length; ++i)
			{
				char c = digits[digits.Length - 1 - i];
				int digit;
				if (c >= '0' && c <= '9') digit = c - '0';
				else if (c >= 'a' && c <= 'f') digit = c - 'a' + 10;
				else if (c >= 'A' && c <= 'F') digit = c - 'A' + 10;
				else return false;

				bits[i / 8] |= (uint)digit << (4 * (i % 8));
				first = digit;
			}

			// two's complement: a first digit of 8 or more is a set sign bit, which is carried on to the end of the array
			bool negative = first >= 8;
			if (negative)
			{
				int used = digits.Length % 8;
				if (used != 0) bits[bits.Length - 1] |= uint.MaxValue << (4 * used);
				else bits[bits.Length - 1] = uint.MaxValue;
				NegateInPlace(bits);
			}
			result = new BigInteger(negative ? -1 : 1, bits);
			return true;
		}
	}
}
