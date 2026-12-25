using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

// Hardware intrinsics: the classes of System.Runtime.Intrinsics.X86 and System.Runtime.Intrinsics.Arm, used the
// way they are meant to be used, behind a test of IsSupported.
//
// Every operation is computed twice: by plain code, whose result is printed, and by the intrinsic, when the
// SIMD level the program is compiled for has it. The two must agree; the exit code is the number of
// operations where they did not. The output is therefore the same in every level (and on .NET), while
// each level runs a different part of the intrinsics: none of them with --simd-level none, all of x86 that is in a
// level with x86-64-v4. What is in no level (AVX-512 VBMI, and what Extensions.cs tests) runs when the run names
// its extension (--simd-extension).
internal static unsafe partial class Program
{
	private static int failures;

	private static readonly int[] ia = { 1, -2, int.MaxValue, int.MinValue, 100000, -77, 0, 65536 };
	private static readonly int[] ib = { 5, 7, 1, -1, -300000, -77, 9, 3 };
	private static readonly uint[] ua = { 1, 4294967294, 2147483648, 3, 100000, 77, 0, 65536 };
	private static readonly uint[] ub = { 5, 7, 1, 4294967295, 31, 2, 9, 33 };
	private static readonly short[] sa = { 1, -2, short.MaxValue, short.MinValue, 1000, -77, 0, 256, 3, -4, 500, -600, 7000, -8000, 9, -10 };
	private static readonly short[] sb = { 5, 7, 1, -1, -3000, -77, 9, 3, 30000, -30000, 2, 2, 5, 5, -1, 0 };
	private static readonly byte[] ba = new byte[32];
	private static readonly byte[] bb = new byte[32];
	private static readonly float[] fa = { 1.5f, -2.25f, 0f, 100.125f, -0.5f, 3f, 1e10f, -1e-10f };
	private static readonly float[] fb = { 0.5f, 4f, -1f, 0.125f, -0.5f, 7f, 2f, 3f };
	private static readonly double[] da = { 1.5, -2.25, 1e100, -0.001 };
	private static readonly double[] db = { 0.5, 4.0, 3.0, 7.0 };
	private static readonly long[] la = { 1, -2, long.MaxValue, long.MinValue };
	private static readonly long[] lb = { 5, -2, 1, -1 };

	// ---- helpers ----

	private static T[] Each<T>(int count, Func<int, T> element)
	{
		T[] result = new T[count];
		for (int i = 0; i < count; i++) result[i] = element(i);
		return result;
	}

	/// <summary>Prints what an operation gives, computed without intrinsics.</summary>
	private static T[] Expect<T>(string name, T[] values)
	{
		string line = name + ":";
		for (int i = 0; i < values.Length; i++) line += " " + values[i]!.ToString();
		Console.WriteLine(line);
		return values;
	}

	private static void Fail(string name)
	{
		Console.WriteLine("MISMATCH " + name);
		failures++;
	}

	private static void Check<T>(string name, T[] expected, Vector128<T> actual)
	{
		if (!actual.Equals(Vector128.Create(expected))) Fail(name + " " + actual.ToString());
	}

	private static void Check<T>(string name, T[] expected, Vector256<T> actual)
	{
		if (!actual.Equals(Vector256.Create(expected))) Fail(name + " " + actual.ToString());
	}

	private static void Check<T>(string name, T[] expected, Vector512<T> actual)
	{
		if (!actual.Equals(Vector512.Create(expected))) Fail(name + " " + actual.ToString());
	}

	private static void Check(string name, long expected, long actual)
	{
		if (expected != actual) Fail(name + " " + actual.ToString());
	}

	private static void Check(string name, bool expected, bool actual)
	{
		if (expected != actual) Fail(name);
	}

	private static long Expect(string name, long value)
	{
		Console.WriteLine(name + ": " + value.ToString());
		return value;
	}

	private static bool Expect(string name, bool value)
	{
		Console.WriteLine(name + ": " + (value ? "true" : "false"));
		return value;
	}

	private static int FloatBits(float value) => BitConverter.SingleToInt32Bits(value);
	private static float BitsFloat(int value) => BitConverter.Int32BitsToSingle(value);
	private static int Mask(bool value) => value ? -1 : 0;
	private static int Clamp(int value, int low, int high) => value < low ? low : (value > high ? high : value);

	private static int PopCount(ulong value)
	{
		int count = 0;
		for (; value != 0; value &= value - 1) count++;
		return count;
	}

	private static int LeadingZeros(ulong value, int bits)
	{
		int count = 0;
		for (int i = bits - 1; i >= 0 && ((value >> i) & 1) == 0; i--) count++;
		return count;
	}

	private static int TrailingZeros(ulong value, int bits)
	{
		int count = 0;
		for (int i = 0; i < bits && ((value >> i) & 1) == 0; i++) count++;
		return count;
	}

	/// <summary>CRC-32C (Castagnoli), bit by bit.</summary>
	private static uint Crc32C(uint crc, ulong data, int bits)
	{
		for (int i = 0; i < bits; i++)
		{
			uint bit = (crc ^ (uint)(data >> i)) & 1;
			crc >>= 1;
			if (bit != 0) crc ^= 0x82F63B78;
		}
		return crc;
	}

	private static ulong Deposit(ulong value, ulong mask)
	{
		ulong result = 0;
		int next = 0;
		for (int i = 0; i < 64; i++)
		{
			if (((mask >> i) & 1) == 0) continue;
			result |= ((value >> next) & 1) << i;
			next++;
		}
		return result;
	}

	private static ulong Extract(ulong value, ulong mask)
	{
		ulong result = 0;
		int next = 0;
		for (int i = 0; i < 64; i++)
		{
			if (((mask >> i) & 1) == 0) continue;
			result |= ((value >> i) & 1) << next;
			next++;
		}
		return result;
	}

	// ---- SSE and SSE2: 128 bit vectors, part of every x64 CPU ----

	private static void TestSse()
	{
		Console.WriteLine("---- SSE ----");
		float[] add = Expect("add", Each(4, i => fa[i] + fb[i]));
		float[] subtract = Expect("subtract", Each(4, i => fa[i] - fb[i]));
		float[] multiply = Expect("multiply", Each(4, i => fa[i] * fb[i]));
		float[] divide = Expect("divide", Each(4, i => fa[i] / fb[i]));
		float[] sqrt = Expect("sqrt", Each(4, i => MathF.Sqrt(MathF.Abs(fa[i]))));
		float[] min = Expect("min", Each(4, i => fa[i] < fb[i] ? fa[i] : fb[i]));
		float[] max = Expect("max", Each(4, i => fa[i] > fb[i] ? fa[i] : fb[i]));
		float[] and = Expect("and", Each(4, i => BitsFloat(FloatBits(fa[i]) & FloatBits(fb[i]))));
		float[] andNot = Expect("and not", Each(4, i => BitsFloat(~FloatBits(fa[i]) & FloatBits(fb[i]))));
		float[] xor = Expect("xor", Each(4, i => BitsFloat(FloatBits(fa[i]) ^ FloatBits(fb[i]))));
		int[] less = Expect("less", Each(4, i => Mask(fa[i] < fb[i])));
		int[] notLess = Expect("not less", Each(4, i => Mask(!(fa[i] < fb[i]))));
		int[] equal = Expect("equal", Each(4, i => Mask(fa[i] == fb[i])));
		long signs = Expect("signs", (fa[0] < 0 ? 1 : 0) | (fa[1] < 0 ? 2 : 0) | (fa[2] < 0 ? 4 : 0) | (fa[3] < 0 ? 8 : 0));
		float[] shuffle = Expect("shuffle", new[] { fa[3], fa[2], fb[1], fb[0] });
		float[] unpackLow = Expect("unpack low", new[] { fa[0], fb[0], fa[1], fb[1] });
		float[] unpackHigh = Expect("unpack high", new[] { fa[2], fb[2], fa[3], fb[3] });
		float[] highToLow = Expect("high to low", new[] { fb[2], fb[3], fa[2], fa[3] });
		float[] addScalar = Expect("add scalar", new[] { fa[0] + fb[0], fa[1], fa[2], fa[3] });
		float[] fromInt = Expect("from int", new[] { 77f, fa[1], fa[2], fa[3] });
		bool scalarLess = Expect("scalar less", fa[0] < fb[0]);
		float[] stored = Expect("stored", Each(8, i => i < 2 || i >= 6 ? 0f : fa[i - 2] * 2));

		if (!Sse.IsSupported) return;

		Vector128<float> a = Vector128.Create(fa);
		Vector128<float> b = Vector128.Create(fb);
		Check("Sse.Add", add, Sse.Add(a, b));
		Check("Sse.Subtract", subtract, Sse.Subtract(a, b));
		Check("Sse.Multiply", multiply, Sse.Multiply(a, b));
		Check("Sse.Divide", divide, Sse.Divide(a, b));
		Check("Sse.Sqrt", sqrt, Sse.Sqrt(Sse.And(a, Vector128.Create(0x7FFFFFFF).AsSingle())));
		Check("Sse.Min", min, Sse.Min(a, b));
		Check("Sse.Max", max, Sse.Max(a, b));
		Check("Sse.And", and, Sse.And(a, b));
		Check("Sse.AndNot", andNot, Sse.AndNot(a, b));
		Check("Sse.Xor", xor, Sse.Xor(a, b));
		Check("Sse.Or", xor, Sse.Or(Sse.AndNot(a, b), Sse.AndNot(b, a)));
		Check("Sse.CompareLessThan", less, Sse.CompareLessThan(a, b).AsInt32());
		Check("Sse.CompareNotLessThan", notLess, Sse.CompareNotLessThan(a, b).AsInt32());
		Check("Sse.CompareGreaterThanOrEqual", notLess, Sse.CompareGreaterThanOrEqual(a, b).AsInt32());
		Check("Sse.CompareEqual", equal, Sse.CompareEqual(a, b).AsInt32());
		Check("Sse.MoveMask", signs, Sse.MoveMask(a));
		Check("Sse.Shuffle", shuffle, Sse.Shuffle(a, b, 0x1B));
		Check("Sse.UnpackLow", unpackLow, Sse.UnpackLow(a, b));
		Check("Sse.UnpackHigh", unpackHigh, Sse.UnpackHigh(a, b));
		Check("Sse.MoveHighToLow", highToLow, Sse.MoveHighToLow(a, b));
		Check("Sse.AddScalar", addScalar, Sse.AddScalar(a, b));
		Check("Sse.ConvertScalarToVector128Single", fromInt, Sse.ConvertScalarToVector128Single(a, 77));
		Check("Sse.CompareScalarOrderedLessThan", scalarLess, Sse.CompareScalarOrderedLessThan(a, b));

		float[] memory = new float[8];
		fixed (float* source = fa)
		fixed (float* destination = memory)
		{
			Sse.Store(destination + 2, Sse.Add(Sse.LoadVector128(source), Sse.LoadVector128(source)));
		}
		Check("Sse.Store", stored, Vector128.Create(memory));
		Check("Sse.Store", Each(4, i => stored[i + 4]), Vector128.Create(memory, 4));
	}

