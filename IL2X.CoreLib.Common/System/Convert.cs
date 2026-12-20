using IL2X.Runtime;

namespace System
{
	/// <summary>Whether Convert.ToBase64String breaks its result into lines of 76 characters.</summary>
	[Flags]
	public enum Base64FormattingOptions
	{
		None = 0,
		InsertLineBreaks = 1
	}

	/// <summary>
	/// Conversions between the primitive types, and to and from base 64 and hexadecimal text.
	///
	/// Like in .NET a conversion to an integer type throws OverflowException when the value does not fit, a
	/// floating point value is rounded to the nearest integer (halfway cases to the even one), and a null string
	/// converts to zero or false.
	///
	/// Deviations from .NET:
	/// - ToDateTime reads the text DateTime.Parse reads.
	/// - Format providers are ignored, see IFormatProvider.
	/// </summary>
	public static unsafe partial class Convert
	{
		// ---- ToBoolean ----

		public static bool ToBoolean(bool value) => value;

		public static bool ToBoolean(char value)
		{
			throw new InvalidCastException("Invalid cast from 'Char' to 'Boolean'.");
		}

		public static bool ToBoolean(sbyte value) => value != 0;
		public static bool ToBoolean(byte value) => value != 0;
		public static bool ToBoolean(short value) => value != 0;
		public static bool ToBoolean(ushort value) => value != 0;
		public static bool ToBoolean(int value) => value != 0;
		public static bool ToBoolean(uint value) => value != 0;
		public static bool ToBoolean(long value) => value != 0;
		public static bool ToBoolean(ulong value) => value != 0;
		public static bool ToBoolean(float value) => value != 0;
		public static bool ToBoolean(double value) => value != 0;
		public static bool ToBoolean(string? value) => value != null && bool.Parse(value);

