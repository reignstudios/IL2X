using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Extensions.Arm;

// I8mm, Bf16, Fcma, Frintts, Jscvt, Lut and Faminmax: each instruction as plain code, compared with its intrinsic
// where the build has the extension.
internal static partial class Program
{
	// ---- I8mm: sums of products of bytes ----

	private static int Dot(byte[] unsigned, int unsignedAt, sbyte[] signed, int signedAt, int count)
	{
		int sum = 0;
		for (int k = 0; k < count; k++) sum += unsigned[unsignedAt + k] * signed[signedAt + k];
		return sum;
	}

	private static void TestI8mm()
	{
		Console.WriteLine("---- products of bytes of mixed signs ----");
		byte[] ub = Each(16, i => i == 3 ? (byte)255 : i == 9 ? (byte)0 : (byte)Next());
		sbyte[] sb = Each(16, i => i == 3 ? (sbyte)-128 : i == 10 ? (sbyte)127 : (sbyte)Next());
		byte[] ub2 = Each(16, i => i == 5 ? (byte)255 : (byte)Next());
		sbyte[] sb2 = Each(16, i => i == 5 ? (sbyte)-128 : (sbyte)Next());
		int[] sum = { 1, -2, int.MaxValue, int.MinValue };
		uint[] usum = { 1, 4294967295, 2147483648, 77 };

		int[] dot = Expect("unsigned times signed, four each", Each(4, i => sum[i] + Dot(ub, 4 * i, sb, 4 * i, 4)));
		int[][] dotBySigned = Each(4, at => Expect("unsigned times the signed four at " + at.ToString(), Each(4, i => sum[i] + Dot(ub, 4 * i, sb, 4 * at, 4))));
		int[][] dotByUnsigned = Each(4, at => Expect("signed times the unsigned four at " + at.ToString(), Each(4, i => sum[i] + Dot(ub, 4 * at, sb, 4 * i, 4))));
		int[] signedMatrix = Expect("matrix of signed bytes", Each(4, e =>
		{
			int cell = sum[e];
			for (int k = 0; k < 8; k++) cell += sb[8 * (e / 2) + k] * sb2[8 * (e % 2) + k];
			return cell;
		}));
		uint[] unsignedMatrix = Expect("matrix of unsigned bytes", Each(4, e =>
		{
			uint cell = usum[e];
			for (int k = 0; k < 8; k++) cell += (uint)(ub[8 * (e / 2) + k] * ub2[8 * (e % 2) + k]);
			return cell;
		}));
		int[] mixedMatrix = Expect("matrix of unsigned times signed bytes", Each(4, e => sum[e] + Dot(ub, 8 * (e / 2), sb, 8 * (e % 2), 8)));

		if (I8mm.IsSupported)
		{
			Vector128<int> r = Vector128.Create(sum);
			Vector128<byte> u = Vector128.Create(ub);
			Vector128<sbyte> s = Vector128.Create(sb);
			Vector64<int> r64 = Vector64.Create(sum);
			Vector64<byte> u64 = Vector64.Create(ub);
			Vector64<sbyte> s64 = Vector64.Create(sb);

			Check("I8mm.DotProduct", dot, I8mm.DotProduct(r, u, s));
			Check("I8mm.DotProduct 64", Part(dot, 0, 2), I8mm.DotProduct(r64, u64, s64));

			Check("I8mm.DotProductBySelectedQuadruplet 0", dotBySigned[0], I8mm.DotProductBySelectedQuadruplet(r, u, s, 0));
			Check("I8mm.DotProductBySelectedQuadruplet 1", dotBySigned[1], I8mm.DotProductBySelectedQuadruplet(r, u, s, 1));
			Check("I8mm.DotProductBySelectedQuadruplet 2", dotBySigned[2], I8mm.DotProductBySelectedQuadruplet(r, u, s, 2));
			Check("I8mm.DotProductBySelectedQuadruplet 3", dotBySigned[3], I8mm.DotProductBySelectedQuadruplet(r, u, s, 3));
			Check("I8mm.DotProductBySelectedQuadruplet 128 by 64, 0", dotBySigned[0], I8mm.DotProductBySelectedQuadruplet(r, u, s64, 0));
			Check("I8mm.DotProductBySelectedQuadruplet 128 by 64, 1", dotBySigned[1], I8mm.DotProductBySelectedQuadruplet(r, u, s64, 1));
			Check("I8mm.DotProductBySelectedQuadruplet 64 by 128, 0", Part(dotBySigned[0], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, u64, s, 0));
			Check("I8mm.DotProductBySelectedQuadruplet 64 by 128, 3", Part(dotBySigned[3], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, u64, s, 3));
			Check("I8mm.DotProductBySelectedQuadruplet 64 by 64, 0", Part(dotBySigned[0], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, u64, s64, 0));
			Check("I8mm.DotProductBySelectedQuadruplet 64 by 64, 1", Part(dotBySigned[1], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, u64, s64, 1));

			Check("I8mm.DotProductBySelectedQuadruplet signed 0", dotByUnsigned[0], I8mm.DotProductBySelectedQuadruplet(r, s, u, 0));
			Check("I8mm.DotProductBySelectedQuadruplet signed 1", dotByUnsigned[1], I8mm.DotProductBySelectedQuadruplet(r, s, u, 1));
			Check("I8mm.DotProductBySelectedQuadruplet signed 2", dotByUnsigned[2], I8mm.DotProductBySelectedQuadruplet(r, s, u, 2));
			Check("I8mm.DotProductBySelectedQuadruplet signed 3", dotByUnsigned[3], I8mm.DotProductBySelectedQuadruplet(r, s, u, 3));
			Check("I8mm.DotProductBySelectedQuadruplet signed 128 by 64, 0", dotByUnsigned[0], I8mm.DotProductBySelectedQuadruplet(r, s, u64, 0));
			Check("I8mm.DotProductBySelectedQuadruplet signed 128 by 64, 1", dotByUnsigned[1], I8mm.DotProductBySelectedQuadruplet(r, s, u64, 1));
			Check("I8mm.DotProductBySelectedQuadruplet signed 64 by 128, 0", Part(dotByUnsigned[0], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, s64, u, 0));
			Check("I8mm.DotProductBySelectedQuadruplet signed 64 by 128, 3", Part(dotByUnsigned[3], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, s64, u, 3));
			Check("I8mm.DotProductBySelectedQuadruplet signed 64 by 64, 0", Part(dotByUnsigned[0], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, s64, u64, 0));
			Check("I8mm.DotProductBySelectedQuadruplet signed 64 by 64, 1", Part(dotByUnsigned[1], 0, 2), I8mm.DotProductBySelectedQuadruplet(r64, s64, u64, 1));

			Check("I8mm.MatrixMultiplyAdd signed", signedMatrix, I8mm.MatrixMultiplyAdd(r, s, Vector128.Create(sb2)));
			Check("I8mm.MatrixMultiplyAdd unsigned", unsignedMatrix, I8mm.MatrixMultiplyAdd(Vector128.Create(usum), u, Vector128.Create(ub2)));
			Check("I8mm.MatrixMultiplyAdd mixed", mixedMatrix, I8mm.MatrixMultiplyAdd(r, u, s));
		}

		// the same instructions on SVE registers
		if (SveI8mm.IsSupported)
		{
			Vector<int> r = Vector128.Create(sum).AsVector();
			Vector<byte> u = Vector128.Create(ub).AsVector();
			Vector<sbyte> s = Vector128.Create(sb).AsVector();
			Check("SveI8mm.DotProduct", dot, SveI8mm.DotProduct(r, u, s).AsVector128());
			// with the signed bytes on the left the instruction is the same one, so the sums are the same
			Check("SveI8mm.DotProduct signed", dot, SveI8mm.DotProduct(r, s, u).AsVector128());
			for (int at = 0; at < 4; at++)
			{
				// the index is no constant here
				Check("SveI8mm.DotProductBySelectedQuadruplet " + at.ToString(), dotBySigned[at], SveI8mm.DotProductBySelectedQuadruplet(r, u, s, (byte)at).AsVector128());
				Check("SveI8mm.DotProductBySelectedQuadruplet signed " + at.ToString(), dotByUnsigned[at], SveI8mm.DotProductBySelectedQuadruplet(r, s, u, (byte)at).AsVector128());
			}
			Check("SveI8mm.DotProductBySelectedQuadruplet 2", dotBySigned[2], SveI8mm.DotProductBySelectedQuadruplet(r, u, s, 2).AsVector128());
			Check("SveI8mm.MatrixMultiplyAdd signed", signedMatrix, SveI8mm.MatrixMultiplyAdd(r, s, Vector128.Create(sb2).AsVector()).AsVector128());
			Check("SveI8mm.MatrixMultiplyAdd unsigned", unsignedMatrix, SveI8mm.MatrixMultiplyAdd(Vector128.Create(usum).AsVector(), u, Vector128.Create(ub2).AsVector()).AsVector128());
			Check("SveI8mm.MatrixMultiplyAdd mixed", mixedMatrix, SveI8mm.MatrixMultiplyAdd(r, u, s).AsVector128());
			bool refused = false;
			try { SveI8mm.DotProductBySelectedQuadruplet(r, u, s, (byte)(dot.Length)); } catch (ArgumentOutOfRangeException) { refused = true; }
			Check("SveI8mm.DotProductBySelectedQuadruplet 4 is refused", true, refused);
		}
	}