	private static void TestSse2()
	{
		Console.WriteLine("---- SSE2 ----");
		int[] add = Expect("add", Each(4, i => ia[i] + ib[i]));
		byte[] addBytes = Expect("add bytes", Each(16, i => (byte)(ba[i] + bb[i])));
		long[] addLongs = Expect("add longs", Each(2, i => la[i] + lb[i]));
		byte[] addSaturate = Expect("add saturate", Each(16, i => (byte)Clamp(ba[i] + bb[i], 0, 255)));
		short[] addSaturateShorts = Expect("add saturate", Each(8, i => (short)Clamp(sa[i] + sb[i], short.MinValue, short.MaxValue)));
		byte[] subtractSaturate = Expect("subtract saturate", Each(16, i => (byte)Clamp(ba[i] - bb[i], 0, 255)));
		byte[] average = Expect("average", Each(16, i => (byte)((ba[i] + bb[i] + 1) >> 1)));
		int[] equal = Expect("equal", Each(4, i => Mask(ia[i] == ib[i])));
		int[] greater = Expect("greater", Each(4, i => Mask(ia[i] > ib[i])));
		short[] less = Expect("less", Each(8, i => (short)Mask(sa[i] < sb[i])));
		int[] andNot = Expect("and not", Each(4, i => ~ia[i] & ib[i]));
		short[] multiplyLow = Expect("multiply low", Each(8, i => (short)(sa[i] * sb[i])));
		short[] multiplyHigh = Expect("multiply high", Each(8, i => (short)((sa[i] * sb[i]) >> 16)));
		ulong[] multiplyWide = Expect("multiply wide", Each(2, i => (ulong)ua[i * 2] * ub[i * 2]));
		int[] multiplyAdd = Expect("multiply add", Each(4, i => sa[i * 2] * sb[i * 2] + sa[i * 2 + 1] * sb[i * 2 + 1]));
		short[] min = Expect("min", Each(8, i => sa[i] < sb[i] ? sa[i] : sb[i]));
		byte[] max = Expect("max", Each(16, i => ba[i] > bb[i] ? ba[i] : bb[i]));
		int[] shiftLeft = Expect("shift left", Each(4, i => ia[i] << 3));
		int[] shiftRight = Expect("shift right", Each(4, i => ia[i] >> 2));
		int[] shiftRightLogical = Expect("shift right logical", Each(4, i => (int)((uint)ia[i] >> 4)));
		short[] shiftByVector = Expect("shift by vector", Each(8, i => (short)(sa[i] << 5)));
		byte[] shiftBytes = Expect("shift bytes", Each(16, i => i < 3 ? (byte)0 : ba[i - 3]));
		int[] shuffle = Expect("shuffle", new[] { ia[3], ia[2], ia[1], ia[0] });
		short[] shuffleLow = Expect("shuffle low", new[] { sa[2], sa[0], sa[3], sa[1], sa[4], sa[5], sa[6], sa[7] });
		short[] shuffleHigh = Expect("shuffle high", new[] { sa[0], sa[1], sa[2], sa[3], sa[6], sa[4], sa[7], sa[5] });
		int[] unpackLow = Expect("unpack low", new[] { ia[0], ib[0], ia[1], ib[1] });
		long[] unpackHigh = Expect("unpack high", new[] { la[1], lb[1] });
		sbyte[] packSigned = Expect("pack signed", Each(16, i => (sbyte)Clamp(i < 8 ? sa[i] : sb[i - 8], sbyte.MinValue, sbyte.MaxValue)));
		byte[] packUnsigned = Expect("pack unsigned", Each(16, i => (byte)Clamp(i < 8 ? sa[i] : sb[i - 8], 0, 255)));
		long moveMask = Expect("move mask", MoveMask(ba, 0, 16));
		ushort[] differences = Expect("differences", Each(8, i => i % 4 != 0 ? (ushort)0 : (ushort)SumOfDifferences(i * 2)));
		long extract = Expect("extract", (ushort)sa[3]);
		short[] insert = Expect("insert", Each(8, i => i == 5 ? (short)1234 : sa[i]));
		float[] toFloat = Expect("to float", Each(4, i => (float)ia[i]));
		int[] toInt = Expect("to int", new[] { 2, -2, 0, 100 });
		int[] truncated = Expect("truncated", new[] { 1, -2, 0, 100 });
		double[] toDouble = Expect("to double", Each(2, i => (double)ia[i]));
		long scalar = Expect("scalar", ia[0]);
		int[] fromScalar = Expect("from scalar", new[] { 77, 0, 0, 0 });
		double[] addDoubles = Expect("add doubles", Each(2, i => da[i] + db[i]));
		double[] multiplyDoubles = Expect("multiply doubles", Each(2, i => da[i] * db[i]));
		double[] divideDoubles = Expect("divide doubles", Each(2, i => da[i] / db[i]));
		double[] sqrtDoubles = Expect("sqrt doubles", Each(2, i => Math.Sqrt(db[i])));
		double[] maxDoubles = Expect("max doubles", Each(2, i => da[i] > db[i] ? da[i] : db[i]));
		long[] lessDoubles = Expect("less doubles", Each(2, i => (long)Mask(da[i] < db[i])));
		long wide = Expect("wide scalar", la[0] + lb[0]);
		long[] wideFromScalar = Expect("wide from scalar", new[] { -5000000000L, 0L });
		byte[] stored = Expect("stored", Each(32, i => i < 5 || i >= 21 ? (byte)0 : (byte)(ba[i - 5] ^ bb[i - 5])));

		if (!Sse2.IsSupported) return;

		Vector128<int> a = Vector128.Create(ia);
		Vector128<int> b = Vector128.Create(ib);
		Vector128<short> s = Vector128.Create(sa);
		Vector128<short> t = Vector128.Create(sb);
		Vector128<byte> x = Vector128.Create(ba);
		Vector128<byte> y = Vector128.Create(bb);
		Vector128<float> f = Vector128.Create(fa);
		Vector128<double> d = Vector128.Create(da);
		Vector128<double> e = Vector128.Create(db);
		Check("Sse2.Add", add, Sse2.Add(a, b));
		Check("Sse2.Add", addBytes, Sse2.Add(x, y));
		Check("Sse2.Add", addLongs, Sse2.Add(Vector128.Create(la), Vector128.Create(lb)));
		Check("Sse2.Subtract", Each(4, i => ia[i]), Sse2.Subtract(Sse2.Add(a, b), b));
		Check("Sse2.AddSaturate", addSaturate, Sse2.AddSaturate(x, y));
		Check("Sse2.AddSaturate", addSaturateShorts, Sse2.AddSaturate(s, t));
		Check("Sse2.SubtractSaturate", subtractSaturate, Sse2.SubtractSaturate(x, y));
		Check("Sse2.Average", average, Sse2.Average(x, y));
		Check("Sse2.CompareEqual", equal, Sse2.CompareEqual(a, b));
		Check("Sse2.CompareGreaterThan", greater, Sse2.CompareGreaterThan(a, b));
		Check("Sse2.CompareLessThan", less, Sse2.CompareLessThan(s, t));
		Check("Sse2.AndNot", andNot, Sse2.AndNot(a, b));
		Check("Sse2.And/Or/Xor", andNot, Sse2.And(Sse2.Xor(a, Vector128.Create(-1)), Sse2.Or(b, Vector128<int>.Zero)));
		Check("Sse2.MultiplyLow", multiplyLow, Sse2.MultiplyLow(s, t));
		Check("Sse2.MultiplyHigh", multiplyHigh, Sse2.MultiplyHigh(s, t));
		Check("Sse2.Multiply", multiplyWide, Sse2.Multiply(Vector128.Create(ua), Vector128.Create(ub)));
		Check("Sse2.MultiplyAddAdjacent", multiplyAdd, Sse2.MultiplyAddAdjacent(s, t));
		Check("Sse2.Min", min, Sse2.Min(s, t));
		Check("Sse2.Max", max, Sse2.Max(x, y));
		Check("Sse2.ShiftLeftLogical", shiftLeft, Sse2.ShiftLeftLogical(a, 3));
		Check("Sse2.ShiftRightArithmetic", shiftRight, Sse2.ShiftRightArithmetic(a, 2));
		Check("Sse2.ShiftRightLogical", shiftRightLogical, Sse2.ShiftRightLogical(a, 4));
		Check("Sse2.ShiftLeftLogical", shiftByVector, Sse2.ShiftLeftLogical(s, Vector128.CreateScalar((short)5)));
		Check("Sse2.ShiftLeftLogical128BitLane", shiftBytes, Sse2.ShiftLeftLogical128BitLane(x, 3));
		Check("Sse2.Shuffle", shuffle, Sse2.Shuffle(a, 0x1B));
		Check("Sse2.ShuffleLow", shuffleLow, Sse2.ShuffleLow(s, 0x72));
		Check("Sse2.ShuffleHigh", shuffleHigh, Sse2.ShuffleHigh(s, 0x72));
		Check("Sse2.UnpackLow", unpackLow, Sse2.UnpackLow(a, b));
		Check("Sse2.UnpackHigh", unpackHigh, Sse2.UnpackHigh(Vector128.Create(la), Vector128.Create(lb)));
		Check("Sse2.PackSignedSaturate", packSigned, Sse2.PackSignedSaturate(s, t));
		Check("Sse2.PackUnsignedSaturate", packUnsigned, Sse2.PackUnsignedSaturate(s, t));
		Check("Sse2.MoveMask", moveMask, Sse2.MoveMask(x));
		Check("Sse2.SumAbsoluteDifferences", differences, Sse2.SumAbsoluteDifferences(x, y));
		Check("Sse2.Extract", extract, Sse2.Extract(s.AsUInt16(), 3));
		Check("Sse2.Insert", insert, Sse2.Insert(s, 1234, 5));
		Check("Sse2.ConvertToVector128Single", toFloat, Sse2.ConvertToVector128Single(a));
		Check("Sse2.ConvertToVector128Int32", toInt, Sse2.ConvertToVector128Int32(f));
		Check("Sse2.ConvertToVector128Int32WithTruncation", truncated, Sse2.ConvertToVector128Int32WithTruncation(f));
		Check("Sse2.ConvertToVector128Double", toDouble, Sse2.ConvertToVector128Double(a));
		Check("Sse2.ConvertToInt32", scalar, Sse2.ConvertToInt32(a));
		Check("Sse2.ConvertScalarToVector128Int32", fromScalar, Sse2.ConvertScalarToVector128Int32(77));
		Check("Sse2.Add", addDoubles, Sse2.Add(d, e));
		Check("Sse2.Multiply", multiplyDoubles, Sse2.Multiply(d, e));
		Check("Sse2.Divide", divideDoubles, Sse2.Divide(d, e));
		Check("Sse2.Sqrt", sqrtDoubles, Sse2.Sqrt(e));
		Check("Sse2.Max", maxDoubles, Sse2.Max(d, e));
		Check("Sse2.CompareLessThan", lessDoubles, Sse2.CompareLessThan(d, e).AsInt64());

		if (Sse2.X64.IsSupported)
		{
			Check("Sse2.X64.ConvertToInt64", wide, Sse2.X64.ConvertToInt64(Sse2.Add(Vector128.Create(la), Vector128.Create(lb))));
			Check("Sse2.X64.ConvertScalarToVector128Int64", wideFromScalar, Sse2.X64.ConvertScalarToVector128Int64(-5000000000L));
		}

		byte[] memory = new byte[32];
		fixed (byte* left = ba)
		fixed (byte* right = bb)
		fixed (byte* destination = memory)
		{
			Sse2.Store(destination + 5, Sse2.Xor(Sse2.LoadVector128(left), Sse2.LoadVector128(right)));
		}
		Check("Sse2.Store", stored, Vector128.Create(memory));
		Check("Sse2.Store", Each(16, i => stored[i + 16]), Vector128.Create(memory, 16));
	}

	private static int MoveMask(byte[] values, int start, int count)
	{
		int mask = 0;
		for (int i = 0; i < count; i++)
		{
			if (values[start + i] >= 128) mask |= 1 << i;
		}
		return mask;
	}

	private static int SumOfDifferences(int start)
	{
		int sum = 0;
		for (int i = start; i < start + 8; i++) sum += ba[i] > bb[i] ? ba[i] - bb[i] : bb[i] - ba[i];
		return sum;
	}

	// ---- SSE3 to SSE4.2 ----

	private static void TestSse3()
	{
		Console.WriteLine("---- SSE3 and SSSE3 ----");
		float[] horizontalAdd = Expect("horizontal add", new[] { fa[0] + fa[1], fa[2] + fa[3], fb[0] + fb[1], fb[2] + fb[3] });
		float[] addSubtract = Expect("add subtract", Each(4, i => i % 2 == 0 ? fa[i] - fb[i] : fa[i] + fb[i]));
		double[] duplicate = Expect("duplicate", new[] { da[0], da[0] });
		float[] duplicateHigh = Expect("duplicate high", new[] { fa[1], fa[1], fa[3], fa[3] });
		ushort[] abs = Expect("abs", Each(8, i => (ushort)(sa[i] < 0 ? -sa[i] : sa[i])));
		byte[] shuffle = Expect("shuffle", Each(16, i => i % 5 == 4 ? (byte)0 : ba[15 - i]));
		short[] horizontalShorts = Expect("horizontal add", Each(8, i => i < 4 ? (short)(sa[i * 2] + sa[i * 2 + 1]) : (short)(sb[i * 2 - 8] + sb[i * 2 - 7])));
		int[] sign = Expect("sign", Each(4, i => ib[i] < 0 ? -ia[i] : (ib[i] == 0 ? 0 : ia[i])));
		byte[] align = Expect("align", Each(16, i => i < 11 ? bb[i + 5] : ba[i - 11]));
		short[] roundScale = Expect("round scale", Each(8, i => (short)((((sa[i] * sb[i]) >> 14) + 1) >> 1)));

		if (Sse3.IsSupported)
		{
			Check("Sse3.HorizontalAdd", horizontalAdd, Sse3.HorizontalAdd(Vector128.Create(fa), Vector128.Create(fb)));
			Check("Sse3.AddSubtract", addSubtract, Sse3.AddSubtract(Vector128.Create(fa), Vector128.Create(fb)));
			Check("Sse3.MoveAndDuplicate", duplicate, Sse3.MoveAndDuplicate(Vector128.Create(da)));
			Check("Sse3.MoveHighAndDuplicate", duplicateHigh, Sse3.MoveHighAndDuplicate(Vector128.Create(fa)));
		}

		if (Ssse3.IsSupported)
		{
			Vector128<byte> reverse = Vector128.Create((byte)15, 14, 13, 12, 0x80, 10, 9, 8, 7, 0xFF, 5, 4, 3, 2, 0x8F, 0);
			Check("Ssse3.Abs", abs, Ssse3.Abs(Vector128.Create(sa)));
			Check("Ssse3.Shuffle", shuffle, Ssse3.Shuffle(Vector128.Create(ba), reverse));
			Check("Ssse3.HorizontalAdd", horizontalShorts, Ssse3.HorizontalAdd(Vector128.Create(sa), Vector128.Create(sb)));
			Check("Ssse3.Sign", sign, Ssse3.Sign(Vector128.Create(ia), Vector128.Create(ib)));
			Check("Ssse3.AlignRight", align, Ssse3.AlignRight(Vector128.Create(ba), Vector128.Create(bb), 5));
			Check("Ssse3.MultiplyHighRoundScale", roundScale, Ssse3.MultiplyHighRoundScale(Vector128.Create(sa), Vector128.Create(sb)));
		}
	}

	private static void TestSse41()
	{
		Console.WriteLine("---- SSE4.1 and SSE4.2 ----");
		int[] min = Expect("min", Each(4, i => ia[i] < ib[i] ? ia[i] : ib[i]));
		uint[] max = Expect("max", Each(4, i => ua[i] > ub[i] ? ua[i] : ub[i]));
		int[] multiplyLow = Expect("multiply low", Each(4, i => ia[i] * ib[i]));
		long[] multiplyWide = Expect("multiply wide", Each(2, i => (long)ia[i * 2] * ib[i * 2]));
		long[] equal = Expect("equal", Each(2, i => (long)Mask(la[i] == lb[i])));
		short[] blend = Expect("blend", Each(8, i => ((0xA5 >> i) & 1) != 0 ? sb[i] : sa[i]));
		byte[] blendVariable = Expect("blend variable", Each(16, i => i % 3 == 0 ? bb[i] : ba[i]));
		long extract = Expect("extract", ia[2]);
		long extractByte = Expect("extract byte", ba[5]);
		long extractWide = Expect("extract wide", la[1]);
		long[] insertWide = Expect("insert wide", new[] { la[0], 99L });
		int[] insert = Expect("insert", new[] { ia[0], 99, ia[2], ia[3] });
		int[] widen = Expect("widen", Each(4, i => (int)sa[i]));
		long[] widenBytes = Expect("widen bytes", Each(2, i => (long)ba[i]));
		ushort[] pack = Expect("pack", Each(8, i => (ushort)Clamp(i < 4 ? ia[i] : ib[i - 4], 0, 65535)));
		bool testZero = Expect("test zero", (ia[0] & ib[0]) == 0 && (ia[1] & ib[1]) == 0 && (ia[2] & ib[2]) == 0 && (ia[3] & ib[3]) == 0);
		bool testZeroMask = Expect("test zero", true);
		float[] floor = Expect("floor", Each(4, i => MathF.Floor(fa[i])));
		float[] ceiling = Expect("ceiling", Each(4, i => MathF.Ceiling(fa[i])));
		float[] nearest = Expect("nearest", new[] { 2f, -2f, 0f, 100f });
		float[] towardZero = Expect("toward zero", new[] { 1f, -2f, 0f, 100f });
		double[] floorDoubles = Expect("floor", Each(2, i => Math.Floor(da[i])));
		ushort[] minimum = Expect("minimum", new ushort[] { 4, 5, 0, 0, 0, 0, 0, 0 });
		long[] greater = Expect("greater", Each(2, i => (long)Mask(la[i] > lb[i])));
		long crc = Expect("crc", Crc32C(Crc32C(Crc32C(0xFFFFFFFF, 0x31, 8), 0x3332, 16), 0x37363534, 32));
		long crcWide = Expect("crc", Crc32C(0xFFFFFFFF, 0x3837363534333231, 64));

		if (Sse41.IsSupported)
		{
			Vector128<int> a = Vector128.Create(ia);
			Vector128<int> b = Vector128.Create(ib);
			Vector128<float> f = Vector128.Create(fa);
			Check("Sse41.Min", min, Sse41.Min(a, b));
			Check("Sse41.Max", max, Sse41.Max(Vector128.Create(ua), Vector128.Create(ub)));
			Check("Sse41.MultiplyLow", multiplyLow, Sse41.MultiplyLow(a, b));
			Check("Sse41.Multiply", multiplyWide, Sse41.Multiply(a, b));
			Check("Sse41.CompareEqual", equal, Sse41.CompareEqual(Vector128.Create(la), Vector128.Create(lb)));
			Check("Sse41.Blend", blend, Sse41.Blend(Vector128.Create(sa), Vector128.Create(sb), 0xA5));
			Check("Sse41.BlendVariable", blendVariable, Sse41.BlendVariable(Vector128.Create(ba), Vector128.Create(bb),
				Vector128.Create((byte)0x80, 0, 0, 0xFF, 0, 0x7F, 0x80, 1, 2, 0xF0, 0, 0, 0x81, 0, 0, 0xC0)));
			Check("Sse41.Extract", extract, Sse41.Extract(a, 2));
			Check("Sse41.Extract", extractByte, Sse41.Extract(Vector128.Create(ba), 5));
			Check("Sse41.Insert", insert, Sse41.Insert(a, 99, 1));
			Check("Sse41.ConvertToVector128Int32", widen, Sse41.ConvertToVector128Int32(Vector128.Create(sa)));
			Check("Sse41.ConvertToVector128Int64", widenBytes, Sse41.ConvertToVector128Int64(Vector128.Create(ba)));
			Check("Sse41.PackUnsignedSaturate", pack, Sse41.PackUnsignedSaturate(a, b));
			Check("Sse41.TestZ", testZero, Sse41.TestZ(a, b));
			Check("Sse41.TestZ", testZeroMask, Sse41.TestZ(a, Vector128<int>.Zero));
			Check("Sse41.Floor", floor, Sse41.Floor(f));
			Check("Sse41.Ceiling", ceiling, Sse41.Ceiling(f));
			Check("Sse41.RoundToNearestInteger", nearest, Sse41.RoundToNearestInteger(f));
			Check("Sse41.RoundToZero", towardZero, Sse41.RoundToZero(f));
			Check("Sse41.Floor", floorDoubles, Sse41.Floor(Vector128.Create(da)));
			Check("Sse41.MinHorizontal", minimum, Sse41.MinHorizontal(Vector128.Create((ushort)9, 8, 7, 6, 5, 4, 10, 11)));
			if (Sse41.X64.IsSupported)
			{
				Check("Sse41.X64.Extract", extractWide, Sse41.X64.Extract(Vector128.Create(la), 1));
				Check("Sse41.X64.Insert", insertWide, Sse41.X64.Insert(Vector128.Create(la), 99L, 1));
			}
		}

		if (Sse42.IsSupported)
		{
			Check("Sse42.CompareGreaterThan", greater, Sse42.CompareGreaterThan(Vector128.Create(la), Vector128.Create(lb)));
			Check("Sse42.Crc32", crc, Sse42.Crc32(Sse42.Crc32(Sse42.Crc32(0xFFFFFFFF, (byte)0x31), (ushort)0x3332), 0x37363534u));
			if (Sse42.X64.IsSupported) Check("Sse42.X64.Crc32", crcWide, (long)Sse42.X64.Crc32(0xFFFFFFFFul, 0x3837363534333231ul));
		}
	}

