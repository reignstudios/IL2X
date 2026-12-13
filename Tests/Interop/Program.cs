#define DEBUG
#define TRACE

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Memory and interop helpers: Unsafe, Buffer, NativeMemory, MemoryMarshal, the span extensions, Marshal,
// GCHandle, WeakReference, HashCode, Random and a few small types.
//
// ExpectedOutput.txt is the output of this very program on .NET, so everything printed here is the same
// on .NET and IL2X: no addresses, no hash codes and nothing that depends on the system. The numbers of the
// seeded Random are the ones .NET produces.
internal static unsafe class Program
{
	private static int Main(string[] args)
	{
		UnsafeMembers();
		Buffers();
		NativeMemoryBlocks();
		MemoryMarshalMembers();
		SpanMembers();
		SpanSearch();
		SpanSorting();
		MarshalMemory();
		MarshalStrings();
		MarshalStructures();
		Handles();
		WeakReferences();
		HashCodes();
		SmallTypes();
		RuntimeInfo();
		RandomSeeded();
		RandomDerived();
		RandomUnseeded();
		Diagnostics(args);
		return 0;
	}

	// ---- helpers ----

	/// <summary>The byte order of the target, for the few places where the bytes of a number show.</summary>
	private static readonly bool IsLittleEndian = FirstByteOfOne() == 1;

	private static byte FirstByteOfOne()
	{
		int one = 1;
		return *(byte*)&one;
	}

	private static void Section(string name)
	{
		Console.WriteLine();
		Console.WriteLine("== " + name);
	}

	/// <summary>Runs the action and names the exception it throws.</summary>
	private static string Thrown(Action action)
	{
		try
		{
			action();
			return "nothing";
		}
		catch (ArgumentNullException) { return "ArgumentNullException"; }
		catch (ArgumentOutOfRangeException) { return "ArgumentOutOfRangeException"; }
		catch (ArgumentException) { return "ArgumentException"; }
		catch (InvalidCastException) { return "InvalidCastException"; }
		catch (NullReferenceException) { return "NullReferenceException"; }
		catch (IndexOutOfRangeException) { return "IndexOutOfRangeException"; }
		catch (OverflowException) { return "OverflowException"; }
		catch (ObjectDisposedException) { return "ObjectDisposedException"; }
		catch (InvalidOperationException) { return "InvalidOperationException"; }
		catch (NotSupportedException) { return "NotSupportedException"; }
		catch (OutOfMemoryException) { return "OutOfMemoryException"; }
		catch (Exception) { return "Exception"; }
	}

	private static string Join(ReadOnlySpan<int> values)
	{
		string text = "";
		for (int i = 0; i != values.Length; ++i) text += (i == 0 ? "" : " ") + values[i].ToString();
		return "[" + text + "]";
	}

	private static string Join(ReadOnlySpan<byte> values)
	{
		string text = "";
		for (int i = 0; i != values.Length; ++i) text += (i == 0 ? "" : " ") + values[i].ToString();
		return "[" + text + "]";
	}

	private static string Join(ReadOnlySpan<long> values)
	{
		string text = "";
		for (int i = 0; i != values.Length; ++i) text += (i == 0 ? "" : " ") + values[i].ToString();
		return "[" + text + "]";
	}

	private static string Join(string?[] values)
	{
		string text = "";
		for (int i = 0; i != values.Length; ++i) text += (i == 0 ? "" : " ") + (values[i] ?? "null");
		return "[" + text + "]";
	}

	private static uint Hash(uint hash, uint value) => (hash ^ value) * 16777619u;

	private static uint Hash(uint hash, ulong value) => Hash(Hash(hash, (uint)value), (uint)(value >> 32));

