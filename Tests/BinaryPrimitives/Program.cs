using System;
using System.Buffers.Binary;

// BinaryPrimitives: numbers read from and written to bytes in a given byte order.
internal static class Program
{
	private static string Hex(ReadOnlySpan<byte> bytes)
	{
		var text = new char[bytes.Length * 2];
		for (int i = 0; i != bytes.Length; ++i)
		{
			text[i * 2] = "0123456789ABCDEF"[bytes[i] >> 4];
			text[i * 2 + 1] = "0123456789ABCDEF"[bytes[i] & 15];
		}
		return new string(text);
	}

	private static int Main()
	{
		byte[] data = { 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0xF9, 0xFA };

		Console.WriteLine("-- reading");
		Console.WriteLine("i16: " + BinaryPrimitives.ReadInt16BigEndian(data) + " " + BinaryPrimitives.ReadInt16LittleEndian(data) + " " + BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(8)) + " " + BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(8)));
		Console.WriteLine("u16: " + BinaryPrimitives.ReadUInt16BigEndian(data) + " " + BinaryPrimitives.ReadUInt16LittleEndian(data) + " " + BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(8)) + " " + BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(8)));
		Console.WriteLine("i32: " + BinaryPrimitives.ReadInt32BigEndian(data) + " " + BinaryPrimitives.ReadInt32LittleEndian(data) + " " + BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(6)) + " " + BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(6)));
		Console.WriteLine("u32: " + BinaryPrimitives.ReadUInt32BigEndian(data) + " " + BinaryPrimitives.ReadUInt32LittleEndian(data) + " " + BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(6)) + " " + BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(6)));
		Console.WriteLine("i64: " + BinaryPrimitives.ReadInt64BigEndian(data) + " " + BinaryPrimitives.ReadInt64LittleEndian(data) + " " + BinaryPrimitives.ReadInt64BigEndian(data.AsSpan(2)) + " " + BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(2)));
		Console.WriteLine("u64: " + BinaryPrimitives.ReadUInt64BigEndian(data) + " " + BinaryPrimitives.ReadUInt64LittleEndian(data) + " " + BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(2)) + " " + BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(2)));

		// a number that starts at an odd address
		Console.WriteLine("unaligned: " + BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(1)) + " " + BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(1)));

		Console.WriteLine("-- trying");
		Console.WriteLine(BinaryPrimitives.TryReadInt16BigEndian(data.AsSpan(9), out short s) + " " + s + ", " + BinaryPrimitives.TryReadInt16BigEndian(data.AsSpan(8), out s) + " " + s);
		Console.WriteLine(BinaryPrimitives.TryReadUInt32LittleEndian(data.AsSpan(7), out uint u) + " " + u + ", " + BinaryPrimitives.TryReadUInt32LittleEndian(data.AsSpan(6), out u) + " " + u);
		Console.WriteLine(BinaryPrimitives.TryReadInt64BigEndian(data.AsSpan(3), out long l) + " " + l + ", " + BinaryPrimitives.TryReadInt64BigEndian(data.AsSpan(2), out l) + " " + l);

		try
		{
			BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(7));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}

		Console.WriteLine("-- writing");
		var buffer = new byte[8];
		BinaryPrimitives.WriteInt16BigEndian(buffer, -2);
		BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(2), 0xABCD);
		BinaryPrimitives.WriteInt32BigEndian(buffer.AsSpan(4), 0x01020304);
		Console.WriteLine(Hex(buffer));
		BinaryPrimitives.WriteInt64LittleEndian(buffer, 0x0102030405060708);
		Console.WriteLine(Hex(buffer));
		BinaryPrimitives.WriteUInt64BigEndian(buffer, 0xF1F2F3F4F5F6F7F8);
		Console.WriteLine(Hex(buffer));
		BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(1), 0xDEADBEEF);
		BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(5), 0x1234);
		BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(6), 0x5678);
		Console.WriteLine(Hex(buffer));
		Console.WriteLine(BinaryPrimitives.TryWriteInt32BigEndian(buffer.AsSpan(5), 1) + " " + BinaryPrimitives.TryWriteInt32BigEndian(buffer.AsSpan(4), 1) + " " + BinaryPrimitives.TryWriteUInt64LittleEndian(buffer.AsSpan(1), 1) + " " + Hex(buffer));

		try
		{
			BinaryPrimitives.WriteInt64BigEndian(buffer.AsSpan(1), 1);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("ArgumentOutOfRangeException");
		}

		Console.WriteLine("-- floating point");
		BinaryPrimitives.WriteSingleBigEndian(buffer, 1.5f);
		Console.WriteLine(Hex(buffer.AsSpan(0, 4)) + " " + BinaryPrimitives.ReadSingleBigEndian(buffer) + " " + (BinaryPrimitives.ReadSingleLittleEndian(buffer) == 1.5f));
		BinaryPrimitives.WriteDoubleLittleEndian(buffer, -2.25);
		Console.WriteLine(Hex(buffer) + " " + BinaryPrimitives.ReadDoubleLittleEndian(buffer) + " " + (BinaryPrimitives.ReadDoubleBigEndian(buffer) == -2.25));

		Console.WriteLine("-- reversing");
		Console.WriteLine(BinaryPrimitives.ReverseEndianness((short)0x0102).ToString("X4") + " " + BinaryPrimitives.ReverseEndianness((ushort)0xFF01).ToString("X4")
			+ " " + BinaryPrimitives.ReverseEndianness(0x01020304).ToString("X8") + " " + BinaryPrimitives.ReverseEndianness(0xF1020304u).ToString("X8")
			+ " " + BinaryPrimitives.ReverseEndianness(0x0102030405060708L).ToString("X16") + " " + BinaryPrimitives.ReverseEndianness(0xF102030405060708UL).ToString("X16")
			+ " " + BinaryPrimitives.ReverseEndianness((byte)0x12).ToString("X2") + " " + BinaryPrimitives.ReverseEndianness((sbyte)-2));
		return 0;
	}
}
