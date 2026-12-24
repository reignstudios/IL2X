using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

// The extensions of x64 that came after AVX-512 VBMI: GFNI, VPCLMULQDQ, AVX-512 VBMI2, AVX-512 VNNI,
// AVX-VNNI-INT8, AVX-VNNI-INT16 and SERIALIZE (--simd-extension gfni, vpclmulqdq, avx512vbmi2, avx512vnni,
// avxvnniint8, avxvnniint16, serialize). As everywhere in this test, plain code computes each result and prints
// it, and the intrinsic has to agree where the build has its extension.
internal static unsafe partial class Program
{
	// ---- GFNI, as plain code ----

	private static int Parity(int value)
	{
		int parity = 0;
		for (; value != 0; value &= value - 1) parity ^= 1;
		return parity;
	}

	/// <summary>The number whose product with <paramref name="value"/> in the field of AES is 1; 0 for 0.</summary>
	private static byte InverseInField(byte value)
	{
		for (int other = 1; other < 256; other++)
		{
			if (Times(value, other) == 1) return (byte)other;
		}
		return 0;
	}

	/// <summary>
	/// A byte as 8 bits times a matrix of 8 by 8 bits, plus 8 bits: bit i of the result is the parity of the
	/// bits the byte shares with byte 7 - i of the matrix, changed by bit i of <paramref name="add"/>.
	/// </summary>
	private static byte Affine(byte value, ulong matrix, byte add)
	{
		int result = 0;
		for (int bit = 0; bit < 8; bit++) result |= Parity((byte)(matrix >> (8 * (7 - bit))) & value) << bit;
		return (byte)(result ^ add);
	}

	private static void TestGaloisField()
	{
		Console.WriteLine("---- the field of AES ----");
		const ulong SboxMatrix = 0xF1E3C78F1F3E7CF8, Identity = 0x0102040810204080;
		ulong[] matrices = Each(8, i => i == 0 ? SboxMatrix : i == 1 ? Identity : (ulong)wl[i] * 0x9E3779B97F4A7C15 + (ulong)i);

		// the substitution table of AES is the inverse of each number, then one matrix and 0x63 for all
		CheckArray("the substitution table of AES from inverses", sbox, Each(256, i => Affine(InverseInField((byte)i), SboxMatrix, 0x63)));
		CheckArray("the matrix that changes nothing", wb, Each(64, i => Affine(wb[i], Identity, 0)));

		byte[] products = Expect("products", Each(64, i => Times(wb[i], wc[i])));
		byte[] transformed = Expect("transformed", Each(64, i => Affine(wb[i], matrices[i / 8], 0x63)));
		byte[] transformedPlain = Expect("transformed, nothing added", Each(64, i => Affine(wb[i], matrices[i / 8], 0)));
		byte[] inverses = Expect("inverses transformed", Each(64, i => Affine(InverseInField(wb[i]), matrices[i / 8], 0x63)));
		byte[] inversesAll = Expect("inverses transformed, all bits changed", Each(64, i => Affine(InverseInField(wb[i]), matrices[i / 8], 0xFF)));

		if (Gfni.IsSupported)
		{
			Vector128<byte> x = Vector128.Create(wb), y = Vector128.Create(wc), a = Vector128.Create(matrices).AsByte();
			Check("Gfni.GaloisFieldMultiply", Each(16, i => products[i]), Gfni.GaloisFieldMultiply(x, y));
			Check("Gfni.GaloisFieldAffineTransform", Each(16, i => transformed[i]), Gfni.GaloisFieldAffineTransform(x, a, 0x63));
			Check("Gfni.GaloisFieldAffineTransform, nothing added", Each(16, i => transformedPlain[i]), Gfni.GaloisFieldAffineTransform(x, a, 0));
			Check("Gfni.GaloisFieldAffineTransformInverse", Each(16, i => inverses[i]), Gfni.GaloisFieldAffineTransformInverse(x, a, 0x63));
			Check("Gfni.GaloisFieldAffineTransformInverse, all bits changed", Each(16, i => inversesAll[i]), Gfni.GaloisFieldAffineTransformInverse(x, a, 0xFF));
		}

		if (Gfni.V256.IsSupported)
		{
			Vector256<byte> x = Vector256.Create(wb), y = Vector256.Create(wc), a = Vector256.Create(matrices).AsByte();
			Check("Gfni.V256.GaloisFieldMultiply", Each(32, i => products[i]), Gfni.V256.GaloisFieldMultiply(x, y));
			Check("Gfni.V256.GaloisFieldAffineTransform", Each(32, i => transformed[i]), Gfni.V256.GaloisFieldAffineTransform(x, a, 0x63));
			Check("Gfni.V256.GaloisFieldAffineTransform, nothing added", Each(32, i => transformedPlain[i]), Gfni.V256.GaloisFieldAffineTransform(x, a, 0));
			Check("Gfni.V256.GaloisFieldAffineTransformInverse", Each(32, i => inverses[i]), Gfni.V256.GaloisFieldAffineTransformInverse(x, a, 0x63));
			Check("Gfni.V256.GaloisFieldAffineTransformInverse, all bits changed", Each(32, i => inversesAll[i]), Gfni.V256.GaloisFieldAffineTransformInverse(x, a, 0xFF));
		}

		if (Gfni.V512.IsSupported)
		{
			Vector512<byte> x = Vector512.Create(wb), y = Vector512.Create(wc), a = Vector512.Create(matrices).AsByte();
			Check("Gfni.V512.GaloisFieldMultiply", products, Gfni.V512.GaloisFieldMultiply(x, y));
			Check("Gfni.V512.GaloisFieldAffineTransform", transformed, Gfni.V512.GaloisFieldAffineTransform(x, a, 0x63));
			Check("Gfni.V512.GaloisFieldAffineTransform, nothing added", transformedPlain, Gfni.V512.GaloisFieldAffineTransform(x, a, 0));
			Check("Gfni.V512.GaloisFieldAffineTransformInverse", inverses, Gfni.V512.GaloisFieldAffineTransformInverse(x, a, 0x63));
			Check("Gfni.V512.GaloisFieldAffineTransformInverse, all bits changed", inversesAll, Gfni.V512.GaloisFieldAffineTransformInverse(x, a, 0xFF));
		}
	}