	// ---- bit manipulation ----

	private static void TestBits()
	{
		Console.WriteLine("---- bit manipulation ----");
		uint[] values = { 0, 1, 0x80000000, 0x00F0F000, 0xFFFFFFFF, 12345678, 0x00010000 };
		ulong[] wide = { 0, 1, 0x8000000000000000, 0x00F0F00000000000, 0xFFFFFFFFFFFFFFFF, 1234567890123456789, 0x0000000100000000 };
		int[] popCount = Expect("pop count", Each(7, i => PopCount(values[i])));
		int[] popCountWide = Expect("pop count", Each(7, i => PopCount(wide[i])));
		int[] leading = Expect("leading zeros", Each(7, i => LeadingZeros(values[i], 32)));
		int[] leadingWide = Expect("leading zeros", Each(7, i => LeadingZeros(wide[i], 64)));
		int[] trailing = Expect("trailing zeros", Each(7, i => TrailingZeros(values[i], 32)));
		int[] trailingWide = Expect("trailing zeros", Each(7, i => TrailingZeros(wide[i], 64)));
		uint[] andNot = Expect("and not", Each(7, i => ~values[i] & 0x0FF0FF0Fu));
		uint[] lowest = Expect("lowest bit", Each(7, i => values[i] & (0 - values[i])));
		uint[] reset = Expect("reset lowest", Each(7, i => values[i] & (values[i] - 1)));
		uint[] upTo = Expect("up to lowest", Each(7, i => values[i] ^ (values[i] - 1)));
		uint[] field = Expect("bit field", Each(7, i => (values[i] >> 12) & 0xFF));
		ulong[] lowestWide = Expect("lowest bit", Each(7, i => wide[i] & (0 - wide[i])));
		uint[] zeroHigh = Expect("zero high", Each(7, i => values[i] & 0x000FFFFF));
		uint[] deposit = Expect("deposit", Each(7, i => (uint)Deposit(values[i], 0x0F0F00F0)));
		uint[] extract = Expect("extract", Each(7, i => (uint)Extract(values[i], 0x0FF000F0)));
		ulong[] depositWide = Expect("deposit", Each(7, i => Deposit(wide[i], 0xFF00000000F0000F)));
		ulong[] extractWide = Expect("extract", Each(7, i => Extract(wide[i], 0xFF00F00000F0000F)));

		for (int i = 0; i < values.Length; i++)
		{
			if (Popcnt.IsSupported) Check("Popcnt.PopCount", popCount[i], Popcnt.PopCount(values[i]));
			if (Popcnt.X64.IsSupported) Check("Popcnt.X64.PopCount", popCountWide[i], (long)Popcnt.X64.PopCount(wide[i]));
			if (Lzcnt.IsSupported) Check("Lzcnt.LeadingZeroCount", leading[i], Lzcnt.LeadingZeroCount(values[i]));
			if (Lzcnt.X64.IsSupported) Check("Lzcnt.X64.LeadingZeroCount", leadingWide[i], (long)Lzcnt.X64.LeadingZeroCount(wide[i]));
			if (Bmi1.IsSupported)
			{
				Check("Bmi1.TrailingZeroCount", trailing[i], Bmi1.TrailingZeroCount(values[i]));
				Check("Bmi1.AndNot", andNot[i], Bmi1.AndNot(values[i], 0x0FF0FF0Fu));
				Check("Bmi1.ExtractLowestSetBit", lowest[i], Bmi1.ExtractLowestSetBit(values[i]));
				Check("Bmi1.ResetLowestSetBit", reset[i], Bmi1.ResetLowestSetBit(values[i]));
				Check("Bmi1.GetMaskUpToLowestSetBit", upTo[i], Bmi1.GetMaskUpToLowestSetBit(values[i]));
				Check("Bmi1.BitFieldExtract", field[i], Bmi1.BitFieldExtract(values[i], 12, 8));
			}
			if (Bmi1.X64.IsSupported)
			{
				Check("Bmi1.X64.TrailingZeroCount", trailingWide[i], (long)Bmi1.X64.TrailingZeroCount(wide[i]));
				Check("Bmi1.X64.ExtractLowestSetBit", (long)lowestWide[i], (long)Bmi1.X64.ExtractLowestSetBit(wide[i]));
			}
			if (Bmi2.IsSupported)
			{
				Check("Bmi2.ZeroHighBits", zeroHigh[i], Bmi2.ZeroHighBits(values[i], 20));
				Check("Bmi2.ParallelBitDeposit", deposit[i], Bmi2.ParallelBitDeposit(values[i], 0x0F0F00F0));
				Check("Bmi2.ParallelBitExtract", extract[i], Bmi2.ParallelBitExtract(values[i], 0x0FF000F0));
			}
			if (Bmi2.X64.IsSupported)
			{
				Check("Bmi2.X64.ParallelBitDeposit", (long)depositWide[i], (long)Bmi2.X64.ParallelBitDeposit(wide[i], 0xFF00000000F0000F));
				Check("Bmi2.X64.ParallelBitExtract", (long)extractWide[i], (long)Bmi2.X64.ParallelBitExtract(wide[i], 0xFF00F00000F0000F));
			}
		}
	}

	// ---- AVX, AVX2 and FMA: 256 bit vectors ----

	private static void TestAvx()
	{
		Console.WriteLine("---- AVX ----");
		float[] add = Expect("add", Each(8, i => fa[i] + fb[i]));
		float[] multiply = Expect("multiply", Each(8, i => fa[i] * fb[i]));
		float[] divide = Expect("divide", Each(8, i => fa[i] / fb[i]));
		float[] sqrt = Expect("sqrt", Each(8, i => MathF.Sqrt(fb[i] < 0 ? -fb[i] : fb[i])));
		float[] min = Expect("min", Each(8, i => fa[i] < fb[i] ? fa[i] : fb[i]));
		double[] max = Expect("max", Each(4, i => da[i] > db[i] ? da[i] : db[i]));
		int[] less = Expect("less", Each(8, i => Mask(fa[i] < fb[i])));
		int[] notEqual = Expect("not equal", Each(8, i => Mask(fa[i] != fb[i])));
		long[] greater = Expect("greater", Each(4, i => (long)Mask(da[i] > db[i])));
		int signBits = 0;
		for (int i = 0; i < 8; i++) signBits |= fa[i] < 0 ? 1 << i : 0;
		long signs = Expect("signs", signBits);
		float[] blend = Expect("blend", Each(8, i => ((0x5A >> i) & 1) != 0 ? fb[i] : fa[i]));
		float[] blendVariable = Expect("blend variable", Each(8, i => fb[i] < 0 ? fb[i] : fa[i]));
		float[] horizontal = Expect("horizontal add", new[] { fa[0] + fa[1], fa[2] + fa[3], fb[0] + fb[1], fb[2] + fb[3], fa[4] + fa[5], fa[6] + fa[7], fb[4] + fb[5], fb[6] + fb[7] });
		float[] permute = Expect("permute", Each(8, i => fa[(i & 4) + 3 - (i & 3)]));
		float[] permuteHalves = Expect("permute halves", Each(8, i => i < 4 ? fa[i + 4] : fb[i - 4]));
		float[] shuffle = Expect("shuffle", Each(8, i => (i & 3) < 2 ? fa[(i & 4) + 3 - (i & 3)] : fb[(i & 4) + 3 - (i & 3)]));
		float[] unpack = Expect("unpack low", Each(8, i => i % 2 == 0 ? fa[(i & 4) + (i & 3) / 2] : fb[(i & 4) + (i & 3) / 2]));
		float[] upper = Expect("upper", Each(4, i => fa[i + 4]));
		float[] inserted = Expect("inserted", Each(8, i => i < 4 ? fa[i] : fb[i - 4]));
		float[] broadcast = Expect("broadcast", Each(8, i => fa[3]));
		float[] even = Expect("even", Each(8, i => fa[i & ~1]));
		float[] floor = Expect("floor", Each(8, i => MathF.Floor(fa[i])));
		double[] nearest = Expect("nearest", new[] { 2.0, -2.0, 1e100, -0.0 });
		int[] toInt = Expect("to int", new[] { 0, 4, -1, 0, 0, 7, 2, 3 });
		int[] truncated = Expect("truncated", new[] { 0, 4, -1, 0, 0, 7, 2, 3 });
		float[] toFloat = Expect("to float", Each(8, i => (float)ia[i]));
		double[] toDouble = Expect("to double", Each(4, i => (double)ia[i]));
		double[] widened = Expect("widened", Each(4, i => (double)fa[i]));
		float[] narrowed = Expect("narrowed", Each(4, i => (float)db[i]));
		bool testZero = Expect("test zero", false);
		double[] stored = Expect("stored", Each(6, i => i == 0 || i == 5 ? 0.0 : da[i - 1] - db[i - 1]));

		if (!Avx.IsSupported) return;

		Vector256<float> a = Vector256.Create(fa);
		Vector256<float> b = Vector256.Create(fb);
		Vector256<double> d = Vector256.Create(da);
		Vector256<double> e = Vector256.Create(db);
		Check("Avx.Add", add, Avx.Add(a, b));
		Check("Avx.Subtract", Each(8, i => fa[i] + fb[i] - fb[i]), Avx.Subtract(Avx.Add(a, b), b));
		Check("Avx.Multiply", multiply, Avx.Multiply(a, b));
		Check("Avx.Divide", divide, Avx.Divide(a, b));
		Check("Avx.Sqrt", sqrt, Avx.Sqrt(Avx.And(b, Vector256.Create(0x7FFFFFFF).AsSingle())));
		Check("Avx.Min", min, Avx.Min(a, b));
		Check("Avx.Max", max, Avx.Max(d, e));
		Check("Avx.Compare", less, Avx.Compare(a, b, FloatComparisonMode.OrderedLessThanNonSignaling).AsInt32());
		Check("Avx.CompareLessThan", less, Avx.CompareLessThan(a, b).AsInt32());
		Check("Avx.CompareNotEqual", notEqual, Avx.CompareNotEqual(a, b).AsInt32());
		Check("Avx.CompareGreaterThan", greater, Avx.CompareGreaterThan(d, e).AsInt64());
		Check("Avx.Compare", Each(4, i => less[i]), Avx.Compare(a.GetLower(), b.GetLower(), FloatComparisonMode.OrderedLessThanSignaling).AsInt32());
		Check("Avx.MoveMask", signs, Avx.MoveMask(a));
		Check("Avx.Blend", blend, Avx.Blend(a, b, 0x5A));
		Check("Avx.BlendVariable", blendVariable, Avx.BlendVariable(a, b, b));
		Check("Avx.HorizontalAdd", horizontal, Avx.HorizontalAdd(a, b));
		Check("Avx.Permute", permute, Avx.Permute(a, 0x1B));
		Check("Avx.Permute2x128", permuteHalves, Avx.Permute2x128(a, b, 0x21));
		Check("Avx.Shuffle", shuffle, Avx.Shuffle(a, b, 0x1B));
		Check("Avx.UnpackLow", unpack, Avx.UnpackLow(a, b));
		Check("Avx.ExtractVector128", upper, Avx.ExtractVector128(a, 1));
		Check("Avx.InsertVector128", inserted, Avx.InsertVector128(a, b.GetLower(), 1));
		Check("Avx.DuplicateEvenIndexed", even, Avx.DuplicateEvenIndexed(a));
		Check("Avx.Floor", floor, Avx.Floor(a));
		Check("Avx.RoundToNearestInteger", nearest, Avx.RoundToNearestInteger(d));
		Check("Avx.ConvertToVector256Int32", toInt, Avx.ConvertToVector256Int32(b));
		Check("Avx.ConvertToVector256Int32WithTruncation", truncated, Avx.ConvertToVector256Int32WithTruncation(b));
		Check("Avx.ConvertToVector256Single", toFloat, Avx.ConvertToVector256Single(Vector256.Create(ia)));
		Check("Avx.ConvertToVector256Double", toDouble, Avx.ConvertToVector256Double(Vector128.Create(ia)));
		Check("Avx.ConvertToVector256Double", widened, Avx.ConvertToVector256Double(Vector128.Create(fa)));
		Check("Avx.ConvertToVector128Single", narrowed, Avx.ConvertToVector128Single(e));
		Check("Avx.TestZ", testZero, Avx.TestZ(a, a));
		Check("Avx.Xor/Or/AndNot", fa, Avx.Or(Avx.Xor(a, a), Avx.AndNot(Avx.Xor(a, a), a)));

		double[] memory = new double[6];
		fixed (float* source = fa)
		fixed (double* left = da)
		fixed (double* right = db)
		fixed (double* destination = memory)
		{
			Check("Avx.BroadcastScalarToVector256", broadcast, Avx.BroadcastScalarToVector256(source + 3));
			Avx.Store(destination + 1, Avx.Subtract(Avx.LoadVector256(left), Avx.LoadVector256(right)));
		}
		Check("Avx.Store", stored, Vector256.Create(memory));
		Check("Avx.Store", Each(2, i => stored[i + 4]), Vector128.Create(memory, 4));
	}