	// ---- Bf16: a BFloat16 number is the upper 16 bits of a float ----

	private static ushort Short(float value) => (ushort)(Bits(value) >> 16);
	private static float Long(ushort value) => BitConverter.Int32BitsToSingle(value << 16);

	/// <summary>A float rounded to the nearest BFloat16 number, to the even one of two that are as near.</summary>
	private static ushort Rounded(float value)
	{
		// the bits as they are: a NaN keeps its sign and becomes a quiet one
		uint bits = (uint)BitConverter.SingleToInt32Bits(value);
		if (float.IsNaN(value)) return (ushort)(bits >> 16 | 0x40);
		return (ushort)((bits + 0x7FFF + ((bits >> 16) & 1)) >> 16);
	}

	private static void TestBf16()
	{
		Console.WriteLine("---- BFloat16 ----");
		// numbers with few bits, so that every product and every sum below is exact
		float[] left = { 1.5f, -2f, 0.25f, 3f, -0.5f, 8f, 1f, -4f };
		float[] right = { 2f, 0.5f, -3f, 1.25f, 4f, -1f, 0.75f, 6f };
		float[] sum = { 1f, -2f, 0.5f, 100f };
		ushort[] l = ExpectHex("left", Each(8, i => Short(left[i])));
		ushort[] r = ExpectHex("right", Each(8, i => Short(right[i])));

		float[] dot = Expect("sums of two products", Each(4, i => sum[i] + (left[2 * i] * right[2 * i] + left[2 * i + 1] * right[2 * i + 1])));
		float[][] dotBy = Each(4, at => Expect("sums of two products with pair " + at.ToString(), Each(4, i => sum[i] + (left[2 * i] * right[2 * at] + left[2 * i + 1] * right[2 * at + 1]))));
		float[] matrix = Expect("matrix", Each(4, e =>
		{
			float cell = sum[e];
			for (int k = 0; k < 4; k++) cell += left[4 * (e / 2) + k] * right[4 * (e % 2) + k];
			return cell;
		}));
		float[] even = Expect("products of the even numbers", Each(4, i => sum[i] + left[2 * i] * right[2 * i]));
		float[] odd = Expect("products of the odd numbers", Each(4, i => sum[i] + left[2 * i + 1] * right[2 * i + 1]));
		int[] chosen = { 0, 3, 7 };
		float[][] evenBy = Each(3, at => Expect("even numbers times number " + chosen[at].ToString(), Each(4, i => sum[i] + left[2 * i] * right[chosen[at]])));
		float[][] oddBy = Each(3, at => Expect("odd numbers times number " + chosen[at].ToString(), Each(4, i => sum[i] + left[2 * i + 1] * right[chosen[at]])));

		// conversions: numbers that are rounded, two that lie in the middle of two BFloat16 numbers, and the special ones
		float[] wide =
		{
			1f, 3.14159274f, -1e-10f, 3.4e38f,
			BitConverter.Int32BitsToSingle(0x3F808000), BitConverter.Int32BitsToSingle(0x3F818000), BitConverter.Int32BitsToSingle(0x3F808001), 1e-40f,
			float.PositiveInfinity, float.NegativeInfinity, -0f, float.NaN
		};
		ushort[] narrow = ExpectHex("rounded to BFloat16", Each(12, i => Rounded(wide[i])));
		float[] back = Expect("BFloat16 as float", Each(8, i => Long(l[i])));

		if (Bf16.IsSupported)
		{
			Vector128<float> s = Vector128.Create(sum);
			Vector128<ushort> lv = Vector128.Create(l), rv = Vector128.Create(r);
			Check("Bf16.DotProduct", dot, Bf16.DotProduct(s, lv, rv));
			Check("Bf16.DotProductBySelectedPair 0", dotBy[0], Bf16.DotProductBySelectedPair(s, lv, rv, 0));
			Check("Bf16.DotProductBySelectedPair 1", dotBy[1], Bf16.DotProductBySelectedPair(s, lv, rv, 1));
			Check("Bf16.DotProductBySelectedPair 2", dotBy[2], Bf16.DotProductBySelectedPair(s, lv, rv, 2));
			Check("Bf16.DotProductBySelectedPair 3", dotBy[3], Bf16.DotProductBySelectedPair(s, lv, rv, 3));
			Check("Bf16.MatrixMultiplyAdd", matrix, Bf16.MatrixMultiplyAdd(s, lv, rv));
			Check("Bf16.MultiplyWideningEvenAndAdd", even, Bf16.MultiplyWideningEvenAndAdd(s, lv, rv));
			Check("Bf16.MultiplyWideningOddAndAdd", odd, Bf16.MultiplyWideningOddAndAdd(s, lv, rv));
			Check("Bf16.MultiplyWideningEvenBySelectedScalarAndAdd 0", evenBy[0], Bf16.MultiplyWideningEvenBySelectedScalarAndAdd(s, lv, rv, 0));
			Check("Bf16.MultiplyWideningEvenBySelectedScalarAndAdd 3", evenBy[1], Bf16.MultiplyWideningEvenBySelectedScalarAndAdd(s, lv, rv, 3));
			Check("Bf16.MultiplyWideningEvenBySelectedScalarAndAdd 7", evenBy[2], Bf16.MultiplyWideningEvenBySelectedScalarAndAdd(s, lv, rv, 7));
			Check("Bf16.MultiplyWideningOddBySelectedScalarAndAdd 0", oddBy[0], Bf16.MultiplyWideningOddBySelectedScalarAndAdd(s, lv, rv, 0));
			Check("Bf16.MultiplyWideningOddBySelectedScalarAndAdd 3", oddBy[1], Bf16.MultiplyWideningOddBySelectedScalarAndAdd(s, lv, rv, 3));
			Check("Bf16.MultiplyWideningOddBySelectedScalarAndAdd 7", oddBy[2], Bf16.MultiplyWideningOddBySelectedScalarAndAdd(s, lv, rv, 7));

			for (int at = 0; at < 12; at += 4)
			{
				Vector128<float> w = Vector128.Create(wide, at);
				ushort[] four = Part(narrow, at, 4);
				Check("Bf16.ConvertToBFloat16 " + at.ToString(), four, Bf16.ConvertToBFloat16(w));
				Check("Bf16.ConvertToBFloat16Lower " + at.ToString(), Each(8, i => i < 4 ? four[i] : (ushort)0), Bf16.ConvertToBFloat16Lower(w));
				Check("Bf16.ConvertToBFloat16Upper " + at.ToString(), Each(8, i => i < 4 ? l[i] : four[i - 4]), Bf16.ConvertToBFloat16Upper(lv, w));
				for (int i = 0; i < 4; i++) Check("Bf16.ConvertToBFloat16 of one number", four[i], Bf16.ConvertToBFloat16(wide[at + i]));
			}
			Check("Bf16.ConvertToSingle", Part(back, 0, 4), Bf16.ConvertToSingle(Vector64.Create(l)));
			Check("Bf16.ConvertToSingleLower", Part(back, 0, 4), Bf16.ConvertToSingleLower(lv));
			Check("Bf16.ConvertToSingleUpper", Part(back, 4, 4), Bf16.ConvertToSingleUpper(lv));
			for (int i = 0; i < 8; i++) Check("Bf16.ConvertToSingle of one number", back[i], Bf16.ConvertToSingle(l[i]));
		}

		// the same instructions on SVE registers
		if (SveBf16.IsSupported)
		{
			Vector<float> s = Vector128.Create(sum).AsVector();
			Vector<ushort> lv = Vector128.Create(l).AsVector(), rv = Vector128.Create(r).AsVector();
			Check("SveBf16.DotProduct", dot, SveBf16.DotProduct(s, lv, rv).AsVector128());
			// the index is no constant here
			for (int at = 0; at < 4; at++) Check("SveBf16.DotProductBySelectedPair " + at.ToString(), dotBy[at], SveBf16.DotProductBySelectedPair(s, lv, rv, (byte)at).AsVector128());
			Check("SveBf16.DotProductBySelectedPair 1", dotBy[1], SveBf16.DotProductBySelectedPair(s, lv, rv, 1).AsVector128());
			Check("SveBf16.MatrixMultiplyAdd", matrix, SveBf16.MatrixMultiplyAdd(s, lv, rv).AsVector128());
			Check("SveBf16.MultiplyWideningEvenAndAdd", even, SveBf16.MultiplyWideningEvenAndAdd(s, lv, rv).AsVector128());
			Check("SveBf16.MultiplyWideningOddAndAdd", odd, SveBf16.MultiplyWideningOddAndAdd(s, lv, rv).AsVector128());
			for (int at = 0; at < 3; at++)
			{
				Check("SveBf16.MultiplyWideningEvenBySelectedScalarAndAdd " + chosen[at].ToString(), evenBy[at], SveBf16.MultiplyWideningEvenBySelectedScalarAndAdd(s, lv, rv, (byte)chosen[at]).AsVector128());
				Check("SveBf16.MultiplyWideningOddBySelectedScalarAndAdd " + chosen[at].ToString(), oddBy[at], SveBf16.MultiplyWideningOddBySelectedScalarAndAdd(s, lv, rv, (byte)chosen[at]).AsVector128());
			}
			Check("SveBf16.MultiplyWideningEvenBySelectedScalarAndAdd 7", evenBy[2], SveBf16.MultiplyWideningEvenBySelectedScalarAndAdd(s, lv, rv, 7).AsVector128());
			for (int at = 0; at < 12; at += 4)
			{
				Vector<float> w = Vector128.Create(wide, at).AsVector();
				ushort[] four = Part(narrow, at, 4);
				Check("SveBf16.ConvertToBFloat16Even " + at.ToString(), Each(8, i => i % 2 == 0 ? four[i / 2] : (ushort)0), SveBf16.ConvertToBFloat16Even(w).AsVector128());
				Check("SveBf16.ConvertToBFloat16Odd " + at.ToString(), Each(8, i => i % 2 == 0 ? l[i] : four[i / 2]), SveBf16.ConvertToBFloat16Odd(lv, w).AsVector128());
			}
			bool refused = false;
			try { SveBf16.MultiplyWideningOddBySelectedScalarAndAdd(s, lv, rv, (byte)l.Length); } catch (ArgumentOutOfRangeException) { refused = true; }
			Check("SveBf16.MultiplyWideningOddBySelectedScalarAndAdd 8 is refused", true, refused);
		}
	}

