using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Extensions.Arm;

// Half precision numbers on ARM64 (the classes HalfConvert, Fp16 and Fp16Fml): a number is its 16 bits in a
// vector of ushort. Plain code computes every result for the same numbers, in double precision, which holds
// every sum, difference and product of two such numbers exactly, and rounds it once. One number made of all
// results of a method is printed, and the method has to agree, element by element, in a build that has its
// class. Every NaN counts as the same number, and the numbers have no signalling NaN.
internal static partial class Program
{
	private static double H(ushort half) => FromHalf(half);
	private static bool HalfNaN(ushort half) => (half & 0x7C00) == 0x7C00 && (half & 0x3FF) != 0;
	private static bool HalfZero(ushort half) => (half & 0x7FFF) == 0;
	private static bool HalfInfinite(ushort half) => (half & 0x7FFF) == 0x7C00;
	private static ushort HalfSame(ushort half) => HalfNaN(half) ? (ushort)0x7E00 : half;
	private static ushort Mask(bool holds) => holds ? (ushort)0xFFFF : (ushort)0;

	/// <summary>A double as a half precision number, rounded to the nearest one and to the even one of two.</summary>
	private static ushort HalfOf(double value)
	{
		if (double.IsNaN(value)) return 0x7E00;
		ulong bits = (ulong)BitConverter.DoubleToInt64Bits(value);
		int top = (int)(bits >> 63) << 15;
		double magnitude = Math.Abs(value);
		if (magnitude == 0) return (ushort)top;
		if (double.IsInfinity(magnitude)) return (ushort)(top | 0x7C00);
		// a half precision number from 2^e up is a multiple of 2^(e - 10), and none is finer than 2^-24
		int e = Math.Max((int)(bits >> 52 & 0x7FF) - 1023, -14);
		if (e > 15) return (ushort)(top | 0x7C00);
		double scaled = magnitude * BitConverter.Int64BitsToDouble((long)(1023 + 10 - e) << 52);
		double whole = Math.Floor(scaled), rest = scaled - whole;
		int kept = (int)whole;
		if (rest > 0.5 || (rest == 0.5 && (kept & 1) != 0)) kept++;
		if (kept == 2048) { kept = 1024; e++; }
		if (kept < 1024) return (ushort)(top | kept);
		if (e > 15) return (ushort)(top | 0x7C00);
		return (ushort)(top | (e + 15) << 10 | (kept - 1024));
	}

	private static ushort HalfMax(ushort a, ushort b)
	{
		if (HalfNaN(a) || HalfNaN(b)) return 0x7E00;
		if (HalfZero(a) && HalfZero(b)) return (ushort)(a & b);
		return H(a) > H(b) ? a : b;
	}

	private static ushort HalfMin(ushort a, ushort b)
	{
		if (HalfNaN(a) || HalfNaN(b)) return 0x7E00;
		if (HalfZero(a) && HalfZero(b)) return (ushort)(a | b);
		return H(a) < H(b) ? a : b;
	}

	private static ushort HalfMultiplyExtended(ushort a, ushort b)
	{
		if ((HalfZero(a) && HalfInfinite(b)) || (HalfInfinite(a) && HalfZero(b))) return (ushort)(0x4000 | ((a ^ b) & 0x8000));
		return HalfOf(H(a) * H(b));
	}

	/// <summary>
	/// addend + left * right, rounded once. The product is exact as a double. The sum may not be: then the
	/// double is moved to its neighbour with an odd last bit on the side of the exact sum, which rounds to the
	/// half precision number the exact sum rounds to.
	/// </summary>
	private static ushort HalfFused(ushort addend, double left, ushort right)
	{
		double product = left * H(right), other = H(addend);
		double sum = product + other;
		if (double.IsNaN(sum) || double.IsInfinity(sum)) return HalfOf(sum);
		double part = sum - product;
		double error = (product - (sum - part)) + (other - part);
		if (error != 0)
		{
			long bits = BitConverter.DoubleToInt64Bits(sum);
			if ((bits & 1) == 0) sum = BitConverter.Int64BitsToDouble(bits + ((error > 0) == (sum > 0) ? 1 : -1));
		}
		return HalfOf(sum);
	}

