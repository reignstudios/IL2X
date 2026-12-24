using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System
{
	public readonly partial struct Int64 : IEquatable<long>, IComparable, IComparable<long>, IFormattable, ISpanFormattable
	{
		private readonly long m_value;

		public const long MaxValue = 0x7FFFFFFFFFFFFFFFL;
		public const long MinValue = unchecked((long)0x8000000000000000L);

		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public override bool Equals(object? obj) => obj is long other && other == m_value;
		public bool Equals(long obj) => m_value == obj;
		public int CompareTo(long value) => m_value < value ? -1 : (m_value > value ? 1 : 0);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is long other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Int64.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.Int64ToString(m_value);
		public string ToString(string? format) => Number.FormatInt64(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.Int64ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatInt64(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static long Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (long)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 64, "an Int64");
		}

		public static long Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (long)Number.ParseSigned(s.AsSpan(), style, 64, "an Int64");
		}

		public static long Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (long)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, 64, "an Int64");
		}

		public static long Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (long)Number.ParseSigned(s.AsSpan(), style, 64, "an Int64");
		}

		public static long Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (long)Number.ParseSigned(s, style, 64, "an Int64");
		}

		public static long Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (long)Number.ParseSigned(s, NumberStyles.Integer, 64, "an Int64");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out long result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 64, out long value);
			result = (long)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out long result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 64, out long value);
			result = (long)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out long result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), style, 64, out long value);
			result = (long)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out long result)
		{
			bool success = Number.TryParseSigned(s, style, 64, out long value);
			result = (long)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out long result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, 64, out long value);
			result = (long)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out long result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, 64, out long value);
			result = (long)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static long Abs(long value)
		{
			if (value < 0)
			{
				value = (long)(-value);
				if (value < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
			}
			return value;
		}

		public static long Clamp(long value, long min, long max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static long CopySign(long value, long sign)
		{
			long absolute = value;
			if (absolute < 0) absolute = (long)(-absolute);
			if (sign >= 0)
			{
				if (absolute < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
				return absolute;
			}
			return (long)(-absolute);
		}

		public static (long Quotient, long Remainder) DivRem(long left, long right)
		{
			long quotient = (long)(left / right);
			return (quotient, (long)(left - quotient * right));
		}

		public static bool IsEvenInteger(long value) => (value & 1) == 0;
		public static bool IsOddInteger(long value) => (value & 1) != 0;
		public static bool IsNegative(long value) => value < 0;
		public static bool IsPositive(long value) => value >= 0;
		public static bool IsPow2(long value) => value > 0 && (value & (value - 1)) == 0;

		public static long LeadingZeroCount(long value) => (long)Number.LeadingZeroCount((ulong)value);
		public static long TrailingZeroCount(long value) => (long)Number.TrailingZeroCount((ulong)value);
		public static long PopCount(long value) => (long)Number.PopCount((ulong)value);

		public static long Log2(long value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return (long)Number.Log2((ulong)value);
		}

		public static long Max(long x, long y) => x >= y ? x : y;
		public static long Min(long x, long y) => x <= y ? x : y;

		public static long MaxMagnitude(long x, long y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			long absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (long)(-absoluteX);
				if (absoluteX < 0) return x;
			}

			long absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (long)(-absoluteY);
				if (absoluteY < 0) return y;
			}

			if (absoluteX > absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? y : x;
			return y;
		}

		public static long MinMagnitude(long x, long y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			long absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = (long)(-absoluteX);
				if (absoluteX < 0) return y;
			}

			long absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = (long)(-absoluteY);
				if (absoluteY < 0) return x;
			}

			if (absoluteX < absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? x : y;
			return y;
		}

		public static long RotateLeft(long value, int rotateAmount) => (long)(((ulong)value << (rotateAmount & 63)) | ((ulong)value >> ((64 - rotateAmount) & 63)));
		public static long RotateRight(long value, int rotateAmount) => (long)(((ulong)value >> (rotateAmount & 63)) | ((ulong)value << ((64 - rotateAmount) & 63)));

		public static int Sign(long value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
	}

	public readonly partial struct UInt64 : IEquatable<ulong>, IComparable, IComparable<ulong>, IFormattable, ISpanFormattable
	{
		private readonly ulong m_value;

		public const ulong MaxValue = 0xFFFFFFFFFFFFFFFFUL;
		public const ulong MinValue = 0;

		public override int GetHashCode() => (int)m_value ^ (int)(m_value >> 32);
		public override bool Equals(object? obj) => obj is ulong other && other == m_value;
		public bool Equals(ulong obj) => m_value == obj;
		public int CompareTo(ulong value) => m_value < value ? -1 : (m_value > value ? 1 : 0);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is ulong other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UInt64.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.UInt64ToString(m_value, false);
		public string ToString(string? format) => Number.FormatUInt64(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.UInt64ToString(m_value, false);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatUInt64(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static ulong Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ulong)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 64, "a UInt64");
		}

		public static ulong Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ulong)Number.ParseUnsigned(s.AsSpan(), style, 64, "a UInt64");
		}

		public static ulong Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ulong)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, 64, "a UInt64");
		}

		public static ulong Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (ulong)Number.ParseUnsigned(s.AsSpan(), style, 64, "a UInt64");
		}

		public static ulong Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (ulong)Number.ParseUnsigned(s, style, 64, "a UInt64");
		}

		public static ulong Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (ulong)Number.ParseUnsigned(s, NumberStyles.Integer, 64, "a UInt64");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out ulong result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 64, out ulong value);
			result = (ulong)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out ulong result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 64, out ulong value);
			result = (ulong)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out ulong result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), style, 64, out ulong value);
			result = (ulong)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out ulong result)
		{
			bool success = Number.TryParseUnsigned(s, style, 64, out ulong value);
			result = (ulong)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out ulong result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, 64, out ulong value);
			result = (ulong)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ulong result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, 64, out ulong value);
			result = (ulong)value;
			return success;
		}

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static ulong Clamp(ulong value, ulong min, ulong max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static (ulong Quotient, ulong Remainder) DivRem(ulong left, ulong right)
		{
			ulong quotient = (ulong)(left / right);
			return (quotient, (ulong)(left - quotient * right));
		}

		public static bool IsEvenInteger(ulong value) => (value & 1) == 0;
		public static bool IsOddInteger(ulong value) => (value & 1) != 0;
		public static bool IsPow2(ulong value) => value != 0 && (value & (value - 1)) == 0;

		public static ulong LeadingZeroCount(ulong value) => (ulong)Number.LeadingZeroCount((ulong)value);
		public static ulong TrailingZeroCount(ulong value) => (ulong)Number.TrailingZeroCount((ulong)value);
		public static ulong PopCount(ulong value) => (ulong)Number.PopCount((ulong)value);

		public static ulong Log2(ulong value) => (ulong)Number.Log2((ulong)value);

		public static ulong Max(ulong x, ulong y) => x >= y ? x : y;
		public static ulong Min(ulong x, ulong y) => x <= y ? x : y;

		public static ulong RotateLeft(ulong value, int rotateAmount) => (ulong)(((ulong)value << (rotateAmount & 63)) | ((ulong)value >> ((64 - rotateAmount) & 63)));
		public static ulong RotateRight(ulong value, int rotateAmount) => (ulong)(((ulong)value >> (rotateAmount & 63)) | ((ulong)value << ((64 - rotateAmount) & 63)));

		public static int Sign(ulong value) => value == 0 ? 0 : 1;
	}

	/// <summary>
	/// A signed integer of the size of a pointer (nint).
	///
	/// Deviation from .NET: the size is only known to the C compiler, so MaxValue, MinValue and the checks of
	/// the conversions are computed when the program runs instead of being constants.
	/// </summary>
	public readonly struct IntPtr : IEquatable<nint>, IComparable, IComparable<nint>, IFormattable, ISpanFormattable
	{
		private readonly nint m_value;

		public static readonly nint Zero;

		public static int Size => 8;

		public static nint MaxValue => unchecked((nint)(~(nuint)0 >> 1));
		public static nint MinValue => unchecked(-MaxValue - 1);

		public IntPtr(int value) { m_value = value; }

		public IntPtr(long value)
		{
			nint result = (nint)value;
			if (result != value) throw new OverflowException();
			m_value = result;
		}


		public static explicit operator nint(int value) => value;

		public static explicit operator nint(long value)
		{
			nint result = (nint)value;
			if (result != value) throw new OverflowException();
			return result;
		}


		public static explicit operator int(nint value)
		{
			int result = (int)value;
			if (result != value) throw new OverflowException();
			return result;
		}

		public static explicit operator long(nint value) => value;

		public static bool operator ==(nint value1, nint value2) => value1 == value2;
		public static bool operator !=(nint value1, nint value2) => value1 != value2;
		public static nint operator +(nint pointer, int offset) => pointer + offset;
		public static nint operator -(nint pointer, int offset) => pointer - offset;

		public static nint Add(nint pointer, int offset) => pointer + offset;
		public static nint Subtract(nint pointer, int offset) => pointer - offset;

		/// <summary>The value as an int; throws OverflowException when it does not fit, like in .NET.</summary>
		public int ToInt32()
		{
			int result = (int)m_value;
			if (result != m_value) throw new OverflowException();
			return result;
		}

		public long ToInt64() => m_value;

		// ---- pointers ----
		// Declared so that a program that uses them is told it has unsafe code, which the Java target does
		// not compile: a method with a pointer in its signature becomes one that throws, as does every
		// method that calls it.

		public unsafe IntPtr(void* value) => throw new NotSupportedException();

		public unsafe void* ToPointer() => throw new NotSupportedException();

		public static unsafe explicit operator nint(void* value) => throw new NotSupportedException();

		public static unsafe explicit operator void*(nint value) => throw new NotSupportedException();


		public override int GetHashCode()
		{
			if (Size != 8) return (int)m_value;
			long value = m_value;
			return (int)value ^ (int)(value >> 32);
		}

		public override bool Equals(object? obj) => obj is nint other && other == m_value;
		public bool Equals(nint other) => m_value == other;
		public int CompareTo(nint value) => m_value < value ? -1 : (m_value > value ? 1 : 0);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is nint other) return CompareTo(other);
			throw new ArgumentException("Object must be of type IntPtr.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.Int64ToString(m_value);
		public string ToString(string? format) => Size == 8 ? Number.FormatInt64(m_value, format) : Number.FormatInt32((int)m_value, ~0, format);
		public string ToString(IFormatProvider? provider) => Number.Int64ToString(m_value);
		public string ToString(string? format, IFormatProvider? provider) => ToString(format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static nint Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nint)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, Size * 8, "an IntPtr");
		}

		public static nint Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nint)Number.ParseSigned(s.AsSpan(), style, Size * 8, "an IntPtr");
		}

		public static nint Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nint)Number.ParseSigned(s.AsSpan(), NumberStyles.Integer, Size * 8, "an IntPtr");
		}

		public static nint Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nint)Number.ParseSigned(s.AsSpan(), style, Size * 8, "an IntPtr");
		}

		public static nint Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (nint)Number.ParseSigned(s, style, Size * 8, "an IntPtr");
		}

		public static nint Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (nint)Number.ParseSigned(s, NumberStyles.Integer, Size * 8, "an IntPtr");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out nint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), NumberStyles.Integer, Size * 8, out long value);
			result = (nint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out nint result)
		{
			bool success = Number.TryParseSigned(s, NumberStyles.Integer, Size * 8, out long value);
			result = (nint)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out nint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseSigned(s.AsSpan(), style, Size * 8, out long value);
			result = (nint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out nint result)
		{
			bool success = Number.TryParseSigned(s, style, Size * 8, out long value);
			result = (nint)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out nint result) => TryParse(s, out result);
		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out nint result) => TryParse(s, out result);

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static nint Abs(nint value)
		{
			if (value < 0)
			{
				value = -value;
				if (value < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
			}
			return value;
		}

		public static nint Clamp(nint value, nint min, nint max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static nint CopySign(nint value, nint sign)
		{
			nint absolute = value;
			if (absolute < 0) absolute = -absolute;
			if (sign >= 0)
			{
				if (absolute < 0) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
				return absolute;
			}
			return -absolute;
		}

		public static (nint Quotient, nint Remainder) DivRem(nint left, nint right)
		{
			nint quotient = left / right;
			return (quotient, left - quotient * right);
		}

		public static bool IsEvenInteger(nint value) => (value & 1) == 0;
		public static bool IsOddInteger(nint value) => (value & 1) != 0;
		public static bool IsNegative(nint value) => value < 0;
		public static bool IsPositive(nint value) => value >= 0;
		public static bool IsPow2(nint value) => value > 0 && (value & (value - 1)) == 0;

		public static nint LeadingZeroCount(nint value) => Size == 8 ? Number.LeadingZeroCount((ulong)(nuint)value) : Number.LeadingZeroCount((uint)(nuint)value);
		public static nint TrailingZeroCount(nint value) => Size == 8 ? Number.TrailingZeroCount((ulong)(nuint)value) : Number.TrailingZeroCount((uint)(nuint)value);
		public static nint PopCount(nint value) => Number.PopCount((ulong)(nuint)value);

		public static nint Log2(nint value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			return Number.Log2((ulong)(nuint)value);
		}

		public static nint Max(nint x, nint y) => x >= y ? x : y;
		public static nint Min(nint x, nint y) => x <= y ? x : y;

		public static nint MaxMagnitude(nint x, nint y)
		{
			// the magnitude of the smallest value is larger than every other one, and has no positive counterpart
			nint absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = -absoluteX;
				if (absoluteX < 0) return x;
			}

			nint absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = -absoluteY;
				if (absoluteY < 0) return y;
			}

			if (absoluteX > absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? y : x;
			return y;
		}

		public static nint MinMagnitude(nint x, nint y)
		{
			nint absoluteX = x;
			if (absoluteX < 0)
			{
				absoluteX = -absoluteX;
				if (absoluteX < 0) return y;
			}

			nint absoluteY = y;
			if (absoluteY < 0)
			{
				absoluteY = -absoluteY;
				if (absoluteY < 0) return x;
			}

			if (absoluteX < absoluteY) return x;
			if (absoluteX == absoluteY) return x < 0 ? x : y;
			return y;
		}

		public static nint RotateLeft(nint value, int rotateAmount) => (nint)UIntPtr.RotateLeft((nuint)value, rotateAmount);
		public static nint RotateRight(nint value, int rotateAmount) => (nint)UIntPtr.RotateRight((nuint)value, rotateAmount);

		public static int Sign(nint value) => value < 0 ? -1 : (value > 0 ? 1 : 0);
	}

	/// <summary>
	/// An unsigned integer of the size of a pointer (nuint).
	///
	/// Deviation from .NET: the size is only known to the C compiler, so MaxValue and the checks of the
	/// conversions are computed when the program runs instead of being constants.
	/// </summary>
	public readonly struct UIntPtr : IEquatable<nuint>, IComparable, IComparable<nuint>, IFormattable, ISpanFormattable
	{
		private readonly nuint m_value;

		public static readonly nuint Zero;

		public static int Size => 8;

		public static nuint MaxValue => unchecked(~(nuint)0);
		public static nuint MinValue => 0;

		public UIntPtr(uint value) { m_value = value; }

		public UIntPtr(ulong value)
		{
			nuint result = (nuint)value;
			if (result != value) throw new OverflowException();
			m_value = result;
		}


		public static explicit operator nuint(uint value) => value;

		public static explicit operator nuint(ulong value)
		{
			nuint result = (nuint)value;
			if (result != value) throw new OverflowException();
			return result;
		}


		public static explicit operator uint(nuint value)
		{
			uint result = (uint)value;
			if (result != value) throw new OverflowException();
			return result;
		}

		public static explicit operator ulong(nuint value) => value;

		public static bool operator ==(nuint value1, nuint value2) => value1 == value2;
		public static bool operator !=(nuint value1, nuint value2) => value1 != value2;
		public static nuint operator +(nuint pointer, int offset) => pointer + (nuint)offset;
		public static nuint operator -(nuint pointer, int offset) => pointer - (nuint)offset;

		public static nuint Add(nuint pointer, int offset) => pointer + (nuint)offset;
		public static nuint Subtract(nuint pointer, int offset) => pointer - (nuint)offset;

		/// <summary>The value as a uint; throws OverflowException when it does not fit, like in .NET.</summary>
		public uint ToUInt32()
		{
			uint result = (uint)m_value;
			if (result != m_value) throw new OverflowException();
			return result;
		}

		public ulong ToUInt64() => m_value;

		// ---- pointers ----
		// Declared so that a program that uses them is told it has unsafe code, which the Java target does
		// not compile: a method with a pointer in its signature becomes one that throws, as does every
		// method that calls it.

		public unsafe UIntPtr(void* value) => throw new NotSupportedException();

		public unsafe void* ToPointer() => throw new NotSupportedException();

		public static unsafe explicit operator nuint(void* value) => throw new NotSupportedException();

		public static unsafe explicit operator void*(nuint value) => throw new NotSupportedException();


		public override int GetHashCode()
		{
			if (Size != 8) return (int)m_value;
			ulong value = m_value;
			return (int)value ^ (int)(value >> 32);
		}

		public override bool Equals(object? obj) => obj is nuint other && other == m_value;
		public bool Equals(nuint other) => m_value == other;
		public int CompareTo(nuint value) => m_value < value ? -1 : (m_value > value ? 1 : 0);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is nuint other) return CompareTo(other);
			throw new ArgumentException("Object must be of type UIntPtr.");
		}

		// ---- formatting: always culture invariant, see Number ----

		public override string ToString() => Number.UInt64ToString(m_value, false);
		public string ToString(string? format) => Number.FormatUInt64(m_value, format);
		public string ToString(IFormatProvider? provider) => Number.UInt64ToString(m_value, false);
		public string ToString(string? format, IFormatProvider? provider) => Number.FormatUInt64(m_value, format);

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? provider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format)), destination, out charsWritten);
		}

		// ---- parsing ----

		public static nuint Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nuint)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, Size * 8, "a UIntPtr");
		}

		public static nuint Parse(string s, NumberStyles style)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nuint)Number.ParseUnsigned(s.AsSpan(), style, Size * 8, "a UIntPtr");
		}

		public static nuint Parse(string s, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nuint)Number.ParseUnsigned(s.AsSpan(), NumberStyles.Integer, Size * 8, "a UIntPtr");
		}

		public static nuint Parse(string s, NumberStyles style, IFormatProvider? provider)
		{
			if (s == null) throw new ArgumentNullException("s");
			return (nuint)Number.ParseUnsigned(s.AsSpan(), style, Size * 8, "a UIntPtr");
		}

		public static nuint Parse(ReadOnlySpan<char> s, NumberStyles style = NumberStyles.Integer, IFormatProvider? provider = null)
		{
			return (nuint)Number.ParseUnsigned(s, style, Size * 8, "a UIntPtr");
		}

		public static nuint Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
		{
			return (nuint)Number.ParseUnsigned(s, NumberStyles.Integer, Size * 8, "a UIntPtr");
		}

		public static bool TryParse([NotNullWhen(true)] string? s, out nuint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), NumberStyles.Integer, Size * 8, out ulong value);
			result = (nuint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, out nuint result)
		{
			bool success = Number.TryParseUnsigned(s, NumberStyles.Integer, Size * 8, out ulong value);
			result = (nuint)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, NumberStyles style, IFormatProvider? provider, out nuint result)
		{
			if (s == null)
			{
				result = 0;
				return false;
			}

			bool success = Number.TryParseUnsigned(s.AsSpan(), style, Size * 8, out ulong value);
			result = (nuint)value;
			return success;
		}

		public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider? provider, out nuint result)
		{
			bool success = Number.TryParseUnsigned(s, style, Size * 8, out ulong value);
			result = (nuint)value;
			return success;
		}

		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out nuint result) => TryParse(s, out result);
		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out nuint result) => TryParse(s, out result);

		// ---- the static members .NET exposes through its generic math interfaces ----

		public static nuint Clamp(nuint value, nuint min, nuint max)
		{
			if (min > max) throw new ArgumentException("'" + min.ToString() + "' cannot be greater than " + max.ToString() + ".");
			return value < min ? min : (value > max ? max : value);
		}

		public static (nuint Quotient, nuint Remainder) DivRem(nuint left, nuint right)
		{
			nuint quotient = left / right;
			return (quotient, left - quotient * right);
		}

		public static bool IsEvenInteger(nuint value) => (value & 1) == 0;
		public static bool IsOddInteger(nuint value) => (value & 1) != 0;
		public static bool IsPow2(nuint value) => value != 0 && (value & (value - 1)) == 0;

		public static nuint LeadingZeroCount(nuint value) => (nuint)(Size == 8 ? Number.LeadingZeroCount((ulong)value) : Number.LeadingZeroCount((uint)value));
		public static nuint TrailingZeroCount(nuint value) => (nuint)(Size == 8 ? Number.TrailingZeroCount((ulong)value) : Number.TrailingZeroCount((uint)value));
		public static nuint PopCount(nuint value) => (nuint)Number.PopCount((ulong)value);
		public static nuint Log2(nuint value) => (nuint)Number.Log2((ulong)value);

		public static nuint Max(nuint x, nuint y) => x >= y ? x : y;
		public static nuint Min(nuint x, nuint y) => x <= y ? x : y;

		public static nuint RotateLeft(nuint value, int rotateAmount)
		{
			int mask = Size * 8 - 1;
			return (value << (rotateAmount & mask)) | (value >> ((Size * 8 - rotateAmount) & mask));
		}

		public static nuint RotateRight(nuint value, int rotateAmount)
		{
			int mask = Size * 8 - 1;
			return (value >> (rotateAmount & mask)) | (value << ((Size * 8 - rotateAmount) & mask));
		}

		public static int Sign(nuint value) => value == 0 ? 0 : 1;
	}
}
