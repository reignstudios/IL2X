using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Text;

// Values at addresses that are not a multiple of their size: Unsafe.ReadUnaligned and WriteUnaligned, the
// methods that are built on them (Marshal.ReadInt32, MemoryMarshal.Read, ...) and the structures of
// Marshal.StructureToPtr and PtrToStructure, both those that are copied as they are and those that are
// converted field by field, and the vector types, whose Load, Store, Create and CopyTo take any address.
// ExpectedOutput.txt is what .NET prints.
internal static unsafe class Program
{
	private struct Vector3
	{
		public float X, Y, Z;
		public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }
		public override string ToString() => "<" + X.ToString() + " " + Y.ToString() + " " + Z.ToString() + ">";
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct Record
	{
		public byte Tag;
		public double Value;
		public short Small;
		public long Large;
		public float Ratio;
		public override string ToString() => Tag.ToString() + " " + Value.ToString() + " " + Small.ToString() + " " + Large.ToString() + " " + Ratio.ToString();
	}

	// a structure the program only ever has as an object through Marshal.PtrToStructure(IntPtr, Type)
	[StructLayout(LayoutKind.Sequential)]
	private struct Whole : IComparable<Whole>
	{
		public int Number;
		public int Other;
		public int CompareTo(Whole other) => Number.CompareTo(other.Number);
		public override string ToString() => "whole " + Number.ToString() + " " + Other.ToString();
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct Packed
	{
		public byte Tag;
		public int Number;
		public double Value;
		public override string ToString() => Tag.ToString() + " " + Number.ToString() + " " + Value.ToString();
	}