	private static void TestAvx2()
	{
		Console.WriteLine("---- AVX2 ----");
		int[] add = Expect("add", Each(8, i => ia[i] + ib[i]));
		byte[] addSaturate = Expect("add saturate", Each(32, i => (byte)Clamp(ba[i] + bb[i], 0, 255)));
		short[] subtract = Expect("subtract", Each(16, i => (short)(sa[i] - sb[i])));
		int[] multiplyLow = Expect("multiply low", Each(8, i => ia[i] * ib[i]));
		uint[] abs = Expect("abs", Each(8, i => (uint)(ia[i] < 0 ? -ia[i] : ia[i])));
		short[] min = Expect("min", Each(16, i => sa[i] < sb[i] ? sa[i] : sb[i]));
		uint[] max = Expect("max", Each(8, i => ua[i] > ub[i] ? ua[i] : ub[i]));
		long[] equal = Expect("equal", Each(4, i => (long)Mask(la[i] == lb[i])));
		int[] greater = Expect("greater", Each(8, i => Mask(ia[i] > ib[i])));
		int[] andNot = Expect("and not", Each(8, i => ~ia[i] & ib[i]));
		int[] shiftLeft = Expect("shift left", Each(8, i => ia[i] << 3));
		short[] shiftRight = Expect("shift right", Each(16, i => (short)(sa[i] >> 2)));
		uint[] shiftVariable = Expect("shift variable", Each(8, i => ub[i] > 31 ? 0u : ua[i] << (int)ub[i]));
		uint[] shiftRightVariable = Expect("shift variable", Each(8, i => ub[i] > 31 ? 0u : ua[i] >> (int)ub[i]));
		int[] shiftNarrow = Expect("shift variable", Each(4, i => ub[i] > 31 ? 0 : ia[i] << (int)ub[i]));
		int[] shuffle = Expect("shuffle", Each(8, i => ia[(i & 4) + 3 - (i & 3)]));
		byte[] shuffleBytes = Expect("shuffle bytes", Each(32, i => (i & 15) % 5 == 4 ? (byte)0 : ba[(i & 16) + 15 - (i & 15)]));
		long[] permute = Expect("permute", new[] { la[3], la[2], la[1], la[0] });
		int[] permuteVariable = Expect("permute variable", new[] { ia[7], ia[0], ia[6], ia[1], ia[5], ia[2], ia[4], ia[3] });
		int[] permuteHalves = Expect("permute halves", Each(8, i => i < 4 ? ia[i + 4] : ib[i - 4]));
		int[] unpack = Expect("unpack high", Each(8, i => i % 2 == 0 ? ia[(i & 4) + 2 + (i & 3) / 2] : ib[(i & 4) + 2 + (i & 3) / 2]));
		sbyte[] pack = Expect("pack", Each(32, i => (sbyte)Clamp((i & 15) < 8 ? sa[(i & 16) / 2 + (i & 7)] : sb[(i & 16) / 2 + (i & 7)], sbyte.MinValue, sbyte.MaxValue)));
		long moveMask = Expect("move mask", (long)(uint)(MoveMask(ba, 0, 16) | (MoveMask(ba, 16, 16) << 16)));
		int[] blend = Expect("blend", Each(8, i => ((0x5A >> i) & 1) != 0 ? ib[i] : ia[i]));
		ushort[] differences = Expect("differences", Each(16, i => i % 4 != 0 ? (ushort)0 : (ushort)SumOfDifferences(i * 2)));
		int[] multiplyAdd = Expect("multiply add", Each(8, i => sa[i * 2] * sb[i * 2] + sa[i * 2 + 1] * sb[i * 2 + 1]));
		int[] widen = Expect("widen", Each(8, i => (int)sa[i]));
		long[] widenInts = Expect("widen", Each(4, i => (long)ia[i]));
		int[] upper = Expect("upper", Each(4, i => ia[i + 4]));
		int[] broadcast = Expect("broadcast", Each(8, i => ia[0]));
		int[] horizontal = Expect("horizontal add", new[] { ia[0] + ia[1], ia[2] + ia[3], ib[0] + ib[1], ib[2] + ib[3], ia[4] + ia[5], ia[6] + ia[7], ib[4] + ib[5], ib[6] + ib[7] });
		byte[] average = Expect("average", Each(32, i => (byte)((ba[i] + bb[i] + 1) >> 1)));
		int total = 0;
		for (int i = 0; i < 8; i++) total += ia[i] + ib[i];
		long sum = Expect("sum", total);

		if (!Avx2.IsSupported) return;

		Vector256<int> a = Vector256.Create(ia);
		Vector256<int> b = Vector256.Create(ib);
		Vector256<short> s = Vector256.Create(sa);
		Vector256<short> t = Vector256.Create(sb);
		Vector256<byte> x = Vector256.Create(ba);
		Vector256<byte> y = Vector256.Create(bb);
		Check("Avx2.Add", add, Avx2.Add(a, b));
		Check("Avx2.AddSaturate", addSaturate, Avx2.AddSaturate(x, y));
		Check("Avx2.Subtract", subtract, Avx2.Subtract(s, t));
		Check("Avx2.MultiplyLow", multiplyLow, Avx2.MultiplyLow(a, b));
		Check("Avx2.Abs", abs, Avx2.Abs(a));
		Check("Avx2.Min", min, Avx2.Min(s, t));
		Check("Avx2.Max", max, Avx2.Max(Vector256.Create(ua), Vector256.Create(ub)));
		Check("Avx2.CompareEqual", equal, Avx2.CompareEqual(Vector256.Create(la), Vector256.Create(lb)));
		Check("Avx2.CompareGreaterThan", greater, Avx2.CompareGreaterThan(a, b));
		Check("Avx2.AndNot", andNot, Avx2.AndNot(a, b));
		Check("Avx2.And/Or/Xor", andNot, Avx2.And(Avx2.Xor(a, Vector256.Create(-1)), Avx2.Or(b, Vector256<int>.Zero)));
		Check("Avx2.ShiftLeftLogical", shiftLeft, Avx2.ShiftLeftLogical(a, 3));
		Check("Avx2.ShiftRightArithmetic", shiftRight, Avx2.ShiftRightArithmetic(s, 2));
		Check("Avx2.ShiftLeftLogicalVariable", shiftVariable, Avx2.ShiftLeftLogicalVariable(Vector256.Create(ua), Vector256.Create(ub)));
		Check("Avx2.ShiftRightLogicalVariable", shiftRightVariable, Avx2.ShiftRightLogicalVariable(Vector256.Create(ua), Vector256.Create(ub)));
		Check("Avx2.ShiftLeftLogicalVariable", shiftNarrow, Avx2.ShiftLeftLogicalVariable(Vector128.Create(ia), Vector128.Create(ub)));
		Check("Avx2.Shuffle", shuffle, Avx2.Shuffle(a, 0x1B));
		Check("Avx2.Shuffle", shuffleBytes, Avx2.Shuffle(x, Vector256.Create(
			(byte)15, 14, 13, 12, 0x80, 10, 9, 8, 7, 0xFF, 5, 4, 3, 2, 0x8F, 0, 15, 14, 13, 12, 0x80, 10, 9, 8, 7, 0xFF, 5, 4, 3, 2, 0x8F, 0)));
		Check("Avx2.Permute4x64", permute, Avx2.Permute4x64(Vector256.Create(la), 0x1B));
		Check("Avx2.PermuteVar8x32", permuteVariable, Avx2.PermuteVar8x32(a, Vector256.Create(7, 0, 6, 1, 5, 2, 4, 3)));
		Check("Avx2.Permute2x128", permuteHalves, Avx2.Permute2x128(a, b, 0x21));
		Check("Avx2.UnpackHigh", unpack, Avx2.UnpackHigh(a, b));
		Check("Avx2.PackSignedSaturate", pack, Avx2.PackSignedSaturate(s, t));
		Check("Avx2.MoveMask", moveMask, (long)(uint)Avx2.MoveMask(x));
		Check("Avx2.Blend", blend, Avx2.Blend(a, b, 0x5A));
		Check("Avx2.BlendVariable", blend, Avx2.BlendVariable(a, b, Vector256.Create(0, -1, 0, -1, -1, 0, -1, 0)));
		Check("Avx2.SumAbsoluteDifferences", differences, Avx2.SumAbsoluteDifferences(x, y));
		Check("Avx2.MultiplyAddAdjacent", multiplyAdd, Avx2.MultiplyAddAdjacent(s, t));
		Check("Avx2.ConvertToVector256Int32", widen, Avx2.ConvertToVector256Int32(Vector128.Create(sa)));
		Check("Avx2.ConvertToVector256Int64", widenInts, Avx2.ConvertToVector256Int64(Vector128.Create(ia)));
		Check("Avx2.ExtractVector128", upper, Avx2.ExtractVector128(a, 1));
		Check("Avx2.InsertVector128", permuteHalves, Avx2.InsertVector128(Avx2.Permute2x128(a, a, 0x01), b.GetLower(), 1));
		Check("Avx2.BroadcastScalarToVector256", broadcast, Avx2.BroadcastScalarToVector256(a.GetLower()));
		Check("Avx2.HorizontalAdd", horizontal, Avx2.HorizontalAdd(a, b));
		Check("Avx2.Average", average, Avx2.Average(x, y));

		// the sum of an array, the way it is written with intrinsics
		Vector256<int> accumulator = Vector256<int>.Zero;
		fixed (int* left = ia)
		fixed (int* right = ib)
		{
			accumulator = Avx2.Add(accumulator, Avx.LoadVector256(left));
			accumulator = Avx2.Add(accumulator, Avx.LoadVector256(right));
		}
		Vector128<int> half = Sse2.Add(accumulator.GetLower(), Avx2.ExtractVector128(accumulator, 1));
		half = Sse2.Add(half, Sse2.Shuffle(half, 0x4E));
		half = Sse2.Add(half, Sse2.Shuffle(half, 0xB1));
		Check("sum", sum, Sse2.ConvertToInt32(half));
	}

	private static void TestFma()
	{
		Console.WriteLine("---- FMA ----");
		// small whole numbers: the products are exact, so fused and separate operations give the same
		float[] x = { 1, 2, 3, 4, -5, 6, -7, 8 };
		float[] y = { 3, -3, 5, 0.5f, 2, 2, 2, 0.25f };
		float[] z = { 10, 20, -30, 40, 50, -60, 70, 80 };
		float[] multiplyAdd = Expect("multiply add", Each(8, i => x[i] * y[i] + z[i]));
		float[] multiplySubtract = Expect("multiply subtract", Each(8, i => x[i] * y[i] - z[i]));
		float[] negated = Expect("negated", Each(8, i => -(x[i] * y[i]) + z[i]));
		double[] wide = Expect("multiply add", Each(4, i => da[i] * 2.0 + db[i]));

		if (!Fma.IsSupported) return;

		Check("Fma.MultiplyAdd", multiplyAdd, Fma.MultiplyAdd(Vector256.Create(x), Vector256.Create(y), Vector256.Create(z)));
		Check("Fma.MultiplyAdd", multiplyAdd, Fma.MultiplyAdd(Vector128.Create(x), Vector128.Create(y), Vector128.Create(z)));
		Check("Fma.MultiplySubtract", multiplySubtract, Fma.MultiplySubtract(Vector256.Create(x), Vector256.Create(y), Vector256.Create(z)));
		Check("Fma.MultiplyAddNegated", negated, Fma.MultiplyAddNegated(Vector256.Create(x), Vector256.Create(y), Vector256.Create(z)));
		Check("Fma.MultiplyAdd", wide, Fma.MultiplyAdd(Vector256.Create(da), Vector256.Create(2.0), Vector256.Create(db)));
	}

	// ---- AVX-512 ----

	// 512 bits of each element type, made from the values above
	private static readonly int[] wi = Each(16, i => ia[i % 8] + i / 8 * 1000003);
	private static readonly int[] wj = Each(16, i => ib[i % 8] - i / 8 * 7);
	private static readonly uint[] wu = Each(16, i => ua[i % 8] ^ (uint)(i / 8 * 0x55AA));
	private static readonly uint[] wv = Each(16, i => ub[(i + 3) % 8] + (uint)(i / 8));
	private static readonly long[] wl = Each(8, i => la[i % 4] ^ (i / 4 * 0x123456789L));
	private static readonly long[] wm = Each(8, i => lb[i % 4] * (i / 4 + 1));
	private static readonly float[] wf = Each(16, i => fa[i % 8] * (i / 8 + 1));
	private static readonly float[] wg = Each(16, i => fb[i % 8] - i / 8);
	private static readonly double[] wd = Each(8, i => da[i % 4] + i / 4 * 0.75);
	private static readonly double[] we = Each(8, i => db[i % 4] * (1 - i / 4 * 3));
	private static readonly double[] wx = Each(8, i => we[i] * 2.5);
	private static readonly short[] ws = Each(32, i => (short)(sa[i % 16] + i / 16 * 321));
	private static readonly short[] wt = Each(32, i => (short)(sb[(i + 7) % 16] - i / 16 * 5));
	private static readonly byte[] wb = Each(64, i => i == 3 ? (byte)255 : (i == 4 ? (byte)0 : (byte)(i * 37 + 11)));
	private static readonly byte[] wc = Each(64, i => i == 3 ? (byte)255 : (i % 9 == 0 ? wb[i] : (byte)(255 - i * 13)));

	private static T[] First<T>(T[] values, int count) => Each(count, i => values[i]);

	/// <summary>Rounds to the nearest whole number and halves to the even one, as the instructions do.</summary>
	private static double RoundEven(double value)
	{
		double whole = Math.Floor(value);
		double rest = value - whole;
		if (rest > 0.5 || (rest == 0.5 && whole % 2 != 0)) whole += 1;
		return whole;
	}

