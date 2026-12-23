using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;

#pragma warning disable SYSLIB5003 // .NET marks the classes of SVE as experimental
#pragma warning disable CA1857 // a constant is expected

/// <summary>
/// The classes System.Runtime.Intrinsics.Arm.Sve2, SveSha3 and SveSm4: every method, for each element type it
/// exists for. Each is called with two sets of values (the masks made of two numbers or two addresses with
/// four, the methods that look for equal elements with three), and the result is printed as the bits of its
/// elements. A floating point result that is no number is printed as NaN, since which NaN an instruction
/// hands on is not the same in every compiler (SPEC.md).
///
/// This file is written by a generator, from the declarations of .NET. It builds as a .NET program as it is,
/// and the expected output of a build with the three extensions is what .NET 11 printed for it on a CPU with
/// SVE registers of 128 bits (a Cortex-A720). A build without sve2 prints one line, and one without svesha3 or
/// svesm4 one line for that class.
/// </summary>
internal static unsafe class Program
{
	private const int BufferSize = 256;

	private static int Main()
	{
		if (!Sve2.IsSupported)
		{
			Console.WriteLine("Sve2 is not supported");
			return 0;
		}
		Console.WriteLine("Sve2 is supported, a Vector<byte> has " + Vector<byte>.Count + " elements");
		OfSve2();
		if (SveSha3.IsSupported) OfSveSha3();
		else Console.WriteLine("SveSha3 is not supported");
		if (SveSm4.IsSupported) OfSveSm4();
		else Console.WriteLine("SveSm4 is not supported");
		return 0;
	}

	private static void OfSveSha3()
	{
		for (int which = 0; which < 2; which++)
		{
			Out("SveSha3.BitwiseRotateLeftBy1AndXor(<long>, <long>) " + which, SveSha3.BitwiseRotateLeftBy1AndXor(Data<long>(which * 3), Data<long>(which * 3 + 1)));
			Out("SveSha3.BitwiseRotateLeftBy1AndXor(<ulong>, <ulong>) " + which, SveSha3.BitwiseRotateLeftBy1AndXor(Data<ulong>(which * 3), Data<ulong>(which * 3 + 1)));
		}
	}

	private static void OfSveSm4()
	{
		for (int which = 0; which < 2; which++)
		{
			Out("SveSm4.Encode(<uint>, <uint>) " + which, SveSm4.Encode(Data<uint>(which * 3), Data<uint>(which * 3 + 1)));
			Out("SveSm4.KeyUpdate(<uint>, <uint>) " + which, SveSm4.KeyUpdate(Data<uint>(which * 3), Data<uint>(which * 3 + 1)));
		}
	}

	/// <summary>The memory the loads read and the stores write: every byte another number.</summary>
	private static void Fill(byte* buffer)
	{
		for (int index = 0; index < BufferSize; index++) buffer[index] = (byte)(index * 7 + 3);
	}

	private static readonly float[] singles = { 1.5f, -2.25f, 0f, 100.75f, -0.5f, 3f, 1e10f, -1e-3f, 7f, 0.125f, -64f, 2.5f, -0f };
	private static readonly double[] doubles = { 1.5, -2.25, 0, 100.75, -0.5, 3, 1e10, -1e-3, 7, 0.125, -64, 2.5, -0.0 };

	// The two numbers a while mask is made of: three elements, all, none, and two (which are added to the lowest
	// number of the type). They are read from an array, so that no compiler computes the mask itself.
	private static readonly long[] pairs = { 3, 0, 1000, 5, 5, 1000, 2, 0 };
	private static long Pair(int which, int side) => pairs[which * 2 + side];

	/// <summary>A vector of values that depend on <paramref name="which"/>: any bits for integers, plain numbers for float and double.</summary>
	private static Vector<T> Data<T>(int which) where T : struct
	{
		byte* bytes = stackalloc byte[16];
		if (typeof(T) == typeof(float))
		{
			for (int element = 0; element < 4; element++) ((float*)bytes)[element] = singles[(which * 5 + element * 3) % singles.Length];
		}
		else if (typeof(T) == typeof(double))
		{
			for (int element = 0; element < 2; element++) ((double*)bytes)[element] = doubles[(which * 5 + element * 3) % doubles.Length];
		}
		else
		{
			for (int index = 0; index < 16; index++) bytes[index] = (byte)(((index * 37 + which * 101 + 13) * 73) >> 2);
		}
		return Unsafe.ReadUnaligned<Vector<T>>(bytes);
	}

	/// <summary>A vector whose elements are the numbers <paramref name="values"/> gives for their places.</summary>
	private static Vector<T> Numbers<T>(Func<int, int, ulong> values) where T : struct
	{
		int size = Unsafe.SizeOf<T>();
		int count = 16 / size;
		byte* bytes = stackalloc byte[16];
		for (int element = 0; element < count; element++)
		{
			ulong value = values(element, count);
			for (int index = 0; index < size; index++) bytes[element * size + index] = (byte)(value >> (index * 8));
		}
		return Unsafe.ReadUnaligned<Vector<T>>(bytes);
	}

	/// <summary>A mask: all elements, every other one, the first half, or the second and the last element.</summary>
	private static Vector<T> Mask<T>(int which) where T : struct
	{
		return Numbers<T>((element, count) =>
		{
			bool on = (which % 4) switch { 0 => true, 1 => element % 2 == 0, 2 => element < count / 2, _ => element == 1 || element == count - 1 };
			return on ? ulong.MaxValue : 0;
		});
	}

