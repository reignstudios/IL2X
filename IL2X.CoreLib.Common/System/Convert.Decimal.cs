namespace System
{
	public static unsafe partial class Convert
	{
		public static bool ToBoolean(decimal value) => value != decimal.Zero;

		public static char ToChar(decimal value)
		{
			throw new InvalidCastException("Invalid cast from 'Decimal' to 'Char'.");
		}

		public static sbyte ToSByte(decimal value) => decimal.ToSByte(decimal.Round(value, 0));
		public static byte ToByte(decimal value) => decimal.ToByte(decimal.Round(value, 0));
		public static short ToInt16(decimal value) => decimal.ToInt16(decimal.Round(value, 0));
		public static ushort ToUInt16(decimal value) => decimal.ToUInt16(decimal.Round(value, 0));
		public static int ToInt32(decimal value) => decimal.ToInt32(decimal.Round(value, 0));
		public static uint ToUInt32(decimal value) => decimal.ToUInt32(decimal.Round(value, 0));
		public static long ToInt64(decimal value) => decimal.ToInt64(decimal.Round(value, 0));
		public static ulong ToUInt64(decimal value) => decimal.ToUInt64(decimal.Round(value, 0));
		public static float ToSingle(decimal value) => decimal.ToSingle(value);
		public static double ToDouble(decimal value) => decimal.ToDouble(value);
		public static string ToString(decimal value) => value.ToString();
		public static string ToString(decimal value, IFormatProvider? provider) => value.ToString();

		public static decimal ToDecimal(bool value) => value ? decimal.One : decimal.Zero;

		public static decimal ToDecimal(char value)
		{
			throw new InvalidCastException("Invalid cast from 'Char' to 'Decimal'.");
		}

		public static decimal ToDecimal(sbyte value) => value;
		public static decimal ToDecimal(byte value) => value;
		public static decimal ToDecimal(short value) => value;
		public static decimal ToDecimal(ushort value) => value;
		public static decimal ToDecimal(int value) => value;
		public static decimal ToDecimal(uint value) => value;
		public static decimal ToDecimal(long value) => value;
		public static decimal ToDecimal(ulong value) => value;
		public static decimal ToDecimal(float value) => (decimal)value;
		public static decimal ToDecimal(double value) => (decimal)value;
		public static decimal ToDecimal(decimal value) => value;
		public static decimal ToDecimal(string? value) => value == null ? decimal.Zero : decimal.Parse(value);

		public static decimal ToDecimal(object? value)
		{
			if (value == null) return decimal.Zero;
			if (value is decimal) return (decimal)value;
			if (value is bool) return ToDecimal((bool)value);
			if (value is char) return ToDecimal((char)value);
			if (value is sbyte) return ToDecimal((sbyte)value);
			if (value is byte) return ToDecimal((byte)value);
			if (value is short) return ToDecimal((short)value);
			if (value is ushort) return ToDecimal((ushort)value);
			if (value is int) return ToDecimal((int)value);
			if (value is uint) return ToDecimal((uint)value);
			if (value is long) return ToDecimal((long)value);
			if (value is ulong) return ToDecimal((ulong)value);
			if (value is float) return ToDecimal((float)value);
			if (value is double) return ToDecimal((double)value);
			if (value is string) return ToDecimal((string)value);
			if (value is IConvertible) return ((IConvertible)value).ToDecimal(null);
			throw new InvalidCastException("Unable to cast object to type 'System.IConvertible'.");
		}

		public static decimal ToDecimal(object? value, IFormatProvider? provider) => ToDecimal(value);
		public static decimal ToDecimal(string? value, IFormatProvider? provider) => ToDecimal(value);
	}
}