	private static void TestAvx512F()
	{
		Console.WriteLine("---- AVX-512 F ----");
		int[] add = Expect("add", Each(16, i => wi[i] + wj[i]));
		long[] subtract = Expect("subtract", Each(8, i => wl[i] - wm[i]));
		int[] multiplyLow = Expect("multiply low", Each(16, i => wi[i] * wj[i]));
		long[] multiplyWide = Expect("multiply wide", Each(8, i => (long)wi[i * 2] * wj[i * 2]));
		ulong[] abs = Expect("abs", Each(8, i => (ulong)(wl[i] < 0 ? -wl[i] : wl[i])));
		long[] min = Expect("min", Each(8, i => wl[i] < wm[i] ? wl[i] : wm[i]));
		uint[] max = Expect("max", Each(16, i => wu[i] > wv[i] ? wu[i] : wv[i]));
		int[] andNot = Expect("and not", Each(16, i => ~wi[i] & wj[i]));
		int[] equal = Expect("equal", Each(16, i => Mask(wi[i] == wj[i])));
		int[] greater = Expect("greater", Each(16, i => Mask(wi[i] > wj[i])));
		int[] lessOrEqual = Expect("less or equal", Each(16, i => Mask(wi[i] <= wj[i])));
		uint[] less = Expect("less", Each(16, i => (uint)Mask(wu[i] < wv[i])));
		long[] greaterOrEqual = Expect("greater or equal", Each(8, i => (long)Mask(wl[i] >= wm[i])));
		ulong[] notEqual = Expect("not equal", Each(8, i => (ulong)(long)Mask(wl[i] != wm[i])));
		int[] blend = Expect("blend", Each(16, i => i % 3 == 0 ? wj[i] : wi[i]));
		long[] blendWide = Expect("blend", Each(8, i => i % 3 == 0 ? wm[i] : wl[i]));
		int[] shiftLeft = Expect("shift left", Each(16, i => wi[i] << 3));
		long[] shiftRight = Expect("shift right", Each(8, i => wl[i] >> 2));
		uint[] shiftByVector = Expect("shift by vector", Each(16, i => wu[i] >> 5));
		uint[] shiftVariable = Expect("shift variable", Each(16, i => wv[i] > 31 ? 0u : wu[i] << (int)wv[i]));
		long[] shiftWideVariable = Expect("shift variable", Each(8, i => wl[i] >> (i * 9)));
		int[] rotate = Expect("rotate", Each(16, i => (wi[i] << 5) | (int)((uint)wi[i] >> 27)));
		uint[] rotateVariable = Expect("rotate variable", Each(16, i => (wu[i] >> (i * 2)) | (wu[i] << (32 - i * 2))));
		int[] shuffle = Expect("shuffle", Each(16, i => wi[(i & 12) + 3 - (i & 3)]));
		int[] shuffleLanes = Expect("shuffle lanes", Each(16, i => i < 8 ? wi[(i < 4 ? 12 : 8) + (i & 3)] : wj[(i < 12 ? 4 : 0) + (i & 3)]));
		long[] permute = Expect("permute", Each(8, i => wl[(i & 4) + 3 - (i & 3)]));
		int[] permuteVariable = Expect("permute variable", Each(16, i => wi[(i * 7 + 3) & 15]));
		long[] permuteWide = Expect("permute variable", Each(8, i => wl[7 - i]));
		int[] permuteTwo = Expect("permute two", Each(16, i => i % 2 == 0 ? wi[15 - i] : wj[i]));
		long[] permuteTwoWide = Expect("permute two", Each(8, i => i < 4 ? wm[i + 4] : wl[i - 4]));
		int[] select = Expect("select", Each(16, i => (wi[i] & wj[i]) | (~wi[i] & add[i])));
		int[] parity = Expect("parity", Each(16, i => wi[i] ^ wj[i] ^ add[i]));
		int[] align = Expect("align", Each(16, i => i + 3 < 16 ? wj[i + 3] : wi[i + 3 - 16]));
		long[] alignWide = Expect("align", Each(8, i => i + 5 < 8 ? wm[i + 5] : wl[i + 5 - 8]));
		int[] unpackLow = Expect("unpack low", Each(16, i => i % 2 == 0 ? wi[(i & 12) + (i & 3) / 2] : wj[(i & 12) + (i & 3) / 2]));
		long[] unpackHigh = Expect("unpack high", Each(8, i => i % 2 == 0 ? wl[(i & 6) + 1] : wm[(i & 6) + 1]));
		int[] broadcast = Expect("broadcast", Each(16, i => wi[0]));
		int[] widen = Expect("widen", Each(16, i => (int)ws[i]));
		long[] widenInts = Expect("widen", Each(8, i => (long)wi[i]));
		ulong[] widenUnsigned = Expect("widen", Each(8, i => (ulong)wu[i]));
		int[] widenBytes = Expect("widen", Each(16, i => (int)wb[i]));
		int[] narrow = Expect("narrow", Each(8, i => (int)wl[i]));
		int[] narrowSaturate = Expect("narrow saturate", Each(8, i => wl[i] > int.MaxValue ? int.MaxValue : (wl[i] < int.MinValue ? int.MinValue : (int)wl[i])));
		short[] narrowShorts = Expect("narrow", Each(16, i => (short)wi[i]));
		byte[] narrowBytes = Expect("narrow", Each(16, i => (byte)wi[i]));
		byte[] narrowUnsigned = Expect("narrow saturate", Each(16, i => wu[i] > 255 ? (byte)255 : (byte)wu[i]));
		int[] quarter = Expect("extract", Each(4, i => wi[8 + i]));
		int[] upper = Expect("extract", Each(8, i => wi[8 + i]));
		long[] upperWide = Expect("extract", Each(4, i => wl[4 + i]));
		int[] inserted = Expect("insert", Each(16, i => i >= 4 && i < 8 ? wj[i - 4] : wi[i]));
		long[] insertedWide = Expect("insert", Each(8, i => i < 4 ? wm[i] : wl[i]));
		int[] stored = Expect("stored", Each(18, i => i == 0 || i == 17 ? 0 : wi[i - 1] - wj[i - 1]));

		if (!Avx512F.IsSupported) return;

		Vector512<int> a = Vector512.Create(wi);
		Vector512<int> b = Vector512.Create(wj);
		Vector512<int> c = Vector512.Create(add);
		Vector512<uint> u = Vector512.Create(wu);
		Vector512<uint> v = Vector512.Create(wv);
		Vector512<long> l = Vector512.Create(wl);
		Vector512<long> m = Vector512.Create(wm);
		Check("Avx512F.Add", add, Avx512F.Add(a, b));
		Check("Avx512F.Subtract", subtract, Avx512F.Subtract(l, m));
		Check("Avx512F.MultiplyLow", multiplyLow, Avx512F.MultiplyLow(a, b));
		Check("Avx512F.Multiply", multiplyWide, Avx512F.Multiply(a, b));
		Check("Avx512F.Abs", abs, Avx512F.Abs(l));
		Check("Avx512F.Min", min, Avx512F.Min(l, m));
		Check("Avx512F.Max", max, Avx512F.Max(u, v));
		Check("Avx512F.AndNot", andNot, Avx512F.AndNot(a, b));
		Check("Avx512F.And/Or/Xor", andNot, Avx512F.And(Avx512F.Xor(a, Vector512.Create(-1)), Avx512F.Or(b, Vector512<int>.Zero)));
		Check("Avx512F.CompareEqual", equal, Avx512F.CompareEqual(a, b));
		Check("Avx512F.CompareGreaterThan", greater, Avx512F.CompareGreaterThan(a, b));
		Check("Avx512F.CompareLessThanOrEqual", lessOrEqual, Avx512F.CompareLessThanOrEqual(a, b));
		Check("Avx512F.CompareLessThan", less, Avx512F.CompareLessThan(u, v));
		Check("Avx512F.CompareGreaterThanOrEqual", greaterOrEqual, Avx512F.CompareGreaterThanOrEqual(l, m));
		Check("Avx512F.CompareNotEqual", notEqual, Avx512F.CompareNotEqual(l.AsUInt64(), m.AsUInt64()));
		Check("Avx512F.BlendVariable", blend, Avx512F.BlendVariable(a, b, Vector512.Create(Each(16, i => Mask(i % 3 == 0)))));
		Check("Avx512F.BlendVariable", blendWide, Avx512F.BlendVariable(l, m, Vector512.Create(Each(8, i => (long)Mask(i % 3 == 0)))));
		Check("Avx512F.ShiftLeftLogical", shiftLeft, Avx512F.ShiftLeftLogical(a, 3));
		Check("Avx512F.ShiftRightArithmetic", shiftRight, Avx512F.ShiftRightArithmetic(l, 2));
		Check("Avx512F.ShiftRightLogical", shiftByVector, Avx512F.ShiftRightLogical(u, Vector128.CreateScalar(5u)));
		Check("Avx512F.ShiftLeftLogicalVariable", shiftVariable, Avx512F.ShiftLeftLogicalVariable(u, v));
		Check("Avx512F.ShiftRightArithmeticVariable", shiftWideVariable, Avx512F.ShiftRightArithmeticVariable(l, Vector512.Create(Each(8, i => (ulong)(i * 9)))));
		Check("Avx512F.RotateLeft", rotate, Avx512F.RotateLeft(a, 5));
		Check("Avx512F.RotateRightVariable", rotateVariable, Avx512F.RotateRightVariable(u, Vector512.Create(Each(16, i => (uint)(i * 2)))));
		Check("Avx512F.Shuffle", shuffle, Avx512F.Shuffle(a, 0x1B));
		Check("Avx512F.Shuffle4x128", shuffleLanes, Avx512F.Shuffle4x128(a, b, 0x1B));
		Check("Avx512F.Permute4x64", permute, Avx512F.Permute4x64(l, 0x1B));
		Check("Avx512F.PermuteVar16x32", permuteVariable, Avx512F.PermuteVar16x32(a, Vector512.Create(Each(16, i => (i * 7 + 3) & 15))));
		Check("Avx512F.PermuteVar8x64", permuteWide, Avx512F.PermuteVar8x64(l, Vector512.Create(Each(8, i => 7L - i))));
		Check("Avx512F.PermuteVar16x32x2", permuteTwo, Avx512F.PermuteVar16x32x2(a, Vector512.Create(Each(16, i => i % 2 == 0 ? 15 - i : 16 + i)), b));
		Check("Avx512F.PermuteVar8x64x2", permuteTwoWide, Avx512F.PermuteVar8x64x2(l, Vector512.Create(Each(8, i => i < 4 ? 12L + i : i - 4L)), m));
		Check("Avx512F.TernaryLogic", select, Avx512F.TernaryLogic(a, b, c, 0xCA));
		Check("Avx512F.TernaryLogic", parity, Avx512F.TernaryLogic(a, b, c, 0x96));
		Check("Avx512F.AlignRight32", align, Avx512F.AlignRight32(a, b, 3));
		Check("Avx512F.AlignRight64", alignWide, Avx512F.AlignRight64(l, m, 5));
		Check("Avx512F.UnpackLow", unpackLow, Avx512F.UnpackLow(a, b));
		Check("Avx512F.UnpackHigh", unpackHigh, Avx512F.UnpackHigh(l, m));
		Check("Avx512F.BroadcastScalarToVector512", broadcast, Avx512F.BroadcastScalarToVector512(Vector128.Create(wi)));
		Check("Avx512F.ConvertToVector512Int32", widen, Avx512F.ConvertToVector512Int32(Vector256.Create(ws)));
		Check("Avx512F.ConvertToVector512Int64", widenInts, Avx512F.ConvertToVector512Int64(Vector256.Create(wi)));
		Check("Avx512F.ConvertToVector512UInt64", widenUnsigned, Avx512F.ConvertToVector512UInt64(Vector256.Create(wu)));
		Check("Avx512F.ConvertToVector512Int32", widenBytes, Avx512F.ConvertToVector512Int32(Vector128.Create(wb)));
		Check("Avx512F.ConvertToVector256Int32", narrow, Avx512F.ConvertToVector256Int32(l));
		Check("Avx512F.ConvertToVector256Int32WithSaturation", narrowSaturate, Avx512F.ConvertToVector256Int32WithSaturation(l));
		Check("Avx512F.ConvertToVector256Int16", narrowShorts, Avx512F.ConvertToVector256Int16(a));
		Check("Avx512F.ConvertToVector128Byte", narrowBytes, Avx512F.ConvertToVector128Byte(a));
		Check("Avx512F.ConvertToVector128ByteWithSaturation", narrowUnsigned, Avx512F.ConvertToVector128ByteWithSaturation(u));
		Check("Avx512F.ExtractVector128", quarter, Avx512F.ExtractVector128(a, 2));
		Check("Avx512F.ExtractVector256", upper, Avx512F.ExtractVector256(a, 1));
		Check("Avx512F.ExtractVector256", upperWide, Avx512F.ExtractVector256(l, 1));
		Check("Avx512F.InsertVector128", inserted, Avx512F.InsertVector128(a, Vector128.Create(wj), 1));
		Check("Avx512F.InsertVector256", insertedWide, Avx512F.InsertVector256(l, Vector256.Create(wm), 0));

		int[] memory = new int[18];
		fixed (int* left = wi)
		fixed (int* right = wj)
		fixed (int* destination = memory)
		{
			Avx512F.Store(destination + 1, Avx512F.Subtract(Avx512F.LoadVector512(left), Avx512F.LoadVector512(right)));
			Check("Avx512F.BroadcastVector128ToVector512", Each(16, i => wi[4 + (i & 3)]), Avx512F.BroadcastVector128ToVector512(left + 4));
			if (Avx512DQ.IsSupported) Check("Avx512DQ.BroadcastVector256ToVector512", Each(16, i => wj[1 + (i & 7)]), Avx512DQ.BroadcastVector256ToVector512(right + 1));
		}
		Check("Avx512F.Store", stored, Vector512.Create(memory));
		Check("Avx512F.Store", Each(16, i => stored[i + 2]), Vector512.Create(memory, 2));

		// the 128 and 256 bit forms of the instructions AVX-512 added
		Check("Avx512F.VL.Abs", First(abs, 4), Avx512F.VL.Abs(Vector256.Create(wl)));
		Check("Avx512F.VL.Min", First(min, 2), Avx512F.VL.Min(Vector128.Create(wl), Vector128.Create(wm)));
		Check("Avx512F.VL.Max", Each(4, i => wl[i] > wm[i] ? wl[i] : wm[i]), Avx512F.VL.Max(Vector256.Create(wl), Vector256.Create(wm)));
		Check("Avx512F.VL.CompareLessThan", First(less, 4), Avx512F.VL.CompareLessThan(Vector128.Create(wu), Vector128.Create(wv)));
		Check("Avx512F.VL.CompareGreaterThanOrEqual", First(greaterOrEqual, 4), Avx512F.VL.CompareGreaterThanOrEqual(Vector256.Create(wl), Vector256.Create(wm)));
		Check("Avx512F.VL.CompareNotEqual", First(notEqual, 2), Avx512F.VL.CompareNotEqual(Vector128.Create(wl).AsUInt64(), Vector128.Create(wm).AsUInt64()));
		Check("Avx512F.VL.ShiftRightArithmetic", First(shiftRight, 4), Avx512F.VL.ShiftRightArithmetic(Vector256.Create(wl), 2));
		Check("Avx512F.VL.ShiftRightArithmeticVariable", First(shiftWideVariable, 2), Avx512F.VL.ShiftRightArithmeticVariable(Vector128.Create(wl), Vector128.Create(0ul, 9ul)));
		Check("Avx512F.VL.RotateLeft", First(rotate, 4), Avx512F.VL.RotateLeft(Vector128.Create(wi), 5));
		Check("Avx512F.VL.TernaryLogic", First(select, 8), Avx512F.VL.TernaryLogic(Vector256.Create(wi), Vector256.Create(wj), Vector256.Create(add), 0xCA));
		Check("Avx512F.VL.PermuteVar8x32x2", Each(8, i => i % 2 == 0 ? wi[7 - i] : wj[i]),
			Avx512F.VL.PermuteVar8x32x2(Vector256.Create(wi), Vector256.Create(Each(8, i => i % 2 == 0 ? 7 - i : 8 + i)), Vector256.Create(wj)));
		Check("Avx512F.VL.AlignRight32", Each(8, i => i + 3 < 8 ? wj[i + 3] : wi[i + 3 - 8]), Avx512F.VL.AlignRight32(Vector256.Create(wi), Vector256.Create(wj), 3));
		Check("Avx512F.VL.ConvertToVector128Int16", First(narrowShorts, 8), Avx512F.VL.ConvertToVector128Int16(Vector256.Create(wi)));
		Check("Avx512F.VL.ConvertToVector128Int32WithSaturation", First(narrowSaturate, 4), Avx512F.VL.ConvertToVector128Int32WithSaturation(Vector256.Create(wl)));
	}

