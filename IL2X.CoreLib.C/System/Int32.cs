using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System
{
	// The integer types share one shape: formatting and parsing are done by Number (culture invariant), and the
	// static members are the ones .NET makes public on each type through its generic math interfaces.
	// Deviation from .NET: the generic math interfaces themselves (INumber<T>, ...) do not exist, and neither do
	// the members that need them (CreateChecked, CreateSaturating, CreateTruncating); format providers are
	// ignored.

	public readonly partial struct Int32 : IEquatable<int>, IComparable, IComparable<int>, IFormattable, ISpanFormattable
	{
		private readonly int m_value;

		public const int MaxValue = 0x7FFFFFFF;
		public const int MinValue = unchecked((int)0x80000000);

		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is int other && other == m_value;
		public bool Equals(int obj) => m_value == obj;
		public int CompareTo(int value) => m_value < value ? -1 : (m_value > value ? 1 : 0);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is int other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Int32.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.Int32ToString(m_value);
		public string ToString(string? format) => Number.FormatInt32(m_value, ~0, format);
		public string ToString(IFormatProvider? provider) => Number.Int32ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatInt32(m_value, ~0, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static int Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (int)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 32, "an Int32");
		}

		public static int Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (int)Number.ParseSigned(s.AsSpan(), style, 32, "an Int32");
		}

		public static int Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (int)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 32, "an Int32");
		}

		public static int Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (int)Number.ParseSigned(s.AsSpan(), style, 32, "an Int32");
		}

		public static int Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (int)Number.ParseSigned(s, style, 32, "an Int32");
		}

		public static int Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (int)Number.ParseSigned(s, NumberStyles.Integer, 32, "an Int32");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out int result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 32, out long value);
			result = (int)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out int result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 32, out long value);
			result = (int)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out int result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), style, 32, out long value);
			result = (int)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out int result)
		{
			bool success = Number.TryParseSigned(s, style, 32, out long value);
			result = (int)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out int result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 32, out long value);
			result = (int)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out int result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 32, out long value);
			result = (int)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static int Abs(int value)
		{
			if (value < 0)
			{
				value = (int)(-value);
				if (value < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
			}
			return value;
		}

		public static int Clamp(int value, int min, int max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static int CopySign(int value, int sign)
		{
			int absolute = value;
			if (absolute < 0) absolute = (int)(-absolute);
			if (sign >= 0)
			{
				if (absolute < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
				return absolute;
			}
			return (int)(-absolute);
		}

		public static (int Quotient, int Remainder) DivRem(int left, int right)
		{
			int quotient = (int)(left / right);
			return (quotient, (int)(left - quotient * right));
		}

		public static bool IsEvenInteger(int value) => (value & 1) == 0;
		public static bool IsOddInteger(int value) => (value & 1) != 0;
		public static bool IsNegative(int value) => value < 0;
		public static bool IsPositive(int value) => value >= 0;
		public static bool IsPow2(int value) => value > 0 && (value & (value - 1)) == 0;

		public static int LeadingZeroCount(int value) => (int)Number.LeadingZeroCount((uint)value);
		public static int TrailingZeroCount(int value) => (int)Number.TrailingZeroCount((uint)value);
		public static int PopCount(int value) => (int)Number.PopCount((uint)value);

		public static int Log2(int value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return (int)Number.Log2((uint)value);
		}

		public static int Max(int x, int y) => x >= y ? x : y;
		public static int Min(int x, int y) => x <= y ? x : y;

		public static int MaxMagnitude(int x, int y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			int absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (int)(-absoluteX);
				if (absoluteX < 0) return x;
			}

			int absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (int)(-absoluteY);
				if (absoluteY < 0) return y;
			}

			if (absoluteX > absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? y : x;
			return y;
		}

		public static int MinMagnitude(int x, int y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			int absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (int)(-absoluteX);
				if (absoluteX < 0) return y;
			}

			int absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (int)(-absoluteY);
				if (absoluteY < 0) return x;
			}

			if (absoluteX < absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? x : y;
			return y;
		}

		public static int RotateLeft(int value, int rotateAmount) => (int)(((uint)value << (rotateAmount & 31)) | ((uint)value >> ((32 - rotateAmount) & 31)));
		public static int RotateRight(int value, int rotateAmount) => (int)(((uint)value >> (rotateAmount & 31)) | ((uint)value << ((32 - rotateAmount) & 31)));

		public static int Sign(int value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
	}

	public readonly partial struct UInt32 : IEquatable<uint>, IComparable, IComparable<uint>, IFormattable, ISpanFormattable
	{
		private readonly uint m_value;

		public const uint MaxValue = 0xFFFFFFFF;
		public const uint MinValue = 0;

		public override int GetHashCode() => (int)m_value;
		public override bool Equals(object? obj) => obj is uint other && other == m_value;
		public bool Equals(uint obj) => m_value == obj;
		public int CompareTo(uint value) => m_value < value ? -1 : (m_value > value ? 1 : 0);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is uint other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UInt32.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.UInt32ToString(m_value);
		public string ToString(string? format) => Number.FormatUInt32(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.UInt32ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatUInt32(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static uint Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (uint)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 32, "a UInt32");
		}

		public static uint Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (uint)Number.ParseUnsigned(s.AsSpan(), style, 32, "a UInt32");
		}

		public static uint Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (uint)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 32, "a UInt32");
		}

		public static uint Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (uint)Number.ParseUnsigned(s.AsSpan(), style, 32, "a UInt32");
		}

		public static uint Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (uint)Number.ParseUnsigned(s, style, 32, "a UInt32");
		}

		public static uint Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (uint)Number.ParseUnsigned(s, NumberStyles.Integer, 32, "a UInt32");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out uint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 32, out ulong value);
			result = (uint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out uint result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 32, out ulong value);
			result = (uint)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out uint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), style, 32, out ulong value);
			result = (uint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out uint result)
		{
			bool success = Number.TryParseUnsigned(s, style, 32, out ulong value);
			result = (uint)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out uint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 32, out ulong value);
			result = (uint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out uint result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 32, out ulong value);
			result = (uint)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static uint Clamp(uint value, uint min, uint max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static (uint Quotient, uint Remainder) DivRem(uint left, uint right)
		{
			uint quotient = (uint)(left / right);
			return (quotient, (uint)(left - quotient * right));
		}

		public static bool IsEvenInteger(uint value) => (value & 1) == 0;
		public static bool IsOddInteger(uint value) => (value & 1) != 0;
		public static bool IsPow2(uint value) => value != 0 && (value & (value - 1)) == 0;

		public static uint LeadingZeroCount(uint value) => (uint)Number.LeadingZeroCount((uint)value);
		public static uint TrailingZeroCount(uint value) => (uint)Number.TrailingZeroCount((uint)value);
		public static uint PopCount(uint value) => (uint)Number.PopCount((uint)value);

		public static uint Log2(uint value) => (uint)Number.Log2((uint)value);

		public static uint Max(uint x, uint y) => x >= y ? x : y;
		public static uint Min(uint x, uint y) => x <= y ? x : y;

		public static uint RotateLeft(uint value, int rotateAmount) => (uint)(((uint)value << (rotateAmount & 31)) | ((uint)value >> ((32 - rotateAmount) & 31)));
		public static uint RotateRight(uint value, int rotateAmount) => (uint)(((uint)value >> (rotateAmount & 31)) | ((uint)value << ((32 - rotateAmount) & 31)));

		public static int Sign(uint value) => value == 0 ? 0 : 1;
	}

	public readonly partial struct Int16 : IEquatable<short>, IComparable, IComparable<short>, IFormattable, ISpanFormattable
	{
		private readonly short m_value;

		public const short MaxValue = 0x7FFF;
		public const short MinValue = unchecked((short)0x8000);

		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is short other && other == m_value;
		public bool Equals(short obj) => m_value == obj;
		public int CompareTo(short value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is short other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Int16.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.Int32ToString(m_value);
		public string ToString(string? format) => Number.FormatInt32(m_value, 0xFFFF, format);
		public string ToString(IFormatProvider? provider) => Number.Int32ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatInt32(m_value, 0xFFFF, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static short Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (short)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 16, "an Int16");
		}

		public static short Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (short)Number.ParseSigned(s.AsSpan(), style, 16, "an Int16");
		}

		public static short Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (short)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 16, "an Int16");
		}

		public static short Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (short)Number.ParseSigned(s.AsSpan(), style, 16, "an Int16");
		}

		public static short Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (short)Number.ParseSigned(s, style, 16, "an Int16");
		}

		public static short Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (short)Number.ParseSigned(s, NumberStyles.Integer, 16, "an Int16");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out short result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 16, out long value);
			result = (short)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out short result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 16, out long value);
			result = (short)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out short result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), style, 16, out long value);
			result = (short)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out short result)
		{
			bool success = Number.TryParseSigned(s, style, 16, out long value);
			result = (short)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out short result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 16, out long value);
			result = (short)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out short result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 16, out long value);
			result = (short)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static short Abs(short value)
		{
			if (value < 0)
			{
				value = (short)(-value);
				if (value < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
			}
			return value;
		}

		public static short Clamp(short value, short min, short max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static short CopySign(short value, short sign)
		{
			short absolute = value;
			if (absolute < 0) absolute = (short)(-absolute);
			if (sign >= 0)
			{
				if (absolute < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
				return absolute;
			}
			return (short)(-absolute);
		}

		public static (short Quotient, short Remainder) DivRem(short left, short right)
		{
			short quotient = (short)(left / right);
			return (quotient, (short)(left - quotient * right));
		}

		public static bool IsEvenInteger(short value) => (value & 1) == 0;
		public static bool IsOddInteger(short value) => (value & 1) != 0;
		public static bool IsNegative(short value) => value < 0;
		public static bool IsPositive(short value) => value >= 0;
		public static bool IsPow2(short value) => value > 0 && (value & (value - 1)) == 0;

		public static short LeadingZeroCount(short value) => (short)(Number.LeadingZeroCount((uint)(ushort)value) - 16);
		public static short TrailingZeroCount(short value) => (short)Number.TrailingZeroCount((uint)(ushort)value | 0x10000u);
		public static short PopCount(short value) => (short)Number.PopCount((uint)(ushort)value);

		public static short Log2(short value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return (short)Number.Log2((uint)(ushort)value);
		}

		public static short Max(short x, short y) => x >= y ? x : y;
		public static short Min(short x, short y) => x <= y ? x : y;

		public static short MaxMagnitude(short x, short y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			short absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (short)(-absoluteX);
				if (absoluteX < 0) return x;
			}

			short absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (short)(-absoluteY);
				if (absoluteY < 0) return y;
			}

			if (absoluteX > absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? y : x;
			return y;
		}

		public static short MinMagnitude(short x, short y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			short absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (short)(-absoluteX);
				if (absoluteX < 0) return y;
			}

			short absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (short)(-absoluteY);
				if (absoluteY < 0) return x;
			}

			if (absoluteX < absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? x : y;
			return y;
		}

		public static short RotateLeft(short value, int rotateAmount) => (short)(((uint)(ushort)value << (rotateAmount & 15)) | ((uint)(ushort)value >> ((16 - rotateAmount) & 15)));
		public static short RotateRight(short value, int rotateAmount) => (short)(((uint)(ushort)value >> (rotateAmount & 15)) | ((uint)(ushort)value << ((16 - rotateAmount) & 15)));

		public static int Sign(short value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
	}

	public readonly partial struct UInt16 : IEquatable<ushort>, IComparable, IComparable<ushort>, IFormattable, ISpanFormattable
	{
		private readonly ushort m_value;

		public const ushort MaxValue = 0xFFFF;
		public const ushort MinValue = 0;

		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is ushort other && other == m_value;
		public bool Equals(ushort obj) => m_value == obj;
		public int CompareTo(ushort value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is ushort other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UInt16.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.UInt32ToString(m_value);
		public string ToString(string? format) => Number.FormatUInt32(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.UInt32ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatUInt32(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static ushort Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ushort)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 16, "a UInt16");
		}

		public static ushort Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ushort)Number.ParseUnsigned(s.AsSpan(), style, 16, "a UInt16");
		}

		public static ushort Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ushort)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 16, "a UInt16");
		}

		public static ushort Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ushort)Number.ParseUnsigned(s.AsSpan(), style, 16, "a UInt16");
		}

		public static ushort Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (ushort)Number.ParseUnsigned(s, style, 16, "a UInt16");
		}

		public static ushort Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (ushort)Number.ParseUnsigned(s, NumberStyles.Integer, 16, "a UInt16");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out ushort result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 16, out ulong value);
			result = (ushort)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out ushort result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 16, out ulong value);
			result = (ushort)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out ushort result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), style, 16, out ulong value);
			result = (ushort)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out ushort result)
		{
			bool success = Number.TryParseUnsigned(s, style, 16, out ulong value);
			result = (ushort)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ushort result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 16, out ulong value);
			result = (ushort)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ushort result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 16, out ulong value);
			result = (ushort)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static ushort Clamp(ushort value, ushort min, ushort max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static (ushort Quotient, ushort Remainder) DivRem(ushort left, ushort right)
		{
			ushort quotient = (ushort)(left / right);
			return (quotient, (ushort)(left - quotient * right));
		}

		public static bool IsEvenInteger(ushort value) => (value & 1) == 0;
		public static bool IsOddInteger(ushort value) => (value & 1) != 0;
		public static bool IsPow2(ushort value) => value != 0 && (value & (value - 1)) == 0;

		public static ushort LeadingZeroCount(ushort value) => (ushort)(Number.LeadingZeroCount((uint)value) - 16);
		public static ushort TrailingZeroCount(ushort value) => (ushort)Number.TrailingZeroCount((uint)value | 0x10000u);
		public static ushort PopCount(ushort value) => (ushort)Number.PopCount((uint)value);

		public static ushort Log2(ushort value) => (ushort)Number.Log2((uint)value);

		public static ushort Max(ushort x, ushort y) => x >= y ? x : y;
		public static ushort Min(ushort x, ushort y) => x <= y ? x : y;

		public static ushort RotateLeft(ushort value, int rotateAmount) => (ushort)(((uint)value << (rotateAmount & 15)) | ((uint)value >> ((16 - rotateAmount) & 15)));
		public static ushort RotateRight(ushort value, int rotateAmount) => (ushort)(((uint)value >> (rotateAmount & 15)) | ((uint)value << ((16 - rotateAmount) & 15)));

		public static int Sign(ushort value) => value == 0 ? 0 : 1;
	}

	public readonly partial struct SByte : IEquatable<sbyte>, IComparable, IComparable<sbyte>, IFormattable, ISpanFormattable
	{
		private readonly sbyte m_value;

		public const sbyte MaxValue = 0x7F;
		public const sbyte MinValue = unchecked((sbyte)0x80);

		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is sbyte other && other == m_value;
		public bool Equals(sbyte obj) => m_value == obj;
		public int CompareTo(sbyte value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is sbyte other) return CompareTo(other);
			throw new ArgumentException("Object must be of type SByte.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.Int32ToString(m_value);
		public string ToString(string? format) => Number.FormatInt32(m_value, 0xFF, format);
		public string ToString(IFormatProvider? provider) => Number.Int32ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatInt32(m_value, 0xFF, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static sbyte Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (sbyte)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 8, "a signed byte");
		}

		public static sbyte Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (sbyte)Number.ParseSigned(s.AsSpan(), style, 8, "a signed byte");
		}

		public static sbyte Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (sbyte)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 8, "a signed byte");
		}

		public static sbyte Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (sbyte)Number.ParseSigned(s.AsSpan(), style, 8, "a signed byte");
		}

		public static sbyte Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (sbyte)Number.ParseSigned(s, style, 8, "a signed byte");
		}

		public static sbyte Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (sbyte)Number.ParseSigned(s, NumberStyles.Integer, 8, "a signed byte");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out sbyte result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 8, out long value);
			result = (sbyte)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out sbyte result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 8, out long value);
			result = (sbyte)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out sbyte result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), style, 8, out long value);
			result = (sbyte)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out sbyte result)
		{
			bool success = Number.TryParseSigned(s, style, 8, out long value);
			result = (sbyte)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out sbyte result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 8, out long value);
			result = (sbyte)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out sbyte result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 8, out long value);
			result = (sbyte)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static sbyte Abs(sbyte value)
		{
			if (value < 0)
			{
				value = (sbyte)(-value);
				if (value < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
			}
			return value;
		}

		public static sbyte Clamp(sbyte value, sbyte min, sbyte max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static sbyte CopySign(sbyte value, sbyte sign)
		{
			sbyte absolute = value;
			if (absolute < 0) absolute = (sbyte)(-absolute);
			if (sign >= 0)
			{
				if (absolute < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
				return absolute;
			}
			return (sbyte)(-absolute);
		}

		public static (sbyte Quotient, sbyte Remainder) DivRem(sbyte left, sbyte right)
		{
			sbyte quotient = (sbyte)(left / right);
			return (quotient, (sbyte)(left - quotient * right));
		}

		public static bool IsEvenInteger(sbyte value) => (value & 1) == 0;
		public static bool IsOddInteger(sbyte value) => (value & 1) != 0;
		public static bool IsNegative(sbyte value) => value < 0;
		public static bool IsPositive(sbyte value) => value >= 0;
		public static bool IsPow2(sbyte value) => value > 0 && (value & (value - 1)) == 0;

		public static sbyte LeadingZeroCount(sbyte value) => (sbyte)(Number.LeadingZeroCount((uint)(byte)value) - 24);
		public static sbyte TrailingZeroCount(sbyte value) => (sbyte)Number.TrailingZeroCount((uint)(byte)value | 0x100u);
		public static sbyte PopCount(sbyte value) => (sbyte)Number.PopCount((uint)(byte)value);

		public static sbyte Log2(sbyte value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return (sbyte)Number.Log2((uint)(byte)value);
		}

		public static sbyte Max(sbyte x, sbyte y) => x >= y ? x : y;
		public static sbyte Min(sbyte x, sbyte y) => x <= y ? x : y;

		public static sbyte MaxMagnitude(sbyte x, sbyte y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			sbyte absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (sbyte)(-absoluteX);
				if (absoluteX < 0) return x;
			}

			sbyte absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (sbyte)(-absoluteY);
				if (absoluteY < 0) return y;
			}

			if (absoluteX > absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? y : x;
			return y;
		}

		public static sbyte MinMagnitude(sbyte x, sbyte y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			sbyte absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (sbyte)(-absoluteX);
				if (absoluteX < 0) return y;
			}

			sbyte absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (sbyte)(-absoluteY);
				if (absoluteY < 0) return x;
			}

			if (absoluteX < absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? x : y;
			return y;
		}

		public static sbyte RotateLeft(sbyte value, int rotateAmount) => (sbyte)(((uint)(byte)value << (rotateAmount & 7)) | ((uint)(byte)value >> ((8 - rotateAmount) & 7)));
		public static sbyte RotateRight(sbyte value, int rotateAmount) => (sbyte)(((uint)(byte)value >> (rotateAmount & 7)) | ((uint)(byte)value << ((8 - rotateAmount) & 7)));

		public static int Sign(sbyte value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
	}

	public readonly partial struct Byte : IEquatable<byte>, IComparable, IComparable<byte>, IFormattable, ISpanFormattable
	{
		private readonly byte m_value;

		public const byte MaxValue = 0xFF;
		public const byte MinValue = 0;

		public override int GetHashCode() => m_value;
		public override bool Equals(object? obj) => obj is byte other && other == m_value;
		public bool Equals(byte obj) => m_value == obj;
		public int CompareTo(byte value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is byte other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Byte.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.UInt32ToString(m_value);
		public string ToString(string? format) => Number.FormatUInt32(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.UInt32ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatUInt32(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static byte Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (byte)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 8, "an unsigned byte");
		}

		public static byte Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (byte)Number.ParseUnsigned(s.AsSpan(), style, 8, "an unsigned byte");
		}

		public static byte Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (byte)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 8, "an unsigned byte");
		}

		public static byte Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (byte)Number.ParseUnsigned(s.AsSpan(), style, 8, "an unsigned byte");
		}

		public static byte Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (byte)Number.ParseUnsigned(s, style, 8, "an unsigned byte");
		}

		public static byte Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (byte)Number.ParseUnsigned(s, NumberStyles.Integer, 8, "an unsigned byte");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out byte result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 8, out ulong value);
			result = (byte)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out byte result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 8, out ulong value);
			result = (byte)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out byte result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), style, 8, out ulong value);
			result = (byte)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out byte result)
		{
			bool success = Number.TryParseUnsigned(s, style, 8, out ulong value);
			result = (byte)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out byte result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 8, out ulong value);
			result = (byte)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out byte result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 8, out ulong value);
			result = (byte)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static byte Clamp(byte value, byte min, byte max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static (byte Quotient, byte Remainder) DivRem(byte left, byte right)
		{
			byte quotient = (byte)(left / right);
			return (quotient, (byte)(left - quotient * right));
		}

		public static bool IsEvenInteger(byte value) => (value & 1) == 0;
		public static bool IsOddInteger(byte value) => (value & 1) != 0;
		public static bool IsPow2(byte value) => value != 0 && (value & (value - 1)) == 0;

		public static byte LeadingZeroCount(byte value) => (byte)(Number.LeadingZeroCount((uint)value) - 24);
		public static byte TrailingZeroCount(byte value) => (byte)Number.TrailingZeroCount((uint)value | 0x100u);
		public static byte PopCount(byte value) => (byte)Number.PopCount((uint)value);

		public static byte Log2(byte value) => (byte)Number.Log2((uint)value);

		public static byte Max(byte x, byte y) => x >= y ? x : y;
		public static byte Min(byte x, byte y) => x <= y ? x : y;

		public static byte RotateLeft(byte value, int rotateAmount) => (byte)(((uint)value << (rotateAmount & 7)) | ((uint)value >> ((8 - rotateAmount) & 7)));
		public static byte RotateRight(byte value, int rotateAmount) => (byte)(((uint)value >> (rotateAmount & 7)) | ((uint)value << ((8 - rotateAmount) & 7)));

		public static int Sign(byte value) => value == 0 ? 0 : 1;
	}
}
