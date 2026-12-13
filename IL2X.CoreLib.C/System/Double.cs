using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using IL2X;

namespace System
{
#pragma warning disable CS1718 // comparing a value to itself is how NaN is detected

	// Single and Double share one shape: formatting and parsing are done by Number (culture invariant), and the
	// static members are the ones .NET makes public on each type through its generic math interfaces.
	//
	// Deviations from .NET:
	// - The generic math interfaces themselves (INumber<T>, ...) do not exist, and neither does the non generic
	//   IComparable; format providers are ignored.
	// - Asin, Acos, Atan, Log10 and Log2 of Single are computed in double precision and rounded, which can differ
	//   in the last bit from the single precision functions .NET calls. Log2 is computed from the natural
	//   logarithm (C89 has no log2); it is exact for powers of two and can differ in the last bit otherwise.
	// - FusedMultiplyAdd is computed with integers (C89 has no fma). The result is the correctly rounded one,
	//   as in .NET, but it is much slower than the instruction .NET uses.
	// - ReciprocalEstimate and ReciprocalSqrtEstimate are the exact 1 / x and 1 / Sqrt(x).
	// - Double.Round with digits is Math.Round(value, digits) of this library for the mode ToEven, which rounds
	//   the exact decimal value (see there: that is what .NET 11 does). The versions of .NET before it scale by
	//   a power of ten, round and divide, and so do the other modes here and all modes of Single.Round. The two
	//   ways differ for values like 0.35 with one digit: the double is a little less than 0.35 (0.3 when rounded
	//   exactly) but exactly 3.5 after the multiplication by ten (0.4).

	public readonly partial struct Single : IEquatable<float>, IComparable<float>, IFormattable, ISpanFormattable
	{
		private readonly float m_value;

		public const float MaxValue = 3.40282347E+38F;
		public const float MinValue = -3.40282347E+38F;
		public const float Epsilon = 1.401298E-45F;
		public const float PositiveInfinity = 1.0F / 0.0F;
		public const float NegativeInfinity = -1.0F / 0.0F;
		public const float NaN = 0.0F / 0.0F;
		public const float NegativeZero = -0.0F;
		public const float E = 2.71828183F;
		public const float Pi = 3.14159265F;
		public const float Tau = 6.283185307F;

		public static bool IsNaN(float f) => f != f;
		public static bool IsInfinity(float f) => f == PositiveInfinity || f == NegativeInfinity;
		public static bool IsPositiveInfinity(float f) => f == PositiveInfinity;
		public static bool IsNegativeInfinity(float f) => f == NegativeInfinity;
		public static bool IsFinite(float f) => f - f == 0;

		/// <summary>The sign bit is set, which is also the case for -0 and can be for NaN.</summary>
		public static bool IsNegative(float f) => BitConverter.SingleToInt32Bits(f) < 0;

		public static bool IsPositive(float f) => BitConverter.SingleToInt32Bits(f) >= 0;
		public static bool IsRealNumber(float f) => f == f;

		public static bool IsNormal(float f)
		{
			int bits = BitConverter.SingleToInt32Bits(f) & 0x7FFFFFFF;
			return bits < 0x7F800000 && bits != 0 && (bits & 0x7F800000) != 0;
		}

		public static bool IsSubnormal(float f)
		{
			int bits = BitConverter.SingleToInt32Bits(f) & 0x7FFFFFFF;
			return bits < 0x7F800000 && bits != 0 && (bits & 0x7F800000) == 0;
		}

		public static bool IsInteger(float value) => IsFinite(value) && value == Truncate(value);
		public static bool IsEvenInteger(float value) => IsInteger(value) && value - 2.0F * Floor(value / 2.0F) == 0.0F;
		public static bool IsOddInteger(float value) => IsInteger(value) && value - 2.0F * Floor(value / 2.0F) == 1.0F;

		public static bool IsPow2(float value)
		{
			int bits = BitConverter.SingleToInt32Bits(value);
			if (bits <= 0) return false;

			int exponent = (bits >> 23) & 0xFF;
			int fraction = bits & 0x7FFFFF;
			if (exponent == 0) return (fraction & (fraction - 1)) == 0;
			return exponent != 0xFF && fraction == 0;
		}

		/// <summary>The shortest text that reads back as the same value, like in .NET; always culture invariant.</summary>
		public override string ToString() => Number.SingleToString(m_value);

		public string ToString(string? format) => Number.FormatSingle(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.SingleToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatSingle(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		/// <summary>Like in .NET, zero and negative zero have the same hash code, and so have all the NaN values.</summary>
		public override int GetHashCode()
		{
			int bits = BitConverter.SingleToInt32Bits(m_value);
			if (m_value != m_value || m_value == 0) bits &= 0x7F800000;
			return bits;
		}

		public override bool Equals(object? obj) => obj is float other && Equals(other);
		public bool Equals(float obj) => m_value == obj || (IsNaN(m_value) && IsNaN(obj));

		/// <summary>Like in .NET, NaN is smaller than every other value and equal to itself.</summary>
		public int CompareTo(float value)
		{
			if (m_value < value) return -1;
			if (m_value > value) return 1;
			if (m_value == value) return 0;
			if (IsNaN(m_value)) return IsNaN(value) ? 0 : -1;
			return 1;
		}

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is float other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Single.");
		}

		// ---- parsing ----

		public static float Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseSingle(s.AsSpan(), NumberStyles.Float | NumberStyles.AllowThousands);
		}

		public static float Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseSingle(s.AsSpan(), style);
		}