	private static void TestAvx512Floats()
	{
		Console.WriteLine("---- AVX-512 F on floating point numbers ----");
		// small whole numbers: the products are exact, so fused and separate operations give the same
		float[] x = Each(16, i => (float)(i - 5));
		float[] y = Each(16, i => (float)(i % 4 + 1));
		float[] z = Each(16, i => (float)(10 * i - 40));
		float[] positive = Each(16, i => (i + 1) * 0.75f);
		float[] multiply = Expect("multiply", Each(16, i => wf[i] * wg[i]));
		double[] divide = Expect("divide", Each(8, i => wd[i] / we[i]));
		float[] sqrt = Expect("sqrt", Each(16, i => MathF.Sqrt(positive[i])));
		float[] min = Expect("min", Each(16, i => wf[i] < wg[i] ? wf[i] : wg[i]));
		double[] max = Expect("max", Each(8, i => wd[i] > we[i] ? wd[i] : we[i]));
		int[] less = Expect("less", Each(16, i => Mask(wf[i] < wg[i])));
		int[] greaterOrEqual = Expect("greater or equal", Each(16, i => Mask(wf[i] >= wg[i])));
		int[] equal = Expect("equal", Each(16, i => Mask(wf[i] == wg[i])));
		long[] notEqual = Expect("not equal", Each(8, i => (long)Mask(wd[i] != we[i])));
		long[] greater = Expect("greater", Each(8, i => (long)Mask(wd[i] > we[i])));
		float[] blend = Expect("blend", Each(16, i => i % 3 == 0 ? wg[i] : wf[i]));
		double[] blendWide = Expect("blend", Each(8, i => wd[i] > we[i] ? we[i] : wd[i]));
		float[] shuffle = Expect("shuffle", Each(16, i => (i & 3) < 2 ? wf[(i & 12) + 3 - (i & 3)] : wg[(i & 12) + 3 - (i & 3)]));
		float[] permute = Expect("permute", Each(16, i => wf[(i & 12) + 3 - (i & 3)]));
		float[] permuteVariable = Expect("permute variable", Each(16, i => wf[(i * 7 + 3) & 15]));
		double[] permuteTwo = Expect("permute two", Each(8, i => i < 4 ? we[i + 4] : wd[i - 4]));
		float[] unpack = Expect("unpack low", Each(16, i => i % 2 == 0 ? wf[(i & 12) + (i & 3) / 2] : wg[(i & 12) + (i & 3) / 2]));
		float[] upper = Expect("extract", Each(8, i => wf[8 + i]));
		double[] quarter = Expect("extract", Each(2, i => wd[6 + i]));
		float[] inserted = Expect("insert", Each(16, i => i >= 8 ? wg[i - 8] : wf[i]));
		double[] insertedWide = Expect("insert", Each(8, i => i >= 2 && i < 4 ? we[i - 2] : wd[i]));
		float[] broadcast = Expect("broadcast", Each(16, i => wf[0]));
		float[] multiplyAdd = Expect("multiply add", Each(16, i => x[i] * y[i] + z[i]));
		float[] multiplySubtract = Expect("multiply subtract", Each(16, i => x[i] * y[i] - z[i]));
		double[] negated = Expect("negated", Each(8, i => -((double)x[i] * y[i]) + z[i]));
		float[] floor = Expect("floor", Each(16, i => MathF.Floor(wg[i])));
		float[] ceiling = Expect("ceiling", Each(16, i => MathF.Ceiling(wg[i])));
		float[] nearest = Expect("nearest", Each(16, i => (float)RoundEven(wg[i])));
		double[] towardZero = Expect("toward zero", Each(8, i => wx[i] < 0 ? Math.Ceiling(wx[i]) : Math.Floor(wx[i])));
		float[] scale = Expect("scale", Each(16, i => wg[i] * (1 << (i % 5))));
		float[] exponent = Expect("exponent", Each(16, i =>
		{
			float value = positive[i], result = 0;
			for (; value >= 2; value /= 2) result++;
			for (; value < 1; value *= 2) result--;
			return result;
		}));
		float[] toFloat = Expect("to float", Each(16, i => (float)wi[i]));
		float[] unsignedToFloat = Expect("to float", Each(16, i => (float)wu[i]));
		int[] toInt = Expect("to int", Each(16, i => (int)RoundEven(wg[i])));
		int[] truncated = Expect("truncated", Each(16, i => (int)wg[i]));
		uint[] toUnsigned = Expect("to unsigned", Each(16, i => (uint)(positive[i] * 1000000)));
		double[] toDouble = Expect("to double", Each(8, i => (double)wi[i]));
		double[] unsignedToDouble = Expect("to double", Each(8, i => (double)wu[i]));
		double[] widened = Expect("widened", Each(8, i => (double)wf[i]));
		float[] narrowed = Expect("narrowed", Each(8, i => (float)we[i]));
		int[] narrowedToInt = Expect("truncated", Each(8, i => (int)wx[i]));
		long scalarToUnsigned = Expect("scalar", 3000000000L);
		float[] scalarFromUnsigned = Expect("from scalar", new[] { 4000000000f, fa[1], fa[2], fa[3] });
		long wideToUnsigned = Expect("wide scalar", unchecked((long)10000000000000000000ul));
		double[] wideFromUnsigned = Expect("wide from scalar", new[] { 18446744073709549568.0, da[1] });

		if (!Avx512F.IsSupported) return;

		Vector512<float> a = Vector512.Create(wf);
		Vector512<float> b = Vector512.Create(wg);
		Vector512<double> d = Vector512.Create(wd);
		Vector512<double> e = Vector512.Create(we);
		Vector512<float> p = Vector512.Create(positive);
		Check("Avx512F.Multiply", multiply, Avx512F.Multiply(a, b));
		Check("Avx512F.Divide", divide, Avx512F.Divide(d, e));
		Check("Avx512F.Add/Subtract", Each(16, i => wf[i] + wg[i] - wg[i]), Avx512F.Subtract(Avx512F.Add(a, b), b));
		Check("Avx512F.Sqrt", sqrt, Avx512F.Sqrt(p));
		Check("Avx512F.Min", min, Avx512F.Min(a, b));
		Check("Avx512F.Max", max, Avx512F.Max(d, e));
		Check("Avx512F.CompareLessThan", less, Avx512F.CompareLessThan(a, b).AsInt32());
		Check("Avx512F.Compare", greaterOrEqual, Avx512F.Compare(a, b, FloatComparisonMode.OrderedGreaterThanOrEqualNonSignaling).AsInt32());
		Check("Avx512F.CompareEqual", equal, Avx512F.CompareEqual(a, b).AsInt32());
		Check("Avx512F.CompareNotEqual", notEqual, Avx512F.CompareNotEqual(d, e).AsInt64());
		Check("Avx512F.CompareGreaterThan", greater, Avx512F.CompareGreaterThan(d, e).AsInt64());
		Check("Avx512F.CompareOrdered", Each(16, i => -1), Avx512F.CompareOrdered(a, b).AsInt32());
		Check("Avx512F.BlendVariable", blend, Avx512F.BlendVariable(a, b, Vector512.Create(Each(16, i => Mask(i % 3 == 0))).AsSingle()));
		Check("Avx512F.BlendVariable", blendWide, Avx512F.BlendVariable(d, e, Avx512F.CompareGreaterThan(d, e)));
		Check("Avx512F.Shuffle", shuffle, Avx512F.Shuffle(a, b, 0x1B));
		Check("Avx512F.Permute4x32", permute, Avx512F.Permute4x32(a, 0x1B));
		Check("Avx512F.PermuteVar16x32", permuteVariable, Avx512F.PermuteVar16x32(a, Vector512.Create(Each(16, i => (i * 7 + 3) & 15))));
		Check("Avx512F.PermuteVar8x64x2", permuteTwo, Avx512F.PermuteVar8x64x2(d, Vector512.Create(Each(8, i => i < 4 ? 12L + i : i - 4L)), e));
		Check("Avx512F.UnpackLow", unpack, Avx512F.UnpackLow(a, b));
		Check("Avx512F.ExtractVector256", upper, Avx512F.ExtractVector256(a, 1));
		Check("Avx512F.ExtractVector128", quarter, Avx512F.ExtractVector128(d, 3));
		Check("Avx512F.InsertVector256", inserted, Avx512F.InsertVector256(a, Vector256.Create(wg), 1));
		Check("Avx512F.InsertVector128", insertedWide, Avx512F.InsertVector128(d, Vector128.Create(we), 1));
		Check("Avx512F.BroadcastScalarToVector512", broadcast, Avx512F.BroadcastScalarToVector512(Vector128.Create(wf)));
		Check("Avx512F.FusedMultiplyAdd", multiplyAdd, Avx512F.FusedMultiplyAdd(Vector512.Create(x), Vector512.Create(y), Vector512.Create(z)));
		Check("Avx512F.FusedMultiplySubtract", multiplySubtract, Avx512F.FusedMultiplySubtract(Vector512.Create(x), Vector512.Create(y), Vector512.Create(z)));
		Check("Avx512F.FusedMultiplyAddNegated", negated, Avx512F.FusedMultiplyAddNegated(
			Vector512.Create(Each(8, i => (double)x[i])), Vector512.Create(Each(8, i => (double)y[i])), Vector512.Create(Each(8, i => (double)z[i]))));
		Check("Avx512F.RoundScale", floor, Avx512F.RoundScale(b, 9));
		Check("Avx512F.RoundScale", ceiling, Avx512F.RoundScale(b, 10));
		Check("Avx512F.RoundScale", nearest, Avx512F.RoundScale(b, 8));
		Check("Avx512F.RoundScale", towardZero, Avx512F.RoundScale(Vector512.Create(wx), 11));
		Check("Avx512F.Scale", scale, Avx512F.Scale(b, Vector512.Create(Each(16, i => (float)(i % 5)))));
		Check("Avx512F.GetExponent", exponent, Avx512F.GetExponent(p));
		Check("Avx512F.ConvertToVector512Single", toFloat, Avx512F.ConvertToVector512Single(Vector512.Create(wi)));
		Check("Avx512F.ConvertToVector512Single", unsignedToFloat, Avx512F.ConvertToVector512Single(Vector512.Create(wu)));
		Check("Avx512F.ConvertToVector512Int32", toInt, Avx512F.ConvertToVector512Int32(b));
		Check("Avx512F.ConvertToVector512Int32WithTruncation", truncated, Avx512F.ConvertToVector512Int32WithTruncation(b));
		Check("Avx512F.ConvertToVector512UInt32WithTruncation", toUnsigned, Avx512F.ConvertToVector512UInt32WithTruncation(Avx512F.Multiply(p, Vector512.Create(1000000f))));
		Check("Avx512F.ConvertToVector512Double", toDouble, Avx512F.ConvertToVector512Double(Vector256.Create(wi)));
		Check("Avx512F.ConvertToVector512Double", unsignedToDouble, Avx512F.ConvertToVector512Double(Vector256.Create(wu)));
		Check("Avx512F.ConvertToVector512Double", widened, Avx512F.ConvertToVector512Double(Vector256.Create(wf)));
		Check("Avx512F.ConvertToVector256Single", narrowed, Avx512F.ConvertToVector256Single(e));
		Check("Avx512F.ConvertToVector256Int32WithTruncation", narrowedToInt, Avx512F.ConvertToVector256Int32WithTruncation(Vector512.Create(wx)));
		Check("Avx512F.ConvertToUInt32", scalarToUnsigned, Avx512F.ConvertToUInt32(Vector128.CreateScalar(3e9f)));
		Check("Avx512F.ConvertScalarToVector128Single", scalarFromUnsigned, Avx512F.ConvertScalarToVector128Single(Vector128.Create(fa), 4000000000u));

		Check("Avx512F.VL.ConvertToVector256Single", First(unsignedToFloat, 8), Avx512F.VL.ConvertToVector256Single(Vector256.Create(wu)));
		Check("Avx512F.VL.ConvertToVector128UInt32WithTruncation", First(toUnsigned, 4), Avx512F.VL.ConvertToVector128UInt32WithTruncation(Sse.Multiply(Vector128.Create(positive), Vector128.Create(1000000f))));
		Check("Avx512F.VL.RoundScale", First(floor, 8), Avx512F.VL.RoundScale(Vector256.Create(wg), 9));
		Check("Avx512F.VL.Scale", First(scale, 4), Avx512F.VL.Scale(Vector128.Create(wg), Vector128.Create(0f, 1f, 2f, 3f)));
		Check("Avx512F.VL.PermuteVar4x64x2", First(permuteTwo, 4), Avx512F.VL.PermuteVar4x64x2(Vector256.Create(wd), Vector256.Create(4L, 5L, 6L, 7L), Vector256.Create(we, 4)));

		if (Avx512F.X64.IsSupported)
		{
			Check("Avx512F.X64.ConvertToUInt64", wideToUnsigned, (long)Avx512F.X64.ConvertToUInt64(Vector128.CreateScalar(1e19)));
			Check("Avx512F.X64.ConvertScalarToVector128Double", wideFromUnsigned, Avx512F.X64.ConvertScalarToVector128Double(Vector128.Create(da), 18446744073709549568ul));
		}
	}

	private static int WideSumOfDifferences(int start)
	{
		int sum = 0;
		for (int i = 0; i < 8; i++) sum += wb[start + i] > wc[start + i] ? wb[start + i] - wc[start + i] : wc[start + i] - wb[start + i];
		return sum;
	}

	private static void TestAvx512BW()
	{
		Console.WriteLine("---- AVX-512 BW ----");
		byte[] lane = { 15, 14, 13, 12, 0x80, 10, 9, 8, 7, 0xFF, 5, 4, 3, 2, 0x8F, 0 };
		byte[] add = Expect("add", Each(64, i => (byte)(wb[i] + wc[i])));
		short[] addSaturate = Expect("add saturate", Each(32, i => (short)Clamp(ws[i] + wt[i], short.MinValue, short.MaxValue)));
		short[] subtract = Expect("subtract", Each(32, i => (short)(ws[i] - wt[i])));
		byte[] subtractSaturate = Expect("subtract saturate", Each(64, i => (byte)Clamp(wb[i] - wc[i], 0, 255)));
		byte[] average = Expect("average", Each(64, i => (byte)((wb[i] + wc[i] + 1) >> 1)));
		short[] min = Expect("min", Each(32, i => ws[i] < wt[i] ? ws[i] : wt[i]));
		byte[] max = Expect("max", Each(64, i => wb[i] > wc[i] ? wb[i] : wc[i]));
		ushort[] abs = Expect("abs", Each(32, i => (ushort)(ws[i] < 0 ? -ws[i] : ws[i])));
		short[] multiplyLow = Expect("multiply low", Each(32, i => (short)(ws[i] * wt[i])));
		short[] multiplyHigh = Expect("multiply high", Each(32, i => (short)((ws[i] * wt[i]) >> 16)));
		int[] multiplyAdd = Expect("multiply add", Each(16, i => ws[i * 2] * wt[i * 2] + ws[i * 2 + 1] * wt[i * 2 + 1]));
		byte[] equal = Expect("equal", Each(64, i => (byte)Mask(wb[i] == wc[i])));
		short[] greater = Expect("greater", Each(32, i => (short)Mask(ws[i] > wt[i])));
		byte[] less = Expect("less", Each(64, i => (byte)Mask(wb[i] < wc[i])));
		short[] notEqual = Expect("not equal", Each(32, i => (short)Mask(ws[i] != wt[i])));
		byte[] blend = Expect("blend", Each(64, i => i % 3 == 0 ? wc[i] : wb[i]));
		short[] shiftLeft = Expect("shift left", Each(32, i => (short)(ws[i] << 3)));
		short[] shiftRight = Expect("shift right", Each(32, i => (short)(ws[i] >> 2)));
		ushort[] shiftVariable = Expect("shift variable", Each(32, i => (ushort)((ushort)ws[i] << (i % 20))));
		byte[] shuffle = Expect("shuffle", Each(64, i => (i & 15) % 5 == 4 ? (byte)0 : wb[(i & 48) + 15 - (i & 15)]));
		short[] shuffleHigh = Expect("shuffle high", Each(32, i => (i & 7) < 4 ? ws[i] : ws[(i & 24) + 4 + 3 - (i & 3)]));
		short[] permute = Expect("permute", Each(32, i => ws[(i * 5 + 1) & 31]));
		byte[] unpack = Expect("unpack low", Each(64, i => i % 2 == 0 ? wb[(i & 48) + (i & 15) / 2] : wc[(i & 48) + (i & 15) / 2]));
		sbyte[] pack = Expect("pack", Each(64, i => (sbyte)Clamp((i & 15) < 8 ? ws[(i & 48) / 2 + (i & 7)] : wt[(i & 48) / 2 + (i & 7)], sbyte.MinValue, sbyte.MaxValue)));
		ushort[] packUnsigned = Expect("pack", Each(32, i => (ushort)Clamp((i & 7) < 4 ? wi[(i & 24) / 2 + (i & 3)] : wj[(i & 24) / 2 + (i & 3)], 0, 65535)));
		ushort[] differences = Expect("differences", Each(32, i => i % 4 != 0 ? (ushort)0 : (ushort)WideSumOfDifferences(i * 2)));
		short[] widen = Expect("widen", Each(32, i => (short)(sbyte)wb[i]));
		ushort[] widenUnsigned = Expect("widen", Each(32, i => (ushort)wb[i]));
		byte[] narrow = Expect("narrow", Each(32, i => (byte)ws[i]));
		sbyte[] narrowSaturate = Expect("narrow saturate", Each(32, i => (sbyte)Clamp(ws[i], sbyte.MinValue, sbyte.MaxValue)));
		byte[] align = Expect("align", Each(64, i => (i & 15) + 5 < 16 ? wc[i + 5] : wb[i + 5 - 16]));
		byte[] shiftLanes = Expect("shift bytes", Each(64, i => (i & 15) < 3 ? (byte)0 : wb[i - 3]));
		byte[] broadcast = Expect("broadcast", Each(64, i => wb[0]));
		byte[] stored = Expect("stored", Each(66, i => i == 0 || i == 65 ? (byte)0 : (byte)(wb[i - 1] - wc[i - 1])));

		if (!Avx512BW.IsSupported) return;

		Vector512<byte> x = Vector512.Create(wb);
		Vector512<byte> y = Vector512.Create(wc);
		Vector512<short> s = Vector512.Create(ws);
		Vector512<short> t = Vector512.Create(wt);
		Check("Avx512BW.Add", add, Avx512BW.Add(x, y));
		Check("Avx512BW.AddSaturate", addSaturate, Avx512BW.AddSaturate(s, t));
		Check("Avx512BW.Subtract", subtract, Avx512BW.Subtract(s, t));
		Check("Avx512BW.SubtractSaturate", subtractSaturate, Avx512BW.SubtractSaturate(x, y));
		Check("Avx512BW.Average", average, Avx512BW.Average(x, y));
		Check("Avx512BW.Min", min, Avx512BW.Min(s, t));
		Check("Avx512BW.Max", max, Avx512BW.Max(x, y));
		Check("Avx512BW.Abs", abs, Avx512BW.Abs(s));
		Check("Avx512BW.MultiplyLow", multiplyLow, Avx512BW.MultiplyLow(s, t));
		Check("Avx512BW.MultiplyHigh", multiplyHigh, Avx512BW.MultiplyHigh(s, t));
		Check("Avx512BW.MultiplyAddAdjacent", multiplyAdd, Avx512BW.MultiplyAddAdjacent(s, t));
		Check("Avx512BW.CompareEqual", equal, Avx512BW.CompareEqual(x, y));
		Check("Avx512BW.CompareGreaterThan", greater, Avx512BW.CompareGreaterThan(s, t));
		Check("Avx512BW.CompareLessThan", less, Avx512BW.CompareLessThan(x, y));
		Check("Avx512BW.CompareNotEqual", notEqual, Avx512BW.CompareNotEqual(s, t));
		Check("Avx512BW.BlendVariable", blend, Avx512BW.BlendVariable(x, y, Vector512.Create(Each(64, i => (byte)Mask(i % 3 == 0)))));
		Check("Avx512BW.ShiftLeftLogical", shiftLeft, Avx512BW.ShiftLeftLogical(s, 3));
		Check("Avx512BW.ShiftRightArithmetic", shiftRight, Avx512BW.ShiftRightArithmetic(s, 2));
		Check("Avx512BW.ShiftLeftLogicalVariable", shiftVariable, Avx512BW.ShiftLeftLogicalVariable(s.AsUInt16(), Vector512.Create(Each(32, i => (ushort)(i % 20)))));
		Check("Avx512BW.Shuffle", shuffle, Avx512BW.Shuffle(x, Vector512.Create(Each(64, i => lane[i & 15]))));
		Check("Avx512BW.ShuffleHigh", shuffleHigh, Avx512BW.ShuffleHigh(s, 0x1B));
		Check("Avx512BW.PermuteVar32x16", permute, Avx512BW.PermuteVar32x16(s, Vector512.Create(Each(32, i => (short)((i * 5 + 1) & 31)))));
		Check("Avx512BW.UnpackLow", unpack, Avx512BW.UnpackLow(x, y));
		Check("Avx512BW.PackSignedSaturate", pack, Avx512BW.PackSignedSaturate(s, t));
		Check("Avx512BW.PackUnsignedSaturate", packUnsigned, Avx512BW.PackUnsignedSaturate(Vector512.Create(wi), Vector512.Create(wj)));
		Check("Avx512BW.SumAbsoluteDifferences", differences, Avx512BW.SumAbsoluteDifferences(x, y));
		Check("Avx512BW.ConvertToVector512Int16", widen, Avx512BW.ConvertToVector512Int16(Vector256.Create(wb).AsSByte()));
		Check("Avx512BW.ConvertToVector512UInt16", widenUnsigned, Avx512BW.ConvertToVector512UInt16(Vector256.Create(wb)));
		Check("Avx512BW.ConvertToVector256Byte", narrow, Avx512BW.ConvertToVector256Byte(s));
		Check("Avx512BW.ConvertToVector256SByteWithSaturation", narrowSaturate, Avx512BW.ConvertToVector256SByteWithSaturation(s));
		Check("Avx512BW.AlignRight", align, Avx512BW.AlignRight(x, y, 5));
		Check("Avx512BW.ShiftLeftLogical128BitLane", shiftLanes, Avx512BW.ShiftLeftLogical128BitLane(x, 3));
		Check("Avx512BW.BroadcastScalarToVector512", broadcast, Avx512BW.BroadcastScalarToVector512(Vector128.Create(wb)));

		byte[] memory = new byte[66];
		fixed (byte* left = wb)
		fixed (byte* right = wc)
		fixed (byte* destination = memory)
		{
			Avx512BW.Store(destination + 1, Avx512BW.Subtract(Avx512BW.LoadVector512(left), Avx512BW.LoadVector512(right)));
		}
		Check("Avx512BW.Store", stored, Vector512.Create(memory));
		Check("Avx512BW.Store", Each(64, i => stored[i + 2]), Vector512.Create(memory, 2));

		Check("Avx512BW.VL.CompareLessThan", First(less, 16), Avx512BW.VL.CompareLessThan(Vector128.Create(wb), Vector128.Create(wc)));
		Check("Avx512BW.VL.CompareNotEqual", First(notEqual, 16), Avx512BW.VL.CompareNotEqual(Vector256.Create(ws), Vector256.Create(wt)));
		Check("Avx512BW.VL.ShiftLeftLogicalVariable", First(shiftVariable, 16), Avx512BW.VL.ShiftLeftLogicalVariable(Vector256.Create(ws).AsUInt16(), Vector256.Create(Each(16, i => (ushort)i))));
		Check("Avx512BW.VL.PermuteVar16x16", Each(16, i => ws[(i * 5 + 1) & 15]), Avx512BW.VL.PermuteVar16x16(Vector256.Create(ws), Vector256.Create(Each(16, i => (short)((i * 5 + 1) & 15)))));
		Check("Avx512BW.VL.PermuteVar8x16", Each(8, i => ws[(i * 5 + 1) & 7]), Avx512BW.VL.PermuteVar8x16(Vector128.Create(ws), Vector128.Create(Each(8, i => (short)((i * 5 + 1) & 7)))));
		Check("Avx512BW.VL.ConvertToVector128Byte", First(narrow, 16), Avx512BW.VL.ConvertToVector128Byte(Vector256.Create(ws)));
	}