	/// <summary>A rounded number as a whole number of 16 bits: the nearest limit outside the range, and 0 for a NaN.</summary>
	private static int HalfWhole(double rounded, int low, int high)
	{
		if (double.IsNaN(rounded)) return 0;
		return rounded < low ? low : rounded > high ? high : (int)rounded;
	}

	// 64 half precision numbers: the edges of the format, numbers that lie between two whole numbers, and others
	private static ushort[] HalfNumbers()
	{
		ushort[] edges =
		{
			0x0000, 0x8000, 0x0001, 0x8001, 0x03FF, 0x0400, 0x3C00, 0xBC00, 0x3E00, 0x4000, 0x7BFF, 0xFBFF, 0x7C00, 0xFC00, 0x7E00, 0xFE00,
			0x3800, 0xB800, 0x4100, 0xC100, 0x4600, 0xC600, 0x3400, 0x3BFF, 0x3C01, 0x7800, 0xF800, 0x77FF, 0x7801, 0x7B00, 0x4700, 0xC900,
			0x0002, 0x0200, 0x8200, 0x6400, 0x63FF, 0x6800, 0x0C00, 0x1000
		};
		ushort[] numbers = new ushort[64];
		Array.Copy(edges, numbers, edges.Length);
		for (int i = edges.Length; i < numbers.Length; i++)
		{
			ushort next = (ushort)(Next() >> 20);
			numbers[i] = HalfNaN(next) ? (ushort)(next & 0x83FF | 0x3800) : next;
		}
		return numbers;
	}

	private const int HalfRounds = 16;
	private static ushort[] halfNumbers = Array.Empty<ushort>();

	private static ushort[] HalfOperand(int round, int which) => which == 0 ? halfNumbers
		: Each(halfNumbers.Length, i => halfNumbers[(i * (which == 1 ? 7 : 11) + round * (which == 1 ? 5 : 3) + which) % halfNumbers.Length]);

	private static void HalfAgree(string name, ref bool supported, ushort[] expected, int start, ushort[] actual)
	{
		for (int i = 0; i < actual.Length && supported; i++)
		{
			if (HalfSame(expected[start + i]) != HalfSame(actual[i])) { Fail(name + " at " + (start + i).ToString() + ": " + Hex(actual[i], 4) + " for " + Hex(expected[start + i], 4)); supported = false; }
		}
	}

	private static ulong HalfFold(ulong all, ushort[] values)
	{
		for (int i = 0; i < values.Length; i++) all = (all ^ HalfSame(values[i])) * 0x100000001B3;
		return all;
	}

	private static ushort[] Elements(Vector128<ushort> value) => Each(8, i => value.GetElement(i));
	private static ushort[] Elements(Vector64<ushort> value) => Each(4, i => value.GetElement(i));

	private static void HalfOne(string name, Func<ushort, ushort> plain, Func<Vector128<ushort>, Vector128<ushort>> wide, Func<Vector64<ushort>, Vector64<ushort>> narrow)
	{
		bool supported = Fp16.IsSupported;
		ushort[] expected = Each(halfNumbers.Length, i => plain(halfNumbers[i]));
		for (int i = 0; i < halfNumbers.Length && supported; i += 8)
		{
			HalfAgree(name + " 128", ref supported, expected, i, Elements(wide(Vector128.Create(halfNumbers, i))));
			HalfAgree(name + " 64", ref supported, expected, i, Elements(narrow(Vector64.Create(halfNumbers, i))));
			HalfAgree(name + " 64", ref supported, expected, i + 4, Elements(narrow(Vector64.Create(halfNumbers, i + 4))));
		}
		Console.WriteLine(name + ": " + Hex(HalfFold(0xCBF29CE484222325, expected), 16));
	}

