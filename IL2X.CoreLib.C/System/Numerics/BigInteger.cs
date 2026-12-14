using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Numerics
{
	/// <summary>
	/// An integer of any size. It is kept as a sign and a magnitude: the digits of the absolute value in base
	/// 2^32, least significant first.
	///
	/// Deviations from .NET:
	/// - There are no cultures: text is read and written with the invariant culture and format providers are
	///   ignored, like everywhere in this library (see BigInteger.Text.cs for the formats and styles).
	/// - The interfaces of generic math (INumber&lt;T&gt;, IBinaryInteger&lt;T&gt;, ...) are not implemented, and the
	///   members that only exist for them (RotateLeft, PopCount, CopySign, Clamp, ...) are not there.
	/// - Multiplication and division are the schoolbook methods: fine for numbers of hundreds of digits, slow
	///   for numbers of many thousands.
	/// </summary>
	public readonly partial struct BigInteger : IEquatable<BigInteger>, IComparable, IComparable<BigInteger>, IFormattable, ISpanFormattable
	{
		private static readonly uint[] s_none = new uint[0];

		/// <summary>-1, 0 or 1.</summary>
		private readonly int _sign;

		/// <summary>The magnitude, without leading zeros; null for 0.</summary>
		private readonly uint[]? _bits;

		/// <summary>A number of a sign and a magnitude that may have leading zeros; the array is kept when it has none.</summary>
		private BigInteger(int sign, uint[] magnitude)
		{
			int length = magnitude.Length;
			while (length != 0 && magnitude[length - 1] == 0) --length;
			if (length == 0)
			{
				_sign = 0;
				_bits = null;
				return;
			}

			if (length != magnitude.Length)
			{
				uint[] trimmed = new uint[length];
				Array.Copy(magnitude, trimmed, length);
				magnitude = trimmed;
			}
			_sign = sign < 0 ? -1 : 1;
			_bits = magnitude;
		}

		public BigInteger(int value) : this((long)value)
		{
		}

		public BigInteger(uint value) : this((ulong)value)
		{
		}

		public BigInteger(long value)
		{
			if (value == 0)
			{
				_sign = 0;
				_bits = null;
				return;
			}

			// the magnitude of long.MinValue does not fit a long
			ulong magnitude = value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value;
			_sign = value < 0 ? -1 : 1;
			_bits = MagnitudeOf(magnitude);
		}

		public BigInteger(ulong value)
		{
			_sign = value == 0 ? 0 : 1;
			_bits = value == 0 ? null : MagnitudeOf(value);
		}

		public BigInteger(float value) : this((double)value)
		{
		}

		/// <summary>The whole part of the number.</summary>
		public BigInteger(double value)
		{
			if (double.IsNaN(value)) throw new OverflowException("The value is not a number.");
			if (double.IsInfinity(value)) throw new OverflowException("BigInteger cannot represent infinity.");

			_sign = 0;
			_bits = null;

			long bits = BitConverter.DoubleToInt64Bits(value);
			int exponent = (int)((bits >> 52) & 0x7FF);
			if (exponent == 0) return;

			// the value is mantissa * 2^exponent
			ulong mantissa = ((ulong)bits & 0xFFFFFFFFFFFFFUL) | (1UL << 52);
			exponent -= 1075;
			if (exponent <= -53) return;

			uint[] magnitude;
			if (exponent < 0)
			{
				mantissa >>= -exponent;
				if (mantissa == 0) return;
				magnitude = MagnitudeOf(mantissa);
			}
			else
			{
				magnitude = ShiftLeft(MagnitudeOf(mantissa), exponent);
			}
			this = new BigInteger(value < 0 ? -1 : 1, magnitude);
		}

		/// <summary>The whole part of the number.</summary>
		public BigInteger(decimal value)
		{
			int[] parts = decimal.GetBits(decimal.Truncate(value));
			this = new BigInteger(parts[3] < 0 ? -1 : 1, new uint[] { (uint)parts[0], (uint)parts[1], (uint)parts[2] });
		}

		/// <summary>A number from its bytes in two's complement, least significant first: the top bit of the last byte is the sign.</summary>
		public BigInteger(byte[] value) : this(new ReadOnlySpan<byte>(value ?? throw new ArgumentNullException("value")))
		{
		}

		public BigInteger(ReadOnlySpan<byte> value, bool isUnsigned = false, bool isBigEndian = false)
		{
			_sign = 0;
			_bits = null;

			int length = value.Length;
			if (length == 0) return;

			uint[] magnitude = new uint[(length + 3) / 4];
			for (int i = 0; i != length; ++i)
			{
				byte part = isBigEndian ? value[length - 1 - i] : value[i];
				magnitude[i / 4] |= (uint)part << (8 * (i % 4));
			}

			bool negative = !isUnsigned && ((isBigEndian ? value[0] : value[length - 1]) & 0x80) != 0;
			if (negative)
			{
				int used = length % 4;
				if (used != 0) magnitude[magnitude.Length - 1] |= uint.MaxValue << (8 * used);
				NegateInPlace(magnitude);
			}
			this = new BigInteger(negative ? -1 : 1, magnitude);
		}

		public static BigInteger Zero => default;

		public static BigInteger One => new BigInteger(1L);

		public static BigInteger MinusOne => new BigInteger(-1L);

		public bool IsZero => _sign == 0;

		public bool IsOne => _sign == 1 && _bits!.Length == 1 && _bits[0] == 1;

		public bool IsEven => _sign == 0 || (_bits![0] & 1) == 0;

		public bool IsPowerOfTwo
		{
			get
			{
				if (_sign != 1) return false;
				uint[] bits = _bits!;
				int top = bits.Length - 1;
				if ((bits[top] & (bits[top] - 1)) != 0) return false;
				for (int i = 0; i != top; ++i)
				{
					if (bits[i] != 0) return false;
				}
				return true;
			}
		}

		/// <summary>-1 for a negative number, 0 for 0 and 1 for a positive number.</summary>
		public int Sign => _sign;

		private uint[] Magnitude => _bits ?? s_none;

		// ---- magnitudes ----

		private static uint[] MagnitudeOf(ulong value)
		{
			return (value >> 32) == 0 ? new uint[] { (uint)value } : new uint[] { (uint)value, (uint)(value >> 32) };
		}

		/// <summary>The length without leading zeros.</summary>
		private static int Used(uint[] bits)
		{
			int length = bits.Length;
			while (length != 0 && bits[length - 1] == 0) --length;
			return length;
		}

		private static int CompareMagnitudes(uint[] left, uint[] right)
		{
			int leftLength = Used(left);
			int rightLength = Used(right);
			if (leftLength != rightLength) return leftLength < rightLength ? -1 : 1;
			for (int i = leftLength - 1; i >= 0; --i)
			{
				if (left[i] != right[i]) return left[i] < right[i] ? -1 : 1;
			}
			return 0;
		}

		private static uint[] AddMagnitudes(uint[] left, uint[] right)
		{
			if (left.Length < right.Length)
			{
				uint[] other = left;
				left = right;
				right = other;
			}

			uint[] result = new uint[left.Length + 1];
			ulong carry = 0;
			for (int i = 0; i != left.Length; ++i)
			{
				carry += left[i];
				if (i < right.Length) carry += right[i];
				result[i] = (uint)carry;
				carry >>= 32;
			}
			result[left.Length] = (uint)carry;
			return result;
		}

		/// <summary>left - right, where left is not smaller than right.</summary>
		private static uint[] SubtractMagnitudes(uint[] left, uint[] right)
		{
			uint[] result = new uint[left.Length];
			long borrow = 0;
			for (int i = 0; i != left.Length; ++i)
			{
				long difference = (long)left[i] - (i < right.Length ? right[i] : 0) + borrow;
				result[i] = (uint)difference;
				borrow = difference >> 32;
			}
			return result;
		}

		private static uint[] MultiplyMagnitudes(uint[] left, uint[] right)
		{
			uint[] result = new uint[left.Length + right.Length];
			for (int i = 0; i != left.Length; ++i)
			{
				ulong factor = left[i];
				if (factor == 0) continue;

				ulong carry = 0;
				for (int j = 0; j != right.Length; ++j)
				{
					carry += factor * right[j] + result[i + j];
					result[i + j] = (uint)carry;
					carry >>= 32;
				}
				result[i + right.Length] = (uint)carry;
			}
			return result;
		}

		/// <summary>left / right and what is left over; right is not 0. Algorithm D of Knuth (The Art of Computer Programming, 4.3.1).</summary>
		private static uint[] DivideMagnitudes(uint[] left, uint[] right, out uint[] remainder)
		{
			int divisorLength = Used(right);
			int dividendLength = Used(left);
			if (CompareMagnitudes(left, right) < 0)
			{
				remainder = left;
				return s_none;
			}

			uint[] quotient;
			if (divisorLength == 1)
			{
				ulong divisor = right[0];
				ulong rest = 0;
				quotient = new uint[dividendLength];
				for (int i = dividendLength - 1; i >= 0; --i)
				{
					ulong current = (rest << 32) | left[i];
					quotient[i] = (uint)(current / divisor);
					rest = current % divisor;
				}
				remainder = new uint[] { (uint)rest };
				return quotient;
			}

			// both are shifted so that the top bit of the divisor is set: the guesses of the digits are then at most 2 too large
			int shift = BitOperations.LeadingZeroCount(right[divisorLength - 1]);
			uint[] divisorBits = new uint[divisorLength];
			uint[] work = new uint[dividendLength + 1];
			if (shift == 0)
			{
				Array.Copy(right, divisorBits, divisorLength);
				Array.Copy(left, work, dividendLength);
			}
			else
			{
				for (int i = divisorLength - 1; i > 0; --i) divisorBits[i] = (right[i] << shift) | (right[i - 1] >> (32 - shift));
				divisorBits[0] = right[0] << shift;
				work[dividendLength] = left[dividendLength - 1] >> (32 - shift);
				for (int i = dividendLength - 1; i > 0; --i) work[i] = (left[i] << shift) | (left[i - 1] >> (32 - shift));
				work[0] = left[0] << shift;
			}

			int count = dividendLength - divisorLength;
			quotient = new uint[count + 1];
			ulong top = divisorBits[divisorLength - 1];
			ulong next = divisorBits[divisorLength - 2];
			for (int j = count; j >= 0; --j)
			{
				ulong numerator = ((ulong)work[j + divisorLength] << 32) | work[j + divisorLength - 1];
				ulong digit = numerator / top;
				ulong rest = numerator % top;
				while (digit > uint.MaxValue || digit * next > ((rest << 32) | work[j + divisorLength - 2]))
				{
					--digit;
					rest += top;
					if (rest > uint.MaxValue) break;
				}

				// work -= digit * divisor, at position j
				ulong carry = 0;
				long borrow = 0;
				for (int i = 0; i != divisorLength; ++i)
				{
					ulong product = digit * divisorBits[i] + carry;
					carry = product >> 32;
					long difference = (long)work[i + j] - (uint)product + borrow;
					work[i + j] = (uint)difference;
					borrow = difference >> 32;
				}
				long last = (long)work[j + divisorLength] - (long)carry + borrow;
				work[j + divisorLength] = (uint)last;

				if (last < 0)
				{
					// the guess was one too large: add the divisor back
					--digit;
					carry = 0;
					for (int i = 0; i != divisorLength; ++i)
					{
						carry += (ulong)work[i + j] + divisorBits[i];
						work[i + j] = (uint)carry;
						carry >>= 32;
					}
					work[j + divisorLength] += (uint)carry;
				}
				quotient[j] = (uint)digit;
			}

			remainder = new uint[divisorLength];
			if (shift == 0)
			{
				Array.Copy(work, remainder, divisorLength);
			}
			else
			{
				for (int i = 0; i != divisorLength; ++i) remainder[i] = (work[i] >> shift) | (work[i + 1] << (32 - shift));
			}
			return quotient;
		}

		private static uint[] ShiftLeft(uint[] bits, int shift)
		{
			int digits = shift / 32;
			int rest = shift % 32;
			uint[] result = new uint[bits.Length + digits + 1];
			if (rest == 0)
			{
				Array.Copy(bits, 0, result, digits, bits.Length);
				return result;
			}

			uint carry = 0;
			for (int i = 0; i != bits.Length; ++i)
			{
				result[i + digits] = (bits[i] << rest) | carry;
				carry = bits[i] >> (32 - rest);
			}
			result[bits.Length + digits] = carry;
			return result;
		}

		private static uint[] ShiftRight(uint[] bits, int shift)
		{
			int digits = shift / 32;
			int rest = shift % 32;
			if (digits >= bits.Length) return s_none;

			uint[] result = new uint[bits.Length - digits];
			for (int i = 0; i != result.Length; ++i)
			{
				uint value = bits[i + digits] >> rest;
				if (rest != 0 && i + digits + 1 < bits.Length) value |= bits[i + digits + 1] << (32 - rest);
				result[i] = value;
			}
			return result;
		}

		/// <summary>Two's complement of the digits: the number they stand for with the other sign.</summary>
		private static void NegateInPlace(uint[] bits)
		{
			ulong carry = 1;
			for (int i = 0; i != bits.Length; ++i)
			{
				carry += ~bits[i];
				bits[i] = (uint)carry;
				carry >>= 32;
			}
		}

		/// <summary>The number in two's complement with the given number of digits, which is at least what the magnitude has.</summary>
		private uint[] ToTwosComplement(int length)
		{
			uint[] result = new uint[length];
			uint[] bits = Magnitude;
			Array.Copy(bits, result, bits.Length);
			if (_sign < 0) NegateInPlace(result);
			return result;
		}

		private static BigInteger FromTwosComplement(uint[] bits)
		{
			bool negative = (bits[bits.Length - 1] & 0x80000000) != 0;
			if (negative) NegateInPlace(bits);
			return new BigInteger(negative ? -1 : 1, bits);
		}

		// ---- arithmetic ----

		public static BigInteger operator +(BigInteger value) => value;

		public static BigInteger operator -(BigInteger value) => value._sign == 0 ? value : new BigInteger(-value._sign, value._bits!);

		public static BigInteger operator ++(BigInteger value) => value + One;

		public static BigInteger operator --(BigInteger value) => value - One;

		public static BigInteger operator +(BigInteger left, BigInteger right)
		{
			if (left._sign == 0) return right;
			if (right._sign == 0) return left;
			if (left._sign == right._sign) return new BigInteger(left._sign, AddMagnitudes(left._bits!, right._bits!));

			int order = CompareMagnitudes(left._bits!, right._bits!);
			if (order == 0) return default;
			return order > 0
				? new BigInteger(left._sign, SubtractMagnitudes(left._bits!, right._bits!))
				: new BigInteger(right._sign, SubtractMagnitudes(right._bits!, left._bits!));
		}

		public static BigInteger operator -(BigInteger left, BigInteger right) => left + -right;

		public static BigInteger operator *(BigInteger left, BigInteger right)
		{
			if (left._sign == 0 || right._sign == 0) return default;
			return new BigInteger(left._sign * right._sign, MultiplyMagnitudes(left._bits!, right._bits!));
		}

		/// <summary>The quotient, rounded towards 0.</summary>
		public static BigInteger operator /(BigInteger dividend, BigInteger divisor)
		{
			if (divisor._sign == 0) throw new DivideByZeroException();
			if (dividend._sign == 0) return default;
			return new BigInteger(dividend._sign * divisor._sign, DivideMagnitudes(dividend._bits!, divisor._bits!, out _));
		}

		/// <summary>What is left over of the division; it has the sign of the dividend.</summary>
		public static BigInteger operator %(BigInteger dividend, BigInteger divisor)
		{
			if (divisor._sign == 0) throw new DivideByZeroException();
			if (dividend._sign == 0) return default;
			DivideMagnitudes(dividend._bits!, divisor._bits!, out uint[] remainder);
			return new BigInteger(dividend._sign, remainder);
		}

		public static BigInteger operator <<(BigInteger value, int shift)
		{
			if (shift == 0 || value._sign == 0) return value;
			if (shift == int.MinValue) return value >> int.MaxValue >> 1;
			if (shift < 0) return value >> -shift;
			return new BigInteger(value._sign, ShiftLeft(value._bits!, shift));
		}

		/// <summary>The number divided by a power of two, rounded down (also for negative numbers, as with the other integers).</summary>
		public static BigInteger operator >>(BigInteger value, int shift)
		{
			if (shift == 0 || value._sign == 0) return value;
			if (shift == int.MinValue) return value << int.MaxValue << 1;
			if (shift < 0) return value << -shift;
			if (value._sign > 0) return new BigInteger(1, ShiftRight(value._bits!, shift));

			// floor(-m / 2^s) = -(((m - 1) >> s) + 1)
			uint[] less = SubtractMagnitudes(value._bits!, new uint[] { 1 });
			return new BigInteger(-1, AddMagnitudes(ShiftRight(less, shift), new uint[] { 1 }));
		}

		/// <summary>The bits both have, of the numbers in two's complement with as many bits as it takes.</summary>
		public static BigInteger operator &(BigInteger left, BigInteger right) => Bitwise(left, right, 0);

		public static BigInteger operator |(BigInteger left, BigInteger right) => Bitwise(left, right, 1);

		public static BigInteger operator ^(BigInteger left, BigInteger right) => Bitwise(left, right, 2);

		public static BigInteger operator ~(BigInteger value) => -(value + One);

		private static BigInteger Bitwise(BigInteger left, BigInteger right, int operation)
		{
			int length = Math.Max(left.Magnitude.Length, right.Magnitude.Length) + 1;
			uint[] result = left.ToTwosComplement(length);
			uint[] other = right.ToTwosComplement(length);
			for (int i = 0; i != length; ++i)
			{
				if (operation == 0) result[i] &= other[i];
				else if (operation == 1) result[i] |= other[i];
				else result[i] ^= other[i];
			}
			return FromTwosComplement(result);
		}

		public static BigInteger Add(BigInteger left, BigInteger right) => left + right;

		public static BigInteger Subtract(BigInteger left, BigInteger right) => left - right;

		public static BigInteger Multiply(BigInteger left, BigInteger right) => left * right;

		public static BigInteger Divide(BigInteger dividend, BigInteger divisor) => dividend / divisor;

		public static BigInteger Remainder(BigInteger dividend, BigInteger divisor) => dividend % divisor;

		public static BigInteger DivRem(BigInteger dividend, BigInteger divisor, out BigInteger remainder)
		{
			if (divisor._sign == 0) throw new DivideByZeroException();
			if (dividend._sign == 0)
			{
				remainder = default;
				return default;
			}

			uint[] quotient = DivideMagnitudes(dividend._bits!, divisor._bits!, out uint[] rest);
			remainder = new BigInteger(dividend._sign, rest);
			return new BigInteger(dividend._sign * divisor._sign, quotient);
		}

		public static (BigInteger Quotient, BigInteger Remainder) DivRem(BigInteger left, BigInteger right)
		{
			BigInteger quotient = DivRem(left, right, out BigInteger remainder);
			return (quotient, remainder);
		}

		public static BigInteger Negate(BigInteger value) => -value;

		public static BigInteger Abs(BigInteger value) => value._sign < 0 ? -value : value;

		public static BigInteger Max(BigInteger left, BigInteger right) => left.CompareTo(right) < 0 ? right : left;

		public static BigInteger Min(BigInteger left, BigInteger right) => left.CompareTo(right) <= 0 ? left : right;

		public static BigInteger Pow(BigInteger value, int exponent)
		{
			if (exponent < 0) throw new ArgumentOutOfRangeException("exponent", "The number must be greater than or equal to zero.");

			BigInteger result = One;
			while (exponent != 0)
			{
				if ((exponent & 1) != 0) result *= value;
				exponent >>= 1;
				if (exponent != 0) value *= value;
			}
			return result;
		}

		/// <summary>value^exponent % modulus, without ever holding the power itself.</summary>
		public static BigInteger ModPow(BigInteger value, BigInteger exponent, BigInteger modulus)
		{
			if (exponent._sign < 0) throw new ArgumentOutOfRangeException("exponent", "The number must be greater than or equal to zero.");
			if (modulus._sign == 0) throw new DivideByZeroException();

			BigInteger result = One % modulus;
			BigInteger power = value % modulus;
			uint[] bits = exponent.Magnitude;
			for (int i = 0; i != bits.Length; ++i)
			{
				uint digit = bits[i];
				for (int bit = 0; bit != 32; ++bit)
				{
					if (i == bits.Length - 1 && (digit >> bit) == 0) break;
					if ((digit & (1u << bit)) != 0) result = result * power % modulus;
					power = power * power % modulus;
				}
			}
			return result;
		}

		/// <summary>The largest number both can be divided by; never negative.</summary>
		public static BigInteger GreatestCommonDivisor(BigInteger left, BigInteger right)
		{
			left = Abs(left);
			right = Abs(right);
			while (right._sign != 0)
			{
				BigInteger rest = left % right;
				left = right;
				right = rest;
			}
			return left;
		}

		/// <summary>The natural logarithm; NaN for a negative number.</summary>
		public static double Log(BigInteger value) => Log(value, Math.E);

		public static double Log(BigInteger value, double baseValue)
		{
			if (value._sign < 0 || baseValue == 1.0) return double.NaN;
			if (baseValue == double.PositiveInfinity) return value.IsOne ? 0.0 : double.NaN;
			if (baseValue == 0.0 && !value.IsOne) return double.NaN;
			if (value._sign == 0) return double.NegativeInfinity;

			// the number is top * 2^exponent, where top has the 64 highest bits
			uint[] bits = value._bits!;
			int length = bits.Length;
			ulong high = bits[length - 1];
			ulong middle = length > 1 ? bits[length - 2] : 0;
			ulong low = length > 2 ? bits[length - 3] : 0;
			int zeros = BitOperations.LeadingZeroCount((uint)high);
			long exponent = (long)length * 32 - zeros;
			ulong top = (high << (32 + zeros)) | (middle << zeros) | (low >> (32 - zeros));
			return (Math.Log(top / 18446744073709551616.0) + exponent * 0.69314718055994530942) / Math.Log(baseValue);
		}

		public static double Log10(BigInteger value) => Log(value, 10);

		/// <summary>The number of bits of the shortest two's complement form, without the sign bit.</summary>
		public long GetBitLength()
		{
			if (_sign == 0) return 0;

			uint[] bits = _bits!;
			long length = (long)bits.Length * 32 - BitOperations.LeadingZeroCount(bits[bits.Length - 1]);

			// a negative power of two needs one bit less: -8 is 1000
			if (_sign < 0 && new BigInteger(1, bits).IsPowerOfTwo) --length;
			return length;
		}

		// ---- comparing ----

		public int CompareTo(BigInteger other)
		{
			if (_sign != other._sign) return _sign < other._sign ? -1 : 1;
			if (_sign == 0) return 0;
			int order = CompareMagnitudes(_bits!, other._bits!);
			return _sign < 0 ? -order : order;
		}

		public int CompareTo(long other) => CompareTo(new BigInteger(other));

		public int CompareTo(ulong other) => CompareTo(new BigInteger(other));

		public int CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (obj is BigInteger other) return CompareTo(other);
			throw new ArgumentException("The parameter must be a BigInteger.", "obj");
		}

		public bool Equals(BigInteger other) => CompareTo(other) == 0;

		public bool Equals(long other) => CompareTo(other) == 0;

		public bool Equals(ulong other) => CompareTo(other) == 0;

		public override bool Equals([NotNullWhen(true)] object? obj) => obj is BigInteger other && CompareTo(other) == 0;

		public override int GetHashCode()
		{
			int hash = _sign;
			uint[] bits = Magnitude;
			for (int i = 0; i != bits.Length; ++i) hash = hash * 31 + (int)bits[i];
			return hash;
		}

		public static int Compare(BigInteger left, BigInteger right) => left.CompareTo(right);

		public static bool operator ==(BigInteger left, BigInteger right) => left.CompareTo(right) == 0;
		public static bool operator !=(BigInteger left, BigInteger right) => left.CompareTo(right) != 0;
		public static bool operator <(BigInteger left, BigInteger right) => left.CompareTo(right) < 0;
		public static bool operator <=(BigInteger left, BigInteger right) => left.CompareTo(right) <= 0;
		public static bool operator >(BigInteger left, BigInteger right) => left.CompareTo(right) > 0;
		public static bool operator >=(BigInteger left, BigInteger right) => left.CompareTo(right) >= 0;

		public static bool operator ==(BigInteger left, long right) => left.CompareTo(right) == 0;
		public static bool operator !=(BigInteger left, long right) => left.CompareTo(right) != 0;
		public static bool operator <(BigInteger left, long right) => left.CompareTo(right) < 0;
		public static bool operator <=(BigInteger left, long right) => left.CompareTo(right) <= 0;
		public static bool operator >(BigInteger left, long right) => left.CompareTo(right) > 0;
		public static bool operator >=(BigInteger left, long right) => left.CompareTo(right) >= 0;

		public static bool operator ==(long left, BigInteger right) => right.CompareTo(left) == 0;
		public static bool operator !=(long left, BigInteger right) => right.CompareTo(left) != 0;
		public static bool operator <(long left, BigInteger right) => right.CompareTo(left) > 0;
		public static bool operator <=(long left, BigInteger right) => right.CompareTo(left) >= 0;
		public static bool operator >(long left, BigInteger right) => right.CompareTo(left) < 0;
		public static bool operator >=(long left, BigInteger right) => right.CompareTo(left) <= 0;

		public static bool operator ==(BigInteger left, ulong right) => left.CompareTo(right) == 0;
		public static bool operator !=(BigInteger left, ulong right) => left.CompareTo(right) != 0;
		public static bool operator <(BigInteger left, ulong right) => left.CompareTo(right) < 0;
		public static bool operator <=(BigInteger left, ulong right) => left.CompareTo(right) <= 0;
		public static bool operator >(BigInteger left, ulong right) => left.CompareTo(right) > 0;
		public static bool operator >=(BigInteger left, ulong right) => left.CompareTo(right) >= 0;

		public static bool operator ==(ulong left, BigInteger right) => right.CompareTo(left) == 0;
		public static bool operator !=(ulong left, BigInteger right) => right.CompareTo(left) != 0;
		public static bool operator <(ulong left, BigInteger right) => right.CompareTo(left) > 0;
		public static bool operator <=(ulong left, BigInteger right) => right.CompareTo(left) >= 0;
		public static bool operator >(ulong left, BigInteger right) => right.CompareTo(left) < 0;
		public static bool operator >=(ulong left, BigInteger right) => right.CompareTo(left) <= 0;

		// ---- conversions ----

		public static implicit operator BigInteger(byte value) => new BigInteger((ulong)value);
		public static implicit operator BigInteger(sbyte value) => new BigInteger((long)value);
		public static implicit operator BigInteger(short value) => new BigInteger((long)value);
		public static implicit operator BigInteger(ushort value) => new BigInteger((ulong)value);
		public static implicit operator BigInteger(char value) => new BigInteger((ulong)value);
		public static implicit operator BigInteger(int value) => new BigInteger((long)value);
		public static implicit operator BigInteger(uint value) => new BigInteger((ulong)value);
		public static implicit operator BigInteger(long value) => new BigInteger(value);
		public static implicit operator BigInteger(ulong value) => new BigInteger(value);
		public static implicit operator BigInteger(nint value) => new BigInteger((long)value);
		public static implicit operator BigInteger(nuint value) => new BigInteger((ulong)value);
		public static explicit operator BigInteger(float value) => new BigInteger(value);
		public static explicit operator BigInteger(double value) => new BigInteger(value);
		public static explicit operator BigInteger(decimal value) => new BigInteger(value);

		public static explicit operator byte(BigInteger value) => (byte)value.ToUInt64(byte.MaxValue, "an unsigned byte");
		public static explicit operator sbyte(BigInteger value) => (sbyte)value.ToInt64(sbyte.MinValue, sbyte.MaxValue, "a signed byte");
		public static explicit operator short(BigInteger value) => (short)value.ToInt64(short.MinValue, short.MaxValue, "an Int16");
		public static explicit operator ushort(BigInteger value) => (ushort)value.ToUInt64(ushort.MaxValue, "a UInt16");
		public static explicit operator char(BigInteger value) => (char)value.ToUInt64(char.MaxValue, "a character");
		public static explicit operator int(BigInteger value) => (int)value.ToInt64(int.MinValue, int.MaxValue, "an Int32");
		public static explicit operator uint(BigInteger value) => (uint)value.ToUInt64(uint.MaxValue, "a UInt32");
		public static explicit operator long(BigInteger value) => value.ToInt64(long.MinValue, long.MaxValue, "an Int64");
		public static explicit operator ulong(BigInteger value) => value.ToUInt64(ulong.MaxValue, "a UInt64");
		public static explicit operator nint(BigInteger value) => (nint)value.ToInt64(nint.MinValue, nint.MaxValue, "an IntPtr");
		public static explicit operator nuint(BigInteger value) => (nuint)value.ToUInt64(nuint.MaxValue, "a UIntPtr");

		public static explicit operator float(BigInteger value) => (float)(double)value;

		/// <summary>The number as a double; infinity for a number that is too large for one.</summary>
		public static explicit operator double(BigInteger value)
		{
			if (value._sign == 0) return 0.0;

			uint[] bits = value._bits!;
			int length = bits.Length;
			long signBit = value._sign < 0 ? long.MinValue : 0;
			if (length > 1024 / 32) return BitConverter.Int64BitsToDouble(signBit | 0x7FF0000000000000L);

			// like .NET, the 53 highest bits are the ones a double keeps; lower bits are cut off, not rounded
			ulong high = bits[length - 1];
			ulong middle = length > 1 ? bits[length - 2] : 0;
			ulong low = length > 2 ? bits[length - 3] : 0;
			int zeros = BitOperations.LeadingZeroCount((uint)high);
			int exponent = (length - 2) * 32 - zeros + 1086;
			ulong top = (high << (32 + zeros)) | (middle << zeros) | (low >> (32 - zeros));
			if (exponent >= 0x7FF) return BitConverter.Int64BitsToDouble(signBit | 0x7FF0000000000000L);

			ulong result = (top << 1 >> 12) | ((ulong)exponent << 52);
			return BitConverter.Int64BitsToDouble(signBit | (long)result);
		}

		public static explicit operator decimal(BigInteger value)
		{
			uint[] bits = value.Magnitude;
			if (bits.Length > 3) throw new OverflowException("Value was either too large or too small for a Decimal.");
			int low = bits.Length > 0 ? (int)bits[0] : 0;
			int middle = bits.Length > 1 ? (int)bits[1] : 0;
			int high = bits.Length > 2 ? (int)bits[2] : 0;
			return new decimal(low, middle, high, value._sign < 0, 0);
		}

		private long ToInt64(long minimum, long maximum, string what)
		{
			uint[] bits = Magnitude;
			if (bits.Length <= 2)
			{
				ulong magnitude = bits.Length == 0 ? 0 : bits.Length == 1 ? bits[0] : ((ulong)bits[1] << 32) | bits[0];
				if (_sign >= 0)
				{
					if (magnitude <= (ulong)maximum) return (long)magnitude;
				}
				else if (magnitude <= 0x8000000000000000UL)
				{
					long result = unchecked(-(long)magnitude);
					if (result >= minimum) return result;
				}
			}
			throw new OverflowException("Value was either too large or too small for " + what + ".");
		}

		private ulong ToUInt64(ulong maximum, string what)
		{
			uint[] bits = Magnitude;
			if (_sign >= 0 && bits.Length <= 2)
			{
				ulong magnitude = bits.Length == 0 ? 0 : bits.Length == 1 ? bits[0] : ((ulong)bits[1] << 32) | bits[0];
				if (magnitude <= maximum) return magnitude;
			}
			throw new OverflowException("Value was either too large or too small for " + what + ".");
		}

		// ---- bytes ----

		/// <summary>The number in two's complement, least significant byte first, with as few bytes as it takes.</summary>
		public byte[] ToByteArray() => ToByteArray(false, false);

		public byte[] ToByteArray(bool isUnsigned = false, bool isBigEndian = false)
		{
			if (isUnsigned && _sign < 0) throw new OverflowException("Negative values do not have an unsigned representation.");
			if (_sign == 0) return new byte[1];

			uint[] bits = ToTwosComplement(_bits!.Length);
			byte fill = _sign < 0 ? (byte)0xFF : (byte)0;
			int top = bits.Length * 4 - 1;
			while (top > 0 && ByteOf(bits, top) == fill) --top;

			// a byte more when the top bit would tell the wrong sign
			bool extended = !isUnsigned && ((ByteOf(bits, top) & 0x80) != 0) != (_sign < 0);
			int count = top + 1 + (extended ? 1 : 0);
			byte[] result = new byte[count];
			for (int i = 0; i <= top; ++i) result[isBigEndian ? count - 1 - i : i] = ByteOf(bits, i);
			if (extended) result[isBigEndian ? 0 : count - 1] = fill;
			return result;
		}

		private static byte ByteOf(uint[] bits, int index) => (byte)(bits[index / 4] >> (8 * (index % 4)));

		public int GetByteCount(bool isUnsigned = false) => ToByteArray(isUnsigned, false).Length;

		public bool TryWriteBytes(Span<byte> destination, out int bytesWritten, bool isUnsigned = false, bool isBigEndian = false)
		{
			byte[] bytes = ToByteArray(isUnsigned, isBigEndian);
			if (bytes.Length > destination.Length)
			{
				bytesWritten = 0;
				return false;
			}
			new ReadOnlySpan<byte>(bytes).CopyTo(destination);
			bytesWritten = bytes.Length;
			return true;
		}
	}
}