	// ---- Fcma: complex numbers as pairs, the real part first ----

	/// <summary>
	/// FCMLA on floats: the half of addend + left * right a rotation stands for. Each product is added without
	/// being rounded first.
	/// </summary>
	private static float[] MultiplyAdd(float[] addend, float[] left, float[] right, int rotation, int rightAt = -1)
	{
		float[] result = new float[addend.Length];
		for (int e = 0; e < addend.Length; e += 2)
		{
			int at = rightAt < 0 ? e : 2 * rightAt;
			float re = left[e], im = left[e + 1], otherRe = right[at], otherIm = right[at + 1];
			switch (rotation)
			{
				case 0: result[e] = MathF.FusedMultiplyAdd(re, otherRe, addend[e]); result[e + 1] = MathF.FusedMultiplyAdd(re, otherIm, addend[e + 1]); break;
				case 90: result[e] = MathF.FusedMultiplyAdd(im, -otherIm, addend[e]); result[e + 1] = MathF.FusedMultiplyAdd(im, otherRe, addend[e + 1]); break;
				case 180: result[e] = MathF.FusedMultiplyAdd(re, -otherRe, addend[e]); result[e + 1] = MathF.FusedMultiplyAdd(re, -otherIm, addend[e + 1]); break;
				default: result[e] = MathF.FusedMultiplyAdd(im, otherIm, addend[e]); result[e + 1] = MathF.FusedMultiplyAdd(im, -otherRe, addend[e + 1]); break;
			}
		}
		return result;
	}

