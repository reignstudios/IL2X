using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

// SSE to AVX2: the methods that read or write memory at an address (the gathers of AVX2, the masked loads and
// stores, the overloads that take a pointer where another takes a vector), and the few others IL2X did not have.
// As everywhere in this test, plain code computes each result and prints it, and the intrinsic has to agree
// where the build has its instruction set. Addresses are odd where the element type allows it: none of these
// instructions needs an aligned one.
// This file is generated (the plain code at its head is not).
internal static unsafe partial class Program
{
	private static readonly int[] places = { 5, -32, 31, -17, 2, 8, -9, 30 };

	/// <summary>The elements a gather reads: those at <paramref name="places"/>, counted from the middle of the table. A gather with fewer indices than elements leaves the rest zero.</summary>
	private static T[] Gathered<T>(T[] table, int taken, int count) where T : struct => Each(count, i => i < taken ? table[32 + places[i]] : default(T));

	/// <summary>The same with a mask: an element whose mask has the top bit clear is the one of <paramref name="source"/>.</summary>
	private static T[] Gathered<T>(T[] table, bool[] picked, T[] source, int taken, int count) where T : struct => Each(count, i => i >= taken ? default(T) : picked[i] ? table[32 + places[i]] : source[i]);

	private static T[] PickedOrZero<T>(T[] memory, bool[] picked, int count) where T : struct => Each(count, i => picked[i] ? memory[i] : default(T));

	/// <summary>MultipleSumAbsoluteDifferences: eight sums of four differences each. Bit 2 of the control moves the left bytes by four, its lowest two bits pick the four bytes of the right.</summary>
	private static ushort[] SumsOfFour(byte[] left, byte[] right, int start, int control)
	{
		int leftAt = start + ((control >> 2) & 1) * 4, rightAt = start + (control & 3) * 4;
		return Each(8, i =>
		{
			int sum = 0;
			for (int k = 0; k < 4; k++) sum += Math.Abs(left[leftAt + i + k] - right[rightAt + k]);
			return (ushort)sum;
		});
	}

	/// <summary>BitFieldExtract: <paramref name="length"/> bits of a number, from the bit <paramref name="start"/> on.</summary>
	private static ulong Bits(ulong value, int start, int length) => length >= 64 ? value >> start : (value >> start) & ((1UL << length) - 1);

	/// <summary>For the instructions that give 12 bits of a result: the lowest element is near the exact result, and the others are those of the first operand.</summary>
	private static void CheckNear12(string name, double expected, Vector128<float> actual, float[] upper)
	{
		bool kept = actual.GetElement(1) == upper[1] && actual.GetElement(2) == upper[2] && actual.GetElement(3) == upper[3];
		if (!(Math.Abs(actual.GetElement(0) - expected) <= Math.Abs(expected) / 2048) || !kept) Fail(name + " " + actual.ToString());
	}

	// the tables the gathers read, and what lies at an odd address in the array of bytes
	private static int[] tableInts;
	private static uint[] tableUInts;
	private static long[] tableLongs;
	private static ulong[] tableULongs;
	private static float[] tableFloats;
	private static double[] tableDoubles;
	private static ulong[] wideUnsigned;
	private static byte[] oddByte;
	private static sbyte[] oddSByte;
	private static short[] oddInt16;
	private static ushort[] oddUInt16;
	private static int[] oddInt32;
	private static uint[] oddUInt32;
	private static long[] oddInt64;
	private static ulong[] oddUInt64;