	private static void HalfTwo(string name, Func<ushort, ushort, ushort> plain, Func<Vector128<ushort>, Vector128<ushort>, Vector128<ushort>> wide,
		Func<Vector64<ushort>, Vector64<ushort>, Vector64<ushort>> narrow, bool pairs)
	{
		bool supported = Fp16.IsSupported;
		ulong all = 0xCBF29CE484222325;
		for (int round = 0; round < HalfRounds; round++)
		{
			ushort[] left = HalfOperand(round, 0), right = HalfOperand(round, 1);
			if (!pairs)
			{
				ushort[] expected = Each(left.Length, i => plain(left[i], right[i]));
				all = HalfFold(all, expected);
				for (int i = 0; i < left.Length && supported; i += 8)
				{
					HalfAgree(name + " 128", ref supported, expected, i, Elements(wide(Vector128.Create(left, i), Vector128.Create(right, i))));
					HalfAgree(name + " 64", ref supported, expected, i, Elements(narrow(Vector64.Create(left, i), Vector64.Create(right, i))));
					HalfAgree(name + " 64", ref supported, expected, i + 4, Elements(narrow(Vector64.Create(left, i + 4), Vector64.Create(right, i + 4))));
				}
				continue;
			}
			// the pairs of neighbours of left, then of right: of eight numbers each, and of four
			for (int i = 0; i < left.Length; i += 8)
			{
				ushort[] of8 = Each(8, k => k < 4 ? plain(left[i + 2 * k], left[i + 2 * k + 1]) : plain(right[i + 2 * k - 8], right[i + 2 * k - 7]));
				ushort[] of4 = Each(4, k => k < 2 ? plain(left[i + 2 * k], left[i + 2 * k + 1]) : plain(right[i + 2 * k - 4], right[i + 2 * k - 3]));
				all = HalfFold(HalfFold(all, of8), of4);
				if (!supported) continue;
				HalfAgree(name + " 128", ref supported, of8, 0, Elements(wide(Vector128.Create(left, i), Vector128.Create(right, i))));
				HalfAgree(name + " 64", ref supported, of4, 0, Elements(narrow(Vector64.Create(left, i), Vector64.Create(right, i))));
			}
		}
		Console.WriteLine(name + ": " + Hex(all, 16));
	}

	private static void HalfThree(string name, Func<ushort, ushort, ushort, ushort> plain, Func<Vector128<ushort>, Vector128<ushort>, Vector128<ushort>, Vector128<ushort>> wide,
		Func<Vector64<ushort>, Vector64<ushort>, Vector64<ushort>, Vector64<ushort>> narrow)
	{
		bool supported = Fp16.IsSupported;
		ulong all = 0xCBF29CE484222325;
		for (int round = 0; round < HalfRounds; round++)
		{
			ushort[] first = HalfOperand(round, 0), left = HalfOperand(round, 1), right = HalfOperand(round, 2);
			ushort[] expected = Each(first.Length, i => plain(first[i], left[i], right[i]));
			all = HalfFold(all, expected);
			for (int i = 0; i < first.Length && supported; i += 8)
			{
				HalfAgree(name + " 128", ref supported, expected, i, Elements(wide(Vector128.Create(first, i), Vector128.Create(left, i), Vector128.Create(right, i))));
				HalfAgree(name + " 64", ref supported, expected, i, Elements(narrow(Vector64.Create(first, i), Vector64.Create(left, i), Vector64.Create(right, i))));
				HalfAgree(name + " 64", ref supported, expected, i + 4, Elements(narrow(Vector64.Create(first, i + 4), Vector64.Create(left, i + 4), Vector64.Create(right, i + 4))));
			}
		}
		Console.WriteLine(name + ": " + Hex(all, 16));
	}

	private static void FloatAgree(string name, ref bool supported, float[] expected, int start, int count, Func<int, float> actual)
	{
		for (int i = 0; i < count && supported; i++)
		{
			if (Bits(expected[start + i]) != Bits(actual(i))) { Fail(name + " at " + (start + i).ToString() + ": " + Hex(Bits(actual(i)), 8) + " for " + Hex(Bits(expected[start + i]), 8)); supported = false; }
		}
	}

