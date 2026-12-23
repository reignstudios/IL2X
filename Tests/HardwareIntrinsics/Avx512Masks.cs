using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

// The methods of the AVX-512 classes that take a mask or give one as a number: compress and expand, masked loads
// and stores, blends, MoveMask, and MultiShift of AVX-512 VBMI. A mask is a vector whose elements count by their
// top bit. As everywhere in this test, plain code computes each result and prints it, and the intrinsic has to
// agree where the build has its instruction set. This file is generated (the tables at its head are not).
internal static unsafe partial class Program
{
	// The first eight elements of each mask say that only the top bit counts.
	private static readonly byte[] maskBytes = Each(64, i => i < 8 ? new byte[] { 0x80, 0x7F, 0xFF, 0x01, 0x00, 0xC0, 0x40, 0x81 }[i] : (byte)(i * 73 + 41));
	private static readonly short[] maskShorts = Each(32, i => i < 8 ? new short[] { short.MinValue, short.MaxValue, -1, 1, 0, 0x0080, 0x4000, -32767 }[i] : (short)(i * 7919 + 12345));
	private static readonly int[] maskInts = Each(16, i => i < 8 ? new int[] { int.MinValue, int.MaxValue, -1, 1, 0, 0x00800000, 0x40000000, -2147483647 }[i] : i * 1000003 * 7919 + 12345);
	private static readonly long[] maskLongs = { long.MinValue, long.MaxValue, -1, 1, 0, 0x0000000080000000, -9223372036854775807, 0x4000000000000000 };
	private static readonly bool[] pickedBytes = Each(64, i => (maskBytes[i] & 0x80) != 0);
	private static readonly bool[] pickedShorts = Each(32, i => maskShorts[i] < 0);
	private static readonly bool[] pickedInts = Each(16, i => maskInts[i] < 0);
	private static readonly bool[] pickedLongs = Each(8, i => maskLongs[i] < 0);

	/// <summary>The elements of <paramref name="memory"/> a mask picks, and those of <paramref name="merge"/> at the other places.</summary>
	private static T[] Masked<T>(T[] memory, bool[] picked, T[] merge, int count) => Each(count, i => picked[i] ? memory[i] : merge[i]);

	/// <summary>A mask as a number: bit i is set when the mask picks element i.</summary>
	private static long MaskBits(bool[] picked, int count)
	{
		long bits = 0;
		for (int i = 0; i < count; i++)
		{
			if (picked[i]) bits |= 1L << i;
		}
		return bits;
	}

	private static T[] ReadFrom<T>(T* address, int count) where T : unmanaged
	{
		T[] values = new T[count];
		for (int i = 0; i < count; i++) values[i] = address[i];
		return values;
	}

	private static void WriteTo<T>(T* address, T[] values) where T : unmanaged
	{
		for (int i = 0; i < values.Length; i++) address[i] = values[i];
	}

	/// <summary>Each byte of the result is 8 bits of the 64 bit number it lies in, from the bit its control byte names on, around the end.</summary>
	private static byte[] MultiShift(byte[] control, ulong[] value) => Each(control.Length, i => (byte)((value[i / 8] >> (control[i] & 63)) | (value[i / 8] << (64 - (control[i] & 63) & 63))));