	private static void TestAddresses()
	{
		Console.WriteLine("---- SSE to AVX2: gathers, masked loads and stores, reading at an address ----");
		tableInts = Each(64, i => (i * 1000003) ^ 0x5A5A5A5A);
		tableUInts = Each(64, i => (uint)tableInts[i] + 0x80000000u);
		tableLongs = Each(64, i => (long)tableInts[i] * 4294967311L);
		tableULongs = Each(64, i => (ulong)tableLongs[i] ^ 0x8000000000000000UL);
		tableFloats = Each(64, i => i * 1.5f - 40.25f);
		tableDoubles = Each(64, i => i * 2.25 - 70.125);
		wideUnsigned = Each(8, i => (ulong)wm[i] * 0x9E3779B97F4A7C15UL);
		Expect("ints gathered", Gathered(tableInts, 8, 8));
		Expect("ints gathered where a mask says so", Gathered(tableInts, pickedInts, wi, 8, 8));
		Expect("uints gathered", Gathered(tableUInts, 8, 8));
		Expect("uints gathered where a mask says so", Gathered(tableUInts, pickedInts, wu, 8, 8));
		Expect("longs gathered", Gathered(tableLongs, 8, 8));
		Expect("longs gathered where a mask says so", Gathered(tableLongs, pickedLongs, wl, 8, 8));
		Expect("ulongs gathered", Gathered(tableULongs, 8, 8));
		Expect("ulongs gathered where a mask says so", Gathered(tableULongs, pickedLongs, wideUnsigned, 8, 8));
		Expect("floats gathered", Gathered(tableFloats, 8, 8));
		Expect("floats gathered where a mask says so", Gathered(tableFloats, pickedInts, wf, 8, 8));
		Expect("doubles gathered", Gathered(tableDoubles, 8, 8));
		Expect("doubles gathered where a mask says so", Gathered(tableDoubles, pickedLongs, wd, 8, 8));
		Expect("floats a mask loads", PickedOrZero(tableFloats, pickedInts, 8));
		Expect("floats after a mask stored others", Masked(wf, pickedInts, tableFloats, 8));
		Expect("doubles a mask loads", PickedOrZero(tableDoubles, pickedLongs, 4));
		Expect("doubles after a mask stored others", Masked(wd, pickedLongs, tableDoubles, 4));
		Expect("ints a mask loads", PickedOrZero(tableInts, pickedInts, 8));
		Expect("ints after a mask stored others", Masked(wi, pickedInts, tableInts, 8));
		Expect("uints a mask loads", PickedOrZero(tableUInts, pickedInts, 8));
		Expect("uints after a mask stored others", Masked(wu, pickedInts, tableUInts, 8));
		Expect("longs a mask loads", PickedOrZero(tableLongs, pickedLongs, 4));
		Expect("longs after a mask stored others", Masked(wl, pickedLongs, tableLongs, 4));
		Expect("ulongs a mask loads", PickedOrZero(tableULongs, pickedLongs, 4));
		Expect("ulongs after a mask stored others", Masked(wideUnsigned, pickedLongs, tableULongs, 4));
		Expect("bytes after a mask moved others", Masked(wc, pickedBytes, wb, 16));
		oddByte = Expect("bytes at an odd address", Each(16, i => wb[1 + i]));
		oddSByte = Expect("sbytes at an odd address", Each(16, i => (sbyte)wb[1 + i]));
		oddInt16 = Expect("shorts at an odd address", Each(8, i => BitConverter.ToInt16(wb, 1 + 2 * i)));
		oddUInt16 = Expect("ushorts at an odd address", Each(8, i => BitConverter.ToUInt16(wb, 1 + 2 * i)));
		oddInt32 = Expect("ints at an odd address", Each(4, i => BitConverter.ToInt32(wb, 1 + 4 * i)));
		oddUInt32 = Expect("uints at an odd address", Each(4, i => BitConverter.ToUInt32(wb, 1 + 4 * i)));
		oddInt64 = Expect("longs at an odd address", Each(2, i => BitConverter.ToInt64(wb, 1 + 8 * i)));
		oddUInt64 = Expect("ulongs at an odd address", Each(2, i => BitConverter.ToUInt64(wb, 1 + 8 * i)));
		Expect("bytes after four of them were stored at an odd address", Each(16, i => i >= 1 && i < 5 ? wc[i + 3] : wb[i]));
		float[] floats = First(wf, 4);
		Expect("the bits of four floats", Each(4, i => FloatBits(wf[i])));
		Expect("the root of the lowest float, the others kept", With0((float)Math.Sqrt(Math.Abs(wg[5])), From(wf, 4, 4)));
		Expect("sums of four differences, control 0", SumsOfFour(wb, wc, 0, 0));
		Expect("sums of four differences, control 1", SumsOfFour(wb, wc, 0, 1));
		Expect("sums of four differences, control 2", SumsOfFour(wb, wc, 0, 2));
		Expect("sums of four differences, control 3", SumsOfFour(wb, wc, 0, 3));
		Expect("sums of four differences, control 4", SumsOfFour(wb, wc, 0, 4));
		Expect("sums of four differences, control 5", SumsOfFour(wb, wc, 0, 5));
		Expect("sums of four differences, control 7", SumsOfFour(wb, wc, 0, 7));
		Expect("sums of four differences in two halves, control 00", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 0)[i] : SumsOfFour(wb, wc, 16, 0)[i - 8]));
		Expect("sums of four differences in two halves, control 0D", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 5)[i] : SumsOfFour(wb, wc, 16, 1)[i - 8]));
		Expect("sums of four differences in two halves, control 2A", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 2)[i] : SumsOfFour(wb, wc, 16, 5)[i - 8]));
		Expect("sums of four differences in two halves, control 17", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 7)[i] : SumsOfFour(wb, wc, 16, 2)[i - 8]));
		Expect("sums of four differences in two halves, control 3C", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 4)[i] : SumsOfFour(wb, wc, 16, 7)[i - 8]));
		Expect("bits of 32 bit numbers, control 080C", Each(5, i => (long)Bits(new uint[] { 0xDEADBEEFu, 0x12345678u, 0u, 0xFFFFFFFFu, 0x80000001u }[i], 12, 8)));
		Expect("bits of 32 bit numbers, control 2000", Each(5, i => (long)Bits(new uint[] { 0xDEADBEEFu, 0x12345678u, 0u, 0xFFFFFFFFu, 0x80000001u }[i], 0, 32)));
		Expect("bits of 32 bit numbers, control 0118", Each(5, i => (long)Bits(new uint[] { 0xDEADBEEFu, 0x12345678u, 0u, 0xFFFFFFFFu, 0x80000001u }[i], 24, 1)));
		Expect("bits of 32 bit numbers, control 1F01", Each(5, i => (long)Bits(new uint[] { 0xDEADBEEFu, 0x12345678u, 0u, 0xFFFFFFFFu, 0x80000001u }[i], 1, 31)));
		Expect("bits of 32 bit numbers, control 0800", Each(5, i => (long)Bits(new uint[] { 0xDEADBEEFu, 0x12345678u, 0u, 0xFFFFFFFFu, 0x80000001u }[i], 0, 8)));
		Expect("bits of 64 bit numbers, control 3004", Each(4, i => (long)Bits(new ulong[] { 0xDEADBEEF12345678UL, 0xFFFFFFFFFFFFFFFFUL, 0x8000000000000001UL, 0x0123456789ABCDEFUL }[i], 4, 48)));
		Expect("bits of 64 bit numbers, control 4000", Each(4, i => (long)Bits(new ulong[] { 0xDEADBEEF12345678UL, 0xFFFFFFFFFFFFFFFFUL, 0x8000000000000001UL, 0x0123456789ABCDEFUL }[i], 0, 64)));
		Expect("bits of 64 bit numbers, control 0138", Each(4, i => (long)Bits(new ulong[] { 0xDEADBEEF12345678UL, 0xFFFFFFFFFFFFFFFFUL, 0x8000000000000001UL, 0x0123456789ABCDEFUL }[i], 56, 1)));
		Expect("bits of 64 bit numbers, control 2010", Each(4, i => (long)Bits(new ulong[] { 0xDEADBEEF12345678UL, 0xFFFFFFFFFFFFFFFFUL, 0x8000000000000001UL, 0x0123456789ABCDEFUL }[i], 16, 32)));
		Expect("upper halves of products of 32 bit numbers", Each(5, i => (long)(((ulong)new uint[] { 0xDEADBEEFu, 0x12345678u, 0u, 0xFFFFFFFFu, 0x80000001u }[i] * 0x9E3779B9u) >> 32)));
		Expect("upper halves of products of 64 bit numbers", Each(4, i => (long)Math.BigMul(new ulong[] { 0xDEADBEEF12345678UL, 0xFFFFFFFFFFFFFFFFUL, 0x8000000000000001UL, 0x0123456789ABCDEFUL }[i], 0x9E3779B97F4A7C15UL, out ulong low)));

		CheckAddressesGathersInts();
		CheckAddressesGathersUInts();
		CheckAddressesGathersLongs();
		CheckAddressesGathersULongs();
		CheckAddressesGathersFloats();
		CheckAddressesGathersDoubles();
		CheckAddressesMasked();
		CheckAddressesReads();
		CheckAddressesOthers();
		CheckAddressesWide();
		CheckAddressesBits();
		CheckAddressesBits64();
		CheckAddressesCpu();
	}

	private static void CheckAddressesGathersInts()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (int* table = &tableInts[32])
		{
			Check("Avx2.GatherVector128, int by int in 128 bits, scale 4", Gathered(tableInts, 4, 4), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, int by int in 128 bits, scale 4", Gathered(tableInts, pickedInts, wi, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wi, 4)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector128.Create(First(maskInts, 4)), 4));
			Check("Avx2.GatherVector128, int by int in 128 bits, scale 1", Gathered(tableInts, 4, 4), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, int by int in 128 bits, scale 1", Gathered(tableInts, pickedInts, wi, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wi, 4)), table, Vector128.Create(Each(4, i => (int)(places[i] * 4))), Vector128.Create(First(maskInts, 4)), 1));
			Check("Avx2.GatherVector128, int by long in 128 bits, scale 4", Gathered(tableInts, 2, 4), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, int by long in 128 bits, scale 4", Gathered(tableInts, pickedInts, wi, 2, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wi, 4)), table, Vector128.Create(Each(2, i => (long)(places[i]))), Vector128.Create(First(maskInts, 4)), 4));
			Check("Avx2.GatherVector128, int by long in 128 bits, scale 1", Gathered(tableInts, 2, 4), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, int by long in 128 bits, scale 1", Gathered(tableInts, pickedInts, wi, 2, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wi, 4)), table, Vector128.Create(Each(2, i => (long)(places[i] * 4))), Vector128.Create(First(maskInts, 4)), 1));
			Check("Avx2.GatherVector128, int by long in 256 bits, scale 4", Gathered(tableInts, 4, 4), Avx2.GatherVector128(table, Vector256.Create(Each(4, i => (long)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, int by long in 256 bits, scale 4", Gathered(tableInts, pickedInts, wi, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wi, 4)), table, Vector256.Create(Each(4, i => (long)(places[i]))), Vector128.Create(First(maskInts, 4)), 4));
			Check("Avx2.GatherVector128, int by long in 256 bits, scale 1", Gathered(tableInts, 4, 4), Avx2.GatherVector128(table, Vector256.Create(Each(4, i => (long)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, int by long in 256 bits, scale 1", Gathered(tableInts, pickedInts, wi, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wi, 4)), table, Vector256.Create(Each(4, i => (long)(places[i] * 4))), Vector128.Create(First(maskInts, 4)), 1));
			Check("Avx2.GatherVector256, int by int in 256 bits, scale 4", Gathered(tableInts, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i]))), 4));
			Check("Avx2.GatherMaskVector256, int by int in 256 bits, scale 4", Gathered(tableInts, pickedInts, wi, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wi, 8)), table, Vector256.Create(Each(8, i => (int)(places[i]))), Vector256.Create(First(maskInts, 8)), 4));
			Check("Avx2.GatherVector256, int by int in 256 bits, scale 1", Gathered(tableInts, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector256, int by int in 256 bits, scale 1", Gathered(tableInts, pickedInts, wi, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wi, 8)), table, Vector256.Create(Each(8, i => (int)(places[i] * 4))), Vector256.Create(First(maskInts, 8)), 1));
			Check("Avx2.GatherVector256, int by int in 256 bits, scale 2", Gathered(tableInts, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i] * 2))), 2));
			Check("Avx2.GatherMaskVector256, int by int in 256 bits, scale 2", Gathered(tableInts, pickedInts, wi, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wi, 8)), table, Vector256.Create(Each(8, i => (int)(places[i] * 2))), Vector256.Create(First(maskInts, 8)), 2));
			Check("Avx2.GatherVector256, int by int in 256 bits, scale 8", Each(8, i => tableInts[32 + places[i] / 2 * 2]), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i] / 2))), 8));
			Check("Avx2.GatherMaskVector256, int by int in 256 bits, scale 8", Each(8, i => pickedInts[i] ? tableInts[32 + places[i] / 2 * 2] : wi[i]), Avx2.GatherMaskVector256(Vector256.Create(First(wi, 8)), table, Vector256.Create(Each(8, i => (int)(places[i] / 2))), Vector256.Create(First(maskInts, 8)), 8));
		}
	}

	private static void CheckAddressesGathersUInts()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (uint* table = &tableUInts[32])
		{
			Check("Avx2.GatherVector128, uint by int in 128 bits, scale 4", Gathered(tableUInts, 4, 4), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, uint by int in 128 bits, scale 4", Gathered(tableUInts, pickedInts, wu, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wu, 4)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector128.Create(First(maskInts, 4)).AsUInt32(), 4));
			Check("Avx2.GatherVector128, uint by int in 128 bits, scale 1", Gathered(tableUInts, 4, 4), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, uint by int in 128 bits, scale 1", Gathered(tableUInts, pickedInts, wu, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wu, 4)), table, Vector128.Create(Each(4, i => (int)(places[i] * 4))), Vector128.Create(First(maskInts, 4)).AsUInt32(), 1));
			Check("Avx2.GatherVector128, uint by long in 128 bits, scale 4", Gathered(tableUInts, 2, 4), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, uint by long in 128 bits, scale 4", Gathered(tableUInts, pickedInts, wu, 2, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wu, 4)), table, Vector128.Create(Each(2, i => (long)(places[i]))), Vector128.Create(First(maskInts, 4)).AsUInt32(), 4));
			Check("Avx2.GatherVector128, uint by long in 128 bits, scale 1", Gathered(tableUInts, 2, 4), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, uint by long in 128 bits, scale 1", Gathered(tableUInts, pickedInts, wu, 2, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wu, 4)), table, Vector128.Create(Each(2, i => (long)(places[i] * 4))), Vector128.Create(First(maskInts, 4)).AsUInt32(), 1));
			Check("Avx2.GatherVector128, uint by long in 256 bits, scale 4", Gathered(tableUInts, 4, 4), Avx2.GatherVector128(table, Vector256.Create(Each(4, i => (long)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, uint by long in 256 bits, scale 4", Gathered(tableUInts, pickedInts, wu, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wu, 4)), table, Vector256.Create(Each(4, i => (long)(places[i]))), Vector128.Create(First(maskInts, 4)).AsUInt32(), 4));
			Check("Avx2.GatherVector128, uint by long in 256 bits, scale 1", Gathered(tableUInts, 4, 4), Avx2.GatherVector128(table, Vector256.Create(Each(4, i => (long)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, uint by long in 256 bits, scale 1", Gathered(tableUInts, pickedInts, wu, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wu, 4)), table, Vector256.Create(Each(4, i => (long)(places[i] * 4))), Vector128.Create(First(maskInts, 4)).AsUInt32(), 1));
			Check("Avx2.GatherVector256, uint by int in 256 bits, scale 4", Gathered(tableUInts, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i]))), 4));
			Check("Avx2.GatherMaskVector256, uint by int in 256 bits, scale 4", Gathered(tableUInts, pickedInts, wu, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wu, 8)), table, Vector256.Create(Each(8, i => (int)(places[i]))), Vector256.Create(First(maskInts, 8)).AsUInt32(), 4));
			Check("Avx2.GatherVector256, uint by int in 256 bits, scale 1", Gathered(tableUInts, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector256, uint by int in 256 bits, scale 1", Gathered(tableUInts, pickedInts, wu, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wu, 8)), table, Vector256.Create(Each(8, i => (int)(places[i] * 4))), Vector256.Create(First(maskInts, 8)).AsUInt32(), 1));
		}
	}

	private static void CheckAddressesGathersLongs()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (long* table = &tableLongs[32])
		{
			Check("Avx2.GatherVector128, long by int in 128 bits, scale 8", Gathered(tableLongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i]))), 8));
			Check("Avx2.GatherMaskVector128, long by int in 128 bits, scale 8", Gathered(tableLongs, pickedLongs, wl, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wl, 2)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector128.Create(First(maskLongs, 2)), 8));
			Check("Avx2.GatherVector128, long by int in 128 bits, scale 1", Gathered(tableLongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector128, long by int in 128 bits, scale 1", Gathered(tableLongs, pickedLongs, wl, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wl, 2)), table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), Vector128.Create(First(maskLongs, 2)), 1));
			Check("Avx2.GatherVector128, long by long in 128 bits, scale 8", Gathered(tableLongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i]))), 8));
			Check("Avx2.GatherMaskVector128, long by long in 128 bits, scale 8", Gathered(tableLongs, pickedLongs, wl, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wl, 2)), table, Vector128.Create(Each(2, i => (long)(places[i]))), Vector128.Create(First(maskLongs, 2)), 8));
			Check("Avx2.GatherVector128, long by long in 128 bits, scale 1", Gathered(tableLongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector128, long by long in 128 bits, scale 1", Gathered(tableLongs, pickedLongs, wl, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wl, 2)), table, Vector128.Create(Each(2, i => (long)(places[i] * 8))), Vector128.Create(First(maskLongs, 2)), 1));
			Check("Avx2.GatherVector256, long by int in 128 bits, scale 8", Gathered(tableLongs, 4, 4), Avx2.GatherVector256(table, Vector128.Create(Each(4, i => (int)(places[i]))), 8));
			Check("Avx2.GatherMaskVector256, long by int in 128 bits, scale 8", Gathered(tableLongs, pickedLongs, wl, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wl, 4)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector256.Create(First(maskLongs, 4)), 8));
			Check("Avx2.GatherVector256, long by int in 128 bits, scale 1", Gathered(tableLongs, 4, 4), Avx2.GatherVector256(table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector256, long by int in 128 bits, scale 1", Gathered(tableLongs, pickedLongs, wl, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wl, 4)), table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), Vector256.Create(First(maskLongs, 4)), 1));
			Check("Avx2.GatherVector256, long by long in 256 bits, scale 8", Gathered(tableLongs, 4, 4), Avx2.GatherVector256(table, Vector256.Create(Each(4, i => (long)(places[i]))), 8));
			Check("Avx2.GatherMaskVector256, long by long in 256 bits, scale 8", Gathered(tableLongs, pickedLongs, wl, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wl, 4)), table, Vector256.Create(Each(4, i => (long)(places[i]))), Vector256.Create(First(maskLongs, 4)), 8));
			Check("Avx2.GatherVector256, long by long in 256 bits, scale 1", Gathered(tableLongs, 4, 4), Avx2.GatherVector256(table, Vector256.Create(Each(4, i => (long)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector256, long by long in 256 bits, scale 1", Gathered(tableLongs, pickedLongs, wl, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wl, 4)), table, Vector256.Create(Each(4, i => (long)(places[i] * 8))), Vector256.Create(First(maskLongs, 4)), 1));
		}
	}

	private static void CheckAddressesGathersULongs()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (ulong* table = &tableULongs[32])
		{
			Check("Avx2.GatherVector128, ulong by int in 128 bits, scale 8", Gathered(tableULongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i]))), 8));
			Check("Avx2.GatherMaskVector128, ulong by int in 128 bits, scale 8", Gathered(tableULongs, pickedLongs, wideUnsigned, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wideUnsigned, 2)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector128.Create(First(maskLongs, 2)).AsUInt64(), 8));
			Check("Avx2.GatherVector128, ulong by int in 128 bits, scale 1", Gathered(tableULongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector128, ulong by int in 128 bits, scale 1", Gathered(tableULongs, pickedLongs, wideUnsigned, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wideUnsigned, 2)), table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), Vector128.Create(First(maskLongs, 2)).AsUInt64(), 1));
			Check("Avx2.GatherVector128, ulong by long in 128 bits, scale 8", Gathered(tableULongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i]))), 8));
			Check("Avx2.GatherMaskVector128, ulong by long in 128 bits, scale 8", Gathered(tableULongs, pickedLongs, wideUnsigned, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wideUnsigned, 2)), table, Vector128.Create(Each(2, i => (long)(places[i]))), Vector128.Create(First(maskLongs, 2)).AsUInt64(), 8));
			Check("Avx2.GatherVector128, ulong by long in 128 bits, scale 1", Gathered(tableULongs, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector128, ulong by long in 128 bits, scale 1", Gathered(tableULongs, pickedLongs, wideUnsigned, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wideUnsigned, 2)), table, Vector128.Create(Each(2, i => (long)(places[i] * 8))), Vector128.Create(First(maskLongs, 2)).AsUInt64(), 1));
			Check("Avx2.GatherVector256, ulong by int in 128 bits, scale 8", Gathered(tableULongs, 4, 4), Avx2.GatherVector256(table, Vector128.Create(Each(4, i => (int)(places[i]))), 8));
			Check("Avx2.GatherMaskVector256, ulong by int in 128 bits, scale 8", Gathered(tableULongs, pickedLongs, wideUnsigned, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wideUnsigned, 4)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector256.Create(First(maskLongs, 4)).AsUInt64(), 8));
			Check("Avx2.GatherVector256, ulong by int in 128 bits, scale 1", Gathered(tableULongs, 4, 4), Avx2.GatherVector256(table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector256, ulong by int in 128 bits, scale 1", Gathered(tableULongs, pickedLongs, wideUnsigned, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wideUnsigned, 4)), table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), Vector256.Create(First(maskLongs, 4)).AsUInt64(), 1));
			Check("Avx2.GatherVector256, ulong by long in 256 bits, scale 8", Gathered(tableULongs, 4, 4), Avx2.GatherVector256(table, Vector256.Create(Each(4, i => (long)(places[i]))), 8));
			Check("Avx2.GatherMaskVector256, ulong by long in 256 bits, scale 8", Gathered(tableULongs, pickedLongs, wideUnsigned, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wideUnsigned, 4)), table, Vector256.Create(Each(4, i => (long)(places[i]))), Vector256.Create(First(maskLongs, 4)).AsUInt64(), 8));
			Check("Avx2.GatherVector256, ulong by long in 256 bits, scale 1", Gathered(tableULongs, 4, 4), Avx2.GatherVector256(table, Vector256.Create(Each(4, i => (long)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector256, ulong by long in 256 bits, scale 1", Gathered(tableULongs, pickedLongs, wideUnsigned, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wideUnsigned, 4)), table, Vector256.Create(Each(4, i => (long)(places[i] * 8))), Vector256.Create(First(maskLongs, 4)).AsUInt64(), 1));
		}
	}

	private static void CheckAddressesGathersFloats()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (float* table = &tableFloats[32])
		{
			Check("Avx2.GatherVector128, float by int in 128 bits, scale 4", Gathered(tableFloats, 4, 4), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, float by int in 128 bits, scale 4", Gathered(tableFloats, pickedInts, wf, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wf, 4)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector128.Create(First(maskInts, 4)).AsSingle(), 4));
			Check("Avx2.GatherVector128, float by int in 128 bits, scale 1", Gathered(tableFloats, 4, 4), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, float by int in 128 bits, scale 1", Gathered(tableFloats, pickedInts, wf, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wf, 4)), table, Vector128.Create(Each(4, i => (int)(places[i] * 4))), Vector128.Create(First(maskInts, 4)).AsSingle(), 1));
			Check("Avx2.GatherVector128, float by long in 128 bits, scale 4", Gathered(tableFloats, 2, 4), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, float by long in 128 bits, scale 4", Gathered(tableFloats, pickedInts, wf, 2, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wf, 4)), table, Vector128.Create(Each(2, i => (long)(places[i]))), Vector128.Create(First(maskInts, 4)).AsSingle(), 4));
			Check("Avx2.GatherVector128, float by long in 128 bits, scale 1", Gathered(tableFloats, 2, 4), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, float by long in 128 bits, scale 1", Gathered(tableFloats, pickedInts, wf, 2, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wf, 4)), table, Vector128.Create(Each(2, i => (long)(places[i] * 4))), Vector128.Create(First(maskInts, 4)).AsSingle(), 1));
			Check("Avx2.GatherVector128, float by long in 256 bits, scale 4", Gathered(tableFloats, 4, 4), Avx2.GatherVector128(table, Vector256.Create(Each(4, i => (long)(places[i]))), 4));
			Check("Avx2.GatherMaskVector128, float by long in 256 bits, scale 4", Gathered(tableFloats, pickedInts, wf, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wf, 4)), table, Vector256.Create(Each(4, i => (long)(places[i]))), Vector128.Create(First(maskInts, 4)).AsSingle(), 4));
			Check("Avx2.GatherVector128, float by long in 256 bits, scale 1", Gathered(tableFloats, 4, 4), Avx2.GatherVector128(table, Vector256.Create(Each(4, i => (long)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector128, float by long in 256 bits, scale 1", Gathered(tableFloats, pickedInts, wf, 4, 4), Avx2.GatherMaskVector128(Vector128.Create(First(wf, 4)), table, Vector256.Create(Each(4, i => (long)(places[i] * 4))), Vector128.Create(First(maskInts, 4)).AsSingle(), 1));
			Check("Avx2.GatherVector256, float by int in 256 bits, scale 4", Gathered(tableFloats, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i]))), 4));
			Check("Avx2.GatherMaskVector256, float by int in 256 bits, scale 4", Gathered(tableFloats, pickedInts, wf, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wf, 8)), table, Vector256.Create(Each(8, i => (int)(places[i]))), Vector256.Create(First(maskInts, 8)).AsSingle(), 4));
			Check("Avx2.GatherVector256, float by int in 256 bits, scale 1", Gathered(tableFloats, 8, 8), Avx2.GatherVector256(table, Vector256.Create(Each(8, i => (int)(places[i] * 4))), 1));
			Check("Avx2.GatherMaskVector256, float by int in 256 bits, scale 1", Gathered(tableFloats, pickedInts, wf, 8, 8), Avx2.GatherMaskVector256(Vector256.Create(First(wf, 8)), table, Vector256.Create(Each(8, i => (int)(places[i] * 4))), Vector256.Create(First(maskInts, 8)).AsSingle(), 1));
		}
	}

	private static void CheckAddressesGathersDoubles()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (double* table = &tableDoubles[32])
		{
			Check("Avx2.GatherVector128, double by int in 128 bits, scale 8", Gathered(tableDoubles, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i]))), 8));
			Check("Avx2.GatherMaskVector128, double by int in 128 bits, scale 8", Gathered(tableDoubles, pickedLongs, wd, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wd, 2)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector128.Create(First(maskLongs, 2)).AsDouble(), 8));
			Check("Avx2.GatherVector128, double by int in 128 bits, scale 1", Gathered(tableDoubles, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector128, double by int in 128 bits, scale 1", Gathered(tableDoubles, pickedLongs, wd, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wd, 2)), table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), Vector128.Create(First(maskLongs, 2)).AsDouble(), 1));
			Check("Avx2.GatherVector128, double by long in 128 bits, scale 8", Gathered(tableDoubles, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i]))), 8));
			Check("Avx2.GatherMaskVector128, double by long in 128 bits, scale 8", Gathered(tableDoubles, pickedLongs, wd, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wd, 2)), table, Vector128.Create(Each(2, i => (long)(places[i]))), Vector128.Create(First(maskLongs, 2)).AsDouble(), 8));
			Check("Avx2.GatherVector128, double by long in 128 bits, scale 1", Gathered(tableDoubles, 2, 2), Avx2.GatherVector128(table, Vector128.Create(Each(2, i => (long)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector128, double by long in 128 bits, scale 1", Gathered(tableDoubles, pickedLongs, wd, 2, 2), Avx2.GatherMaskVector128(Vector128.Create(First(wd, 2)), table, Vector128.Create(Each(2, i => (long)(places[i] * 8))), Vector128.Create(First(maskLongs, 2)).AsDouble(), 1));
			Check("Avx2.GatherVector256, double by int in 128 bits, scale 8", Gathered(tableDoubles, 4, 4), Avx2.GatherVector256(table, Vector128.Create(Each(4, i => (int)(places[i]))), 8));
			Check("Avx2.GatherMaskVector256, double by int in 128 bits, scale 8", Gathered(tableDoubles, pickedLongs, wd, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wd, 4)), table, Vector128.Create(Each(4, i => (int)(places[i]))), Vector256.Create(First(maskLongs, 4)).AsDouble(), 8));
			Check("Avx2.GatherVector256, double by int in 128 bits, scale 1", Gathered(tableDoubles, 4, 4), Avx2.GatherVector256(table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector256, double by int in 128 bits, scale 1", Gathered(tableDoubles, pickedLongs, wd, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wd, 4)), table, Vector128.Create(Each(4, i => (int)(places[i] * 8))), Vector256.Create(First(maskLongs, 4)).AsDouble(), 1));
			Check("Avx2.GatherVector256, double by long in 256 bits, scale 8", Gathered(tableDoubles, 4, 4), Avx2.GatherVector256(table, Vector256.Create(Each(4, i => (long)(places[i]))), 8));
			Check("Avx2.GatherMaskVector256, double by long in 256 bits, scale 8", Gathered(tableDoubles, pickedLongs, wd, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wd, 4)), table, Vector256.Create(Each(4, i => (long)(places[i]))), Vector256.Create(First(maskLongs, 4)).AsDouble(), 8));
			Check("Avx2.GatherVector256, double by long in 256 bits, scale 1", Gathered(tableDoubles, 4, 4), Avx2.GatherVector256(table, Vector256.Create(Each(4, i => (long)(places[i] * 8))), 1));
			Check("Avx2.GatherMaskVector256, double by long in 256 bits, scale 1", Gathered(tableDoubles, pickedLongs, wd, 4, 4), Avx2.GatherMaskVector256(Vector256.Create(First(wd, 4)), table, Vector256.Create(Each(4, i => (long)(places[i] * 8))), Vector256.Create(First(maskLongs, 4)).AsDouble(), 1));
		}
	}

	private static void CheckAddressesMasked()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (float* memory = tableFloats) Check("Avx.MaskLoad, float, 128", PickedOrZero(tableFloats, pickedInts, 4), Avx.MaskLoad(memory, Vector128.Create(First(maskInts, 4)).AsSingle()));
		{
			float[] buffer = First(tableFloats, 4);
			fixed (float* memory = buffer) Avx.MaskStore(memory, Vector128.Create(First(maskInts, 4)).AsSingle(), Vector128.Create(First(wf, 4)));
			Check("Avx.MaskStore, float, 128", Masked(wf, pickedInts, tableFloats, 4), Vector128.Create(buffer));
		}
		fixed (float* memory = tableFloats) Check("Avx.MaskLoad, float, 256", PickedOrZero(tableFloats, pickedInts, 8), Avx.MaskLoad(memory, Vector256.Create(First(maskInts, 8)).AsSingle()));
		{
			float[] buffer = First(tableFloats, 8);
			fixed (float* memory = buffer) Avx.MaskStore(memory, Vector256.Create(First(maskInts, 8)).AsSingle(), Vector256.Create(First(wf, 8)));
			Check("Avx.MaskStore, float, 256", Masked(wf, pickedInts, tableFloats, 8), Vector256.Create(buffer));
		}
		fixed (double* memory = tableDoubles) Check("Avx.MaskLoad, double, 128", PickedOrZero(tableDoubles, pickedLongs, 2), Avx.MaskLoad(memory, Vector128.Create(First(maskLongs, 2)).AsDouble()));
		{
			double[] buffer = First(tableDoubles, 2);
			fixed (double* memory = buffer) Avx.MaskStore(memory, Vector128.Create(First(maskLongs, 2)).AsDouble(), Vector128.Create(First(wd, 2)));
			Check("Avx.MaskStore, double, 128", Masked(wd, pickedLongs, tableDoubles, 2), Vector128.Create(buffer));
		}
		fixed (double* memory = tableDoubles) Check("Avx.MaskLoad, double, 256", PickedOrZero(tableDoubles, pickedLongs, 4), Avx.MaskLoad(memory, Vector256.Create(First(maskLongs, 4)).AsDouble()));
		{
			double[] buffer = First(tableDoubles, 4);
			fixed (double* memory = buffer) Avx.MaskStore(memory, Vector256.Create(First(maskLongs, 4)).AsDouble(), Vector256.Create(First(wd, 4)));
			Check("Avx.MaskStore, double, 256", Masked(wd, pickedLongs, tableDoubles, 4), Vector256.Create(buffer));
		}
		fixed (int* memory = tableInts) Check("Avx2.MaskLoad, int, 128", PickedOrZero(tableInts, pickedInts, 4), Avx2.MaskLoad(memory, Vector128.Create(First(maskInts, 4))));
		{
			int[] buffer = First(tableInts, 4);
			fixed (int* memory = buffer) Avx2.MaskStore(memory, Vector128.Create(First(maskInts, 4)), Vector128.Create(First(wi, 4)));
			Check("Avx2.MaskStore, int, 128", Masked(wi, pickedInts, tableInts, 4), Vector128.Create(buffer));
		}
		fixed (int* memory = tableInts) Check("Avx2.MaskLoad, int, 256", PickedOrZero(tableInts, pickedInts, 8), Avx2.MaskLoad(memory, Vector256.Create(First(maskInts, 8))));
		{
			int[] buffer = First(tableInts, 8);
			fixed (int* memory = buffer) Avx2.MaskStore(memory, Vector256.Create(First(maskInts, 8)), Vector256.Create(First(wi, 8)));
			Check("Avx2.MaskStore, int, 256", Masked(wi, pickedInts, tableInts, 8), Vector256.Create(buffer));
		}
		fixed (uint* memory = tableUInts) Check("Avx2.MaskLoad, uint, 128", PickedOrZero(tableUInts, pickedInts, 4), Avx2.MaskLoad(memory, Vector128.Create(First(maskInts, 4)).AsUInt32()));
		{
			uint[] buffer = First(tableUInts, 4);
			fixed (uint* memory = buffer) Avx2.MaskStore(memory, Vector128.Create(First(maskInts, 4)).AsUInt32(), Vector128.Create(First(wu, 4)));
			Check("Avx2.MaskStore, uint, 128", Masked(wu, pickedInts, tableUInts, 4), Vector128.Create(buffer));
		}
		fixed (uint* memory = tableUInts) Check("Avx2.MaskLoad, uint, 256", PickedOrZero(tableUInts, pickedInts, 8), Avx2.MaskLoad(memory, Vector256.Create(First(maskInts, 8)).AsUInt32()));
		{
			uint[] buffer = First(tableUInts, 8);
			fixed (uint* memory = buffer) Avx2.MaskStore(memory, Vector256.Create(First(maskInts, 8)).AsUInt32(), Vector256.Create(First(wu, 8)));
			Check("Avx2.MaskStore, uint, 256", Masked(wu, pickedInts, tableUInts, 8), Vector256.Create(buffer));
		}
		fixed (long* memory = tableLongs) Check("Avx2.MaskLoad, long, 128", PickedOrZero(tableLongs, pickedLongs, 2), Avx2.MaskLoad(memory, Vector128.Create(First(maskLongs, 2))));
		{
			long[] buffer = First(tableLongs, 2);
			fixed (long* memory = buffer) Avx2.MaskStore(memory, Vector128.Create(First(maskLongs, 2)), Vector128.Create(First(wl, 2)));
			Check("Avx2.MaskStore, long, 128", Masked(wl, pickedLongs, tableLongs, 2), Vector128.Create(buffer));
		}
		fixed (long* memory = tableLongs) Check("Avx2.MaskLoad, long, 256", PickedOrZero(tableLongs, pickedLongs, 4), Avx2.MaskLoad(memory, Vector256.Create(First(maskLongs, 4))));
		{
			long[] buffer = First(tableLongs, 4);
			fixed (long* memory = buffer) Avx2.MaskStore(memory, Vector256.Create(First(maskLongs, 4)), Vector256.Create(First(wl, 4)));
			Check("Avx2.MaskStore, long, 256", Masked(wl, pickedLongs, tableLongs, 4), Vector256.Create(buffer));
		}
		fixed (ulong* memory = tableULongs) Check("Avx2.MaskLoad, ulong, 128", PickedOrZero(tableULongs, pickedLongs, 2), Avx2.MaskLoad(memory, Vector128.Create(First(maskLongs, 2)).AsUInt64()));
		{
			ulong[] buffer = First(tableULongs, 2);
			fixed (ulong* memory = buffer) Avx2.MaskStore(memory, Vector128.Create(First(maskLongs, 2)).AsUInt64(), Vector128.Create(First(wideUnsigned, 2)));
			Check("Avx2.MaskStore, ulong, 128", Masked(wideUnsigned, pickedLongs, tableULongs, 2), Vector128.Create(buffer));
		}
		fixed (ulong* memory = tableULongs) Check("Avx2.MaskLoad, ulong, 256", PickedOrZero(tableULongs, pickedLongs, 4), Avx2.MaskLoad(memory, Vector256.Create(First(maskLongs, 4)).AsUInt64()));
		{
			ulong[] buffer = First(tableULongs, 4);
			fixed (ulong* memory = buffer) Avx2.MaskStore(memory, Vector256.Create(First(maskLongs, 4)).AsUInt64(), Vector256.Create(First(wideUnsigned, 4)));
			Check("Avx2.MaskStore, ulong, 256", Masked(wideUnsigned, pickedLongs, tableULongs, 4), Vector256.Create(buffer));
		}
		{
			byte[] buffer = First(wb, 16);
			fixed (byte* memory = buffer) Sse2.MaskMove(Vector128.Create(First(wc, 16)), Vector128.Create(First(maskBytes, 16)), (byte*)memory);
			Check("Sse2.MaskMove, byte", Masked(wc, pickedBytes, wb, 16), Vector128.Create(buffer));
		}
		{
			byte[] buffer = First(wb, 16);
			fixed (byte* memory = buffer) Sse2.MaskMove(Vector128.Create(First(wc, 16)).AsSByte(), Vector128.Create(First(maskBytes, 16)).AsSByte(), (sbyte*)memory);
			Check("Sse2.MaskMove, sbyte", Masked(wc, pickedBytes, wb, 16), Vector128.Create(buffer));
		}
	}

	private static void CheckAddressesReads()
	{
		if (!(Avx2.IsSupported)) return;
		fixed (byte* bytes = wb)
		{
			Check("Avx2.BroadcastScalarToVector128, byte", Each(16, i => oddByte[0]), Avx2.BroadcastScalarToVector128((byte*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, byte", Each(32, i => oddByte[0]), Avx2.BroadcastScalarToVector256((byte*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, byte", Each(32, i => oddByte[i % 16]), Avx2.BroadcastVector128ToVector256((byte*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, sbyte", Each(16, i => oddSByte[0]), Avx2.BroadcastScalarToVector128((sbyte*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, sbyte", Each(32, i => oddSByte[0]), Avx2.BroadcastScalarToVector256((sbyte*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, sbyte", Each(32, i => oddSByte[i % 16]), Avx2.BroadcastVector128ToVector256((sbyte*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, short", Each(8, i => oddInt16[0]), Avx2.BroadcastScalarToVector128((short*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, short", Each(16, i => oddInt16[0]), Avx2.BroadcastScalarToVector256((short*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, short", Each(16, i => oddInt16[i % 8]), Avx2.BroadcastVector128ToVector256((short*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, ushort", Each(8, i => oddUInt16[0]), Avx2.BroadcastScalarToVector128((ushort*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, ushort", Each(16, i => oddUInt16[0]), Avx2.BroadcastScalarToVector256((ushort*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, ushort", Each(16, i => oddUInt16[i % 8]), Avx2.BroadcastVector128ToVector256((ushort*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, int", Each(4, i => oddInt32[0]), Avx2.BroadcastScalarToVector128((int*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, int", Each(8, i => oddInt32[0]), Avx2.BroadcastScalarToVector256((int*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, int", Each(8, i => oddInt32[i % 4]), Avx2.BroadcastVector128ToVector256((int*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, uint", Each(4, i => oddUInt32[0]), Avx2.BroadcastScalarToVector128((uint*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, uint", Each(8, i => oddUInt32[0]), Avx2.BroadcastScalarToVector256((uint*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, uint", Each(8, i => oddUInt32[i % 4]), Avx2.BroadcastVector128ToVector256((uint*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, long", Each(2, i => oddInt64[0]), Avx2.BroadcastScalarToVector128((long*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, long", Each(4, i => oddInt64[0]), Avx2.BroadcastScalarToVector256((long*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, long", Each(4, i => oddInt64[i % 2]), Avx2.BroadcastVector128ToVector256((long*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector128, ulong", Each(2, i => oddUInt64[0]), Avx2.BroadcastScalarToVector128((ulong*)(bytes + 1)));
			Check("Avx2.BroadcastScalarToVector256, ulong", Each(4, i => oddUInt64[0]), Avx2.BroadcastScalarToVector256((ulong*)(bytes + 1)));
			Check("Avx2.BroadcastVector128ToVector256, ulong", Each(4, i => oddUInt64[i % 2]), Avx2.BroadcastVector128ToVector256((ulong*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int16, byte", Each(8, i => (short)oddByte[i]), Sse41.ConvertToVector128Int16((byte*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int16, byte", Each(16, i => (short)oddByte[i]), Avx2.ConvertToVector256Int16((byte*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int16, sbyte", Each(8, i => (short)oddSByte[i]), Sse41.ConvertToVector128Int16((sbyte*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int16, sbyte", Each(16, i => (short)oddSByte[i]), Avx2.ConvertToVector256Int16((sbyte*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int32, byte", Each(4, i => (int)oddByte[i]), Sse41.ConvertToVector128Int32((byte*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int32, byte", Each(8, i => (int)oddByte[i]), Avx2.ConvertToVector256Int32((byte*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int32, sbyte", Each(4, i => (int)oddSByte[i]), Sse41.ConvertToVector128Int32((sbyte*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int32, sbyte", Each(8, i => (int)oddSByte[i]), Avx2.ConvertToVector256Int32((sbyte*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int32, short", Each(4, i => (int)oddInt16[i]), Sse41.ConvertToVector128Int32((short*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int32, short", Each(8, i => (int)oddInt16[i]), Avx2.ConvertToVector256Int32((short*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int32, ushort", Each(4, i => (int)oddUInt16[i]), Sse41.ConvertToVector128Int32((ushort*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int32, ushort", Each(8, i => (int)oddUInt16[i]), Avx2.ConvertToVector256Int32((ushort*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int64, byte", Each(2, i => (long)oddByte[i]), Sse41.ConvertToVector128Int64((byte*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int64, byte", Each(4, i => (long)oddByte[i]), Avx2.ConvertToVector256Int64((byte*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int64, sbyte", Each(2, i => (long)oddSByte[i]), Sse41.ConvertToVector128Int64((sbyte*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int64, sbyte", Each(4, i => (long)oddSByte[i]), Avx2.ConvertToVector256Int64((sbyte*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int64, short", Each(2, i => (long)oddInt16[i]), Sse41.ConvertToVector128Int64((short*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int64, short", Each(4, i => (long)oddInt16[i]), Avx2.ConvertToVector256Int64((short*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int64, ushort", Each(2, i => (long)oddUInt16[i]), Sse41.ConvertToVector128Int64((ushort*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int64, ushort", Each(4, i => (long)oddUInt16[i]), Avx2.ConvertToVector256Int64((ushort*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int64, int", Each(2, i => (long)oddInt32[i]), Sse41.ConvertToVector128Int64((int*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int64, int", Each(4, i => (long)oddInt32[i]), Avx2.ConvertToVector256Int64((int*)(bytes + 1)));
			Check("Sse41.ConvertToVector128Int64, uint", Each(2, i => (long)oddUInt32[i]), Sse41.ConvertToVector128Int64((uint*)(bytes + 1)));
			Check("Avx2.ConvertToVector256Int64, uint", Each(4, i => (long)oddUInt32[i]), Avx2.ConvertToVector256Int64((uint*)(bytes + 1)));
			Check("Sse2.LoadScalarVector128, int", new int[] { oddInt32[0], 0, 0, 0 }, Sse2.LoadScalarVector128((int*)(bytes + 1)));
			Check("Sse2.LoadScalarVector128, uint", new uint[] { oddUInt32[0], 0, 0, 0 }, Sse2.LoadScalarVector128((uint*)(bytes + 1)));
			Sse.Prefetch0(bytes);
			Sse.Prefetch1(bytes + 1);
			Sse.Prefetch2(bytes + 2);
			Sse.PrefetchNonTemporal(bytes + 3);
		}
		{
			byte[] buffer = First(wb, 16);
			fixed (byte* memory = buffer) Sse2.StoreScalar((int*)(memory + 1), Vector128.Create(From(wc, 4, 16)).AsInt32());
			Check("Sse2.StoreScalar, int", Each(16, i => i >= 1 && i < 5 ? wc[i + 3] : wb[i]), Vector128.Create(buffer));
		}
		{
			byte[] buffer = First(wb, 16);
			fixed (byte* memory = buffer) Sse2.StoreScalar((uint*)(memory + 1), Vector128.Create(From(wc, 4, 16)).AsInt32().AsUInt32());
			Check("Sse2.StoreScalar, uint", Each(16, i => i >= 1 && i < 5 ? wc[i + 3] : wb[i]), Vector128.Create(buffer));
		}
	}

	private static void CheckAddressesOthers()
	{
		if (!(Sse41.IsSupported)) return;
		Check("Sse41.Extract, float, 0", (long)FloatBits(wf[0]), (long)FloatBits(Sse41.Extract(Vector128.Create(First(wf, 4)), 0)));
		Check("Sse41.Extract, float, 1", (long)FloatBits(wf[1]), (long)FloatBits(Sse41.Extract(Vector128.Create(First(wf, 4)), 1)));
		Check("Sse41.Extract, float, 2", (long)FloatBits(wf[2]), (long)FloatBits(Sse41.Extract(Vector128.Create(First(wf, 4)), 2)));
		Check("Sse41.Extract, float, 3", (long)FloatBits(wf[3]), (long)FloatBits(Sse41.Extract(Vector128.Create(First(wf, 4)), 3)));
		Check("Sse.SqrtScalar with upper elements", With0((float)Math.Sqrt(Math.Abs(wg[5])), From(wf, 4, 4)), Sse.SqrtScalar(Vector128.Create(From(wf, 4, 4)), Vector128.Create(Math.Abs(wg[5]), 9f, 9f, 9f)));
		CheckNear12("Sse.ReciprocalScalar with upper elements", 1.0 / wg[5], Sse.ReciprocalScalar(Vector128.Create(From(wf, 4, 4)), Vector128.Create(wg[5], 9f, 9f, 9f)), From(wf, 4, 4));
		CheckNear12("Sse.ReciprocalSqrtScalar with upper elements", 1.0 / Math.Sqrt(Math.Abs(wg[5])), Sse.ReciprocalSqrtScalar(Vector128.Create(From(wf, 4, 4)), Vector128.Create(Math.Abs(wg[5]), 9f, 9f, 9f)), From(wf, 4, 4));
		Check("Sse41.MultipleSumAbsoluteDifferences 0", SumsOfFour(wb, wc, 0, 0), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 0));
		Check("Sse41.MultipleSumAbsoluteDifferences 1", SumsOfFour(wb, wc, 0, 1), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 1));
		Check("Sse41.MultipleSumAbsoluteDifferences 2", SumsOfFour(wb, wc, 0, 2), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 2));
		Check("Sse41.MultipleSumAbsoluteDifferences 3", SumsOfFour(wb, wc, 0, 3), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 3));
		Check("Sse41.MultipleSumAbsoluteDifferences 4", SumsOfFour(wb, wc, 0, 4), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 4));
		Check("Sse41.MultipleSumAbsoluteDifferences 5", SumsOfFour(wb, wc, 0, 5), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 5));
		Check("Sse41.MultipleSumAbsoluteDifferences 7", SumsOfFour(wb, wc, 0, 7), Sse41.MultipleSumAbsoluteDifferences(Vector128.Create(First(wb, 16)), Vector128.Create(First(wc, 16)), 7));
	}

	private static void CheckAddressesWide()
	{
		if (!(Avx2.IsSupported)) return;
		Check("Avx2.MultipleSumAbsoluteDifferences 00", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 0)[i] : SumsOfFour(wb, wc, 16, 0)[i - 8]), Avx2.MultipleSumAbsoluteDifferences(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x00));
		Check("Avx2.MultipleSumAbsoluteDifferences 0D", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 5)[i] : SumsOfFour(wb, wc, 16, 1)[i - 8]), Avx2.MultipleSumAbsoluteDifferences(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x0D));
		Check("Avx2.MultipleSumAbsoluteDifferences 2A", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 2)[i] : SumsOfFour(wb, wc, 16, 5)[i - 8]), Avx2.MultipleSumAbsoluteDifferences(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x2A));
		Check("Avx2.MultipleSumAbsoluteDifferences 17", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 7)[i] : SumsOfFour(wb, wc, 16, 2)[i - 8]), Avx2.MultipleSumAbsoluteDifferences(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x17));
		Check("Avx2.MultipleSumAbsoluteDifferences 3C", Each(16, i => i < 8 ? SumsOfFour(wb, wc, 0, 4)[i] : SumsOfFour(wb, wc, 16, 7)[i - 8]), Avx2.MultipleSumAbsoluteDifferences(Vector256.Create(First(wb, 32)), Vector256.Create(First(wc, 32)), 0x3C));
		Check("Avx2.ConvertToInt32", (long)wi[0], (long)Avx2.ConvertToInt32(Vector256.Create(First(wi, 8))));
		Check("Avx2.ConvertToUInt32", (long)wu[0], (long)Avx2.ConvertToUInt32(Vector256.Create(First(wu, 8))));
	}

	private static void CheckAddressesBits()
	{
		if (!(Bmi1.IsSupported && Bmi2.IsSupported)) return;
		Check("Bmi1.BitFieldExtract 0xDEADBEEFu 080C", (long)Bits(0xDEADBEEFu, 12, 8), (long)Bmi1.BitFieldExtract(0xDEADBEEFu, (ushort)0x080C));
		Check("Bmi1.BitFieldExtract 0x12345678u 080C", (long)Bits(0x12345678u, 12, 8), (long)Bmi1.BitFieldExtract(0x12345678u, (ushort)0x080C));
		Check("Bmi1.BitFieldExtract 0u 080C", (long)Bits(0u, 12, 8), (long)Bmi1.BitFieldExtract(0u, (ushort)0x080C));
		Check("Bmi1.BitFieldExtract 0xFFFFFFFFu 080C", (long)Bits(0xFFFFFFFFu, 12, 8), (long)Bmi1.BitFieldExtract(0xFFFFFFFFu, (ushort)0x080C));
		Check("Bmi1.BitFieldExtract 0x80000001u 080C", (long)Bits(0x80000001u, 12, 8), (long)Bmi1.BitFieldExtract(0x80000001u, (ushort)0x080C));
		Check("Bmi1.BitFieldExtract 0xDEADBEEFu 2000", (long)Bits(0xDEADBEEFu, 0, 32), (long)Bmi1.BitFieldExtract(0xDEADBEEFu, (ushort)0x2000));
		Check("Bmi1.BitFieldExtract 0x12345678u 2000", (long)Bits(0x12345678u, 0, 32), (long)Bmi1.BitFieldExtract(0x12345678u, (ushort)0x2000));
		Check("Bmi1.BitFieldExtract 0u 2000", (long)Bits(0u, 0, 32), (long)Bmi1.BitFieldExtract(0u, (ushort)0x2000));
		Check("Bmi1.BitFieldExtract 0xFFFFFFFFu 2000", (long)Bits(0xFFFFFFFFu, 0, 32), (long)Bmi1.BitFieldExtract(0xFFFFFFFFu, (ushort)0x2000));
		Check("Bmi1.BitFieldExtract 0x80000001u 2000", (long)Bits(0x80000001u, 0, 32), (long)Bmi1.BitFieldExtract(0x80000001u, (ushort)0x2000));
		Check("Bmi1.BitFieldExtract 0xDEADBEEFu 0118", (long)Bits(0xDEADBEEFu, 24, 1), (long)Bmi1.BitFieldExtract(0xDEADBEEFu, (ushort)0x0118));
		Check("Bmi1.BitFieldExtract 0x12345678u 0118", (long)Bits(0x12345678u, 24, 1), (long)Bmi1.BitFieldExtract(0x12345678u, (ushort)0x0118));
		Check("Bmi1.BitFieldExtract 0u 0118", (long)Bits(0u, 24, 1), (long)Bmi1.BitFieldExtract(0u, (ushort)0x0118));
		Check("Bmi1.BitFieldExtract 0xFFFFFFFFu 0118", (long)Bits(0xFFFFFFFFu, 24, 1), (long)Bmi1.BitFieldExtract(0xFFFFFFFFu, (ushort)0x0118));
		Check("Bmi1.BitFieldExtract 0x80000001u 0118", (long)Bits(0x80000001u, 24, 1), (long)Bmi1.BitFieldExtract(0x80000001u, (ushort)0x0118));
		Check("Bmi1.BitFieldExtract 0xDEADBEEFu 1F01", (long)Bits(0xDEADBEEFu, 1, 31), (long)Bmi1.BitFieldExtract(0xDEADBEEFu, (ushort)0x1F01));
		Check("Bmi1.BitFieldExtract 0x12345678u 1F01", (long)Bits(0x12345678u, 1, 31), (long)Bmi1.BitFieldExtract(0x12345678u, (ushort)0x1F01));
		Check("Bmi1.BitFieldExtract 0u 1F01", (long)Bits(0u, 1, 31), (long)Bmi1.BitFieldExtract(0u, (ushort)0x1F01));
		Check("Bmi1.BitFieldExtract 0xFFFFFFFFu 1F01", (long)Bits(0xFFFFFFFFu, 1, 31), (long)Bmi1.BitFieldExtract(0xFFFFFFFFu, (ushort)0x1F01));
		Check("Bmi1.BitFieldExtract 0x80000001u 1F01", (long)Bits(0x80000001u, 1, 31), (long)Bmi1.BitFieldExtract(0x80000001u, (ushort)0x1F01));
		Check("Bmi1.BitFieldExtract 0xDEADBEEFu 0800", (long)Bits(0xDEADBEEFu, 0, 8), (long)Bmi1.BitFieldExtract(0xDEADBEEFu, (ushort)0x0800));
		Check("Bmi1.BitFieldExtract 0x12345678u 0800", (long)Bits(0x12345678u, 0, 8), (long)Bmi1.BitFieldExtract(0x12345678u, (ushort)0x0800));
		Check("Bmi1.BitFieldExtract 0u 0800", (long)Bits(0u, 0, 8), (long)Bmi1.BitFieldExtract(0u, (ushort)0x0800));
		Check("Bmi1.BitFieldExtract 0xFFFFFFFFu 0800", (long)Bits(0xFFFFFFFFu, 0, 8), (long)Bmi1.BitFieldExtract(0xFFFFFFFFu, (ushort)0x0800));
		Check("Bmi1.BitFieldExtract 0x80000001u 0800", (long)Bits(0x80000001u, 0, 8), (long)Bmi1.BitFieldExtract(0x80000001u, (ushort)0x0800));
		Check("Bmi2.MultiplyNoFlags 0xDEADBEEFu", (long)(((ulong)0xDEADBEEFu * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0xDEADBEEFu, 0x9E3779B9u));
		{
			uint low = 7;
			Check("Bmi2.MultiplyNoFlags 0xDEADBEEFu, upper half", (long)(((ulong)0xDEADBEEFu * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0xDEADBEEFu, 0x9E3779B9u, &low));
			Check("Bmi2.MultiplyNoFlags 0xDEADBEEFu, lower half", (long)unchecked((uint)((ulong)0xDEADBEEFu * 0x9E3779B9u)), (long)low);
		}
		Check("Bmi2.MultiplyNoFlags 0x12345678u", (long)(((ulong)0x12345678u * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0x12345678u, 0x9E3779B9u));
		{
			uint low = 7;
			Check("Bmi2.MultiplyNoFlags 0x12345678u, upper half", (long)(((ulong)0x12345678u * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0x12345678u, 0x9E3779B9u, &low));
			Check("Bmi2.MultiplyNoFlags 0x12345678u, lower half", (long)unchecked((uint)((ulong)0x12345678u * 0x9E3779B9u)), (long)low);
		}
		Check("Bmi2.MultiplyNoFlags 0u", (long)(((ulong)0u * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0u, 0x9E3779B9u));
		{
			uint low = 7;
			Check("Bmi2.MultiplyNoFlags 0u, upper half", (long)(((ulong)0u * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0u, 0x9E3779B9u, &low));
			Check("Bmi2.MultiplyNoFlags 0u, lower half", (long)unchecked((uint)((ulong)0u * 0x9E3779B9u)), (long)low);
		}
		Check("Bmi2.MultiplyNoFlags 0xFFFFFFFFu", (long)(((ulong)0xFFFFFFFFu * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0xFFFFFFFFu, 0x9E3779B9u));
		{
			uint low = 7;
			Check("Bmi2.MultiplyNoFlags 0xFFFFFFFFu, upper half", (long)(((ulong)0xFFFFFFFFu * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0xFFFFFFFFu, 0x9E3779B9u, &low));
			Check("Bmi2.MultiplyNoFlags 0xFFFFFFFFu, lower half", (long)unchecked((uint)((ulong)0xFFFFFFFFu * 0x9E3779B9u)), (long)low);
		}
		Check("Bmi2.MultiplyNoFlags 0x80000001u", (long)(((ulong)0x80000001u * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0x80000001u, 0x9E3779B9u));
		{
			uint low = 7;
			Check("Bmi2.MultiplyNoFlags 0x80000001u, upper half", (long)(((ulong)0x80000001u * 0x9E3779B9u) >> 32), (long)Bmi2.MultiplyNoFlags(0x80000001u, 0x9E3779B9u, &low));
			Check("Bmi2.MultiplyNoFlags 0x80000001u, lower half", (long)unchecked((uint)((ulong)0x80000001u * 0x9E3779B9u)), (long)low);
		}
	}

	private static void CheckAddressesBits64()
	{
		if (!(Bmi1.X64.IsSupported && Bmi2.X64.IsSupported)) return;
		Check("Bmi1.X64.BitFieldExtract 0xDEADBEEF12345678UL 3004", (long)Bits(0xDEADBEEF12345678UL, 4, 48), (long)Bmi1.X64.BitFieldExtract(0xDEADBEEF12345678UL, (ushort)0x3004));
		Check("Bmi1.X64.BitFieldExtract 0xFFFFFFFFFFFFFFFFUL 3004", (long)Bits(0xFFFFFFFFFFFFFFFFUL, 4, 48), (long)Bmi1.X64.BitFieldExtract(0xFFFFFFFFFFFFFFFFUL, (ushort)0x3004));
		Check("Bmi1.X64.BitFieldExtract 0x8000000000000001UL 3004", (long)Bits(0x8000000000000001UL, 4, 48), (long)Bmi1.X64.BitFieldExtract(0x8000000000000001UL, (ushort)0x3004));
		Check("Bmi1.X64.BitFieldExtract 0x0123456789ABCDEFUL 3004", (long)Bits(0x0123456789ABCDEFUL, 4, 48), (long)Bmi1.X64.BitFieldExtract(0x0123456789ABCDEFUL, (ushort)0x3004));
		Check("Bmi1.X64.BitFieldExtract 0xDEADBEEF12345678UL 4000", (long)Bits(0xDEADBEEF12345678UL, 0, 64), (long)Bmi1.X64.BitFieldExtract(0xDEADBEEF12345678UL, (ushort)0x4000));
		Check("Bmi1.X64.BitFieldExtract 0xFFFFFFFFFFFFFFFFUL 4000", (long)Bits(0xFFFFFFFFFFFFFFFFUL, 0, 64), (long)Bmi1.X64.BitFieldExtract(0xFFFFFFFFFFFFFFFFUL, (ushort)0x4000));
		Check("Bmi1.X64.BitFieldExtract 0x8000000000000001UL 4000", (long)Bits(0x8000000000000001UL, 0, 64), (long)Bmi1.X64.BitFieldExtract(0x8000000000000001UL, (ushort)0x4000));
		Check("Bmi1.X64.BitFieldExtract 0x0123456789ABCDEFUL 4000", (long)Bits(0x0123456789ABCDEFUL, 0, 64), (long)Bmi1.X64.BitFieldExtract(0x0123456789ABCDEFUL, (ushort)0x4000));
		Check("Bmi1.X64.BitFieldExtract 0xDEADBEEF12345678UL 0138", (long)Bits(0xDEADBEEF12345678UL, 56, 1), (long)Bmi1.X64.BitFieldExtract(0xDEADBEEF12345678UL, (ushort)0x0138));
		Check("Bmi1.X64.BitFieldExtract 0xFFFFFFFFFFFFFFFFUL 0138", (long)Bits(0xFFFFFFFFFFFFFFFFUL, 56, 1), (long)Bmi1.X64.BitFieldExtract(0xFFFFFFFFFFFFFFFFUL, (ushort)0x0138));
		Check("Bmi1.X64.BitFieldExtract 0x8000000000000001UL 0138", (long)Bits(0x8000000000000001UL, 56, 1), (long)Bmi1.X64.BitFieldExtract(0x8000000000000001UL, (ushort)0x0138));
		Check("Bmi1.X64.BitFieldExtract 0x0123456789ABCDEFUL 0138", (long)Bits(0x0123456789ABCDEFUL, 56, 1), (long)Bmi1.X64.BitFieldExtract(0x0123456789ABCDEFUL, (ushort)0x0138));
		Check("Bmi1.X64.BitFieldExtract 0xDEADBEEF12345678UL 2010", (long)Bits(0xDEADBEEF12345678UL, 16, 32), (long)Bmi1.X64.BitFieldExtract(0xDEADBEEF12345678UL, (ushort)0x2010));
		Check("Bmi1.X64.BitFieldExtract 0xFFFFFFFFFFFFFFFFUL 2010", (long)Bits(0xFFFFFFFFFFFFFFFFUL, 16, 32), (long)Bmi1.X64.BitFieldExtract(0xFFFFFFFFFFFFFFFFUL, (ushort)0x2010));
		Check("Bmi1.X64.BitFieldExtract 0x8000000000000001UL 2010", (long)Bits(0x8000000000000001UL, 16, 32), (long)Bmi1.X64.BitFieldExtract(0x8000000000000001UL, (ushort)0x2010));
		Check("Bmi1.X64.BitFieldExtract 0x0123456789ABCDEFUL 2010", (long)Bits(0x0123456789ABCDEFUL, 16, 32), (long)Bmi1.X64.BitFieldExtract(0x0123456789ABCDEFUL, (ushort)0x2010));
		{
			ulong high = Math.BigMul(0xDEADBEEF12345678UL, 0x9E3779B97F4A7C15UL, out ulong expected), low = 7;
			Check("Bmi2.X64.MultiplyNoFlags 0xDEADBEEF12345678UL", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0xDEADBEEF12345678UL, 0x9E3779B97F4A7C15UL));
			Check("Bmi2.X64.MultiplyNoFlags 0xDEADBEEF12345678UL, upper half", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0xDEADBEEF12345678UL, 0x9E3779B97F4A7C15UL, &low));
			Check("Bmi2.X64.MultiplyNoFlags 0xDEADBEEF12345678UL, lower half", (long)expected, (long)low);
		}
		{
			ulong high = Math.BigMul(0xFFFFFFFFFFFFFFFFUL, 0x9E3779B97F4A7C15UL, out ulong expected), low = 7;
			Check("Bmi2.X64.MultiplyNoFlags 0xFFFFFFFFFFFFFFFFUL", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0xFFFFFFFFFFFFFFFFUL, 0x9E3779B97F4A7C15UL));
			Check("Bmi2.X64.MultiplyNoFlags 0xFFFFFFFFFFFFFFFFUL, upper half", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0xFFFFFFFFFFFFFFFFUL, 0x9E3779B97F4A7C15UL, &low));
			Check("Bmi2.X64.MultiplyNoFlags 0xFFFFFFFFFFFFFFFFUL, lower half", (long)expected, (long)low);
		}
		{
			ulong high = Math.BigMul(0x8000000000000001UL, 0x9E3779B97F4A7C15UL, out ulong expected), low = 7;
			Check("Bmi2.X64.MultiplyNoFlags 0x8000000000000001UL", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0x8000000000000001UL, 0x9E3779B97F4A7C15UL));
			Check("Bmi2.X64.MultiplyNoFlags 0x8000000000000001UL, upper half", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0x8000000000000001UL, 0x9E3779B97F4A7C15UL, &low));
			Check("Bmi2.X64.MultiplyNoFlags 0x8000000000000001UL, lower half", (long)expected, (long)low);
		}
		{
			ulong high = Math.BigMul(0x0123456789ABCDEFUL, 0x9E3779B97F4A7C15UL, out ulong expected), low = 7;
			Check("Bmi2.X64.MultiplyNoFlags 0x0123456789ABCDEFUL", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0x0123456789ABCDEFUL, 0x9E3779B97F4A7C15UL));
			Check("Bmi2.X64.MultiplyNoFlags 0x0123456789ABCDEFUL, upper half", (long)high, (long)Bmi2.X64.MultiplyNoFlags(0x0123456789ABCDEFUL, 0x9E3779B97F4A7C15UL, &low));
			Check("Bmi2.X64.MultiplyNoFlags 0x0123456789ABCDEFUL, lower half", (long)expected, (long)low);
		}
	}

	private static void CheckAddressesCpu()
	{
		if (!(X86Base.IsSupported)) return;
		var (highest, b, c, d) = X86Base.CpuId(0, 0);
		var again = X86Base.CpuId(0, 0);
		bool printable = true;
		foreach (int part in new int[] { b, c, d })
			for (int shift = 0; shift < 32; shift += 8) printable &= ((part >> shift) & 0xFF) >= 0x20 && ((part >> shift) & 0xFF) < 0x7F;
		Check("X86Base.CpuId, the highest function", true, highest >= 1);
		Check("X86Base.CpuId, the name of the maker is text", true, printable);
		Check("X86Base.CpuId, the same answer twice", true, again.Eax == highest && again.Ebx == b && again.Ecx == c && again.Edx == d);
		Check("X86Base.CpuId, function 1 says SSE2", true, (X86Base.CpuId(1, 0).Edx & (1 << 26)) != 0);
	}
}
