namespace System
{
	/// <summary>Culture invariant number formatting.</summary>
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
