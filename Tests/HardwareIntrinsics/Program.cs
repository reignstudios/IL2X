using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

// Hardware intrinsics: the classes of System.Runtime.Intrinsics.X86 and System.Runtime.Intrinsics.Arm, used the
// way they are meant to be used, behind a test of IsSupported.
//
// Every operation is computed twice: by plain code, whose result is printed, and by the intrinsic, when the
// SIMD permutation the program is compiled for has it. The two must agree; the exit code is the number of
// operations where they did not. The output is therefore the same in every permutation (and on .NET), while
// each permutation runs a different part of the intrinsics: none of them with --simd none, all with avx2.
internal static unsafe class Program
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

	// ---- ARM: NEON ----

	private static ulong MultiplyHigh(ulong left, ulong right)
	{
		ulong leftLow = (uint)left, leftHigh = left >> 32, rightLow = (uint)right, rightHigh = right >> 32;
		ulong low = leftLow * rightLow;
		ulong middle = leftHigh * rightLow + (low >> 32);
		ulong carry = leftLow * rightHigh + (uint)middle;
		return leftHigh * rightHigh + (middle >> 32) + (carry >> 32);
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

		if (ArmBase.IsSupported)
		{
			for (int i = 0; i < values.Length; i++) Check("ArmBase.LeadingZeroCount", leadingScalar[i], ArmBase.LeadingZeroCount(values[i]));
		}

		if (ArmBase.Arm64.IsSupported)
		{
			for (int i = 0; i < values.Length; i++)
			{
				Check("ArmBase.Arm64.LeadingZeroCount", leadingWide[i], ArmBase.Arm64.LeadingZeroCount(wide[i]));
				Check("ArmBase.Arm64.LeadingSignCount", leadingSigns[i], ArmBase.Arm64.LeadingSignCount((int)values[i]));
				Check("ArmBase.Arm64.MultiplyHigh", (long)high[i], (long)ArmBase.Arm64.MultiplyHigh(wide[i], 0xFEDCBA9876543210));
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
		TestArm();

		Console.WriteLine(failures == 0 ? "all intrinsics agree" : failures.ToString() + " mismatches");
		return failures;
	}
}
