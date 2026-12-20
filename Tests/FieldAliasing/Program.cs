using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Fields that are read and written in more than one way.
//
// A compiler that keeps a field in a register across a write has to know that the write went somewhere
// else. Two fields of different types of an ordinary class never share a byte, so a write to one leaves
// the other alone. That is not true where the program lays the fields out itself (explicit layout), and
// it says nothing about a write through a 'ref', a span or a pointer, which can go to any field whatever
// its type.
//
// Each method below is a loop that writes some bytes one way and reads the same bytes another way, and
// nothing else. A compiler that takes the two for different memory reads the value once, before the
// loop, and the sum shows it.
internal static unsafe class Program
{
	private const int Count = 1000;

	// ---- the fields of a struct with explicit layout overlap ----

	[StructLayout(LayoutKind.Explicit)]
	private struct Overlap
	{
		[FieldOffset(0)] public int Bits;
		[FieldOffset(0)] public float Number;
		[FieldOffset(0)] public long Wide;
		[FieldOffset(0)] public byte Low;
		[FieldOffset(4)] public short Upper;
		[FieldOffset(8)] public double Next;
		[FieldOffset(8)] public ulong NextBits;
	}

	private sealed class Holder
	{
		public long Before;
		public Overlap Value;
		public double After;
	}

	// ---- ordinary classes ----

	private class Plain
	{
		public int Count;
		public float Scale;
		public long Total;
		public double Mean;
		public short Small;
		public bool Flag;
		public char Letter;
		public int[]? Data;
		public string? Name;
		public nint Handle;
		public Color Color;
	}

	private sealed class Derived : Plain
	{
		public int More;
		public float Extra;
	}

	private enum Color
	{
		Red = 1,
		Green = 2,
	}

	private sealed class Original
	{
		public int Count;
		public float Scale;
		public long Total;
	}

	// the fields of Original under other names: what code does that reaches the private fields of a class it cannot name
	private sealed class Mirror
	{
		public int First;
		public float Second;
		public long Third;
	}

	private struct Buffers
	{
		public fixed int Items[4];
		public fixed byte Bytes[8];
	}

	private sealed class Buffered
	{
		public int Length;
		public Buffers Buffers;
		public float Last;
	}