	private static double[] MultiplyAdd(double[] addend, double[] left, double[] right, int rotation)
	{
		double re = left[0], im = left[1], otherRe = right[0], otherIm = right[1];
		return rotation switch
		{
			0 => new[] { Math.FusedMultiplyAdd(re, otherRe, addend[0]), Math.FusedMultiplyAdd(re, otherIm, addend[1]) },
			90 => new[] { Math.FusedMultiplyAdd(im, -otherIm, addend[0]), Math.FusedMultiplyAdd(im, otherRe, addend[1]) },
			180 => new[] { Math.FusedMultiplyAdd(re, -otherRe, addend[0]), Math.FusedMultiplyAdd(re, -otherIm, addend[1]) },
			_ => new[] { Math.FusedMultiplyAdd(im, otherIm, addend[0]), Math.FusedMultiplyAdd(im, -otherRe, addend[1]) }
		};
	}

	private static void TestFcma()
	{
		Console.WriteLine("---- complex numbers ----");
		float[] a = { 1.1f, -2.3f, 1e10f, 0.33333334f }, b = { 3.3f, 0.7f, -1e-3f, 7.7f }, c = { 0.1f, 100.5f, -4.4f, 1e7f };
		double[] da = { 1.1, -2.3 }, db = { 3.3, 0.7 }, dc = { 0.1, 100.5 };

		float[] add90 = Expect("plus i times the other", Each(4, i => i % 2 == 0 ? a[i] - b[i + 1] : a[i] + b[i - 1]));
		float[] add270 = Expect("minus i times the other", Each(4, i => i % 2 == 0 ? a[i] + b[i + 1] : a[i] - b[i - 1]));
		double[] dadd90 = Expect("plus i times the other, double", new[] { da[0] - db[1], da[1] + db[0] });
		double[] dadd270 = Expect("minus i times the other, double", new[] { da[0] + db[1], da[1] - db[0] });
		int[] rotations = { 0, 90, 180, 270 };
		float[][] products = Each(4, i => Expect("half of a product, turned by " + rotations[i].ToString(), MultiplyAdd(c, a, b, rotations[i])));
		double[][] dproducts = Each(4, i => Expect("half of a product, double, turned by " + rotations[i].ToString(), MultiplyAdd(dc, da, db, rotations[i])));
		float[][] by0 = Each(4, i => Expect("half of a product with number 0, turned by " + rotations[i].ToString(), MultiplyAdd(c, a, b, rotations[i], 0)));
		float[][] by1 = Each(4, i => Expect("half of a product with number 1, turned by " + rotations[i].ToString(), MultiplyAdd(c, a, b, rotations[i], 1)));

		if (Fcma.IsSupported)
		{
			Vector128<float> av = Vector128.Create(a), bv = Vector128.Create(b), cv = Vector128.Create(c);
			Vector128<double> dav = Vector128.Create(da), dbv = Vector128.Create(db), dcv = Vector128.Create(dc);
			Vector64<float> ah = Vector64.Create(a), bh = Vector64.Create(b), ch = Vector64.Create(c);

			Check("Fcma.AddRotate90", add90, Fcma.AddRotate90(av, bv));
			Check("Fcma.AddRotate270", add270, Fcma.AddRotate270(av, bv));
			Check("Fcma.AddRotate90 double", dadd90, Fcma.AddRotate90(dav, dbv));
			Check("Fcma.AddRotate270 double", dadd270, Fcma.AddRotate270(dav, dbv));
			Check("Fcma.AddRotate90 64", Part(add90, 0, 2), Fcma.AddRotate90(ah, bh));
			Check("Fcma.AddRotate270 64", Part(add270, 0, 2), Fcma.AddRotate270(ah, bh));

			Check("Fcma.MultiplyAdd", products[0], Fcma.MultiplyAdd(cv, av, bv));
			Check("Fcma.MultiplyAddRotate90", products[1], Fcma.MultiplyAddRotate90(cv, av, bv));
			Check("Fcma.MultiplyAddRotate180", products[2], Fcma.MultiplyAddRotate180(cv, av, bv));
			Check("Fcma.MultiplyAddRotate270", products[3], Fcma.MultiplyAddRotate270(cv, av, bv));
			Check("Fcma.MultiplyAdd double", dproducts[0], Fcma.MultiplyAdd(dcv, dav, dbv));
			Check("Fcma.MultiplyAddRotate90 double", dproducts[1], Fcma.MultiplyAddRotate90(dcv, dav, dbv));
			Check("Fcma.MultiplyAddRotate180 double", dproducts[2], Fcma.MultiplyAddRotate180(dcv, dav, dbv));
			Check("Fcma.MultiplyAddRotate270 double", dproducts[3], Fcma.MultiplyAddRotate270(dcv, dav, dbv));
			Check("Fcma.MultiplyAdd 64", Part(products[0], 0, 2), Fcma.MultiplyAdd(ch, ah, bh));
			Check("Fcma.MultiplyAddRotate90 64", Part(products[1], 0, 2), Fcma.MultiplyAddRotate90(ch, ah, bh));
			Check("Fcma.MultiplyAddRotate180 64", Part(products[2], 0, 2), Fcma.MultiplyAddRotate180(ch, ah, bh));
			Check("Fcma.MultiplyAddRotate270 64", Part(products[3], 0, 2), Fcma.MultiplyAddRotate270(ch, ah, bh));

			Check("Fcma.MultiplyAddBySelectedComplex 0", by0[0], Fcma.MultiplyAddBySelectedComplex(cv, av, bv, 0));
			Check("Fcma.MultiplyAddRotate90BySelectedComplex 0", by0[1], Fcma.MultiplyAddRotate90BySelectedComplex(cv, av, bv, 0));
			Check("Fcma.MultiplyAddRotate180BySelectedComplex 0", by0[2], Fcma.MultiplyAddRotate180BySelectedComplex(cv, av, bv, 0));
			Check("Fcma.MultiplyAddRotate270BySelectedComplex 0", by0[3], Fcma.MultiplyAddRotate270BySelectedComplex(cv, av, bv, 0));
			Check("Fcma.MultiplyAddBySelectedComplex 1", by1[0], Fcma.MultiplyAddBySelectedComplex(cv, av, bv, 1));
			Check("Fcma.MultiplyAddRotate90BySelectedComplex 1", by1[1], Fcma.MultiplyAddRotate90BySelectedComplex(cv, av, bv, 1));
			Check("Fcma.MultiplyAddRotate180BySelectedComplex 1", by1[2], Fcma.MultiplyAddRotate180BySelectedComplex(cv, av, bv, 1));
			Check("Fcma.MultiplyAddRotate270BySelectedComplex 1", by1[3], Fcma.MultiplyAddRotate270BySelectedComplex(cv, av, bv, 1));
		}
	}

