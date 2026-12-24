using IL2X.Java.Lang;

namespace System
{
	/// <summary>
	/// Numbers as bytes and back. The bytes are in the order of the lowest first on every machine: the JVM has
	/// no memory a program could read in another order.
	/// </summary>
	public static class BitConverter
	{
		public static readonly bool IsLittleEndian = true;

		public static int SingleToInt32Bits(float value) => JavaNumbers.SingleToInt32Bits(value);
		public static uint SingleToUInt32Bits(float value) => (uint)JavaNumbers.SingleToInt32Bits(value);
		public static float Int32BitsToSingle(int value) => JavaNumbers.Int32BitsToSingle(value);
		public static float UInt32BitsToSingle(uint value) => JavaNumbers.Int32BitsToSingle((int)value);
		public static long DoubleToInt64Bits(double value) => JavaNumbers.DoubleToInt64Bits(value);
		public static ulong DoubleToUInt64Bits(double value) => (ulong)JavaNumbers.DoubleToInt64Bits(value);
		public static double Int64BitsToDouble(long value) => JavaNumbers.Int64BitsToDouble(value);
		public static double UInt64BitsToDouble(ulong value) => JavaNumbers.Int64BitsToDouble((long)value);

		private static ReadOnlySpan<byte> Range(byte[] value, int startIndex, int count)
		{
			if (value == null) throw new ArgumentNullException(nameof(value));
			if ((uint)startIndex >= (uint)value.Length) throw new ArgumentOutOfRangeException(nameof(startIndex));
			if (startIndex > value.Length - count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.", nameof(value));
			return new ReadOnlySpan<byte>(value, startIndex, count);
		}

		private static long Read(ReadOnlySpan<byte> value, int count)
		{
			if (value.Length < count) throw new ArgumentOutOfRangeException(nameof(value));
			long bits = 0;
			for (int i = count - 1; i >= 0; --i) bits = (bits << 8) | value[i];
			return bits;
		}

		private static byte[] Write(long bits, int count)
		{
			byte[] bytes = new byte[count];
			for (int i = 0; i != count; ++i)
			{
				bytes[i] = (byte)bits;
				bits >>= 8;
			}
			return bytes;
		}

		public static bool ToBoolean(ReadOnlySpan<byte> value) => Read(value, 1) != 0;
		public static char ToChar(ReadOnlySpan<byte> value) => (char)Read(value, 2);
		public static short ToInt16(ReadOnlySpan<byte> value) => (short)Read(value, 2);
		public static ushort ToUInt16(ReadOnlySpan<byte> value) => (ushort)Read(value, 2);
		public static int ToInt32(ReadOnlySpan<byte> value) => (int)Read(value, 4);
		public static uint ToUInt32(ReadOnlySpan<byte> value) => (uint)Read(value, 4);
		public static long ToInt64(ReadOnlySpan<byte> value) => Read(value, 8);
		public static ulong ToUInt64(ReadOnlySpan<byte> value) => (ulong)Read(value, 8);
		public static float ToSingle(ReadOnlySpan<byte> value) => Int32BitsToSingle((int)Read(value, 4));
		public static double ToDouble(ReadOnlySpan<byte> value) => Int64BitsToDouble(Read(value, 8));

		public static bool ToBoolean(byte[] value, int startIndex) => ToBoolean(Range(value, startIndex, 1));
		public static char ToChar(byte[] value, int startIndex) => ToChar(Range(value, startIndex, 2));
		public static short ToInt16(byte[] value, int startIndex) => ToInt16(Range(value, startIndex, 2));
		public static ushort ToUInt16(byte[] value, int startIndex) => ToUInt16(Range(value, startIndex, 2));
		public static int ToInt32(byte[] value, int startIndex) => ToInt32(Range(value, startIndex, 4));
		public static uint ToUInt32(byte[] value, int startIndex) => ToUInt32(Range(value, startIndex, 4));
		public static long ToInt64(byte[] value, int startIndex) => ToInt64(Range(value, startIndex, 8));
		public static ulong ToUInt64(byte[] value, int startIndex) => ToUInt64(Range(value, startIndex, 8));
		public static float ToSingle(byte[] value, int startIndex) => ToSingle(Range(value, startIndex, 4));
		public static double ToDouble(byte[] value, int startIndex) => ToDouble(Range(value, startIndex, 8));

		public static byte[] GetBytes(bool value) => Write(value ? 1 : 0, 1);
		public static byte[] GetBytes(char value) => Write(value, 2);
		public static byte[] GetBytes(short value) => Write(value, 2);
		public static byte[] GetBytes(ushort value) => Write(value, 2);
		public static byte[] GetBytes(int value) => Write(value, 4);
		public static byte[] GetBytes(uint value) => Write(value, 4);
		public static byte[] GetBytes(long value) => Write(value, 8);
		public static byte[] GetBytes(ulong value) => Write((long)value, 8);
		public static byte[] GetBytes(float value) => Write(SingleToInt32Bits(value), 4);
		public static byte[] GetBytes(double value) => Write(DoubleToInt64Bits(value), 8);
	}
}