	// ---- a struct with explicit layout in an object ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InObjectNumberBits(Holder holder)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Value.Number = i;
			sum += holder.Value.Bits >> 16;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InObjectBitsNumber(Holder holder)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Value.Bits = 0x40000000 + (i << 16);
			sum += (long)(holder.Value.Number * 64);
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InObjectUpperWide(Holder holder)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Value.Upper = (short)i;
			sum += holder.Value.Wide >> 32;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InObjectWideLow(Holder holder)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Value.Wide = i;
			sum += holder.Value.Low;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InObjectNextBits(Holder holder)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Value.Next = i;
			sum += (long)(holder.Value.NextBits >> 44) & 0xff;
		}
		return sum;
	}

	// two references that can be one object
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long TwoHolders(Holder first, Holder second)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			first.Value.Number = i;
			sum += second.Value.Bits >> 16;
			second.Value.Next = i;
			sum += (long)(first.Value.NextBits >> 44) & 0xff;
			first.Value.Low = (byte)i;
			sum += second.Value.Upper + (second.Value.Bits & 0xff);
		}
		return sum;
	}

	// the fields around the struct are ordinary fields of the object
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InObjectNeighbours(Holder holder)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Before = i;
			holder.After = i;
			holder.Value.Wide = i;
			holder.Value.NextBits = (ulong)i;
			sum += holder.Before + (long)holder.After + holder.Value.Bits + (long)holder.Value.NextBits;
		}
		return sum;
	}

	// ---- the same struct behind a 'ref', in an array and in a local ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ByRefNumberBits(ref Overlap overlap)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			overlap.Number = i;
			sum += overlap.Bits >> 16;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ByRefLowBits(ref Overlap overlap)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			overlap.Low = (byte)i;
			sum += overlap.Bits;
		}
		return sum;
	}

	// the struct of an object under two names: the field of the object and a 'ref' to it
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ObjectAndRef(Holder holder, ref Overlap overlap)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			holder.Value.Bits = 0x40000000 + (i << 16);
			sum += (long)(overlap.Number * 64);
			overlap.Upper = (short)i;
			sum += holder.Value.Wide >> 32;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InArray(Overlap[] values)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			values[1].Number = i;
			sum += values[1].Bits >> 16;
			values[2].Upper = (short)i;
			sum += values[2].Wide >> 32;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long InLocal()
	{
		long sum = 0;
		var value = new Overlap();
		for (int i = 1; i <= Count; i++)
		{
			value.Number = i;
			sum += value.Bits >> 16;
			value.Upper = (short)i;
			sum += value.Wide >> 32;
		}
		return sum;
	}

	// ---- a 'ref' to a field of an object, read and written as another type ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldThenRef(Plain plain, ref float number)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Count = 0x40000000 + (i << 16);
			sum += (long)(number * 64);
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long RefThenField(Plain plain, ref float number)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			number = i;
			sum += plain.Count >> 16;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FloatFieldThenRef(Plain plain, ref int bits)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Scale = i;
			sum += bits >> 16;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long RefThenDoubleField(Plain plain, ref long bits)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			bits = 0x4000000000000000L + ((long)i << 44);
			sum += (long)(plain.Mean * 256);
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long RefOfTheSameType(Plain plain, ref int count, ref long total)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			count = i;
			sum += plain.Count;
			plain.Total = i;
			sum += total;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SmallFields(Plain plain)
	{
		long sum = 0;
		ref byte flag = ref Unsafe.As<bool, byte>(ref plain.Flag);
		ref short letter = ref Unsafe.As<char, short>(ref plain.Letter);
		ref int color = ref Unsafe.As<Color, int>(ref plain.Color);
		ref byte small = ref Unsafe.As<short, byte>(ref plain.Small);
		for (int i = 1; i <= Count; i++)
		{
			flag = (byte)(i & 1);
			sum += plain.Flag ? 3 : 0;
			letter = (short)i;
			sum += plain.Letter;
			color = (i & 1) + 1;
			sum += plain.Color == Color.Green ? 5 : 0;
			small = (byte)i;
			sum += plain.Small;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long HandleAndNumber(Plain plain)
	{
		long sum = 0;
		ref nuint number = ref Unsafe.As<nint, nuint>(ref plain.Handle);
		for (int i = 1; i <= Count; i++)
		{
			number = (nuint)i;
			sum += plain.Handle;
		}
		return sum;
	}

	// a reference field under the type of another reference
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long ReferenceField(Plain plain, int[] first, int[] second)
	{
		long sum = 0;
		ref object? slot = ref Unsafe.As<int[]?, object?>(ref plain.Data);
		for (int i = 1; i <= Count; i++)
		{
			slot = (i & 1) != 0 ? first : second;
			sum += plain.Data!.Length;
		}
		return sum;
	}

	// ---- spans over fields ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long SpanThenField(Plain plain, Span<int> counts)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			counts[0] = i;
			sum += plain.Count;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldThenSpan(Plain plain, Span<int> counts)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Count = i;
			sum += counts[0];
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long BytesThenField(Plain plain, Span<byte> bytes)
	{
		long sum = 0;
		plain.Scale = 2;
		for (int i = 1; i <= Count; i++)
		{
			bytes[2] = (byte)i;
			sum += (long)(plain.Scale * 64);
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldThenHalves(Plain plain, Span<int> halves)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Total = ((long)i << 32) + 1;
			sum += halves[0] + halves[1];
		}
		return sum;
	}

	// ---- pointers to fields ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long PointerThenField(Plain plain, float* pointer)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			*pointer = i;
			sum += plain.Count >> 16;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FieldThenPointer(Plain plain, short* pointer)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Count = i;
			sum += *pointer;
		}
		return sum;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long DoubleFieldThenPointer(Plain plain, long* pointer)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Mean = i;
			sum += (*pointer >> 44) & 0xff;
		}
		return sum;
	}

	// a buffer of a fixed size in an object, through its name and through a pointer
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long FixedBuffers(Buffered buffered)
	{
		long sum = 0;
		fixed (int* items = buffered.Buffers.Items)
		fixed (byte* bytes = buffered.Buffers.Bytes)
		{
			for (int i = 1; i <= Count; i++)
			{
				buffered.Buffers.Items[1] = i;
				sum += items[1];
				*(float*)(items + 2) = i;
				sum += buffered.Buffers.Items[2] >> 16;
				bytes[3] = (byte)i;
				sum += buffered.Buffers.Bytes[3];
				buffered.Length = i;
				buffered.Last = i;
				sum += buffered.Length + (long)buffered.Last;
			}
		}
		return sum;
	}

	// ---- objects under more than one reference ----

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long TwoReferences(Plain first, Plain second)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			first.Count = i;
			sum += second.Count;
			second.Scale = i;
			sum += (long)first.Scale;
			first.Name = (i & 1) != 0 ? "odd" : "even";
			sum += second.Name == null ? 0 : second.Name.Length;
		}
		return sum;
	}

	// a class and the one it derives from: the fields of the base are the same ones through either
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long BaseAndDerived(Plain plain, Derived derived)
	{
		long sum = 0;
		for (int i = 1; i <= Count; i++)
		{
			plain.Count = i;
			sum += derived.Count;
			derived.Extra = i;
			sum += (long)Unsafe.As<Derived>(plain).Extra;
			Unsafe.As<Derived>(plain).More = i;
			sum += derived.More;
		}
		return sum;
	}

	// an object under the type of a class that has the same fields
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long MirrorClass(Original original)
	{
		long sum = 0;
		var mirror = Unsafe.As<Mirror>(original);
		for (int i = 1; i <= Count; i++)
		{
			mirror.First = i;
			sum += original.Count;
			original.Scale = i;
			sum += (long)mirror.Second;
			mirror.Third = i;
			sum += original.Total;
		}
		return sum;
	}

	// fields of different types: nothing overlaps, and the sums say that the loop still does what it says
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static long DifferentTypes(Plain from, Plain to)
	{
		long sum = 0;
		for (int i = 0; i < Count; i++)
		{
			to.Count += from.Data![i & 7];
			to.Scale += from.Count;
			to.Total += (long)to.Scale + to.Count;
			sum += to.Total;
		}
		return sum;
	}

	private static void Main()
	{
		var holder = new Holder();
		Console.WriteLine("in an object, float then int: " + InObjectNumberBits(holder));
		Console.WriteLine("in an object, int then float: " + InObjectBitsNumber(holder));
		Console.WriteLine("in an object, short then long: " + InObjectUpperWide(holder));
		Console.WriteLine("in an object, long then byte: " + InObjectWideLow(holder));
		Console.WriteLine("in an object, double then ulong: " + InObjectNextBits(holder));
		Console.WriteLine("in an object, with its neighbours: " + InObjectNeighbours(holder));
		Console.WriteLine("two references to one object: " + TwoHolders(holder, holder));
		Console.WriteLine("two references to two objects: " + TwoHolders(holder, new Holder()));

		var apart = new Overlap();
		Console.WriteLine("by reference, float then int: " + ByRefNumberBits(ref apart));
		Console.WriteLine("by reference, byte then int: " + ByRefLowBits(ref apart));
		Console.WriteLine("by reference, of an object: " + ByRefNumberBits(ref holder.Value));
		Console.WriteLine("an object and a reference into it: " + ObjectAndRef(holder, ref holder.Value));
		Console.WriteLine("an object and a reference elsewhere: " + ObjectAndRef(holder, ref apart));
		Console.WriteLine("in an array: " + InArray(new Overlap[4]));
		Console.WriteLine("in a local: " + InLocal());

		// the second name of the field comes from here, so the methods cannot see that it is the same place
		var viewed = new Plain();
		Console.WriteLine("field then ref: " + FieldThenRef(viewed, ref Unsafe.As<int, float>(ref viewed.Count)));
		Console.WriteLine("ref then field: " + RefThenField(viewed, ref Unsafe.As<int, float>(ref viewed.Count)));
		Console.WriteLine("float field then ref: " + FloatFieldThenRef(viewed, ref Unsafe.As<float, int>(ref viewed.Scale)));
		Console.WriteLine("ref then double field: " + RefThenDoubleField(viewed, ref Unsafe.As<double, long>(ref viewed.Mean)));
		Console.WriteLine("ref of the same type: " + RefOfTheSameType(viewed, ref viewed.Count, ref viewed.Total));
		Console.WriteLine("small fields: " + SmallFields(new Plain()));
		Console.WriteLine("handle and number: " + HandleAndNumber(new Plain()));
		Console.WriteLine("reference field: " + ReferenceField(new Plain(), new int[3], new int[5]));

		Console.WriteLine("span then field: " + SpanThenField(viewed, MemoryMarshal.CreateSpan(ref viewed.Count, 1)));
		Console.WriteLine("field then span: " + FieldThenSpan(viewed, MemoryMarshal.CreateSpan(ref viewed.Count, 1)));
		Console.WriteLine("bytes then field: " + BytesThenField(viewed, MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref viewed.Scale, 1))));
		Console.WriteLine("field then halves: " + FieldThenHalves(viewed, MemoryMarshal.Cast<long, int>(MemoryMarshal.CreateSpan(ref viewed.Total, 1))));

		fixed (int* count = &viewed.Count)
		fixed (double* mean = &viewed.Mean)
		{
			Console.WriteLine("pointer then field: " + PointerThenField(viewed, (float*)count));
			Console.WriteLine("field then pointer: " + FieldThenPointer(viewed, (short*)count));
			Console.WriteLine("double field then pointer: " + DoubleFieldThenPointer(viewed, (long*)mean));
		}
		Console.WriteLine("fixed buffers: " + FixedBuffers(new Buffered()));

		var plain = new Plain();
		Console.WriteLine("one object, two references: " + TwoReferences(plain, plain));
		Console.WriteLine("two objects: " + TwoReferences(plain, new Plain()));
		var derived = new Derived();
		Console.WriteLine("base and derived, one object: " + BaseAndDerived(derived, derived));
		Console.WriteLine("base and derived, two objects: " + BaseAndDerived(new Derived(), derived));
		Console.WriteLine("mirror class: " + MirrorClass(new Original()));

		var source = new Plain { Count = 3, Data = new int[] { 1, 2, 3, 4, 5, 6, 7, 8 } };
		Console.WriteLine("different types, two objects: " + DifferentTypes(source, new Plain()));
		Console.WriteLine("different types, one object: " + DifferentTypes(source, source));
	}
}
