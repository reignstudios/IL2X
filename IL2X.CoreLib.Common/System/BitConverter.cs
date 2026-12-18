using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Converts between primitive values and their bytes, and reinterprets floating point values as integers.
	///
	/// The bytes are those the value has in memory, like in .NET: least significant byte first on little endian
	/// processors (see IsLittleEndian). They are copied, so the position in an array does not have to be aligned.
	///
	/// Deviation from .NET: Half, Int128 and UInt128 are missing.
	/// </summary>
	public static unsafe class BitConverter
	{
		/// <summary>The processor stores the least significant byte of a value first. Found out when the program starts.</summary>
		public static readonly bool IsLittleEndian = DetectLittleEndian();

		private static bool DetectLittleEndian()
		{
			int one = 1;
			return *(byte*)&one == 1;
		}

		// ---- floating point values as integers ----

		[NativeExtern(NativeTarget.C, "il2x_f64_to_bits", Header = "il2x_runtime.h")]
		public static extern long DoubleToInt64Bits(double value);

		[NativeExtern(NativeTarget.C, "il2x_f64_from_bits", Header = "il2x_runtime.h")]
		public static extern double Int64BitsToDouble(long value);

		[NativeExtern(NativeTarget.C, "il2x_f32_to_bits", Header = "il2x_runtime.h")]
		public static extern int SingleToInt32Bits(float value);

		[NativeExtern(NativeTarget.C, "il2x_f32_from_bits", Header = "il2x_runtime.h")]
		public static extern float Int32BitsToSingle(int value);

		public static ulong DoubleToUInt64Bits(double value) => (ulong)DoubleToInt64Bits(value);
		public static double UInt64BitsToDouble(ulong value) => Int64BitsToDouble((long)value);
		public static uint SingleToUInt32Bits(float value) => (uint)SingleToInt32Bits(value);
		public static float UInt32BitsToSingle(uint value) => Int32BitsToSingle((int)value);

		// ---- values to bytes ----

		private static byte[] GetBytes(void* value, int size)
		{
			byte[] bytes = new byte[size];
			fixed (byte* destination = &bytes[0])
			{
				RuntimeNative.MemoryCopy(destination, value, (nuint)size);
			}
			return bytes;
		}

		private static bool TryWriteBytes(Span<byte> destination, void* value, int size)
		{
			if (destination.Length < size) return false;
			fixed (byte* target = destination)
			{
				RuntimeNative.MemoryCopy(target, value, (nuint)size);
			}
			return true;
		}

		public static byte[] GetBytes(bool value)
		{
			byte[] bytes = new byte[1];
			bytes[0] = value ? (byte)1 : (byte)0;
			return bytes;
		}

		public static byte[] GetBytes(char value) => GetBytes(&value, sizeof(char));
		public static byte[] GetBytes(short value) => GetBytes(&value, sizeof(short));
		public static byte[] GetBytes(int value) => GetBytes(&value, sizeof(int));
		public static byte[] GetBytes(long value) => GetBytes(&value, sizeof(long));
		public static byte[] GetBytes(ushort value) => GetBytes(&value, sizeof(ushort));
		public static byte[] GetBytes(uint value) => GetBytes(&value, sizeof(uint));
		public static byte[] GetBytes(ulong value) => GetBytes(&value, sizeof(ulong));
		public static byte[] GetBytes(float value) => GetBytes(&value, sizeof(float));
		public static byte[] GetBytes(double value) => GetBytes(&value, sizeof(double));

		public static bool TryWriteBytes(Span<byte> destination, bool value)
		{
			if (destination.Length < 1) return false;
			destination[0] = value ? (byte)1 : (byte)0;
			return true;
		}

		public static bool TryWriteBytes(Span<byte> destination, char value) => TryWriteBytes(destination, &value, sizeof(char));
		public static bool TryWriteBytes(Span<byte> destination, short value) => TryWriteBytes(destination, &value, sizeof(short));
		public static bool TryWriteBytes(Span<byte> destination, int value) => TryWriteBytes(destination, &value, sizeof(int));
		public static bool TryWriteBytes(Span<byte> destination, long value) => TryWriteBytes(destination, &value, sizeof(long));
		public static bool TryWriteBytes(Span<byte> destination, ushort value) => TryWriteBytes(destination, &value, sizeof(ushort));
		public static bool TryWriteBytes(Span<byte> destination, uint value) => TryWriteBytes(destination, &value, sizeof(uint));
		public static bool TryWriteBytes(Span<byte> destination, ulong value) => TryWriteBytes(destination, &value, sizeof(ulong));
		public static bool TryWriteBytes(Span<byte> destination, float value) => TryWriteBytes(destination, &value, sizeof(float));
		public static bool TryWriteBytes(Span<byte> destination, double value) => TryWriteBytes(destination, &value, sizeof(double));

		// ---- bytes to values ----

		private static void Read(byte[] value, int startIndex, void* destination, int size)
		{
			if (value == null) throw new ArgumentNullException("value");
			if ((uint)startIndex >= (uint)value.Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (startIndex > value.Length - size) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.", "value");

			fixed (byte* source = &value[startIndex])
			{
				RuntimeNative.MemoryCopy(destination, source, (nuint)size);
			}
		}

		private static void Read(ReadOnlySpan<byte> value, void* destination, int size)
		{
			if (value.Length < size) throw new ArgumentOutOfRangeException("value", "Specified argument was out of the range of valid values.");

			fixed (byte* source = value)
			{
				RuntimeNative.MemoryCopy(destination, source, (nuint)size);
			}
		}

		public static bool ToBoolean(byte[] value, int startIndex)
		{
			if (value == null) throw new ArgumentNullException("value");
			if ((uint)startIndex >= (uint)value.Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			return value[startIndex] != 0;
		}

		public static bool ToBoolean(ReadOnlySpan<byte> value)
		{
			if (value.Length < 1) throw new ArgumentOutOfRangeException("value", "Specified argument was out of the range of valid values.");
			return value[0] != 0;
		}

		public static char ToChar(byte[] value, int startIndex)
		{
			char result;
			Read(value, startIndex, &result, sizeof(char));
			return result;
		}

		public static char ToChar(ReadOnlySpan<byte> value)
		{
			char result;
			Read(value, &result, sizeof(char));
			return result;
		}

		public static short ToInt16(byte[] value, int startIndex)
		{
			short result;
			Read(value, startIndex, &result, sizeof(short));
			return result;
		}

		public static short ToInt16(ReadOnlySpan<byte> value)
		{
			short result;
			Read(value, &result, sizeof(short));
			return result;
		}

		public static ushort ToUInt16(byte[] value, int startIndex)
		{
			ushort result;
			Read(value, startIndex, &result, sizeof(ushort));
			return result;
		}

		public static ushort ToUInt16(ReadOnlySpan<byte> value)
		{
			ushort result;
			Read(value, &result, sizeof(ushort));
			return result;
		}

		public static int ToInt32(byte[] value, int startIndex)
		{
			int result;
			Read(value, startIndex, &result, sizeof(int));
			return result;
		}

		public static int ToInt32(ReadOnlySpan<byte> value)
		{
			int result;
			Read(value, &result, sizeof(int));
			return result;
		}

		public static uint ToUInt32(byte[] value, int startIndex)
		{
			uint result;
			Read(value, startIndex, &result, sizeof(uint));
			return result;
		}

		public static uint ToUInt32(ReadOnlySpan<byte> value)
		{
			uint result;
			Read(value, &result, sizeof(uint));
			return result;
		}

		public static long ToInt64(byte[] value, int startIndex)
		{
			long result;
			Read(value, startIndex, &result, sizeof(long));
			return result;
		}

		public static long ToInt64(ReadOnlySpan<byte> value)
		{
			long result;
			Read(value, &result, sizeof(long));
			return result;
		}

		public static ulong ToUInt64(byte[] value, int startIndex)
		{
			ulong result;
			Read(value, startIndex, &result, sizeof(ulong));
			return result;
		}

		public static ulong ToUInt64(ReadOnlySpan<byte> value)
		{
			ulong result;
			Read(value, &result, sizeof(ulong));
			return result;
		}

		public static float ToSingle(byte[] value, int startIndex)
		{
			float result;
			Read(value, startIndex, &result, sizeof(float));
			return result;
		}

		public static float ToSingle(ReadOnlySpan<byte> value)
		{
			float result;
			Read(value, &result, sizeof(float));
			return result;
		}

		public static double ToDouble(byte[] value, int startIndex)
		{
			double result;
			Read(value, startIndex, &result, sizeof(double));
			return result;
		}

		public static double ToDouble(ReadOnlySpan<byte> value)
		{
			double result;
			Read(value, &result, sizeof(double));
			return result;
		}

		// ---- bytes as text ----

		/// <summary>The bytes as pairs of hexadecimal digits separated by hyphens: "7F-2C-4A".</summary>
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
			string result = string.FastAllocateString(length * 3 - 1);
			fixed (char* destination = &result.GetRawStringData())
			{
				char* target = destination;
				for (int i = 0; i != length; ++i)
				{
					int b = value[startIndex + i];
					if (i != 0) *target++ = '-';
					*target++ = Digits[b >> 4];
					*target++ = Digits[b & 0xF];
				}
			}
			return result;
		}
	}
}