	private struct Vector3
	{
		public float X, Y, Z;
		public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }
		public override string ToString() => "<" + X.ToString() + " " + Y.ToString() + " " + Z.ToString() + ">";
	}

	private struct Mixed
	{
		public byte Tag;
		public double Value;
		public short Small;
		public long Large;
	}

	private struct Point : IEquatable<Point>, IComparable<Point>
	{
		public int X, Y;
		public Point(int x, int y) { X = x; Y = y; }
		public bool Equals(Point other) => X == other.X && Y == other.Y;
		public int CompareTo(Point other) => X != other.X ? (X < other.X ? -1 : 1) : (Y < other.Y ? -1 : (Y > other.Y ? 1 : 0));
		public override bool Equals(object? obj) => obj is Point other && Equals(other);
		public override int GetHashCode() => X * 31 + Y;
		public override string ToString() => "(" + X.ToString() + "," + Y.ToString() + ")";
	}

	// ---- Unsafe ----

	private static void UnsafeMembers()
	{
		Section("Unsafe");
		int[] numbers = { 10, 20, 30, 40, 50, 60 };

		// element offsets of every kind
		ref int first = ref numbers[0];
		Console.WriteLine(Unsafe.Add(ref first, 2));
		Console.WriteLine(Unsafe.Add(ref first, (nint)3));
		Console.WriteLine(Unsafe.Add(ref first, (nuint)4));
		ref int last = ref numbers[5];
		Console.WriteLine(Unsafe.Subtract(ref last, 1));
		Console.WriteLine(Unsafe.Subtract(ref last, (nint)2));
		Console.WriteLine(Unsafe.Subtract(ref last, (nuint)3));

		fixed (int* pointer = numbers)
		{
			Console.WriteLine(*(int*)Unsafe.Add<int>(pointer, 5));
			Console.WriteLine(*(int*)Unsafe.Subtract<int>(pointer + 5, 4));
			Console.WriteLine(Unsafe.AsRef<int>(pointer + 2));
			Console.WriteLine(Unsafe.AsPointer(ref numbers[3]) == pointer + 3);
		}

		// byte offsets
		Console.WriteLine(Unsafe.AddByteOffset(ref first, (nint)8));
		Console.WriteLine(Unsafe.AddByteOffset(ref first, (nuint)12));
		Console.WriteLine(Unsafe.SubtractByteOffset(ref last, (nint)4));
		Console.WriteLine(Unsafe.SubtractByteOffset(ref last, (nuint)16));
		Console.WriteLine((long)Unsafe.ByteOffset(ref first, ref last));
		Console.WriteLine((long)Unsafe.ByteOffset(ref last, ref first));
		Console.WriteLine(Unsafe.IsAddressGreaterThan(ref last, ref first));
		Console.WriteLine(Unsafe.IsAddressGreaterThan(ref first, ref last));
		Console.WriteLine(Unsafe.IsAddressGreaterThan(ref first, ref first));
		Console.WriteLine(Unsafe.IsAddressLessThan(ref first, ref last));
		Console.WriteLine(Unsafe.IsAddressLessThan(ref last, ref first));
		Console.WriteLine(Unsafe.AreSame(ref first, ref Unsafe.Subtract(ref last, 5)));

		// references of another type
		object text = "interop";
		Console.WriteLine(Unsafe.As<string>(text).Length);
		Console.WriteLine(Unsafe.As<string>(null) == null);
		Console.WriteLine(Unsafe.As<int, uint>(ref numbers[1]));
		Console.WriteLine(Unsafe.SizeOf<Mixed>());
		Console.WriteLine(Unsafe.SizeOf<Vector3>());

		// the value inside a box
		object boxed = 42;
		ref int inside = ref Unsafe.Unbox<int>(boxed);
		Console.WriteLine(inside);
		inside = 43;
		Console.WriteLine((int)boxed);

		Mixed mixed = default;
		mixed.Tag = 7;
		mixed.Value = 2.5;
		mixed.Small = -3;
		mixed.Large = 1234567890123L;
		object boxedMixed = mixed;
		ref Mixed insideMixed = ref Unsafe.Unbox<Mixed>(boxedMixed);
		Console.WriteLine(insideMixed.Tag + " " + insideMixed.Value + " " + insideMixed.Small + " " + insideMixed.Large);
		insideMixed.Large = -1;
		insideMixed.Tag = 9;
		Console.WriteLine(((Mixed)boxedMixed).Large + " " + ((Mixed)boxedMixed).Tag + " " + mixed.Large);

		object boxedDouble = 1.5;
		Console.WriteLine(Unsafe.Unbox<double>(boxedDouble));
		Console.WriteLine(Thrown(() => Unsafe.Unbox<int>(boxedDouble)));
		Console.WriteLine(Thrown(() => Unsafe.Unbox<int>(null!)));
		Console.WriteLine(Thrown(() => Unsafe.Unbox<int>("text")));

		// copies of single values
		Vector3 vector = new Vector3(1, 2, 3);
		Vector3 copy = default;
		Unsafe.Copy(&copy, ref vector);
		Console.WriteLine(copy);
		vector.Y = 20;
		Unsafe.Copy(ref copy, &vector);
		Console.WriteLine(copy);
		Console.WriteLine(Unsafe.AsRef(in copy).Z);

		// blocks of bytes
		byte[] source = new byte[16];
		byte[] destination = new byte[16];
		for (int i = 0; i != source.Length; ++i) source[i] = (byte)(i + 1);

		fixed (byte* from = source, to = destination)
		{
			Unsafe.CopyBlock(to, from, 8);
			Console.WriteLine(Join(destination));
			Unsafe.CopyBlockUnaligned(to + 9, from + 1, 5);
			Console.WriteLine(Join(destination));
			Unsafe.InitBlock(to, 0xAA, 3);
			Unsafe.InitBlockUnaligned(to + 13, 0x55, 3);
			Console.WriteLine(Join(destination));
			Unsafe.CopyBlock(to, from, 0);
			Unsafe.InitBlock(to, 1, 0);
		}

		Unsafe.CopyBlock(ref destination[0], ref source[8], 8);
		Console.WriteLine(Join(destination));
		Unsafe.CopyBlockUnaligned(ref destination[1], ref source[0], 3);
		Console.WriteLine(Join(destination));
		Unsafe.InitBlock(ref destination[4], 0, 4);
		Unsafe.InitBlockUnaligned(ref destination[12], 255, 2);
		Console.WriteLine(Join(destination));

		// values at addresses that are not aligned
		Unsafe.WriteUnaligned(ref destination[1], 0x1122334455667788L);
		Console.WriteLine(Unsafe.ReadUnaligned<long>(ref destination[1]) == 0x1122334455667788L);
		Console.WriteLine(Unsafe.ReadUnaligned<int>(ref destination[3]) == 0x33445566);
		fixed (byte* to = destination)
		{
			Unsafe.WriteUnaligned(to + 3, 2.5);
			Console.WriteLine(Unsafe.ReadUnaligned<double>(to + 3));
			Unsafe.Write(to + 8, (short)-2);
			Console.WriteLine(Unsafe.Read<short>(to + 8));
		}

		Console.WriteLine(Unsafe.IsNullRef(ref Unsafe.NullRef<int>()));
		Console.WriteLine(Unsafe.IsNullRef(ref first));
		Console.WriteLine(Unsafe.BitCast<float, int>(1.0f));

		// SkipInit changes nothing: what had a value keeps it
		Console.WriteLine(SkippedLocals(3));
		Console.WriteLine(SkippedLocals(0));
		int kept = 7;
		Unsafe.SkipInit(out kept);
		Console.WriteLine(kept);
		Unsafe.SkipInit(out numbers[1]);
		Console.WriteLine(numbers[1]);
		Unsafe.SkipInit(out first);
		Console.WriteLine(first);
	}

	/// <summary>Locals that are not zeroed and only written in part: everything that is read was written before.</summary>
	[SkipLocalsInit]
	private static long SkippedLocals(int count)
	{
		Unsafe.SkipInit(out long total);
		Unsafe.SkipInit(out Vector3 vector);
		if (count > 0)
		{
			total = 100;
			vector.X = 1;
			vector.Z = 3;
		}
		for (int i = 0; i < count; ++i) total += (long)(vector.X + vector.Z);
		return count > 0 ? total : -1;
	}

	// ---- Buffer ----

	private static void Buffers()
	{
		Section("Buffer");
		int[] numbers = { 0x04030201, 0x08070605, 0x0C0B0A09 };
		byte[] bytes = new byte[12];

		Buffer.BlockCopy(numbers, 0, bytes, 0, 12);
		Console.WriteLine(IsLittleEndian ? Join(bytes) : "[1 2 3 4 5 6 7 8 9 10 11 12]");

		// offsets count bytes, and the ranges may overlap
		byte[] ramp = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
		Buffer.BlockCopy(ramp, 0, ramp, 2, 8);
		Console.WriteLine(Join(ramp));
		Buffer.BlockCopy(ramp, 4, ramp, 0, 8);
		Console.WriteLine(Join(ramp));

		short[] shorts = new short[4];
		Buffer.BlockCopy(new byte[] { 1, 0, 2, 0, 3, 0 }, 0, shorts, 2, 6);
		Console.WriteLine(IsLittleEndian ? shorts[0] + " " + shorts[1] + " " + shorts[2] + " " + shorts[3] : "0 1 2 3");
		Buffer.BlockCopy(numbers, 0, numbers, 0, 0);

		Console.WriteLine(Buffer.ByteLength(numbers));
		Console.WriteLine(Buffer.ByteLength(new double[5]));
		Console.WriteLine(Buffer.ByteLength(new char[3]));
		Console.WriteLine(Buffer.ByteLength(new bool[0]));

		double[] doubles = { 0, 0 };
		Buffer.SetByte(doubles, 15, 0x40);
		Console.WriteLine(IsLittleEndian ? doubles[1] : 2.0);
		Console.WriteLine(Buffer.GetByte(ramp, 11));
		Console.WriteLine(IsLittleEndian ? Buffer.GetByte(numbers, 5) : 6);

		Console.WriteLine(Thrown(() => Buffer.BlockCopy(null!, 0, bytes, 0, 1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, 0, null!, 0, 1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(new string[2], 0, bytes, 0, 1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, 0, new object[2], 0, 1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, -1, bytes, 0, 1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, 0, bytes, -1, 1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, 0, bytes, 0, -1)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, 5, bytes, 0, 8)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(numbers, 0, bytes, 5, 8)));
		Console.WriteLine(Thrown(() => Buffer.BlockCopy(bytes, 12, bytes, 12, 0)));
		Console.WriteLine(Thrown(() => Buffer.ByteLength(null!)));
		Console.WriteLine(Thrown(() => Buffer.ByteLength(new string[1])));
		Console.WriteLine(Thrown(() => Buffer.GetByte(bytes, 12)));
		Console.WriteLine(Thrown(() => Buffer.GetByte(bytes, -1)));
		Console.WriteLine(Thrown(() => Buffer.SetByte(bytes, 12, 0)));

		// MemoryCopy: source first, the size of the destination is checked
		long[] from = { 1, 2, 3, 4, 5, 6 };
		long[] to = new long[6];
		fixed (long* source = from, destination = to)
		{
			Buffer.MemoryCopy(source, destination, 48L, 24L);
			Console.WriteLine(Join(to));
			Buffer.MemoryCopy(source + 3, destination + 4, 16UL, 16UL);
			Console.WriteLine(Join(to));

			// overlapping, in both directions
			Buffer.MemoryCopy(source, source + 1, 40L, 32L);
			Console.WriteLine(Join(from));
			Buffer.MemoryCopy(source + 2, source, 48UL, 32UL);
			Console.WriteLine(Join(from));
			Buffer.MemoryCopy(source, destination, 0L, 0L);
		}

		Console.WriteLine(Thrown(() => { long a = 0, b = 0; Buffer.MemoryCopy(&a, &b, 4L, 8L); }));
		Console.WriteLine(Thrown(() => { long a = 0, b = 0; Buffer.MemoryCopy(&a, &b, 4UL, 8UL); }));
	}

	// ---- NativeMemory ----

	private static void NativeMemoryBlocks()
	{
		Section("NativeMemory");

		byte* block = (byte*)NativeMemory.Alloc(64);
		Console.WriteLine(block != null);
		NativeMemory.Fill(block, 64, 0x5A);
		Console.WriteLine(block[0] + " " + block[63]);
		NativeMemory.Clear(block + 8, 8);
		Console.WriteLine(block[7] + " " + block[8] + " " + block[15] + " " + block[16]);

		// growing keeps the content
		for (int i = 0; i != 64; ++i) block[i] = (byte)i;
		block = (byte*)NativeMemory.Realloc(block, 100000);
		int wrong = 0;
		for (int i = 0; i != 64; ++i)
		{
			if (block[i] != i) ++wrong;
		}
		Console.WriteLine(wrong);
		block[99999] = 1;
		block = (byte*)NativeMemory.Realloc(block, 16);
		Console.WriteLine(block[15]);
		NativeMemory.Free(block);

		int* zeroed = (int*)NativeMemory.AllocZeroed(1000, sizeof(int));
		int sum = 0;
		for (int i = 0; i != 1000; ++i) sum |= zeroed[i];
		Console.WriteLine(sum);
		NativeMemory.Free(zeroed);

		byte* zeroedBytes = (byte*)NativeMemory.AllocZeroed(300);
		sum = 0;
		for (int i = 0; i != 300; ++i) sum |= zeroedBytes[i];
		Console.WriteLine(sum);
		NativeMemory.Free(zeroedBytes);

		long* elements = (long*)NativeMemory.Alloc(10, sizeof(long));
		for (int i = 0; i != 10; ++i) elements[i] = i * 1000000007L;
		Console.WriteLine(elements[9]);

		// Copy takes the source first; the blocks may overlap
		NativeMemory.Copy(elements, elements + 1, 9 * sizeof(long));
		Console.WriteLine(elements[0] + " " + elements[1] + " " + elements[2] + " " + elements[9]);
		NativeMemory.Free(elements);

		// blocks of no size are blocks, and null is ignored
		void* empty = NativeMemory.Alloc(0);
		Console.WriteLine(empty != null);
		empty = NativeMemory.Realloc(empty, 0);
		Console.WriteLine(empty != null);
		NativeMemory.Free(empty);
		void* emptyZeroed = NativeMemory.AllocZeroed(0, 8);
		Console.WriteLine(emptyZeroed != null);
		NativeMemory.Free(emptyZeroed);
		NativeMemory.Free(null);
		NativeMemory.AlignedFree(null);
		NativeMemory.Clear(null, 0);
		NativeMemory.Fill(null, 0, 1);
		NativeMemory.Copy(null, null, 0);

		void* fresh = NativeMemory.Realloc(null, 32);
		Console.WriteLine(fresh != null);
		NativeMemory.Free(fresh);

		// aligned blocks of every alignment a vector could ask for, and more
		nuint[] alignments = { 1, 2, 4, 8, 16, 32, 64, 128, 4096 };
		int misaligned = 0;
		int damaged = 0;
		IntPtr[] blocks = new IntPtr[alignments.Length * 4];
		for (int round = 0; round != 4; ++round)
		{
			for (int i = 0; i != alignments.Length; ++i)
			{
				nuint size = (nuint)(round * 37 + i * 5 + 1);
				byte* aligned = (byte*)NativeMemory.AlignedAlloc(size, alignments[i]);
				if (((nuint)aligned & (alignments[i] - 1)) != 0) ++misaligned;
				for (nuint j = 0; j != size; ++j) aligned[j] = (byte)(i + round);
				blocks[round * alignments.Length + i] = (IntPtr)aligned;
			}
		}
		for (int round = 0; round != 4; ++round)
		{
			for (int i = 0; i != alignments.Length; ++i)
			{
				nuint size = (nuint)(round * 37 + i * 5 + 1);
				byte* aligned = (byte*)blocks[round * alignments.Length + i];
				for (nuint j = 0; j != size; ++j)
				{
					if (aligned[j] != (byte)(i + round)) ++damaged;
				}
				NativeMemory.AlignedFree(aligned);
			}
		}
		Console.WriteLine(misaligned + " " + damaged);

		// an aligned block that grows and shrinks stays aligned and keeps its content
		byte* growing = (byte*)NativeMemory.AlignedAlloc(48, 64);
		for (int i = 0; i != 48; ++i) growing[i] = (byte)(i * 3);
		growing = (byte*)NativeMemory.AlignedRealloc(growing, 5000, 64);
		wrong = 0;
		for (int i = 0; i != 48; ++i)
		{
			if (growing[i] != (byte)(i * 3)) ++wrong;
		}
		Console.WriteLine(((nuint)growing & 63) + " " + wrong);
		growing[4999] = 1;
		growing = (byte*)NativeMemory.AlignedRealloc(growing, 20, 64);
		wrong = 0;
		for (int i = 0; i != 20; ++i)
		{
			if (growing[i] != (byte)(i * 3)) ++wrong;
		}
		Console.WriteLine(((nuint)growing & 63) + " " + wrong);
		NativeMemory.AlignedFree(growing);

		void* alignedFresh = NativeMemory.AlignedRealloc(null, 100, 32);
		Console.WriteLine(alignedFresh != null && ((nuint)alignedFresh & 31) == 0);
		NativeMemory.AlignedFree(alignedFresh);

		Console.WriteLine(Thrown(() => NativeMemory.AlignedAlloc(16, 0)));
		Console.WriteLine(Thrown(() => NativeMemory.AlignedAlloc(16, 3)));
		Console.WriteLine(Thrown(() => NativeMemory.AlignedAlloc(16, 24)));
		Console.WriteLine(Thrown(() => NativeMemory.AlignedRealloc(null, 16, 6)));
	}

	// ---- MemoryMarshal ----

	private static void MemoryMarshalMembers()
	{
		Section("MemoryMarshal");
		int[] numbers = { 1, 2, 3, 4 };

		Span<byte> bytes = MemoryMarshal.AsBytes(numbers.AsSpan());
		Console.WriteLine(bytes.Length);
		bytes[IsLittleEndian ? 4 : 7] = 200;
		Console.WriteLine(Join(numbers));

		ReadOnlySpan<byte> readOnlyBytes = MemoryMarshal.AsBytes(new ReadOnlySpan<int>(numbers, 1, 2));
		Console.WriteLine(readOnlyBytes.Length + " " + readOnlyBytes[IsLittleEndian ? 0 : 3]);
		Console.WriteLine(MemoryMarshal.AsBytes(Span<long>.Empty).Length);

		// the same memory as other types; what does not make a whole element is left out
		Span<short> shorts = MemoryMarshal.Cast<int, short>(numbers.AsSpan());
		Console.WriteLine(shorts.Length);
		shorts.Clear();
		Console.WriteLine(Join(numbers));

		long[] longs = { 0x0000000200000001L, 0x0000000400000003L };
		Span<int> halves = MemoryMarshal.Cast<long, int>(longs.AsSpan());
		Console.WriteLine(halves.Length + " " + (IsLittleEndian ? halves[0] + halves[2] * 10 : 31));

		byte[] raw = new byte[11];
		Console.WriteLine(MemoryMarshal.Cast<byte, int>(raw.AsSpan()).Length);
		Console.WriteLine(MemoryMarshal.Cast<byte, long>(raw.AsSpan()).Length);
		Console.WriteLine(MemoryMarshal.Cast<byte, Vector3>(raw.AsSpan()).Length);
		Console.WriteLine(MemoryMarshal.Cast<int, long>(new int[5].AsSpan()).Length);
		Console.WriteLine(MemoryMarshal.Cast<int, uint>(new int[5].AsSpan()).Length);
		Console.WriteLine(MemoryMarshal.Cast<Vector3, float>(new Vector3[3].AsSpan()).Length);
		Console.WriteLine(MemoryMarshal.Cast<float, Vector3>(new ReadOnlySpan<float>(new float[7])).Length);
		Console.WriteLine(MemoryMarshal.Cast<int, short>(Span<int>.Empty).Length);

		Vector3[] vectors = { new Vector3(1, 2, 3), new Vector3(4, 5, 6) };
		Span<float> floats = MemoryMarshal.Cast<Vector3, float>(vectors.AsSpan());
		floats[4] = 50;
		Console.WriteLine(vectors[1]);

		// references
		ref int reference = ref MemoryMarshal.GetReference(numbers.AsSpan(1));
		reference = 77;
		Console.WriteLine(Join(numbers));
		Console.WriteLine(MemoryMarshal.GetReference(new ReadOnlySpan<int>(numbers, 2, 2)));
		Console.WriteLine(Unsafe.AreSame(ref MemoryMarshal.GetArrayDataReference(numbers), ref numbers[0]));
		MemoryMarshal.GetArrayDataReference(numbers) = 11;
		Console.WriteLine(numbers[0]);
		Console.WriteLine(Unsafe.IsNullRef(ref MemoryMarshal.GetArrayDataReference(new int[0])));
		Console.WriteLine(Unsafe.IsNullRef(ref MemoryMarshal.GetReference(Span<int>.Empty)));
		Console.WriteLine(Thrown(() => MemoryMarshal.GetArrayDataReference((int[])null!) = 1));

		Array untyped = numbers;
		Console.WriteLine(Unsafe.AreSame(ref MemoryMarshal.GetArrayDataReference(untyped), ref Unsafe.As<int, byte>(ref numbers[0])));

		Span<int> created = MemoryMarshal.CreateSpan(ref numbers[1], 3);
		created[2] = 99;
		Console.WriteLine(created.Length + " " + Join(numbers));
		ReadOnlySpan<int> createdReadOnly = MemoryMarshal.CreateReadOnlySpan(ref numbers[2], 2);
		Console.WriteLine(Join(createdReadOnly));
		int single = 5;
		MemoryMarshal.CreateSpan(ref single, 1)[0] = 6;
		Console.WriteLine(single);

		// values in bytes
		byte[] buffer = new byte[20];
		MemoryMarshal.Write(buffer.AsSpan(), 0x0102030405060708L);
		Console.WriteLine(MemoryMarshal.Read<long>(new ReadOnlySpan<byte>(buffer)) == 0x0102030405060708L);
		MemoryMarshal.Write(buffer.AsSpan(3), 1.25);
		Console.WriteLine(MemoryMarshal.Read<double>(new ReadOnlySpan<byte>(buffer, 3, 8)));

		Vector3 vector = new Vector3(7, 8, 9);
		Console.WriteLine(MemoryMarshal.TryWrite(buffer.AsSpan(1), vector));
		Console.WriteLine(MemoryMarshal.TryRead(new ReadOnlySpan<byte>(buffer, 1, 12), out Vector3 read) + " " + read);
		Console.WriteLine(MemoryMarshal.TryWrite(buffer.AsSpan(9), vector));
		Console.WriteLine(MemoryMarshal.TryRead(new ReadOnlySpan<byte>(buffer, 0, 11), out read) + " " + read);
		Console.WriteLine(MemoryMarshal.TryRead(new ReadOnlySpan<byte>(buffer, 16, 4), out int number) + " " + (number != 0));
		Console.WriteLine(Thrown(() => MemoryMarshal.Read<long>(new ReadOnlySpan<byte>(new byte[7]))));
		Console.WriteLine(Thrown(() => MemoryMarshal.Write(new Span<byte>(new byte[3]), 1)));
		Console.WriteLine(Thrown(() => MemoryMarshal.AsRef<long>(new Span<byte>(new byte[7]))));

		ref Vector3 inPlace = ref MemoryMarshal.AsRef<Vector3>(buffer.AsSpan(4));
		inPlace = new Vector3(-1, -2, -3);
		Console.WriteLine(MemoryMarshal.Read<Vector3>(new ReadOnlySpan<byte>(buffer, 4, 12)));
		ref readonly int readOnlyInPlace = ref MemoryMarshal.AsRef<int>(new ReadOnlySpan<byte>(buffer, 4, 4));
		Console.WriteLine(BitConverter.Int32BitsToSingle(readOnlyInPlace));

		fixed (byte* text = new byte[] { 104, 105, 33, 0, 120 })
		{
			Console.WriteLine(MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text).Length);
		}
		fixed (char* text = "four\0more")
		{
			Console.WriteLine(MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text).ToString());
		}
		Console.WriteLine(MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)null).Length);
	}

	// ---- Span and ReadOnlySpan ----

	private static void SpanMembers()
	{
		Section("Span");
		int[] numbers = { 1, 2, 3, 4, 5, 6, 7, 8 };
		Span<int> span = numbers;

		Console.WriteLine(span.Length + " " + span.IsEmpty + " " + Span<int>.Empty.IsEmpty + " " + default(Span<int>).Length);
		span.Slice(2, 3).Fill(9);
		Console.WriteLine(Join(span));
		span.Slice(6).Clear();
		Console.WriteLine(Join(span));

		int[] target = new int[10];
		span.CopyTo(target);
		Console.WriteLine(Join(target));
		Console.WriteLine(span.TryCopyTo(target.AsSpan(3)));
		Console.WriteLine(span.TryCopyTo(target.AsSpan(2)) + " " + Join(target));
		Console.WriteLine(Thrown(() => new Span<int>(numbers).CopyTo(new int[7])));

		// overlapping copies in both directions
		int[] ramp = { 1, 2, 3, 4, 5, 6, 7, 8 };
		ramp.AsSpan(0, 6).CopyTo(ramp.AsSpan(2));
		Console.WriteLine(Join(ramp));
		ramp.AsSpan(3, 5).CopyTo(ramp);
		Console.WriteLine(Join(ramp));
		ramp.CopyTo(target.AsSpan(2));
		Console.WriteLine(Join(target));

		int[] array = span.Slice(1, 4).ToArray();
		Console.WriteLine(array.Length + " " + Join(array));
		Console.WriteLine(Span<int>.Empty.ToArray().Length);

		// enumeration and references
		int sum = 0;
		foreach (int value in span) sum += value;
		foreach (ref int value in span) value *= 2;
		Console.WriteLine(sum + " " + Join(span));
		ReadOnlySpan<int> readOnly = span;
		sum = 0;
		foreach (int value in readOnly.Slice(1, 3)) sum += value;
		Console.WriteLine(sum);

		fixed (int* pinned = span)
		{
			Console.WriteLine(*pinned + " " + pinned[7]);
		}
		fixed (int* pinned = Span<int>.Empty)
		{
			Console.WriteLine(pinned == null);
		}
		fixed (int* pinned = readOnly.Slice(3))
		{
			Console.WriteLine(*pinned);
		}

		// construction
		Console.WriteLine(new Span<int>(numbers, 2, 0).Length + " " + new Span<int>(null).Length + " " + new ReadOnlySpan<int>(null, 0, 0).Length);
		int local = 5;
		Span<int> one = new Span<int>(ref local);
		one[0] = 6;
		Console.WriteLine(local + " " + one.Length + " " + new ReadOnlySpan<int>(in local)[0]);
		fixed (int* pointer = numbers)
		{
			Span<int> overPointer = new Span<int>(pointer + 1, 3);
			Console.WriteLine(Join(overPointer) + " " + new ReadOnlySpan<int>(pointer, 2).Length);
		}
		Console.WriteLine(numbers.AsSpan(3).Length + " " + numbers.AsSpan(8).Length + " " + numbers.AsSpan(2, 2)[1] + " " + ((int[]?)null).AsSpan().Length);
		Console.WriteLine("hello world".AsSpan().Length + " " + "hello world".AsSpan(6).ToString() + " " + "hello world".AsSpan(3, 4).ToString() + " " + ((string?)null).AsSpan().Length);

		// equality is identity of the memory
		Console.WriteLine((span == numbers.AsSpan()) + " " + (span == span.Slice(0, 7)) + " " + (span != span.Slice(1)) + " " + (readOnly == span));
		Console.WriteLine(Span<int>.Empty == default(Span<int>));

		Console.WriteLine(Thrown(() => new Span<int>(numbers, 5, 4)));
		Console.WriteLine(Thrown(() => new Span<int>(numbers, -1, 1)));
		Console.WriteLine(Thrown(() => new Span<int>(numbers).Slice(9)));
		Console.WriteLine(Thrown(() => new Span<int>(numbers).Slice(4, 5)));
		Console.WriteLine(Thrown(() => new Span<int>(numbers)[8] = 1));
		Console.WriteLine(Thrown(() => new ReadOnlySpan<int>(numbers)[-1].ToString()));
		Console.WriteLine(Thrown(() => numbers.AsSpan(9)));
		Console.WriteLine(Thrown(() => "abc".AsSpan(4)));
		Console.WriteLine(Thrown(() => new Span<int>((void*)null, -1)));

		// characters
		ReadOnlySpan<char> text = "  \t padded text \r\n".AsSpan();
		Console.WriteLine("[" + text.Trim().ToString() + "] [" + text.TrimStart().ToString().Length + "] [" + text.TrimEnd().ToString() + "]");
		Console.WriteLine("[" + "xxhixx".AsSpan().Trim('x').ToString() + "] [" + "xxhixx".AsSpan().TrimStart('x').ToString() + "] [" + "xxhixx".AsSpan().TrimEnd('x').ToString() + "]");
		Console.WriteLine("   ".AsSpan().Trim().Length + " " + "".AsSpan().Trim().Length + " " + "   ".AsSpan().IsWhiteSpace() + " " + " a ".AsSpan().IsWhiteSpace() + " " + "".AsSpan().IsWhiteSpace());
		char[] characters = " ab ".ToCharArray();
		Console.WriteLine("[" + characters.AsSpan().Trim().ToString() + "] [" + characters.AsSpan().TrimStart().ToString() + "] [" + characters.AsSpan().TrimEnd().ToString() + "]");
		Console.WriteLine(new ReadOnlySpan<char>(characters, 1, 2).ToString() + " " + Span<char>.Empty.ToString().Length);
	}

	private static void SpanSearch()
	{
		Section("Span search");
		int[] numbers = { 5, 3, 8, 3, 9, 1, 3, 7 };
		Span<int> span = numbers;
		ReadOnlySpan<int> readOnly = numbers;

		Console.WriteLine(span.IndexOf(3) + " " + span.IndexOf(7) + " " + span.IndexOf(4) + " " + readOnly.IndexOf(5) + " " + Span<int>.Empty.IndexOf(1));
		Console.WriteLine(span.LastIndexOf(3) + " " + span.LastIndexOf(5) + " " + span.LastIndexOf(4) + " " + readOnly.LastIndexOf(7));
		Console.WriteLine(span.Contains(9) + " " + span.Contains(2) + " " + readOnly.Contains(1) + " " + ReadOnlySpan<int>.Empty.Contains(0));

		// sequences
		Console.WriteLine(span.IndexOf(new[] { 3, 9 }) + " " + span.IndexOf(new[] { 3, 8 }) + " " + span.IndexOf(new[] { 3, 5 }) + " " + span.IndexOf(new int[0]) + " " + span.IndexOf(numbers) + " " + readOnly.IndexOf(new[] { 7 }));
		Console.WriteLine(span.LastIndexOf(new[] { 3 }) + " " + span.LastIndexOf(new[] { 3, 7 }) + " " + span.LastIndexOf(new[] { 5, 3 }) + " " + span.LastIndexOf(new[] { 1, 2 }) + " " + readOnly.LastIndexOf(new[] { 8, 3, 9 }));
		Console.WriteLine(span.Slice(0, 2).IndexOf(new[] { 5, 3, 8 }));

		Console.WriteLine(span.IndexOfAny(9, 8) + " " + span.IndexOfAny(1, 7) + " " + span.IndexOfAny(0, 2) + " " + span.IndexOfAny(7, 1, 9) + " " + span.IndexOfAny(0, 2, 4));
		Console.WriteLine(span.IndexOfAny(new[] { 7, 9, 1 }) + " " + span.IndexOfAny(new[] { 2 }) + " " + span.IndexOfAny(new int[0]) + " " + readOnly.IndexOfAny(new[] { 8, 5 }));
		Console.WriteLine(span.LastIndexOfAny(5, 8) + " " + span.LastIndexOfAny(0, 2) + " " + span.LastIndexOfAny(5, 8, 9) + " " + span.LastIndexOfAny(new[] { 1, 9 }) + " " + readOnly.LastIndexOfAny(new[] { 4 }));
		Console.WriteLine(span.IndexOfAnyExcept(5) + " " + new[] { 2, 2, 2 }.AsSpan().IndexOfAnyExcept(2) + " " + span.Count(3) + " " + span.Count(4) + " " + readOnly.Count(9));

		Console.WriteLine(span.SequenceEqual(numbers) + " " + span.SequenceEqual(new[] { 5, 3, 8, 3, 9, 1, 3, 7 }) + " " + span.SequenceEqual(new[] { 5, 3, 8, 3, 9, 1, 3, 6 }) + " " + span.SequenceEqual(new[] { 5, 3 }) + " " + Span<int>.Empty.SequenceEqual(new int[0]));
		Console.WriteLine(span.StartsWith(new[] { 5, 3 }) + " " + span.StartsWith(new[] { 3 }) + " " + span.StartsWith(new int[0]) + " " + span.Slice(0, 1).StartsWith(new[] { 5, 3 }));
		Console.WriteLine(span.EndsWith(new[] { 3, 7 }) + " " + span.EndsWith(new[] { 3 }) + " " + span.EndsWith(new int[0]) + " " + readOnly.EndsWith(numbers));
		Console.WriteLine(span.SequenceCompareTo(new[] { 5, 3, 8 }) + " " + span.SequenceCompareTo(new[] { 5, 4 }) + " " + span.SequenceCompareTo(new[] { 5, 2, 100 }) + " " + span.SequenceCompareTo(numbers) + " " + Span<int>.Empty.SequenceCompareTo(new[] { 1 }));

		// other element types: characters, bytes, floating point, structs, references
		ReadOnlySpan<char> text = "the quick brown fox".AsSpan();
		Console.WriteLine(text.IndexOf('q') + " " + text.LastIndexOf('o') + " " + text.IndexOf("brown".AsSpan()) + " " + text.Contains('z') + " " + text.StartsWith("the".AsSpan()) + " " + text.EndsWith("fox".AsSpan()) + " " + text.IndexOfAny('x', 'k') + " " + text.SequenceEqual("the quick brown fox".AsSpan()) + " " + text.Count(' '));
		Console.WriteLine("abc".AsSpan().SequenceCompareTo("abd".AsSpan()) < 0);

		byte[] bytes = { 0, 255, 128, 7, 255 };
		// arrays in locals: a constant array converted straight to a ReadOnlySpan<byte> is a span over static
		// data of an explicitly sized type, which IL2X cannot compile yet
		byte[] byteNeedle = new byte[] { 128, 7 };
		byte[] byteSame = new byte[] { 0, 255, 128, 7, 255 };
		byte[] byteSmaller = new byte[] { 0, 255, 127 };
		Console.WriteLine(bytes.AsSpan().IndexOf((byte)255) + " " + bytes.AsSpan().LastIndexOf((byte)255) + " " + bytes.AsSpan().IndexOf(byteNeedle.AsSpan()) + " " + bytes.AsSpan().SequenceEqual(byteSame.AsSpan()) + " " + bytes.AsSpan().SequenceCompareTo(byteSmaller.AsSpan()));

		double[] doubles = { 1.5, double.NaN, -0.0, 0.0 };
		Console.WriteLine(doubles.AsSpan().IndexOf(double.NaN) + " " + doubles.AsSpan().IndexOf(0.0) + " " + doubles.AsSpan().Contains(-0.0) + " " + doubles.AsSpan().SequenceEqual(new[] { 1.5, double.NaN, -0.0, 0.0 }) + " " + doubles.AsSpan().SequenceEqual(new[] { 1.5, double.NaN, 0.0, 0.0 }));

		Point[] points = { new Point(1, 2), new Point(3, 4), new Point(1, 2) };
		Console.WriteLine(points.AsSpan().IndexOf(new Point(3, 4)) + " " + points.AsSpan().LastIndexOf(new Point(1, 2)) + " " + points.AsSpan().Contains(new Point(2, 1)) + " " + points.AsSpan().SequenceEqual(new[] { new Point(1, 2), new Point(3, 4), new Point(1, 2) }) + " " + points.AsSpan().SequenceCompareTo(new[] { new Point(1, 2), new Point(3, 5) }));

		string?[] words = { "one", null, "two", "one" };
		Console.WriteLine(words.AsSpan().IndexOf("two") + " " + words.AsSpan().IndexOf((string?)null) + " " + words.AsSpan().LastIndexOf("one") + " " + words.AsSpan().Contains("three") + " " + words.AsSpan().SequenceEqual(new[] { "one", null, "two", "one" }) + " " + words.AsSpan().Count("one"));

		span.Replace(3, 30);
		Console.WriteLine(Join(span));
	}

	private static void SpanSorting()
	{
		Section("Span sort");

		int[] numbers = { 5, 3, 8, 1, 9, 2, 7 };
		numbers.AsSpan().Reverse();
		Console.WriteLine(Join(numbers));
		numbers.AsSpan(1, 4).Reverse();
		Console.WriteLine(Join(numbers));
		Span<int>.Empty.Reverse();

		numbers.AsSpan().Sort();
		Console.WriteLine(Join(numbers));
		numbers.AsSpan().Sort((a, b) => b.CompareTo(a));
		Console.WriteLine(Join(numbers));

		// larger than what is sorted by insertion, with many equal values
		int[] many = new int[1000];
		uint state = 12345;
		for (int i = 0; i != many.Length; ++i)
		{
			state = state * 1664525u + 1013904223u;
			many[i] = (int)(state >> 16) % 500 - 250;
		}
		long before = 0;
		for (int i = 0; i != many.Length; ++i) before += many[i];
		many.AsSpan().Sort();
		long after = 0;
		int unordered = 0;
		for (int i = 0; i != many.Length; ++i)
		{
			after += many[i];
			if (i != 0 && many[i - 1] > many[i]) ++unordered;
		}
		Console.WriteLine((before == after) + " " + unordered + " " + many[0] + " " + many[999]);

		many.AsSpan(100, 600).Sort((a, b) => a == b ? 0 : (a < b ? 1 : -1));
		unordered = 0;
		for (int i = 101; i != 700; ++i)
		{
			if (many[i - 1] < many[i]) ++unordered;
		}
		Console.WriteLine(unordered + " " + many[99] + " " + many[100] + " " + many[699] + " " + many[700]);

		double[] doubles = { 2.5, double.NaN, -1, double.PositiveInfinity, 0, double.NegativeInfinity, -0.5 };
		doubles.AsSpan().Sort();
		string text = "";
		foreach (double value in doubles)
		{
			// the text of infinity and NaN depends on the culture in .NET
			text += (value != value ? "nan" : (value == double.PositiveInfinity ? "+inf" : (value == double.NegativeInfinity ? "-inf" : value.ToString()))) + " ";
		}
		Console.WriteLine(text);

		string[] words = { "pear", "apple", "fig", "banana", "cherry" };
		words.AsSpan().Sort((a, b) => string.CompareOrdinal(a, b));
		Console.WriteLine(Join(words));
		words.AsSpan().Sort((a, b) => a.Length != b.Length ? a.Length - b.Length : string.CompareOrdinal(a, b));
		Console.WriteLine(Join(words));

		Point[] points = { new Point(3, 1), new Point(1, 5), new Point(3, 0), new Point(1, 2) };
		points.AsSpan().Sort();
		Console.WriteLine(points[0].ToString() + points[1].ToString() + points[2].ToString() + points[3].ToString());

		char[] letters = "sorting".ToCharArray();
		letters.AsSpan().Sort();
		Console.WriteLine(new string(letters));
		long[] longs = { long.MaxValue, -5, long.MinValue, 0 };
		longs.AsSpan().Sort();
		Console.WriteLine(Join(longs));
		byte[] bytes = { 200, 3, 255, 0, 17 };
		bytes.AsSpan().Sort();
		Console.WriteLine(Join(bytes));

		// binary search: the index, or the complement of where the value belongs
		int[] sorted = { 1, 3, 5, 7, 9, 11 };
		Span<int> span = sorted;
		Console.WriteLine(span.BinarySearch(7) + " " + span.BinarySearch(1) + " " + span.BinarySearch(11) + " " + span.BinarySearch(0) + " " + span.BinarySearch(4) + " " + span.BinarySearch(12) + " " + Span<int>.Empty.BinarySearch(1));
		ReadOnlySpan<int> readOnly = sorted;
		Console.WriteLine(readOnly.BinarySearch(9) + " " + readOnly.BinarySearch(8));
		Console.WriteLine(points.AsSpan().BinarySearch(new Point(3, 0)) + " " + points.AsSpan().BinarySearch(new Point(2, 0)));
		Console.WriteLine(Thrown(() => new Span<int>(sorted).Sort((Comparison<int>)null!)));
	}

	// ---- Marshal ----

	private static void MarshalMemory()
	{
		Section("Marshal memory");

		IntPtr memory = Marshal.AllocHGlobal(64);
		Console.WriteLine(memory != IntPtr.Zero);

		Marshal.WriteByte(memory, 0x12);
		Marshal.WriteByte(memory, 1, 0x34);
		Marshal.WriteInt16(memory, 2, -2);
		Marshal.WriteInt32(memory, 4, 0x01020304);
		Marshal.WriteInt64(memory, 8, long.MinValue + 5);
		Marshal.WriteIntPtr(memory, 16, new IntPtr(-7));
		Console.WriteLine(Marshal.ReadByte(memory) + " " + Marshal.ReadByte(memory, 1) + " " + Marshal.ReadInt16(memory, 2) + " " + Marshal.ReadInt32(memory, 4) + " " + Marshal.ReadInt64(memory, 8) + " " + Marshal.ReadIntPtr(memory, 16));

		// without an offset, and at addresses that are not aligned
		Marshal.WriteInt16(memory, (short)1234);
		Console.WriteLine(Marshal.ReadInt16(memory));
		Marshal.WriteInt16(memory, 'A');
		Console.WriteLine(Marshal.ReadInt16(memory));
		Marshal.WriteInt32(memory, -123456789);
		Console.WriteLine(Marshal.ReadInt32(memory));
		Marshal.WriteInt64(memory, 0x0123456789ABCDEFL);
		Console.WriteLine(Marshal.ReadInt64(memory) == 0x0123456789ABCDEFL);
		Marshal.WriteIntPtr(memory, new IntPtr(99));
		Console.WriteLine(Marshal.ReadIntPtr(memory));
		Marshal.WriteInt32(memory, 1, 0x11223344);
		Marshal.WriteInt64(memory, 7, -2);
		Marshal.WriteInt16(memory, 21, 'z');
		Console.WriteLine(Marshal.ReadInt32(memory, 1) + " " + Marshal.ReadInt64(memory, 7) + " " + Marshal.ReadInt16(memory, 21));

		// growing keeps the content
		for (int i = 0; i != 64; ++i) Marshal.WriteByte(memory, i, (byte)(i * 2));
		memory = Marshal.ReAllocHGlobal(memory, new IntPtr(50000));
		int wrong = 0;
		for (int i = 0; i != 64; ++i)
		{
			if (Marshal.ReadByte(memory, i) != (byte)(i * 2)) ++wrong;
		}
		Console.WriteLine(wrong);
		Marshal.WriteByte(memory, 49999, 1);
		Marshal.FreeHGlobal(memory);
		Marshal.FreeHGlobal(IntPtr.Zero);

		IntPtr sized = Marshal.AllocHGlobal(new IntPtr(16));
		Console.WriteLine(sized != IntPtr.Zero);
		Marshal.FreeHGlobal(sized);

		IntPtr task = Marshal.AllocCoTaskMem(32);
		Console.WriteLine(task != IntPtr.Zero);
		Marshal.WriteInt32(task, 28, 5);
		task = Marshal.ReAllocCoTaskMem(task, 64);
		Console.WriteLine(Marshal.ReadInt32(task, 28));
		Marshal.FreeCoTaskMem(task);
		Marshal.FreeCoTaskMem(IntPtr.Zero);

		// arrays to native memory and back, every element type
		IntPtr native = Marshal.AllocHGlobal(256);

		byte[] bytes = { 1, 2, 3, 4, 5 };
		Marshal.Copy(bytes, 1, native, 3);
		byte[] bytesBack = new byte[5];
		Marshal.Copy(native, bytesBack, 2, 3);
		Console.WriteLine(Join(bytesBack));

		char[] chars = { 'a', 'b', 'c', 'd' };
		Marshal.Copy(chars, 0, native, 4);
		char[] charsBack = new char[4];
		Marshal.Copy(native, charsBack, 0, 4);
		Console.WriteLine(new string(charsBack));

		short[] shorts = { -1, 2, -3 };
		Marshal.Copy(shorts, 0, native, 3);
		short[] shortsBack = new short[3];
		Marshal.Copy(native, shortsBack, 0, 3);
		Console.WriteLine(shortsBack[0] + " " + shortsBack[1] + " " + shortsBack[2]);

		int[] ints = { 100, 200, 300, 400 };
		Marshal.Copy(ints, 2, native, 2);
		int[] intsBack = new int[4];
		Marshal.Copy(native, intsBack, 1, 2);
		Console.WriteLine(Join(intsBack) + " " + Marshal.ReadInt32(native, 4));

		long[] longs = { long.MaxValue, long.MinValue };
		Marshal.Copy(longs, 0, native, 2);
		long[] longsBack = new long[2];
		Marshal.Copy(native, longsBack, 0, 2);
		Console.WriteLine(Join(longsBack));

		float[] floats = { 1.5f, -2.25f };
		Marshal.Copy(floats, 0, native, 2);
		float[] floatsBack = new float[2];
		Marshal.Copy(native, floatsBack, 0, 2);
		Console.WriteLine(floatsBack[0] + " " + floatsBack[1]);

		double[] doubles = { 3.125, -4.0625 };
		Marshal.Copy(doubles, 0, native, 2);
		double[] doublesBack = new double[2];
		Marshal.Copy(native, doublesBack, 0, 2);
		Console.WriteLine(doublesBack[0] + " " + doublesBack[1]);

		IntPtr[] pointers = { new IntPtr(1), new IntPtr(-2), IntPtr.Zero };
		Marshal.Copy(pointers, 0, native, 3);
		IntPtr[] pointersBack = new IntPtr[3];
		Marshal.Copy(native, pointersBack, 0, 3);
		Console.WriteLine(pointersBack[0] + " " + pointersBack[1] + " " + pointersBack[2]);

		Marshal.Copy(bytes, 5, native, 0);
		Marshal.Copy(native, bytes, 5, 0);

		Console.WriteLine(Thrown(() => Marshal.Copy((byte[])null!, 0, native, 1)));
		Console.WriteLine(Thrown(() => Marshal.Copy(bytes, 0, IntPtr.Zero, 1)));
		Console.WriteLine(Thrown(() => Marshal.Copy(bytes, 3, native, 3)));
		Console.WriteLine(Thrown(() => Marshal.Copy(bytes, -1, native, 1)));
		Console.WriteLine(Thrown(() => Marshal.Copy(IntPtr.Zero, bytes, 0, 1)));
		Console.WriteLine(Thrown(() => Marshal.Copy(native, (int[])null!, 0, 1)));
		Console.WriteLine(Thrown(() => Marshal.Copy(native, ints, 2, 3)));
		Console.WriteLine(Thrown(() => Marshal.Copy(native, ints, -1, 1)));
		Console.WriteLine(Thrown(() => Marshal.Copy(native, ints, 0, -1)));
		Marshal.FreeHGlobal(native);

		// addresses of array elements
		fixed (int* pinned = ints)
		{
			Console.WriteLine((Marshal.UnsafeAddrOfPinnedArrayElement(ints, 0) == (IntPtr)pinned) + " " + (Marshal.UnsafeAddrOfPinnedArrayElement(ints, 3) == (IntPtr)(pinned + 3)) + " " + (Marshal.UnsafeAddrOfPinnedArrayElement((Array)ints, 2) == (IntPtr)(pinned + 2)));
		}

		// the error of the last native call
		Marshal.SetLastPInvokeError(1234);
		Console.WriteLine(Marshal.GetLastPInvokeError() + " " + Marshal.GetLastWin32Error());
		Marshal.SetLastPInvokeError(0);
		Console.WriteLine(Marshal.GetLastPInvokeError());

		Console.WriteLine(Marshal.SystemDefaultCharSize);
	}

	private static void MarshalStrings()
	{
		Section("Marshal strings");
		const string Text = "h\u00E9llo \u65E5\u672C \uD83D\uDE00!";

		// UTF-16
		IntPtr unicode = Marshal.StringToHGlobalUni(Text);
		Console.WriteLine(Marshal.PtrToStringUni(unicode) == Text);
		Console.WriteLine(Marshal.PtrToStringUni(unicode, 5) == "h\u00E9llo");
		Console.WriteLine(Marshal.ReadInt16(unicode, Text.Length * 2));
		Console.WriteLine(Marshal.PtrToStringUni(unicode, 0)!.Length);
		Marshal.FreeHGlobal(unicode);

		// UTF-8
		IntPtr utf8 = Marshal.StringToCoTaskMemUTF8(Text);
		int length = 0;
		while (Marshal.ReadByte(utf8, length) != 0) ++length;
		Console.WriteLine(length);
		Console.WriteLine(Marshal.PtrToStringUTF8(utf8) == Text);
		Console.WriteLine(Marshal.PtrToStringUTF8(utf8, 6) == "h\u00E9llo");
		Console.WriteLine(Marshal.PtrToStringUTF8(utf8, 0)!.Length);
		Marshal.FreeCoTaskMem(utf8);

		// "Ansi" is tested with ASCII, which is the same in every code page
		IntPtr ansi = Marshal.StringToHGlobalAnsi("plain ASCII text");
		Console.WriteLine(Marshal.PtrToStringAnsi(ansi));
		Console.WriteLine(Marshal.PtrToStringAnsi(ansi, 5));
		Console.WriteLine(Marshal.ReadByte(ansi, 16));
		Marshal.FreeHGlobal(ansi);

		IntPtr coTaskAnsi = Marshal.StringToCoTaskMemAnsi("abc");
		Console.WriteLine(Marshal.PtrToStringAnsi(coTaskAnsi));
		Marshal.FreeCoTaskMem(coTaskAnsi);
		IntPtr coTaskUnicode = Marshal.StringToCoTaskMemUni("uni\u00E7ode");
		Console.WriteLine(Marshal.PtrToStringUni(coTaskUnicode) == "uni\u00E7ode");
		Marshal.ZeroFreeCoTaskMemUnicode(coTaskUnicode);

		// the encoding of the platform, there and back
		IntPtr auto = Marshal.StringToHGlobalAuto("automatic");
		Console.WriteLine(Marshal.PtrToStringAuto(auto));
		Console.WriteLine(Marshal.PtrToStringAuto(auto, 4));
		Marshal.FreeHGlobal(auto);
		IntPtr coTaskAuto = Marshal.StringToCoTaskMemAuto("auto");
		Console.WriteLine(Marshal.PtrToStringAuto(coTaskAuto));
		Marshal.FreeCoTaskMem(coTaskAuto);

		// empty strings are strings, null is null
		IntPtr empty = Marshal.StringToHGlobalUni("");
		Console.WriteLine((empty != IntPtr.Zero) + " " + Marshal.PtrToStringUni(empty)!.Length);
		Marshal.FreeHGlobal(empty);
		empty = Marshal.StringToCoTaskMemUTF8("");
		Console.WriteLine((empty != IntPtr.Zero) + " " + Marshal.PtrToStringUTF8(empty)!.Length);
		Marshal.FreeCoTaskMem(empty);

		Console.WriteLine((Marshal.StringToHGlobalUni(null) == IntPtr.Zero) + " " + (Marshal.StringToHGlobalAnsi(null) == IntPtr.Zero) + " " + (Marshal.StringToCoTaskMemUTF8(null) == IntPtr.Zero) + " " + (Marshal.StringToHGlobalAuto(null) == IntPtr.Zero));
		Console.WriteLine((Marshal.PtrToStringUni(IntPtr.Zero) == null) + " " + (Marshal.PtrToStringAnsi(IntPtr.Zero) == null) + " " + (Marshal.PtrToStringUTF8(IntPtr.Zero) == null) + " " + (Marshal.PtrToStringAuto(IntPtr.Zero) == null));
		Console.WriteLine(Thrown(() => Marshal.PtrToStringUni(IntPtr.Zero, 1)));
		Console.WriteLine(Thrown(() => Marshal.PtrToStringUni(new IntPtr(8), -1)));
		Console.WriteLine(Thrown(() => Marshal.PtrToStringUTF8(new IntPtr(8), -1)));

		// zeroes inside the text are kept when the length is given
		IntPtr zeros = Marshal.StringToHGlobalUni("ab\0cd");
		Console.WriteLine(Marshal.PtrToStringUni(zeros)!.Length + " " + Marshal.PtrToStringUni(zeros, 5)!.Length);
		Marshal.FreeHGlobal(zeros);
	}

	private static void MarshalStructures()
	{
		Section("Marshal structures");
		Console.WriteLine(Marshal.SizeOf<Vector3>() + " " + Marshal.SizeOf<int>() + " " + Marshal.SizeOf<double>() + " " + Marshal.SizeOf<Mixed>() + " " + Marshal.SizeOf(new Vector3()) + " " + (Marshal.SizeOf<IntPtr>() == sizeof(void*)));

		IntPtr memory = Marshal.AllocHGlobal(Marshal.SizeOf<Vector3>() * 2 + 1);

		Marshal.StructureToPtr(new Vector3(1.5f, -2, 3), memory, false);
		Vector3 vector = Marshal.PtrToStructure<Vector3>(memory);
		Console.WriteLine(vector);
		Console.WriteLine(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(memory, 4)));

		// at an address that is not aligned
		Marshal.StructureToPtr(new Vector3(7, 8, 9), memory + 13, true);
		Console.WriteLine(Marshal.PtrToStructure<Vector3>(memory + 13));

		Mixed mixed = default;
		mixed.Tag = 200;
		mixed.Value = -0.125;
		mixed.Small = short.MinValue;
		mixed.Large = long.MaxValue;
		IntPtr mixedMemory = Marshal.AllocHGlobal(Marshal.SizeOf<Mixed>());
		Marshal.StructureToPtr(mixed, mixedMemory, false);
		Mixed back = Marshal.PtrToStructure<Mixed>(mixedMemory);
		Console.WriteLine(back.Tag + " " + back.Value + " " + back.Small + " " + back.Large);
		Marshal.DestroyStructure<Mixed>(mixedMemory);
		Marshal.FreeHGlobal(mixedMemory);

		Marshal.StructureToPtr(12345, memory, false);
		Console.WriteLine(Marshal.PtrToStructure<int>(memory) + " " + Marshal.ReadInt32(memory));
		Marshal.FreeHGlobal(memory);

		Console.WriteLine(Thrown(() => Marshal.StructureToPtr(new Vector3(), IntPtr.Zero, false)));
		Console.WriteLine(Thrown(() => Marshal.PtrToStructure<Vector3>(IntPtr.Zero)));
	}

	// ---- GCHandle ----

	private sealed class Node
	{
		public int Value;
		public Node(int value) { Value = value; }
	}

	private static void Handles()
	{
		Section("GCHandle");
		Node node = new Node(5);

		GCHandle handle = GCHandle.Alloc(node);
		Console.WriteLine(handle.IsAllocated + " " + (handle.Target == node) + " " + ((Node)handle.Target!).Value);

		// through native code as an integer and back
		IntPtr value = GCHandle.ToIntPtr(handle);
		Console.WriteLine(value != IntPtr.Zero);
		GCHandle restored = GCHandle.FromIntPtr(value);
		Console.WriteLine((restored.Target == node) + " " + (restored == handle) + " " + restored.Equals(handle) + " " + restored.Equals((object)handle) + " " + (restored != handle) + " " + (restored.GetHashCode() == handle.GetHashCode()));
		Console.WriteLine(((IntPtr)handle == value) + " " + (((GCHandle)value).Target == node));

		handle.Target = "replaced";
		Console.WriteLine((string)restored.Target!);
		handle.Target = null;
		Console.WriteLine(restored.Target == null);

		handle.Free();
		Console.WriteLine(handle.IsAllocated);
		Console.WriteLine(Thrown(() => handle.Free()));
		Console.WriteLine(Thrown(() => { object? target = handle.Target; }));
		Console.WriteLine(Thrown(() => default(GCHandle).Free()));
		Console.WriteLine(Thrown(() => { object? target = default(GCHandle).Target; }));
		Console.WriteLine(Thrown(() => GCHandle.FromIntPtr(IntPtr.Zero)));
		Console.WriteLine(Thrown(() => GCHandle.Alloc(node, (GCHandleType)4)));
		Console.WriteLine(default(GCHandle).IsAllocated + " " + (GCHandle.ToIntPtr(default) == IntPtr.Zero));

		// every kind of handle; a handle of null is a handle
		GCHandle weak = GCHandle.Alloc(node, GCHandleType.Weak);
		GCHandle weakLong = GCHandle.Alloc(node, GCHandleType.WeakTrackResurrection);
		GCHandle normal = GCHandle.Alloc(node, GCHandleType.Normal);
		GCHandle empty = GCHandle.Alloc(null);
		Console.WriteLine((weak.Target == node) + " " + (weakLong.Target == node) + " " + (normal.Target == node) + " " + empty.IsAllocated + " " + (empty.Target == null) + " " + (weak != normal));
		Console.WriteLine(Thrown(() => normal.AddrOfPinnedObject()));
		weak.Free();
		weakLong.Free();
		normal.Free();
		empty.Free();
		Console.WriteLine(node.Value);

		// pinned: the address is where the data of the object is
		int[] numbers = { 1, 2, 3 };
		GCHandle pinned = GCHandle.Alloc(numbers, GCHandleType.Pinned);
		fixed (int* address = numbers)
		{
			Console.WriteLine((pinned.AddrOfPinnedObject() == (IntPtr)address) + " " + ((int*)pinned.AddrOfPinnedObject())[2]);
		}
		((int*)pinned.AddrOfPinnedObject())[1] = 20;
		Console.WriteLine(Join(numbers));
		pinned.Free();

		string text = "pinned text";
		GCHandle pinnedText = GCHandle.Alloc(text, GCHandleType.Pinned);
		fixed (char* address = text)
		{
			Console.WriteLine((pinnedText.AddrOfPinnedObject() == (IntPtr)address) + " " + ((char*)pinnedText.AddrOfPinnedObject())[7]);
		}
		pinnedText.Free();

		double[] doubles = { 1.5, 2.5 };
		GCHandle pinnedDoubles = GCHandle.Alloc(doubles, GCHandleType.Pinned);
		Console.WriteLine(((double*)pinnedDoubles.AddrOfPinnedObject())[1]);
		pinnedDoubles.Free();

		GCHandle pinnedNull = GCHandle.Alloc(null, GCHandleType.Pinned);
		Console.WriteLine(pinnedNull.AddrOfPinnedObject() == IntPtr.Zero);
		pinnedNull.Free();

		// many handles: slots are reused and the table grows
		GCHandle[] handles = new GCHandle[200];
		Node[] nodes = new Node[200];
		for (int i = 0; i != 100; ++i)
		{
			nodes[i] = new Node(i);
			handles[i] = GCHandle.Alloc(nodes[i]);
		}
		for (int i = 0; i < 100; i += 2) handles[i].Free();
		for (int i = 100; i != 200; ++i)
		{
			nodes[i] = new Node(i);
			handles[i] = GCHandle.Alloc(nodes[i], (i & 1) == 0 ? GCHandleType.Normal : GCHandleType.Weak);
		}

		int wrong = 0;
		int allocated = 0;
		for (int i = 0; i != 200; ++i)
		{
			if (!handles[i].IsAllocated) continue;
			++allocated;
			if (handles[i].Target != nodes[i] || ((Node)GCHandle.FromIntPtr(GCHandle.ToIntPtr(handles[i])).Target!).Value != i) ++wrong;
		}
		Console.WriteLine(allocated + " " + wrong);

		int same = 0;
		for (int i = 0; i != 200; ++i)
		{
			for (int j = i + 1; j != 200; ++j)
			{
				if (handles[i].IsAllocated && handles[j].IsAllocated && handles[i] == handles[j]) ++same;
			}
		}
		Console.WriteLine(same);

		// the handles are what keeps the objects alive
		for (int i = 0; i != 200; ++i) nodes[i] = null!;
		GC.Collect();
		long sum = 0;
		for (int i = 0; i != 200; ++i)
		{
			if (handles[i].IsAllocated && (i & 1) == 0)
			{
				sum += ((Node)handles[i].Target!).Value;
			}
		}
		Console.WriteLine(sum);
		for (int i = 0; i != 200; ++i)
		{
			if (handles[i].IsAllocated) handles[i].Free();
		}
	}

	// ---- WeakReference ----

	private static readonly Node s_kept = new Node(77);

	private static void WeakReferences()
	{
		Section("WeakReference");

		WeakReference weak = new WeakReference(s_kept);
		Console.WriteLine(weak.IsAlive + " " + (weak.Target == s_kept) + " " + weak.TrackResurrection + " " + new WeakReference(s_kept, true).TrackResurrection);
		weak.Target = "other";
		Console.WriteLine((string)weak.Target!);
		weak.Target = null;
		Console.WriteLine(weak.IsAlive + " " + (weak.Target == null));
		Console.WriteLine(new WeakReference(null).IsAlive);

		WeakReference<Node> typed = new WeakReference<Node>(s_kept);
		Console.WriteLine(typed.TryGetTarget(out Node? target) + " " + (target == s_kept) + " " + target!.Value);
		Node other = new Node(78);
		typed.SetTarget(other);
		Console.WriteLine(typed.TryGetTarget(out target) + " " + target!.Value + " " + other.Value);
		typed.SetTarget(null!);
		Console.WriteLine(typed.TryGetTarget(out target) + " " + (target == null));
		Console.WriteLine(new WeakReference<string>("text", true).TryGetTarget(out string? text) + " " + text);
	}

	// ---- HashCode ----

	private static void HashCodes()
	{
		Section("HashCode");

		// the values are not the same in .NET (random seed), their properties are
		Console.WriteLine(HashCode.Combine(1) == HashCode.Combine(1));
		Console.WriteLine(HashCode.Combine(1, 2) == HashCode.Combine(1, 2));
		Console.WriteLine(HashCode.Combine(1, 2) != HashCode.Combine(2, 1));
		Console.WriteLine(HashCode.Combine(1) != HashCode.Combine(2));
		Console.WriteLine(HashCode.Combine(1) != 1);
		Console.WriteLine(HashCode.Combine("a", 1.5, 'c') == HashCode.Combine("a", 1.5, 'c'));
		Console.WriteLine(HashCode.Combine("a", 1.5, 'c') != HashCode.Combine("a", 1.5, 'd'));
		Console.WriteLine(HashCode.Combine<string?>(null) == HashCode.Combine(0));
		Console.WriteLine(HashCode.Combine<string?, object?>(null, null) == HashCode.Combine(0, 0));
		Console.WriteLine(HashCode.Combine(new Point(1, 2)) == HashCode.Combine(33));

		// Combine is the same as adding the values one by one
		int[] expected =
		{
			HashCode.Combine(1),
			HashCode.Combine(1, 2),
			HashCode.Combine(1, 2, 3),
			HashCode.Combine(1, 2, 3, 4),
			HashCode.Combine(1, 2, 3, 4, 5),
			HashCode.Combine(1, 2, 3, 4, 5, 6),
			HashCode.Combine(1, 2, 3, 4, 5, 6, 7),
			HashCode.Combine(1, 2, 3, 4, 5, 6, 7, 8)
		};

		int different = 0;
		int equalNeighbours = 0;
		for (int count = 1; count <= 8; ++count)
		{
			HashCode hash = new HashCode();
			for (int i = 1; i <= count; ++i) hash.Add(i);
			if (hash.ToHashCode() != expected[count - 1]) ++different;
			if (hash.ToHashCode() != hash.ToHashCode()) ++different;
			if (count > 1 && expected[count - 1] == expected[count - 2]) ++equalNeighbours;
		}
		Console.WriteLine(different + " " + equalNeighbours);

		// more than eight values, of mixed types and null
		HashCode first = new HashCode();
		HashCode second = new HashCode();
		for (int i = 0; i != 23; ++i)
		{
			first.Add(i * 7);
			second.Add(i * 7);
		}
		first.Add("text");
		second.Add("text");
		first.Add<string?>(null);
		second.Add<string?>(null);
		first.Add(2.5);
		second.Add(2.5);
		Console.WriteLine(first.ToHashCode() == second.ToHashCode());
		second.Add(1);
		Console.WriteLine(first.ToHashCode() != second.ToHashCode());
		Console.WriteLine(new HashCode().ToHashCode() == new HashCode().ToHashCode());

		// the hash codes are spread: few collisions in the lower bits for values that count up
		int[] buckets = new int[64];
		for (int i = 0; i != 6400; ++i) ++buckets[HashCode.Combine(i) & 63];
		int smallest = int.MaxValue;
		int largest = 0;
		for (int i = 0; i != 64; ++i)
		{
			if (buckets[i] < smallest) smallest = buckets[i];
			if (buckets[i] > largest) largest = buckets[i];
		}
		Console.WriteLine((smallest > 50) + " " + (largest < 150));
	}

	// ---- small types ----

	private static int s_events;

	private static void OnEvent(object? sender, EventArgs e) => s_events += e == EventArgs.Empty ? 1 : 100;

	private static void OnCancel(object? sender, CancelEventArgs e) => e.Cancel = !e.Cancel;

	private sealed class TextEventArgs : EventArgs
	{
		public readonly string Text;
		public TextEventArgs(string text) { Text = text; }
	}

	private static void SmallTypes()
	{
		Section("small types");

		// events
		Console.WriteLine((EventArgs.Empty != null) + " " + (EventArgs.Empty == EventArgs.Empty));
		EventHandler handler = OnEvent;
		handler(null, EventArgs.Empty);
		handler("sender", new EventArgs());
		Console.WriteLine(s_events);

		string received = "";
		EventHandler<TextEventArgs> typed = (sender, e) => received += (string)sender! + ":" + e.Text + " ";
		typed("a", new TextEventArgs("first"));
		typed("b", new TextEventArgs("second"));
		Console.WriteLine(received);

		EventHandler<int> numbers = (sender, e) => s_events += e;
		numbers(null, 1000);
		Console.WriteLine(s_events);

		CancelEventArgs cancel = new CancelEventArgs();
		Console.WriteLine(cancel.Cancel + " " + new CancelEventArgs(true).Cancel + " " + (cancel is EventArgs));
		CancelEventHandler cancelHandler = OnCancel;
		cancelHandler(null, cancel);
		Console.WriteLine(cancel.Cancel);
		cancel.Cancel = false;
		Console.WriteLine(cancel.Cancel);

		// exceptions of native code
		Console.WriteLine(new DllNotFoundException().Message);
		Console.WriteLine(new DllNotFoundException("no library").Message);
		Console.WriteLine(new EntryPointNotFoundException().Message);
		Console.WriteLine(new EntryPointNotFoundException("no function", new Exception("inner")).InnerException!.Message);
		Console.WriteLine(new TypeLoadException().Message);
		Console.WriteLine(new MarshalDirectiveException().Message);
		Exception missing = new DllNotFoundException();
		Console.WriteLine((missing is TypeLoadException) + " " + (missing is SystemException) + " " + (new EntryPointNotFoundException() is TypeLoadException));

		ExternalException external = new ExternalException();
		Console.WriteLine(external.Message + " " + external.ErrorCode + " " + external.HResult);
		external = new ExternalException("failed", unchecked((int)0x80070057));
		Console.WriteLine(external.Message + " " + external.ErrorCode + " " + external.HResult + " " + (external is SystemException));
		Console.WriteLine(new ExternalException("with inner", new Exception("cause")).InnerException!.Message);

		COMException com = new COMException();
		Console.WriteLine(com.Message + " " + com.ErrorCode);
		com = new COMException("com failed", unchecked((int)0x80004002));
		Console.WriteLine(com.Message + " " + com.ErrorCode + " " + (com is ExternalException));
		SEHException seh = new SEHException();
		Console.WriteLine(seh.Message + " " + seh.ErrorCode + " " + seh.CanResume() + " " + (seh is ExternalException));

		Win32Exception win32 = new Win32Exception(5, "denied");
		Console.WriteLine(win32.NativeErrorCode + " " + win32.Message + " " + win32.ErrorCode + " " + (win32 is ExternalException));
		Console.WriteLine(new Win32Exception(1234567).NativeErrorCode);

		// the constructors without an error code take the one of the last native call; it is set again
		// every time, because .NET itself makes native calls that change it
		Marshal.SetLastPInvokeError(87);
		int fromLastError = new Win32Exception().NativeErrorCode;
		Marshal.SetLastPInvokeError(88);
		Win32Exception withMessage = new Win32Exception("text");
		Marshal.SetLastPInvokeError(89);
		Win32Exception withInner = new Win32Exception("outer", new Exception("inner"));
		Marshal.SetLastPInvokeError(0);
		Console.WriteLine(fromLastError + " " + withMessage.NativeErrorCode + " " + withMessage.Message + " " + withInner.NativeErrorCode + " " + withInner.Message + " " + withInner.InnerException!.Message);

		try
		{
			throw new COMException("thrown", 42);
		}
		catch (ExternalException e)
		{
			Console.WriteLine("caught " + e.Message + " " + e.ErrorCode);
		}

		// AppContext
		Console.WriteLine(AppContext.TryGetSwitch("IL2X.Tests.NoSuchSwitch", out bool enabled) + " " + enabled);
		AppContext.SetSwitch("IL2X.Tests.Switch", true);
		Console.WriteLine(AppContext.TryGetSwitch("IL2X.Tests.Switch", out enabled) + " " + enabled);
		AppContext.SetSwitch("IL2X.Tests.Switch", false);
		Console.WriteLine(AppContext.TryGetSwitch("IL2X.Tests.Switch", out enabled) + " " + enabled);
		for (int i = 0; i != 10; ++i) AppContext.SetSwitch("IL2X.Tests.Switch" + i, (i & 1) == 0);
		Console.WriteLine(AppContext.TryGetSwitch("IL2X.Tests.Switch8", out enabled) + " " + enabled + " " + AppContext.TryGetSwitch("IL2X.Tests.Switch9", out enabled) + " " + enabled);
		Console.WriteLine(Thrown(() => AppContext.TryGetSwitch(null!, out bool value)));
		Console.WriteLine(Thrown(() => AppContext.TryGetSwitch("", out bool value)));
		Console.WriteLine(AppContext.GetData("IL2X.Tests.NoSuchData") == null);

		// the directory of the program ends with a separator
		string directory = AppContext.BaseDirectory;
		Console.WriteLine(directory.Length > 1 && (directory[directory.Length - 1] == '/' || directory[directory.Length - 1] == '\\'));
		Console.WriteLine(directory == AppContext.BaseDirectory);

		// SafeHandle
		CountingHandle safe = new CountingHandle(new IntPtr(5));
		Console.WriteLine(safe.IsInvalid + " " + safe.IsClosed + " " + safe.DangerousGetHandle());
		bool added = false;
		safe.DangerousAddRef(ref added);
		Console.WriteLine(added);
		safe.Dispose();
		Console.WriteLine(safe.IsClosed + " " + CountingHandle.Released);
		safe.Dispose();
		safe.DangerousRelease();
		Console.WriteLine(safe.IsClosed + " " + CountingHandle.Released);
		Console.WriteLine(Thrown(() => { bool again = false; safe.DangerousAddRef(ref again); }));
		Console.WriteLine(Thrown(() => safe.DangerousRelease()));

		using (CountingHandle used = new CountingHandle(new IntPtr(6)))
		{
			Console.WriteLine(used.IsClosed);
		}
		Console.WriteLine(CountingHandle.Released);
		new CountingHandle(IntPtr.Zero).Close();
		Console.WriteLine(CountingHandle.Released);
		CountingHandle abandoned = new CountingHandle(new IntPtr(7));
		abandoned.SetHandleAsInvalid();
		abandoned.Dispose();
		Console.WriteLine(abandoned.IsClosed + " " + CountingHandle.Released);
	}

	private sealed class CountingHandle : SafeHandle
	{
		public static int Released;

		public CountingHandle(IntPtr value) : base(IntPtr.Zero, true)
		{
			SetHandle(value);
		}

		public override bool IsInvalid => handle == IntPtr.Zero;

		protected override bool ReleaseHandle()
		{
			++Released;
			return true;
		}
	}

	// ---- RuntimeInformation ----

	private static void RuntimeInfo()
	{
		Section("RuntimeInformation");

		// which system this is must not show in the output: exactly one of the platforms it can be built for
		int platforms = 0;
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) ++platforms;
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) ++platforms;
		if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) ++platforms;
		if (RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD)) ++platforms;
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Create("BROWSER"))) ++platforms;
		Console.WriteLine(platforms);
		Console.WriteLine(RuntimeInformation.IsOSPlatform(OSPlatform.Create("IL2X-NO-SUCH-SYSTEM")));
		Console.WriteLine(RuntimeInformation.IsOSPlatform(OSPlatform.Windows) == RuntimeInformation.IsOSPlatform(OSPlatform.Create("windows")));
		Console.WriteLine(RuntimeInformation.IsOSPlatform(OSPlatform.Windows) == (Marshal.StringToHGlobalAuto(null) == IntPtr.Zero && System.IO.Path.DirectorySeparatorChar == '\\'));

		Console.WriteLine(OSPlatform.Windows + " " + OSPlatform.Linux + " " + OSPlatform.OSX + " " + OSPlatform.FreeBSD + " " + OSPlatform.Create("Custom"));
		Console.WriteLine((OSPlatform.Windows == OSPlatform.Create("WINDOWS")) + " " + (OSPlatform.Windows == OSPlatform.Create("windows")) + " " + (OSPlatform.Windows != OSPlatform.Linux) + " " + OSPlatform.OSX.Equals(OSPlatform.Create("osx")) + " " + OSPlatform.OSX.Equals((object)OSPlatform.Linux) + " " + OSPlatform.Linux.Equals("LINUX"));
		Console.WriteLine(OSPlatform.Create("abc").GetHashCode() == OSPlatform.Create("ABC").GetHashCode());
		Console.WriteLine(Thrown(() => OSPlatform.Create(null!)));
		Console.WriteLine(Thrown(() => OSPlatform.Create("")));

		Architecture architecture = RuntimeInformation.ProcessArchitecture;
		bool is64 = architecture == Architecture.X64 || architecture == Architecture.Arm64 || architecture == Architecture.S390x || architecture == Architecture.LoongArch64 || architecture == Architecture.Ppc64le || architecture == Architecture.RiscV64;
		Console.WriteLine(is64 == (sizeof(void*) == 8));
		Console.WriteLine((int)Architecture.X86 + " " + (int)Architecture.X64 + " " + (int)Architecture.Arm + " " + (int)Architecture.Arm64 + " " + (int)Architecture.Wasm + " " + (int)Architecture.S390x + " " + (int)Architecture.LoongArch64 + " " + (int)Architecture.Armv6 + " " + (int)Architecture.Ppc64le + " " + (int)Architecture.RiscV64);

		Console.WriteLine((RuntimeInformation.OSDescription.Length > 0) + " " + (RuntimeInformation.FrameworkDescription.Length > 0) + " " + (RuntimeInformation.RuntimeIdentifier.Length > 0));
		Console.WriteLine((Environment.Is64BitProcess == (sizeof(void*) == 8)) + " " + (Environment.Is64BitOperatingSystem || !Environment.Is64BitProcess));

		// environment variables: which ones there are depends on the machine, so only what holds everywhere is printed
		Console.WriteLine((Environment.GetEnvironmentVariable("IL2X_NO_SUCH_VARIABLE") == null) + " " + Thrown(() => Environment.GetEnvironmentVariable(null!)));
		string? path = Environment.GetEnvironmentVariable("PATH");
		Console.WriteLine(!RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || (path != null && path.Length > 0 && path == Environment.GetEnvironmentVariable("Path")));

		// OperatingSystem agrees with RuntimeInformation; the version depends on the machine
		Console.WriteLine((OperatingSystem.IsWindows() == RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) + " " + (OperatingSystem.IsLinux() == RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) + " " + (OperatingSystem.IsMacOS() == RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) + " " + (OperatingSystem.IsOSPlatform("windows") == OperatingSystem.IsWindows()) + " " + OperatingSystem.IsOSPlatform("IL2X-NO-SUCH-SYSTEM"));
		OperatingSystem system = Environment.OSVersion;
		Console.WriteLine((system.Platform == PlatformID.Win32NT) == OperatingSystem.IsWindows());
		Console.WriteLine(system.ToString() == system.VersionString && system.VersionString.EndsWith(system.Version.ToString()));
		Console.WriteLine(!OperatingSystem.IsWindows() || (system.Version.Major >= 6 && OperatingSystem.IsWindowsVersionAtLeast(6) && !OperatingSystem.IsWindowsVersionAtLeast(1000)));
		Console.WriteLine(new OperatingSystem(PlatformID.Unix, new Version(6, 8, 0, 45)) + " | " + new OperatingSystem(PlatformID.Win32NT, new Version(10, 0, 19045, 0)));
		Console.WriteLine(Environment.Version.Major > 0);
	}

	// ---- Random ----

	/// <summary>Draws from every method and prints the numbers: they are the ones .NET returns for the seed.</summary>
	private static void RandomSeeded()
	{
		Section("Random seeded");
		int[] seeds = { 0, 1, 42, -42, 12345, int.MaxValue, int.MinValue, -1 };

		foreach (int seed in seeds)
		{
			Random random = new Random(seed);
			Console.WriteLine("seed " + seed);
			Console.WriteLine(random.Next() + " " + random.Next() + " " + random.Next() + " " + random.Next() + " " + random.Next());
			Console.WriteLine(random.Next(10) + " " + random.Next(1000) + " " + random.Next(int.MaxValue) + " " + random.Next(1) + " " + random.Next(0) + " " + random.Next(7));
			Console.WriteLine(random.Next(5, 10) + " " + random.Next(-100, 100) + " " + random.Next(-5, -5) + " " + random.Next(0, int.MaxValue) + " " + random.Next(-1000000, 0));

			// ranges of more than int.MaxValue numbers take two numbers of the generator
			Console.WriteLine(random.Next(int.MinValue, int.MaxValue) + " " + random.Next(-1, int.MaxValue) + " " + random.Next(int.MinValue, 0) + " " + random.Next(-2000000000, 2000000000) + " " + random.Next(int.MinValue, 1));

			Console.WriteLine(BitConverter.DoubleToInt64Bits(random.NextDouble()) + " " + BitConverter.DoubleToInt64Bits(random.NextDouble()) + " " + BitConverter.SingleToInt32Bits(random.NextSingle()) + " " + BitConverter.SingleToInt32Bits(random.NextSingle()));
			Console.WriteLine(random.NextDouble() + " " + random.NextSingle());

			Console.WriteLine(random.NextInt64() + " " + random.NextInt64() + " " + random.NextInt64(1000) + " " + random.NextInt64(1L << 40) + " " + random.NextInt64(long.MaxValue) + " " + random.NextInt64(1) + " " + random.NextInt64(0));
			Console.WriteLine(random.NextInt64(-5, 5) + " " + random.NextInt64(long.MinValue, long.MaxValue) + " " + random.NextInt64(-1, long.MaxValue) + " " + random.NextInt64(7, 7) + " " + random.NextInt64(7, 8) + " " + random.NextInt64(1L << 32, (1L << 32) + 3) + " " + random.NextInt64(long.MinValue, 0));

			byte[] bytes = new byte[12];
			random.NextBytes(bytes);
			Console.WriteLine(Join(bytes));
			random.NextBytes(bytes.AsSpan(2, 5));
			Console.WriteLine(Join(bytes));
			random.NextBytes(new byte[0]);
			random.NextBytes(Span<byte>.Empty);
			Console.WriteLine(random.Next());
		}

		// long runs: every method many times, mixed
		foreach (int seed in new[] { 7, 20240229, -987654321 })
		{
			Random random = new Random(seed);
			uint hash = 2166136261u;
			byte[] buffer = new byte[37];
			for (int i = 0; i != 5000; ++i)
			{
				switch (i % 10)
				{
					case 0: hash = Hash(hash, (uint)random.Next()); break;
					case 1: hash = Hash(hash, (uint)random.Next(i + 1)); break;
					case 2: hash = Hash(hash, (uint)random.Next(-i, i * 3 + 1)); break;
					case 3: hash = Hash(hash, (uint)random.Next(int.MinValue + i, int.MaxValue - i)); break;
					case 4: hash = Hash(hash, (ulong)BitConverter.DoubleToInt64Bits(random.NextDouble())); break;
					case 5: hash = Hash(hash, (uint)BitConverter.SingleToInt32Bits(random.NextSingle())); break;
					case 6: hash = Hash(hash, (ulong)random.NextInt64()); break;
					case 7: hash = Hash(hash, (ulong)random.NextInt64((long)i * 1000000007L + 1)); break;
					case 8: hash = Hash(hash, (ulong)random.NextInt64(-(long)i * 123456789012L, (long)i * 98765432109L + 1)); break;
					default:
						if ((i & 16) == 0) random.NextBytes(buffer); else random.NextBytes(buffer.AsSpan(0, i % 37));
						foreach (byte value in buffer) hash = Hash(hash, value);
						break;
				}
			}
			Console.WriteLine(seed + ": " + hash + " " + random.Next());
		}

		// the same seed gives the same numbers, and the numbers stay inside their range
		Random a = new Random(99);
		Random b = new Random(99);
		int different = 0;
		int outside = 0;
		for (int i = 0; i != 1000; ++i)
		{
			int value = a.Next(-10, 10);
			if (value != b.Next(-10, 10)) ++different;
			if (value < -10 || value >= 10) ++outside;
			double sample = a.NextDouble();
			if (sample != b.NextDouble()) ++different;
			if (sample < 0 || sample >= 1) ++outside;
			float single = a.NextSingle();
			if (single != b.NextSingle()) ++different;
			if (single < 0 || single >= 1) ++outside;
			long large = a.NextInt64(-5, 6);
			if (large != b.NextInt64(-5, 6)) ++different;
			if (large < -5 || large >= 6) ++outside;
		}
		Console.WriteLine(different + " " + outside);

		// shuffling and picking
		Random shuffler = new Random(2024);
		int[] deck = new int[20];
		for (int i = 0; i != deck.Length; ++i) deck[i] = i;
		shuffler.Shuffle(deck);
		Console.WriteLine(Join(deck));
		shuffler.Shuffle(deck.AsSpan(5, 10));
		Console.WriteLine(Join(deck));
		shuffler.Shuffle(new int[0]);
		shuffler.Shuffle(new int[1]);
		string[] names = { "ada", "bob", "cy", "dee", "eve" };
		shuffler.Shuffle(names);
		Console.WriteLine(Join(names));

		// a power of two of choices takes one byte per item, everything else one number
		Console.WriteLine(Join(shuffler.GetItems(new[] { "a", "b", "c", "d" }, 12)));
		Console.WriteLine(Join(shuffler.GetItems(new[] { "a", "b", "c", "d", "e" }, 12)));
		Console.WriteLine(Join(shuffler.GetItems(new[] { 10, 20, 30 }, 15)));
		Console.WriteLine(Join(shuffler.GetItems(new ReadOnlySpan<int>(new[] { 1, 2 }), 20)));
		Console.WriteLine(Join(shuffler.GetItems(new[] { 5 }, 4)));
		Console.WriteLine(shuffler.GetItems(new[] { 1, 2, 3 }, 0).Length);
		int[] picked = new int[7];
		shuffler.GetItems(new ReadOnlySpan<int>(new[] { 100, 200, 300, 400, 500, 600, 700, 800 }), picked);
		Console.WriteLine(Join(picked));

		int[] choices = new int[256];
		for (int i = 0; i != choices.Length; ++i) choices[i] = i * 3;
		uint pickedHash = 2166136261u;
		foreach (int value in shuffler.GetItems(choices, 1500)) pickedHash = Hash(pickedHash, (uint)value);
		foreach (int value in shuffler.GetItems(new ReadOnlySpan<int>(choices, 0, 255), 1500)) pickedHash = Hash(pickedHash, (uint)value);
		choices = new int[512];
		for (int i = 0; i != choices.Length; ++i) choices[i] = i * 5;
		foreach (int value in shuffler.GetItems(choices, 700)) pickedHash = Hash(pickedHash, (uint)value);
		Console.WriteLine(pickedHash + " " + shuffler.Next());

		Console.WriteLine(Thrown(() => new Random(1).Next(-1)));
		Console.WriteLine(Thrown(() => new Random(1).Next(2, 1)));
		Console.WriteLine(Thrown(() => new Random(1).NextInt64(-1)));
		Console.WriteLine(Thrown(() => new Random(1).NextInt64(2, 1)));
		Console.WriteLine(Thrown(() => new Random(1).NextBytes((byte[])null!)));
		Console.WriteLine(Thrown(() => new Random(1).Shuffle((int[])null!)));
		Console.WriteLine(Thrown(() => new Random(1).GetItems((int[])null!, 1)));
		Console.WriteLine(Thrown(() => new Random(1).GetItems(new int[0], 1)));
		Console.WriteLine(Thrown(() => new Random(1).GetItems(new[] { 1 }, -1)));
	}

	/// <summary>Halves every sample: the methods built on Sample() change with it.</summary>
	private sealed class HalfRandom : Random
	{
		public HalfRandom(int seed) : base(seed) { }
		protected override double Sample() => base.Sample() / 2;
	}

	/// <summary>Replaces the numbers: the methods built on Next() change with them.</summary>
	private sealed class CountingRandom : Random
	{
		private int _next;
		public CountingRandom(int seed) : base(seed) { }
		public override int Next() => ++_next;
		public override int Next(int maxValue) => maxValue / 2;
	}

	/// <summary>Not random at all, with the constructor that has no seed.</summary>
	private sealed class FixedRandom : Random
	{
		protected override double Sample() => 0.25;
	}

	private static void RandomDerived()
	{
		Section("Random derived");

		// a derived class that changes nothing returns the numbers of the seed
		Random plain = new Random(321);
		Random half = new HalfRandom(321);
		Console.WriteLine(plain.Next() + " " + half.Next());
		Console.WriteLine(plain.Next(1000) + " " + half.Next(1000));
		Console.WriteLine(plain.Next(-500, 500) + " " + half.Next(-500, 500));
		Console.WriteLine(plain.Next(int.MinValue, int.MaxValue) + " " + half.Next(int.MinValue, int.MaxValue));
		Console.WriteLine(BitConverter.DoubleToInt64Bits(plain.NextDouble()) + " " + BitConverter.DoubleToInt64Bits(half.NextDouble()));
		Console.WriteLine(BitConverter.SingleToInt32Bits(plain.NextSingle()) + " " + BitConverter.SingleToInt32Bits(half.NextSingle()));
		Console.WriteLine(plain.NextInt64() + " " + half.NextInt64());
		Console.WriteLine(plain.NextInt64(1000000) + " " + half.NextInt64(1000000));
		Console.WriteLine(plain.NextInt64(-1000000, 1000000) + " " + half.NextInt64(-1000000, 1000000));
		byte[] plainBytes = new byte[6];
		byte[] halfBytes = new byte[6];
		plain.NextBytes(plainBytes);
		half.NextBytes(halfBytes);
		Console.WriteLine(Join(plainBytes) + " " + Join(halfBytes));
		plain.NextBytes(plainBytes.AsSpan());
		half.NextBytes(halfBytes.AsSpan());
		Console.WriteLine(Join(plainBytes) + " " + Join(halfBytes));

		Random counting = new CountingRandom(5);
		Console.WriteLine(counting.Next() + " " + counting.Next() + " " + counting.Next(100) + " " + counting.Next(10, 20) + " " + counting.NextInt64() + " " + counting.NextInt64(1000) + " " + counting.NextInt64(-8, 8));
		byte[] countingBytes = new byte[5];
		counting.NextBytes(countingBytes.AsSpan());
		Console.WriteLine(Join(countingBytes));
		counting.NextBytes(countingBytes);
		Console.WriteLine(Join(countingBytes));
		Console.WriteLine(BitConverter.DoubleToInt64Bits(counting.NextDouble()));
		int[] order = { 1, 2, 3, 4, 5, 6 };
		counting.Shuffle(order);
		Console.WriteLine(Join(order));
		Console.WriteLine(Join(counting.GetItems(new[] { 1, 2, 3, 4, 5 }, 4)) + " " + Join(counting.GetItems(new[] { 1, 2, 3, 4 }, 4)));

		Random constant = new FixedRandom();
		Console.WriteLine(constant.Next(100) + " " + constant.Next(10, 20) + " " + constant.NextDouble() + " " + constant.NextSingle() + " " + constant.Next(-100, 100) + " " + constant.NextInt64(4) + " " + constant.NextInt64(-8, 8));
		int inRange = 0;
		for (int i = 0; i != 100; ++i)
		{
			int value = constant.Next();
			if (value >= 0 && value < int.MaxValue) ++inRange;
		}
		Console.WriteLine(inRange);
	}

	/// <summary>Generators without a seed: nothing about their numbers is fixed but the ranges.</summary>
	private static void RandomUnseeded()
	{
		Section("Random unseeded");
		Random[] generators = { new Random(), new Random(), Random.Shared };

		foreach (Random random in generators)
		{
			int outside = 0;
			int[] counts = new int[10];
			long sum = 0;
			double sampleSum = 0;
			for (int i = 0; i != 20000; ++i)
			{
				int value = random.Next(10);
				if (value < 0 || value >= 10) ++outside; else ++counts[value];

				value = random.Next(-50, 50);
				if (value < -50 || value >= 50) ++outside;
				sum += value;

				value = random.Next();
				if (value < 0 || value == int.MaxValue) ++outside;

				double sample = random.NextDouble();
				if (!(sample >= 0 && sample < 1)) ++outside;
				sampleSum += sample;

				float single = random.NextSingle();
				if (!(single >= 0 && single < 1)) ++outside;

				long large = random.NextInt64();
				if (large < 0 || large == long.MaxValue) ++outside;
				large = random.NextInt64(1000);
				if (large < 0 || large >= 1000) ++outside;
				large = random.NextInt64(-(1L << 40), 1L << 40);
				if (large < -(1L << 40) || large >= 1L << 40) ++outside;
			}

			// every value occurs about as often as the others, and the averages are in the middle
			int rare = 0;
			foreach (int count in counts)
			{
				if (count < 1600 || count > 2400) ++rare;
			}
			Console.WriteLine(outside + " " + rare + " " + (sum > -40000 && sum < 20000) + " " + (sampleSum > 9500 && sampleSum < 10500));

			Console.WriteLine(random.Next(0) + " " + random.Next(1) + " " + random.Next(5, 5) + " " + random.Next(5, 6) + " " + random.NextInt64(0) + " " + random.NextInt64(3, 4));

			// the whole range of int is reached
			bool negative = false;
			bool large31 = false;
			for (int i = 0; i != 200; ++i)
			{
				int value = random.Next(int.MinValue, int.MaxValue);
				if (value < 0) negative = true;
				if (value > 1 << 30) large31 = true;
			}
			Console.WriteLine(negative + " " + large31);

			byte[] bytes = new byte[67];
			random.NextBytes(bytes);
			int zeros = 0;
			foreach (byte value in bytes)
			{
				if (value == 0) ++zeros;
			}
			byte[] more = new byte[67];
			random.NextBytes(more.AsSpan(1, 65));
			Console.WriteLine((zeros < 10) + " " + !bytes.AsSpan().SequenceEqual(more) + " " + more[0] + " " + more[66]);

			int[] deck = new int[50];
			for (int i = 0; i != deck.Length; ++i) deck[i] = i;
			random.Shuffle(deck);
			int deckSum = 0;
			int inPlace = 0;
			for (int i = 0; i != deck.Length; ++i)
			{
				deckSum += deck[i];
				if (deck[i] == i) ++inPlace;
			}
			Console.WriteLine(deckSum + " " + (inPlace < 25));

			int[] items = random.GetItems(new[] { 3, 5, 7 }, 100);
			int odd = 0;
			foreach (int item in items)
			{
				if (item == 3 || item == 5 || item == 7) ++odd;
			}
			Console.WriteLine(items.Length + " " + odd);
		}

		// generators without a seed differ from each other
		Random first = new Random();
		Random second = new Random();
		Console.WriteLine(first.NextInt64() != second.NextInt64() || first.NextInt64() != second.NextInt64());
		Console.WriteLine(Random.Shared == Random.Shared);
		Console.WriteLine(Thrown(() => Random.Shared.Next(-1)));
		Console.WriteLine(Thrown(() => new Random().Next(3, 2)));
	}

	// ---- Debug, Trace, Debugger ----

	private static int s_evaluated;

	private static bool Evaluated()
	{
		++s_evaluated;
		return true;
	}

	private static void Diagnostics(string[] args)
	{
		Section("Diagnostics");

		// nothing of this is written to the standard output
		Debug.Assert(true);
		Debug.Assert(Evaluated(), "message");
		Debug.Assert(args != null, "message", "detail");
		Debug.WriteLine("Debug.WriteLine");
		Debug.Write("Debug.Write");
		Debug.Write("\n");
		Debug.WriteLine((object)42);
		Debug.WriteLine("message", "category");
		Debug.WriteLineIf(false, "not written");
		Debug.WriteIf(true, "written\n");
		Debug.Print("Debug.Print");
		Debug.Indent();
		Debug.WriteLine("indented");
		Debug.Unindent();
		Debug.Flush();
		Console.WriteLine(s_evaluated + " " + Debug.IndentLevel);

		Trace.Assert(Evaluated());
		Trace.Assert(Evaluated(), "message");
		Trace.WriteLine("Trace.WriteLine");
		Trace.Write("Trace.Write\n");
		Trace.TraceInformation("information");
		Trace.TraceWarning("warning");
		Trace.TraceError("error");
		Trace.WriteLineIf(Evaluated(), "written");
		Trace.Flush();
		Console.WriteLine(s_evaluated);

		// without a debugger .NET would ask the system for one
		if (Debugger.IsAttached) Debugger.Break();
		Debugger.Log(0, "category", "message");
		Console.WriteLine(Debugger.IsAttached + " " + Debugger.IsLogging());

		Console.WriteLine("done");

		// The test runner passes an argument: the assertion fails, which ends the program with exit code 255.
		if (args!.Length != 0)
		{
			Debug.Assert(args.Length == 0, "Expected failure of the Interop test.", "The program was given an argument.");
			Console.WriteLine("not reached");
		}
	}
}
