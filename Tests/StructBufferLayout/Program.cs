using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// <summary>
/// Sequential structs laid over a byte buffer: a two-int struct nested after an int field, next to the
/// explicit-offset and Pack = 4 forms of the same fields. The printed sizes, offsets and values are the ones
/// .NET gives (PNaCl has its own expectation: 8-byte plain structs are 8-aligned there, see DOCS.md).
/// The exit code only counts inconsistencies: every size API must agree with the others and with the bytes
/// one element really takes in the buffer.
/// </summary>
internal static unsafe class Program
{
	private struct Pair
	{
		public int A;
		public int B;
	}

	private struct Outer
	{
		public int X;
		public Pair P;
		public int Y;
	}

	[StructLayout(LayoutKind.Explicit)]
	private struct ExplicitOuter
	{
		[FieldOffset(0)] public int X;
		[FieldOffset(4)] public Pair P;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	private struct PackedOuter
	{
		public int X;
		public Pair P;
	}

	private struct WithLong
	{
		public int X;
		public long L;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct Packet
	{
		public byte Kind;
		public int Value;
		public short Len;
		public long Id;
	}

	private static int Failures;

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Pair MakePair(int a) => new Pair { A = a, B = a + 1 };

	/// <summary>Locals written inside a try (volatile in C, atomics on PNaCl): whole, nested and single-field copies.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long TryLocals(int seed)
	{
		Outer outer = default;
		ExplicitOuter explicitOuter = default;
		PackedOuter packedOuter = default;
		Pair copy = default;
		try
		{
			outer.P = MakePair(seed);
			outer.Y = seed + 2;
			explicitOuter.P = MakePair(seed + 10);
			explicitOuter.X = seed + 9;
			packedOuter.P = MakePair(seed + 20);
			packedOuter.P.B = seed + 30;
			copy = explicitOuter.P;
			if (seed < 0) throw new InvalidOperationException();
		}
		catch (InvalidOperationException)
		{
			return -1;
		}
		finally
		{
			copy.A += packedOuter.P.A - (seed + 20);
		}
		return outer.P.A + outer.P.B + outer.Y + explicitOuter.X + explicitOuter.P.B + packedOuter.P.A + packedOuter.P.B + copy.A + copy.B;
	}

	private static void Show(string what, long value) => Console.WriteLine(what + " " + value);

	private static void Same(string what, long a, long b)
	{
		if (a == b) return;
		Console.WriteLine("MISMATCH " + what + " " + a + " " + b);
		++Failures;
	}

