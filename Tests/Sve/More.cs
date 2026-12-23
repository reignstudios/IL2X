using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.Arm;

#pragma warning disable SYSLIB5003 // .NET marks the class Sve as experimental
#pragma warning disable CA1857 // a constant is expected

/// <summary>
/// The rest of System.Runtime.Intrinsics.Arm.Sve: the gathers and scatters, the loads that widen, fault first or
/// do not fault, the stores that narrow, the forms on several vectors, the conversions, the counts, the break
/// masks and the methods that move elements. Each method is called with two sets of values (the counts on one
/// number with four), and the result is printed as the bits of its elements. A floating point result that is no
/// number is printed as NaN, since which NaN an instruction hands on is not the same in every compiler (SPEC.md),
/// but for the one with all bits set, which is what a mask of float or double is.
///
/// This file is written by a generator, from the declarations of .NET. Like Program.cs it builds as a .NET
/// program as it is, and the expected output is what .NET 11 printed for it on a CPU with SVE registers of
/// 128 bits.
/// </summary>
internal static unsafe partial class Program
{
	private const int BufferSize = 256;

	/// <summary>The memory the loads read and the stores write: every byte another number.</summary>
	private static void Fill(byte* buffer)
	{
		for (int index = 0; index < BufferSize; index++) buffer[index] = (byte)(index * 7 + 3);
	}

	private static readonly float[] singles = { 1.5f, -2.25f, 0f, 100.75f, -0.5f, 3f, 1e10f, -1e-3f, 7f, 0.125f, -64f, 2.5f, -0f };
	private static readonly double[] doubles = { 1.5, -2.25, 0, 100.75, -0.5, 3, 1e10, -1e-3, 7, 0.125, -64, 2.5, -0.0 };
	private static readonly long[] numbers = { 5, 1000, -9, -3, 77, 1 << 20, 250, -70000 };