	// native memory: numbers as they are, a 4 byte flag, a 1 byte flag, six UTF-16 characters, a double and a float
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct Converted
	{
		public int Number;
		public bool Flag;
		[MarshalAs(UnmanagedType.U1)] public bool ByteFlag;
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 6)] public string Tag;
		public double Value;
		public float Part;
	}

	// native memory: the text is memory of its own, the structure has its address
	[StructLayout(LayoutKind.Sequential)]
	private struct Named
	{
		public double Weight;
		[MarshalAs(UnmanagedType.LPStr)] public string Name;
		public long Id;
	}

	[StructLayout(LayoutKind.Sequential)]
	private class Header
	{
		public int Size;
		public bool Valid;
		public double Scale;
	}

	private const int MemorySize = 160;
	private static byte* s_memory;

	private static int Main()
	{
		s_memory = (byte*)Marshal.AllocHGlobal(MemorySize);
		Console.WriteLine("aligned memory: " + (((nuint)s_memory & 7) == 0));

		Pointers();
		References();
		MarshalNumbers();
		Spans();
		Structures();
		ConvertedStructures();
		Vectors();

		Marshal.FreeHGlobal((IntPtr)s_memory);
		return 0;
	}

	private static void Fill()
	{
		for (int i = 0; i != MemorySize; ++i) s_memory[i] = 0xEE;
	}

	private static string Hex(byte* memory, int count)
	{
		var text = new StringBuilder();
		for (int i = 0; i != count; ++i)
		{
			if (i != 0 && i % 4 == 0) text.Append(' ');
			text.Append(memory[i].ToString("X2"));
		}
		return text.ToString();
	}

	// ---- Unsafe.ReadUnaligned / WriteUnaligned with addresses ----
	private static void Pointers()
	{
		Console.WriteLine("== pointers");
		for (int offset = 1; offset != 8; ++offset)
		{
			Fill();
			byte* at = s_memory + offset;
			var text = new StringBuilder("+" + offset.ToString() + ":");

			Unsafe.WriteUnaligned(at, (short)(-12345 - offset));
			text.Append(' ').Append(Unsafe.ReadUnaligned<short>(at));
			Unsafe.WriteUnaligned(at, (char)('a' + offset));
			text.Append(' ').Append(Unsafe.ReadUnaligned<char>(at));
			Unsafe.WriteUnaligned(at, 0x10203040 + offset);
			text.Append(' ').Append(Unsafe.ReadUnaligned<int>(at).ToString("X"));
			Unsafe.WriteUnaligned(at, 0xF0E0D0C0u + (uint)offset);
			text.Append(' ').Append(Unsafe.ReadUnaligned<uint>(at).ToString("X"));
			Unsafe.WriteUnaligned(at, 0x0102030405060708L * offset);
			text.Append(' ').Append(Unsafe.ReadUnaligned<long>(at).ToString("X"));
			Unsafe.WriteUnaligned(at, 1.5f * offset);
			text.Append(' ').Append(Unsafe.ReadUnaligned<float>(at));
			Unsafe.WriteUnaligned(at, -0.125 * offset);
			text.Append(' ').Append(Unsafe.ReadUnaligned<double>(at));
			Unsafe.WriteUnaligned(at, (nint)(1000 * offset));
			text.Append(' ').Append(Unsafe.ReadUnaligned<nint>(at));
			Unsafe.WriteUnaligned(at, 1234567.890123m * offset);
			text.Append(' ').Append(Unsafe.ReadUnaligned<decimal>(at));
			Unsafe.WriteUnaligned(at, new Guid(offset, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11));
			text.Append(' ').Append(Unsafe.ReadUnaligned<Guid>(at));
			Console.WriteLine(text.ToString());
		}

		// what is next to the value stays as it is, and the bytes are those of the value
		Fill();
		Unsafe.WriteUnaligned(s_memory + 3, 0x11223344);
		Console.WriteLine(Hex(s_memory, 12));
		Fill();
		Unsafe.WriteUnaligned(s_memory + 5, 1.0f);
		Console.WriteLine(Hex(s_memory, 12));
		Fill();
		Unsafe.WriteUnaligned(s_memory + 1, 2.0);
		Console.WriteLine(Hex(s_memory, 12));

		// structures
		Fill();
		Unsafe.WriteUnaligned(s_memory + 13, new Vector3(7, 8, 9));
		Console.WriteLine(Unsafe.ReadUnaligned<Vector3>(s_memory + 13) + " " + Hex(s_memory + 12, 16));
		Unsafe.WriteUnaligned(s_memory + 33, new Record { Tag = 200, Value = 6.25, Small = -3, Large = long.MinValue + 5, Ratio = 0.75f });
		Console.WriteLine(Unsafe.ReadUnaligned<Record>(s_memory + 33));
		Unsafe.WriteUnaligned(s_memory + 2, new Packed { Tag = 9, Number = -77, Value = 1e100 });
		Console.WriteLine(Unsafe.ReadUnaligned<Packed>(s_memory + 2) + " " + sizeof(Packed));

		// a reference is a value like any other
		string word = "reference";
		Unsafe.WriteUnaligned(s_memory + 7, word);
		Console.WriteLine(Unsafe.ReadUnaligned<string>(s_memory + 7) + " " + ReferenceEquals(Unsafe.ReadUnaligned<string>(s_memory + 7), word));
		Unsafe.WriteUnaligned<string?>(s_memory + 7, null);

		// values that were read are values of their own
		Unsafe.WriteUnaligned(s_memory + 1, 41);
		int first = Unsafe.ReadUnaligned<int>(s_memory + 1);
		Unsafe.WriteUnaligned(s_memory + 1, first + 1);
		Console.WriteLine(first + " " + Unsafe.ReadUnaligned<int>(s_memory + 1));

		Unsafe.InitBlockUnaligned(s_memory + 3, 0xAB, 6);
		Unsafe.CopyBlockUnaligned(s_memory + 21, s_memory + 1, 9);
		Console.WriteLine(Hex(s_memory + 20, 12));
	}

	// ---- Unsafe.ReadUnaligned / WriteUnaligned with references into an array ----
	private static void References()
	{
		Console.WriteLine("== references");
		var bytes = new byte[40];
		for (int offset = 1; offset < 6; offset += 2)
		{
			Array.Fill(bytes, (byte)0xEE);
			Unsafe.WriteUnaligned(ref bytes[offset], 0x0A0B0C0D);
			Unsafe.WriteUnaligned(ref bytes[offset + 4], 2.5);
			Unsafe.WriteUnaligned(ref bytes[offset + 12], new Vector3(offset, -offset, 0.5f));
			Unsafe.WriteUnaligned(ref bytes[offset + 24], (short)-2);
			Console.WriteLine("+" + offset + ": " + Unsafe.ReadUnaligned<int>(ref bytes[offset]).ToString("X") + " " + Unsafe.ReadUnaligned<double>(ref bytes[offset + 4])
				+ " " + Unsafe.ReadUnaligned<Vector3>(ref bytes[offset + 12]) + " " + Unsafe.ReadUnaligned<short>(ref bytes[offset + 24])
				+ " " + bytes[offset - 1].ToString("X2") + bytes[offset].ToString("X2") + bytes[offset + 3].ToString("X2") + bytes[offset + 26].ToString("X2"));
		}

		ReadOnlySpan<byte> constant = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
		Console.WriteLine(Unsafe.ReadUnaligned<int>(in constant[1]).ToString("X") + " " + Unsafe.ReadUnaligned<long>(in constant[3]).ToString("X") + " " + Unsafe.ReadUnaligned<ushort>(in constant[9]).ToString("X"));
	}

	// ---- Marshal.Read... / Write... ----
	private static void MarshalNumbers()
	{
		Console.WriteLine("== Marshal");
		IntPtr memory = (IntPtr)s_memory;
		for (int offset = 1; offset < 8; offset += 2)
		{
			Fill();
			Marshal.WriteInt16(memory, offset, (short)(-300 * offset));
			Marshal.WriteInt32(memory, offset + 2, 100000 * offset);
			Marshal.WriteInt64(memory, offset + 6, -5000000000L * offset);
			Marshal.WriteIntPtr(memory, offset + 14, (IntPtr)(7 * offset));
			Marshal.WriteInt32(memory + offset + 30, -offset);
			Console.WriteLine("+" + offset + ": " + Marshal.ReadInt16(memory, offset) + " " + Marshal.ReadInt32(memory, offset + 2) + " " + Marshal.ReadInt64(memory, offset + 6)
				+ " " + Marshal.ReadIntPtr(memory, offset + 14) + " " + Marshal.ReadInt32(memory + offset + 30) + " " + Marshal.ReadByte(memory, offset - 1).ToString("X2"));
		}

		Fill();
		Marshal.WriteInt32(memory, 1, 0x55667788);
		Console.WriteLine(Hex(s_memory, 8) + " " + Marshal.ReadInt16(memory, 3).ToString("X"));
	}

	// ---- what reads values from spans of bytes ----
	private static void Spans()
	{
		Console.WriteLine("== spans");
		var bytes = new byte[64];
		var span = bytes.AsSpan();
		for (int offset = 1; offset != 4; ++offset)
		{
			span.Fill(0xEE);
			int number = 0x01020304 * offset;
			double real = 0.1 * offset;
			var vector = new Vector3(offset, 2 * offset, 3 * offset);
			MemoryMarshal.Write(span.Slice(offset), in number);
			MemoryMarshal.Write(span.Slice(offset + 4), in real);
			bool written = MemoryMarshal.TryWrite(span.Slice(offset + 12), in vector);
			bool tooSmall = MemoryMarshal.TryWrite(span.Slice(60), in real);
			bool read = MemoryMarshal.TryRead(span.Slice(offset + 4), out double realRead);
			Console.WriteLine("+" + offset + ": " + MemoryMarshal.Read<int>(span.Slice(offset)).ToString("X") + " " + realRead + " " + read
				+ " " + MemoryMarshal.Read<Vector3>(span.Slice(offset + 12)) + " " + written + " " + tooSmall);

			BitConverter.TryWriteBytes(span.Slice(offset + 30), -number);
			BitConverter.TryWriteBytes(span.Slice(offset + 34), 0x0102030405060708);
			BitConverter.TryWriteBytes(span.Slice(offset + 42), real * 3);
			BitConverter.TryWriteBytes(span.Slice(offset + 50), (ushort)0xABCD);
			Console.WriteLine("    " + BitConverter.ToInt32(span.Slice(offset + 30)) + " " + BitConverter.ToInt64(span.Slice(offset + 34)).ToString("X")
				+ " " + BitConverter.ToDouble(span.Slice(offset + 42)) + " " + BitConverter.ToUInt16(span.Slice(offset + 50)).ToString("X")
				+ " " + BitConverter.ToInt32(bytes, offset + 30) + " " + BitConverter.ToDouble(bytes, offset + 42) + " " + BitConverter.ToSingle(bytes, offset + 12)
				+ " " + MemoryMarshal.Read<long>(span.Slice(offset + 34)).ToString("X") + " " + bytes[offset + 34].ToString("X2") + bytes[offset + 50].ToString("X2"));
		}

		// a span of values over bytes that start at an odd address
		fixed (byte* pinned = bytes)
		{
			span.Clear();
			var floats = new Span<float>(pinned + 1, 4);
			for (int i = 0; i != floats.Length; ++i) Unsafe.WriteUnaligned(pinned + 1 + 4 * i, 0.5f + i);
			var copy = new float[4];
			MemoryMarshal.AsBytes(floats).CopyTo(MemoryMarshal.AsBytes(copy.AsSpan()));
			Console.WriteLine(copy[0] + " " + copy[1] + " " + copy[2] + " " + copy[3]);
		}
	}

	// ---- Marshal.StructureToPtr / PtrToStructure: structures that are the same in native memory ----
	private static void Structures()
	{
		Console.WriteLine("== structures");
		for (int offset = 1; offset != 8; ++offset)
		{
			Fill();
			IntPtr at = (IntPtr)(s_memory + offset);
			Marshal.StructureToPtr(new Vector3(offset, 0.25f * offset, -offset), at, false);
			Vector3 vector = Marshal.PtrToStructure<Vector3>(at);
			object boxed = Marshal.PtrToStructure(at, typeof(Vector3))!;

			IntPtr second = (IntPtr)(s_memory + 40 + offset);
			Marshal.StructureToPtr((object)new Record { Tag = (byte)offset, Value = 1.0 / offset, Small = (short)-offset, Large = 1L << (8 * offset), Ratio = offset }, second, true);
			Console.WriteLine("+" + offset + ": " + vector + " " + boxed + " " + Marshal.PtrToStructure<Record>(second) + " | " + (Record)Marshal.PtrToStructure(second, typeof(Record))!
				+ " " + s_memory[offset - 1].ToString("X2") + s_memory[offset + 12].ToString("X2"));
		}

		// the type as an object: the structure comes back as an object of that type
		for (int offset = 0; offset != 2; ++offset)
		{
			IntPtr at = (IntPtr)(s_memory + 80 + offset);
			Marshal.StructureToPtr(new Vector3(1, 2, 3), at, false);
			object vector = Marshal.PtrToStructure(at, typeof(Vector3))!;
			Console.WriteLine(vector.ToString() + " " + (vector.GetType() == typeof(Vector3)) + " " + (vector is Vector3) + " " + vector.Equals(new Vector3(1, 2, 3)) + " " + vector.Equals(new Vector3(1, 2, 4))
				+ " " + (vector.GetHashCode() == new Vector3(1, 2, 3).GetHashCode()) + " " + ((Vector3)vector).Z + " " + ReferenceEquals(vector, Marshal.PtrToStructure(at, typeof(Vector3))));

			Marshal.StructureToPtr(new Whole { Number = 77 + offset, Other = -5 }, at, false);
			object whole = Marshal.PtrToStructure(at, typeof(Whole))!;
			IComparable<Whole> comparable = (IComparable<Whole>)whole;
			Console.WriteLine(whole + " " + whole.GetType().Name + " " + comparable.CompareTo(new Whole { Number = 78 }) + " " + whole.Equals(whole));

			Marshal.WriteInt64(at, 0x0102030405060708);
			object number = Marshal.PtrToStructure(at, typeof(int))!;
			object real = Marshal.PtrToStructure(at, typeof(double))!;
			Console.WriteLine(number + " " + number.GetType().Name + " " + ((int)number).ToString("X") + " " + real + " " + ((long)Marshal.PtrToStructure(at, typeof(long))!).ToString("X"));
		}
		Console.WriteLine((Marshal.PtrToStructure(IntPtr.Zero, typeof(Vector3)) == null) + " " + (Marshal.PtrToStructure(IntPtr.Zero, typeof(int)) == null));

		Fill();
		Marshal.StructureToPtr(new Vector3(7, 8, 9), (IntPtr)(s_memory + 13), true);
		Console.WriteLine(Marshal.PtrToStructure<Vector3>((IntPtr)(s_memory + 13)) + " " + Hex(s_memory + 12, 16));

		Marshal.StructureToPtr(new Packed { Tag = 1, Number = 0x01020304, Value = -2 }, (IntPtr)(s_memory + 3), false);
		Console.WriteLine(Marshal.PtrToStructure<Packed>((IntPtr)(s_memory + 3)) + " " + Hex(s_memory + 3, 13) + " " + Marshal.SizeOf<Packed>());

		Marshal.StructureToPtr(1234567, (IntPtr)(s_memory + 1), false);
		Marshal.StructureToPtr(-0.5, (IntPtr)(s_memory + 5), false);
		Console.WriteLine(Marshal.PtrToStructure<int>((IntPtr)(s_memory + 1)) + " " + Marshal.PtrToStructure<double>((IntPtr)(s_memory + 5)) + " " + Marshal.ReadInt32((IntPtr)s_memory, 1));
	}

	// ---- Marshal.StructureToPtr / PtrToStructure: structures with another form in native memory ----
	private static void ConvertedStructures()
	{
		Console.WriteLine("== converted structures");
		Console.WriteLine(Marshal.SizeOf<Converted>() + " " + Marshal.SizeOf<Record>() + " " + Marshal.SizeOf<Vector3>());

		for (int offset = 1; offset < 8; offset += 2)
		{
			Fill();
			IntPtr at = (IntPtr)(s_memory + offset);
			var value = new Converted { Number = 0x01020304 * offset, Flag = true, ByteFlag = offset != 3, Tag = "tag" + offset, Value = 0.5 * offset, Part = 2.5f - offset };
			Marshal.StructureToPtr(value, at, false);
			Converted read = Marshal.PtrToStructure<Converted>(at);
			var boxed = (Converted)Marshal.PtrToStructure(at, typeof(Converted))!;
			Console.WriteLine("+" + offset + ": " + read.Number.ToString("X") + " " + read.Flag + " " + read.ByteFlag + " " + read.Tag + " " + read.Value + " " + read.Part
				+ " | " + boxed.Number.ToString("X") + " " + boxed.Tag + " " + boxed.Value + " " + boxed.Part);
			Console.WriteLine("    " + Hex(s_memory + offset - 1, 10) + " .. " + s_memory[offset + Marshal.SizeOf<Converted>()].ToString("X2"));

			// native code changes the memory
			Marshal.WriteInt32(at, 0, 77 + offset);
			Marshal.WriteInt32(at, 4, 0);
			Marshal.WriteInt16(at, 12, (short)'X');
			Unsafe.WriteUnaligned((byte*)at + 24, 1e10);
			read = Marshal.PtrToStructure<Converted>(at);
			Console.WriteLine("    " + read.Number + " " + read.Flag + " " + read.ByteFlag + " " + read.Tag + " " + read.Value);
			Marshal.DestroyStructure<Converted>(at);
		}

		// text that is memory of its own
		for (int offset = 1; offset != 4; ++offset)
		{
			Fill();
			IntPtr at = (IntPtr)(s_memory + 50 + offset);
			Marshal.StructureToPtr(new Named { Weight = 2.5 * offset, Name = "name " + offset, Id = -1000000000000L * offset }, at, false);
			Named named = Marshal.PtrToStructure<Named>(at);
			Console.WriteLine("+" + offset + ": " + named.Weight + " " + named.Name + " " + named.Id + " " + Unsafe.ReadUnaligned<double>((byte*)at) + " " + s_memory[49 + offset].ToString("X2"));
			Marshal.DestroyStructure<Named>(at);
		}

		// a class with a layout
		Fill();
		var header = new Header { Size = 12, Valid = true, Scale = 0.75 };
		IntPtr headerAt = (IntPtr)(s_memory + 101);
		Marshal.StructureToPtr(header, headerAt, false);
		Marshal.WriteInt32(headerAt, 0, 99);
		Header copy = Marshal.PtrToStructure<Header>(headerAt)!;
		object asObject = Marshal.PtrToStructure(headerAt, typeof(Header))!;
		Console.WriteLine(copy.Size + " " + copy.Valid + " " + copy.Scale + " " + ReferenceEquals(copy, header) + " " + ((Header)asObject).Scale + " " + Hex(s_memory + 100, 9));
		Marshal.DestroyStructure<Header>(headerAt);
	}

	// ---- vectors: Load, LoadUnsafe, Store, StoreUnsafe, Create and CopyTo at addresses that are not a multiple of 8 ----
	private static void Vectors()
	{
		Console.WriteLine("== vectors");
		var bytes = new byte[80];
		for (int i = 0; i != bytes.Length; ++i) bytes[i] = (byte)(i + 1);
		var shorts = new short[44];
		for (int i = 0; i != shorts.Length; ++i) shorts[i] = (short)(100 + i);

		Console.WriteLine(Vector128.Create(bytes, 1) + " " + Vector128.Create(shorts, 3));
		Console.WriteLine(Vector128.LoadUnsafe(ref bytes[3]) + " " + Vector128.LoadUnsafe(ref shorts[0], 1));
		Console.WriteLine(Vector128.Create((ReadOnlySpan<byte>)bytes.AsSpan(5, 20)) + " " + Vector256.LoadUnsafe(ref shorts[1]));
		Console.WriteLine(Vector256.Create(bytes, 5));
		Console.WriteLine(Vector512.Create(bytes, 7));
		// Vector<T> has the width of the build, so only what does not depend on it is printed
		Console.WriteLine(new Vector<short>(shorts, 3)[1] + " " + new Vector<byte>(bytes.AsSpan(5))[0] + " " + Vector.LoadUnsafe(ref shorts[0], 5)[2]);
		fixed (byte* pinned = bytes)
		{
			Console.WriteLine(Vector128.Load(pinned + 7) + " " + Vector256.Load(pinned + 2).GetUpper() + " " + Vector512.Load(pinned + 13).GetUpper().GetUpper()
				+ " " + Vector.Load(pinned + 3)[1]);
			Vector128.Create((byte)200).Store(pinned + 9);
			Vector256.Create((byte)150).Store(pinned + 27);
		}
		Console.WriteLine(string.Join(" ", bytes));

		Vector128.Create((short)-1).StoreUnsafe(ref shorts[1]);
		Vector512.Create((short)-3).StoreUnsafe(ref shorts[0], 11);
		Vector128.Create((short)7).CopyTo(shorts, 13);
		Vector256.Create((short)9).CopyTo(shorts.AsSpan(23));
		Console.WriteLine(string.Join(" ", shorts));

		var wide = new short[Vector<short>.Count + 3];
		new Vector<short>(-2).CopyTo(wide, 1);
		Vector.StoreUnsafe(new Vector<short>(-4), ref wide[0], 2);
		Console.WriteLine(wide[0] + " " + wide[1] + " " + wide[2] + " " + wide[wide.Length - 2] + " " + wide[wide.Length - 1]);
	}
}
