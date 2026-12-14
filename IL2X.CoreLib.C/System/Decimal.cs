using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System
{
	/// <summary>
	/// A decimal number: a 96 bit integer, a sign, and the number of its digits that are behind the decimal
	/// point (0 to 28). Results are rounded half to even where they need more digits than there are, like .NET.
	///
	/// Deviations from .NET: only the invariant culture (format providers are ignored), no generic math
	/// interfaces, and a value made from a double or a float is its 15 or 7 significant digits rounded in
	/// decimal, which can differ from .NET in the last digit of values that lie exactly between two results.
	/// A zero result is never negative.
	/// </summary>
	public readonly unsafe partial struct Decimal : IEquatable<decimal>, IComparable, IComparable<decimal>, IFormattable, ISpanFormattable
	{
		private const int SignMask = unchecked((int)0x80000000);
		private const int ScaleShift = 16;
		private const int MaxScale = 28;

		// what the arithmetic works with: integers of 224 bits, the lowest 32 bits first
		private const int Limbs = 7;

		// the layout of .NET: flags, high, low, middle
		private readonly int _flags;
		private readonly uint _hi;
		private readonly uint _lo;
		private readonly uint _mid;

		public const decimal Zero = 0m;
		public const decimal One = 1m;
		public const decimal MinusOne = -1m;
		public const decimal MaxValue = 79228162514264337593543950335m;
		public const decimal MinValue = -79228162514264337593543950335m;

		private static readonly uint[] s_powers10 = { 1, 10, 100, 1000, 10000, 100000, 1000000, 10000000, 100000000, 1000000000 };

		private static readonly double[] s_doublePowers10 =
		{
			1, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15, 1e16, 1e17, 1e18, 1e19, 1e20,
			1e21, 1e22, 1e23, 1e24, 1e25, 1e26, 1e27, 1e28
		};

		// ---- construction ----

		public Decimal(int value)
		{
			_flags = value < 0 ? SignMask : 0;
			_lo = value < 0 ? (uint)(-(long)value) : (uint)value;
			_mid = 0;
			_hi = 0;
		}

		public Decimal(uint value)
		{
			_flags = 0;
			_lo = value;
			_mid = 0;
			_hi = 0;
		}

		public Decimal(long value)
		{
			ulong magnitude = value < 0 ? (ulong)(-(value + 1)) + 1 : (ulong)value;
			_flags = value < 0 ? SignMask : 0;
			_lo = (uint)magnitude;
			_mid = (uint)(magnitude >> 32);
			_hi = 0;
		}

		public Decimal(ulong value)
		{
			_flags = 0;
			_lo = (uint)value;
			_mid = (uint)(value >> 32);
			_hi = 0;
		}

		public Decimal(int lo, int mid, int hi, bool isNegative, byte scale)
		{
			if (scale > MaxScale) throw new ArgumentOutOfRangeException("scale", "Decimal's scale value must be between 0 and 28, inclusive.");
			_lo = (uint)lo;
			_mid = (uint)mid;
			_hi = (uint)hi;
			_flags = (scale << ScaleShift) | (isNegative ? SignMask : 0);
		}

		/// <summary>The four integers <see cref="GetBits(decimal)"/> returns.</summary>
		public Decimal(int[] bits)
		{
			if (bits == null) throw new ArgumentNullException("bits");
			if (bits.Length != 4 || (bits[3] & 0x7F00FFFF) != 0 || ((bits[3] >> ScaleShift) & 0xFF) > MaxScale) throw new ArgumentException("Decimal constructor requires an array or span of four valid decimal bytes.");
			_lo = (uint)bits[0];
			_mid = (uint)bits[1];
			_hi = (uint)bits[2];
			_flags = bits[3];
		}

		public Decimal(ReadOnlySpan<int> bits)
		{
			if (bits.Length != 4 || (bits[3] & 0x7F00FFFF) != 0 || ((bits[3] >> ScaleShift) & 0xFF) > MaxScale) throw new ArgumentException("Decimal constructor requires an array or span of four valid decimal bytes.");
			_lo = (uint)bits[0];
			_mid = (uint)bits[1];
			_hi = (uint)bits[2];
			_flags = bits[3];
		}

		public Decimal(double value)
		{
			this = FromFloatingPoint(value, 15);
		}

		public Decimal(float value)
		{
			this = FromFloatingPoint(value, 7);
		}

		private Decimal(uint* magnitude, bool negative, int scale)
		{
			_lo = magnitude[0];
			_mid = magnitude[1];
			_hi = magnitude[2];
			_flags = (scale << ScaleShift) | (negative && (_lo | _mid | _hi) != 0 ? SignMask : 0);
		}

		/// <summary>The value of the first digits of a floating point number, as .NET converts them.</summary>
		private static decimal FromFloatingPoint(double value, int significantDigits)
		{
			if (double.IsNaN(value) || double.IsInfinity(value)) throw new OverflowException("Value was either too large or too small for a Decimal.");
			bool negative = value < 0;
			if (negative) value = -value;

			// smaller than half of the smallest decimal
			if (value < 5e-29) return Zero;
			if (value >= 7.9228162514264338e28) throw new OverflowException("Value was either too large or too small for a Decimal.");

			// "d.dddE+ddd": the digits and the power of ten of the first one
			string text = Number.FormatDouble(value, significantDigits == 15 ? "E14" : "E6");
			int exponentAt = text.IndexOf('E');
			int exponent = 0;
			for (int i = exponentAt + 2; i < text.Length; ++i) exponent = exponent * 10 + (text[i] - '0');
			if (text[exponentAt + 1] == '-') exponent = -exponent;

			uint* magnitude = stackalloc uint[Limbs];
			Clear(magnitude);
			int digits = 0;
			for (int i = 0; i < exponentAt; ++i)
			{
				if (text[i] == '.') continue;
				MultiplySmall(magnitude, 10);
				AddSmall(magnitude, (uint)(text[i] - '0'));
				++digits;
			}

			// the digits are an integer that is 10^(exponent - digits + 1) times the value
			int scale = digits - 1 - exponent;
			if (scale < 0)
			{
				ScaleUp(magnitude, -scale);
				scale = 0;
				if (!Fits(magnitude)) throw new OverflowException("Value was either too large or too small for a Decimal.");
			}
			Reduce(magnitude, ref scale);

			// zeros at the end are not digits of the value
			uint* copy = stackalloc uint[Limbs];
			while (scale > 0)
			{
				Copy(copy, magnitude);
				if (DivideSmall(copy, 10) != 0) break;
				Copy(magnitude, copy);
				--scale;
			}
			return new decimal(magnitude, negative, scale);
		}

		// ---- parts ----

		private bool IsNegative => _flags < 0;
		private bool IsZeroValue => (_lo | _mid | _hi) == 0;

		/// <summary>The number of digits behind the decimal point.</summary>
		public byte Scale => (byte)(_flags >> ScaleShift);

		public static int[] GetBits(decimal d) => new int[] { (int)d._lo, (int)d._mid, (int)d._hi, d._flags };

		public static int GetBits(decimal d, Span<int> destination)
		{
			if (destination.Length < 4) throw new ArgumentException("Destination is too short.");
			destination[0] = (int)d._lo;
			destination[1] = (int)d._mid;
			destination[2] = (int)d._hi;
			destination[3] = d._flags;
			return 4;
		}

		// ---- integers of Limbs * 32 bits ----

		private static void Clear(uint* value)
		{
			for (int i = 0; i < Limbs; ++i) value[i] = 0;
		}

		private static void Copy(uint* target, uint* source)
		{
			for (int i = 0; i < Limbs; ++i) target[i] = source[i];
		}

		private static void Load(uint* value, in decimal d)
		{
			Clear(value);
			value[0] = d._lo;
			value[1] = d._mid;
			value[2] = d._hi;
		}

		private static bool IsZero(uint* value)
		{
			for (int i = 0; i < Limbs; ++i)
			{
				if (value[i] != 0) return false;
			}
			return true;
		}

		/// <summary>The value has no more than 96 bits.</summary>
		private static bool Fits(uint* value) => (value[3] | value[4] | value[5] | value[6]) == 0;

		private static void MultiplySmall(uint* value, uint factor)
		{
			ulong carry = 0;
			for (int i = 0; i < Limbs; ++i)
			{
				ulong product = (ulong)value[i] * factor + carry;
				value[i] = (uint)product;
				carry = product >> 32;
			}
		}

		/// <summary>Divides and returns the remainder.</summary>
		private static uint DivideSmall(uint* value, uint divisor)
		{
			ulong remainder = 0;
			for (int i = Limbs - 1; i >= 0; --i)
			{
				ulong part = (remainder << 32) | value[i];
				value[i] = (uint)(part / divisor);
				remainder = part % divisor;
			}
			return (uint)remainder;
		}

		private static void AddSmall(uint* value, uint amount)
		{
			ulong carry = amount;
			for (int i = 0; i < Limbs && carry != 0; ++i)
			{
				carry += value[i];
				value[i] = (uint)carry;
				carry >>= 32;
			}
		}

		private static void Add(uint* value, uint* amount)
		{
			ulong carry = 0;
			for (int i = 0; i < Limbs; ++i)
			{
				carry += (ulong)value[i] + amount[i];
				value[i] = (uint)carry;
				carry >>= 32;
			}
		}

		/// <summary>Subtracts an amount that is not larger than the value.</summary>
		private static void Subtract(uint* value, uint* amount)
		{
			long borrow = 0;
			for (int i = 0; i < Limbs; ++i)
			{
				long difference = (long)value[i] - amount[i] + borrow;
				value[i] = (uint)difference;
				borrow = difference >> 32;
			}
		}

		private static int Compare(uint* left, uint* right)
		{
			for (int i = Limbs - 1; i >= 0; --i)
			{
				if (left[i] != right[i]) return left[i] < right[i] ? -1 : 1;
			}
			return 0;
		}

		private static void ScaleUp(uint* value, int powers)
		{
			while (powers >= 9)
			{
				MultiplySmall(value, 1000000000);
				powers -= 9;
			}
			if (powers > 0) MultiplySmall(value, s_powers10[powers]);
		}

		private static void Multiply(uint* left, uint* right, uint* product)
		{
			Clear(product);
			for (int i = 0; i < 3; ++i)
			{
				ulong carry = 0;
				for (int j = 0; j < 3; ++j)
				{
					ulong sum = (ulong)left[i] * right[j] + product[i + j] + carry;
					product[i + j] = (uint)sum;
					carry = sum >> 32;
				}
				product[i + 3] = (uint)carry;
			}
		}

		private static void DivideRemainder(uint* dividend, uint* divisor, uint* quotient, uint* remainder)
		{
			Clear(quotient);
			Clear(remainder);

			int top = Limbs - 1;
			while (top > 0 && dividend[top] == 0) --top;

			for (int bit = top * 32 + 31; bit >= 0; --bit)
			{
				// remainder = remainder * 2 + the next bit
				uint carry = (dividend[bit >> 5] >> (bit & 31)) & 1;
				for (int i = 0; i < Limbs; ++i)
				{
					uint next = remainder[i] >> 31;
					remainder[i] = (remainder[i] << 1) | carry;
					carry = next;
				}

				if (Compare(remainder, divisor) >= 0)
				{
					Subtract(remainder, divisor);
					quotient[bit >> 5] |= 1u << (bit & 31);
				}
			}
		}

		/// <summary>
		/// Drops digits behind the decimal point until the value has no more than 96 bits and no more than 28
		/// digits behind the point, and rounds what is left half to even.
		/// </summary>
		private static void Reduce(uint* value, ref int scale)
		{
			if (Fits(value) && scale <= MaxScale) return;

			uint last = 0;
			bool sticky = false;
			while (!Fits(value) || scale > MaxScale)
			{
				if (scale == 0) throw new OverflowException("Value was either too large or too small for a Decimal.");
				sticky |= last != 0;
				last = DivideSmall(value, 10);
				--scale;
			}

			if (last > 5 || (last == 5 && (sticky || (value[0] & 1) != 0)))
			{
				AddSmall(value, 1);
				if (!Fits(value))
				{
					if (scale == 0) throw new OverflowException("Value was either too large or too small for a Decimal.");
					last = DivideSmall(value, 10);
					--scale;
					if (last >= 5) AddSmall(value, 1);
				}
			}
		}

		// ---- arithmetic ----

		public static decimal Add(decimal d1, decimal d2) => AddSubtract(d1, d2, false);
		public static decimal Subtract(decimal d1, decimal d2) => AddSubtract(d1, d2, true);

		private static decimal AddSubtract(in decimal d1, in decimal d2, bool subtract)
		{
			uint* left = stackalloc uint[Limbs];
			uint* right = stackalloc uint[Limbs];
			Load(left, d1);
			Load(right, d2);

			int scale = d1.Scale;
			if (d2.Scale > scale)
			{
				ScaleUp(left, d2.Scale - scale);
				scale = d2.Scale;
			}
			else
			{
				ScaleUp(right, scale - d2.Scale);
			}

			bool negative = d1.IsNegative;
			if (negative == (d2.IsNegative != subtract))
			{
				Add(left, right);
			}
			else if (Compare(left, right) >= 0)
			{
				Subtract(left, right);
			}
			else
			{
				Subtract(right, left);
				Copy(left, right);
				negative = !negative;
			}

			Reduce(left, ref scale);
			return new decimal(left, negative, scale);
		}

		public static decimal Multiply(decimal d1, decimal d2)
		{
			uint* left = stackalloc uint[Limbs];
			uint* right = stackalloc uint[Limbs];
			uint* product = stackalloc uint[Limbs];
			Load(left, d1);
			Load(right, d2);
			Multiply(left, right, product);

			int scale = d1.Scale + d2.Scale;
			Reduce(product, ref scale);
			return new decimal(product, d1.IsNegative != d2.IsNegative, scale);
		}

		public static decimal Divide(decimal d1, decimal d2)
		{
			uint* dividend = stackalloc uint[Limbs];
			uint* divisor = stackalloc uint[Limbs];
			uint* quotient = stackalloc uint[Limbs];
			uint* remainder = stackalloc uint[Limbs];
			uint* next = stackalloc uint[Limbs];
			Load(dividend, d1);
			Load(divisor, d2);
			if (IsZero(divisor)) throw new DivideByZeroException();

			DivideRemainder(dividend, divisor, quotient, remainder);
			int scale = d1.Scale - d2.Scale;
			bool rounded = false;

			// more digits as long as something is left and there is room for them
			while (!IsZero(remainder) && scale < MaxScale)
			{
				MultiplySmall(remainder, 10);
				uint digit = 0;
				while (Compare(remainder, divisor) >= 0)
				{
					Subtract(remainder, divisor);
					++digit;
				}

				Copy(next, quotient);
				MultiplySmall(next, 10);
				AddSmall(next, digit);
				if (!Fits(next) && scale >= 0)
				{
					// the digit does not fit: it rounds the ones before it
					if (digit > 5 || (digit == 5 && (!IsZero(remainder) || (quotient[0] & 1) != 0))) AddSmall(quotient, 1);
					rounded = true;
					break;
				}
				Copy(quotient, next);
				++scale;
			}

			if (!rounded && !IsZero(remainder))
			{
				MultiplySmall(remainder, 2);
				int half = Compare(remainder, divisor);
				if (half > 0 || (half == 0 && (quotient[0] & 1) != 0)) AddSmall(quotient, 1);
			}

			if (scale < 0)
			{
				ScaleUp(quotient, -scale);
				scale = 0;
			}
			Reduce(quotient, ref scale);
			return new decimal(quotient, d1.IsNegative != d2.IsNegative, scale);
		}

		public static decimal Remainder(decimal d1, decimal d2)
		{
			uint* dividend = stackalloc uint[Limbs];
			uint* divisor = stackalloc uint[Limbs];
			uint* quotient = stackalloc uint[Limbs];
			uint* remainder = stackalloc uint[Limbs];
			Load(dividend, d1);
			Load(divisor, d2);
			if (IsZero(divisor)) throw new DivideByZeroException();

			int scale = d1.Scale;
			if (d2.Scale > scale)
			{
				ScaleUp(dividend, d2.Scale - scale);
				scale = d2.Scale;
			}
			else
			{
				ScaleUp(divisor, scale - d2.Scale);
			}

			DivideRemainder(dividend, divisor, quotient, remainder);
			return new decimal(remainder, d1.IsNegative, scale);
		}

		public static decimal Negate(decimal d) => d.IsZeroValue ? d : new decimal((int)d._lo, (int)d._mid, (int)d._hi, !d.IsNegative, d.Scale);

		public static decimal Abs(decimal d) => d.IsNegative ? Negate(d) : d;

		// ---- rounding ----

		/// <summary>The value with a number of digits behind the decimal point at most, rounded as the mode says.</summary>
		private static decimal RoundTo(in decimal d, int decimals, MidpointRounding mode)
		{
			int scale = d.Scale;
			if (scale <= decimals) return d;

			uint* value = stackalloc uint[Limbs];
			Load(value, d);
			uint last = 0;
			bool sticky = false;
			while (scale > decimals)
			{
				sticky |= last != 0;
				last = DivideSmall(value, 10);
				--scale;
			}

			bool negative = d.IsNegative;
			bool up;
			switch (mode)
			{
				case MidpointRounding.ToEven: up = last > 5 || (last == 5 && (sticky || (value[0] & 1) != 0)); break;
				case MidpointRounding.AwayFromZero: up = last >= 5; break;
				case MidpointRounding.ToZero: up = false; break;
				case MidpointRounding.ToNegativeInfinity: up = negative && (last != 0 || sticky); break;
				case MidpointRounding.ToPositiveInfinity: up = !negative && (last != 0 || sticky); break;
				default: throw new ArgumentException("The value '" + ((int)mode).ToString() + "' is not valid for this usage of the type MidpointRounding.", "mode");
			}
			if (up) AddSmall(value, 1);
			return new decimal(value, negative, scale);
		}

		public static decimal Truncate(decimal d) => RoundTo(d, 0, MidpointRounding.ToZero);
		public static decimal Floor(decimal d) => RoundTo(d, 0, MidpointRounding.ToNegativeInfinity);
		public static decimal Ceiling(decimal d) => RoundTo(d, 0, MidpointRounding.ToPositiveInfinity);
		public static decimal Round(decimal d) => RoundTo(d, 0, MidpointRounding.ToEven);
		public static decimal Round(decimal d, MidpointRounding mode) => RoundTo(d, 0, mode);
		public static decimal Round(decimal d, int decimals) => Round(d, decimals, MidpointRounding.ToEven);

		public static decimal Round(decimal d, int decimals, MidpointRounding mode)
		{
			if ((uint)decimals > MaxScale) throw new ArgumentOutOfRangeException("decimals", "Decimal can only round to between 0 and 28 digits of precision.");
			return RoundTo(d, decimals, mode);
		}

		// ---- comparing ----

		public static int Compare(decimal d1, decimal d2)
		{
			bool leftZero = d1.IsZeroValue, rightZero = d2.IsZeroValue;
			if (leftZero || rightZero)
			{
				if (leftZero && rightZero) return 0;
				if (leftZero) return d2.IsNegative ? 1 : -1;
				return d1.IsNegative ? -1 : 1;
			}
			if (d1.IsNegative != d2.IsNegative) return d1.IsNegative ? -1 : 1;

			uint* left = stackalloc uint[Limbs];
			uint* right = stackalloc uint[Limbs];
			Load(left, d1);
			Load(right, d2);
			if (d2.Scale > d1.Scale) ScaleUp(left, d2.Scale - d1.Scale);
			else ScaleUp(right, d1.Scale - d2.Scale);

			int result = Compare(left, right);
			return d1.IsNegative ? -result : result;
		}

		public int CompareTo(decimal value) => Compare(this, value);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is decimal other) return Compare(this, other);
			throw new ArgumentException("Object must be of type Decimal.");
		}

		public static bool Equals(decimal d1, decimal d2) => Compare(d1, d2) == 0;
		public bool Equals(decimal value) => Compare(this, value) == 0;
		public override bool Equals(object? value) => value is decimal other && Compare(this, other) == 0;

		/// <summary>The same for values that are equal, whatever their number of digits behind the point is.</summary>
		public override int GetHashCode()
		{
			uint* value = stackalloc uint[Limbs];
			uint* copy = stackalloc uint[Limbs];
			Load(value, this);
			if (IsZero(value)) return 0;

			int scale = Scale;
			while (scale > 0)
			{
				Copy(copy, value);
				if (DivideSmall(copy, 10) != 0) break;
				Copy(value, copy);
				--scale;
			}
			return (int)(value[0] ^ (value[1] * 31) ^ (value[2] * 961)) ^ (scale << 24) ^ (IsNegative ? 0x55555555 : 0);
		}

		public static decimal Max(decimal x, decimal y) => Compare(x, y) >= 0 ? x : y;
		public static decimal Min(decimal x, decimal y) => Compare(x, y) <= 0 ? x : y;
		public static int Sign(decimal d) => d.IsZeroValue ? 0 : (d.IsNegative ? -1 : 1);

		// ---- operators ----

		public static decimal operator +(decimal d) => d;
		public static decimal operator -(decimal d) => Negate(d);
		public static decimal operator ++(decimal d) => Add(d, One);
		public static decimal operator --(decimal d) => Subtract(d, One);
		public static decimal operator +(decimal d1, decimal d2) => AddSubtract(d1, d2, false);
		public static decimal operator -(decimal d1, decimal d2) => AddSubtract(d1, d2, true);
		public static decimal operator *(decimal d1, decimal d2) => Multiply(d1, d2);
		public static decimal operator /(decimal d1, decimal d2) => Divide(d1, d2);
		public static decimal operator %(decimal d1, decimal d2) => Remainder(d1, d2);
		public static bool operator ==(decimal d1, decimal d2) => Compare(d1, d2) == 0;
		public static bool operator !=(decimal d1, decimal d2) => Compare(d1, d2) != 0;
		public static bool operator <(decimal d1, decimal d2) => Compare(d1, d2) < 0;
		public static bool operator <=(decimal d1, decimal d2) => Compare(d1, d2) <= 0;
		public static bool operator >(decimal d1, decimal d2) => Compare(d1, d2) > 0;
		public static bool operator >=(decimal d1, decimal d2) => Compare(d1, d2) >= 0;

		// ---- conversions ----

		public static implicit operator decimal(byte value) => new decimal((uint)value);
		public static implicit operator decimal(sbyte value) => new decimal((int)value);
		public static implicit operator decimal(short value) => new decimal((int)value);
		public static implicit operator decimal(ushort value) => new decimal((uint)value);
		public static implicit operator decimal(char value) => new decimal((uint)value);
		public static implicit operator decimal(int value) => new decimal(value);
		public static implicit operator decimal(uint value) => new decimal(value);
		public static implicit operator decimal(long value) => new decimal(value);
		public static implicit operator decimal(ulong value) => new decimal(value);
		public static explicit operator decimal(float value) => new decimal(value);
		public static explicit operator decimal(double value) => new decimal(value);

		public static explicit operator byte(decimal value) => ToByte(value);
		public static explicit operator sbyte(decimal value) => ToSByte(value);
		public static explicit operator char(decimal value) => (char)ToInteger(value, 0, char.MaxValue, "a character");
		public static explicit operator short(decimal value) => ToInt16(value);
		public static explicit operator ushort(decimal value) => ToUInt16(value);
		public static explicit operator int(decimal value) => ToInt32(value);
		public static explicit operator uint(decimal value) => ToUInt32(value);
		public static explicit operator long(decimal value) => ToInt64(value);
		public static explicit operator ulong(decimal value) => ToUInt64(value);
		public static explicit operator float(decimal value) => ToSingle(value);
		public static explicit operator double(decimal value) => ToDouble(value);

		/// <summary>The whole part as an integer; an OverflowException with the given text when it is out of range.</summary>
		private static long ToInteger(in decimal d, long minimum, ulong maximum, string type)
		{
			decimal whole = RoundTo(d, 0, MidpointRounding.ToZero);
			ulong magnitude = ((ulong)whole._mid << 32) | whole._lo;
			ulong limit = whole.IsNegative ? unchecked(0ul - (ulong)minimum) : maximum;
			if (whole._hi != 0 || magnitude > limit) throw new OverflowException("Value was either too large or too small for " + type + ".");
			return whole.IsNegative ? unchecked((long)(0ul - magnitude)) : (long)magnitude;
		}

		public static byte ToByte(decimal value) => (byte)ToInteger(value, 0, byte.MaxValue, "an unsigned byte");
		public static sbyte ToSByte(decimal value) => (sbyte)ToInteger(value, sbyte.MinValue, (ulong)sbyte.MaxValue, "a signed byte");
		public static short ToInt16(decimal value) => (short)ToInteger(value, short.MinValue, (ulong)short.MaxValue, "an Int16");
		public static ushort ToUInt16(decimal value) => (ushort)ToInteger(value, 0, ushort.MaxValue, "a UInt16");
		public static int ToInt32(decimal d) => (int)ToInteger(d, int.MinValue, int.MaxValue, "an Int32");
		public static uint ToUInt32(decimal d) => (uint)ToInteger(d, 0, uint.MaxValue, "a UInt32");
		public static long ToInt64(decimal d) => ToInteger(d, long.MinValue, long.MaxValue, "an Int64");
		public static ulong ToUInt64(decimal d) => (ulong)ToInteger(d, 0, ulong.MaxValue, "a UInt64");

		public static double ToDouble(decimal d)
		{
			double value = ((double)(((ulong)d._mid << 32) | d._lo) + (double)d._hi * 4294967296.0 * 4294967296.0) / s_doublePowers10[d.Scale];
			return d.IsNegative ? -value : value;
		}

		public static float ToSingle(decimal d) => (float)ToDouble(d);

		public static decimal FromOACurrency(long cy) => Divide(new decimal(cy), new decimal(10000));

		public static long ToOACurrency(decimal value) => ToInt64(RoundTo(Multiply(value, new decimal(10000)), 0, MidpointRounding.ToEven));

		// ---- text ----

		/// <summary>The digits of the 96 bit integer without leading zeros; none for zero.</summary>
		private char[] Digits(out int count)
		{
			uint* value = stackalloc uint[Limbs];
			Load(value, this);

			var reversed = new char[30];
			int length = 0;
			while (!IsZero(value)) reversed[length++] = (char)('0' + DivideSmall(value, 10));

			var digits = new char[length + 1];
			for (int i = 0; i < length; ++i) digits[i] = reversed[length - 1 - i];
			count = length;
			return digits;
		}

		public override string ToString() => ToString(null, null);
		public string ToString(string? format) => ToString(format, null);
		public string ToString(IFormatProvider? provider) => ToString(null, provider);

		public string ToString(string? format, IFormatProvider? provider)
		{
			char[] digits = Digits(out int count);
			return Number.FormatDecimal(IsNegative, digits, count, Scale, format);
		}

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format), provider), destination, out charsWritten);
		}

		public static decimal Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Parse(s.AsSpan(), NumberStyles.Number, null);
		}

		public static decimal Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Parse(s.AsSpan(), style, null);
		}

		public static decimal Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Parse(s.AsSpan(), NumberStyles.Number, provider);
		}

		public static decimal Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Parse(s.AsSpan(), style, provider);
		}

		public static decimal Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s, NumberStyles.Number, provider);

		public static decimal Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Number, IFormatProvider? provider = null)
		{
			int status = ParseCore(s, style, out decimal result);
			if (status == 1) throw new FormatException("The input string '" + new string(s) + "' was not in a correct format.");
			if (status == 2) throw new OverflowException("Value was either too large or too small for a Decimal.");
			return result;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out decimal result)
		{
			if (s == null)
			{
				result = Zero;
				return false;
			}
			return ParseCore(s.AsSpan(), NumberStyles.Number, out result) == 0;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out decimal result) => ParseCore(s, NumberStyles.Number, out result) == 0;

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out decimal result) => TryParse(s, out result);

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out decimal result) => ParseCore(s, NumberStyles.Number, out result) == 0;

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out decimal result)
		{
			if (s == null)
			{
				result = Zero;
				return false;
			}
			return ParseCore(s.AsSpan(), style, out result) == 0;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out decimal result) => ParseCore(s, style, out result) == 0;

		/// <summary>0: read; 1: not a number; 2: too large.</summary>
		private static int ParseCore(ReadOnlySpan<char> text, NumberStyles style, out decimal result)
		{
			result = Zero;
			if (!Number.TryParseDecimalDigits(text, style, out char[] digits, out int count, out int pointPosition, out int decimalPlaces, out bool negative, out bool tail)) return 1;

			// the value is 0.digits * 10^pointPosition; as many digits behind the point as were written, up to 28
			int scale = decimalPlaces > MaxScale ? MaxScale : (decimalPlaces < 0 ? 0 : decimalPlaces);
			int wanted = pointPosition + scale;

			uint* value = stackalloc uint[Limbs];
			uint* next = stackalloc uint[Limbs];
			Clear(value);

			// too small for any digit
			if (wanted < 0)
			{
				result = new decimal(value, false, MaxScale);
				return 0;
			}

			int taken = 0;
			while (taken < wanted)
			{
				Copy(next, value);
				MultiplySmall(next, 10);
				AddSmall(next, taken < count ? (uint)(digits[taken] - '0') : 0u);
				if (!Fits(next)) break;
				Copy(value, next);
				++taken;
			}

			if (taken < wanted)
			{
				// not every digit fits: the ones in front of the point have to
				if (taken < pointPosition) return 2;
				scale = taken - pointPosition;
			}

			// the first digit that was left out rounds the last one, half to even
			if (taken < count)
			{
				int first = digits[taken] - '0';
				bool more = tail;
				for (int i = taken + 1; i < count && !more; ++i) more = digits[i] != '0';
				if (first > 5 || (first == 5 && (more || (value[0] & 1) != 0)))
				{
					AddSmall(value, 1);
					if (!Fits(value))
					{
						if (scale == 0) return 2;
						if (DivideSmall(value, 10) >= 5) AddSmall(value, 1);
						--scale;
					}
				}
			}

			result = new decimal(value, negative, scale);
			return 0;
		}
	}
}
