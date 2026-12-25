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

		private static bool TryWrite(Span<byte> destination, long bits, int count)
		{
			if (destination.Length < count) return false;
			for (int i = 0; i != count; ++i)
			{
				destination[i] = (byte)bits;
				bits >>= 8;
			}
			return true;
		}

		public static bool TryWriteBytes(Span<byte> destination, bool value) => TryWrite(destination, value ? 1 : 0, 1);
		public static bool TryWriteBytes(Span<byte> destination, char value) => TryWrite(destination, value, 2);
		public static bool TryWriteBytes(Span<byte> destination, short value) => TryWrite(destination, value, 2);
		public static bool TryWriteBytes(Span<byte> destination, ushort value) => TryWrite(destination, value, 2);
		public static bool TryWriteBytes(Span<byte> destination, int value) => TryWrite(destination, value, 4);
		public static bool TryWriteBytes(Span<byte> destination, uint value) => TryWrite(destination, value, 4);
		public static bool TryWriteBytes(Span<byte> destination, long value) => TryWrite(destination, value, 8);
		public static bool TryWriteBytes(Span<byte> destination, ulong value) => TryWrite(destination, (long)value, 8);
		public static bool TryWriteBytes(Span<byte> destination, float value) => TryWrite(destination, SingleToInt32Bits(value), 4);
		public static bool TryWriteBytes(Span<byte> destination, double value) => TryWrite(destination, DoubleToInt64Bits(value), 8);

		// ---- bytes as text ----

		public static string ToString(byte[] value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return ToString(value, 0, value.Length);
		}

		public static string ToString(byte[] value, int startIndex)
		{
			if (value == null) throw new ArgumentNullException("value");
			return ToString(value, startIndex, value.Length - startIndex);
		}

		public static string ToString(byte[] value, int startIndex, int length)
		{
			if (value == null) throw new ArgumentNullException("value");
			if (startIndex < 0 || (startIndex >= value.Length && startIndex > 0)) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Value must be positive.");
			if (startIndex > value.Length - length) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.", "value");
			if (length == 0) return string.Empty;
			if (length > int.MaxValue / 3) throw new ArgumentOutOfRangeException("length", "The specified length exceeds the maximum value of " + (int.MaxValue / 3).ToString() + ".");

			const string Digits = "0123456789ABCDEF";
			char[] result = new char[length * 3 - 1];
			int target = 0;
			for (int i = 0; i != length; ++i)
			{
				int b = value[startIndex + i];
				if (i != 0) result[target++] = '-';
				result[target++] = Digits[b >> 4];
				result[target++] = Digits[b & 0xF];
			}
			return new string(result);
		}
	}
}
