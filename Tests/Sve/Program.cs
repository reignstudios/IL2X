using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;

#pragma warning disable SYSLIB5003 // .NET marks the class Sve as experimental
#pragma warning disable CA1857 // a pattern that is no constant, on purpose (see below)

/// <summary>
/// The methods of System.Runtime.Intrinsics.Arm.Sve that IL2X has, for each element type they exist for.
/// Every result is printed as the bits of its elements, so that nothing depends on how a number is written.
///
/// The expected output of a build with --simd-extension sve (ExpectedOutput.arm64-v1+sve.txt) is what .NET
/// itself printed for this file on a CPU with SVE registers of 128 bits (.NET 11 on a Cortex-A720): the file
/// builds as a .NET program as it is. A build without the extension prints one line.
///
/// A pattern that names more elements than a register has (VectorCount5 for elements of 32 bits) is only
/// given to CreateTrueMask* through a method that is not inlined. .NET 11 answers such a call with a mask of
/// no elements, as the instruction does and as IL2X does, but a call with the pattern as a constant with a
/// mask of all elements (SPEC.md), so the constant patterns here are the ones that fit.
///
/// Two more things are not printed as bits. A comparison of elements of 8, 16 or 32 bits with elements of
/// 64 bits says which of two things it did, because .NET 11 does the other one (SPEC.md): the expected
/// output has "each element against the 64 bits it lies in" on those lines, where .NET printed "each element
/// against the element at its place". And the largest numbers a while mask is made of are read from arrays:
/// GCC 12 computes svwhilele of two constants itself and gets it wrong when the counter passes the largest
/// number (DOCS.md), and this test is about the instruction.
/// </summary>
internal static unsafe partial class Program
{
	private static int Main()
	{
		if (!Sve.IsSupported)
		{
			Console.WriteLine("Sve is not supported");
			return 0;
		}
		Console.WriteLine("Sve is supported, a Vector<byte> has " + Vector<byte>.Count + " elements");
		Counts();
		OfSByte();
		OfByte();
		OfInt16();
		OfUInt16();
		OfInt32();
		OfUInt32();
		OfInt64();
		OfUInt64();
		OfSingle();
		OfDouble();
		More();
		return 0;
	}

	/// <summary>The elements of a vector, first to last, each as the hexadecimal digits of its bits.</summary>
	private static string Bits<T>(Vector<T> value) where T : struct
	{
		int size = Unsafe.SizeOf<T>();
		byte* bytes = stackalloc byte[Vector<byte>.Count];
		Unsafe.WriteUnaligned(bytes, value);
		string text = "";
		for (int element = 0; element < Vector<T>.Count; element++)
		{
			if (element > 0) text += " ";
			for (int index = size - 1; index >= 0; index--) text += bytes[element * size + index].ToString("X2");
		}
		return text;
	}

	private static void Show<T>(string name, Vector<T> value) where T : struct => Console.WriteLine(name + ": " + Bits(value));

	/// <summary>The largest numbers, where the compiler does not see them as constants.</summary>
	private static readonly int[] ends = { int.MaxValue };
	private static readonly ulong[] longEnds = { ulong.MaxValue };

	/// <summary>Element <paramref name="index"/> of a vector as a number of 64 bits, with its sign when it has one.</summary>
	private static long Number<T>(Vector<T> value, int index, bool signed) where T : struct
	{
		int size = Unsafe.SizeOf<T>();
		byte* bytes = stackalloc byte[Vector<byte>.Count];
		Unsafe.WriteUnaligned(bytes, value);
		ulong number = 0;
		for (int at = size - 1; at >= 0; at--) number = (number << 8) | bytes[index * size + at];
		int unused = 64 - size * 8;
		return signed ? (long)(number << unused) >> unused : (long)number;
	}

	private static bool Compare(string comparison, bool signed, long left, long right)
	{
		int order = signed ? left.CompareTo(right) : ((ulong)left).CompareTo((ulong)right);
		switch (comparison)
		{
			case "CompareEqual": return order == 0;
			case "CompareNotEqualTo": return order != 0;
			case "CompareGreaterThan": return order > 0;
			case "CompareGreaterThanOrEqual": return order >= 0;
			case "CompareLessThan": return order < 0;
			default: return order <= 0;
		}
	}

	/// <summary>
	/// What a comparison of the elements of <paramref name="left"/> with elements of 64 bits did: the
	/// instruction compares each element with the 64 bits it lies in. The other thing is to compare it with
	/// the element of its own size at its place in <paramref name="right"/>.
	/// </summary>
	private static void ShowWide<T, TWide>(string comparison, bool signed, Vector<T> result, Vector<T> left, Vector<TWide> right) where T : struct where TWide : struct
	{
		int perWide = 8 / Unsafe.SizeOf<T>();
		bool asInstruction = true, byElement = true;
		for (int index = 0; index < Vector<T>.Count; index++)
		{
			bool actual = Number(result, index, false) != 0;
			long element = Number(left, index, signed);
			if (actual != Compare(comparison, signed, element, Number(right, index / perWide, signed))) asInstruction = false;
			if (actual != Compare(comparison, signed, element, Number(Vector.As<TWide, T>(right), index, signed))) byElement = false;
		}
		string did = asInstruction ? (byElement ? "both" : "each element against the 64 bits it lies in") : byElement ? "each element against the element at its place" : "neither";
		Console.WriteLine(comparison + ", with 64 bits: " + did);
	}

	private static void Show(string name, ulong value) => Console.WriteLine(name + ": " + value);

	private static void Show(string name, bool value) => Console.WriteLine(name + ": " + (value ? "true" : "false"));