	// the products of the lower (upper) half precision numbers of two vectors, added to or subtracted from floats
	private static void HalfWiden(string name, int upper, bool subtract, Func<Vector128<float>, Vector128<ushort>, Vector128<ushort>, Vector128<float>> wide,
		Func<Vector64<float>, Vector64<ushort>, Vector64<ushort>, Vector64<float>> narrow, Func<Vector128<float>, Vector128<ushort>, Vector128<ushort>, int, Vector128<float>> selected)
	{
		bool supported = Fp16Fml.IsSupported;
		ulong all = 0xCBF29CE484222325;
		for (int round = 0; round < HalfRounds; round++)
		{
			ushort[] left = HalfOperand(round, 1), right = HalfOperand(round, 2);
			float[] first = Each(left.Length, i => (i + round) % 9 == 0 ? FromHalf(halfNumbers[(i + round) % halfNumbers.Length]) : NextSingle());
			for (int i = 0; i < left.Length; i += 8)
			{
				// of eight numbers each: the four lower or the four upper ones; of four: the two lower or the two upper ones
				float[] of8 = Each(4, k => MathF.FusedMultiplyAdd(subtract ? -FromHalf(left[i + upper * 4 + k]) : FromHalf(left[i + upper * 4 + k]), FromHalf(right[i + upper * 4 + k]), first[i + k]));
				float[] of4 = Each(2, k => MathF.FusedMultiplyAdd(subtract ? -FromHalf(left[i + upper * 2 + k]) : FromHalf(left[i + upper * 2 + k]), FromHalf(right[i + upper * 2 + k]), first[i + k]));
				int index = (i / 8 + round) % 8;
				float[] by = Each(4, k => MathF.FusedMultiplyAdd(subtract ? -FromHalf(left[i + upper * 4 + k]) : FromHalf(left[i + upper * 4 + k]), FromHalf(right[i + index]), first[i + k]));
				for (int k = 0; k < 4; k++) all = ((all ^ Bits(of8[k])) * 0x100000001B3 ^ Bits(by[k])) * 0x100000001B3;
				for (int k = 0; k < 2; k++) all = (all ^ Bits(of4[k])) * 0x100000001B3;
				if (!supported) continue;
				Vector128<float> to8 = wide(Vector128.Create(first, i), Vector128.Create(left, i), Vector128.Create(right, i));
				FloatAgree(name + " 128", ref supported, of8, 0, 4, k => to8.GetElement(k));
				Vector64<float> to4 = narrow(Vector64.Create(first, i), Vector64.Create(left, i), Vector64.Create(right, i));
				FloatAgree(name + " 64", ref supported, of4, 0, 2, k => to4.GetElement(k));
				Vector128<float> toBy = selected(Vector128.Create(first, i), Vector128.Create(left, i), Vector128.Create(right, i), index);
				FloatAgree(name + " by element", ref supported, by, 0, 4, k => toBy.GetElement(k));
			}
		}
		Console.WriteLine(name + ": " + Hex(all, 16));
	}