	// ---- Frintts: rounding to a whole number that fits an integer type ----

	private static double RoundTo(double value, int bits, bool towardZero)
	{
		double lowest = bits == 32 ? -2147483648.0 : -9223372036854775808.0;
		if (double.IsNaN(value) || double.IsInfinity(value)) return lowest;
		double whole = towardZero ? Math.Truncate(value) : Math.Round(value);
		if (whole < lowest || whole >= -lowest) return lowest;
		// a zero keeps the sign of the number
		if (whole == 0) return value < 0 || (value == 0 && double.IsNegative(value)) ? -0.0 : 0.0;
		return whole;
	}

	private static void TestFrintts()
	{
		Console.WriteLine("---- rounding to a whole number of 32 or 64 bits ----");
		float[] f =
		{
			0.5f, 1.5f, -0.5f, -2.5f,
			2.5f, 1e9f, 3e9f, -3e9f,
			2147483520f, 2147483648f, -2147483648f, float.NaN,
			float.PositiveInfinity, float.NegativeInfinity, -0.2f, 1e19f,
			9.2e18f, -9.3e18f, 0.75f, 123456.7f
		};
		double[] d =
		{
			0.5, 1.5, -2.5, 2147483647.5,
			2147483647.4, -2147483648.5, -2147483649.0, 9.3e18,
			9.2e18, double.NaN, double.PositiveInfinity, -0.2
		};
		string[] names = { "32 bits", "32 bits toward zero", "64 bits", "64 bits toward zero" };
		float[][] rf = Each(4, kind => Expect("floats to " + names[kind], Each(f.Length, i => (float)RoundTo(f[i], kind < 2 ? 32 : 64, kind % 2 == 1))));
		double[][] rd = Each(4, kind => Expect("doubles to " + names[kind], Each(d.Length, i => RoundTo(d[i], kind < 2 ? 32 : 64, kind % 2 == 1))));

		if (Frintts.IsSupported)
		{
			for (int at = 0; at < f.Length; at += 4)
			{
				Vector128<float> v = Vector128.Create(f, at);
				Vector64<float> h = Vector64.Create(f, at);
				string where = " at " + at.ToString();
				Check("Frintts.RoundToInt32" + where, Part(rf[0], at, 4), Frintts.RoundToInt32(v));
				Check("Frintts.RoundToInt32TowardZero" + where, Part(rf[1], at, 4), Frintts.RoundToInt32TowardZero(v));
				Check("Frintts.RoundToInt64" + where, Part(rf[2], at, 4), Frintts.RoundToInt64(v));
				Check("Frintts.RoundToInt64TowardZero" + where, Part(rf[3], at, 4), Frintts.RoundToInt64TowardZero(v));
				Check("Frintts.RoundToInt32 64" + where, Part(rf[0], at, 2), Frintts.RoundToInt32(h));
				Check("Frintts.RoundToInt32TowardZero 64" + where, Part(rf[1], at, 2), Frintts.RoundToInt32TowardZero(h));
				Check("Frintts.RoundToInt64 64" + where, Part(rf[2], at, 2), Frintts.RoundToInt64(h));
				Check("Frintts.RoundToInt64TowardZero 64" + where, Part(rf[3], at, 2), Frintts.RoundToInt64TowardZero(h));
			}
			for (int i = 0; i < f.Length; i++)
			{
				string where = " of float " + i.ToString();
				Check("Frintts.RoundToInt32" + where, rf[0][i], Frintts.RoundToInt32(f[i]));
				Check("Frintts.RoundToInt32TowardZero" + where, rf[1][i], Frintts.RoundToInt32TowardZero(f[i]));
				Check("Frintts.RoundToInt64" + where, rf[2][i], Frintts.RoundToInt64(f[i]));
				Check("Frintts.RoundToInt64TowardZero" + where, rf[3][i], Frintts.RoundToInt64TowardZero(f[i]));
			}
			for (int at = 0; at < d.Length; at += 2)
			{
				Vector128<double> v = Vector128.Create(d, at);
				string where = " of doubles at " + at.ToString();
				Check("Frintts.RoundToInt32" + where, Part(rd[0], at, 2), Frintts.RoundToInt32(v));
				Check("Frintts.RoundToInt32TowardZero" + where, Part(rd[1], at, 2), Frintts.RoundToInt32TowardZero(v));
				Check("Frintts.RoundToInt64" + where, Part(rd[2], at, 2), Frintts.RoundToInt64(v));
				Check("Frintts.RoundToInt64TowardZero" + where, Part(rd[3], at, 2), Frintts.RoundToInt64TowardZero(v));
			}
			for (int i = 0; i < d.Length; i++)
			{
				string where = " of double " + i.ToString();
				Check("Frintts.RoundToInt32" + where, rd[0][i], Frintts.RoundToInt32(d[i]));
				Check("Frintts.RoundToInt32TowardZero" + where, rd[1][i], Frintts.RoundToInt32TowardZero(d[i]));
				Check("Frintts.RoundToInt64" + where, rd[2][i], Frintts.RoundToInt64(d[i]));
				Check("Frintts.RoundToInt64TowardZero" + where, rd[3][i], Frintts.RoundToInt64TowardZero(d[i]));
			}
		}
	}

