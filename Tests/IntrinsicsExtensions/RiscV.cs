using System;
using System.Runtime.Intrinsics.Extensions.RiscV;

// The bit manipulation extensions of RISC-V (the classes Zba, Zbb, Zbc and Zbs): every method is one
// instruction on the integer registers. Plain code computes each result for the same numbers and prints one
// number made of all results of a method; the method has to agree, result by result, in a build that has
// its extension.
internal static partial class Program
{
	// numbers at the edges of every width an instruction looks at, and some more
	private static ulong[] RiscNumbers()
	{
		ulong[] edges =
		{
			0, 1, 2, 3, 0x7F, 0x80, 0xFF, 0x100, 0x7FFF, 0x8000, 0xFFFF, 0x10000, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0x100000000,
			0x7FFFFFFFFFFFFFFF, 0x8000000000000000, 0xFFFFFFFFFFFFFFFF, 0xFFFFFFFF00000000, 0x0123456789ABCDEF, 0xFEDCBA9876543210,
			0x00FF00FF00FF00FF, 0x8000000080000000, 0x0000000100000000, 0x00000000FFFFFFFE, 0x0080000000000100, 0x5555555555555555
		};
		ulong[] numbers = new ulong[edges.Length + 36];
		Array.Copy(edges, numbers, edges.Length);
		for (int i = edges.Length; i < numbers.Length; i++) numbers[i] = Next() >> (int)(Next() % 64);
		return numbers;
	}

	private static readonly int[] riscCounts = { 0, 1, 2, 7, 8, 15, 16, 31, 32, 33, 47, 63, 64, 65, 95, 127, -1, -32, -63, -64, 1000 };

	private delegate ulong RiscOne(ulong value);
	private delegate ulong RiscTwo(ulong left, ulong right);
	private delegate ulong RiscCount(ulong value, int count);

	private static void Risc(string name, bool supported, ulong[] numbers, RiscOne plain, RiscOne actual)
	{
		ulong all = 0xCBF29CE484222325;
		for (int i = 0; i < numbers.Length; i++)
		{
			ulong expected = plain(numbers[i]);
			all = (all ^ expected) * 0x100000001B3;
			if (supported && actual(numbers[i]) != expected) { Fail(name + " of " + Hex(numbers[i], 16) + ": " + Hex(actual(numbers[i]), 16)); supported = false; }
		}
		Console.WriteLine(name + ": " + Hex(all, 16));
	}

	private static void Risc(string name, bool supported, ulong[] numbers, RiscTwo plain, RiscTwo actual)
	{
		ulong all = 0xCBF29CE484222325;
		for (int i = 0; i < numbers.Length; i++)
		{
			for (int j = 0; j < numbers.Length; j++)
			{
				ulong expected = plain(numbers[i], numbers[j]);
				all = (all ^ expected) * 0x100000001B3;
				if (supported && actual(numbers[i], numbers[j]) != expected) { Fail(name + " of " + Hex(numbers[i], 16) + " and " + Hex(numbers[j], 16) + ": " + Hex(actual(numbers[i], numbers[j]), 16)); supported = false; }
			}
		}
		Console.WriteLine(name + ": " + Hex(all, 16));
	}

	private static void Risc(string name, bool supported, ulong[] numbers, RiscCount plain, RiscCount actual)
	{
		ulong all = 0xCBF29CE484222325;
		for (int i = 0; i < numbers.Length; i++)
		{
			for (int j = 0; j < riscCounts.Length; j++)
			{
				ulong expected = plain(numbers[i], riscCounts[j]);
				all = (all ^ expected) * 0x100000001B3;
				if (supported && actual(numbers[i], riscCounts[j]) != expected) { Fail(name + " of " + Hex(numbers[i], 16) + " by " + riscCounts[j].ToString() + ": " + Hex(actual(numbers[i], riscCounts[j]), 16)); supported = false; }
			}
		}
		Console.WriteLine(name + ": " + Hex(all, 16));
	}

	private static int PlainLeadingZeros(ulong value, int bits)
	{
		int count = 0;
		for (int i = bits - 1; i >= 0 && ((value >> i) & 1) == 0; i--) count++;
		return count;
	}

	private static int PlainTrailingZeros(ulong value, int bits)
	{
		int count = 0;
		for (int i = 0; i < bits && ((value >> i) & 1) == 0; i++) count++;
		return count;
	}

	private static int PlainOnes(ulong value, int bits)
	{
		int count = 0;
		for (int i = 0; i < bits; i++) count += (int)((value >> i) & 1);
		return count;
	}