	// ---- VPCLMULQDQ ----

	/// <summary>One product of polynomials for each 128 bits: of the lower or upper 64 bits of each side there.</summary>
	private static ulong[] WideProducts(ulong[] left, ulong[] right, int leftHalf, int rightHalf)
	{
		ulong[] result = new ulong[8];
		for (int lane = 0; lane < 4; lane++)
		{
			ulong[] product = PolynomialMultiply(left[2 * lane + leftHalf], right[2 * lane + rightHalf]);
			result[2 * lane] = product[0];
			result[2 * lane + 1] = product[1];
		}
		return result;
	}

	private static void TestWidePolynomials()
	{
		Console.WriteLine("---- products of polynomials, one for each 128 bits ----");
		ulong[] left = Each(8, i => (ulong)wl[i] * 0x9E3779B97F4A7C15 + 0x8000000000000001);
		ulong[] right = Each(8, i => (ulong)wm[7 - i] * 0xC2B2AE3D27D4EB4F ^ 0xFEDCBA9876543210);
		ulong[] lowers = Expect("lower halves", WideProducts(left, right, 0, 0));
		ulong[] uppers = Expect("upper halves", WideProducts(left, right, 1, 1));
		ulong[] upperAndLower = Expect("upper and lower", WideProducts(left, right, 1, 0));
		ulong[] lowerAndUpper = Expect("lower and upper", WideProducts(left, right, 0, 1));

		if (Pclmulqdq.V256.IsSupported)
		{
			// bit 0 of the constant picks the half of the left vector, bit 4 the half of the right one
			Vector256<ulong> a = Vector256.Create(left), b = Vector256.Create(right);
			Check("Pclmulqdq.V256.CarrylessMultiply, lower halves", Each(4, i => lowers[i]), Pclmulqdq.V256.CarrylessMultiply(a, b, 0x00));
			Check("Pclmulqdq.V256.CarrylessMultiply, upper halves", Each(4, i => uppers[i]), Pclmulqdq.V256.CarrylessMultiply(a, b, 0x11));
			Check("Pclmulqdq.V256.CarrylessMultiply, upper and lower", Each(4, i => upperAndLower[i]), Pclmulqdq.V256.CarrylessMultiply(a, b, 0x01));
			Check("Pclmulqdq.V256.CarrylessMultiply, lower and upper, long", Each(4, i => (long)lowerAndUpper[i]), Pclmulqdq.V256.CarrylessMultiply(a.AsInt64(), b.AsInt64(), 0x10));
		}

		if (Pclmulqdq.V512.IsSupported)
		{
			// bit 0 of the constant picks the half of the left vector, bit 4 the half of the right one
			Vector512<ulong> a = Vector512.Create(left), b = Vector512.Create(right);
			Check("Pclmulqdq.V512.CarrylessMultiply, lower halves", lowers, Pclmulqdq.V512.CarrylessMultiply(a, b, 0x00));
			Check("Pclmulqdq.V512.CarrylessMultiply, upper halves", uppers, Pclmulqdq.V512.CarrylessMultiply(a, b, 0x11));
			Check("Pclmulqdq.V512.CarrylessMultiply, upper and lower", upperAndLower, Pclmulqdq.V512.CarrylessMultiply(a, b, 0x01));
			Check("Pclmulqdq.V512.CarrylessMultiply, lower and upper, long", Each(8, i => (long)lowerAndUpper[i]), Pclmulqdq.V512.CarrylessMultiply(a.AsInt64(), b.AsInt64(), 0x10));
		}
	}

	// ---- AVX-512 VBMI2, as plain code ----

	/// <summary>The elements a mask picks, moved together to the low end; the other places keep what <paramref name="merge"/> has.</summary>
	private static T[] Compress<T>(T[] merge, bool[] picked, T[] value, int count)
	{
		T[] result = Each(merge.Length, i => merge[i]);
		int next = 0;
		for (int i = 0; i < count; i++)
		{
			if (picked[i]) result[next++] = value[i];
		}
		return result;
	}

	/// <summary>The elements from the low end on, spread to the places a mask picks; the other places keep what <paramref name="merge"/> has.</summary>
	private static T[] Expand<T>(T[] merge, bool[] picked, T[] value, int count)
	{
		T[] result = Each(merge.Length, i => merge[i]);
		int next = 0;
		for (int i = 0; i < count; i++)
		{
			if (picked[i]) result[i] = value[next++];
		}
		return result;
	}