	// ---- Jscvt: a double as JavaScript makes an integer of 32 bits of it ----

	private static int ToInt32OfJavaScript(double value)
	{
		if (double.IsNaN(value) || double.IsInfinity(value)) return 0;
		double whole = Math.Truncate(value);
		double low = whole - Math.Floor(whole / 4294967296.0) * 4294967296.0;
		return (int)(uint)low;
	}

	private static void TestJscvt()
	{
		Console.WriteLine("---- the conversion of JavaScript ----");
		double[] d = { 0, 1.9, -1.9, 4294967301.5, 2147483648.0, -2147483649.0, 1e300, double.NaN, double.PositiveInfinity, double.NegativeInfinity, 123456789012345.0, -0.0, 3e9, -1e19, 4294967295.9, 0.99 };
		int[] expected = Expect("as integers of 32 bits", Each(d.Length, i => ToInt32OfJavaScript(d[i])));
		if (Jscvt.IsSupported)
		{
			for (int i = 0; i < d.Length; i++) Check("Jscvt.ConvertToInt32JavaScript " + i.ToString(), expected[i], Jscvt.ConvertToInt32JavaScript(d[i]));
		}
	}

	// ---- Lut: lookups with indices of 2 and 4 bits ----

	private static ulong IndexBits(byte[] indices, int start, int count)
	{
		ulong bits = 0;
		for (int i = count - 1; i >= 0; i--) bits = (bits << 8) | indices[start + i];
		return bits;
	}