	private static ulong PlainRotateLeft(ulong value, int count, int bits)
	{
		ulong result = 0;
		for (int i = 0; i < bits; i++) result |= ((value >> i) & 1) << (((i + count) % bits + bits) % bits);
		return result;
	}

	private static ulong PlainOrCombine(ulong value)
	{
		ulong result = 0;
		for (int i = 0; i < 64; i += 8) if (((value >> i) & 0xFF) != 0) result |= 0xFFul << i;
		return result;
	}

	private static ulong PlainReverseBytes(ulong value)
	{
		ulong result = 0;
		for (int i = 0; i < 64; i += 8) result |= ((value >> i) & 0xFF) << (56 - i);
		return result;
	}

	// the product of two polynomials of 64 bits: bits 0 to 63 in low, bits 64 to 126 in high
	private static void PlainCarryless(ulong left, ulong right, out ulong high, out ulong low)
	{
		high = 0;
		low = 0;
		for (int i = 0; i < 64; i++)
		{
			if (((right >> i) & 1) == 0) continue;
			low ^= left << i;
			if (i != 0) high ^= left >> (64 - i);
		}
	}

	private static ulong PlainCarrylessLow(ulong left, ulong right) { PlainCarryless(left, right, out _, out ulong low); return low; }
	private static ulong PlainCarrylessHigh(ulong left, ulong right) { PlainCarryless(left, right, out ulong high, out _); return high; }
	private static ulong PlainCarrylessReversed(ulong left, ulong right) { PlainCarryless(left, right, out ulong high, out ulong low); return (high << 1) | (low >> 63); }