	private static void TestAvx512Others()
	{
		Console.WriteLine("---- AVX-512 CD, DQ and VBMI ----");
		int[] repeated = Each(16, i => i % 5);
		int[] leadingZeros = Expect("leading zeros", Each(16, i => LeadingZeros((uint)wi[i], 32)));
		ulong[] leadingZerosWide = Expect("leading zeros", Each(8, i => (ulong)LeadingZeros((ulong)wl[i], 64)));
		int[] conflicts = Expect("conflicts", Each(16, i =>
		{
			int earlier = 0;
			for (int j = 0; j < i; j++) earlier |= repeated[j] == repeated[i] ? 1 << j : 0;
			return earlier;
		}));
		long[] multiplyLow = Expect("multiply low", Each(8, i => wl[i] * wm[i]));
		int[] and = Expect("and", Each(16, i => FloatBits(wf[i]) & FloatBits(wg[i])));
		long[] xor = Expect("xor", Each(8, i => BitConverter.DoubleToInt64Bits(wd[i]) ^ BitConverter.DoubleToInt64Bits(we[i])));
		int[] andNot = Expect("and not", Each(16, i => ~FloatBits(wf[i]) & FloatBits(wg[i])));
		double[] toDouble = Expect("to double", Each(8, i => (double)wm[i]));
		float[] toFloat = Expect("to float", Each(8, i => (float)wm[i]));
		long[] toLong = Expect("to long", Each(8, i => (long)RoundEven(wx[i])));
		long[] truncated = Expect("truncated", Each(8, i => (long)wx[i]));
		long[] floatsToLong = Expect("truncated", Each(8, i => (long)wg[i]));
		ulong[] toUnsigned = Expect("to unsigned", Each(8, i => (ulong)(wx[i] < 0 ? -wx[i] : wx[i])));
		double[] largest = Expect("range", Each(8, i => wd[i] > we[i] ? wd[i] : we[i]));
		double[] reduced = Expect("reduce", Each(8, i => wx[i] - RoundEven(wx[i])));
		long[] upper = Expect("extract", Each(2, i => wl[6 + i]));
		float[] inserted = Expect("insert", Each(16, i => i >= 8 ? wg[i - 8] : wf[i]));
		byte[] permute = Expect("permute", Each(64, i => wb[(i * 11 + 5) & 63]));
		byte[] permuteTwo = Expect("permute two", Each(64, i => i % 2 == 0 ? wb[63 - i] : wc[i]));

		if (Avx512CD.IsSupported)
		{
			Check("Avx512CD.LeadingZeroCount", leadingZeros, Avx512CD.LeadingZeroCount(Vector512.Create(wi)));
			Check("Avx512CD.LeadingZeroCount", leadingZerosWide, Avx512CD.LeadingZeroCount(Vector512.Create(wl).AsUInt64()));
			Check("Avx512CD.DetectConflicts", conflicts, Avx512CD.DetectConflicts(Vector512.Create(repeated)));
			Check("Avx512CD.VL.LeadingZeroCount", First(leadingZeros, 4), Avx512CD.VL.LeadingZeroCount(Vector128.Create(wi)));
			Check("Avx512CD.VL.DetectConflicts", First(conflicts, 8), Avx512CD.VL.DetectConflicts(Vector256.Create(repeated)));
		}

		if (Avx512DQ.IsSupported)
		{
			Vector512<float> a = Vector512.Create(wf);
			Vector512<float> b = Vector512.Create(wg);
			Vector512<double> d = Vector512.Create(wd);
			Vector512<double> e = Vector512.Create(we);
			Vector512<double> x = Vector512.Create(wx);
			Check("Avx512DQ.MultiplyLow", multiplyLow, Avx512DQ.MultiplyLow(Vector512.Create(wl), Vector512.Create(wm)));
			Check("Avx512DQ.And", and, Avx512DQ.And(a, b).AsInt32());
			Check("Avx512DQ.Xor", xor, Avx512DQ.Xor(d, e).AsInt64());
			Check("Avx512DQ.AndNot", andNot, Avx512DQ.AndNot(a, b).AsInt32());
			Check("Avx512DQ.Or", wf, Avx512DQ.Or(a, Avx512DQ.And(a, b)));
			Check("Avx512DQ.ConvertToVector512Double", toDouble, Avx512DQ.ConvertToVector512Double(Vector512.Create(wm)));
			Check("Avx512DQ.ConvertToVector256Single", toFloat, Avx512DQ.ConvertToVector256Single(Vector512.Create(wm)));
			Check("Avx512DQ.ConvertToVector512Int64", toLong, Avx512DQ.ConvertToVector512Int64(x));
			Check("Avx512DQ.ConvertToVector512Int64WithTruncation", truncated, Avx512DQ.ConvertToVector512Int64WithTruncation(x));
			Check("Avx512DQ.ConvertToVector512Int64WithTruncation", floatsToLong, Avx512DQ.ConvertToVector512Int64WithTruncation(Vector256.Create(wg)));
			Check("Avx512DQ.ConvertToVector512UInt64WithTruncation", toUnsigned, Avx512DQ.ConvertToVector512UInt64WithTruncation(Avx512DQ.AndNot(Vector512.Create(-0.0), x)));
			Check("Avx512DQ.Range", largest, Avx512DQ.Range(d, e, 5));
			Check("Avx512DQ.Reduce", reduced, Avx512DQ.Reduce(x, 0));
			Check("Avx512DQ.ExtractVector128", upper, Avx512DQ.ExtractVector128(Vector512.Create(wl), 3));
			Check("Avx512DQ.InsertVector256", inserted, Avx512DQ.InsertVector256(a, Vector256.Create(wg), 1));
			Check("Avx512DQ.VL.MultiplyLow", First(multiplyLow, 4), Avx512DQ.VL.MultiplyLow(Vector256.Create(wl), Vector256.Create(wm)));
			Check("Avx512DQ.VL.ConvertToVector256Double", First(toDouble, 4), Avx512DQ.VL.ConvertToVector256Double(Vector256.Create(wm)));
			Check("Avx512DQ.VL.ConvertToVector128Int64WithTruncation", First(truncated, 2), Avx512DQ.VL.ConvertToVector128Int64WithTruncation(Vector128.Create(wx)));
		}

		if (Avx512Vbmi.IsSupported)
		{
			Check("Avx512Vbmi.PermuteVar64x8", permute, Avx512Vbmi.PermuteVar64x8(Vector512.Create(wb), Vector512.Create(Each(64, i => (byte)((i * 11 + 5) & 63)))));
			Check("Avx512Vbmi.PermuteVar64x8x2", permuteTwo,
				Avx512Vbmi.PermuteVar64x8x2(Vector512.Create(wb), Vector512.Create(Each(64, i => (byte)(i % 2 == 0 ? 63 - i : 64 + i))), Vector512.Create(wc)));
			Check("Avx512Vbmi.VL.PermuteVar32x8", Each(32, i => wb[(i * 11 + 5) & 31]),
				Avx512Vbmi.VL.PermuteVar32x8(Vector256.Create(wb), Vector256.Create(Each(32, i => (byte)((i * 11 + 5) & 31)))));
			Check("Avx512Vbmi.VL.PermuteVar16x8", Each(16, i => wb[(i * 11 + 5) & 15]),
				Avx512Vbmi.VL.PermuteVar16x8(Vector128.Create(wb), Vector128.Create(Each(16, i => (byte)((i * 11 + 5) & 15)))));
		}
	}

	// ---- ARM: NEON ----

	private static ulong MultiplyHigh(ulong left, ulong right)
	{
		ulong leftLow = (uint)left, leftHigh = left >> 32, rightLow = (uint)right, rightHigh = right >> 32;
		ulong low = leftLow * rightLow;
		ulong middle = leftHigh * rightLow + (low >> 32);
		ulong carry = leftLow * rightHigh + (uint)middle;
		return leftHigh * rightHigh + (middle >> 32) + (carry >> 32);
	}

	/// <summary>The lowest <paramref name="bits"/> bits of a number in the opposite order.</summary>
	private static ulong ReversedBits(ulong value, int bits)
	{
		ulong result = 0;
		for (int i = 0; i < bits; i++)
		{
			if ((value & (1UL << i)) != 0) result |= 1UL << (bits - 1 - i);
		}
		return result;
	}

	/// <summary>How many bits below the highest one are equal to it.</summary>
	private static int LeadingSignsWide(long value)
	{
		int count = 0;
		for (int i = 62; i >= 0 && ((value >> i) & 1) == ((value >> 63) & 1); i--) count++;
		return count;
	}

	/// <summary>The number of bits after the sign bit that are equal to it.</summary>
	private static int LeadingSigns(int value)
	{
		int count = 0;
		for (int i = 30; i >= 0 && ((value >> i) & 1) == ((value >> 31) & 1); i--) count++;
		return count;
	}