	public static int Main()
	{
		byte[] buffer = new byte[64];
		for (int i = 0; i != buffer.Length; ++i) buffer[i] = (byte)i;

		Show("sizeof Pair", sizeof(Pair));
		Show("sizeof Outer", sizeof(Outer));
		Show("sizeof ExplicitOuter", sizeof(ExplicitOuter));
		Show("sizeof PackedOuter", sizeof(PackedOuter));
		Show("sizeof WithLong", sizeof(WithLong));
		Show("Unsafe.SizeOf Outer", Unsafe.SizeOf<Outer>());
		Show("Marshal.SizeOf<T> Outer", Marshal.SizeOf<Outer>());
		Show("Marshal.SizeOf(Type) Outer", Marshal.SizeOf(typeof(Outer)));
		Show("Marshal.SizeOf(object) Outer", Marshal.SizeOf((object)new Outer()));
		Show("Cast<byte, Outer> length", MemoryMarshal.Cast<byte, Outer>(buffer.AsSpan()).Length);
		Show("Cast<byte, Pair> length", MemoryMarshal.Cast<byte, Pair>(buffer.AsSpan(4)).Length);

		fixed (byte* bytes = buffer)
		{
			Outer* outer = (Outer*)bytes;
			long consumed = (byte*)(outer + 1) - bytes;
			Show("Outer bytes consumed", consumed);
			Same("sizeof/Unsafe.SizeOf", sizeof(Outer), Unsafe.SizeOf<Outer>());
			Same("sizeof/Marshal.SizeOf<T>", sizeof(Outer), Marshal.SizeOf<Outer>());
			Same("sizeof/Marshal.SizeOf(Type)", sizeof(Outer), Marshal.SizeOf(typeof(Outer)));
			Same("sizeof/Marshal.SizeOf(object)", sizeof(Outer), Marshal.SizeOf((object)new Outer()));
			Same("sizeof/consumed", sizeof(Outer), consumed);
			Same("Cast length/consumed", MemoryMarshal.Cast<byte, Outer>(buffer.AsSpan()).Length, buffer.Length / consumed);

			Outer[] array = new Outer[2];
			fixed (Outer* elements = array) Same("array stride", (byte*)&elements[1] - (byte*)&elements[0], sizeof(Outer));
			Outer* local = stackalloc Outer[2];
			Same("stackalloc stride", (byte*)&local[1] - (byte*)&local[0], sizeof(Outer));
			Span<Outer> span = MemoryMarshal.Cast<byte, Outer>(buffer.AsSpan());
			Same("Span stride", (byte*)Unsafe.AsPointer(ref span[1]) - (byte*)Unsafe.AsPointer(ref span[0]), sizeof(Outer));
			Same("AsBytes length", MemoryMarshal.AsBytes(span).Length, span.Length * sizeof(Outer));

			Show("Outer.P offset", (byte*)&outer->P - bytes);
			Show("Outer.Y offset", (byte*)&outer->Y - bytes);
			Show("Outer.X", outer->X);
			Show("Outer.P.A", outer->P.A);
			Show("Outer.P.B", outer->P.B);
			Show("Outer.Y", outer->Y);

			ExplicitOuter* explicitOuter = (ExplicitOuter*)bytes;
			Show("ExplicitOuter.P offset", (byte*)&explicitOuter->P - bytes);
			Show("ExplicitOuter.P.B", explicitOuter->P.B);

			PackedOuter* packedOuter = (PackedOuter*)bytes;
			Show("PackedOuter.P offset", (byte*)&packedOuter->P - bytes);
			Show("PackedOuter.P.A", packedOuter->P.A);

			// a Pair at an address that is only 4 aligned
			Pair copy = *(Pair*)(bytes + 4);
			Show("Pair at +4 A", copy.A);
			Show("Pair at +4 B", copy.B);

			// the flat way to parse: each field read by itself at its .NET offset
			Show("flat Outer.P.A", *(int*)(bytes + 4));
			Show("flat Outer.Y", *(int*)(bytes + 12));
		}

		Show("try locals", TryLocals(100));

		// Pack = 1 fields at odd addresses, through a pointer into a byte buffer (never a try local: see DOCS.md)
		byte* raw = stackalloc byte[48];
		for (int i = 0; i != 48; ++i) raw[i] = (byte)(i + 1);
		Packet* packet = (Packet*)(raw + 1);
		Show("sizeof Packet", sizeof(Packet));
		Same("Packet stride", (byte*)&packet[1] - (byte*)&packet[0], sizeof(Packet));
		Show("Packet.Value offset", (byte*)&packet->Value - (byte*)packet);
		Show("Packet.Id offset", (byte*)&packet->Id - (byte*)packet);
		Show("Packet.Value", packet->Value);
		Show("Packet.Len", packet->Len);
		Show("Packet.Id", packet->Id);
		Packet saved = *packet;
		packet->Value = 0x11223344;
		packet->Len = 0x5566;
		packet->Id = 0x0102030405060708L;
		Show("Packet written Value", packet->Value);
		Show("Packet written Id", packet->Id);
		packet[1] = saved;
		Show("Packet copied Value", packet[1].Value);
		Show("Packet copied Id", packet[1].Id);
		long hash = 0;
		for (int i = 0; i != 48; ++i) hash = hash * 31 + raw[i];
		Show("Packet buffer hash", hash);

		Console.WriteLine("failures " + Failures);
		return Failures;
	}
}
