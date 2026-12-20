using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Buffers.Binary
{
	/// <summary>
	/// Reads and writes numbers at the start of a span of bytes in a given byte order, whatever the order of
	/// the machine is.
	/// Deviation from .NET: the 128 bit integers, Half and the native integers are left out, and so are the
	/// overloads that reverse a whole span of numbers.
	/// </summary>
	public static class BinaryPrimitives
	{
		// ---- reversing the bytes of a value ----

		public static sbyte ReverseEndianness(sbyte value) => value;

		public static byte ReverseEndianness(byte value) => value;

		public static short ReverseEndianness(short value) => (short)ReverseEndianness((ushort)value);

		public static ushort ReverseEndianness(ushort value) => (ushort)((value >> 8) + (value << 8));

		public static char ReverseEndianness(char value) => (char)ReverseEndianness((ushort)value);

		public static int ReverseEndianness(int value) => (int)ReverseEndianness((uint)value);

		public static uint ReverseEndianness(uint value)
		{
			return (value >> 24) | ((value >> 8) & 0x0000FF00u) | ((value << 8) & 0x00FF0000u) | (value << 24);
		}

		public static long ReverseEndianness(long value) => (long)ReverseEndianness((ulong)value);

		public static ulong ReverseEndianness(ulong value)
		{
			return ((ulong)ReverseEndianness((uint)value) << 32) + ReverseEndianness((uint)(value >> 32));
		}

		private static ArgumentOutOfRangeException TooShort() => new ArgumentOutOfRangeException("length");
		public static short ReadInt16LittleEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 2) throw TooShort();
			short value = Unsafe.ReadUnaligned<short>(ref MemoryMarshal.GetReference(source));
			return !BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadInt16LittleEndian(ReadOnlySpan<byte> source, out short value)
		{
			if (source.Length < 2)
			{
				value = 0;
				return false;
			}
			value = ReadInt16LittleEndian(source);
			return true;
		}

		public static void WriteInt16LittleEndian(Span<byte> destination, short value)
		{
			if (destination.Length < 2) throw TooShort();
			if (!BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteInt16LittleEndian(Span<byte> destination, short value)
		{
			if (destination.Length < 2) return false;
			WriteInt16LittleEndian(destination, value);
			return true;
		}

		public static short ReadInt16BigEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 2) throw TooShort();
			short value = Unsafe.ReadUnaligned<short>(ref MemoryMarshal.GetReference(source));
			return BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadInt16BigEndian(ReadOnlySpan<byte> source, out short value)
		{
			if (source.Length < 2)
			{
				value = 0;
				return false;
			}
			value = ReadInt16BigEndian(source);
			return true;
		}

		public static void WriteInt16BigEndian(Span<byte> destination, short value)
		{
			if (destination.Length < 2) throw TooShort();
			if (BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteInt16BigEndian(Span<byte> destination, short value)
		{
			if (destination.Length < 2) return false;
			WriteInt16BigEndian(destination, value);
			return true;
		}

		public static ushort ReadUInt16LittleEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 2) throw TooShort();
			ushort value = Unsafe.ReadUnaligned<ushort>(ref MemoryMarshal.GetReference(source));
			return !BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadUInt16LittleEndian(ReadOnlySpan<byte> source, out ushort value)
		{
			if (source.Length < 2)
			{
				value = 0;
				return false;
			}
			value = ReadUInt16LittleEndian(source);
			return true;
		}

		public static void WriteUInt16LittleEndian(Span<byte> destination, ushort value)
		{
			if (destination.Length < 2) throw TooShort();
			if (!BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteUInt16LittleEndian(Span<byte> destination, ushort value)
		{
			if (destination.Length < 2) return false;
			WriteUInt16LittleEndian(destination, value);
			return true;
		}

		public static ushort ReadUInt16BigEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 2) throw TooShort();
			ushort value = Unsafe.ReadUnaligned<ushort>(ref MemoryMarshal.GetReference(source));
			return BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadUInt16BigEndian(ReadOnlySpan<byte> source, out ushort value)
		{
			if (source.Length < 2)
			{
				value = 0;
				return false;
			}
			value = ReadUInt16BigEndian(source);
			return true;
		}

		public static void WriteUInt16BigEndian(Span<byte> destination, ushort value)
		{
			if (destination.Length < 2) throw TooShort();
			if (BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteUInt16BigEndian(Span<byte> destination, ushort value)
		{
			if (destination.Length < 2) return false;
			WriteUInt16BigEndian(destination, value);
			return true;
		}

		public static int ReadInt32LittleEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 4) throw TooShort();
			int value = Unsafe.ReadUnaligned<int>(ref MemoryMarshal.GetReference(source));
			return !BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadInt32LittleEndian(ReadOnlySpan<byte> source, out int value)
		{
			if (source.Length < 4)
			{
				value = 0;
				return false;
			}
			value = ReadInt32LittleEndian(source);
			return true;
		}

		public static void WriteInt32LittleEndian(Span<byte> destination, int value)
		{
			if (destination.Length < 4) throw TooShort();
			if (!BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteInt32LittleEndian(Span<byte> destination, int value)
		{
			if (destination.Length < 4) return false;
			WriteInt32LittleEndian(destination, value);
			return true;
		}

		public static int ReadInt32BigEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 4) throw TooShort();
			int value = Unsafe.ReadUnaligned<int>(ref MemoryMarshal.GetReference(source));
			return BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadInt32BigEndian(ReadOnlySpan<byte> source, out int value)
		{
			if (source.Length < 4)
			{
				value = 0;
				return false;
			}
			value = ReadInt32BigEndian(source);
			return true;
		}

		public static void WriteInt32BigEndian(Span<byte> destination, int value)
		{
			if (destination.Length < 4) throw TooShort();
			if (BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteInt32BigEndian(Span<byte> destination, int value)
		{
			if (destination.Length < 4) return false;
			WriteInt32BigEndian(destination, value);
			return true;
		}

		public static uint ReadUInt32LittleEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 4) throw TooShort();
			uint value = Unsafe.ReadUnaligned<uint>(ref MemoryMarshal.GetReference(source));
			return !BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadUInt32LittleEndian(ReadOnlySpan<byte> source, out uint value)
		{
			if (source.Length < 4)
			{
				value = 0;
				return false;
			}
			value = ReadUInt32LittleEndian(source);
			return true;
		}

		public static void WriteUInt32LittleEndian(Span<byte> destination, uint value)
		{
			if (destination.Length < 4) throw TooShort();
			if (!BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteUInt32LittleEndian(Span<byte> destination, uint value)
		{
			if (destination.Length < 4) return false;
			WriteUInt32LittleEndian(destination, value);
			return true;
		}

		public static uint ReadUInt32BigEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 4) throw TooShort();
			uint value = Unsafe.ReadUnaligned<uint>(ref MemoryMarshal.GetReference(source));
			return BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadUInt32BigEndian(ReadOnlySpan<byte> source, out uint value)
		{
			if (source.Length < 4)
			{
				value = 0;
				return false;
			}
			value = ReadUInt32BigEndian(source);
			return true;
		}

		public static void WriteUInt32BigEndian(Span<byte> destination, uint value)
		{
			if (destination.Length < 4) throw TooShort();
			if (BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteUInt32BigEndian(Span<byte> destination, uint value)
		{
			if (destination.Length < 4) return false;
			WriteUInt32BigEndian(destination, value);
			return true;
		}

		public static long ReadInt64LittleEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 8) throw TooShort();
			long value = Unsafe.ReadUnaligned<long>(ref MemoryMarshal.GetReference(source));
			return !BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadInt64LittleEndian(ReadOnlySpan<byte> source, out long value)
		{
			if (source.Length < 8)
			{
				value = 0;
				return false;
			}
			value = ReadInt64LittleEndian(source);
			return true;
		}

		public static void WriteInt64LittleEndian(Span<byte> destination, long value)
		{
			if (destination.Length < 8) throw TooShort();
			if (!BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteInt64LittleEndian(Span<byte> destination, long value)
		{
			if (destination.Length < 8) return false;
			WriteInt64LittleEndian(destination, value);
			return true;
		}

		public static long ReadInt64BigEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 8) throw TooShort();
			long value = Unsafe.ReadUnaligned<long>(ref MemoryMarshal.GetReference(source));
			return BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadInt64BigEndian(ReadOnlySpan<byte> source, out long value)
		{
			if (source.Length < 8)
			{
				value = 0;
				return false;
			}
			value = ReadInt64BigEndian(source);
			return true;
		}

		public static void WriteInt64BigEndian(Span<byte> destination, long value)
		{
			if (destination.Length < 8) throw TooShort();
			if (BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteInt64BigEndian(Span<byte> destination, long value)
		{
			if (destination.Length < 8) return false;
			WriteInt64BigEndian(destination, value);
			return true;
		}

		public static ulong ReadUInt64LittleEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 8) throw TooShort();
			ulong value = Unsafe.ReadUnaligned<ulong>(ref MemoryMarshal.GetReference(source));
			return !BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadUInt64LittleEndian(ReadOnlySpan<byte> source, out ulong value)
		{
			if (source.Length < 8)
			{
				value = 0;
				return false;
			}
			value = ReadUInt64LittleEndian(source);
			return true;
		}

		public static void WriteUInt64LittleEndian(Span<byte> destination, ulong value)
		{
			if (destination.Length < 8) throw TooShort();
			if (!BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteUInt64LittleEndian(Span<byte> destination, ulong value)
		{
			if (destination.Length < 8) return false;
			WriteUInt64LittleEndian(destination, value);
			return true;
		}

		public static ulong ReadUInt64BigEndian(ReadOnlySpan<byte> source)
		{
			if (source.Length < 8) throw TooShort();
			ulong value = Unsafe.ReadUnaligned<ulong>(ref MemoryMarshal.GetReference(source));
			return BitConverter.IsLittleEndian ? ReverseEndianness(value) : value;
		}

		public static bool TryReadUInt64BigEndian(ReadOnlySpan<byte> source, out ulong value)
		{
			if (source.Length < 8)
			{
				value = 0;
				return false;
			}
			value = ReadUInt64BigEndian(source);
			return true;
		}

		public static void WriteUInt64BigEndian(Span<byte> destination, ulong value)
		{
			if (destination.Length < 8) throw TooShort();
			if (BitConverter.IsLittleEndian) value = ReverseEndianness(value);
			Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(destination), value);
		}

		public static bool TryWriteUInt64BigEndian(Span<byte> destination, ulong value)
		{
			if (destination.Length < 8) return false;
			WriteUInt64BigEndian(destination, value);
			return true;
		}

		public static float ReadSingleLittleEndian(ReadOnlySpan<byte> source) => BitConverter.Int32BitsToSingle(ReadInt32LittleEndian(source));

		public static void WriteSingleLittleEndian(Span<byte> destination, float value) => WriteInt32LittleEndian(destination, BitConverter.SingleToInt32Bits(value));

		public static float ReadSingleBigEndian(ReadOnlySpan<byte> source) => BitConverter.Int32BitsToSingle(ReadInt32BigEndian(source));

		public static void WriteSingleBigEndian(Span<byte> destination, float value) => WriteInt32BigEndian(destination, BitConverter.SingleToInt32Bits(value));

		public static double ReadDoubleLittleEndian(ReadOnlySpan<byte> source) => BitConverter.Int64BitsToDouble(ReadInt64LittleEndian(source));

		public static void WriteDoubleLittleEndian(Span<byte> destination, double value) => WriteInt64LittleEndian(destination, BitConverter.DoubleToInt64Bits(value));

		public static double ReadDoubleBigEndian(ReadOnlySpan<byte> source) => BitConverter.Int64BitsToDouble(ReadInt64BigEndian(source));

		public static void WriteDoubleBigEndian(Span<byte> destination, double value) => WriteInt64BigEndian(destination, BitConverter.DoubleToInt64Bits(value));
	}
}