		public static float Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseSingle(s.AsSpan(), NumberStyles.Float | NumberStyles.AllowThousands);
		}

		public static float Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseSingle(s.AsSpan(), style);
		}

		public static float Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Float | NumberStyles.AllowThousands, IFormatProvider? provider = null)
		{
			return Number.ParseSingle(s, style);
		}

		public static float Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return Number.ParseSingle(s, NumberStyles.Float | NumberStyles.AllowThousands);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out float result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			return Number.TryParseSingle(s.AsSpan(), NumberStyles.Float | NumberStyles.AllowThousands, out result);
		}

		public static bool TryParse(ReadOnlySpan<char> s, out float result)
		{
			return Number.TryParseSingle(s, NumberStyles.Float | NumberStyles.AllowThousands, out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out float result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			return Number.TryParseSingle(s.AsSpan(), style, out result);
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out float result)
		{
			return Number.TryParseSingle(s, style, out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out float result) => TryParse(s, out result);
		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out float result) => TryParse(s, out result);

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static float Abs(float value) => MathF.Abs(value);
		public static float Sqrt(float x) => MathF.Sqrt(x);
		public static float Ceiling(float x) => MathF.Ceiling(x);
		public static float Floor(float x) => MathF.Floor(x);
		public static float Truncate(float x) => MathF.Truncate(x);
		public static float Sin(float x) => MathF.Sin(x);
		public static float Cos(float x) => MathF.Cos(x);
		public static float Tan(float x) => MathF.Tan(x);
		public static (float Sin, float Cos) SinCos(float x) => (MathF.Sin(x), MathF.Cos(x));
		public static float Atan2(float y, float x) => MathF.Atan2(y, x);
		public static float Pow(float x, float y) => MathF.Pow(x, y);
		public static float Exp(float x) => MathF.Exp(x);
		public static float Log(float x) => MathF.Log(x);
		public static float Asin(float x) => (float)FloatingPointMath.Asin(x);
		public static float Acos(float x) => (float)FloatingPointMath.Acos(x);
		public static float Atan(float x) => (float)FloatingPointMath.Atan(x);
		public static float Log10(float x) => (float)FloatingPointMath.Log10(x);
		public static float Log2(float x) => (float)FloatingPointMath.Log2(x);

		public static float Log(float x, float newBase)
		{
			if (IsNaN(x)) return x;
			if (IsNaN(newBase)) return newBase;
			if (newBase == 1) return NaN;
			if (x != 1 && (newBase == 0 || IsPositiveInfinity(newBase))) return NaN;
			return MathF.Log(x) / MathF.Log(newBase);
		}

		/// <summary>The IEEE 754 maximum, like in .NET: NaN wins over everything else and -0 is smaller than +0.</summary>
		public static float Max(float x, float y) => Math.Max(x, y);

		/// <summary>The IEEE 754 minimum, like in .NET: NaN wins over everything else and -0 is smaller than +0.</summary>
		public static float Min(float x, float y) => Math.Min(x, y);

		public static float MaxNumber(float x, float y)
		{
			if (x != y) return IsNaN(y) ? x : (y < x ? x : y);
			return IsNegative(y) ? x : y;
		}

		public static float MinNumber(float x, float y)
		{
			if (x != y) return IsNaN(y) ? x : (x < y ? x : y);
			return IsNegative(x) ? x : y;
		}

		public static float MaxMagnitude(float x, float y)
		{
			float absoluteX = MathF.Abs(x);
			float absoluteY = MathF.Abs(y);
			if (absoluteX > absoluteY || IsNaN(absoluteX)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? y : x;
			return y;
		}

		public static float MinMagnitude(float x, float y)
		{
			float absoluteX = MathF.Abs(x);
			float absoluteY = MathF.Abs(y);
			if (absoluteX < absoluteY || IsNaN(absoluteX)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? x : y;
			return y;
		}

		public static float MaxMagnitudeNumber(float x, float y)
		{
			float absoluteX = MathF.Abs(x);
			float absoluteY = MathF.Abs(y);
			if (absoluteX > absoluteY || IsNaN(absoluteY)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? y : x;
			return y;
		}

		public static float MinMagnitudeNumber(float x, float y)
		{
			float absoluteX = MathF.Abs(x);
			float absoluteY = MathF.Abs(y);
			if (absoluteX < absoluteY || IsNaN(absoluteY)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? x : y;
			return y;
		}

		/// <summary>Like in .NET the limits are checked first, and a NaN value stays NaN.</summary>
		public static float Clamp(float value, float min, float max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static int Sign(float value)
		{
			if (value < 0) return -1;
			if (value > 0) return 1;
			if (value == 0) return 0;
			throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");
		}

		public static float CopySign(float value, float sign)
		{
			int bits = (BitConverter.SingleToInt32Bits(value) & 0x7FFFFFFF) | (BitConverter.SingleToInt32Bits(sign) & unchecked((int)0x80000000));
			return BitConverter.Int32BitsToSingle(bits);
		}

		/// <summary>The next larger value.</summary>
		public static float BitIncrement(float x)
		{
			int bits = BitConverter.SingleToInt32Bits(x);

			// NaN and the positive infinity stay as they are
			if ((bits & 0x7F800000) == 0x7F800000) return bits == unchecked((int)0xFF800000) ? MinValue : x;
			if (bits == unchecked((int)0x80000000)) return Epsilon;

			bits += bits < 0 ? -1 : 1;
			return BitConverter.Int32BitsToSingle(bits);
		}

		/// <summary>The next smaller value.</summary>
		public static float BitDecrement(float x)
		{
			int bits = BitConverter.SingleToInt32Bits(x);

			// NaN and the negative infinity stay as they are
			if ((bits & 0x7F800000) == 0x7F800000) return bits == 0x7F800000 ? MaxValue : x;
			if (bits == 0) return -Epsilon;

			bits += bits < 0 ? 1 : -1;
			return BitConverter.Int32BitsToSingle(bits);
		}

		public static float Lerp(float value1, float value2, float amount) => (value1 * (1.0F - amount)) + (value2 * amount);

		/// <summary>left * right + addend, rounded once.</summary>
		public static float FusedMultiplyAdd(float left, float right, float addend)
		{
			// not a number, infinite or zero factors: the product has no rounding error that could get lost
			if (!IsFinite(left) || !IsFinite(right) || IsNaN(addend) || left == 0 || right == 0) return left * right + addend;

			// the exact product is finite even when the rounded one would not be
			if (IsInfinity(addend)) return addend;

			ulong bits = Number.FusedMultiplyAdd(
				(uint)BitConverter.SingleToInt32Bits(left),
				(uint)BitConverter.SingleToInt32Bits(right),
				(uint)BitConverter.SingleToInt32Bits(addend), 24, 8);
			return BitConverter.Int32BitsToSingle((int)(uint)bits);
		}

		public static float ReciprocalEstimate(float x) => 1.0F / x;
		public static float ReciprocalSqrtEstimate(float x) => 1.0F / MathF.Sqrt(x);

		public static float Round(float x) => MathF.Round(x);
		public static float Round(float x, int digits) => Round(x, digits, MidpointRounding.ToEven);

		public static float Round(float x, MidpointRounding mode)
		{
			switch (mode)
			{
				case MidpointRounding.ToEven: return MathF.Round(x);
				case MidpointRounding.AwayFromZero: return MathF.Truncate(x + CopySign(0.49999997F, x));
				case MidpointRounding.ToZero: return MathF.Truncate(x);
				case MidpointRounding.ToNegativeInfinity: return MathF.Floor(x);
				case MidpointRounding.ToPositiveInfinity: return MathF.Ceiling(x);
				default: throw new ArgumentException("The value '" + ((int)mode).ToString() + "' is not valid for this usage of the type MidpointRounding.", "mode");
			}
		}

		public static float Round(float x, int digits, MidpointRounding mode)
		{
			if ((uint)digits > 6u) throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 6, inclusive.");
			if ((uint)mode > (uint)MidpointRounding.ToPositiveInfinity)
			{
				throw new ArgumentException("The value '" + ((int)mode).ToString() + "' is not valid for this usage of the type MidpointRounding.", "mode");
			}

			if (MathF.Abs(x) < 1E8F)
			{
				float power10 = 1.0F;
				for (int i = 0; i != digits; ++i) power10 *= 10.0F;
				x = Round(x * power10, mode) / power10;
			}

			return x;
		}
	}

	public readonly partial struct Double : IEquatable<double>, IComparable<double>, IFormattable, ISpanFormattable
	{
		private readonly double m_value;

		public const double MaxValue = 1.7976931348623157E+308;
		public const double MinValue = -1.7976931348623157E+308;
		public const double Epsilon = 4.9406564584124654E-324;
		public const double PositiveInfinity = 1.0 / 0.0;
		public const double NegativeInfinity = -1.0 / 0.0;
		public const double NaN = 0.0 / 0.0;
		public const double NegativeZero = -0.0;
		public const double E = 2.7182818284590452354;
		public const double Pi = 3.14159265358979323846;
		public const double Tau = 6.283185307179586476925;

		public static bool IsNaN(double d) => d != d;
		public static bool IsInfinity(double d) => d == PositiveInfinity || d == NegativeInfinity;
		public static bool IsPositiveInfinity(double d) => d == PositiveInfinity;
		public static bool IsNegativeInfinity(double d) => d == NegativeInfinity;
		public static bool IsFinite(double d) => d - d == 0;

		/// <summary>The sign bit is set, which is also the case for -0 and can be for NaN.</summary>
		public static bool IsNegative(double d) => BitConverter.DoubleToInt64Bits(d) < 0;

		public static bool IsPositive(double d) => BitConverter.DoubleToInt64Bits(d) >= 0;
		public static bool IsRealNumber(double d) => d == d;

		public static bool IsNormal(double d)
		{
			long bits = BitConverter.DoubleToInt64Bits(d) & 0x7FFFFFFFFFFFFFFFL;
			return bits < 0x7FF0000000000000L && bits != 0 && (bits & 0x7FF0000000000000L) != 0;
		}

		public static bool IsSubnormal(double d)
		{
			long bits = BitConverter.DoubleToInt64Bits(d) & 0x7FFFFFFFFFFFFFFFL;
			return bits < 0x7FF0000000000000L && bits != 0 && (bits & 0x7FF0000000000000L) == 0;
		}

		public static bool IsInteger(double value) => IsFinite(value) && value == Truncate(value);
		public static bool IsEvenInteger(double value) => IsInteger(value) && value - 2.0 * Floor(value / 2.0) == 0.0;
		public static bool IsOddInteger(double value) => IsInteger(value) && value - 2.0 * Floor(value / 2.0) == 1.0;

		public static bool IsPow2(double value)
		{
			long bits = BitConverter.DoubleToInt64Bits(value);
			if (bits <= 0) return false;

			int exponent = (int)(bits >> 52) & 0x7FF;
			long fraction = bits & 0xFFFFFFFFFFFFFL;
			if (exponent == 0) return (fraction & (fraction - 1)) == 0;
			return exponent != 0x7FF && fraction == 0;
		}

		/// <summary>The shortest text that reads back as the same value, like in .NET; always culture invariant.</summary>
		public override string ToString() => Number.DoubleToString(m_value);

		public string ToString(string? format) => Number.FormatDouble(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.DoubleToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatDouble(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		/// <summary>Like in .NET, zero and negative zero have the same hash code, and so have all the NaN values.</summary>
		public override int GetHashCode()
		{
			long bits = BitConverter.DoubleToInt64Bits(m_value);
			if (m_value != m_value || m_value == 0) bits &= 0x7FF0000000000000L;
			return (int)bits ^ (int)(bits >> 32);
		}

		public override bool Equals(object? obj) => obj is double other && Equals(other);
		public bool Equals(double obj) => m_value == obj || (IsNaN(m_value) && IsNaN(obj));

		/// <summary>Like in .NET, NaN is smaller than every other value and equal to itself.</summary>
		public int CompareTo(double value)
		{
			if (m_value < value) return -1;
			if (m_value > value) return 1;
			if (m_value == value) return 0;
			if (IsNaN(m_value)) return IsNaN(value) ? 0 : -1;
			return 1;
		}

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is double other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Double.");
		}

		// ---- parsing ----

		public static double Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseDouble(s.AsSpan(), NumberStyles.Float | NumberStyles.AllowThousands);
		}

		public static double Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseDouble(s.AsSpan(), style);
		}

		public static double Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseDouble(s.AsSpan(), NumberStyles.Float | NumberStyles.AllowThousands);
		}

		public static double Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Number.ParseDouble(s.AsSpan(), style);
		}

		public static double Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Float | NumberStyles.AllowThousands, IFormatProvider? provider = null)
		{
			return Number.ParseDouble(s, style);
		}

		public static double Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return Number.ParseDouble(s, NumberStyles.Float | NumberStyles.AllowThousands);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out double result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			return Number.TryParseDouble(s.AsSpan(), NumberStyles.Float | NumberStyles.AllowThousands, out result);
		}

		public static bool TryParse(ReadOnlySpan<char> s, out double result)
		{
			return Number.TryParseDouble(s, NumberStyles.Float | NumberStyles.AllowThousands, out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out double result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			return Number.TryParseDouble(s.AsSpan(), style, out result);
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out double result)
		{
			return Number.TryParseDouble(s, style, out result);
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out double result) => TryParse(s, out result);
		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out double result) => TryParse(s, out result);

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static double Abs(double value) => Math.Abs(value);
		public static double Sqrt(double x) => Math.Sqrt(x);
		public static double Ceiling(double x) => Math.Ceiling(x);
		public static double Floor(double x) => Math.Floor(x);
		public static double Truncate(double x) => Math.Truncate(x);
		public static double Sin(double x) => Math.Sin(x);
		public static double Cos(double x) => Math.Cos(x);
		public static double Tan(double x) => Math.Tan(x);
		public static (double Sin, double Cos) SinCos(double x) => (Math.Sin(x), Math.Cos(x));
		public static double Atan2(double y, double x) => Math.Atan2(y, x);
		public static double Pow(double x, double y) => Math.Pow(x, y);
		public static double Exp(double x) => Math.Exp(x);
		public static double Log(double x) => Math.Log(x);
		public static double Asin(double x) => FloatingPointMath.Asin(x);
		public static double Acos(double x) => FloatingPointMath.Acos(x);
		public static double Atan(double x) => FloatingPointMath.Atan(x);
		public static double Log10(double x) => FloatingPointMath.Log10(x);
		public static double Log2(double x) => FloatingPointMath.Log2(x);

		public static double Log(double x, double newBase)
		{
			if (IsNaN(x)) return x;
			if (IsNaN(newBase)) return newBase;
			if (newBase == 1) return NaN;
			if (x != 1 && (newBase == 0 || IsPositiveInfinity(newBase))) return NaN;
			return Math.Log(x) / Math.Log(newBase);
		}

		/// <summary>The IEEE 754 maximum, like in .NET: NaN wins over everything else and -0 is smaller than +0.</summary>
		public static double Max(double x, double y) => Math.Max(x, y);

		/// <summary>The IEEE 754 minimum, like in .NET: NaN wins over everything else and -0 is smaller than +0.</summary>
		public static double Min(double x, double y) => Math.Min(x, y);

		public static double MaxNumber(double x, double y)
		{
			if (x != y) return IsNaN(y) ? x : (y < x ? x : y);
			return IsNegative(y) ? x : y;
		}

		public static double MinNumber(double x, double y)
		{
			if (x != y) return IsNaN(y) ? x : (x < y ? x : y);
			return IsNegative(x) ? x : y;
		}

		public static double MaxMagnitude(double x, double y)
		{
			double absoluteX = Math.Abs(x);
			double absoluteY = Math.Abs(y);
			if (absoluteX > absoluteY || IsNaN(absoluteX)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? y : x;
			return y;
		}

		public static double MinMagnitude(double x, double y)
		{
			double absoluteX = Math.Abs(x);
			double absoluteY = Math.Abs(y);
			if (absoluteX < absoluteY || IsNaN(absoluteX)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? x : y;
			return y;
		}

		public static double MaxMagnitudeNumber(double x, double y)
		{
			double absoluteX = Math.Abs(x);
			double absoluteY = Math.Abs(y);
			if (absoluteX > absoluteY || IsNaN(absoluteY)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? y : x;
			return y;
		}

		public static double MinMagnitudeNumber(double x, double y)
		{
			double absoluteX = Math.Abs(x);
			double absoluteY = Math.Abs(y);
			if (absoluteX < absoluteY || IsNaN(absoluteY)) return x;
			if (absoluteX == absoluteY) return IsNegative(x) ? x : y;
			return y;
		}

		/// <summary>Like in .NET the limits are checked first, and a NaN value stays NaN.</summary>
		public static double Clamp(double value, double min, double max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static int Sign(double value)
		{
			if (value < 0) return -1;
			if (value > 0) return 1;
			if (value == 0) return 0;
			throw new ArithmeticException("Function does not accept floating point Not-a-Number values.");
		}

		public static double CopySign(double value, double sign)
		{
			long bits = (BitConverter.DoubleToInt64Bits(value) & 0x7FFFFFFFFFFFFFFFL) | (BitConverter.DoubleToInt64Bits(sign) & unchecked((long)0x8000000000000000L));
			return BitConverter.Int64BitsToDouble(bits);
		}

		/// <summary>The next larger value.</summary>
		public static double BitIncrement(double x)
		{
			long bits = BitConverter.DoubleToInt64Bits(x);

			// NaN and the positive infinity stay as they are
			if ((bits & 0x7FF0000000000000L) == 0x7FF0000000000000L) return bits == unchecked((long)0xFFF0000000000000L) ? MinValue : x;
			if (bits == unchecked((long)0x8000000000000000L)) return Epsilon;

			bits += bits < 0 ? -1 : 1;
			return BitConverter.Int64BitsToDouble(bits);
		}

		/// <summary>The next smaller value.</summary>
		public static double BitDecrement(double x)
		{
			long bits = BitConverter.DoubleToInt64Bits(x);

			// NaN and the negative infinity stay as they are
			if ((bits & 0x7FF0000000000000L) == 0x7FF0000000000000L) return bits == 0x7FF0000000000000L ? MaxValue : x;
			if (bits == 0) return -Epsilon;

			bits += bits < 0 ? 1 : -1;
			return BitConverter.Int64BitsToDouble(bits);
		}

		public static double Lerp(double value1, double value2, double amount) => (value1 * (1.0 - amount)) + (value2 * amount);

		/// <summary>left * right + addend, rounded once.</summary>
		public static double FusedMultiplyAdd(double left, double right, double addend)
		{
			// not a number, infinite or zero factors: the product has no rounding error that could get lost
			if (!IsFinite(left) || !IsFinite(right) || IsNaN(addend) || left == 0 || right == 0) return left * right + addend;

			// the exact product is finite even when the rounded one would not be
			if (IsInfinity(addend)) return addend;

			ulong bits = Number.FusedMultiplyAdd(
				(ulong)BitConverter.DoubleToInt64Bits(left),
				(ulong)BitConverter.DoubleToInt64Bits(right),
				(ulong)BitConverter.DoubleToInt64Bits(addend), 53, 11);
			return BitConverter.Int64BitsToDouble((long)bits);
		}

		public static double ReciprocalEstimate(double x) => 1.0 / x;
		public static double ReciprocalSqrtEstimate(double x) => 1.0 / Math.Sqrt(x);

		public static double Round(double x) => Math.Round(x);
		public static double Round(double x, int digits) => Math.Round(x, digits);

		public static double Round(double x, MidpointRounding mode)
		{
			switch (mode)
			{
				case MidpointRounding.ToEven: return Math.Round(x);
				case MidpointRounding.AwayFromZero: return Math.Truncate(x + CopySign(0.49999999999999994, x));
				case MidpointRounding.ToZero: return Math.Truncate(x);
				case MidpointRounding.ToNegativeInfinity: return Math.Floor(x);
				case MidpointRounding.ToPositiveInfinity: return Math.Ceiling(x);
				default: throw new ArgumentException("The value '" + ((int)mode).ToString() + "' is not valid for this usage of the type MidpointRounding.", "mode");
			}
		}

		public static double Round(double x, int digits, MidpointRounding mode)
		{
			if ((uint)digits > 15u) throw new ArgumentOutOfRangeException("digits", "Rounding digits must be between 0 and 15, inclusive.");
			if ((uint)mode > (uint)MidpointRounding.ToPositiveInfinity)
			{
				throw new ArgumentException("The value '" + ((int)mode).ToString() + "' is not valid for this usage of the type MidpointRounding.", "mode");
			}

			if (mode == MidpointRounding.ToEven) return Math.Round(x, digits);

			if (Math.Abs(x) < 1E16)
			{
				double power10 = 1.0;
				for (int i = 0; i != digits; ++i) power10 *= 10.0;
				x = Round(x * power10, mode) / power10;
			}

			return x;
		}
	}

	/// <summary>
	/// The functions of the C library that Single and Double need and System.Math does not have (yet); they are
	/// meant to be replaced by calls to Math and MathF.
	/// </summary>
	internal static class FloatingPointMath
	{
		[NativeExtern(NativeTarget.C, "asin", Header = "<math.h>")]
		internal static extern double Asin(double d);

		[NativeExtern(NativeTarget.C, "acos", Header = "<math.h>")]
		internal static extern double Acos(double d);

		[NativeExtern(NativeTarget.C, "atan", Header = "<math.h>")]
		internal static extern double Atan(double d);

		[NativeExtern(NativeTarget.C, "log10", Header = "<math.h>")]
		internal static extern double Log10(double d);

		/// <summary>
		/// The logarithm to base 2, which C89 does not have: the power of two is split off, so that powers of
		/// two give exact results, and the natural logarithm of what is left (between 0.5 and 1) is scaled.
		/// </summary>
		internal static double Log2(double d)
		{
			if (!(d > 0) || d == double.PositiveInfinity) return d == 0 ? double.NegativeInfinity : (d > 0 ? d : double.NaN);

			long bits = BitConverter.DoubleToInt64Bits(d);
			int exponent = (int)(bits >> 52) & 0x7FF;
			if (exponent == 0)
			{
				// subnormal: scale by 2^54 first
				bits = BitConverter.DoubleToInt64Bits(d * 18014398509481984.0);
				exponent = ((int)(bits >> 52) & 0x7FF) - 54;
			}

			// the mantissa as a value from 1 up to 2
			double mantissa = BitConverter.Int64BitsToDouble((bits & 0xFFFFFFFFFFFFFL) | 0x3FF0000000000000L);
			exponent -= 1023;

			// keep it close to 1, where the logarithm is small, so that the sum does not lose digits
			if (mantissa > 1.4142135623730951)
			{
				mantissa *= 0.5;
				++exponent;
			}

			return exponent + Math.Log(mantissa) * 1.4426950408889634;
		}
	}
}