	private static void TestHalf()
	{
		string classes = "";
		if (HalfConvert.IsSupported) classes += " halfconvert";
		if (Fp16.IsSupported) classes += " fp16";
		if (Fp16Fml.IsSupported) classes += " fp16fml";
		if (classes.Length != 0) Console.Error.WriteLine("half precision classes of ARM this build has:" + classes);
		Check("HalfConvert.Arm64", HalfConvert.IsSupported, HalfConvert.Arm64.IsSupported);
		Check("Fp16.Arm64", Fp16.IsSupported, Fp16.Arm64.IsSupported);
		Check("Fp16Fml.Arm64", Fp16Fml.IsSupported, Fp16Fml.Arm64.IsSupported);
		Check("Fp16Fml has Fp16", Fp16Fml.IsSupported, Fp16Fml.IsSupported && Fp16.IsSupported);

		halfNumbers = HalfNumbers();

		// the conversions every ARM64 CPU has
		bool convert = HalfConvert.IsSupported;
		float[] singles = Each(halfNumbers.Length, i => FromHalf(halfNumbers[i]));
		float[] others = Each(halfNumbers.Length, i => i % 3 == 0 ? singles[i] : i % 3 == 1 ? NextSingle() / 512f : singles[i] * 1.0001f);
		ushort[] back = Each(halfNumbers.Length, i => ToHalf(others[i], 0));
		Console.WriteLine("HalfConvert.ConvertToSingle: " + Hex(Fold(singles), 16));
		Console.WriteLine("HalfConvert.ConvertToHalf: " + Hex(HalfFold(0xCBF29CE484222325, back), 16));
		for (int i = 0; i < halfNumbers.Length && convert; i += 8)
		{
			Vector128<float> low = HalfConvert.ConvertToSingle(Vector64.Create(halfNumbers, i)), high = HalfConvert.ConvertToSingleUpper(Vector128.Create(halfNumbers, i));
			FloatAgree("HalfConvert.ConvertToSingle", ref convert, singles, i, 4, k => low.GetElement(k));
			FloatAgree("HalfConvert.ConvertToSingleUpper", ref convert, singles, i + 4, 4, k => high.GetElement(k));
			Vector64<ushort> lower = HalfConvert.ConvertToHalf(Vector128.Create(others, i));
			HalfAgree("HalfConvert.ConvertToHalf", ref convert, back, i, Elements(lower));
			HalfAgree("HalfConvert.ConvertToHalfUpper", ref convert, back, i, Elements(HalfConvert.ConvertToHalfUpper(lower, Vector128.Create(others, i + 4))));
			if (convert && Bits(HalfConvert.ConvertToSingle(halfNumbers[i])) != Bits(singles[i])) { Fail("HalfConvert.ConvertToSingle of one number"); convert = false; }
			if (convert && HalfSame(HalfConvert.ConvertToHalf(others[i])) != HalfSame(back[i])) { Fail("HalfConvert.ConvertToHalf of one number"); convert = false; }
		}

		HalfTwo("Fp16.Add", (a, b) => HalfOf(H(a) + H(b)), (a, b) => Fp16.Add(a, b), (a, b) => Fp16.Add(a, b), pairs: false);
		HalfTwo("Fp16.Subtract", (a, b) => HalfOf(H(a) - H(b)), (a, b) => Fp16.Subtract(a, b), (a, b) => Fp16.Subtract(a, b), pairs: false);
		HalfTwo("Fp16.Multiply", (a, b) => HalfOf(H(a) * H(b)), (a, b) => Fp16.Multiply(a, b), (a, b) => Fp16.Multiply(a, b), pairs: false);
		HalfTwo("Fp16.Divide", (a, b) => HalfOf(H(a) / H(b)), (a, b) => Fp16.Divide(a, b), (a, b) => Fp16.Divide(a, b), pairs: false);
		HalfTwo("Fp16.Max", HalfMax, (a, b) => Fp16.Max(a, b), (a, b) => Fp16.Max(a, b), pairs: false);
		HalfTwo("Fp16.Min", HalfMin, (a, b) => Fp16.Min(a, b), (a, b) => Fp16.Min(a, b), pairs: false);
		HalfTwo("Fp16.MaxNumber", (a, b) => HalfNaN(a) && !HalfNaN(b) ? b : HalfNaN(b) && !HalfNaN(a) ? a : HalfMax(a, b), (a, b) => Fp16.MaxNumber(a, b), (a, b) => Fp16.MaxNumber(a, b), pairs: false);
		HalfTwo("Fp16.MinNumber", (a, b) => HalfNaN(a) && !HalfNaN(b) ? b : HalfNaN(b) && !HalfNaN(a) ? a : HalfMin(a, b), (a, b) => Fp16.MinNumber(a, b), (a, b) => Fp16.MinNumber(a, b), pairs: false);
		HalfTwo("Fp16.AbsoluteDifference", (a, b) => HalfOf(Math.Abs(H(a) - H(b))), (a, b) => Fp16.AbsoluteDifference(a, b), (a, b) => Fp16.AbsoluteDifference(a, b), pairs: false);
		HalfTwo("Fp16.MultiplyExtended", HalfMultiplyExtended, (a, b) => Fp16.MultiplyExtended(a, b), (a, b) => Fp16.MultiplyExtended(a, b), pairs: false);
		HalfTwo("Fp16.AddPairwise", (a, b) => HalfOf(H(a) + H(b)), (a, b) => Fp16.AddPairwise(a, b), (a, b) => Fp16.AddPairwise(a, b), pairs: true);
		HalfTwo("Fp16.MaxPairwise", HalfMax, (a, b) => Fp16.MaxPairwise(a, b), (a, b) => Fp16.MaxPairwise(a, b), pairs: true);
		HalfTwo("Fp16.MinPairwise", HalfMin, (a, b) => Fp16.MinPairwise(a, b), (a, b) => Fp16.MinPairwise(a, b), pairs: true);
		HalfTwo("Fp16.MaxNumberPairwise", (a, b) => HalfNaN(a) && !HalfNaN(b) ? b : HalfNaN(b) && !HalfNaN(a) ? a : HalfMax(a, b), (a, b) => Fp16.MaxNumberPairwise(a, b), (a, b) => Fp16.MaxNumberPairwise(a, b), pairs: true);
		HalfTwo("Fp16.MinNumberPairwise", (a, b) => HalfNaN(a) && !HalfNaN(b) ? b : HalfNaN(b) && !HalfNaN(a) ? a : HalfMin(a, b), (a, b) => Fp16.MinNumberPairwise(a, b), (a, b) => Fp16.MinNumberPairwise(a, b), pairs: true);
		HalfOne("Fp16.Abs", a => (ushort)(a & 0x7FFF), a => Fp16.Abs(a), a => Fp16.Abs(a));
		HalfOne("Fp16.Negate", a => (ushort)(a ^ 0x8000), a => Fp16.Negate(a), a => Fp16.Negate(a));
		HalfOne("Fp16.Sqrt", a => HalfOf(Math.Sqrt(H(a))), a => Fp16.Sqrt(a), a => Fp16.Sqrt(a));
		HalfOne("Fp16.RoundToNearest", a => HalfOf(Math.Round(H(a), MidpointRounding.ToEven)), a => Fp16.RoundToNearest(a), a => Fp16.RoundToNearest(a));
		HalfOne("Fp16.RoundAwayFromZero", a => HalfOf(Math.Round(H(a), MidpointRounding.AwayFromZero)), a => Fp16.RoundAwayFromZero(a), a => Fp16.RoundAwayFromZero(a));
		HalfOne("Fp16.RoundToNegativeInfinity", a => HalfOf(Math.Floor(H(a))), a => Fp16.RoundToNegativeInfinity(a), a => Fp16.RoundToNegativeInfinity(a));
		HalfOne("Fp16.RoundToPositiveInfinity", a => HalfOf(Math.Ceiling(H(a))), a => Fp16.RoundToPositiveInfinity(a), a => Fp16.RoundToPositiveInfinity(a));
		HalfOne("Fp16.RoundToZero", a => HalfOf(Math.Truncate(H(a))), a => Fp16.RoundToZero(a), a => Fp16.RoundToZero(a));
		HalfThree("Fp16.FusedMultiplyAdd", (a, b, c) => HalfFused(a, H(b), c), (a, b, c) => Fp16.FusedMultiplyAdd(a, b, c), (a, b, c) => Fp16.FusedMultiplyAdd(a, b, c));
		HalfThree("Fp16.FusedMultiplySubtract", (a, b, c) => HalfFused(a, -H(b), c), (a, b, c) => Fp16.FusedMultiplySubtract(a, b, c), (a, b, c) => Fp16.FusedMultiplySubtract(a, b, c));
		HalfTwo("Fp16.CompareEqual", (a, b) => Mask(H(a) == H(b)), (a, b) => Fp16.CompareEqual(a, b), (a, b) => Fp16.CompareEqual(a, b), pairs: false);
		HalfTwo("Fp16.CompareGreaterThan", (a, b) => Mask(H(a) > H(b)), (a, b) => Fp16.CompareGreaterThan(a, b), (a, b) => Fp16.CompareGreaterThan(a, b), pairs: false);
		HalfTwo("Fp16.CompareGreaterThanOrEqual", (a, b) => Mask(H(a) >= H(b)), (a, b) => Fp16.CompareGreaterThanOrEqual(a, b), (a, b) => Fp16.CompareGreaterThanOrEqual(a, b), pairs: false);
		HalfTwo("Fp16.CompareLessThan", (a, b) => Mask(H(a) < H(b)), (a, b) => Fp16.CompareLessThan(a, b), (a, b) => Fp16.CompareLessThan(a, b), pairs: false);
		HalfTwo("Fp16.CompareLessThanOrEqual", (a, b) => Mask(H(a) <= H(b)), (a, b) => Fp16.CompareLessThanOrEqual(a, b), (a, b) => Fp16.CompareLessThanOrEqual(a, b), pairs: false);
		HalfTwo("Fp16.AbsoluteCompareGreaterThan", (a, b) => Mask(Math.Abs(H(a)) > Math.Abs(H(b))), (a, b) => Fp16.AbsoluteCompareGreaterThan(a, b), (a, b) => Fp16.AbsoluteCompareGreaterThan(a, b), pairs: false);
		HalfTwo("Fp16.AbsoluteCompareGreaterThanOrEqual", (a, b) => Mask(Math.Abs(H(a)) >= Math.Abs(H(b))), (a, b) => Fp16.AbsoluteCompareGreaterThanOrEqual(a, b), (a, b) => Fp16.AbsoluteCompareGreaterThanOrEqual(a, b), pairs: false);
		HalfTwo("Fp16.AbsoluteCompareLessThan", (a, b) => Mask(Math.Abs(H(a)) < Math.Abs(H(b))), (a, b) => Fp16.AbsoluteCompareLessThan(a, b), (a, b) => Fp16.AbsoluteCompareLessThan(a, b), pairs: false);
		HalfTwo("Fp16.AbsoluteCompareLessThanOrEqual", (a, b) => Mask(Math.Abs(H(a)) <= Math.Abs(H(b))), (a, b) => Fp16.AbsoluteCompareLessThanOrEqual(a, b), (a, b) => Fp16.AbsoluteCompareLessThanOrEqual(a, b), pairs: false);
		HalfOne("Fp16.ConvertToInt16RoundToZero", a => (ushort)HalfWhole(Math.Truncate(H(a)), -32768, 32767), a => Fp16.ConvertToInt16RoundToZero(a).AsUInt16(), a => Fp16.ConvertToInt16RoundToZero(a).AsUInt16());
		HalfOne("Fp16.ConvertToUInt16RoundToZero", a => (ushort)HalfWhole(Math.Truncate(H(a)), 0, 65535), a => Fp16.ConvertToUInt16RoundToZero(a), a => Fp16.ConvertToUInt16RoundToZero(a));
		HalfOne("Fp16.ConvertToInt16RoundToEven", a => (ushort)HalfWhole(Math.Round(H(a), MidpointRounding.ToEven), -32768, 32767), a => Fp16.ConvertToInt16RoundToEven(a).AsUInt16(), a => Fp16.ConvertToInt16RoundToEven(a).AsUInt16());
		HalfOne("Fp16.ConvertToUInt16RoundToEven", a => (ushort)HalfWhole(Math.Round(H(a), MidpointRounding.ToEven), 0, 65535), a => Fp16.ConvertToUInt16RoundToEven(a), a => Fp16.ConvertToUInt16RoundToEven(a));
		HalfOne("Fp16.ConvertToInt16RoundAwayFromZero", a => (ushort)HalfWhole(Math.Round(H(a), MidpointRounding.AwayFromZero), -32768, 32767), a => Fp16.ConvertToInt16RoundAwayFromZero(a).AsUInt16(), a => Fp16.ConvertToInt16RoundAwayFromZero(a).AsUInt16());
		HalfOne("Fp16.ConvertToUInt16RoundAwayFromZero", a => (ushort)HalfWhole(Math.Round(H(a), MidpointRounding.AwayFromZero), 0, 65535), a => Fp16.ConvertToUInt16RoundAwayFromZero(a), a => Fp16.ConvertToUInt16RoundAwayFromZero(a));
		HalfOne("Fp16.ConvertToInt16RoundToNegativeInfinity", a => (ushort)HalfWhole(Math.Floor(H(a)), -32768, 32767), a => Fp16.ConvertToInt16RoundToNegativeInfinity(a).AsUInt16(), a => Fp16.ConvertToInt16RoundToNegativeInfinity(a).AsUInt16());
		HalfOne("Fp16.ConvertToUInt16RoundToNegativeInfinity", a => (ushort)HalfWhole(Math.Floor(H(a)), 0, 65535), a => Fp16.ConvertToUInt16RoundToNegativeInfinity(a), a => Fp16.ConvertToUInt16RoundToNegativeInfinity(a));
		HalfOne("Fp16.ConvertToInt16RoundToPositiveInfinity", a => (ushort)HalfWhole(Math.Ceiling(H(a)), -32768, 32767), a => Fp16.ConvertToInt16RoundToPositiveInfinity(a).AsUInt16(), a => Fp16.ConvertToInt16RoundToPositiveInfinity(a).AsUInt16());
		HalfOne("Fp16.ConvertToUInt16RoundToPositiveInfinity", a => (ushort)HalfWhole(Math.Ceiling(H(a)), 0, 65535), a => Fp16.ConvertToUInt16RoundToPositiveInfinity(a), a => Fp16.ConvertToUInt16RoundToPositiveInfinity(a));
		HalfOne("Fp16.ConvertToHalf", a => HalfOf((short)a), a => Fp16.ConvertToHalf(a.AsInt16()), a => Fp16.ConvertToHalf(a.AsInt16()));
		HalfOne("Fp16.ConvertToHalfUnsigned", a => HalfOf(a), a => Fp16.ConvertToHalfUnsigned(a), a => Fp16.ConvertToHalfUnsigned(a));

		HalfWiden("Fp16Fml.MultiplyWideningLowerAndAdd", 0, false,
			(r, a, b) => Fp16Fml.MultiplyWideningLowerAndAdd(r, a, b), (r, a, b) => Fp16Fml.MultiplyWideningLowerAndAdd(r, a, b),
			(r, a, b, index) => index switch
			{
				0 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 0),
				1 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 1),
				2 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 2),
				3 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 3),
				4 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 4),
				5 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 5),
				6 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 6),
				_ => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndAdd(r, a, b, 7),
			});
		HalfWiden("Fp16Fml.MultiplyWideningLowerAndSubtract", 0, true,
			(r, a, b) => Fp16Fml.MultiplyWideningLowerAndSubtract(r, a, b), (r, a, b) => Fp16Fml.MultiplyWideningLowerAndSubtract(r, a, b),
			(r, a, b, index) => index switch
			{
				0 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 0),
				1 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 1),
				2 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 2),
				3 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 3),
				4 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 4),
				5 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 5),
				6 => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 6),
				_ => Fp16Fml.MultiplyWideningLowerBySelectedScalarAndSubtract(r, a, b, 7),
			});
		HalfWiden("Fp16Fml.MultiplyWideningUpperAndAdd", 1, false,
			(r, a, b) => Fp16Fml.MultiplyWideningUpperAndAdd(r, a, b), (r, a, b) => Fp16Fml.MultiplyWideningUpperAndAdd(r, a, b),
			(r, a, b, index) => index switch
			{
				0 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 0),
				1 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 1),
				2 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 2),
				3 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 3),
				4 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 4),
				5 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 5),
				6 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 6),
				_ => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndAdd(r, a, b, 7),
			});
		HalfWiden("Fp16Fml.MultiplyWideningUpperAndSubtract", 1, true,
			(r, a, b) => Fp16Fml.MultiplyWideningUpperAndSubtract(r, a, b), (r, a, b) => Fp16Fml.MultiplyWideningUpperAndSubtract(r, a, b),
			(r, a, b, index) => index switch
			{
				0 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 0),
				1 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 1),
				2 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 2),
				3 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 3),
				4 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 4),
				5 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 5),
				6 => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 6),
				_ => Fp16Fml.MultiplyWideningUpperBySelectedScalarAndSubtract(r, a, b, 7),
			});
	}
}