	/// <summary>Places in the memory, each another one, as indices of elements and as distances in bytes.</summary>
	private static Vector<T> Indices<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 3 + which * 2 + 1) % 8));
	private static Vector<T> Offsets<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 3 + which * 2 + 1) % 8 * 8));
	private static Vector<ulong> Addresses(byte* buffer, int which) => Numbers<ulong>((element, count) => (ulong)buffer + (ulong)((element * 3 + which * 2 + 1) % 8 * 8));

	/// <summary>Indices into a vector, two of them behind its end, and into a table of two vectors.</summary>
	private static Vector<T> Small<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 5 + which * 3) % (count + 2)));
	private static Vector<T> Wide<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 5 + which * 3) % (count * 2 + 2)));

	/// <summary>Counts to shift by, to the left and (negative) to the right, some of them by more bits than an element has.</summary>
	private static Vector<T> Shifts<T>(int which) where T : struct
	{
		int bits = Unsafe.SizeOf<T>() * 8;
		return Numbers<T>((element, count) => (ulong)(long)((element * 5 + which * 3) % (bits / 2 + 3) * (element % 3 == 1 ? -1 : 1) + (element == count - 1 ? bits : 0)));
	}

	/// <summary>The elements of a vector, first to last, each as the hexadecimal digits of its bits.</summary>
	private static string Bits<T>(Vector<T> value) where T : struct
	{
		int size = Unsafe.SizeOf<T>();
		byte* bytes = stackalloc byte[16];
		Unsafe.WriteUnaligned(bytes, value);
		string text = "";
		for (int element = 0; element < 16 / size; element++)
		{
			if (element > 0) text += " ";
			for (int index = size - 1; index >= 0; index--) text += bytes[element * size + index].ToString("X2");
		}
		return text;
	}

	private static void Out<T>(string name, Vector<T> value) where T : struct
	{
		if (typeof(T) != typeof(float) && typeof(T) != typeof(double))
		{
			Console.WriteLine(name + ": " + Bits(value));
			return;
		}
		byte* bytes = stackalloc byte[16];
		Unsafe.WriteUnaligned(bytes, value);
		string text = "";
		for (int element = 0; element < Vector<T>.Count; element++)
		{
			if (element > 0) text += " ";
			text += typeof(T) == typeof(float) ? Text(((float*)bytes)[element]) : Text(((double*)bytes)[element]);
		}
		Console.WriteLine(name + ": " + text);
	}

	// all bits set is a mask and is printed as it is; every other NaN is printed as NaN
	private static string Text(float value) => float.IsNaN(value) && BitConverter.SingleToInt32Bits(value) != -1 ? "NaN" : BitConverter.SingleToInt32Bits(value).ToString("X8");
	private static string Text(double value) => double.IsNaN(value) && BitConverter.DoubleToInt64Bits(value) != -1 ? "NaN" : BitConverter.DoubleToInt64Bits(value).ToString("X16");

	private static ulong Element<T>(Vector<T> value, int element) where T : struct
	{
		int size = Unsafe.SizeOf<T>();
		byte* bytes = stackalloc byte[16];
		Unsafe.WriteUnaligned(bytes, value);
		ulong number = 0;
		for (int index = size - 1; index >= 0; index--) number = number << 8 | bytes[element * size + index];
		return number;
	}

	/// <summary>
	/// An addition with carry in plain code: each even element of <paramref name="to"/>, plus the even or the odd
	/// element of <paramref name="add"/> beside it, plus the lowest bit of the odd element of
	/// <paramref name="carry"/>. The sum is the even element of the result and its carry the odd one.
	/// </summary>
	private static Vector<T> Sum<T>(Vector<T> to, Vector<T> add, Vector<T> carry, bool odd) where T : struct
	{
		ulong all = Unsafe.SizeOf<T>() == 8 ? ulong.MaxValue : uint.MaxValue;
		return Numbers<T>((element, count) =>
		{
			int pair = element & ~1;
			ulong first = Element(to, pair), second = Element(add, pair + (odd ? 1 : 0)), bit = Element(carry, pair + 1) & 1;
			ulong two = (first + second) & all, three = (two + bit) & all;
			if ((element & 1) == 0) return three;
			return two < first || three < two ? 1UL : 0UL;
		});
	}

	/// <summary>
	/// The result of AddCarryWideningEven or AddCarryWideningOdd. The function the documentation of .NET names
	/// for them (svadclb, svadclt) adds to left the elements of right and the carry bits of the third vector,
	/// which is also the order SubtractBorrowWidening has in .NET. .NET 11 adds to the third vector the elements
	/// of left and the carry bits of right. So the line says which of the two the result is, and the expected
	/// output has the first (SPEC.md).
	/// </summary>
	private static void Carried<T>(string name, Vector<T> result, Vector<T> left, Vector<T> right, Vector<T> carry, bool odd) where T : struct
	{
		string bits = Bits(result);
		if (bits == Bits(Sum(left, right, carry, odd))) Console.WriteLine(name + ": left, right and the carry bits of the third vector, as the documented function adds them");
		else if (bits == Bits(Sum(carry, left, right, odd))) Console.WriteLine(name + ": the third vector, left and the carry bits of right, as .NET 11 adds them");
		else Console.WriteLine(name + ": " + bits + " is neither");
	}

	/// <summary>The first bytes of the memory, after a store.</summary>
	private static void Memory(string name, byte* buffer)
	{
		string text = "";
		for (int index = 0; index < 80; index++) text += buffer[index].ToString("X2");
		Console.WriteLine(name + ": " + text);
	}

	private static void OfSve2()
	{
		TestAbsSaturate();
		TestAbsoluteDifferenceAdd();
		TestAbsoluteDifferenceWideningEven();
		TestAbsoluteDifferenceWideningLowerAndAddEven();
		TestAbsoluteDifferenceWideningLowerAndAddOdd();
		TestAbsoluteDifferenceWideningOdd();
		TestAddCarryWideningEven();
		TestAddCarryWideningOdd();
		TestAddHighNarrowingEven();
		TestAddHighNarrowingOdd();
		TestAddPairwise();
		TestAddPairwiseWideningAndAdd();
		TestAddRotateComplex();
		TestAddRoundedHighNarrowingEven();
		TestAddRoundedHighNarrowingOdd();
		TestAddSaturate();
		TestAddSaturateRotateComplex();
		TestAddWideningEven();
		TestAddWideningEvenOdd();
		TestAddWideningOdd();
		TestBitwiseClearXor();
		TestBitwiseSelect();
		TestBitwiseSelectLeftInverted();
		TestBitwiseSelectRightInverted();
		TestConvertToDoubleOdd();
		TestConvertToSingleEvenRoundToOdd();
		TestConvertToSingleOdd();
		TestConvertToSingleOddRoundToOdd();
		TestCountMatchingElements();
		TestCountMatchingElementsIn128BitSegments();
		TestCreateWhileGreaterThanMaskByte();
		TestCreateWhileGreaterThanMaskDouble();
		TestCreateWhileGreaterThanMaskInt16();
		TestCreateWhileGreaterThanMaskInt32();
		TestCreateWhileGreaterThanMaskInt64();
		TestCreateWhileGreaterThanMaskSByte();
		TestCreateWhileGreaterThanMaskSingle();
		TestCreateWhileGreaterThanMaskUInt16();
		TestCreateWhileGreaterThanMaskUInt32();
		TestCreateWhileGreaterThanMaskUInt64();
		TestCreateWhileGreaterThanOrEqualMaskByte();
		TestCreateWhileGreaterThanOrEqualMaskDouble();
		TestCreateWhileGreaterThanOrEqualMaskInt16();
		TestCreateWhileGreaterThanOrEqualMaskInt32();
		TestCreateWhileGreaterThanOrEqualMaskInt64();
		TestCreateWhileGreaterThanOrEqualMaskSByte();
		TestCreateWhileGreaterThanOrEqualMaskSingle();
		TestCreateWhileGreaterThanOrEqualMaskUInt16();
		TestCreateWhileGreaterThanOrEqualMaskUInt32();
		TestCreateWhileGreaterThanOrEqualMaskUInt64();
		TestCreateWhileReadAfterWriteMaskByte();
		TestCreateWhileReadAfterWriteMaskDouble();
		TestCreateWhileReadAfterWriteMaskInt16();
		TestCreateWhileReadAfterWriteMaskInt32();
		TestCreateWhileReadAfterWriteMaskInt64();
		TestCreateWhileReadAfterWriteMaskSByte();
		TestCreateWhileReadAfterWriteMaskSingle();
		TestCreateWhileReadAfterWriteMaskUInt16();
		TestCreateWhileReadAfterWriteMaskUInt32();
		TestCreateWhileReadAfterWriteMaskUInt64();
		TestCreateWhileWriteAfterReadMaskByte();
		TestCreateWhileWriteAfterReadMaskDouble();
		TestCreateWhileWriteAfterReadMaskInt16();
		TestCreateWhileWriteAfterReadMaskInt32();
		TestCreateWhileWriteAfterReadMaskInt64();
		TestCreateWhileWriteAfterReadMaskSByte();
		TestCreateWhileWriteAfterReadMaskSingle();
		TestCreateWhileWriteAfterReadMaskUInt16();
		TestCreateWhileWriteAfterReadMaskUInt32();
		TestCreateWhileWriteAfterReadMaskUInt64();
		TestDotProductRotateComplex();
		TestDotProductRotateComplexBySelectedIndex();
		TestFusedAddHalving();
		TestFusedAddRoundedHalving();
		TestFusedSubtractHalving();
		TestGatherVectorByteZeroExtendNonTemporal();
		TestGatherVectorInt16SignExtendNonTemporal();
		TestGatherVectorInt16WithByteOffsetsSignExtendNonTemporal();
		TestGatherVectorInt32SignExtendNonTemporal();
		TestGatherVectorInt32WithByteOffsetsSignExtendNonTemporal();
		TestGatherVectorNonTemporal();
		TestGatherVectorSByteSignExtendNonTemporal();
		TestGatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal();
		TestGatherVectorUInt16ZeroExtendNonTemporal();
		TestGatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal();
		TestGatherVectorUInt32ZeroExtendNonTemporal();
		TestGatherVectorWithByteOffsetsNonTemporal();
		TestInterleavingXorEvenOdd();
		TestInterleavingXorOddEven();
		TestLog2();
		TestMatch();
		TestMaxNumberPairwise();
		TestMaxPairwise();
		TestMinNumberPairwise();
		TestMinPairwise();
		TestMultiplyAddBySelectedScalar();
		TestMultiplyAddRotateComplex();
		TestMultiplyAddRotateComplexBySelectedScalar();
		TestMultiplyAddRoundedDoublingSaturateHighRotateComplex();
		TestMultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar();
		TestMultiplyBySelectedScalar();
		TestMultiplyBySelectedScalarWideningEven();
		TestMultiplyBySelectedScalarWideningEvenAndAdd();
		TestMultiplyBySelectedScalarWideningEvenAndSubtract();
		TestMultiplyBySelectedScalarWideningOdd();
		TestMultiplyBySelectedScalarWideningOddAndAdd();
		TestMultiplyBySelectedScalarWideningOddAndSubtract();
		TestMultiplyDoublingBySelectedScalarSaturateHigh();
		TestMultiplyDoublingSaturateHigh();
		TestMultiplyDoublingWideningAndAddSaturateEven();
		TestMultiplyDoublingWideningAndAddSaturateEvenOdd();
		TestMultiplyDoublingWideningAndAddSaturateOdd();
		TestMultiplyDoublingWideningAndSubtractSaturateEven();
		TestMultiplyDoublingWideningAndSubtractSaturateEvenOdd();
		TestMultiplyDoublingWideningAndSubtractSaturateOdd();
		TestMultiplyDoublingWideningBySelectedScalarAndAddSaturateEven();
		TestMultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd();
		TestMultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven();
		TestMultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd();
		TestMultiplyDoublingWideningSaturateEven();
		TestMultiplyDoublingWideningSaturateEvenBySelectedScalar();
		TestMultiplyDoublingWideningSaturateOdd();
		TestMultiplyDoublingWideningSaturateOddBySelectedScalar();
		TestMultiplyRoundedDoublingBySelectedScalarSaturateHigh();
		TestMultiplyRoundedDoublingSaturateAndAddHigh();
		TestMultiplyRoundedDoublingSaturateAndSubtractHigh();
		TestMultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh();
		TestMultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh();
		TestMultiplyRoundedDoublingSaturateHigh();
		TestMultiplySubtractBySelectedScalar();
		TestMultiplyWideningEven();
		TestMultiplyWideningEvenAndAdd();
		TestMultiplyWideningEvenAndSubtract();
		TestMultiplyWideningOdd();
		TestMultiplyWideningOddAndAdd();
		TestMultiplyWideningOddAndSubtract();
		TestNegateSaturate();
		TestNoMatch();
		TestPolynomialMultiply();
		TestPolynomialMultiplyWideningEven();
		TestPolynomialMultiplyWideningOdd();
		TestReciprocalEstimate();
		TestReciprocalSqrtEstimate();
		TestSaturatingExtractNarrowingLower();
		TestSaturatingExtractNarrowingUpper();
		TestSaturatingExtractUnsignedNarrowingLower();
		TestSaturatingExtractUnsignedNarrowingUpper();
		TestScatter16BitNarrowingNonTemporal();
		TestScatter16BitWithByteOffsetsNarrowingNonTemporal();
		TestScatter32BitNarrowingNonTemporal();
		TestScatter32BitWithByteOffsetsNarrowingNonTemporal();
		TestScatter8BitNarrowingNonTemporal();
		TestScatter8BitWithByteOffsetsNarrowingNonTemporal();
		TestScatterNonTemporal();
		TestScatterWithByteOffsetsNonTemporal();
		TestShiftArithmeticRounded();
		TestShiftArithmeticRoundedSaturate();
		TestShiftArithmeticSaturate();
		TestShiftLeftAndInsert();
		TestShiftLeftLogicalSaturate();
		TestShiftLeftLogicalSaturateUnsigned();
		TestShiftLeftLogicalWideningEven();
		TestShiftLeftLogicalWideningOdd();
		TestShiftLogicalRounded();
		TestShiftLogicalRoundedSaturate();
		TestShiftRightAndInsert();
		TestShiftRightArithmeticAdd();
		TestShiftRightArithmeticNarrowingSaturateEven();
		TestShiftRightArithmeticNarrowingSaturateOdd();
		TestShiftRightArithmeticNarrowingSaturateUnsignedEven();
		TestShiftRightArithmeticNarrowingSaturateUnsignedOdd();
		TestShiftRightArithmeticRounded();
		TestShiftRightArithmeticRoundedAdd();
		TestShiftRightArithmeticRoundedNarrowingSaturateEven();
		TestShiftRightArithmeticRoundedNarrowingSaturateOdd();
		TestShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven();
		TestShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd();
		TestShiftRightLogicalAdd();
		TestShiftRightLogicalNarrowingEven();
		TestShiftRightLogicalNarrowingOdd();
		TestShiftRightLogicalNarrowingSaturateEven();
		TestShiftRightLogicalNarrowingSaturateOdd();
		TestShiftRightLogicalRounded();
		TestShiftRightLogicalRoundedAdd();
		TestShiftRightLogicalRoundedNarrowingEven();
		TestShiftRightLogicalRoundedNarrowingOdd();
		TestShiftRightLogicalRoundedNarrowingSaturateEven();
		TestShiftRightLogicalRoundedNarrowingSaturateOdd();
		TestSubtractBorrowWideningEven();
		TestSubtractBorrowWideningOdd();
		TestSubtractHighNarrowingEven();
		TestSubtractHighNarrowingOdd();
		TestSubtractRoundedHighNarrowingEven();
		TestSubtractRoundedHighNarrowingOdd();
		TestSubtractSaturate();
		TestSubtractWideningEven();
		TestSubtractWideningEvenOdd();
		TestSubtractWideningOdd();
		TestSubtractWideningOddEven();
		TestVectorTableLookup();
		TestVectorTableLookupExtension();
		TestXor();
		TestXorRotateRight();
	}

	private static void TestAbsSaturate()
	{
		Out("AbsSaturate(<int>) 0", Sve2.AbsSaturate(Data<int>(0)));
		Out("AbsSaturate(<int>) 1", Sve2.AbsSaturate(Data<int>(3)));
		Out("AbsSaturate(<long>) 0", Sve2.AbsSaturate(Data<long>(0)));
		Out("AbsSaturate(<long>) 1", Sve2.AbsSaturate(Data<long>(3)));
		Out("AbsSaturate(<sbyte>) 0", Sve2.AbsSaturate(Data<sbyte>(0)));
		Out("AbsSaturate(<sbyte>) 1", Sve2.AbsSaturate(Data<sbyte>(3)));
		Out("AbsSaturate(<short>) 0", Sve2.AbsSaturate(Data<short>(0)));
		Out("AbsSaturate(<short>) 1", Sve2.AbsSaturate(Data<short>(3)));
	}

	private static void TestAbsoluteDifferenceAdd()
	{
		Out("AbsoluteDifferenceAdd(<byte>, <byte>, <byte>) 0", Sve2.AbsoluteDifferenceAdd(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("AbsoluteDifferenceAdd(<byte>, <byte>, <byte>) 1", Sve2.AbsoluteDifferenceAdd(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("AbsoluteDifferenceAdd(<int>, <int>, <int>) 0", Sve2.AbsoluteDifferenceAdd(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("AbsoluteDifferenceAdd(<int>, <int>, <int>) 1", Sve2.AbsoluteDifferenceAdd(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("AbsoluteDifferenceAdd(<long>, <long>, <long>) 0", Sve2.AbsoluteDifferenceAdd(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("AbsoluteDifferenceAdd(<long>, <long>, <long>) 1", Sve2.AbsoluteDifferenceAdd(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("AbsoluteDifferenceAdd(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.AbsoluteDifferenceAdd(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("AbsoluteDifferenceAdd(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.AbsoluteDifferenceAdd(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("AbsoluteDifferenceAdd(<short>, <short>, <short>) 0", Sve2.AbsoluteDifferenceAdd(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("AbsoluteDifferenceAdd(<short>, <short>, <short>) 1", Sve2.AbsoluteDifferenceAdd(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("AbsoluteDifferenceAdd(<uint>, <uint>, <uint>) 0", Sve2.AbsoluteDifferenceAdd(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("AbsoluteDifferenceAdd(<uint>, <uint>, <uint>) 1", Sve2.AbsoluteDifferenceAdd(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("AbsoluteDifferenceAdd(<ulong>, <ulong>, <ulong>) 0", Sve2.AbsoluteDifferenceAdd(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("AbsoluteDifferenceAdd(<ulong>, <ulong>, <ulong>) 1", Sve2.AbsoluteDifferenceAdd(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("AbsoluteDifferenceAdd(<ushort>, <ushort>, <ushort>) 0", Sve2.AbsoluteDifferenceAdd(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("AbsoluteDifferenceAdd(<ushort>, <ushort>, <ushort>) 1", Sve2.AbsoluteDifferenceAdd(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestAbsoluteDifferenceWideningEven()
	{
		Out("AbsoluteDifferenceWideningEven(<byte>, <byte>) 0", Sve2.AbsoluteDifferenceWideningEven(Data<byte>(0), Data<byte>(1)));
		Out("AbsoluteDifferenceWideningEven(<byte>, <byte>) 1", Sve2.AbsoluteDifferenceWideningEven(Data<byte>(3), Data<byte>(4)));
		Out("AbsoluteDifferenceWideningEven(<int>, <int>) 0", Sve2.AbsoluteDifferenceWideningEven(Data<int>(0), Data<int>(1)));
		Out("AbsoluteDifferenceWideningEven(<int>, <int>) 1", Sve2.AbsoluteDifferenceWideningEven(Data<int>(3), Data<int>(4)));
		Out("AbsoluteDifferenceWideningEven(<sbyte>, <sbyte>) 0", Sve2.AbsoluteDifferenceWideningEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AbsoluteDifferenceWideningEven(<sbyte>, <sbyte>) 1", Sve2.AbsoluteDifferenceWideningEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AbsoluteDifferenceWideningEven(<short>, <short>) 0", Sve2.AbsoluteDifferenceWideningEven(Data<short>(0), Data<short>(1)));
		Out("AbsoluteDifferenceWideningEven(<short>, <short>) 1", Sve2.AbsoluteDifferenceWideningEven(Data<short>(3), Data<short>(4)));
		Out("AbsoluteDifferenceWideningEven(<uint>, <uint>) 0", Sve2.AbsoluteDifferenceWideningEven(Data<uint>(0), Data<uint>(1)));
		Out("AbsoluteDifferenceWideningEven(<uint>, <uint>) 1", Sve2.AbsoluteDifferenceWideningEven(Data<uint>(3), Data<uint>(4)));
		Out("AbsoluteDifferenceWideningEven(<ushort>, <ushort>) 0", Sve2.AbsoluteDifferenceWideningEven(Data<ushort>(0), Data<ushort>(1)));
		Out("AbsoluteDifferenceWideningEven(<ushort>, <ushort>) 1", Sve2.AbsoluteDifferenceWideningEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAbsoluteDifferenceWideningLowerAndAddEven()
	{
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<int>, <short>, <short>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<int>, <short>, <short>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<long>, <int>, <int>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<long>, <int>, <int>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<short>, <sbyte>, <sbyte>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<short>, <sbyte>, <sbyte>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<uint>, <ushort>, <ushort>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<uint>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<uint>, <ushort>, <ushort>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<uint>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<ulong>, <uint>, <uint>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<ulong>(0), Data<uint>(1), Data<uint>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<ulong>, <uint>, <uint>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<ulong>(3), Data<uint>(4), Data<uint>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<ushort>, <byte>, <byte>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<ushort>(0), Data<byte>(1), Data<byte>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddEven(<ushort>, <byte>, <byte>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddEven(Data<ushort>(3), Data<byte>(4), Data<byte>(5)));
	}

	private static void TestAbsoluteDifferenceWideningLowerAndAddOdd()
	{
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<int>, <short>, <short>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<int>, <short>, <short>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<long>, <int>, <int>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<long>, <int>, <int>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<short>, <sbyte>, <sbyte>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<short>, <sbyte>, <sbyte>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<uint>, <ushort>, <ushort>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<uint>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<uint>, <ushort>, <ushort>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<uint>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<ulong>, <uint>, <uint>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<ulong>(0), Data<uint>(1), Data<uint>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<ulong>, <uint>, <uint>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<ulong>(3), Data<uint>(4), Data<uint>(5)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<ushort>, <byte>, <byte>) 0", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<ushort>(0), Data<byte>(1), Data<byte>(2)));
		Out("AbsoluteDifferenceWideningLowerAndAddOdd(<ushort>, <byte>, <byte>) 1", Sve2.AbsoluteDifferenceWideningLowerAndAddOdd(Data<ushort>(3), Data<byte>(4), Data<byte>(5)));
	}

	private static void TestAbsoluteDifferenceWideningOdd()
	{
		Out("AbsoluteDifferenceWideningOdd(<byte>, <byte>) 0", Sve2.AbsoluteDifferenceWideningOdd(Data<byte>(0), Data<byte>(1)));
		Out("AbsoluteDifferenceWideningOdd(<byte>, <byte>) 1", Sve2.AbsoluteDifferenceWideningOdd(Data<byte>(3), Data<byte>(4)));
		Out("AbsoluteDifferenceWideningOdd(<int>, <int>) 0", Sve2.AbsoluteDifferenceWideningOdd(Data<int>(0), Data<int>(1)));
		Out("AbsoluteDifferenceWideningOdd(<int>, <int>) 1", Sve2.AbsoluteDifferenceWideningOdd(Data<int>(3), Data<int>(4)));
		Out("AbsoluteDifferenceWideningOdd(<sbyte>, <sbyte>) 0", Sve2.AbsoluteDifferenceWideningOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AbsoluteDifferenceWideningOdd(<sbyte>, <sbyte>) 1", Sve2.AbsoluteDifferenceWideningOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AbsoluteDifferenceWideningOdd(<short>, <short>) 0", Sve2.AbsoluteDifferenceWideningOdd(Data<short>(0), Data<short>(1)));
		Out("AbsoluteDifferenceWideningOdd(<short>, <short>) 1", Sve2.AbsoluteDifferenceWideningOdd(Data<short>(3), Data<short>(4)));
		Out("AbsoluteDifferenceWideningOdd(<uint>, <uint>) 0", Sve2.AbsoluteDifferenceWideningOdd(Data<uint>(0), Data<uint>(1)));
		Out("AbsoluteDifferenceWideningOdd(<uint>, <uint>) 1", Sve2.AbsoluteDifferenceWideningOdd(Data<uint>(3), Data<uint>(4)));
		Out("AbsoluteDifferenceWideningOdd(<ushort>, <ushort>) 0", Sve2.AbsoluteDifferenceWideningOdd(Data<ushort>(0), Data<ushort>(1)));
		Out("AbsoluteDifferenceWideningOdd(<ushort>, <ushort>) 1", Sve2.AbsoluteDifferenceWideningOdd(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAddCarryWideningEven()
	{
		Carried("AddCarryWideningEven(<uint>, <uint>, <uint>) 0", Sve2.AddCarryWideningEven(Data<uint>(0), Data<uint>(1), Data<uint>(2)), Data<uint>(0), Data<uint>(1), Data<uint>(2), false);
		Carried("AddCarryWideningEven(<uint>, <uint>, <uint>) 1", Sve2.AddCarryWideningEven(Data<uint>(3), Data<uint>(4), Data<uint>(5)), Data<uint>(3), Data<uint>(4), Data<uint>(5), false);
		Carried("AddCarryWideningEven(<ulong>, <ulong>, <ulong>) 0", Sve2.AddCarryWideningEven(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)), Data<ulong>(0), Data<ulong>(1), Data<ulong>(2), false);
		Carried("AddCarryWideningEven(<ulong>, <ulong>, <ulong>) 1", Sve2.AddCarryWideningEven(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)), Data<ulong>(3), Data<ulong>(4), Data<ulong>(5), false);
	}

	private static void TestAddCarryWideningOdd()
	{
		Carried("AddCarryWideningOdd(<uint>, <uint>, <uint>) 0", Sve2.AddCarryWideningOdd(Data<uint>(0), Data<uint>(1), Data<uint>(2)), Data<uint>(0), Data<uint>(1), Data<uint>(2), true);
		Carried("AddCarryWideningOdd(<uint>, <uint>, <uint>) 1", Sve2.AddCarryWideningOdd(Data<uint>(3), Data<uint>(4), Data<uint>(5)), Data<uint>(3), Data<uint>(4), Data<uint>(5), true);
		Carried("AddCarryWideningOdd(<ulong>, <ulong>, <ulong>) 0", Sve2.AddCarryWideningOdd(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)), Data<ulong>(0), Data<ulong>(1), Data<ulong>(2), true);
		Carried("AddCarryWideningOdd(<ulong>, <ulong>, <ulong>) 1", Sve2.AddCarryWideningOdd(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)), Data<ulong>(3), Data<ulong>(4), Data<ulong>(5), true);
	}

	private static void TestAddHighNarrowingEven()
	{
		Out("AddHighNarrowingEven(<int>, <int>) 0", Sve2.AddHighNarrowingEven(Data<int>(0), Data<int>(1)));
		Out("AddHighNarrowingEven(<int>, <int>) 1", Sve2.AddHighNarrowingEven(Data<int>(3), Data<int>(4)));
		Out("AddHighNarrowingEven(<long>, <long>) 0", Sve2.AddHighNarrowingEven(Data<long>(0), Data<long>(1)));
		Out("AddHighNarrowingEven(<long>, <long>) 1", Sve2.AddHighNarrowingEven(Data<long>(3), Data<long>(4)));
		Out("AddHighNarrowingEven(<short>, <short>) 0", Sve2.AddHighNarrowingEven(Data<short>(0), Data<short>(1)));
		Out("AddHighNarrowingEven(<short>, <short>) 1", Sve2.AddHighNarrowingEven(Data<short>(3), Data<short>(4)));
		Out("AddHighNarrowingEven(<uint>, <uint>) 0", Sve2.AddHighNarrowingEven(Data<uint>(0), Data<uint>(1)));
		Out("AddHighNarrowingEven(<uint>, <uint>) 1", Sve2.AddHighNarrowingEven(Data<uint>(3), Data<uint>(4)));
		Out("AddHighNarrowingEven(<ulong>, <ulong>) 0", Sve2.AddHighNarrowingEven(Data<ulong>(0), Data<ulong>(1)));
		Out("AddHighNarrowingEven(<ulong>, <ulong>) 1", Sve2.AddHighNarrowingEven(Data<ulong>(3), Data<ulong>(4)));
		Out("AddHighNarrowingEven(<ushort>, <ushort>) 0", Sve2.AddHighNarrowingEven(Data<ushort>(0), Data<ushort>(1)));
		Out("AddHighNarrowingEven(<ushort>, <ushort>) 1", Sve2.AddHighNarrowingEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAddHighNarrowingOdd()
	{
		Out("AddHighNarrowingOdd(<byte>, <ushort>, <ushort>) 0", Sve2.AddHighNarrowingOdd(Data<byte>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("AddHighNarrowingOdd(<byte>, <ushort>, <ushort>) 1", Sve2.AddHighNarrowingOdd(Data<byte>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("AddHighNarrowingOdd(<int>, <long>, <long>) 0", Sve2.AddHighNarrowingOdd(Data<int>(0), Data<long>(1), Data<long>(2)));
		Out("AddHighNarrowingOdd(<int>, <long>, <long>) 1", Sve2.AddHighNarrowingOdd(Data<int>(3), Data<long>(4), Data<long>(5)));
		Out("AddHighNarrowingOdd(<sbyte>, <short>, <short>) 0", Sve2.AddHighNarrowingOdd(Data<sbyte>(0), Data<short>(1), Data<short>(2)));
		Out("AddHighNarrowingOdd(<sbyte>, <short>, <short>) 1", Sve2.AddHighNarrowingOdd(Data<sbyte>(3), Data<short>(4), Data<short>(5)));
		Out("AddHighNarrowingOdd(<short>, <int>, <int>) 0", Sve2.AddHighNarrowingOdd(Data<short>(0), Data<int>(1), Data<int>(2)));
		Out("AddHighNarrowingOdd(<short>, <int>, <int>) 1", Sve2.AddHighNarrowingOdd(Data<short>(3), Data<int>(4), Data<int>(5)));
		Out("AddHighNarrowingOdd(<uint>, <ulong>, <ulong>) 0", Sve2.AddHighNarrowingOdd(Data<uint>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("AddHighNarrowingOdd(<uint>, <ulong>, <ulong>) 1", Sve2.AddHighNarrowingOdd(Data<uint>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("AddHighNarrowingOdd(<ushort>, <uint>, <uint>) 0", Sve2.AddHighNarrowingOdd(Data<ushort>(0), Data<uint>(1), Data<uint>(2)));
		Out("AddHighNarrowingOdd(<ushort>, <uint>, <uint>) 1", Sve2.AddHighNarrowingOdd(Data<ushort>(3), Data<uint>(4), Data<uint>(5)));
	}

	private static void TestAddPairwise()
	{
		Out("AddPairwise(<byte>, <byte>) 0", Sve2.AddPairwise(Data<byte>(0), Data<byte>(1)));
		Out("AddPairwise(<byte>, <byte>) 1", Sve2.AddPairwise(Data<byte>(3), Data<byte>(4)));
		Out("AddPairwise(<double>, <double>) 0", Sve2.AddPairwise(Data<double>(0), Data<double>(1)));
		Out("AddPairwise(<double>, <double>) 1", Sve2.AddPairwise(Data<double>(3), Data<double>(4)));
		Out("AddPairwise(<float>, <float>) 0", Sve2.AddPairwise(Data<float>(0), Data<float>(1)));
		Out("AddPairwise(<float>, <float>) 1", Sve2.AddPairwise(Data<float>(3), Data<float>(4)));
		Out("AddPairwise(<int>, <int>) 0", Sve2.AddPairwise(Data<int>(0), Data<int>(1)));
		Out("AddPairwise(<int>, <int>) 1", Sve2.AddPairwise(Data<int>(3), Data<int>(4)));
		Out("AddPairwise(<long>, <long>) 0", Sve2.AddPairwise(Data<long>(0), Data<long>(1)));
		Out("AddPairwise(<long>, <long>) 1", Sve2.AddPairwise(Data<long>(3), Data<long>(4)));
		Out("AddPairwise(<sbyte>, <sbyte>) 0", Sve2.AddPairwise(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AddPairwise(<sbyte>, <sbyte>) 1", Sve2.AddPairwise(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AddPairwise(<short>, <short>) 0", Sve2.AddPairwise(Data<short>(0), Data<short>(1)));
		Out("AddPairwise(<short>, <short>) 1", Sve2.AddPairwise(Data<short>(3), Data<short>(4)));
		Out("AddPairwise(<uint>, <uint>) 0", Sve2.AddPairwise(Data<uint>(0), Data<uint>(1)));
		Out("AddPairwise(<uint>, <uint>) 1", Sve2.AddPairwise(Data<uint>(3), Data<uint>(4)));
		Out("AddPairwise(<ulong>, <ulong>) 0", Sve2.AddPairwise(Data<ulong>(0), Data<ulong>(1)));
		Out("AddPairwise(<ulong>, <ulong>) 1", Sve2.AddPairwise(Data<ulong>(3), Data<ulong>(4)));
		Out("AddPairwise(<ushort>, <ushort>) 0", Sve2.AddPairwise(Data<ushort>(0), Data<ushort>(1)));
		Out("AddPairwise(<ushort>, <ushort>) 1", Sve2.AddPairwise(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAddPairwiseWideningAndAdd()
	{
		Out("AddPairwiseWideningAndAdd(<int>, <short>) 0", Sve2.AddPairwiseWideningAndAdd(Data<int>(0), Data<short>(1)));
		Out("AddPairwiseWideningAndAdd(<int>, <short>) 1", Sve2.AddPairwiseWideningAndAdd(Data<int>(3), Data<short>(4)));
		Out("AddPairwiseWideningAndAdd(<long>, <int>) 0", Sve2.AddPairwiseWideningAndAdd(Data<long>(0), Data<int>(1)));
		Out("AddPairwiseWideningAndAdd(<long>, <int>) 1", Sve2.AddPairwiseWideningAndAdd(Data<long>(3), Data<int>(4)));
		Out("AddPairwiseWideningAndAdd(<short>, <sbyte>) 0", Sve2.AddPairwiseWideningAndAdd(Data<short>(0), Data<sbyte>(1)));
		Out("AddPairwiseWideningAndAdd(<short>, <sbyte>) 1", Sve2.AddPairwiseWideningAndAdd(Data<short>(3), Data<sbyte>(4)));
		Out("AddPairwiseWideningAndAdd(<uint>, <ushort>) 0", Sve2.AddPairwiseWideningAndAdd(Data<uint>(0), Data<ushort>(1)));
		Out("AddPairwiseWideningAndAdd(<uint>, <ushort>) 1", Sve2.AddPairwiseWideningAndAdd(Data<uint>(3), Data<ushort>(4)));
		Out("AddPairwiseWideningAndAdd(<ulong>, <uint>) 0", Sve2.AddPairwiseWideningAndAdd(Data<ulong>(0), Data<uint>(1)));
		Out("AddPairwiseWideningAndAdd(<ulong>, <uint>) 1", Sve2.AddPairwiseWideningAndAdd(Data<ulong>(3), Data<uint>(4)));
		Out("AddPairwiseWideningAndAdd(<ushort>, <byte>) 0", Sve2.AddPairwiseWideningAndAdd(Data<ushort>(0), Data<byte>(1)));
		Out("AddPairwiseWideningAndAdd(<ushort>, <byte>) 1", Sve2.AddPairwiseWideningAndAdd(Data<ushort>(3), Data<byte>(4)));
	}

	private static void TestAddRotateComplex()
	{
		Out("AddRotateComplex(<byte>, <byte>, byte) 0", Sve2.AddRotateComplex(Data<byte>(0), Data<byte>(1), 0));
		Out("AddRotateComplex(<byte>, <byte>, byte) 1", Sve2.AddRotateComplex(Data<byte>(3), Data<byte>(4), 1));
		Out("AddRotateComplex(<int>, <int>, byte) 0", Sve2.AddRotateComplex(Data<int>(0), Data<int>(1), 0));
		Out("AddRotateComplex(<int>, <int>, byte) 1", Sve2.AddRotateComplex(Data<int>(3), Data<int>(4), 1));
		Out("AddRotateComplex(<long>, <long>, byte) 0", Sve2.AddRotateComplex(Data<long>(0), Data<long>(1), 0));
		Out("AddRotateComplex(<long>, <long>, byte) 1", Sve2.AddRotateComplex(Data<long>(3), Data<long>(4), 1));
		Out("AddRotateComplex(<sbyte>, <sbyte>, byte) 0", Sve2.AddRotateComplex(Data<sbyte>(0), Data<sbyte>(1), 0));
		Out("AddRotateComplex(<sbyte>, <sbyte>, byte) 1", Sve2.AddRotateComplex(Data<sbyte>(3), Data<sbyte>(4), 1));
		Out("AddRotateComplex(<short>, <short>, byte) 0", Sve2.AddRotateComplex(Data<short>(0), Data<short>(1), 0));
		Out("AddRotateComplex(<short>, <short>, byte) 1", Sve2.AddRotateComplex(Data<short>(3), Data<short>(4), 1));
		Out("AddRotateComplex(<uint>, <uint>, byte) 0", Sve2.AddRotateComplex(Data<uint>(0), Data<uint>(1), 0));
		Out("AddRotateComplex(<uint>, <uint>, byte) 1", Sve2.AddRotateComplex(Data<uint>(3), Data<uint>(4), 1));
		Out("AddRotateComplex(<ulong>, <ulong>, byte) 0", Sve2.AddRotateComplex(Data<ulong>(0), Data<ulong>(1), 0));
		Out("AddRotateComplex(<ulong>, <ulong>, byte) 1", Sve2.AddRotateComplex(Data<ulong>(3), Data<ulong>(4), 1));
		Out("AddRotateComplex(<ushort>, <ushort>, byte) 0", Sve2.AddRotateComplex(Data<ushort>(0), Data<ushort>(1), 0));
		Out("AddRotateComplex(<ushort>, <ushort>, byte) 1", Sve2.AddRotateComplex(Data<ushort>(3), Data<ushort>(4), 1));
	}

	private static void TestAddRoundedHighNarrowingEven()
	{
		Out("AddRoundedHighNarrowingEven(<int>, <int>) 0", Sve2.AddRoundedHighNarrowingEven(Data<int>(0), Data<int>(1)));
		Out("AddRoundedHighNarrowingEven(<int>, <int>) 1", Sve2.AddRoundedHighNarrowingEven(Data<int>(3), Data<int>(4)));
		Out("AddRoundedHighNarrowingEven(<long>, <long>) 0", Sve2.AddRoundedHighNarrowingEven(Data<long>(0), Data<long>(1)));
		Out("AddRoundedHighNarrowingEven(<long>, <long>) 1", Sve2.AddRoundedHighNarrowingEven(Data<long>(3), Data<long>(4)));
		Out("AddRoundedHighNarrowingEven(<short>, <short>) 0", Sve2.AddRoundedHighNarrowingEven(Data<short>(0), Data<short>(1)));
		Out("AddRoundedHighNarrowingEven(<short>, <short>) 1", Sve2.AddRoundedHighNarrowingEven(Data<short>(3), Data<short>(4)));
		Out("AddRoundedHighNarrowingEven(<uint>, <uint>) 0", Sve2.AddRoundedHighNarrowingEven(Data<uint>(0), Data<uint>(1)));
		Out("AddRoundedHighNarrowingEven(<uint>, <uint>) 1", Sve2.AddRoundedHighNarrowingEven(Data<uint>(3), Data<uint>(4)));
		Out("AddRoundedHighNarrowingEven(<ulong>, <ulong>) 0", Sve2.AddRoundedHighNarrowingEven(Data<ulong>(0), Data<ulong>(1)));
		Out("AddRoundedHighNarrowingEven(<ulong>, <ulong>) 1", Sve2.AddRoundedHighNarrowingEven(Data<ulong>(3), Data<ulong>(4)));
		Out("AddRoundedHighNarrowingEven(<ushort>, <ushort>) 0", Sve2.AddRoundedHighNarrowingEven(Data<ushort>(0), Data<ushort>(1)));
		Out("AddRoundedHighNarrowingEven(<ushort>, <ushort>) 1", Sve2.AddRoundedHighNarrowingEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAddRoundedHighNarrowingOdd()
	{
		Out("AddRoundedHighNarrowingOdd(<byte>, <ushort>, <ushort>) 0", Sve2.AddRoundedHighNarrowingOdd(Data<byte>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("AddRoundedHighNarrowingOdd(<byte>, <ushort>, <ushort>) 1", Sve2.AddRoundedHighNarrowingOdd(Data<byte>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("AddRoundedHighNarrowingOdd(<int>, <long>, <long>) 0", Sve2.AddRoundedHighNarrowingOdd(Data<int>(0), Data<long>(1), Data<long>(2)));
		Out("AddRoundedHighNarrowingOdd(<int>, <long>, <long>) 1", Sve2.AddRoundedHighNarrowingOdd(Data<int>(3), Data<long>(4), Data<long>(5)));
		Out("AddRoundedHighNarrowingOdd(<sbyte>, <short>, <short>) 0", Sve2.AddRoundedHighNarrowingOdd(Data<sbyte>(0), Data<short>(1), Data<short>(2)));
		Out("AddRoundedHighNarrowingOdd(<sbyte>, <short>, <short>) 1", Sve2.AddRoundedHighNarrowingOdd(Data<sbyte>(3), Data<short>(4), Data<short>(5)));
		Out("AddRoundedHighNarrowingOdd(<short>, <int>, <int>) 0", Sve2.AddRoundedHighNarrowingOdd(Data<short>(0), Data<int>(1), Data<int>(2)));
		Out("AddRoundedHighNarrowingOdd(<short>, <int>, <int>) 1", Sve2.AddRoundedHighNarrowingOdd(Data<short>(3), Data<int>(4), Data<int>(5)));
		Out("AddRoundedHighNarrowingOdd(<uint>, <ulong>, <ulong>) 0", Sve2.AddRoundedHighNarrowingOdd(Data<uint>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("AddRoundedHighNarrowingOdd(<uint>, <ulong>, <ulong>) 1", Sve2.AddRoundedHighNarrowingOdd(Data<uint>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("AddRoundedHighNarrowingOdd(<ushort>, <uint>, <uint>) 0", Sve2.AddRoundedHighNarrowingOdd(Data<ushort>(0), Data<uint>(1), Data<uint>(2)));
		Out("AddRoundedHighNarrowingOdd(<ushort>, <uint>, <uint>) 1", Sve2.AddRoundedHighNarrowingOdd(Data<ushort>(3), Data<uint>(4), Data<uint>(5)));
	}

	private static void TestAddSaturate()
	{
		Out("AddSaturate(<byte>, <byte>) 0", Sve2.AddSaturate(Data<byte>(0), Data<byte>(1)));
		Out("AddSaturate(<byte>, <byte>) 1", Sve2.AddSaturate(Data<byte>(3), Data<byte>(4)));
		Out("AddSaturate(<byte>, <sbyte>) 0", Sve2.AddSaturate(Data<byte>(0), Data<sbyte>(1)));
		Out("AddSaturate(<byte>, <sbyte>) 1", Sve2.AddSaturate(Data<byte>(3), Data<sbyte>(4)));
		Out("AddSaturate(<int>, <int>) 0", Sve2.AddSaturate(Data<int>(0), Data<int>(1)));
		Out("AddSaturate(<int>, <int>) 1", Sve2.AddSaturate(Data<int>(3), Data<int>(4)));
		Out("AddSaturate(<int>, <uint>) 0", Sve2.AddSaturate(Data<int>(0), Data<uint>(1)));
		Out("AddSaturate(<int>, <uint>) 1", Sve2.AddSaturate(Data<int>(3), Data<uint>(4)));
		Out("AddSaturate(<long>, <long>) 0", Sve2.AddSaturate(Data<long>(0), Data<long>(1)));
		Out("AddSaturate(<long>, <long>) 1", Sve2.AddSaturate(Data<long>(3), Data<long>(4)));
		Out("AddSaturate(<long>, <ulong>) 0", Sve2.AddSaturate(Data<long>(0), Data<ulong>(1)));
		Out("AddSaturate(<long>, <ulong>) 1", Sve2.AddSaturate(Data<long>(3), Data<ulong>(4)));
		Out("AddSaturate(<sbyte>, <byte>) 0", Sve2.AddSaturate(Data<sbyte>(0), Data<byte>(1)));
		Out("AddSaturate(<sbyte>, <byte>) 1", Sve2.AddSaturate(Data<sbyte>(3), Data<byte>(4)));
		Out("AddSaturate(<sbyte>, <sbyte>) 0", Sve2.AddSaturate(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AddSaturate(<sbyte>, <sbyte>) 1", Sve2.AddSaturate(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AddSaturate(<short>, <short>) 0", Sve2.AddSaturate(Data<short>(0), Data<short>(1)));
		Out("AddSaturate(<short>, <short>) 1", Sve2.AddSaturate(Data<short>(3), Data<short>(4)));
		Out("AddSaturate(<short>, <ushort>) 0", Sve2.AddSaturate(Data<short>(0), Data<ushort>(1)));
		Out("AddSaturate(<short>, <ushort>) 1", Sve2.AddSaturate(Data<short>(3), Data<ushort>(4)));
		Out("AddSaturate(<uint>, <int>) 0", Sve2.AddSaturate(Data<uint>(0), Data<int>(1)));
		Out("AddSaturate(<uint>, <int>) 1", Sve2.AddSaturate(Data<uint>(3), Data<int>(4)));
		Out("AddSaturate(<uint>, <uint>) 0", Sve2.AddSaturate(Data<uint>(0), Data<uint>(1)));
		Out("AddSaturate(<uint>, <uint>) 1", Sve2.AddSaturate(Data<uint>(3), Data<uint>(4)));
		Out("AddSaturate(<ulong>, <long>) 0", Sve2.AddSaturate(Data<ulong>(0), Data<long>(1)));
		Out("AddSaturate(<ulong>, <long>) 1", Sve2.AddSaturate(Data<ulong>(3), Data<long>(4)));
		Out("AddSaturate(<ulong>, <ulong>) 0", Sve2.AddSaturate(Data<ulong>(0), Data<ulong>(1)));
		Out("AddSaturate(<ulong>, <ulong>) 1", Sve2.AddSaturate(Data<ulong>(3), Data<ulong>(4)));
		Out("AddSaturate(<ushort>, <short>) 0", Sve2.AddSaturate(Data<ushort>(0), Data<short>(1)));
		Out("AddSaturate(<ushort>, <short>) 1", Sve2.AddSaturate(Data<ushort>(3), Data<short>(4)));
		Out("AddSaturate(<ushort>, <ushort>) 0", Sve2.AddSaturate(Data<ushort>(0), Data<ushort>(1)));
		Out("AddSaturate(<ushort>, <ushort>) 1", Sve2.AddSaturate(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAddSaturateRotateComplex()
	{
		Out("AddSaturateRotateComplex(<int>, <int>, byte) 0", Sve2.AddSaturateRotateComplex(Data<int>(0), Data<int>(1), 0));
		Out("AddSaturateRotateComplex(<int>, <int>, byte) 1", Sve2.AddSaturateRotateComplex(Data<int>(3), Data<int>(4), 1));
		Out("AddSaturateRotateComplex(<long>, <long>, byte) 0", Sve2.AddSaturateRotateComplex(Data<long>(0), Data<long>(1), 0));
		Out("AddSaturateRotateComplex(<long>, <long>, byte) 1", Sve2.AddSaturateRotateComplex(Data<long>(3), Data<long>(4), 1));
		Out("AddSaturateRotateComplex(<sbyte>, <sbyte>, byte) 0", Sve2.AddSaturateRotateComplex(Data<sbyte>(0), Data<sbyte>(1), 0));
		Out("AddSaturateRotateComplex(<sbyte>, <sbyte>, byte) 1", Sve2.AddSaturateRotateComplex(Data<sbyte>(3), Data<sbyte>(4), 1));
		Out("AddSaturateRotateComplex(<short>, <short>, byte) 0", Sve2.AddSaturateRotateComplex(Data<short>(0), Data<short>(1), 0));
		Out("AddSaturateRotateComplex(<short>, <short>, byte) 1", Sve2.AddSaturateRotateComplex(Data<short>(3), Data<short>(4), 1));
	}

	private static void TestAddWideningEven()
	{
		Out("AddWideningEven(<byte>, <byte>) 0", Sve2.AddWideningEven(Data<byte>(0), Data<byte>(1)));
		Out("AddWideningEven(<byte>, <byte>) 1", Sve2.AddWideningEven(Data<byte>(3), Data<byte>(4)));
		Out("AddWideningEven(<int>, <int>) 0", Sve2.AddWideningEven(Data<int>(0), Data<int>(1)));
		Out("AddWideningEven(<int>, <int>) 1", Sve2.AddWideningEven(Data<int>(3), Data<int>(4)));
		Out("AddWideningEven(<int>, <short>) 0", Sve2.AddWideningEven(Data<int>(0), Data<short>(1)));
		Out("AddWideningEven(<int>, <short>) 1", Sve2.AddWideningEven(Data<int>(3), Data<short>(4)));
		Out("AddWideningEven(<long>, <int>) 0", Sve2.AddWideningEven(Data<long>(0), Data<int>(1)));
		Out("AddWideningEven(<long>, <int>) 1", Sve2.AddWideningEven(Data<long>(3), Data<int>(4)));
		Out("AddWideningEven(<sbyte>, <sbyte>) 0", Sve2.AddWideningEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AddWideningEven(<sbyte>, <sbyte>) 1", Sve2.AddWideningEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AddWideningEven(<short>, <sbyte>) 0", Sve2.AddWideningEven(Data<short>(0), Data<sbyte>(1)));
		Out("AddWideningEven(<short>, <sbyte>) 1", Sve2.AddWideningEven(Data<short>(3), Data<sbyte>(4)));
		Out("AddWideningEven(<short>, <short>) 0", Sve2.AddWideningEven(Data<short>(0), Data<short>(1)));
		Out("AddWideningEven(<short>, <short>) 1", Sve2.AddWideningEven(Data<short>(3), Data<short>(4)));
		Out("AddWideningEven(<uint>, <uint>) 0", Sve2.AddWideningEven(Data<uint>(0), Data<uint>(1)));
		Out("AddWideningEven(<uint>, <uint>) 1", Sve2.AddWideningEven(Data<uint>(3), Data<uint>(4)));
		Out("AddWideningEven(<uint>, <ushort>) 0", Sve2.AddWideningEven(Data<uint>(0), Data<ushort>(1)));
		Out("AddWideningEven(<uint>, <ushort>) 1", Sve2.AddWideningEven(Data<uint>(3), Data<ushort>(4)));
		Out("AddWideningEven(<ulong>, <uint>) 0", Sve2.AddWideningEven(Data<ulong>(0), Data<uint>(1)));
		Out("AddWideningEven(<ulong>, <uint>) 1", Sve2.AddWideningEven(Data<ulong>(3), Data<uint>(4)));
		Out("AddWideningEven(<ushort>, <byte>) 0", Sve2.AddWideningEven(Data<ushort>(0), Data<byte>(1)));
		Out("AddWideningEven(<ushort>, <byte>) 1", Sve2.AddWideningEven(Data<ushort>(3), Data<byte>(4)));
		Out("AddWideningEven(<ushort>, <ushort>) 0", Sve2.AddWideningEven(Data<ushort>(0), Data<ushort>(1)));
		Out("AddWideningEven(<ushort>, <ushort>) 1", Sve2.AddWideningEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestAddWideningEvenOdd()
	{
		Out("AddWideningEvenOdd(<int>, <int>) 0", Sve2.AddWideningEvenOdd(Data<int>(0), Data<int>(1)));
		Out("AddWideningEvenOdd(<int>, <int>) 1", Sve2.AddWideningEvenOdd(Data<int>(3), Data<int>(4)));
		Out("AddWideningEvenOdd(<sbyte>, <sbyte>) 0", Sve2.AddWideningEvenOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AddWideningEvenOdd(<sbyte>, <sbyte>) 1", Sve2.AddWideningEvenOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AddWideningEvenOdd(<short>, <short>) 0", Sve2.AddWideningEvenOdd(Data<short>(0), Data<short>(1)));
		Out("AddWideningEvenOdd(<short>, <short>) 1", Sve2.AddWideningEvenOdd(Data<short>(3), Data<short>(4)));
	}

	private static void TestAddWideningOdd()
	{
		Out("AddWideningOdd(<byte>, <byte>) 0", Sve2.AddWideningOdd(Data<byte>(0), Data<byte>(1)));
		Out("AddWideningOdd(<byte>, <byte>) 1", Sve2.AddWideningOdd(Data<byte>(3), Data<byte>(4)));
		Out("AddWideningOdd(<int>, <int>) 0", Sve2.AddWideningOdd(Data<int>(0), Data<int>(1)));
		Out("AddWideningOdd(<int>, <int>) 1", Sve2.AddWideningOdd(Data<int>(3), Data<int>(4)));
		Out("AddWideningOdd(<int>, <short>) 0", Sve2.AddWideningOdd(Data<int>(0), Data<short>(1)));
		Out("AddWideningOdd(<int>, <short>) 1", Sve2.AddWideningOdd(Data<int>(3), Data<short>(4)));
		Out("AddWideningOdd(<long>, <int>) 0", Sve2.AddWideningOdd(Data<long>(0), Data<int>(1)));
		Out("AddWideningOdd(<long>, <int>) 1", Sve2.AddWideningOdd(Data<long>(3), Data<int>(4)));
		Out("AddWideningOdd(<sbyte>, <sbyte>) 0", Sve2.AddWideningOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("AddWideningOdd(<sbyte>, <sbyte>) 1", Sve2.AddWideningOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("AddWideningOdd(<short>, <sbyte>) 0", Sve2.AddWideningOdd(Data<short>(0), Data<sbyte>(1)));
		Out("AddWideningOdd(<short>, <sbyte>) 1", Sve2.AddWideningOdd(Data<short>(3), Data<sbyte>(4)));
		Out("AddWideningOdd(<short>, <short>) 0", Sve2.AddWideningOdd(Data<short>(0), Data<short>(1)));
		Out("AddWideningOdd(<short>, <short>) 1", Sve2.AddWideningOdd(Data<short>(3), Data<short>(4)));
		Out("AddWideningOdd(<uint>, <uint>) 0", Sve2.AddWideningOdd(Data<uint>(0), Data<uint>(1)));
		Out("AddWideningOdd(<uint>, <uint>) 1", Sve2.AddWideningOdd(Data<uint>(3), Data<uint>(4)));
		Out("AddWideningOdd(<uint>, <ushort>) 0", Sve2.AddWideningOdd(Data<uint>(0), Data<ushort>(1)));
		Out("AddWideningOdd(<uint>, <ushort>) 1", Sve2.AddWideningOdd(Data<uint>(3), Data<ushort>(4)));
		Out("AddWideningOdd(<ulong>, <uint>) 0", Sve2.AddWideningOdd(Data<ulong>(0), Data<uint>(1)));
		Out("AddWideningOdd(<ulong>, <uint>) 1", Sve2.AddWideningOdd(Data<ulong>(3), Data<uint>(4)));
		Out("AddWideningOdd(<ushort>, <byte>) 0", Sve2.AddWideningOdd(Data<ushort>(0), Data<byte>(1)));
		Out("AddWideningOdd(<ushort>, <byte>) 1", Sve2.AddWideningOdd(Data<ushort>(3), Data<byte>(4)));
		Out("AddWideningOdd(<ushort>, <ushort>) 0", Sve2.AddWideningOdd(Data<ushort>(0), Data<ushort>(1)));
		Out("AddWideningOdd(<ushort>, <ushort>) 1", Sve2.AddWideningOdd(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestBitwiseClearXor()
	{
		Out("BitwiseClearXor(<byte>, <byte>, <byte>) 0", Sve2.BitwiseClearXor(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("BitwiseClearXor(<byte>, <byte>, <byte>) 1", Sve2.BitwiseClearXor(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("BitwiseClearXor(<int>, <int>, <int>) 0", Sve2.BitwiseClearXor(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("BitwiseClearXor(<int>, <int>, <int>) 1", Sve2.BitwiseClearXor(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("BitwiseClearXor(<long>, <long>, <long>) 0", Sve2.BitwiseClearXor(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("BitwiseClearXor(<long>, <long>, <long>) 1", Sve2.BitwiseClearXor(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("BitwiseClearXor(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.BitwiseClearXor(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("BitwiseClearXor(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.BitwiseClearXor(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("BitwiseClearXor(<short>, <short>, <short>) 0", Sve2.BitwiseClearXor(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("BitwiseClearXor(<short>, <short>, <short>) 1", Sve2.BitwiseClearXor(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("BitwiseClearXor(<uint>, <uint>, <uint>) 0", Sve2.BitwiseClearXor(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("BitwiseClearXor(<uint>, <uint>, <uint>) 1", Sve2.BitwiseClearXor(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("BitwiseClearXor(<ulong>, <ulong>, <ulong>) 0", Sve2.BitwiseClearXor(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("BitwiseClearXor(<ulong>, <ulong>, <ulong>) 1", Sve2.BitwiseClearXor(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("BitwiseClearXor(<ushort>, <ushort>, <ushort>) 0", Sve2.BitwiseClearXor(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("BitwiseClearXor(<ushort>, <ushort>, <ushort>) 1", Sve2.BitwiseClearXor(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestBitwiseSelect()
	{
		Out("BitwiseSelect(<byte>, <byte>, <byte>) 0", Sve2.BitwiseSelect(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("BitwiseSelect(<byte>, <byte>, <byte>) 1", Sve2.BitwiseSelect(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("BitwiseSelect(<int>, <int>, <int>) 0", Sve2.BitwiseSelect(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("BitwiseSelect(<int>, <int>, <int>) 1", Sve2.BitwiseSelect(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("BitwiseSelect(<long>, <long>, <long>) 0", Sve2.BitwiseSelect(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("BitwiseSelect(<long>, <long>, <long>) 1", Sve2.BitwiseSelect(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("BitwiseSelect(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.BitwiseSelect(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("BitwiseSelect(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.BitwiseSelect(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("BitwiseSelect(<short>, <short>, <short>) 0", Sve2.BitwiseSelect(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("BitwiseSelect(<short>, <short>, <short>) 1", Sve2.BitwiseSelect(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("BitwiseSelect(<uint>, <uint>, <uint>) 0", Sve2.BitwiseSelect(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("BitwiseSelect(<uint>, <uint>, <uint>) 1", Sve2.BitwiseSelect(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("BitwiseSelect(<ulong>, <ulong>, <ulong>) 0", Sve2.BitwiseSelect(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("BitwiseSelect(<ulong>, <ulong>, <ulong>) 1", Sve2.BitwiseSelect(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("BitwiseSelect(<ushort>, <ushort>, <ushort>) 0", Sve2.BitwiseSelect(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("BitwiseSelect(<ushort>, <ushort>, <ushort>) 1", Sve2.BitwiseSelect(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestBitwiseSelectLeftInverted()
	{
		Out("BitwiseSelectLeftInverted(<byte>, <byte>, <byte>) 0", Sve2.BitwiseSelectLeftInverted(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("BitwiseSelectLeftInverted(<byte>, <byte>, <byte>) 1", Sve2.BitwiseSelectLeftInverted(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("BitwiseSelectLeftInverted(<int>, <int>, <int>) 0", Sve2.BitwiseSelectLeftInverted(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("BitwiseSelectLeftInverted(<int>, <int>, <int>) 1", Sve2.BitwiseSelectLeftInverted(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("BitwiseSelectLeftInverted(<long>, <long>, <long>) 0", Sve2.BitwiseSelectLeftInverted(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("BitwiseSelectLeftInverted(<long>, <long>, <long>) 1", Sve2.BitwiseSelectLeftInverted(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("BitwiseSelectLeftInverted(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.BitwiseSelectLeftInverted(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("BitwiseSelectLeftInverted(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.BitwiseSelectLeftInverted(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("BitwiseSelectLeftInverted(<short>, <short>, <short>) 0", Sve2.BitwiseSelectLeftInverted(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("BitwiseSelectLeftInverted(<short>, <short>, <short>) 1", Sve2.BitwiseSelectLeftInverted(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("BitwiseSelectLeftInverted(<uint>, <uint>, <uint>) 0", Sve2.BitwiseSelectLeftInverted(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("BitwiseSelectLeftInverted(<uint>, <uint>, <uint>) 1", Sve2.BitwiseSelectLeftInverted(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("BitwiseSelectLeftInverted(<ulong>, <ulong>, <ulong>) 0", Sve2.BitwiseSelectLeftInverted(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("BitwiseSelectLeftInverted(<ulong>, <ulong>, <ulong>) 1", Sve2.BitwiseSelectLeftInverted(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("BitwiseSelectLeftInverted(<ushort>, <ushort>, <ushort>) 0", Sve2.BitwiseSelectLeftInverted(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("BitwiseSelectLeftInverted(<ushort>, <ushort>, <ushort>) 1", Sve2.BitwiseSelectLeftInverted(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestBitwiseSelectRightInverted()
	{
		Out("BitwiseSelectRightInverted(<byte>, <byte>, <byte>) 0", Sve2.BitwiseSelectRightInverted(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("BitwiseSelectRightInverted(<byte>, <byte>, <byte>) 1", Sve2.BitwiseSelectRightInverted(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("BitwiseSelectRightInverted(<int>, <int>, <int>) 0", Sve2.BitwiseSelectRightInverted(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("BitwiseSelectRightInverted(<int>, <int>, <int>) 1", Sve2.BitwiseSelectRightInverted(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("BitwiseSelectRightInverted(<long>, <long>, <long>) 0", Sve2.BitwiseSelectRightInverted(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("BitwiseSelectRightInverted(<long>, <long>, <long>) 1", Sve2.BitwiseSelectRightInverted(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("BitwiseSelectRightInverted(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.BitwiseSelectRightInverted(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("BitwiseSelectRightInverted(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.BitwiseSelectRightInverted(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("BitwiseSelectRightInverted(<short>, <short>, <short>) 0", Sve2.BitwiseSelectRightInverted(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("BitwiseSelectRightInverted(<short>, <short>, <short>) 1", Sve2.BitwiseSelectRightInverted(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("BitwiseSelectRightInverted(<uint>, <uint>, <uint>) 0", Sve2.BitwiseSelectRightInverted(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("BitwiseSelectRightInverted(<uint>, <uint>, <uint>) 1", Sve2.BitwiseSelectRightInverted(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("BitwiseSelectRightInverted(<ulong>, <ulong>, <ulong>) 0", Sve2.BitwiseSelectRightInverted(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("BitwiseSelectRightInverted(<ulong>, <ulong>, <ulong>) 1", Sve2.BitwiseSelectRightInverted(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("BitwiseSelectRightInverted(<ushort>, <ushort>, <ushort>) 0", Sve2.BitwiseSelectRightInverted(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("BitwiseSelectRightInverted(<ushort>, <ushort>, <ushort>) 1", Sve2.BitwiseSelectRightInverted(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestConvertToDoubleOdd()
	{
		Out("ConvertToDoubleOdd(<float>) 0", Sve2.ConvertToDoubleOdd(Data<float>(0)));
		Out("ConvertToDoubleOdd(<float>) 1", Sve2.ConvertToDoubleOdd(Data<float>(3)));
	}

	private static void TestConvertToSingleEvenRoundToOdd()
	{
		Out("ConvertToSingleEvenRoundToOdd(<double>) 0", Sve2.ConvertToSingleEvenRoundToOdd(Data<double>(0)));
		Out("ConvertToSingleEvenRoundToOdd(<double>) 1", Sve2.ConvertToSingleEvenRoundToOdd(Data<double>(3)));
	}

	private static void TestConvertToSingleOdd()
	{
		Out("ConvertToSingleOdd(<float>, <double>) 0", Sve2.ConvertToSingleOdd(Data<float>(0), Data<double>(1)));
		Out("ConvertToSingleOdd(<float>, <double>) 1", Sve2.ConvertToSingleOdd(Data<float>(3), Data<double>(4)));
	}

	private static void TestConvertToSingleOddRoundToOdd()
	{
		Out("ConvertToSingleOddRoundToOdd(<float>, <double>) 0", Sve2.ConvertToSingleOddRoundToOdd(Data<float>(0), Data<double>(1)));
		Out("ConvertToSingleOddRoundToOdd(<float>, <double>) 1", Sve2.ConvertToSingleOddRoundToOdd(Data<float>(3), Data<double>(4)));
	}

	private static void TestCountMatchingElements()
	{
		Out("CountMatchingElements(<int>, <int>, <int>) 0", Sve2.CountMatchingElements(Mask<int>(0), Data<int>(1), Data<int>(1)));
		Out("CountMatchingElements(<int>, <int>, <int>) 1", Sve2.CountMatchingElements(Mask<int>(1), Data<int>(1), Data<int>(2)));
		Out("CountMatchingElements(<int>, <int>, <int>) 2", Sve2.CountMatchingElements(Mask<int>(2), Sve.ConditionalSelect(Mask<int>(2), Data<int>(1), Data<int>(2)), Data<int>(1)));
		Out("CountMatchingElements(<long>, <long>, <long>) 0", Sve2.CountMatchingElements(Mask<long>(0), Data<long>(1), Data<long>(1)));
		Out("CountMatchingElements(<long>, <long>, <long>) 1", Sve2.CountMatchingElements(Mask<long>(1), Data<long>(1), Data<long>(2)));
		Out("CountMatchingElements(<long>, <long>, <long>) 2", Sve2.CountMatchingElements(Mask<long>(2), Sve.ConditionalSelect(Mask<long>(2), Data<long>(1), Data<long>(2)), Data<long>(1)));
		Out("CountMatchingElements(<uint>, <uint>, <uint>) 0", Sve2.CountMatchingElements(Mask<uint>(0), Data<uint>(1), Data<uint>(1)));
		Out("CountMatchingElements(<uint>, <uint>, <uint>) 1", Sve2.CountMatchingElements(Mask<uint>(1), Data<uint>(1), Data<uint>(2)));
		Out("CountMatchingElements(<uint>, <uint>, <uint>) 2", Sve2.CountMatchingElements(Mask<uint>(2), Sve.ConditionalSelect(Mask<uint>(2), Data<uint>(1), Data<uint>(2)), Data<uint>(1)));
		Out("CountMatchingElements(<ulong>, <ulong>, <ulong>) 0", Sve2.CountMatchingElements(Mask<ulong>(0), Data<ulong>(1), Data<ulong>(1)));
		Out("CountMatchingElements(<ulong>, <ulong>, <ulong>) 1", Sve2.CountMatchingElements(Mask<ulong>(1), Data<ulong>(1), Data<ulong>(2)));
		Out("CountMatchingElements(<ulong>, <ulong>, <ulong>) 2", Sve2.CountMatchingElements(Mask<ulong>(2), Sve.ConditionalSelect(Mask<ulong>(2), Data<ulong>(1), Data<ulong>(2)), Data<ulong>(1)));
	}

	private static void TestCountMatchingElementsIn128BitSegments()
	{
		Out("CountMatchingElementsIn128BitSegments(<byte>, <byte>) 0", Sve2.CountMatchingElementsIn128BitSegments(Data<byte>(1), Data<byte>(1)));
		Out("CountMatchingElementsIn128BitSegments(<byte>, <byte>) 1", Sve2.CountMatchingElementsIn128BitSegments(Data<byte>(1), Data<byte>(2)));
		Out("CountMatchingElementsIn128BitSegments(<byte>, <byte>) 2", Sve2.CountMatchingElementsIn128BitSegments(Sve.ConditionalSelect(Mask<byte>(2), Data<byte>(1), Data<byte>(2)), Data<byte>(1)));
		Out("CountMatchingElementsIn128BitSegments(<sbyte>, <sbyte>) 0", Sve2.CountMatchingElementsIn128BitSegments(Data<sbyte>(1), Data<sbyte>(1)));
		Out("CountMatchingElementsIn128BitSegments(<sbyte>, <sbyte>) 1", Sve2.CountMatchingElementsIn128BitSegments(Data<sbyte>(1), Data<sbyte>(2)));
		Out("CountMatchingElementsIn128BitSegments(<sbyte>, <sbyte>) 2", Sve2.CountMatchingElementsIn128BitSegments(Sve.ConditionalSelect(Mask<sbyte>(2), Data<sbyte>(1), Data<sbyte>(2)), Data<sbyte>(1)));
	}

	private static void TestCreateWhileGreaterThanMaskByte()
	{
		Out("CreateWhileGreaterThanMaskByte(int, int) 0", Sve2.CreateWhileGreaterThanMaskByte((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskByte(int, int) 1", Sve2.CreateWhileGreaterThanMaskByte((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskByte(int, int) 2", Sve2.CreateWhileGreaterThanMaskByte((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskByte(int, int) 3", Sve2.CreateWhileGreaterThanMaskByte(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskByte(long, long) 0", Sve2.CreateWhileGreaterThanMaskByte((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskByte(long, long) 1", Sve2.CreateWhileGreaterThanMaskByte((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskByte(long, long) 2", Sve2.CreateWhileGreaterThanMaskByte((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskByte(long, long) 3", Sve2.CreateWhileGreaterThanMaskByte(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskByte(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskByte((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskByte(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskByte((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskByte(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskByte((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskByte(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskByte(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskByte(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskByte((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskByte(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskByte((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskByte(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskByte((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskByte(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskByte(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskDouble()
	{
		Out("CreateWhileGreaterThanMaskDouble(int, int) 0", Sve2.CreateWhileGreaterThanMaskDouble((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskDouble(int, int) 1", Sve2.CreateWhileGreaterThanMaskDouble((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskDouble(int, int) 2", Sve2.CreateWhileGreaterThanMaskDouble((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskDouble(int, int) 3", Sve2.CreateWhileGreaterThanMaskDouble(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskDouble(long, long) 0", Sve2.CreateWhileGreaterThanMaskDouble((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskDouble(long, long) 1", Sve2.CreateWhileGreaterThanMaskDouble((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskDouble(long, long) 2", Sve2.CreateWhileGreaterThanMaskDouble((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskDouble(long, long) 3", Sve2.CreateWhileGreaterThanMaskDouble(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskDouble(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskDouble((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskDouble(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskDouble((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskDouble(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskDouble((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskDouble(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskDouble(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskDouble(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskDouble((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskDouble(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskDouble((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskDouble(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskDouble((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskDouble(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskDouble(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskInt16()
	{
		Out("CreateWhileGreaterThanMaskInt16(int, int) 0", Sve2.CreateWhileGreaterThanMaskInt16((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt16(int, int) 1", Sve2.CreateWhileGreaterThanMaskInt16((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt16(int, int) 2", Sve2.CreateWhileGreaterThanMaskInt16((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt16(int, int) 3", Sve2.CreateWhileGreaterThanMaskInt16(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt16(long, long) 0", Sve2.CreateWhileGreaterThanMaskInt16((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt16(long, long) 1", Sve2.CreateWhileGreaterThanMaskInt16((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt16(long, long) 2", Sve2.CreateWhileGreaterThanMaskInt16((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt16(long, long) 3", Sve2.CreateWhileGreaterThanMaskInt16(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt16(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskInt16((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt16(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskInt16((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt16(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskInt16((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt16(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskInt16(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt16(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskInt16((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt16(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskInt16((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt16(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskInt16((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt16(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskInt16(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskInt32()
	{
		Out("CreateWhileGreaterThanMaskInt32(int, int) 0", Sve2.CreateWhileGreaterThanMaskInt32((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt32(int, int) 1", Sve2.CreateWhileGreaterThanMaskInt32((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt32(int, int) 2", Sve2.CreateWhileGreaterThanMaskInt32((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt32(int, int) 3", Sve2.CreateWhileGreaterThanMaskInt32(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt32(long, long) 0", Sve2.CreateWhileGreaterThanMaskInt32((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt32(long, long) 1", Sve2.CreateWhileGreaterThanMaskInt32((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt32(long, long) 2", Sve2.CreateWhileGreaterThanMaskInt32((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt32(long, long) 3", Sve2.CreateWhileGreaterThanMaskInt32(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt32(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskInt32((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt32(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskInt32((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt32(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskInt32((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt32(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskInt32(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt32(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskInt32((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt32(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskInt32((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt32(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskInt32((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt32(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskInt32(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskInt64()
	{
		Out("CreateWhileGreaterThanMaskInt64(int, int) 0", Sve2.CreateWhileGreaterThanMaskInt64((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt64(int, int) 1", Sve2.CreateWhileGreaterThanMaskInt64((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt64(int, int) 2", Sve2.CreateWhileGreaterThanMaskInt64((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt64(int, int) 3", Sve2.CreateWhileGreaterThanMaskInt64(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt64(long, long) 0", Sve2.CreateWhileGreaterThanMaskInt64((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt64(long, long) 1", Sve2.CreateWhileGreaterThanMaskInt64((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt64(long, long) 2", Sve2.CreateWhileGreaterThanMaskInt64((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt64(long, long) 3", Sve2.CreateWhileGreaterThanMaskInt64(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt64(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskInt64((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt64(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskInt64((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt64(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskInt64((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt64(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskInt64(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskInt64(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskInt64((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskInt64(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskInt64((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskInt64(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskInt64((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskInt64(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskInt64(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskSByte()
	{
		Out("CreateWhileGreaterThanMaskSByte(int, int) 0", Sve2.CreateWhileGreaterThanMaskSByte((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSByte(int, int) 1", Sve2.CreateWhileGreaterThanMaskSByte((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSByte(int, int) 2", Sve2.CreateWhileGreaterThanMaskSByte((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSByte(int, int) 3", Sve2.CreateWhileGreaterThanMaskSByte(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskSByte(long, long) 0", Sve2.CreateWhileGreaterThanMaskSByte((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSByte(long, long) 1", Sve2.CreateWhileGreaterThanMaskSByte((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSByte(long, long) 2", Sve2.CreateWhileGreaterThanMaskSByte((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSByte(long, long) 3", Sve2.CreateWhileGreaterThanMaskSByte(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskSByte(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskSByte((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSByte(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskSByte((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSByte(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskSByte((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSByte(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskSByte(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskSByte(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskSByte((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSByte(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskSByte((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSByte(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskSByte((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSByte(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskSByte(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskSingle()
	{
		Out("CreateWhileGreaterThanMaskSingle(int, int) 0", Sve2.CreateWhileGreaterThanMaskSingle((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSingle(int, int) 1", Sve2.CreateWhileGreaterThanMaskSingle((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSingle(int, int) 2", Sve2.CreateWhileGreaterThanMaskSingle((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSingle(int, int) 3", Sve2.CreateWhileGreaterThanMaskSingle(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskSingle(long, long) 0", Sve2.CreateWhileGreaterThanMaskSingle((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSingle(long, long) 1", Sve2.CreateWhileGreaterThanMaskSingle((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSingle(long, long) 2", Sve2.CreateWhileGreaterThanMaskSingle((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSingle(long, long) 3", Sve2.CreateWhileGreaterThanMaskSingle(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskSingle(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskSingle((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSingle(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskSingle((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSingle(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskSingle((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSingle(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskSingle(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskSingle(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskSingle((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskSingle(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskSingle((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskSingle(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskSingle((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskSingle(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskSingle(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskUInt16()
	{
		Out("CreateWhileGreaterThanMaskUInt16(int, int) 0", Sve2.CreateWhileGreaterThanMaskUInt16((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(int, int) 1", Sve2.CreateWhileGreaterThanMaskUInt16((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(int, int) 2", Sve2.CreateWhileGreaterThanMaskUInt16((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(int, int) 3", Sve2.CreateWhileGreaterThanMaskUInt16(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt16(long, long) 0", Sve2.CreateWhileGreaterThanMaskUInt16((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(long, long) 1", Sve2.CreateWhileGreaterThanMaskUInt16((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(long, long) 2", Sve2.CreateWhileGreaterThanMaskUInt16((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(long, long) 3", Sve2.CreateWhileGreaterThanMaskUInt16(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt16(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskUInt16((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskUInt16((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskUInt16((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskUInt16(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt16(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskUInt16((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskUInt16((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskUInt16((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt16(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskUInt16(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskUInt32()
	{
		Out("CreateWhileGreaterThanMaskUInt32(int, int) 0", Sve2.CreateWhileGreaterThanMaskUInt32((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(int, int) 1", Sve2.CreateWhileGreaterThanMaskUInt32((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(int, int) 2", Sve2.CreateWhileGreaterThanMaskUInt32((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(int, int) 3", Sve2.CreateWhileGreaterThanMaskUInt32(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt32(long, long) 0", Sve2.CreateWhileGreaterThanMaskUInt32((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(long, long) 1", Sve2.CreateWhileGreaterThanMaskUInt32((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(long, long) 2", Sve2.CreateWhileGreaterThanMaskUInt32((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(long, long) 3", Sve2.CreateWhileGreaterThanMaskUInt32(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt32(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskUInt32((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskUInt32((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskUInt32((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskUInt32(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt32(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskUInt32((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskUInt32((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskUInt32((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt32(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskUInt32(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanMaskUInt64()
	{
		Out("CreateWhileGreaterThanMaskUInt64(int, int) 0", Sve2.CreateWhileGreaterThanMaskUInt64((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(int, int) 1", Sve2.CreateWhileGreaterThanMaskUInt64((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(int, int) 2", Sve2.CreateWhileGreaterThanMaskUInt64((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(int, int) 3", Sve2.CreateWhileGreaterThanMaskUInt64(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt64(long, long) 0", Sve2.CreateWhileGreaterThanMaskUInt64((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(long, long) 1", Sve2.CreateWhileGreaterThanMaskUInt64((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(long, long) 2", Sve2.CreateWhileGreaterThanMaskUInt64((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(long, long) 3", Sve2.CreateWhileGreaterThanMaskUInt64(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt64(uint, uint) 0", Sve2.CreateWhileGreaterThanMaskUInt64((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(uint, uint) 1", Sve2.CreateWhileGreaterThanMaskUInt64((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(uint, uint) 2", Sve2.CreateWhileGreaterThanMaskUInt64((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(uint, uint) 3", Sve2.CreateWhileGreaterThanMaskUInt64(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanMaskUInt64(ulong, ulong) 0", Sve2.CreateWhileGreaterThanMaskUInt64((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(ulong, ulong) 1", Sve2.CreateWhileGreaterThanMaskUInt64((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(ulong, ulong) 2", Sve2.CreateWhileGreaterThanMaskUInt64((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanMaskUInt64(ulong, ulong) 3", Sve2.CreateWhileGreaterThanMaskUInt64(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskByte()
	{
		Out("CreateWhileGreaterThanOrEqualMaskByte(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskByte((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskByte((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskByte((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskByte(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskByte(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskByte((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskByte((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskByte((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskByte(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskByte(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskByte((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskByte((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskByte((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskByte(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskByte(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskByte((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskByte((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskByte((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskByte(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskByte(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskDouble()
	{
		Out("CreateWhileGreaterThanOrEqualMaskDouble(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskDouble(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskDouble(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskDouble(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskDouble((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskDouble(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskDouble(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskInt16()
	{
		Out("CreateWhileGreaterThanOrEqualMaskInt16(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt16(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt16(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt16(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt16((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt16(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt16(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskInt32()
	{
		Out("CreateWhileGreaterThanOrEqualMaskInt32(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt32(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt32(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt32(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt32((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt32(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt32(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskInt64()
	{
		Out("CreateWhileGreaterThanOrEqualMaskInt64(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt64(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt64(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt64(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskInt64((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskInt64(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskInt64(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskSByte()
	{
		Out("CreateWhileGreaterThanOrEqualMaskSByte(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSByte(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSByte(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSByte(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSByte((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSByte(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSByte(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskSingle()
	{
		Out("CreateWhileGreaterThanOrEqualMaskSingle(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSingle(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSingle(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSingle(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskSingle((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskSingle(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskSingle(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskUInt16()
	{
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt16(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt16(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskUInt32()
	{
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt32(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt32(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileGreaterThanOrEqualMaskUInt64()
	{
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(int, int) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((int)Pair(0, 0), (int)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(int, int) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((int)Pair(1, 0), (int)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(int, int) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((int)Pair(2, 0), (int)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(int, int) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64(unchecked((int)((long)int.MinValue + Pair(3, 0))), unchecked((int)((long)int.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(long, long) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((long)Pair(0, 0), (long)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(long, long) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((long)Pair(1, 0), (long)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(long, long) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((long)Pair(2, 0), (long)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(long, long) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64(unchecked((long)((long)long.MinValue + Pair(3, 0))), unchecked((long)((long)long.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(uint, uint) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((uint)Pair(0, 0), (uint)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(uint, uint) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((uint)Pair(1, 0), (uint)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(uint, uint) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((uint)Pair(2, 0), (uint)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(uint, uint) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64(unchecked((uint)((long)uint.MinValue + Pair(3, 0))), unchecked((uint)((long)uint.MinValue + Pair(3, 1)))));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(ulong, ulong) 0", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((ulong)Pair(0, 0), (ulong)Pair(0, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(ulong, ulong) 1", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((ulong)Pair(1, 0), (ulong)Pair(1, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(ulong, ulong) 2", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64((ulong)Pair(2, 0), (ulong)Pair(2, 1)));
		Out("CreateWhileGreaterThanOrEqualMaskUInt64(ulong, ulong) 3", Sve2.CreateWhileGreaterThanOrEqualMaskUInt64(unchecked((ulong)((long)ulong.MinValue + Pair(3, 0))), unchecked((ulong)((long)ulong.MinValue + Pair(3, 1)))));
	}

	private static void TestCreateWhileReadAfterWriteMaskByte()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskByte(byte*, byte*) 0", Sve2.CreateWhileReadAfterWriteMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskByte(byte*, byte*) 1", Sve2.CreateWhileReadAfterWriteMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskByte(byte*, byte*) 2", Sve2.CreateWhileReadAfterWriteMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskByte(byte*, byte*) 3", Sve2.CreateWhileReadAfterWriteMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskDouble()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskDouble(double*, double*) 0", Sve2.CreateWhileReadAfterWriteMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskDouble(double*, double*) 1", Sve2.CreateWhileReadAfterWriteMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskDouble(double*, double*) 2", Sve2.CreateWhileReadAfterWriteMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskDouble(double*, double*) 3", Sve2.CreateWhileReadAfterWriteMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt16(short*, short*) 0", Sve2.CreateWhileReadAfterWriteMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt16(short*, short*) 1", Sve2.CreateWhileReadAfterWriteMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt16(short*, short*) 2", Sve2.CreateWhileReadAfterWriteMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt16(short*, short*) 3", Sve2.CreateWhileReadAfterWriteMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt32(int*, int*) 0", Sve2.CreateWhileReadAfterWriteMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt32(int*, int*) 1", Sve2.CreateWhileReadAfterWriteMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt32(int*, int*) 2", Sve2.CreateWhileReadAfterWriteMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt32(int*, int*) 3", Sve2.CreateWhileReadAfterWriteMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt64(long*, long*) 0", Sve2.CreateWhileReadAfterWriteMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt64(long*, long*) 1", Sve2.CreateWhileReadAfterWriteMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt64(long*, long*) 2", Sve2.CreateWhileReadAfterWriteMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskInt64(long*, long*) 3", Sve2.CreateWhileReadAfterWriteMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskSByte()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSByte(sbyte*, sbyte*) 0", Sve2.CreateWhileReadAfterWriteMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSByte(sbyte*, sbyte*) 1", Sve2.CreateWhileReadAfterWriteMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSByte(sbyte*, sbyte*) 2", Sve2.CreateWhileReadAfterWriteMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSByte(sbyte*, sbyte*) 3", Sve2.CreateWhileReadAfterWriteMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskSingle()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSingle(float*, float*) 0", Sve2.CreateWhileReadAfterWriteMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSingle(float*, float*) 1", Sve2.CreateWhileReadAfterWriteMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSingle(float*, float*) 2", Sve2.CreateWhileReadAfterWriteMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskSingle(float*, float*) 3", Sve2.CreateWhileReadAfterWriteMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskUInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt16(ushort*, ushort*) 0", Sve2.CreateWhileReadAfterWriteMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt16(ushort*, ushort*) 1", Sve2.CreateWhileReadAfterWriteMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt16(ushort*, ushort*) 2", Sve2.CreateWhileReadAfterWriteMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt16(ushort*, ushort*) 3", Sve2.CreateWhileReadAfterWriteMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt32(uint*, uint*) 0", Sve2.CreateWhileReadAfterWriteMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt32(uint*, uint*) 1", Sve2.CreateWhileReadAfterWriteMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt32(uint*, uint*) 2", Sve2.CreateWhileReadAfterWriteMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt32(uint*, uint*) 3", Sve2.CreateWhileReadAfterWriteMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileReadAfterWriteMaskUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt64(ulong*, ulong*) 0", Sve2.CreateWhileReadAfterWriteMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt64(ulong*, ulong*) 1", Sve2.CreateWhileReadAfterWriteMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt64(ulong*, ulong*) 2", Sve2.CreateWhileReadAfterWriteMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileReadAfterWriteMaskUInt64(ulong*, ulong*) 3", Sve2.CreateWhileReadAfterWriteMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskByte()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskByte(byte*, byte*) 0", Sve2.CreateWhileWriteAfterReadMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskByte(byte*, byte*) 1", Sve2.CreateWhileWriteAfterReadMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskByte(byte*, byte*) 2", Sve2.CreateWhileWriteAfterReadMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskByte(byte*, byte*) 3", Sve2.CreateWhileWriteAfterReadMaskByte((byte*)(buffer + 64), (byte*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskDouble()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskDouble(double*, double*) 0", Sve2.CreateWhileWriteAfterReadMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskDouble(double*, double*) 1", Sve2.CreateWhileWriteAfterReadMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskDouble(double*, double*) 2", Sve2.CreateWhileWriteAfterReadMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskDouble(double*, double*) 3", Sve2.CreateWhileWriteAfterReadMaskDouble((double*)(buffer + 64), (double*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt16(short*, short*) 0", Sve2.CreateWhileWriteAfterReadMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt16(short*, short*) 1", Sve2.CreateWhileWriteAfterReadMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt16(short*, short*) 2", Sve2.CreateWhileWriteAfterReadMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt16(short*, short*) 3", Sve2.CreateWhileWriteAfterReadMaskInt16((short*)(buffer + 64), (short*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt32(int*, int*) 0", Sve2.CreateWhileWriteAfterReadMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt32(int*, int*) 1", Sve2.CreateWhileWriteAfterReadMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt32(int*, int*) 2", Sve2.CreateWhileWriteAfterReadMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt32(int*, int*) 3", Sve2.CreateWhileWriteAfterReadMaskInt32((int*)(buffer + 64), (int*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt64(long*, long*) 0", Sve2.CreateWhileWriteAfterReadMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt64(long*, long*) 1", Sve2.CreateWhileWriteAfterReadMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt64(long*, long*) 2", Sve2.CreateWhileWriteAfterReadMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskInt64(long*, long*) 3", Sve2.CreateWhileWriteAfterReadMaskInt64((long*)(buffer + 64), (long*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskSByte()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSByte(sbyte*, sbyte*) 0", Sve2.CreateWhileWriteAfterReadMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSByte(sbyte*, sbyte*) 1", Sve2.CreateWhileWriteAfterReadMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSByte(sbyte*, sbyte*) 2", Sve2.CreateWhileWriteAfterReadMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSByte(sbyte*, sbyte*) 3", Sve2.CreateWhileWriteAfterReadMaskSByte((sbyte*)(buffer + 64), (sbyte*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskSingle()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSingle(float*, float*) 0", Sve2.CreateWhileWriteAfterReadMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSingle(float*, float*) 1", Sve2.CreateWhileWriteAfterReadMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSingle(float*, float*) 2", Sve2.CreateWhileWriteAfterReadMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskSingle(float*, float*) 3", Sve2.CreateWhileWriteAfterReadMaskSingle((float*)(buffer + 64), (float*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskUInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt16(ushort*, ushort*) 0", Sve2.CreateWhileWriteAfterReadMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt16(ushort*, ushort*) 1", Sve2.CreateWhileWriteAfterReadMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt16(ushort*, ushort*) 2", Sve2.CreateWhileWriteAfterReadMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt16(ushort*, ushort*) 3", Sve2.CreateWhileWriteAfterReadMaskUInt16((ushort*)(buffer + 64), (ushort*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt32(uint*, uint*) 0", Sve2.CreateWhileWriteAfterReadMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt32(uint*, uint*) 1", Sve2.CreateWhileWriteAfterReadMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt32(uint*, uint*) 2", Sve2.CreateWhileWriteAfterReadMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt32(uint*, uint*) 3", Sve2.CreateWhileWriteAfterReadMaskUInt32((uint*)(buffer + 64), (uint*)(buffer + 64) + 20));
	}

	private static void TestCreateWhileWriteAfterReadMaskUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt64(ulong*, ulong*) 0", Sve2.CreateWhileWriteAfterReadMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) + 1));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt64(ulong*, ulong*) 1", Sve2.CreateWhileWriteAfterReadMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) - 2));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt64(ulong*, ulong*) 2", Sve2.CreateWhileWriteAfterReadMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) + 0));
		Fill(buffer);
		Out("CreateWhileWriteAfterReadMaskUInt64(ulong*, ulong*) 3", Sve2.CreateWhileWriteAfterReadMaskUInt64((ulong*)(buffer + 64), (ulong*)(buffer + 64) + 20));
	}

	private static void TestDotProductRotateComplex()
	{
		Out("DotProductRotateComplex(<int>, <sbyte>, <sbyte>, byte) 0", Sve2.DotProductRotateComplex(Data<int>(0), Data<sbyte>(1), Data<sbyte>(2), 0));
		Out("DotProductRotateComplex(<int>, <sbyte>, <sbyte>, byte) 1", Sve2.DotProductRotateComplex(Data<int>(3), Data<sbyte>(4), Data<sbyte>(5), 3));
		Out("DotProductRotateComplex(<long>, <short>, <short>, byte) 0", Sve2.DotProductRotateComplex(Data<long>(0), Data<short>(1), Data<short>(2), 0));
		Out("DotProductRotateComplex(<long>, <short>, <short>, byte) 1", Sve2.DotProductRotateComplex(Data<long>(3), Data<short>(4), Data<short>(5), 3));
	}

	private static void TestDotProductRotateComplexBySelectedIndex()
	{
		Out("DotProductRotateComplexBySelectedIndex(<int>, <sbyte>, <sbyte>, byte, byte) 0", Sve2.DotProductRotateComplexBySelectedIndex(Data<int>(0), Data<sbyte>(1), Data<sbyte>(2), 0, 0));
		Out("DotProductRotateComplexBySelectedIndex(<int>, <sbyte>, <sbyte>, byte, byte) 1", Sve2.DotProductRotateComplexBySelectedIndex(Data<int>(3), Data<sbyte>(4), Data<sbyte>(5), 1, 3));
		Out("DotProductRotateComplexBySelectedIndex(<long>, <short>, <short>, byte, byte) 0", Sve2.DotProductRotateComplexBySelectedIndex(Data<long>(0), Data<short>(1), Data<short>(2), 0, 0));
		Out("DotProductRotateComplexBySelectedIndex(<long>, <short>, <short>, byte, byte) 1", Sve2.DotProductRotateComplexBySelectedIndex(Data<long>(3), Data<short>(4), Data<short>(5), 0, 3));
	}

	private static void TestFusedAddHalving()
	{
		Out("FusedAddHalving(<byte>, <byte>) 0", Sve2.FusedAddHalving(Data<byte>(0), Data<byte>(1)));
		Out("FusedAddHalving(<byte>, <byte>) 1", Sve2.FusedAddHalving(Data<byte>(3), Data<byte>(4)));
		Out("FusedAddHalving(<int>, <int>) 0", Sve2.FusedAddHalving(Data<int>(0), Data<int>(1)));
		Out("FusedAddHalving(<int>, <int>) 1", Sve2.FusedAddHalving(Data<int>(3), Data<int>(4)));
		Out("FusedAddHalving(<long>, <long>) 0", Sve2.FusedAddHalving(Data<long>(0), Data<long>(1)));
		Out("FusedAddHalving(<long>, <long>) 1", Sve2.FusedAddHalving(Data<long>(3), Data<long>(4)));
		Out("FusedAddHalving(<sbyte>, <sbyte>) 0", Sve2.FusedAddHalving(Data<sbyte>(0), Data<sbyte>(1)));
		Out("FusedAddHalving(<sbyte>, <sbyte>) 1", Sve2.FusedAddHalving(Data<sbyte>(3), Data<sbyte>(4)));
		Out("FusedAddHalving(<short>, <short>) 0", Sve2.FusedAddHalving(Data<short>(0), Data<short>(1)));
		Out("FusedAddHalving(<short>, <short>) 1", Sve2.FusedAddHalving(Data<short>(3), Data<short>(4)));
		Out("FusedAddHalving(<uint>, <uint>) 0", Sve2.FusedAddHalving(Data<uint>(0), Data<uint>(1)));
		Out("FusedAddHalving(<uint>, <uint>) 1", Sve2.FusedAddHalving(Data<uint>(3), Data<uint>(4)));
		Out("FusedAddHalving(<ulong>, <ulong>) 0", Sve2.FusedAddHalving(Data<ulong>(0), Data<ulong>(1)));
		Out("FusedAddHalving(<ulong>, <ulong>) 1", Sve2.FusedAddHalving(Data<ulong>(3), Data<ulong>(4)));
		Out("FusedAddHalving(<ushort>, <ushort>) 0", Sve2.FusedAddHalving(Data<ushort>(0), Data<ushort>(1)));
		Out("FusedAddHalving(<ushort>, <ushort>) 1", Sve2.FusedAddHalving(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestFusedAddRoundedHalving()
	{
		Out("FusedAddRoundedHalving(<byte>, <byte>) 0", Sve2.FusedAddRoundedHalving(Data<byte>(0), Data<byte>(1)));
		Out("FusedAddRoundedHalving(<byte>, <byte>) 1", Sve2.FusedAddRoundedHalving(Data<byte>(3), Data<byte>(4)));
		Out("FusedAddRoundedHalving(<int>, <int>) 0", Sve2.FusedAddRoundedHalving(Data<int>(0), Data<int>(1)));
		Out("FusedAddRoundedHalving(<int>, <int>) 1", Sve2.FusedAddRoundedHalving(Data<int>(3), Data<int>(4)));
		Out("FusedAddRoundedHalving(<long>, <long>) 0", Sve2.FusedAddRoundedHalving(Data<long>(0), Data<long>(1)));
		Out("FusedAddRoundedHalving(<long>, <long>) 1", Sve2.FusedAddRoundedHalving(Data<long>(3), Data<long>(4)));
		Out("FusedAddRoundedHalving(<sbyte>, <sbyte>) 0", Sve2.FusedAddRoundedHalving(Data<sbyte>(0), Data<sbyte>(1)));
		Out("FusedAddRoundedHalving(<sbyte>, <sbyte>) 1", Sve2.FusedAddRoundedHalving(Data<sbyte>(3), Data<sbyte>(4)));
		Out("FusedAddRoundedHalving(<short>, <short>) 0", Sve2.FusedAddRoundedHalving(Data<short>(0), Data<short>(1)));
		Out("FusedAddRoundedHalving(<short>, <short>) 1", Sve2.FusedAddRoundedHalving(Data<short>(3), Data<short>(4)));
		Out("FusedAddRoundedHalving(<uint>, <uint>) 0", Sve2.FusedAddRoundedHalving(Data<uint>(0), Data<uint>(1)));
		Out("FusedAddRoundedHalving(<uint>, <uint>) 1", Sve2.FusedAddRoundedHalving(Data<uint>(3), Data<uint>(4)));
		Out("FusedAddRoundedHalving(<ulong>, <ulong>) 0", Sve2.FusedAddRoundedHalving(Data<ulong>(0), Data<ulong>(1)));
		Out("FusedAddRoundedHalving(<ulong>, <ulong>) 1", Sve2.FusedAddRoundedHalving(Data<ulong>(3), Data<ulong>(4)));
		Out("FusedAddRoundedHalving(<ushort>, <ushort>) 0", Sve2.FusedAddRoundedHalving(Data<ushort>(0), Data<ushort>(1)));
		Out("FusedAddRoundedHalving(<ushort>, <ushort>) 1", Sve2.FusedAddRoundedHalving(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestFusedSubtractHalving()
	{
		Out("FusedSubtractHalving(<byte>, <byte>) 0", Sve2.FusedSubtractHalving(Data<byte>(0), Data<byte>(1)));
		Out("FusedSubtractHalving(<byte>, <byte>) 1", Sve2.FusedSubtractHalving(Data<byte>(3), Data<byte>(4)));
		Out("FusedSubtractHalving(<int>, <int>) 0", Sve2.FusedSubtractHalving(Data<int>(0), Data<int>(1)));
		Out("FusedSubtractHalving(<int>, <int>) 1", Sve2.FusedSubtractHalving(Data<int>(3), Data<int>(4)));
		Out("FusedSubtractHalving(<long>, <long>) 0", Sve2.FusedSubtractHalving(Data<long>(0), Data<long>(1)));
		Out("FusedSubtractHalving(<long>, <long>) 1", Sve2.FusedSubtractHalving(Data<long>(3), Data<long>(4)));
		Out("FusedSubtractHalving(<sbyte>, <sbyte>) 0", Sve2.FusedSubtractHalving(Data<sbyte>(0), Data<sbyte>(1)));
		Out("FusedSubtractHalving(<sbyte>, <sbyte>) 1", Sve2.FusedSubtractHalving(Data<sbyte>(3), Data<sbyte>(4)));
		Out("FusedSubtractHalving(<short>, <short>) 0", Sve2.FusedSubtractHalving(Data<short>(0), Data<short>(1)));
		Out("FusedSubtractHalving(<short>, <short>) 1", Sve2.FusedSubtractHalving(Data<short>(3), Data<short>(4)));
		Out("FusedSubtractHalving(<uint>, <uint>) 0", Sve2.FusedSubtractHalving(Data<uint>(0), Data<uint>(1)));
		Out("FusedSubtractHalving(<uint>, <uint>) 1", Sve2.FusedSubtractHalving(Data<uint>(3), Data<uint>(4)));
		Out("FusedSubtractHalving(<ulong>, <ulong>) 0", Sve2.FusedSubtractHalving(Data<ulong>(0), Data<ulong>(1)));
		Out("FusedSubtractHalving(<ulong>, <ulong>) 1", Sve2.FusedSubtractHalving(Data<ulong>(3), Data<ulong>(4)));
		Out("FusedSubtractHalving(<ushort>, <ushort>) 0", Sve2.FusedSubtractHalving(Data<ushort>(0), Data<ushort>(1)));
		Out("FusedSubtractHalving(<ushort>, <ushort>) 1", Sve2.FusedSubtractHalving(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestGatherVectorByteZeroExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<int>, byte*, <uint>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<int>(0), (byte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<int>, byte*, <uint>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<int>(1), (byte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<long>, byte*, <long>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<long>(0), (byte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<long>, byte*, <long>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<long>(1), (byte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<long>, byte*, <ulong>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<long>(0), (byte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<long>, byte*, <ulong>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<long>(1), (byte*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<uint>, byte*, <uint>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<uint>(0), (byte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<uint>, byte*, <uint>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<uint>(1), (byte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<ulong>, byte*, <long>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<ulong>(0), (byte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<ulong>, byte*, <long>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<ulong>(1), (byte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<ulong>, byte*, <ulong>) 0", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<ulong>(0), (byte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtendNonTemporal(<ulong>, byte*, <ulong>) 1", Sve2.GatherVectorByteZeroExtendNonTemporal(Mask<ulong>(1), (byte*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorInt16SignExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<long>, short*, <long>) 0", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<long>(0), (short*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<long>, short*, <long>) 1", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<long>(1), (short*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<long>, short*, <ulong>) 0", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<long>(0), (short*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<long>, short*, <ulong>) 1", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<long>(1), (short*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<ulong>, short*, <long>) 0", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<ulong>(0), (short*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<ulong>, short*, <long>) 1", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<ulong>(1), (short*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<ulong>, short*, <ulong>) 0", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<ulong>(0), (short*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtendNonTemporal(<ulong>, short*, <ulong>) 1", Sve2.GatherVectorInt16SignExtendNonTemporal(Mask<ulong>(1), (short*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt16WithByteOffsetsSignExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<int>, short*, <uint>) 0", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<int>(0), (short*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<int>, short*, <uint>) 1", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<int>(1), (short*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<long>, short*, <long>) 0", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<long>(0), (short*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<long>, short*, <long>) 1", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<long>(1), (short*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<long>, short*, <ulong>) 0", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<long>(0), (short*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<long>, short*, <ulong>) 1", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<long>(1), (short*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<uint>, short*, <uint>) 0", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<uint>(0), (short*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<uint>, short*, <uint>) 1", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<uint>(1), (short*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<ulong>, short*, <long>) 0", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(0), (short*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<ulong>, short*, <long>) 1", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(1), (short*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<ulong>, short*, <ulong>) 0", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(0), (short*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(<ulong>, short*, <ulong>) 1", Sve2.GatherVectorInt16WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(1), (short*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorInt32SignExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<long>, int*, <long>) 0", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<long>(0), (int*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<long>, int*, <long>) 1", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<long>(1), (int*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<long>, int*, <ulong>) 0", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<long>(0), (int*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<long>, int*, <ulong>) 1", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<long>(1), (int*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<ulong>, int*, <long>) 0", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<ulong>(0), (int*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<ulong>, int*, <long>) 1", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<ulong>(1), (int*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<ulong>, int*, <ulong>) 0", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<ulong>(0), (int*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtendNonTemporal(<ulong>, int*, <ulong>) 1", Sve2.GatherVectorInt32SignExtendNonTemporal(Mask<ulong>(1), (int*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt32WithByteOffsetsSignExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<long>, int*, <long>) 0", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<long>(0), (int*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<long>, int*, <long>) 1", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<long>(1), (int*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<long>, int*, <ulong>) 0", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<long>(0), (int*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<long>, int*, <ulong>) 1", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<long>(1), (int*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<ulong>, int*, <long>) 0", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(0), (int*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<ulong>, int*, <long>) 1", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(1), (int*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<ulong>, int*, <ulong>) 0", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(0), (int*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(<ulong>, int*, <ulong>) 1", Sve2.GatherVectorInt32WithByteOffsetsSignExtendNonTemporal(Mask<ulong>(1), (int*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorNonTemporal(<double>, <ulong>) 0", Sve2.GatherVectorNonTemporal(Mask<double>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<double>, <ulong>) 1", Sve2.GatherVectorNonTemporal(Mask<double>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<double>, double*, <long>) 0", Sve2.GatherVectorNonTemporal(Mask<double>(0), (double*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<double>, double*, <long>) 1", Sve2.GatherVectorNonTemporal(Mask<double>(1), (double*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<double>, double*, <ulong>) 0", Sve2.GatherVectorNonTemporal(Mask<double>(0), (double*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<double>, double*, <ulong>) 1", Sve2.GatherVectorNonTemporal(Mask<double>(1), (double*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<long>, long*, <long>) 0", Sve2.GatherVectorNonTemporal(Mask<long>(0), (long*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<long>, long*, <long>) 1", Sve2.GatherVectorNonTemporal(Mask<long>(1), (long*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<long>, long*, <ulong>) 0", Sve2.GatherVectorNonTemporal(Mask<long>(0), (long*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<long>, long*, <ulong>) 1", Sve2.GatherVectorNonTemporal(Mask<long>(1), (long*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<ulong>, ulong*, <long>) 0", Sve2.GatherVectorNonTemporal(Mask<ulong>(0), (ulong*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<ulong>, ulong*, <long>) 1", Sve2.GatherVectorNonTemporal(Mask<ulong>(1), (ulong*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<ulong>, ulong*, <ulong>) 0", Sve2.GatherVectorNonTemporal(Mask<ulong>(0), (ulong*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorNonTemporal(<ulong>, ulong*, <ulong>) 1", Sve2.GatherVectorNonTemporal(Mask<ulong>(1), (ulong*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorSByteSignExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<int>, sbyte*, <uint>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<int>(0), (sbyte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<int>, sbyte*, <uint>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<int>(1), (sbyte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<long>, sbyte*, <long>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<long>(0), (sbyte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<long>, sbyte*, <long>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<long>(1), (sbyte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<long>, sbyte*, <ulong>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<long>(0), (sbyte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<long>, sbyte*, <ulong>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<long>(1), (sbyte*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<uint>, sbyte*, <uint>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<uint>(0), (sbyte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<uint>, sbyte*, <uint>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<uint>(1), (sbyte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<ulong>, sbyte*, <long>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<ulong>(0), (sbyte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<ulong>, sbyte*, <long>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<ulong>(1), (sbyte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<ulong>, sbyte*, <ulong>) 0", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<ulong>(0), (sbyte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtendNonTemporal(<ulong>, sbyte*, <ulong>) 1", Sve2.GatherVectorSByteSignExtendNonTemporal(Mask<ulong>(1), (sbyte*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<int>, ushort*, <uint>) 0", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<int>(0), (ushort*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<int>, ushort*, <uint>) 1", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<int>(1), (ushort*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<long>, ushort*, <long>) 0", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<long>(0), (ushort*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<long>, ushort*, <long>) 1", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<long>(1), (ushort*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<long>, ushort*, <ulong>) 0", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<long>(0), (ushort*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<long>, ushort*, <ulong>) 1", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<long>(1), (ushort*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<uint>, ushort*, <uint>) 0", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<uint>(0), (ushort*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<uint>, ushort*, <uint>) 1", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<uint>(1), (ushort*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<ulong>, ushort*, <long>) 0", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(0), (ushort*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<ulong>, ushort*, <long>) 1", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(1), (ushort*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<ulong>, ushort*, <ulong>) 0", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(0), (ushort*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(<ulong>, ushort*, <ulong>) 1", Sve2.GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(1), (ushort*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt16ZeroExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<long>, ushort*, <long>) 0", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<long>(0), (ushort*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<long>, ushort*, <long>) 1", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<long>(1), (ushort*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<long>, ushort*, <ulong>) 0", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<long>(0), (ushort*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<long>, ushort*, <ulong>) 1", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<long>(1), (ushort*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<ulong>, ushort*, <long>) 0", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<ulong>(0), (ushort*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<ulong>, ushort*, <long>) 1", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<ulong>(1), (ushort*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<ulong>, ushort*, <ulong>) 0", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<ulong>(0), (ushort*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtendNonTemporal(<ulong>, ushort*, <ulong>) 1", Sve2.GatherVectorUInt16ZeroExtendNonTemporal(Mask<ulong>(1), (ushort*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<long>, uint*, <long>) 0", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<long>(0), (uint*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<long>, uint*, <long>) 1", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<long>(1), (uint*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<long>, uint*, <ulong>) 0", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<long>(0), (uint*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<long>, uint*, <ulong>) 1", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<long>(1), (uint*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<ulong>, uint*, <long>) 0", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(0), (uint*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<ulong>, uint*, <long>) 1", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(1), (uint*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<ulong>, uint*, <ulong>) 0", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(0), (uint*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(<ulong>, uint*, <ulong>) 1", Sve2.GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal(Mask<ulong>(1), (uint*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt32ZeroExtendNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<long>, <ulong>) 0", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<long>, <ulong>) 1", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<long>, uint*, <long>) 0", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<long>(0), (uint*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<long>, uint*, <long>) 1", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<long>(1), (uint*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<long>, uint*, <ulong>) 0", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<long>(0), (uint*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<long>, uint*, <ulong>) 1", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<long>(1), (uint*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<ulong>, <ulong>) 0", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<ulong>, <ulong>) 1", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<ulong>, uint*, <long>) 0", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<ulong>(0), (uint*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<ulong>, uint*, <long>) 1", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<ulong>(1), (uint*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<ulong>, uint*, <ulong>) 0", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<ulong>(0), (uint*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtendNonTemporal(<ulong>, uint*, <ulong>) 1", Sve2.GatherVectorUInt32ZeroExtendNonTemporal(Mask<ulong>(1), (uint*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorWithByteOffsetsNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<double>, double*, <long>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<double>(0), (double*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<double>, double*, <long>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<double>(1), (double*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<double>, double*, <ulong>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<double>(0), (double*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<double>, double*, <ulong>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<double>(1), (double*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<float>, float*, <uint>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<float>(0), (float*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<float>, float*, <uint>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<float>(1), (float*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<int>, int*, <uint>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<int>(0), (int*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<int>, int*, <uint>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<int>(1), (int*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<long>, long*, <long>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<long>(0), (long*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<long>, long*, <long>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<long>(1), (long*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<long>, long*, <ulong>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<long>(0), (long*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<long>, long*, <ulong>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<long>(1), (long*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<uint>, uint*, <uint>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<uint>(0), (uint*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<uint>, uint*, <uint>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<uint>(1), (uint*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<ulong>, ulong*, <long>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<ulong>(0), (ulong*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<ulong>, ulong*, <long>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<ulong>(1), (ulong*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<ulong>, ulong*, <ulong>) 0", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<ulong>(0), (ulong*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsetsNonTemporal(<ulong>, ulong*, <ulong>) 1", Sve2.GatherVectorWithByteOffsetsNonTemporal(Mask<ulong>(1), (ulong*)buffer, Offsets<ulong>(1)));
	}

	private static void TestInterleavingXorEvenOdd()
	{
		Out("InterleavingXorEvenOdd(<byte>, <byte>, <byte>) 0", Sve2.InterleavingXorEvenOdd(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("InterleavingXorEvenOdd(<byte>, <byte>, <byte>) 1", Sve2.InterleavingXorEvenOdd(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("InterleavingXorEvenOdd(<int>, <int>, <int>) 0", Sve2.InterleavingXorEvenOdd(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("InterleavingXorEvenOdd(<int>, <int>, <int>) 1", Sve2.InterleavingXorEvenOdd(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("InterleavingXorEvenOdd(<long>, <long>, <long>) 0", Sve2.InterleavingXorEvenOdd(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("InterleavingXorEvenOdd(<long>, <long>, <long>) 1", Sve2.InterleavingXorEvenOdd(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("InterleavingXorEvenOdd(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.InterleavingXorEvenOdd(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("InterleavingXorEvenOdd(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.InterleavingXorEvenOdd(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("InterleavingXorEvenOdd(<short>, <short>, <short>) 0", Sve2.InterleavingXorEvenOdd(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("InterleavingXorEvenOdd(<short>, <short>, <short>) 1", Sve2.InterleavingXorEvenOdd(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("InterleavingXorEvenOdd(<uint>, <uint>, <uint>) 0", Sve2.InterleavingXorEvenOdd(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("InterleavingXorEvenOdd(<uint>, <uint>, <uint>) 1", Sve2.InterleavingXorEvenOdd(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("InterleavingXorEvenOdd(<ulong>, <ulong>, <ulong>) 0", Sve2.InterleavingXorEvenOdd(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("InterleavingXorEvenOdd(<ulong>, <ulong>, <ulong>) 1", Sve2.InterleavingXorEvenOdd(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("InterleavingXorEvenOdd(<ushort>, <ushort>, <ushort>) 0", Sve2.InterleavingXorEvenOdd(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("InterleavingXorEvenOdd(<ushort>, <ushort>, <ushort>) 1", Sve2.InterleavingXorEvenOdd(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestInterleavingXorOddEven()
	{
		Out("InterleavingXorOddEven(<byte>, <byte>, <byte>) 0", Sve2.InterleavingXorOddEven(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("InterleavingXorOddEven(<byte>, <byte>, <byte>) 1", Sve2.InterleavingXorOddEven(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("InterleavingXorOddEven(<int>, <int>, <int>) 0", Sve2.InterleavingXorOddEven(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("InterleavingXorOddEven(<int>, <int>, <int>) 1", Sve2.InterleavingXorOddEven(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("InterleavingXorOddEven(<long>, <long>, <long>) 0", Sve2.InterleavingXorOddEven(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("InterleavingXorOddEven(<long>, <long>, <long>) 1", Sve2.InterleavingXorOddEven(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("InterleavingXorOddEven(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.InterleavingXorOddEven(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("InterleavingXorOddEven(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.InterleavingXorOddEven(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("InterleavingXorOddEven(<short>, <short>, <short>) 0", Sve2.InterleavingXorOddEven(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("InterleavingXorOddEven(<short>, <short>, <short>) 1", Sve2.InterleavingXorOddEven(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("InterleavingXorOddEven(<uint>, <uint>, <uint>) 0", Sve2.InterleavingXorOddEven(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("InterleavingXorOddEven(<uint>, <uint>, <uint>) 1", Sve2.InterleavingXorOddEven(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("InterleavingXorOddEven(<ulong>, <ulong>, <ulong>) 0", Sve2.InterleavingXorOddEven(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("InterleavingXorOddEven(<ulong>, <ulong>, <ulong>) 1", Sve2.InterleavingXorOddEven(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("InterleavingXorOddEven(<ushort>, <ushort>, <ushort>) 0", Sve2.InterleavingXorOddEven(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("InterleavingXorOddEven(<ushort>, <ushort>, <ushort>) 1", Sve2.InterleavingXorOddEven(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestLog2()
	{
		Out("Log2(<double>) 0", Sve2.Log2(Data<double>(0)));
		Out("Log2(<double>) 1", Sve2.Log2(Data<double>(3)));
		Out("Log2(<float>) 0", Sve2.Log2(Data<float>(0)));
		Out("Log2(<float>) 1", Sve2.Log2(Data<float>(3)));
	}

	private static void TestMatch()
	{
		Out("Match(<byte>, <byte>, <byte>) 0", Sve2.Match(Mask<byte>(0), Data<byte>(1), Data<byte>(1)));
		Out("Match(<byte>, <byte>, <byte>) 1", Sve2.Match(Mask<byte>(1), Data<byte>(1), Data<byte>(2)));
		Out("Match(<byte>, <byte>, <byte>) 2", Sve2.Match(Mask<byte>(2), Sve.ConditionalSelect(Mask<byte>(2), Data<byte>(1), Data<byte>(2)), Data<byte>(1)));
		Out("Match(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.Match(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(1)));
		Out("Match(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.Match(Mask<sbyte>(1), Data<sbyte>(1), Data<sbyte>(2)));
		Out("Match(<sbyte>, <sbyte>, <sbyte>) 2", Sve2.Match(Mask<sbyte>(2), Sve.ConditionalSelect(Mask<sbyte>(2), Data<sbyte>(1), Data<sbyte>(2)), Data<sbyte>(1)));
		Out("Match(<short>, <short>, <short>) 0", Sve2.Match(Mask<short>(0), Data<short>(1), Data<short>(1)));
		Out("Match(<short>, <short>, <short>) 1", Sve2.Match(Mask<short>(1), Data<short>(1), Data<short>(2)));
		Out("Match(<short>, <short>, <short>) 2", Sve2.Match(Mask<short>(2), Sve.ConditionalSelect(Mask<short>(2), Data<short>(1), Data<short>(2)), Data<short>(1)));
		Out("Match(<ushort>, <ushort>, <ushort>) 0", Sve2.Match(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(1)));
		Out("Match(<ushort>, <ushort>, <ushort>) 1", Sve2.Match(Mask<ushort>(1), Data<ushort>(1), Data<ushort>(2)));
		Out("Match(<ushort>, <ushort>, <ushort>) 2", Sve2.Match(Mask<ushort>(2), Sve.ConditionalSelect(Mask<ushort>(2), Data<ushort>(1), Data<ushort>(2)), Data<ushort>(1)));
	}

	private static void TestMaxNumberPairwise()
	{
		Out("MaxNumberPairwise(<double>, <double>) 0", Sve2.MaxNumberPairwise(Data<double>(0), Data<double>(1)));
		Out("MaxNumberPairwise(<double>, <double>) 1", Sve2.MaxNumberPairwise(Data<double>(3), Data<double>(4)));
		Out("MaxNumberPairwise(<float>, <float>) 0", Sve2.MaxNumberPairwise(Data<float>(0), Data<float>(1)));
		Out("MaxNumberPairwise(<float>, <float>) 1", Sve2.MaxNumberPairwise(Data<float>(3), Data<float>(4)));
	}

	private static void TestMaxPairwise()
	{
		Out("MaxPairwise(<byte>, <byte>) 0", Sve2.MaxPairwise(Data<byte>(0), Data<byte>(1)));
		Out("MaxPairwise(<byte>, <byte>) 1", Sve2.MaxPairwise(Data<byte>(3), Data<byte>(4)));
		Out("MaxPairwise(<double>, <double>) 0", Sve2.MaxPairwise(Data<double>(0), Data<double>(1)));
		Out("MaxPairwise(<double>, <double>) 1", Sve2.MaxPairwise(Data<double>(3), Data<double>(4)));
		Out("MaxPairwise(<float>, <float>) 0", Sve2.MaxPairwise(Data<float>(0), Data<float>(1)));
		Out("MaxPairwise(<float>, <float>) 1", Sve2.MaxPairwise(Data<float>(3), Data<float>(4)));
		Out("MaxPairwise(<int>, <int>) 0", Sve2.MaxPairwise(Data<int>(0), Data<int>(1)));
		Out("MaxPairwise(<int>, <int>) 1", Sve2.MaxPairwise(Data<int>(3), Data<int>(4)));
		Out("MaxPairwise(<long>, <long>) 0", Sve2.MaxPairwise(Data<long>(0), Data<long>(1)));
		Out("MaxPairwise(<long>, <long>) 1", Sve2.MaxPairwise(Data<long>(3), Data<long>(4)));
		Out("MaxPairwise(<sbyte>, <sbyte>) 0", Sve2.MaxPairwise(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MaxPairwise(<sbyte>, <sbyte>) 1", Sve2.MaxPairwise(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MaxPairwise(<short>, <short>) 0", Sve2.MaxPairwise(Data<short>(0), Data<short>(1)));
		Out("MaxPairwise(<short>, <short>) 1", Sve2.MaxPairwise(Data<short>(3), Data<short>(4)));
		Out("MaxPairwise(<uint>, <uint>) 0", Sve2.MaxPairwise(Data<uint>(0), Data<uint>(1)));
		Out("MaxPairwise(<uint>, <uint>) 1", Sve2.MaxPairwise(Data<uint>(3), Data<uint>(4)));
		Out("MaxPairwise(<ulong>, <ulong>) 0", Sve2.MaxPairwise(Data<ulong>(0), Data<ulong>(1)));
		Out("MaxPairwise(<ulong>, <ulong>) 1", Sve2.MaxPairwise(Data<ulong>(3), Data<ulong>(4)));
		Out("MaxPairwise(<ushort>, <ushort>) 0", Sve2.MaxPairwise(Data<ushort>(0), Data<ushort>(1)));
		Out("MaxPairwise(<ushort>, <ushort>) 1", Sve2.MaxPairwise(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestMinNumberPairwise()
	{
		Out("MinNumberPairwise(<double>, <double>) 0", Sve2.MinNumberPairwise(Data<double>(0), Data<double>(1)));
		Out("MinNumberPairwise(<double>, <double>) 1", Sve2.MinNumberPairwise(Data<double>(3), Data<double>(4)));
		Out("MinNumberPairwise(<float>, <float>) 0", Sve2.MinNumberPairwise(Data<float>(0), Data<float>(1)));
		Out("MinNumberPairwise(<float>, <float>) 1", Sve2.MinNumberPairwise(Data<float>(3), Data<float>(4)));
	}

	private static void TestMinPairwise()
	{
		Out("MinPairwise(<byte>, <byte>) 0", Sve2.MinPairwise(Data<byte>(0), Data<byte>(1)));
		Out("MinPairwise(<byte>, <byte>) 1", Sve2.MinPairwise(Data<byte>(3), Data<byte>(4)));
		Out("MinPairwise(<double>, <double>) 0", Sve2.MinPairwise(Data<double>(0), Data<double>(1)));
		Out("MinPairwise(<double>, <double>) 1", Sve2.MinPairwise(Data<double>(3), Data<double>(4)));
		Out("MinPairwise(<float>, <float>) 0", Sve2.MinPairwise(Data<float>(0), Data<float>(1)));
		Out("MinPairwise(<float>, <float>) 1", Sve2.MinPairwise(Data<float>(3), Data<float>(4)));
		Out("MinPairwise(<int>, <int>) 0", Sve2.MinPairwise(Data<int>(0), Data<int>(1)));
		Out("MinPairwise(<int>, <int>) 1", Sve2.MinPairwise(Data<int>(3), Data<int>(4)));
		Out("MinPairwise(<long>, <long>) 0", Sve2.MinPairwise(Data<long>(0), Data<long>(1)));
		Out("MinPairwise(<long>, <long>) 1", Sve2.MinPairwise(Data<long>(3), Data<long>(4)));
		Out("MinPairwise(<sbyte>, <sbyte>) 0", Sve2.MinPairwise(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MinPairwise(<sbyte>, <sbyte>) 1", Sve2.MinPairwise(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MinPairwise(<short>, <short>) 0", Sve2.MinPairwise(Data<short>(0), Data<short>(1)));
		Out("MinPairwise(<short>, <short>) 1", Sve2.MinPairwise(Data<short>(3), Data<short>(4)));
		Out("MinPairwise(<uint>, <uint>) 0", Sve2.MinPairwise(Data<uint>(0), Data<uint>(1)));
		Out("MinPairwise(<uint>, <uint>) 1", Sve2.MinPairwise(Data<uint>(3), Data<uint>(4)));
		Out("MinPairwise(<ulong>, <ulong>) 0", Sve2.MinPairwise(Data<ulong>(0), Data<ulong>(1)));
		Out("MinPairwise(<ulong>, <ulong>) 1", Sve2.MinPairwise(Data<ulong>(3), Data<ulong>(4)));
		Out("MinPairwise(<ushort>, <ushort>) 0", Sve2.MinPairwise(Data<ushort>(0), Data<ushort>(1)));
		Out("MinPairwise(<ushort>, <ushort>) 1", Sve2.MinPairwise(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestMultiplyAddBySelectedScalar()
	{
		Out("MultiplyAddBySelectedScalar(<int>, <int>, <int>, byte) 0", Sve2.MultiplyAddBySelectedScalar(Data<int>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyAddBySelectedScalar(<int>, <int>, <int>, byte) 1", Sve2.MultiplyAddBySelectedScalar(Data<int>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyAddBySelectedScalar(<long>, <long>, <long>, byte) 0", Sve2.MultiplyAddBySelectedScalar(Data<long>(0), Data<long>(1), Data<long>(2), 0));
		Out("MultiplyAddBySelectedScalar(<long>, <long>, <long>, byte) 1", Sve2.MultiplyAddBySelectedScalar(Data<long>(3), Data<long>(4), Data<long>(5), 1));
		Out("MultiplyAddBySelectedScalar(<short>, <short>, <short>, byte) 0", Sve2.MultiplyAddBySelectedScalar(Data<short>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyAddBySelectedScalar(<short>, <short>, <short>, byte) 1", Sve2.MultiplyAddBySelectedScalar(Data<short>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyAddBySelectedScalar(<uint>, <uint>, <uint>, byte) 0", Sve2.MultiplyAddBySelectedScalar(Data<uint>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplyAddBySelectedScalar(<uint>, <uint>, <uint>, byte) 1", Sve2.MultiplyAddBySelectedScalar(Data<uint>(3), Data<uint>(4), Data<uint>(5), 3));
		Out("MultiplyAddBySelectedScalar(<ulong>, <ulong>, <ulong>, byte) 0", Sve2.MultiplyAddBySelectedScalar(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2), 0));
		Out("MultiplyAddBySelectedScalar(<ulong>, <ulong>, <ulong>, byte) 1", Sve2.MultiplyAddBySelectedScalar(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5), 1));
		Out("MultiplyAddBySelectedScalar(<ushort>, <ushort>, <ushort>, byte) 0", Sve2.MultiplyAddBySelectedScalar(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplyAddBySelectedScalar(<ushort>, <ushort>, <ushort>, byte) 1", Sve2.MultiplyAddBySelectedScalar(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5), 7));
	}

	private static void TestMultiplyAddRotateComplex()
	{
		Out("MultiplyAddRotateComplex(<byte>, <byte>, <byte>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<byte>(0), Data<byte>(1), Data<byte>(2), 0));
		Out("MultiplyAddRotateComplex(<byte>, <byte>, <byte>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<byte>(3), Data<byte>(4), Data<byte>(5), 3));
		Out("MultiplyAddRotateComplex(<int>, <int>, <int>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<int>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyAddRotateComplex(<int>, <int>, <int>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<int>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyAddRotateComplex(<long>, <long>, <long>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<long>(0), Data<long>(1), Data<long>(2), 0));
		Out("MultiplyAddRotateComplex(<long>, <long>, <long>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<long>(3), Data<long>(4), Data<long>(5), 3));
		Out("MultiplyAddRotateComplex(<sbyte>, <sbyte>, <sbyte>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2), 0));
		Out("MultiplyAddRotateComplex(<sbyte>, <sbyte>, <sbyte>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5), 3));
		Out("MultiplyAddRotateComplex(<short>, <short>, <short>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<short>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyAddRotateComplex(<short>, <short>, <short>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<short>(3), Data<short>(4), Data<short>(5), 3));
		Out("MultiplyAddRotateComplex(<uint>, <uint>, <uint>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<uint>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplyAddRotateComplex(<uint>, <uint>, <uint>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<uint>(3), Data<uint>(4), Data<uint>(5), 3));
		Out("MultiplyAddRotateComplex(<ulong>, <ulong>, <ulong>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2), 0));
		Out("MultiplyAddRotateComplex(<ulong>, <ulong>, <ulong>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5), 3));
		Out("MultiplyAddRotateComplex(<ushort>, <ushort>, <ushort>, byte) 0", Sve2.MultiplyAddRotateComplex(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplyAddRotateComplex(<ushort>, <ushort>, <ushort>, byte) 1", Sve2.MultiplyAddRotateComplex(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5), 3));
	}

	private static void TestMultiplyAddRotateComplexBySelectedScalar()
	{
		Out("MultiplyAddRotateComplexBySelectedScalar(<int>, <int>, <int>, byte, byte) 0", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<int>(0), Data<int>(1), Data<int>(2), 0, 0));
		Out("MultiplyAddRotateComplexBySelectedScalar(<int>, <int>, <int>, byte, byte) 1", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<int>(3), Data<int>(4), Data<int>(5), 1, 3));
		Out("MultiplyAddRotateComplexBySelectedScalar(<short>, <short>, <short>, byte, byte) 0", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<short>(0), Data<short>(1), Data<short>(2), 0, 0));
		Out("MultiplyAddRotateComplexBySelectedScalar(<short>, <short>, <short>, byte, byte) 1", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<short>(3), Data<short>(4), Data<short>(5), 3, 3));
		Out("MultiplyAddRotateComplexBySelectedScalar(<uint>, <uint>, <uint>, byte, byte) 0", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<uint>(0), Data<uint>(1), Data<uint>(2), 0, 0));
		Out("MultiplyAddRotateComplexBySelectedScalar(<uint>, <uint>, <uint>, byte, byte) 1", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<uint>(3), Data<uint>(4), Data<uint>(5), 1, 3));
		Out("MultiplyAddRotateComplexBySelectedScalar(<ushort>, <ushort>, <ushort>, byte, byte) 0", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2), 0, 0));
		Out("MultiplyAddRotateComplexBySelectedScalar(<ushort>, <ushort>, <ushort>, byte, byte) 1", Sve2.MultiplyAddRotateComplexBySelectedScalar(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5), 3, 3));
	}

	private static void TestMultiplyAddRoundedDoublingSaturateHighRotateComplex()
	{
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<int>, <int>, <int>, byte) 0", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<int>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<int>, <int>, <int>, byte) 1", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<int>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<long>, <long>, <long>, byte) 0", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<long>(0), Data<long>(1), Data<long>(2), 0));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<long>, <long>, <long>, byte) 1", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<long>(3), Data<long>(4), Data<long>(5), 3));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<sbyte>, <sbyte>, <sbyte>, byte) 0", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2), 0));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<sbyte>, <sbyte>, <sbyte>, byte) 1", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5), 3));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<short>, <short>, <short>, byte) 0", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<short>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplex(<short>, <short>, <short>, byte) 1", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplex(Data<short>(3), Data<short>(4), Data<short>(5), 3));
	}

	private static void TestMultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar()
	{
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(<int>, <int>, <int>, byte, byte) 0", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(Data<int>(0), Data<int>(1), Data<int>(2), 0, 0));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(<int>, <int>, <int>, byte, byte) 1", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(Data<int>(3), Data<int>(4), Data<int>(5), 1, 3));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(<short>, <short>, <short>, byte, byte) 0", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(Data<short>(0), Data<short>(1), Data<short>(2), 0, 0));
		Out("MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(<short>, <short>, <short>, byte, byte) 1", Sve2.MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar(Data<short>(3), Data<short>(4), Data<short>(5), 3, 3));
	}

	private static void TestMultiplyBySelectedScalar()
	{
		Out("MultiplyBySelectedScalar(<int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalar(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyBySelectedScalar(<int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalar(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyBySelectedScalar(<long>, <long>, byte) 0", Sve2.MultiplyBySelectedScalar(Data<long>(0), Data<long>(1), 0));
		Out("MultiplyBySelectedScalar(<long>, <long>, byte) 1", Sve2.MultiplyBySelectedScalar(Data<long>(3), Data<long>(4), 1));
		Out("MultiplyBySelectedScalar(<short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalar(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyBySelectedScalar(<short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalar(Data<short>(3), Data<short>(4), 7));
		Out("MultiplyBySelectedScalar(<uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalar(Data<uint>(0), Data<uint>(1), 0));
		Out("MultiplyBySelectedScalar(<uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalar(Data<uint>(3), Data<uint>(4), 3));
		Out("MultiplyBySelectedScalar(<ulong>, <ulong>, byte) 0", Sve2.MultiplyBySelectedScalar(Data<ulong>(0), Data<ulong>(1), 0));
		Out("MultiplyBySelectedScalar(<ulong>, <ulong>, byte) 1", Sve2.MultiplyBySelectedScalar(Data<ulong>(3), Data<ulong>(4), 1));
		Out("MultiplyBySelectedScalar(<ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalar(Data<ushort>(0), Data<ushort>(1), 0));
		Out("MultiplyBySelectedScalar(<ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalar(Data<ushort>(3), Data<ushort>(4), 7));
	}

	private static void TestMultiplyBySelectedScalarWideningEven()
	{
		Out("MultiplyBySelectedScalarWideningEven(<int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEven(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyBySelectedScalarWideningEven(<int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEven(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyBySelectedScalarWideningEven(<short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEven(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyBySelectedScalarWideningEven(<short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEven(Data<short>(3), Data<short>(4), 7));
		Out("MultiplyBySelectedScalarWideningEven(<uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEven(Data<uint>(0), Data<uint>(1), 0));
		Out("MultiplyBySelectedScalarWideningEven(<uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEven(Data<uint>(3), Data<uint>(4), 3));
		Out("MultiplyBySelectedScalarWideningEven(<ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEven(Data<ushort>(0), Data<ushort>(1), 0));
		Out("MultiplyBySelectedScalarWideningEven(<ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEven(Data<ushort>(3), Data<ushort>(4), 7));
	}

	private static void TestMultiplyBySelectedScalarWideningEvenAndAdd()
	{
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<int>, <short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<int>, <short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<long>, <int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<long>, <int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<long>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<uint>, <ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<uint>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<uint>, <ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<uint>(3), Data<ushort>(4), Data<ushort>(5), 7));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<ulong>, <uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<ulong>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndAdd(<ulong>, <uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndAdd(Data<ulong>(3), Data<uint>(4), Data<uint>(5), 3));
	}

	private static void TestMultiplyBySelectedScalarWideningEvenAndSubtract()
	{
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<int>, <short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<int>, <short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<long>, <int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<long>, <int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<long>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<uint>, <ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<uint>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<uint>, <ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<uint>(3), Data<ushort>(4), Data<ushort>(5), 7));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<ulong>, <uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<ulong>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplyBySelectedScalarWideningEvenAndSubtract(<ulong>, <uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalarWideningEvenAndSubtract(Data<ulong>(3), Data<uint>(4), Data<uint>(5), 3));
	}

	private static void TestMultiplyBySelectedScalarWideningOdd()
	{
		Out("MultiplyBySelectedScalarWideningOdd(<int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOdd(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyBySelectedScalarWideningOdd(<int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOdd(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyBySelectedScalarWideningOdd(<short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOdd(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyBySelectedScalarWideningOdd(<short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOdd(Data<short>(3), Data<short>(4), 7));
		Out("MultiplyBySelectedScalarWideningOdd(<uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOdd(Data<uint>(0), Data<uint>(1), 0));
		Out("MultiplyBySelectedScalarWideningOdd(<uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOdd(Data<uint>(3), Data<uint>(4), 3));
		Out("MultiplyBySelectedScalarWideningOdd(<ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOdd(Data<ushort>(0), Data<ushort>(1), 0));
		Out("MultiplyBySelectedScalarWideningOdd(<ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOdd(Data<ushort>(3), Data<ushort>(4), 7));
	}

	private static void TestMultiplyBySelectedScalarWideningOddAndAdd()
	{
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<int>, <short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<int>, <short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<long>, <int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<long>, <int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<long>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<uint>, <ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<uint>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<uint>, <ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<uint>(3), Data<ushort>(4), Data<ushort>(5), 7));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<ulong>, <uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<ulong>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndAdd(<ulong>, <uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndAdd(Data<ulong>(3), Data<uint>(4), Data<uint>(5), 3));
	}

	private static void TestMultiplyBySelectedScalarWideningOddAndSubtract()
	{
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<int>, <short>, <short>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<int>, <short>, <short>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<long>, <int>, <int>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<long>, <int>, <int>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<long>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<uint>, <ushort>, <ushort>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<uint>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<uint>, <ushort>, <ushort>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<uint>(3), Data<ushort>(4), Data<ushort>(5), 7));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<ulong>, <uint>, <uint>, byte) 0", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<ulong>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplyBySelectedScalarWideningOddAndSubtract(<ulong>, <uint>, <uint>, byte) 1", Sve2.MultiplyBySelectedScalarWideningOddAndSubtract(Data<ulong>(3), Data<uint>(4), Data<uint>(5), 3));
	}

	private static void TestMultiplyDoublingBySelectedScalarSaturateHigh()
	{
		Out("MultiplyDoublingBySelectedScalarSaturateHigh(<int>, <int>, byte) 0", Sve2.MultiplyDoublingBySelectedScalarSaturateHigh(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyDoublingBySelectedScalarSaturateHigh(<int>, <int>, byte) 1", Sve2.MultiplyDoublingBySelectedScalarSaturateHigh(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyDoublingBySelectedScalarSaturateHigh(<long>, <long>, byte) 0", Sve2.MultiplyDoublingBySelectedScalarSaturateHigh(Data<long>(0), Data<long>(1), 0));
		Out("MultiplyDoublingBySelectedScalarSaturateHigh(<long>, <long>, byte) 1", Sve2.MultiplyDoublingBySelectedScalarSaturateHigh(Data<long>(3), Data<long>(4), 1));
		Out("MultiplyDoublingBySelectedScalarSaturateHigh(<short>, <short>, byte) 0", Sve2.MultiplyDoublingBySelectedScalarSaturateHigh(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyDoublingBySelectedScalarSaturateHigh(<short>, <short>, byte) 1", Sve2.MultiplyDoublingBySelectedScalarSaturateHigh(Data<short>(3), Data<short>(4), 7));
	}

	private static void TestMultiplyDoublingSaturateHigh()
	{
		Out("MultiplyDoublingSaturateHigh(<int>, <int>) 0", Sve2.MultiplyDoublingSaturateHigh(Data<int>(0), Data<int>(1)));
		Out("MultiplyDoublingSaturateHigh(<int>, <int>) 1", Sve2.MultiplyDoublingSaturateHigh(Data<int>(3), Data<int>(4)));
		Out("MultiplyDoublingSaturateHigh(<long>, <long>) 0", Sve2.MultiplyDoublingSaturateHigh(Data<long>(0), Data<long>(1)));
		Out("MultiplyDoublingSaturateHigh(<long>, <long>) 1", Sve2.MultiplyDoublingSaturateHigh(Data<long>(3), Data<long>(4)));
		Out("MultiplyDoublingSaturateHigh(<sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingSaturateHigh(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MultiplyDoublingSaturateHigh(<sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingSaturateHigh(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MultiplyDoublingSaturateHigh(<short>, <short>) 0", Sve2.MultiplyDoublingSaturateHigh(Data<short>(0), Data<short>(1)));
		Out("MultiplyDoublingSaturateHigh(<short>, <short>) 1", Sve2.MultiplyDoublingSaturateHigh(Data<short>(3), Data<short>(4)));
	}

	private static void TestMultiplyDoublingWideningAndAddSaturateEven()
	{
		Out("MultiplyDoublingWideningAndAddSaturateEven(<int>, <short>, <short>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateEven(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateEven(<int>, <short>, <short>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateEven(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyDoublingWideningAndAddSaturateEven(<long>, <int>, <int>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateEven(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateEven(<long>, <int>, <int>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateEven(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyDoublingWideningAndAddSaturateEven(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateEven(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateEven(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateEven(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
	}

	private static void TestMultiplyDoublingWideningAndAddSaturateEvenOdd()
	{
		Out("MultiplyDoublingWideningAndAddSaturateEvenOdd(<int>, <short>, <short>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateEvenOdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateEvenOdd(<int>, <short>, <short>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateEvenOdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyDoublingWideningAndAddSaturateEvenOdd(<long>, <int>, <int>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateEvenOdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateEvenOdd(<long>, <int>, <int>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateEvenOdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyDoublingWideningAndAddSaturateEvenOdd(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateEvenOdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateEvenOdd(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateEvenOdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
	}

	private static void TestMultiplyDoublingWideningAndAddSaturateOdd()
	{
		Out("MultiplyDoublingWideningAndAddSaturateOdd(<int>, <short>, <short>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateOdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateOdd(<int>, <short>, <short>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateOdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyDoublingWideningAndAddSaturateOdd(<long>, <int>, <int>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateOdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateOdd(<long>, <int>, <int>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateOdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyDoublingWideningAndAddSaturateOdd(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningAndAddSaturateOdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyDoublingWideningAndAddSaturateOdd(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningAndAddSaturateOdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
	}

	private static void TestMultiplyDoublingWideningAndSubtractSaturateEven()
	{
		Out("MultiplyDoublingWideningAndSubtractSaturateEven(<int>, <short>, <short>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateEven(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEven(<int>, <short>, <short>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateEven(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEven(<long>, <int>, <int>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateEven(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEven(<long>, <int>, <int>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateEven(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEven(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateEven(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEven(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateEven(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
	}

	private static void TestMultiplyDoublingWideningAndSubtractSaturateEvenOdd()
	{
		Out("MultiplyDoublingWideningAndSubtractSaturateEvenOdd(<int>, <short>, <short>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEvenOdd(<int>, <short>, <short>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEvenOdd(<long>, <int>, <int>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEvenOdd(<long>, <int>, <int>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEvenOdd(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateEvenOdd(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateEvenOdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
	}

	private static void TestMultiplyDoublingWideningAndSubtractSaturateOdd()
	{
		Out("MultiplyDoublingWideningAndSubtractSaturateOdd(<int>, <short>, <short>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateOdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateOdd(<int>, <short>, <short>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateOdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyDoublingWideningAndSubtractSaturateOdd(<long>, <int>, <int>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateOdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateOdd(<long>, <int>, <int>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateOdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyDoublingWideningAndSubtractSaturateOdd(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningAndSubtractSaturateOdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyDoublingWideningAndSubtractSaturateOdd(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningAndSubtractSaturateOdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
	}

	private static void TestMultiplyDoublingWideningBySelectedScalarAndAddSaturateEven()
	{
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(<int>, <short>, <short>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(<int>, <short>, <short>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(<long>, <int>, <int>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(<long>, <int>, <int>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven(Data<long>(3), Data<int>(4), Data<int>(5), 3));
	}

	private static void TestMultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd()
	{
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(<int>, <short>, <short>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(<int>, <short>, <short>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(<long>, <int>, <int>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(<long>, <int>, <int>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd(Data<long>(3), Data<int>(4), Data<int>(5), 3));
	}

	private static void TestMultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven()
	{
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(<int>, <short>, <short>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(<int>, <short>, <short>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(<long>, <int>, <int>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(<long>, <int>, <int>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven(Data<long>(3), Data<int>(4), Data<int>(5), 3));
	}

	private static void TestMultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd()
	{
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(<int>, <short>, <short>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(Data<int>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(<int>, <short>, <short>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(Data<int>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(<long>, <int>, <int>, byte) 0", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(Data<long>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(<long>, <int>, <int>, byte) 1", Sve2.MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd(Data<long>(3), Data<int>(4), Data<int>(5), 3));
	}

	private static void TestMultiplyDoublingWideningSaturateEven()
	{
		Out("MultiplyDoublingWideningSaturateEven(<int>, <int>) 0", Sve2.MultiplyDoublingWideningSaturateEven(Data<int>(0), Data<int>(1)));
		Out("MultiplyDoublingWideningSaturateEven(<int>, <int>) 1", Sve2.MultiplyDoublingWideningSaturateEven(Data<int>(3), Data<int>(4)));
		Out("MultiplyDoublingWideningSaturateEven(<sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningSaturateEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MultiplyDoublingWideningSaturateEven(<sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningSaturateEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MultiplyDoublingWideningSaturateEven(<short>, <short>) 0", Sve2.MultiplyDoublingWideningSaturateEven(Data<short>(0), Data<short>(1)));
		Out("MultiplyDoublingWideningSaturateEven(<short>, <short>) 1", Sve2.MultiplyDoublingWideningSaturateEven(Data<short>(3), Data<short>(4)));
	}

	private static void TestMultiplyDoublingWideningSaturateEvenBySelectedScalar()
	{
		Out("MultiplyDoublingWideningSaturateEvenBySelectedScalar(<int>, <int>, byte) 0", Sve2.MultiplyDoublingWideningSaturateEvenBySelectedScalar(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyDoublingWideningSaturateEvenBySelectedScalar(<int>, <int>, byte) 1", Sve2.MultiplyDoublingWideningSaturateEvenBySelectedScalar(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyDoublingWideningSaturateEvenBySelectedScalar(<short>, <short>, byte) 0", Sve2.MultiplyDoublingWideningSaturateEvenBySelectedScalar(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyDoublingWideningSaturateEvenBySelectedScalar(<short>, <short>, byte) 1", Sve2.MultiplyDoublingWideningSaturateEvenBySelectedScalar(Data<short>(3), Data<short>(4), 7));
	}

	private static void TestMultiplyDoublingWideningSaturateOdd()
	{
		Out("MultiplyDoublingWideningSaturateOdd(<int>, <int>) 0", Sve2.MultiplyDoublingWideningSaturateOdd(Data<int>(0), Data<int>(1)));
		Out("MultiplyDoublingWideningSaturateOdd(<int>, <int>) 1", Sve2.MultiplyDoublingWideningSaturateOdd(Data<int>(3), Data<int>(4)));
		Out("MultiplyDoublingWideningSaturateOdd(<sbyte>, <sbyte>) 0", Sve2.MultiplyDoublingWideningSaturateOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MultiplyDoublingWideningSaturateOdd(<sbyte>, <sbyte>) 1", Sve2.MultiplyDoublingWideningSaturateOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MultiplyDoublingWideningSaturateOdd(<short>, <short>) 0", Sve2.MultiplyDoublingWideningSaturateOdd(Data<short>(0), Data<short>(1)));
		Out("MultiplyDoublingWideningSaturateOdd(<short>, <short>) 1", Sve2.MultiplyDoublingWideningSaturateOdd(Data<short>(3), Data<short>(4)));
	}

	private static void TestMultiplyDoublingWideningSaturateOddBySelectedScalar()
	{
		Out("MultiplyDoublingWideningSaturateOddBySelectedScalar(<int>, <int>, byte) 0", Sve2.MultiplyDoublingWideningSaturateOddBySelectedScalar(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyDoublingWideningSaturateOddBySelectedScalar(<int>, <int>, byte) 1", Sve2.MultiplyDoublingWideningSaturateOddBySelectedScalar(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyDoublingWideningSaturateOddBySelectedScalar(<short>, <short>, byte) 0", Sve2.MultiplyDoublingWideningSaturateOddBySelectedScalar(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyDoublingWideningSaturateOddBySelectedScalar(<short>, <short>, byte) 1", Sve2.MultiplyDoublingWideningSaturateOddBySelectedScalar(Data<short>(3), Data<short>(4), 7));
	}

	private static void TestMultiplyRoundedDoublingBySelectedScalarSaturateHigh()
	{
		Out("MultiplyRoundedDoublingBySelectedScalarSaturateHigh(<int>, <int>, byte) 0", Sve2.MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Data<int>(0), Data<int>(1), 0));
		Out("MultiplyRoundedDoublingBySelectedScalarSaturateHigh(<int>, <int>, byte) 1", Sve2.MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Data<int>(3), Data<int>(4), 3));
		Out("MultiplyRoundedDoublingBySelectedScalarSaturateHigh(<long>, <long>, byte) 0", Sve2.MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Data<long>(0), Data<long>(1), 0));
		Out("MultiplyRoundedDoublingBySelectedScalarSaturateHigh(<long>, <long>, byte) 1", Sve2.MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Data<long>(3), Data<long>(4), 1));
		Out("MultiplyRoundedDoublingBySelectedScalarSaturateHigh(<short>, <short>, byte) 0", Sve2.MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Data<short>(0), Data<short>(1), 0));
		Out("MultiplyRoundedDoublingBySelectedScalarSaturateHigh(<short>, <short>, byte) 1", Sve2.MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Data<short>(3), Data<short>(4), 7));
	}

	private static void TestMultiplyRoundedDoublingSaturateAndAddHigh()
	{
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<int>, <int>, <int>) 0", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<int>, <int>, <int>) 1", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<long>, <long>, <long>) 0", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<long>, <long>, <long>) 1", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<short>, <short>, <short>) 0", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyRoundedDoublingSaturateAndAddHigh(<short>, <short>, <short>) 1", Sve2.MultiplyRoundedDoublingSaturateAndAddHigh(Data<short>(3), Data<short>(4), Data<short>(5)));
	}

	private static void TestMultiplyRoundedDoublingSaturateAndSubtractHigh()
	{
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<int>, <int>, <int>) 0", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<int>, <int>, <int>) 1", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<long>, <long>, <long>) 0", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<long>, <long>, <long>) 1", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<short>, <short>, <short>) 0", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyRoundedDoublingSaturateAndSubtractHigh(<short>, <short>, <short>) 1", Sve2.MultiplyRoundedDoublingSaturateAndSubtractHigh(Data<short>(3), Data<short>(4), Data<short>(5)));
	}

	private static void TestMultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh()
	{
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(<int>, <int>, <int>, byte) 0", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Data<int>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(<int>, <int>, <int>, byte) 1", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Data<int>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(<long>, <long>, <long>, byte) 0", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Data<long>(0), Data<long>(1), Data<long>(2), 0));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(<long>, <long>, <long>, byte) 1", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Data<long>(3), Data<long>(4), Data<long>(5), 1));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(<short>, <short>, <short>, byte) 0", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Data<short>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(<short>, <short>, <short>, byte) 1", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh(Data<short>(3), Data<short>(4), Data<short>(5), 7));
	}

	private static void TestMultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh()
	{
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(<int>, <int>, <int>, byte) 0", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Data<int>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(<int>, <int>, <int>, byte) 1", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Data<int>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(<long>, <long>, <long>, byte) 0", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Data<long>(0), Data<long>(1), Data<long>(2), 0));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(<long>, <long>, <long>, byte) 1", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Data<long>(3), Data<long>(4), Data<long>(5), 1));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(<short>, <short>, <short>, byte) 0", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Data<short>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(<short>, <short>, <short>, byte) 1", Sve2.MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh(Data<short>(3), Data<short>(4), Data<short>(5), 7));
	}

	private static void TestMultiplyRoundedDoublingSaturateHigh()
	{
		Out("MultiplyRoundedDoublingSaturateHigh(<int>, <int>) 0", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<int>(0), Data<int>(1)));
		Out("MultiplyRoundedDoublingSaturateHigh(<int>, <int>) 1", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<int>(3), Data<int>(4)));
		Out("MultiplyRoundedDoublingSaturateHigh(<long>, <long>) 0", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<long>(0), Data<long>(1)));
		Out("MultiplyRoundedDoublingSaturateHigh(<long>, <long>) 1", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<long>(3), Data<long>(4)));
		Out("MultiplyRoundedDoublingSaturateHigh(<sbyte>, <sbyte>) 0", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MultiplyRoundedDoublingSaturateHigh(<sbyte>, <sbyte>) 1", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MultiplyRoundedDoublingSaturateHigh(<short>, <short>) 0", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<short>(0), Data<short>(1)));
		Out("MultiplyRoundedDoublingSaturateHigh(<short>, <short>) 1", Sve2.MultiplyRoundedDoublingSaturateHigh(Data<short>(3), Data<short>(4)));
	}

	private static void TestMultiplySubtractBySelectedScalar()
	{
		Out("MultiplySubtractBySelectedScalar(<int>, <int>, <int>, byte) 0", Sve2.MultiplySubtractBySelectedScalar(Data<int>(0), Data<int>(1), Data<int>(2), 0));
		Out("MultiplySubtractBySelectedScalar(<int>, <int>, <int>, byte) 1", Sve2.MultiplySubtractBySelectedScalar(Data<int>(3), Data<int>(4), Data<int>(5), 3));
		Out("MultiplySubtractBySelectedScalar(<long>, <long>, <long>, byte) 0", Sve2.MultiplySubtractBySelectedScalar(Data<long>(0), Data<long>(1), Data<long>(2), 0));
		Out("MultiplySubtractBySelectedScalar(<long>, <long>, <long>, byte) 1", Sve2.MultiplySubtractBySelectedScalar(Data<long>(3), Data<long>(4), Data<long>(5), 1));
		Out("MultiplySubtractBySelectedScalar(<short>, <short>, <short>, byte) 0", Sve2.MultiplySubtractBySelectedScalar(Data<short>(0), Data<short>(1), Data<short>(2), 0));
		Out("MultiplySubtractBySelectedScalar(<short>, <short>, <short>, byte) 1", Sve2.MultiplySubtractBySelectedScalar(Data<short>(3), Data<short>(4), Data<short>(5), 7));
		Out("MultiplySubtractBySelectedScalar(<uint>, <uint>, <uint>, byte) 0", Sve2.MultiplySubtractBySelectedScalar(Data<uint>(0), Data<uint>(1), Data<uint>(2), 0));
		Out("MultiplySubtractBySelectedScalar(<uint>, <uint>, <uint>, byte) 1", Sve2.MultiplySubtractBySelectedScalar(Data<uint>(3), Data<uint>(4), Data<uint>(5), 3));
		Out("MultiplySubtractBySelectedScalar(<ulong>, <ulong>, <ulong>, byte) 0", Sve2.MultiplySubtractBySelectedScalar(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2), 0));
		Out("MultiplySubtractBySelectedScalar(<ulong>, <ulong>, <ulong>, byte) 1", Sve2.MultiplySubtractBySelectedScalar(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5), 1));
		Out("MultiplySubtractBySelectedScalar(<ushort>, <ushort>, <ushort>, byte) 0", Sve2.MultiplySubtractBySelectedScalar(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("MultiplySubtractBySelectedScalar(<ushort>, <ushort>, <ushort>, byte) 1", Sve2.MultiplySubtractBySelectedScalar(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5), 7));
	}

	private static void TestMultiplyWideningEven()
	{
		Out("MultiplyWideningEven(<byte>, <byte>) 0", Sve2.MultiplyWideningEven(Data<byte>(0), Data<byte>(1)));
		Out("MultiplyWideningEven(<byte>, <byte>) 1", Sve2.MultiplyWideningEven(Data<byte>(3), Data<byte>(4)));
		Out("MultiplyWideningEven(<int>, <int>) 0", Sve2.MultiplyWideningEven(Data<int>(0), Data<int>(1)));
		Out("MultiplyWideningEven(<int>, <int>) 1", Sve2.MultiplyWideningEven(Data<int>(3), Data<int>(4)));
		Out("MultiplyWideningEven(<sbyte>, <sbyte>) 0", Sve2.MultiplyWideningEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MultiplyWideningEven(<sbyte>, <sbyte>) 1", Sve2.MultiplyWideningEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MultiplyWideningEven(<short>, <short>) 0", Sve2.MultiplyWideningEven(Data<short>(0), Data<short>(1)));
		Out("MultiplyWideningEven(<short>, <short>) 1", Sve2.MultiplyWideningEven(Data<short>(3), Data<short>(4)));
		Out("MultiplyWideningEven(<uint>, <uint>) 0", Sve2.MultiplyWideningEven(Data<uint>(0), Data<uint>(1)));
		Out("MultiplyWideningEven(<uint>, <uint>) 1", Sve2.MultiplyWideningEven(Data<uint>(3), Data<uint>(4)));
		Out("MultiplyWideningEven(<ushort>, <ushort>) 0", Sve2.MultiplyWideningEven(Data<ushort>(0), Data<ushort>(1)));
		Out("MultiplyWideningEven(<ushort>, <ushort>) 1", Sve2.MultiplyWideningEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestMultiplyWideningEvenAndAdd()
	{
		Out("MultiplyWideningEvenAndAdd(<int>, <short>, <short>) 0", Sve2.MultiplyWideningEvenAndAdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyWideningEvenAndAdd(<int>, <short>, <short>) 1", Sve2.MultiplyWideningEvenAndAdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyWideningEvenAndAdd(<long>, <int>, <int>) 0", Sve2.MultiplyWideningEvenAndAdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyWideningEvenAndAdd(<long>, <int>, <int>) 1", Sve2.MultiplyWideningEvenAndAdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyWideningEvenAndAdd(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyWideningEvenAndAdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyWideningEvenAndAdd(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyWideningEvenAndAdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("MultiplyWideningEvenAndAdd(<uint>, <ushort>, <ushort>) 0", Sve2.MultiplyWideningEvenAndAdd(Data<uint>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("MultiplyWideningEvenAndAdd(<uint>, <ushort>, <ushort>) 1", Sve2.MultiplyWideningEvenAndAdd(Data<uint>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("MultiplyWideningEvenAndAdd(<ulong>, <uint>, <uint>) 0", Sve2.MultiplyWideningEvenAndAdd(Data<ulong>(0), Data<uint>(1), Data<uint>(2)));
		Out("MultiplyWideningEvenAndAdd(<ulong>, <uint>, <uint>) 1", Sve2.MultiplyWideningEvenAndAdd(Data<ulong>(3), Data<uint>(4), Data<uint>(5)));
		Out("MultiplyWideningEvenAndAdd(<ushort>, <byte>, <byte>) 0", Sve2.MultiplyWideningEvenAndAdd(Data<ushort>(0), Data<byte>(1), Data<byte>(2)));
		Out("MultiplyWideningEvenAndAdd(<ushort>, <byte>, <byte>) 1", Sve2.MultiplyWideningEvenAndAdd(Data<ushort>(3), Data<byte>(4), Data<byte>(5)));
	}

	private static void TestMultiplyWideningEvenAndSubtract()
	{
		Out("MultiplyWideningEvenAndSubtract(<int>, <short>, <short>) 0", Sve2.MultiplyWideningEvenAndSubtract(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyWideningEvenAndSubtract(<int>, <short>, <short>) 1", Sve2.MultiplyWideningEvenAndSubtract(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyWideningEvenAndSubtract(<long>, <int>, <int>) 0", Sve2.MultiplyWideningEvenAndSubtract(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyWideningEvenAndSubtract(<long>, <int>, <int>) 1", Sve2.MultiplyWideningEvenAndSubtract(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyWideningEvenAndSubtract(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyWideningEvenAndSubtract(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyWideningEvenAndSubtract(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyWideningEvenAndSubtract(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("MultiplyWideningEvenAndSubtract(<uint>, <ushort>, <ushort>) 0", Sve2.MultiplyWideningEvenAndSubtract(Data<uint>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("MultiplyWideningEvenAndSubtract(<uint>, <ushort>, <ushort>) 1", Sve2.MultiplyWideningEvenAndSubtract(Data<uint>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("MultiplyWideningEvenAndSubtract(<ulong>, <uint>, <uint>) 0", Sve2.MultiplyWideningEvenAndSubtract(Data<ulong>(0), Data<uint>(1), Data<uint>(2)));
		Out("MultiplyWideningEvenAndSubtract(<ulong>, <uint>, <uint>) 1", Sve2.MultiplyWideningEvenAndSubtract(Data<ulong>(3), Data<uint>(4), Data<uint>(5)));
		Out("MultiplyWideningEvenAndSubtract(<ushort>, <byte>, <byte>) 0", Sve2.MultiplyWideningEvenAndSubtract(Data<ushort>(0), Data<byte>(1), Data<byte>(2)));
		Out("MultiplyWideningEvenAndSubtract(<ushort>, <byte>, <byte>) 1", Sve2.MultiplyWideningEvenAndSubtract(Data<ushort>(3), Data<byte>(4), Data<byte>(5)));
	}

	private static void TestMultiplyWideningOdd()
	{
		Out("MultiplyWideningOdd(<byte>, <byte>) 0", Sve2.MultiplyWideningOdd(Data<byte>(0), Data<byte>(1)));
		Out("MultiplyWideningOdd(<byte>, <byte>) 1", Sve2.MultiplyWideningOdd(Data<byte>(3), Data<byte>(4)));
		Out("MultiplyWideningOdd(<int>, <int>) 0", Sve2.MultiplyWideningOdd(Data<int>(0), Data<int>(1)));
		Out("MultiplyWideningOdd(<int>, <int>) 1", Sve2.MultiplyWideningOdd(Data<int>(3), Data<int>(4)));
		Out("MultiplyWideningOdd(<sbyte>, <sbyte>) 0", Sve2.MultiplyWideningOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("MultiplyWideningOdd(<sbyte>, <sbyte>) 1", Sve2.MultiplyWideningOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("MultiplyWideningOdd(<short>, <short>) 0", Sve2.MultiplyWideningOdd(Data<short>(0), Data<short>(1)));
		Out("MultiplyWideningOdd(<short>, <short>) 1", Sve2.MultiplyWideningOdd(Data<short>(3), Data<short>(4)));
		Out("MultiplyWideningOdd(<uint>, <uint>) 0", Sve2.MultiplyWideningOdd(Data<uint>(0), Data<uint>(1)));
		Out("MultiplyWideningOdd(<uint>, <uint>) 1", Sve2.MultiplyWideningOdd(Data<uint>(3), Data<uint>(4)));
		Out("MultiplyWideningOdd(<ushort>, <ushort>) 0", Sve2.MultiplyWideningOdd(Data<ushort>(0), Data<ushort>(1)));
		Out("MultiplyWideningOdd(<ushort>, <ushort>) 1", Sve2.MultiplyWideningOdd(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestMultiplyWideningOddAndAdd()
	{
		Out("MultiplyWideningOddAndAdd(<int>, <short>, <short>) 0", Sve2.MultiplyWideningOddAndAdd(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyWideningOddAndAdd(<int>, <short>, <short>) 1", Sve2.MultiplyWideningOddAndAdd(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyWideningOddAndAdd(<long>, <int>, <int>) 0", Sve2.MultiplyWideningOddAndAdd(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyWideningOddAndAdd(<long>, <int>, <int>) 1", Sve2.MultiplyWideningOddAndAdd(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyWideningOddAndAdd(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyWideningOddAndAdd(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyWideningOddAndAdd(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyWideningOddAndAdd(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("MultiplyWideningOddAndAdd(<uint>, <ushort>, <ushort>) 0", Sve2.MultiplyWideningOddAndAdd(Data<uint>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("MultiplyWideningOddAndAdd(<uint>, <ushort>, <ushort>) 1", Sve2.MultiplyWideningOddAndAdd(Data<uint>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("MultiplyWideningOddAndAdd(<ulong>, <uint>, <uint>) 0", Sve2.MultiplyWideningOddAndAdd(Data<ulong>(0), Data<uint>(1), Data<uint>(2)));
		Out("MultiplyWideningOddAndAdd(<ulong>, <uint>, <uint>) 1", Sve2.MultiplyWideningOddAndAdd(Data<ulong>(3), Data<uint>(4), Data<uint>(5)));
		Out("MultiplyWideningOddAndAdd(<ushort>, <byte>, <byte>) 0", Sve2.MultiplyWideningOddAndAdd(Data<ushort>(0), Data<byte>(1), Data<byte>(2)));
		Out("MultiplyWideningOddAndAdd(<ushort>, <byte>, <byte>) 1", Sve2.MultiplyWideningOddAndAdd(Data<ushort>(3), Data<byte>(4), Data<byte>(5)));
	}

	private static void TestMultiplyWideningOddAndSubtract()
	{
		Out("MultiplyWideningOddAndSubtract(<int>, <short>, <short>) 0", Sve2.MultiplyWideningOddAndSubtract(Data<int>(0), Data<short>(1), Data<short>(2)));
		Out("MultiplyWideningOddAndSubtract(<int>, <short>, <short>) 1", Sve2.MultiplyWideningOddAndSubtract(Data<int>(3), Data<short>(4), Data<short>(5)));
		Out("MultiplyWideningOddAndSubtract(<long>, <int>, <int>) 0", Sve2.MultiplyWideningOddAndSubtract(Data<long>(0), Data<int>(1), Data<int>(2)));
		Out("MultiplyWideningOddAndSubtract(<long>, <int>, <int>) 1", Sve2.MultiplyWideningOddAndSubtract(Data<long>(3), Data<int>(4), Data<int>(5)));
		Out("MultiplyWideningOddAndSubtract(<short>, <sbyte>, <sbyte>) 0", Sve2.MultiplyWideningOddAndSubtract(Data<short>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("MultiplyWideningOddAndSubtract(<short>, <sbyte>, <sbyte>) 1", Sve2.MultiplyWideningOddAndSubtract(Data<short>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("MultiplyWideningOddAndSubtract(<uint>, <ushort>, <ushort>) 0", Sve2.MultiplyWideningOddAndSubtract(Data<uint>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("MultiplyWideningOddAndSubtract(<uint>, <ushort>, <ushort>) 1", Sve2.MultiplyWideningOddAndSubtract(Data<uint>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("MultiplyWideningOddAndSubtract(<ulong>, <uint>, <uint>) 0", Sve2.MultiplyWideningOddAndSubtract(Data<ulong>(0), Data<uint>(1), Data<uint>(2)));
		Out("MultiplyWideningOddAndSubtract(<ulong>, <uint>, <uint>) 1", Sve2.MultiplyWideningOddAndSubtract(Data<ulong>(3), Data<uint>(4), Data<uint>(5)));
		Out("MultiplyWideningOddAndSubtract(<ushort>, <byte>, <byte>) 0", Sve2.MultiplyWideningOddAndSubtract(Data<ushort>(0), Data<byte>(1), Data<byte>(2)));
		Out("MultiplyWideningOddAndSubtract(<ushort>, <byte>, <byte>) 1", Sve2.MultiplyWideningOddAndSubtract(Data<ushort>(3), Data<byte>(4), Data<byte>(5)));
	}

	private static void TestNegateSaturate()
	{
		Out("NegateSaturate(<int>) 0", Sve2.NegateSaturate(Data<int>(0)));
		Out("NegateSaturate(<int>) 1", Sve2.NegateSaturate(Data<int>(3)));
		Out("NegateSaturate(<long>) 0", Sve2.NegateSaturate(Data<long>(0)));
		Out("NegateSaturate(<long>) 1", Sve2.NegateSaturate(Data<long>(3)));
		Out("NegateSaturate(<sbyte>) 0", Sve2.NegateSaturate(Data<sbyte>(0)));
		Out("NegateSaturate(<sbyte>) 1", Sve2.NegateSaturate(Data<sbyte>(3)));
		Out("NegateSaturate(<short>) 0", Sve2.NegateSaturate(Data<short>(0)));
		Out("NegateSaturate(<short>) 1", Sve2.NegateSaturate(Data<short>(3)));
	}

	private static void TestNoMatch()
	{
		Out("NoMatch(<byte>, <byte>, <byte>) 0", Sve2.NoMatch(Mask<byte>(0), Data<byte>(1), Data<byte>(1)));
		Out("NoMatch(<byte>, <byte>, <byte>) 1", Sve2.NoMatch(Mask<byte>(1), Data<byte>(1), Data<byte>(2)));
		Out("NoMatch(<byte>, <byte>, <byte>) 2", Sve2.NoMatch(Mask<byte>(2), Sve.ConditionalSelect(Mask<byte>(2), Data<byte>(1), Data<byte>(2)), Data<byte>(1)));
		Out("NoMatch(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.NoMatch(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(1)));
		Out("NoMatch(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.NoMatch(Mask<sbyte>(1), Data<sbyte>(1), Data<sbyte>(2)));
		Out("NoMatch(<sbyte>, <sbyte>, <sbyte>) 2", Sve2.NoMatch(Mask<sbyte>(2), Sve.ConditionalSelect(Mask<sbyte>(2), Data<sbyte>(1), Data<sbyte>(2)), Data<sbyte>(1)));
		Out("NoMatch(<short>, <short>, <short>) 0", Sve2.NoMatch(Mask<short>(0), Data<short>(1), Data<short>(1)));
		Out("NoMatch(<short>, <short>, <short>) 1", Sve2.NoMatch(Mask<short>(1), Data<short>(1), Data<short>(2)));
		Out("NoMatch(<short>, <short>, <short>) 2", Sve2.NoMatch(Mask<short>(2), Sve.ConditionalSelect(Mask<short>(2), Data<short>(1), Data<short>(2)), Data<short>(1)));
		Out("NoMatch(<ushort>, <ushort>, <ushort>) 0", Sve2.NoMatch(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(1)));
		Out("NoMatch(<ushort>, <ushort>, <ushort>) 1", Sve2.NoMatch(Mask<ushort>(1), Data<ushort>(1), Data<ushort>(2)));
		Out("NoMatch(<ushort>, <ushort>, <ushort>) 2", Sve2.NoMatch(Mask<ushort>(2), Sve.ConditionalSelect(Mask<ushort>(2), Data<ushort>(1), Data<ushort>(2)), Data<ushort>(1)));
	}

	private static void TestPolynomialMultiply()
	{
		Out("PolynomialMultiply(<byte>, <byte>) 0", Sve2.PolynomialMultiply(Data<byte>(0), Data<byte>(1)));
		Out("PolynomialMultiply(<byte>, <byte>) 1", Sve2.PolynomialMultiply(Data<byte>(3), Data<byte>(4)));
		Out("PolynomialMultiply(<sbyte>, <sbyte>) 0", Sve2.PolynomialMultiply(Data<sbyte>(0), Data<sbyte>(1)));
		Out("PolynomialMultiply(<sbyte>, <sbyte>) 1", Sve2.PolynomialMultiply(Data<sbyte>(3), Data<sbyte>(4)));
	}

	private static void TestPolynomialMultiplyWideningEven()
	{
		Out("PolynomialMultiplyWideningEven(<byte>, <byte>) 0", Sve2.PolynomialMultiplyWideningEven(Data<byte>(0), Data<byte>(1)));
		Out("PolynomialMultiplyWideningEven(<byte>, <byte>) 1", Sve2.PolynomialMultiplyWideningEven(Data<byte>(3), Data<byte>(4)));
		Out("PolynomialMultiplyWideningEven(<uint>, <uint>) 0", Sve2.PolynomialMultiplyWideningEven(Data<uint>(0), Data<uint>(1)));
		Out("PolynomialMultiplyWideningEven(<uint>, <uint>) 1", Sve2.PolynomialMultiplyWideningEven(Data<uint>(3), Data<uint>(4)));
	}

	private static void TestPolynomialMultiplyWideningOdd()
	{
		Out("PolynomialMultiplyWideningOdd(<byte>, <byte>) 0", Sve2.PolynomialMultiplyWideningOdd(Data<byte>(0), Data<byte>(1)));
		Out("PolynomialMultiplyWideningOdd(<byte>, <byte>) 1", Sve2.PolynomialMultiplyWideningOdd(Data<byte>(3), Data<byte>(4)));
		Out("PolynomialMultiplyWideningOdd(<uint>, <uint>) 0", Sve2.PolynomialMultiplyWideningOdd(Data<uint>(0), Data<uint>(1)));
		Out("PolynomialMultiplyWideningOdd(<uint>, <uint>) 1", Sve2.PolynomialMultiplyWideningOdd(Data<uint>(3), Data<uint>(4)));
	}

	private static void TestReciprocalEstimate()
	{
		Out("ReciprocalEstimate(<uint>) 0", Sve2.ReciprocalEstimate(Data<uint>(0)));
		Out("ReciprocalEstimate(<uint>) 1", Sve2.ReciprocalEstimate(Data<uint>(3)));
	}

	private static void TestReciprocalSqrtEstimate()
	{
		Out("ReciprocalSqrtEstimate(<uint>) 0", Sve2.ReciprocalSqrtEstimate(Data<uint>(0)));
		Out("ReciprocalSqrtEstimate(<uint>) 1", Sve2.ReciprocalSqrtEstimate(Data<uint>(3)));
	}

	private static void TestSaturatingExtractNarrowingLower()
	{
		Out("SaturatingExtractNarrowingLower(<int>) 0", Sve2.SaturatingExtractNarrowingLower(Data<int>(0)));
		Out("SaturatingExtractNarrowingLower(<int>) 1", Sve2.SaturatingExtractNarrowingLower(Data<int>(3)));
		Out("SaturatingExtractNarrowingLower(<long>) 0", Sve2.SaturatingExtractNarrowingLower(Data<long>(0)));
		Out("SaturatingExtractNarrowingLower(<long>) 1", Sve2.SaturatingExtractNarrowingLower(Data<long>(3)));
		Out("SaturatingExtractNarrowingLower(<short>) 0", Sve2.SaturatingExtractNarrowingLower(Data<short>(0)));
		Out("SaturatingExtractNarrowingLower(<short>) 1", Sve2.SaturatingExtractNarrowingLower(Data<short>(3)));
		Out("SaturatingExtractNarrowingLower(<uint>) 0", Sve2.SaturatingExtractNarrowingLower(Data<uint>(0)));
		Out("SaturatingExtractNarrowingLower(<uint>) 1", Sve2.SaturatingExtractNarrowingLower(Data<uint>(3)));
		Out("SaturatingExtractNarrowingLower(<ulong>) 0", Sve2.SaturatingExtractNarrowingLower(Data<ulong>(0)));
		Out("SaturatingExtractNarrowingLower(<ulong>) 1", Sve2.SaturatingExtractNarrowingLower(Data<ulong>(3)));
		Out("SaturatingExtractNarrowingLower(<ushort>) 0", Sve2.SaturatingExtractNarrowingLower(Data<ushort>(0)));
		Out("SaturatingExtractNarrowingLower(<ushort>) 1", Sve2.SaturatingExtractNarrowingLower(Data<ushort>(3)));
	}

	private static void TestSaturatingExtractNarrowingUpper()
	{
		Out("SaturatingExtractNarrowingUpper(<byte>, <ushort>) 0", Sve2.SaturatingExtractNarrowingUpper(Data<byte>(0), Data<ushort>(1)));
		Out("SaturatingExtractNarrowingUpper(<byte>, <ushort>) 1", Sve2.SaturatingExtractNarrowingUpper(Data<byte>(3), Data<ushort>(4)));
		Out("SaturatingExtractNarrowingUpper(<int>, <long>) 0", Sve2.SaturatingExtractNarrowingUpper(Data<int>(0), Data<long>(1)));
		Out("SaturatingExtractNarrowingUpper(<int>, <long>) 1", Sve2.SaturatingExtractNarrowingUpper(Data<int>(3), Data<long>(4)));
		Out("SaturatingExtractNarrowingUpper(<sbyte>, <short>) 0", Sve2.SaturatingExtractNarrowingUpper(Data<sbyte>(0), Data<short>(1)));
		Out("SaturatingExtractNarrowingUpper(<sbyte>, <short>) 1", Sve2.SaturatingExtractNarrowingUpper(Data<sbyte>(3), Data<short>(4)));
		Out("SaturatingExtractNarrowingUpper(<short>, <int>) 0", Sve2.SaturatingExtractNarrowingUpper(Data<short>(0), Data<int>(1)));
		Out("SaturatingExtractNarrowingUpper(<short>, <int>) 1", Sve2.SaturatingExtractNarrowingUpper(Data<short>(3), Data<int>(4)));
		Out("SaturatingExtractNarrowingUpper(<uint>, <ulong>) 0", Sve2.SaturatingExtractNarrowingUpper(Data<uint>(0), Data<ulong>(1)));
		Out("SaturatingExtractNarrowingUpper(<uint>, <ulong>) 1", Sve2.SaturatingExtractNarrowingUpper(Data<uint>(3), Data<ulong>(4)));
		Out("SaturatingExtractNarrowingUpper(<ushort>, <uint>) 0", Sve2.SaturatingExtractNarrowingUpper(Data<ushort>(0), Data<uint>(1)));
		Out("SaturatingExtractNarrowingUpper(<ushort>, <uint>) 1", Sve2.SaturatingExtractNarrowingUpper(Data<ushort>(3), Data<uint>(4)));
	}

	private static void TestSaturatingExtractUnsignedNarrowingLower()
	{
		Out("SaturatingExtractUnsignedNarrowingLower(<int>) 0", Sve2.SaturatingExtractUnsignedNarrowingLower(Data<int>(0)));
		Out("SaturatingExtractUnsignedNarrowingLower(<int>) 1", Sve2.SaturatingExtractUnsignedNarrowingLower(Data<int>(3)));
		Out("SaturatingExtractUnsignedNarrowingLower(<long>) 0", Sve2.SaturatingExtractUnsignedNarrowingLower(Data<long>(0)));
		Out("SaturatingExtractUnsignedNarrowingLower(<long>) 1", Sve2.SaturatingExtractUnsignedNarrowingLower(Data<long>(3)));
		Out("SaturatingExtractUnsignedNarrowingLower(<short>) 0", Sve2.SaturatingExtractUnsignedNarrowingLower(Data<short>(0)));
		Out("SaturatingExtractUnsignedNarrowingLower(<short>) 1", Sve2.SaturatingExtractUnsignedNarrowingLower(Data<short>(3)));
	}

	private static void TestSaturatingExtractUnsignedNarrowingUpper()
	{
		Out("SaturatingExtractUnsignedNarrowingUpper(<byte>, <short>) 0", Sve2.SaturatingExtractUnsignedNarrowingUpper(Data<byte>(0), Data<short>(1)));
		Out("SaturatingExtractUnsignedNarrowingUpper(<byte>, <short>) 1", Sve2.SaturatingExtractUnsignedNarrowingUpper(Data<byte>(3), Data<short>(4)));
		Out("SaturatingExtractUnsignedNarrowingUpper(<uint>, <long>) 0", Sve2.SaturatingExtractUnsignedNarrowingUpper(Data<uint>(0), Data<long>(1)));
		Out("SaturatingExtractUnsignedNarrowingUpper(<uint>, <long>) 1", Sve2.SaturatingExtractUnsignedNarrowingUpper(Data<uint>(3), Data<long>(4)));
		Out("SaturatingExtractUnsignedNarrowingUpper(<ushort>, <int>) 0", Sve2.SaturatingExtractUnsignedNarrowingUpper(Data<ushort>(0), Data<int>(1)));
		Out("SaturatingExtractUnsignedNarrowingUpper(<ushort>, <int>) 1", Sve2.SaturatingExtractUnsignedNarrowingUpper(Data<ushort>(3), Data<int>(4)));
	}

	private static void TestScatter16BitNarrowingNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter16BitNarrowingNonTemporal(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter16BitNarrowingNonTemporal(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<long>(0), (short*)buffer, Indices<long>(0), Data<long>(3));
		Memory("Scatter16BitNarrowingNonTemporal(<long>, short*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<long>(1), (short*)buffer, Indices<long>(1), Data<long>(6));
		Memory("Scatter16BitNarrowingNonTemporal(<long>, short*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<long>(0), (short*)buffer, Indices<ulong>(0), Data<long>(3));
		Memory("Scatter16BitNarrowingNonTemporal(<long>, short*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<long>(1), (short*)buffer, Indices<ulong>(1), Data<long>(6));
		Memory("Scatter16BitNarrowingNonTemporal(<long>, short*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter16BitNarrowingNonTemporal(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter16BitNarrowingNonTemporal(<ulong>, <ulong>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<ulong>(0), (ushort*)buffer, Indices<long>(0), Data<ulong>(3));
		Memory("Scatter16BitNarrowingNonTemporal(<ulong>, ushort*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<ulong>(1), (ushort*)buffer, Indices<long>(1), Data<ulong>(6));
		Memory("Scatter16BitNarrowingNonTemporal(<ulong>, ushort*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<ulong>(0), (ushort*)buffer, Indices<ulong>(0), Data<ulong>(3));
		Memory("Scatter16BitNarrowingNonTemporal(<ulong>, ushort*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitNarrowingNonTemporal(Mask<ulong>(1), (ushort*)buffer, Indices<ulong>(1), Data<ulong>(6));
		Memory("Scatter16BitNarrowingNonTemporal(<ulong>, ushort*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter16BitWithByteOffsetsNarrowingNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<int>(0), (short*)buffer, Offsets<uint>(0), Data<int>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<int>, short*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<int>(1), (short*)buffer, Offsets<uint>(1), Data<int>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<int>, short*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(0), (short*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<long>, short*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(1), (short*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<long>, short*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(0), (short*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<long>, short*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(1), (short*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<long>, short*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<uint>(0), (ushort*)buffer, Offsets<uint>(0), Data<uint>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<uint>, ushort*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<uint>(1), (ushort*)buffer, Offsets<uint>(1), Data<uint>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<uint>, ushort*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(0), (ushort*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<ulong>, ushort*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(1), (ushort*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<ulong>, ushort*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(0), (ushort*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<ulong>, ushort*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter16BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(1), (ushort*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowingNonTemporal(<ulong>, ushort*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter32BitNarrowingNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter32BitNarrowingNonTemporal(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter32BitNarrowingNonTemporal(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<long>(0), (int*)buffer, Indices<long>(0), Data<long>(3));
		Memory("Scatter32BitNarrowingNonTemporal(<long>, int*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<long>(1), (int*)buffer, Indices<long>(1), Data<long>(6));
		Memory("Scatter32BitNarrowingNonTemporal(<long>, int*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<long>(0), (int*)buffer, Indices<ulong>(0), Data<long>(3));
		Memory("Scatter32BitNarrowingNonTemporal(<long>, int*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<long>(1), (int*)buffer, Indices<ulong>(1), Data<long>(6));
		Memory("Scatter32BitNarrowingNonTemporal(<long>, int*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter32BitNarrowingNonTemporal(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter32BitNarrowingNonTemporal(<ulong>, <ulong>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<ulong>(0), (uint*)buffer, Indices<long>(0), Data<ulong>(3));
		Memory("Scatter32BitNarrowingNonTemporal(<ulong>, uint*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<ulong>(1), (uint*)buffer, Indices<long>(1), Data<ulong>(6));
		Memory("Scatter32BitNarrowingNonTemporal(<ulong>, uint*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<ulong>(0), (uint*)buffer, Indices<ulong>(0), Data<ulong>(3));
		Memory("Scatter32BitNarrowingNonTemporal(<ulong>, uint*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitNarrowingNonTemporal(Mask<ulong>(1), (uint*)buffer, Indices<ulong>(1), Data<ulong>(6));
		Memory("Scatter32BitNarrowingNonTemporal(<ulong>, uint*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter32BitWithByteOffsetsNarrowingNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(0), (int*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<long>, int*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(1), (int*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<long>, int*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(0), (int*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<long>, int*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(1), (int*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<long>, int*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(0), (uint*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<ulong>, uint*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(1), (uint*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<ulong>, uint*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(0), (uint*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<ulong>, uint*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter32BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(1), (uint*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowingNonTemporal(<ulong>, uint*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter8BitNarrowingNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.Scatter8BitNarrowingNonTemporal(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter8BitNarrowingNonTemporal(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitNarrowingNonTemporal(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter8BitNarrowingNonTemporal(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter8BitNarrowingNonTemporal(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter8BitNarrowingNonTemporal(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitNarrowingNonTemporal(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter8BitNarrowingNonTemporal(<ulong>, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter8BitWithByteOffsetsNarrowingNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<int>(0), (sbyte*)buffer, Offsets<uint>(0), Data<int>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<int>, sbyte*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<int>(1), (sbyte*)buffer, Offsets<uint>(1), Data<int>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<int>, sbyte*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(0), (sbyte*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<long>, sbyte*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(1), (sbyte*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<long>, sbyte*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(0), (sbyte*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<long>, sbyte*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<long>(1), (sbyte*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<long>, sbyte*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<uint>(0), (byte*)buffer, Offsets<uint>(0), Data<uint>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<uint>, byte*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<uint>(1), (byte*)buffer, Offsets<uint>(1), Data<uint>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<uint>, byte*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(0), (byte*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<ulong>, byte*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(1), (byte*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<ulong>, byte*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(0), (byte*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<ulong>, byte*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.Scatter8BitWithByteOffsetsNarrowingNonTemporal(Mask<ulong>(1), (byte*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowingNonTemporal(<ulong>, byte*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatterNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<double>(0), Addresses(buffer, 0), Data<double>(2));
		Memory("ScatterNonTemporal(<double>, <ulong>, <double>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<double>(1), Addresses(buffer, 1), Data<double>(5));
		Memory("ScatterNonTemporal(<double>, <ulong>, <double>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<double>(0), (double*)buffer, Indices<long>(0), Data<double>(3));
		Memory("ScatterNonTemporal(<double>, double*, <long>, <double>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<double>(1), (double*)buffer, Indices<long>(1), Data<double>(6));
		Memory("ScatterNonTemporal(<double>, double*, <long>, <double>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<double>(0), (double*)buffer, Indices<ulong>(0), Data<double>(3));
		Memory("ScatterNonTemporal(<double>, double*, <ulong>, <double>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<double>(1), (double*)buffer, Indices<ulong>(1), Data<double>(6));
		Memory("ScatterNonTemporal(<double>, double*, <ulong>, <double>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("ScatterNonTemporal(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("ScatterNonTemporal(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<long>(0), (long*)buffer, Indices<long>(0), Data<long>(3));
		Memory("ScatterNonTemporal(<long>, long*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<long>(1), (long*)buffer, Indices<long>(1), Data<long>(6));
		Memory("ScatterNonTemporal(<long>, long*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<long>(0), (long*)buffer, Indices<ulong>(0), Data<long>(3));
		Memory("ScatterNonTemporal(<long>, long*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<long>(1), (long*)buffer, Indices<ulong>(1), Data<long>(6));
		Memory("ScatterNonTemporal(<long>, long*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("ScatterNonTemporal(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("ScatterNonTemporal(<ulong>, <ulong>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<ulong>(0), (ulong*)buffer, Indices<long>(0), Data<ulong>(3));
		Memory("ScatterNonTemporal(<ulong>, ulong*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<ulong>(1), (ulong*)buffer, Indices<long>(1), Data<ulong>(6));
		Memory("ScatterNonTemporal(<ulong>, ulong*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<ulong>(0), (ulong*)buffer, Indices<ulong>(0), Data<ulong>(3));
		Memory("ScatterNonTemporal(<ulong>, ulong*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterNonTemporal(Mask<ulong>(1), (ulong*)buffer, Indices<ulong>(1), Data<ulong>(6));
		Memory("ScatterNonTemporal(<ulong>, ulong*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatterWithByteOffsetsNonTemporal()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<double>(0), (double*)buffer, Offsets<long>(0), Data<double>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<double>, double*, <long>, <double>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<double>(1), (double*)buffer, Offsets<long>(1), Data<double>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<double>, double*, <long>, <double>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<double>(0), (double*)buffer, Offsets<ulong>(0), Data<double>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<double>, double*, <ulong>, <double>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<double>(1), (double*)buffer, Offsets<ulong>(1), Data<double>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<double>, double*, <ulong>, <double>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<float>(0), (float*)buffer, Offsets<uint>(0), Data<float>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<float>, float*, <uint>, <float>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<float>(1), (float*)buffer, Offsets<uint>(1), Data<float>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<float>, float*, <uint>, <float>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<int>(0), (int*)buffer, Offsets<uint>(0), Data<int>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<int>, int*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<int>(1), (int*)buffer, Offsets<uint>(1), Data<int>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<int>, int*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<long>(0), (long*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<long>, long*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<long>(1), (long*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<long>, long*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<long>(0), (long*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<long>, long*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<long>(1), (long*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<long>, long*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<uint>(0), (uint*)buffer, Offsets<uint>(0), Data<uint>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<uint>, uint*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<uint>(1), (uint*)buffer, Offsets<uint>(1), Data<uint>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<uint>, uint*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<ulong>(0), (ulong*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<ulong>, ulong*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<ulong>(1), (ulong*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<ulong>, ulong*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<ulong>(0), (ulong*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("ScatterWithByteOffsetsNonTemporal(<ulong>, ulong*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve2.ScatterWithByteOffsetsNonTemporal(Mask<ulong>(1), (ulong*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("ScatterWithByteOffsetsNonTemporal(<ulong>, ulong*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestShiftArithmeticRounded()
	{
		Out("ShiftArithmeticRounded(<int>, <int>) 0", Sve2.ShiftArithmeticRounded(Data<int>(0), Shifts<int>(0)));
		Out("ShiftArithmeticRounded(<int>, <int>) 1", Sve2.ShiftArithmeticRounded(Data<int>(3), Shifts<int>(1)));
		Out("ShiftArithmeticRounded(<long>, <long>) 0", Sve2.ShiftArithmeticRounded(Data<long>(0), Shifts<long>(0)));
		Out("ShiftArithmeticRounded(<long>, <long>) 1", Sve2.ShiftArithmeticRounded(Data<long>(3), Shifts<long>(1)));
		Out("ShiftArithmeticRounded(<sbyte>, <sbyte>) 0", Sve2.ShiftArithmeticRounded(Data<sbyte>(0), Shifts<sbyte>(0)));
		Out("ShiftArithmeticRounded(<sbyte>, <sbyte>) 1", Sve2.ShiftArithmeticRounded(Data<sbyte>(3), Shifts<sbyte>(1)));
		Out("ShiftArithmeticRounded(<short>, <short>) 0", Sve2.ShiftArithmeticRounded(Data<short>(0), Shifts<short>(0)));
		Out("ShiftArithmeticRounded(<short>, <short>) 1", Sve2.ShiftArithmeticRounded(Data<short>(3), Shifts<short>(1)));
	}

	private static void TestShiftArithmeticRoundedSaturate()
	{
		Out("ShiftArithmeticRoundedSaturate(<int>, <int>) 0", Sve2.ShiftArithmeticRoundedSaturate(Data<int>(0), Shifts<int>(0)));
		Out("ShiftArithmeticRoundedSaturate(<int>, <int>) 1", Sve2.ShiftArithmeticRoundedSaturate(Data<int>(3), Shifts<int>(1)));
		Out("ShiftArithmeticRoundedSaturate(<long>, <long>) 0", Sve2.ShiftArithmeticRoundedSaturate(Data<long>(0), Shifts<long>(0)));
		Out("ShiftArithmeticRoundedSaturate(<long>, <long>) 1", Sve2.ShiftArithmeticRoundedSaturate(Data<long>(3), Shifts<long>(1)));
		Out("ShiftArithmeticRoundedSaturate(<sbyte>, <sbyte>) 0", Sve2.ShiftArithmeticRoundedSaturate(Data<sbyte>(0), Shifts<sbyte>(0)));
		Out("ShiftArithmeticRoundedSaturate(<sbyte>, <sbyte>) 1", Sve2.ShiftArithmeticRoundedSaturate(Data<sbyte>(3), Shifts<sbyte>(1)));
		Out("ShiftArithmeticRoundedSaturate(<short>, <short>) 0", Sve2.ShiftArithmeticRoundedSaturate(Data<short>(0), Shifts<short>(0)));
		Out("ShiftArithmeticRoundedSaturate(<short>, <short>) 1", Sve2.ShiftArithmeticRoundedSaturate(Data<short>(3), Shifts<short>(1)));
	}

	private static void TestShiftArithmeticSaturate()
	{
		Out("ShiftArithmeticSaturate(<int>, <int>) 0", Sve2.ShiftArithmeticSaturate(Data<int>(0), Shifts<int>(0)));
		Out("ShiftArithmeticSaturate(<int>, <int>) 1", Sve2.ShiftArithmeticSaturate(Data<int>(3), Shifts<int>(1)));
		Out("ShiftArithmeticSaturate(<long>, <long>) 0", Sve2.ShiftArithmeticSaturate(Data<long>(0), Shifts<long>(0)));
		Out("ShiftArithmeticSaturate(<long>, <long>) 1", Sve2.ShiftArithmeticSaturate(Data<long>(3), Shifts<long>(1)));
		Out("ShiftArithmeticSaturate(<sbyte>, <sbyte>) 0", Sve2.ShiftArithmeticSaturate(Data<sbyte>(0), Shifts<sbyte>(0)));
		Out("ShiftArithmeticSaturate(<sbyte>, <sbyte>) 1", Sve2.ShiftArithmeticSaturate(Data<sbyte>(3), Shifts<sbyte>(1)));
		Out("ShiftArithmeticSaturate(<short>, <short>) 0", Sve2.ShiftArithmeticSaturate(Data<short>(0), Shifts<short>(0)));
		Out("ShiftArithmeticSaturate(<short>, <short>) 1", Sve2.ShiftArithmeticSaturate(Data<short>(3), Shifts<short>(1)));
	}

	private static void TestShiftLeftAndInsert()
	{
		Out("ShiftLeftAndInsert(<byte>, <byte>, byte) 0", Sve2.ShiftLeftAndInsert(Data<byte>(0), Data<byte>(1), 0));
		Out("ShiftLeftAndInsert(<byte>, <byte>, byte) 1", Sve2.ShiftLeftAndInsert(Data<byte>(3), Data<byte>(4), 7));
		Out("ShiftLeftAndInsert(<int>, <int>, byte) 0", Sve2.ShiftLeftAndInsert(Data<int>(0), Data<int>(1), 0));
		Out("ShiftLeftAndInsert(<int>, <int>, byte) 1", Sve2.ShiftLeftAndInsert(Data<int>(3), Data<int>(4), 31));
		Out("ShiftLeftAndInsert(<long>, <long>, byte) 0", Sve2.ShiftLeftAndInsert(Data<long>(0), Data<long>(1), 0));
		Out("ShiftLeftAndInsert(<long>, <long>, byte) 1", Sve2.ShiftLeftAndInsert(Data<long>(3), Data<long>(4), 63));
		Out("ShiftLeftAndInsert(<sbyte>, <sbyte>, byte) 0", Sve2.ShiftLeftAndInsert(Data<sbyte>(0), Data<sbyte>(1), 0));
		Out("ShiftLeftAndInsert(<sbyte>, <sbyte>, byte) 1", Sve2.ShiftLeftAndInsert(Data<sbyte>(3), Data<sbyte>(4), 7));
		Out("ShiftLeftAndInsert(<short>, <short>, byte) 0", Sve2.ShiftLeftAndInsert(Data<short>(0), Data<short>(1), 0));
		Out("ShiftLeftAndInsert(<short>, <short>, byte) 1", Sve2.ShiftLeftAndInsert(Data<short>(3), Data<short>(4), 15));
		Out("ShiftLeftAndInsert(<uint>, <uint>, byte) 0", Sve2.ShiftLeftAndInsert(Data<uint>(0), Data<uint>(1), 0));
		Out("ShiftLeftAndInsert(<uint>, <uint>, byte) 1", Sve2.ShiftLeftAndInsert(Data<uint>(3), Data<uint>(4), 31));
		Out("ShiftLeftAndInsert(<ulong>, <ulong>, byte) 0", Sve2.ShiftLeftAndInsert(Data<ulong>(0), Data<ulong>(1), 0));
		Out("ShiftLeftAndInsert(<ulong>, <ulong>, byte) 1", Sve2.ShiftLeftAndInsert(Data<ulong>(3), Data<ulong>(4), 63));
		Out("ShiftLeftAndInsert(<ushort>, <ushort>, byte) 0", Sve2.ShiftLeftAndInsert(Data<ushort>(0), Data<ushort>(1), 0));
		Out("ShiftLeftAndInsert(<ushort>, <ushort>, byte) 1", Sve2.ShiftLeftAndInsert(Data<ushort>(3), Data<ushort>(4), 15));
	}

	private static void TestShiftLeftLogicalSaturate()
	{
		Out("ShiftLeftLogicalSaturate(<byte>, <sbyte>) 0", Sve2.ShiftLeftLogicalSaturate(Data<byte>(0), Shifts<sbyte>(0)));
		Out("ShiftLeftLogicalSaturate(<byte>, <sbyte>) 1", Sve2.ShiftLeftLogicalSaturate(Data<byte>(3), Shifts<sbyte>(1)));
		Out("ShiftLeftLogicalSaturate(<uint>, <int>) 0", Sve2.ShiftLeftLogicalSaturate(Data<uint>(0), Shifts<int>(0)));
		Out("ShiftLeftLogicalSaturate(<uint>, <int>) 1", Sve2.ShiftLeftLogicalSaturate(Data<uint>(3), Shifts<int>(1)));
		Out("ShiftLeftLogicalSaturate(<ulong>, <long>) 0", Sve2.ShiftLeftLogicalSaturate(Data<ulong>(0), Shifts<long>(0)));
		Out("ShiftLeftLogicalSaturate(<ulong>, <long>) 1", Sve2.ShiftLeftLogicalSaturate(Data<ulong>(3), Shifts<long>(1)));
		Out("ShiftLeftLogicalSaturate(<ushort>, <short>) 0", Sve2.ShiftLeftLogicalSaturate(Data<ushort>(0), Shifts<short>(0)));
		Out("ShiftLeftLogicalSaturate(<ushort>, <short>) 1", Sve2.ShiftLeftLogicalSaturate(Data<ushort>(3), Shifts<short>(1)));
	}

	private static void TestShiftLeftLogicalSaturateUnsigned()
	{
		Out("ShiftLeftLogicalSaturateUnsigned(<int>, byte) 0", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<int>(0), 0));
		Out("ShiftLeftLogicalSaturateUnsigned(<int>, byte) 1", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<int>(3), 31));
		Out("ShiftLeftLogicalSaturateUnsigned(<long>, byte) 0", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<long>(0), 0));
		Out("ShiftLeftLogicalSaturateUnsigned(<long>, byte) 1", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<long>(3), 63));
		Out("ShiftLeftLogicalSaturateUnsigned(<sbyte>, byte) 0", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<sbyte>(0), 0));
		Out("ShiftLeftLogicalSaturateUnsigned(<sbyte>, byte) 1", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<sbyte>(3), 7));
		Out("ShiftLeftLogicalSaturateUnsigned(<short>, byte) 0", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<short>(0), 0));
		Out("ShiftLeftLogicalSaturateUnsigned(<short>, byte) 1", Sve2.ShiftLeftLogicalSaturateUnsigned(Data<short>(3), 15));
	}

	private static void TestShiftLeftLogicalWideningEven()
	{
		Out("ShiftLeftLogicalWideningEven(<byte>, byte) 0", Sve2.ShiftLeftLogicalWideningEven(Data<byte>(0), 0));
		Out("ShiftLeftLogicalWideningEven(<byte>, byte) 1", Sve2.ShiftLeftLogicalWideningEven(Data<byte>(3), 7));
		Out("ShiftLeftLogicalWideningEven(<int>, byte) 0", Sve2.ShiftLeftLogicalWideningEven(Data<int>(0), 0));
		Out("ShiftLeftLogicalWideningEven(<int>, byte) 1", Sve2.ShiftLeftLogicalWideningEven(Data<int>(3), 31));
		Out("ShiftLeftLogicalWideningEven(<sbyte>, byte) 0", Sve2.ShiftLeftLogicalWideningEven(Data<sbyte>(0), 0));
		Out("ShiftLeftLogicalWideningEven(<sbyte>, byte) 1", Sve2.ShiftLeftLogicalWideningEven(Data<sbyte>(3), 7));
		Out("ShiftLeftLogicalWideningEven(<short>, byte) 0", Sve2.ShiftLeftLogicalWideningEven(Data<short>(0), 0));
		Out("ShiftLeftLogicalWideningEven(<short>, byte) 1", Sve2.ShiftLeftLogicalWideningEven(Data<short>(3), 15));
		Out("ShiftLeftLogicalWideningEven(<uint>, byte) 0", Sve2.ShiftLeftLogicalWideningEven(Data<uint>(0), 0));
		Out("ShiftLeftLogicalWideningEven(<uint>, byte) 1", Sve2.ShiftLeftLogicalWideningEven(Data<uint>(3), 31));
		Out("ShiftLeftLogicalWideningEven(<ushort>, byte) 0", Sve2.ShiftLeftLogicalWideningEven(Data<ushort>(0), 0));
		Out("ShiftLeftLogicalWideningEven(<ushort>, byte) 1", Sve2.ShiftLeftLogicalWideningEven(Data<ushort>(3), 15));
	}

	private static void TestShiftLeftLogicalWideningOdd()
	{
		Out("ShiftLeftLogicalWideningOdd(<byte>, byte) 0", Sve2.ShiftLeftLogicalWideningOdd(Data<byte>(0), 0));
		Out("ShiftLeftLogicalWideningOdd(<byte>, byte) 1", Sve2.ShiftLeftLogicalWideningOdd(Data<byte>(3), 7));
		Out("ShiftLeftLogicalWideningOdd(<int>, byte) 0", Sve2.ShiftLeftLogicalWideningOdd(Data<int>(0), 0));
		Out("ShiftLeftLogicalWideningOdd(<int>, byte) 1", Sve2.ShiftLeftLogicalWideningOdd(Data<int>(3), 31));
		Out("ShiftLeftLogicalWideningOdd(<sbyte>, byte) 0", Sve2.ShiftLeftLogicalWideningOdd(Data<sbyte>(0), 0));
		Out("ShiftLeftLogicalWideningOdd(<sbyte>, byte) 1", Sve2.ShiftLeftLogicalWideningOdd(Data<sbyte>(3), 7));
		Out("ShiftLeftLogicalWideningOdd(<short>, byte) 0", Sve2.ShiftLeftLogicalWideningOdd(Data<short>(0), 0));
		Out("ShiftLeftLogicalWideningOdd(<short>, byte) 1", Sve2.ShiftLeftLogicalWideningOdd(Data<short>(3), 15));
		Out("ShiftLeftLogicalWideningOdd(<uint>, byte) 0", Sve2.ShiftLeftLogicalWideningOdd(Data<uint>(0), 0));
		Out("ShiftLeftLogicalWideningOdd(<uint>, byte) 1", Sve2.ShiftLeftLogicalWideningOdd(Data<uint>(3), 31));
		Out("ShiftLeftLogicalWideningOdd(<ushort>, byte) 0", Sve2.ShiftLeftLogicalWideningOdd(Data<ushort>(0), 0));
		Out("ShiftLeftLogicalWideningOdd(<ushort>, byte) 1", Sve2.ShiftLeftLogicalWideningOdd(Data<ushort>(3), 15));
	}

	private static void TestShiftLogicalRounded()
	{
		Out("ShiftLogicalRounded(<byte>, <sbyte>) 0", Sve2.ShiftLogicalRounded(Data<byte>(0), Shifts<sbyte>(0)));
		Out("ShiftLogicalRounded(<byte>, <sbyte>) 1", Sve2.ShiftLogicalRounded(Data<byte>(3), Shifts<sbyte>(1)));
		Out("ShiftLogicalRounded(<uint>, <int>) 0", Sve2.ShiftLogicalRounded(Data<uint>(0), Shifts<int>(0)));
		Out("ShiftLogicalRounded(<uint>, <int>) 1", Sve2.ShiftLogicalRounded(Data<uint>(3), Shifts<int>(1)));
		Out("ShiftLogicalRounded(<ulong>, <long>) 0", Sve2.ShiftLogicalRounded(Data<ulong>(0), Shifts<long>(0)));
		Out("ShiftLogicalRounded(<ulong>, <long>) 1", Sve2.ShiftLogicalRounded(Data<ulong>(3), Shifts<long>(1)));
		Out("ShiftLogicalRounded(<ushort>, <short>) 0", Sve2.ShiftLogicalRounded(Data<ushort>(0), Shifts<short>(0)));
		Out("ShiftLogicalRounded(<ushort>, <short>) 1", Sve2.ShiftLogicalRounded(Data<ushort>(3), Shifts<short>(1)));
	}

	private static void TestShiftLogicalRoundedSaturate()
	{
		Out("ShiftLogicalRoundedSaturate(<byte>, <sbyte>) 0", Sve2.ShiftLogicalRoundedSaturate(Data<byte>(0), Shifts<sbyte>(0)));
		Out("ShiftLogicalRoundedSaturate(<byte>, <sbyte>) 1", Sve2.ShiftLogicalRoundedSaturate(Data<byte>(3), Shifts<sbyte>(1)));
		Out("ShiftLogicalRoundedSaturate(<uint>, <int>) 0", Sve2.ShiftLogicalRoundedSaturate(Data<uint>(0), Shifts<int>(0)));
		Out("ShiftLogicalRoundedSaturate(<uint>, <int>) 1", Sve2.ShiftLogicalRoundedSaturate(Data<uint>(3), Shifts<int>(1)));
		Out("ShiftLogicalRoundedSaturate(<ulong>, <long>) 0", Sve2.ShiftLogicalRoundedSaturate(Data<ulong>(0), Shifts<long>(0)));
		Out("ShiftLogicalRoundedSaturate(<ulong>, <long>) 1", Sve2.ShiftLogicalRoundedSaturate(Data<ulong>(3), Shifts<long>(1)));
		Out("ShiftLogicalRoundedSaturate(<ushort>, <short>) 0", Sve2.ShiftLogicalRoundedSaturate(Data<ushort>(0), Shifts<short>(0)));
		Out("ShiftLogicalRoundedSaturate(<ushort>, <short>) 1", Sve2.ShiftLogicalRoundedSaturate(Data<ushort>(3), Shifts<short>(1)));
	}

	private static void TestShiftRightAndInsert()
	{
		Out("ShiftRightAndInsert(<byte>, <byte>, byte) 0", Sve2.ShiftRightAndInsert(Data<byte>(0), Data<byte>(1), 1));
		Out("ShiftRightAndInsert(<byte>, <byte>, byte) 1", Sve2.ShiftRightAndInsert(Data<byte>(3), Data<byte>(4), 8));
		Out("ShiftRightAndInsert(<int>, <int>, byte) 0", Sve2.ShiftRightAndInsert(Data<int>(0), Data<int>(1), 1));
		Out("ShiftRightAndInsert(<int>, <int>, byte) 1", Sve2.ShiftRightAndInsert(Data<int>(3), Data<int>(4), 32));
		Out("ShiftRightAndInsert(<long>, <long>, byte) 0", Sve2.ShiftRightAndInsert(Data<long>(0), Data<long>(1), 1));
		Out("ShiftRightAndInsert(<long>, <long>, byte) 1", Sve2.ShiftRightAndInsert(Data<long>(3), Data<long>(4), 64));
		Out("ShiftRightAndInsert(<sbyte>, <sbyte>, byte) 0", Sve2.ShiftRightAndInsert(Data<sbyte>(0), Data<sbyte>(1), 1));
		Out("ShiftRightAndInsert(<sbyte>, <sbyte>, byte) 1", Sve2.ShiftRightAndInsert(Data<sbyte>(3), Data<sbyte>(4), 8));
		Out("ShiftRightAndInsert(<short>, <short>, byte) 0", Sve2.ShiftRightAndInsert(Data<short>(0), Data<short>(1), 1));
		Out("ShiftRightAndInsert(<short>, <short>, byte) 1", Sve2.ShiftRightAndInsert(Data<short>(3), Data<short>(4), 16));
		Out("ShiftRightAndInsert(<uint>, <uint>, byte) 0", Sve2.ShiftRightAndInsert(Data<uint>(0), Data<uint>(1), 1));
		Out("ShiftRightAndInsert(<uint>, <uint>, byte) 1", Sve2.ShiftRightAndInsert(Data<uint>(3), Data<uint>(4), 32));
		Out("ShiftRightAndInsert(<ulong>, <ulong>, byte) 0", Sve2.ShiftRightAndInsert(Data<ulong>(0), Data<ulong>(1), 1));
		Out("ShiftRightAndInsert(<ulong>, <ulong>, byte) 1", Sve2.ShiftRightAndInsert(Data<ulong>(3), Data<ulong>(4), 64));
		Out("ShiftRightAndInsert(<ushort>, <ushort>, byte) 0", Sve2.ShiftRightAndInsert(Data<ushort>(0), Data<ushort>(1), 1));
		Out("ShiftRightAndInsert(<ushort>, <ushort>, byte) 1", Sve2.ShiftRightAndInsert(Data<ushort>(3), Data<ushort>(4), 16));
	}

	private static void TestShiftRightArithmeticAdd()
	{
		Out("ShiftRightArithmeticAdd(<int>, <int>, byte) 0", Sve2.ShiftRightArithmeticAdd(Data<int>(0), Data<int>(1), 1));
		Out("ShiftRightArithmeticAdd(<int>, <int>, byte) 1", Sve2.ShiftRightArithmeticAdd(Data<int>(3), Data<int>(4), 32));
		Out("ShiftRightArithmeticAdd(<long>, <long>, byte) 0", Sve2.ShiftRightArithmeticAdd(Data<long>(0), Data<long>(1), 1));
		Out("ShiftRightArithmeticAdd(<long>, <long>, byte) 1", Sve2.ShiftRightArithmeticAdd(Data<long>(3), Data<long>(4), 64));
		Out("ShiftRightArithmeticAdd(<sbyte>, <sbyte>, byte) 0", Sve2.ShiftRightArithmeticAdd(Data<sbyte>(0), Data<sbyte>(1), 1));
		Out("ShiftRightArithmeticAdd(<sbyte>, <sbyte>, byte) 1", Sve2.ShiftRightArithmeticAdd(Data<sbyte>(3), Data<sbyte>(4), 8));
		Out("ShiftRightArithmeticAdd(<short>, <short>, byte) 0", Sve2.ShiftRightArithmeticAdd(Data<short>(0), Data<short>(1), 1));
		Out("ShiftRightArithmeticAdd(<short>, <short>, byte) 1", Sve2.ShiftRightArithmeticAdd(Data<short>(3), Data<short>(4), 16));
	}

	private static void TestShiftRightArithmeticNarrowingSaturateEven()
	{
		Out("ShiftRightArithmeticNarrowingSaturateEven(<int>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateEven(Data<int>(0), 1));
		Out("ShiftRightArithmeticNarrowingSaturateEven(<int>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateEven(Data<int>(3), 16));
		Out("ShiftRightArithmeticNarrowingSaturateEven(<long>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateEven(Data<long>(0), 1));
		Out("ShiftRightArithmeticNarrowingSaturateEven(<long>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateEven(Data<long>(3), 32));
		Out("ShiftRightArithmeticNarrowingSaturateEven(<short>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateEven(Data<short>(0), 1));
		Out("ShiftRightArithmeticNarrowingSaturateEven(<short>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateEven(Data<short>(3), 8));
	}

	private static void TestShiftRightArithmeticNarrowingSaturateOdd()
	{
		Out("ShiftRightArithmeticNarrowingSaturateOdd(<int>, <long>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateOdd(Data<int>(0), Data<long>(1), 1));
		Out("ShiftRightArithmeticNarrowingSaturateOdd(<int>, <long>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateOdd(Data<int>(3), Data<long>(4), 32));
		Out("ShiftRightArithmeticNarrowingSaturateOdd(<sbyte>, <short>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateOdd(Data<sbyte>(0), Data<short>(1), 1));
		Out("ShiftRightArithmeticNarrowingSaturateOdd(<sbyte>, <short>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateOdd(Data<sbyte>(3), Data<short>(4), 8));
		Out("ShiftRightArithmeticNarrowingSaturateOdd(<short>, <int>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateOdd(Data<short>(0), Data<int>(1), 1));
		Out("ShiftRightArithmeticNarrowingSaturateOdd(<short>, <int>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateOdd(Data<short>(3), Data<int>(4), 16));
	}

	private static void TestShiftRightArithmeticNarrowingSaturateUnsignedEven()
	{
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedEven(<int>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedEven(Data<int>(0), 1));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedEven(<int>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedEven(Data<int>(3), 16));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedEven(<long>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedEven(Data<long>(0), 1));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedEven(<long>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedEven(Data<long>(3), 32));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedEven(<short>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedEven(Data<short>(0), 1));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedEven(<short>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedEven(Data<short>(3), 8));
	}

	private static void TestShiftRightArithmeticNarrowingSaturateUnsignedOdd()
	{
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedOdd(<byte>, <short>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Data<byte>(0), Data<short>(1), 1));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedOdd(<byte>, <short>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Data<byte>(3), Data<short>(4), 8));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedOdd(<uint>, <long>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Data<uint>(0), Data<long>(1), 1));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedOdd(<uint>, <long>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Data<uint>(3), Data<long>(4), 32));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedOdd(<ushort>, <int>, byte) 0", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Data<ushort>(0), Data<int>(1), 1));
		Out("ShiftRightArithmeticNarrowingSaturateUnsignedOdd(<ushort>, <int>, byte) 1", Sve2.ShiftRightArithmeticNarrowingSaturateUnsignedOdd(Data<ushort>(3), Data<int>(4), 16));
	}

	private static void TestShiftRightArithmeticRounded()
	{
		Out("ShiftRightArithmeticRounded(<int>, byte) 0", Sve2.ShiftRightArithmeticRounded(Data<int>(0), 1));
		Out("ShiftRightArithmeticRounded(<int>, byte) 1", Sve2.ShiftRightArithmeticRounded(Data<int>(3), 32));
		Out("ShiftRightArithmeticRounded(<long>, byte) 0", Sve2.ShiftRightArithmeticRounded(Data<long>(0), 1));
		Out("ShiftRightArithmeticRounded(<long>, byte) 1", Sve2.ShiftRightArithmeticRounded(Data<long>(3), 64));
		Out("ShiftRightArithmeticRounded(<sbyte>, byte) 0", Sve2.ShiftRightArithmeticRounded(Data<sbyte>(0), 1));
		Out("ShiftRightArithmeticRounded(<sbyte>, byte) 1", Sve2.ShiftRightArithmeticRounded(Data<sbyte>(3), 8));
		Out("ShiftRightArithmeticRounded(<short>, byte) 0", Sve2.ShiftRightArithmeticRounded(Data<short>(0), 1));
		Out("ShiftRightArithmeticRounded(<short>, byte) 1", Sve2.ShiftRightArithmeticRounded(Data<short>(3), 16));
	}

	private static void TestShiftRightArithmeticRoundedAdd()
	{
		Out("ShiftRightArithmeticRoundedAdd(<int>, <int>, byte) 0", Sve2.ShiftRightArithmeticRoundedAdd(Data<int>(0), Data<int>(1), 1));
		Out("ShiftRightArithmeticRoundedAdd(<int>, <int>, byte) 1", Sve2.ShiftRightArithmeticRoundedAdd(Data<int>(3), Data<int>(4), 32));
		Out("ShiftRightArithmeticRoundedAdd(<long>, <long>, byte) 0", Sve2.ShiftRightArithmeticRoundedAdd(Data<long>(0), Data<long>(1), 1));
		Out("ShiftRightArithmeticRoundedAdd(<long>, <long>, byte) 1", Sve2.ShiftRightArithmeticRoundedAdd(Data<long>(3), Data<long>(4), 64));
		Out("ShiftRightArithmeticRoundedAdd(<sbyte>, <sbyte>, byte) 0", Sve2.ShiftRightArithmeticRoundedAdd(Data<sbyte>(0), Data<sbyte>(1), 1));
		Out("ShiftRightArithmeticRoundedAdd(<sbyte>, <sbyte>, byte) 1", Sve2.ShiftRightArithmeticRoundedAdd(Data<sbyte>(3), Data<sbyte>(4), 8));
		Out("ShiftRightArithmeticRoundedAdd(<short>, <short>, byte) 0", Sve2.ShiftRightArithmeticRoundedAdd(Data<short>(0), Data<short>(1), 1));
		Out("ShiftRightArithmeticRoundedAdd(<short>, <short>, byte) 1", Sve2.ShiftRightArithmeticRoundedAdd(Data<short>(3), Data<short>(4), 16));
	}

	private static void TestShiftRightArithmeticRoundedNarrowingSaturateEven()
	{
		Out("ShiftRightArithmeticRoundedNarrowingSaturateEven(<int>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateEven(Data<int>(0), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateEven(<int>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateEven(Data<int>(3), 16));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateEven(<long>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateEven(Data<long>(0), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateEven(<long>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateEven(Data<long>(3), 32));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateEven(<short>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateEven(Data<short>(0), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateEven(<short>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateEven(Data<short>(3), 8));
	}

	private static void TestShiftRightArithmeticRoundedNarrowingSaturateOdd()
	{
		Out("ShiftRightArithmeticRoundedNarrowingSaturateOdd(<int>, <long>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateOdd(Data<int>(0), Data<long>(1), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateOdd(<int>, <long>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateOdd(Data<int>(3), Data<long>(4), 32));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateOdd(<sbyte>, <short>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateOdd(Data<sbyte>(0), Data<short>(1), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateOdd(<sbyte>, <short>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateOdd(Data<sbyte>(3), Data<short>(4), 8));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateOdd(<short>, <int>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateOdd(Data<short>(0), Data<int>(1), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateOdd(<short>, <int>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateOdd(Data<short>(3), Data<int>(4), 16));
	}

	private static void TestShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven()
	{
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(<int>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Data<int>(0), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(<int>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Data<int>(3), 16));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(<long>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Data<long>(0), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(<long>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Data<long>(3), 32));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(<short>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Data<short>(0), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(<short>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven(Data<short>(3), 8));
	}

	private static void TestShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd()
	{
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(<byte>, <short>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Data<byte>(0), Data<short>(1), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(<byte>, <short>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Data<byte>(3), Data<short>(4), 8));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(<uint>, <long>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Data<uint>(0), Data<long>(1), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(<uint>, <long>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Data<uint>(3), Data<long>(4), 32));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(<ushort>, <int>, byte) 0", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Data<ushort>(0), Data<int>(1), 1));
		Out("ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(<ushort>, <int>, byte) 1", Sve2.ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd(Data<ushort>(3), Data<int>(4), 16));
	}

	private static void TestShiftRightLogicalAdd()
	{
		Out("ShiftRightLogicalAdd(<byte>, <byte>, byte) 0", Sve2.ShiftRightLogicalAdd(Data<byte>(0), Data<byte>(1), 1));
		Out("ShiftRightLogicalAdd(<byte>, <byte>, byte) 1", Sve2.ShiftRightLogicalAdd(Data<byte>(3), Data<byte>(4), 8));
		Out("ShiftRightLogicalAdd(<uint>, <uint>, byte) 0", Sve2.ShiftRightLogicalAdd(Data<uint>(0), Data<uint>(1), 1));
		Out("ShiftRightLogicalAdd(<uint>, <uint>, byte) 1", Sve2.ShiftRightLogicalAdd(Data<uint>(3), Data<uint>(4), 32));
		Out("ShiftRightLogicalAdd(<ulong>, <ulong>, byte) 0", Sve2.ShiftRightLogicalAdd(Data<ulong>(0), Data<ulong>(1), 1));
		Out("ShiftRightLogicalAdd(<ulong>, <ulong>, byte) 1", Sve2.ShiftRightLogicalAdd(Data<ulong>(3), Data<ulong>(4), 64));
		Out("ShiftRightLogicalAdd(<ushort>, <ushort>, byte) 0", Sve2.ShiftRightLogicalAdd(Data<ushort>(0), Data<ushort>(1), 1));
		Out("ShiftRightLogicalAdd(<ushort>, <ushort>, byte) 1", Sve2.ShiftRightLogicalAdd(Data<ushort>(3), Data<ushort>(4), 16));
	}

	private static void TestShiftRightLogicalNarrowingEven()
	{
		Out("ShiftRightLogicalNarrowingEven(<int>, byte) 0", Sve2.ShiftRightLogicalNarrowingEven(Data<int>(0), 1));
		Out("ShiftRightLogicalNarrowingEven(<int>, byte) 1", Sve2.ShiftRightLogicalNarrowingEven(Data<int>(3), 16));
		Out("ShiftRightLogicalNarrowingEven(<long>, byte) 0", Sve2.ShiftRightLogicalNarrowingEven(Data<long>(0), 1));
		Out("ShiftRightLogicalNarrowingEven(<long>, byte) 1", Sve2.ShiftRightLogicalNarrowingEven(Data<long>(3), 32));
		Out("ShiftRightLogicalNarrowingEven(<short>, byte) 0", Sve2.ShiftRightLogicalNarrowingEven(Data<short>(0), 1));
		Out("ShiftRightLogicalNarrowingEven(<short>, byte) 1", Sve2.ShiftRightLogicalNarrowingEven(Data<short>(3), 8));
		Out("ShiftRightLogicalNarrowingEven(<uint>, byte) 0", Sve2.ShiftRightLogicalNarrowingEven(Data<uint>(0), 1));
		Out("ShiftRightLogicalNarrowingEven(<uint>, byte) 1", Sve2.ShiftRightLogicalNarrowingEven(Data<uint>(3), 16));
		Out("ShiftRightLogicalNarrowingEven(<ulong>, byte) 0", Sve2.ShiftRightLogicalNarrowingEven(Data<ulong>(0), 1));
		Out("ShiftRightLogicalNarrowingEven(<ulong>, byte) 1", Sve2.ShiftRightLogicalNarrowingEven(Data<ulong>(3), 32));
		Out("ShiftRightLogicalNarrowingEven(<ushort>, byte) 0", Sve2.ShiftRightLogicalNarrowingEven(Data<ushort>(0), 1));
		Out("ShiftRightLogicalNarrowingEven(<ushort>, byte) 1", Sve2.ShiftRightLogicalNarrowingEven(Data<ushort>(3), 8));
	}

	private static void TestShiftRightLogicalNarrowingOdd()
	{
		Out("ShiftRightLogicalNarrowingOdd(<byte>, <ushort>, byte) 0", Sve2.ShiftRightLogicalNarrowingOdd(Data<byte>(0), Data<ushort>(1), 1));
		Out("ShiftRightLogicalNarrowingOdd(<byte>, <ushort>, byte) 1", Sve2.ShiftRightLogicalNarrowingOdd(Data<byte>(3), Data<ushort>(4), 8));
		Out("ShiftRightLogicalNarrowingOdd(<int>, <long>, byte) 0", Sve2.ShiftRightLogicalNarrowingOdd(Data<int>(0), Data<long>(1), 1));
		Out("ShiftRightLogicalNarrowingOdd(<int>, <long>, byte) 1", Sve2.ShiftRightLogicalNarrowingOdd(Data<int>(3), Data<long>(4), 32));
		Out("ShiftRightLogicalNarrowingOdd(<sbyte>, <short>, byte) 0", Sve2.ShiftRightLogicalNarrowingOdd(Data<sbyte>(0), Data<short>(1), 1));
		Out("ShiftRightLogicalNarrowingOdd(<sbyte>, <short>, byte) 1", Sve2.ShiftRightLogicalNarrowingOdd(Data<sbyte>(3), Data<short>(4), 8));
		Out("ShiftRightLogicalNarrowingOdd(<short>, <int>, byte) 0", Sve2.ShiftRightLogicalNarrowingOdd(Data<short>(0), Data<int>(1), 1));
		Out("ShiftRightLogicalNarrowingOdd(<short>, <int>, byte) 1", Sve2.ShiftRightLogicalNarrowingOdd(Data<short>(3), Data<int>(4), 16));
		Out("ShiftRightLogicalNarrowingOdd(<uint>, <ulong>, byte) 0", Sve2.ShiftRightLogicalNarrowingOdd(Data<uint>(0), Data<ulong>(1), 1));
		Out("ShiftRightLogicalNarrowingOdd(<uint>, <ulong>, byte) 1", Sve2.ShiftRightLogicalNarrowingOdd(Data<uint>(3), Data<ulong>(4), 32));
		Out("ShiftRightLogicalNarrowingOdd(<ushort>, <uint>, byte) 0", Sve2.ShiftRightLogicalNarrowingOdd(Data<ushort>(0), Data<uint>(1), 1));
		Out("ShiftRightLogicalNarrowingOdd(<ushort>, <uint>, byte) 1", Sve2.ShiftRightLogicalNarrowingOdd(Data<ushort>(3), Data<uint>(4), 16));
	}

	private static void TestShiftRightLogicalNarrowingSaturateEven()
	{
		Out("ShiftRightLogicalNarrowingSaturateEven(<uint>, byte) 0", Sve2.ShiftRightLogicalNarrowingSaturateEven(Data<uint>(0), 1));
		Out("ShiftRightLogicalNarrowingSaturateEven(<uint>, byte) 1", Sve2.ShiftRightLogicalNarrowingSaturateEven(Data<uint>(3), 16));
		Out("ShiftRightLogicalNarrowingSaturateEven(<ulong>, byte) 0", Sve2.ShiftRightLogicalNarrowingSaturateEven(Data<ulong>(0), 1));
		Out("ShiftRightLogicalNarrowingSaturateEven(<ulong>, byte) 1", Sve2.ShiftRightLogicalNarrowingSaturateEven(Data<ulong>(3), 32));
		Out("ShiftRightLogicalNarrowingSaturateEven(<ushort>, byte) 0", Sve2.ShiftRightLogicalNarrowingSaturateEven(Data<ushort>(0), 1));
		Out("ShiftRightLogicalNarrowingSaturateEven(<ushort>, byte) 1", Sve2.ShiftRightLogicalNarrowingSaturateEven(Data<ushort>(3), 8));
	}

	private static void TestShiftRightLogicalNarrowingSaturateOdd()
	{
		Out("ShiftRightLogicalNarrowingSaturateOdd(<byte>, <ushort>, byte) 0", Sve2.ShiftRightLogicalNarrowingSaturateOdd(Data<byte>(0), Data<ushort>(1), 1));
		Out("ShiftRightLogicalNarrowingSaturateOdd(<byte>, <ushort>, byte) 1", Sve2.ShiftRightLogicalNarrowingSaturateOdd(Data<byte>(3), Data<ushort>(4), 8));
		Out("ShiftRightLogicalNarrowingSaturateOdd(<uint>, <ulong>, byte) 0", Sve2.ShiftRightLogicalNarrowingSaturateOdd(Data<uint>(0), Data<ulong>(1), 1));
		Out("ShiftRightLogicalNarrowingSaturateOdd(<uint>, <ulong>, byte) 1", Sve2.ShiftRightLogicalNarrowingSaturateOdd(Data<uint>(3), Data<ulong>(4), 32));
		Out("ShiftRightLogicalNarrowingSaturateOdd(<ushort>, <uint>, byte) 0", Sve2.ShiftRightLogicalNarrowingSaturateOdd(Data<ushort>(0), Data<uint>(1), 1));
		Out("ShiftRightLogicalNarrowingSaturateOdd(<ushort>, <uint>, byte) 1", Sve2.ShiftRightLogicalNarrowingSaturateOdd(Data<ushort>(3), Data<uint>(4), 16));
	}

	private static void TestShiftRightLogicalRounded()
	{
		Out("ShiftRightLogicalRounded(<byte>, byte) 0", Sve2.ShiftRightLogicalRounded(Data<byte>(0), 1));
		Out("ShiftRightLogicalRounded(<byte>, byte) 1", Sve2.ShiftRightLogicalRounded(Data<byte>(3), 8));
		Out("ShiftRightLogicalRounded(<uint>, byte) 0", Sve2.ShiftRightLogicalRounded(Data<uint>(0), 1));
		Out("ShiftRightLogicalRounded(<uint>, byte) 1", Sve2.ShiftRightLogicalRounded(Data<uint>(3), 32));
		Out("ShiftRightLogicalRounded(<ulong>, byte) 0", Sve2.ShiftRightLogicalRounded(Data<ulong>(0), 1));
		Out("ShiftRightLogicalRounded(<ulong>, byte) 1", Sve2.ShiftRightLogicalRounded(Data<ulong>(3), 64));
		Out("ShiftRightLogicalRounded(<ushort>, byte) 0", Sve2.ShiftRightLogicalRounded(Data<ushort>(0), 1));
		Out("ShiftRightLogicalRounded(<ushort>, byte) 1", Sve2.ShiftRightLogicalRounded(Data<ushort>(3), 16));
	}

	private static void TestShiftRightLogicalRoundedAdd()
	{
		Out("ShiftRightLogicalRoundedAdd(<byte>, <byte>, byte) 0", Sve2.ShiftRightLogicalRoundedAdd(Data<byte>(0), Data<byte>(1), 1));
		Out("ShiftRightLogicalRoundedAdd(<byte>, <byte>, byte) 1", Sve2.ShiftRightLogicalRoundedAdd(Data<byte>(3), Data<byte>(4), 8));
		Out("ShiftRightLogicalRoundedAdd(<uint>, <uint>, byte) 0", Sve2.ShiftRightLogicalRoundedAdd(Data<uint>(0), Data<uint>(1), 1));
		Out("ShiftRightLogicalRoundedAdd(<uint>, <uint>, byte) 1", Sve2.ShiftRightLogicalRoundedAdd(Data<uint>(3), Data<uint>(4), 32));
		Out("ShiftRightLogicalRoundedAdd(<ulong>, <ulong>, byte) 0", Sve2.ShiftRightLogicalRoundedAdd(Data<ulong>(0), Data<ulong>(1), 1));
		Out("ShiftRightLogicalRoundedAdd(<ulong>, <ulong>, byte) 1", Sve2.ShiftRightLogicalRoundedAdd(Data<ulong>(3), Data<ulong>(4), 64));
		Out("ShiftRightLogicalRoundedAdd(<ushort>, <ushort>, byte) 0", Sve2.ShiftRightLogicalRoundedAdd(Data<ushort>(0), Data<ushort>(1), 1));
		Out("ShiftRightLogicalRoundedAdd(<ushort>, <ushort>, byte) 1", Sve2.ShiftRightLogicalRoundedAdd(Data<ushort>(3), Data<ushort>(4), 16));
	}

	private static void TestShiftRightLogicalRoundedNarrowingEven()
	{
		Out("ShiftRightLogicalRoundedNarrowingEven(<int>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<int>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingEven(<int>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<int>(3), 16));
		Out("ShiftRightLogicalRoundedNarrowingEven(<long>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<long>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingEven(<long>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<long>(3), 32));
		Out("ShiftRightLogicalRoundedNarrowingEven(<short>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<short>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingEven(<short>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<short>(3), 8));
		Out("ShiftRightLogicalRoundedNarrowingEven(<uint>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<uint>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingEven(<uint>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<uint>(3), 16));
		Out("ShiftRightLogicalRoundedNarrowingEven(<ulong>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<ulong>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingEven(<ulong>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<ulong>(3), 32));
		Out("ShiftRightLogicalRoundedNarrowingEven(<ushort>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<ushort>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingEven(<ushort>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingEven(Data<ushort>(3), 8));
	}

	private static void TestShiftRightLogicalRoundedNarrowingOdd()
	{
		Out("ShiftRightLogicalRoundedNarrowingOdd(<byte>, <ushort>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<byte>(0), Data<ushort>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<byte>, <ushort>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<byte>(3), Data<ushort>(4), 8));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<int>, <long>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<int>(0), Data<long>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<int>, <long>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<int>(3), Data<long>(4), 32));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<sbyte>, <short>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<sbyte>(0), Data<short>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<sbyte>, <short>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<sbyte>(3), Data<short>(4), 8));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<short>, <int>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<short>(0), Data<int>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<short>, <int>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<short>(3), Data<int>(4), 16));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<uint>, <ulong>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<uint>(0), Data<ulong>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<uint>, <ulong>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<uint>(3), Data<ulong>(4), 32));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<ushort>, <uint>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<ushort>(0), Data<uint>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingOdd(<ushort>, <uint>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingOdd(Data<ushort>(3), Data<uint>(4), 16));
	}

	private static void TestShiftRightLogicalRoundedNarrowingSaturateEven()
	{
		Out("ShiftRightLogicalRoundedNarrowingSaturateEven(<uint>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingSaturateEven(Data<uint>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingSaturateEven(<uint>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingSaturateEven(Data<uint>(3), 16));
		Out("ShiftRightLogicalRoundedNarrowingSaturateEven(<ulong>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingSaturateEven(Data<ulong>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingSaturateEven(<ulong>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingSaturateEven(Data<ulong>(3), 32));
		Out("ShiftRightLogicalRoundedNarrowingSaturateEven(<ushort>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingSaturateEven(Data<ushort>(0), 1));
		Out("ShiftRightLogicalRoundedNarrowingSaturateEven(<ushort>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingSaturateEven(Data<ushort>(3), 8));
	}

	private static void TestShiftRightLogicalRoundedNarrowingSaturateOdd()
	{
		Out("ShiftRightLogicalRoundedNarrowingSaturateOdd(<byte>, <ushort>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingSaturateOdd(Data<byte>(0), Data<ushort>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingSaturateOdd(<byte>, <ushort>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingSaturateOdd(Data<byte>(3), Data<ushort>(4), 8));
		Out("ShiftRightLogicalRoundedNarrowingSaturateOdd(<uint>, <ulong>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingSaturateOdd(Data<uint>(0), Data<ulong>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingSaturateOdd(<uint>, <ulong>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingSaturateOdd(Data<uint>(3), Data<ulong>(4), 32));
		Out("ShiftRightLogicalRoundedNarrowingSaturateOdd(<ushort>, <uint>, byte) 0", Sve2.ShiftRightLogicalRoundedNarrowingSaturateOdd(Data<ushort>(0), Data<uint>(1), 1));
		Out("ShiftRightLogicalRoundedNarrowingSaturateOdd(<ushort>, <uint>, byte) 1", Sve2.ShiftRightLogicalRoundedNarrowingSaturateOdd(Data<ushort>(3), Data<uint>(4), 16));
	}

	private static void TestSubtractBorrowWideningEven()
	{
		Out("SubtractBorrowWideningEven(<uint>, <uint>, <uint>) 0", Sve2.SubtractBorrowWideningEven(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("SubtractBorrowWideningEven(<uint>, <uint>, <uint>) 1", Sve2.SubtractBorrowWideningEven(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("SubtractBorrowWideningEven(<ulong>, <ulong>, <ulong>) 0", Sve2.SubtractBorrowWideningEven(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("SubtractBorrowWideningEven(<ulong>, <ulong>, <ulong>) 1", Sve2.SubtractBorrowWideningEven(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
	}

	private static void TestSubtractBorrowWideningOdd()
	{
		Out("SubtractBorrowWideningOdd(<uint>, <uint>, <uint>) 0", Sve2.SubtractBorrowWideningOdd(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("SubtractBorrowWideningOdd(<uint>, <uint>, <uint>) 1", Sve2.SubtractBorrowWideningOdd(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("SubtractBorrowWideningOdd(<ulong>, <ulong>, <ulong>) 0", Sve2.SubtractBorrowWideningOdd(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("SubtractBorrowWideningOdd(<ulong>, <ulong>, <ulong>) 1", Sve2.SubtractBorrowWideningOdd(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
	}

	private static void TestSubtractHighNarrowingEven()
	{
		Out("SubtractHighNarrowingEven(<int>, <int>) 0", Sve2.SubtractHighNarrowingEven(Data<int>(0), Data<int>(1)));
		Out("SubtractHighNarrowingEven(<int>, <int>) 1", Sve2.SubtractHighNarrowingEven(Data<int>(3), Data<int>(4)));
		Out("SubtractHighNarrowingEven(<long>, <long>) 0", Sve2.SubtractHighNarrowingEven(Data<long>(0), Data<long>(1)));
		Out("SubtractHighNarrowingEven(<long>, <long>) 1", Sve2.SubtractHighNarrowingEven(Data<long>(3), Data<long>(4)));
		Out("SubtractHighNarrowingEven(<short>, <short>) 0", Sve2.SubtractHighNarrowingEven(Data<short>(0), Data<short>(1)));
		Out("SubtractHighNarrowingEven(<short>, <short>) 1", Sve2.SubtractHighNarrowingEven(Data<short>(3), Data<short>(4)));
		Out("SubtractHighNarrowingEven(<uint>, <uint>) 0", Sve2.SubtractHighNarrowingEven(Data<uint>(0), Data<uint>(1)));
		Out("SubtractHighNarrowingEven(<uint>, <uint>) 1", Sve2.SubtractHighNarrowingEven(Data<uint>(3), Data<uint>(4)));
		Out("SubtractHighNarrowingEven(<ulong>, <ulong>) 0", Sve2.SubtractHighNarrowingEven(Data<ulong>(0), Data<ulong>(1)));
		Out("SubtractHighNarrowingEven(<ulong>, <ulong>) 1", Sve2.SubtractHighNarrowingEven(Data<ulong>(3), Data<ulong>(4)));
		Out("SubtractHighNarrowingEven(<ushort>, <ushort>) 0", Sve2.SubtractHighNarrowingEven(Data<ushort>(0), Data<ushort>(1)));
		Out("SubtractHighNarrowingEven(<ushort>, <ushort>) 1", Sve2.SubtractHighNarrowingEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestSubtractHighNarrowingOdd()
	{
		Out("SubtractHighNarrowingOdd(<byte>, <ushort>, <ushort>) 0", Sve2.SubtractHighNarrowingOdd(Data<byte>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("SubtractHighNarrowingOdd(<byte>, <ushort>, <ushort>) 1", Sve2.SubtractHighNarrowingOdd(Data<byte>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("SubtractHighNarrowingOdd(<int>, <long>, <long>) 0", Sve2.SubtractHighNarrowingOdd(Data<int>(0), Data<long>(1), Data<long>(2)));
		Out("SubtractHighNarrowingOdd(<int>, <long>, <long>) 1", Sve2.SubtractHighNarrowingOdd(Data<int>(3), Data<long>(4), Data<long>(5)));
		Out("SubtractHighNarrowingOdd(<sbyte>, <short>, <short>) 0", Sve2.SubtractHighNarrowingOdd(Data<sbyte>(0), Data<short>(1), Data<short>(2)));
		Out("SubtractHighNarrowingOdd(<sbyte>, <short>, <short>) 1", Sve2.SubtractHighNarrowingOdd(Data<sbyte>(3), Data<short>(4), Data<short>(5)));
		Out("SubtractHighNarrowingOdd(<short>, <int>, <int>) 0", Sve2.SubtractHighNarrowingOdd(Data<short>(0), Data<int>(1), Data<int>(2)));
		Out("SubtractHighNarrowingOdd(<short>, <int>, <int>) 1", Sve2.SubtractHighNarrowingOdd(Data<short>(3), Data<int>(4), Data<int>(5)));
		Out("SubtractHighNarrowingOdd(<uint>, <ulong>, <ulong>) 0", Sve2.SubtractHighNarrowingOdd(Data<uint>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("SubtractHighNarrowingOdd(<uint>, <ulong>, <ulong>) 1", Sve2.SubtractHighNarrowingOdd(Data<uint>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("SubtractHighNarrowingOdd(<ushort>, <uint>, <uint>) 0", Sve2.SubtractHighNarrowingOdd(Data<ushort>(0), Data<uint>(1), Data<uint>(2)));
		Out("SubtractHighNarrowingOdd(<ushort>, <uint>, <uint>) 1", Sve2.SubtractHighNarrowingOdd(Data<ushort>(3), Data<uint>(4), Data<uint>(5)));
	}

	private static void TestSubtractRoundedHighNarrowingEven()
	{
		Out("SubtractRoundedHighNarrowingEven(<int>, <int>) 0", Sve2.SubtractRoundedHighNarrowingEven(Data<int>(0), Data<int>(1)));
		Out("SubtractRoundedHighNarrowingEven(<int>, <int>) 1", Sve2.SubtractRoundedHighNarrowingEven(Data<int>(3), Data<int>(4)));
		Out("SubtractRoundedHighNarrowingEven(<long>, <long>) 0", Sve2.SubtractRoundedHighNarrowingEven(Data<long>(0), Data<long>(1)));
		Out("SubtractRoundedHighNarrowingEven(<long>, <long>) 1", Sve2.SubtractRoundedHighNarrowingEven(Data<long>(3), Data<long>(4)));
		Out("SubtractRoundedHighNarrowingEven(<short>, <short>) 0", Sve2.SubtractRoundedHighNarrowingEven(Data<short>(0), Data<short>(1)));
		Out("SubtractRoundedHighNarrowingEven(<short>, <short>) 1", Sve2.SubtractRoundedHighNarrowingEven(Data<short>(3), Data<short>(4)));
		Out("SubtractRoundedHighNarrowingEven(<uint>, <uint>) 0", Sve2.SubtractRoundedHighNarrowingEven(Data<uint>(0), Data<uint>(1)));
		Out("SubtractRoundedHighNarrowingEven(<uint>, <uint>) 1", Sve2.SubtractRoundedHighNarrowingEven(Data<uint>(3), Data<uint>(4)));
		Out("SubtractRoundedHighNarrowingEven(<ulong>, <ulong>) 0", Sve2.SubtractRoundedHighNarrowingEven(Data<ulong>(0), Data<ulong>(1)));
		Out("SubtractRoundedHighNarrowingEven(<ulong>, <ulong>) 1", Sve2.SubtractRoundedHighNarrowingEven(Data<ulong>(3), Data<ulong>(4)));
		Out("SubtractRoundedHighNarrowingEven(<ushort>, <ushort>) 0", Sve2.SubtractRoundedHighNarrowingEven(Data<ushort>(0), Data<ushort>(1)));
		Out("SubtractRoundedHighNarrowingEven(<ushort>, <ushort>) 1", Sve2.SubtractRoundedHighNarrowingEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestSubtractRoundedHighNarrowingOdd()
	{
		Out("SubtractRoundedHighNarrowingOdd(<byte>, <ushort>, <ushort>) 0", Sve2.SubtractRoundedHighNarrowingOdd(Data<byte>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("SubtractRoundedHighNarrowingOdd(<byte>, <ushort>, <ushort>) 1", Sve2.SubtractRoundedHighNarrowingOdd(Data<byte>(3), Data<ushort>(4), Data<ushort>(5)));
		Out("SubtractRoundedHighNarrowingOdd(<int>, <long>, <long>) 0", Sve2.SubtractRoundedHighNarrowingOdd(Data<int>(0), Data<long>(1), Data<long>(2)));
		Out("SubtractRoundedHighNarrowingOdd(<int>, <long>, <long>) 1", Sve2.SubtractRoundedHighNarrowingOdd(Data<int>(3), Data<long>(4), Data<long>(5)));
		Out("SubtractRoundedHighNarrowingOdd(<sbyte>, <short>, <short>) 0", Sve2.SubtractRoundedHighNarrowingOdd(Data<sbyte>(0), Data<short>(1), Data<short>(2)));
		Out("SubtractRoundedHighNarrowingOdd(<sbyte>, <short>, <short>) 1", Sve2.SubtractRoundedHighNarrowingOdd(Data<sbyte>(3), Data<short>(4), Data<short>(5)));
		Out("SubtractRoundedHighNarrowingOdd(<short>, <int>, <int>) 0", Sve2.SubtractRoundedHighNarrowingOdd(Data<short>(0), Data<int>(1), Data<int>(2)));
		Out("SubtractRoundedHighNarrowingOdd(<short>, <int>, <int>) 1", Sve2.SubtractRoundedHighNarrowingOdd(Data<short>(3), Data<int>(4), Data<int>(5)));
		Out("SubtractRoundedHighNarrowingOdd(<uint>, <ulong>, <ulong>) 0", Sve2.SubtractRoundedHighNarrowingOdd(Data<uint>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("SubtractRoundedHighNarrowingOdd(<uint>, <ulong>, <ulong>) 1", Sve2.SubtractRoundedHighNarrowingOdd(Data<uint>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("SubtractRoundedHighNarrowingOdd(<ushort>, <uint>, <uint>) 0", Sve2.SubtractRoundedHighNarrowingOdd(Data<ushort>(0), Data<uint>(1), Data<uint>(2)));
		Out("SubtractRoundedHighNarrowingOdd(<ushort>, <uint>, <uint>) 1", Sve2.SubtractRoundedHighNarrowingOdd(Data<ushort>(3), Data<uint>(4), Data<uint>(5)));
	}

	private static void TestSubtractSaturate()
	{
		Out("SubtractSaturate(<byte>, <byte>) 0", Sve2.SubtractSaturate(Data<byte>(0), Data<byte>(1)));
		Out("SubtractSaturate(<byte>, <byte>) 1", Sve2.SubtractSaturate(Data<byte>(3), Data<byte>(4)));
		Out("SubtractSaturate(<int>, <int>) 0", Sve2.SubtractSaturate(Data<int>(0), Data<int>(1)));
		Out("SubtractSaturate(<int>, <int>) 1", Sve2.SubtractSaturate(Data<int>(3), Data<int>(4)));
		Out("SubtractSaturate(<long>, <long>) 0", Sve2.SubtractSaturate(Data<long>(0), Data<long>(1)));
		Out("SubtractSaturate(<long>, <long>) 1", Sve2.SubtractSaturate(Data<long>(3), Data<long>(4)));
		Out("SubtractSaturate(<sbyte>, <sbyte>) 0", Sve2.SubtractSaturate(Data<sbyte>(0), Data<sbyte>(1)));
		Out("SubtractSaturate(<sbyte>, <sbyte>) 1", Sve2.SubtractSaturate(Data<sbyte>(3), Data<sbyte>(4)));
		Out("SubtractSaturate(<short>, <short>) 0", Sve2.SubtractSaturate(Data<short>(0), Data<short>(1)));
		Out("SubtractSaturate(<short>, <short>) 1", Sve2.SubtractSaturate(Data<short>(3), Data<short>(4)));
		Out("SubtractSaturate(<uint>, <uint>) 0", Sve2.SubtractSaturate(Data<uint>(0), Data<uint>(1)));
		Out("SubtractSaturate(<uint>, <uint>) 1", Sve2.SubtractSaturate(Data<uint>(3), Data<uint>(4)));
		Out("SubtractSaturate(<ulong>, <ulong>) 0", Sve2.SubtractSaturate(Data<ulong>(0), Data<ulong>(1)));
		Out("SubtractSaturate(<ulong>, <ulong>) 1", Sve2.SubtractSaturate(Data<ulong>(3), Data<ulong>(4)));
		Out("SubtractSaturate(<ushort>, <ushort>) 0", Sve2.SubtractSaturate(Data<ushort>(0), Data<ushort>(1)));
		Out("SubtractSaturate(<ushort>, <ushort>) 1", Sve2.SubtractSaturate(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestSubtractWideningEven()
	{
		Out("SubtractWideningEven(<byte>, <byte>) 0", Sve2.SubtractWideningEven(Data<byte>(0), Data<byte>(1)));
		Out("SubtractWideningEven(<byte>, <byte>) 1", Sve2.SubtractWideningEven(Data<byte>(3), Data<byte>(4)));
		Out("SubtractWideningEven(<int>, <int>) 0", Sve2.SubtractWideningEven(Data<int>(0), Data<int>(1)));
		Out("SubtractWideningEven(<int>, <int>) 1", Sve2.SubtractWideningEven(Data<int>(3), Data<int>(4)));
		Out("SubtractWideningEven(<int>, <short>) 0", Sve2.SubtractWideningEven(Data<int>(0), Data<short>(1)));
		Out("SubtractWideningEven(<int>, <short>) 1", Sve2.SubtractWideningEven(Data<int>(3), Data<short>(4)));
		Out("SubtractWideningEven(<long>, <int>) 0", Sve2.SubtractWideningEven(Data<long>(0), Data<int>(1)));
		Out("SubtractWideningEven(<long>, <int>) 1", Sve2.SubtractWideningEven(Data<long>(3), Data<int>(4)));
		Out("SubtractWideningEven(<sbyte>, <sbyte>) 0", Sve2.SubtractWideningEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("SubtractWideningEven(<sbyte>, <sbyte>) 1", Sve2.SubtractWideningEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("SubtractWideningEven(<short>, <sbyte>) 0", Sve2.SubtractWideningEven(Data<short>(0), Data<sbyte>(1)));
		Out("SubtractWideningEven(<short>, <sbyte>) 1", Sve2.SubtractWideningEven(Data<short>(3), Data<sbyte>(4)));
		Out("SubtractWideningEven(<short>, <short>) 0", Sve2.SubtractWideningEven(Data<short>(0), Data<short>(1)));
		Out("SubtractWideningEven(<short>, <short>) 1", Sve2.SubtractWideningEven(Data<short>(3), Data<short>(4)));
		Out("SubtractWideningEven(<uint>, <uint>) 0", Sve2.SubtractWideningEven(Data<uint>(0), Data<uint>(1)));
		Out("SubtractWideningEven(<uint>, <uint>) 1", Sve2.SubtractWideningEven(Data<uint>(3), Data<uint>(4)));
		Out("SubtractWideningEven(<uint>, <ushort>) 0", Sve2.SubtractWideningEven(Data<uint>(0), Data<ushort>(1)));
		Out("SubtractWideningEven(<uint>, <ushort>) 1", Sve2.SubtractWideningEven(Data<uint>(3), Data<ushort>(4)));
		Out("SubtractWideningEven(<ulong>, <uint>) 0", Sve2.SubtractWideningEven(Data<ulong>(0), Data<uint>(1)));
		Out("SubtractWideningEven(<ulong>, <uint>) 1", Sve2.SubtractWideningEven(Data<ulong>(3), Data<uint>(4)));
		Out("SubtractWideningEven(<ushort>, <byte>) 0", Sve2.SubtractWideningEven(Data<ushort>(0), Data<byte>(1)));
		Out("SubtractWideningEven(<ushort>, <byte>) 1", Sve2.SubtractWideningEven(Data<ushort>(3), Data<byte>(4)));
		Out("SubtractWideningEven(<ushort>, <ushort>) 0", Sve2.SubtractWideningEven(Data<ushort>(0), Data<ushort>(1)));
		Out("SubtractWideningEven(<ushort>, <ushort>) 1", Sve2.SubtractWideningEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestSubtractWideningEvenOdd()
	{
		Out("SubtractWideningEvenOdd(<int>, <int>) 0", Sve2.SubtractWideningEvenOdd(Data<int>(0), Data<int>(1)));
		Out("SubtractWideningEvenOdd(<int>, <int>) 1", Sve2.SubtractWideningEvenOdd(Data<int>(3), Data<int>(4)));
		Out("SubtractWideningEvenOdd(<sbyte>, <sbyte>) 0", Sve2.SubtractWideningEvenOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("SubtractWideningEvenOdd(<sbyte>, <sbyte>) 1", Sve2.SubtractWideningEvenOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("SubtractWideningEvenOdd(<short>, <short>) 0", Sve2.SubtractWideningEvenOdd(Data<short>(0), Data<short>(1)));
		Out("SubtractWideningEvenOdd(<short>, <short>) 1", Sve2.SubtractWideningEvenOdd(Data<short>(3), Data<short>(4)));
	}

	private static void TestSubtractWideningOdd()
	{
		Out("SubtractWideningOdd(<byte>, <byte>) 0", Sve2.SubtractWideningOdd(Data<byte>(0), Data<byte>(1)));
		Out("SubtractWideningOdd(<byte>, <byte>) 1", Sve2.SubtractWideningOdd(Data<byte>(3), Data<byte>(4)));
		Out("SubtractWideningOdd(<int>, <int>) 0", Sve2.SubtractWideningOdd(Data<int>(0), Data<int>(1)));
		Out("SubtractWideningOdd(<int>, <int>) 1", Sve2.SubtractWideningOdd(Data<int>(3), Data<int>(4)));
		Out("SubtractWideningOdd(<int>, <short>) 0", Sve2.SubtractWideningOdd(Data<int>(0), Data<short>(1)));
		Out("SubtractWideningOdd(<int>, <short>) 1", Sve2.SubtractWideningOdd(Data<int>(3), Data<short>(4)));
		Out("SubtractWideningOdd(<long>, <int>) 0", Sve2.SubtractWideningOdd(Data<long>(0), Data<int>(1)));
		Out("SubtractWideningOdd(<long>, <int>) 1", Sve2.SubtractWideningOdd(Data<long>(3), Data<int>(4)));
		Out("SubtractWideningOdd(<sbyte>, <sbyte>) 0", Sve2.SubtractWideningOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("SubtractWideningOdd(<sbyte>, <sbyte>) 1", Sve2.SubtractWideningOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("SubtractWideningOdd(<short>, <sbyte>) 0", Sve2.SubtractWideningOdd(Data<short>(0), Data<sbyte>(1)));
		Out("SubtractWideningOdd(<short>, <sbyte>) 1", Sve2.SubtractWideningOdd(Data<short>(3), Data<sbyte>(4)));
		Out("SubtractWideningOdd(<short>, <short>) 0", Sve2.SubtractWideningOdd(Data<short>(0), Data<short>(1)));
		Out("SubtractWideningOdd(<short>, <short>) 1", Sve2.SubtractWideningOdd(Data<short>(3), Data<short>(4)));
		Out("SubtractWideningOdd(<uint>, <uint>) 0", Sve2.SubtractWideningOdd(Data<uint>(0), Data<uint>(1)));
		Out("SubtractWideningOdd(<uint>, <uint>) 1", Sve2.SubtractWideningOdd(Data<uint>(3), Data<uint>(4)));
		Out("SubtractWideningOdd(<uint>, <ushort>) 0", Sve2.SubtractWideningOdd(Data<uint>(0), Data<ushort>(1)));
		Out("SubtractWideningOdd(<uint>, <ushort>) 1", Sve2.SubtractWideningOdd(Data<uint>(3), Data<ushort>(4)));
		Out("SubtractWideningOdd(<ulong>, <uint>) 0", Sve2.SubtractWideningOdd(Data<ulong>(0), Data<uint>(1)));
		Out("SubtractWideningOdd(<ulong>, <uint>) 1", Sve2.SubtractWideningOdd(Data<ulong>(3), Data<uint>(4)));
		Out("SubtractWideningOdd(<ushort>, <byte>) 0", Sve2.SubtractWideningOdd(Data<ushort>(0), Data<byte>(1)));
		Out("SubtractWideningOdd(<ushort>, <byte>) 1", Sve2.SubtractWideningOdd(Data<ushort>(3), Data<byte>(4)));
		Out("SubtractWideningOdd(<ushort>, <ushort>) 0", Sve2.SubtractWideningOdd(Data<ushort>(0), Data<ushort>(1)));
		Out("SubtractWideningOdd(<ushort>, <ushort>) 1", Sve2.SubtractWideningOdd(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestSubtractWideningOddEven()
	{
		Out("SubtractWideningOddEven(<int>, <int>) 0", Sve2.SubtractWideningOddEven(Data<int>(0), Data<int>(1)));
		Out("SubtractWideningOddEven(<int>, <int>) 1", Sve2.SubtractWideningOddEven(Data<int>(3), Data<int>(4)));
		Out("SubtractWideningOddEven(<sbyte>, <sbyte>) 0", Sve2.SubtractWideningOddEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("SubtractWideningOddEven(<sbyte>, <sbyte>) 1", Sve2.SubtractWideningOddEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("SubtractWideningOddEven(<short>, <short>) 0", Sve2.SubtractWideningOddEven(Data<short>(0), Data<short>(1)));
		Out("SubtractWideningOddEven(<short>, <short>) 1", Sve2.SubtractWideningOddEven(Data<short>(3), Data<short>(4)));
	}

	private static void TestVectorTableLookup()
	{
		Out("VectorTableLookup((<byte>, <byte>), <byte>) 0", Sve2.VectorTableLookup((Data<byte>(0), Data<byte>(1)), Wide<byte>(0)));
		Out("VectorTableLookup((<byte>, <byte>), <byte>) 1", Sve2.VectorTableLookup((Data<byte>(3), Data<byte>(4)), Wide<byte>(1)));
		Out("VectorTableLookup((<double>, <double>), <ulong>) 0", Sve2.VectorTableLookup((Data<double>(0), Data<double>(1)), Wide<ulong>(0)));
		Out("VectorTableLookup((<double>, <double>), <ulong>) 1", Sve2.VectorTableLookup((Data<double>(3), Data<double>(4)), Wide<ulong>(1)));
		Out("VectorTableLookup((<float>, <float>), <uint>) 0", Sve2.VectorTableLookup((Data<float>(0), Data<float>(1)), Wide<uint>(0)));
		Out("VectorTableLookup((<float>, <float>), <uint>) 1", Sve2.VectorTableLookup((Data<float>(3), Data<float>(4)), Wide<uint>(1)));
		Out("VectorTableLookup((<int>, <int>), <uint>) 0", Sve2.VectorTableLookup((Data<int>(0), Data<int>(1)), Wide<uint>(0)));
		Out("VectorTableLookup((<int>, <int>), <uint>) 1", Sve2.VectorTableLookup((Data<int>(3), Data<int>(4)), Wide<uint>(1)));
		Out("VectorTableLookup((<long>, <long>), <ulong>) 0", Sve2.VectorTableLookup((Data<long>(0), Data<long>(1)), Wide<ulong>(0)));
		Out("VectorTableLookup((<long>, <long>), <ulong>) 1", Sve2.VectorTableLookup((Data<long>(3), Data<long>(4)), Wide<ulong>(1)));
		Out("VectorTableLookup((<sbyte>, <sbyte>), <byte>) 0", Sve2.VectorTableLookup((Data<sbyte>(0), Data<sbyte>(1)), Wide<byte>(0)));
		Out("VectorTableLookup((<sbyte>, <sbyte>), <byte>) 1", Sve2.VectorTableLookup((Data<sbyte>(3), Data<sbyte>(4)), Wide<byte>(1)));
		Out("VectorTableLookup((<short>, <short>), <ushort>) 0", Sve2.VectorTableLookup((Data<short>(0), Data<short>(1)), Wide<ushort>(0)));
		Out("VectorTableLookup((<short>, <short>), <ushort>) 1", Sve2.VectorTableLookup((Data<short>(3), Data<short>(4)), Wide<ushort>(1)));
		Out("VectorTableLookup((<uint>, <uint>), <uint>) 0", Sve2.VectorTableLookup((Data<uint>(0), Data<uint>(1)), Wide<uint>(0)));
		Out("VectorTableLookup((<uint>, <uint>), <uint>) 1", Sve2.VectorTableLookup((Data<uint>(3), Data<uint>(4)), Wide<uint>(1)));
		Out("VectorTableLookup((<ulong>, <ulong>), <ulong>) 0", Sve2.VectorTableLookup((Data<ulong>(0), Data<ulong>(1)), Wide<ulong>(0)));
		Out("VectorTableLookup((<ulong>, <ulong>), <ulong>) 1", Sve2.VectorTableLookup((Data<ulong>(3), Data<ulong>(4)), Wide<ulong>(1)));
		Out("VectorTableLookup((<ushort>, <ushort>), <ushort>) 0", Sve2.VectorTableLookup((Data<ushort>(0), Data<ushort>(1)), Wide<ushort>(0)));
		Out("VectorTableLookup((<ushort>, <ushort>), <ushort>) 1", Sve2.VectorTableLookup((Data<ushort>(3), Data<ushort>(4)), Wide<ushort>(1)));
	}

	private static void TestVectorTableLookupExtension()
	{
		Out("VectorTableLookupExtension(<byte>, <byte>, <byte>) 0", Sve2.VectorTableLookupExtension(Data<byte>(0), Data<byte>(1), Small<byte>(0)));
		Out("VectorTableLookupExtension(<byte>, <byte>, <byte>) 1", Sve2.VectorTableLookupExtension(Data<byte>(3), Data<byte>(4), Small<byte>(1)));
		Out("VectorTableLookupExtension(<double>, <double>, <ulong>) 0", Sve2.VectorTableLookupExtension(Data<double>(0), Data<double>(1), Small<ulong>(0)));
		Out("VectorTableLookupExtension(<double>, <double>, <ulong>) 1", Sve2.VectorTableLookupExtension(Data<double>(3), Data<double>(4), Small<ulong>(1)));
		Out("VectorTableLookupExtension(<float>, <float>, <uint>) 0", Sve2.VectorTableLookupExtension(Data<float>(0), Data<float>(1), Small<uint>(0)));
		Out("VectorTableLookupExtension(<float>, <float>, <uint>) 1", Sve2.VectorTableLookupExtension(Data<float>(3), Data<float>(4), Small<uint>(1)));
		Out("VectorTableLookupExtension(<int>, <int>, <uint>) 0", Sve2.VectorTableLookupExtension(Data<int>(0), Data<int>(1), Small<uint>(0)));
		Out("VectorTableLookupExtension(<int>, <int>, <uint>) 1", Sve2.VectorTableLookupExtension(Data<int>(3), Data<int>(4), Small<uint>(1)));
		Out("VectorTableLookupExtension(<long>, <long>, <ulong>) 0", Sve2.VectorTableLookupExtension(Data<long>(0), Data<long>(1), Small<ulong>(0)));
		Out("VectorTableLookupExtension(<long>, <long>, <ulong>) 1", Sve2.VectorTableLookupExtension(Data<long>(3), Data<long>(4), Small<ulong>(1)));
		Out("VectorTableLookupExtension(<sbyte>, <sbyte>, <byte>) 0", Sve2.VectorTableLookupExtension(Data<sbyte>(0), Data<sbyte>(1), Small<byte>(0)));
		Out("VectorTableLookupExtension(<sbyte>, <sbyte>, <byte>) 1", Sve2.VectorTableLookupExtension(Data<sbyte>(3), Data<sbyte>(4), Small<byte>(1)));
		Out("VectorTableLookupExtension(<short>, <short>, <ushort>) 0", Sve2.VectorTableLookupExtension(Data<short>(0), Data<short>(1), Small<ushort>(0)));
		Out("VectorTableLookupExtension(<short>, <short>, <ushort>) 1", Sve2.VectorTableLookupExtension(Data<short>(3), Data<short>(4), Small<ushort>(1)));
		Out("VectorTableLookupExtension(<uint>, <uint>, <uint>) 0", Sve2.VectorTableLookupExtension(Data<uint>(0), Data<uint>(1), Small<uint>(0)));
		Out("VectorTableLookupExtension(<uint>, <uint>, <uint>) 1", Sve2.VectorTableLookupExtension(Data<uint>(3), Data<uint>(4), Small<uint>(1)));
		Out("VectorTableLookupExtension(<ulong>, <ulong>, <ulong>) 0", Sve2.VectorTableLookupExtension(Data<ulong>(0), Data<ulong>(1), Small<ulong>(0)));
		Out("VectorTableLookupExtension(<ulong>, <ulong>, <ulong>) 1", Sve2.VectorTableLookupExtension(Data<ulong>(3), Data<ulong>(4), Small<ulong>(1)));
		Out("VectorTableLookupExtension(<ushort>, <ushort>, <ushort>) 0", Sve2.VectorTableLookupExtension(Data<ushort>(0), Data<ushort>(1), Small<ushort>(0)));
		Out("VectorTableLookupExtension(<ushort>, <ushort>, <ushort>) 1", Sve2.VectorTableLookupExtension(Data<ushort>(3), Data<ushort>(4), Small<ushort>(1)));
	}

	private static void TestXor()
	{
		Out("Xor(<byte>, <byte>, <byte>) 0", Sve2.Xor(Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("Xor(<byte>, <byte>, <byte>) 1", Sve2.Xor(Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Out("Xor(<int>, <int>, <int>) 0", Sve2.Xor(Data<int>(0), Data<int>(1), Data<int>(2)));
		Out("Xor(<int>, <int>, <int>) 1", Sve2.Xor(Data<int>(3), Data<int>(4), Data<int>(5)));
		Out("Xor(<long>, <long>, <long>) 0", Sve2.Xor(Data<long>(0), Data<long>(1), Data<long>(2)));
		Out("Xor(<long>, <long>, <long>) 1", Sve2.Xor(Data<long>(3), Data<long>(4), Data<long>(5)));
		Out("Xor(<sbyte>, <sbyte>, <sbyte>) 0", Sve2.Xor(Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("Xor(<sbyte>, <sbyte>, <sbyte>) 1", Sve2.Xor(Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("Xor(<short>, <short>, <short>) 0", Sve2.Xor(Data<short>(0), Data<short>(1), Data<short>(2)));
		Out("Xor(<short>, <short>, <short>) 1", Sve2.Xor(Data<short>(3), Data<short>(4), Data<short>(5)));
		Out("Xor(<uint>, <uint>, <uint>) 0", Sve2.Xor(Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("Xor(<uint>, <uint>, <uint>) 1", Sve2.Xor(Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Out("Xor(<ulong>, <ulong>, <ulong>) 0", Sve2.Xor(Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("Xor(<ulong>, <ulong>, <ulong>) 1", Sve2.Xor(Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Out("Xor(<ushort>, <ushort>, <ushort>) 0", Sve2.Xor(Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("Xor(<ushort>, <ushort>, <ushort>) 1", Sve2.Xor(Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestXorRotateRight()
	{
		Out("XorRotateRight(<byte>, <byte>, byte) 0", Sve2.XorRotateRight(Data<byte>(0), Data<byte>(1), 1));
		Out("XorRotateRight(<byte>, <byte>, byte) 1", Sve2.XorRotateRight(Data<byte>(3), Data<byte>(4), 8));
		Out("XorRotateRight(<int>, <int>, byte) 0", Sve2.XorRotateRight(Data<int>(0), Data<int>(1), 1));
		Out("XorRotateRight(<int>, <int>, byte) 1", Sve2.XorRotateRight(Data<int>(3), Data<int>(4), 32));
		Out("XorRotateRight(<long>, <long>, byte) 0", Sve2.XorRotateRight(Data<long>(0), Data<long>(1), 1));
		Out("XorRotateRight(<long>, <long>, byte) 1", Sve2.XorRotateRight(Data<long>(3), Data<long>(4), 64));
		Out("XorRotateRight(<sbyte>, <sbyte>, byte) 0", Sve2.XorRotateRight(Data<sbyte>(0), Data<sbyte>(1), 1));
		Out("XorRotateRight(<sbyte>, <sbyte>, byte) 1", Sve2.XorRotateRight(Data<sbyte>(3), Data<sbyte>(4), 8));
		Out("XorRotateRight(<short>, <short>, byte) 0", Sve2.XorRotateRight(Data<short>(0), Data<short>(1), 1));
		Out("XorRotateRight(<short>, <short>, byte) 1", Sve2.XorRotateRight(Data<short>(3), Data<short>(4), 16));
		Out("XorRotateRight(<uint>, <uint>, byte) 0", Sve2.XorRotateRight(Data<uint>(0), Data<uint>(1), 1));
		Out("XorRotateRight(<uint>, <uint>, byte) 1", Sve2.XorRotateRight(Data<uint>(3), Data<uint>(4), 32));
		Out("XorRotateRight(<ulong>, <ulong>, byte) 0", Sve2.XorRotateRight(Data<ulong>(0), Data<ulong>(1), 1));
		Out("XorRotateRight(<ulong>, <ulong>, byte) 1", Sve2.XorRotateRight(Data<ulong>(3), Data<ulong>(4), 64));
		Out("XorRotateRight(<ushort>, <ushort>, byte) 0", Sve2.XorRotateRight(Data<ushort>(0), Data<ushort>(1), 1));
		Out("XorRotateRight(<ushort>, <ushort>, byte) 1", Sve2.XorRotateRight(Data<ushort>(3), Data<ushort>(4), 16));
	}
}