	private static void TestAvx512Masks()
	{
		Console.WriteLine("---- AVX-512: methods with a mask ----");
		byte* room = stackalloc byte[192];
		byte* aligned = (byte*)(((nuint)room + 63) & ~(nuint)63);
		ulong[] maskedULongs = Each(8, i => (ulong)wm[i] * 3);
		sbyte[] maskedSBytes = Each(64, i => (sbyte)wc[i]);
		ushort[] maskedUShorts = Each(32, i => (ushort)wt[i]);

		float[] mergefloat = Each(16, i => (float)(-1000.5f - i));
		double[] mergedouble = Each(8, i => (double)(-3000.25 - i));
		int[] mergeint = Each(16, i => (int)(-70000 - i * 11));
		uint[] mergeuint = Each(16, i => (uint)(70000 + i * 11));
		long[] mergelong = Each(8, i => (long)(-70000 - i * 11));
		ulong[] mergeulong = Each(8, i => (ulong)(70000 + i * 11));
		byte[] mergebyte = Each(64, i => (byte)(200 - i * 3));
		sbyte[] mergesbyte = Each(64, i => (sbyte)(200 - i * 3));
		short[] mergeshort = Each(32, i => (short)(200 - i * 3));
		ushort[] mergeushort = Each(32, i => (ushort)(200 - i * 3));
		float[] compressedfloat512 = Expect("floats compressed, 512 bits", Compress(First(mergefloat, 16), pickedInts, wf, 16));
		float[] expandedfloat512 = Expect("floats expanded, 512 bits", Expand(First(mergefloat, 16), pickedInts, wf, 16));
		float[] maskedfloat512 = Expect("floats picked from two, 512 bits", Masked(wf, pickedInts, mergefloat, 16));
		float[] compressedfloat256 = Expect("floats compressed, 256 bits", Compress(First(mergefloat, 8), pickedInts, wf, 8));
		float[] expandedfloat256 = Expect("floats expanded, 256 bits", Expand(First(mergefloat, 8), pickedInts, wf, 8));
		float[] maskedfloat256 = Expect("floats picked from two, 256 bits", Masked(wf, pickedInts, mergefloat, 8));
		float[] compressedfloat128 = Expect("floats compressed, 128 bits", Compress(First(mergefloat, 4), pickedInts, wf, 4));
		float[] expandedfloat128 = Expect("floats expanded, 128 bits", Expand(First(mergefloat, 4), pickedInts, wf, 4));
		float[] maskedfloat128 = Expect("floats picked from two, 128 bits", Masked(wf, pickedInts, mergefloat, 4));
		long bitsfloat = Expect("the mask of floats as a number", MaskBits(pickedInts, 16));
		double[] compresseddouble512 = Expect("doubles compressed, 512 bits", Compress(First(mergedouble, 8), pickedLongs, wd, 8));
		double[] expandeddouble512 = Expect("doubles expanded, 512 bits", Expand(First(mergedouble, 8), pickedLongs, wd, 8));
		double[] maskeddouble512 = Expect("doubles picked from two, 512 bits", Masked(wd, pickedLongs, mergedouble, 8));
		double[] compresseddouble256 = Expect("doubles compressed, 256 bits", Compress(First(mergedouble, 4), pickedLongs, wd, 4));
		double[] expandeddouble256 = Expect("doubles expanded, 256 bits", Expand(First(mergedouble, 4), pickedLongs, wd, 4));
		double[] maskeddouble256 = Expect("doubles picked from two, 256 bits", Masked(wd, pickedLongs, mergedouble, 4));
		double[] compresseddouble128 = Expect("doubles compressed, 128 bits", Compress(First(mergedouble, 2), pickedLongs, wd, 2));
		double[] expandeddouble128 = Expect("doubles expanded, 128 bits", Expand(First(mergedouble, 2), pickedLongs, wd, 2));
		double[] maskeddouble128 = Expect("doubles picked from two, 128 bits", Masked(wd, pickedLongs, mergedouble, 2));
		long bitsdouble = Expect("the mask of doubles as a number", MaskBits(pickedLongs, 8));
		int[] compressedint512 = Expect("ints compressed, 512 bits", Compress(First(mergeint, 16), pickedInts, wi, 16));
		int[] expandedint512 = Expect("ints expanded, 512 bits", Expand(First(mergeint, 16), pickedInts, wi, 16));
		int[] maskedint512 = Expect("ints picked from two, 512 bits", Masked(wi, pickedInts, mergeint, 16));
		int[] compressedint256 = Expect("ints compressed, 256 bits", Compress(First(mergeint, 8), pickedInts, wi, 8));
		int[] expandedint256 = Expect("ints expanded, 256 bits", Expand(First(mergeint, 8), pickedInts, wi, 8));
		int[] maskedint256 = Expect("ints picked from two, 256 bits", Masked(wi, pickedInts, mergeint, 8));
		int[] compressedint128 = Expect("ints compressed, 128 bits", Compress(First(mergeint, 4), pickedInts, wi, 4));
		int[] expandedint128 = Expect("ints expanded, 128 bits", Expand(First(mergeint, 4), pickedInts, wi, 4));
		int[] maskedint128 = Expect("ints picked from two, 128 bits", Masked(wi, pickedInts, mergeint, 4));
		long bitsint = Expect("the mask of ints as a number", MaskBits(pickedInts, 16));
		uint[] compresseduint512 = Expect("unsigned ints compressed, 512 bits", Compress(First(mergeuint, 16), pickedInts, wu, 16));
		uint[] expandeduint512 = Expect("unsigned ints expanded, 512 bits", Expand(First(mergeuint, 16), pickedInts, wu, 16));
		uint[] maskeduint512 = Expect("unsigned ints picked from two, 512 bits", Masked(wu, pickedInts, mergeuint, 16));
		uint[] compresseduint256 = Expect("unsigned ints compressed, 256 bits", Compress(First(mergeuint, 8), pickedInts, wu, 8));
		uint[] expandeduint256 = Expect("unsigned ints expanded, 256 bits", Expand(First(mergeuint, 8), pickedInts, wu, 8));
		uint[] maskeduint256 = Expect("unsigned ints picked from two, 256 bits", Masked(wu, pickedInts, mergeuint, 8));
		uint[] compresseduint128 = Expect("unsigned ints compressed, 128 bits", Compress(First(mergeuint, 4), pickedInts, wu, 4));
		uint[] expandeduint128 = Expect("unsigned ints expanded, 128 bits", Expand(First(mergeuint, 4), pickedInts, wu, 4));
		uint[] maskeduint128 = Expect("unsigned ints picked from two, 128 bits", Masked(wu, pickedInts, mergeuint, 4));
		long bitsuint = Expect("the mask of unsigned ints as a number", MaskBits(pickedInts, 16));
		long[] compressedlong512 = Expect("longs compressed, 512 bits", Compress(First(mergelong, 8), pickedLongs, wl, 8));
		long[] expandedlong512 = Expect("longs expanded, 512 bits", Expand(First(mergelong, 8), pickedLongs, wl, 8));
		long[] maskedlong512 = Expect("longs picked from two, 512 bits", Masked(wl, pickedLongs, mergelong, 8));
		long[] compressedlong256 = Expect("longs compressed, 256 bits", Compress(First(mergelong, 4), pickedLongs, wl, 4));
		long[] expandedlong256 = Expect("longs expanded, 256 bits", Expand(First(mergelong, 4), pickedLongs, wl, 4));
		long[] maskedlong256 = Expect("longs picked from two, 256 bits", Masked(wl, pickedLongs, mergelong, 4));
		long[] compressedlong128 = Expect("longs compressed, 128 bits", Compress(First(mergelong, 2), pickedLongs, wl, 2));
		long[] expandedlong128 = Expect("longs expanded, 128 bits", Expand(First(mergelong, 2), pickedLongs, wl, 2));
		long[] maskedlong128 = Expect("longs picked from two, 128 bits", Masked(wl, pickedLongs, mergelong, 2));
		long bitslong = Expect("the mask of longs as a number", MaskBits(pickedLongs, 8));
		ulong[] compressedulong512 = Expect("unsigned longs compressed, 512 bits", Compress(First(mergeulong, 8), pickedLongs, maskedULongs, 8));
		ulong[] expandedulong512 = Expect("unsigned longs expanded, 512 bits", Expand(First(mergeulong, 8), pickedLongs, maskedULongs, 8));
		ulong[] maskedulong512 = Expect("unsigned longs picked from two, 512 bits", Masked(maskedULongs, pickedLongs, mergeulong, 8));
		ulong[] compressedulong256 = Expect("unsigned longs compressed, 256 bits", Compress(First(mergeulong, 4), pickedLongs, maskedULongs, 4));
		ulong[] expandedulong256 = Expect("unsigned longs expanded, 256 bits", Expand(First(mergeulong, 4), pickedLongs, maskedULongs, 4));
		ulong[] maskedulong256 = Expect("unsigned longs picked from two, 256 bits", Masked(maskedULongs, pickedLongs, mergeulong, 4));
		ulong[] compressedulong128 = Expect("unsigned longs compressed, 128 bits", Compress(First(mergeulong, 2), pickedLongs, maskedULongs, 2));
		ulong[] expandedulong128 = Expect("unsigned longs expanded, 128 bits", Expand(First(mergeulong, 2), pickedLongs, maskedULongs, 2));
		ulong[] maskedulong128 = Expect("unsigned longs picked from two, 128 bits", Masked(maskedULongs, pickedLongs, mergeulong, 2));
		long bitsulong = Expect("the mask of unsigned longs as a number", MaskBits(pickedLongs, 8));
		byte[] maskedbyte512 = Expect("bytes picked from two, 512 bits", Masked(wb, pickedBytes, mergebyte, 64));
		byte[] maskedbyte256 = Expect("bytes picked from two, 256 bits", Masked(wb, pickedBytes, mergebyte, 32));
		byte[] maskedbyte128 = Expect("bytes picked from two, 128 bits", Masked(wb, pickedBytes, mergebyte, 16));
		long bitsbyte = Expect("the mask of bytes as a number", MaskBits(pickedBytes, 64));
		sbyte[] maskedsbyte512 = Expect("signed bytes picked from two, 512 bits", Masked(maskedSBytes, pickedBytes, mergesbyte, 64));
		sbyte[] maskedsbyte256 = Expect("signed bytes picked from two, 256 bits", Masked(maskedSBytes, pickedBytes, mergesbyte, 32));
		sbyte[] maskedsbyte128 = Expect("signed bytes picked from two, 128 bits", Masked(maskedSBytes, pickedBytes, mergesbyte, 16));
		long bitssbyte = Expect("the mask of signed bytes as a number", MaskBits(pickedBytes, 64));
		short[] maskedshort512 = Expect("shorts picked from two, 512 bits", Masked(ws, pickedShorts, mergeshort, 32));
		short[] maskedshort256 = Expect("shorts picked from two, 256 bits", Masked(ws, pickedShorts, mergeshort, 16));
		short[] maskedshort128 = Expect("shorts picked from two, 128 bits", Masked(ws, pickedShorts, mergeshort, 8));
		long bitsshort = Expect("the mask of shorts as a number", MaskBits(pickedShorts, 32));
		ushort[] maskedushort512 = Expect("unsigned shorts picked from two, 512 bits", Masked(maskedUShorts, pickedShorts, mergeushort, 32));
		ushort[] maskedushort256 = Expect("unsigned shorts picked from two, 256 bits", Masked(maskedUShorts, pickedShorts, mergeushort, 16));
		ushort[] maskedushort128 = Expect("unsigned shorts picked from two, 128 bits", Masked(maskedUShorts, pickedShorts, mergeushort, 8));
		long bitsushort = Expect("the mask of unsigned shorts as a number", MaskBits(pickedShorts, 32));

		if (Avx512F.IsSupported)
		{
			{
				Vector512<float> merge = Vector512.Create(mergefloat), mask = Vector512.Create(maskInts).AsSingle(), value = Vector512.Create(wf);
				Check("Avx512F.Compress, floats, 512", compressedfloat512, Avx512F.Compress(merge, mask, value));
				Check("Avx512F.Expand, floats, 512", expandedfloat512, Avx512F.Expand(merge, mask, value));
				float[] memory = First(mergefloat, 16);
				fixed (float* address = wf)
				{
					Check("Avx512F.ExpandLoad, floats, 512", expandedfloat512, Avx512F.ExpandLoad(address, mask, merge));
					Check("Avx512F.MaskLoad, floats, 512", maskedfloat512, Avx512F.MaskLoad(address, mask, merge));
				}
				fixed (float* address = memory) Avx512F.CompressStore(address, mask, value);
				CheckArray("Avx512F.CompressStore, floats, 512", compressedfloat512, memory);
				memory = First(mergefloat, 16);
				fixed (float* address = memory) Avx512F.MaskStore(address, mask, value);
				CheckArray("Avx512F.MaskStore, floats, 512", maskedfloat512, memory);
				WriteTo((float*)aligned, First(wf, 16));
				Check("Avx512F.MaskLoadAligned, floats, 512", maskedfloat512, Avx512F.MaskLoadAligned((float*)aligned, mask, merge));
				WriteTo((float*)aligned, First(mergefloat, 16));
				Avx512F.MaskStoreAligned((float*)aligned, mask, value);
				CheckArray("Avx512F.MaskStoreAligned, floats, 512", maskedfloat512, ReadFrom((float*)aligned, 16));
				Check("Avx512F.MoveMask, floats, 512", bitsfloat & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector512<double> merge = Vector512.Create(mergedouble), mask = Vector512.Create(maskLongs).AsDouble(), value = Vector512.Create(wd);
				Check("Avx512F.Compress, doubles, 512", compresseddouble512, Avx512F.Compress(merge, mask, value));
				Check("Avx512F.Expand, doubles, 512", expandeddouble512, Avx512F.Expand(merge, mask, value));
				double[] memory = First(mergedouble, 8);
				fixed (double* address = wd)
				{
					Check("Avx512F.ExpandLoad, doubles, 512", expandeddouble512, Avx512F.ExpandLoad(address, mask, merge));
					Check("Avx512F.MaskLoad, doubles, 512", maskeddouble512, Avx512F.MaskLoad(address, mask, merge));
				}
				fixed (double* address = memory) Avx512F.CompressStore(address, mask, value);
				CheckArray("Avx512F.CompressStore, doubles, 512", compresseddouble512, memory);
				memory = First(mergedouble, 8);
				fixed (double* address = memory) Avx512F.MaskStore(address, mask, value);
				CheckArray("Avx512F.MaskStore, doubles, 512", maskeddouble512, memory);
				WriteTo((double*)aligned, First(wd, 8));
				Check("Avx512F.MaskLoadAligned, doubles, 512", maskeddouble512, Avx512F.MaskLoadAligned((double*)aligned, mask, merge));
				WriteTo((double*)aligned, First(mergedouble, 8));
				Avx512F.MaskStoreAligned((double*)aligned, mask, value);
				CheckArray("Avx512F.MaskStoreAligned, doubles, 512", maskeddouble512, ReadFrom((double*)aligned, 8));
				Check("Avx512DQ.MoveMask, doubles, 512", bitsdouble & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector512<int> merge = Vector512.Create(mergeint), mask = Vector512.Create(maskInts), value = Vector512.Create(wi);
				Check("Avx512F.Compress, ints, 512", compressedint512, Avx512F.Compress(merge, mask, value));
				Check("Avx512F.Expand, ints, 512", expandedint512, Avx512F.Expand(merge, mask, value));
				int[] memory = First(mergeint, 16);
				fixed (int* address = wi)
				{
					Check("Avx512F.ExpandLoad, ints, 512", expandedint512, Avx512F.ExpandLoad(address, mask, merge));
					Check("Avx512F.MaskLoad, ints, 512", maskedint512, Avx512F.MaskLoad(address, mask, merge));
				}
				fixed (int* address = memory) Avx512F.CompressStore(address, mask, value);
				CheckArray("Avx512F.CompressStore, ints, 512", compressedint512, memory);
				memory = First(mergeint, 16);
				fixed (int* address = memory) Avx512F.MaskStore(address, mask, value);
				CheckArray("Avx512F.MaskStore, ints, 512", maskedint512, memory);
				WriteTo((int*)aligned, First(wi, 16));
				Check("Avx512F.MaskLoadAligned, ints, 512", maskedint512, Avx512F.MaskLoadAligned((int*)aligned, mask, merge));
				WriteTo((int*)aligned, First(mergeint, 16));
				Avx512F.MaskStoreAligned((int*)aligned, mask, value);
				CheckArray("Avx512F.MaskStoreAligned, ints, 512", maskedint512, ReadFrom((int*)aligned, 16));
				Check("Avx512F.MoveMask, ints, 512", bitsint & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector512<uint> merge = Vector512.Create(mergeuint), mask = Vector512.Create(maskInts).AsUInt32(), value = Vector512.Create(wu);
				Check("Avx512F.Compress, unsigned ints, 512", compresseduint512, Avx512F.Compress(merge, mask, value));
				Check("Avx512F.Expand, unsigned ints, 512", expandeduint512, Avx512F.Expand(merge, mask, value));
				uint[] memory = First(mergeuint, 16);
				fixed (uint* address = wu)
				{
					Check("Avx512F.ExpandLoad, unsigned ints, 512", expandeduint512, Avx512F.ExpandLoad(address, mask, merge));
					Check("Avx512F.MaskLoad, unsigned ints, 512", maskeduint512, Avx512F.MaskLoad(address, mask, merge));
				}
				fixed (uint* address = memory) Avx512F.CompressStore(address, mask, value);
				CheckArray("Avx512F.CompressStore, unsigned ints, 512", compresseduint512, memory);
				memory = First(mergeuint, 16);
				fixed (uint* address = memory) Avx512F.MaskStore(address, mask, value);
				CheckArray("Avx512F.MaskStore, unsigned ints, 512", maskeduint512, memory);
				WriteTo((uint*)aligned, First(wu, 16));
				Check("Avx512F.MaskLoadAligned, unsigned ints, 512", maskeduint512, Avx512F.MaskLoadAligned((uint*)aligned, mask, merge));
				WriteTo((uint*)aligned, First(mergeuint, 16));
				Avx512F.MaskStoreAligned((uint*)aligned, mask, value);
				CheckArray("Avx512F.MaskStoreAligned, unsigned ints, 512", maskeduint512, ReadFrom((uint*)aligned, 16));
				Check("Avx512F.MoveMask, unsigned ints, 512", bitsuint & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector512<long> merge = Vector512.Create(mergelong), mask = Vector512.Create(maskLongs), value = Vector512.Create(wl);
				Check("Avx512F.Compress, longs, 512", compressedlong512, Avx512F.Compress(merge, mask, value));
				Check("Avx512F.Expand, longs, 512", expandedlong512, Avx512F.Expand(merge, mask, value));
				long[] memory = First(mergelong, 8);
				fixed (long* address = wl)
				{
					Check("Avx512F.ExpandLoad, longs, 512", expandedlong512, Avx512F.ExpandLoad(address, mask, merge));
					Check("Avx512F.MaskLoad, longs, 512", maskedlong512, Avx512F.MaskLoad(address, mask, merge));
				}
				fixed (long* address = memory) Avx512F.CompressStore(address, mask, value);
				CheckArray("Avx512F.CompressStore, longs, 512", compressedlong512, memory);
				memory = First(mergelong, 8);
				fixed (long* address = memory) Avx512F.MaskStore(address, mask, value);
				CheckArray("Avx512F.MaskStore, longs, 512", maskedlong512, memory);
				WriteTo((long*)aligned, First(wl, 8));
				Check("Avx512F.MaskLoadAligned, longs, 512", maskedlong512, Avx512F.MaskLoadAligned((long*)aligned, mask, merge));
				WriteTo((long*)aligned, First(mergelong, 8));
				Avx512F.MaskStoreAligned((long*)aligned, mask, value);
				CheckArray("Avx512F.MaskStoreAligned, longs, 512", maskedlong512, ReadFrom((long*)aligned, 8));
				Check("Avx512DQ.MoveMask, longs, 512", bitslong & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector512<ulong> merge = Vector512.Create(mergeulong), mask = Vector512.Create(maskLongs).AsUInt64(), value = Vector512.Create(maskedULongs);
				Check("Avx512F.Compress, unsigned longs, 512", compressedulong512, Avx512F.Compress(merge, mask, value));
				Check("Avx512F.Expand, unsigned longs, 512", expandedulong512, Avx512F.Expand(merge, mask, value));
				ulong[] memory = First(mergeulong, 8);
				fixed (ulong* address = maskedULongs)
				{
					Check("Avx512F.ExpandLoad, unsigned longs, 512", expandedulong512, Avx512F.ExpandLoad(address, mask, merge));
					Check("Avx512F.MaskLoad, unsigned longs, 512", maskedulong512, Avx512F.MaskLoad(address, mask, merge));
				}
				fixed (ulong* address = memory) Avx512F.CompressStore(address, mask, value);
				CheckArray("Avx512F.CompressStore, unsigned longs, 512", compressedulong512, memory);
				memory = First(mergeulong, 8);
				fixed (ulong* address = memory) Avx512F.MaskStore(address, mask, value);
				CheckArray("Avx512F.MaskStore, unsigned longs, 512", maskedulong512, memory);
				WriteTo((ulong*)aligned, First(maskedULongs, 8));
				Check("Avx512F.MaskLoadAligned, unsigned longs, 512", maskedulong512, Avx512F.MaskLoadAligned((ulong*)aligned, mask, merge));
				WriteTo((ulong*)aligned, First(mergeulong, 8));
				Avx512F.MaskStoreAligned((ulong*)aligned, mask, value);
				CheckArray("Avx512F.MaskStoreAligned, unsigned longs, 512", maskedulong512, ReadFrom((ulong*)aligned, 8));
				Check("Avx512DQ.MoveMask, unsigned longs, 512", bitsulong & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
		}

		if (Avx512F.VL.IsSupported && Avx512DQ.VL.IsSupported)
		{
			{
				Vector256<float> merge = Vector256.Create(First(mergefloat, 8)), mask = Vector256.Create(First(maskInts, 8)).AsSingle(), value = Vector256.Create(First(wf, 8));
				Check("Avx512F.VL.Compress, floats, 256", compressedfloat256, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, floats, 256", expandedfloat256, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, floats, 256", maskedfloat256, Avx512F.VL.BlendVariable(merge, value, mask));
				float[] memory = First(mergefloat, 8);
				fixed (float* address = wf)
				{
					Check("Avx512F.VL.ExpandLoad, floats, 256", expandedfloat256, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, floats, 256", maskedfloat256, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (float* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, floats, 256", compressedfloat256, memory);
				memory = First(mergefloat, 8);
				fixed (float* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, floats, 256", maskedfloat256, memory);
				WriteTo((float*)aligned, First(wf, 8));
				Check("Avx512F.VL.MaskLoadAligned, floats, 256", maskedfloat256, Avx512F.VL.MaskLoadAligned((float*)aligned, mask, merge));
				WriteTo((float*)aligned, First(mergefloat, 8));
				Avx512F.VL.MaskStoreAligned((float*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, floats, 256", maskedfloat256, ReadFrom((float*)aligned, 8));
				Check("Avx512DQ.MoveMask, floats, 256", bitsfloat & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector128<float> merge = Vector128.Create(First(mergefloat, 4)), mask = Vector128.Create(First(maskInts, 4)).AsSingle(), value = Vector128.Create(First(wf, 4));
				Check("Avx512F.VL.Compress, floats, 128", compressedfloat128, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, floats, 128", expandedfloat128, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, floats, 128", maskedfloat128, Avx512F.VL.BlendVariable(merge, value, mask));
				float[] memory = First(mergefloat, 4);
				fixed (float* address = wf)
				{
					Check("Avx512F.VL.ExpandLoad, floats, 128", expandedfloat128, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, floats, 128", maskedfloat128, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (float* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, floats, 128", compressedfloat128, memory);
				memory = First(mergefloat, 4);
				fixed (float* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, floats, 128", maskedfloat128, memory);
				WriteTo((float*)aligned, First(wf, 4));
				Check("Avx512F.VL.MaskLoadAligned, floats, 128", maskedfloat128, Avx512F.VL.MaskLoadAligned((float*)aligned, mask, merge));
				WriteTo((float*)aligned, First(mergefloat, 4));
				Avx512F.VL.MaskStoreAligned((float*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, floats, 128", maskedfloat128, ReadFrom((float*)aligned, 4));
				Check("Avx512DQ.MoveMask, floats, 128", bitsfloat & 0xf, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector256<double> merge = Vector256.Create(First(mergedouble, 4)), mask = Vector256.Create(First(maskLongs, 4)).AsDouble(), value = Vector256.Create(First(wd, 4));
				Check("Avx512F.VL.Compress, doubles, 256", compresseddouble256, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, doubles, 256", expandeddouble256, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, doubles, 256", maskeddouble256, Avx512F.VL.BlendVariable(merge, value, mask));
				double[] memory = First(mergedouble, 4);
				fixed (double* address = wd)
				{
					Check("Avx512F.VL.ExpandLoad, doubles, 256", expandeddouble256, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, doubles, 256", maskeddouble256, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (double* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, doubles, 256", compresseddouble256, memory);
				memory = First(mergedouble, 4);
				fixed (double* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, doubles, 256", maskeddouble256, memory);
				WriteTo((double*)aligned, First(wd, 4));
				Check("Avx512F.VL.MaskLoadAligned, doubles, 256", maskeddouble256, Avx512F.VL.MaskLoadAligned((double*)aligned, mask, merge));
				WriteTo((double*)aligned, First(mergedouble, 4));
				Avx512F.VL.MaskStoreAligned((double*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, doubles, 256", maskeddouble256, ReadFrom((double*)aligned, 4));
				Check("Avx512DQ.MoveMask, doubles, 256", bitsdouble & 0xf, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector128<double> merge = Vector128.Create(First(mergedouble, 2)), mask = Vector128.Create(First(maskLongs, 2)).AsDouble(), value = Vector128.Create(First(wd, 2));
				Check("Avx512F.VL.Compress, doubles, 128", compresseddouble128, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, doubles, 128", expandeddouble128, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, doubles, 128", maskeddouble128, Avx512F.VL.BlendVariable(merge, value, mask));
				double[] memory = First(mergedouble, 2);
				fixed (double* address = wd)
				{
					Check("Avx512F.VL.ExpandLoad, doubles, 128", expandeddouble128, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, doubles, 128", maskeddouble128, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (double* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, doubles, 128", compresseddouble128, memory);
				memory = First(mergedouble, 2);
				fixed (double* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, doubles, 128", maskeddouble128, memory);
				WriteTo((double*)aligned, First(wd, 2));
				Check("Avx512F.VL.MaskLoadAligned, doubles, 128", maskeddouble128, Avx512F.VL.MaskLoadAligned((double*)aligned, mask, merge));
				WriteTo((double*)aligned, First(mergedouble, 2));
				Avx512F.VL.MaskStoreAligned((double*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, doubles, 128", maskeddouble128, ReadFrom((double*)aligned, 2));
				Check("Avx512DQ.MoveMask, doubles, 128", bitsdouble & 0x3, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector256<int> merge = Vector256.Create(First(mergeint, 8)), mask = Vector256.Create(First(maskInts, 8)), value = Vector256.Create(First(wi, 8));
				Check("Avx512F.VL.Compress, ints, 256", compressedint256, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, ints, 256", expandedint256, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, ints, 256", maskedint256, Avx512F.VL.BlendVariable(merge, value, mask));
				int[] memory = First(mergeint, 8);
				fixed (int* address = wi)
				{
					Check("Avx512F.VL.ExpandLoad, ints, 256", expandedint256, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, ints, 256", maskedint256, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (int* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, ints, 256", compressedint256, memory);
				memory = First(mergeint, 8);
				fixed (int* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, ints, 256", maskedint256, memory);
				WriteTo((int*)aligned, First(wi, 8));
				Check("Avx512F.VL.MaskLoadAligned, ints, 256", maskedint256, Avx512F.VL.MaskLoadAligned((int*)aligned, mask, merge));
				WriteTo((int*)aligned, First(mergeint, 8));
				Avx512F.VL.MaskStoreAligned((int*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, ints, 256", maskedint256, ReadFrom((int*)aligned, 8));
				Check("Avx512DQ.MoveMask, ints, 256", bitsint & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector128<int> merge = Vector128.Create(First(mergeint, 4)), mask = Vector128.Create(First(maskInts, 4)), value = Vector128.Create(First(wi, 4));
				Check("Avx512F.VL.Compress, ints, 128", compressedint128, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, ints, 128", expandedint128, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, ints, 128", maskedint128, Avx512F.VL.BlendVariable(merge, value, mask));
				int[] memory = First(mergeint, 4);
				fixed (int* address = wi)
				{
					Check("Avx512F.VL.ExpandLoad, ints, 128", expandedint128, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, ints, 128", maskedint128, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (int* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, ints, 128", compressedint128, memory);
				memory = First(mergeint, 4);
				fixed (int* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, ints, 128", maskedint128, memory);
				WriteTo((int*)aligned, First(wi, 4));
				Check("Avx512F.VL.MaskLoadAligned, ints, 128", maskedint128, Avx512F.VL.MaskLoadAligned((int*)aligned, mask, merge));
				WriteTo((int*)aligned, First(mergeint, 4));
				Avx512F.VL.MaskStoreAligned((int*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, ints, 128", maskedint128, ReadFrom((int*)aligned, 4));
				Check("Avx512DQ.MoveMask, ints, 128", bitsint & 0xf, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector256<uint> merge = Vector256.Create(First(mergeuint, 8)), mask = Vector256.Create(First(maskInts, 8)).AsUInt32(), value = Vector256.Create(First(wu, 8));
				Check("Avx512F.VL.Compress, unsigned ints, 256", compresseduint256, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, unsigned ints, 256", expandeduint256, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, unsigned ints, 256", maskeduint256, Avx512F.VL.BlendVariable(merge, value, mask));
				uint[] memory = First(mergeuint, 8);
				fixed (uint* address = wu)
				{
					Check("Avx512F.VL.ExpandLoad, unsigned ints, 256", expandeduint256, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, unsigned ints, 256", maskeduint256, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (uint* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, unsigned ints, 256", compresseduint256, memory);
				memory = First(mergeuint, 8);
				fixed (uint* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, unsigned ints, 256", maskeduint256, memory);
				WriteTo((uint*)aligned, First(wu, 8));
				Check("Avx512F.VL.MaskLoadAligned, unsigned ints, 256", maskeduint256, Avx512F.VL.MaskLoadAligned((uint*)aligned, mask, merge));
				WriteTo((uint*)aligned, First(mergeuint, 8));
				Avx512F.VL.MaskStoreAligned((uint*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, unsigned ints, 256", maskeduint256, ReadFrom((uint*)aligned, 8));
				Check("Avx512DQ.MoveMask, unsigned ints, 256", bitsuint & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector128<uint> merge = Vector128.Create(First(mergeuint, 4)), mask = Vector128.Create(First(maskInts, 4)).AsUInt32(), value = Vector128.Create(First(wu, 4));
				Check("Avx512F.VL.Compress, unsigned ints, 128", compresseduint128, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, unsigned ints, 128", expandeduint128, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, unsigned ints, 128", maskeduint128, Avx512F.VL.BlendVariable(merge, value, mask));
				uint[] memory = First(mergeuint, 4);
				fixed (uint* address = wu)
				{
					Check("Avx512F.VL.ExpandLoad, unsigned ints, 128", expandeduint128, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, unsigned ints, 128", maskeduint128, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (uint* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, unsigned ints, 128", compresseduint128, memory);
				memory = First(mergeuint, 4);
				fixed (uint* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, unsigned ints, 128", maskeduint128, memory);
				WriteTo((uint*)aligned, First(wu, 4));
				Check("Avx512F.VL.MaskLoadAligned, unsigned ints, 128", maskeduint128, Avx512F.VL.MaskLoadAligned((uint*)aligned, mask, merge));
				WriteTo((uint*)aligned, First(mergeuint, 4));
				Avx512F.VL.MaskStoreAligned((uint*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, unsigned ints, 128", maskeduint128, ReadFrom((uint*)aligned, 4));
				Check("Avx512DQ.MoveMask, unsigned ints, 128", bitsuint & 0xf, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector256<long> merge = Vector256.Create(First(mergelong, 4)), mask = Vector256.Create(First(maskLongs, 4)), value = Vector256.Create(First(wl, 4));
				Check("Avx512F.VL.Compress, longs, 256", compressedlong256, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, longs, 256", expandedlong256, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, longs, 256", maskedlong256, Avx512F.VL.BlendVariable(merge, value, mask));
				long[] memory = First(mergelong, 4);
				fixed (long* address = wl)
				{
					Check("Avx512F.VL.ExpandLoad, longs, 256", expandedlong256, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, longs, 256", maskedlong256, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (long* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, longs, 256", compressedlong256, memory);
				memory = First(mergelong, 4);
				fixed (long* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, longs, 256", maskedlong256, memory);
				WriteTo((long*)aligned, First(wl, 4));
				Check("Avx512F.VL.MaskLoadAligned, longs, 256", maskedlong256, Avx512F.VL.MaskLoadAligned((long*)aligned, mask, merge));
				WriteTo((long*)aligned, First(mergelong, 4));
				Avx512F.VL.MaskStoreAligned((long*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, longs, 256", maskedlong256, ReadFrom((long*)aligned, 4));
				Check("Avx512DQ.MoveMask, longs, 256", bitslong & 0xf, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector128<long> merge = Vector128.Create(First(mergelong, 2)), mask = Vector128.Create(First(maskLongs, 2)), value = Vector128.Create(First(wl, 2));
				Check("Avx512F.VL.Compress, longs, 128", compressedlong128, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, longs, 128", expandedlong128, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, longs, 128", maskedlong128, Avx512F.VL.BlendVariable(merge, value, mask));
				long[] memory = First(mergelong, 2);
				fixed (long* address = wl)
				{
					Check("Avx512F.VL.ExpandLoad, longs, 128", expandedlong128, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, longs, 128", maskedlong128, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (long* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, longs, 128", compressedlong128, memory);
				memory = First(mergelong, 2);
				fixed (long* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, longs, 128", maskedlong128, memory);
				WriteTo((long*)aligned, First(wl, 2));
				Check("Avx512F.VL.MaskLoadAligned, longs, 128", maskedlong128, Avx512F.VL.MaskLoadAligned((long*)aligned, mask, merge));
				WriteTo((long*)aligned, First(mergelong, 2));
				Avx512F.VL.MaskStoreAligned((long*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, longs, 128", maskedlong128, ReadFrom((long*)aligned, 2));
				Check("Avx512DQ.MoveMask, longs, 128", bitslong & 0x3, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector256<ulong> merge = Vector256.Create(First(mergeulong, 4)), mask = Vector256.Create(First(maskLongs, 4)).AsUInt64(), value = Vector256.Create(First(maskedULongs, 4));
				Check("Avx512F.VL.Compress, unsigned longs, 256", compressedulong256, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, unsigned longs, 256", expandedulong256, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, unsigned longs, 256", maskedulong256, Avx512F.VL.BlendVariable(merge, value, mask));
				ulong[] memory = First(mergeulong, 4);
				fixed (ulong* address = maskedULongs)
				{
					Check("Avx512F.VL.ExpandLoad, unsigned longs, 256", expandedulong256, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, unsigned longs, 256", maskedulong256, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (ulong* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, unsigned longs, 256", compressedulong256, memory);
				memory = First(mergeulong, 4);
				fixed (ulong* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, unsigned longs, 256", maskedulong256, memory);
				WriteTo((ulong*)aligned, First(maskedULongs, 4));
				Check("Avx512F.VL.MaskLoadAligned, unsigned longs, 256", maskedulong256, Avx512F.VL.MaskLoadAligned((ulong*)aligned, mask, merge));
				WriteTo((ulong*)aligned, First(mergeulong, 4));
				Avx512F.VL.MaskStoreAligned((ulong*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, unsigned longs, 256", maskedulong256, ReadFrom((ulong*)aligned, 4));
				Check("Avx512DQ.MoveMask, unsigned longs, 256", bitsulong & 0xf, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector128<ulong> merge = Vector128.Create(First(mergeulong, 2)), mask = Vector128.Create(First(maskLongs, 2)).AsUInt64(), value = Vector128.Create(First(maskedULongs, 2));
				Check("Avx512F.VL.Compress, unsigned longs, 128", compressedulong128, Avx512F.VL.Compress(merge, mask, value));
				Check("Avx512F.VL.Expand, unsigned longs, 128", expandedulong128, Avx512F.VL.Expand(merge, mask, value));
				Check("Avx512F.VL.BlendVariable, unsigned longs, 128", maskedulong128, Avx512F.VL.BlendVariable(merge, value, mask));
				ulong[] memory = First(mergeulong, 2);
				fixed (ulong* address = maskedULongs)
				{
					Check("Avx512F.VL.ExpandLoad, unsigned longs, 128", expandedulong128, Avx512F.VL.ExpandLoad(address, mask, merge));
					Check("Avx512F.VL.MaskLoad, unsigned longs, 128", maskedulong128, Avx512F.VL.MaskLoad(address, mask, merge));
				}
				fixed (ulong* address = memory) Avx512F.VL.CompressStore(address, mask, value);
				CheckArray("Avx512F.VL.CompressStore, unsigned longs, 128", compressedulong128, memory);
				memory = First(mergeulong, 2);
				fixed (ulong* address = memory) Avx512F.VL.MaskStore(address, mask, value);
				CheckArray("Avx512F.VL.MaskStore, unsigned longs, 128", maskedulong128, memory);
				WriteTo((ulong*)aligned, First(maskedULongs, 2));
				Check("Avx512F.VL.MaskLoadAligned, unsigned longs, 128", maskedulong128, Avx512F.VL.MaskLoadAligned((ulong*)aligned, mask, merge));
				WriteTo((ulong*)aligned, First(mergeulong, 2));
				Avx512F.VL.MaskStoreAligned((ulong*)aligned, mask, value);
				CheckArray("Avx512F.VL.MaskStoreAligned, unsigned longs, 128", maskedulong128, ReadFrom((ulong*)aligned, 2));
				Check("Avx512DQ.MoveMask, unsigned longs, 128", bitsulong & 0x3, (long)(uint)Avx512DQ.MoveMask(mask));
			}
		}

		if (Avx512BW.IsSupported)
		{
			{
				Vector512<byte> merge = Vector512.Create(mergebyte), mask = Vector512.Create(maskBytes), value = Vector512.Create(wb);
				byte[] memory = First(mergebyte, 64);
				fixed (byte* address = wb)
				{
					Check("Avx512BW.MaskLoad, bytes, 512", maskedbyte512, Avx512BW.MaskLoad(address, mask, merge));
				}
				fixed (byte* address = memory) Avx512BW.MaskStore(address, mask, value);
				CheckArray("Avx512BW.MaskStore, bytes, 512", maskedbyte512, memory);
				Check("Avx512BW.MoveMask, bytes, 512", bitsbyte, Avx512BW.MoveMask(mask));
			}
			{
				Vector512<sbyte> merge = Vector512.Create(mergesbyte), mask = Vector512.Create(maskBytes).AsSByte(), value = Vector512.Create(maskedSBytes);
				sbyte[] memory = First(mergesbyte, 64);
				fixed (sbyte* address = maskedSBytes)
				{
					Check("Avx512BW.MaskLoad, signed bytes, 512", maskedsbyte512, Avx512BW.MaskLoad(address, mask, merge));
				}
				fixed (sbyte* address = memory) Avx512BW.MaskStore(address, mask, value);
				CheckArray("Avx512BW.MaskStore, signed bytes, 512", maskedsbyte512, memory);
				Check("Avx512BW.MoveMask, signed bytes, 512", bitssbyte, Avx512BW.MoveMask(mask));
			}
			{
				Vector512<short> merge = Vector512.Create(mergeshort), mask = Vector512.Create(maskShorts), value = Vector512.Create(ws);
				short[] memory = First(mergeshort, 32);
				fixed (short* address = ws)
				{
					Check("Avx512BW.MaskLoad, shorts, 512", maskedshort512, Avx512BW.MaskLoad(address, mask, merge));
				}
				fixed (short* address = memory) Avx512BW.MaskStore(address, mask, value);
				CheckArray("Avx512BW.MaskStore, shorts, 512", maskedshort512, memory);
				Check("Avx512BW.MoveMask, shorts, 512", bitsshort & 0xffffffff, (long)(uint)Avx512BW.MoveMask(mask));
			}
			{
				Vector512<ushort> merge = Vector512.Create(mergeushort), mask = Vector512.Create(maskShorts).AsUInt16(), value = Vector512.Create(maskedUShorts);
				ushort[] memory = First(mergeushort, 32);
				fixed (ushort* address = maskedUShorts)
				{
					Check("Avx512BW.MaskLoad, unsigned shorts, 512", maskedushort512, Avx512BW.MaskLoad(address, mask, merge));
				}
				fixed (ushort* address = memory) Avx512BW.MaskStore(address, mask, value);
				CheckArray("Avx512BW.MaskStore, unsigned shorts, 512", maskedushort512, memory);
				Check("Avx512BW.MoveMask, unsigned shorts, 512", bitsushort & 0xffffffff, (long)(uint)Avx512BW.MoveMask(mask));
			}
		}

		if (Avx512BW.VL.IsSupported && Avx512DQ.VL.IsSupported)
		{
			{
				Vector256<byte> merge = Vector256.Create(First(mergebyte, 32)), mask = Vector256.Create(First(maskBytes, 32)), value = Vector256.Create(First(wb, 32));
				Check("Avx512BW.VL.BlendVariable, bytes, 256", maskedbyte256, Avx512BW.VL.BlendVariable(merge, value, mask));
				byte[] memory = First(mergebyte, 32);
				fixed (byte* address = wb)
				{
					Check("Avx512BW.VL.MaskLoad, bytes, 256", maskedbyte256, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (byte* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, bytes, 256", maskedbyte256, memory);
				Check("Avx512BW.MoveMask, bytes, 256", bitsbyte & 0xffffffff, (long)(uint)Avx512BW.MoveMask(mask));
			}
			{
				Vector128<byte> merge = Vector128.Create(First(mergebyte, 16)), mask = Vector128.Create(First(maskBytes, 16)), value = Vector128.Create(First(wb, 16));
				Check("Avx512BW.VL.BlendVariable, bytes, 128", maskedbyte128, Avx512BW.VL.BlendVariable(merge, value, mask));
				byte[] memory = First(mergebyte, 16);
				fixed (byte* address = wb)
				{
					Check("Avx512BW.VL.MaskLoad, bytes, 128", maskedbyte128, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (byte* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, bytes, 128", maskedbyte128, memory);
				Check("Avx512F.MoveMask, bytes, 128", bitsbyte & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector256<sbyte> merge = Vector256.Create(First(mergesbyte, 32)), mask = Vector256.Create(First(maskBytes, 32)).AsSByte(), value = Vector256.Create(First(maskedSBytes, 32));
				Check("Avx512BW.VL.BlendVariable, signed bytes, 256", maskedsbyte256, Avx512BW.VL.BlendVariable(merge, value, mask));
				sbyte[] memory = First(mergesbyte, 32);
				fixed (sbyte* address = maskedSBytes)
				{
					Check("Avx512BW.VL.MaskLoad, signed bytes, 256", maskedsbyte256, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (sbyte* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, signed bytes, 256", maskedsbyte256, memory);
				Check("Avx512BW.MoveMask, signed bytes, 256", bitssbyte & 0xffffffff, (long)(uint)Avx512BW.MoveMask(mask));
			}
			{
				Vector128<sbyte> merge = Vector128.Create(First(mergesbyte, 16)), mask = Vector128.Create(First(maskBytes, 16)).AsSByte(), value = Vector128.Create(First(maskedSBytes, 16));
				Check("Avx512BW.VL.BlendVariable, signed bytes, 128", maskedsbyte128, Avx512BW.VL.BlendVariable(merge, value, mask));
				sbyte[] memory = First(mergesbyte, 16);
				fixed (sbyte* address = maskedSBytes)
				{
					Check("Avx512BW.VL.MaskLoad, signed bytes, 128", maskedsbyte128, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (sbyte* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, signed bytes, 128", maskedsbyte128, memory);
				Check("Avx512F.MoveMask, signed bytes, 128", bitssbyte & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector256<short> merge = Vector256.Create(First(mergeshort, 16)), mask = Vector256.Create(First(maskShorts, 16)), value = Vector256.Create(First(ws, 16));
				Check("Avx512BW.VL.BlendVariable, shorts, 256", maskedshort256, Avx512BW.VL.BlendVariable(merge, value, mask));
				short[] memory = First(mergeshort, 16);
				fixed (short* address = ws)
				{
					Check("Avx512BW.VL.MaskLoad, shorts, 256", maskedshort256, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (short* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, shorts, 256", maskedshort256, memory);
				Check("Avx512F.MoveMask, shorts, 256", bitsshort & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector128<short> merge = Vector128.Create(First(mergeshort, 8)), mask = Vector128.Create(First(maskShorts, 8)), value = Vector128.Create(First(ws, 8));
				Check("Avx512BW.VL.BlendVariable, shorts, 128", maskedshort128, Avx512BW.VL.BlendVariable(merge, value, mask));
				short[] memory = First(mergeshort, 8);
				fixed (short* address = ws)
				{
					Check("Avx512BW.VL.MaskLoad, shorts, 128", maskedshort128, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (short* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, shorts, 128", maskedshort128, memory);
				Check("Avx512DQ.MoveMask, shorts, 128", bitsshort & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
			{
				Vector256<ushort> merge = Vector256.Create(First(mergeushort, 16)), mask = Vector256.Create(First(maskShorts, 16)).AsUInt16(), value = Vector256.Create(First(maskedUShorts, 16));
				Check("Avx512BW.VL.BlendVariable, unsigned shorts, 256", maskedushort256, Avx512BW.VL.BlendVariable(merge, value, mask));
				ushort[] memory = First(mergeushort, 16);
				fixed (ushort* address = maskedUShorts)
				{
					Check("Avx512BW.VL.MaskLoad, unsigned shorts, 256", maskedushort256, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (ushort* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, unsigned shorts, 256", maskedushort256, memory);
				Check("Avx512F.MoveMask, unsigned shorts, 256", bitsushort & 0xffff, (long)(uint)Avx512F.MoveMask(mask));
			}
			{
				Vector128<ushort> merge = Vector128.Create(First(mergeushort, 8)), mask = Vector128.Create(First(maskShorts, 8)).AsUInt16(), value = Vector128.Create(First(maskedUShorts, 8));
				Check("Avx512BW.VL.BlendVariable, unsigned shorts, 128", maskedushort128, Avx512BW.VL.BlendVariable(merge, value, mask));
				ushort[] memory = First(mergeushort, 8);
				fixed (ushort* address = maskedUShorts)
				{
					Check("Avx512BW.VL.MaskLoad, unsigned shorts, 128", maskedushort128, Avx512BW.VL.MaskLoad(address, mask, merge));
				}
				fixed (ushort* address = memory) Avx512BW.VL.MaskStore(address, mask, value);
				CheckArray("Avx512BW.VL.MaskStore, unsigned shorts, 128", maskedushort128, memory);
				Check("Avx512DQ.MoveMask, unsigned shorts, 128", bitsushort & 0xff, (long)(uint)Avx512DQ.MoveMask(mask));
			}
		}

		// BW has the loads and stores of whole vectors of bytes and 16 bit numbers once more
		if (Avx512BW.IsSupported)
		{
			byte[] memory = new byte[64];
			fixed (byte* from = wb, to = memory)
			{
				Avx512BW.Store(to, Avx512BW.LoadVector512(from));
				CheckArray("Avx512BW.LoadVector512 and Store, bytes", wb, memory);
				Avx512BW.Store((sbyte*)to, Avx512BW.LoadVector512((sbyte*)from));
				Avx512BW.Store((short*)to, Avx512BW.LoadVector512((short*)from));
				Avx512BW.Store((ushort*)to, Avx512BW.LoadVector512((ushort*)from));
				CheckArray("Avx512BW.LoadVector512 and Store, 16 bit numbers", wb, memory);
			}
		}

		ulong[] shifted = Each(8, i => (ulong)wl[i] * 0x9E3779B97F4A7C15 + (ulong)i);
		byte[] shiftedBytes = Expect("bytes of 64 bit numbers, each from its own bit on", MultiShift(wc, shifted));
		if (Avx512Vbmi.IsSupported)
		{
			Check("Avx512Vbmi.MultiShift, bytes", shiftedBytes, Avx512Vbmi.MultiShift(Vector512.Create(wc), Vector512.Create(shifted)));
			Check("Avx512Vbmi.MultiShift, signed bytes", shiftedBytes, Avx512Vbmi.MultiShift(Vector512.Create(wc).AsSByte(), Vector512.Create(shifted).AsInt64()).AsByte());
			Check("Avx512Vbmi.VL.MultiShift, bytes, 256", First(shiftedBytes, 32), Avx512Vbmi.VL.MultiShift(Vector256.Create(First(wc, 32)), Vector256.Create(First(shifted, 4))));
			Check("Avx512Vbmi.VL.MultiShift, signed bytes, 256", First(shiftedBytes, 32), Avx512Vbmi.VL.MultiShift(Vector256.Create(First(wc, 32)).AsSByte(), Vector256.Create(First(shifted, 4)).AsInt64()).AsByte());
			Check("Avx512Vbmi.VL.MultiShift, bytes, 128", First(shiftedBytes, 16), Avx512Vbmi.VL.MultiShift(Vector128.Create(First(wc, 16)), Vector128.Create(First(shifted, 2))));
			Check("Avx512Vbmi.VL.MultiShift, signed bytes, 128", First(shiftedBytes, 16), Avx512Vbmi.VL.MultiShift(Vector128.Create(First(wc, 16)).AsSByte(), Vector128.Create(First(shifted, 2)).AsInt64()).AsByte());
		}
	}
}