	private static long Scalar(int which) => numbers[which % numbers.Length];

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
	private static Vector<T> Numbers<T>(Func<int, int, ulong> values, int which) where T : struct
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
		}, which);
	}

	/// <summary>
	/// A mask the first-fault register keeps. The register has a bit for every byte, and it holds masks that are
	/// true up to a byte and false from there on (a first fault ends the true ones): the Cortex-A720 reads any
	/// other mask back as its leading true bytes alone, while a compiler that sees the write and the read may
	/// hand on what was written. So for bytes: all elements, the first half or the first one. For wider elements,
	/// whose mask has one bit in every two, four or eight: the first element or none.
	/// </summary>
	private static Vector<T> Leading<T>(int which) where T : struct
	{
		if (Unsafe.SizeOf<T>() > 1) return Numbers<T>((element, count) => element == 0 && which % 2 == 0 ? ulong.MaxValue : 0, which);
		return Numbers<T>((element, count) => element < ((which % 3) switch { 0 => count, 1 => (count + 1) / 2, _ => 1 }) ? ulong.MaxValue : 0, which);
	}

	/// <summary>Places in the memory, each another one, as indices of elements and as distances in bytes.</summary>
	private static Vector<T> Indices<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 3 + which * 2 + 1) % 8), which);
	private static Vector<T> Offsets<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 3 + which * 2 + 1) % 8 * 8), which);
	private static Vector<ulong> Addresses(byte* buffer, int which) => Numbers<ulong>((element, count) => (ulong)buffer + (ulong)((element * 3 + which * 2 + 1) % 8 * 8), which);

	/// <summary>Indices into a vector, two of them behind its end.</summary>
	private static Vector<T> Small<T>(int which) where T : struct => Numbers<T>((element, count) => (ulong)((element * 5 + which * 3) % (count + 2)), which);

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
	private static void Out(string name, long value) => Console.WriteLine(name + ": " + value);
	private static void Out(string name, ulong value) => Console.WriteLine(name + ": " + value);
	private static void Out(string name, float value) => Console.WriteLine(name + ": " + Text(value));
	private static void Out(string name, double value) => Console.WriteLine(name + ": " + Text(value));

	/// <summary>How many elements of a mask are set.</summary>
	private static int Active<T>(Vector<T> mask) where T : struct
	{
		int size = Unsafe.SizeOf<T>(), count = 0;
		byte* bytes = stackalloc byte[16];
		Unsafe.WriteUnaligned(bytes, mask);
		for (int element = 0; element < 16 / size; element++)
		{
			if (bytes[element * size] != 0) count++;
		}
		return count;
	}

	/// <summary>
	/// The result of a count on an unsigned number. The instruction (UQINCP, UQDECP) stops at the ends of the
	/// unsigned type. .NET 11 stops at the ends of the signed type of the same size, so where the two differ the
	/// line says which of them the result is, and the expected output has the instruction.
	/// </summary>
	private static void Counted(string name, ulong result, ulong value, int count, bool up, int bits)
	{
		ulong unsigned, signed;
		if (bits == 32)
		{
			long number = (uint)value;
			unsigned = (ulong)Math.Clamp(up ? number + count : number - count, 0L, uint.MaxValue);
			long signedNumber = (int)(uint)value;
			signed = (ulong)Math.Clamp(up ? signedNumber + count : signedNumber - count, int.MinValue, int.MaxValue);
		}
		else
		{
			ulong moved = unchecked(up ? value + (ulong)count : value - (ulong)count);
			unsigned = up ? (moved < value ? ulong.MaxValue : moved) : (moved > value ? 0UL : moved);
			long signedNumber = (long)value, signedMoved = unchecked(up ? signedNumber + count : signedNumber - count);
			signed = (ulong)(up ? (signedMoved < signedNumber ? long.MaxValue : signedMoved) : (signedMoved > signedNumber ? long.MinValue : signedMoved));
		}
		if (unsigned == signed && result == unsigned) Console.WriteLine(name + ": " + result);
		else if (result == unsigned) Console.WriteLine(name + ": stops as an unsigned number, as the instruction does");
		else if (result == signed) Console.WriteLine(name + ": stops as a signed number, as .NET 11 does");
		else Console.WriteLine(name + ": " + result + " is neither");
	}

	/// <summary>The first bytes of the memory, after a store.</summary>
	private static void Memory(string name, byte* buffer)
	{
		string text = "";
		for (int index = 0; index < 80; index++) text += buffer[index].ToString("X2");
		Console.WriteLine(name + ": " + text);
	}

	private static void More()
	{
		TestAbsoluteCompareGreaterThan();
		TestAbsoluteCompareGreaterThanOrEqual();
		TestAbsoluteCompareLessThan();
		TestAbsoluteCompareLessThanOrEqual();
		TestAddRotateComplex();
		TestBooleanNot();
		TestCompute16BitAddresses();
		TestCompute32BitAddresses();
		TestCompute64BitAddresses();
		TestCompute8BitAddresses();
		TestConditionalExtractAfterLastActiveElement();
		TestConditionalExtractAfterLastActiveElementAndReplicate();
		TestConditionalExtractLastActiveElement();
		TestConditionalExtractLastActiveElementAndReplicate();
		TestConvertToDouble();
		TestConvertToInt32();
		TestConvertToInt64();
		TestConvertToSingle();
		TestConvertToUInt32();
		TestConvertToUInt64();
		TestCreateBreakAfterMask();
		TestCreateBreakAfterPropagateMask();
		TestCreateBreakBeforeMask();
		TestCreateBreakBeforePropagateMask();
		TestCreateBreakPropagateMask();
		TestCreateMaskForFirstActiveElement();
		TestCreateMaskForNextActiveElement();
		TestDotProduct();
		TestDotProductBySelectedScalar();
		TestDuplicateSelectedScalarToVector();
		TestExtractAfterLastActiveElement();
		TestExtractAfterLastActiveElementScalar();
		TestExtractLastActiveElement();
		TestExtractLastActiveElementScalar();
		TestExtractVector();
		TestFloatingPointExponentialAccelerator();
		TestFusedMultiplyAddBySelectedScalar();
		TestFusedMultiplyAddNegated();
		TestFusedMultiplySubtractBySelectedScalar();
		TestFusedMultiplySubtractNegated();
		TestGatherPrefetch16Bit();
		TestGatherPrefetch32Bit();
		TestGatherPrefetch64Bit();
		TestGatherPrefetch8Bit();
		TestGatherVector();
		TestGatherVectorByteZeroExtend();
		TestGatherVectorByteZeroExtendFirstFaulting();
		TestGatherVectorFirstFaulting();
		TestGatherVectorInt16SignExtend();
		TestGatherVectorInt16SignExtendFirstFaulting();
		TestGatherVectorInt16WithByteOffsetsSignExtend();
		TestGatherVectorInt16WithByteOffsetsSignExtendFirstFaulting();
		TestGatherVectorInt32SignExtend();
		TestGatherVectorInt32SignExtendFirstFaulting();
		TestGatherVectorInt32WithByteOffsetsSignExtend();
		TestGatherVectorInt32WithByteOffsetsSignExtendFirstFaulting();
		TestGatherVectorSByteSignExtend();
		TestGatherVectorSByteSignExtendFirstFaulting();
		TestGatherVectorUInt16WithByteOffsetsZeroExtend();
		TestGatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting();
		TestGatherVectorUInt16ZeroExtend();
		TestGatherVectorUInt16ZeroExtendFirstFaulting();
		TestGatherVectorUInt32WithByteOffsetsZeroExtend();
		TestGatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting();
		TestGatherVectorUInt32ZeroExtend();
		TestGatherVectorUInt32ZeroExtendFirstFaulting();
		TestGatherVectorWithByteOffsetFirstFaulting();
		TestGatherVectorWithByteOffsets();
		TestGetFfrByte();
		TestGetFfrDouble();
		TestGetFfrInt16();
		TestGetFfrInt32();
		TestGetFfrInt64();
		TestGetFfrSByte();
		TestGetFfrSingle();
		TestGetFfrUInt16();
		TestGetFfrUInt32();
		TestGetFfrUInt64();
		TestInsertIntoShiftedVector();
		TestLeadingSignCount();
		TestLeadingZeroCount();
		TestLoad2xVectorAndUnzip();
		TestLoad3xVectorAndUnzip();
		TestLoad4xVectorAndUnzip();
		TestLoadVector128AndReplicateToVector();
		TestLoadVectorByteNonFaultingZeroExtendToInt16();
		TestLoadVectorByteNonFaultingZeroExtendToInt32();
		TestLoadVectorByteNonFaultingZeroExtendToInt64();
		TestLoadVectorByteNonFaultingZeroExtendToUInt16();
		TestLoadVectorByteNonFaultingZeroExtendToUInt32();
		TestLoadVectorByteNonFaultingZeroExtendToUInt64();
		TestLoadVectorByteZeroExtendFirstFaulting();
		TestLoadVectorByteZeroExtendToInt16();
		TestLoadVectorByteZeroExtendToInt32();
		TestLoadVectorByteZeroExtendToInt64();
		TestLoadVectorByteZeroExtendToUInt16();
		TestLoadVectorByteZeroExtendToUInt32();
		TestLoadVectorByteZeroExtendToUInt64();
		TestLoadVectorFirstFaulting();
		TestLoadVectorInt16NonFaultingSignExtendToInt32();
		TestLoadVectorInt16NonFaultingSignExtendToInt64();
		TestLoadVectorInt16NonFaultingSignExtendToUInt32();
		TestLoadVectorInt16NonFaultingSignExtendToUInt64();
		TestLoadVectorInt16SignExtendFirstFaulting();
		TestLoadVectorInt16SignExtendToInt32();
		TestLoadVectorInt16SignExtendToInt64();
		TestLoadVectorInt16SignExtendToUInt32();
		TestLoadVectorInt16SignExtendToUInt64();
		TestLoadVectorInt32NonFaultingSignExtendToInt64();
		TestLoadVectorInt32NonFaultingSignExtendToUInt64();
		TestLoadVectorInt32SignExtendFirstFaulting();
		TestLoadVectorInt32SignExtendToInt64();
		TestLoadVectorInt32SignExtendToUInt64();
		TestLoadVectorNonFaulting();
		TestLoadVectorSByteNonFaultingSignExtendToInt16();
		TestLoadVectorSByteNonFaultingSignExtendToInt32();
		TestLoadVectorSByteNonFaultingSignExtendToInt64();
		TestLoadVectorSByteNonFaultingSignExtendToUInt16();
		TestLoadVectorSByteNonFaultingSignExtendToUInt32();
		TestLoadVectorSByteNonFaultingSignExtendToUInt64();
		TestLoadVectorSByteSignExtendFirstFaulting();
		TestLoadVectorSByteSignExtendToInt16();
		TestLoadVectorSByteSignExtendToInt32();
		TestLoadVectorSByteSignExtendToInt64();
		TestLoadVectorSByteSignExtendToUInt16();
		TestLoadVectorSByteSignExtendToUInt32();
		TestLoadVectorSByteSignExtendToUInt64();
		TestLoadVectorUInt16NonFaultingZeroExtendToInt32();
		TestLoadVectorUInt16NonFaultingZeroExtendToInt64();
		TestLoadVectorUInt16NonFaultingZeroExtendToUInt32();
		TestLoadVectorUInt16NonFaultingZeroExtendToUInt64();
		TestLoadVectorUInt16ZeroExtendFirstFaulting();
		TestLoadVectorUInt16ZeroExtendToInt32();
		TestLoadVectorUInt16ZeroExtendToInt64();
		TestLoadVectorUInt16ZeroExtendToUInt32();
		TestLoadVectorUInt16ZeroExtendToUInt64();
		TestLoadVectorUInt32NonFaultingZeroExtendToInt64();
		TestLoadVectorUInt32NonFaultingZeroExtendToUInt64();
		TestLoadVectorUInt32ZeroExtendFirstFaulting();
		TestLoadVectorUInt32ZeroExtendToInt64();
		TestLoadVectorUInt32ZeroExtendToUInt64();
		TestMultiplyAddRotateComplex();
		TestMultiplyAddRotateComplexBySelectedScalar();
		TestMultiplyBySelectedScalar();
		TestMultiplyExtended();
		TestPopCount();
		TestPrefetch16Bit();
		TestPrefetch32Bit();
		TestPrefetch64Bit();
		TestPrefetch8Bit();
		TestReciprocalEstimate();
		TestReciprocalExponent();
		TestReciprocalSqrtEstimate();
		TestReciprocalSqrtStep();
		TestReciprocalStep();
		TestReverseBits();
		TestReverseElement();
		TestReverseElement16();
		TestReverseElement32();
		TestReverseElement8();
		TestRoundAwayFromZero();
		TestRoundToNearest();
		TestRoundToNegativeInfinity();
		TestRoundToPositiveInfinity();
		TestRoundToZero();
		TestSaturatingDecrementBy16BitElementCount();
		TestSaturatingDecrementBy32BitElementCount();
		TestSaturatingDecrementBy64BitElementCount();
		TestSaturatingDecrementBy8BitElementCount();
		TestSaturatingDecrementByActiveElementCount();
		TestSaturatingIncrementBy16BitElementCount();
		TestSaturatingIncrementBy32BitElementCount();
		TestSaturatingIncrementBy64BitElementCount();
		TestSaturatingIncrementBy8BitElementCount();
		TestSaturatingIncrementByActiveElementCount();
		TestScale();
		TestScatter();
		TestScatter16BitNarrowing();
		TestScatter16BitWithByteOffsetsNarrowing();
		TestScatter32BitNarrowing();
		TestScatter32BitWithByteOffsetsNarrowing();
		TestScatter8BitNarrowing();
		TestScatter8BitWithByteOffsetsNarrowing();
		TestScatterWithByteOffsets();
		TestSetFfr();
		TestShiftRightArithmeticForDivide();
		TestSignExtend16();
		TestSignExtend32();
		TestSignExtend8();
		TestSignExtendWideningLower();
		TestSignExtendWideningUpper();
		TestSplice();
		TestStoreAndZip();
		TestStoreNarrowing();
		TestTransposeEven();
		TestTransposeOdd();
		TestTrigonometricMultiplyAddCoefficient();
		TestTrigonometricSelectCoefficient();
		TestTrigonometricStartingValue();
		TestUnzipEven();
		TestUnzipOdd();
		TestVectorTableLookup();
		TestZeroExtend16();
		TestZeroExtend32();
		TestZeroExtend8();
		TestZeroExtendWideningLower();
		TestZeroExtendWideningUpper();
		TestZipHigh();
		TestZipLow();
	}

	private static void TestAbsoluteCompareGreaterThan()
	{
		Out("AbsoluteCompareGreaterThan(<double>, <double>) 0", Sve.AbsoluteCompareGreaterThan(Data<double>(0), Data<double>(1)));
		Out("AbsoluteCompareGreaterThan(<double>, <double>) 1", Sve.AbsoluteCompareGreaterThan(Data<double>(3), Data<double>(4)));
		Out("AbsoluteCompareGreaterThan(<float>, <float>) 0", Sve.AbsoluteCompareGreaterThan(Data<float>(0), Data<float>(1)));
		Out("AbsoluteCompareGreaterThan(<float>, <float>) 1", Sve.AbsoluteCompareGreaterThan(Data<float>(3), Data<float>(4)));
	}

	private static void TestAbsoluteCompareGreaterThanOrEqual()
	{
		Out("AbsoluteCompareGreaterThanOrEqual(<double>, <double>) 0", Sve.AbsoluteCompareGreaterThanOrEqual(Data<double>(0), Data<double>(1)));
		Out("AbsoluteCompareGreaterThanOrEqual(<double>, <double>) 1", Sve.AbsoluteCompareGreaterThanOrEqual(Data<double>(3), Data<double>(4)));
		Out("AbsoluteCompareGreaterThanOrEqual(<float>, <float>) 0", Sve.AbsoluteCompareGreaterThanOrEqual(Data<float>(0), Data<float>(1)));
		Out("AbsoluteCompareGreaterThanOrEqual(<float>, <float>) 1", Sve.AbsoluteCompareGreaterThanOrEqual(Data<float>(3), Data<float>(4)));
	}

	private static void TestAbsoluteCompareLessThan()
	{
		Out("AbsoluteCompareLessThan(<double>, <double>) 0", Sve.AbsoluteCompareLessThan(Data<double>(0), Data<double>(1)));
		Out("AbsoluteCompareLessThan(<double>, <double>) 1", Sve.AbsoluteCompareLessThan(Data<double>(3), Data<double>(4)));
		Out("AbsoluteCompareLessThan(<float>, <float>) 0", Sve.AbsoluteCompareLessThan(Data<float>(0), Data<float>(1)));
		Out("AbsoluteCompareLessThan(<float>, <float>) 1", Sve.AbsoluteCompareLessThan(Data<float>(3), Data<float>(4)));
	}

	private static void TestAbsoluteCompareLessThanOrEqual()
	{
		Out("AbsoluteCompareLessThanOrEqual(<double>, <double>) 0", Sve.AbsoluteCompareLessThanOrEqual(Data<double>(0), Data<double>(1)));
		Out("AbsoluteCompareLessThanOrEqual(<double>, <double>) 1", Sve.AbsoluteCompareLessThanOrEqual(Data<double>(3), Data<double>(4)));
		Out("AbsoluteCompareLessThanOrEqual(<float>, <float>) 0", Sve.AbsoluteCompareLessThanOrEqual(Data<float>(0), Data<float>(1)));
		Out("AbsoluteCompareLessThanOrEqual(<float>, <float>) 1", Sve.AbsoluteCompareLessThanOrEqual(Data<float>(3), Data<float>(4)));
	}

	private static void TestAddRotateComplex()
	{
		Out("AddRotateComplex(<double>, <double>, byte) 0", Sve.AddRotateComplex(Data<double>(0), Data<double>(1), 0));
		Out("AddRotateComplex(<double>, <double>, byte) 1", Sve.AddRotateComplex(Data<double>(3), Data<double>(4), 1));
		Out("AddRotateComplex(<float>, <float>, byte) 0", Sve.AddRotateComplex(Data<float>(0), Data<float>(1), 0));
		Out("AddRotateComplex(<float>, <float>, byte) 1", Sve.AddRotateComplex(Data<float>(3), Data<float>(4), 1));
	}

	private static void TestBooleanNot()
	{
		Out("BooleanNot(<byte>) 0", Sve.BooleanNot(Data<byte>(0)));
		Out("BooleanNot(<byte>) 1", Sve.BooleanNot(Data<byte>(3)));
		Out("BooleanNot(<int>) 0", Sve.BooleanNot(Data<int>(0)));
		Out("BooleanNot(<int>) 1", Sve.BooleanNot(Data<int>(3)));
		Out("BooleanNot(<long>) 0", Sve.BooleanNot(Data<long>(0)));
		Out("BooleanNot(<long>) 1", Sve.BooleanNot(Data<long>(3)));
		Out("BooleanNot(<sbyte>) 0", Sve.BooleanNot(Data<sbyte>(0)));
		Out("BooleanNot(<sbyte>) 1", Sve.BooleanNot(Data<sbyte>(3)));
		Out("BooleanNot(<short>) 0", Sve.BooleanNot(Data<short>(0)));
		Out("BooleanNot(<short>) 1", Sve.BooleanNot(Data<short>(3)));
		Out("BooleanNot(<uint>) 0", Sve.BooleanNot(Data<uint>(0)));
		Out("BooleanNot(<uint>) 1", Sve.BooleanNot(Data<uint>(3)));
		Out("BooleanNot(<ulong>) 0", Sve.BooleanNot(Data<ulong>(0)));
		Out("BooleanNot(<ulong>) 1", Sve.BooleanNot(Data<ulong>(3)));
		Out("BooleanNot(<ushort>) 0", Sve.BooleanNot(Data<ushort>(0)));
		Out("BooleanNot(<ushort>) 1", Sve.BooleanNot(Data<ushort>(3)));
	}

	private static void TestCompute16BitAddresses()
	{
		Out("Compute16BitAddresses(<uint>, <int>) 0", Sve.Compute16BitAddresses(Data<uint>(0), Data<int>(1)));
		Out("Compute16BitAddresses(<uint>, <int>) 1", Sve.Compute16BitAddresses(Data<uint>(3), Data<int>(4)));
		Out("Compute16BitAddresses(<uint>, <uint>) 0", Sve.Compute16BitAddresses(Data<uint>(0), Data<uint>(1)));
		Out("Compute16BitAddresses(<uint>, <uint>) 1", Sve.Compute16BitAddresses(Data<uint>(3), Data<uint>(4)));
		Out("Compute16BitAddresses(<ulong>, <long>) 0", Sve.Compute16BitAddresses(Data<ulong>(0), Data<long>(1)));
		Out("Compute16BitAddresses(<ulong>, <long>) 1", Sve.Compute16BitAddresses(Data<ulong>(3), Data<long>(4)));
		Out("Compute16BitAddresses(<ulong>, <ulong>) 0", Sve.Compute16BitAddresses(Data<ulong>(0), Data<ulong>(1)));
		Out("Compute16BitAddresses(<ulong>, <ulong>) 1", Sve.Compute16BitAddresses(Data<ulong>(3), Data<ulong>(4)));
	}

	private static void TestCompute32BitAddresses()
	{
		Out("Compute32BitAddresses(<uint>, <int>) 0", Sve.Compute32BitAddresses(Data<uint>(0), Data<int>(1)));
		Out("Compute32BitAddresses(<uint>, <int>) 1", Sve.Compute32BitAddresses(Data<uint>(3), Data<int>(4)));
		Out("Compute32BitAddresses(<uint>, <uint>) 0", Sve.Compute32BitAddresses(Data<uint>(0), Data<uint>(1)));
		Out("Compute32BitAddresses(<uint>, <uint>) 1", Sve.Compute32BitAddresses(Data<uint>(3), Data<uint>(4)));
		Out("Compute32BitAddresses(<ulong>, <long>) 0", Sve.Compute32BitAddresses(Data<ulong>(0), Data<long>(1)));
		Out("Compute32BitAddresses(<ulong>, <long>) 1", Sve.Compute32BitAddresses(Data<ulong>(3), Data<long>(4)));
		Out("Compute32BitAddresses(<ulong>, <ulong>) 0", Sve.Compute32BitAddresses(Data<ulong>(0), Data<ulong>(1)));
		Out("Compute32BitAddresses(<ulong>, <ulong>) 1", Sve.Compute32BitAddresses(Data<ulong>(3), Data<ulong>(4)));
	}

	private static void TestCompute64BitAddresses()
	{
		Out("Compute64BitAddresses(<uint>, <int>) 0", Sve.Compute64BitAddresses(Data<uint>(0), Data<int>(1)));
		Out("Compute64BitAddresses(<uint>, <int>) 1", Sve.Compute64BitAddresses(Data<uint>(3), Data<int>(4)));
		Out("Compute64BitAddresses(<uint>, <uint>) 0", Sve.Compute64BitAddresses(Data<uint>(0), Data<uint>(1)));
		Out("Compute64BitAddresses(<uint>, <uint>) 1", Sve.Compute64BitAddresses(Data<uint>(3), Data<uint>(4)));
		Out("Compute64BitAddresses(<ulong>, <long>) 0", Sve.Compute64BitAddresses(Data<ulong>(0), Data<long>(1)));
		Out("Compute64BitAddresses(<ulong>, <long>) 1", Sve.Compute64BitAddresses(Data<ulong>(3), Data<long>(4)));
		Out("Compute64BitAddresses(<ulong>, <ulong>) 0", Sve.Compute64BitAddresses(Data<ulong>(0), Data<ulong>(1)));
		Out("Compute64BitAddresses(<ulong>, <ulong>) 1", Sve.Compute64BitAddresses(Data<ulong>(3), Data<ulong>(4)));
	}

	private static void TestCompute8BitAddresses()
	{
		Out("Compute8BitAddresses(<uint>, <int>) 0", Sve.Compute8BitAddresses(Data<uint>(0), Data<int>(1)));
		Out("Compute8BitAddresses(<uint>, <int>) 1", Sve.Compute8BitAddresses(Data<uint>(3), Data<int>(4)));
		Out("Compute8BitAddresses(<uint>, <uint>) 0", Sve.Compute8BitAddresses(Data<uint>(0), Data<uint>(1)));
		Out("Compute8BitAddresses(<uint>, <uint>) 1", Sve.Compute8BitAddresses(Data<uint>(3), Data<uint>(4)));
		Out("Compute8BitAddresses(<ulong>, <long>) 0", Sve.Compute8BitAddresses(Data<ulong>(0), Data<long>(1)));
		Out("Compute8BitAddresses(<ulong>, <long>) 1", Sve.Compute8BitAddresses(Data<ulong>(3), Data<long>(4)));
		Out("Compute8BitAddresses(<ulong>, <ulong>) 0", Sve.Compute8BitAddresses(Data<ulong>(0), Data<ulong>(1)));
		Out("Compute8BitAddresses(<ulong>, <ulong>) 1", Sve.Compute8BitAddresses(Data<ulong>(3), Data<ulong>(4)));
	}

	private static void TestConditionalExtractAfterLastActiveElement()
	{
		Out("ConditionalExtractAfterLastActiveElement(<byte>, <byte>, <byte>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<byte>, <byte>, <byte>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<byte>(1), Data<byte>(4), Data<byte>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<byte>, byte, <byte>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<byte>(0), (byte)Scalar(1), Data<byte>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<byte>, byte, <byte>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<byte>(1), (byte)Scalar(4), Data<byte>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<double>, <double>, <double>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<double>(0), Data<double>(1), Data<double>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<double>, <double>, <double>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<double>(1), Data<double>(4), Data<double>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<double>, double, <double>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<double>(0), (double)Scalar(1), Data<double>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<double>, double, <double>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<double>(1), (double)Scalar(4), Data<double>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<float>, <float>, <float>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<float>(0), Data<float>(1), Data<float>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<float>, <float>, <float>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<float>(1), Data<float>(4), Data<float>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<float>, float, <float>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<float>(0), (float)Scalar(1), Data<float>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<float>, float, <float>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<float>(1), (float)Scalar(4), Data<float>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<int>, <int>, <int>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<int>(0), Data<int>(1), Data<int>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<int>, <int>, <int>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<int>(1), Data<int>(4), Data<int>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<int>, int, <int>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<int>(0), (int)Scalar(1), Data<int>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<int>, int, <int>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<int>(1), (int)Scalar(4), Data<int>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<long>, <long>, <long>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<long>(0), Data<long>(1), Data<long>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<long>, <long>, <long>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<long>(1), Data<long>(4), Data<long>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<long>, long, <long>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<long>(0), (long)Scalar(1), Data<long>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<long>, long, <long>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<long>(1), (long)Scalar(4), Data<long>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<sbyte>, <sbyte>, <sbyte>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<sbyte>, <sbyte>, <sbyte>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<sbyte>(1), Data<sbyte>(4), Data<sbyte>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<sbyte>, sbyte, <sbyte>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<sbyte>(0), (sbyte)Scalar(1), Data<sbyte>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<sbyte>, sbyte, <sbyte>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<sbyte>(1), (sbyte)Scalar(4), Data<sbyte>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<short>, <short>, <short>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<short>(0), Data<short>(1), Data<short>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<short>, <short>, <short>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<short>(1), Data<short>(4), Data<short>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<short>, short, <short>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<short>(0), (short)Scalar(1), Data<short>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<short>, short, <short>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<short>(1), (short)Scalar(4), Data<short>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<uint>, <uint>, <uint>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<uint>, <uint>, <uint>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<uint>(1), Data<uint>(4), Data<uint>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<uint>, uint, <uint>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<uint>(0), (uint)Scalar(1), Data<uint>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<uint>, uint, <uint>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<uint>(1), (uint)Scalar(4), Data<uint>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<ulong>, <ulong>, <ulong>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<ulong>, <ulong>, <ulong>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<ulong>(1), Data<ulong>(4), Data<ulong>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<ulong>, ulong, <ulong>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<ulong>(0), (ulong)Scalar(1), Data<ulong>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<ulong>, ulong, <ulong>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<ulong>(1), (ulong)Scalar(4), Data<ulong>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<ushort>, <ushort>, <ushort>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<ushort>, <ushort>, <ushort>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<ushort>(1), Data<ushort>(4), Data<ushort>(5)));
		Out("ConditionalExtractAfterLastActiveElement(<ushort>, ushort, <ushort>) 0", Sve.ConditionalExtractAfterLastActiveElement(Mask<ushort>(0), (ushort)Scalar(1), Data<ushort>(2)));
		Out("ConditionalExtractAfterLastActiveElement(<ushort>, ushort, <ushort>) 1", Sve.ConditionalExtractAfterLastActiveElement(Mask<ushort>(1), (ushort)Scalar(4), Data<ushort>(5)));
	}

	private static void TestConditionalExtractAfterLastActiveElementAndReplicate()
	{
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<byte>, <byte>, <byte>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<byte>, <byte>, <byte>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<byte>(1), Data<byte>(4), Data<byte>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<double>, <double>, <double>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<double>(0), Data<double>(1), Data<double>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<double>, <double>, <double>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<double>(1), Data<double>(4), Data<double>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<float>, <float>, <float>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<float>(0), Data<float>(1), Data<float>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<float>, <float>, <float>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<float>(1), Data<float>(4), Data<float>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<int>, <int>, <int>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<int>(0), Data<int>(1), Data<int>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<int>, <int>, <int>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<int>(1), Data<int>(4), Data<int>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<long>, <long>, <long>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<long>(0), Data<long>(1), Data<long>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<long>, <long>, <long>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<long>(1), Data<long>(4), Data<long>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<sbyte>, <sbyte>, <sbyte>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<sbyte>, <sbyte>, <sbyte>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<sbyte>(1), Data<sbyte>(4), Data<sbyte>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<short>, <short>, <short>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<short>(0), Data<short>(1), Data<short>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<short>, <short>, <short>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<short>(1), Data<short>(4), Data<short>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<uint>, <uint>, <uint>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<uint>, <uint>, <uint>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<uint>(1), Data<uint>(4), Data<uint>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<ulong>, <ulong>, <ulong>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<ulong>, <ulong>, <ulong>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<ulong>(1), Data<ulong>(4), Data<ulong>(5)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<ushort>, <ushort>, <ushort>) 0", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("ConditionalExtractAfterLastActiveElementAndReplicate(<ushort>, <ushort>, <ushort>) 1", Sve.ConditionalExtractAfterLastActiveElementAndReplicate(Mask<ushort>(1), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestConditionalExtractLastActiveElement()
	{
		Out("ConditionalExtractLastActiveElement(<byte>, <byte>, <byte>) 0", Sve.ConditionalExtractLastActiveElement(Mask<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("ConditionalExtractLastActiveElement(<byte>, <byte>, <byte>) 1", Sve.ConditionalExtractLastActiveElement(Mask<byte>(1), Data<byte>(4), Data<byte>(5)));
		Out("ConditionalExtractLastActiveElement(<byte>, byte, <byte>) 0", Sve.ConditionalExtractLastActiveElement(Mask<byte>(0), (byte)Scalar(1), Data<byte>(2)));
		Out("ConditionalExtractLastActiveElement(<byte>, byte, <byte>) 1", Sve.ConditionalExtractLastActiveElement(Mask<byte>(1), (byte)Scalar(4), Data<byte>(5)));
		Out("ConditionalExtractLastActiveElement(<double>, <double>, <double>) 0", Sve.ConditionalExtractLastActiveElement(Mask<double>(0), Data<double>(1), Data<double>(2)));
		Out("ConditionalExtractLastActiveElement(<double>, <double>, <double>) 1", Sve.ConditionalExtractLastActiveElement(Mask<double>(1), Data<double>(4), Data<double>(5)));
		Out("ConditionalExtractLastActiveElement(<double>, double, <double>) 0", Sve.ConditionalExtractLastActiveElement(Mask<double>(0), (double)Scalar(1), Data<double>(2)));
		Out("ConditionalExtractLastActiveElement(<double>, double, <double>) 1", Sve.ConditionalExtractLastActiveElement(Mask<double>(1), (double)Scalar(4), Data<double>(5)));
		Out("ConditionalExtractLastActiveElement(<float>, <float>, <float>) 0", Sve.ConditionalExtractLastActiveElement(Mask<float>(0), Data<float>(1), Data<float>(2)));
		Out("ConditionalExtractLastActiveElement(<float>, <float>, <float>) 1", Sve.ConditionalExtractLastActiveElement(Mask<float>(1), Data<float>(4), Data<float>(5)));
		Out("ConditionalExtractLastActiveElement(<float>, float, <float>) 0", Sve.ConditionalExtractLastActiveElement(Mask<float>(0), (float)Scalar(1), Data<float>(2)));
		Out("ConditionalExtractLastActiveElement(<float>, float, <float>) 1", Sve.ConditionalExtractLastActiveElement(Mask<float>(1), (float)Scalar(4), Data<float>(5)));
		Out("ConditionalExtractLastActiveElement(<int>, <int>, <int>) 0", Sve.ConditionalExtractLastActiveElement(Mask<int>(0), Data<int>(1), Data<int>(2)));
		Out("ConditionalExtractLastActiveElement(<int>, <int>, <int>) 1", Sve.ConditionalExtractLastActiveElement(Mask<int>(1), Data<int>(4), Data<int>(5)));
		Out("ConditionalExtractLastActiveElement(<int>, int, <int>) 0", Sve.ConditionalExtractLastActiveElement(Mask<int>(0), (int)Scalar(1), Data<int>(2)));
		Out("ConditionalExtractLastActiveElement(<int>, int, <int>) 1", Sve.ConditionalExtractLastActiveElement(Mask<int>(1), (int)Scalar(4), Data<int>(5)));
		Out("ConditionalExtractLastActiveElement(<long>, <long>, <long>) 0", Sve.ConditionalExtractLastActiveElement(Mask<long>(0), Data<long>(1), Data<long>(2)));
		Out("ConditionalExtractLastActiveElement(<long>, <long>, <long>) 1", Sve.ConditionalExtractLastActiveElement(Mask<long>(1), Data<long>(4), Data<long>(5)));
		Out("ConditionalExtractLastActiveElement(<long>, long, <long>) 0", Sve.ConditionalExtractLastActiveElement(Mask<long>(0), (long)Scalar(1), Data<long>(2)));
		Out("ConditionalExtractLastActiveElement(<long>, long, <long>) 1", Sve.ConditionalExtractLastActiveElement(Mask<long>(1), (long)Scalar(4), Data<long>(5)));
		Out("ConditionalExtractLastActiveElement(<sbyte>, <sbyte>, <sbyte>) 0", Sve.ConditionalExtractLastActiveElement(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("ConditionalExtractLastActiveElement(<sbyte>, <sbyte>, <sbyte>) 1", Sve.ConditionalExtractLastActiveElement(Mask<sbyte>(1), Data<sbyte>(4), Data<sbyte>(5)));
		Out("ConditionalExtractLastActiveElement(<sbyte>, sbyte, <sbyte>) 0", Sve.ConditionalExtractLastActiveElement(Mask<sbyte>(0), (sbyte)Scalar(1), Data<sbyte>(2)));
		Out("ConditionalExtractLastActiveElement(<sbyte>, sbyte, <sbyte>) 1", Sve.ConditionalExtractLastActiveElement(Mask<sbyte>(1), (sbyte)Scalar(4), Data<sbyte>(5)));
		Out("ConditionalExtractLastActiveElement(<short>, <short>, <short>) 0", Sve.ConditionalExtractLastActiveElement(Mask<short>(0), Data<short>(1), Data<short>(2)));
		Out("ConditionalExtractLastActiveElement(<short>, <short>, <short>) 1", Sve.ConditionalExtractLastActiveElement(Mask<short>(1), Data<short>(4), Data<short>(5)));
		Out("ConditionalExtractLastActiveElement(<short>, short, <short>) 0", Sve.ConditionalExtractLastActiveElement(Mask<short>(0), (short)Scalar(1), Data<short>(2)));
		Out("ConditionalExtractLastActiveElement(<short>, short, <short>) 1", Sve.ConditionalExtractLastActiveElement(Mask<short>(1), (short)Scalar(4), Data<short>(5)));
		Out("ConditionalExtractLastActiveElement(<uint>, <uint>, <uint>) 0", Sve.ConditionalExtractLastActiveElement(Mask<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("ConditionalExtractLastActiveElement(<uint>, <uint>, <uint>) 1", Sve.ConditionalExtractLastActiveElement(Mask<uint>(1), Data<uint>(4), Data<uint>(5)));
		Out("ConditionalExtractLastActiveElement(<uint>, uint, <uint>) 0", Sve.ConditionalExtractLastActiveElement(Mask<uint>(0), (uint)Scalar(1), Data<uint>(2)));
		Out("ConditionalExtractLastActiveElement(<uint>, uint, <uint>) 1", Sve.ConditionalExtractLastActiveElement(Mask<uint>(1), (uint)Scalar(4), Data<uint>(5)));
		Out("ConditionalExtractLastActiveElement(<ulong>, <ulong>, <ulong>) 0", Sve.ConditionalExtractLastActiveElement(Mask<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("ConditionalExtractLastActiveElement(<ulong>, <ulong>, <ulong>) 1", Sve.ConditionalExtractLastActiveElement(Mask<ulong>(1), Data<ulong>(4), Data<ulong>(5)));
		Out("ConditionalExtractLastActiveElement(<ulong>, ulong, <ulong>) 0", Sve.ConditionalExtractLastActiveElement(Mask<ulong>(0), (ulong)Scalar(1), Data<ulong>(2)));
		Out("ConditionalExtractLastActiveElement(<ulong>, ulong, <ulong>) 1", Sve.ConditionalExtractLastActiveElement(Mask<ulong>(1), (ulong)Scalar(4), Data<ulong>(5)));
		Out("ConditionalExtractLastActiveElement(<ushort>, <ushort>, <ushort>) 0", Sve.ConditionalExtractLastActiveElement(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("ConditionalExtractLastActiveElement(<ushort>, <ushort>, <ushort>) 1", Sve.ConditionalExtractLastActiveElement(Mask<ushort>(1), Data<ushort>(4), Data<ushort>(5)));
		Out("ConditionalExtractLastActiveElement(<ushort>, ushort, <ushort>) 0", Sve.ConditionalExtractLastActiveElement(Mask<ushort>(0), (ushort)Scalar(1), Data<ushort>(2)));
		Out("ConditionalExtractLastActiveElement(<ushort>, ushort, <ushort>) 1", Sve.ConditionalExtractLastActiveElement(Mask<ushort>(1), (ushort)Scalar(4), Data<ushort>(5)));
	}

	private static void TestConditionalExtractLastActiveElementAndReplicate()
	{
		Out("ConditionalExtractLastActiveElementAndReplicate(<byte>, <byte>, <byte>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<byte>, <byte>, <byte>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<byte>(1), Data<byte>(4), Data<byte>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<double>, <double>, <double>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<double>(0), Data<double>(1), Data<double>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<double>, <double>, <double>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<double>(1), Data<double>(4), Data<double>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<float>, <float>, <float>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<float>(0), Data<float>(1), Data<float>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<float>, <float>, <float>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<float>(1), Data<float>(4), Data<float>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<int>, <int>, <int>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<int>(0), Data<int>(1), Data<int>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<int>, <int>, <int>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<int>(1), Data<int>(4), Data<int>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<long>, <long>, <long>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<long>(0), Data<long>(1), Data<long>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<long>, <long>, <long>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<long>(1), Data<long>(4), Data<long>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<sbyte>, <sbyte>, <sbyte>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<sbyte>, <sbyte>, <sbyte>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<sbyte>(1), Data<sbyte>(4), Data<sbyte>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<short>, <short>, <short>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<short>(0), Data<short>(1), Data<short>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<short>, <short>, <short>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<short>(1), Data<short>(4), Data<short>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<uint>, <uint>, <uint>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<uint>, <uint>, <uint>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<uint>(1), Data<uint>(4), Data<uint>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<ulong>, <ulong>, <ulong>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<ulong>, <ulong>, <ulong>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<ulong>(1), Data<ulong>(4), Data<ulong>(5)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<ushort>, <ushort>, <ushort>) 0", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("ConditionalExtractLastActiveElementAndReplicate(<ushort>, <ushort>, <ushort>) 1", Sve.ConditionalExtractLastActiveElementAndReplicate(Mask<ushort>(1), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestConvertToDouble()
	{
		Out("ConvertToDouble(<float>) 0", Sve.ConvertToDouble(Data<float>(0)));
		Out("ConvertToDouble(<float>) 1", Sve.ConvertToDouble(Data<float>(3)));
		Out("ConvertToDouble(<int>) 0", Sve.ConvertToDouble(Data<int>(0)));
		Out("ConvertToDouble(<int>) 1", Sve.ConvertToDouble(Data<int>(3)));
		Out("ConvertToDouble(<long>) 0", Sve.ConvertToDouble(Data<long>(0)));
		Out("ConvertToDouble(<long>) 1", Sve.ConvertToDouble(Data<long>(3)));
		Out("ConvertToDouble(<uint>) 0", Sve.ConvertToDouble(Data<uint>(0)));
		Out("ConvertToDouble(<uint>) 1", Sve.ConvertToDouble(Data<uint>(3)));
		Out("ConvertToDouble(<ulong>) 0", Sve.ConvertToDouble(Data<ulong>(0)));
		Out("ConvertToDouble(<ulong>) 1", Sve.ConvertToDouble(Data<ulong>(3)));
	}

	private static void TestConvertToInt32()
	{
		Out("ConvertToInt32(<double>) 0", Sve.ConvertToInt32(Data<double>(0)));
		Out("ConvertToInt32(<double>) 1", Sve.ConvertToInt32(Data<double>(3)));
		Out("ConvertToInt32(<float>) 0", Sve.ConvertToInt32(Data<float>(0)));
		Out("ConvertToInt32(<float>) 1", Sve.ConvertToInt32(Data<float>(3)));
	}

	private static void TestConvertToInt64()
	{
		Out("ConvertToInt64(<double>) 0", Sve.ConvertToInt64(Data<double>(0)));
		Out("ConvertToInt64(<double>) 1", Sve.ConvertToInt64(Data<double>(3)));
		Out("ConvertToInt64(<float>) 0", Sve.ConvertToInt64(Data<float>(0)));
		Out("ConvertToInt64(<float>) 1", Sve.ConvertToInt64(Data<float>(3)));
	}

	private static void TestConvertToSingle()
	{
		Out("ConvertToSingle(<double>) 0", Sve.ConvertToSingle(Data<double>(0)));
		Out("ConvertToSingle(<double>) 1", Sve.ConvertToSingle(Data<double>(3)));
		Out("ConvertToSingle(<int>) 0", Sve.ConvertToSingle(Data<int>(0)));
		Out("ConvertToSingle(<int>) 1", Sve.ConvertToSingle(Data<int>(3)));
		Out("ConvertToSingle(<long>) 0", Sve.ConvertToSingle(Data<long>(0)));
		Out("ConvertToSingle(<long>) 1", Sve.ConvertToSingle(Data<long>(3)));
		Out("ConvertToSingle(<uint>) 0", Sve.ConvertToSingle(Data<uint>(0)));
		Out("ConvertToSingle(<uint>) 1", Sve.ConvertToSingle(Data<uint>(3)));
		Out("ConvertToSingle(<ulong>) 0", Sve.ConvertToSingle(Data<ulong>(0)));
		Out("ConvertToSingle(<ulong>) 1", Sve.ConvertToSingle(Data<ulong>(3)));
	}

	private static void TestConvertToUInt32()
	{
		Out("ConvertToUInt32(<double>) 0", Sve.ConvertToUInt32(Data<double>(0)));
		Out("ConvertToUInt32(<double>) 1", Sve.ConvertToUInt32(Data<double>(3)));
		Out("ConvertToUInt32(<float>) 0", Sve.ConvertToUInt32(Data<float>(0)));
		Out("ConvertToUInt32(<float>) 1", Sve.ConvertToUInt32(Data<float>(3)));
	}

	private static void TestConvertToUInt64()
	{
		Out("ConvertToUInt64(<double>) 0", Sve.ConvertToUInt64(Data<double>(0)));
		Out("ConvertToUInt64(<double>) 1", Sve.ConvertToUInt64(Data<double>(3)));
		Out("ConvertToUInt64(<float>) 0", Sve.ConvertToUInt64(Data<float>(0)));
		Out("ConvertToUInt64(<float>) 1", Sve.ConvertToUInt64(Data<float>(3)));
	}

	private static void TestCreateBreakAfterMask()
	{
		Out("CreateBreakAfterMask(<byte>, <byte>) 0", Sve.CreateBreakAfterMask(Mask<byte>(0), Mask<byte>(1)));
		Out("CreateBreakAfterMask(<byte>, <byte>) 1", Sve.CreateBreakAfterMask(Mask<byte>(1), Mask<byte>(2)));
		Out("CreateBreakAfterMask(<double>, <double>) 0", Sve.CreateBreakAfterMask(Mask<double>(0), Mask<double>(1)));
		Out("CreateBreakAfterMask(<double>, <double>) 1", Sve.CreateBreakAfterMask(Mask<double>(1), Mask<double>(2)));
		Out("CreateBreakAfterMask(<float>, <float>) 0", Sve.CreateBreakAfterMask(Mask<float>(0), Mask<float>(1)));
		Out("CreateBreakAfterMask(<float>, <float>) 1", Sve.CreateBreakAfterMask(Mask<float>(1), Mask<float>(2)));
		Out("CreateBreakAfterMask(<int>, <int>) 0", Sve.CreateBreakAfterMask(Mask<int>(0), Mask<int>(1)));
		Out("CreateBreakAfterMask(<int>, <int>) 1", Sve.CreateBreakAfterMask(Mask<int>(1), Mask<int>(2)));
		Out("CreateBreakAfterMask(<long>, <long>) 0", Sve.CreateBreakAfterMask(Mask<long>(0), Mask<long>(1)));
		Out("CreateBreakAfterMask(<long>, <long>) 1", Sve.CreateBreakAfterMask(Mask<long>(1), Mask<long>(2)));
		Out("CreateBreakAfterMask(<sbyte>, <sbyte>) 0", Sve.CreateBreakAfterMask(Mask<sbyte>(0), Mask<sbyte>(1)));
		Out("CreateBreakAfterMask(<sbyte>, <sbyte>) 1", Sve.CreateBreakAfterMask(Mask<sbyte>(1), Mask<sbyte>(2)));
		Out("CreateBreakAfterMask(<short>, <short>) 0", Sve.CreateBreakAfterMask(Mask<short>(0), Mask<short>(1)));
		Out("CreateBreakAfterMask(<short>, <short>) 1", Sve.CreateBreakAfterMask(Mask<short>(1), Mask<short>(2)));
		Out("CreateBreakAfterMask(<uint>, <uint>) 0", Sve.CreateBreakAfterMask(Mask<uint>(0), Mask<uint>(1)));
		Out("CreateBreakAfterMask(<uint>, <uint>) 1", Sve.CreateBreakAfterMask(Mask<uint>(1), Mask<uint>(2)));
		Out("CreateBreakAfterMask(<ulong>, <ulong>) 0", Sve.CreateBreakAfterMask(Mask<ulong>(0), Mask<ulong>(1)));
		Out("CreateBreakAfterMask(<ulong>, <ulong>) 1", Sve.CreateBreakAfterMask(Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateBreakAfterMask(<ushort>, <ushort>) 0", Sve.CreateBreakAfterMask(Mask<ushort>(0), Mask<ushort>(1)));
		Out("CreateBreakAfterMask(<ushort>, <ushort>) 1", Sve.CreateBreakAfterMask(Mask<ushort>(1), Mask<ushort>(2)));
	}

	private static void TestCreateBreakAfterPropagateMask()
	{
		Out("CreateBreakAfterPropagateMask(<byte>, <byte>, <byte>) 0", Sve.CreateBreakAfterPropagateMask(Mask<byte>(0), Mask<byte>(1), Mask<byte>(2)));
		Out("CreateBreakAfterPropagateMask(<byte>, <byte>, <byte>) 1", Sve.CreateBreakAfterPropagateMask(Mask<byte>(1), Mask<byte>(2), Mask<byte>(3)));
		Out("CreateBreakAfterPropagateMask(<double>, <double>, <double>) 0", Sve.CreateBreakAfterPropagateMask(Mask<double>(0), Mask<double>(1), Mask<double>(2)));
		Out("CreateBreakAfterPropagateMask(<double>, <double>, <double>) 1", Sve.CreateBreakAfterPropagateMask(Mask<double>(1), Mask<double>(2), Mask<double>(3)));
		Out("CreateBreakAfterPropagateMask(<float>, <float>, <float>) 0", Sve.CreateBreakAfterPropagateMask(Mask<float>(0), Mask<float>(1), Mask<float>(2)));
		Out("CreateBreakAfterPropagateMask(<float>, <float>, <float>) 1", Sve.CreateBreakAfterPropagateMask(Mask<float>(1), Mask<float>(2), Mask<float>(3)));
		Out("CreateBreakAfterPropagateMask(<int>, <int>, <int>) 0", Sve.CreateBreakAfterPropagateMask(Mask<int>(0), Mask<int>(1), Mask<int>(2)));
		Out("CreateBreakAfterPropagateMask(<int>, <int>, <int>) 1", Sve.CreateBreakAfterPropagateMask(Mask<int>(1), Mask<int>(2), Mask<int>(3)));
		Out("CreateBreakAfterPropagateMask(<long>, <long>, <long>) 0", Sve.CreateBreakAfterPropagateMask(Mask<long>(0), Mask<long>(1), Mask<long>(2)));
		Out("CreateBreakAfterPropagateMask(<long>, <long>, <long>) 1", Sve.CreateBreakAfterPropagateMask(Mask<long>(1), Mask<long>(2), Mask<long>(3)));
		Out("CreateBreakAfterPropagateMask(<sbyte>, <sbyte>, <sbyte>) 0", Sve.CreateBreakAfterPropagateMask(Mask<sbyte>(0), Mask<sbyte>(1), Mask<sbyte>(2)));
		Out("CreateBreakAfterPropagateMask(<sbyte>, <sbyte>, <sbyte>) 1", Sve.CreateBreakAfterPropagateMask(Mask<sbyte>(1), Mask<sbyte>(2), Mask<sbyte>(3)));
		Out("CreateBreakAfterPropagateMask(<short>, <short>, <short>) 0", Sve.CreateBreakAfterPropagateMask(Mask<short>(0), Mask<short>(1), Mask<short>(2)));
		Out("CreateBreakAfterPropagateMask(<short>, <short>, <short>) 1", Sve.CreateBreakAfterPropagateMask(Mask<short>(1), Mask<short>(2), Mask<short>(3)));
		Out("CreateBreakAfterPropagateMask(<uint>, <uint>, <uint>) 0", Sve.CreateBreakAfterPropagateMask(Mask<uint>(0), Mask<uint>(1), Mask<uint>(2)));
		Out("CreateBreakAfterPropagateMask(<uint>, <uint>, <uint>) 1", Sve.CreateBreakAfterPropagateMask(Mask<uint>(1), Mask<uint>(2), Mask<uint>(3)));
		Out("CreateBreakAfterPropagateMask(<ulong>, <ulong>, <ulong>) 0", Sve.CreateBreakAfterPropagateMask(Mask<ulong>(0), Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateBreakAfterPropagateMask(<ulong>, <ulong>, <ulong>) 1", Sve.CreateBreakAfterPropagateMask(Mask<ulong>(1), Mask<ulong>(2), Mask<ulong>(3)));
		Out("CreateBreakAfterPropagateMask(<ushort>, <ushort>, <ushort>) 0", Sve.CreateBreakAfterPropagateMask(Mask<ushort>(0), Mask<ushort>(1), Mask<ushort>(2)));
		Out("CreateBreakAfterPropagateMask(<ushort>, <ushort>, <ushort>) 1", Sve.CreateBreakAfterPropagateMask(Mask<ushort>(1), Mask<ushort>(2), Mask<ushort>(3)));
	}

	private static void TestCreateBreakBeforeMask()
	{
		Out("CreateBreakBeforeMask(<byte>, <byte>) 0", Sve.CreateBreakBeforeMask(Mask<byte>(0), Mask<byte>(1)));
		Out("CreateBreakBeforeMask(<byte>, <byte>) 1", Sve.CreateBreakBeforeMask(Mask<byte>(1), Mask<byte>(2)));
		Out("CreateBreakBeforeMask(<double>, <double>) 0", Sve.CreateBreakBeforeMask(Mask<double>(0), Mask<double>(1)));
		Out("CreateBreakBeforeMask(<double>, <double>) 1", Sve.CreateBreakBeforeMask(Mask<double>(1), Mask<double>(2)));
		Out("CreateBreakBeforeMask(<float>, <float>) 0", Sve.CreateBreakBeforeMask(Mask<float>(0), Mask<float>(1)));
		Out("CreateBreakBeforeMask(<float>, <float>) 1", Sve.CreateBreakBeforeMask(Mask<float>(1), Mask<float>(2)));
		Out("CreateBreakBeforeMask(<int>, <int>) 0", Sve.CreateBreakBeforeMask(Mask<int>(0), Mask<int>(1)));
		Out("CreateBreakBeforeMask(<int>, <int>) 1", Sve.CreateBreakBeforeMask(Mask<int>(1), Mask<int>(2)));
		Out("CreateBreakBeforeMask(<long>, <long>) 0", Sve.CreateBreakBeforeMask(Mask<long>(0), Mask<long>(1)));
		Out("CreateBreakBeforeMask(<long>, <long>) 1", Sve.CreateBreakBeforeMask(Mask<long>(1), Mask<long>(2)));
		Out("CreateBreakBeforeMask(<sbyte>, <sbyte>) 0", Sve.CreateBreakBeforeMask(Mask<sbyte>(0), Mask<sbyte>(1)));
		Out("CreateBreakBeforeMask(<sbyte>, <sbyte>) 1", Sve.CreateBreakBeforeMask(Mask<sbyte>(1), Mask<sbyte>(2)));
		Out("CreateBreakBeforeMask(<short>, <short>) 0", Sve.CreateBreakBeforeMask(Mask<short>(0), Mask<short>(1)));
		Out("CreateBreakBeforeMask(<short>, <short>) 1", Sve.CreateBreakBeforeMask(Mask<short>(1), Mask<short>(2)));
		Out("CreateBreakBeforeMask(<uint>, <uint>) 0", Sve.CreateBreakBeforeMask(Mask<uint>(0), Mask<uint>(1)));
		Out("CreateBreakBeforeMask(<uint>, <uint>) 1", Sve.CreateBreakBeforeMask(Mask<uint>(1), Mask<uint>(2)));
		Out("CreateBreakBeforeMask(<ulong>, <ulong>) 0", Sve.CreateBreakBeforeMask(Mask<ulong>(0), Mask<ulong>(1)));
		Out("CreateBreakBeforeMask(<ulong>, <ulong>) 1", Sve.CreateBreakBeforeMask(Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateBreakBeforeMask(<ushort>, <ushort>) 0", Sve.CreateBreakBeforeMask(Mask<ushort>(0), Mask<ushort>(1)));
		Out("CreateBreakBeforeMask(<ushort>, <ushort>) 1", Sve.CreateBreakBeforeMask(Mask<ushort>(1), Mask<ushort>(2)));
	}

	private static void TestCreateBreakBeforePropagateMask()
	{
		Out("CreateBreakBeforePropagateMask(<byte>, <byte>, <byte>) 0", Sve.CreateBreakBeforePropagateMask(Mask<byte>(0), Mask<byte>(1), Mask<byte>(2)));
		Out("CreateBreakBeforePropagateMask(<byte>, <byte>, <byte>) 1", Sve.CreateBreakBeforePropagateMask(Mask<byte>(1), Mask<byte>(2), Mask<byte>(3)));
		Out("CreateBreakBeforePropagateMask(<double>, <double>, <double>) 0", Sve.CreateBreakBeforePropagateMask(Mask<double>(0), Mask<double>(1), Mask<double>(2)));
		Out("CreateBreakBeforePropagateMask(<double>, <double>, <double>) 1", Sve.CreateBreakBeforePropagateMask(Mask<double>(1), Mask<double>(2), Mask<double>(3)));
		Out("CreateBreakBeforePropagateMask(<float>, <float>, <float>) 0", Sve.CreateBreakBeforePropagateMask(Mask<float>(0), Mask<float>(1), Mask<float>(2)));
		Out("CreateBreakBeforePropagateMask(<float>, <float>, <float>) 1", Sve.CreateBreakBeforePropagateMask(Mask<float>(1), Mask<float>(2), Mask<float>(3)));
		Out("CreateBreakBeforePropagateMask(<int>, <int>, <int>) 0", Sve.CreateBreakBeforePropagateMask(Mask<int>(0), Mask<int>(1), Mask<int>(2)));
		Out("CreateBreakBeforePropagateMask(<int>, <int>, <int>) 1", Sve.CreateBreakBeforePropagateMask(Mask<int>(1), Mask<int>(2), Mask<int>(3)));
		Out("CreateBreakBeforePropagateMask(<long>, <long>, <long>) 0", Sve.CreateBreakBeforePropagateMask(Mask<long>(0), Mask<long>(1), Mask<long>(2)));
		Out("CreateBreakBeforePropagateMask(<long>, <long>, <long>) 1", Sve.CreateBreakBeforePropagateMask(Mask<long>(1), Mask<long>(2), Mask<long>(3)));
		Out("CreateBreakBeforePropagateMask(<sbyte>, <sbyte>, <sbyte>) 0", Sve.CreateBreakBeforePropagateMask(Mask<sbyte>(0), Mask<sbyte>(1), Mask<sbyte>(2)));
		Out("CreateBreakBeforePropagateMask(<sbyte>, <sbyte>, <sbyte>) 1", Sve.CreateBreakBeforePropagateMask(Mask<sbyte>(1), Mask<sbyte>(2), Mask<sbyte>(3)));
		Out("CreateBreakBeforePropagateMask(<short>, <short>, <short>) 0", Sve.CreateBreakBeforePropagateMask(Mask<short>(0), Mask<short>(1), Mask<short>(2)));
		Out("CreateBreakBeforePropagateMask(<short>, <short>, <short>) 1", Sve.CreateBreakBeforePropagateMask(Mask<short>(1), Mask<short>(2), Mask<short>(3)));
		Out("CreateBreakBeforePropagateMask(<uint>, <uint>, <uint>) 0", Sve.CreateBreakBeforePropagateMask(Mask<uint>(0), Mask<uint>(1), Mask<uint>(2)));
		Out("CreateBreakBeforePropagateMask(<uint>, <uint>, <uint>) 1", Sve.CreateBreakBeforePropagateMask(Mask<uint>(1), Mask<uint>(2), Mask<uint>(3)));
		Out("CreateBreakBeforePropagateMask(<ulong>, <ulong>, <ulong>) 0", Sve.CreateBreakBeforePropagateMask(Mask<ulong>(0), Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateBreakBeforePropagateMask(<ulong>, <ulong>, <ulong>) 1", Sve.CreateBreakBeforePropagateMask(Mask<ulong>(1), Mask<ulong>(2), Mask<ulong>(3)));
		Out("CreateBreakBeforePropagateMask(<ushort>, <ushort>, <ushort>) 0", Sve.CreateBreakBeforePropagateMask(Mask<ushort>(0), Mask<ushort>(1), Mask<ushort>(2)));
		Out("CreateBreakBeforePropagateMask(<ushort>, <ushort>, <ushort>) 1", Sve.CreateBreakBeforePropagateMask(Mask<ushort>(1), Mask<ushort>(2), Mask<ushort>(3)));
	}

	private static void TestCreateBreakPropagateMask()
	{
		Out("CreateBreakPropagateMask(<byte>, <byte>) 0", Sve.CreateBreakPropagateMask(Mask<byte>(0), Mask<byte>(1)));
		Out("CreateBreakPropagateMask(<byte>, <byte>) 1", Sve.CreateBreakPropagateMask(Mask<byte>(1), Mask<byte>(2)));
		Out("CreateBreakPropagateMask(<double>, <double>) 0", Sve.CreateBreakPropagateMask(Mask<double>(0), Mask<double>(1)));
		Out("CreateBreakPropagateMask(<double>, <double>) 1", Sve.CreateBreakPropagateMask(Mask<double>(1), Mask<double>(2)));
		Out("CreateBreakPropagateMask(<float>, <float>) 0", Sve.CreateBreakPropagateMask(Mask<float>(0), Mask<float>(1)));
		Out("CreateBreakPropagateMask(<float>, <float>) 1", Sve.CreateBreakPropagateMask(Mask<float>(1), Mask<float>(2)));
		Out("CreateBreakPropagateMask(<int>, <int>) 0", Sve.CreateBreakPropagateMask(Mask<int>(0), Mask<int>(1)));
		Out("CreateBreakPropagateMask(<int>, <int>) 1", Sve.CreateBreakPropagateMask(Mask<int>(1), Mask<int>(2)));
		Out("CreateBreakPropagateMask(<long>, <long>) 0", Sve.CreateBreakPropagateMask(Mask<long>(0), Mask<long>(1)));
		Out("CreateBreakPropagateMask(<long>, <long>) 1", Sve.CreateBreakPropagateMask(Mask<long>(1), Mask<long>(2)));
		Out("CreateBreakPropagateMask(<sbyte>, <sbyte>) 0", Sve.CreateBreakPropagateMask(Mask<sbyte>(0), Mask<sbyte>(1)));
		Out("CreateBreakPropagateMask(<sbyte>, <sbyte>) 1", Sve.CreateBreakPropagateMask(Mask<sbyte>(1), Mask<sbyte>(2)));
		Out("CreateBreakPropagateMask(<short>, <short>) 0", Sve.CreateBreakPropagateMask(Mask<short>(0), Mask<short>(1)));
		Out("CreateBreakPropagateMask(<short>, <short>) 1", Sve.CreateBreakPropagateMask(Mask<short>(1), Mask<short>(2)));
		Out("CreateBreakPropagateMask(<uint>, <uint>) 0", Sve.CreateBreakPropagateMask(Mask<uint>(0), Mask<uint>(1)));
		Out("CreateBreakPropagateMask(<uint>, <uint>) 1", Sve.CreateBreakPropagateMask(Mask<uint>(1), Mask<uint>(2)));
		Out("CreateBreakPropagateMask(<ulong>, <ulong>) 0", Sve.CreateBreakPropagateMask(Mask<ulong>(0), Mask<ulong>(1)));
		Out("CreateBreakPropagateMask(<ulong>, <ulong>) 1", Sve.CreateBreakPropagateMask(Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateBreakPropagateMask(<ushort>, <ushort>) 0", Sve.CreateBreakPropagateMask(Mask<ushort>(0), Mask<ushort>(1)));
		Out("CreateBreakPropagateMask(<ushort>, <ushort>) 1", Sve.CreateBreakPropagateMask(Mask<ushort>(1), Mask<ushort>(2)));
	}

	private static void TestCreateMaskForFirstActiveElement()
	{
		Out("CreateMaskForFirstActiveElement(<byte>, <byte>) 0", Sve.CreateMaskForFirstActiveElement(Mask<byte>(0), Mask<byte>(1)));
		Out("CreateMaskForFirstActiveElement(<byte>, <byte>) 1", Sve.CreateMaskForFirstActiveElement(Mask<byte>(1), Mask<byte>(2)));
		Out("CreateMaskForFirstActiveElement(<double>, <double>) 0", Sve.CreateMaskForFirstActiveElement(Mask<double>(0), Mask<double>(1)));
		Out("CreateMaskForFirstActiveElement(<double>, <double>) 1", Sve.CreateMaskForFirstActiveElement(Mask<double>(1), Mask<double>(2)));
		Out("CreateMaskForFirstActiveElement(<float>, <float>) 0", Sve.CreateMaskForFirstActiveElement(Mask<float>(0), Mask<float>(1)));
		Out("CreateMaskForFirstActiveElement(<float>, <float>) 1", Sve.CreateMaskForFirstActiveElement(Mask<float>(1), Mask<float>(2)));
		Out("CreateMaskForFirstActiveElement(<int>, <int>) 0", Sve.CreateMaskForFirstActiveElement(Mask<int>(0), Mask<int>(1)));
		Out("CreateMaskForFirstActiveElement(<int>, <int>) 1", Sve.CreateMaskForFirstActiveElement(Mask<int>(1), Mask<int>(2)));
		Out("CreateMaskForFirstActiveElement(<long>, <long>) 0", Sve.CreateMaskForFirstActiveElement(Mask<long>(0), Mask<long>(1)));
		Out("CreateMaskForFirstActiveElement(<long>, <long>) 1", Sve.CreateMaskForFirstActiveElement(Mask<long>(1), Mask<long>(2)));
		Out("CreateMaskForFirstActiveElement(<sbyte>, <sbyte>) 0", Sve.CreateMaskForFirstActiveElement(Mask<sbyte>(0), Mask<sbyte>(1)));
		Out("CreateMaskForFirstActiveElement(<sbyte>, <sbyte>) 1", Sve.CreateMaskForFirstActiveElement(Mask<sbyte>(1), Mask<sbyte>(2)));
		Out("CreateMaskForFirstActiveElement(<short>, <short>) 0", Sve.CreateMaskForFirstActiveElement(Mask<short>(0), Mask<short>(1)));
		Out("CreateMaskForFirstActiveElement(<short>, <short>) 1", Sve.CreateMaskForFirstActiveElement(Mask<short>(1), Mask<short>(2)));
		Out("CreateMaskForFirstActiveElement(<uint>, <uint>) 0", Sve.CreateMaskForFirstActiveElement(Mask<uint>(0), Mask<uint>(1)));
		Out("CreateMaskForFirstActiveElement(<uint>, <uint>) 1", Sve.CreateMaskForFirstActiveElement(Mask<uint>(1), Mask<uint>(2)));
		Out("CreateMaskForFirstActiveElement(<ulong>, <ulong>) 0", Sve.CreateMaskForFirstActiveElement(Mask<ulong>(0), Mask<ulong>(1)));
		Out("CreateMaskForFirstActiveElement(<ulong>, <ulong>) 1", Sve.CreateMaskForFirstActiveElement(Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateMaskForFirstActiveElement(<ushort>, <ushort>) 0", Sve.CreateMaskForFirstActiveElement(Mask<ushort>(0), Mask<ushort>(1)));
		Out("CreateMaskForFirstActiveElement(<ushort>, <ushort>) 1", Sve.CreateMaskForFirstActiveElement(Mask<ushort>(1), Mask<ushort>(2)));
	}

	private static void TestCreateMaskForNextActiveElement()
	{
		Out("CreateMaskForNextActiveElement(<byte>, <byte>) 0", Sve.CreateMaskForNextActiveElement(Mask<byte>(0), Mask<byte>(1)));
		Out("CreateMaskForNextActiveElement(<byte>, <byte>) 1", Sve.CreateMaskForNextActiveElement(Mask<byte>(1), Mask<byte>(2)));
		Out("CreateMaskForNextActiveElement(<uint>, <uint>) 0", Sve.CreateMaskForNextActiveElement(Mask<uint>(0), Mask<uint>(1)));
		Out("CreateMaskForNextActiveElement(<uint>, <uint>) 1", Sve.CreateMaskForNextActiveElement(Mask<uint>(1), Mask<uint>(2)));
		Out("CreateMaskForNextActiveElement(<ulong>, <ulong>) 0", Sve.CreateMaskForNextActiveElement(Mask<ulong>(0), Mask<ulong>(1)));
		Out("CreateMaskForNextActiveElement(<ulong>, <ulong>) 1", Sve.CreateMaskForNextActiveElement(Mask<ulong>(1), Mask<ulong>(2)));
		Out("CreateMaskForNextActiveElement(<ushort>, <ushort>) 0", Sve.CreateMaskForNextActiveElement(Mask<ushort>(0), Mask<ushort>(1)));
		Out("CreateMaskForNextActiveElement(<ushort>, <ushort>) 1", Sve.CreateMaskForNextActiveElement(Mask<ushort>(1), Mask<ushort>(2)));
	}

	private static void TestDotProduct()
	{
		Out("DotProduct(<int>, <sbyte>, <sbyte>) 0", Sve.DotProduct(Data<int>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("DotProduct(<int>, <sbyte>, <sbyte>) 1", Sve.DotProduct(Data<int>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Out("DotProduct(<long>, <short>, <short>) 0", Sve.DotProduct(Data<long>(0), Data<short>(1), Data<short>(2)));
		Out("DotProduct(<long>, <short>, <short>) 1", Sve.DotProduct(Data<long>(3), Data<short>(4), Data<short>(5)));
		Out("DotProduct(<uint>, <byte>, <byte>) 0", Sve.DotProduct(Data<uint>(0), Data<byte>(1), Data<byte>(2)));
		Out("DotProduct(<uint>, <byte>, <byte>) 1", Sve.DotProduct(Data<uint>(3), Data<byte>(4), Data<byte>(5)));
		Out("DotProduct(<ulong>, <ushort>, <ushort>) 0", Sve.DotProduct(Data<ulong>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("DotProduct(<ulong>, <ushort>, <ushort>) 1", Sve.DotProduct(Data<ulong>(3), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestDotProductBySelectedScalar()
	{
		Out("DotProductBySelectedScalar(<int>, <sbyte>, <sbyte>, byte) 0", Sve.DotProductBySelectedScalar(Data<int>(0), Data<sbyte>(1), Data<sbyte>(2), 0));
		Out("DotProductBySelectedScalar(<int>, <sbyte>, <sbyte>, byte) 1", Sve.DotProductBySelectedScalar(Data<int>(3), Data<sbyte>(4), Data<sbyte>(5), 3));
		Out("DotProductBySelectedScalar(<long>, <short>, <short>, byte) 0", Sve.DotProductBySelectedScalar(Data<long>(0), Data<short>(1), Data<short>(2), 0));
		Out("DotProductBySelectedScalar(<long>, <short>, <short>, byte) 1", Sve.DotProductBySelectedScalar(Data<long>(3), Data<short>(4), Data<short>(5), 1));
		Out("DotProductBySelectedScalar(<uint>, <byte>, <byte>, byte) 0", Sve.DotProductBySelectedScalar(Data<uint>(0), Data<byte>(1), Data<byte>(2), 0));
		Out("DotProductBySelectedScalar(<uint>, <byte>, <byte>, byte) 1", Sve.DotProductBySelectedScalar(Data<uint>(3), Data<byte>(4), Data<byte>(5), 3));
		Out("DotProductBySelectedScalar(<ulong>, <ushort>, <ushort>, byte) 0", Sve.DotProductBySelectedScalar(Data<ulong>(0), Data<ushort>(1), Data<ushort>(2), 0));
		Out("DotProductBySelectedScalar(<ulong>, <ushort>, <ushort>, byte) 1", Sve.DotProductBySelectedScalar(Data<ulong>(3), Data<ushort>(4), Data<ushort>(5), 1));
	}

	private static void TestDuplicateSelectedScalarToVector()
	{
		Out("DuplicateSelectedScalarToVector(<byte>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<byte>(0), 0));
		Out("DuplicateSelectedScalarToVector(<byte>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<byte>(3), 63));
		Out("DuplicateSelectedScalarToVector(<double>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<double>(0), 0));
		Out("DuplicateSelectedScalarToVector(<double>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<double>(3), 7));
		Out("DuplicateSelectedScalarToVector(<float>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<float>(0), 0));
		Out("DuplicateSelectedScalarToVector(<float>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<float>(3), 15));
		Out("DuplicateSelectedScalarToVector(<int>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<int>(0), 0));
		Out("DuplicateSelectedScalarToVector(<int>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<int>(3), 15));
		Out("DuplicateSelectedScalarToVector(<long>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<long>(0), 0));
		Out("DuplicateSelectedScalarToVector(<long>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<long>(3), 7));
		Out("DuplicateSelectedScalarToVector(<sbyte>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<sbyte>(0), 0));
		Out("DuplicateSelectedScalarToVector(<sbyte>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<sbyte>(3), 63));
		Out("DuplicateSelectedScalarToVector(<short>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<short>(0), 0));
		Out("DuplicateSelectedScalarToVector(<short>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<short>(3), 31));
		Out("DuplicateSelectedScalarToVector(<uint>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<uint>(0), 0));
		Out("DuplicateSelectedScalarToVector(<uint>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<uint>(3), 15));
		Out("DuplicateSelectedScalarToVector(<ulong>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<ulong>(0), 0));
		Out("DuplicateSelectedScalarToVector(<ulong>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<ulong>(3), 7));
		Out("DuplicateSelectedScalarToVector(<ushort>, byte) 0", Sve.DuplicateSelectedScalarToVector(Data<ushort>(0), 0));
		Out("DuplicateSelectedScalarToVector(<ushort>, byte) 1", Sve.DuplicateSelectedScalarToVector(Data<ushort>(3), 31));
	}

	private static void TestExtractAfterLastActiveElement()
	{
		Out("ExtractAfterLastActiveElement(<byte>, <byte>) 0", Sve.ExtractAfterLastActiveElement(Mask<byte>(0), Data<byte>(1)));
		Out("ExtractAfterLastActiveElement(<byte>, <byte>) 1", Sve.ExtractAfterLastActiveElement(Mask<byte>(1), Data<byte>(4)));
		Out("ExtractAfterLastActiveElement(<double>, <double>) 0", Sve.ExtractAfterLastActiveElement(Mask<double>(0), Data<double>(1)));
		Out("ExtractAfterLastActiveElement(<double>, <double>) 1", Sve.ExtractAfterLastActiveElement(Mask<double>(1), Data<double>(4)));
		Out("ExtractAfterLastActiveElement(<float>, <float>) 0", Sve.ExtractAfterLastActiveElement(Mask<float>(0), Data<float>(1)));
		Out("ExtractAfterLastActiveElement(<float>, <float>) 1", Sve.ExtractAfterLastActiveElement(Mask<float>(1), Data<float>(4)));
		Out("ExtractAfterLastActiveElement(<int>, <int>) 0", Sve.ExtractAfterLastActiveElement(Mask<int>(0), Data<int>(1)));
		Out("ExtractAfterLastActiveElement(<int>, <int>) 1", Sve.ExtractAfterLastActiveElement(Mask<int>(1), Data<int>(4)));
		Out("ExtractAfterLastActiveElement(<long>, <long>) 0", Sve.ExtractAfterLastActiveElement(Mask<long>(0), Data<long>(1)));
		Out("ExtractAfterLastActiveElement(<long>, <long>) 1", Sve.ExtractAfterLastActiveElement(Mask<long>(1), Data<long>(4)));
		Out("ExtractAfterLastActiveElement(<sbyte>, <sbyte>) 0", Sve.ExtractAfterLastActiveElement(Mask<sbyte>(0), Data<sbyte>(1)));
		Out("ExtractAfterLastActiveElement(<sbyte>, <sbyte>) 1", Sve.ExtractAfterLastActiveElement(Mask<sbyte>(1), Data<sbyte>(4)));
		Out("ExtractAfterLastActiveElement(<short>, <short>) 0", Sve.ExtractAfterLastActiveElement(Mask<short>(0), Data<short>(1)));
		Out("ExtractAfterLastActiveElement(<short>, <short>) 1", Sve.ExtractAfterLastActiveElement(Mask<short>(1), Data<short>(4)));
		Out("ExtractAfterLastActiveElement(<uint>, <uint>) 0", Sve.ExtractAfterLastActiveElement(Mask<uint>(0), Data<uint>(1)));
		Out("ExtractAfterLastActiveElement(<uint>, <uint>) 1", Sve.ExtractAfterLastActiveElement(Mask<uint>(1), Data<uint>(4)));
		Out("ExtractAfterLastActiveElement(<ulong>, <ulong>) 0", Sve.ExtractAfterLastActiveElement(Mask<ulong>(0), Data<ulong>(1)));
		Out("ExtractAfterLastActiveElement(<ulong>, <ulong>) 1", Sve.ExtractAfterLastActiveElement(Mask<ulong>(1), Data<ulong>(4)));
		Out("ExtractAfterLastActiveElement(<ushort>, <ushort>) 0", Sve.ExtractAfterLastActiveElement(Mask<ushort>(0), Data<ushort>(1)));
		Out("ExtractAfterLastActiveElement(<ushort>, <ushort>) 1", Sve.ExtractAfterLastActiveElement(Mask<ushort>(1), Data<ushort>(4)));
	}

	private static void TestExtractAfterLastActiveElementScalar()
	{
		Out("ExtractAfterLastActiveElementScalar(<byte>, <byte>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<byte>(0), Data<byte>(1)));
		Out("ExtractAfterLastActiveElementScalar(<byte>, <byte>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<byte>(1), Data<byte>(4)));
		Out("ExtractAfterLastActiveElementScalar(<double>, <double>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<double>(0), Data<double>(1)));
		Out("ExtractAfterLastActiveElementScalar(<double>, <double>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<double>(1), Data<double>(4)));
		Out("ExtractAfterLastActiveElementScalar(<float>, <float>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<float>(0), Data<float>(1)));
		Out("ExtractAfterLastActiveElementScalar(<float>, <float>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<float>(1), Data<float>(4)));
		Out("ExtractAfterLastActiveElementScalar(<int>, <int>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<int>(0), Data<int>(1)));
		Out("ExtractAfterLastActiveElementScalar(<int>, <int>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<int>(1), Data<int>(4)));
		Out("ExtractAfterLastActiveElementScalar(<long>, <long>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<long>(0), Data<long>(1)));
		Out("ExtractAfterLastActiveElementScalar(<long>, <long>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<long>(1), Data<long>(4)));
		Out("ExtractAfterLastActiveElementScalar(<sbyte>, <sbyte>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<sbyte>(0), Data<sbyte>(1)));
		Out("ExtractAfterLastActiveElementScalar(<sbyte>, <sbyte>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<sbyte>(1), Data<sbyte>(4)));
		Out("ExtractAfterLastActiveElementScalar(<short>, <short>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<short>(0), Data<short>(1)));
		Out("ExtractAfterLastActiveElementScalar(<short>, <short>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<short>(1), Data<short>(4)));
		Out("ExtractAfterLastActiveElementScalar(<uint>, <uint>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<uint>(0), Data<uint>(1)));
		Out("ExtractAfterLastActiveElementScalar(<uint>, <uint>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<uint>(1), Data<uint>(4)));
		Out("ExtractAfterLastActiveElementScalar(<ulong>, <ulong>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<ulong>(0), Data<ulong>(1)));
		Out("ExtractAfterLastActiveElementScalar(<ulong>, <ulong>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<ulong>(1), Data<ulong>(4)));
		Out("ExtractAfterLastActiveElementScalar(<ushort>, <ushort>) 0", Sve.ExtractAfterLastActiveElementScalar(Mask<ushort>(0), Data<ushort>(1)));
		Out("ExtractAfterLastActiveElementScalar(<ushort>, <ushort>) 1", Sve.ExtractAfterLastActiveElementScalar(Mask<ushort>(1), Data<ushort>(4)));
	}

	private static void TestExtractLastActiveElement()
	{
		Out("ExtractLastActiveElement(<byte>, <byte>) 0", Sve.ExtractLastActiveElement(Mask<byte>(0), Data<byte>(1)));
		Out("ExtractLastActiveElement(<byte>, <byte>) 1", Sve.ExtractLastActiveElement(Mask<byte>(1), Data<byte>(4)));
		Out("ExtractLastActiveElement(<double>, <double>) 0", Sve.ExtractLastActiveElement(Mask<double>(0), Data<double>(1)));
		Out("ExtractLastActiveElement(<double>, <double>) 1", Sve.ExtractLastActiveElement(Mask<double>(1), Data<double>(4)));
		Out("ExtractLastActiveElement(<float>, <float>) 0", Sve.ExtractLastActiveElement(Mask<float>(0), Data<float>(1)));
		Out("ExtractLastActiveElement(<float>, <float>) 1", Sve.ExtractLastActiveElement(Mask<float>(1), Data<float>(4)));
		Out("ExtractLastActiveElement(<int>, <int>) 0", Sve.ExtractLastActiveElement(Mask<int>(0), Data<int>(1)));
		Out("ExtractLastActiveElement(<int>, <int>) 1", Sve.ExtractLastActiveElement(Mask<int>(1), Data<int>(4)));
		Out("ExtractLastActiveElement(<long>, <long>) 0", Sve.ExtractLastActiveElement(Mask<long>(0), Data<long>(1)));
		Out("ExtractLastActiveElement(<long>, <long>) 1", Sve.ExtractLastActiveElement(Mask<long>(1), Data<long>(4)));
		Out("ExtractLastActiveElement(<sbyte>, <sbyte>) 0", Sve.ExtractLastActiveElement(Mask<sbyte>(0), Data<sbyte>(1)));
		Out("ExtractLastActiveElement(<sbyte>, <sbyte>) 1", Sve.ExtractLastActiveElement(Mask<sbyte>(1), Data<sbyte>(4)));
		Out("ExtractLastActiveElement(<short>, <short>) 0", Sve.ExtractLastActiveElement(Mask<short>(0), Data<short>(1)));
		Out("ExtractLastActiveElement(<short>, <short>) 1", Sve.ExtractLastActiveElement(Mask<short>(1), Data<short>(4)));
		Out("ExtractLastActiveElement(<uint>, <uint>) 0", Sve.ExtractLastActiveElement(Mask<uint>(0), Data<uint>(1)));
		Out("ExtractLastActiveElement(<uint>, <uint>) 1", Sve.ExtractLastActiveElement(Mask<uint>(1), Data<uint>(4)));
		Out("ExtractLastActiveElement(<ulong>, <ulong>) 0", Sve.ExtractLastActiveElement(Mask<ulong>(0), Data<ulong>(1)));
		Out("ExtractLastActiveElement(<ulong>, <ulong>) 1", Sve.ExtractLastActiveElement(Mask<ulong>(1), Data<ulong>(4)));
		Out("ExtractLastActiveElement(<ushort>, <ushort>) 0", Sve.ExtractLastActiveElement(Mask<ushort>(0), Data<ushort>(1)));
		Out("ExtractLastActiveElement(<ushort>, <ushort>) 1", Sve.ExtractLastActiveElement(Mask<ushort>(1), Data<ushort>(4)));
	}

	private static void TestExtractLastActiveElementScalar()
	{
		Out("ExtractLastActiveElementScalar(<byte>, <byte>) 0", Sve.ExtractLastActiveElementScalar(Mask<byte>(0), Data<byte>(1)));
		Out("ExtractLastActiveElementScalar(<byte>, <byte>) 1", Sve.ExtractLastActiveElementScalar(Mask<byte>(1), Data<byte>(4)));
		Out("ExtractLastActiveElementScalar(<double>, <double>) 0", Sve.ExtractLastActiveElementScalar(Mask<double>(0), Data<double>(1)));
		Out("ExtractLastActiveElementScalar(<double>, <double>) 1", Sve.ExtractLastActiveElementScalar(Mask<double>(1), Data<double>(4)));
		Out("ExtractLastActiveElementScalar(<float>, <float>) 0", Sve.ExtractLastActiveElementScalar(Mask<float>(0), Data<float>(1)));
		Out("ExtractLastActiveElementScalar(<float>, <float>) 1", Sve.ExtractLastActiveElementScalar(Mask<float>(1), Data<float>(4)));
		Out("ExtractLastActiveElementScalar(<int>, <int>) 0", Sve.ExtractLastActiveElementScalar(Mask<int>(0), Data<int>(1)));
		Out("ExtractLastActiveElementScalar(<int>, <int>) 1", Sve.ExtractLastActiveElementScalar(Mask<int>(1), Data<int>(4)));
		Out("ExtractLastActiveElementScalar(<long>, <long>) 0", Sve.ExtractLastActiveElementScalar(Mask<long>(0), Data<long>(1)));
		Out("ExtractLastActiveElementScalar(<long>, <long>) 1", Sve.ExtractLastActiveElementScalar(Mask<long>(1), Data<long>(4)));
		Out("ExtractLastActiveElementScalar(<sbyte>, <sbyte>) 0", Sve.ExtractLastActiveElementScalar(Mask<sbyte>(0), Data<sbyte>(1)));
		Out("ExtractLastActiveElementScalar(<sbyte>, <sbyte>) 1", Sve.ExtractLastActiveElementScalar(Mask<sbyte>(1), Data<sbyte>(4)));
		Out("ExtractLastActiveElementScalar(<short>, <short>) 0", Sve.ExtractLastActiveElementScalar(Mask<short>(0), Data<short>(1)));
		Out("ExtractLastActiveElementScalar(<short>, <short>) 1", Sve.ExtractLastActiveElementScalar(Mask<short>(1), Data<short>(4)));
		Out("ExtractLastActiveElementScalar(<uint>, <uint>) 0", Sve.ExtractLastActiveElementScalar(Mask<uint>(0), Data<uint>(1)));
		Out("ExtractLastActiveElementScalar(<uint>, <uint>) 1", Sve.ExtractLastActiveElementScalar(Mask<uint>(1), Data<uint>(4)));
		Out("ExtractLastActiveElementScalar(<ulong>, <ulong>) 0", Sve.ExtractLastActiveElementScalar(Mask<ulong>(0), Data<ulong>(1)));
		Out("ExtractLastActiveElementScalar(<ulong>, <ulong>) 1", Sve.ExtractLastActiveElementScalar(Mask<ulong>(1), Data<ulong>(4)));
		Out("ExtractLastActiveElementScalar(<ushort>, <ushort>) 0", Sve.ExtractLastActiveElementScalar(Mask<ushort>(0), Data<ushort>(1)));
		Out("ExtractLastActiveElementScalar(<ushort>, <ushort>) 1", Sve.ExtractLastActiveElementScalar(Mask<ushort>(1), Data<ushort>(4)));
	}

	private static void TestExtractVector()
	{
		Out("ExtractVector(<byte>, <byte>, byte) 0", Sve.ExtractVector(Data<byte>(0), Data<byte>(1), 0));
		Out("ExtractVector(<byte>, <byte>, byte) 1", Sve.ExtractVector(Data<byte>(3), Data<byte>(4), 15));
		Out("ExtractVector(<double>, <double>, byte) 0", Sve.ExtractVector(Data<double>(0), Data<double>(1), 0));
		Out("ExtractVector(<double>, <double>, byte) 1", Sve.ExtractVector(Data<double>(3), Data<double>(4), 1));
		Out("ExtractVector(<float>, <float>, byte) 0", Sve.ExtractVector(Data<float>(0), Data<float>(1), 0));
		Out("ExtractVector(<float>, <float>, byte) 1", Sve.ExtractVector(Data<float>(3), Data<float>(4), 3));
		Out("ExtractVector(<int>, <int>, byte) 0", Sve.ExtractVector(Data<int>(0), Data<int>(1), 0));
		Out("ExtractVector(<int>, <int>, byte) 1", Sve.ExtractVector(Data<int>(3), Data<int>(4), 3));
		Out("ExtractVector(<long>, <long>, byte) 0", Sve.ExtractVector(Data<long>(0), Data<long>(1), 0));
		Out("ExtractVector(<long>, <long>, byte) 1", Sve.ExtractVector(Data<long>(3), Data<long>(4), 1));
		Out("ExtractVector(<sbyte>, <sbyte>, byte) 0", Sve.ExtractVector(Data<sbyte>(0), Data<sbyte>(1), 0));
		Out("ExtractVector(<sbyte>, <sbyte>, byte) 1", Sve.ExtractVector(Data<sbyte>(3), Data<sbyte>(4), 15));
		Out("ExtractVector(<short>, <short>, byte) 0", Sve.ExtractVector(Data<short>(0), Data<short>(1), 0));
		Out("ExtractVector(<short>, <short>, byte) 1", Sve.ExtractVector(Data<short>(3), Data<short>(4), 7));
		Out("ExtractVector(<uint>, <uint>, byte) 0", Sve.ExtractVector(Data<uint>(0), Data<uint>(1), 0));
		Out("ExtractVector(<uint>, <uint>, byte) 1", Sve.ExtractVector(Data<uint>(3), Data<uint>(4), 3));
		Out("ExtractVector(<ulong>, <ulong>, byte) 0", Sve.ExtractVector(Data<ulong>(0), Data<ulong>(1), 0));
		Out("ExtractVector(<ulong>, <ulong>, byte) 1", Sve.ExtractVector(Data<ulong>(3), Data<ulong>(4), 1));
		Out("ExtractVector(<ushort>, <ushort>, byte) 0", Sve.ExtractVector(Data<ushort>(0), Data<ushort>(1), 0));
		Out("ExtractVector(<ushort>, <ushort>, byte) 1", Sve.ExtractVector(Data<ushort>(3), Data<ushort>(4), 7));
	}

	private static void TestFloatingPointExponentialAccelerator()
	{
		Out("FloatingPointExponentialAccelerator(<uint>) 0", Sve.FloatingPointExponentialAccelerator(Data<uint>(0)));
		Out("FloatingPointExponentialAccelerator(<uint>) 1", Sve.FloatingPointExponentialAccelerator(Data<uint>(3)));
		Out("FloatingPointExponentialAccelerator(<ulong>) 0", Sve.FloatingPointExponentialAccelerator(Data<ulong>(0)));
		Out("FloatingPointExponentialAccelerator(<ulong>) 1", Sve.FloatingPointExponentialAccelerator(Data<ulong>(3)));
	}

	private static void TestFusedMultiplyAddBySelectedScalar()
	{
		Out("FusedMultiplyAddBySelectedScalar(<double>, <double>, <double>, byte) 0", Sve.FusedMultiplyAddBySelectedScalar(Data<double>(0), Data<double>(1), Data<double>(2), 0));
		Out("FusedMultiplyAddBySelectedScalar(<double>, <double>, <double>, byte) 1", Sve.FusedMultiplyAddBySelectedScalar(Data<double>(3), Data<double>(4), Data<double>(5), 1));
		Out("FusedMultiplyAddBySelectedScalar(<float>, <float>, <float>, byte) 0", Sve.FusedMultiplyAddBySelectedScalar(Data<float>(0), Data<float>(1), Data<float>(2), 0));
		Out("FusedMultiplyAddBySelectedScalar(<float>, <float>, <float>, byte) 1", Sve.FusedMultiplyAddBySelectedScalar(Data<float>(3), Data<float>(4), Data<float>(5), 3));
	}

	private static void TestFusedMultiplyAddNegated()
	{
		Out("FusedMultiplyAddNegated(<double>, <double>, <double>) 0", Sve.FusedMultiplyAddNegated(Data<double>(0), Data<double>(1), Data<double>(2)));
		Out("FusedMultiplyAddNegated(<double>, <double>, <double>) 1", Sve.FusedMultiplyAddNegated(Data<double>(3), Data<double>(4), Data<double>(5)));
		Out("FusedMultiplyAddNegated(<float>, <float>, <float>) 0", Sve.FusedMultiplyAddNegated(Data<float>(0), Data<float>(1), Data<float>(2)));
		Out("FusedMultiplyAddNegated(<float>, <float>, <float>) 1", Sve.FusedMultiplyAddNegated(Data<float>(3), Data<float>(4), Data<float>(5)));
	}

	private static void TestFusedMultiplySubtractBySelectedScalar()
	{
		Out("FusedMultiplySubtractBySelectedScalar(<double>, <double>, <double>, byte) 0", Sve.FusedMultiplySubtractBySelectedScalar(Data<double>(0), Data<double>(1), Data<double>(2), 0));
		Out("FusedMultiplySubtractBySelectedScalar(<double>, <double>, <double>, byte) 1", Sve.FusedMultiplySubtractBySelectedScalar(Data<double>(3), Data<double>(4), Data<double>(5), 1));
		Out("FusedMultiplySubtractBySelectedScalar(<float>, <float>, <float>, byte) 0", Sve.FusedMultiplySubtractBySelectedScalar(Data<float>(0), Data<float>(1), Data<float>(2), 0));
		Out("FusedMultiplySubtractBySelectedScalar(<float>, <float>, <float>, byte) 1", Sve.FusedMultiplySubtractBySelectedScalar(Data<float>(3), Data<float>(4), Data<float>(5), 3));
	}

	private static void TestFusedMultiplySubtractNegated()
	{
		Out("FusedMultiplySubtractNegated(<double>, <double>, <double>) 0", Sve.FusedMultiplySubtractNegated(Data<double>(0), Data<double>(1), Data<double>(2)));
		Out("FusedMultiplySubtractNegated(<double>, <double>, <double>) 1", Sve.FusedMultiplySubtractNegated(Data<double>(3), Data<double>(4), Data<double>(5)));
		Out("FusedMultiplySubtractNegated(<float>, <float>, <float>) 0", Sve.FusedMultiplySubtractNegated(Data<float>(0), Data<float>(1), Data<float>(2)));
		Out("FusedMultiplySubtractNegated(<float>, <float>, <float>) 1", Sve.FusedMultiplySubtractNegated(Data<float>(3), Data<float>(4), Data<float>(5)));
	}

	private static void TestGatherPrefetch16Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(0), (void*)buffer, Indices<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(1), (void*)buffer, Indices<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(0), (void*)buffer, Indices<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(1), (void*)buffer, Indices<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(0), (void*)buffer, Indices<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(1), (void*)buffer, Indices<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(0), (void*)buffer, Indices<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<short>(1), (void*)buffer, Indices<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<short>, void*, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(0), (void*)buffer, Indices<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(1), (void*)buffer, Indices<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(0), (void*)buffer, Indices<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(1), (void*)buffer, Indices<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(0), (void*)buffer, Indices<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(1), (void*)buffer, Indices<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(0), (void*)buffer, Indices<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch16Bit(Mask<ushort>(1), (void*)buffer, Indices<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch16Bit(<ushort>, void*, <ulong>, SvePrefetchType) 1");
	}

	private static void TestGatherPrefetch32Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(0), (void*)buffer, Indices<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(1), (void*)buffer, Indices<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(0), (void*)buffer, Indices<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(1), (void*)buffer, Indices<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(0), (void*)buffer, Indices<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(1), (void*)buffer, Indices<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(0), (void*)buffer, Indices<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<int>(1), (void*)buffer, Indices<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<int>, void*, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(0), (void*)buffer, Indices<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(1), (void*)buffer, Indices<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(0), (void*)buffer, Indices<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(1), (void*)buffer, Indices<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(0), (void*)buffer, Indices<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(1), (void*)buffer, Indices<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(0), (void*)buffer, Indices<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch32Bit(Mask<uint>(1), (void*)buffer, Indices<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch32Bit(<uint>, void*, <ulong>, SvePrefetchType) 1");
	}

	private static void TestGatherPrefetch64Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(0), (void*)buffer, Indices<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(1), (void*)buffer, Indices<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(0), (void*)buffer, Indices<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(1), (void*)buffer, Indices<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(0), (void*)buffer, Indices<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(1), (void*)buffer, Indices<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(0), (void*)buffer, Indices<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<long>(1), (void*)buffer, Indices<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<long>, void*, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(0), (void*)buffer, Indices<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(1), (void*)buffer, Indices<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(0), (void*)buffer, Indices<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(1), (void*)buffer, Indices<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(0), (void*)buffer, Indices<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(1), (void*)buffer, Indices<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(0), (void*)buffer, Indices<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch64Bit(Mask<ulong>(1), (void*)buffer, Indices<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch64Bit(<ulong>, void*, <ulong>, SvePrefetchType) 1");
	}

	private static void TestGatherPrefetch8Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(0), (void*)buffer, Offsets<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(1), (void*)buffer, Offsets<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(0), (void*)buffer, Offsets<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(1), (void*)buffer, Offsets<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(0), (void*)buffer, Offsets<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(1), (void*)buffer, Offsets<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(0), (void*)buffer, Offsets<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<byte>(1), (void*)buffer, Offsets<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<byte>, void*, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(0), Addresses(buffer, 0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(1), Addresses(buffer, 1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, <ulong>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(0), (void*)buffer, Offsets<int>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <int>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(1), (void*)buffer, Offsets<int>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <int>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(0), (void*)buffer, Offsets<long>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <long>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(1), (void*)buffer, Offsets<long>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <long>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(0), (void*)buffer, Offsets<uint>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <uint>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(1), (void*)buffer, Offsets<uint>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <uint>, SvePrefetchType) 1");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(0), (void*)buffer, Offsets<ulong>(0), SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <ulong>, SvePrefetchType) 0");
		Fill(buffer);
		Sve.GatherPrefetch8Bit(Mask<sbyte>(1), (void*)buffer, Offsets<ulong>(1), SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("GatherPrefetch8Bit(<sbyte>, void*, <ulong>, SvePrefetchType) 1");
	}

	private static void TestGatherVector()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVector(<double>, <ulong>) 0", Sve.GatherVector(Mask<double>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVector(<double>, <ulong>) 1", Sve.GatherVector(Mask<double>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVector(<double>, double*, <long>) 0", Sve.GatherVector(Mask<double>(0), (double*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVector(<double>, double*, <long>) 1", Sve.GatherVector(Mask<double>(1), (double*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVector(<double>, double*, <ulong>) 0", Sve.GatherVector(Mask<double>(0), (double*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVector(<double>, double*, <ulong>) 1", Sve.GatherVector(Mask<double>(1), (double*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVector(<float>, float*, <int>) 0", Sve.GatherVector(Mask<float>(0), (float*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVector(<float>, float*, <int>) 1", Sve.GatherVector(Mask<float>(1), (float*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVector(<float>, float*, <uint>) 0", Sve.GatherVector(Mask<float>(0), (float*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVector(<float>, float*, <uint>) 1", Sve.GatherVector(Mask<float>(1), (float*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVector(<int>, int*, <int>) 0", Sve.GatherVector(Mask<int>(0), (int*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVector(<int>, int*, <int>) 1", Sve.GatherVector(Mask<int>(1), (int*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVector(<int>, int*, <uint>) 0", Sve.GatherVector(Mask<int>(0), (int*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVector(<int>, int*, <uint>) 1", Sve.GatherVector(Mask<int>(1), (int*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVector(<long>, <ulong>) 0", Sve.GatherVector(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVector(<long>, <ulong>) 1", Sve.GatherVector(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVector(<long>, long*, <long>) 0", Sve.GatherVector(Mask<long>(0), (long*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVector(<long>, long*, <long>) 1", Sve.GatherVector(Mask<long>(1), (long*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVector(<long>, long*, <ulong>) 0", Sve.GatherVector(Mask<long>(0), (long*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVector(<long>, long*, <ulong>) 1", Sve.GatherVector(Mask<long>(1), (long*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVector(<uint>, uint*, <int>) 0", Sve.GatherVector(Mask<uint>(0), (uint*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVector(<uint>, uint*, <int>) 1", Sve.GatherVector(Mask<uint>(1), (uint*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVector(<uint>, uint*, <uint>) 0", Sve.GatherVector(Mask<uint>(0), (uint*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVector(<uint>, uint*, <uint>) 1", Sve.GatherVector(Mask<uint>(1), (uint*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVector(<ulong>, <ulong>) 0", Sve.GatherVector(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVector(<ulong>, <ulong>) 1", Sve.GatherVector(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVector(<ulong>, ulong*, <long>) 0", Sve.GatherVector(Mask<ulong>(0), (ulong*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVector(<ulong>, ulong*, <long>) 1", Sve.GatherVector(Mask<ulong>(1), (ulong*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVector(<ulong>, ulong*, <ulong>) 0", Sve.GatherVector(Mask<ulong>(0), (ulong*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVector(<ulong>, ulong*, <ulong>) 1", Sve.GatherVector(Mask<ulong>(1), (ulong*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorByteZeroExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<int>, byte*, <int>) 0", Sve.GatherVectorByteZeroExtend(Mask<int>(0), (byte*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<int>, byte*, <int>) 1", Sve.GatherVectorByteZeroExtend(Mask<int>(1), (byte*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<int>, byte*, <uint>) 0", Sve.GatherVectorByteZeroExtend(Mask<int>(0), (byte*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<int>, byte*, <uint>) 1", Sve.GatherVectorByteZeroExtend(Mask<int>(1), (byte*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<long>, <ulong>) 0", Sve.GatherVectorByteZeroExtend(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<long>, <ulong>) 1", Sve.GatherVectorByteZeroExtend(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<long>, byte*, <long>) 0", Sve.GatherVectorByteZeroExtend(Mask<long>(0), (byte*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<long>, byte*, <long>) 1", Sve.GatherVectorByteZeroExtend(Mask<long>(1), (byte*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<long>, byte*, <ulong>) 0", Sve.GatherVectorByteZeroExtend(Mask<long>(0), (byte*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<long>, byte*, <ulong>) 1", Sve.GatherVectorByteZeroExtend(Mask<long>(1), (byte*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<uint>, byte*, <int>) 0", Sve.GatherVectorByteZeroExtend(Mask<uint>(0), (byte*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<uint>, byte*, <int>) 1", Sve.GatherVectorByteZeroExtend(Mask<uint>(1), (byte*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<uint>, byte*, <uint>) 0", Sve.GatherVectorByteZeroExtend(Mask<uint>(0), (byte*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<uint>, byte*, <uint>) 1", Sve.GatherVectorByteZeroExtend(Mask<uint>(1), (byte*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<ulong>, <ulong>) 0", Sve.GatherVectorByteZeroExtend(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<ulong>, <ulong>) 1", Sve.GatherVectorByteZeroExtend(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<ulong>, byte*, <long>) 0", Sve.GatherVectorByteZeroExtend(Mask<ulong>(0), (byte*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<ulong>, byte*, <long>) 1", Sve.GatherVectorByteZeroExtend(Mask<ulong>(1), (byte*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<ulong>, byte*, <ulong>) 0", Sve.GatherVectorByteZeroExtend(Mask<ulong>(0), (byte*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorByteZeroExtend(<ulong>, byte*, <ulong>) 1", Sve.GatherVectorByteZeroExtend(Mask<ulong>(1), (byte*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorByteZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<int>, byte*, <int>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<int>(0), (byte*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<int>, byte*, <int>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<int>(1), (byte*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<int>, byte*, <uint>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<int>(0), (byte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<int>, byte*, <uint>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<int>(1), (byte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<long>, byte*, <long>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<long>(0), (byte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<long>, byte*, <long>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<long>(1), (byte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<long>, byte*, <ulong>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<long>(0), (byte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<long>, byte*, <ulong>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<long>(1), (byte*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<uint>, byte*, <int>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<uint>(0), (byte*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<uint>, byte*, <int>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<uint>(1), (byte*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<uint>, byte*, <uint>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<uint>(0), (byte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<uint>, byte*, <uint>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<uint>(1), (byte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<ulong>, byte*, <long>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<ulong>(0), (byte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<ulong>, byte*, <long>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<ulong>(1), (byte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<ulong>, byte*, <ulong>) 0", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<ulong>(0), (byte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorByteZeroExtendFirstFaulting(<ulong>, byte*, <ulong>) 1", Sve.GatherVectorByteZeroExtendFirstFaulting(Mask<ulong>(1), (byte*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<double>, <ulong>) 0", Sve.GatherVectorFirstFaulting(Mask<double>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<double>, <ulong>) 1", Sve.GatherVectorFirstFaulting(Mask<double>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<double>, double*, <long>) 0", Sve.GatherVectorFirstFaulting(Mask<double>(0), (double*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<double>, double*, <long>) 1", Sve.GatherVectorFirstFaulting(Mask<double>(1), (double*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<double>, double*, <ulong>) 0", Sve.GatherVectorFirstFaulting(Mask<double>(0), (double*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<double>, double*, <ulong>) 1", Sve.GatherVectorFirstFaulting(Mask<double>(1), (double*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<float>, float*, <int>) 0", Sve.GatherVectorFirstFaulting(Mask<float>(0), (float*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<float>, float*, <int>) 1", Sve.GatherVectorFirstFaulting(Mask<float>(1), (float*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<float>, float*, <uint>) 0", Sve.GatherVectorFirstFaulting(Mask<float>(0), (float*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<float>, float*, <uint>) 1", Sve.GatherVectorFirstFaulting(Mask<float>(1), (float*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<int>, int*, <int>) 0", Sve.GatherVectorFirstFaulting(Mask<int>(0), (int*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<int>, int*, <int>) 1", Sve.GatherVectorFirstFaulting(Mask<int>(1), (int*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<int>, int*, <uint>) 0", Sve.GatherVectorFirstFaulting(Mask<int>(0), (int*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<int>, int*, <uint>) 1", Sve.GatherVectorFirstFaulting(Mask<int>(1), (int*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<long>, long*, <long>) 0", Sve.GatherVectorFirstFaulting(Mask<long>(0), (long*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<long>, long*, <long>) 1", Sve.GatherVectorFirstFaulting(Mask<long>(1), (long*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<long>, long*, <ulong>) 0", Sve.GatherVectorFirstFaulting(Mask<long>(0), (long*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<long>, long*, <ulong>) 1", Sve.GatherVectorFirstFaulting(Mask<long>(1), (long*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<uint>, uint*, <int>) 0", Sve.GatherVectorFirstFaulting(Mask<uint>(0), (uint*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<uint>, uint*, <int>) 1", Sve.GatherVectorFirstFaulting(Mask<uint>(1), (uint*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<uint>, uint*, <uint>) 0", Sve.GatherVectorFirstFaulting(Mask<uint>(0), (uint*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<uint>, uint*, <uint>) 1", Sve.GatherVectorFirstFaulting(Mask<uint>(1), (uint*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<ulong>, ulong*, <long>) 0", Sve.GatherVectorFirstFaulting(Mask<ulong>(0), (ulong*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<ulong>, ulong*, <long>) 1", Sve.GatherVectorFirstFaulting(Mask<ulong>(1), (ulong*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<ulong>, ulong*, <ulong>) 0", Sve.GatherVectorFirstFaulting(Mask<ulong>(0), (ulong*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorFirstFaulting(<ulong>, ulong*, <ulong>) 1", Sve.GatherVectorFirstFaulting(Mask<ulong>(1), (ulong*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt16SignExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<int>, short*, <int>) 0", Sve.GatherVectorInt16SignExtend(Mask<int>(0), (short*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<int>, short*, <int>) 1", Sve.GatherVectorInt16SignExtend(Mask<int>(1), (short*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<int>, short*, <uint>) 0", Sve.GatherVectorInt16SignExtend(Mask<int>(0), (short*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<int>, short*, <uint>) 1", Sve.GatherVectorInt16SignExtend(Mask<int>(1), (short*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<long>, <ulong>) 0", Sve.GatherVectorInt16SignExtend(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<long>, <ulong>) 1", Sve.GatherVectorInt16SignExtend(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<long>, short*, <long>) 0", Sve.GatherVectorInt16SignExtend(Mask<long>(0), (short*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<long>, short*, <long>) 1", Sve.GatherVectorInt16SignExtend(Mask<long>(1), (short*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<long>, short*, <ulong>) 0", Sve.GatherVectorInt16SignExtend(Mask<long>(0), (short*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<long>, short*, <ulong>) 1", Sve.GatherVectorInt16SignExtend(Mask<long>(1), (short*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<uint>, short*, <int>) 0", Sve.GatherVectorInt16SignExtend(Mask<uint>(0), (short*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<uint>, short*, <int>) 1", Sve.GatherVectorInt16SignExtend(Mask<uint>(1), (short*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<uint>, short*, <uint>) 0", Sve.GatherVectorInt16SignExtend(Mask<uint>(0), (short*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<uint>, short*, <uint>) 1", Sve.GatherVectorInt16SignExtend(Mask<uint>(1), (short*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<ulong>, <ulong>) 0", Sve.GatherVectorInt16SignExtend(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<ulong>, <ulong>) 1", Sve.GatherVectorInt16SignExtend(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<ulong>, short*, <long>) 0", Sve.GatherVectorInt16SignExtend(Mask<ulong>(0), (short*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<ulong>, short*, <long>) 1", Sve.GatherVectorInt16SignExtend(Mask<ulong>(1), (short*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<ulong>, short*, <ulong>) 0", Sve.GatherVectorInt16SignExtend(Mask<ulong>(0), (short*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16SignExtend(<ulong>, short*, <ulong>) 1", Sve.GatherVectorInt16SignExtend(Mask<ulong>(1), (short*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt16SignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<int>, short*, <int>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<int>(0), (short*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<int>, short*, <int>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<int>(1), (short*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<int>, short*, <uint>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<int>(0), (short*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<int>, short*, <uint>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<int>(1), (short*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<long>, short*, <long>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<long>(0), (short*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<long>, short*, <long>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<long>(1), (short*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<long>, short*, <ulong>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<long>(0), (short*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<long>, short*, <ulong>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<long>(1), (short*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<uint>, short*, <int>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<uint>(0), (short*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<uint>, short*, <int>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<uint>(1), (short*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<uint>, short*, <uint>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<uint>(0), (short*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<uint>, short*, <uint>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<uint>(1), (short*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<ulong>, short*, <long>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<ulong>(0), (short*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<ulong>, short*, <long>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<ulong>(1), (short*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<ulong>, short*, <ulong>) 0", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<ulong>(0), (short*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16SignExtendFirstFaulting(<ulong>, short*, <ulong>) 1", Sve.GatherVectorInt16SignExtendFirstFaulting(Mask<ulong>(1), (short*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt16WithByteOffsetsSignExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<int>, short*, <int>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<int>(0), (short*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<int>, short*, <int>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<int>(1), (short*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<int>, short*, <uint>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<int>(0), (short*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<int>, short*, <uint>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<int>(1), (short*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<long>, short*, <long>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<long>(0), (short*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<long>, short*, <long>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<long>(1), (short*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<long>, short*, <ulong>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<long>(0), (short*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<long>, short*, <ulong>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<long>(1), (short*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<uint>, short*, <int>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<uint>(0), (short*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<uint>, short*, <int>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<uint>(1), (short*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<uint>, short*, <uint>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<uint>(0), (short*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<uint>, short*, <uint>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<uint>(1), (short*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<ulong>, short*, <long>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<ulong>(0), (short*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<ulong>, short*, <long>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<ulong>(1), (short*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<ulong>, short*, <ulong>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<ulong>(0), (short*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt16WithByteOffsetsSignExtend(<ulong>, short*, <ulong>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtend(Mask<ulong>(1), (short*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorInt16WithByteOffsetsSignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<int>, short*, <int>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<int>(0), (short*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<int>, short*, <int>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<int>(1), (short*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<int>, short*, <uint>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<int>(0), (short*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<int>, short*, <uint>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<int>(1), (short*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<long>, short*, <long>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<long>(0), (short*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<long>, short*, <long>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<long>(1), (short*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<long>, short*, <ulong>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<long>(0), (short*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<long>, short*, <ulong>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<long>(1), (short*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<uint>, short*, <int>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<uint>(0), (short*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<uint>, short*, <int>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<uint>(1), (short*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<uint>, short*, <uint>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<uint>(0), (short*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<uint>, short*, <uint>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<uint>(1), (short*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<ulong>, short*, <long>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(0), (short*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<ulong>, short*, <long>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(1), (short*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<ulong>, short*, <ulong>) 0", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(0), (short*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(<ulong>, short*, <ulong>) 1", Sve.GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(1), (short*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorInt32SignExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<long>, <ulong>) 0", Sve.GatherVectorInt32SignExtend(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<long>, <ulong>) 1", Sve.GatherVectorInt32SignExtend(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<long>, int*, <long>) 0", Sve.GatherVectorInt32SignExtend(Mask<long>(0), (int*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<long>, int*, <long>) 1", Sve.GatherVectorInt32SignExtend(Mask<long>(1), (int*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<long>, int*, <ulong>) 0", Sve.GatherVectorInt32SignExtend(Mask<long>(0), (int*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<long>, int*, <ulong>) 1", Sve.GatherVectorInt32SignExtend(Mask<long>(1), (int*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<ulong>, <ulong>) 0", Sve.GatherVectorInt32SignExtend(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<ulong>, <ulong>) 1", Sve.GatherVectorInt32SignExtend(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<ulong>, int*, <long>) 0", Sve.GatherVectorInt32SignExtend(Mask<ulong>(0), (int*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<ulong>, int*, <long>) 1", Sve.GatherVectorInt32SignExtend(Mask<ulong>(1), (int*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<ulong>, int*, <ulong>) 0", Sve.GatherVectorInt32SignExtend(Mask<ulong>(0), (int*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32SignExtend(<ulong>, int*, <ulong>) 1", Sve.GatherVectorInt32SignExtend(Mask<ulong>(1), (int*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt32SignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<long>, int*, <long>) 0", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<long>(0), (int*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<long>, int*, <long>) 1", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<long>(1), (int*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<long>, int*, <ulong>) 0", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<long>(0), (int*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<long>, int*, <ulong>) 1", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<long>(1), (int*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<ulong>, int*, <long>) 0", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<ulong>(0), (int*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<ulong>, int*, <long>) 1", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<ulong>(1), (int*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<ulong>, int*, <ulong>) 0", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<ulong>(0), (int*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32SignExtendFirstFaulting(<ulong>, int*, <ulong>) 1", Sve.GatherVectorInt32SignExtendFirstFaulting(Mask<ulong>(1), (int*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorInt32WithByteOffsetsSignExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<long>, int*, <long>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<long>(0), (int*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<long>, int*, <long>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<long>(1), (int*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<long>, int*, <ulong>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<long>(0), (int*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<long>, int*, <ulong>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<long>(1), (int*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<ulong>, int*, <long>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<ulong>(0), (int*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<ulong>, int*, <long>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<ulong>(1), (int*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<ulong>, int*, <ulong>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<ulong>(0), (int*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorInt32WithByteOffsetsSignExtend(<ulong>, int*, <ulong>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtend(Mask<ulong>(1), (int*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorInt32WithByteOffsetsSignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<long>, int*, <long>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<long>(0), (int*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<long>, int*, <long>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<long>(1), (int*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<long>, int*, <ulong>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<long>(0), (int*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<long>, int*, <ulong>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<long>(1), (int*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<ulong>, int*, <long>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(0), (int*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<ulong>, int*, <long>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(1), (int*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<ulong>, int*, <ulong>) 0", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(0), (int*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(<ulong>, int*, <ulong>) 1", Sve.GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Mask<ulong>(1), (int*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorSByteSignExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<int>, sbyte*, <int>) 0", Sve.GatherVectorSByteSignExtend(Mask<int>(0), (sbyte*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<int>, sbyte*, <int>) 1", Sve.GatherVectorSByteSignExtend(Mask<int>(1), (sbyte*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<int>, sbyte*, <uint>) 0", Sve.GatherVectorSByteSignExtend(Mask<int>(0), (sbyte*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<int>, sbyte*, <uint>) 1", Sve.GatherVectorSByteSignExtend(Mask<int>(1), (sbyte*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<long>, <ulong>) 0", Sve.GatherVectorSByteSignExtend(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<long>, <ulong>) 1", Sve.GatherVectorSByteSignExtend(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<long>, sbyte*, <long>) 0", Sve.GatherVectorSByteSignExtend(Mask<long>(0), (sbyte*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<long>, sbyte*, <long>) 1", Sve.GatherVectorSByteSignExtend(Mask<long>(1), (sbyte*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<long>, sbyte*, <ulong>) 0", Sve.GatherVectorSByteSignExtend(Mask<long>(0), (sbyte*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<long>, sbyte*, <ulong>) 1", Sve.GatherVectorSByteSignExtend(Mask<long>(1), (sbyte*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<uint>, sbyte*, <int>) 0", Sve.GatherVectorSByteSignExtend(Mask<uint>(0), (sbyte*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<uint>, sbyte*, <int>) 1", Sve.GatherVectorSByteSignExtend(Mask<uint>(1), (sbyte*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<uint>, sbyte*, <uint>) 0", Sve.GatherVectorSByteSignExtend(Mask<uint>(0), (sbyte*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<uint>, sbyte*, <uint>) 1", Sve.GatherVectorSByteSignExtend(Mask<uint>(1), (sbyte*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<ulong>, <ulong>) 0", Sve.GatherVectorSByteSignExtend(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<ulong>, <ulong>) 1", Sve.GatherVectorSByteSignExtend(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<ulong>, sbyte*, <long>) 0", Sve.GatherVectorSByteSignExtend(Mask<ulong>(0), (sbyte*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<ulong>, sbyte*, <long>) 1", Sve.GatherVectorSByteSignExtend(Mask<ulong>(1), (sbyte*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<ulong>, sbyte*, <ulong>) 0", Sve.GatherVectorSByteSignExtend(Mask<ulong>(0), (sbyte*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorSByteSignExtend(<ulong>, sbyte*, <ulong>) 1", Sve.GatherVectorSByteSignExtend(Mask<ulong>(1), (sbyte*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorSByteSignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<int>, sbyte*, <int>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<int>(0), (sbyte*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<int>, sbyte*, <int>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<int>(1), (sbyte*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<int>, sbyte*, <uint>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<int>(0), (sbyte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<int>, sbyte*, <uint>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<int>(1), (sbyte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<long>, sbyte*, <long>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<long>(0), (sbyte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<long>, sbyte*, <long>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<long>(1), (sbyte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<long>, sbyte*, <ulong>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<long>(0), (sbyte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<long>, sbyte*, <ulong>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<long>(1), (sbyte*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<uint>, sbyte*, <int>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<uint>(0), (sbyte*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<uint>, sbyte*, <int>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<uint>(1), (sbyte*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<uint>, sbyte*, <uint>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<uint>(0), (sbyte*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<uint>, sbyte*, <uint>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<uint>(1), (sbyte*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<ulong>, sbyte*, <long>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<ulong>(0), (sbyte*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<ulong>, sbyte*, <long>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<ulong>(1), (sbyte*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<ulong>, sbyte*, <ulong>) 0", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<ulong>(0), (sbyte*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorSByteSignExtendFirstFaulting(<ulong>, sbyte*, <ulong>) 1", Sve.GatherVectorSByteSignExtendFirstFaulting(Mask<ulong>(1), (sbyte*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt16WithByteOffsetsZeroExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<int>, ushort*, <int>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<int>(0), (ushort*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<int>, ushort*, <int>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<int>(1), (ushort*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<int>, ushort*, <uint>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<int>(0), (ushort*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<int>, ushort*, <uint>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<int>(1), (ushort*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<long>, ushort*, <long>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<long>(0), (ushort*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<long>, ushort*, <long>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<long>(1), (ushort*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<long>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<long>(0), (ushort*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<long>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<long>(1), (ushort*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<uint>, ushort*, <int>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<uint>(0), (ushort*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<uint>, ushort*, <int>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<uint>(1), (ushort*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<uint>, ushort*, <uint>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<uint>(0), (ushort*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<uint>, ushort*, <uint>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<uint>(1), (ushort*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<ulong>, ushort*, <long>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<ulong>(0), (ushort*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<ulong>, ushort*, <long>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<ulong>(1), (ushort*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<ulong>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<ulong>(0), (ushort*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16WithByteOffsetsZeroExtend(<ulong>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtend(Mask<ulong>(1), (ushort*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<int>, ushort*, <int>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<int>(0), (ushort*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<int>, ushort*, <int>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<int>(1), (ushort*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<int>, ushort*, <uint>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<int>(0), (ushort*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<int>, ushort*, <uint>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<int>(1), (ushort*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<long>, ushort*, <long>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(0), (ushort*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<long>, ushort*, <long>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(1), (ushort*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<long>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(0), (ushort*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<long>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(1), (ushort*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<uint>, ushort*, <int>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<uint>(0), (ushort*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<uint>, ushort*, <int>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<uint>(1), (ushort*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<uint>, ushort*, <uint>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<uint>(0), (ushort*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<uint>, ushort*, <uint>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<uint>(1), (ushort*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<ulong>, ushort*, <long>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(0), (ushort*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<ulong>, ushort*, <long>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(1), (ushort*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<ulong>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(0), (ushort*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(<ulong>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(1), (ushort*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt16ZeroExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<int>, ushort*, <int>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<int>(0), (ushort*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<int>, ushort*, <int>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<int>(1), (ushort*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<int>, ushort*, <uint>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<int>(0), (ushort*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<int>, ushort*, <uint>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<int>(1), (ushort*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<long>, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<long>, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<long>, ushort*, <long>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<long>(0), (ushort*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<long>, ushort*, <long>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<long>(1), (ushort*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<long>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<long>(0), (ushort*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<long>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<long>(1), (ushort*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<uint>, ushort*, <int>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<uint>(0), (ushort*)buffer, Indices<int>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<uint>, ushort*, <int>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<uint>(1), (ushort*)buffer, Indices<int>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<uint>, ushort*, <uint>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<uint>(0), (ushort*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<uint>, ushort*, <uint>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<uint>(1), (ushort*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<ulong>, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<ulong>, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<ulong>, ushort*, <long>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<ulong>(0), (ushort*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<ulong>, ushort*, <long>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<ulong>(1), (ushort*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<ulong>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtend(Mask<ulong>(0), (ushort*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt16ZeroExtend(<ulong>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtend(Mask<ulong>(1), (ushort*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorUInt16ZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<int>, ushort*, <int>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<int>(0), (ushort*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<int>, ushort*, <int>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<int>(1), (ushort*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<int>, ushort*, <uint>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<int>(0), (ushort*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<int>, ushort*, <uint>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<int>(1), (ushort*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<long>, ushort*, <long>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<long>(0), (ushort*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<long>, ushort*, <long>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<long>(1), (ushort*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<long>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<long>(0), (ushort*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<long>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<long>(1), (ushort*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<uint>, ushort*, <int>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<uint>(0), (ushort*)buffer, Indices<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<uint>, ushort*, <int>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<uint>(1), (ushort*)buffer, Indices<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<uint>, ushort*, <uint>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<uint>(0), (ushort*)buffer, Indices<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<uint>, ushort*, <uint>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<uint>(1), (ushort*)buffer, Indices<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<ulong>, ushort*, <long>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(0), (ushort*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<ulong>, ushort*, <long>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(1), (ushort*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<ulong>, ushort*, <ulong>) 0", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(0), (ushort*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt16ZeroExtendFirstFaulting(<ulong>, ushort*, <ulong>) 1", Sve.GatherVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(1), (ushort*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorUInt32WithByteOffsetsZeroExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<long>, uint*, <long>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<long>(0), (uint*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<long>, uint*, <long>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<long>(1), (uint*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<long>, uint*, <ulong>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<long>(0), (uint*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<long>, uint*, <ulong>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<long>(1), (uint*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<ulong>, uint*, <long>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<ulong>(0), (uint*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<ulong>, uint*, <long>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<ulong>(1), (uint*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<ulong>, uint*, <ulong>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<ulong>(0), (uint*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32WithByteOffsetsZeroExtend(<ulong>, uint*, <ulong>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtend(Mask<ulong>(1), (uint*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<long>, uint*, <long>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(0), (uint*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<long>, uint*, <long>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(1), (uint*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<long>, uint*, <ulong>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(0), (uint*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<long>, uint*, <ulong>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<long>(1), (uint*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<ulong>, uint*, <long>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(0), (uint*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<ulong>, uint*, <long>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(1), (uint*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<ulong>, uint*, <ulong>) 0", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(0), (uint*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(<ulong>, uint*, <ulong>) 1", Sve.GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Mask<ulong>(1), (uint*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorUInt32ZeroExtend()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<long>, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtend(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<long>, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtend(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<long>, uint*, <long>) 0", Sve.GatherVectorUInt32ZeroExtend(Mask<long>(0), (uint*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<long>, uint*, <long>) 1", Sve.GatherVectorUInt32ZeroExtend(Mask<long>(1), (uint*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<long>, uint*, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtend(Mask<long>(0), (uint*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<long>, uint*, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtend(Mask<long>(1), (uint*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<ulong>, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtend(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<ulong>, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtend(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<ulong>, uint*, <long>) 0", Sve.GatherVectorUInt32ZeroExtend(Mask<ulong>(0), (uint*)buffer, Indices<long>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<ulong>, uint*, <long>) 1", Sve.GatherVectorUInt32ZeroExtend(Mask<ulong>(1), (uint*)buffer, Indices<long>(1)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<ulong>, uint*, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtend(Mask<ulong>(0), (uint*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorUInt32ZeroExtend(<ulong>, uint*, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtend(Mask<ulong>(1), (uint*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorUInt32ZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<long>, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<long>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<long>, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<long>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<long>, uint*, <long>) 0", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<long>(0), (uint*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<long>, uint*, <long>) 1", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<long>(1), (uint*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<long>, uint*, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<long>(0), (uint*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<long>, uint*, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<long>(1), (uint*)buffer, Indices<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<ulong>, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(0), Addresses(buffer, 0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<ulong>, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(1), Addresses(buffer, 1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<ulong>, uint*, <long>) 0", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(0), (uint*)buffer, Indices<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<ulong>, uint*, <long>) 1", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(1), (uint*)buffer, Indices<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<ulong>, uint*, <ulong>) 0", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(0), (uint*)buffer, Indices<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorUInt32ZeroExtendFirstFaulting(<ulong>, uint*, <ulong>) 1", Sve.GatherVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(1), (uint*)buffer, Indices<ulong>(1)));
	}

	private static void TestGatherVectorWithByteOffsetFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<double>, double*, <long>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<double>(0), (double*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<double>, double*, <long>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<double>(1), (double*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<double>, double*, <ulong>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<double>(0), (double*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<double>, double*, <ulong>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<double>(1), (double*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<float>, float*, <int>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<float>(0), (float*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<float>, float*, <int>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<float>(1), (float*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<float>, float*, <uint>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<float>(0), (float*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<float>, float*, <uint>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<float>(1), (float*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<int>, int*, <int>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<int>(0), (int*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<int>, int*, <int>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<int>(1), (int*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<int>, int*, <uint>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<int>(0), (int*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<int>, int*, <uint>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<int>(1), (int*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<long>, long*, <long>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<long>(0), (long*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<long>, long*, <long>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<long>(1), (long*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<long>, long*, <ulong>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<long>(0), (long*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<long>, long*, <ulong>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<long>(1), (long*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<uint>, uint*, <int>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<uint>(0), (uint*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<uint>, uint*, <int>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<uint>(1), (uint*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<uint>, uint*, <uint>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<uint>(0), (uint*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<uint>, uint*, <uint>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<uint>(1), (uint*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<ulong>, ulong*, <long>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<ulong>(0), (ulong*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<ulong>, ulong*, <long>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<ulong>(1), (ulong*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<ulong>, ulong*, <ulong>) 0", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<ulong>(0), (ulong*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("GatherVectorWithByteOffsetFirstFaulting(<ulong>, ulong*, <ulong>) 1", Sve.GatherVectorWithByteOffsetFirstFaulting(Mask<ulong>(1), (ulong*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGatherVectorWithByteOffsets()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<double>, double*, <long>) 0", Sve.GatherVectorWithByteOffsets(Mask<double>(0), (double*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<double>, double*, <long>) 1", Sve.GatherVectorWithByteOffsets(Mask<double>(1), (double*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<double>, double*, <ulong>) 0", Sve.GatherVectorWithByteOffsets(Mask<double>(0), (double*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<double>, double*, <ulong>) 1", Sve.GatherVectorWithByteOffsets(Mask<double>(1), (double*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<float>, float*, <int>) 0", Sve.GatherVectorWithByteOffsets(Mask<float>(0), (float*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<float>, float*, <int>) 1", Sve.GatherVectorWithByteOffsets(Mask<float>(1), (float*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<float>, float*, <uint>) 0", Sve.GatherVectorWithByteOffsets(Mask<float>(0), (float*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<float>, float*, <uint>) 1", Sve.GatherVectorWithByteOffsets(Mask<float>(1), (float*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<int>, int*, <int>) 0", Sve.GatherVectorWithByteOffsets(Mask<int>(0), (int*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<int>, int*, <int>) 1", Sve.GatherVectorWithByteOffsets(Mask<int>(1), (int*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<int>, int*, <uint>) 0", Sve.GatherVectorWithByteOffsets(Mask<int>(0), (int*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<int>, int*, <uint>) 1", Sve.GatherVectorWithByteOffsets(Mask<int>(1), (int*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<long>, long*, <long>) 0", Sve.GatherVectorWithByteOffsets(Mask<long>(0), (long*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<long>, long*, <long>) 1", Sve.GatherVectorWithByteOffsets(Mask<long>(1), (long*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<long>, long*, <ulong>) 0", Sve.GatherVectorWithByteOffsets(Mask<long>(0), (long*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<long>, long*, <ulong>) 1", Sve.GatherVectorWithByteOffsets(Mask<long>(1), (long*)buffer, Offsets<ulong>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<uint>, uint*, <int>) 0", Sve.GatherVectorWithByteOffsets(Mask<uint>(0), (uint*)buffer, Offsets<int>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<uint>, uint*, <int>) 1", Sve.GatherVectorWithByteOffsets(Mask<uint>(1), (uint*)buffer, Offsets<int>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<uint>, uint*, <uint>) 0", Sve.GatherVectorWithByteOffsets(Mask<uint>(0), (uint*)buffer, Offsets<uint>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<uint>, uint*, <uint>) 1", Sve.GatherVectorWithByteOffsets(Mask<uint>(1), (uint*)buffer, Offsets<uint>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<ulong>, ulong*, <long>) 0", Sve.GatherVectorWithByteOffsets(Mask<ulong>(0), (ulong*)buffer, Offsets<long>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<ulong>, ulong*, <long>) 1", Sve.GatherVectorWithByteOffsets(Mask<ulong>(1), (ulong*)buffer, Offsets<long>(1)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<ulong>, ulong*, <ulong>) 0", Sve.GatherVectorWithByteOffsets(Mask<ulong>(0), (ulong*)buffer, Offsets<ulong>(0)));
		Fill(buffer);
		Out("GatherVectorWithByteOffsets(<ulong>, ulong*, <ulong>) 1", Sve.GatherVectorWithByteOffsets(Mask<ulong>(1), (ulong*)buffer, Offsets<ulong>(1)));
	}

	private static void TestGetFfrByte()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrByte(); Out("GetFfrByte() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrByte(); Out("GetFfrByte() 1", read); }
	}

	private static void TestGetFfrDouble()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrDouble(); Out("GetFfrDouble() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrDouble(); Out("GetFfrDouble() 1", read); }
	}

	private static void TestGetFfrInt16()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrInt16(); Out("GetFfrInt16() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrInt16(); Out("GetFfrInt16() 1", read); }
	}

	private static void TestGetFfrInt32()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrInt32(); Out("GetFfrInt32() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrInt32(); Out("GetFfrInt32() 1", read); }
	}

	private static void TestGetFfrInt64()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrInt64(); Out("GetFfrInt64() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrInt64(); Out("GetFfrInt64() 1", read); }
	}

	private static void TestGetFfrSByte()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrSByte(); Out("GetFfrSByte() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrSByte(); Out("GetFfrSByte() 1", read); }
	}

	private static void TestGetFfrSingle()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrSingle(); Out("GetFfrSingle() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrSingle(); Out("GetFfrSingle() 1", read); }
	}

	private static void TestGetFfrUInt16()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrUInt16(); Out("GetFfrUInt16() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrUInt16(); Out("GetFfrUInt16() 1", read); }
	}

	private static void TestGetFfrUInt32()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrUInt32(); Out("GetFfrUInt32() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrUInt32(); Out("GetFfrUInt32() 1", read); }
	}

	private static void TestGetFfrUInt64()
	{
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrUInt64(); Out("GetFfrUInt64() 0", read); }
		{ Sve.SetFfr(Leading<byte>(2)); var read = Sve.GetFfrUInt64(); Out("GetFfrUInt64() 1", read); }
	}

	private static void TestInsertIntoShiftedVector()
	{
		Out("InsertIntoShiftedVector(<byte>, byte) 0", Sve.InsertIntoShiftedVector(Data<byte>(0), (byte)Scalar(1)));
		Out("InsertIntoShiftedVector(<byte>, byte) 1", Sve.InsertIntoShiftedVector(Data<byte>(3), (byte)Scalar(4)));
		Out("InsertIntoShiftedVector(<double>, double) 0", Sve.InsertIntoShiftedVector(Data<double>(0), (double)Scalar(1)));
		Out("InsertIntoShiftedVector(<double>, double) 1", Sve.InsertIntoShiftedVector(Data<double>(3), (double)Scalar(4)));
		Out("InsertIntoShiftedVector(<float>, float) 0", Sve.InsertIntoShiftedVector(Data<float>(0), (float)Scalar(1)));
		Out("InsertIntoShiftedVector(<float>, float) 1", Sve.InsertIntoShiftedVector(Data<float>(3), (float)Scalar(4)));
		Out("InsertIntoShiftedVector(<int>, int) 0", Sve.InsertIntoShiftedVector(Data<int>(0), (int)Scalar(1)));
		Out("InsertIntoShiftedVector(<int>, int) 1", Sve.InsertIntoShiftedVector(Data<int>(3), (int)Scalar(4)));
		Out("InsertIntoShiftedVector(<long>, long) 0", Sve.InsertIntoShiftedVector(Data<long>(0), (long)Scalar(1)));
		Out("InsertIntoShiftedVector(<long>, long) 1", Sve.InsertIntoShiftedVector(Data<long>(3), (long)Scalar(4)));
		Out("InsertIntoShiftedVector(<sbyte>, sbyte) 0", Sve.InsertIntoShiftedVector(Data<sbyte>(0), (sbyte)Scalar(1)));
		Out("InsertIntoShiftedVector(<sbyte>, sbyte) 1", Sve.InsertIntoShiftedVector(Data<sbyte>(3), (sbyte)Scalar(4)));
		Out("InsertIntoShiftedVector(<short>, short) 0", Sve.InsertIntoShiftedVector(Data<short>(0), (short)Scalar(1)));
		Out("InsertIntoShiftedVector(<short>, short) 1", Sve.InsertIntoShiftedVector(Data<short>(3), (short)Scalar(4)));
		Out("InsertIntoShiftedVector(<uint>, uint) 0", Sve.InsertIntoShiftedVector(Data<uint>(0), (uint)Scalar(1)));
		Out("InsertIntoShiftedVector(<uint>, uint) 1", Sve.InsertIntoShiftedVector(Data<uint>(3), (uint)Scalar(4)));
		Out("InsertIntoShiftedVector(<ulong>, ulong) 0", Sve.InsertIntoShiftedVector(Data<ulong>(0), (ulong)Scalar(1)));
		Out("InsertIntoShiftedVector(<ulong>, ulong) 1", Sve.InsertIntoShiftedVector(Data<ulong>(3), (ulong)Scalar(4)));
		Out("InsertIntoShiftedVector(<ushort>, ushort) 0", Sve.InsertIntoShiftedVector(Data<ushort>(0), (ushort)Scalar(1)));
		Out("InsertIntoShiftedVector(<ushort>, ushort) 1", Sve.InsertIntoShiftedVector(Data<ushort>(3), (ushort)Scalar(4)));
	}

	private static void TestLeadingSignCount()
	{
		Out("LeadingSignCount(<int>) 0", Sve.LeadingSignCount(Data<int>(0)));
		Out("LeadingSignCount(<int>) 1", Sve.LeadingSignCount(Data<int>(3)));
		Out("LeadingSignCount(<long>) 0", Sve.LeadingSignCount(Data<long>(0)));
		Out("LeadingSignCount(<long>) 1", Sve.LeadingSignCount(Data<long>(3)));
		Out("LeadingSignCount(<sbyte>) 0", Sve.LeadingSignCount(Data<sbyte>(0)));
		Out("LeadingSignCount(<sbyte>) 1", Sve.LeadingSignCount(Data<sbyte>(3)));
		Out("LeadingSignCount(<short>) 0", Sve.LeadingSignCount(Data<short>(0)));
		Out("LeadingSignCount(<short>) 1", Sve.LeadingSignCount(Data<short>(3)));
	}

	private static void TestLeadingZeroCount()
	{
		Out("LeadingZeroCount(<byte>) 0", Sve.LeadingZeroCount(Data<byte>(0)));
		Out("LeadingZeroCount(<byte>) 1", Sve.LeadingZeroCount(Data<byte>(3)));
		Out("LeadingZeroCount(<int>) 0", Sve.LeadingZeroCount(Data<int>(0)));
		Out("LeadingZeroCount(<int>) 1", Sve.LeadingZeroCount(Data<int>(3)));
		Out("LeadingZeroCount(<long>) 0", Sve.LeadingZeroCount(Data<long>(0)));
		Out("LeadingZeroCount(<long>) 1", Sve.LeadingZeroCount(Data<long>(3)));
		Out("LeadingZeroCount(<sbyte>) 0", Sve.LeadingZeroCount(Data<sbyte>(0)));
		Out("LeadingZeroCount(<sbyte>) 1", Sve.LeadingZeroCount(Data<sbyte>(3)));
		Out("LeadingZeroCount(<short>) 0", Sve.LeadingZeroCount(Data<short>(0)));
		Out("LeadingZeroCount(<short>) 1", Sve.LeadingZeroCount(Data<short>(3)));
		Out("LeadingZeroCount(<uint>) 0", Sve.LeadingZeroCount(Data<uint>(0)));
		Out("LeadingZeroCount(<uint>) 1", Sve.LeadingZeroCount(Data<uint>(3)));
		Out("LeadingZeroCount(<ulong>) 0", Sve.LeadingZeroCount(Data<ulong>(0)));
		Out("LeadingZeroCount(<ulong>) 1", Sve.LeadingZeroCount(Data<ulong>(3)));
		Out("LeadingZeroCount(<ushort>) 0", Sve.LeadingZeroCount(Data<ushort>(0)));
		Out("LeadingZeroCount(<ushort>) 1", Sve.LeadingZeroCount(Data<ushort>(3)));
	}

	private static void TestLoad2xVectorAndUnzip()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<byte>(0), (byte*)buffer); Out("Load2xVectorAndUnzip(<byte>, byte*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<byte>, byte*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<byte>(1), (byte*)buffer); Out("Load2xVectorAndUnzip(<byte>, byte*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<byte>, byte*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<double>(0), (double*)buffer); Out("Load2xVectorAndUnzip(<double>, double*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<double>, double*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<double>(1), (double*)buffer); Out("Load2xVectorAndUnzip(<double>, double*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<double>, double*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<float>(0), (float*)buffer); Out("Load2xVectorAndUnzip(<float>, float*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<float>, float*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<float>(1), (float*)buffer); Out("Load2xVectorAndUnzip(<float>, float*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<float>, float*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<int>(0), (int*)buffer); Out("Load2xVectorAndUnzip(<int>, int*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<int>, int*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<int>(1), (int*)buffer); Out("Load2xVectorAndUnzip(<int>, int*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<int>, int*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<long>(0), (long*)buffer); Out("Load2xVectorAndUnzip(<long>, long*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<long>, long*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<long>(1), (long*)buffer); Out("Load2xVectorAndUnzip(<long>, long*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<long>, long*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<sbyte>(0), (sbyte*)buffer); Out("Load2xVectorAndUnzip(<sbyte>, sbyte*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<sbyte>, sbyte*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<sbyte>(1), (sbyte*)buffer); Out("Load2xVectorAndUnzip(<sbyte>, sbyte*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<sbyte>, sbyte*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<short>(0), (short*)buffer); Out("Load2xVectorAndUnzip(<short>, short*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<short>, short*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<short>(1), (short*)buffer); Out("Load2xVectorAndUnzip(<short>, short*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<short>, short*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<uint>(0), (uint*)buffer); Out("Load2xVectorAndUnzip(<uint>, uint*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<uint>, uint*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<uint>(1), (uint*)buffer); Out("Load2xVectorAndUnzip(<uint>, uint*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<uint>, uint*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<ulong>(0), (ulong*)buffer); Out("Load2xVectorAndUnzip(<ulong>, ulong*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<ulong>, ulong*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<ulong>(1), (ulong*)buffer); Out("Load2xVectorAndUnzip(<ulong>, ulong*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<ulong>, ulong*) 1 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<ushort>(0), (ushort*)buffer); Out("Load2xVectorAndUnzip(<ushort>, ushort*) 0 1", value.Item1); Out("Load2xVectorAndUnzip(<ushort>, ushort*) 0 2", value.Item2); }
		Fill(buffer);
		{ var value = Sve.Load2xVectorAndUnzip(Mask<ushort>(1), (ushort*)buffer); Out("Load2xVectorAndUnzip(<ushort>, ushort*) 1 1", value.Item1); Out("Load2xVectorAndUnzip(<ushort>, ushort*) 1 2", value.Item2); }
	}

	private static void TestLoad3xVectorAndUnzip()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<byte>(0), (byte*)buffer); Out("Load3xVectorAndUnzip(<byte>, byte*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<byte>, byte*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<byte>, byte*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<byte>(1), (byte*)buffer); Out("Load3xVectorAndUnzip(<byte>, byte*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<byte>, byte*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<byte>, byte*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<double>(0), (double*)buffer); Out("Load3xVectorAndUnzip(<double>, double*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<double>, double*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<double>, double*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<double>(1), (double*)buffer); Out("Load3xVectorAndUnzip(<double>, double*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<double>, double*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<double>, double*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<float>(0), (float*)buffer); Out("Load3xVectorAndUnzip(<float>, float*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<float>, float*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<float>, float*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<float>(1), (float*)buffer); Out("Load3xVectorAndUnzip(<float>, float*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<float>, float*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<float>, float*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<int>(0), (int*)buffer); Out("Load3xVectorAndUnzip(<int>, int*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<int>, int*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<int>, int*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<int>(1), (int*)buffer); Out("Load3xVectorAndUnzip(<int>, int*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<int>, int*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<int>, int*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<long>(0), (long*)buffer); Out("Load3xVectorAndUnzip(<long>, long*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<long>, long*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<long>, long*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<long>(1), (long*)buffer); Out("Load3xVectorAndUnzip(<long>, long*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<long>, long*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<long>, long*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<sbyte>(0), (sbyte*)buffer); Out("Load3xVectorAndUnzip(<sbyte>, sbyte*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<sbyte>, sbyte*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<sbyte>, sbyte*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<sbyte>(1), (sbyte*)buffer); Out("Load3xVectorAndUnzip(<sbyte>, sbyte*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<sbyte>, sbyte*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<sbyte>, sbyte*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<short>(0), (short*)buffer); Out("Load3xVectorAndUnzip(<short>, short*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<short>, short*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<short>, short*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<short>(1), (short*)buffer); Out("Load3xVectorAndUnzip(<short>, short*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<short>, short*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<short>, short*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<uint>(0), (uint*)buffer); Out("Load3xVectorAndUnzip(<uint>, uint*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<uint>, uint*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<uint>, uint*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<uint>(1), (uint*)buffer); Out("Load3xVectorAndUnzip(<uint>, uint*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<uint>, uint*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<uint>, uint*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<ulong>(0), (ulong*)buffer); Out("Load3xVectorAndUnzip(<ulong>, ulong*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<ulong>, ulong*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<ulong>, ulong*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<ulong>(1), (ulong*)buffer); Out("Load3xVectorAndUnzip(<ulong>, ulong*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<ulong>, ulong*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<ulong>, ulong*) 1 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<ushort>(0), (ushort*)buffer); Out("Load3xVectorAndUnzip(<ushort>, ushort*) 0 1", value.Item1); Out("Load3xVectorAndUnzip(<ushort>, ushort*) 0 2", value.Item2); Out("Load3xVectorAndUnzip(<ushort>, ushort*) 0 3", value.Item3); }
		Fill(buffer);
		{ var value = Sve.Load3xVectorAndUnzip(Mask<ushort>(1), (ushort*)buffer); Out("Load3xVectorAndUnzip(<ushort>, ushort*) 1 1", value.Item1); Out("Load3xVectorAndUnzip(<ushort>, ushort*) 1 2", value.Item2); Out("Load3xVectorAndUnzip(<ushort>, ushort*) 1 3", value.Item3); }
	}

	private static void TestLoad4xVectorAndUnzip()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<byte>(0), (byte*)buffer); Out("Load4xVectorAndUnzip(<byte>, byte*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<byte>, byte*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<byte>, byte*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<byte>, byte*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<byte>(1), (byte*)buffer); Out("Load4xVectorAndUnzip(<byte>, byte*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<byte>, byte*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<byte>, byte*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<byte>, byte*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<double>(0), (double*)buffer); Out("Load4xVectorAndUnzip(<double>, double*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<double>, double*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<double>, double*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<double>, double*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<double>(1), (double*)buffer); Out("Load4xVectorAndUnzip(<double>, double*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<double>, double*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<double>, double*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<double>, double*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<float>(0), (float*)buffer); Out("Load4xVectorAndUnzip(<float>, float*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<float>, float*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<float>, float*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<float>, float*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<float>(1), (float*)buffer); Out("Load4xVectorAndUnzip(<float>, float*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<float>, float*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<float>, float*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<float>, float*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<int>(0), (int*)buffer); Out("Load4xVectorAndUnzip(<int>, int*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<int>, int*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<int>, int*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<int>, int*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<int>(1), (int*)buffer); Out("Load4xVectorAndUnzip(<int>, int*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<int>, int*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<int>, int*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<int>, int*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<long>(0), (long*)buffer); Out("Load4xVectorAndUnzip(<long>, long*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<long>, long*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<long>, long*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<long>, long*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<long>(1), (long*)buffer); Out("Load4xVectorAndUnzip(<long>, long*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<long>, long*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<long>, long*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<long>, long*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<sbyte>(0), (sbyte*)buffer); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<sbyte>(1), (sbyte*)buffer); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<sbyte>, sbyte*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<short>(0), (short*)buffer); Out("Load4xVectorAndUnzip(<short>, short*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<short>, short*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<short>, short*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<short>, short*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<short>(1), (short*)buffer); Out("Load4xVectorAndUnzip(<short>, short*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<short>, short*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<short>, short*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<short>, short*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<uint>(0), (uint*)buffer); Out("Load4xVectorAndUnzip(<uint>, uint*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<uint>, uint*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<uint>, uint*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<uint>, uint*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<uint>(1), (uint*)buffer); Out("Load4xVectorAndUnzip(<uint>, uint*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<uint>, uint*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<uint>, uint*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<uint>, uint*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<ulong>(0), (ulong*)buffer); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<ulong>(1), (ulong*)buffer); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<ulong>, ulong*) 1 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<ushort>(0), (ushort*)buffer); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 0 1", value.Item1); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 0 2", value.Item2); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 0 3", value.Item3); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 0 4", value.Item4); }
		Fill(buffer);
		{ var value = Sve.Load4xVectorAndUnzip(Mask<ushort>(1), (ushort*)buffer); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 1 1", value.Item1); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 1 2", value.Item2); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 1 3", value.Item3); Out("Load4xVectorAndUnzip(<ushort>, ushort*) 1 4", value.Item4); }
	}

	private static void TestLoadVector128AndReplicateToVector()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<byte>, byte*) 0", Sve.LoadVector128AndReplicateToVector(Mask<byte>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<byte>, byte*) 1", Sve.LoadVector128AndReplicateToVector(Mask<byte>(1), (byte*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<double>, double*) 0", Sve.LoadVector128AndReplicateToVector(Mask<double>(0), (double*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<double>, double*) 1", Sve.LoadVector128AndReplicateToVector(Mask<double>(1), (double*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<float>, float*) 0", Sve.LoadVector128AndReplicateToVector(Mask<float>(0), (float*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<float>, float*) 1", Sve.LoadVector128AndReplicateToVector(Mask<float>(1), (float*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<int>, int*) 0", Sve.LoadVector128AndReplicateToVector(Mask<int>(0), (int*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<int>, int*) 1", Sve.LoadVector128AndReplicateToVector(Mask<int>(1), (int*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<long>, long*) 0", Sve.LoadVector128AndReplicateToVector(Mask<long>(0), (long*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<long>, long*) 1", Sve.LoadVector128AndReplicateToVector(Mask<long>(1), (long*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<sbyte>, sbyte*) 0", Sve.LoadVector128AndReplicateToVector(Mask<sbyte>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<sbyte>, sbyte*) 1", Sve.LoadVector128AndReplicateToVector(Mask<sbyte>(1), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<short>, short*) 0", Sve.LoadVector128AndReplicateToVector(Mask<short>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<short>, short*) 1", Sve.LoadVector128AndReplicateToVector(Mask<short>(1), (short*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<uint>, uint*) 0", Sve.LoadVector128AndReplicateToVector(Mask<uint>(0), (uint*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<uint>, uint*) 1", Sve.LoadVector128AndReplicateToVector(Mask<uint>(1), (uint*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<ulong>, ulong*) 0", Sve.LoadVector128AndReplicateToVector(Mask<ulong>(0), (ulong*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<ulong>, ulong*) 1", Sve.LoadVector128AndReplicateToVector(Mask<ulong>(1), (ulong*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<ushort>, ushort*) 0", Sve.LoadVector128AndReplicateToVector(Mask<ushort>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVector128AndReplicateToVector(<ushort>, ushort*) 1", Sve.LoadVector128AndReplicateToVector(Mask<ushort>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorByteNonFaultingZeroExtendToInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToInt16(<short>, byte*) 0", Sve.LoadVectorByteNonFaultingZeroExtendToInt16(Mask<short>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToInt16(<short>, byte*) 1", Sve.LoadVectorByteNonFaultingZeroExtendToInt16(Mask<short>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteNonFaultingZeroExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToInt32(<int>, byte*) 0", Sve.LoadVectorByteNonFaultingZeroExtendToInt32(Mask<int>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToInt32(<int>, byte*) 1", Sve.LoadVectorByteNonFaultingZeroExtendToInt32(Mask<int>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteNonFaultingZeroExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToInt64(<long>, byte*) 0", Sve.LoadVectorByteNonFaultingZeroExtendToInt64(Mask<long>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToInt64(<long>, byte*) 1", Sve.LoadVectorByteNonFaultingZeroExtendToInt64(Mask<long>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteNonFaultingZeroExtendToUInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToUInt16(<ushort>, byte*) 0", Sve.LoadVectorByteNonFaultingZeroExtendToUInt16(Mask<ushort>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToUInt16(<ushort>, byte*) 1", Sve.LoadVectorByteNonFaultingZeroExtendToUInt16(Mask<ushort>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteNonFaultingZeroExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToUInt32(<uint>, byte*) 0", Sve.LoadVectorByteNonFaultingZeroExtendToUInt32(Mask<uint>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToUInt32(<uint>, byte*) 1", Sve.LoadVectorByteNonFaultingZeroExtendToUInt32(Mask<uint>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteNonFaultingZeroExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToUInt64(<ulong>, byte*) 0", Sve.LoadVectorByteNonFaultingZeroExtendToUInt64(Mask<ulong>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteNonFaultingZeroExtendToUInt64(<ulong>, byte*) 1", Sve.LoadVectorByteNonFaultingZeroExtendToUInt64(Mask<ulong>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<int>, byte*) 0", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<int>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<int>, byte*) 1", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<int>(1), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<long>, byte*) 0", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<long>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<long>, byte*) 1", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<long>(1), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<short>, byte*) 0", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<short>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<short>, byte*) 1", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<short>(1), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<uint>, byte*) 0", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<uint>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<uint>, byte*) 1", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<uint>(1), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<ulong>, byte*) 0", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<ulong>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<ulong>, byte*) 1", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<ulong>(1), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<ushort>, byte*) 0", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<ushort>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorByteZeroExtendFirstFaulting(<ushort>, byte*) 1", Sve.LoadVectorByteZeroExtendFirstFaulting(Mask<ushort>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendToInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToInt16(<short>, byte*) 0", Sve.LoadVectorByteZeroExtendToInt16(Mask<short>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToInt16(<short>, byte*) 1", Sve.LoadVectorByteZeroExtendToInt16(Mask<short>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToInt32(<int>, byte*) 0", Sve.LoadVectorByteZeroExtendToInt32(Mask<int>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToInt32(<int>, byte*) 1", Sve.LoadVectorByteZeroExtendToInt32(Mask<int>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToInt64(<long>, byte*) 0", Sve.LoadVectorByteZeroExtendToInt64(Mask<long>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToInt64(<long>, byte*) 1", Sve.LoadVectorByteZeroExtendToInt64(Mask<long>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendToUInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToUInt16(<ushort>, byte*) 0", Sve.LoadVectorByteZeroExtendToUInt16(Mask<ushort>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToUInt16(<ushort>, byte*) 1", Sve.LoadVectorByteZeroExtendToUInt16(Mask<ushort>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToUInt32(<uint>, byte*) 0", Sve.LoadVectorByteZeroExtendToUInt32(Mask<uint>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToUInt32(<uint>, byte*) 1", Sve.LoadVectorByteZeroExtendToUInt32(Mask<uint>(1), (byte*)buffer));
	}

	private static void TestLoadVectorByteZeroExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToUInt64(<ulong>, byte*) 0", Sve.LoadVectorByteZeroExtendToUInt64(Mask<ulong>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorByteZeroExtendToUInt64(<ulong>, byte*) 1", Sve.LoadVectorByteZeroExtendToUInt64(Mask<ulong>(1), (byte*)buffer));
	}

	private static void TestLoadVectorFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<byte>, byte*) 0", Sve.LoadVectorFirstFaulting(Mask<byte>(0), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<byte>, byte*) 1", Sve.LoadVectorFirstFaulting(Mask<byte>(1), (byte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<double>, double*) 0", Sve.LoadVectorFirstFaulting(Mask<double>(0), (double*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<double>, double*) 1", Sve.LoadVectorFirstFaulting(Mask<double>(1), (double*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<float>, float*) 0", Sve.LoadVectorFirstFaulting(Mask<float>(0), (float*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<float>, float*) 1", Sve.LoadVectorFirstFaulting(Mask<float>(1), (float*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<int>, int*) 0", Sve.LoadVectorFirstFaulting(Mask<int>(0), (int*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<int>, int*) 1", Sve.LoadVectorFirstFaulting(Mask<int>(1), (int*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<long>, long*) 0", Sve.LoadVectorFirstFaulting(Mask<long>(0), (long*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<long>, long*) 1", Sve.LoadVectorFirstFaulting(Mask<long>(1), (long*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<sbyte>, sbyte*) 0", Sve.LoadVectorFirstFaulting(Mask<sbyte>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<sbyte>, sbyte*) 1", Sve.LoadVectorFirstFaulting(Mask<sbyte>(1), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<short>, short*) 0", Sve.LoadVectorFirstFaulting(Mask<short>(0), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<short>, short*) 1", Sve.LoadVectorFirstFaulting(Mask<short>(1), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<uint>, uint*) 0", Sve.LoadVectorFirstFaulting(Mask<uint>(0), (uint*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<uint>, uint*) 1", Sve.LoadVectorFirstFaulting(Mask<uint>(1), (uint*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<ulong>, ulong*) 0", Sve.LoadVectorFirstFaulting(Mask<ulong>(0), (ulong*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<ulong>, ulong*) 1", Sve.LoadVectorFirstFaulting(Mask<ulong>(1), (ulong*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<ushort>, ushort*) 0", Sve.LoadVectorFirstFaulting(Mask<ushort>(0), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorFirstFaulting(<ushort>, ushort*) 1", Sve.LoadVectorFirstFaulting(Mask<ushort>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorInt16NonFaultingSignExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToInt32(<int>, short*) 0", Sve.LoadVectorInt16NonFaultingSignExtendToInt32(Mask<int>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToInt32(<int>, short*) 1", Sve.LoadVectorInt16NonFaultingSignExtendToInt32(Mask<int>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16NonFaultingSignExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToInt64(<long>, short*) 0", Sve.LoadVectorInt16NonFaultingSignExtendToInt64(Mask<long>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToInt64(<long>, short*) 1", Sve.LoadVectorInt16NonFaultingSignExtendToInt64(Mask<long>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16NonFaultingSignExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToUInt32(<uint>, short*) 0", Sve.LoadVectorInt16NonFaultingSignExtendToUInt32(Mask<uint>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToUInt32(<uint>, short*) 1", Sve.LoadVectorInt16NonFaultingSignExtendToUInt32(Mask<uint>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16NonFaultingSignExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToUInt64(<ulong>, short*) 0", Sve.LoadVectorInt16NonFaultingSignExtendToUInt64(Mask<ulong>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16NonFaultingSignExtendToUInt64(<ulong>, short*) 1", Sve.LoadVectorInt16NonFaultingSignExtendToUInt64(Mask<ulong>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16SignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<int>, short*) 0", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<int>(0), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<int>, short*) 1", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<int>(1), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<long>, short*) 0", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<long>(0), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<long>, short*) 1", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<long>(1), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<uint>, short*) 0", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<uint>(0), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<uint>, short*) 1", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<uint>(1), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<ulong>, short*) 0", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<ulong>(0), (short*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt16SignExtendFirstFaulting(<ulong>, short*) 1", Sve.LoadVectorInt16SignExtendFirstFaulting(Mask<ulong>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16SignExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToInt32(<int>, short*) 0", Sve.LoadVectorInt16SignExtendToInt32(Mask<int>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToInt32(<int>, short*) 1", Sve.LoadVectorInt16SignExtendToInt32(Mask<int>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16SignExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToInt64(<long>, short*) 0", Sve.LoadVectorInt16SignExtendToInt64(Mask<long>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToInt64(<long>, short*) 1", Sve.LoadVectorInt16SignExtendToInt64(Mask<long>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16SignExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToUInt32(<uint>, short*) 0", Sve.LoadVectorInt16SignExtendToUInt32(Mask<uint>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToUInt32(<uint>, short*) 1", Sve.LoadVectorInt16SignExtendToUInt32(Mask<uint>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt16SignExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToUInt64(<ulong>, short*) 0", Sve.LoadVectorInt16SignExtendToUInt64(Mask<ulong>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorInt16SignExtendToUInt64(<ulong>, short*) 1", Sve.LoadVectorInt16SignExtendToUInt64(Mask<ulong>(1), (short*)buffer));
	}

	private static void TestLoadVectorInt32NonFaultingSignExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt32NonFaultingSignExtendToInt64(<long>, int*) 0", Sve.LoadVectorInt32NonFaultingSignExtendToInt64(Mask<long>(0), (int*)buffer));
		Fill(buffer);
		Out("LoadVectorInt32NonFaultingSignExtendToInt64(<long>, int*) 1", Sve.LoadVectorInt32NonFaultingSignExtendToInt64(Mask<long>(1), (int*)buffer));
	}

	private static void TestLoadVectorInt32NonFaultingSignExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt32NonFaultingSignExtendToUInt64(<ulong>, int*) 0", Sve.LoadVectorInt32NonFaultingSignExtendToUInt64(Mask<ulong>(0), (int*)buffer));
		Fill(buffer);
		Out("LoadVectorInt32NonFaultingSignExtendToUInt64(<ulong>, int*) 1", Sve.LoadVectorInt32NonFaultingSignExtendToUInt64(Mask<ulong>(1), (int*)buffer));
	}

	private static void TestLoadVectorInt32SignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt32SignExtendFirstFaulting(<long>, int*) 0", Sve.LoadVectorInt32SignExtendFirstFaulting(Mask<long>(0), (int*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt32SignExtendFirstFaulting(<long>, int*) 1", Sve.LoadVectorInt32SignExtendFirstFaulting(Mask<long>(1), (int*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt32SignExtendFirstFaulting(<ulong>, int*) 0", Sve.LoadVectorInt32SignExtendFirstFaulting(Mask<ulong>(0), (int*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorInt32SignExtendFirstFaulting(<ulong>, int*) 1", Sve.LoadVectorInt32SignExtendFirstFaulting(Mask<ulong>(1), (int*)buffer));
	}

	private static void TestLoadVectorInt32SignExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt32SignExtendToInt64(<long>, int*) 0", Sve.LoadVectorInt32SignExtendToInt64(Mask<long>(0), (int*)buffer));
		Fill(buffer);
		Out("LoadVectorInt32SignExtendToInt64(<long>, int*) 1", Sve.LoadVectorInt32SignExtendToInt64(Mask<long>(1), (int*)buffer));
	}

	private static void TestLoadVectorInt32SignExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorInt32SignExtendToUInt64(<ulong>, int*) 0", Sve.LoadVectorInt32SignExtendToUInt64(Mask<ulong>(0), (int*)buffer));
		Fill(buffer);
		Out("LoadVectorInt32SignExtendToUInt64(<ulong>, int*) 1", Sve.LoadVectorInt32SignExtendToUInt64(Mask<ulong>(1), (int*)buffer));
	}

	private static void TestLoadVectorNonFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorNonFaulting(<byte>, byte*) 0", Sve.LoadVectorNonFaulting(Mask<byte>(0), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<byte>, byte*) 1", Sve.LoadVectorNonFaulting(Mask<byte>(1), (byte*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<double>, double*) 0", Sve.LoadVectorNonFaulting(Mask<double>(0), (double*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<double>, double*) 1", Sve.LoadVectorNonFaulting(Mask<double>(1), (double*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<float>, float*) 0", Sve.LoadVectorNonFaulting(Mask<float>(0), (float*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<float>, float*) 1", Sve.LoadVectorNonFaulting(Mask<float>(1), (float*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<int>, int*) 0", Sve.LoadVectorNonFaulting(Mask<int>(0), (int*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<int>, int*) 1", Sve.LoadVectorNonFaulting(Mask<int>(1), (int*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<long>, long*) 0", Sve.LoadVectorNonFaulting(Mask<long>(0), (long*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<long>, long*) 1", Sve.LoadVectorNonFaulting(Mask<long>(1), (long*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<sbyte>, sbyte*) 0", Sve.LoadVectorNonFaulting(Mask<sbyte>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<sbyte>, sbyte*) 1", Sve.LoadVectorNonFaulting(Mask<sbyte>(1), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<short>, short*) 0", Sve.LoadVectorNonFaulting(Mask<short>(0), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<short>, short*) 1", Sve.LoadVectorNonFaulting(Mask<short>(1), (short*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<uint>, uint*) 0", Sve.LoadVectorNonFaulting(Mask<uint>(0), (uint*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<uint>, uint*) 1", Sve.LoadVectorNonFaulting(Mask<uint>(1), (uint*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<ulong>, ulong*) 0", Sve.LoadVectorNonFaulting(Mask<ulong>(0), (ulong*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<ulong>, ulong*) 1", Sve.LoadVectorNonFaulting(Mask<ulong>(1), (ulong*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<ushort>, ushort*) 0", Sve.LoadVectorNonFaulting(Mask<ushort>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorNonFaulting(<ushort>, ushort*) 1", Sve.LoadVectorNonFaulting(Mask<ushort>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorSByteNonFaultingSignExtendToInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToInt16(<short>, sbyte*) 0", Sve.LoadVectorSByteNonFaultingSignExtendToInt16(Mask<short>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToInt16(<short>, sbyte*) 1", Sve.LoadVectorSByteNonFaultingSignExtendToInt16(Mask<short>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteNonFaultingSignExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToInt32(<int>, sbyte*) 0", Sve.LoadVectorSByteNonFaultingSignExtendToInt32(Mask<int>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToInt32(<int>, sbyte*) 1", Sve.LoadVectorSByteNonFaultingSignExtendToInt32(Mask<int>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteNonFaultingSignExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToInt64(<long>, sbyte*) 0", Sve.LoadVectorSByteNonFaultingSignExtendToInt64(Mask<long>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToInt64(<long>, sbyte*) 1", Sve.LoadVectorSByteNonFaultingSignExtendToInt64(Mask<long>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteNonFaultingSignExtendToUInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToUInt16(<ushort>, sbyte*) 0", Sve.LoadVectorSByteNonFaultingSignExtendToUInt16(Mask<ushort>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToUInt16(<ushort>, sbyte*) 1", Sve.LoadVectorSByteNonFaultingSignExtendToUInt16(Mask<ushort>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteNonFaultingSignExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToUInt32(<uint>, sbyte*) 0", Sve.LoadVectorSByteNonFaultingSignExtendToUInt32(Mask<uint>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToUInt32(<uint>, sbyte*) 1", Sve.LoadVectorSByteNonFaultingSignExtendToUInt32(Mask<uint>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteNonFaultingSignExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToUInt64(<ulong>, sbyte*) 0", Sve.LoadVectorSByteNonFaultingSignExtendToUInt64(Mask<ulong>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteNonFaultingSignExtendToUInt64(<ulong>, sbyte*) 1", Sve.LoadVectorSByteNonFaultingSignExtendToUInt64(Mask<ulong>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<int>, sbyte*) 0", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<int>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<int>, sbyte*) 1", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<int>(1), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<long>, sbyte*) 0", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<long>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<long>, sbyte*) 1", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<long>(1), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<short>, sbyte*) 0", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<short>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<short>, sbyte*) 1", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<short>(1), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<uint>, sbyte*) 0", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<uint>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<uint>, sbyte*) 1", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<uint>(1), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<ulong>, sbyte*) 0", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<ulong>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<ulong>, sbyte*) 1", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<ulong>(1), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<ushort>, sbyte*) 0", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<ushort>(0), (sbyte*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorSByteSignExtendFirstFaulting(<ushort>, sbyte*) 1", Sve.LoadVectorSByteSignExtendFirstFaulting(Mask<ushort>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendToInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToInt16(<short>, sbyte*) 0", Sve.LoadVectorSByteSignExtendToInt16(Mask<short>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToInt16(<short>, sbyte*) 1", Sve.LoadVectorSByteSignExtendToInt16(Mask<short>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToInt32(<int>, sbyte*) 0", Sve.LoadVectorSByteSignExtendToInt32(Mask<int>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToInt32(<int>, sbyte*) 1", Sve.LoadVectorSByteSignExtendToInt32(Mask<int>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToInt64(<long>, sbyte*) 0", Sve.LoadVectorSByteSignExtendToInt64(Mask<long>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToInt64(<long>, sbyte*) 1", Sve.LoadVectorSByteSignExtendToInt64(Mask<long>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendToUInt16()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToUInt16(<ushort>, sbyte*) 0", Sve.LoadVectorSByteSignExtendToUInt16(Mask<ushort>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToUInt16(<ushort>, sbyte*) 1", Sve.LoadVectorSByteSignExtendToUInt16(Mask<ushort>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToUInt32(<uint>, sbyte*) 0", Sve.LoadVectorSByteSignExtendToUInt32(Mask<uint>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToUInt32(<uint>, sbyte*) 1", Sve.LoadVectorSByteSignExtendToUInt32(Mask<uint>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorSByteSignExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToUInt64(<ulong>, sbyte*) 0", Sve.LoadVectorSByteSignExtendToUInt64(Mask<ulong>(0), (sbyte*)buffer));
		Fill(buffer);
		Out("LoadVectorSByteSignExtendToUInt64(<ulong>, sbyte*) 1", Sve.LoadVectorSByteSignExtendToUInt64(Mask<ulong>(1), (sbyte*)buffer));
	}

	private static void TestLoadVectorUInt16NonFaultingZeroExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToInt32(<int>, ushort*) 0", Sve.LoadVectorUInt16NonFaultingZeroExtendToInt32(Mask<int>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToInt32(<int>, ushort*) 1", Sve.LoadVectorUInt16NonFaultingZeroExtendToInt32(Mask<int>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16NonFaultingZeroExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToInt64(<long>, ushort*) 0", Sve.LoadVectorUInt16NonFaultingZeroExtendToInt64(Mask<long>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToInt64(<long>, ushort*) 1", Sve.LoadVectorUInt16NonFaultingZeroExtendToInt64(Mask<long>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16NonFaultingZeroExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToUInt32(<uint>, ushort*) 0", Sve.LoadVectorUInt16NonFaultingZeroExtendToUInt32(Mask<uint>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToUInt32(<uint>, ushort*) 1", Sve.LoadVectorUInt16NonFaultingZeroExtendToUInt32(Mask<uint>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16NonFaultingZeroExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToUInt64(<ulong>, ushort*) 0", Sve.LoadVectorUInt16NonFaultingZeroExtendToUInt64(Mask<ulong>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16NonFaultingZeroExtendToUInt64(<ulong>, ushort*) 1", Sve.LoadVectorUInt16NonFaultingZeroExtendToUInt64(Mask<ulong>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16ZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<int>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<int>(0), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<int>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<int>(1), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<long>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<long>(0), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<long>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<long>(1), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<uint>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<uint>(0), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<uint>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<uint>(1), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<ulong>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(0), (ushort*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt16ZeroExtendFirstFaulting(<ulong>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendFirstFaulting(Mask<ulong>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16ZeroExtendToInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToInt32(<int>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendToInt32(Mask<int>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToInt32(<int>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendToInt32(Mask<int>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16ZeroExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToInt64(<long>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendToInt64(Mask<long>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToInt64(<long>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendToInt64(Mask<long>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16ZeroExtendToUInt32()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToUInt32(<uint>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendToUInt32(Mask<uint>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToUInt32(<uint>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendToUInt32(Mask<uint>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt16ZeroExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToUInt64(<ulong>, ushort*) 0", Sve.LoadVectorUInt16ZeroExtendToUInt64(Mask<ulong>(0), (ushort*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt16ZeroExtendToUInt64(<ulong>, ushort*) 1", Sve.LoadVectorUInt16ZeroExtendToUInt64(Mask<ulong>(1), (ushort*)buffer));
	}

	private static void TestLoadVectorUInt32NonFaultingZeroExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt32NonFaultingZeroExtendToInt64(<long>, uint*) 0", Sve.LoadVectorUInt32NonFaultingZeroExtendToInt64(Mask<long>(0), (uint*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt32NonFaultingZeroExtendToInt64(<long>, uint*) 1", Sve.LoadVectorUInt32NonFaultingZeroExtendToInt64(Mask<long>(1), (uint*)buffer));
	}

	private static void TestLoadVectorUInt32NonFaultingZeroExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt32NonFaultingZeroExtendToUInt64(<ulong>, uint*) 0", Sve.LoadVectorUInt32NonFaultingZeroExtendToUInt64(Mask<ulong>(0), (uint*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt32NonFaultingZeroExtendToUInt64(<ulong>, uint*) 1", Sve.LoadVectorUInt32NonFaultingZeroExtendToUInt64(Mask<ulong>(1), (uint*)buffer));
	}

	private static void TestLoadVectorUInt32ZeroExtendFirstFaulting()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt32ZeroExtendFirstFaulting(<long>, uint*) 0", Sve.LoadVectorUInt32ZeroExtendFirstFaulting(Mask<long>(0), (uint*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt32ZeroExtendFirstFaulting(<long>, uint*) 1", Sve.LoadVectorUInt32ZeroExtendFirstFaulting(Mask<long>(1), (uint*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt32ZeroExtendFirstFaulting(<ulong>, uint*) 0", Sve.LoadVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(0), (uint*)buffer));
		Fill(buffer);
		Sve.SetFfr(Sve.CreateTrueMaskByte());
		Out("LoadVectorUInt32ZeroExtendFirstFaulting(<ulong>, uint*) 1", Sve.LoadVectorUInt32ZeroExtendFirstFaulting(Mask<ulong>(1), (uint*)buffer));
	}

	private static void TestLoadVectorUInt32ZeroExtendToInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt32ZeroExtendToInt64(<long>, uint*) 0", Sve.LoadVectorUInt32ZeroExtendToInt64(Mask<long>(0), (uint*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt32ZeroExtendToInt64(<long>, uint*) 1", Sve.LoadVectorUInt32ZeroExtendToInt64(Mask<long>(1), (uint*)buffer));
	}

	private static void TestLoadVectorUInt32ZeroExtendToUInt64()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Out("LoadVectorUInt32ZeroExtendToUInt64(<ulong>, uint*) 0", Sve.LoadVectorUInt32ZeroExtendToUInt64(Mask<ulong>(0), (uint*)buffer));
		Fill(buffer);
		Out("LoadVectorUInt32ZeroExtendToUInt64(<ulong>, uint*) 1", Sve.LoadVectorUInt32ZeroExtendToUInt64(Mask<ulong>(1), (uint*)buffer));
	}

	private static void TestMultiplyAddRotateComplex()
	{
		Out("MultiplyAddRotateComplex(<double>, <double>, <double>, byte) 0", Sve.MultiplyAddRotateComplex(Data<double>(0), Data<double>(1), Data<double>(2), 0));
		Out("MultiplyAddRotateComplex(<double>, <double>, <double>, byte) 1", Sve.MultiplyAddRotateComplex(Data<double>(3), Data<double>(4), Data<double>(5), 3));
		Out("MultiplyAddRotateComplex(<float>, <float>, <float>, byte) 0", Sve.MultiplyAddRotateComplex(Data<float>(0), Data<float>(1), Data<float>(2), 0));
		Out("MultiplyAddRotateComplex(<float>, <float>, <float>, byte) 1", Sve.MultiplyAddRotateComplex(Data<float>(3), Data<float>(4), Data<float>(5), 3));
	}

	private static void TestMultiplyAddRotateComplexBySelectedScalar()
	{
		Out("MultiplyAddRotateComplexBySelectedScalar(<float>, <float>, <float>, byte, byte) 0", Sve.MultiplyAddRotateComplexBySelectedScalar(Data<float>(0), Data<float>(1), Data<float>(2), 0, 0));
		Out("MultiplyAddRotateComplexBySelectedScalar(<float>, <float>, <float>, byte, byte) 1", Sve.MultiplyAddRotateComplexBySelectedScalar(Data<float>(3), Data<float>(4), Data<float>(5), 1, 3));
	}

	private static void TestMultiplyBySelectedScalar()
	{
		Out("MultiplyBySelectedScalar(<double>, <double>, byte) 0", Sve.MultiplyBySelectedScalar(Data<double>(0), Data<double>(1), 0));
		Out("MultiplyBySelectedScalar(<double>, <double>, byte) 1", Sve.MultiplyBySelectedScalar(Data<double>(3), Data<double>(4), 1));
		Out("MultiplyBySelectedScalar(<float>, <float>, byte) 0", Sve.MultiplyBySelectedScalar(Data<float>(0), Data<float>(1), 0));
		Out("MultiplyBySelectedScalar(<float>, <float>, byte) 1", Sve.MultiplyBySelectedScalar(Data<float>(3), Data<float>(4), 3));
	}

	private static void TestMultiplyExtended()
	{
		Out("MultiplyExtended(<double>, <double>) 0", Sve.MultiplyExtended(Data<double>(0), Data<double>(1)));
		Out("MultiplyExtended(<double>, <double>) 1", Sve.MultiplyExtended(Data<double>(3), Data<double>(4)));
		Out("MultiplyExtended(<float>, <float>) 0", Sve.MultiplyExtended(Data<float>(0), Data<float>(1)));
		Out("MultiplyExtended(<float>, <float>) 1", Sve.MultiplyExtended(Data<float>(3), Data<float>(4)));
	}

	private static void TestPopCount()
	{
		Out("PopCount(<byte>) 0", Sve.PopCount(Data<byte>(0)));
		Out("PopCount(<byte>) 1", Sve.PopCount(Data<byte>(3)));
		Out("PopCount(<double>) 0", Sve.PopCount(Data<double>(0)));
		Out("PopCount(<double>) 1", Sve.PopCount(Data<double>(3)));
		Out("PopCount(<float>) 0", Sve.PopCount(Data<float>(0)));
		Out("PopCount(<float>) 1", Sve.PopCount(Data<float>(3)));
		Out("PopCount(<int>) 0", Sve.PopCount(Data<int>(0)));
		Out("PopCount(<int>) 1", Sve.PopCount(Data<int>(3)));
		Out("PopCount(<long>) 0", Sve.PopCount(Data<long>(0)));
		Out("PopCount(<long>) 1", Sve.PopCount(Data<long>(3)));
		Out("PopCount(<sbyte>) 0", Sve.PopCount(Data<sbyte>(0)));
		Out("PopCount(<sbyte>) 1", Sve.PopCount(Data<sbyte>(3)));
		Out("PopCount(<short>) 0", Sve.PopCount(Data<short>(0)));
		Out("PopCount(<short>) 1", Sve.PopCount(Data<short>(3)));
		Out("PopCount(<uint>) 0", Sve.PopCount(Data<uint>(0)));
		Out("PopCount(<uint>) 1", Sve.PopCount(Data<uint>(3)));
		Out("PopCount(<ulong>) 0", Sve.PopCount(Data<ulong>(0)));
		Out("PopCount(<ulong>) 1", Sve.PopCount(Data<ulong>(3)));
		Out("PopCount(<ushort>) 0", Sve.PopCount(Data<ushort>(0)));
		Out("PopCount(<ushort>) 1", Sve.PopCount(Data<ushort>(3)));
	}

	private static void TestPrefetch16Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Prefetch16Bit(Mask<ushort>(0), (void*)buffer, SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("Prefetch16Bit(<ushort>, void*, SvePrefetchType) 0");
		Fill(buffer);
		Sve.Prefetch16Bit(Mask<ushort>(1), (void*)buffer, SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("Prefetch16Bit(<ushort>, void*, SvePrefetchType) 1");
	}

	private static void TestPrefetch32Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Prefetch32Bit(Mask<uint>(0), (void*)buffer, SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("Prefetch32Bit(<uint>, void*, SvePrefetchType) 0");
		Fill(buffer);
		Sve.Prefetch32Bit(Mask<uint>(1), (void*)buffer, SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("Prefetch32Bit(<uint>, void*, SvePrefetchType) 1");
	}

	private static void TestPrefetch64Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Prefetch64Bit(Mask<ulong>(0), (void*)buffer, SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("Prefetch64Bit(<ulong>, void*, SvePrefetchType) 0");
		Fill(buffer);
		Sve.Prefetch64Bit(Mask<ulong>(1), (void*)buffer, SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("Prefetch64Bit(<ulong>, void*, SvePrefetchType) 1");
	}

	private static void TestPrefetch8Bit()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Prefetch8Bit(Mask<byte>(0), (void*)buffer, SvePrefetchType.LoadL1Temporal);
		Console.WriteLine("Prefetch8Bit(<byte>, void*, SvePrefetchType) 0");
		Fill(buffer);
		Sve.Prefetch8Bit(Mask<byte>(1), (void*)buffer, SvePrefetchType.StoreL3NonTemporal);
		Console.WriteLine("Prefetch8Bit(<byte>, void*, SvePrefetchType) 1");
	}

	private static void TestReciprocalEstimate()
	{
		Out("ReciprocalEstimate(<double>) 0", Sve.ReciprocalEstimate(Data<double>(0)));
		Out("ReciprocalEstimate(<double>) 1", Sve.ReciprocalEstimate(Data<double>(3)));
		Out("ReciprocalEstimate(<float>) 0", Sve.ReciprocalEstimate(Data<float>(0)));
		Out("ReciprocalEstimate(<float>) 1", Sve.ReciprocalEstimate(Data<float>(3)));
	}

	private static void TestReciprocalExponent()
	{
		Out("ReciprocalExponent(<double>) 0", Sve.ReciprocalExponent(Data<double>(0)));
		Out("ReciprocalExponent(<double>) 1", Sve.ReciprocalExponent(Data<double>(3)));
		Out("ReciprocalExponent(<float>) 0", Sve.ReciprocalExponent(Data<float>(0)));
		Out("ReciprocalExponent(<float>) 1", Sve.ReciprocalExponent(Data<float>(3)));
	}

	private static void TestReciprocalSqrtEstimate()
	{
		Out("ReciprocalSqrtEstimate(<double>) 0", Sve.ReciprocalSqrtEstimate(Data<double>(0)));
		Out("ReciprocalSqrtEstimate(<double>) 1", Sve.ReciprocalSqrtEstimate(Data<double>(3)));
		Out("ReciprocalSqrtEstimate(<float>) 0", Sve.ReciprocalSqrtEstimate(Data<float>(0)));
		Out("ReciprocalSqrtEstimate(<float>) 1", Sve.ReciprocalSqrtEstimate(Data<float>(3)));
	}

	private static void TestReciprocalSqrtStep()
	{
		Out("ReciprocalSqrtStep(<double>, <double>) 0", Sve.ReciprocalSqrtStep(Data<double>(0), Data<double>(1)));
		Out("ReciprocalSqrtStep(<double>, <double>) 1", Sve.ReciprocalSqrtStep(Data<double>(3), Data<double>(4)));
		Out("ReciprocalSqrtStep(<float>, <float>) 0", Sve.ReciprocalSqrtStep(Data<float>(0), Data<float>(1)));
		Out("ReciprocalSqrtStep(<float>, <float>) 1", Sve.ReciprocalSqrtStep(Data<float>(3), Data<float>(4)));
	}

	private static void TestReciprocalStep()
	{
		Out("ReciprocalStep(<double>, <double>) 0", Sve.ReciprocalStep(Data<double>(0), Data<double>(1)));
		Out("ReciprocalStep(<double>, <double>) 1", Sve.ReciprocalStep(Data<double>(3), Data<double>(4)));
		Out("ReciprocalStep(<float>, <float>) 0", Sve.ReciprocalStep(Data<float>(0), Data<float>(1)));
		Out("ReciprocalStep(<float>, <float>) 1", Sve.ReciprocalStep(Data<float>(3), Data<float>(4)));
	}

	private static void TestReverseBits()
	{
		Out("ReverseBits(<byte>) 0", Sve.ReverseBits(Data<byte>(0)));
		Out("ReverseBits(<byte>) 1", Sve.ReverseBits(Data<byte>(3)));
		Out("ReverseBits(<int>) 0", Sve.ReverseBits(Data<int>(0)));
		Out("ReverseBits(<int>) 1", Sve.ReverseBits(Data<int>(3)));
		Out("ReverseBits(<long>) 0", Sve.ReverseBits(Data<long>(0)));
		Out("ReverseBits(<long>) 1", Sve.ReverseBits(Data<long>(3)));
		Out("ReverseBits(<sbyte>) 0", Sve.ReverseBits(Data<sbyte>(0)));
		Out("ReverseBits(<sbyte>) 1", Sve.ReverseBits(Data<sbyte>(3)));
		Out("ReverseBits(<short>) 0", Sve.ReverseBits(Data<short>(0)));
		Out("ReverseBits(<short>) 1", Sve.ReverseBits(Data<short>(3)));
		Out("ReverseBits(<uint>) 0", Sve.ReverseBits(Data<uint>(0)));
		Out("ReverseBits(<uint>) 1", Sve.ReverseBits(Data<uint>(3)));
		Out("ReverseBits(<ulong>) 0", Sve.ReverseBits(Data<ulong>(0)));
		Out("ReverseBits(<ulong>) 1", Sve.ReverseBits(Data<ulong>(3)));
		Out("ReverseBits(<ushort>) 0", Sve.ReverseBits(Data<ushort>(0)));
		Out("ReverseBits(<ushort>) 1", Sve.ReverseBits(Data<ushort>(3)));
	}

	private static void TestReverseElement()
	{
		Out("ReverseElement(<byte>) 0", Sve.ReverseElement(Data<byte>(0)));
		Out("ReverseElement(<byte>) 1", Sve.ReverseElement(Data<byte>(3)));
		Out("ReverseElement(<double>) 0", Sve.ReverseElement(Data<double>(0)));
		Out("ReverseElement(<double>) 1", Sve.ReverseElement(Data<double>(3)));
		Out("ReverseElement(<float>) 0", Sve.ReverseElement(Data<float>(0)));
		Out("ReverseElement(<float>) 1", Sve.ReverseElement(Data<float>(3)));
		Out("ReverseElement(<int>) 0", Sve.ReverseElement(Data<int>(0)));
		Out("ReverseElement(<int>) 1", Sve.ReverseElement(Data<int>(3)));
		Out("ReverseElement(<long>) 0", Sve.ReverseElement(Data<long>(0)));
		Out("ReverseElement(<long>) 1", Sve.ReverseElement(Data<long>(3)));
		Out("ReverseElement(<sbyte>) 0", Sve.ReverseElement(Data<sbyte>(0)));
		Out("ReverseElement(<sbyte>) 1", Sve.ReverseElement(Data<sbyte>(3)));
		Out("ReverseElement(<short>) 0", Sve.ReverseElement(Data<short>(0)));
		Out("ReverseElement(<short>) 1", Sve.ReverseElement(Data<short>(3)));
		Out("ReverseElement(<uint>) 0", Sve.ReverseElement(Data<uint>(0)));
		Out("ReverseElement(<uint>) 1", Sve.ReverseElement(Data<uint>(3)));
		Out("ReverseElement(<ulong>) 0", Sve.ReverseElement(Data<ulong>(0)));
		Out("ReverseElement(<ulong>) 1", Sve.ReverseElement(Data<ulong>(3)));
		Out("ReverseElement(<ushort>) 0", Sve.ReverseElement(Data<ushort>(0)));
		Out("ReverseElement(<ushort>) 1", Sve.ReverseElement(Data<ushort>(3)));
	}

	private static void TestReverseElement16()
	{
		Out("ReverseElement16(<int>) 0", Sve.ReverseElement16(Data<int>(0)));
		Out("ReverseElement16(<int>) 1", Sve.ReverseElement16(Data<int>(3)));
		Out("ReverseElement16(<long>) 0", Sve.ReverseElement16(Data<long>(0)));
		Out("ReverseElement16(<long>) 1", Sve.ReverseElement16(Data<long>(3)));
		Out("ReverseElement16(<uint>) 0", Sve.ReverseElement16(Data<uint>(0)));
		Out("ReverseElement16(<uint>) 1", Sve.ReverseElement16(Data<uint>(3)));
		Out("ReverseElement16(<ulong>) 0", Sve.ReverseElement16(Data<ulong>(0)));
		Out("ReverseElement16(<ulong>) 1", Sve.ReverseElement16(Data<ulong>(3)));
	}

	private static void TestReverseElement32()
	{
		Out("ReverseElement32(<long>) 0", Sve.ReverseElement32(Data<long>(0)));
		Out("ReverseElement32(<long>) 1", Sve.ReverseElement32(Data<long>(3)));
		Out("ReverseElement32(<ulong>) 0", Sve.ReverseElement32(Data<ulong>(0)));
		Out("ReverseElement32(<ulong>) 1", Sve.ReverseElement32(Data<ulong>(3)));
	}

	private static void TestReverseElement8()
	{
		Out("ReverseElement8(<int>) 0", Sve.ReverseElement8(Data<int>(0)));
		Out("ReverseElement8(<int>) 1", Sve.ReverseElement8(Data<int>(3)));
		Out("ReverseElement8(<long>) 0", Sve.ReverseElement8(Data<long>(0)));
		Out("ReverseElement8(<long>) 1", Sve.ReverseElement8(Data<long>(3)));
		Out("ReverseElement8(<short>) 0", Sve.ReverseElement8(Data<short>(0)));
		Out("ReverseElement8(<short>) 1", Sve.ReverseElement8(Data<short>(3)));
		Out("ReverseElement8(<uint>) 0", Sve.ReverseElement8(Data<uint>(0)));
		Out("ReverseElement8(<uint>) 1", Sve.ReverseElement8(Data<uint>(3)));
		Out("ReverseElement8(<ulong>) 0", Sve.ReverseElement8(Data<ulong>(0)));
		Out("ReverseElement8(<ulong>) 1", Sve.ReverseElement8(Data<ulong>(3)));
		Out("ReverseElement8(<ushort>) 0", Sve.ReverseElement8(Data<ushort>(0)));
		Out("ReverseElement8(<ushort>) 1", Sve.ReverseElement8(Data<ushort>(3)));
	}

	private static void TestRoundAwayFromZero()
	{
		Out("RoundAwayFromZero(<double>) 0", Sve.RoundAwayFromZero(Data<double>(0)));
		Out("RoundAwayFromZero(<double>) 1", Sve.RoundAwayFromZero(Data<double>(3)));
		Out("RoundAwayFromZero(<float>) 0", Sve.RoundAwayFromZero(Data<float>(0)));
		Out("RoundAwayFromZero(<float>) 1", Sve.RoundAwayFromZero(Data<float>(3)));
	}

	private static void TestRoundToNearest()
	{
		Out("RoundToNearest(<double>) 0", Sve.RoundToNearest(Data<double>(0)));
		Out("RoundToNearest(<double>) 1", Sve.RoundToNearest(Data<double>(3)));
		Out("RoundToNearest(<float>) 0", Sve.RoundToNearest(Data<float>(0)));
		Out("RoundToNearest(<float>) 1", Sve.RoundToNearest(Data<float>(3)));
	}

	private static void TestRoundToNegativeInfinity()
	{
		Out("RoundToNegativeInfinity(<double>) 0", Sve.RoundToNegativeInfinity(Data<double>(0)));
		Out("RoundToNegativeInfinity(<double>) 1", Sve.RoundToNegativeInfinity(Data<double>(3)));
		Out("RoundToNegativeInfinity(<float>) 0", Sve.RoundToNegativeInfinity(Data<float>(0)));
		Out("RoundToNegativeInfinity(<float>) 1", Sve.RoundToNegativeInfinity(Data<float>(3)));
	}

	private static void TestRoundToPositiveInfinity()
	{
		Out("RoundToPositiveInfinity(<double>) 0", Sve.RoundToPositiveInfinity(Data<double>(0)));
		Out("RoundToPositiveInfinity(<double>) 1", Sve.RoundToPositiveInfinity(Data<double>(3)));
		Out("RoundToPositiveInfinity(<float>) 0", Sve.RoundToPositiveInfinity(Data<float>(0)));
		Out("RoundToPositiveInfinity(<float>) 1", Sve.RoundToPositiveInfinity(Data<float>(3)));
	}

	private static void TestRoundToZero()
	{
		Out("RoundToZero(<double>) 0", Sve.RoundToZero(Data<double>(0)));
		Out("RoundToZero(<double>) 1", Sve.RoundToZero(Data<double>(3)));
		Out("RoundToZero(<float>) 0", Sve.RoundToZero(Data<float>(0)));
		Out("RoundToZero(<float>) 1", Sve.RoundToZero(Data<float>(3)));
	}

	private static void TestSaturatingDecrementBy16BitElementCount()
	{
		Out("SaturatingDecrementBy16BitElementCount(<short>, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy16BitElementCount(Data<short>(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(<short>, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy16BitElementCount(Data<short>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(<ushort>, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy16BitElementCount(Data<ushort>(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(<ushort>, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy16BitElementCount(Data<ushort>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy16BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy16BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy16BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy16BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy16BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy16BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy16BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy16BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy16BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy16BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy16BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy16BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy16BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy16BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy16BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy16BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy16BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy16BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingDecrementBy32BitElementCount()
	{
		Out("SaturatingDecrementBy32BitElementCount(<int>, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy32BitElementCount(Data<int>(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(<int>, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy32BitElementCount(Data<int>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(<uint>, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy32BitElementCount(Data<uint>(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(<uint>, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy32BitElementCount(Data<uint>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy32BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy32BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy32BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy32BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy32BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy32BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy32BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy32BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy32BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy32BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy32BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy32BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy32BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy32BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy32BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy32BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy32BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy32BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingDecrementBy64BitElementCount()
	{
		Out("SaturatingDecrementBy64BitElementCount(<long>, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy64BitElementCount(Data<long>(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(<long>, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy64BitElementCount(Data<long>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(<ulong>, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy64BitElementCount(Data<ulong>(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(<ulong>, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy64BitElementCount(Data<ulong>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy64BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy64BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy64BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy64BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy64BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy64BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy64BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy64BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy64BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy64BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy64BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy64BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy64BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy64BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy64BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy64BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy64BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy64BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingDecrementBy8BitElementCount()
	{
		Out("SaturatingDecrementBy8BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy8BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy8BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy8BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy8BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy8BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy8BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy8BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy8BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy8BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy8BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy8BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy8BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingDecrementBy8BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingDecrementBy8BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingDecrementBy8BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingDecrementBy8BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingDecrementBy8BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingDecrementBy8BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingDecrementByActiveElementCount()
	{
		Out("SaturatingDecrementByActiveElementCount(<int>, <int>) 0", Sve.SaturatingDecrementByActiveElementCount(Data<int>(0), Mask<int>(1)));
		Out("SaturatingDecrementByActiveElementCount(<int>, <int>) 1", Sve.SaturatingDecrementByActiveElementCount(Data<int>(3), Mask<int>(2)));
		Out("SaturatingDecrementByActiveElementCount(<long>, <long>) 0", Sve.SaturatingDecrementByActiveElementCount(Data<long>(0), Mask<long>(1)));
		Out("SaturatingDecrementByActiveElementCount(<long>, <long>) 1", Sve.SaturatingDecrementByActiveElementCount(Data<long>(3), Mask<long>(2)));
		Out("SaturatingDecrementByActiveElementCount(<short>, <short>) 0", Sve.SaturatingDecrementByActiveElementCount(Data<short>(0), Mask<short>(1)));
		Out("SaturatingDecrementByActiveElementCount(<short>, <short>) 1", Sve.SaturatingDecrementByActiveElementCount(Data<short>(3), Mask<short>(2)));
		Out("SaturatingDecrementByActiveElementCount(<uint>, <uint>) 0", Sve.SaturatingDecrementByActiveElementCount(Data<uint>(0), Mask<uint>(1)));
		Out("SaturatingDecrementByActiveElementCount(<uint>, <uint>) 1", Sve.SaturatingDecrementByActiveElementCount(Data<uint>(3), Mask<uint>(2)));
		Out("SaturatingDecrementByActiveElementCount(<ulong>, <ulong>) 0", Sve.SaturatingDecrementByActiveElementCount(Data<ulong>(0), Mask<ulong>(1)));
		Out("SaturatingDecrementByActiveElementCount(<ulong>, <ulong>) 1", Sve.SaturatingDecrementByActiveElementCount(Data<ulong>(3), Mask<ulong>(2)));
		Out("SaturatingDecrementByActiveElementCount(<ushort>, <ushort>) 0", Sve.SaturatingDecrementByActiveElementCount(Data<ushort>(0), Mask<ushort>(1)));
		Out("SaturatingDecrementByActiveElementCount(<ushort>, <ushort>) 1", Sve.SaturatingDecrementByActiveElementCount(Data<ushort>(3), Mask<ushort>(2)));
		Out("SaturatingDecrementByActiveElementCount(int, <byte>) 0", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(0), Mask<byte>(1)));
		Out("SaturatingDecrementByActiveElementCount(int, <byte>) 1", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(3), Mask<byte>(2)));
		Out("SaturatingDecrementByActiveElementCount(int, <byte>) 2", Sve.SaturatingDecrementByActiveElementCount(int.MaxValue - 1, Mask<byte>(3)));
		Out("SaturatingDecrementByActiveElementCount(int, <byte>) 3", Sve.SaturatingDecrementByActiveElementCount(int.MinValue + 1, Mask<byte>(4)));
		Out("SaturatingDecrementByActiveElementCount(int, <uint>) 0", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(0), Mask<uint>(1)));
		Out("SaturatingDecrementByActiveElementCount(int, <uint>) 1", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(3), Mask<uint>(2)));
		Out("SaturatingDecrementByActiveElementCount(int, <uint>) 2", Sve.SaturatingDecrementByActiveElementCount(int.MaxValue - 1, Mask<uint>(3)));
		Out("SaturatingDecrementByActiveElementCount(int, <uint>) 3", Sve.SaturatingDecrementByActiveElementCount(int.MinValue + 1, Mask<uint>(4)));
		Out("SaturatingDecrementByActiveElementCount(int, <ulong>) 0", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(0), Mask<ulong>(1)));
		Out("SaturatingDecrementByActiveElementCount(int, <ulong>) 1", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(3), Mask<ulong>(2)));
		Out("SaturatingDecrementByActiveElementCount(int, <ulong>) 2", Sve.SaturatingDecrementByActiveElementCount(int.MaxValue - 1, Mask<ulong>(3)));
		Out("SaturatingDecrementByActiveElementCount(int, <ulong>) 3", Sve.SaturatingDecrementByActiveElementCount(int.MinValue + 1, Mask<ulong>(4)));
		Out("SaturatingDecrementByActiveElementCount(int, <ushort>) 0", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(0), Mask<ushort>(1)));
		Out("SaturatingDecrementByActiveElementCount(int, <ushort>) 1", Sve.SaturatingDecrementByActiveElementCount((int)Scalar(3), Mask<ushort>(2)));
		Out("SaturatingDecrementByActiveElementCount(int, <ushort>) 2", Sve.SaturatingDecrementByActiveElementCount(int.MaxValue - 1, Mask<ushort>(3)));
		Out("SaturatingDecrementByActiveElementCount(int, <ushort>) 3", Sve.SaturatingDecrementByActiveElementCount(int.MinValue + 1, Mask<ushort>(4)));
		Out("SaturatingDecrementByActiveElementCount(long, <byte>) 0", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(0), Mask<byte>(1)));
		Out("SaturatingDecrementByActiveElementCount(long, <byte>) 1", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(3), Mask<byte>(2)));
		Out("SaturatingDecrementByActiveElementCount(long, <byte>) 2", Sve.SaturatingDecrementByActiveElementCount(long.MaxValue - 1, Mask<byte>(3)));
		Out("SaturatingDecrementByActiveElementCount(long, <byte>) 3", Sve.SaturatingDecrementByActiveElementCount(long.MinValue + 1, Mask<byte>(4)));
		Out("SaturatingDecrementByActiveElementCount(long, <uint>) 0", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(0), Mask<uint>(1)));
		Out("SaturatingDecrementByActiveElementCount(long, <uint>) 1", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(3), Mask<uint>(2)));
		Out("SaturatingDecrementByActiveElementCount(long, <uint>) 2", Sve.SaturatingDecrementByActiveElementCount(long.MaxValue - 1, Mask<uint>(3)));
		Out("SaturatingDecrementByActiveElementCount(long, <uint>) 3", Sve.SaturatingDecrementByActiveElementCount(long.MinValue + 1, Mask<uint>(4)));
		Out("SaturatingDecrementByActiveElementCount(long, <ulong>) 0", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(0), Mask<ulong>(1)));
		Out("SaturatingDecrementByActiveElementCount(long, <ulong>) 1", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(3), Mask<ulong>(2)));
		Out("SaturatingDecrementByActiveElementCount(long, <ulong>) 2", Sve.SaturatingDecrementByActiveElementCount(long.MaxValue - 1, Mask<ulong>(3)));
		Out("SaturatingDecrementByActiveElementCount(long, <ulong>) 3", Sve.SaturatingDecrementByActiveElementCount(long.MinValue + 1, Mask<ulong>(4)));
		Out("SaturatingDecrementByActiveElementCount(long, <ushort>) 0", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(0), Mask<ushort>(1)));
		Out("SaturatingDecrementByActiveElementCount(long, <ushort>) 1", Sve.SaturatingDecrementByActiveElementCount((long)Scalar(3), Mask<ushort>(2)));
		Out("SaturatingDecrementByActiveElementCount(long, <ushort>) 2", Sve.SaturatingDecrementByActiveElementCount(long.MaxValue - 1, Mask<ushort>(3)));
		Out("SaturatingDecrementByActiveElementCount(long, <ushort>) 3", Sve.SaturatingDecrementByActiveElementCount(long.MinValue + 1, Mask<ushort>(4)));
		Counted("SaturatingDecrementByActiveElementCount(uint, <byte>) 0", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(0), Mask<byte>(1)), (uint)Scalar(0), Active(Mask<byte>(1)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <byte>) 1", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(3), Mask<byte>(2)), (uint)Scalar(3), Active(Mask<byte>(2)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <byte>) 2", Sve.SaturatingDecrementByActiveElementCount(uint.MaxValue - 1, Mask<byte>(3)), uint.MaxValue - 1, Active(Mask<byte>(3)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <byte>) 3", Sve.SaturatingDecrementByActiveElementCount(uint.MinValue + 1, Mask<byte>(4)), uint.MinValue + 1, Active(Mask<byte>(4)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <uint>) 0", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(0), Mask<uint>(1)), (uint)Scalar(0), Active(Mask<uint>(1)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <uint>) 1", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(3), Mask<uint>(2)), (uint)Scalar(3), Active(Mask<uint>(2)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <uint>) 2", Sve.SaturatingDecrementByActiveElementCount(uint.MaxValue - 1, Mask<uint>(3)), uint.MaxValue - 1, Active(Mask<uint>(3)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <uint>) 3", Sve.SaturatingDecrementByActiveElementCount(uint.MinValue + 1, Mask<uint>(4)), uint.MinValue + 1, Active(Mask<uint>(4)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ulong>) 0", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(0), Mask<ulong>(1)), (uint)Scalar(0), Active(Mask<ulong>(1)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ulong>) 1", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(3), Mask<ulong>(2)), (uint)Scalar(3), Active(Mask<ulong>(2)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ulong>) 2", Sve.SaturatingDecrementByActiveElementCount(uint.MaxValue - 1, Mask<ulong>(3)), uint.MaxValue - 1, Active(Mask<ulong>(3)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ulong>) 3", Sve.SaturatingDecrementByActiveElementCount(uint.MinValue + 1, Mask<ulong>(4)), uint.MinValue + 1, Active(Mask<ulong>(4)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ushort>) 0", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(0), Mask<ushort>(1)), (uint)Scalar(0), Active(Mask<ushort>(1)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ushort>) 1", Sve.SaturatingDecrementByActiveElementCount((uint)Scalar(3), Mask<ushort>(2)), (uint)Scalar(3), Active(Mask<ushort>(2)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ushort>) 2", Sve.SaturatingDecrementByActiveElementCount(uint.MaxValue - 1, Mask<ushort>(3)), uint.MaxValue - 1, Active(Mask<ushort>(3)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(uint, <ushort>) 3", Sve.SaturatingDecrementByActiveElementCount(uint.MinValue + 1, Mask<ushort>(4)), uint.MinValue + 1, Active(Mask<ushort>(4)), false, 32);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <byte>) 0", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(0), Mask<byte>(1)), (ulong)Scalar(0), Active(Mask<byte>(1)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <byte>) 1", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(3), Mask<byte>(2)), (ulong)Scalar(3), Active(Mask<byte>(2)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <byte>) 2", Sve.SaturatingDecrementByActiveElementCount(ulong.MaxValue - 1, Mask<byte>(3)), ulong.MaxValue - 1, Active(Mask<byte>(3)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <byte>) 3", Sve.SaturatingDecrementByActiveElementCount(ulong.MinValue + 1, Mask<byte>(4)), ulong.MinValue + 1, Active(Mask<byte>(4)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <uint>) 0", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(0), Mask<uint>(1)), (ulong)Scalar(0), Active(Mask<uint>(1)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <uint>) 1", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(3), Mask<uint>(2)), (ulong)Scalar(3), Active(Mask<uint>(2)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <uint>) 2", Sve.SaturatingDecrementByActiveElementCount(ulong.MaxValue - 1, Mask<uint>(3)), ulong.MaxValue - 1, Active(Mask<uint>(3)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <uint>) 3", Sve.SaturatingDecrementByActiveElementCount(ulong.MinValue + 1, Mask<uint>(4)), ulong.MinValue + 1, Active(Mask<uint>(4)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ulong>) 0", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(0), Mask<ulong>(1)), (ulong)Scalar(0), Active(Mask<ulong>(1)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ulong>) 1", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(3), Mask<ulong>(2)), (ulong)Scalar(3), Active(Mask<ulong>(2)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ulong>) 2", Sve.SaturatingDecrementByActiveElementCount(ulong.MaxValue - 1, Mask<ulong>(3)), ulong.MaxValue - 1, Active(Mask<ulong>(3)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ulong>) 3", Sve.SaturatingDecrementByActiveElementCount(ulong.MinValue + 1, Mask<ulong>(4)), ulong.MinValue + 1, Active(Mask<ulong>(4)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ushort>) 0", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(0), Mask<ushort>(1)), (ulong)Scalar(0), Active(Mask<ushort>(1)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ushort>) 1", Sve.SaturatingDecrementByActiveElementCount((ulong)Scalar(3), Mask<ushort>(2)), (ulong)Scalar(3), Active(Mask<ushort>(2)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ushort>) 2", Sve.SaturatingDecrementByActiveElementCount(ulong.MaxValue - 1, Mask<ushort>(3)), ulong.MaxValue - 1, Active(Mask<ushort>(3)), false, 64);
		Counted("SaturatingDecrementByActiveElementCount(ulong, <ushort>) 3", Sve.SaturatingDecrementByActiveElementCount(ulong.MinValue + 1, Mask<ushort>(4)), ulong.MinValue + 1, Active(Mask<ushort>(4)), false, 64);
	}

	private static void TestSaturatingIncrementBy16BitElementCount()
	{
		Out("SaturatingIncrementBy16BitElementCount(<short>, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy16BitElementCount(Data<short>(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(<short>, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy16BitElementCount(Data<short>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(<ushort>, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy16BitElementCount(Data<ushort>(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(<ushort>, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy16BitElementCount(Data<ushort>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy16BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy16BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy16BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy16BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy16BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy16BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy16BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy16BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy16BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy16BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy16BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy16BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy16BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy16BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy16BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy16BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy16BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy16BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingIncrementBy32BitElementCount()
	{
		Out("SaturatingIncrementBy32BitElementCount(<int>, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy32BitElementCount(Data<int>(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(<int>, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy32BitElementCount(Data<int>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(<uint>, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy32BitElementCount(Data<uint>(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(<uint>, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy32BitElementCount(Data<uint>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy32BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy32BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy32BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy32BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy32BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy32BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy32BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy32BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy32BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy32BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy32BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy32BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy32BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy32BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy32BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy32BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy32BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy32BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingIncrementBy64BitElementCount()
	{
		Out("SaturatingIncrementBy64BitElementCount(<long>, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy64BitElementCount(Data<long>(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(<long>, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy64BitElementCount(Data<long>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(<ulong>, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy64BitElementCount(Data<ulong>(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(<ulong>, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy64BitElementCount(Data<ulong>(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy64BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy64BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy64BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy64BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy64BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy64BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy64BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy64BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy64BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy64BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy64BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy64BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy64BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy64BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy64BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy64BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy64BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy64BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingIncrementBy8BitElementCount()
	{
		Out("SaturatingIncrementBy8BitElementCount(int, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy8BitElementCount((int)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(int, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy8BitElementCount((int)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(int, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy8BitElementCount(int.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(int, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy8BitElementCount(int.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(long, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy8BitElementCount((long)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(long, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy8BitElementCount((long)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(long, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy8BitElementCount(long.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(long, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy8BitElementCount(long.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(uint, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy8BitElementCount((uint)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(uint, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy8BitElementCount((uint)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(uint, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy8BitElementCount(uint.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(uint, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy8BitElementCount(uint.MinValue + 1, 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(ulong, byte, SveMaskPattern) 0", Sve.SaturatingIncrementBy8BitElementCount((ulong)Scalar(0), 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(ulong, byte, SveMaskPattern) 1", Sve.SaturatingIncrementBy8BitElementCount((ulong)Scalar(3), 16, SveMaskPattern.VectorCount2));
		Out("SaturatingIncrementBy8BitElementCount(ulong, byte, SveMaskPattern) 2", Sve.SaturatingIncrementBy8BitElementCount(ulong.MaxValue - 1, 1, SveMaskPattern.All));
		Out("SaturatingIncrementBy8BitElementCount(ulong, byte, SveMaskPattern) 3", Sve.SaturatingIncrementBy8BitElementCount(ulong.MinValue + 1, 16, SveMaskPattern.VectorCount2));
	}

	private static void TestSaturatingIncrementByActiveElementCount()
	{
		Out("SaturatingIncrementByActiveElementCount(<int>, <int>) 0", Sve.SaturatingIncrementByActiveElementCount(Data<int>(0), Mask<int>(1)));
		Out("SaturatingIncrementByActiveElementCount(<int>, <int>) 1", Sve.SaturatingIncrementByActiveElementCount(Data<int>(3), Mask<int>(2)));
		Out("SaturatingIncrementByActiveElementCount(<long>, <long>) 0", Sve.SaturatingIncrementByActiveElementCount(Data<long>(0), Mask<long>(1)));
		Out("SaturatingIncrementByActiveElementCount(<long>, <long>) 1", Sve.SaturatingIncrementByActiveElementCount(Data<long>(3), Mask<long>(2)));
		Out("SaturatingIncrementByActiveElementCount(<short>, <short>) 0", Sve.SaturatingIncrementByActiveElementCount(Data<short>(0), Mask<short>(1)));
		Out("SaturatingIncrementByActiveElementCount(<short>, <short>) 1", Sve.SaturatingIncrementByActiveElementCount(Data<short>(3), Mask<short>(2)));
		Out("SaturatingIncrementByActiveElementCount(<uint>, <uint>) 0", Sve.SaturatingIncrementByActiveElementCount(Data<uint>(0), Mask<uint>(1)));
		Out("SaturatingIncrementByActiveElementCount(<uint>, <uint>) 1", Sve.SaturatingIncrementByActiveElementCount(Data<uint>(3), Mask<uint>(2)));
		Out("SaturatingIncrementByActiveElementCount(<ulong>, <ulong>) 0", Sve.SaturatingIncrementByActiveElementCount(Data<ulong>(0), Mask<ulong>(1)));
		Out("SaturatingIncrementByActiveElementCount(<ulong>, <ulong>) 1", Sve.SaturatingIncrementByActiveElementCount(Data<ulong>(3), Mask<ulong>(2)));
		Out("SaturatingIncrementByActiveElementCount(<ushort>, <ushort>) 0", Sve.SaturatingIncrementByActiveElementCount(Data<ushort>(0), Mask<ushort>(1)));
		Out("SaturatingIncrementByActiveElementCount(<ushort>, <ushort>) 1", Sve.SaturatingIncrementByActiveElementCount(Data<ushort>(3), Mask<ushort>(2)));
		Out("SaturatingIncrementByActiveElementCount(int, <byte>) 0", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(0), Mask<byte>(1)));
		Out("SaturatingIncrementByActiveElementCount(int, <byte>) 1", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(3), Mask<byte>(2)));
		Out("SaturatingIncrementByActiveElementCount(int, <byte>) 2", Sve.SaturatingIncrementByActiveElementCount(int.MaxValue - 1, Mask<byte>(3)));
		Out("SaturatingIncrementByActiveElementCount(int, <byte>) 3", Sve.SaturatingIncrementByActiveElementCount(int.MinValue + 1, Mask<byte>(4)));
		Out("SaturatingIncrementByActiveElementCount(int, <uint>) 0", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(0), Mask<uint>(1)));
		Out("SaturatingIncrementByActiveElementCount(int, <uint>) 1", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(3), Mask<uint>(2)));
		Out("SaturatingIncrementByActiveElementCount(int, <uint>) 2", Sve.SaturatingIncrementByActiveElementCount(int.MaxValue - 1, Mask<uint>(3)));
		Out("SaturatingIncrementByActiveElementCount(int, <uint>) 3", Sve.SaturatingIncrementByActiveElementCount(int.MinValue + 1, Mask<uint>(4)));
		Out("SaturatingIncrementByActiveElementCount(int, <ulong>) 0", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(0), Mask<ulong>(1)));
		Out("SaturatingIncrementByActiveElementCount(int, <ulong>) 1", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(3), Mask<ulong>(2)));
		Out("SaturatingIncrementByActiveElementCount(int, <ulong>) 2", Sve.SaturatingIncrementByActiveElementCount(int.MaxValue - 1, Mask<ulong>(3)));
		Out("SaturatingIncrementByActiveElementCount(int, <ulong>) 3", Sve.SaturatingIncrementByActiveElementCount(int.MinValue + 1, Mask<ulong>(4)));
		Out("SaturatingIncrementByActiveElementCount(int, <ushort>) 0", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(0), Mask<ushort>(1)));
		Out("SaturatingIncrementByActiveElementCount(int, <ushort>) 1", Sve.SaturatingIncrementByActiveElementCount((int)Scalar(3), Mask<ushort>(2)));
		Out("SaturatingIncrementByActiveElementCount(int, <ushort>) 2", Sve.SaturatingIncrementByActiveElementCount(int.MaxValue - 1, Mask<ushort>(3)));
		Out("SaturatingIncrementByActiveElementCount(int, <ushort>) 3", Sve.SaturatingIncrementByActiveElementCount(int.MinValue + 1, Mask<ushort>(4)));
		Out("SaturatingIncrementByActiveElementCount(long, <byte>) 0", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(0), Mask<byte>(1)));
		Out("SaturatingIncrementByActiveElementCount(long, <byte>) 1", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(3), Mask<byte>(2)));
		Out("SaturatingIncrementByActiveElementCount(long, <byte>) 2", Sve.SaturatingIncrementByActiveElementCount(long.MaxValue - 1, Mask<byte>(3)));
		Out("SaturatingIncrementByActiveElementCount(long, <byte>) 3", Sve.SaturatingIncrementByActiveElementCount(long.MinValue + 1, Mask<byte>(4)));
		Out("SaturatingIncrementByActiveElementCount(long, <uint>) 0", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(0), Mask<uint>(1)));
		Out("SaturatingIncrementByActiveElementCount(long, <uint>) 1", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(3), Mask<uint>(2)));
		Out("SaturatingIncrementByActiveElementCount(long, <uint>) 2", Sve.SaturatingIncrementByActiveElementCount(long.MaxValue - 1, Mask<uint>(3)));
		Out("SaturatingIncrementByActiveElementCount(long, <uint>) 3", Sve.SaturatingIncrementByActiveElementCount(long.MinValue + 1, Mask<uint>(4)));
		Out("SaturatingIncrementByActiveElementCount(long, <ulong>) 0", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(0), Mask<ulong>(1)));
		Out("SaturatingIncrementByActiveElementCount(long, <ulong>) 1", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(3), Mask<ulong>(2)));
		Out("SaturatingIncrementByActiveElementCount(long, <ulong>) 2", Sve.SaturatingIncrementByActiveElementCount(long.MaxValue - 1, Mask<ulong>(3)));
		Out("SaturatingIncrementByActiveElementCount(long, <ulong>) 3", Sve.SaturatingIncrementByActiveElementCount(long.MinValue + 1, Mask<ulong>(4)));
		Out("SaturatingIncrementByActiveElementCount(long, <ushort>) 0", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(0), Mask<ushort>(1)));
		Out("SaturatingIncrementByActiveElementCount(long, <ushort>) 1", Sve.SaturatingIncrementByActiveElementCount((long)Scalar(3), Mask<ushort>(2)));
		Out("SaturatingIncrementByActiveElementCount(long, <ushort>) 2", Sve.SaturatingIncrementByActiveElementCount(long.MaxValue - 1, Mask<ushort>(3)));
		Out("SaturatingIncrementByActiveElementCount(long, <ushort>) 3", Sve.SaturatingIncrementByActiveElementCount(long.MinValue + 1, Mask<ushort>(4)));
		Counted("SaturatingIncrementByActiveElementCount(uint, <byte>) 0", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(0), Mask<byte>(1)), (uint)Scalar(0), Active(Mask<byte>(1)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <byte>) 1", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(3), Mask<byte>(2)), (uint)Scalar(3), Active(Mask<byte>(2)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <byte>) 2", Sve.SaturatingIncrementByActiveElementCount(uint.MaxValue - 1, Mask<byte>(3)), uint.MaxValue - 1, Active(Mask<byte>(3)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <byte>) 3", Sve.SaturatingIncrementByActiveElementCount(uint.MinValue + 1, Mask<byte>(4)), uint.MinValue + 1, Active(Mask<byte>(4)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <uint>) 0", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(0), Mask<uint>(1)), (uint)Scalar(0), Active(Mask<uint>(1)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <uint>) 1", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(3), Mask<uint>(2)), (uint)Scalar(3), Active(Mask<uint>(2)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <uint>) 2", Sve.SaturatingIncrementByActiveElementCount(uint.MaxValue - 1, Mask<uint>(3)), uint.MaxValue - 1, Active(Mask<uint>(3)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <uint>) 3", Sve.SaturatingIncrementByActiveElementCount(uint.MinValue + 1, Mask<uint>(4)), uint.MinValue + 1, Active(Mask<uint>(4)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ulong>) 0", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(0), Mask<ulong>(1)), (uint)Scalar(0), Active(Mask<ulong>(1)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ulong>) 1", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(3), Mask<ulong>(2)), (uint)Scalar(3), Active(Mask<ulong>(2)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ulong>) 2", Sve.SaturatingIncrementByActiveElementCount(uint.MaxValue - 1, Mask<ulong>(3)), uint.MaxValue - 1, Active(Mask<ulong>(3)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ulong>) 3", Sve.SaturatingIncrementByActiveElementCount(uint.MinValue + 1, Mask<ulong>(4)), uint.MinValue + 1, Active(Mask<ulong>(4)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ushort>) 0", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(0), Mask<ushort>(1)), (uint)Scalar(0), Active(Mask<ushort>(1)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ushort>) 1", Sve.SaturatingIncrementByActiveElementCount((uint)Scalar(3), Mask<ushort>(2)), (uint)Scalar(3), Active(Mask<ushort>(2)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ushort>) 2", Sve.SaturatingIncrementByActiveElementCount(uint.MaxValue - 1, Mask<ushort>(3)), uint.MaxValue - 1, Active(Mask<ushort>(3)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(uint, <ushort>) 3", Sve.SaturatingIncrementByActiveElementCount(uint.MinValue + 1, Mask<ushort>(4)), uint.MinValue + 1, Active(Mask<ushort>(4)), true, 32);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <byte>) 0", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(0), Mask<byte>(1)), (ulong)Scalar(0), Active(Mask<byte>(1)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <byte>) 1", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(3), Mask<byte>(2)), (ulong)Scalar(3), Active(Mask<byte>(2)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <byte>) 2", Sve.SaturatingIncrementByActiveElementCount(ulong.MaxValue - 1, Mask<byte>(3)), ulong.MaxValue - 1, Active(Mask<byte>(3)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <byte>) 3", Sve.SaturatingIncrementByActiveElementCount(ulong.MinValue + 1, Mask<byte>(4)), ulong.MinValue + 1, Active(Mask<byte>(4)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <uint>) 0", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(0), Mask<uint>(1)), (ulong)Scalar(0), Active(Mask<uint>(1)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <uint>) 1", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(3), Mask<uint>(2)), (ulong)Scalar(3), Active(Mask<uint>(2)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <uint>) 2", Sve.SaturatingIncrementByActiveElementCount(ulong.MaxValue - 1, Mask<uint>(3)), ulong.MaxValue - 1, Active(Mask<uint>(3)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <uint>) 3", Sve.SaturatingIncrementByActiveElementCount(ulong.MinValue + 1, Mask<uint>(4)), ulong.MinValue + 1, Active(Mask<uint>(4)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ulong>) 0", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(0), Mask<ulong>(1)), (ulong)Scalar(0), Active(Mask<ulong>(1)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ulong>) 1", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(3), Mask<ulong>(2)), (ulong)Scalar(3), Active(Mask<ulong>(2)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ulong>) 2", Sve.SaturatingIncrementByActiveElementCount(ulong.MaxValue - 1, Mask<ulong>(3)), ulong.MaxValue - 1, Active(Mask<ulong>(3)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ulong>) 3", Sve.SaturatingIncrementByActiveElementCount(ulong.MinValue + 1, Mask<ulong>(4)), ulong.MinValue + 1, Active(Mask<ulong>(4)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ushort>) 0", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(0), Mask<ushort>(1)), (ulong)Scalar(0), Active(Mask<ushort>(1)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ushort>) 1", Sve.SaturatingIncrementByActiveElementCount((ulong)Scalar(3), Mask<ushort>(2)), (ulong)Scalar(3), Active(Mask<ushort>(2)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ushort>) 2", Sve.SaturatingIncrementByActiveElementCount(ulong.MaxValue - 1, Mask<ushort>(3)), ulong.MaxValue - 1, Active(Mask<ushort>(3)), true, 64);
		Counted("SaturatingIncrementByActiveElementCount(ulong, <ushort>) 3", Sve.SaturatingIncrementByActiveElementCount(ulong.MinValue + 1, Mask<ushort>(4)), ulong.MinValue + 1, Active(Mask<ushort>(4)), true, 64);
	}

	private static void TestScale()
	{
		Out("Scale(<double>, <long>) 0", Sve.Scale(Data<double>(0), Data<long>(1)));
		Out("Scale(<double>, <long>) 1", Sve.Scale(Data<double>(3), Data<long>(4)));
		Out("Scale(<float>, <int>) 0", Sve.Scale(Data<float>(0), Data<int>(1)));
		Out("Scale(<float>, <int>) 1", Sve.Scale(Data<float>(3), Data<int>(4)));
	}

	private static void TestScatter()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter(Mask<double>(0), Addresses(buffer, 0), Data<double>(2));
		Memory("Scatter(<double>, <ulong>, <double>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<double>(1), Addresses(buffer, 1), Data<double>(5));
		Memory("Scatter(<double>, <ulong>, <double>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<double>(0), (double*)buffer, Indices<long>(0), Data<double>(3));
		Memory("Scatter(<double>, double*, <long>, <double>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<double>(1), (double*)buffer, Indices<long>(1), Data<double>(6));
		Memory("Scatter(<double>, double*, <long>, <double>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<double>(0), (double*)buffer, Indices<ulong>(0), Data<double>(3));
		Memory("Scatter(<double>, double*, <ulong>, <double>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<double>(1), (double*)buffer, Indices<ulong>(1), Data<double>(6));
		Memory("Scatter(<double>, double*, <ulong>, <double>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<float>(0), (float*)buffer, Indices<int>(0), Data<float>(3));
		Memory("Scatter(<float>, float*, <int>, <float>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<float>(1), (float*)buffer, Indices<int>(1), Data<float>(6));
		Memory("Scatter(<float>, float*, <int>, <float>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<float>(0), (float*)buffer, Indices<uint>(0), Data<float>(3));
		Memory("Scatter(<float>, float*, <uint>, <float>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<float>(1), (float*)buffer, Indices<uint>(1), Data<float>(6));
		Memory("Scatter(<float>, float*, <uint>, <float>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<int>(0), (int*)buffer, Indices<int>(0), Data<int>(3));
		Memory("Scatter(<int>, int*, <int>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<int>(1), (int*)buffer, Indices<int>(1), Data<int>(6));
		Memory("Scatter(<int>, int*, <int>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<int>(0), (int*)buffer, Indices<uint>(0), Data<int>(3));
		Memory("Scatter(<int>, int*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<int>(1), (int*)buffer, Indices<uint>(1), Data<int>(6));
		Memory("Scatter(<int>, int*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<long>(0), (long*)buffer, Indices<long>(0), Data<long>(3));
		Memory("Scatter(<long>, long*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<long>(1), (long*)buffer, Indices<long>(1), Data<long>(6));
		Memory("Scatter(<long>, long*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<long>(0), (long*)buffer, Indices<ulong>(0), Data<long>(3));
		Memory("Scatter(<long>, long*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<long>(1), (long*)buffer, Indices<ulong>(1), Data<long>(6));
		Memory("Scatter(<long>, long*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<uint>(0), (uint*)buffer, Indices<int>(0), Data<uint>(3));
		Memory("Scatter(<uint>, uint*, <int>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<uint>(1), (uint*)buffer, Indices<int>(1), Data<uint>(6));
		Memory("Scatter(<uint>, uint*, <int>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<uint>(0), (uint*)buffer, Indices<uint>(0), Data<uint>(3));
		Memory("Scatter(<uint>, uint*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<uint>(1), (uint*)buffer, Indices<uint>(1), Data<uint>(6));
		Memory("Scatter(<uint>, uint*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter(<ulong>, <ulong>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<ulong>(0), (ulong*)buffer, Indices<long>(0), Data<ulong>(3));
		Memory("Scatter(<ulong>, ulong*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<ulong>(1), (ulong*)buffer, Indices<long>(1), Data<ulong>(6));
		Memory("Scatter(<ulong>, ulong*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<ulong>(0), (ulong*)buffer, Indices<ulong>(0), Data<ulong>(3));
		Memory("Scatter(<ulong>, ulong*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter(Mask<ulong>(1), (ulong*)buffer, Indices<ulong>(1), Data<ulong>(6));
		Memory("Scatter(<ulong>, ulong*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter16BitNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<int>(0), (short*)buffer, Indices<int>(0), Data<int>(3));
		Memory("Scatter16BitNarrowing(<int>, short*, <int>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<int>(1), (short*)buffer, Indices<int>(1), Data<int>(6));
		Memory("Scatter16BitNarrowing(<int>, short*, <int>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<int>(0), (short*)buffer, Indices<uint>(0), Data<int>(3));
		Memory("Scatter16BitNarrowing(<int>, short*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<int>(1), (short*)buffer, Indices<uint>(1), Data<int>(6));
		Memory("Scatter16BitNarrowing(<int>, short*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter16BitNarrowing(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter16BitNarrowing(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<long>(0), (short*)buffer, Indices<long>(0), Data<long>(3));
		Memory("Scatter16BitNarrowing(<long>, short*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<long>(1), (short*)buffer, Indices<long>(1), Data<long>(6));
		Memory("Scatter16BitNarrowing(<long>, short*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<long>(0), (short*)buffer, Indices<ulong>(0), Data<long>(3));
		Memory("Scatter16BitNarrowing(<long>, short*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<long>(1), (short*)buffer, Indices<ulong>(1), Data<long>(6));
		Memory("Scatter16BitNarrowing(<long>, short*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<uint>(0), (ushort*)buffer, Indices<int>(0), Data<uint>(3));
		Memory("Scatter16BitNarrowing(<uint>, ushort*, <int>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<uint>(1), (ushort*)buffer, Indices<int>(1), Data<uint>(6));
		Memory("Scatter16BitNarrowing(<uint>, ushort*, <int>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<uint>(0), (ushort*)buffer, Indices<uint>(0), Data<uint>(3));
		Memory("Scatter16BitNarrowing(<uint>, ushort*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<uint>(1), (ushort*)buffer, Indices<uint>(1), Data<uint>(6));
		Memory("Scatter16BitNarrowing(<uint>, ushort*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter16BitNarrowing(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter16BitNarrowing(<ulong>, <ulong>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<ulong>(0), (ushort*)buffer, Indices<long>(0), Data<ulong>(3));
		Memory("Scatter16BitNarrowing(<ulong>, ushort*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<ulong>(1), (ushort*)buffer, Indices<long>(1), Data<ulong>(6));
		Memory("Scatter16BitNarrowing(<ulong>, ushort*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<ulong>(0), (ushort*)buffer, Indices<ulong>(0), Data<ulong>(3));
		Memory("Scatter16BitNarrowing(<ulong>, ushort*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitNarrowing(Mask<ulong>(1), (ushort*)buffer, Indices<ulong>(1), Data<ulong>(6));
		Memory("Scatter16BitNarrowing(<ulong>, ushort*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter16BitWithByteOffsetsNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<int>(0), (short*)buffer, Offsets<int>(0), Data<int>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<int>, short*, <int>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<int>(1), (short*)buffer, Offsets<int>(1), Data<int>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<int>, short*, <int>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<int>(0), (short*)buffer, Offsets<uint>(0), Data<int>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<int>, short*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<int>(1), (short*)buffer, Offsets<uint>(1), Data<int>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<int>, short*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<long>(0), (short*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<long>, short*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<long>(1), (short*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<long>, short*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<long>(0), (short*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<long>, short*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<long>(1), (short*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<long>, short*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<uint>(0), (ushort*)buffer, Offsets<int>(0), Data<uint>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<uint>, ushort*, <int>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<uint>(1), (ushort*)buffer, Offsets<int>(1), Data<uint>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<uint>, ushort*, <int>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<uint>(0), (ushort*)buffer, Offsets<uint>(0), Data<uint>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<uint>, ushort*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<uint>(1), (ushort*)buffer, Offsets<uint>(1), Data<uint>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<uint>, ushort*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<ulong>(0), (ushort*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<ulong>, ushort*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<ulong>(1), (ushort*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<ulong>, ushort*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<ulong>(0), (ushort*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<ulong>, ushort*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter16BitWithByteOffsetsNarrowing(Mask<ulong>(1), (ushort*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("Scatter16BitWithByteOffsetsNarrowing(<ulong>, ushort*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter32BitNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter32BitNarrowing(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter32BitNarrowing(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<long>(0), (int*)buffer, Indices<long>(0), Data<long>(3));
		Memory("Scatter32BitNarrowing(<long>, int*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<long>(1), (int*)buffer, Indices<long>(1), Data<long>(6));
		Memory("Scatter32BitNarrowing(<long>, int*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<long>(0), (int*)buffer, Indices<ulong>(0), Data<long>(3));
		Memory("Scatter32BitNarrowing(<long>, int*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<long>(1), (int*)buffer, Indices<ulong>(1), Data<long>(6));
		Memory("Scatter32BitNarrowing(<long>, int*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter32BitNarrowing(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter32BitNarrowing(<ulong>, <ulong>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<ulong>(0), (uint*)buffer, Indices<long>(0), Data<ulong>(3));
		Memory("Scatter32BitNarrowing(<ulong>, uint*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<ulong>(1), (uint*)buffer, Indices<long>(1), Data<ulong>(6));
		Memory("Scatter32BitNarrowing(<ulong>, uint*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<ulong>(0), (uint*)buffer, Indices<ulong>(0), Data<ulong>(3));
		Memory("Scatter32BitNarrowing(<ulong>, uint*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitNarrowing(Mask<ulong>(1), (uint*)buffer, Indices<ulong>(1), Data<ulong>(6));
		Memory("Scatter32BitNarrowing(<ulong>, uint*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter32BitWithByteOffsetsNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<long>(0), (int*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<long>, int*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<long>(1), (int*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<long>, int*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<long>(0), (int*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<long>, int*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<long>(1), (int*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<long>, int*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<ulong>(0), (uint*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<ulong>, uint*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<ulong>(1), (uint*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<ulong>, uint*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<ulong>(0), (uint*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<ulong>, uint*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter32BitWithByteOffsetsNarrowing(Mask<ulong>(1), (uint*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("Scatter32BitWithByteOffsetsNarrowing(<ulong>, uint*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter8BitNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter8BitNarrowing(Mask<long>(0), Addresses(buffer, 0), Data<long>(2));
		Memory("Scatter8BitNarrowing(<long>, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitNarrowing(Mask<long>(1), Addresses(buffer, 1), Data<long>(5));
		Memory("Scatter8BitNarrowing(<long>, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitNarrowing(Mask<ulong>(0), Addresses(buffer, 0), Data<ulong>(2));
		Memory("Scatter8BitNarrowing(<ulong>, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitNarrowing(Mask<ulong>(1), Addresses(buffer, 1), Data<ulong>(5));
		Memory("Scatter8BitNarrowing(<ulong>, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatter8BitWithByteOffsetsNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<int>(0), (sbyte*)buffer, Offsets<int>(0), Data<int>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<int>, sbyte*, <int>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<int>(1), (sbyte*)buffer, Offsets<int>(1), Data<int>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<int>, sbyte*, <int>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<int>(0), (sbyte*)buffer, Offsets<uint>(0), Data<int>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<int>, sbyte*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<int>(1), (sbyte*)buffer, Offsets<uint>(1), Data<int>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<int>, sbyte*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<long>(0), (sbyte*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<long>, sbyte*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<long>(1), (sbyte*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<long>, sbyte*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<long>(0), (sbyte*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<long>, sbyte*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<long>(1), (sbyte*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<long>, sbyte*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<uint>(0), (byte*)buffer, Offsets<int>(0), Data<uint>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<uint>, byte*, <int>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<uint>(1), (byte*)buffer, Offsets<int>(1), Data<uint>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<uint>, byte*, <int>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<uint>(0), (byte*)buffer, Offsets<uint>(0), Data<uint>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<uint>, byte*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<uint>(1), (byte*)buffer, Offsets<uint>(1), Data<uint>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<uint>, byte*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<ulong>(0), (byte*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<ulong>, byte*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<ulong>(1), (byte*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<ulong>, byte*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<ulong>(0), (byte*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<ulong>, byte*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.Scatter8BitWithByteOffsetsNarrowing(Mask<ulong>(1), (byte*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("Scatter8BitWithByteOffsetsNarrowing(<ulong>, byte*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestScatterWithByteOffsets()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<double>(0), (double*)buffer, Offsets<long>(0), Data<double>(3));
		Memory("ScatterWithByteOffsets(<double>, double*, <long>, <double>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<double>(1), (double*)buffer, Offsets<long>(1), Data<double>(6));
		Memory("ScatterWithByteOffsets(<double>, double*, <long>, <double>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<double>(0), (double*)buffer, Offsets<ulong>(0), Data<double>(3));
		Memory("ScatterWithByteOffsets(<double>, double*, <ulong>, <double>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<double>(1), (double*)buffer, Offsets<ulong>(1), Data<double>(6));
		Memory("ScatterWithByteOffsets(<double>, double*, <ulong>, <double>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<float>(0), (float*)buffer, Offsets<int>(0), Data<float>(3));
		Memory("ScatterWithByteOffsets(<float>, float*, <int>, <float>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<float>(1), (float*)buffer, Offsets<int>(1), Data<float>(6));
		Memory("ScatterWithByteOffsets(<float>, float*, <int>, <float>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<float>(0), (float*)buffer, Offsets<uint>(0), Data<float>(3));
		Memory("ScatterWithByteOffsets(<float>, float*, <uint>, <float>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<float>(1), (float*)buffer, Offsets<uint>(1), Data<float>(6));
		Memory("ScatterWithByteOffsets(<float>, float*, <uint>, <float>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<int>(0), (int*)buffer, Offsets<int>(0), Data<int>(3));
		Memory("ScatterWithByteOffsets(<int>, int*, <int>, <int>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<int>(1), (int*)buffer, Offsets<int>(1), Data<int>(6));
		Memory("ScatterWithByteOffsets(<int>, int*, <int>, <int>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<int>(0), (int*)buffer, Offsets<uint>(0), Data<int>(3));
		Memory("ScatterWithByteOffsets(<int>, int*, <uint>, <int>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<int>(1), (int*)buffer, Offsets<uint>(1), Data<int>(6));
		Memory("ScatterWithByteOffsets(<int>, int*, <uint>, <int>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<long>(0), (long*)buffer, Offsets<long>(0), Data<long>(3));
		Memory("ScatterWithByteOffsets(<long>, long*, <long>, <long>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<long>(1), (long*)buffer, Offsets<long>(1), Data<long>(6));
		Memory("ScatterWithByteOffsets(<long>, long*, <long>, <long>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<long>(0), (long*)buffer, Offsets<ulong>(0), Data<long>(3));
		Memory("ScatterWithByteOffsets(<long>, long*, <ulong>, <long>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<long>(1), (long*)buffer, Offsets<ulong>(1), Data<long>(6));
		Memory("ScatterWithByteOffsets(<long>, long*, <ulong>, <long>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<uint>(0), (uint*)buffer, Offsets<int>(0), Data<uint>(3));
		Memory("ScatterWithByteOffsets(<uint>, uint*, <int>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<uint>(1), (uint*)buffer, Offsets<int>(1), Data<uint>(6));
		Memory("ScatterWithByteOffsets(<uint>, uint*, <int>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<uint>(0), (uint*)buffer, Offsets<uint>(0), Data<uint>(3));
		Memory("ScatterWithByteOffsets(<uint>, uint*, <uint>, <uint>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<uint>(1), (uint*)buffer, Offsets<uint>(1), Data<uint>(6));
		Memory("ScatterWithByteOffsets(<uint>, uint*, <uint>, <uint>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<ulong>(0), (ulong*)buffer, Offsets<long>(0), Data<ulong>(3));
		Memory("ScatterWithByteOffsets(<ulong>, ulong*, <long>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<ulong>(1), (ulong*)buffer, Offsets<long>(1), Data<ulong>(6));
		Memory("ScatterWithByteOffsets(<ulong>, ulong*, <long>, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<ulong>(0), (ulong*)buffer, Offsets<ulong>(0), Data<ulong>(3));
		Memory("ScatterWithByteOffsets(<ulong>, ulong*, <ulong>, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.ScatterWithByteOffsets(Mask<ulong>(1), (ulong*)buffer, Offsets<ulong>(1), Data<ulong>(6));
		Memory("ScatterWithByteOffsets(<ulong>, ulong*, <ulong>, <ulong>) 1", buffer);
	}

	private static void TestSetFfr()
	{
		{ Sve.SetFfr(Leading<byte>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<byte>) 0", read); }
		{ Sve.SetFfr(Leading<byte>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<byte>) 1", read); }
		{ Sve.SetFfr(Leading<double>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<double>) 0", read); }
		{ Sve.SetFfr(Leading<double>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<double>) 1", read); }
		{ Sve.SetFfr(Leading<float>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<float>) 0", read); }
		{ Sve.SetFfr(Leading<float>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<float>) 1", read); }
		{ Sve.SetFfr(Leading<int>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<int>) 0", read); }
		{ Sve.SetFfr(Leading<int>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<int>) 1", read); }
		{ Sve.SetFfr(Leading<long>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<long>) 0", read); }
		{ Sve.SetFfr(Leading<long>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<long>) 1", read); }
		{ Sve.SetFfr(Leading<sbyte>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<sbyte>) 0", read); }
		{ Sve.SetFfr(Leading<sbyte>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<sbyte>) 1", read); }
		{ Sve.SetFfr(Leading<short>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<short>) 0", read); }
		{ Sve.SetFfr(Leading<short>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<short>) 1", read); }
		{ Sve.SetFfr(Leading<uint>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<uint>) 0", read); }
		{ Sve.SetFfr(Leading<uint>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<uint>) 1", read); }
		{ Sve.SetFfr(Leading<ulong>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<ulong>) 0", read); }
		{ Sve.SetFfr(Leading<ulong>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<ulong>) 1", read); }
		{ Sve.SetFfr(Leading<ushort>(0)); var read = Sve.GetFfrByte(); Out("SetFfr(<ushort>) 0", read); }
		{ Sve.SetFfr(Leading<ushort>(1)); var read = Sve.GetFfrByte(); Out("SetFfr(<ushort>) 1", read); }
	}

	private static void TestShiftRightArithmeticForDivide()
	{
		Out("ShiftRightArithmeticForDivide(<int>, byte) 0", Sve.ShiftRightArithmeticForDivide(Data<int>(0), 1));
		Out("ShiftRightArithmeticForDivide(<int>, byte) 1", Sve.ShiftRightArithmeticForDivide(Data<int>(3), 32));
		Out("ShiftRightArithmeticForDivide(<long>, byte) 0", Sve.ShiftRightArithmeticForDivide(Data<long>(0), 1));
		Out("ShiftRightArithmeticForDivide(<long>, byte) 1", Sve.ShiftRightArithmeticForDivide(Data<long>(3), 64));
		Out("ShiftRightArithmeticForDivide(<sbyte>, byte) 0", Sve.ShiftRightArithmeticForDivide(Data<sbyte>(0), 1));
		Out("ShiftRightArithmeticForDivide(<sbyte>, byte) 1", Sve.ShiftRightArithmeticForDivide(Data<sbyte>(3), 8));
		Out("ShiftRightArithmeticForDivide(<short>, byte) 0", Sve.ShiftRightArithmeticForDivide(Data<short>(0), 1));
		Out("ShiftRightArithmeticForDivide(<short>, byte) 1", Sve.ShiftRightArithmeticForDivide(Data<short>(3), 16));
	}

	private static void TestSignExtend16()
	{
		Out("SignExtend16(<int>) 0", Sve.SignExtend16(Data<int>(0)));
		Out("SignExtend16(<int>) 1", Sve.SignExtend16(Data<int>(3)));
		Out("SignExtend16(<long>) 0", Sve.SignExtend16(Data<long>(0)));
		Out("SignExtend16(<long>) 1", Sve.SignExtend16(Data<long>(3)));
	}

	private static void TestSignExtend32()
	{
		Out("SignExtend32(<long>) 0", Sve.SignExtend32(Data<long>(0)));
		Out("SignExtend32(<long>) 1", Sve.SignExtend32(Data<long>(3)));
	}

	private static void TestSignExtend8()
	{
		Out("SignExtend8(<int>) 0", Sve.SignExtend8(Data<int>(0)));
		Out("SignExtend8(<int>) 1", Sve.SignExtend8(Data<int>(3)));
		Out("SignExtend8(<long>) 0", Sve.SignExtend8(Data<long>(0)));
		Out("SignExtend8(<long>) 1", Sve.SignExtend8(Data<long>(3)));
		Out("SignExtend8(<short>) 0", Sve.SignExtend8(Data<short>(0)));
		Out("SignExtend8(<short>) 1", Sve.SignExtend8(Data<short>(3)));
	}

	private static void TestSignExtendWideningLower()
	{
		Out("SignExtendWideningLower(<int>) 0", Sve.SignExtendWideningLower(Data<int>(0)));
		Out("SignExtendWideningLower(<int>) 1", Sve.SignExtendWideningLower(Data<int>(3)));
		Out("SignExtendWideningLower(<sbyte>) 0", Sve.SignExtendWideningLower(Data<sbyte>(0)));
		Out("SignExtendWideningLower(<sbyte>) 1", Sve.SignExtendWideningLower(Data<sbyte>(3)));
		Out("SignExtendWideningLower(<short>) 0", Sve.SignExtendWideningLower(Data<short>(0)));
		Out("SignExtendWideningLower(<short>) 1", Sve.SignExtendWideningLower(Data<short>(3)));
	}

	private static void TestSignExtendWideningUpper()
	{
		Out("SignExtendWideningUpper(<int>) 0", Sve.SignExtendWideningUpper(Data<int>(0)));
		Out("SignExtendWideningUpper(<int>) 1", Sve.SignExtendWideningUpper(Data<int>(3)));
		Out("SignExtendWideningUpper(<sbyte>) 0", Sve.SignExtendWideningUpper(Data<sbyte>(0)));
		Out("SignExtendWideningUpper(<sbyte>) 1", Sve.SignExtendWideningUpper(Data<sbyte>(3)));
		Out("SignExtendWideningUpper(<short>) 0", Sve.SignExtendWideningUpper(Data<short>(0)));
		Out("SignExtendWideningUpper(<short>) 1", Sve.SignExtendWideningUpper(Data<short>(3)));
	}

	private static void TestSplice()
	{
		Out("Splice(<byte>, <byte>, <byte>) 0", Sve.Splice(Mask<byte>(0), Data<byte>(1), Data<byte>(2)));
		Out("Splice(<byte>, <byte>, <byte>) 1", Sve.Splice(Mask<byte>(1), Data<byte>(4), Data<byte>(5)));
		Out("Splice(<double>, <double>, <double>) 0", Sve.Splice(Mask<double>(0), Data<double>(1), Data<double>(2)));
		Out("Splice(<double>, <double>, <double>) 1", Sve.Splice(Mask<double>(1), Data<double>(4), Data<double>(5)));
		Out("Splice(<float>, <float>, <float>) 0", Sve.Splice(Mask<float>(0), Data<float>(1), Data<float>(2)));
		Out("Splice(<float>, <float>, <float>) 1", Sve.Splice(Mask<float>(1), Data<float>(4), Data<float>(5)));
		Out("Splice(<int>, <int>, <int>) 0", Sve.Splice(Mask<int>(0), Data<int>(1), Data<int>(2)));
		Out("Splice(<int>, <int>, <int>) 1", Sve.Splice(Mask<int>(1), Data<int>(4), Data<int>(5)));
		Out("Splice(<long>, <long>, <long>) 0", Sve.Splice(Mask<long>(0), Data<long>(1), Data<long>(2)));
		Out("Splice(<long>, <long>, <long>) 1", Sve.Splice(Mask<long>(1), Data<long>(4), Data<long>(5)));
		Out("Splice(<sbyte>, <sbyte>, <sbyte>) 0", Sve.Splice(Mask<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Out("Splice(<sbyte>, <sbyte>, <sbyte>) 1", Sve.Splice(Mask<sbyte>(1), Data<sbyte>(4), Data<sbyte>(5)));
		Out("Splice(<short>, <short>, <short>) 0", Sve.Splice(Mask<short>(0), Data<short>(1), Data<short>(2)));
		Out("Splice(<short>, <short>, <short>) 1", Sve.Splice(Mask<short>(1), Data<short>(4), Data<short>(5)));
		Out("Splice(<uint>, <uint>, <uint>) 0", Sve.Splice(Mask<uint>(0), Data<uint>(1), Data<uint>(2)));
		Out("Splice(<uint>, <uint>, <uint>) 1", Sve.Splice(Mask<uint>(1), Data<uint>(4), Data<uint>(5)));
		Out("Splice(<ulong>, <ulong>, <ulong>) 0", Sve.Splice(Mask<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Out("Splice(<ulong>, <ulong>, <ulong>) 1", Sve.Splice(Mask<ulong>(1), Data<ulong>(4), Data<ulong>(5)));
		Out("Splice(<ushort>, <ushort>, <ushort>) 0", Sve.Splice(Mask<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Out("Splice(<ushort>, <ushort>, <ushort>) 1", Sve.Splice(Mask<ushort>(1), Data<ushort>(4), Data<ushort>(5)));
	}

	private static void TestStoreAndZip()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.StoreAndZip(Mask<byte>(0), (byte*)buffer, (Data<byte>(0), Data<byte>(1), Data<byte>(2), Data<byte>(3)));
		Memory("StoreAndZip(<byte>, byte*, (<byte>, <byte>, <byte>, <byte>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<byte>(1), (byte*)buffer, (Data<byte>(3), Data<byte>(4), Data<byte>(5), Data<byte>(6)));
		Memory("StoreAndZip(<byte>, byte*, (<byte>, <byte>, <byte>, <byte>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<byte>(0), (byte*)buffer, (Data<byte>(0), Data<byte>(1), Data<byte>(2)));
		Memory("StoreAndZip(<byte>, byte*, (<byte>, <byte>, <byte>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<byte>(1), (byte*)buffer, (Data<byte>(3), Data<byte>(4), Data<byte>(5)));
		Memory("StoreAndZip(<byte>, byte*, (<byte>, <byte>, <byte>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<byte>(0), (byte*)buffer, (Data<byte>(0), Data<byte>(1)));
		Memory("StoreAndZip(<byte>, byte*, (<byte>, <byte>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<byte>(1), (byte*)buffer, (Data<byte>(3), Data<byte>(4)));
		Memory("StoreAndZip(<byte>, byte*, (<byte>, <byte>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<double>(0), (double*)buffer, (Data<double>(0), Data<double>(1), Data<double>(2), Data<double>(3)));
		Memory("StoreAndZip(<double>, double*, (<double>, <double>, <double>, <double>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<double>(1), (double*)buffer, (Data<double>(3), Data<double>(4), Data<double>(5), Data<double>(6)));
		Memory("StoreAndZip(<double>, double*, (<double>, <double>, <double>, <double>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<double>(0), (double*)buffer, (Data<double>(0), Data<double>(1), Data<double>(2)));
		Memory("StoreAndZip(<double>, double*, (<double>, <double>, <double>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<double>(1), (double*)buffer, (Data<double>(3), Data<double>(4), Data<double>(5)));
		Memory("StoreAndZip(<double>, double*, (<double>, <double>, <double>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<double>(0), (double*)buffer, (Data<double>(0), Data<double>(1)));
		Memory("StoreAndZip(<double>, double*, (<double>, <double>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<double>(1), (double*)buffer, (Data<double>(3), Data<double>(4)));
		Memory("StoreAndZip(<double>, double*, (<double>, <double>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<float>(0), (float*)buffer, (Data<float>(0), Data<float>(1), Data<float>(2), Data<float>(3)));
		Memory("StoreAndZip(<float>, float*, (<float>, <float>, <float>, <float>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<float>(1), (float*)buffer, (Data<float>(3), Data<float>(4), Data<float>(5), Data<float>(6)));
		Memory("StoreAndZip(<float>, float*, (<float>, <float>, <float>, <float>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<float>(0), (float*)buffer, (Data<float>(0), Data<float>(1), Data<float>(2)));
		Memory("StoreAndZip(<float>, float*, (<float>, <float>, <float>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<float>(1), (float*)buffer, (Data<float>(3), Data<float>(4), Data<float>(5)));
		Memory("StoreAndZip(<float>, float*, (<float>, <float>, <float>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<float>(0), (float*)buffer, (Data<float>(0), Data<float>(1)));
		Memory("StoreAndZip(<float>, float*, (<float>, <float>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<float>(1), (float*)buffer, (Data<float>(3), Data<float>(4)));
		Memory("StoreAndZip(<float>, float*, (<float>, <float>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<int>(0), (int*)buffer, (Data<int>(0), Data<int>(1), Data<int>(2), Data<int>(3)));
		Memory("StoreAndZip(<int>, int*, (<int>, <int>, <int>, <int>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<int>(1), (int*)buffer, (Data<int>(3), Data<int>(4), Data<int>(5), Data<int>(6)));
		Memory("StoreAndZip(<int>, int*, (<int>, <int>, <int>, <int>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<int>(0), (int*)buffer, (Data<int>(0), Data<int>(1), Data<int>(2)));
		Memory("StoreAndZip(<int>, int*, (<int>, <int>, <int>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<int>(1), (int*)buffer, (Data<int>(3), Data<int>(4), Data<int>(5)));
		Memory("StoreAndZip(<int>, int*, (<int>, <int>, <int>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<int>(0), (int*)buffer, (Data<int>(0), Data<int>(1)));
		Memory("StoreAndZip(<int>, int*, (<int>, <int>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<int>(1), (int*)buffer, (Data<int>(3), Data<int>(4)));
		Memory("StoreAndZip(<int>, int*, (<int>, <int>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<long>(0), (long*)buffer, (Data<long>(0), Data<long>(1), Data<long>(2), Data<long>(3)));
		Memory("StoreAndZip(<long>, long*, (<long>, <long>, <long>, <long>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<long>(1), (long*)buffer, (Data<long>(3), Data<long>(4), Data<long>(5), Data<long>(6)));
		Memory("StoreAndZip(<long>, long*, (<long>, <long>, <long>, <long>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<long>(0), (long*)buffer, (Data<long>(0), Data<long>(1), Data<long>(2)));
		Memory("StoreAndZip(<long>, long*, (<long>, <long>, <long>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<long>(1), (long*)buffer, (Data<long>(3), Data<long>(4), Data<long>(5)));
		Memory("StoreAndZip(<long>, long*, (<long>, <long>, <long>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<long>(0), (long*)buffer, (Data<long>(0), Data<long>(1)));
		Memory("StoreAndZip(<long>, long*, (<long>, <long>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<long>(1), (long*)buffer, (Data<long>(3), Data<long>(4)));
		Memory("StoreAndZip(<long>, long*, (<long>, <long>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<sbyte>(0), (sbyte*)buffer, (Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2), Data<sbyte>(3)));
		Memory("StoreAndZip(<sbyte>, sbyte*, (<sbyte>, <sbyte>, <sbyte>, <sbyte>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<sbyte>(1), (sbyte*)buffer, (Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5), Data<sbyte>(6)));
		Memory("StoreAndZip(<sbyte>, sbyte*, (<sbyte>, <sbyte>, <sbyte>, <sbyte>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<sbyte>(0), (sbyte*)buffer, (Data<sbyte>(0), Data<sbyte>(1), Data<sbyte>(2)));
		Memory("StoreAndZip(<sbyte>, sbyte*, (<sbyte>, <sbyte>, <sbyte>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<sbyte>(1), (sbyte*)buffer, (Data<sbyte>(3), Data<sbyte>(4), Data<sbyte>(5)));
		Memory("StoreAndZip(<sbyte>, sbyte*, (<sbyte>, <sbyte>, <sbyte>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<sbyte>(0), (sbyte*)buffer, (Data<sbyte>(0), Data<sbyte>(1)));
		Memory("StoreAndZip(<sbyte>, sbyte*, (<sbyte>, <sbyte>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<sbyte>(1), (sbyte*)buffer, (Data<sbyte>(3), Data<sbyte>(4)));
		Memory("StoreAndZip(<sbyte>, sbyte*, (<sbyte>, <sbyte>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<short>(0), (short*)buffer, (Data<short>(0), Data<short>(1), Data<short>(2), Data<short>(3)));
		Memory("StoreAndZip(<short>, short*, (<short>, <short>, <short>, <short>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<short>(1), (short*)buffer, (Data<short>(3), Data<short>(4), Data<short>(5), Data<short>(6)));
		Memory("StoreAndZip(<short>, short*, (<short>, <short>, <short>, <short>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<short>(0), (short*)buffer, (Data<short>(0), Data<short>(1), Data<short>(2)));
		Memory("StoreAndZip(<short>, short*, (<short>, <short>, <short>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<short>(1), (short*)buffer, (Data<short>(3), Data<short>(4), Data<short>(5)));
		Memory("StoreAndZip(<short>, short*, (<short>, <short>, <short>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<short>(0), (short*)buffer, (Data<short>(0), Data<short>(1)));
		Memory("StoreAndZip(<short>, short*, (<short>, <short>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<short>(1), (short*)buffer, (Data<short>(3), Data<short>(4)));
		Memory("StoreAndZip(<short>, short*, (<short>, <short>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<uint>(0), (uint*)buffer, (Data<uint>(0), Data<uint>(1), Data<uint>(2), Data<uint>(3)));
		Memory("StoreAndZip(<uint>, uint*, (<uint>, <uint>, <uint>, <uint>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<uint>(1), (uint*)buffer, (Data<uint>(3), Data<uint>(4), Data<uint>(5), Data<uint>(6)));
		Memory("StoreAndZip(<uint>, uint*, (<uint>, <uint>, <uint>, <uint>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<uint>(0), (uint*)buffer, (Data<uint>(0), Data<uint>(1), Data<uint>(2)));
		Memory("StoreAndZip(<uint>, uint*, (<uint>, <uint>, <uint>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<uint>(1), (uint*)buffer, (Data<uint>(3), Data<uint>(4), Data<uint>(5)));
		Memory("StoreAndZip(<uint>, uint*, (<uint>, <uint>, <uint>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<uint>(0), (uint*)buffer, (Data<uint>(0), Data<uint>(1)));
		Memory("StoreAndZip(<uint>, uint*, (<uint>, <uint>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<uint>(1), (uint*)buffer, (Data<uint>(3), Data<uint>(4)));
		Memory("StoreAndZip(<uint>, uint*, (<uint>, <uint>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ulong>(0), (ulong*)buffer, (Data<ulong>(0), Data<ulong>(1), Data<ulong>(2), Data<ulong>(3)));
		Memory("StoreAndZip(<ulong>, ulong*, (<ulong>, <ulong>, <ulong>, <ulong>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ulong>(1), (ulong*)buffer, (Data<ulong>(3), Data<ulong>(4), Data<ulong>(5), Data<ulong>(6)));
		Memory("StoreAndZip(<ulong>, ulong*, (<ulong>, <ulong>, <ulong>, <ulong>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ulong>(0), (ulong*)buffer, (Data<ulong>(0), Data<ulong>(1), Data<ulong>(2)));
		Memory("StoreAndZip(<ulong>, ulong*, (<ulong>, <ulong>, <ulong>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ulong>(1), (ulong*)buffer, (Data<ulong>(3), Data<ulong>(4), Data<ulong>(5)));
		Memory("StoreAndZip(<ulong>, ulong*, (<ulong>, <ulong>, <ulong>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ulong>(0), (ulong*)buffer, (Data<ulong>(0), Data<ulong>(1)));
		Memory("StoreAndZip(<ulong>, ulong*, (<ulong>, <ulong>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ulong>(1), (ulong*)buffer, (Data<ulong>(3), Data<ulong>(4)));
		Memory("StoreAndZip(<ulong>, ulong*, (<ulong>, <ulong>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ushort>(0), (ushort*)buffer, (Data<ushort>(0), Data<ushort>(1), Data<ushort>(2), Data<ushort>(3)));
		Memory("StoreAndZip(<ushort>, ushort*, (<ushort>, <ushort>, <ushort>, <ushort>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ushort>(1), (ushort*)buffer, (Data<ushort>(3), Data<ushort>(4), Data<ushort>(5), Data<ushort>(6)));
		Memory("StoreAndZip(<ushort>, ushort*, (<ushort>, <ushort>, <ushort>, <ushort>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ushort>(0), (ushort*)buffer, (Data<ushort>(0), Data<ushort>(1), Data<ushort>(2)));
		Memory("StoreAndZip(<ushort>, ushort*, (<ushort>, <ushort>, <ushort>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ushort>(1), (ushort*)buffer, (Data<ushort>(3), Data<ushort>(4), Data<ushort>(5)));
		Memory("StoreAndZip(<ushort>, ushort*, (<ushort>, <ushort>, <ushort>)) 1", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ushort>(0), (ushort*)buffer, (Data<ushort>(0), Data<ushort>(1)));
		Memory("StoreAndZip(<ushort>, ushort*, (<ushort>, <ushort>)) 0", buffer);
		Fill(buffer);
		Sve.StoreAndZip(Mask<ushort>(1), (ushort*)buffer, (Data<ushort>(3), Data<ushort>(4)));
		Memory("StoreAndZip(<ushort>, ushort*, (<ushort>, <ushort>)) 1", buffer);
	}

	private static void TestStoreNarrowing()
	{
		byte* buffer = stackalloc byte[BufferSize];
		Fill(buffer);
		Sve.StoreNarrowing(Mask<int>(0), (sbyte*)buffer, Data<int>(2));
		Memory("StoreNarrowing(<int>, sbyte*, <int>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<int>(1), (sbyte*)buffer, Data<int>(5));
		Memory("StoreNarrowing(<int>, sbyte*, <int>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<int>(0), (short*)buffer, Data<int>(2));
		Memory("StoreNarrowing(<int>, short*, <int>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<int>(1), (short*)buffer, Data<int>(5));
		Memory("StoreNarrowing(<int>, short*, <int>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<long>(0), (int*)buffer, Data<long>(2));
		Memory("StoreNarrowing(<long>, int*, <long>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<long>(1), (int*)buffer, Data<long>(5));
		Memory("StoreNarrowing(<long>, int*, <long>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<long>(0), (sbyte*)buffer, Data<long>(2));
		Memory("StoreNarrowing(<long>, sbyte*, <long>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<long>(1), (sbyte*)buffer, Data<long>(5));
		Memory("StoreNarrowing(<long>, sbyte*, <long>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<long>(0), (short*)buffer, Data<long>(2));
		Memory("StoreNarrowing(<long>, short*, <long>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<long>(1), (short*)buffer, Data<long>(5));
		Memory("StoreNarrowing(<long>, short*, <long>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<short>(0), (sbyte*)buffer, Data<short>(2));
		Memory("StoreNarrowing(<short>, sbyte*, <short>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<short>(1), (sbyte*)buffer, Data<short>(5));
		Memory("StoreNarrowing(<short>, sbyte*, <short>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<uint>(0), (byte*)buffer, Data<uint>(2));
		Memory("StoreNarrowing(<uint>, byte*, <uint>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<uint>(1), (byte*)buffer, Data<uint>(5));
		Memory("StoreNarrowing(<uint>, byte*, <uint>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<uint>(0), (ushort*)buffer, Data<uint>(2));
		Memory("StoreNarrowing(<uint>, ushort*, <uint>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<uint>(1), (ushort*)buffer, Data<uint>(5));
		Memory("StoreNarrowing(<uint>, ushort*, <uint>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ulong>(0), (byte*)buffer, Data<ulong>(2));
		Memory("StoreNarrowing(<ulong>, byte*, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ulong>(1), (byte*)buffer, Data<ulong>(5));
		Memory("StoreNarrowing(<ulong>, byte*, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ulong>(0), (uint*)buffer, Data<ulong>(2));
		Memory("StoreNarrowing(<ulong>, uint*, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ulong>(1), (uint*)buffer, Data<ulong>(5));
		Memory("StoreNarrowing(<ulong>, uint*, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ulong>(0), (ushort*)buffer, Data<ulong>(2));
		Memory("StoreNarrowing(<ulong>, ushort*, <ulong>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ulong>(1), (ushort*)buffer, Data<ulong>(5));
		Memory("StoreNarrowing(<ulong>, ushort*, <ulong>) 1", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ushort>(0), (byte*)buffer, Data<ushort>(2));
		Memory("StoreNarrowing(<ushort>, byte*, <ushort>) 0", buffer);
		Fill(buffer);
		Sve.StoreNarrowing(Mask<ushort>(1), (byte*)buffer, Data<ushort>(5));
		Memory("StoreNarrowing(<ushort>, byte*, <ushort>) 1", buffer);
	}

	private static void TestTransposeEven()
	{
		Out("TransposeEven(<byte>, <byte>) 0", Sve.TransposeEven(Data<byte>(0), Data<byte>(1)));
		Out("TransposeEven(<byte>, <byte>) 1", Sve.TransposeEven(Data<byte>(3), Data<byte>(4)));
		Out("TransposeEven(<double>, <double>) 0", Sve.TransposeEven(Data<double>(0), Data<double>(1)));
		Out("TransposeEven(<double>, <double>) 1", Sve.TransposeEven(Data<double>(3), Data<double>(4)));
		Out("TransposeEven(<float>, <float>) 0", Sve.TransposeEven(Data<float>(0), Data<float>(1)));
		Out("TransposeEven(<float>, <float>) 1", Sve.TransposeEven(Data<float>(3), Data<float>(4)));
		Out("TransposeEven(<int>, <int>) 0", Sve.TransposeEven(Data<int>(0), Data<int>(1)));
		Out("TransposeEven(<int>, <int>) 1", Sve.TransposeEven(Data<int>(3), Data<int>(4)));
		Out("TransposeEven(<long>, <long>) 0", Sve.TransposeEven(Data<long>(0), Data<long>(1)));
		Out("TransposeEven(<long>, <long>) 1", Sve.TransposeEven(Data<long>(3), Data<long>(4)));
		Out("TransposeEven(<sbyte>, <sbyte>) 0", Sve.TransposeEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("TransposeEven(<sbyte>, <sbyte>) 1", Sve.TransposeEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("TransposeEven(<short>, <short>) 0", Sve.TransposeEven(Data<short>(0), Data<short>(1)));
		Out("TransposeEven(<short>, <short>) 1", Sve.TransposeEven(Data<short>(3), Data<short>(4)));
		Out("TransposeEven(<uint>, <uint>) 0", Sve.TransposeEven(Data<uint>(0), Data<uint>(1)));
		Out("TransposeEven(<uint>, <uint>) 1", Sve.TransposeEven(Data<uint>(3), Data<uint>(4)));
		Out("TransposeEven(<ulong>, <ulong>) 0", Sve.TransposeEven(Data<ulong>(0), Data<ulong>(1)));
		Out("TransposeEven(<ulong>, <ulong>) 1", Sve.TransposeEven(Data<ulong>(3), Data<ulong>(4)));
		Out("TransposeEven(<ushort>, <ushort>) 0", Sve.TransposeEven(Data<ushort>(0), Data<ushort>(1)));
		Out("TransposeEven(<ushort>, <ushort>) 1", Sve.TransposeEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestTransposeOdd()
	{
		Out("TransposeOdd(<byte>, <byte>) 0", Sve.TransposeOdd(Data<byte>(0), Data<byte>(1)));
		Out("TransposeOdd(<byte>, <byte>) 1", Sve.TransposeOdd(Data<byte>(3), Data<byte>(4)));
		Out("TransposeOdd(<double>, <double>) 0", Sve.TransposeOdd(Data<double>(0), Data<double>(1)));
		Out("TransposeOdd(<double>, <double>) 1", Sve.TransposeOdd(Data<double>(3), Data<double>(4)));
		Out("TransposeOdd(<float>, <float>) 0", Sve.TransposeOdd(Data<float>(0), Data<float>(1)));
		Out("TransposeOdd(<float>, <float>) 1", Sve.TransposeOdd(Data<float>(3), Data<float>(4)));
		Out("TransposeOdd(<int>, <int>) 0", Sve.TransposeOdd(Data<int>(0), Data<int>(1)));
		Out("TransposeOdd(<int>, <int>) 1", Sve.TransposeOdd(Data<int>(3), Data<int>(4)));
		Out("TransposeOdd(<long>, <long>) 0", Sve.TransposeOdd(Data<long>(0), Data<long>(1)));
		Out("TransposeOdd(<long>, <long>) 1", Sve.TransposeOdd(Data<long>(3), Data<long>(4)));
		Out("TransposeOdd(<sbyte>, <sbyte>) 0", Sve.TransposeOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("TransposeOdd(<sbyte>, <sbyte>) 1", Sve.TransposeOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("TransposeOdd(<short>, <short>) 0", Sve.TransposeOdd(Data<short>(0), Data<short>(1)));
		Out("TransposeOdd(<short>, <short>) 1", Sve.TransposeOdd(Data<short>(3), Data<short>(4)));
		Out("TransposeOdd(<uint>, <uint>) 0", Sve.TransposeOdd(Data<uint>(0), Data<uint>(1)));
		Out("TransposeOdd(<uint>, <uint>) 1", Sve.TransposeOdd(Data<uint>(3), Data<uint>(4)));
		Out("TransposeOdd(<ulong>, <ulong>) 0", Sve.TransposeOdd(Data<ulong>(0), Data<ulong>(1)));
		Out("TransposeOdd(<ulong>, <ulong>) 1", Sve.TransposeOdd(Data<ulong>(3), Data<ulong>(4)));
		Out("TransposeOdd(<ushort>, <ushort>) 0", Sve.TransposeOdd(Data<ushort>(0), Data<ushort>(1)));
		Out("TransposeOdd(<ushort>, <ushort>) 1", Sve.TransposeOdd(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestTrigonometricMultiplyAddCoefficient()
	{
		Out("TrigonometricMultiplyAddCoefficient(<double>, <double>, byte) 0", Sve.TrigonometricMultiplyAddCoefficient(Data<double>(0), Data<double>(1), 0));
		Out("TrigonometricMultiplyAddCoefficient(<double>, <double>, byte) 1", Sve.TrigonometricMultiplyAddCoefficient(Data<double>(3), Data<double>(4), 7));
		Out("TrigonometricMultiplyAddCoefficient(<float>, <float>, byte) 0", Sve.TrigonometricMultiplyAddCoefficient(Data<float>(0), Data<float>(1), 0));
		Out("TrigonometricMultiplyAddCoefficient(<float>, <float>, byte) 1", Sve.TrigonometricMultiplyAddCoefficient(Data<float>(3), Data<float>(4), 7));
	}

	private static void TestTrigonometricSelectCoefficient()
	{
		Out("TrigonometricSelectCoefficient(<double>, <ulong>) 0", Sve.TrigonometricSelectCoefficient(Data<double>(0), Data<ulong>(1)));
		Out("TrigonometricSelectCoefficient(<double>, <ulong>) 1", Sve.TrigonometricSelectCoefficient(Data<double>(3), Data<ulong>(4)));
		Out("TrigonometricSelectCoefficient(<float>, <uint>) 0", Sve.TrigonometricSelectCoefficient(Data<float>(0), Data<uint>(1)));
		Out("TrigonometricSelectCoefficient(<float>, <uint>) 1", Sve.TrigonometricSelectCoefficient(Data<float>(3), Data<uint>(4)));
	}

	private static void TestTrigonometricStartingValue()
	{
		Out("TrigonometricStartingValue(<double>, <ulong>) 0", Sve.TrigonometricStartingValue(Data<double>(0), Data<ulong>(1)));
		Out("TrigonometricStartingValue(<double>, <ulong>) 1", Sve.TrigonometricStartingValue(Data<double>(3), Data<ulong>(4)));
		Out("TrigonometricStartingValue(<float>, <uint>) 0", Sve.TrigonometricStartingValue(Data<float>(0), Data<uint>(1)));
		Out("TrigonometricStartingValue(<float>, <uint>) 1", Sve.TrigonometricStartingValue(Data<float>(3), Data<uint>(4)));
	}

	private static void TestUnzipEven()
	{
		Out("UnzipEven(<byte>, <byte>) 0", Sve.UnzipEven(Data<byte>(0), Data<byte>(1)));
		Out("UnzipEven(<byte>, <byte>) 1", Sve.UnzipEven(Data<byte>(3), Data<byte>(4)));
		Out("UnzipEven(<double>, <double>) 0", Sve.UnzipEven(Data<double>(0), Data<double>(1)));
		Out("UnzipEven(<double>, <double>) 1", Sve.UnzipEven(Data<double>(3), Data<double>(4)));
		Out("UnzipEven(<float>, <float>) 0", Sve.UnzipEven(Data<float>(0), Data<float>(1)));
		Out("UnzipEven(<float>, <float>) 1", Sve.UnzipEven(Data<float>(3), Data<float>(4)));
		Out("UnzipEven(<int>, <int>) 0", Sve.UnzipEven(Data<int>(0), Data<int>(1)));
		Out("UnzipEven(<int>, <int>) 1", Sve.UnzipEven(Data<int>(3), Data<int>(4)));
		Out("UnzipEven(<long>, <long>) 0", Sve.UnzipEven(Data<long>(0), Data<long>(1)));
		Out("UnzipEven(<long>, <long>) 1", Sve.UnzipEven(Data<long>(3), Data<long>(4)));
		Out("UnzipEven(<sbyte>, <sbyte>) 0", Sve.UnzipEven(Data<sbyte>(0), Data<sbyte>(1)));
		Out("UnzipEven(<sbyte>, <sbyte>) 1", Sve.UnzipEven(Data<sbyte>(3), Data<sbyte>(4)));
		Out("UnzipEven(<short>, <short>) 0", Sve.UnzipEven(Data<short>(0), Data<short>(1)));
		Out("UnzipEven(<short>, <short>) 1", Sve.UnzipEven(Data<short>(3), Data<short>(4)));
		Out("UnzipEven(<uint>, <uint>) 0", Sve.UnzipEven(Data<uint>(0), Data<uint>(1)));
		Out("UnzipEven(<uint>, <uint>) 1", Sve.UnzipEven(Data<uint>(3), Data<uint>(4)));
		Out("UnzipEven(<ulong>, <ulong>) 0", Sve.UnzipEven(Data<ulong>(0), Data<ulong>(1)));
		Out("UnzipEven(<ulong>, <ulong>) 1", Sve.UnzipEven(Data<ulong>(3), Data<ulong>(4)));
		Out("UnzipEven(<ushort>, <ushort>) 0", Sve.UnzipEven(Data<ushort>(0), Data<ushort>(1)));
		Out("UnzipEven(<ushort>, <ushort>) 1", Sve.UnzipEven(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestUnzipOdd()
	{
		Out("UnzipOdd(<byte>, <byte>) 0", Sve.UnzipOdd(Data<byte>(0), Data<byte>(1)));
		Out("UnzipOdd(<byte>, <byte>) 1", Sve.UnzipOdd(Data<byte>(3), Data<byte>(4)));
		Out("UnzipOdd(<double>, <double>) 0", Sve.UnzipOdd(Data<double>(0), Data<double>(1)));
		Out("UnzipOdd(<double>, <double>) 1", Sve.UnzipOdd(Data<double>(3), Data<double>(4)));
		Out("UnzipOdd(<float>, <float>) 0", Sve.UnzipOdd(Data<float>(0), Data<float>(1)));
		Out("UnzipOdd(<float>, <float>) 1", Sve.UnzipOdd(Data<float>(3), Data<float>(4)));
		Out("UnzipOdd(<int>, <int>) 0", Sve.UnzipOdd(Data<int>(0), Data<int>(1)));
		Out("UnzipOdd(<int>, <int>) 1", Sve.UnzipOdd(Data<int>(3), Data<int>(4)));
		Out("UnzipOdd(<long>, <long>) 0", Sve.UnzipOdd(Data<long>(0), Data<long>(1)));
		Out("UnzipOdd(<long>, <long>) 1", Sve.UnzipOdd(Data<long>(3), Data<long>(4)));
		Out("UnzipOdd(<sbyte>, <sbyte>) 0", Sve.UnzipOdd(Data<sbyte>(0), Data<sbyte>(1)));
		Out("UnzipOdd(<sbyte>, <sbyte>) 1", Sve.UnzipOdd(Data<sbyte>(3), Data<sbyte>(4)));
		Out("UnzipOdd(<short>, <short>) 0", Sve.UnzipOdd(Data<short>(0), Data<short>(1)));
		Out("UnzipOdd(<short>, <short>) 1", Sve.UnzipOdd(Data<short>(3), Data<short>(4)));
		Out("UnzipOdd(<uint>, <uint>) 0", Sve.UnzipOdd(Data<uint>(0), Data<uint>(1)));
		Out("UnzipOdd(<uint>, <uint>) 1", Sve.UnzipOdd(Data<uint>(3), Data<uint>(4)));
		Out("UnzipOdd(<ulong>, <ulong>) 0", Sve.UnzipOdd(Data<ulong>(0), Data<ulong>(1)));
		Out("UnzipOdd(<ulong>, <ulong>) 1", Sve.UnzipOdd(Data<ulong>(3), Data<ulong>(4)));
		Out("UnzipOdd(<ushort>, <ushort>) 0", Sve.UnzipOdd(Data<ushort>(0), Data<ushort>(1)));
		Out("UnzipOdd(<ushort>, <ushort>) 1", Sve.UnzipOdd(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestVectorTableLookup()
	{
		Out("VectorTableLookup(<byte>, <byte>) 0", Sve.VectorTableLookup(Data<byte>(0), Small<byte>(0)));
		Out("VectorTableLookup(<byte>, <byte>) 1", Sve.VectorTableLookup(Data<byte>(3), Small<byte>(1)));
		Out("VectorTableLookup(<double>, <ulong>) 0", Sve.VectorTableLookup(Data<double>(0), Small<ulong>(0)));
		Out("VectorTableLookup(<double>, <ulong>) 1", Sve.VectorTableLookup(Data<double>(3), Small<ulong>(1)));
		Out("VectorTableLookup(<float>, <uint>) 0", Sve.VectorTableLookup(Data<float>(0), Small<uint>(0)));
		Out("VectorTableLookup(<float>, <uint>) 1", Sve.VectorTableLookup(Data<float>(3), Small<uint>(1)));
		Out("VectorTableLookup(<int>, <uint>) 0", Sve.VectorTableLookup(Data<int>(0), Small<uint>(0)));
		Out("VectorTableLookup(<int>, <uint>) 1", Sve.VectorTableLookup(Data<int>(3), Small<uint>(1)));
		Out("VectorTableLookup(<long>, <ulong>) 0", Sve.VectorTableLookup(Data<long>(0), Small<ulong>(0)));
		Out("VectorTableLookup(<long>, <ulong>) 1", Sve.VectorTableLookup(Data<long>(3), Small<ulong>(1)));
		Out("VectorTableLookup(<sbyte>, <byte>) 0", Sve.VectorTableLookup(Data<sbyte>(0), Small<byte>(0)));
		Out("VectorTableLookup(<sbyte>, <byte>) 1", Sve.VectorTableLookup(Data<sbyte>(3), Small<byte>(1)));
		Out("VectorTableLookup(<short>, <ushort>) 0", Sve.VectorTableLookup(Data<short>(0), Small<ushort>(0)));
		Out("VectorTableLookup(<short>, <ushort>) 1", Sve.VectorTableLookup(Data<short>(3), Small<ushort>(1)));
		Out("VectorTableLookup(<uint>, <uint>) 0", Sve.VectorTableLookup(Data<uint>(0), Small<uint>(0)));
		Out("VectorTableLookup(<uint>, <uint>) 1", Sve.VectorTableLookup(Data<uint>(3), Small<uint>(1)));
		Out("VectorTableLookup(<ulong>, <ulong>) 0", Sve.VectorTableLookup(Data<ulong>(0), Small<ulong>(0)));
		Out("VectorTableLookup(<ulong>, <ulong>) 1", Sve.VectorTableLookup(Data<ulong>(3), Small<ulong>(1)));
		Out("VectorTableLookup(<ushort>, <ushort>) 0", Sve.VectorTableLookup(Data<ushort>(0), Small<ushort>(0)));
		Out("VectorTableLookup(<ushort>, <ushort>) 1", Sve.VectorTableLookup(Data<ushort>(3), Small<ushort>(1)));
	}

	private static void TestZeroExtend16()
	{
		Out("ZeroExtend16(<uint>) 0", Sve.ZeroExtend16(Data<uint>(0)));
		Out("ZeroExtend16(<uint>) 1", Sve.ZeroExtend16(Data<uint>(3)));
		Out("ZeroExtend16(<ulong>) 0", Sve.ZeroExtend16(Data<ulong>(0)));
		Out("ZeroExtend16(<ulong>) 1", Sve.ZeroExtend16(Data<ulong>(3)));
	}

	private static void TestZeroExtend32()
	{
		Out("ZeroExtend32(<ulong>) 0", Sve.ZeroExtend32(Data<ulong>(0)));
		Out("ZeroExtend32(<ulong>) 1", Sve.ZeroExtend32(Data<ulong>(3)));
	}

	private static void TestZeroExtend8()
	{
		Out("ZeroExtend8(<uint>) 0", Sve.ZeroExtend8(Data<uint>(0)));
		Out("ZeroExtend8(<uint>) 1", Sve.ZeroExtend8(Data<uint>(3)));
		Out("ZeroExtend8(<ulong>) 0", Sve.ZeroExtend8(Data<ulong>(0)));
		Out("ZeroExtend8(<ulong>) 1", Sve.ZeroExtend8(Data<ulong>(3)));
		Out("ZeroExtend8(<ushort>) 0", Sve.ZeroExtend8(Data<ushort>(0)));
		Out("ZeroExtend8(<ushort>) 1", Sve.ZeroExtend8(Data<ushort>(3)));
	}

	private static void TestZeroExtendWideningLower()
	{
		Out("ZeroExtendWideningLower(<byte>) 0", Sve.ZeroExtendWideningLower(Data<byte>(0)));
		Out("ZeroExtendWideningLower(<byte>) 1", Sve.ZeroExtendWideningLower(Data<byte>(3)));
		Out("ZeroExtendWideningLower(<uint>) 0", Sve.ZeroExtendWideningLower(Data<uint>(0)));
		Out("ZeroExtendWideningLower(<uint>) 1", Sve.ZeroExtendWideningLower(Data<uint>(3)));
		Out("ZeroExtendWideningLower(<ushort>) 0", Sve.ZeroExtendWideningLower(Data<ushort>(0)));
		Out("ZeroExtendWideningLower(<ushort>) 1", Sve.ZeroExtendWideningLower(Data<ushort>(3)));
	}

	private static void TestZeroExtendWideningUpper()
	{
		Out("ZeroExtendWideningUpper(<byte>) 0", Sve.ZeroExtendWideningUpper(Data<byte>(0)));
		Out("ZeroExtendWideningUpper(<byte>) 1", Sve.ZeroExtendWideningUpper(Data<byte>(3)));
		Out("ZeroExtendWideningUpper(<uint>) 0", Sve.ZeroExtendWideningUpper(Data<uint>(0)));
		Out("ZeroExtendWideningUpper(<uint>) 1", Sve.ZeroExtendWideningUpper(Data<uint>(3)));
		Out("ZeroExtendWideningUpper(<ushort>) 0", Sve.ZeroExtendWideningUpper(Data<ushort>(0)));
		Out("ZeroExtendWideningUpper(<ushort>) 1", Sve.ZeroExtendWideningUpper(Data<ushort>(3)));
	}

	private static void TestZipHigh()
	{
		Out("ZipHigh(<byte>, <byte>) 0", Sve.ZipHigh(Data<byte>(0), Data<byte>(1)));
		Out("ZipHigh(<byte>, <byte>) 1", Sve.ZipHigh(Data<byte>(3), Data<byte>(4)));
		Out("ZipHigh(<double>, <double>) 0", Sve.ZipHigh(Data<double>(0), Data<double>(1)));
		Out("ZipHigh(<double>, <double>) 1", Sve.ZipHigh(Data<double>(3), Data<double>(4)));
		Out("ZipHigh(<float>, <float>) 0", Sve.ZipHigh(Data<float>(0), Data<float>(1)));
		Out("ZipHigh(<float>, <float>) 1", Sve.ZipHigh(Data<float>(3), Data<float>(4)));
		Out("ZipHigh(<int>, <int>) 0", Sve.ZipHigh(Data<int>(0), Data<int>(1)));
		Out("ZipHigh(<int>, <int>) 1", Sve.ZipHigh(Data<int>(3), Data<int>(4)));
		Out("ZipHigh(<long>, <long>) 0", Sve.ZipHigh(Data<long>(0), Data<long>(1)));
		Out("ZipHigh(<long>, <long>) 1", Sve.ZipHigh(Data<long>(3), Data<long>(4)));
		Out("ZipHigh(<sbyte>, <sbyte>) 0", Sve.ZipHigh(Data<sbyte>(0), Data<sbyte>(1)));
		Out("ZipHigh(<sbyte>, <sbyte>) 1", Sve.ZipHigh(Data<sbyte>(3), Data<sbyte>(4)));
		Out("ZipHigh(<short>, <short>) 0", Sve.ZipHigh(Data<short>(0), Data<short>(1)));
		Out("ZipHigh(<short>, <short>) 1", Sve.ZipHigh(Data<short>(3), Data<short>(4)));
		Out("ZipHigh(<uint>, <uint>) 0", Sve.ZipHigh(Data<uint>(0), Data<uint>(1)));
		Out("ZipHigh(<uint>, <uint>) 1", Sve.ZipHigh(Data<uint>(3), Data<uint>(4)));
		Out("ZipHigh(<ulong>, <ulong>) 0", Sve.ZipHigh(Data<ulong>(0), Data<ulong>(1)));
		Out("ZipHigh(<ulong>, <ulong>) 1", Sve.ZipHigh(Data<ulong>(3), Data<ulong>(4)));
		Out("ZipHigh(<ushort>, <ushort>) 0", Sve.ZipHigh(Data<ushort>(0), Data<ushort>(1)));
		Out("ZipHigh(<ushort>, <ushort>) 1", Sve.ZipHigh(Data<ushort>(3), Data<ushort>(4)));
	}

	private static void TestZipLow()
	{
		Out("ZipLow(<byte>, <byte>) 0", Sve.ZipLow(Data<byte>(0), Data<byte>(1)));
		Out("ZipLow(<byte>, <byte>) 1", Sve.ZipLow(Data<byte>(3), Data<byte>(4)));
		Out("ZipLow(<double>, <double>) 0", Sve.ZipLow(Data<double>(0), Data<double>(1)));
		Out("ZipLow(<double>, <double>) 1", Sve.ZipLow(Data<double>(3), Data<double>(4)));
		Out("ZipLow(<float>, <float>) 0", Sve.ZipLow(Data<float>(0), Data<float>(1)));
		Out("ZipLow(<float>, <float>) 1", Sve.ZipLow(Data<float>(3), Data<float>(4)));
		Out("ZipLow(<int>, <int>) 0", Sve.ZipLow(Data<int>(0), Data<int>(1)));
		Out("ZipLow(<int>, <int>) 1", Sve.ZipLow(Data<int>(3), Data<int>(4)));
		Out("ZipLow(<long>, <long>) 0", Sve.ZipLow(Data<long>(0), Data<long>(1)));
		Out("ZipLow(<long>, <long>) 1", Sve.ZipLow(Data<long>(3), Data<long>(4)));
		Out("ZipLow(<sbyte>, <sbyte>) 0", Sve.ZipLow(Data<sbyte>(0), Data<sbyte>(1)));
		Out("ZipLow(<sbyte>, <sbyte>) 1", Sve.ZipLow(Data<sbyte>(3), Data<sbyte>(4)));
		Out("ZipLow(<short>, <short>) 0", Sve.ZipLow(Data<short>(0), Data<short>(1)));
		Out("ZipLow(<short>, <short>) 1", Sve.ZipLow(Data<short>(3), Data<short>(4)));
		Out("ZipLow(<uint>, <uint>) 0", Sve.ZipLow(Data<uint>(0), Data<uint>(1)));
		Out("ZipLow(<uint>, <uint>) 1", Sve.ZipLow(Data<uint>(3), Data<uint>(4)));
		Out("ZipLow(<ulong>, <ulong>) 0", Sve.ZipLow(Data<ulong>(0), Data<ulong>(1)));
		Out("ZipLow(<ulong>, <ulong>) 1", Sve.ZipLow(Data<ulong>(3), Data<ulong>(4)));
		Out("ZipLow(<ushort>, <ushort>) 0", Sve.ZipLow(Data<ushort>(0), Data<ushort>(1)));
		Out("ZipLow(<ushort>, <ushort>) 1", Sve.ZipLow(Data<ushort>(3), Data<ushort>(4)));
	}
}