	private static T[] Lookup<T>(T[] table, byte[] indices, int elements, int indexBits, int part)
	{
		int bytes = elements * indexBits / 8;
		ulong bits = IndexBits(indices, part * bytes, bytes);
		return Each(elements, i => table[(int)((bits >> (indexBits * i)) & ((1ul << indexBits) - 1))]);
	}

	private static void TestLut()
	{
		Console.WriteLine("---- lookups with small indices ----");
		byte[] indices = Each(16, i => (byte)Next());
		byte[] bytes = Each(16, i => (byte)Next());
		sbyte[] sbytes = Each(16, i => (sbyte)bytes[i]);
		ushort[] words = Each(16, i => (ushort)Next());
		short[] swords = Each(16, i => (short)words[i]);

		byte[][] two8 = Each(4, part => Expect("bytes by 2 bits, part " + part.ToString(), Lookup(bytes, indices, 16, 2, part)));
		ushort[][] two16 = Each(8, part => Expect("words by 2 bits, part " + part.ToString(), Lookup(words, indices, 8, 2, part)));
		byte[][] four8 = Each(2, part => Expect("bytes by 4 bits, part " + part.ToString(), Lookup(bytes, indices, 16, 4, part)));
		ushort[][] four16 = Each(4, part => Expect("words by 4 bits, part " + part.ToString(), Lookup(words, indices, 8, 4, part)));

		if (Lut.IsSupported)
		{
			Vector128<byte> at = Vector128.Create(indices), b = Vector128.Create(bytes);
			Vector128<sbyte> sb = Vector128.Create(sbytes);
			Vector128<ushort> w0 = Vector128.Create(words, 0), w1 = Vector128.Create(words, 8);
			Vector128<short> s0 = Vector128.Create(swords, 0), s1 = Vector128.Create(swords, 8);

			Check("Lut.Lookup2Bit bytes 0", two8[0], Lut.Lookup2Bit(b, at, 0));
			Check("Lut.Lookup2Bit bytes 1", two8[1], Lut.Lookup2Bit(b, at, 1));
			Check("Lut.Lookup2Bit bytes 2", two8[2], Lut.Lookup2Bit(b, at, 2));
			Check("Lut.Lookup2Bit bytes 3", two8[3], Lut.Lookup2Bit(b, at, 3));
			Check("Lut.Lookup2Bit signed bytes 0", two8[0], Lut.Lookup2Bit(sb, at, 0).AsByte());
			Check("Lut.Lookup2Bit signed bytes 3", two8[3], Lut.Lookup2Bit(sb, at, 3).AsByte());

			Check("Lut.Lookup2Bit words 0", two16[0], Lut.Lookup2Bit(w0, at, 0));
			Check("Lut.Lookup2Bit words 1", two16[1], Lut.Lookup2Bit(w0, at, 1));
			Check("Lut.Lookup2Bit words 2", two16[2], Lut.Lookup2Bit(w0, at, 2));
			Check("Lut.Lookup2Bit words 3", two16[3], Lut.Lookup2Bit(w0, at, 3));
			Check("Lut.Lookup2Bit words 4", two16[4], Lut.Lookup2Bit(w0, at, 4));
			Check("Lut.Lookup2Bit words 5", two16[5], Lut.Lookup2Bit(w0, at, 5));
			Check("Lut.Lookup2Bit words 6", two16[6], Lut.Lookup2Bit(w0, at, 6));
			Check("Lut.Lookup2Bit words 7", two16[7], Lut.Lookup2Bit(w0, at, 7));
			Check("Lut.Lookup2Bit signed words 0", two16[0], Lut.Lookup2Bit(s0, at, 0).AsUInt16());
			Check("Lut.Lookup2Bit signed words 7", two16[7], Lut.Lookup2Bit(s0, at, 7).AsUInt16());

			Check("Lut.Lookup4Bit bytes 0", four8[0], Lut.Lookup4Bit(b, at, 0));
			Check("Lut.Lookup4Bit bytes 1", four8[1], Lut.Lookup4Bit(b, at, 1));
			Check("Lut.Lookup4Bit signed bytes 0", four8[0], Lut.Lookup4Bit(sb, at, 0).AsByte());
			Check("Lut.Lookup4Bit signed bytes 1", four8[1], Lut.Lookup4Bit(sb, at, 1).AsByte());

			Check("Lut.Lookup4Bit words 0", four16[0], Lut.Lookup4Bit(w0, w1, at, 0));
			Check("Lut.Lookup4Bit words 1", four16[1], Lut.Lookup4Bit(w0, w1, at, 1));
			Check("Lut.Lookup4Bit words 2", four16[2], Lut.Lookup4Bit(w0, w1, at, 2));
			Check("Lut.Lookup4Bit words 3", four16[3], Lut.Lookup4Bit(w0, w1, at, 3));
			Check("Lut.Lookup4Bit signed words 0", four16[0], Lut.Lookup4Bit(s0, s1, at, 0).AsUInt16());
			Check("Lut.Lookup4Bit signed words 3", four16[3], Lut.Lookup4Bit(s0, s1, at, 3).AsUInt16());
		}
	}