	private static void Counts()
	{
		Console.WriteLine("---- element counts ----");
		Show("Count8BitElements", Sve.Count8BitElements());
		Show("Count8BitElements, LargestPowerOf2", Sve.Count8BitElements(SveMaskPattern.LargestPowerOf2));
		Show("Count8BitElements, LargestMultipleOf3", Sve.Count8BitElements(SveMaskPattern.LargestMultipleOf3));
		Show("Count8BitElements, LargestMultipleOf4", Sve.Count8BitElements(SveMaskPattern.LargestMultipleOf4));
		Show("Count8BitElements, VectorCount1", Sve.Count8BitElements(SveMaskPattern.VectorCount1));
		Show("Count8BitElements, VectorCount2", Sve.Count8BitElements(SveMaskPattern.VectorCount2));
		Show("Count8BitElements, VectorCount3", Sve.Count8BitElements(SveMaskPattern.VectorCount3));
		Show("Count8BitElements, VectorCount4", Sve.Count8BitElements(SveMaskPattern.VectorCount4));
		Show("Count8BitElements, VectorCount5", Sve.Count8BitElements(SveMaskPattern.VectorCount5));
		Show("Count8BitElements, VectorCount7", Sve.Count8BitElements(SveMaskPattern.VectorCount7));
		Show("Count8BitElements, VectorCount8", Sve.Count8BitElements(SveMaskPattern.VectorCount8));
		Show("Count8BitElements, VectorCount16", Sve.Count8BitElements(SveMaskPattern.VectorCount16));
		Show("Count8BitElements, VectorCount32", Sve.Count8BitElements(SveMaskPattern.VectorCount32));
		Show("Count8BitElements, VectorCount256", Sve.Count8BitElements(SveMaskPattern.VectorCount256));
		for (int pattern = 0; pattern < 32; pattern++) Show("Count8BitElements, pattern " + pattern, Count8((SveMaskPattern)pattern));
		Show("Count16BitElements", Sve.Count16BitElements());
		Show("Count16BitElements, LargestPowerOf2", Sve.Count16BitElements(SveMaskPattern.LargestPowerOf2));
		Show("Count16BitElements, LargestMultipleOf3", Sve.Count16BitElements(SveMaskPattern.LargestMultipleOf3));
		Show("Count16BitElements, LargestMultipleOf4", Sve.Count16BitElements(SveMaskPattern.LargestMultipleOf4));
		Show("Count16BitElements, VectorCount1", Sve.Count16BitElements(SveMaskPattern.VectorCount1));
		Show("Count16BitElements, VectorCount2", Sve.Count16BitElements(SveMaskPattern.VectorCount2));
		Show("Count16BitElements, VectorCount3", Sve.Count16BitElements(SveMaskPattern.VectorCount3));
		Show("Count16BitElements, VectorCount4", Sve.Count16BitElements(SveMaskPattern.VectorCount4));
		Show("Count16BitElements, VectorCount5", Sve.Count16BitElements(SveMaskPattern.VectorCount5));
		Show("Count16BitElements, VectorCount7", Sve.Count16BitElements(SveMaskPattern.VectorCount7));
		Show("Count16BitElements, VectorCount8", Sve.Count16BitElements(SveMaskPattern.VectorCount8));
		Show("Count16BitElements, VectorCount16", Sve.Count16BitElements(SveMaskPattern.VectorCount16));
		Show("Count16BitElements, VectorCount32", Sve.Count16BitElements(SveMaskPattern.VectorCount32));
		Show("Count16BitElements, VectorCount256", Sve.Count16BitElements(SveMaskPattern.VectorCount256));
		for (int pattern = 0; pattern < 32; pattern++) Show("Count16BitElements, pattern " + pattern, Count16((SveMaskPattern)pattern));
		Show("Count32BitElements", Sve.Count32BitElements());
		Show("Count32BitElements, LargestPowerOf2", Sve.Count32BitElements(SveMaskPattern.LargestPowerOf2));
		Show("Count32BitElements, LargestMultipleOf3", Sve.Count32BitElements(SveMaskPattern.LargestMultipleOf3));
		Show("Count32BitElements, LargestMultipleOf4", Sve.Count32BitElements(SveMaskPattern.LargestMultipleOf4));
		Show("Count32BitElements, VectorCount1", Sve.Count32BitElements(SveMaskPattern.VectorCount1));
		Show("Count32BitElements, VectorCount2", Sve.Count32BitElements(SveMaskPattern.VectorCount2));
		Show("Count32BitElements, VectorCount3", Sve.Count32BitElements(SveMaskPattern.VectorCount3));
		Show("Count32BitElements, VectorCount4", Sve.Count32BitElements(SveMaskPattern.VectorCount4));
		Show("Count32BitElements, VectorCount5", Sve.Count32BitElements(SveMaskPattern.VectorCount5));
		Show("Count32BitElements, VectorCount7", Sve.Count32BitElements(SveMaskPattern.VectorCount7));
		Show("Count32BitElements, VectorCount8", Sve.Count32BitElements(SveMaskPattern.VectorCount8));
		Show("Count32BitElements, VectorCount16", Sve.Count32BitElements(SveMaskPattern.VectorCount16));
		Show("Count32BitElements, VectorCount32", Sve.Count32BitElements(SveMaskPattern.VectorCount32));
		Show("Count32BitElements, VectorCount256", Sve.Count32BitElements(SveMaskPattern.VectorCount256));
		for (int pattern = 0; pattern < 32; pattern++) Show("Count32BitElements, pattern " + pattern, Count32((SveMaskPattern)pattern));
		Show("Count64BitElements", Sve.Count64BitElements());
		Show("Count64BitElements, LargestPowerOf2", Sve.Count64BitElements(SveMaskPattern.LargestPowerOf2));
		Show("Count64BitElements, LargestMultipleOf3", Sve.Count64BitElements(SveMaskPattern.LargestMultipleOf3));
		Show("Count64BitElements, LargestMultipleOf4", Sve.Count64BitElements(SveMaskPattern.LargestMultipleOf4));
		Show("Count64BitElements, VectorCount1", Sve.Count64BitElements(SveMaskPattern.VectorCount1));
		Show("Count64BitElements, VectorCount2", Sve.Count64BitElements(SveMaskPattern.VectorCount2));
		Show("Count64BitElements, VectorCount3", Sve.Count64BitElements(SveMaskPattern.VectorCount3));
		Show("Count64BitElements, VectorCount4", Sve.Count64BitElements(SveMaskPattern.VectorCount4));
		Show("Count64BitElements, VectorCount5", Sve.Count64BitElements(SveMaskPattern.VectorCount5));
		Show("Count64BitElements, VectorCount7", Sve.Count64BitElements(SveMaskPattern.VectorCount7));
		Show("Count64BitElements, VectorCount8", Sve.Count64BitElements(SveMaskPattern.VectorCount8));
		Show("Count64BitElements, VectorCount16", Sve.Count64BitElements(SveMaskPattern.VectorCount16));
		Show("Count64BitElements, VectorCount32", Sve.Count64BitElements(SveMaskPattern.VectorCount32));
		Show("Count64BitElements, VectorCount256", Sve.Count64BitElements(SveMaskPattern.VectorCount256));
		for (int pattern = 0; pattern < 32; pattern++) Show("Count64BitElements, pattern " + pattern, Count64((SveMaskPattern)pattern));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ulong Count8(SveMaskPattern pattern) => Sve.Count8BitElements(pattern);

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ulong Count16(SveMaskPattern pattern) => Sve.Count16BitElements(pattern);

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ulong Count32(SveMaskPattern pattern) => Sve.Count32BitElements(pattern);

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static ulong Count64(SveMaskPattern pattern) => Sve.Count64BitElements(pattern);

	private static void OfSByte()
	{
		Console.WriteLine("---- SByte ----");
		var a = new Vector<sbyte>(new sbyte[] { 1, -2, 3, -128, 127, 0, -1, 100, 5, -6, 7, -8, 9, -10, 11, -12 });
		var b = new Vector<sbyte>(new sbyte[] { 1, 5, -3, 1, 1, 0, -128, 100, -5, 6, 7, 8, -9, -10, 12, -11 });
		var c = new Vector<sbyte>(new sbyte[] { 2, 3, -4, 5, 6, 7, 8, -9, 10, 11, 12, 13, 14, 15, 16, 17 });
		var mask = new Vector<sbyte>(new sbyte[] { 1, 0, -1, 0, 2, 0, 0, 64, -128, 0, 1, 1, 0, 0, 0, 3 });
		var all = Sve.CreateTrueMaskSByte();
		var none = Sve.CreateFalseMaskSByte();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskSByte(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskSByte(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskSByte(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount4));
		Show("CreateTrueMask, VectorCount5", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount5));
		Show("CreateTrueMask, VectorCount7", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount7));
		Show("CreateTrueMask, VectorCount8", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount8));
		Show("CreateTrueMask, VectorCount16", Sve.CreateTrueMaskSByte(SveMaskPattern.VectorCount16));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskSByte((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskSByte(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskSByte(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskSByte(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskSByte(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskSByte(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskSByte(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskSByte(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskSByte(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskSByte(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskSByte(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskSByte(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskSByte(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskSByte(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskSByte(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskSByte(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskSByte(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskSByte(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskSByte(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskSByte(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskSByte(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskSByte(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskSByte(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskSByte(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskSByte(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskSByte(0, 8), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));

		// memory: the elements around the ones a mask names stay what they were
		sbyte* memory = stackalloc sbyte[48];
		for (int index = 0; index < 48; index++) memory[index] = (sbyte)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 16));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 16));
		Sve.StoreAndZip(mask, memory + 16, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 16));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 32));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskSByte(0, 1), memory + 32, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 32));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("Abs", Sve.Abs(a));
		Show("Negate", Sve.Negate(a));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<byte>(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 2, 3, 7, 200 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightArithmetic", Sve.ShiftRightArithmetic(a, counts));
		var wideCounts = new Vector<ulong>(new ulong[] { 3, 8 });
		Show("ShiftLeftLogical, counts of 64 bits", Sve.ShiftLeftLogical(a, wideCounts));
		Show("ShiftRightArithmetic, counts of 64 bits", Sve.ShiftRightArithmetic(a, wideCounts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		var wide = new Vector<long>(new long[] { 1, -2 });
		var narrow = new Vector<sbyte>(new sbyte[] { 1, 1, 0, 2, -1, 0, 1, 5, -2, -1, -2, 0, -1, -3, 7, -2 });
		ShowWide("CompareEqual", true, Sve.CompareEqual(narrow, wide), narrow, wide);
		ShowWide("CompareNotEqualTo", true, Sve.CompareNotEqualTo(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThan", true, Sve.CompareGreaterThan(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThanOrEqual", true, Sve.CompareGreaterThanOrEqual(narrow, wide), narrow, wide);
		ShowWide("CompareLessThan", true, Sve.CompareLessThan(narrow, wide), narrow, wide);
		ShowWide("CompareLessThanOrEqual", true, Sve.CompareLessThanOrEqual(narrow, wide), narrow, wide);

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<sbyte> TrueMaskSByte(SveMaskPattern pattern) => Sve.CreateTrueMaskSByte(pattern);

	private static void OfByte()
	{
		Console.WriteLine("---- Byte ----");
		var a = new Vector<byte>(new byte[] { 1, 254, 3, 128, 127, 0, 255, 100, 5, 6, 7, 8, 9, 10, 11, 12 });
		var b = new Vector<byte>(new byte[] { 1, 5, 253, 1, 1, 0, 128, 100, 251, 6, 7, 8, 247, 10, 12, 11 });
		var c = new Vector<byte>(new byte[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17 });
		var mask = new Vector<byte>(new byte[] { 1, 0, 255, 0, 2, 0, 0, 64, 128, 0, 1, 1, 0, 0, 0, 3 });
		var all = Sve.CreateTrueMaskByte();
		var none = Sve.CreateFalseMaskByte();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskByte(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskByte(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskByte(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount4));
		Show("CreateTrueMask, VectorCount5", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount5));
		Show("CreateTrueMask, VectorCount7", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount7));
		Show("CreateTrueMask, VectorCount8", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount8));
		Show("CreateTrueMask, VectorCount16", Sve.CreateTrueMaskByte(SveMaskPattern.VectorCount16));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskByte((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskByte(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskByte(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskByte(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskByte(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskByte(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskByte(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskByte(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskByte(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskByte(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskByte(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskByte(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskByte(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskByte(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskByte(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskByte(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskByte(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskByte(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskByte(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskByte(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskByte(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskByte(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskByte(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskByte(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskByte(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskByte(0, 8), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));

		// memory: the elements around the ones a mask names stay what they were
		byte* memory = stackalloc byte[48];
		for (int index = 0; index < 48; index++) memory[index] = (byte)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 16));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 16));
		Sve.StoreAndZip(mask, memory + 16, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 16));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 32));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskByte(0, 1), memory + 32, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 32));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<byte>(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 2, 3, 7, 200 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightLogical", Sve.ShiftRightLogical(a, counts));
		var wideCounts = new Vector<ulong>(new ulong[] { 3, 8 });
		Show("ShiftLeftLogical, counts of 64 bits", Sve.ShiftLeftLogical(a, wideCounts));
		Show("ShiftRightLogical, counts of 64 bits", Sve.ShiftRightLogical(a, wideCounts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		var wide = new Vector<ulong>(new ulong[] { 1, 5000000000 });
		var narrow = new Vector<byte>(new byte[] { 7, 1, 0, 2, 3, 0, 1, 5, 255, 255, 1, 0, 9, 3, 7, 2 });
		ShowWide("CompareGreaterThan", false, Sve.CompareGreaterThan(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThanOrEqual", false, Sve.CompareGreaterThanOrEqual(narrow, wide), narrow, wide);
		ShowWide("CompareLessThan", false, Sve.CompareLessThan(narrow, wide), narrow, wide);
		ShowWide("CompareLessThanOrEqual", false, Sve.CompareLessThanOrEqual(narrow, wide), narrow, wide);

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<byte> TrueMaskByte(SveMaskPattern pattern) => Sve.CreateTrueMaskByte(pattern);

	private static void OfInt16()
	{
		Console.WriteLine("---- Int16 ----");
		var a = new Vector<short>(new short[] { 1, -2, 3, -32768, 32767, 0, -1, 1000 });
		var b = new Vector<short>(new short[] { 1, 5, -3, 1, 1, 0, -32768, 1000 });
		var c = new Vector<short>(new short[] { 2, 3, -4, 5, 600, 7, 8, -9 });
		var mask = new Vector<short>(new short[] { 1, 0, -1, 0, 256, 0, 0, 3 });
		var all = Sve.CreateTrueMaskInt16();
		var none = Sve.CreateFalseMaskInt16();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskInt16(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskInt16(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskInt16(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount4));
		Show("CreateTrueMask, VectorCount5", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount5));
		Show("CreateTrueMask, VectorCount7", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount7));
		Show("CreateTrueMask, VectorCount8", Sve.CreateTrueMaskInt16(SveMaskPattern.VectorCount8));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskInt16((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskInt16(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskInt16(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskInt16(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskInt16(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskInt16(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskInt16(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskInt16(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskInt16(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskInt16(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskInt16(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskInt16(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskInt16(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskInt16(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskInt16(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskInt16(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskInt16(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskInt16(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskInt16(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskInt16(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskInt16(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskInt16(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskInt16(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskInt16(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskInt16(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskInt16(0, 4), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));

		// memory: the elements around the ones a mask names stay what they were
		short* memory = stackalloc short[24];
		for (int index = 0; index < 24; index++) memory[index] = (short)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 8));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 8));
		Sve.StoreAndZip(mask, memory + 8, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 8));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 16));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskInt16(0, 1), memory + 16, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 16));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("Abs", Sve.Abs(a));
		Show("Negate", Sve.Negate(a));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<ushort>(new ushort[] { 0, 1, 4, 15, 16, 3, 7, 60000 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightArithmetic", Sve.ShiftRightArithmetic(a, counts));
		var wideCounts = new Vector<ulong>(new ulong[] { 3, 16 });
		Show("ShiftLeftLogical, counts of 64 bits", Sve.ShiftLeftLogical(a, wideCounts));
		Show("ShiftRightArithmetic, counts of 64 bits", Sve.ShiftRightArithmetic(a, wideCounts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		var wide = new Vector<long>(new long[] { 1, -2 });
		var narrow = new Vector<short>(new short[] { 1, 1, 0, 2, -2, -1, -2, 0 });
		ShowWide("CompareEqual", true, Sve.CompareEqual(narrow, wide), narrow, wide);
		ShowWide("CompareNotEqualTo", true, Sve.CompareNotEqualTo(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThan", true, Sve.CompareGreaterThan(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThanOrEqual", true, Sve.CompareGreaterThanOrEqual(narrow, wide), narrow, wide);
		ShowWide("CompareLessThan", true, Sve.CompareLessThan(narrow, wide), narrow, wide);
		ShowWide("CompareLessThanOrEqual", true, Sve.CompareLessThanOrEqual(narrow, wide), narrow, wide);

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<short> TrueMaskInt16(SveMaskPattern pattern) => Sve.CreateTrueMaskInt16(pattern);

	private static void OfUInt16()
	{
		Console.WriteLine("---- UInt16 ----");
		var a = new Vector<ushort>(new ushort[] { 1, 65534, 3, 32768, 32767, 0, 65535, 1000 });
		var b = new Vector<ushort>(new ushort[] { 1, 5, 65533, 1, 1, 0, 32768, 1000 });
		var c = new Vector<ushort>(new ushort[] { 2, 3, 4, 5, 600, 7, 8, 9 });
		var mask = new Vector<ushort>(new ushort[] { 1, 0, 65535, 0, 256, 0, 0, 3 });
		var all = Sve.CreateTrueMaskUInt16();
		var none = Sve.CreateFalseMaskUInt16();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskUInt16(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskUInt16(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskUInt16(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount4));
		Show("CreateTrueMask, VectorCount5", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount5));
		Show("CreateTrueMask, VectorCount7", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount7));
		Show("CreateTrueMask, VectorCount8", Sve.CreateTrueMaskUInt16(SveMaskPattern.VectorCount8));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskUInt16((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskUInt16(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskUInt16(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskUInt16(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskUInt16(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskUInt16(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskUInt16(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskUInt16(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskUInt16(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskUInt16(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskUInt16(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskUInt16(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskUInt16(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskUInt16(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskUInt16(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskUInt16(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskUInt16(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskUInt16(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskUInt16(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskUInt16(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskUInt16(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskUInt16(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskUInt16(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskUInt16(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskUInt16(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskUInt16(0, 4), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));

		// memory: the elements around the ones a mask names stay what they were
		ushort* memory = stackalloc ushort[24];
		for (int index = 0; index < 24; index++) memory[index] = (ushort)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 8));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 8));
		Sve.StoreAndZip(mask, memory + 8, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 8));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 16));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskUInt16(0, 1), memory + 16, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 16));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<ushort>(new ushort[] { 0, 1, 4, 15, 16, 3, 7, 60000 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightLogical", Sve.ShiftRightLogical(a, counts));
		var wideCounts = new Vector<ulong>(new ulong[] { 3, 16 });
		Show("ShiftLeftLogical, counts of 64 bits", Sve.ShiftLeftLogical(a, wideCounts));
		Show("ShiftRightLogical, counts of 64 bits", Sve.ShiftRightLogical(a, wideCounts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		var wide = new Vector<ulong>(new ulong[] { 1, 5000000000 });
		var narrow = new Vector<ushort>(new ushort[] { 7, 1, 0, 2, 65535, 65535, 1, 0 });
		ShowWide("CompareGreaterThan", false, Sve.CompareGreaterThan(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThanOrEqual", false, Sve.CompareGreaterThanOrEqual(narrow, wide), narrow, wide);
		ShowWide("CompareLessThan", false, Sve.CompareLessThan(narrow, wide), narrow, wide);
		ShowWide("CompareLessThanOrEqual", false, Sve.CompareLessThanOrEqual(narrow, wide), narrow, wide);

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<ushort> TrueMaskUInt16(SveMaskPattern pattern) => Sve.CreateTrueMaskUInt16(pattern);

	private static void OfInt32()
	{
		Console.WriteLine("---- Int32 ----");
		var a = new Vector<int>(new int[] { 1, -2, 3, int.MinValue });
		var b = new Vector<int>(new int[] { 1, 5, -3, int.MaxValue });
		var c = new Vector<int>(new int[] { 70000, 3, -4, 2 });
		var mask = new Vector<int>(new int[] { 1, 0, 2, 256 });
		var all = Sve.CreateTrueMaskInt32();
		var none = Sve.CreateFalseMaskInt32();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskInt32(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskInt32(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskInt32(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskInt32(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskInt32(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskInt32(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskInt32(SveMaskPattern.VectorCount4));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskInt32((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskInt32(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskInt32(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskInt32(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskInt32(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskInt32(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskInt32(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskInt32(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskInt32(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskInt32(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskInt32(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskInt32(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskInt32(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskInt32(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskInt32(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskInt32(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskInt32(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskInt32(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskInt32(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskInt32(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskInt32(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskInt32(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskInt32(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskInt32(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskInt32(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskInt32(0, 2), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));
		Show("Compact", Sve.Compact(mask, a));
		Show("Compact, all", Sve.Compact(all, a));
		Show("Compact, none", Sve.Compact(none, a));

		// memory: the elements around the ones a mask names stay what they were
		int* memory = stackalloc int[12];
		for (int index = 0; index < 12; index++) memory[index] = (int)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 4));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 4));
		Sve.StoreAndZip(mask, memory + 4, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 4));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 8));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskInt32(0, 1), memory + 8, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 8));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("Abs", Sve.Abs(a));
		Show("Negate", Sve.Negate(a));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<uint>(new uint[] { 1, 31, 32, 4 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightArithmetic", Sve.ShiftRightArithmetic(a, counts));
		var wideCounts = new Vector<ulong>(new ulong[] { 3, 32 });
		Show("ShiftLeftLogical, counts of 64 bits", Sve.ShiftLeftLogical(a, wideCounts));
		Show("ShiftRightArithmetic, counts of 64 bits", Sve.ShiftRightArithmetic(a, wideCounts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		var wide = new Vector<long>(new long[] { 1, -2 });
		var narrow = new Vector<int>(new int[] { 5, 1, 7, -2 });
		ShowWide("CompareEqual", true, Sve.CompareEqual(narrow, wide), narrow, wide);
		ShowWide("CompareNotEqualTo", true, Sve.CompareNotEqualTo(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThan", true, Sve.CompareGreaterThan(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThanOrEqual", true, Sve.CompareGreaterThanOrEqual(narrow, wide), narrow, wide);
		ShowWide("CompareLessThan", true, Sve.CompareLessThan(narrow, wide), narrow, wide);
		ShowWide("CompareLessThanOrEqual", true, Sve.CompareLessThanOrEqual(narrow, wide), narrow, wide);

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<int> TrueMaskInt32(SveMaskPattern pattern) => Sve.CreateTrueMaskInt32(pattern);

	private static void OfUInt32()
	{
		Console.WriteLine("---- UInt32 ----");
		var a = new Vector<uint>(new uint[] { 1, 4294967294, 3, 2147483648 });
		var b = new Vector<uint>(new uint[] { 1, 5, 4294967293, 2147483647 });
		var c = new Vector<uint>(new uint[] { 70000, 3, 4, 2 });
		var mask = new Vector<uint>(new uint[] { 1, 0, 2, 256 });
		var all = Sve.CreateTrueMaskUInt32();
		var none = Sve.CreateFalseMaskUInt32();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskUInt32(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskUInt32(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskUInt32(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskUInt32(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskUInt32(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskUInt32(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskUInt32(SveMaskPattern.VectorCount4));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskUInt32((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskUInt32(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskUInt32(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskUInt32(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskUInt32(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskUInt32(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskUInt32(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskUInt32(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskUInt32(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskUInt32(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskUInt32(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskUInt32(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskUInt32(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskUInt32(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskUInt32(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskUInt32(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskUInt32(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskUInt32(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskUInt32(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskUInt32(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskUInt32(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskUInt32(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskUInt32(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskUInt32(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskUInt32(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskUInt32(0, 2), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));
		Show("Compact", Sve.Compact(mask, a));
		Show("Compact, all", Sve.Compact(all, a));
		Show("Compact, none", Sve.Compact(none, a));

		// memory: the elements around the ones a mask names stay what they were
		uint* memory = stackalloc uint[12];
		for (int index = 0; index < 12; index++) memory[index] = (uint)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 4));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 4));
		Sve.StoreAndZip(mask, memory + 4, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 4));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 8));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskUInt32(0, 1), memory + 8, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 8));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<uint>(new uint[] { 1, 31, 32, 4 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightLogical", Sve.ShiftRightLogical(a, counts));
		var wideCounts = new Vector<ulong>(new ulong[] { 3, 32 });
		Show("ShiftLeftLogical, counts of 64 bits", Sve.ShiftLeftLogical(a, wideCounts));
		Show("ShiftRightLogical, counts of 64 bits", Sve.ShiftRightLogical(a, wideCounts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		var wide = new Vector<ulong>(new ulong[] { 1, 5000000000 });
		var narrow = new Vector<uint>(new uint[] { 7, 1, 4294967295, 4294967295 });
		ShowWide("CompareGreaterThan", false, Sve.CompareGreaterThan(narrow, wide), narrow, wide);
		ShowWide("CompareGreaterThanOrEqual", false, Sve.CompareGreaterThanOrEqual(narrow, wide), narrow, wide);
		ShowWide("CompareLessThan", false, Sve.CompareLessThan(narrow, wide), narrow, wide);
		ShowWide("CompareLessThanOrEqual", false, Sve.CompareLessThanOrEqual(narrow, wide), narrow, wide);

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<uint> TrueMaskUInt32(SveMaskPattern pattern) => Sve.CreateTrueMaskUInt32(pattern);

	private static void OfInt64()
	{
		Console.WriteLine("---- Int64 ----");
		var a = new Vector<long>(new long[] { -5000000000, long.MinValue });
		var b = new Vector<long>(new long[] { 3, long.MaxValue });
		var c = new Vector<long>(new long[] { 70000, -3 });
		var mask = new Vector<long>(new long[] { 0, 4294967296 });
		var all = Sve.CreateTrueMaskInt64();
		var none = Sve.CreateFalseMaskInt64();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskInt64(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskInt64(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskInt64(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskInt64(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskInt64(SveMaskPattern.VectorCount2));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskInt64((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskInt64(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskInt64(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskInt64(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskInt64(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskInt64(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskInt64(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskInt64(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskInt64(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskInt64(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskInt64(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskInt64(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskInt64(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskInt64(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskInt64(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskInt64(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskInt64(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskInt64(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskInt64(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskInt64(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskInt64(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskInt64(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskInt64(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskInt64(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskInt64(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskInt64(0, 1), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));
		Show("Compact", Sve.Compact(mask, a));
		Show("Compact, all", Sve.Compact(all, a));
		Show("Compact, none", Sve.Compact(none, a));

		// memory: the elements around the ones a mask names stay what they were
		long* memory = stackalloc long[6];
		for (int index = 0; index < 6; index++) memory[index] = (long)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 2));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 2));
		Sve.StoreAndZip(mask, memory + 2, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 2));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 4));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskInt64(0, 1), memory + 4, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 4));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("Abs", Sve.Abs(a));
		Show("Negate", Sve.Negate(a));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<ulong>(new ulong[] { 3, 63 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightArithmetic", Sve.ShiftRightArithmetic(a, counts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<long> TrueMaskInt64(SveMaskPattern pattern) => Sve.CreateTrueMaskInt64(pattern);

	private static void OfUInt64()
	{
		Console.WriteLine("---- UInt64 ----");
		var a = new Vector<ulong>(new ulong[] { 5000000000, 9223372036854775808 });
		var b = new Vector<ulong>(new ulong[] { 3, 9223372036854775807 });
		var c = new Vector<ulong>(new ulong[] { 70000, 3 });
		var mask = new Vector<ulong>(new ulong[] { 0, 4294967296 });
		var all = Sve.CreateTrueMaskUInt64();
		var none = Sve.CreateFalseMaskUInt64();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskUInt64(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskUInt64(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskUInt64(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskUInt64(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskUInt64(SveMaskPattern.VectorCount2));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskUInt64((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskUInt64(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskUInt64(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskUInt64(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskUInt64(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskUInt64(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskUInt64(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskUInt64(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskUInt64(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskUInt64(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskUInt64(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskUInt64(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskUInt64(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskUInt64(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskUInt64(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskUInt64(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskUInt64(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskUInt64(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskUInt64(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskUInt64(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskUInt64(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskUInt64(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskUInt64(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskUInt64(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskUInt64(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskUInt64(0, 1), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));
		Show("Compact", Sve.Compact(mask, a));
		Show("Compact, all", Sve.Compact(all, a));
		Show("Compact, none", Sve.Compact(none, a));

		// memory: the elements around the ones a mask names stay what they were
		ulong* memory = stackalloc ulong[6];
		for (int index = 0; index < 6; index++) memory[index] = (ulong)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 2));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 2));
		Sve.StoreAndZip(mask, memory + 2, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 2));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 4));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskUInt64(0, 1), memory + 4, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 4));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("AddSaturate", Sve.AddSaturate(a, b));
		Show("SubtractSaturate", Sve.SubtractSaturate(a, b));
		Show("MultiplyAdd", Sve.MultiplyAdd(a, b, c));
		Show("MultiplySubtract", Sve.MultiplySubtract(a, b, c));

		// bits and shifts
		Show("And", Sve.And(a, b));
		Show("Or", Sve.Or(a, b));
		Show("Xor", Sve.Xor(a, b));
		Show("BitwiseClear", Sve.BitwiseClear(a, b));
		Show("Not", Sve.Not(a));
		var counts = new Vector<ulong>(new ulong[] { 3, 63 });
		Show("ShiftLeftLogical", Sve.ShiftLeftLogical(a, counts));
		Show("ShiftRightLogical", Sve.ShiftRightLogical(a, counts));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("AndAcross", Sve.AndAcross(a));
		Show("OrAcross", Sve.OrAcross(a));
		Show("XorAcross", Sve.XorAcross(a));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<ulong> TrueMaskUInt64(SveMaskPattern pattern) => Sve.CreateTrueMaskUInt64(pattern);

	private static void OfSingle()
	{
		Console.WriteLine("---- Single ----");
		var a = new Vector<float>(new float[] { 1.5f, -2.25f, float.NaN, 1e30f });
		var b = new Vector<float>(new float[] { 0.5f, -2.25f, 1f, -1e30f });
		var c = new Vector<float>(new float[] { 3f, 0.1f, 2f, 1e10f });
		var mask = new Vector<float>(new float[] { -0f, 0f, float.NaN, 1f });
		var all = Sve.CreateTrueMaskSingle();
		var none = Sve.CreateFalseMaskSingle();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskSingle(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskSingle(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskSingle(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskSingle(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskSingle(SveMaskPattern.VectorCount2));
		Show("CreateTrueMask, VectorCount3", Sve.CreateTrueMaskSingle(SveMaskPattern.VectorCount3));
		Show("CreateTrueMask, VectorCount4", Sve.CreateTrueMaskSingle(SveMaskPattern.VectorCount4));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskSingle((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskSingle(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskSingle(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskSingle(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskSingle(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskSingle(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskSingle(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskSingle(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskSingle(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskSingle(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskSingle(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskSingle(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskSingle(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskSingle(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskSingle(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskSingle(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskSingle(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskSingle(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskSingle(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskSingle(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskSingle(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskSingle(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskSingle(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskSingle(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskSingle(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskSingle(0, 2), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));
		Show("Compact", Sve.Compact(mask, a));
		Show("Compact, all", Sve.Compact(all, a));
		Show("Compact, none", Sve.Compact(none, a));

		// memory: the elements around the ones a mask names stay what they were
		float* memory = stackalloc float[12];
		for (int index = 0; index < 12; index++) memory[index] = (float)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 4));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 4));
		Sve.StoreAndZip(mask, memory + 4, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 4));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 8));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskSingle(0, 1), memory + 8, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 8));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("Abs", Sve.Abs(a));
		Show("Negate", Sve.Negate(a));
		Show("Divide", Sve.Divide(a, b));
		Show("MaxNumber", Sve.MaxNumber(a, b));
		Show("MinNumber", Sve.MinNumber(a, b));
		Show("Sqrt", Sve.Sqrt(c));
		Show("Sqrt, of negative numbers", Sve.Sqrt(a));
		Show("FusedMultiplyAdd", Sve.FusedMultiplyAdd(a, b, c));
		Show("FusedMultiplySubtract", Sve.FusedMultiplySubtract(a, b, c));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		Show("CompareUnordered", Sve.CompareUnordered(a, b));

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("MaxNumberAcross", Sve.MaxNumberAcross(a));
		Show("MinNumberAcross", Sve.MinNumberAcross(a));
		Show("MaxAcross, without NaN", Sve.MaxAcross(b));
		Show("AddAcross, without NaN", Sve.AddAcross(c));
		Show("AddSequentialAcross", Sve.AddSequentialAcross(b, c));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<float> TrueMaskSingle(SveMaskPattern pattern) => Sve.CreateTrueMaskSingle(pattern);

	private static void OfDouble()
	{
		Console.WriteLine("---- Double ----");
		var a = new Vector<double>(new double[] { -2.25, double.NaN });
		var b = new Vector<double>(new double[] { 0.1, 1.0 });
		var c = new Vector<double>(new double[] { 3.0, 1e200 });
		var mask = new Vector<double>(new double[] { -0.0, 1.0 });
		var all = Sve.CreateTrueMaskDouble();
		var none = Sve.CreateFalseMaskDouble();

		// masks
		Show("CreateTrueMask", all);
		Show("CreateFalseMask", none);
		Show("CreateTrueMask, LargestPowerOf2", Sve.CreateTrueMaskDouble(SveMaskPattern.LargestPowerOf2));
		Show("CreateTrueMask, LargestMultipleOf3", Sve.CreateTrueMaskDouble(SveMaskPattern.LargestMultipleOf3));
		Show("CreateTrueMask, LargestMultipleOf4", Sve.CreateTrueMaskDouble(SveMaskPattern.LargestMultipleOf4));
		Show("CreateTrueMask, VectorCount1", Sve.CreateTrueMaskDouble(SveMaskPattern.VectorCount1));
		Show("CreateTrueMask, VectorCount2", Sve.CreateTrueMaskDouble(SveMaskPattern.VectorCount2));
		for (int pattern = 0; pattern < 32; pattern++) Show("CreateTrueMask, pattern " + pattern, TrueMaskDouble((SveMaskPattern)pattern));
		Show("CreateWhileLessThanMask, int 1 3", Sve.CreateWhileLessThanMaskDouble(1, 3));
		Show("CreateWhileLessThanMask, int -2 1", Sve.CreateWhileLessThanMaskDouble(-2, 1));
		Show("CreateWhileLessThanMask, int 5 5", Sve.CreateWhileLessThanMaskDouble(5, 5));
		Show("CreateWhileLessThanMask, int 7 5", Sve.CreateWhileLessThanMaskDouble(7, 5));
		Show("CreateWhileLessThanMask, int 0 100", Sve.CreateWhileLessThanMaskDouble(0, 100));
		Show("CreateWhileLessThanMask, int to the largest", Sve.CreateWhileLessThanMaskDouble(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanMask, uint 1 2", Sve.CreateWhileLessThanMaskDouble(1u, 2u));
		Show("CreateWhileLessThanMask, uint over the sign", Sve.CreateWhileLessThanMaskDouble(2147483647u, 2147483649u));
		Show("CreateWhileLessThanMask, long -1 0", Sve.CreateWhileLessThanMaskDouble(-1L, 0L));
		Show("CreateWhileLessThanMask, long far apart", Sve.CreateWhileLessThanMaskDouble(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanMask, ulong 0 1", Sve.CreateWhileLessThanMaskDouble(0ul, 1ul));
		Show("CreateWhileLessThanMask, ulong to the largest", Sve.CreateWhileLessThanMaskDouble(longEnds[0] - 1, longEnds[0]));
		Show("CreateWhileLessThanOrEqualMask, int 1 3", Sve.CreateWhileLessThanOrEqualMaskDouble(1, 3));
		Show("CreateWhileLessThanOrEqualMask, int -2 1", Sve.CreateWhileLessThanOrEqualMaskDouble(-2, 1));
		Show("CreateWhileLessThanOrEqualMask, int 5 5", Sve.CreateWhileLessThanOrEqualMaskDouble(5, 5));
		Show("CreateWhileLessThanOrEqualMask, int 7 5", Sve.CreateWhileLessThanOrEqualMaskDouble(7, 5));
		Show("CreateWhileLessThanOrEqualMask, int 0 100", Sve.CreateWhileLessThanOrEqualMaskDouble(0, 100));
		Show("CreateWhileLessThanOrEqualMask, int to the largest", Sve.CreateWhileLessThanOrEqualMaskDouble(ends[0] - 1, ends[0]));
		Show("CreateWhileLessThanOrEqualMask, uint 1 2", Sve.CreateWhileLessThanOrEqualMaskDouble(1u, 2u));
		Show("CreateWhileLessThanOrEqualMask, uint over the sign", Sve.CreateWhileLessThanOrEqualMaskDouble(2147483647u, 2147483649u));
		Show("CreateWhileLessThanOrEqualMask, long -1 0", Sve.CreateWhileLessThanOrEqualMaskDouble(-1L, 0L));
		Show("CreateWhileLessThanOrEqualMask, long far apart", Sve.CreateWhileLessThanOrEqualMaskDouble(-5000000000L, 5000000000L));
		Show("CreateWhileLessThanOrEqualMask, ulong 0 1", Sve.CreateWhileLessThanOrEqualMaskDouble(0ul, 1ul));
		Show("CreateWhileLessThanOrEqualMask, ulong to the largest", Sve.CreateWhileLessThanOrEqualMaskDouble(longEnds[0] - 1, longEnds[0]));
		Show("ConditionalSelect", Sve.ConditionalSelect(mask, a, b));
		Show("ConditionalSelect, all", Sve.ConditionalSelect(all, a, b));
		Show("ConditionalSelect, none", Sve.ConditionalSelect(none, a, b));
		Show("GetActiveElementCount", Sve.GetActiveElementCount(all, mask));
		Show("GetActiveElementCount, under a mask", Sve.GetActiveElementCount(Sve.CreateWhileLessThanMaskDouble(0, 1), mask));
		Show("TestAnyTrue", Sve.TestAnyTrue(all, mask));
		Show("TestAnyTrue, mask first", Sve.TestAnyTrue(mask, all));
		Show("TestAnyTrue, none", Sve.TestAnyTrue(all, none));
		Show("TestAnyTrue, of itself", Sve.TestAnyTrue(mask, mask));
		Show("TestFirstTrue", Sve.TestFirstTrue(all, mask));
		Show("TestFirstTrue, mask first", Sve.TestFirstTrue(mask, all));
		Show("TestFirstTrue, none", Sve.TestFirstTrue(all, none));
		Show("TestFirstTrue, of itself", Sve.TestFirstTrue(mask, mask));
		Show("TestLastTrue", Sve.TestLastTrue(all, mask));
		Show("TestLastTrue, mask first", Sve.TestLastTrue(mask, all));
		Show("TestLastTrue, none", Sve.TestLastTrue(all, none));
		Show("TestLastTrue, of itself", Sve.TestLastTrue(mask, mask));
		Show("Compact", Sve.Compact(mask, a));
		Show("Compact, all", Sve.Compact(all, a));
		Show("Compact, none", Sve.Compact(none, a));

		// memory: the elements around the ones a mask names stay what they were
		double* memory = stackalloc double[6];
		for (int index = 0; index < 6; index++) memory[index] = (double)(index + 1);
		Show("LoadVector", Sve.LoadVector(mask, memory + 2));
		Show("LoadVector, all", Sve.LoadVector(all, memory + 1));
		Show("LoadVectorNonTemporal", Sve.LoadVectorNonTemporal(mask, memory + 2));
		Sve.StoreAndZip(mask, memory + 2, a);
		Show("StoreAndZip, memory 0", Sve.LoadVector(all, memory + 0));
		Show("StoreAndZip, memory 1", Sve.LoadVector(all, memory + 2));
		Show("StoreAndZip, memory 2", Sve.LoadVector(all, memory + 4));
		Sve.StoreNonTemporal(Sve.CreateWhileLessThanMaskDouble(0, 1), memory + 4, b);
		Show("StoreNonTemporal, memory 2", Sve.LoadVector(all, memory + 4));

		// arithmetic
		Show("Add", Sve.Add(a, b));
		Show("Subtract", Sve.Subtract(a, b));
		Show("Multiply", Sve.Multiply(a, b));
		Show("Min", Sve.Min(a, b));
		Show("Max", Sve.Max(a, b));
		Show("AbsoluteDifference", Sve.AbsoluteDifference(a, b));
		Show("Abs", Sve.Abs(a));
		Show("Negate", Sve.Negate(a));
		Show("Divide", Sve.Divide(a, b));
		Show("MaxNumber", Sve.MaxNumber(a, b));
		Show("MinNumber", Sve.MinNumber(a, b));
		Show("Sqrt", Sve.Sqrt(c));
		Show("Sqrt, of negative numbers", Sve.Sqrt(a));
		Show("FusedMultiplyAdd", Sve.FusedMultiplyAdd(a, b, c));
		Show("FusedMultiplySubtract", Sve.FusedMultiplySubtract(a, b, c));

		// comparisons
		Show("CompareEqual", Sve.CompareEqual(a, b));
		Show("CompareNotEqualTo", Sve.CompareNotEqualTo(a, b));
		Show("CompareGreaterThan", Sve.CompareGreaterThan(a, b));
		Show("CompareGreaterThanOrEqual", Sve.CompareGreaterThanOrEqual(a, b));
		Show("CompareLessThan", Sve.CompareLessThan(a, b));
		Show("CompareLessThanOrEqual", Sve.CompareLessThanOrEqual(a, b));
		Show("CompareUnordered", Sve.CompareUnordered(a, b));

		// all elements to one number
		Show("AddAcross", Sve.AddAcross(a));
		Show("MaxAcross", Sve.MaxAcross(a));
		Show("MinAcross", Sve.MinAcross(a));
		Show("AddAcross, of a sum that does not fit an element", Sve.AddAcross(Sve.Max(a, b)));
		Show("MaxNumberAcross", Sve.MaxNumberAcross(a));
		Show("MinNumberAcross", Sve.MinNumberAcross(a));
		Show("MaxAcross, without NaN", Sve.MaxAcross(b));
		Show("AddAcross, without NaN", Sve.AddAcross(c));
		Show("AddSequentialAcross", Sve.AddSequentialAcross(b, c));
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Vector<double> TrueMaskDouble(SveMaskPattern pattern) => Sve.CreateTrueMaskDouble(pattern);
}