		public static bool ToBoolean(object? value)
		{
			if (value == null) return false;
			if (value is bool) return (bool)value;
			if (value is char) return ToBoolean((char)value);
			if (value is sbyte) return ToBoolean((sbyte)value);
			if (value is byte) return ToBoolean((byte)value);
			if (value is short) return ToBoolean((short)value);
			if (value is ushort) return ToBoolean((ushort)value);
			if (value is int) return ToBoolean((int)value);
			if (value is uint) return ToBoolean((uint)value);
			if (value is long) return ToBoolean((long)value);
			if (value is ulong) return ToBoolean((ulong)value);
			if (value is float) return ToBoolean((float)value);
			if (value is double) return ToBoolean((double)value);
			if (value is decimal) return ToBoolean((decimal)value);
			if (value is string) return ToBoolean((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToBoolean(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static bool ToBoolean(object? value, IFormatProvider? provider) => ToBoolean(value);
		public static bool ToBoolean(string? value, IFormatProvider? provider) => ToBoolean(value);

		// ---- ToChar ----

		public static char ToChar(bool value)
		{
			throw new InvalidCastException("Invalid cast from 'Boolean' to 'Char'.");
		}

		public static char ToChar(char value) => value;

		public static char ToChar(sbyte value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a character.");
			return (char)value;
		}

		public static char ToChar(byte value) => (char)value;

		public static char ToChar(short value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a character.");
			return (char)value;
		}

		public static char ToChar(ushort value) => (char)value;

		public static char ToChar(int value)
		{
			if (value < 0 || value > 0xFFFF) throw new OverflowException("Value was either too large or too small for a character.");
			return (char)value;
		}

		public static char ToChar(uint value)
		{
			if (value > 0xFFFF) throw new OverflowException("Value was either too large or too small for a character.");
			return (char)value;
		}

		public static char ToChar(long value)
		{
			if (value < 0 || value > 0xFFFF) throw new OverflowException("Value was either too large or too small for a character.");
			return (char)value;
		}

		public static char ToChar(ulong value)
		{
			if (value > 0xFFFF) throw new OverflowException("Value was either too large or too small for a character.");
			return (char)value;
		}

		public static char ToChar(float value)
		{
			throw new InvalidCastException("Invalid cast from 'Single' to 'Char'.");
		}

		public static char ToChar(double value)
		{
			throw new InvalidCastException("Invalid cast from 'Double' to 'Char'.");
		}

		public static char ToChar(string? value)
		{
			if (value == null) throw new ArgumentNullException("value");
			if (value.Length != 1) throw new FormatException("String must be exactly one character long.");
			return value[0];
		}

		public static char ToChar(object? value)
		{
			if (value == null) return (char)0;
			if (value is char) return (char)value;
			if (value is bool) return ToChar((bool)value);
			if (value is sbyte) return ToChar((sbyte)value);
			if (value is byte) return ToChar((byte)value);
			if (value is short) return ToChar((short)value);
			if (value is ushort) return ToChar((ushort)value);
			if (value is int) return ToChar((int)value);
			if (value is uint) return ToChar((uint)value);
			if (value is long) return ToChar((long)value);
			if (value is ulong) return ToChar((ulong)value);
			if (value is float) return ToChar((float)value);
			if (value is double) return ToChar((double)value);
			if (value is decimal) return ToChar((decimal)value);
			if (value is string) return ToChar((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToChar(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static char ToChar(object? value, IFormatProvider? provider) => ToChar(value);
		public static char ToChar(string? value, IFormatProvider? provider) => ToChar(value);

		// ---- ToSByte ----

		public static sbyte ToSByte(bool value) => value ? (sbyte)1 : (sbyte)0;

		public static sbyte ToSByte(char value)
		{
			if (value > sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(sbyte value) => value;

		public static sbyte ToSByte(byte value)
		{
			if (value > sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(short value)
		{
			if (value < sbyte.MinValue || value > sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(ushort value)
		{
			if (value > sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(int value)
		{
			if (value < sbyte.MinValue || value > sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(uint value)
		{
			if (value > (uint)sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(long value)
		{
			if (value < sbyte.MinValue || value > sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(ulong value)
		{
			if (value > (ulong)sbyte.MaxValue) throw new OverflowException("Value was either too large or too small for a signed byte.");
			return (sbyte)value;
		}

		public static sbyte ToSByte(float value) => ToSByte((double)value);
		public static sbyte ToSByte(double value) => ToSByte(ToInt32(value));
		public static sbyte ToSByte(string? value) => value == null ? (sbyte)0 : sbyte.Parse(value);

		public static sbyte ToSByte(object? value)
		{
			if (value == null) return (sbyte)0;
			if (value is sbyte) return (sbyte)value;
			if (value is bool) return ToSByte((bool)value);
			if (value is char) return ToSByte((char)value);
			if (value is byte) return ToSByte((byte)value);
			if (value is short) return ToSByte((short)value);
			if (value is ushort) return ToSByte((ushort)value);
			if (value is int) return ToSByte((int)value);
			if (value is uint) return ToSByte((uint)value);
			if (value is long) return ToSByte((long)value);
			if (value is ulong) return ToSByte((ulong)value);
			if (value is float) return ToSByte((float)value);
			if (value is double) return ToSByte((double)value);
			if (value is decimal) return ToSByte((decimal)value);
			if (value is string) return ToSByte((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToSByte(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static sbyte ToSByte(object? value, IFormatProvider? provider) => ToSByte(value);
		public static sbyte ToSByte(string? value, IFormatProvider? provider) => ToSByte(value);

		// ---- ToByte ----

		public static byte ToByte(bool value) => value ? (byte)1 : (byte)0;

		public static byte ToByte(char value)
		{
			if (value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(sbyte value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(byte value) => value;

		public static byte ToByte(short value)
		{
			if (value < 0 || value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(ushort value)
		{
			if (value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(int value)
		{
			if (value < 0 || value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(uint value)
		{
			if (value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(long value)
		{
			if (value < 0 || value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(ulong value)
		{
			if (value > byte.MaxValue) throw new OverflowException("Value was either too large or too small for an unsigned byte.");
			return (byte)value;
		}

		public static byte ToByte(float value) => ToByte((double)value);
		public static byte ToByte(double value) => ToByte(ToInt32(value));
		public static byte ToByte(string? value) => value == null ? (byte)0 : byte.Parse(value);

		public static byte ToByte(object? value)
		{
			if (value == null) return (byte)0;
			if (value is byte) return (byte)value;
			if (value is bool) return ToByte((bool)value);
			if (value is char) return ToByte((char)value);
			if (value is sbyte) return ToByte((sbyte)value);
			if (value is short) return ToByte((short)value);
			if (value is ushort) return ToByte((ushort)value);
			if (value is int) return ToByte((int)value);
			if (value is uint) return ToByte((uint)value);
			if (value is long) return ToByte((long)value);
			if (value is ulong) return ToByte((ulong)value);
			if (value is float) return ToByte((float)value);
			if (value is double) return ToByte((double)value);
			if (value is decimal) return ToByte((decimal)value);
			if (value is string) return ToByte((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToByte(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static byte ToByte(object? value, IFormatProvider? provider) => ToByte(value);
		public static byte ToByte(string? value, IFormatProvider? provider) => ToByte(value);

		// ---- ToInt16 ----

		public static short ToInt16(bool value) => value ? (short)1 : (short)0;

		public static short ToInt16(char value)
		{
			if (value > short.MaxValue) throw new OverflowException("Value was either too large or too small for an Int16.");
			return (short)value;
		}

		public static short ToInt16(sbyte value) => value;
		public static short ToInt16(byte value) => value;
		public static short ToInt16(short value) => value;

		public static short ToInt16(ushort value)
		{
			if (value > short.MaxValue) throw new OverflowException("Value was either too large or too small for an Int16.");
			return (short)value;
		}

		public static short ToInt16(int value)
		{
			if (value < short.MinValue || value > short.MaxValue) throw new OverflowException("Value was either too large or too small for an Int16.");
			return (short)value;
		}

		public static short ToInt16(uint value)
		{
			if (value > (uint)short.MaxValue) throw new OverflowException("Value was either too large or too small for an Int16.");
			return (short)value;
		}

		public static short ToInt16(long value)
		{
			if (value < short.MinValue || value > short.MaxValue) throw new OverflowException("Value was either too large or too small for an Int16.");
			return (short)value;
		}

		public static short ToInt16(ulong value)
		{
			if (value > (ulong)short.MaxValue) throw new OverflowException("Value was either too large or too small for an Int16.");
			return (short)value;
		}

		public static short ToInt16(float value) => ToInt16((double)value);
		public static short ToInt16(double value) => ToInt16(ToInt32(value));
		public static short ToInt16(string? value) => value == null ? (short)0 : short.Parse(value);

		public static short ToInt16(object? value)
		{
			if (value == null) return (short)0;
			if (value is short) return (short)value;
			if (value is bool) return ToInt16((bool)value);
			if (value is char) return ToInt16((char)value);
			if (value is sbyte) return ToInt16((sbyte)value);
			if (value is byte) return ToInt16((byte)value);
			if (value is ushort) return ToInt16((ushort)value);
			if (value is int) return ToInt16((int)value);
			if (value is uint) return ToInt16((uint)value);
			if (value is long) return ToInt16((long)value);
			if (value is ulong) return ToInt16((ulong)value);
			if (value is float) return ToInt16((float)value);
			if (value is double) return ToInt16((double)value);
			if (value is decimal) return ToInt16((decimal)value);
			if (value is string) return ToInt16((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToInt16(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static short ToInt16(object? value, IFormatProvider? provider) => ToInt16(value);
		public static short ToInt16(string? value, IFormatProvider? provider) => ToInt16(value);

		// ---- ToUInt16 ----

		public static ushort ToUInt16(bool value) => value ? (ushort)1 : (ushort)0;
		public static ushort ToUInt16(char value) => (ushort)value;

		public static ushort ToUInt16(sbyte value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt16.");
			return (ushort)value;
		}

		public static ushort ToUInt16(byte value) => value;

		public static ushort ToUInt16(short value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt16.");
			return (ushort)value;
		}

		public static ushort ToUInt16(ushort value) => value;

		public static ushort ToUInt16(int value)
		{
			if (value < 0 || value > ushort.MaxValue) throw new OverflowException("Value was either too large or too small for a UInt16.");
			return (ushort)value;
		}

		public static ushort ToUInt16(uint value)
		{
			if (value > ushort.MaxValue) throw new OverflowException("Value was either too large or too small for a UInt16.");
			return (ushort)value;
		}

		public static ushort ToUInt16(long value)
		{
			if (value < 0 || value > ushort.MaxValue) throw new OverflowException("Value was either too large or too small for a UInt16.");
			return (ushort)value;
		}

		public static ushort ToUInt16(ulong value)
		{
			if (value > ushort.MaxValue) throw new OverflowException("Value was either too large or too small for a UInt16.");
			return (ushort)value;
		}

		public static ushort ToUInt16(float value) => ToUInt16((double)value);
		public static ushort ToUInt16(double value) => ToUInt16(ToInt32(value));
		public static ushort ToUInt16(string? value) => value == null ? (ushort)0 : ushort.Parse(value);

		public static ushort ToUInt16(object? value)
		{
			if (value == null) return (ushort)0;
			if (value is ushort) return (ushort)value;
			if (value is bool) return ToUInt16((bool)value);
			if (value is char) return ToUInt16((char)value);
			if (value is sbyte) return ToUInt16((sbyte)value);
			if (value is byte) return ToUInt16((byte)value);
			if (value is short) return ToUInt16((short)value);
			if (value is int) return ToUInt16((int)value);
			if (value is uint) return ToUInt16((uint)value);
			if (value is long) return ToUInt16((long)value);
			if (value is ulong) return ToUInt16((ulong)value);
			if (value is float) return ToUInt16((float)value);
			if (value is double) return ToUInt16((double)value);
			if (value is decimal) return ToUInt16((decimal)value);
			if (value is string) return ToUInt16((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToUInt16(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static ushort ToUInt16(object? value, IFormatProvider? provider) => ToUInt16(value);
		public static ushort ToUInt16(string? value, IFormatProvider? provider) => ToUInt16(value);

		// ---- ToInt32 ----

		public static int ToInt32(bool value) => value ? (int)1 : (int)0;
		public static int ToInt32(char value) => (int)value;
		public static int ToInt32(sbyte value) => value;
		public static int ToInt32(byte value) => value;
		public static int ToInt32(short value) => value;
		public static int ToInt32(ushort value) => value;
		public static int ToInt32(int value) => value;

		public static int ToInt32(uint value)
		{
			if (value > (uint)int.MaxValue) throw new OverflowException("Value was either too large or too small for an Int32.");
			return (int)value;
		}

		public static int ToInt32(long value)
		{
			if (value < int.MinValue || value > int.MaxValue) throw new OverflowException("Value was either too large or too small for an Int32.");
			return (int)value;
		}

		public static int ToInt32(ulong value)
		{
			if (value > (ulong)int.MaxValue) throw new OverflowException("Value was either too large or too small for an Int32.");
			return (int)value;
		}

		public static int ToInt32(float value) => ToInt32((double)value);

		public static int ToInt32(double value)
		{
			// rounds to the nearest integer, halfway cases to the even one
			if (value >= 0)
			{
				if (value < 2147483647.5)
				{
					int result = (int)value;
					double difference = value - result;
					if (difference > 0.5 || (difference == 0.5 && (result & 1) != 0)) ++result;
					return result;
				}
			}
			else if (value >= -2147483648.5)
			{
				int result = (int)value;
				double difference = value - result;
				if (difference < -0.5 || (difference == -0.5 && (result & 1) != 0)) --result;
				return result;
			}

			throw new OverflowException("Value was either too large or too small for an Int32.");
		}

		public static int ToInt32(string? value) => value == null ? (int)0 : int.Parse(value);

		public static int ToInt32(object? value)
		{
			if (value == null) return (int)0;
			if (value is int) return (int)value;
			if (value is bool) return ToInt32((bool)value);
			if (value is char) return ToInt32((char)value);
			if (value is sbyte) return ToInt32((sbyte)value);
			if (value is byte) return ToInt32((byte)value);
			if (value is short) return ToInt32((short)value);
			if (value is ushort) return ToInt32((ushort)value);
			if (value is uint) return ToInt32((uint)value);
			if (value is long) return ToInt32((long)value);
			if (value is ulong) return ToInt32((ulong)value);
			if (value is float) return ToInt32((float)value);
			if (value is double) return ToInt32((double)value);
			if (value is decimal) return ToInt32((decimal)value);
			if (value is string) return ToInt32((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToInt32(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static int ToInt32(object? value, IFormatProvider? provider) => ToInt32(value);
		public static int ToInt32(string? value, IFormatProvider? provider) => ToInt32(value);

		// ---- ToUInt32 ----

		public static uint ToUInt32(bool value) => value ? (uint)1 : (uint)0;
		public static uint ToUInt32(char value) => (uint)value;

		public static uint ToUInt32(sbyte value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt32.");
			return (uint)value;
		}

		public static uint ToUInt32(byte value) => value;

		public static uint ToUInt32(short value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt32.");
			return (uint)value;
		}

		public static uint ToUInt32(ushort value) => value;

		public static uint ToUInt32(int value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt32.");
			return (uint)value;
		}

		public static uint ToUInt32(uint value) => value;

		public static uint ToUInt32(long value)
		{
			if (value < 0 || value > uint.MaxValue) throw new OverflowException("Value was either too large or too small for a UInt32.");
			return (uint)value;
		}

		public static uint ToUInt32(ulong value)
		{
			if (value > uint.MaxValue) throw new OverflowException("Value was either too large or too small for a UInt32.");
			return (uint)value;
		}

		public static uint ToUInt32(float value) => ToUInt32((double)value);

		public static uint ToUInt32(double value)
		{
			if (value >= -0.5 && value < 4294967295.5)
			{
				uint result = (uint)value;
				double difference = value - result;
				if (difference > 0.5 || (difference == 0.5 && (result & 1) != 0)) ++result;
				return result;
			}

			throw new OverflowException("Value was either too large or too small for a UInt32.");
		}

		public static uint ToUInt32(string? value) => value == null ? (uint)0 : uint.Parse(value);

		public static uint ToUInt32(object? value)
		{
			if (value == null) return (uint)0;
			if (value is uint) return (uint)value;
			if (value is bool) return ToUInt32((bool)value);
			if (value is char) return ToUInt32((char)value);
			if (value is sbyte) return ToUInt32((sbyte)value);
			if (value is byte) return ToUInt32((byte)value);
			if (value is short) return ToUInt32((short)value);
			if (value is ushort) return ToUInt32((ushort)value);
			if (value is int) return ToUInt32((int)value);
			if (value is long) return ToUInt32((long)value);
			if (value is ulong) return ToUInt32((ulong)value);
			if (value is float) return ToUInt32((float)value);
			if (value is double) return ToUInt32((double)value);
			if (value is decimal) return ToUInt32((decimal)value);
			if (value is string) return ToUInt32((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToUInt32(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static uint ToUInt32(object? value, IFormatProvider? provider) => ToUInt32(value);
		public static uint ToUInt32(string? value, IFormatProvider? provider) => ToUInt32(value);

		// ---- ToInt64 ----

		public static long ToInt64(bool value) => value ? (long)1 : (long)0;
		public static long ToInt64(char value) => (long)value;
		public static long ToInt64(sbyte value) => value;
		public static long ToInt64(byte value) => value;
		public static long ToInt64(short value) => value;
		public static long ToInt64(ushort value) => value;
		public static long ToInt64(int value) => value;
		public static long ToInt64(uint value) => value;
		public static long ToInt64(long value) => value;

		public static long ToInt64(ulong value)
		{
			if (value > (ulong)long.MaxValue) throw new OverflowException("Value was either too large or too small for an Int64.");
			return (long)value;
		}

		public static long ToInt64(float value) => ToInt64((double)value);

		public static long ToInt64(double value)
		{
			double rounded = Math.Round(value);
			if (rounded >= -9223372036854775808.0 && rounded < 9223372036854775808.0) return (long)rounded;
			throw new OverflowException("Value was either too large or too small for an Int64.");
		}

		public static long ToInt64(string? value) => value == null ? (long)0 : long.Parse(value);

		public static long ToInt64(object? value)
		{
			if (value == null) return (long)0;
			if (value is long) return (long)value;
			if (value is bool) return ToInt64((bool)value);
			if (value is char) return ToInt64((char)value);
			if (value is sbyte) return ToInt64((sbyte)value);
			if (value is byte) return ToInt64((byte)value);
			if (value is short) return ToInt64((short)value);
			if (value is ushort) return ToInt64((ushort)value);
			if (value is int) return ToInt64((int)value);
			if (value is uint) return ToInt64((uint)value);
			if (value is ulong) return ToInt64((ulong)value);
			if (value is float) return ToInt64((float)value);
			if (value is double) return ToInt64((double)value);
			if (value is decimal) return ToInt64((decimal)value);
			if (value is string) return ToInt64((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToInt64(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static long ToInt64(object? value, IFormatProvider? provider) => ToInt64(value);
		public static long ToInt64(string? value, IFormatProvider? provider) => ToInt64(value);

		// ---- ToUInt64 ----

		public static ulong ToUInt64(bool value) => value ? (ulong)1 : (ulong)0;
		public static ulong ToUInt64(char value) => (ulong)value;

		public static ulong ToUInt64(sbyte value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt64.");
			return (ulong)value;
		}

		public static ulong ToUInt64(byte value) => value;

		public static ulong ToUInt64(short value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt64.");
			return (ulong)value;
		}

		public static ulong ToUInt64(ushort value) => value;

		public static ulong ToUInt64(int value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt64.");
			return (ulong)value;
		}

		public static ulong ToUInt64(uint value) => value;

		public static ulong ToUInt64(long value)
		{
			if (value < 0) throw new OverflowException("Value was either too large or too small for a UInt64.");
			return (ulong)value;
		}

		public static ulong ToUInt64(ulong value) => value;
		public static ulong ToUInt64(float value) => ToUInt64((double)value);

		public static ulong ToUInt64(double value)
		{
			double rounded = Math.Round(value);
			if (rounded >= 0.0 && rounded < 18446744073709551616.0) return (ulong)rounded;
			throw new OverflowException("Value was either too large or too small for a UInt64.");
		}

		public static ulong ToUInt64(string? value) => value == null ? (ulong)0 : ulong.Parse(value);

		public static ulong ToUInt64(object? value)
		{
			if (value == null) return (ulong)0;
			if (value is ulong) return (ulong)value;
			if (value is bool) return ToUInt64((bool)value);
			if (value is char) return ToUInt64((char)value);
			if (value is sbyte) return ToUInt64((sbyte)value);
			if (value is byte) return ToUInt64((byte)value);
			if (value is short) return ToUInt64((short)value);
			if (value is ushort) return ToUInt64((ushort)value);
			if (value is int) return ToUInt64((int)value);
			if (value is uint) return ToUInt64((uint)value);
			if (value is long) return ToUInt64((long)value);
			if (value is float) return ToUInt64((float)value);
			if (value is double) return ToUInt64((double)value);
			if (value is decimal) return ToUInt64((decimal)value);
			if (value is string) return ToUInt64((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToUInt64(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static ulong ToUInt64(object? value, IFormatProvider? provider) => ToUInt64(value);
		public static ulong ToUInt64(string? value, IFormatProvider? provider) => ToUInt64(value);

		// ---- ToSingle ----

		public static float ToSingle(bool value) => value ? 1 : 0;

		public static float ToSingle(char value)
		{
			throw new InvalidCastException("Invalid cast from 'Char' to 'Single'.");
		}

		public static float ToSingle(sbyte value) => value;
		public static float ToSingle(byte value) => value;
		public static float ToSingle(short value) => value;
		public static float ToSingle(ushort value) => value;
		public static float ToSingle(int value) => value;
		public static float ToSingle(uint value) => value;
		public static float ToSingle(long value) => value;
		public static float ToSingle(ulong value) => value;
		public static float ToSingle(float value) => value;
		public static float ToSingle(double value) => (float)value;
		public static float ToSingle(string? value) => value == null ? 0 : float.Parse(value);

		public static float ToSingle(object? value)
		{
			if (value == null) return 0;
			if (value is float) return (float)value;
			if (value is bool) return ToSingle((bool)value);
			if (value is char) return ToSingle((char)value);
			if (value is sbyte) return ToSingle((sbyte)value);
			if (value is byte) return ToSingle((byte)value);
			if (value is short) return ToSingle((short)value);
			if (value is ushort) return ToSingle((ushort)value);
			if (value is int) return ToSingle((int)value);
			if (value is uint) return ToSingle((uint)value);
			if (value is long) return ToSingle((long)value);
			if (value is ulong) return ToSingle((ulong)value);
			if (value is double) return ToSingle((double)value);
			if (value is decimal) return ToSingle((decimal)value);
			if (value is string) return ToSingle((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToSingle(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static float ToSingle(object? value, IFormatProvider? provider) => ToSingle(value);
		public static float ToSingle(string? value, IFormatProvider? provider) => ToSingle(value);

		// ---- ToDouble ----

		public static double ToDouble(bool value) => value ? 1 : 0;

		public static double ToDouble(char value)
		{
			throw new InvalidCastException("Invalid cast from 'Char' to 'Double'.");
		}

		public static double ToDouble(sbyte value) => value;
		public static double ToDouble(byte value) => value;
		public static double ToDouble(short value) => value;
		public static double ToDouble(ushort value) => value;
		public static double ToDouble(int value) => value;
		public static double ToDouble(uint value) => value;
		public static double ToDouble(long value) => value;
		public static double ToDouble(ulong value) => value;
		public static double ToDouble(float value) => value;
		public static double ToDouble(double value) => value;
		public static double ToDouble(string? value) => value == null ? 0 : double.Parse(value);

		public static double ToDouble(object? value)
		{
			if (value == null) return 0;
			if (value is double) return (double)value;
			if (value is bool) return ToDouble((bool)value);
			if (value is char) return ToDouble((char)value);
			if (value is sbyte) return ToDouble((sbyte)value);
			if (value is byte) return ToDouble((byte)value);
			if (value is short) return ToDouble((short)value);
			if (value is ushort) return ToDouble((ushort)value);
			if (value is int) return ToDouble((int)value);
			if (value is uint) return ToDouble((uint)value);
			if (value is long) return ToDouble((long)value);
			if (value is ulong) return ToDouble((ulong)value);
			if (value is float) return ToDouble((float)value);
			if (value is decimal) return ToDouble((decimal)value);
			if (value is string) return ToDouble((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToDouble(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static double ToDouble(object? value, IFormatProvider? provider) => ToDouble(value);
		public static double ToDouble(string? value, IFormatProvider? provider) => ToDouble(value);

		// ---- ToString ----

		public static string ToString(bool value) => value ? "True" : "False";
		public static string ToString(char value) => value.ToString();
		public static string ToString(sbyte value) => value.ToString();
		public static string ToString(byte value) => value.ToString();
		public static string ToString(short value) => value.ToString();
		public static string ToString(ushort value) => value.ToString();
		public static string ToString(int value) => value.ToString();
		public static string ToString(uint value) => value.ToString();
		public static string ToString(long value) => value.ToString();
		public static string ToString(ulong value) => value.ToString();
		public static string ToString(float value) => value.ToString();
		public static string ToString(double value) => value.ToString();
		public static string? ToString(string? value) => value;

		public static string? ToString(object? value)
		{
			return value == null ? string.Empty : value.ToString();
		}

		public static string? ToString(object? value, IFormatProvider? provider) => ToString(value);
		public static string ToString(bool value, IFormatProvider? provider) => ToString(value);
		public static string ToString(char value, IFormatProvider? provider) => ToString(value);
		public static string ToString(sbyte value, IFormatProvider? provider) => ToString(value);
		public static string ToString(byte value, IFormatProvider? provider) => ToString(value);
		public static string ToString(short value, IFormatProvider? provider) => ToString(value);
		public static string ToString(ushort value, IFormatProvider? provider) => ToString(value);
		public static string ToString(int value, IFormatProvider? provider) => ToString(value);
		public static string ToString(uint value, IFormatProvider? provider) => ToString(value);
		public static string ToString(long value, IFormatProvider? provider) => ToString(value);
		public static string ToString(ulong value, IFormatProvider? provider) => ToString(value);
		public static string ToString(float value, IFormatProvider? provider) => ToString(value);
		public static string ToString(double value, IFormatProvider? provider) => ToString(value);
		public static string? ToString(string? value, IFormatProvider? provider) => ToString(value);

		// ---- integers in base 2, 8, 10 and 16 ----

		private static void CheckBase(int numberBase)
		{
			if (numberBase != 2 && numberBase != 8 && numberBase != 10 && numberBase != 16) throw new ArgumentException("Invalid Base.");
		}

		/// <summary>The value in base 2, 8, 10 or 16. Negative values are written in two's complement, except in base 10.</summary>
		public static string ToString(byte value, int toBase) => IntegerToString(value, toBase, 8);
		public static string ToString(short value, int toBase) => IntegerToString(value, toBase, 16);
		public static string ToString(int value, int toBase) => IntegerToString(value, toBase, 32);
		public static string ToString(long value, int toBase) => IntegerToString(value, toBase, 64);

		private static string IntegerToString(long value, int toBase, int bits)
		{
			CheckBase(toBase);
			if (toBase == 10) return value.ToString();

			ulong rest = bits == 64 ? (ulong)value : (ulong)value & ((1UL << bits) - 1UL);
			if (rest == 0) return "0";

			int shift = toBase == 2 ? 1 : (toBase == 8 ? 3 : 4);
			char[] chars = new char[64];
			int position = chars.Length;
			while (rest != 0)
			{
				chars[--position] = "0123456789abcdef"[(int)(rest & (ulong)(toBase - 1))];
				rest >>= shift;
			}
			return new string(chars, position, chars.Length - position);
		}

		/// <summary>
		/// Parses an integer of 32 or 64 bits in base 2, 8, 10 or 16, with the rules of .NET: a sign is only
		/// accepted in base 10, a "0x" prefix in base 16, and in the other bases the digits are the bits of the
		/// value (so "FFFFFFFF" is -1 as an Int32).
		/// </summary>
		private static ulong ParseInteger(string value, int fromBase, int bits, bool isUnsigned, string typeDescription)
		{
			int length = value.Length;
			if (length == 0) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");

			int index = 0;
			bool negative = false;
			if (value[0] == '-')
			{
				if (fromBase != 10) throw new ArgumentException("String cannot contain a minus sign if the base is not 10.");
				if (isUnsigned) throw new OverflowException("The string was being parsed as an unsigned number and could not have a negative sign.");
				negative = true;
				index = 1;
			}
			else if (value[0] == '+')
			{
				index = 1;
			}

			if (fromBase == 16 && index + 1 < length && value[index] == '0' && (value[index + 1] == 'x' || value[index + 1] == 'X')) index += 2;

			int start = index;
			ulong limit = bits == 64 ? ulong.MaxValue : uint.MaxValue;
			ulong result = 0;
			for (; index < length; ++index)
			{
				int digit = Number.HexDigitValue(value[index]);
				if (digit < 0 || digit >= fromBase) break;

				if (result > (limit - (ulong)digit) / (ulong)fromBase) ThrowOverflow(typeDescription);
				result = result * (ulong)fromBase + (ulong)digit;
			}

			if (index == start) throw new FormatException("Could not find any recognizable digits.");
			if (index < length) throw new FormatException("Additional non-parsable characters are at the end of the string.");

			if (fromBase == 10 && !isUnsigned)
			{
				ulong magnitudeLimit = 1UL << (bits - 1);
				if (negative)
				{
					if (result > magnitudeLimit) ThrowOverflow(typeDescription);
					result = 0UL - result;
				}
				else if (result >= magnitudeLimit)
				{
					ThrowOverflow(typeDescription);
				}
			}

			return result;
		}

		private static void ThrowOverflow(string typeDescription)
		{
			throw new OverflowException("Value was either too large or too small for " + typeDescription + ".");
		}

		public static int ToInt32(string? value, int fromBase)
		{
			CheckBase(fromBase);
			return value == null ? 0 : (int)ParseInteger(value, fromBase, 32, false, "an Int32");
		}

		public static uint ToUInt32(string? value, int fromBase)
		{
			CheckBase(fromBase);
			return value == null ? 0 : (uint)ParseInteger(value, fromBase, 32, true, "a UInt32");
		}

		public static long ToInt64(string? value, int fromBase)
		{
			CheckBase(fromBase);
			return value == null ? 0 : (long)ParseInteger(value, fromBase, 64, false, "an Int64");
		}

		public static ulong ToUInt64(string? value, int fromBase)
		{
			CheckBase(fromBase);
			return value == null ? 0 : ParseInteger(value, fromBase, 64, true, "a UInt64");
		}

		public static byte ToByte(string? value, int fromBase)
		{
			CheckBase(fromBase);
			if (value == null) return 0;

			uint result = (uint)ParseInteger(value, fromBase, 32, true, "a UInt32");
			if (result > byte.MaxValue) ThrowOverflow("an unsigned byte");
			return (byte)result;
		}

		public static ushort ToUInt16(string? value, int fromBase)
		{
			CheckBase(fromBase);
			if (value == null) return 0;

			uint result = (uint)ParseInteger(value, fromBase, 32, true, "a UInt32");
			if (result > ushort.MaxValue) ThrowOverflow("a UInt16");
			return (ushort)result;
		}

		public static sbyte ToSByte(string? value, int fromBase)
		{
			CheckBase(fromBase);
			if (value == null) return 0;

			int result = (int)ParseInteger(value, fromBase, 32, false, "an Int32");
			if (fromBase != 10)
			{
				// the digits are the bits of the value
				if ((uint)result > byte.MaxValue) ThrowOverflow("a signed byte");
				return (sbyte)result;
			}

			if (result < sbyte.MinValue || result > sbyte.MaxValue) ThrowOverflow("a signed byte");
			return (sbyte)result;
		}

		public static short ToInt16(string? value, int fromBase)
		{
			CheckBase(fromBase);
			if (value == null) return 0;

			int result = (int)ParseInteger(value, fromBase, 32, false, "an Int32");
			if (fromBase != 10)
			{
				// the digits are the bits of the value
				if ((uint)result > ushort.MaxValue) ThrowOverflow("an Int16");
				return (short)result;
			}

			if (result < short.MinValue || result > short.MaxValue) ThrowOverflow("an Int16");
			return (short)result;
		}

		// ---- base 64 ----

		private const string Base64Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
		private const int Base64LineLength = 76;

		public static string ToBase64String(byte[] inArray)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			return ToBase64String(new ReadOnlySpan<byte>(inArray), Base64FormattingOptions.None);
		}

		public static string ToBase64String(byte[] inArray, Base64FormattingOptions options)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			return ToBase64String(new ReadOnlySpan<byte>(inArray), options);
		}

		public static string ToBase64String(byte[] inArray, int offset, int length) => ToBase64String(inArray, offset, length, Base64FormattingOptions.None);

		public static string ToBase64String(byte[] inArray, int offset, int length, Base64FormattingOptions options)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Value must be positive.");
			if (offset > inArray.Length - length) throw new ArgumentOutOfRangeException("offset", "Offset and length must refer to a position in the string.");

			return ToBase64String(new ReadOnlySpan<byte>(inArray, offset, length), options);
		}

		public static string ToBase64String(ReadOnlySpan<byte> bytes, Base64FormattingOptions options = Base64FormattingOptions.None)
		{
			if (options < Base64FormattingOptions.None || options > Base64FormattingOptions.InsertLineBreaks)
			{
				throw new ArgumentException("Illegal enum value: " + ((int)options).ToString() + ".", "options");
			}

			if (bytes.Length == 0) return string.Empty;

			bool lineBreaks = options == Base64FormattingOptions.InsertLineBreaks;
			int length = Base64Length(bytes.Length, lineBreaks);
			string result = string.FastAllocateString(length);
			fixed (char* destination = &result.GetRawStringData())
			{
				EncodeBase64(bytes, destination, lineBreaks);
			}
			return result;
		}

		public static int ToBase64CharArray(byte[] inArray, int offsetIn, int length, char[] outArray, int offsetOut)
		{
			return ToBase64CharArray(inArray, offsetIn, length, outArray, offsetOut, Base64FormattingOptions.None);
		}

		public static int ToBase64CharArray(byte[] inArray, int offsetIn, int length, char[] outArray, int offsetOut, Base64FormattingOptions options)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			if (outArray == null) throw new ArgumentNullException("outArray");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (offsetIn < 0) throw new ArgumentOutOfRangeException("offsetIn", "Value must be positive.");
			if (offsetOut < 0) throw new ArgumentOutOfRangeException("offsetOut", "Value must be positive.");
			if (offsetIn > inArray.Length - length) throw new ArgumentOutOfRangeException("offsetIn", "Offset and length must refer to a position in the string.");
			if (length == 0) return 0;

			bool lineBreaks = options == Base64FormattingOptions.InsertLineBreaks;
			int count = Base64Length(length, lineBreaks);
			if (offsetOut > outArray.Length - count) throw new ArgumentOutOfRangeException("offsetOut", "Either offset did not refer to a position in the string, or there is an insufficient length of destination character array.");

			fixed (char* destination = &outArray[offsetOut])
			{
				EncodeBase64(new ReadOnlySpan<byte>(inArray, offsetIn, length), destination, lineBreaks);
			}
			return count;
		}

		public static bool TryToBase64Chars(ReadOnlySpan<byte> bytes, Span<char> chars, out int charsWritten, Base64FormattingOptions options = Base64FormattingOptions.None)
		{
			if (options < Base64FormattingOptions.None || options > Base64FormattingOptions.InsertLineBreaks)
			{
				throw new ArgumentException("Illegal enum value: " + ((int)options).ToString() + ".", "options");
			}

			charsWritten = 0;
			if (bytes.Length == 0) return true;

			bool lineBreaks = options == Base64FormattingOptions.InsertLineBreaks;
			int count = Base64Length(bytes.Length, lineBreaks);
			if (count > chars.Length) return false;

			fixed (char* destination = chars)
			{
				EncodeBase64(bytes, destination, lineBreaks);
			}
			charsWritten = count;
			return true;
		}

		private static int Base64Length(int byteCount, bool lineBreaks)
		{
			long length = ((long)byteCount + 2) / 3 * 4;
			if (lineBreaks && length != 0) length += (length - 1) / Base64LineLength * 2;
			if (length > int.MaxValue) throw new OutOfMemoryException();
			return (int)length;
		}

		private static void EncodeBase64(ReadOnlySpan<byte> bytes, char* destination, bool lineBreaks)
		{
			string characters = Base64Characters;
			int length = bytes.Length;
			int whole = length - length % 3;
			int position = 0;
			int column = 0;

			for (int i = 0; i != whole; i += 3)
			{
				if (lineBreaks)
				{
					if (column == Base64LineLength)
					{
						destination[position++] = '\r';
						destination[position++] = '\n';
						column = 0;
					}
					column += 4;
				}

				uint triple = ((uint)bytes[i] << 16) | ((uint)bytes[i + 1] << 8) | bytes[i + 2];
				destination[position++] = characters[(int)(triple >> 18)];
				destination[position++] = characters[(int)((triple >> 12) & 0x3F)];
				destination[position++] = characters[(int)((triple >> 6) & 0x3F)];
				destination[position++] = characters[(int)(triple & 0x3F)];
			}

			if (whole == length) return;

			if (lineBreaks && column == Base64LineLength)
			{
				destination[position++] = '\r';
				destination[position++] = '\n';
			}

			if (length - whole == 1)
			{
				uint single = bytes[whole];
				destination[position++] = characters[(int)(single >> 2)];
				destination[position++] = characters[(int)((single & 0x03) << 4)];
				destination[position++] = '=';
				destination[position] = '=';
			}
			else
			{
				uint pair = ((uint)bytes[whole] << 8) | bytes[whole + 1];
				destination[position++] = characters[(int)(pair >> 10)];
				destination[position++] = characters[(int)((pair >> 4) & 0x3F)];
				destination[position++] = characters[(int)((pair & 0x0F) << 2)];
				destination[position] = '=';
			}
		}

		public static byte[] FromBase64String(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return FromBase64Chars(s.AsSpan());
		}

		public static byte[] FromBase64CharArray(char[] inArray, int offset, int length)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Value must be positive.");
			if (offset > inArray.Length - length) throw new ArgumentOutOfRangeException("offset", "Offset and length must refer to a position in the string.");

			return FromBase64Chars(new ReadOnlySpan<char>(inArray, offset, length));
		}

		private static byte[] FromBase64Chars(ReadOnlySpan<char> chars)
		{
			byte[]? result = DecodeBase64(chars);
			if (result == null)
			{
				throw new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");
			}
			return result;
		}

		public static bool TryFromBase64String(string s, Span<byte> bytes, out int bytesWritten)
		{
			if (s == null) throw new ArgumentNullException("s");
			return TryFromBase64Chars(s.AsSpan(), bytes, out bytesWritten);
		}

		public static bool TryFromBase64Chars(ReadOnlySpan<char> chars, Span<byte> bytes, out int bytesWritten)
		{
			bytesWritten = 0;
			byte[]? result = DecodeBase64(chars);
			if (result == null || result.Length > bytes.Length) return false;

			new ReadOnlySpan<byte>(result).CopyTo(bytes);
			bytesWritten = result.Length;
			return true;
		}

		private static int Base64Value(char c)
		{
			if (c >= 'A' && c <= 'Z') return c - 'A';
			if (c >= 'a' && c <= 'z') return c - 'a' + 26;
			if (c >= '0' && c <= '9') return c - '0' + 52;
			if (c == '+') return 62;
			if (c == '/') return 63;
			return -1;
		}

		/// <summary>
		/// Decodes base 64 text; null when it is not valid. Like in .NET white space (space, tab, carriage
		/// return and line feed) is skipped wherever it is, and what is left has to consist of groups of four
		/// characters, of which the last one can end with one or two padding characters.
		/// </summary>
		private static byte[]? DecodeBase64(ReadOnlySpan<char> chars)
		{
			int significant = 0;
			int padding = 0;
			for (int i = 0; i != chars.Length; ++i)
			{
				char c = chars[i];
				if (c == ' ' || c == '\t' || c == '\r' || c == '\n') continue;

				if (c == '=')
				{
					++padding;
				}
				else if (padding != 0 || Base64Value(c) < 0)
				{
					return null;
				}
				++significant;
			}

			if (padding > 2 || (significant & 3) != 0) return null;
			if (significant == 0) return Array.Empty<byte>();

			byte[] result = new byte[significant / 4 * 3 - padding];
			uint buffer = 0;
			int bits = 0;
			int index = 0;
			for (int i = 0; i != chars.Length && index != result.Length; ++i)
			{
				char c = chars[i];
				if (c == ' ' || c == '\t' || c == '\r' || c == '\n') continue;

				buffer = (buffer << 6) | (uint)Base64Value(c);
				bits += 6;
				if (bits >= 8)
				{
					bits -= 8;
					result[index++] = (byte)(buffer >> bits);
				}
			}
			return result;
		}

		// ---- hexadecimal ----

		public static string ToHexString(byte[] inArray)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			return ToHexString(new ReadOnlySpan<byte>(inArray), "0123456789ABCDEF");
		}

		public static string ToHexString(byte[] inArray, int offset, int length)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Value must be positive.");
			if (offset > inArray.Length - length) throw new ArgumentOutOfRangeException("offset", "Offset and length must refer to a position in the string.");

			return ToHexString(new ReadOnlySpan<byte>(inArray, offset, length), "0123456789ABCDEF");
		}

		public static string ToHexString(ReadOnlySpan<byte> bytes) => ToHexString(bytes, "0123456789ABCDEF");

		public static string ToHexStringLower(byte[] inArray)
		{
			if (inArray == null) throw new ArgumentNullException("inArray");
			return ToHexString(new ReadOnlySpan<byte>(inArray), "0123456789abcdef");
		}

		public static string ToHexStringLower(ReadOnlySpan<byte> bytes) => ToHexString(bytes, "0123456789abcdef");

		private static string ToHexString(ReadOnlySpan<byte> bytes, string digits)
		{
			if (bytes.Length == 0) return string.Empty;
			if (bytes.Length > int.MaxValue / 2) throw new ArgumentOutOfRangeException("bytes", "The input is too large.");

			string result = string.FastAllocateString(bytes.Length * 2);
			fixed (char* destination = &result.GetRawStringData())
			{
				for (int i = 0; i != bytes.Length; ++i)
				{
					int value = bytes[i];
					destination[i * 2] = digits[value >> 4];
					destination[i * 2 + 1] = digits[value & 0xF];
				}
			}
			return result;
		}

		public static byte[] FromHexString(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return FromHexString(s.AsSpan());
		}

		public static byte[] FromHexString(ReadOnlySpan<char> chars)
		{
			if (chars.Length == 0) return Array.Empty<byte>();
			if ((chars.Length & 1) != 0) throw new FormatException("The input is not a valid hex string as its length is not a multiple of 2.");

			byte[] result = new byte[chars.Length >> 1];
			for (int i = 0; i != result.Length; ++i)
			{
				int high = Number.HexDigitValue(chars[i * 2]);
				int low = Number.HexDigitValue(chars[i * 2 + 1]);
				if ((high | low) < 0) throw new FormatException("The input is not a valid hex string as it contains a non-hex character.");
				result[i] = (byte)((high << 4) | low);
			}
			return result;
		}
	}
}