	private static void TestRiscV()
	{
		string classes = "";
		if (Zba.IsSupported) classes += " zba";
		if (Zbb.IsSupported) classes += " zbb";
		if (Zbc.IsSupported) classes += " zbc";
		if (Zbs.IsSupported) classes += " zbs";
		if (classes.Length != 0) Console.Error.WriteLine("extension classes of RISC-V this build has:" + classes);

		ulong[] numbers = RiscNumbers();

		bool zba = Zba.IsSupported;
		Risc("Zba.ShiftLeft1Add", zba, numbers, (value, addend) => addend + value * 2, (value, addend) => Zba.ShiftLeft1Add(value, addend));
		Risc("Zba.ShiftLeft2Add", zba, numbers, (value, addend) => addend + value * 4, (value, addend) => Zba.ShiftLeft2Add(value, addend));
		Risc("Zba.ShiftLeft3Add", zba, numbers, (value, addend) => addend + value * 8, (value, addend) => Zba.ShiftLeft3Add(value, addend));
		Risc("Zba.AddUnsignedWord", zba, numbers, (value, addend) => addend + (value & 0xFFFFFFFF), (value, addend) => Zba.AddUnsignedWord((uint)value, addend));
		Risc("Zba.ShiftLeft1AddUnsignedWord", zba, numbers, (value, addend) => addend + (value & 0xFFFFFFFF) * 2, (value, addend) => Zba.ShiftLeft1AddUnsignedWord((uint)value, addend));
		Risc("Zba.ShiftLeft2AddUnsignedWord", zba, numbers, (value, addend) => addend + (value & 0xFFFFFFFF) * 4, (value, addend) => Zba.ShiftLeft2AddUnsignedWord((uint)value, addend));
		Risc("Zba.ShiftLeft3AddUnsignedWord", zba, numbers, (value, addend) => addend + (value & 0xFFFFFFFF) * 8, (value, addend) => Zba.ShiftLeft3AddUnsignedWord((uint)value, addend));
		Risc("Zba.ShiftLeftUnsignedWord", zba, numbers, (value, count) => (value & 0xFFFFFFFF) << (count & 63), (value, count) => Zba.ShiftLeftUnsignedWord((uint)value, count));

		bool zbb = Zbb.IsSupported;
		Risc("Zbb.AndNot", zbb, numbers, (value, mask) => value & (mask ^ ulong.MaxValue), (value, mask) => Zbb.AndNot(value, mask));
		Risc("Zbb.OrNot", zbb, numbers, (value, mask) => value | (mask ^ ulong.MaxValue), (value, mask) => Zbb.OrNot(value, mask));
		Risc("Zbb.XorNot", zbb, numbers, (left, right) => left ^ right ^ ulong.MaxValue, (left, right) => Zbb.XorNot(left, right));
		Risc("Zbb.LeadingZeroCount 64", zbb, numbers, value => (ulong)PlainLeadingZeros(value, 64), value => (ulong)Zbb.LeadingZeroCount(value));
		Risc("Zbb.LeadingZeroCount 32", zbb, numbers, value => (ulong)PlainLeadingZeros(value, 32), value => (ulong)Zbb.LeadingZeroCount((uint)value));
		Risc("Zbb.TrailingZeroCount 64", zbb, numbers, value => (ulong)PlainTrailingZeros(value, 64), value => (ulong)Zbb.TrailingZeroCount(value));
		Risc("Zbb.TrailingZeroCount 32", zbb, numbers, value => (ulong)PlainTrailingZeros(value, 32), value => (ulong)Zbb.TrailingZeroCount((uint)value));
		Risc("Zbb.PopCount 64", zbb, numbers, value => (ulong)PlainOnes(value, 64), value => (ulong)Zbb.PopCount(value));
		Risc("Zbb.PopCount 32", zbb, numbers, value => (ulong)PlainOnes(value, 32), value => (ulong)Zbb.PopCount((uint)value));
		Risc("Zbb.Max signed", zbb, numbers, (left, right) => (long)left > (long)right ? left : right, (left, right) => (ulong)Zbb.Max((long)left, (long)right));
		Risc("Zbb.Max unsigned", zbb, numbers, (left, right) => left > right ? left : right, (left, right) => Zbb.Max(left, right));
		Risc("Zbb.Min signed", zbb, numbers, (left, right) => (long)left < (long)right ? left : right, (left, right) => (ulong)Zbb.Min((long)left, (long)right));
		Risc("Zbb.Min unsigned", zbb, numbers, (left, right) => left < right ? left : right, (left, right) => Zbb.Min(left, right));
		Risc("Zbb.SignExtendByte", zbb, numbers, value => (value & 0x80) != 0 ? value | 0xFFFFFFFFFFFFFF00 : value & 0xFF, value => (ulong)Zbb.SignExtendByte(value));
		Risc("Zbb.SignExtendHalfword", zbb, numbers, value => (value & 0x8000) != 0 ? value | 0xFFFFFFFFFFFF0000 : value & 0xFFFF, value => (ulong)Zbb.SignExtendHalfword(value));
		Risc("Zbb.ZeroExtendHalfword", zbb, numbers, value => value & 0xFFFF, value => Zbb.ZeroExtendHalfword(value));
		Risc("Zbb.RotateLeft 64", zbb, numbers, (value, count) => PlainRotateLeft(value, count & 63, 64), (value, count) => Zbb.RotateLeft(value, count));
		Risc("Zbb.RotateLeft 32", zbb, numbers, (value, count) => PlainRotateLeft(value & 0xFFFFFFFF, count & 31, 32), (value, count) => Zbb.RotateLeft((uint)value, count));
		Risc("Zbb.RotateRight 64", zbb, numbers, (value, count) => PlainRotateLeft(value, 64 - (count & 63), 64), (value, count) => Zbb.RotateRight(value, count));
		Risc("Zbb.RotateRight 32", zbb, numbers, (value, count) => PlainRotateLeft(value & 0xFFFFFFFF, 32 - (count & 31), 32), (value, count) => Zbb.RotateRight((uint)value, count));
		Risc("Zbb.OrCombineBytes", zbb, numbers, PlainOrCombine, value => Zbb.OrCombineBytes(value));
		Risc("Zbb.ReverseBytes", zbb, numbers, PlainReverseBytes, value => Zbb.ReverseBytes(value));

		bool zbc = Zbc.IsSupported;
		Risc("Zbc.CarrylessMultiplyLow", zbc, numbers, PlainCarrylessLow, (left, right) => Zbc.CarrylessMultiplyLow(left, right));
		Risc("Zbc.CarrylessMultiplyHigh", zbc, numbers, PlainCarrylessHigh, (left, right) => Zbc.CarrylessMultiplyHigh(left, right));
		Risc("Zbc.CarrylessMultiplyReversed", zbc, numbers, PlainCarrylessReversed, (left, right) => Zbc.CarrylessMultiplyReversed(left, right));

		bool zbs = Zbs.IsSupported;
		Risc("Zbs.BitClear", zbs, numbers, (value, index) => value & ((1ul << (index & 63)) ^ ulong.MaxValue), (value, index) => Zbs.BitClear(value, index));
		Risc("Zbs.BitExtract", zbs, numbers, (value, index) => (value >> (index & 63)) & 1, (value, index) => Zbs.BitExtract(value, index));
		Risc("Zbs.BitInvert", zbs, numbers, (value, index) => value ^ (1ul << (index & 63)), (value, index) => Zbs.BitInvert(value, index));
		Risc("Zbs.BitSet", zbs, numbers, (value, index) => value | (1ul << (index & 63)), (value, index) => Zbs.BitSet(value, index));
	}
}