	private static void TestArm()
	{
		Console.WriteLine("---- NEON ----");
		float[] x = { 1, 2, 3, 4 };
		float[] y = { 3, -3, 5, 0.5f };
		float[] z = { 10, 20, -30, 40 };
		uint[] values = { 0, 1, 0x80000000, 0x00F0F000, 0xFFFFFFFF, 12345678, 0x00010000 };
		ulong[] wide = { 0, 1, 0x8000000000000000, 0x00F0F00000000000, 0xFFFFFFFFFFFFFFFF, 1234567890123456789, 0x0000000100000000 };

		int[] add = Expect("add", Each(4, i => ia[i] + ib[i]));
		long[] subtract = Expect("subtract", Each(2, i => la[i] - lb[i]));
		float[] multiply = Expect("multiply", Each(4, i => fa[i] * fb[i]));
		short[] multiplyShorts = Expect("multiply", Each(8, i => (short)(sa[i] * sb[i])));
		byte[] addSaturate = Expect("add saturate", Each(16, i => (byte)Clamp(ba[i] + bb[i], 0, 255)));
		short[] subtractSaturate = Expect("subtract saturate", Each(8, i => (short)Clamp(sa[i] - sb[i], short.MinValue, short.MaxValue)));
		short[] min = Expect("min", Each(8, i => sa[i] < sb[i] ? sa[i] : sb[i]));
		uint[] max = Expect("max", Each(4, i => ua[i] > ub[i] ? ua[i] : ub[i]));
		float[] maxFloats = Expect("max", Each(4, i => fa[i] > fb[i] ? fa[i] : fb[i]));
		int[] equal = Expect("equal", Each(4, i => Mask(ia[i] == ib[i])));
		int[] greater = Expect("greater", Each(4, i => Mask(ia[i] > ib[i])));
		uint[] greaterOrEqual = Expect("greater or equal", Each(4, i => (uint)Mask(ua[i] >= ub[i])));
		int[] less = Expect("less", Each(4, i => Mask(fa[i] < fb[i])));
		float[] and = Expect("and", Each(4, i => BitsFloat(FloatBits(fa[i]) & FloatBits(fb[i]))));
		int[] xor = Expect("xor", Each(4, i => ia[i] ^ ib[i]));
		int[] clear = Expect("clear", Each(4, i => ia[i] & ~ib[i]));
		int[] orNot = Expect("or not", Each(4, i => ia[i] | ~ib[i]));
		int[] not = Expect("not", Each(4, i => ~ia[i]));
		long[] notLongs = Expect("not", Each(2, i => ~la[i]));
		int[] select = Expect("select", Each(4, i => i % 2 == 0 ? ia[i] : ib[i]));
		float[] selectFloats = Expect("select", Each(4, i => fa[i] < fb[i] ? fa[i] : fb[i]));
		uint[] abs = Expect("abs", Each(4, i => (uint)(ia[i] < 0 ? -ia[i] : ia[i])));
		float[] absFloats = Expect("abs", Each(4, i => MathF.Abs(fa[i])));
		short[] negate = Expect("negate", Each(8, i => (short)-sa[i]));
		byte[] difference = Expect("difference", Each(16, i => (byte)(ba[i] > bb[i] ? ba[i] - bb[i] : bb[i] - ba[i])));
		int[] multiplyAdd = Expect("multiply add", Each(4, i => ia[i] + ib[i] * 3));
		float[] fused = Expect("fused multiply add", Each(4, i => z[i] + x[i] * y[i]));
		int[] shiftLeft = Expect("shift left", Each(4, i => ia[i] << 3));
		int[] shiftRight = Expect("shift right", Each(4, i => ia[i] >> 2));
		int[] shiftRightLogical = Expect("shift right logical", Each(4, i => (int)((uint)ia[i] >> 4)));
		uint[] shiftVariable = Expect("shift variable", new[] { ua[0] << 1, ua[1] >> 1, ua[2] << 3, ua[3] >> 3 });
		byte[] popCount = Expect("pop count", Each(16, i => (byte)PopCount(ba[i])));
		int[] leading = Expect("leading zeros", Each(4, i => LeadingZeros((uint)ia[i], 32)));
		ushort[] reverse = Expect("reverse bytes", Each(8, i => (ushort)(((ushort)sa[i] >> 8) | ((ushort)sa[i] << 8))));
		float[] duplicate = Expect("duplicate", Each(4, i => 2.5f));
		long extract = Expect("extract", ia[2]);
		int[] insert = Expect("insert", new[] { ia[0], 99, ia[2], ia[3] });
		int[] extractVector = Expect("extract vector", new[] { ia[1], ia[2], ia[3], ib[0] });
		int[] truncated = Expect("truncated", new[] { 1, -2, 0, 100 });
		int[] nearestInt = Expect("nearest", new[] { 2, -2, 0, 100 });
		float[] toFloat = Expect("to float", Each(4, i => (float)ia[i]));
		float[] floor = Expect("floor", Each(4, i => MathF.Floor(fa[i])));
		float[] ceiling = Expect("ceiling", Each(4, i => MathF.Ceiling(fa[i])));
		float[] nearest = Expect("nearest", new[] { 2f, -2f, 0f, 100f });
		byte[] stored = Expect("stored", Each(32, i => i < 5 || i >= 21 ? (byte)0 : (byte)(ba[i - 5] ^ bb[i - 5])));
		int[] leadingScalar = Expect("leading zeros", Each(7, i => LeadingZeros(values[i], 32)));

		float[] divide = Expect("divide", Each(4, i => fa[i] / fb[i]));
		float[] sqrt = Expect("sqrt", Each(4, i => MathF.Sqrt(MathF.Abs(fa[i]))));
		double[] addDoubles = Expect("add doubles", Each(2, i => da[i] + db[i]));
		double[] multiplyDoubles = Expect("multiply doubles", Each(2, i => da[i] * db[i]));
		long[] equalLongs = Expect("equal longs", Each(2, i => (long)Mask(la[i] == lb[i])));
		long[] lessDoubles = Expect("less doubles", Each(2, i => (long)Mask(da[i] < db[i])));
		ulong[] absLongs = Expect("abs longs", Each(2, i => (ulong)(lb[i] < 0 ? -lb[i] : lb[i])));
		int[] pairwise = Expect("pairwise", new[] { ia[0] + ia[1], ia[2] + ia[3], ib[0] + ib[1], ib[2] + ib[3] });
		int[] zipLow = Expect("zip low", new[] { ia[0], ib[0], ia[1], ib[1] });
		short[] zipHigh = Expect("zip high", Each(8, i => i % 2 == 0 ? sa[4 + i / 2] : sb[4 + i / 2]));
		int[] unzipEven = Expect("unzip even", new[] { ia[0], ia[2], ib[0], ib[2] });
		int[] unzipOdd = Expect("unzip odd", new[] { ia[1], ia[3], ib[1], ib[3] });
		byte[] lookup = Expect("lookup", Each(16, i => i % 5 == 4 ? (byte)0 : ba[15 - i]));
		double[] toDouble = Expect("to double", Each(2, i => (double)lb[i]));
		int[] leadingWide = Expect("leading zeros", Each(7, i => LeadingZeros(wide[i], 64)));
		int[] leadingSigns = Expect("leading signs", Each(7, i => LeadingSigns((int)values[i])));
		ulong[] high = Expect("multiply high", Each(7, i => MultiplyHigh(wide[i], 0xFEDCBA9876543210)));

		ulong[] reversed = Expect("reversed bits", Each(7, i => ReversedBits(values[i], 32)));
		ulong[] reversedWide = Expect("reversed bits", Each(7, i => ReversedBits(wide[i], 64)));
		int[] leadingSignsWide = Expect("leading signs", Each(7, i => LeadingSignsWide((long)wide[i])));

		if (ArmBase.IsSupported)
		{
			// a number of the size of a pointer is 64 bits wide in a 64 bit process and 32 bits otherwise
			bool wideNumbers = IntPtr.Size == 8;
			for (int i = 0; i < values.Length; i++)
			{
				Check("ArmBase.LeadingZeroCount", leadingScalar[i], ArmBase.LeadingZeroCount(values[i]));
				Check("ArmBase.LeadingZeroCount, int", leadingScalar[i], ArmBase.LeadingZeroCount((int)values[i]));
				Check("ArmBase.ReverseElementBits, int", (int)reversed[i], ArmBase.ReverseElementBits((int)values[i]));
				Check("ArmBase.ReverseElementBits, uint", (long)reversed[i], ArmBase.ReverseElementBits(values[i]));
				nuint number = wideNumbers ? (nuint)wide[i] : values[i];
				Check("ArmBase.LeadingZeroCount, nuint", wideNumbers ? leadingWide[i] : leadingScalar[i], ArmBase.LeadingZeroCount(number));
				Check("ArmBase.LeadingZeroCount, nint", wideNumbers ? leadingWide[i] : leadingScalar[i], ArmBase.LeadingZeroCount((nint)number));
				Check("ArmBase.ReverseElementBits, nuint", (long)(wideNumbers ? reversedWide[i] : reversed[i]), (long)(ulong)ArmBase.ReverseElementBits(number));
				Check("ArmBase.ReverseElementBits, nint", (long)(wideNumbers ? reversedWide[i] : reversed[i]), (long)(ulong)(nuint)ArmBase.ReverseElementBits((nint)number));
			}
		}

		if (ArmBase.Arm64.IsSupported)
		{
			for (int i = 0; i < values.Length; i++)
			{
				Check("ArmBase.Arm64.LeadingZeroCount", leadingWide[i], ArmBase.Arm64.LeadingZeroCount(wide[i]));
				Check("ArmBase.Arm64.LeadingSignCount", leadingSigns[i], ArmBase.Arm64.LeadingSignCount((int)values[i]));
				Check("ArmBase.Arm64.MultiplyHigh", (long)high[i], (long)ArmBase.Arm64.MultiplyHigh(wide[i], 0xFEDCBA9876543210));
				Check("ArmBase.Arm64.LeadingSignCount, long", leadingSignsWide[i], ArmBase.Arm64.LeadingSignCount((long)wide[i]));
				Check("ArmBase.Arm64.LeadingSignCount, nint", leadingSignsWide[i], ArmBase.Arm64.LeadingSignCount((nint)(long)wide[i]));
				Check("ArmBase.Arm64.ReverseElementBits, ulong", (long)reversedWide[i], (long)ArmBase.Arm64.ReverseElementBits(wide[i]));
				Check("ArmBase.Arm64.ReverseElementBits, long", (long)reversedWide[i], ArmBase.Arm64.ReverseElementBits((long)wide[i]));
			}
		}

		if (AdvSimd.IsSupported)
		{
			Vector128<int> a = Vector128.Create(ia);
			Vector128<int> b = Vector128.Create(ib);
			Vector128<short> s = Vector128.Create(sa);
			Vector128<short> t = Vector128.Create(sb);
			Vector128<byte> p = Vector128.Create(ba);
			Vector128<byte> q = Vector128.Create(bb);
			Vector128<float> f = Vector128.Create(fa);
			Vector128<float> g = Vector128.Create(fb);
			Check("AdvSimd.Add", add, AdvSimd.Add(a, b));
			Check("AdvSimd.Subtract", subtract, AdvSimd.Subtract(Vector128.Create(la), Vector128.Create(lb)));
			Check("AdvSimd.Multiply", multiply, AdvSimd.Multiply(f, g));
			Check("AdvSimd.Multiply", multiplyShorts, AdvSimd.Multiply(s, t));
			Check("AdvSimd.AddSaturate", addSaturate, AdvSimd.AddSaturate(p, q));
			Check("AdvSimd.SubtractSaturate", subtractSaturate, AdvSimd.SubtractSaturate(s, t));
			Check("AdvSimd.Min", min, AdvSimd.Min(s, t));
			Check("AdvSimd.Max", max, AdvSimd.Max(Vector128.Create(ua), Vector128.Create(ub)));
			Check("AdvSimd.Max", maxFloats, AdvSimd.Max(f, g));
			Check("AdvSimd.CompareEqual", equal, AdvSimd.CompareEqual(a, b));
			Check("AdvSimd.CompareGreaterThan", greater, AdvSimd.CompareGreaterThan(a, b));
			Check("AdvSimd.CompareGreaterThanOrEqual", greaterOrEqual, AdvSimd.CompareGreaterThanOrEqual(Vector128.Create(ua), Vector128.Create(ub)));
			Check("AdvSimd.CompareLessThan", less, AdvSimd.CompareLessThan(f, g).AsInt32());
			Check("AdvSimd.And", and, AdvSimd.And(f, g));
			Check("AdvSimd.Xor", xor, AdvSimd.Xor(a, b));
			Check("AdvSimd.Or", xor, AdvSimd.Or(AdvSimd.BitwiseClear(a, b), AdvSimd.BitwiseClear(b, a)));
			Check("AdvSimd.BitwiseClear", clear, AdvSimd.BitwiseClear(a, b));
			Check("AdvSimd.OrNot", orNot, AdvSimd.OrNot(a, b));
			Check("AdvSimd.Not", not, AdvSimd.Not(a));
			Check("AdvSimd.Not", notLongs, AdvSimd.Not(Vector128.Create(la)));
			Check("AdvSimd.BitwiseSelect", select, AdvSimd.BitwiseSelect(Vector128.Create(-1, 0, -1, 0), a, b));
			Check("AdvSimd.BitwiseSelect", selectFloats, AdvSimd.BitwiseSelect(AdvSimd.CompareLessThan(f, g), f, g));
			Check("AdvSimd.Abs", abs, AdvSimd.Abs(a));
			Check("AdvSimd.Abs", absFloats, AdvSimd.Abs(f));
			Check("AdvSimd.Negate", negate, AdvSimd.Negate(s));
			Check("AdvSimd.AbsoluteDifference", difference, AdvSimd.AbsoluteDifference(p, q));
			Check("AdvSimd.MultiplyAdd", multiplyAdd, AdvSimd.MultiplyAdd(a, b, Vector128.Create(3)));
			Check("AdvSimd.FusedMultiplyAdd", fused, AdvSimd.FusedMultiplyAdd(Vector128.Create(z), Vector128.Create(x), Vector128.Create(y)));
			Check("AdvSimd.ShiftLeftLogical", shiftLeft, AdvSimd.ShiftLeftLogical(a.AsUInt32(), 3).AsInt32());
			Check("AdvSimd.ShiftRightArithmetic", shiftRight, AdvSimd.ShiftRightArithmetic(a, 2));
			Check("AdvSimd.ShiftRightLogical", shiftRightLogical, AdvSimd.ShiftRightLogical(a, 4));
			Check("AdvSimd.ShiftLogical", shiftVariable, AdvSimd.ShiftLogical(Vector128.Create(ua), Vector128.Create(1, -1, 3, -3)));
			Check("AdvSimd.PopCount", popCount, AdvSimd.PopCount(p));
			Check("AdvSimd.LeadingZeroCount", leading, AdvSimd.LeadingZeroCount(a));
			Check("AdvSimd.ReverseElement8", reverse, AdvSimd.ReverseElement8(s.AsUInt16()));
			Check("AdvSimd.DuplicateToVector128", duplicate, AdvSimd.DuplicateToVector128(2.5f));
			Check("AdvSimd.Extract", extract, AdvSimd.Extract(a, 2));
			Check("AdvSimd.Insert", insert, AdvSimd.Insert(a, 1, 99));
			Check("AdvSimd.ExtractVector128", extractVector, AdvSimd.ExtractVector128(a, b, 1));
			Check("AdvSimd.ConvertToInt32RoundToZero", truncated, AdvSimd.ConvertToInt32RoundToZero(f));
			Check("AdvSimd.ConvertToInt32RoundToEven", nearestInt, AdvSimd.ConvertToInt32RoundToEven(f));
			Check("AdvSimd.ConvertToSingle", toFloat, AdvSimd.ConvertToSingle(a));
			Check("AdvSimd.Floor", floor, AdvSimd.Floor(f));
			Check("AdvSimd.Ceiling", ceiling, AdvSimd.Ceiling(f));
			Check("AdvSimd.RoundToNearest", nearest, AdvSimd.RoundToNearest(f));

			byte[] memory = new byte[32];
			fixed (byte* left = ba)
			fixed (byte* right = bb)
			fixed (byte* destination = memory)
			{
				AdvSimd.Store(destination + 5, AdvSimd.Xor(AdvSimd.LoadVector128(left), AdvSimd.LoadVector128(right)));
			}
			Check("AdvSimd.Store", stored, Vector128.Create(memory));
			Check("AdvSimd.Store", Each(16, i => stored[i + 16]), Vector128.Create(memory, 16));
		}

		if (AdvSimd.Arm64.IsSupported)
		{
			Vector128<int> a = Vector128.Create(ia);
			Vector128<int> b = Vector128.Create(ib);
			Vector128<double> d = Vector128.Create(da);
			Vector128<double> e = Vector128.Create(db);
			Check("AdvSimd.Arm64.Divide", divide, AdvSimd.Arm64.Divide(Vector128.Create(fa), Vector128.Create(fb)));
			Check("AdvSimd.Arm64.Sqrt", sqrt, AdvSimd.Arm64.Sqrt(AdvSimd.Abs(Vector128.Create(fa))));
			Check("AdvSimd.Arm64.Add", addDoubles, AdvSimd.Arm64.Add(d, e));
			Check("AdvSimd.Arm64.Multiply", multiplyDoubles, AdvSimd.Arm64.Multiply(d, e));
			Check("AdvSimd.Arm64.CompareEqual", equalLongs, AdvSimd.Arm64.CompareEqual(Vector128.Create(la), Vector128.Create(lb)));
			Check("AdvSimd.Arm64.CompareLessThan", lessDoubles, AdvSimd.Arm64.CompareLessThan(d, e).AsInt64());
			Check("AdvSimd.Arm64.Abs", absLongs, AdvSimd.Arm64.Abs(Vector128.Create(lb)));
			Check("AdvSimd.Arm64.AddPairwise", pairwise, AdvSimd.Arm64.AddPairwise(a, b));
			Check("AdvSimd.Arm64.ZipLow", zipLow, AdvSimd.Arm64.ZipLow(a, b));
			Check("AdvSimd.Arm64.ZipHigh", zipHigh, AdvSimd.Arm64.ZipHigh(Vector128.Create(sa), Vector128.Create(sb)));
			Check("AdvSimd.Arm64.UnzipEven", unzipEven, AdvSimd.Arm64.UnzipEven(a, b));
			Check("AdvSimd.Arm64.UnzipOdd", unzipOdd, AdvSimd.Arm64.UnzipOdd(a, b));
			Check("AdvSimd.Arm64.VectorTableLookup", lookup, AdvSimd.Arm64.VectorTableLookup(Vector128.Create(ba),
				Vector128.Create((byte)15, 14, 13, 12, 0x80, 10, 9, 8, 7, 0xFF, 5, 4, 3, 2, 0x8F, 0)));
			Check("AdvSimd.Arm64.ConvertToDouble", toDouble, AdvSimd.Arm64.ConvertToDouble(Vector128.Create(lb)));
		}
	}

	private static int Main()
	{
		for (int i = 0; i < 32; i++)
		{
			ba[i] = (byte)(i * 37 + 11);
			bb[i] = (byte)(255 - i * 13);
		}
		ba[3] = 255;
		bb[3] = 255;
		ba[4] = 0;
		bb[9] = ba[9];

		TestSse();
		TestSse2();
		TestSse3();
		TestSse41();
		TestBits();
		TestAvx();
		TestAvx2();
		TestFma();
		TestAvx512F();
		TestAvx512Floats();
		TestAvx512BW();
		TestAvx512Others();
		TestAvx512Masks();
		TestAvx512Numbers();
		TestAvx512Rounding();
		TestAddresses();
		TestArm();
		TestExtensions();

		Console.WriteLine(failures == 0 ? "all intrinsics agree" : failures.ToString() + " mismatches");
		return failures;
	}
}