	private static void TestCompress()
	{
		Console.WriteLine("---- compress and expand ----");

		// An element of a mask counts by its top bit. The first eight say so: 80 and FF pick, 7F, 01 and 40 do not.
		byte[] byteMask = Each(64, i => i < 8 ? new byte[] { 0x80, 0x7F, 0xFF, 0x01, 0x00, 0xC0, 0x40, 0x81 }[i] : (byte)(i * 73 + 41));
		short[] shortMask = Each(32, i => i < 8 ? new short[] { short.MinValue, short.MaxValue, -1, 1, 0, 0x0080, 0x4000, -32767 }[i] : (short)(i * 7919 + 12345));
		bool[] bytesPicked = Each(64, i => (byteMask[i] & 0x80) != 0);
		bool[] shortsPicked = Each(32, i => shortMask[i] < 0);
		sbyte[] signedBytes = Each(64, i => (sbyte)wc[i]), signedByteMask = Each(64, i => (sbyte)byteMask[i]), signedMerge = Each(64, i => (sbyte)(-100 - i));
		ushort[] unsignedShorts = Each(32, i => (ushort)wt[i]), unsignedShortMask = Each(32, i => (ushort)shortMask[i]), unsignedMerge = Each(32, i => (ushort)(60000 + i));
		byte[] byteMerge = Each(64, i => (byte)(200 - i));
		short[] shortMerge = Each(32, i => (short)(-20000 - i));
		byte[] compressedbyte512 = Expect("bytes compressed, 512 bits", Compress(Each(64, i => byteMerge[i]), bytesPicked, wb, 64));
		byte[] expandedbyte512 = Expect("bytes expanded, 512 bits", Expand(Each(64, i => byteMerge[i]), bytesPicked, wb, 64));
		byte[] compressedbyte256 = Expect("bytes compressed, 256 bits", Compress(Each(32, i => byteMerge[i]), bytesPicked, wb, 32));
		byte[] expandedbyte256 = Expect("bytes expanded, 256 bits", Expand(Each(32, i => byteMerge[i]), bytesPicked, wb, 32));
		byte[] compressedbyte128 = Expect("bytes compressed, 128 bits", Compress(Each(16, i => byteMerge[i]), bytesPicked, wb, 16));
		byte[] expandedbyte128 = Expect("bytes expanded, 128 bits", Expand(Each(16, i => byteMerge[i]), bytesPicked, wb, 16));
		sbyte[] compressedsbyte512 = Expect("signed bytes compressed, 512 bits", Compress(Each(64, i => signedMerge[i]), bytesPicked, signedBytes, 64));
		sbyte[] expandedsbyte512 = Expect("signed bytes expanded, 512 bits", Expand(Each(64, i => signedMerge[i]), bytesPicked, signedBytes, 64));
		sbyte[] compressedsbyte256 = Expect("signed bytes compressed, 256 bits", Compress(Each(32, i => signedMerge[i]), bytesPicked, signedBytes, 32));
		sbyte[] expandedsbyte256 = Expect("signed bytes expanded, 256 bits", Expand(Each(32, i => signedMerge[i]), bytesPicked, signedBytes, 32));
		sbyte[] compressedsbyte128 = Expect("signed bytes compressed, 128 bits", Compress(Each(16, i => signedMerge[i]), bytesPicked, signedBytes, 16));
		sbyte[] expandedsbyte128 = Expect("signed bytes expanded, 128 bits", Expand(Each(16, i => signedMerge[i]), bytesPicked, signedBytes, 16));
		short[] compressedshort512 = Expect("16 bit compressed, 512 bits", Compress(Each(32, i => shortMerge[i]), shortsPicked, ws, 32));
		short[] expandedshort512 = Expect("16 bit expanded, 512 bits", Expand(Each(32, i => shortMerge[i]), shortsPicked, ws, 32));
		short[] compressedshort256 = Expect("16 bit compressed, 256 bits", Compress(Each(16, i => shortMerge[i]), shortsPicked, ws, 16));
		short[] expandedshort256 = Expect("16 bit expanded, 256 bits", Expand(Each(16, i => shortMerge[i]), shortsPicked, ws, 16));
		short[] compressedshort128 = Expect("16 bit compressed, 128 bits", Compress(Each(8, i => shortMerge[i]), shortsPicked, ws, 8));
		short[] expandedshort128 = Expect("16 bit expanded, 128 bits", Expand(Each(8, i => shortMerge[i]), shortsPicked, ws, 8));
		ushort[] compressedushort512 = Expect("unsigned 16 bit compressed, 512 bits", Compress(Each(32, i => unsignedMerge[i]), shortsPicked, unsignedShorts, 32));
		ushort[] expandedushort512 = Expect("unsigned 16 bit expanded, 512 bits", Expand(Each(32, i => unsignedMerge[i]), shortsPicked, unsignedShorts, 32));
		ushort[] compressedushort256 = Expect("unsigned 16 bit compressed, 256 bits", Compress(Each(16, i => unsignedMerge[i]), shortsPicked, unsignedShorts, 16));
		ushort[] expandedushort256 = Expect("unsigned 16 bit expanded, 256 bits", Expand(Each(16, i => unsignedMerge[i]), shortsPicked, unsignedShorts, 16));
		ushort[] compressedushort128 = Expect("unsigned 16 bit compressed, 128 bits", Compress(Each(8, i => unsignedMerge[i]), shortsPicked, unsignedShorts, 8));
		ushort[] expandedushort128 = Expect("unsigned 16 bit expanded, 128 bits", Expand(Each(8, i => unsignedMerge[i]), shortsPicked, unsignedShorts, 8));

		if (Avx512Vbmi2.IsSupported)
		{
			{
				Vector512<byte> merge = Vector512.Create(byteMerge), mask = Vector512.Create(byteMask), value = Vector512.Create(wb);
				Check("Avx512Vbmi2.Compress, bytes, 512", compressedbyte512, Avx512Vbmi2.Compress(merge, mask, value));
				Check("Avx512Vbmi2.Expand, bytes, 512", expandedbyte512, Avx512Vbmi2.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				byte[] memory = Each(64, i => byteMerge[i]);
				fixed (byte* address = wb) Check("Avx512Vbmi2.ExpandLoad, bytes, 512", expandedbyte512, Avx512Vbmi2.ExpandLoad(address, mask, merge));
				fixed (byte* address = memory) Avx512Vbmi2.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.CompressStore, bytes, 512", Each(64, i => i < 64 ? compressedbyte512[i] : byteMerge[i]), memory);
			}
			{
				Vector512<sbyte> merge = Vector512.Create(signedMerge), mask = Vector512.Create(signedByteMask), value = Vector512.Create(signedBytes);
				Check("Avx512Vbmi2.Compress, signed bytes, 512", compressedsbyte512, Avx512Vbmi2.Compress(merge, mask, value));
				Check("Avx512Vbmi2.Expand, signed bytes, 512", expandedsbyte512, Avx512Vbmi2.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				sbyte[] memory = Each(64, i => signedMerge[i]);
				fixed (sbyte* address = signedBytes) Check("Avx512Vbmi2.ExpandLoad, signed bytes, 512", expandedsbyte512, Avx512Vbmi2.ExpandLoad(address, mask, merge));
				fixed (sbyte* address = memory) Avx512Vbmi2.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.CompressStore, signed bytes, 512", Each(64, i => i < 64 ? compressedsbyte512[i] : signedMerge[i]), memory);
			}
			{
				Vector512<short> merge = Vector512.Create(shortMerge), mask = Vector512.Create(shortMask), value = Vector512.Create(ws);
				Check("Avx512Vbmi2.Compress, 16 bit, 512", compressedshort512, Avx512Vbmi2.Compress(merge, mask, value));
				Check("Avx512Vbmi2.Expand, 16 bit, 512", expandedshort512, Avx512Vbmi2.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				short[] memory = Each(32, i => shortMerge[i]);
				fixed (short* address = ws) Check("Avx512Vbmi2.ExpandLoad, 16 bit, 512", expandedshort512, Avx512Vbmi2.ExpandLoad(address, mask, merge));
				fixed (short* address = memory) Avx512Vbmi2.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.CompressStore, 16 bit, 512", Each(32, i => i < 32 ? compressedshort512[i] : shortMerge[i]), memory);
			}
			{
				Vector512<ushort> merge = Vector512.Create(unsignedMerge), mask = Vector512.Create(unsignedShortMask), value = Vector512.Create(unsignedShorts);
				Check("Avx512Vbmi2.Compress, unsigned 16 bit, 512", compressedushort512, Avx512Vbmi2.Compress(merge, mask, value));
				Check("Avx512Vbmi2.Expand, unsigned 16 bit, 512", expandedushort512, Avx512Vbmi2.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				ushort[] memory = Each(32, i => unsignedMerge[i]);
				fixed (ushort* address = unsignedShorts) Check("Avx512Vbmi2.ExpandLoad, unsigned 16 bit, 512", expandedushort512, Avx512Vbmi2.ExpandLoad(address, mask, merge));
				fixed (ushort* address = memory) Avx512Vbmi2.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.CompressStore, unsigned 16 bit, 512", Each(32, i => i < 32 ? compressedushort512[i] : unsignedMerge[i]), memory);
			}
		}

		if (Avx512Vbmi2.VL.IsSupported)
		{
			{
				Vector256<byte> merge = Vector256.Create(byteMerge), mask = Vector256.Create(byteMask), value = Vector256.Create(wb);
				Check("Avx512Vbmi2.VL.Compress, bytes, 256", compressedbyte256, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, bytes, 256", expandedbyte256, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				byte[] memory = Each(64, i => byteMerge[i]);
				fixed (byte* address = wb) Check("Avx512Vbmi2.VL.ExpandLoad, bytes, 256", expandedbyte256, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (byte* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, bytes, 256", Each(64, i => i < 32 ? compressedbyte256[i] : byteMerge[i]), memory);
			}
			{
				Vector256<sbyte> merge = Vector256.Create(signedMerge), mask = Vector256.Create(signedByteMask), value = Vector256.Create(signedBytes);
				Check("Avx512Vbmi2.VL.Compress, signed bytes, 256", compressedsbyte256, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, signed bytes, 256", expandedsbyte256, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				sbyte[] memory = Each(64, i => signedMerge[i]);
				fixed (sbyte* address = signedBytes) Check("Avx512Vbmi2.VL.ExpandLoad, signed bytes, 256", expandedsbyte256, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (sbyte* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, signed bytes, 256", Each(64, i => i < 32 ? compressedsbyte256[i] : signedMerge[i]), memory);
			}
			{
				Vector256<short> merge = Vector256.Create(shortMerge), mask = Vector256.Create(shortMask), value = Vector256.Create(ws);
				Check("Avx512Vbmi2.VL.Compress, 16 bit, 256", compressedshort256, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, 16 bit, 256", expandedshort256, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				short[] memory = Each(32, i => shortMerge[i]);
				fixed (short* address = ws) Check("Avx512Vbmi2.VL.ExpandLoad, 16 bit, 256", expandedshort256, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (short* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, 16 bit, 256", Each(32, i => i < 16 ? compressedshort256[i] : shortMerge[i]), memory);
			}
			{
				Vector256<ushort> merge = Vector256.Create(unsignedMerge), mask = Vector256.Create(unsignedShortMask), value = Vector256.Create(unsignedShorts);
				Check("Avx512Vbmi2.VL.Compress, unsigned 16 bit, 256", compressedushort256, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, unsigned 16 bit, 256", expandedushort256, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				ushort[] memory = Each(32, i => unsignedMerge[i]);
				fixed (ushort* address = unsignedShorts) Check("Avx512Vbmi2.VL.ExpandLoad, unsigned 16 bit, 256", expandedushort256, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (ushort* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, unsigned 16 bit, 256", Each(32, i => i < 16 ? compressedushort256[i] : unsignedMerge[i]), memory);
			}
		}

		if (Avx512Vbmi2.VL.IsSupported)
		{
			{
				Vector128<byte> merge = Vector128.Create(byteMerge), mask = Vector128.Create(byteMask), value = Vector128.Create(wb);
				Check("Avx512Vbmi2.VL.Compress, bytes, 128", compressedbyte128, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, bytes, 128", expandedbyte128, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				byte[] memory = Each(64, i => byteMerge[i]);
				fixed (byte* address = wb) Check("Avx512Vbmi2.VL.ExpandLoad, bytes, 128", expandedbyte128, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (byte* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, bytes, 128", Each(64, i => i < 16 ? compressedbyte128[i] : byteMerge[i]), memory);
			}
			{
				Vector128<sbyte> merge = Vector128.Create(signedMerge), mask = Vector128.Create(signedByteMask), value = Vector128.Create(signedBytes);
				Check("Avx512Vbmi2.VL.Compress, signed bytes, 128", compressedsbyte128, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, signed bytes, 128", expandedsbyte128, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				sbyte[] memory = Each(64, i => signedMerge[i]);
				fixed (sbyte* address = signedBytes) Check("Avx512Vbmi2.VL.ExpandLoad, signed bytes, 128", expandedsbyte128, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (sbyte* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, signed bytes, 128", Each(64, i => i < 16 ? compressedsbyte128[i] : signedMerge[i]), memory);
			}
			{
				Vector128<short> merge = Vector128.Create(shortMerge), mask = Vector128.Create(shortMask), value = Vector128.Create(ws);
				Check("Avx512Vbmi2.VL.Compress, 16 bit, 128", compressedshort128, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, 16 bit, 128", expandedshort128, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				short[] memory = Each(32, i => shortMerge[i]);
				fixed (short* address = ws) Check("Avx512Vbmi2.VL.ExpandLoad, 16 bit, 128", expandedshort128, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (short* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, 16 bit, 128", Each(32, i => i < 8 ? compressedshort128[i] : shortMerge[i]), memory);
			}
			{
				Vector128<ushort> merge = Vector128.Create(unsignedMerge), mask = Vector128.Create(unsignedShortMask), value = Vector128.Create(unsignedShorts);
				Check("Avx512Vbmi2.VL.Compress, unsigned 16 bit, 128", compressedushort128, Avx512Vbmi2.VL.Compress(merge, mask, value));
				Check("Avx512Vbmi2.VL.Expand, unsigned 16 bit, 128", expandedushort128, Avx512Vbmi2.VL.Expand(merge, mask, value));

				// a load reads only as many elements as the mask picks, and a store writes only as many
				ushort[] memory = Each(32, i => unsignedMerge[i]);
				fixed (ushort* address = unsignedShorts) Check("Avx512Vbmi2.VL.ExpandLoad, unsigned 16 bit, 128", expandedushort128, Avx512Vbmi2.VL.ExpandLoad(address, mask, merge));
				fixed (ushort* address = memory) Avx512Vbmi2.VL.CompressStore(address, mask, value);
				CheckArray("Avx512Vbmi2.VL.CompressStore, unsigned 16 bit, 128", Each(32, i => i < 8 ? compressedushort128[i] : unsignedMerge[i]), memory);
			}
		}
	}

	// ---- AVX-512 VNNI: the sums of products of AVX-VNNI on 512 bits ----

	private static void TestWideProductSums()
	{
		Console.WriteLine("---- sums of products, 512 bits ----");
		sbyte[] signed = Each(64, i => (sbyte)wc[i]);
		int[] ends = Each(16, i => i % 2 == 0 ? int.MaxValue - 1000 : int.MinValue + 1000);
		long Bytes(int i) => (long)wb[4 * i] * signed[4 * i] + wb[4 * i + 1] * signed[4 * i + 1] + wb[4 * i + 2] * signed[4 * i + 2] + wb[4 * i + 3] * signed[4 * i + 3];
		long Shorts(int i) => (long)ws[2 * i] * wt[2 * i] + (long)ws[2 * i + 1] * wt[2 * i + 1];

		int[] bytes = Expect("bytes", Each(16, i => (int)(wi[i] + Bytes(i))));
		int[] bytesAtEnds = Expect("bytes, at the ends", Each(16, i => (int)(ends[i] + Bytes(i))));
		int[] bytesStopped = Expect("bytes, stopped at the ends", Each(16, i => Saturate(ends[i] + Bytes(i))));
		int[] shorts = Expect("16 bit numbers", Each(16, i => (int)(wi[i] + Shorts(i))));
		int[] shortsAtEnds = Expect("16 bit numbers, at the ends", Each(16, i => (int)(ends[i] + Shorts(i))));
		int[] shortsStopped = Expect("16 bit numbers, stopped at the ends", Each(16, i => Saturate(ends[i] + Shorts(i))));

		if (AvxVnni.V512.IsSupported)
		{
			Vector512<int> addend = Vector512.Create(wi), atEnds = Vector512.Create(ends);
			Vector512<byte> left = Vector512.Create(wb);
			Vector512<sbyte> right = Vector512.Create(signed);
			Vector512<short> leftShorts = Vector512.Create(ws), rightShorts = Vector512.Create(wt);
			Check("AvxVnni.V512.MultiplyWideningAndAdd, bytes", bytes, AvxVnni.V512.MultiplyWideningAndAdd(addend, left, right));
			Check("AvxVnni.V512.MultiplyWideningAndAdd, bytes, at the ends", bytesAtEnds, AvxVnni.V512.MultiplyWideningAndAdd(atEnds, left, right));
			Check("AvxVnni.V512.MultiplyWideningAndAddSaturate, bytes", bytesStopped, AvxVnni.V512.MultiplyWideningAndAddSaturate(atEnds, left, right));
			Check("AvxVnni.V512.MultiplyWideningAndAdd, 16 bit", shorts, AvxVnni.V512.MultiplyWideningAndAdd(addend, leftShorts, rightShorts));
			Check("AvxVnni.V512.MultiplyWideningAndAdd, 16 bit, at the ends", shortsAtEnds, AvxVnni.V512.MultiplyWideningAndAdd(atEnds, leftShorts, rightShorts));
			Check("AvxVnni.V512.MultiplyWideningAndAddSaturate, 16 bit", shortsStopped, AvxVnni.V512.MultiplyWideningAndAddSaturate(atEnds, leftShorts, rightShorts));
		}
	}

	// ---- AVX-VNNI-INT8 and AVX-VNNI-INT16: the sums of products of AVX-VNNI for the signs it does not have ----

	private static uint SaturateUnsigned(long value) => value > uint.MaxValue ? uint.MaxValue : (uint)value;

	private static void TestOtherProductSums()
	{
		Console.WriteLine("---- sums of products, other signs ----");
		sbyte[] signedA = Each(32, i => (sbyte)ba[i]), signedB = Each(32, i => (sbyte)bb[i]);
		ushort[] unsignedA = Each(16, i => (ushort)sa[i]), unsignedB = Each(16, i => (ushort)sb[i]);
		int[] ends = Each(8, i => i % 2 == 0 ? int.MaxValue - 1000 : int.MinValue + 1000);
		uint[] addends = Each(8, i => (uint)ia[i]);
		uint[] high = Each(8, i => i % 2 == 0 ? uint.MaxValue - 1000 : 1000u);
		long SS(int i) => (long)signedA[4 * i] * signedB[4 * i] + (long)signedA[4 * i + 1] * signedB[4 * i + 1] + (long)signedA[4 * i + 2] * signedB[4 * i + 2] + (long)signedA[4 * i + 3] * signedB[4 * i + 3];
		long SU(int i) => (long)signedA[4 * i] * bb[4 * i] + (long)signedA[4 * i + 1] * bb[4 * i + 1] + (long)signedA[4 * i + 2] * bb[4 * i + 2] + (long)signedA[4 * i + 3] * bb[4 * i + 3];
		long UU(int i) => (long)ba[4 * i] * bb[4 * i] + (long)ba[4 * i + 1] * bb[4 * i + 1] + (long)ba[4 * i + 2] * bb[4 * i + 2] + (long)ba[4 * i + 3] * bb[4 * i + 3];
		long WSU(int i) => (long)sa[2 * i] * unsignedB[2 * i] + (long)sa[2 * i + 1] * unsignedB[2 * i + 1];
		long WUS(int i) => (long)unsignedA[2 * i] * sb[2 * i] + (long)unsignedA[2 * i + 1] * sb[2 * i + 1];
		long WUU(int i) => (long)unsignedA[2 * i] * unsignedB[2 * i] + (long)unsignedA[2 * i + 1] * unsignedB[2 * i + 1];

		int[] ss = Expect("signed bytes times signed bytes", Each(8, i => (int)(ia[i] + SS(i))));
		int[] ssAtEnds = Expect("signed bytes times signed bytes, at the ends", Each(8, i => (int)(ends[i] + SS(i))));
		int[] ssStopped = Expect("signed bytes times signed bytes, stopped at the ends", Each(8, i => Saturate(ends[i] + SS(i))));
		int[] su = Expect("signed bytes times unsigned bytes", Each(8, i => (int)(ia[i] + SU(i))));
		int[] suAtEnds = Expect("signed bytes times unsigned bytes, at the ends", Each(8, i => (int)(ends[i] + SU(i))));
		int[] suStopped = Expect("signed bytes times unsigned bytes, stopped at the ends", Each(8, i => Saturate(ends[i] + SU(i))));
		uint[] uu = Expect("unsigned bytes times unsigned bytes", Each(8, i => (uint)(addends[i] + UU(i))));
		uint[] uuAtEnds = Expect("unsigned bytes times unsigned bytes, at the end", Each(8, i => (uint)(high[i] + UU(i))));
		uint[] uuStopped = Expect("unsigned bytes times unsigned bytes, stopped at the end", Each(8, i => SaturateUnsigned(high[i] + UU(i))));
		int[] wsu = Expect("signed times unsigned 16 bit numbers", Each(8, i => (int)(ia[i] + WSU(i))));
		int[] wsuAtEnds = Expect("signed times unsigned 16 bit numbers, at the ends", Each(8, i => (int)(ends[i] + WSU(i))));
		int[] wsuStopped = Expect("signed times unsigned 16 bit numbers, stopped at the ends", Each(8, i => Saturate(ends[i] + WSU(i))));
		int[] wus = Expect("unsigned times signed 16 bit numbers", Each(8, i => (int)(ia[i] + WUS(i))));
		int[] wusAtEnds = Expect("unsigned times signed 16 bit numbers, at the ends", Each(8, i => (int)(ends[i] + WUS(i))));
		int[] wusStopped = Expect("unsigned times signed 16 bit numbers, stopped at the ends", Each(8, i => Saturate(ends[i] + WUS(i))));
		uint[] wuu = Expect("unsigned times unsigned 16 bit numbers", Each(8, i => (uint)(addends[i] + WUU(i))));
		uint[] wuuAtEnds = Expect("unsigned times unsigned 16 bit numbers, at the end", Each(8, i => (uint)(high[i] + WUU(i))));
		uint[] wuuStopped = Expect("unsigned times unsigned 16 bit numbers, stopped at the end", Each(8, i => SaturateUnsigned(high[i] + WUU(i))));

		if (AvxVnniInt8.IsSupported)
		{
			Vector256<int> addend = Vector256.Create(ia), atEnds = Vector256.Create(ends);
			Vector256<uint> unsignedAddend = Vector256.Create(addends), atHigh = Vector256.Create(high);
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times signed bytes", ss, AvxVnniInt8.MultiplyWideningAndAdd(addend, Vector256.Create(signedA), Vector256.Create(signedB)));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times signed bytes, at the ends", ssAtEnds, AvxVnniInt8.MultiplyWideningAndAdd(atEnds, Vector256.Create(signedA), Vector256.Create(signedB)));
			Check("AvxVnniInt8.MultiplyWideningAndAddSaturate, signed bytes times signed bytes", ssStopped, AvxVnniInt8.MultiplyWideningAndAddSaturate(atEnds, Vector256.Create(signedA), Vector256.Create(signedB)));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times unsigned bytes", su, AvxVnniInt8.MultiplyWideningAndAdd(addend, Vector256.Create(signedA), Vector256.Create(bb)));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times unsigned bytes, at the ends", suAtEnds, AvxVnniInt8.MultiplyWideningAndAdd(atEnds, Vector256.Create(signedA), Vector256.Create(bb)));
			Check("AvxVnniInt8.MultiplyWideningAndAddSaturate, signed bytes times unsigned bytes", suStopped, AvxVnniInt8.MultiplyWideningAndAddSaturate(atEnds, Vector256.Create(signedA), Vector256.Create(bb)));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, unsigned bytes times unsigned bytes", uu, AvxVnniInt8.MultiplyWideningAndAdd(unsignedAddend, Vector256.Create(ba), Vector256.Create(bb)));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, unsigned bytes times unsigned bytes, at the ends", uuAtEnds, AvxVnniInt8.MultiplyWideningAndAdd(atHigh, Vector256.Create(ba), Vector256.Create(bb)));
			Check("AvxVnniInt8.MultiplyWideningAndAddSaturate, unsigned bytes times unsigned bytes", uuStopped, AvxVnniInt8.MultiplyWideningAndAddSaturate(atHigh, Vector256.Create(ba), Vector256.Create(bb)));

			// the 128 bit forms: the lower half of each
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times signed bytes, 128", Each(4, i => ss[i]), AvxVnniInt8.MultiplyWideningAndAdd(addend.GetLower(), Vector256.Create(signedA).GetLower(), Vector256.Create(signedB).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times signed bytes, at the ends, 128", Each(4, i => ssAtEnds[i]), AvxVnniInt8.MultiplyWideningAndAdd(atEnds.GetLower(), Vector256.Create(signedA).GetLower(), Vector256.Create(signedB).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAddSaturate, signed bytes times signed bytes, 128", Each(4, i => ssStopped[i]), AvxVnniInt8.MultiplyWideningAndAddSaturate(atEnds.GetLower(), Vector256.Create(signedA).GetLower(), Vector256.Create(signedB).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times unsigned bytes, 128", Each(4, i => su[i]), AvxVnniInt8.MultiplyWideningAndAdd(addend.GetLower(), Vector256.Create(signedA).GetLower(), Vector256.Create(bb).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, signed bytes times unsigned bytes, at the ends, 128", Each(4, i => suAtEnds[i]), AvxVnniInt8.MultiplyWideningAndAdd(atEnds.GetLower(), Vector256.Create(signedA).GetLower(), Vector256.Create(bb).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAddSaturate, signed bytes times unsigned bytes, 128", Each(4, i => suStopped[i]), AvxVnniInt8.MultiplyWideningAndAddSaturate(atEnds.GetLower(), Vector256.Create(signedA).GetLower(), Vector256.Create(bb).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, unsigned bytes times unsigned bytes, 128", Each(4, i => uu[i]), AvxVnniInt8.MultiplyWideningAndAdd(unsignedAddend.GetLower(), Vector256.Create(ba).GetLower(), Vector256.Create(bb).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAdd, unsigned bytes times unsigned bytes, at the ends, 128", Each(4, i => uuAtEnds[i]), AvxVnniInt8.MultiplyWideningAndAdd(atHigh.GetLower(), Vector256.Create(ba).GetLower(), Vector256.Create(bb).GetLower()));
			Check("AvxVnniInt8.MultiplyWideningAndAddSaturate, unsigned bytes times unsigned bytes, 128", Each(4, i => uuStopped[i]), AvxVnniInt8.MultiplyWideningAndAddSaturate(atHigh.GetLower(), Vector256.Create(ba).GetLower(), Vector256.Create(bb).GetLower()));
		}

		if (AvxVnniInt16.IsSupported)
		{
			Vector256<int> addend = Vector256.Create(ia), atEnds = Vector256.Create(ends);
			Vector256<uint> unsignedAddend = Vector256.Create(addends), atHigh = Vector256.Create(high);
			Check("AvxVnniInt16.MultiplyWideningAndAdd, signed times unsigned 16 bit numbers", wsu, AvxVnniInt16.MultiplyWideningAndAdd(addend, Vector256.Create(sa), Vector256.Create(unsignedB)));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, signed times unsigned 16 bit numbers, at the ends", wsuAtEnds, AvxVnniInt16.MultiplyWideningAndAdd(atEnds, Vector256.Create(sa), Vector256.Create(unsignedB)));
			Check("AvxVnniInt16.MultiplyWideningAndAddSaturate, signed times unsigned 16 bit numbers", wsuStopped, AvxVnniInt16.MultiplyWideningAndAddSaturate(atEnds, Vector256.Create(sa), Vector256.Create(unsignedB)));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times signed 16 bit numbers", wus, AvxVnniInt16.MultiplyWideningAndAdd(addend, Vector256.Create(unsignedA), Vector256.Create(sb)));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times signed 16 bit numbers, at the ends", wusAtEnds, AvxVnniInt16.MultiplyWideningAndAdd(atEnds, Vector256.Create(unsignedA), Vector256.Create(sb)));
			Check("AvxVnniInt16.MultiplyWideningAndAddSaturate, unsigned times signed 16 bit numbers", wusStopped, AvxVnniInt16.MultiplyWideningAndAddSaturate(atEnds, Vector256.Create(unsignedA), Vector256.Create(sb)));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times unsigned 16 bit numbers", wuu, AvxVnniInt16.MultiplyWideningAndAdd(unsignedAddend, Vector256.Create(unsignedA), Vector256.Create(unsignedB)));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times unsigned 16 bit numbers, at the ends", wuuAtEnds, AvxVnniInt16.MultiplyWideningAndAdd(atHigh, Vector256.Create(unsignedA), Vector256.Create(unsignedB)));
			Check("AvxVnniInt16.MultiplyWideningAndAddSaturate, unsigned times unsigned 16 bit numbers", wuuStopped, AvxVnniInt16.MultiplyWideningAndAddSaturate(atHigh, Vector256.Create(unsignedA), Vector256.Create(unsignedB)));

			// the 128 bit forms: the lower half of each
			Check("AvxVnniInt16.MultiplyWideningAndAdd, signed times unsigned 16 bit numbers, 128", Each(4, i => wsu[i]), AvxVnniInt16.MultiplyWideningAndAdd(addend.GetLower(), Vector256.Create(sa).GetLower(), Vector256.Create(unsignedB).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, signed times unsigned 16 bit numbers, at the ends, 128", Each(4, i => wsuAtEnds[i]), AvxVnniInt16.MultiplyWideningAndAdd(atEnds.GetLower(), Vector256.Create(sa).GetLower(), Vector256.Create(unsignedB).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAddSaturate, signed times unsigned 16 bit numbers, 128", Each(4, i => wsuStopped[i]), AvxVnniInt16.MultiplyWideningAndAddSaturate(atEnds.GetLower(), Vector256.Create(sa).GetLower(), Vector256.Create(unsignedB).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times signed 16 bit numbers, 128", Each(4, i => wus[i]), AvxVnniInt16.MultiplyWideningAndAdd(addend.GetLower(), Vector256.Create(unsignedA).GetLower(), Vector256.Create(sb).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times signed 16 bit numbers, at the ends, 128", Each(4, i => wusAtEnds[i]), AvxVnniInt16.MultiplyWideningAndAdd(atEnds.GetLower(), Vector256.Create(unsignedA).GetLower(), Vector256.Create(sb).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAddSaturate, unsigned times signed 16 bit numbers, 128", Each(4, i => wusStopped[i]), AvxVnniInt16.MultiplyWideningAndAddSaturate(atEnds.GetLower(), Vector256.Create(unsignedA).GetLower(), Vector256.Create(sb).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times unsigned 16 bit numbers, 128", Each(4, i => wuu[i]), AvxVnniInt16.MultiplyWideningAndAdd(unsignedAddend.GetLower(), Vector256.Create(unsignedA).GetLower(), Vector256.Create(unsignedB).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAdd, unsigned times unsigned 16 bit numbers, at the ends, 128", Each(4, i => wuuAtEnds[i]), AvxVnniInt16.MultiplyWideningAndAdd(atHigh.GetLower(), Vector256.Create(unsignedA).GetLower(), Vector256.Create(unsignedB).GetLower()));
			Check("AvxVnniInt16.MultiplyWideningAndAddSaturate, unsigned times unsigned 16 bit numbers, 128", Each(4, i => wuuStopped[i]), AvxVnniInt16.MultiplyWideningAndAddSaturate(atHigh.GetLower(), Vector256.Create(unsignedA).GetLower(), Vector256.Create(unsignedB).GetLower()));
		}
	}

	// ---- SERIALIZE: an instruction with no result; the numbers around it are what they are without it ----

	private static void TestSerialize()
	{
		Console.WriteLine("---- serialize ----");
		long before = 0, after = 0;
		for (int i = 0; i < ia.Length; i++) before += ia[i];
		if (X86Serialize.IsSupported) X86Serialize.Serialize();
		for (int i = 0; i < ib.Length; i++) after += ib[i];
		Expect("a sum before the instruction and one after it", before * 1000003 + after);
	}

	private static void TestNewerExtensions()
	{
		TestGaloisField();
		TestWidePolynomials();
		TestCompress();
		TestWideProductSums();
		TestOtherProductSums();
		TestSerialize();
	}
}