	// ---- Faminmax: the smaller and the larger of two numbers without their signs ----

	private static void TestFaminmax()
	{
		Console.WriteLine("---- minimum and maximum of absolute values ----");
		float[] a = { 1.5f, -3f, -0f, float.NaN, float.NegativeInfinity, 2f, -1e-40f, 7f };
		float[] b = { -2.5f, 2f, 0f, 1f, 5f, float.NaN, 1e-41f, -7f };
		double[] da = { 1.5, -3.0, double.NaN, double.NegativeInfinity }, db = { -2.5, 2.0, 1.0, 5.0 };
		float[] max = Expect("larger, floats", Each(8, i => float.IsNaN(a[i]) || float.IsNaN(b[i]) ? float.NaN : MathF.Max(MathF.Abs(a[i]), MathF.Abs(b[i]))));
		float[] min = Expect("smaller, floats", Each(8, i => float.IsNaN(a[i]) || float.IsNaN(b[i]) ? float.NaN : MathF.Min(MathF.Abs(a[i]), MathF.Abs(b[i]))));
		double[] dmax = Expect("larger, doubles", Each(4, i => double.IsNaN(da[i]) || double.IsNaN(db[i]) ? double.NaN : Math.Max(Math.Abs(da[i]), Math.Abs(db[i]))));
		double[] dmin = Expect("smaller, doubles", Each(4, i => double.IsNaN(da[i]) || double.IsNaN(db[i]) ? double.NaN : Math.Min(Math.Abs(da[i]), Math.Abs(db[i]))));

		if (Faminmax.IsSupported)
		{
			for (int at = 0; at < 8; at += 4)
			{
				Check("Faminmax.AbsoluteMax " + at.ToString(), Part(max, at, 4), Faminmax.AbsoluteMax(Vector128.Create(a, at), Vector128.Create(b, at)));
				Check("Faminmax.AbsoluteMin " + at.ToString(), Part(min, at, 4), Faminmax.AbsoluteMin(Vector128.Create(a, at), Vector128.Create(b, at)));
				Check("Faminmax.AbsoluteMax 64, " + at.ToString(), Part(max, at, 2), Faminmax.AbsoluteMax(Vector64.Create(a, at), Vector64.Create(b, at)));
				Check("Faminmax.AbsoluteMin 64, " + at.ToString(), Part(min, at, 2), Faminmax.AbsoluteMin(Vector64.Create(a, at), Vector64.Create(b, at)));
			}
			for (int at = 0; at < 4; at += 2)
			{
				Check("Faminmax.AbsoluteMax doubles " + at.ToString(), Part(dmax, at, 2), Faminmax.AbsoluteMax(Vector128.Create(da, at), Vector128.Create(db, at)));
				Check("Faminmax.AbsoluteMin doubles " + at.ToString(), Part(dmin, at, 2), Faminmax.AbsoluteMin(Vector128.Create(da, at), Vector128.Create(db, at)));
			}
		}
	}
}
