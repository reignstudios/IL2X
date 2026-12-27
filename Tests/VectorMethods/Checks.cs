using System;
using System.Numerics;
using System.Runtime.Intrinsics;

// Every method with every element type and every vector type: the plain result of all 64 test numbers first, then one
// line for each vector type that has the method.
//
// Each check is a method of its own, and the Check methods only call them in order. As one method each they were up to
// 53,000 lines of C: the Clang of Emscripten did not finish such a file for wasm, and Firefox compiles no function of
// that size as asm.js (DOCS.md, "A method that is too large for Firefox"). A check that is added gets its own method.
internal static partial class Program
{
	/// <summary>What kind of number an element is: the result has all bits set in the elements that are of the kind.</summary>
	private static void CheckKinds()
	{
		IsZeroSByte();
		IsZeroByte();
		IsZeroShort();
		IsZeroUShort();
		IsZeroInt();
		IsZeroUInt();
		IsZeroLong();
		IsZeroULong();
		IsZeroFloat();
		IsZeroDouble();
		IsPositiveSByte();
		IsPositiveByte();
		IsPositiveShort();
		IsPositiveUShort();
		IsPositiveInt();
		IsPositiveUInt();
		IsPositiveLong();
		IsPositiveULong();
		IsPositiveFloat();
		IsPositiveDouble();
		IsFiniteSByte();
		IsFiniteByte();
		IsFiniteShort();
		IsFiniteUShort();
		IsFiniteInt();
		IsFiniteUInt();
		IsFiniteLong();
		IsFiniteULong();
		IsFiniteFloat();
		IsFiniteDouble();
		IsInfinitySByte();
		IsInfinityByte();
		IsInfinityShort();
		IsInfinityUShort();
		IsInfinityInt();
		IsInfinityUInt();
		IsInfinityLong();
		IsInfinityULong();
		IsInfinityFloat();
		IsInfinityDouble();
		IsPositiveInfinitySByte();
		IsPositiveInfinityByte();
		IsPositiveInfinityShort();
		IsPositiveInfinityUShort();
		IsPositiveInfinityInt();
		IsPositiveInfinityUInt();
		IsPositiveInfinityLong();
		IsPositiveInfinityULong();
		IsPositiveInfinityFloat();
		IsPositiveInfinityDouble();
		IsNegativeInfinitySByte();
		IsNegativeInfinityByte();
		IsNegativeInfinityShort();
		IsNegativeInfinityUShort();
		IsNegativeInfinityInt();
		IsNegativeInfinityUInt();
		IsNegativeInfinityLong();
		IsNegativeInfinityULong();
		IsNegativeInfinityFloat();
		IsNegativeInfinityDouble();
		IsNormalSByte();
		IsNormalByte();
		IsNormalShort();
		IsNormalUShort();
		IsNormalInt();
		IsNormalUInt();
		IsNormalLong();
		IsNormalULong();
		IsNormalFloat();
		IsNormalDouble();
		IsSubnormalSByte();
		IsSubnormalByte();
		IsSubnormalShort();
		IsSubnormalUShort();
		IsSubnormalInt();
		IsSubnormalUInt();
		IsSubnormalLong();
		IsSubnormalULong();
		IsSubnormalFloat();
		IsSubnormalDouble();
		IsIntegerSByte();
		IsIntegerByte();
		IsIntegerShort();
		IsIntegerUShort();
		IsIntegerInt();
		IsIntegerUInt();
		IsIntegerLong();
		IsIntegerULong();
		IsIntegerFloat();
		IsIntegerDouble();
		IsEvenIntegerSByte();
		IsEvenIntegerByte();
		IsEvenIntegerShort();
		IsEvenIntegerUShort();
		IsEvenIntegerInt();
		IsEvenIntegerUInt();
		IsEvenIntegerLong();
		IsEvenIntegerULong();
		IsEvenIntegerFloat();
		IsEvenIntegerDouble();
		IsOddIntegerSByte();
		IsOddIntegerByte();
		IsOddIntegerShort();
		IsOddIntegerUShort();
		IsOddIntegerInt();
		IsOddIntegerUInt();
		IsOddIntegerLong();
		IsOddIntegerULong();
		IsOddIntegerFloat();
		IsOddIntegerDouble();
	}

	private static void IsZeroSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsZero);
		Print("IsZero<sbyte>", expected);
		Check164("IsZero<sbyte>", sbytes, expected, Vector64.IsZero);
		Check1128("IsZero<sbyte>", sbytes, expected, Vector128.IsZero);
		Check1256("IsZero<sbyte>", sbytes, expected, Vector256.IsZero);
		Check1512("IsZero<sbyte>", sbytes, expected, Vector512.IsZero);
		Check1N("IsZero<sbyte>", sbytes, expected, Vector.IsZero);
	}

	private static void IsZeroByte()
	{
		byte[] expected = Where(bytes, Plain.IsZero);
		Print("IsZero<byte>", expected);
		Check164("IsZero<byte>", bytes, expected, Vector64.IsZero);
		Check1128("IsZero<byte>", bytes, expected, Vector128.IsZero);
		Check1256("IsZero<byte>", bytes, expected, Vector256.IsZero);
		Check1512("IsZero<byte>", bytes, expected, Vector512.IsZero);
		Check1N("IsZero<byte>", bytes, expected, Vector.IsZero);
	}

	private static void IsZeroShort()
	{
		short[] expected = Where(shorts, Plain.IsZero);
		Print("IsZero<short>", expected);
		Check164("IsZero<short>", shorts, expected, Vector64.IsZero);
		Check1128("IsZero<short>", shorts, expected, Vector128.IsZero);
		Check1256("IsZero<short>", shorts, expected, Vector256.IsZero);
		Check1512("IsZero<short>", shorts, expected, Vector512.IsZero);
		Check1N("IsZero<short>", shorts, expected, Vector.IsZero);
	}

	private static void IsZeroUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsZero);
		Print("IsZero<ushort>", expected);
		Check164("IsZero<ushort>", ushorts, expected, Vector64.IsZero);
		Check1128("IsZero<ushort>", ushorts, expected, Vector128.IsZero);
		Check1256("IsZero<ushort>", ushorts, expected, Vector256.IsZero);
		Check1512("IsZero<ushort>", ushorts, expected, Vector512.IsZero);
		Check1N("IsZero<ushort>", ushorts, expected, Vector.IsZero);
	}

	private static void IsZeroInt()
	{
		int[] expected = Where(ints, Plain.IsZero);
		Print("IsZero<int>", expected);
		Check164("IsZero<int>", ints, expected, Vector64.IsZero);
		Check1128("IsZero<int>", ints, expected, Vector128.IsZero);
		Check1256("IsZero<int>", ints, expected, Vector256.IsZero);
		Check1512("IsZero<int>", ints, expected, Vector512.IsZero);
		Check1N("IsZero<int>", ints, expected, Vector.IsZero);
	}

	private static void IsZeroUInt()
	{
		uint[] expected = Where(uints, Plain.IsZero);
		Print("IsZero<uint>", expected);
		Check164("IsZero<uint>", uints, expected, Vector64.IsZero);
		Check1128("IsZero<uint>", uints, expected, Vector128.IsZero);
		Check1256("IsZero<uint>", uints, expected, Vector256.IsZero);
		Check1512("IsZero<uint>", uints, expected, Vector512.IsZero);
		Check1N("IsZero<uint>", uints, expected, Vector.IsZero);
	}

	private static void IsZeroLong()
	{
		long[] expected = Where(longs, Plain.IsZero);
		Print("IsZero<long>", expected);
		Check164("IsZero<long>", longs, expected, Vector64.IsZero);
		Check1128("IsZero<long>", longs, expected, Vector128.IsZero);
		Check1256("IsZero<long>", longs, expected, Vector256.IsZero);
		Check1512("IsZero<long>", longs, expected, Vector512.IsZero);
		Check1N("IsZero<long>", longs, expected, Vector.IsZero);
	}

	private static void IsZeroULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsZero);
		Print("IsZero<ulong>", expected);
		Check164("IsZero<ulong>", ulongs, expected, Vector64.IsZero);
		Check1128("IsZero<ulong>", ulongs, expected, Vector128.IsZero);
		Check1256("IsZero<ulong>", ulongs, expected, Vector256.IsZero);
		Check1512("IsZero<ulong>", ulongs, expected, Vector512.IsZero);
		Check1N("IsZero<ulong>", ulongs, expected, Vector.IsZero);
	}

	private static void IsZeroFloat()
	{
		float[] expected = Where(floats, Plain.IsZero);
		Print("IsZero<float>", expected);
		Check164("IsZero<float>", floats, expected, Vector64.IsZero);
		Check1128("IsZero<float>", floats, expected, Vector128.IsZero);
		Check1256("IsZero<float>", floats, expected, Vector256.IsZero);
		Check1512("IsZero<float>", floats, expected, Vector512.IsZero);
		Check1N("IsZero<float>", floats, expected, Vector.IsZero);
	}

	private static void IsZeroDouble()
	{
		double[] expected = Where(doubles, Plain.IsZero);
		Print("IsZero<double>", expected);
		Check164("IsZero<double>", doubles, expected, Vector64.IsZero);
		Check1128("IsZero<double>", doubles, expected, Vector128.IsZero);
		Check1256("IsZero<double>", doubles, expected, Vector256.IsZero);
		Check1512("IsZero<double>", doubles, expected, Vector512.IsZero);
		Check1N("IsZero<double>", doubles, expected, Vector.IsZero);
	}

	private static void IsPositiveSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsPositive);
		Print("IsPositive<sbyte>", expected);
		Check164("IsPositive<sbyte>", sbytes, expected, Vector64.IsPositive);
		Check1128("IsPositive<sbyte>", sbytes, expected, Vector128.IsPositive);
		Check1256("IsPositive<sbyte>", sbytes, expected, Vector256.IsPositive);
		Check1512("IsPositive<sbyte>", sbytes, expected, Vector512.IsPositive);
		Check1N("IsPositive<sbyte>", sbytes, expected, Vector.IsPositive);
	}

	private static void IsPositiveByte()
	{
		byte[] expected = Where(bytes, Plain.IsPositive);
		Print("IsPositive<byte>", expected);
		Check164("IsPositive<byte>", bytes, expected, Vector64.IsPositive);
		Check1128("IsPositive<byte>", bytes, expected, Vector128.IsPositive);
		Check1256("IsPositive<byte>", bytes, expected, Vector256.IsPositive);
		Check1512("IsPositive<byte>", bytes, expected, Vector512.IsPositive);
		Check1N("IsPositive<byte>", bytes, expected, Vector.IsPositive);
	}

	private static void IsPositiveShort()
	{
		short[] expected = Where(shorts, Plain.IsPositive);
		Print("IsPositive<short>", expected);
		Check164("IsPositive<short>", shorts, expected, Vector64.IsPositive);
		Check1128("IsPositive<short>", shorts, expected, Vector128.IsPositive);
		Check1256("IsPositive<short>", shorts, expected, Vector256.IsPositive);
		Check1512("IsPositive<short>", shorts, expected, Vector512.IsPositive);
		Check1N("IsPositive<short>", shorts, expected, Vector.IsPositive);
	}

	private static void IsPositiveUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsPositive);
		Print("IsPositive<ushort>", expected);
		Check164("IsPositive<ushort>", ushorts, expected, Vector64.IsPositive);
		Check1128("IsPositive<ushort>", ushorts, expected, Vector128.IsPositive);
		Check1256("IsPositive<ushort>", ushorts, expected, Vector256.IsPositive);
		Check1512("IsPositive<ushort>", ushorts, expected, Vector512.IsPositive);
		Check1N("IsPositive<ushort>", ushorts, expected, Vector.IsPositive);
	}

	private static void IsPositiveInt()
	{
		int[] expected = Where(ints, Plain.IsPositive);
		Print("IsPositive<int>", expected);
		Check164("IsPositive<int>", ints, expected, Vector64.IsPositive);
		Check1128("IsPositive<int>", ints, expected, Vector128.IsPositive);
		Check1256("IsPositive<int>", ints, expected, Vector256.IsPositive);
		Check1512("IsPositive<int>", ints, expected, Vector512.IsPositive);
		Check1N("IsPositive<int>", ints, expected, Vector.IsPositive);
	}

	private static void IsPositiveUInt()
	{
		uint[] expected = Where(uints, Plain.IsPositive);
		Print("IsPositive<uint>", expected);
		Check164("IsPositive<uint>", uints, expected, Vector64.IsPositive);
		Check1128("IsPositive<uint>", uints, expected, Vector128.IsPositive);
		Check1256("IsPositive<uint>", uints, expected, Vector256.IsPositive);
		Check1512("IsPositive<uint>", uints, expected, Vector512.IsPositive);
		Check1N("IsPositive<uint>", uints, expected, Vector.IsPositive);
	}

	private static void IsPositiveLong()
	{
		long[] expected = Where(longs, Plain.IsPositive);
		Print("IsPositive<long>", expected);
		Check164("IsPositive<long>", longs, expected, Vector64.IsPositive);
		Check1128("IsPositive<long>", longs, expected, Vector128.IsPositive);
		Check1256("IsPositive<long>", longs, expected, Vector256.IsPositive);
		Check1512("IsPositive<long>", longs, expected, Vector512.IsPositive);
		Check1N("IsPositive<long>", longs, expected, Vector.IsPositive);
	}

	private static void IsPositiveULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsPositive);
		Print("IsPositive<ulong>", expected);
		Check164("IsPositive<ulong>", ulongs, expected, Vector64.IsPositive);
		Check1128("IsPositive<ulong>", ulongs, expected, Vector128.IsPositive);
		Check1256("IsPositive<ulong>", ulongs, expected, Vector256.IsPositive);
		Check1512("IsPositive<ulong>", ulongs, expected, Vector512.IsPositive);
		Check1N("IsPositive<ulong>", ulongs, expected, Vector.IsPositive);
	}

	private static void IsPositiveFloat()
	{
		float[] expected = Where(floats, Plain.IsPositive);
		Print("IsPositive<float>", expected);
		Check164("IsPositive<float>", floats, expected, Vector64.IsPositive);
		Check1128("IsPositive<float>", floats, expected, Vector128.IsPositive);
		Check1256("IsPositive<float>", floats, expected, Vector256.IsPositive);
		Check1512("IsPositive<float>", floats, expected, Vector512.IsPositive);
		Check1N("IsPositive<float>", floats, expected, Vector.IsPositive);
	}

	private static void IsPositiveDouble()
	{
		double[] expected = Where(doubles, Plain.IsPositive);
		Print("IsPositive<double>", expected);
		Check164("IsPositive<double>", doubles, expected, Vector64.IsPositive);
		Check1128("IsPositive<double>", doubles, expected, Vector128.IsPositive);
		Check1256("IsPositive<double>", doubles, expected, Vector256.IsPositive);
		Check1512("IsPositive<double>", doubles, expected, Vector512.IsPositive);
		Check1N("IsPositive<double>", doubles, expected, Vector.IsPositive);
	}

	private static void IsFiniteSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsFinite);
		Print("IsFinite<sbyte>", expected);
		Check164("IsFinite<sbyte>", sbytes, expected, Vector64.IsFinite);
		Check1128("IsFinite<sbyte>", sbytes, expected, Vector128.IsFinite);
		Check1256("IsFinite<sbyte>", sbytes, expected, Vector256.IsFinite);
		Check1512("IsFinite<sbyte>", sbytes, expected, Vector512.IsFinite);
		Check1N("IsFinite<sbyte>", sbytes, expected, Vector.IsFinite);
	}

	private static void IsFiniteByte()
	{
		byte[] expected = Where(bytes, Plain.IsFinite);
		Print("IsFinite<byte>", expected);
		Check164("IsFinite<byte>", bytes, expected, Vector64.IsFinite);
		Check1128("IsFinite<byte>", bytes, expected, Vector128.IsFinite);
		Check1256("IsFinite<byte>", bytes, expected, Vector256.IsFinite);
		Check1512("IsFinite<byte>", bytes, expected, Vector512.IsFinite);
		Check1N("IsFinite<byte>", bytes, expected, Vector.IsFinite);
	}

	private static void IsFiniteShort()
	{
		short[] expected = Where(shorts, Plain.IsFinite);
		Print("IsFinite<short>", expected);
		Check164("IsFinite<short>", shorts, expected, Vector64.IsFinite);
		Check1128("IsFinite<short>", shorts, expected, Vector128.IsFinite);
		Check1256("IsFinite<short>", shorts, expected, Vector256.IsFinite);
		Check1512("IsFinite<short>", shorts, expected, Vector512.IsFinite);
		Check1N("IsFinite<short>", shorts, expected, Vector.IsFinite);
	}

	private static void IsFiniteUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsFinite);
		Print("IsFinite<ushort>", expected);
		Check164("IsFinite<ushort>", ushorts, expected, Vector64.IsFinite);
		Check1128("IsFinite<ushort>", ushorts, expected, Vector128.IsFinite);
		Check1256("IsFinite<ushort>", ushorts, expected, Vector256.IsFinite);
		Check1512("IsFinite<ushort>", ushorts, expected, Vector512.IsFinite);
		Check1N("IsFinite<ushort>", ushorts, expected, Vector.IsFinite);
	}

	private static void IsFiniteInt()
	{
		int[] expected = Where(ints, Plain.IsFinite);
		Print("IsFinite<int>", expected);
		Check164("IsFinite<int>", ints, expected, Vector64.IsFinite);
		Check1128("IsFinite<int>", ints, expected, Vector128.IsFinite);
		Check1256("IsFinite<int>", ints, expected, Vector256.IsFinite);
		Check1512("IsFinite<int>", ints, expected, Vector512.IsFinite);
		Check1N("IsFinite<int>", ints, expected, Vector.IsFinite);
	}

	private static void IsFiniteUInt()
	{
		uint[] expected = Where(uints, Plain.IsFinite);
		Print("IsFinite<uint>", expected);
		Check164("IsFinite<uint>", uints, expected, Vector64.IsFinite);
		Check1128("IsFinite<uint>", uints, expected, Vector128.IsFinite);
		Check1256("IsFinite<uint>", uints, expected, Vector256.IsFinite);
		Check1512("IsFinite<uint>", uints, expected, Vector512.IsFinite);
		Check1N("IsFinite<uint>", uints, expected, Vector.IsFinite);
	}

	private static void IsFiniteLong()
	{
		long[] expected = Where(longs, Plain.IsFinite);
		Print("IsFinite<long>", expected);
		Check164("IsFinite<long>", longs, expected, Vector64.IsFinite);
		Check1128("IsFinite<long>", longs, expected, Vector128.IsFinite);
		Check1256("IsFinite<long>", longs, expected, Vector256.IsFinite);
		Check1512("IsFinite<long>", longs, expected, Vector512.IsFinite);
		Check1N("IsFinite<long>", longs, expected, Vector.IsFinite);
	}

	private static void IsFiniteULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsFinite);
		Print("IsFinite<ulong>", expected);
		Check164("IsFinite<ulong>", ulongs, expected, Vector64.IsFinite);
		Check1128("IsFinite<ulong>", ulongs, expected, Vector128.IsFinite);
		Check1256("IsFinite<ulong>", ulongs, expected, Vector256.IsFinite);
		Check1512("IsFinite<ulong>", ulongs, expected, Vector512.IsFinite);
		Check1N("IsFinite<ulong>", ulongs, expected, Vector.IsFinite);
	}

	private static void IsFiniteFloat()
	{
		float[] expected = Where(floats, Plain.IsFinite);
		Print("IsFinite<float>", expected);
		Check164("IsFinite<float>", floats, expected, Vector64.IsFinite);
		Check1128("IsFinite<float>", floats, expected, Vector128.IsFinite);
		Check1256("IsFinite<float>", floats, expected, Vector256.IsFinite);
		Check1512("IsFinite<float>", floats, expected, Vector512.IsFinite);
		Check1N("IsFinite<float>", floats, expected, Vector.IsFinite);
	}

	private static void IsFiniteDouble()
	{
		double[] expected = Where(doubles, Plain.IsFinite);
		Print("IsFinite<double>", expected);
		Check164("IsFinite<double>", doubles, expected, Vector64.IsFinite);
		Check1128("IsFinite<double>", doubles, expected, Vector128.IsFinite);
		Check1256("IsFinite<double>", doubles, expected, Vector256.IsFinite);
		Check1512("IsFinite<double>", doubles, expected, Vector512.IsFinite);
		Check1N("IsFinite<double>", doubles, expected, Vector.IsFinite);
	}

	private static void IsInfinitySByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsInfinity);
		Print("IsInfinity<sbyte>", expected);
		Check164("IsInfinity<sbyte>", sbytes, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<sbyte>", sbytes, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<sbyte>", sbytes, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<sbyte>", sbytes, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<sbyte>", sbytes, expected, Vector.IsInfinity);
	}

	private static void IsInfinityByte()
	{
		byte[] expected = Where(bytes, Plain.IsInfinity);
		Print("IsInfinity<byte>", expected);
		Check164("IsInfinity<byte>", bytes, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<byte>", bytes, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<byte>", bytes, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<byte>", bytes, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<byte>", bytes, expected, Vector.IsInfinity);
	}

	private static void IsInfinityShort()
	{
		short[] expected = Where(shorts, Plain.IsInfinity);
		Print("IsInfinity<short>", expected);
		Check164("IsInfinity<short>", shorts, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<short>", shorts, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<short>", shorts, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<short>", shorts, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<short>", shorts, expected, Vector.IsInfinity);
	}

	private static void IsInfinityUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsInfinity);
		Print("IsInfinity<ushort>", expected);
		Check164("IsInfinity<ushort>", ushorts, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<ushort>", ushorts, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<ushort>", ushorts, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<ushort>", ushorts, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<ushort>", ushorts, expected, Vector.IsInfinity);
	}

	private static void IsInfinityInt()
	{
		int[] expected = Where(ints, Plain.IsInfinity);
		Print("IsInfinity<int>", expected);
		Check164("IsInfinity<int>", ints, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<int>", ints, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<int>", ints, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<int>", ints, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<int>", ints, expected, Vector.IsInfinity);
	}

	private static void IsInfinityUInt()
	{
		uint[] expected = Where(uints, Plain.IsInfinity);
		Print("IsInfinity<uint>", expected);
		Check164("IsInfinity<uint>", uints, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<uint>", uints, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<uint>", uints, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<uint>", uints, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<uint>", uints, expected, Vector.IsInfinity);
	}

	private static void IsInfinityLong()
	{
		long[] expected = Where(longs, Plain.IsInfinity);
		Print("IsInfinity<long>", expected);
		Check164("IsInfinity<long>", longs, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<long>", longs, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<long>", longs, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<long>", longs, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<long>", longs, expected, Vector.IsInfinity);
	}

	private static void IsInfinityULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsInfinity);
		Print("IsInfinity<ulong>", expected);
		Check164("IsInfinity<ulong>", ulongs, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<ulong>", ulongs, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<ulong>", ulongs, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<ulong>", ulongs, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<ulong>", ulongs, expected, Vector.IsInfinity);
	}

	private static void IsInfinityFloat()
	{
		float[] expected = Where(floats, Plain.IsInfinity);
		Print("IsInfinity<float>", expected);
		Check164("IsInfinity<float>", floats, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<float>", floats, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<float>", floats, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<float>", floats, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<float>", floats, expected, Vector.IsInfinity);
	}

	private static void IsInfinityDouble()
	{
		double[] expected = Where(doubles, Plain.IsInfinity);
		Print("IsInfinity<double>", expected);
		Check164("IsInfinity<double>", doubles, expected, Vector64.IsInfinity);
		Check1128("IsInfinity<double>", doubles, expected, Vector128.IsInfinity);
		Check1256("IsInfinity<double>", doubles, expected, Vector256.IsInfinity);
		Check1512("IsInfinity<double>", doubles, expected, Vector512.IsInfinity);
		Check1N("IsInfinity<double>", doubles, expected, Vector.IsInfinity);
	}

	private static void IsPositiveInfinitySByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<sbyte>", expected);
		Check164("IsPositiveInfinity<sbyte>", sbytes, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<sbyte>", sbytes, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<sbyte>", sbytes, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<sbyte>", sbytes, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<sbyte>", sbytes, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityByte()
	{
		byte[] expected = Where(bytes, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<byte>", expected);
		Check164("IsPositiveInfinity<byte>", bytes, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<byte>", bytes, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<byte>", bytes, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<byte>", bytes, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<byte>", bytes, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityShort()
	{
		short[] expected = Where(shorts, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<short>", expected);
		Check164("IsPositiveInfinity<short>", shorts, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<short>", shorts, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<short>", shorts, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<short>", shorts, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<short>", shorts, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<ushort>", expected);
		Check164("IsPositiveInfinity<ushort>", ushorts, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<ushort>", ushorts, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<ushort>", ushorts, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<ushort>", ushorts, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<ushort>", ushorts, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityInt()
	{
		int[] expected = Where(ints, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<int>", expected);
		Check164("IsPositiveInfinity<int>", ints, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<int>", ints, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<int>", ints, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<int>", ints, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<int>", ints, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityUInt()
	{
		uint[] expected = Where(uints, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<uint>", expected);
		Check164("IsPositiveInfinity<uint>", uints, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<uint>", uints, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<uint>", uints, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<uint>", uints, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<uint>", uints, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityLong()
	{
		long[] expected = Where(longs, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<long>", expected);
		Check164("IsPositiveInfinity<long>", longs, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<long>", longs, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<long>", longs, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<long>", longs, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<long>", longs, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<ulong>", expected);
		Check164("IsPositiveInfinity<ulong>", ulongs, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<ulong>", ulongs, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<ulong>", ulongs, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<ulong>", ulongs, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<ulong>", ulongs, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityFloat()
	{
		float[] expected = Where(floats, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<float>", expected);
		Check164("IsPositiveInfinity<float>", floats, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<float>", floats, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<float>", floats, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<float>", floats, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<float>", floats, expected, Vector.IsPositiveInfinity);
	}

	private static void IsPositiveInfinityDouble()
	{
		double[] expected = Where(doubles, Plain.IsPositiveInfinity);
		Print("IsPositiveInfinity<double>", expected);
		Check164("IsPositiveInfinity<double>", doubles, expected, Vector64.IsPositiveInfinity);
		Check1128("IsPositiveInfinity<double>", doubles, expected, Vector128.IsPositiveInfinity);
		Check1256("IsPositiveInfinity<double>", doubles, expected, Vector256.IsPositiveInfinity);
		Check1512("IsPositiveInfinity<double>", doubles, expected, Vector512.IsPositiveInfinity);
		Check1N("IsPositiveInfinity<double>", doubles, expected, Vector.IsPositiveInfinity);
	}

	private static void IsNegativeInfinitySByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<sbyte>", expected);
		Check164("IsNegativeInfinity<sbyte>", sbytes, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<sbyte>", sbytes, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<sbyte>", sbytes, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<sbyte>", sbytes, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<sbyte>", sbytes, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityByte()
	{
		byte[] expected = Where(bytes, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<byte>", expected);
		Check164("IsNegativeInfinity<byte>", bytes, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<byte>", bytes, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<byte>", bytes, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<byte>", bytes, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<byte>", bytes, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityShort()
	{
		short[] expected = Where(shorts, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<short>", expected);
		Check164("IsNegativeInfinity<short>", shorts, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<short>", shorts, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<short>", shorts, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<short>", shorts, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<short>", shorts, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<ushort>", expected);
		Check164("IsNegativeInfinity<ushort>", ushorts, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<ushort>", ushorts, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<ushort>", ushorts, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<ushort>", ushorts, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<ushort>", ushorts, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityInt()
	{
		int[] expected = Where(ints, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<int>", expected);
		Check164("IsNegativeInfinity<int>", ints, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<int>", ints, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<int>", ints, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<int>", ints, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<int>", ints, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityUInt()
	{
		uint[] expected = Where(uints, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<uint>", expected);
		Check164("IsNegativeInfinity<uint>", uints, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<uint>", uints, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<uint>", uints, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<uint>", uints, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<uint>", uints, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityLong()
	{
		long[] expected = Where(longs, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<long>", expected);
		Check164("IsNegativeInfinity<long>", longs, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<long>", longs, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<long>", longs, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<long>", longs, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<long>", longs, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<ulong>", expected);
		Check164("IsNegativeInfinity<ulong>", ulongs, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<ulong>", ulongs, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<ulong>", ulongs, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<ulong>", ulongs, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<ulong>", ulongs, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityFloat()
	{
		float[] expected = Where(floats, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<float>", expected);
		Check164("IsNegativeInfinity<float>", floats, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<float>", floats, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<float>", floats, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<float>", floats, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<float>", floats, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNegativeInfinityDouble()
	{
		double[] expected = Where(doubles, Plain.IsNegativeInfinity);
		Print("IsNegativeInfinity<double>", expected);
		Check164("IsNegativeInfinity<double>", doubles, expected, Vector64.IsNegativeInfinity);
		Check1128("IsNegativeInfinity<double>", doubles, expected, Vector128.IsNegativeInfinity);
		Check1256("IsNegativeInfinity<double>", doubles, expected, Vector256.IsNegativeInfinity);
		Check1512("IsNegativeInfinity<double>", doubles, expected, Vector512.IsNegativeInfinity);
		Check1N("IsNegativeInfinity<double>", doubles, expected, Vector.IsNegativeInfinity);
	}

	private static void IsNormalSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsNormal);
		Print("IsNormal<sbyte>", expected);
		Check164("IsNormal<sbyte>", sbytes, expected, Vector64.IsNormal);
		Check1128("IsNormal<sbyte>", sbytes, expected, Vector128.IsNormal);
		Check1256("IsNormal<sbyte>", sbytes, expected, Vector256.IsNormal);
		Check1512("IsNormal<sbyte>", sbytes, expected, Vector512.IsNormal);
		Check1N("IsNormal<sbyte>", sbytes, expected, Vector.IsNormal);
	}

	private static void IsNormalByte()
	{
		byte[] expected = Where(bytes, Plain.IsNormal);
		Print("IsNormal<byte>", expected);
		Check164("IsNormal<byte>", bytes, expected, Vector64.IsNormal);
		Check1128("IsNormal<byte>", bytes, expected, Vector128.IsNormal);
		Check1256("IsNormal<byte>", bytes, expected, Vector256.IsNormal);
		Check1512("IsNormal<byte>", bytes, expected, Vector512.IsNormal);
		Check1N("IsNormal<byte>", bytes, expected, Vector.IsNormal);
	}

	private static void IsNormalShort()
	{
		short[] expected = Where(shorts, Plain.IsNormal);
		Print("IsNormal<short>", expected);
		Check164("IsNormal<short>", shorts, expected, Vector64.IsNormal);
		Check1128("IsNormal<short>", shorts, expected, Vector128.IsNormal);
		Check1256("IsNormal<short>", shorts, expected, Vector256.IsNormal);
		Check1512("IsNormal<short>", shorts, expected, Vector512.IsNormal);
		Check1N("IsNormal<short>", shorts, expected, Vector.IsNormal);
	}

	private static void IsNormalUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsNormal);
		Print("IsNormal<ushort>", expected);
		Check164("IsNormal<ushort>", ushorts, expected, Vector64.IsNormal);
		Check1128("IsNormal<ushort>", ushorts, expected, Vector128.IsNormal);
		Check1256("IsNormal<ushort>", ushorts, expected, Vector256.IsNormal);
		Check1512("IsNormal<ushort>", ushorts, expected, Vector512.IsNormal);
		Check1N("IsNormal<ushort>", ushorts, expected, Vector.IsNormal);
	}

	private static void IsNormalInt()
	{
		int[] expected = Where(ints, Plain.IsNormal);
		Print("IsNormal<int>", expected);
		Check164("IsNormal<int>", ints, expected, Vector64.IsNormal);
		Check1128("IsNormal<int>", ints, expected, Vector128.IsNormal);
		Check1256("IsNormal<int>", ints, expected, Vector256.IsNormal);
		Check1512("IsNormal<int>", ints, expected, Vector512.IsNormal);
		Check1N("IsNormal<int>", ints, expected, Vector.IsNormal);
	}

	private static void IsNormalUInt()
	{
		uint[] expected = Where(uints, Plain.IsNormal);
		Print("IsNormal<uint>", expected);
		Check164("IsNormal<uint>", uints, expected, Vector64.IsNormal);
		Check1128("IsNormal<uint>", uints, expected, Vector128.IsNormal);
		Check1256("IsNormal<uint>", uints, expected, Vector256.IsNormal);
		Check1512("IsNormal<uint>", uints, expected, Vector512.IsNormal);
		Check1N("IsNormal<uint>", uints, expected, Vector.IsNormal);
	}

	private static void IsNormalLong()
	{
		long[] expected = Where(longs, Plain.IsNormal);
		Print("IsNormal<long>", expected);
		Check164("IsNormal<long>", longs, expected, Vector64.IsNormal);
		Check1128("IsNormal<long>", longs, expected, Vector128.IsNormal);
		Check1256("IsNormal<long>", longs, expected, Vector256.IsNormal);
		Check1512("IsNormal<long>", longs, expected, Vector512.IsNormal);
		Check1N("IsNormal<long>", longs, expected, Vector.IsNormal);
	}

	private static void IsNormalULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsNormal);
		Print("IsNormal<ulong>", expected);
		Check164("IsNormal<ulong>", ulongs, expected, Vector64.IsNormal);
		Check1128("IsNormal<ulong>", ulongs, expected, Vector128.IsNormal);
		Check1256("IsNormal<ulong>", ulongs, expected, Vector256.IsNormal);
		Check1512("IsNormal<ulong>", ulongs, expected, Vector512.IsNormal);
		Check1N("IsNormal<ulong>", ulongs, expected, Vector.IsNormal);
	}

	private static void IsNormalFloat()
	{
		float[] expected = Where(floats, Plain.IsNormal);
		Print("IsNormal<float>", expected);
		Check164("IsNormal<float>", floats, expected, Vector64.IsNormal);
		Check1128("IsNormal<float>", floats, expected, Vector128.IsNormal);
		Check1256("IsNormal<float>", floats, expected, Vector256.IsNormal);
		Check1512("IsNormal<float>", floats, expected, Vector512.IsNormal);
		Check1N("IsNormal<float>", floats, expected, Vector.IsNormal);
	}

	private static void IsNormalDouble()
	{
		double[] expected = Where(doubles, Plain.IsNormal);
		Print("IsNormal<double>", expected);
		Check164("IsNormal<double>", doubles, expected, Vector64.IsNormal);
		Check1128("IsNormal<double>", doubles, expected, Vector128.IsNormal);
		Check1256("IsNormal<double>", doubles, expected, Vector256.IsNormal);
		Check1512("IsNormal<double>", doubles, expected, Vector512.IsNormal);
		Check1N("IsNormal<double>", doubles, expected, Vector.IsNormal);
	}

	private static void IsSubnormalSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsSubnormal);
		Print("IsSubnormal<sbyte>", expected);
		Check164("IsSubnormal<sbyte>", sbytes, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<sbyte>", sbytes, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<sbyte>", sbytes, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<sbyte>", sbytes, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<sbyte>", sbytes, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalByte()
	{
		byte[] expected = Where(bytes, Plain.IsSubnormal);
		Print("IsSubnormal<byte>", expected);
		Check164("IsSubnormal<byte>", bytes, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<byte>", bytes, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<byte>", bytes, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<byte>", bytes, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<byte>", bytes, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalShort()
	{
		short[] expected = Where(shorts, Plain.IsSubnormal);
		Print("IsSubnormal<short>", expected);
		Check164("IsSubnormal<short>", shorts, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<short>", shorts, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<short>", shorts, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<short>", shorts, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<short>", shorts, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsSubnormal);
		Print("IsSubnormal<ushort>", expected);
		Check164("IsSubnormal<ushort>", ushorts, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<ushort>", ushorts, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<ushort>", ushorts, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<ushort>", ushorts, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<ushort>", ushorts, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalInt()
	{
		int[] expected = Where(ints, Plain.IsSubnormal);
		Print("IsSubnormal<int>", expected);
		Check164("IsSubnormal<int>", ints, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<int>", ints, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<int>", ints, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<int>", ints, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<int>", ints, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalUInt()
	{
		uint[] expected = Where(uints, Plain.IsSubnormal);
		Print("IsSubnormal<uint>", expected);
		Check164("IsSubnormal<uint>", uints, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<uint>", uints, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<uint>", uints, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<uint>", uints, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<uint>", uints, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalLong()
	{
		long[] expected = Where(longs, Plain.IsSubnormal);
		Print("IsSubnormal<long>", expected);
		Check164("IsSubnormal<long>", longs, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<long>", longs, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<long>", longs, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<long>", longs, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<long>", longs, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsSubnormal);
		Print("IsSubnormal<ulong>", expected);
		Check164("IsSubnormal<ulong>", ulongs, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<ulong>", ulongs, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<ulong>", ulongs, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<ulong>", ulongs, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<ulong>", ulongs, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalFloat()
	{
		float[] expected = Where(floats, Plain.IsSubnormal);
		Print("IsSubnormal<float>", expected);
		Check164("IsSubnormal<float>", floats, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<float>", floats, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<float>", floats, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<float>", floats, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<float>", floats, expected, Vector.IsSubnormal);
	}

	private static void IsSubnormalDouble()
	{
		double[] expected = Where(doubles, Plain.IsSubnormal);
		Print("IsSubnormal<double>", expected);
		Check164("IsSubnormal<double>", doubles, expected, Vector64.IsSubnormal);
		Check1128("IsSubnormal<double>", doubles, expected, Vector128.IsSubnormal);
		Check1256("IsSubnormal<double>", doubles, expected, Vector256.IsSubnormal);
		Check1512("IsSubnormal<double>", doubles, expected, Vector512.IsSubnormal);
		Check1N("IsSubnormal<double>", doubles, expected, Vector.IsSubnormal);
	}

	private static void IsIntegerSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsInteger);
		Print("IsInteger<sbyte>", expected);
		Check164("IsInteger<sbyte>", sbytes, expected, Vector64.IsInteger);
		Check1128("IsInteger<sbyte>", sbytes, expected, Vector128.IsInteger);
		Check1256("IsInteger<sbyte>", sbytes, expected, Vector256.IsInteger);
		Check1512("IsInteger<sbyte>", sbytes, expected, Vector512.IsInteger);
		Check1N("IsInteger<sbyte>", sbytes, expected, Vector.IsInteger);
	}

	private static void IsIntegerByte()
	{
		byte[] expected = Where(bytes, Plain.IsInteger);
		Print("IsInteger<byte>", expected);
		Check164("IsInteger<byte>", bytes, expected, Vector64.IsInteger);
		Check1128("IsInteger<byte>", bytes, expected, Vector128.IsInteger);
		Check1256("IsInteger<byte>", bytes, expected, Vector256.IsInteger);
		Check1512("IsInteger<byte>", bytes, expected, Vector512.IsInteger);
		Check1N("IsInteger<byte>", bytes, expected, Vector.IsInteger);
	}

	private static void IsIntegerShort()
	{
		short[] expected = Where(shorts, Plain.IsInteger);
		Print("IsInteger<short>", expected);
		Check164("IsInteger<short>", shorts, expected, Vector64.IsInteger);
		Check1128("IsInteger<short>", shorts, expected, Vector128.IsInteger);
		Check1256("IsInteger<short>", shorts, expected, Vector256.IsInteger);
		Check1512("IsInteger<short>", shorts, expected, Vector512.IsInteger);
		Check1N("IsInteger<short>", shorts, expected, Vector.IsInteger);
	}

	private static void IsIntegerUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsInteger);
		Print("IsInteger<ushort>", expected);
		Check164("IsInteger<ushort>", ushorts, expected, Vector64.IsInteger);
		Check1128("IsInteger<ushort>", ushorts, expected, Vector128.IsInteger);
		Check1256("IsInteger<ushort>", ushorts, expected, Vector256.IsInteger);
		Check1512("IsInteger<ushort>", ushorts, expected, Vector512.IsInteger);
		Check1N("IsInteger<ushort>", ushorts, expected, Vector.IsInteger);
	}

	private static void IsIntegerInt()
	{
		int[] expected = Where(ints, Plain.IsInteger);
		Print("IsInteger<int>", expected);
		Check164("IsInteger<int>", ints, expected, Vector64.IsInteger);
		Check1128("IsInteger<int>", ints, expected, Vector128.IsInteger);
		Check1256("IsInteger<int>", ints, expected, Vector256.IsInteger);
		Check1512("IsInteger<int>", ints, expected, Vector512.IsInteger);
		Check1N("IsInteger<int>", ints, expected, Vector.IsInteger);
	}

	private static void IsIntegerUInt()
	{
		uint[] expected = Where(uints, Plain.IsInteger);
		Print("IsInteger<uint>", expected);
		Check164("IsInteger<uint>", uints, expected, Vector64.IsInteger);
		Check1128("IsInteger<uint>", uints, expected, Vector128.IsInteger);
		Check1256("IsInteger<uint>", uints, expected, Vector256.IsInteger);
		Check1512("IsInteger<uint>", uints, expected, Vector512.IsInteger);
		Check1N("IsInteger<uint>", uints, expected, Vector.IsInteger);
	}

	private static void IsIntegerLong()
	{
		long[] expected = Where(longs, Plain.IsInteger);
		Print("IsInteger<long>", expected);
		Check164("IsInteger<long>", longs, expected, Vector64.IsInteger);
		Check1128("IsInteger<long>", longs, expected, Vector128.IsInteger);
		Check1256("IsInteger<long>", longs, expected, Vector256.IsInteger);
		Check1512("IsInteger<long>", longs, expected, Vector512.IsInteger);
		Check1N("IsInteger<long>", longs, expected, Vector.IsInteger);
	}

	private static void IsIntegerULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsInteger);
		Print("IsInteger<ulong>", expected);
		Check164("IsInteger<ulong>", ulongs, expected, Vector64.IsInteger);
		Check1128("IsInteger<ulong>", ulongs, expected, Vector128.IsInteger);
		Check1256("IsInteger<ulong>", ulongs, expected, Vector256.IsInteger);
		Check1512("IsInteger<ulong>", ulongs, expected, Vector512.IsInteger);
		Check1N("IsInteger<ulong>", ulongs, expected, Vector.IsInteger);
	}

	private static void IsIntegerFloat()
	{
		float[] expected = Where(floats, Plain.IsInteger);
		Print("IsInteger<float>", expected);
		Check164("IsInteger<float>", floats, expected, Vector64.IsInteger);
		Check1128("IsInteger<float>", floats, expected, Vector128.IsInteger);
		Check1256("IsInteger<float>", floats, expected, Vector256.IsInteger);
		Check1512("IsInteger<float>", floats, expected, Vector512.IsInteger);
		Check1N("IsInteger<float>", floats, expected, Vector.IsInteger);
	}

	private static void IsIntegerDouble()
	{
		double[] expected = Where(doubles, Plain.IsInteger);
		Print("IsInteger<double>", expected);
		Check164("IsInteger<double>", doubles, expected, Vector64.IsInteger);
		Check1128("IsInteger<double>", doubles, expected, Vector128.IsInteger);
		Check1256("IsInteger<double>", doubles, expected, Vector256.IsInteger);
		Check1512("IsInteger<double>", doubles, expected, Vector512.IsInteger);
		Check1N("IsInteger<double>", doubles, expected, Vector.IsInteger);
	}

	private static void IsEvenIntegerSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsEvenInteger);
		Print("IsEvenInteger<sbyte>", expected);
		Check164("IsEvenInteger<sbyte>", sbytes, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<sbyte>", sbytes, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<sbyte>", sbytes, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<sbyte>", sbytes, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<sbyte>", sbytes, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerByte()
	{
		byte[] expected = Where(bytes, Plain.IsEvenInteger);
		Print("IsEvenInteger<byte>", expected);
		Check164("IsEvenInteger<byte>", bytes, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<byte>", bytes, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<byte>", bytes, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<byte>", bytes, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<byte>", bytes, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerShort()
	{
		short[] expected = Where(shorts, Plain.IsEvenInteger);
		Print("IsEvenInteger<short>", expected);
		Check164("IsEvenInteger<short>", shorts, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<short>", shorts, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<short>", shorts, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<short>", shorts, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<short>", shorts, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsEvenInteger);
		Print("IsEvenInteger<ushort>", expected);
		Check164("IsEvenInteger<ushort>", ushorts, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<ushort>", ushorts, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<ushort>", ushorts, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<ushort>", ushorts, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<ushort>", ushorts, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerInt()
	{
		int[] expected = Where(ints, Plain.IsEvenInteger);
		Print("IsEvenInteger<int>", expected);
		Check164("IsEvenInteger<int>", ints, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<int>", ints, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<int>", ints, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<int>", ints, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<int>", ints, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerUInt()
	{
		uint[] expected = Where(uints, Plain.IsEvenInteger);
		Print("IsEvenInteger<uint>", expected);
		Check164("IsEvenInteger<uint>", uints, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<uint>", uints, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<uint>", uints, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<uint>", uints, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<uint>", uints, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerLong()
	{
		long[] expected = Where(longs, Plain.IsEvenInteger);
		Print("IsEvenInteger<long>", expected);
		Check164("IsEvenInteger<long>", longs, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<long>", longs, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<long>", longs, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<long>", longs, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<long>", longs, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsEvenInteger);
		Print("IsEvenInteger<ulong>", expected);
		Check164("IsEvenInteger<ulong>", ulongs, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<ulong>", ulongs, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<ulong>", ulongs, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<ulong>", ulongs, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<ulong>", ulongs, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerFloat()
	{
		float[] expected = Where(floats, Plain.IsEvenInteger);
		Print("IsEvenInteger<float>", expected);
		Check164("IsEvenInteger<float>", floats, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<float>", floats, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<float>", floats, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<float>", floats, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<float>", floats, expected, Vector.IsEvenInteger);
	}

	private static void IsEvenIntegerDouble()
	{
		double[] expected = Where(doubles, Plain.IsEvenInteger);
		Print("IsEvenInteger<double>", expected);
		Check164("IsEvenInteger<double>", doubles, expected, Vector64.IsEvenInteger);
		Check1128("IsEvenInteger<double>", doubles, expected, Vector128.IsEvenInteger);
		Check1256("IsEvenInteger<double>", doubles, expected, Vector256.IsEvenInteger);
		Check1512("IsEvenInteger<double>", doubles, expected, Vector512.IsEvenInteger);
		Check1N("IsEvenInteger<double>", doubles, expected, Vector.IsEvenInteger);
	}

	private static void IsOddIntegerSByte()
	{
		sbyte[] expected = Where(sbytes, Plain.IsOddInteger);
		Print("IsOddInteger<sbyte>", expected);
		Check164("IsOddInteger<sbyte>", sbytes, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<sbyte>", sbytes, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<sbyte>", sbytes, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<sbyte>", sbytes, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<sbyte>", sbytes, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerByte()
	{
		byte[] expected = Where(bytes, Plain.IsOddInteger);
		Print("IsOddInteger<byte>", expected);
		Check164("IsOddInteger<byte>", bytes, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<byte>", bytes, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<byte>", bytes, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<byte>", bytes, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<byte>", bytes, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerShort()
	{
		short[] expected = Where(shorts, Plain.IsOddInteger);
		Print("IsOddInteger<short>", expected);
		Check164("IsOddInteger<short>", shorts, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<short>", shorts, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<short>", shorts, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<short>", shorts, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<short>", shorts, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerUShort()
	{
		ushort[] expected = Where(ushorts, Plain.IsOddInteger);
		Print("IsOddInteger<ushort>", expected);
		Check164("IsOddInteger<ushort>", ushorts, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<ushort>", ushorts, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<ushort>", ushorts, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<ushort>", ushorts, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<ushort>", ushorts, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerInt()
	{
		int[] expected = Where(ints, Plain.IsOddInteger);
		Print("IsOddInteger<int>", expected);
		Check164("IsOddInteger<int>", ints, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<int>", ints, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<int>", ints, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<int>", ints, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<int>", ints, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerUInt()
	{
		uint[] expected = Where(uints, Plain.IsOddInteger);
		Print("IsOddInteger<uint>", expected);
		Check164("IsOddInteger<uint>", uints, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<uint>", uints, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<uint>", uints, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<uint>", uints, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<uint>", uints, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerLong()
	{
		long[] expected = Where(longs, Plain.IsOddInteger);
		Print("IsOddInteger<long>", expected);
		Check164("IsOddInteger<long>", longs, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<long>", longs, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<long>", longs, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<long>", longs, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<long>", longs, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerULong()
	{
		ulong[] expected = Where(ulongs, Plain.IsOddInteger);
		Print("IsOddInteger<ulong>", expected);
		Check164("IsOddInteger<ulong>", ulongs, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<ulong>", ulongs, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<ulong>", ulongs, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<ulong>", ulongs, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<ulong>", ulongs, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerFloat()
	{
		float[] expected = Where(floats, Plain.IsOddInteger);
		Print("IsOddInteger<float>", expected);
		Check164("IsOddInteger<float>", floats, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<float>", floats, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<float>", floats, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<float>", floats, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<float>", floats, expected, Vector.IsOddInteger);
	}

	private static void IsOddIntegerDouble()
	{
		double[] expected = Where(doubles, Plain.IsOddInteger);
		Print("IsOddInteger<double>", expected);
		Check164("IsOddInteger<double>", doubles, expected, Vector64.IsOddInteger);
		Check1128("IsOddInteger<double>", doubles, expected, Vector128.IsOddInteger);
		Check1256("IsOddInteger<double>", doubles, expected, Vector256.IsOddInteger);
		Check1512("IsOddInteger<double>", doubles, expected, Vector512.IsOddInteger);
		Check1N("IsOddInteger<double>", doubles, expected, Vector.IsOddInteger);
	}

	/// <summary>Looking for a value among the elements. A NaN equals nothing, itself included, and -0 equals +0.</summary>
	private static void CheckSearches()
	{
		SearchSByte();
		SearchByte();
		SearchShort();
		SearchUShort();
		SearchInt();
		SearchUInt();
		SearchLong();
		SearchULong();
		SearchFloat();
		SearchDouble();
		Console.WriteLine("Count, IndexOf, LastIndexOf, All, Any, None and their forms for all bits set: checked");
	}

	private static void SearchSByte()
	{
		Search64("sbyte", sbytes);
		Search128("sbyte", sbytes);
		Search256("sbyte", sbytes);
		Search512("sbyte", sbytes);
		SearchN("sbyte", sbytes);
	}

	private static void SearchByte()
	{
		Search64("byte", bytes);
		Search128("byte", bytes);
		Search256("byte", bytes);
		Search512("byte", bytes);
		SearchN("byte", bytes);
	}

	private static void SearchShort()
	{
		Search64("short", shorts);
		Search128("short", shorts);
		Search256("short", shorts);
		Search512("short", shorts);
		SearchN("short", shorts);
	}

	private static void SearchUShort()
	{
		Search64("ushort", ushorts);
		Search128("ushort", ushorts);
		Search256("ushort", ushorts);
		Search512("ushort", ushorts);
		SearchN("ushort", ushorts);
	}

	private static void SearchInt()
	{
		Search64("int", ints);
		Search128("int", ints);
		Search256("int", ints);
		Search512("int", ints);
		SearchN("int", ints);
	}

	private static void SearchUInt()
	{
		Search64("uint", uints);
		Search128("uint", uints);
		Search256("uint", uints);
		Search512("uint", uints);
		SearchN("uint", uints);
	}

	private static void SearchLong()
	{
		Search64("long", longs);
		Search128("long", longs);
		Search256("long", longs);
		Search512("long", longs);
		SearchN("long", longs);
	}

	private static void SearchULong()
	{
		Search64("ulong", ulongs);
		Search128("ulong", ulongs);
		Search256("ulong", ulongs);
		Search512("ulong", ulongs);
		SearchN("ulong", ulongs);
	}

	private static void SearchFloat()
	{
		Search64("float", floats);
		Search128("float", floats);
		Search256("float", floats);
		Search512("float", floats);
		SearchN("float", floats);
	}

	private static void SearchDouble()
	{
		Search64("double", doubles);
		Search128("double", doubles);
		Search256("double", doubles);
		Search512("double", doubles);
		SearchN("double", doubles);
	}

	/// <summary>The forms of minimum and maximum, the sign of another number, and the clamp that is written with the instructions of the processor.</summary>
	private static void CheckNumbers()
	{
		MaxNumberSByte();
		MaxNumberByte();
		MaxNumberShort();
		MaxNumberUShort();
		MaxNumberInt();
		MaxNumberUInt();
		MaxNumberLong();
		MaxNumberULong();
		MaxNumberFloat();
		MaxNumberDouble();
		MinNumberSByte();
		MinNumberByte();
		MinNumberShort();
		MinNumberUShort();
		MinNumberInt();
		MinNumberUInt();
		MinNumberLong();
		MinNumberULong();
		MinNumberFloat();
		MinNumberDouble();
		MaxMagnitudeSByte();
		MaxMagnitudeByte();
		MaxMagnitudeShort();
		MaxMagnitudeUShort();
		MaxMagnitudeInt();
		MaxMagnitudeUInt();
		MaxMagnitudeLong();
		MaxMagnitudeULong();
		MaxMagnitudeFloat();
		MaxMagnitudeDouble();
		MaxMagnitudeNumberSByte();
		MaxMagnitudeNumberByte();
		MaxMagnitudeNumberShort();
		MaxMagnitudeNumberUShort();
		MaxMagnitudeNumberInt();
		MaxMagnitudeNumberUInt();
		MaxMagnitudeNumberLong();
		MaxMagnitudeNumberULong();
		MaxMagnitudeNumberFloat();
		MaxMagnitudeNumberDouble();
		MinMagnitudeSByte();
		MinMagnitudeByte();
		MinMagnitudeShort();
		MinMagnitudeUShort();
		MinMagnitudeInt();
		MinMagnitudeUInt();
		MinMagnitudeLong();
		MinMagnitudeULong();
		MinMagnitudeFloat();
		MinMagnitudeDouble();
		MinMagnitudeNumberSByte();
		MinMagnitudeNumberByte();
		MinMagnitudeNumberShort();
		MinMagnitudeNumberUShort();
		MinMagnitudeNumberInt();
		MinMagnitudeNumberUInt();
		MinMagnitudeNumberLong();
		MinMagnitudeNumberULong();
		MinMagnitudeNumberFloat();
		MinMagnitudeNumberDouble();
		CopySignSByte();
		CopySignByte();
		CopySignShort();
		CopySignUShort();
		CopySignInt();
		CopySignUInt();
		CopySignLong();
		CopySignULong();
		CopySignFloat();
		CopySignDouble();
		CopySignOfTheSmallestNumberSByte();
		CopySignOfTheSmallestNumberShort();
		CopySignOfTheSmallestNumberInt();
		CopySignOfTheSmallestNumberLong();
		ClampNativeSByte();
		ClampNativeByte();
		ClampNativeShort();
		ClampNativeUShort();
		ClampNativeInt();
		ClampNativeUInt();
		ClampNativeLong();
		ClampNativeULong();
		ClampNativeFloat();
		ClampNativeDouble();
	}

	private static void MaxNumberSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.MaxNumber);
		Print("MaxNumber<sbyte>", expected);
		Check264("MaxNumber<sbyte>", sbytes, sbytesOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<sbyte>", sbytes, sbytesOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<sbyte>", sbytes, sbytesOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<sbyte>", sbytes, sbytesOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<sbyte>", sbytes, sbytesOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.MaxNumber);
		Print("MaxNumber<byte>", expected);
		Check264("MaxNumber<byte>", bytes, bytesOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<byte>", bytes, bytesOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<byte>", bytes, bytesOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<byte>", bytes, bytesOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<byte>", bytes, bytesOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.MaxNumber);
		Print("MaxNumber<short>", expected);
		Check264("MaxNumber<short>", shorts, shortsOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<short>", shorts, shortsOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<short>", shorts, shortsOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<short>", shorts, shortsOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<short>", shorts, shortsOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.MaxNumber);
		Print("MaxNumber<ushort>", expected);
		Check264("MaxNumber<ushort>", ushorts, ushortsOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<ushort>", ushorts, ushortsOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<ushort>", ushorts, ushortsOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<ushort>", ushorts, ushortsOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<ushort>", ushorts, ushortsOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberInt()
	{
		int[] expected = Each(ints, intsOther, Plain.MaxNumber);
		Print("MaxNumber<int>", expected);
		Check264("MaxNumber<int>", ints, intsOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<int>", ints, intsOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<int>", ints, intsOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<int>", ints, intsOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<int>", ints, intsOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.MaxNumber);
		Print("MaxNumber<uint>", expected);
		Check264("MaxNumber<uint>", uints, uintsOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<uint>", uints, uintsOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<uint>", uints, uintsOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<uint>", uints, uintsOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<uint>", uints, uintsOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberLong()
	{
		long[] expected = Each(longs, longsOther, Plain.MaxNumber);
		Print("MaxNumber<long>", expected);
		Check264("MaxNumber<long>", longs, longsOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<long>", longs, longsOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<long>", longs, longsOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<long>", longs, longsOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<long>", longs, longsOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.MaxNumber);
		Print("MaxNumber<ulong>", expected);
		Check264("MaxNumber<ulong>", ulongs, ulongsOther, expected, Vector64.MaxNumber);
		Check2128("MaxNumber<ulong>", ulongs, ulongsOther, expected, Vector128.MaxNumber);
		Check2256("MaxNumber<ulong>", ulongs, ulongsOther, expected, Vector256.MaxNumber);
		Check2512("MaxNumber<ulong>", ulongs, ulongsOther, expected, Vector512.MaxNumber);
		Check2N("MaxNumber<ulong>", ulongs, ulongsOther, expected, Vector.MaxNumber);
	}

	private static void MaxNumberFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.MaxNumber);
		Print("MaxNumber<float>", expected);
		Check264("MaxNumber<float>", floats, floatsOther, expected, Vector64.MaxNumber, Number);
		Check2128("MaxNumber<float>", floats, floatsOther, expected, Vector128.MaxNumber, Number);
		Check2256("MaxNumber<float>", floats, floatsOther, expected, Vector256.MaxNumber, Number);
		Check2512("MaxNumber<float>", floats, floatsOther, expected, Vector512.MaxNumber, Number);
		Check2N("MaxNumber<float>", floats, floatsOther, expected, Vector.MaxNumber, Number);
	}

	private static void MaxNumberDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.MaxNumber);
		Print("MaxNumber<double>", expected);
		Check264("MaxNumber<double>", doubles, doublesOther, expected, Vector64.MaxNumber, Number);
		Check2128("MaxNumber<double>", doubles, doublesOther, expected, Vector128.MaxNumber, Number);
		Check2256("MaxNumber<double>", doubles, doublesOther, expected, Vector256.MaxNumber, Number);
		Check2512("MaxNumber<double>", doubles, doublesOther, expected, Vector512.MaxNumber, Number);
		Check2N("MaxNumber<double>", doubles, doublesOther, expected, Vector.MaxNumber, Number);
	}

	private static void MinNumberSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.MinNumber);
		Print("MinNumber<sbyte>", expected);
		Check264("MinNumber<sbyte>", sbytes, sbytesOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<sbyte>", sbytes, sbytesOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<sbyte>", sbytes, sbytesOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<sbyte>", sbytes, sbytesOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<sbyte>", sbytes, sbytesOther, expected, Vector.MinNumber);
	}

	private static void MinNumberByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.MinNumber);
		Print("MinNumber<byte>", expected);
		Check264("MinNumber<byte>", bytes, bytesOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<byte>", bytes, bytesOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<byte>", bytes, bytesOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<byte>", bytes, bytesOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<byte>", bytes, bytesOther, expected, Vector.MinNumber);
	}

	private static void MinNumberShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.MinNumber);
		Print("MinNumber<short>", expected);
		Check264("MinNumber<short>", shorts, shortsOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<short>", shorts, shortsOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<short>", shorts, shortsOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<short>", shorts, shortsOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<short>", shorts, shortsOther, expected, Vector.MinNumber);
	}

	private static void MinNumberUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.MinNumber);
		Print("MinNumber<ushort>", expected);
		Check264("MinNumber<ushort>", ushorts, ushortsOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<ushort>", ushorts, ushortsOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<ushort>", ushorts, ushortsOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<ushort>", ushorts, ushortsOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<ushort>", ushorts, ushortsOther, expected, Vector.MinNumber);
	}

	private static void MinNumberInt()
	{
		int[] expected = Each(ints, intsOther, Plain.MinNumber);
		Print("MinNumber<int>", expected);
		Check264("MinNumber<int>", ints, intsOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<int>", ints, intsOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<int>", ints, intsOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<int>", ints, intsOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<int>", ints, intsOther, expected, Vector.MinNumber);
	}

	private static void MinNumberUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.MinNumber);
		Print("MinNumber<uint>", expected);
		Check264("MinNumber<uint>", uints, uintsOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<uint>", uints, uintsOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<uint>", uints, uintsOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<uint>", uints, uintsOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<uint>", uints, uintsOther, expected, Vector.MinNumber);
	}

	private static void MinNumberLong()
	{
		long[] expected = Each(longs, longsOther, Plain.MinNumber);
		Print("MinNumber<long>", expected);
		Check264("MinNumber<long>", longs, longsOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<long>", longs, longsOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<long>", longs, longsOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<long>", longs, longsOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<long>", longs, longsOther, expected, Vector.MinNumber);
	}

	private static void MinNumberULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.MinNumber);
		Print("MinNumber<ulong>", expected);
		Check264("MinNumber<ulong>", ulongs, ulongsOther, expected, Vector64.MinNumber);
		Check2128("MinNumber<ulong>", ulongs, ulongsOther, expected, Vector128.MinNumber);
		Check2256("MinNumber<ulong>", ulongs, ulongsOther, expected, Vector256.MinNumber);
		Check2512("MinNumber<ulong>", ulongs, ulongsOther, expected, Vector512.MinNumber);
		Check2N("MinNumber<ulong>", ulongs, ulongsOther, expected, Vector.MinNumber);
	}

	private static void MinNumberFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.MinNumber);
		Print("MinNumber<float>", expected);
		Check264("MinNumber<float>", floats, floatsOther, expected, Vector64.MinNumber, Number);
		Check2128("MinNumber<float>", floats, floatsOther, expected, Vector128.MinNumber, Number);
		Check2256("MinNumber<float>", floats, floatsOther, expected, Vector256.MinNumber, Number);
		Check2512("MinNumber<float>", floats, floatsOther, expected, Vector512.MinNumber, Number);
		Check2N("MinNumber<float>", floats, floatsOther, expected, Vector.MinNumber, Number);
	}

	private static void MinNumberDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.MinNumber);
		Print("MinNumber<double>", expected);
		Check264("MinNumber<double>", doubles, doublesOther, expected, Vector64.MinNumber, Number);
		Check2128("MinNumber<double>", doubles, doublesOther, expected, Vector128.MinNumber, Number);
		Check2256("MinNumber<double>", doubles, doublesOther, expected, Vector256.MinNumber, Number);
		Check2512("MinNumber<double>", doubles, doublesOther, expected, Vector512.MinNumber, Number);
		Check2N("MinNumber<double>", doubles, doublesOther, expected, Vector.MinNumber, Number);
	}

	private static void MaxMagnitudeSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<sbyte>", expected);
		Check264("MaxMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<byte>", expected);
		Check264("MaxMagnitude<byte>", bytes, bytesOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<byte>", bytes, bytesOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<byte>", bytes, bytesOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<byte>", bytes, bytesOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<byte>", bytes, bytesOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<short>", expected);
		Check264("MaxMagnitude<short>", shorts, shortsOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<short>", shorts, shortsOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<short>", shorts, shortsOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<short>", shorts, shortsOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<short>", shorts, shortsOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<ushort>", expected);
		Check264("MaxMagnitude<ushort>", ushorts, ushortsOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<ushort>", ushorts, ushortsOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<ushort>", ushorts, ushortsOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<ushort>", ushorts, ushortsOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<ushort>", ushorts, ushortsOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeInt()
	{
		int[] expected = Each(ints, intsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<int>", expected);
		Check264("MaxMagnitude<int>", ints, intsOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<int>", ints, intsOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<int>", ints, intsOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<int>", ints, intsOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<int>", ints, intsOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<uint>", expected);
		Check264("MaxMagnitude<uint>", uints, uintsOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<uint>", uints, uintsOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<uint>", uints, uintsOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<uint>", uints, uintsOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<uint>", uints, uintsOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeLong()
	{
		long[] expected = Each(longs, longsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<long>", expected);
		Check264("MaxMagnitude<long>", longs, longsOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<long>", longs, longsOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<long>", longs, longsOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<long>", longs, longsOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<long>", longs, longsOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<ulong>", expected);
		Check264("MaxMagnitude<ulong>", ulongs, ulongsOther, expected, Vector64.MaxMagnitude);
		Check2128("MaxMagnitude<ulong>", ulongs, ulongsOther, expected, Vector128.MaxMagnitude);
		Check2256("MaxMagnitude<ulong>", ulongs, ulongsOther, expected, Vector256.MaxMagnitude);
		Check2512("MaxMagnitude<ulong>", ulongs, ulongsOther, expected, Vector512.MaxMagnitude);
		Check2N("MaxMagnitude<ulong>", ulongs, ulongsOther, expected, Vector.MaxMagnitude);
	}

	private static void MaxMagnitudeFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<float>", expected);
		Check264("MaxMagnitude<float>", floats, floatsOther, expected, Vector64.MaxMagnitude, Number);
		Check2128("MaxMagnitude<float>", floats, floatsOther, expected, Vector128.MaxMagnitude, Number);
		Check2256("MaxMagnitude<float>", floats, floatsOther, expected, Vector256.MaxMagnitude, Number);
		Check2512("MaxMagnitude<float>", floats, floatsOther, expected, Vector512.MaxMagnitude, Number);
		Check2N("MaxMagnitude<float>", floats, floatsOther, expected, Vector.MaxMagnitude, Number);
	}

	private static void MaxMagnitudeDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.MaxMagnitude);
		Print("MaxMagnitude<double>", expected);
		Check264("MaxMagnitude<double>", doubles, doublesOther, expected, Vector64.MaxMagnitude, Number);
		Check2128("MaxMagnitude<double>", doubles, doublesOther, expected, Vector128.MaxMagnitude, Number);
		Check2256("MaxMagnitude<double>", doubles, doublesOther, expected, Vector256.MaxMagnitude, Number);
		Check2512("MaxMagnitude<double>", doubles, doublesOther, expected, Vector512.MaxMagnitude, Number);
		Check2N("MaxMagnitude<double>", doubles, doublesOther, expected, Vector.MaxMagnitude, Number);
	}

	private static void MaxMagnitudeNumberSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<sbyte>", expected);
		Check264("MaxMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<byte>", expected);
		Check264("MaxMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<short>", expected);
		Check264("MaxMagnitudeNumber<short>", shorts, shortsOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<short>", shorts, shortsOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<short>", shorts, shortsOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<short>", shorts, shortsOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<short>", shorts, shortsOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<ushort>", expected);
		Check264("MaxMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberInt()
	{
		int[] expected = Each(ints, intsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<int>", expected);
		Check264("MaxMagnitudeNumber<int>", ints, intsOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<int>", ints, intsOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<int>", ints, intsOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<int>", ints, intsOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<int>", ints, intsOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<uint>", expected);
		Check264("MaxMagnitudeNumber<uint>", uints, uintsOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<uint>", uints, uintsOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<uint>", uints, uintsOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<uint>", uints, uintsOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<uint>", uints, uintsOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberLong()
	{
		long[] expected = Each(longs, longsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<long>", expected);
		Check264("MaxMagnitudeNumber<long>", longs, longsOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<long>", longs, longsOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<long>", longs, longsOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<long>", longs, longsOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<long>", longs, longsOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<ulong>", expected);
		Check264("MaxMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector64.MaxMagnitudeNumber);
		Check2128("MaxMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector128.MaxMagnitudeNumber);
		Check2256("MaxMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector256.MaxMagnitudeNumber);
		Check2512("MaxMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector512.MaxMagnitudeNumber);
		Check2N("MaxMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector.MaxMagnitudeNumber);
	}

	private static void MaxMagnitudeNumberFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<float>", expected);
		Check264("MaxMagnitudeNumber<float>", floats, floatsOther, expected, Vector64.MaxMagnitudeNumber, Number);
		Check2128("MaxMagnitudeNumber<float>", floats, floatsOther, expected, Vector128.MaxMagnitudeNumber, Number);
		Check2256("MaxMagnitudeNumber<float>", floats, floatsOther, expected, Vector256.MaxMagnitudeNumber, Number);
		Check2512("MaxMagnitudeNumber<float>", floats, floatsOther, expected, Vector512.MaxMagnitudeNumber, Number);
		Check2N("MaxMagnitudeNumber<float>", floats, floatsOther, expected, Vector.MaxMagnitudeNumber, Number);
	}

	private static void MaxMagnitudeNumberDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.MaxMagnitudeNumber);
		Print("MaxMagnitudeNumber<double>", expected);
		Check264("MaxMagnitudeNumber<double>", doubles, doublesOther, expected, Vector64.MaxMagnitudeNumber, Number);
		Check2128("MaxMagnitudeNumber<double>", doubles, doublesOther, expected, Vector128.MaxMagnitudeNumber, Number);
		Check2256("MaxMagnitudeNumber<double>", doubles, doublesOther, expected, Vector256.MaxMagnitudeNumber, Number);
		Check2512("MaxMagnitudeNumber<double>", doubles, doublesOther, expected, Vector512.MaxMagnitudeNumber, Number);
		Check2N("MaxMagnitudeNumber<double>", doubles, doublesOther, expected, Vector.MaxMagnitudeNumber, Number);
	}

	private static void MinMagnitudeSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.MinMagnitude);
		Print("MinMagnitude<sbyte>", expected);
		Check264("MinMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<sbyte>", sbytes, sbytesOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.MinMagnitude);
		Print("MinMagnitude<byte>", expected);
		Check264("MinMagnitude<byte>", bytes, bytesOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<byte>", bytes, bytesOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<byte>", bytes, bytesOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<byte>", bytes, bytesOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<byte>", bytes, bytesOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.MinMagnitude);
		Print("MinMagnitude<short>", expected);
		Check264("MinMagnitude<short>", shorts, shortsOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<short>", shorts, shortsOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<short>", shorts, shortsOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<short>", shorts, shortsOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<short>", shorts, shortsOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.MinMagnitude);
		Print("MinMagnitude<ushort>", expected);
		Check264("MinMagnitude<ushort>", ushorts, ushortsOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<ushort>", ushorts, ushortsOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<ushort>", ushorts, ushortsOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<ushort>", ushorts, ushortsOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<ushort>", ushorts, ushortsOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeInt()
	{
		int[] expected = Each(ints, intsOther, Plain.MinMagnitude);
		Print("MinMagnitude<int>", expected);
		Check264("MinMagnitude<int>", ints, intsOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<int>", ints, intsOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<int>", ints, intsOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<int>", ints, intsOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<int>", ints, intsOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.MinMagnitude);
		Print("MinMagnitude<uint>", expected);
		Check264("MinMagnitude<uint>", uints, uintsOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<uint>", uints, uintsOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<uint>", uints, uintsOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<uint>", uints, uintsOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<uint>", uints, uintsOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeLong()
	{
		long[] expected = Each(longs, longsOther, Plain.MinMagnitude);
		Print("MinMagnitude<long>", expected);
		Check264("MinMagnitude<long>", longs, longsOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<long>", longs, longsOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<long>", longs, longsOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<long>", longs, longsOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<long>", longs, longsOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.MinMagnitude);
		Print("MinMagnitude<ulong>", expected);
		Check264("MinMagnitude<ulong>", ulongs, ulongsOther, expected, Vector64.MinMagnitude);
		Check2128("MinMagnitude<ulong>", ulongs, ulongsOther, expected, Vector128.MinMagnitude);
		Check2256("MinMagnitude<ulong>", ulongs, ulongsOther, expected, Vector256.MinMagnitude);
		Check2512("MinMagnitude<ulong>", ulongs, ulongsOther, expected, Vector512.MinMagnitude);
		Check2N("MinMagnitude<ulong>", ulongs, ulongsOther, expected, Vector.MinMagnitude);
	}

	private static void MinMagnitudeFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.MinMagnitude);
		Print("MinMagnitude<float>", expected);
		Check264("MinMagnitude<float>", floats, floatsOther, expected, Vector64.MinMagnitude, Number);
		Check2128("MinMagnitude<float>", floats, floatsOther, expected, Vector128.MinMagnitude, Number);
		Check2256("MinMagnitude<float>", floats, floatsOther, expected, Vector256.MinMagnitude, Number);
		Check2512("MinMagnitude<float>", floats, floatsOther, expected, Vector512.MinMagnitude, Number);
		Check2N("MinMagnitude<float>", floats, floatsOther, expected, Vector.MinMagnitude, Number);
	}

	private static void MinMagnitudeDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.MinMagnitude);
		Print("MinMagnitude<double>", expected);
		Check264("MinMagnitude<double>", doubles, doublesOther, expected, Vector64.MinMagnitude, Number);
		Check2128("MinMagnitude<double>", doubles, doublesOther, expected, Vector128.MinMagnitude, Number);
		Check2256("MinMagnitude<double>", doubles, doublesOther, expected, Vector256.MinMagnitude, Number);
		Check2512("MinMagnitude<double>", doubles, doublesOther, expected, Vector512.MinMagnitude, Number);
		Check2N("MinMagnitude<double>", doubles, doublesOther, expected, Vector.MinMagnitude, Number);
	}

	private static void MinMagnitudeNumberSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<sbyte>", expected);
		Check264("MinMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<sbyte>", sbytes, sbytesOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<byte>", expected);
		Check264("MinMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<byte>", bytes, bytesOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<short>", expected);
		Check264("MinMagnitudeNumber<short>", shorts, shortsOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<short>", shorts, shortsOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<short>", shorts, shortsOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<short>", shorts, shortsOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<short>", shorts, shortsOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<ushort>", expected);
		Check264("MinMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<ushort>", ushorts, ushortsOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberInt()
	{
		int[] expected = Each(ints, intsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<int>", expected);
		Check264("MinMagnitudeNumber<int>", ints, intsOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<int>", ints, intsOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<int>", ints, intsOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<int>", ints, intsOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<int>", ints, intsOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<uint>", expected);
		Check264("MinMagnitudeNumber<uint>", uints, uintsOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<uint>", uints, uintsOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<uint>", uints, uintsOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<uint>", uints, uintsOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<uint>", uints, uintsOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberLong()
	{
		long[] expected = Each(longs, longsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<long>", expected);
		Check264("MinMagnitudeNumber<long>", longs, longsOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<long>", longs, longsOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<long>", longs, longsOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<long>", longs, longsOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<long>", longs, longsOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<ulong>", expected);
		Check264("MinMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector64.MinMagnitudeNumber);
		Check2128("MinMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector128.MinMagnitudeNumber);
		Check2256("MinMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector256.MinMagnitudeNumber);
		Check2512("MinMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector512.MinMagnitudeNumber);
		Check2N("MinMagnitudeNumber<ulong>", ulongs, ulongsOther, expected, Vector.MinMagnitudeNumber);
	}

	private static void MinMagnitudeNumberFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<float>", expected);
		Check264("MinMagnitudeNumber<float>", floats, floatsOther, expected, Vector64.MinMagnitudeNumber, Number);
		Check2128("MinMagnitudeNumber<float>", floats, floatsOther, expected, Vector128.MinMagnitudeNumber, Number);
		Check2256("MinMagnitudeNumber<float>", floats, floatsOther, expected, Vector256.MinMagnitudeNumber, Number);
		Check2512("MinMagnitudeNumber<float>", floats, floatsOther, expected, Vector512.MinMagnitudeNumber, Number);
		Check2N("MinMagnitudeNumber<float>", floats, floatsOther, expected, Vector.MinMagnitudeNumber, Number);
	}

	private static void MinMagnitudeNumberDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.MinMagnitudeNumber);
		Print("MinMagnitudeNumber<double>", expected);
		Check264("MinMagnitudeNumber<double>", doubles, doublesOther, expected, Vector64.MinMagnitudeNumber, Number);
		Check2128("MinMagnitudeNumber<double>", doubles, doublesOther, expected, Vector128.MinMagnitudeNumber, Number);
		Check2256("MinMagnitudeNumber<double>", doubles, doublesOther, expected, Vector256.MinMagnitudeNumber, Number);
		Check2512("MinMagnitudeNumber<double>", doubles, doublesOther, expected, Vector512.MinMagnitudeNumber, Number);
		Check2N("MinMagnitudeNumber<double>", doubles, doublesOther, expected, Vector.MinMagnitudeNumber, Number);
	}

	private static void CopySignSByte()
	{
		sbyte[] values = Each(sbytes, value => value == sbyte.MinValue ? (sbyte)(sbyte.MinValue + 1) : value);
		sbyte[] expected = Each(values, sbytesOther, Plain.CopySign);
		Print("CopySign<sbyte>", expected);
		Check264("CopySign<sbyte>", values, sbytesOther, expected, Vector64.CopySign);
		Check2128("CopySign<sbyte>", values, sbytesOther, expected, Vector128.CopySign);
		Check2256("CopySign<sbyte>", values, sbytesOther, expected, Vector256.CopySign);
		Check2512("CopySign<sbyte>", values, sbytesOther, expected, Vector512.CopySign);
		Check2N("CopySign<sbyte>", values, sbytesOther, expected, Vector.CopySign);
	}

	private static void CopySignByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.CopySign);
		Print("CopySign<byte>", expected);
		Check264("CopySign<byte>", bytes, bytesOther, expected, Vector64.CopySign);
		Check2128("CopySign<byte>", bytes, bytesOther, expected, Vector128.CopySign);
		Check2256("CopySign<byte>", bytes, bytesOther, expected, Vector256.CopySign);
		Check2512("CopySign<byte>", bytes, bytesOther, expected, Vector512.CopySign);
		Check2N("CopySign<byte>", bytes, bytesOther, expected, Vector.CopySign);
	}

	private static void CopySignShort()
	{
		short[] values = Each(shorts, value => value == short.MinValue ? (short)(short.MinValue + 1) : value);
		short[] expected = Each(values, shortsOther, Plain.CopySign);
		Print("CopySign<short>", expected);
		Check264("CopySign<short>", values, shortsOther, expected, Vector64.CopySign);
		Check2128("CopySign<short>", values, shortsOther, expected, Vector128.CopySign);
		Check2256("CopySign<short>", values, shortsOther, expected, Vector256.CopySign);
		Check2512("CopySign<short>", values, shortsOther, expected, Vector512.CopySign);
		Check2N("CopySign<short>", values, shortsOther, expected, Vector.CopySign);
	}

	private static void CopySignUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.CopySign);
		Print("CopySign<ushort>", expected);
		Check264("CopySign<ushort>", ushorts, ushortsOther, expected, Vector64.CopySign);
		Check2128("CopySign<ushort>", ushorts, ushortsOther, expected, Vector128.CopySign);
		Check2256("CopySign<ushort>", ushorts, ushortsOther, expected, Vector256.CopySign);
		Check2512("CopySign<ushort>", ushorts, ushortsOther, expected, Vector512.CopySign);
		Check2N("CopySign<ushort>", ushorts, ushortsOther, expected, Vector.CopySign);
	}

	private static void CopySignInt()
	{
		int[] values = Each(ints, value => value == int.MinValue ? (int)(int.MinValue + 1) : value);
		int[] expected = Each(values, intsOther, Plain.CopySign);
		Print("CopySign<int>", expected);
		Check264("CopySign<int>", values, intsOther, expected, Vector64.CopySign);
		Check2128("CopySign<int>", values, intsOther, expected, Vector128.CopySign);
		Check2256("CopySign<int>", values, intsOther, expected, Vector256.CopySign);
		Check2512("CopySign<int>", values, intsOther, expected, Vector512.CopySign);
		Check2N("CopySign<int>", values, intsOther, expected, Vector.CopySign);
	}

	private static void CopySignUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.CopySign);
		Print("CopySign<uint>", expected);
		Check264("CopySign<uint>", uints, uintsOther, expected, Vector64.CopySign);
		Check2128("CopySign<uint>", uints, uintsOther, expected, Vector128.CopySign);
		Check2256("CopySign<uint>", uints, uintsOther, expected, Vector256.CopySign);
		Check2512("CopySign<uint>", uints, uintsOther, expected, Vector512.CopySign);
		Check2N("CopySign<uint>", uints, uintsOther, expected, Vector.CopySign);
	}

	private static void CopySignLong()
	{
		long[] values = Each(longs, value => value == long.MinValue ? (long)(long.MinValue + 1) : value);
		long[] expected = Each(values, longsOther, Plain.CopySign);
		Print("CopySign<long>", expected);
		Check264("CopySign<long>", values, longsOther, expected, Vector64.CopySign);
		Check2128("CopySign<long>", values, longsOther, expected, Vector128.CopySign);
		Check2256("CopySign<long>", values, longsOther, expected, Vector256.CopySign);
		Check2512("CopySign<long>", values, longsOther, expected, Vector512.CopySign);
		Check2N("CopySign<long>", values, longsOther, expected, Vector.CopySign);
	}

	private static void CopySignULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.CopySign);
		Print("CopySign<ulong>", expected);
		Check264("CopySign<ulong>", ulongs, ulongsOther, expected, Vector64.CopySign);
		Check2128("CopySign<ulong>", ulongs, ulongsOther, expected, Vector128.CopySign);
		Check2256("CopySign<ulong>", ulongs, ulongsOther, expected, Vector256.CopySign);
		Check2512("CopySign<ulong>", ulongs, ulongsOther, expected, Vector512.CopySign);
		Check2N("CopySign<ulong>", ulongs, ulongsOther, expected, Vector.CopySign);
	}

	private static void CopySignFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.CopySign);
		Print("CopySign<float>", expected);
		Check264("CopySign<float>", floats, floatsOther, expected, Vector64.CopySign, Number);
		Check2128("CopySign<float>", floats, floatsOther, expected, Vector128.CopySign, Number);
		Check2256("CopySign<float>", floats, floatsOther, expected, Vector256.CopySign, Number);
		Check2512("CopySign<float>", floats, floatsOther, expected, Vector512.CopySign, Number);
		Check2N("CopySign<float>", floats, floatsOther, expected, Vector.CopySign, Number);
	}

	private static void CopySignDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.CopySign);
		Print("CopySign<double>", expected);
		Check264("CopySign<double>", doubles, doublesOther, expected, Vector64.CopySign, Number);
		Check2128("CopySign<double>", doubles, doublesOther, expected, Vector128.CopySign, Number);
		Check2256("CopySign<double>", doubles, doublesOther, expected, Vector256.CopySign, Number);
		Check2512("CopySign<double>", doubles, doublesOther, expected, Vector512.CopySign, Number);
		Check2N("CopySign<double>", doubles, doublesOther, expected, Vector.CopySign, Number);
	}

	// The smallest number of a signed type with the sign of a positive one: the vector instructions leave it as it is,
	// and where .NET has no vector instructions for a vector type it throws OverflowException. IL2X never throws.
	private static void CopySignOfTheSmallestNumberSByte()
	{
		try
		{
			if (Vector64.CopySign(Vector64.Create(sbyte.MinValue), Vector64.Create((sbyte)1))[0] != sbyte.MinValue) Fail("Vector64.CopySign<sbyte> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector128.CopySign(Vector128.Create(sbyte.MinValue), Vector128.Create((sbyte)1))[0] != sbyte.MinValue) Fail("Vector128.CopySign<sbyte> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector256.CopySign(Vector256.Create(sbyte.MinValue), Vector256.Create((sbyte)1))[0] != sbyte.MinValue) Fail("Vector256.CopySign<sbyte> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector512.CopySign(Vector512.Create(sbyte.MinValue), Vector512.Create((sbyte)1))[0] != sbyte.MinValue) Fail("Vector512.CopySign<sbyte> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector.CopySign(Vector.Create(sbyte.MinValue), Vector.Create((sbyte)1))[0] != sbyte.MinValue) Fail("Vector.CopySign<sbyte> of the smallest number");
		}
		catch (OverflowException)
		{
		}
	}

	private static void CopySignOfTheSmallestNumberShort()
	{
		try
		{
			if (Vector64.CopySign(Vector64.Create(short.MinValue), Vector64.Create((short)1))[0] != short.MinValue) Fail("Vector64.CopySign<short> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector128.CopySign(Vector128.Create(short.MinValue), Vector128.Create((short)1))[0] != short.MinValue) Fail("Vector128.CopySign<short> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector256.CopySign(Vector256.Create(short.MinValue), Vector256.Create((short)1))[0] != short.MinValue) Fail("Vector256.CopySign<short> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector512.CopySign(Vector512.Create(short.MinValue), Vector512.Create((short)1))[0] != short.MinValue) Fail("Vector512.CopySign<short> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector.CopySign(Vector.Create(short.MinValue), Vector.Create((short)1))[0] != short.MinValue) Fail("Vector.CopySign<short> of the smallest number");
		}
		catch (OverflowException)
		{
		}
	}

	private static void CopySignOfTheSmallestNumberInt()
	{
		try
		{
			if (Vector64.CopySign(Vector64.Create(int.MinValue), Vector64.Create((int)1))[0] != int.MinValue) Fail("Vector64.CopySign<int> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector128.CopySign(Vector128.Create(int.MinValue), Vector128.Create((int)1))[0] != int.MinValue) Fail("Vector128.CopySign<int> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector256.CopySign(Vector256.Create(int.MinValue), Vector256.Create((int)1))[0] != int.MinValue) Fail("Vector256.CopySign<int> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector512.CopySign(Vector512.Create(int.MinValue), Vector512.Create((int)1))[0] != int.MinValue) Fail("Vector512.CopySign<int> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector.CopySign(Vector.Create(int.MinValue), Vector.Create((int)1))[0] != int.MinValue) Fail("Vector.CopySign<int> of the smallest number");
		}
		catch (OverflowException)
		{
		}
	}

	private static void CopySignOfTheSmallestNumberLong()
	{
		try
		{
			if (Vector64.CopySign(Vector64.Create(long.MinValue), Vector64.Create((long)1))[0] != long.MinValue) Fail("Vector64.CopySign<long> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector128.CopySign(Vector128.Create(long.MinValue), Vector128.Create((long)1))[0] != long.MinValue) Fail("Vector128.CopySign<long> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector256.CopySign(Vector256.Create(long.MinValue), Vector256.Create((long)1))[0] != long.MinValue) Fail("Vector256.CopySign<long> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector512.CopySign(Vector512.Create(long.MinValue), Vector512.Create((long)1))[0] != long.MinValue) Fail("Vector512.CopySign<long> of the smallest number");
		}
		catch (OverflowException)
		{
		}
		try
		{
			if (Vector.CopySign(Vector.Create(long.MinValue), Vector.Create((long)1))[0] != long.MinValue) Fail("Vector.CopySign<long> of the smallest number");
		}
		catch (OverflowException)
		{
		}
	}

	private static void ClampNativeSByte()
	{
		sbyte[] upper = Each(sbytes, sbytesOther, Plain.MaxNumber);
		sbyte[] expected = Each(sbytesOther, sbytes, upper, Plain.ClampNative);
		Print("ClampNative<sbyte>", expected);
		Check364("ClampNative<sbyte>", sbytesOther, sbytes, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<sbyte>", sbytesOther, sbytes, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<sbyte>", sbytesOther, sbytes, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<sbyte>", sbytesOther, sbytes, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<sbyte>", sbytesOther, sbytes, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeByte()
	{
		byte[] upper = Each(bytes, bytesOther, Plain.MaxNumber);
		byte[] expected = Each(bytesOther, bytes, upper, Plain.ClampNative);
		Print("ClampNative<byte>", expected);
		Check364("ClampNative<byte>", bytesOther, bytes, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<byte>", bytesOther, bytes, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<byte>", bytesOther, bytes, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<byte>", bytesOther, bytes, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<byte>", bytesOther, bytes, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeShort()
	{
		short[] upper = Each(shorts, shortsOther, Plain.MaxNumber);
		short[] expected = Each(shortsOther, shorts, upper, Plain.ClampNative);
		Print("ClampNative<short>", expected);
		Check364("ClampNative<short>", shortsOther, shorts, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<short>", shortsOther, shorts, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<short>", shortsOther, shorts, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<short>", shortsOther, shorts, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<short>", shortsOther, shorts, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeUShort()
	{
		ushort[] upper = Each(ushorts, ushortsOther, Plain.MaxNumber);
		ushort[] expected = Each(ushortsOther, ushorts, upper, Plain.ClampNative);
		Print("ClampNative<ushort>", expected);
		Check364("ClampNative<ushort>", ushortsOther, ushorts, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<ushort>", ushortsOther, ushorts, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<ushort>", ushortsOther, ushorts, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<ushort>", ushortsOther, ushorts, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<ushort>", ushortsOther, ushorts, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeInt()
	{
		int[] upper = Each(ints, intsOther, Plain.MaxNumber);
		int[] expected = Each(intsOther, ints, upper, Plain.ClampNative);
		Print("ClampNative<int>", expected);
		Check364("ClampNative<int>", intsOther, ints, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<int>", intsOther, ints, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<int>", intsOther, ints, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<int>", intsOther, ints, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<int>", intsOther, ints, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeUInt()
	{
		uint[] upper = Each(uints, uintsOther, Plain.MaxNumber);
		uint[] expected = Each(uintsOther, uints, upper, Plain.ClampNative);
		Print("ClampNative<uint>", expected);
		Check364("ClampNative<uint>", uintsOther, uints, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<uint>", uintsOther, uints, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<uint>", uintsOther, uints, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<uint>", uintsOther, uints, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<uint>", uintsOther, uints, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeLong()
	{
		long[] upper = Each(longs, longsOther, Plain.MaxNumber);
		long[] expected = Each(longsOther, longs, upper, Plain.ClampNative);
		Print("ClampNative<long>", expected);
		Check364("ClampNative<long>", longsOther, longs, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<long>", longsOther, longs, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<long>", longsOther, longs, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<long>", longsOther, longs, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<long>", longsOther, longs, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeULong()
	{
		ulong[] upper = Each(ulongs, ulongsOther, Plain.MaxNumber);
		ulong[] expected = Each(ulongsOther, ulongs, upper, Plain.ClampNative);
		Print("ClampNative<ulong>", expected);
		Check364("ClampNative<ulong>", ulongsOther, ulongs, upper, expected, Vector64.ClampNative);
		Check3128("ClampNative<ulong>", ulongsOther, ulongs, upper, expected, Vector128.ClampNative);
		Check3256("ClampNative<ulong>", ulongsOther, ulongs, upper, expected, Vector256.ClampNative);
		Check3512("ClampNative<ulong>", ulongsOther, ulongs, upper, expected, Vector512.ClampNative);
		Check3N("ClampNative<ulong>", ulongsOther, ulongs, upper, expected, Vector.ClampNative);
	}

	private static void ClampNativeFloat()
	{
		float[] expected = Each(floats, floatsOther, floatsThird, Plain.ClampNative);
		Print("ClampNative<float>", expected);
		Check364("ClampNative<float>", floats, floatsOther, floatsThird, expected, Vector64.ClampNative, Number);
		Check3128("ClampNative<float>", floats, floatsOther, floatsThird, expected, Vector128.ClampNative, Number);
		Check3256("ClampNative<float>", floats, floatsOther, floatsThird, expected, Vector256.ClampNative, Number);
		Check3512("ClampNative<float>", floats, floatsOther, floatsThird, expected, Vector512.ClampNative, Number);
		Check3N("ClampNative<float>", floats, floatsOther, floatsThird, expected, Vector.ClampNative, Number);
	}

	private static void ClampNativeDouble()
	{
		double[] expected = Each(doubles, doublesOther, doublesThird, Plain.ClampNative);
		Print("ClampNative<double>", expected);
		Check364("ClampNative<double>", doubles, doublesOther, doublesThird, expected, Vector64.ClampNative, Number);
		Check3128("ClampNative<double>", doubles, doublesOther, doublesThird, expected, Vector128.ClampNative, Number);
		Check3256("ClampNative<double>", doubles, doublesOther, doublesThird, expected, Vector256.ClampNative, Number);
		Check3512("ClampNative<double>", doubles, doublesOther, doublesThird, expected, Vector512.ClampNative, Number);
		Check3N("ClampNative<double>", doubles, doublesOther, doublesThird, expected, Vector.ClampNative, Number);
	}

	/// <summary>Saturating arithmetic, the fused multiplication and addition and what is written with it, and rounding to an integer in every mode.</summary>
	private static void CheckArithmetic()
	{
		AddSaturateSByte();
		AddSaturateByte();
		AddSaturateShort();
		AddSaturateUShort();
		AddSaturateInt();
		AddSaturateUInt();
		AddSaturateLong();
		AddSaturateULong();
		AddSaturateFloat();
		AddSaturateDouble();
		SubtractSaturateSByte();
		SubtractSaturateByte();
		SubtractSaturateShort();
		SubtractSaturateUShort();
		SubtractSaturateInt();
		SubtractSaturateUInt();
		SubtractSaturateLong();
		SubtractSaturateULong();
		SubtractSaturateFloat();
		SubtractSaturateDouble();
		FusedMultiplyAddFloat();
		MultiplyAddEstimateFloat();
		LerpFloat();
		RoundToEvenFloat();
		RoundAwayFromZeroFloat();
		RoundToZeroFloat();
		RoundToNegativeInfinityFloat();
		RoundToPositiveInfinityFloat();
		FusedMultiplyAddDouble();
		MultiplyAddEstimateDouble();
		LerpDouble();
		RoundToEvenDouble();
		RoundAwayFromZeroDouble();
		RoundToZeroDouble();
		RoundToNegativeInfinityDouble();
		RoundToPositiveInfinityDouble();
		RoundWithAModeThatDoesNotExist();
	}

	private static void AddSaturateSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.AddSaturate);
		Print("AddSaturate<sbyte>", expected);
		Check264("AddSaturate<sbyte>", sbytes, sbytesOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<sbyte>", sbytes, sbytesOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<sbyte>", sbytes, sbytesOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<sbyte>", sbytes, sbytesOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<sbyte>", sbytes, sbytesOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.AddSaturate);
		Print("AddSaturate<byte>", expected);
		Check264("AddSaturate<byte>", bytes, bytesOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<byte>", bytes, bytesOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<byte>", bytes, bytesOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<byte>", bytes, bytesOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<byte>", bytes, bytesOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.AddSaturate);
		Print("AddSaturate<short>", expected);
		Check264("AddSaturate<short>", shorts, shortsOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<short>", shorts, shortsOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<short>", shorts, shortsOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<short>", shorts, shortsOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<short>", shorts, shortsOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.AddSaturate);
		Print("AddSaturate<ushort>", expected);
		Check264("AddSaturate<ushort>", ushorts, ushortsOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<ushort>", ushorts, ushortsOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<ushort>", ushorts, ushortsOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<ushort>", ushorts, ushortsOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<ushort>", ushorts, ushortsOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateInt()
	{
		int[] expected = Each(ints, intsOther, Plain.AddSaturate);
		Print("AddSaturate<int>", expected);
		Check264("AddSaturate<int>", ints, intsOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<int>", ints, intsOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<int>", ints, intsOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<int>", ints, intsOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<int>", ints, intsOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.AddSaturate);
		Print("AddSaturate<uint>", expected);
		Check264("AddSaturate<uint>", uints, uintsOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<uint>", uints, uintsOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<uint>", uints, uintsOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<uint>", uints, uintsOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<uint>", uints, uintsOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateLong()
	{
		long[] expected = Each(longs, longsOther, Plain.AddSaturate);
		Print("AddSaturate<long>", expected);
		Check264("AddSaturate<long>", longs, longsOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<long>", longs, longsOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<long>", longs, longsOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<long>", longs, longsOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<long>", longs, longsOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.AddSaturate);
		Print("AddSaturate<ulong>", expected);
		Check264("AddSaturate<ulong>", ulongs, ulongsOther, expected, Vector64.AddSaturate);
		Check2128("AddSaturate<ulong>", ulongs, ulongsOther, expected, Vector128.AddSaturate);
		Check2256("AddSaturate<ulong>", ulongs, ulongsOther, expected, Vector256.AddSaturate);
		Check2512("AddSaturate<ulong>", ulongs, ulongsOther, expected, Vector512.AddSaturate);
		Check2N("AddSaturate<ulong>", ulongs, ulongsOther, expected, Vector.AddSaturate);
	}

	private static void AddSaturateFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.AddSaturate);
		Print("AddSaturate<float>", expected);
		Check264("AddSaturate<float>", floats, floatsOther, expected, Vector64.AddSaturate, Number);
		Check2128("AddSaturate<float>", floats, floatsOther, expected, Vector128.AddSaturate, Number);
		Check2256("AddSaturate<float>", floats, floatsOther, expected, Vector256.AddSaturate, Number);
		Check2512("AddSaturate<float>", floats, floatsOther, expected, Vector512.AddSaturate, Number);
		Check2N("AddSaturate<float>", floats, floatsOther, expected, Vector.AddSaturate, Number);
	}

	private static void AddSaturateDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.AddSaturate);
		Print("AddSaturate<double>", expected);
		Check264("AddSaturate<double>", doubles, doublesOther, expected, Vector64.AddSaturate, Number);
		Check2128("AddSaturate<double>", doubles, doublesOther, expected, Vector128.AddSaturate, Number);
		Check2256("AddSaturate<double>", doubles, doublesOther, expected, Vector256.AddSaturate, Number);
		Check2512("AddSaturate<double>", doubles, doublesOther, expected, Vector512.AddSaturate, Number);
		Check2N("AddSaturate<double>", doubles, doublesOther, expected, Vector.AddSaturate, Number);
	}

	private static void SubtractSaturateSByte()
	{
		sbyte[] expected = Each(sbytes, sbytesOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<sbyte>", expected);
		Check264("SubtractSaturate<sbyte>", sbytes, sbytesOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<sbyte>", sbytes, sbytesOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<sbyte>", sbytes, sbytesOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<sbyte>", sbytes, sbytesOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<sbyte>", sbytes, sbytesOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateByte()
	{
		byte[] expected = Each(bytes, bytesOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<byte>", expected);
		Check264("SubtractSaturate<byte>", bytes, bytesOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<byte>", bytes, bytesOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<byte>", bytes, bytesOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<byte>", bytes, bytesOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<byte>", bytes, bytesOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateShort()
	{
		short[] expected = Each(shorts, shortsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<short>", expected);
		Check264("SubtractSaturate<short>", shorts, shortsOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<short>", shorts, shortsOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<short>", shorts, shortsOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<short>", shorts, shortsOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<short>", shorts, shortsOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateUShort()
	{
		ushort[] expected = Each(ushorts, ushortsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<ushort>", expected);
		Check264("SubtractSaturate<ushort>", ushorts, ushortsOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<ushort>", ushorts, ushortsOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<ushort>", ushorts, ushortsOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<ushort>", ushorts, ushortsOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<ushort>", ushorts, ushortsOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateInt()
	{
		int[] expected = Each(ints, intsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<int>", expected);
		Check264("SubtractSaturate<int>", ints, intsOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<int>", ints, intsOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<int>", ints, intsOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<int>", ints, intsOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<int>", ints, intsOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateUInt()
	{
		uint[] expected = Each(uints, uintsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<uint>", expected);
		Check264("SubtractSaturate<uint>", uints, uintsOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<uint>", uints, uintsOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<uint>", uints, uintsOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<uint>", uints, uintsOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<uint>", uints, uintsOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateLong()
	{
		long[] expected = Each(longs, longsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<long>", expected);
		Check264("SubtractSaturate<long>", longs, longsOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<long>", longs, longsOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<long>", longs, longsOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<long>", longs, longsOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<long>", longs, longsOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateULong()
	{
		ulong[] expected = Each(ulongs, ulongsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<ulong>", expected);
		Check264("SubtractSaturate<ulong>", ulongs, ulongsOther, expected, Vector64.SubtractSaturate);
		Check2128("SubtractSaturate<ulong>", ulongs, ulongsOther, expected, Vector128.SubtractSaturate);
		Check2256("SubtractSaturate<ulong>", ulongs, ulongsOther, expected, Vector256.SubtractSaturate);
		Check2512("SubtractSaturate<ulong>", ulongs, ulongsOther, expected, Vector512.SubtractSaturate);
		Check2N("SubtractSaturate<ulong>", ulongs, ulongsOther, expected, Vector.SubtractSaturate);
	}

	private static void SubtractSaturateFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<float>", expected);
		Check264("SubtractSaturate<float>", floats, floatsOther, expected, Vector64.SubtractSaturate, Number);
		Check2128("SubtractSaturate<float>", floats, floatsOther, expected, Vector128.SubtractSaturate, Number);
		Check2256("SubtractSaturate<float>", floats, floatsOther, expected, Vector256.SubtractSaturate, Number);
		Check2512("SubtractSaturate<float>", floats, floatsOther, expected, Vector512.SubtractSaturate, Number);
		Check2N("SubtractSaturate<float>", floats, floatsOther, expected, Vector.SubtractSaturate, Number);
	}

	private static void SubtractSaturateDouble()
	{
		double[] expected = Each(doubles, doublesOther, Plain.SubtractSaturate);
		Print("SubtractSaturate<double>", expected);
		Check264("SubtractSaturate<double>", doubles, doublesOther, expected, Vector64.SubtractSaturate, Number);
		Check2128("SubtractSaturate<double>", doubles, doublesOther, expected, Vector128.SubtractSaturate, Number);
		Check2256("SubtractSaturate<double>", doubles, doublesOther, expected, Vector256.SubtractSaturate, Number);
		Check2512("SubtractSaturate<double>", doubles, doublesOther, expected, Vector512.SubtractSaturate, Number);
		Check2N("SubtractSaturate<double>", doubles, doublesOther, expected, Vector.SubtractSaturate, Number);
	}

	private static void FusedMultiplyAddFloat()
	{
		float[] expected = Each(floats, floatsOther, floatsThird, Plain.FusedMultiplyAdd);
		Print("FusedMultiplyAdd<float>", expected);
		Check364("FusedMultiplyAdd<float>", floats, floatsOther, floatsThird, expected, Vector64.FusedMultiplyAdd, Number);
		Check3128("FusedMultiplyAdd<float>", floats, floatsOther, floatsThird, expected, Vector128.FusedMultiplyAdd, Number);
		Check3256("FusedMultiplyAdd<float>", floats, floatsOther, floatsThird, expected, Vector256.FusedMultiplyAdd, Number);
		Check3512("FusedMultiplyAdd<float>", floats, floatsOther, floatsThird, expected, Vector512.FusedMultiplyAdd, Number);
		Check3N("FusedMultiplyAdd<float>", floats, floatsOther, floatsThird, expected, Vector.FusedMultiplyAdd, Number);
	}

	private static void MultiplyAddEstimateFloat()
	{
		float[] expected = Each(floats, floatsOther, floatsThird, Plain.FusedMultiplyAdd);
		Print("MultiplyAddEstimate<float>", expected);
		Check364("MultiplyAddEstimate<float>", floats, floatsOther, floatsThird, expected, Vector64.MultiplyAddEstimate, Number);
		Check3128("MultiplyAddEstimate<float>", floats, floatsOther, floatsThird, expected, Vector128.MultiplyAddEstimate, Number);
		Check3256("MultiplyAddEstimate<float>", floats, floatsOther, floatsThird, expected, Vector256.MultiplyAddEstimate, Number);
		Check3512("MultiplyAddEstimate<float>", floats, floatsOther, floatsThird, expected, Vector512.MultiplyAddEstimate, Number);
		Check3N("MultiplyAddEstimate<float>", floats, floatsOther, floatsThird, expected, Vector.MultiplyAddEstimate, Number);
	}

	private static void LerpFloat()
	{
		float[] expected = Each(floats, floatsOther, floatsTame, Plain.Lerp);
		Print("Lerp<float>", expected);
		Check364("Lerp<float>", floats, floatsOther, floatsTame, expected, Vector64.Lerp, Number);
		Check3128("Lerp<float>", floats, floatsOther, floatsTame, expected, Vector128.Lerp, Number);
		Check3256("Lerp<float>", floats, floatsOther, floatsTame, expected, Vector256.Lerp, Number);
		Check3512("Lerp<float>", floats, floatsOther, floatsTame, expected, Vector512.Lerp, Number);
		Check3N("Lerp<float>", floats, floatsOther, floatsTame, expected, Vector.Lerp, Number);
	}

	private static void RoundToEvenFloat()
	{
		float[] expected = Each(floats, value => MathF.Round(value, MidpointRounding.ToEven));
		Print("Round<float> ToEven", expected);
		Check164("Round<float> ToEven", floats, expected, vector => Vector64.Round(vector, MidpointRounding.ToEven), Number);
		Check1128("Round<float> ToEven", floats, expected, vector => Vector128.Round(vector, MidpointRounding.ToEven), Number);
		Check1256("Round<float> ToEven", floats, expected, vector => Vector256.Round(vector, MidpointRounding.ToEven), Number);
		Check1512("Round<float> ToEven", floats, expected, vector => Vector512.Round(vector, MidpointRounding.ToEven), Number);
		Check1N("Round<float> ToEven", floats, expected, vector => Vector.Round(vector, MidpointRounding.ToEven), Number);
	}

	private static void RoundAwayFromZeroFloat()
	{
		float[] expected = Each(floats, value => MathF.Round(value, MidpointRounding.AwayFromZero));
		Print("Round<float> AwayFromZero", expected);
		Check164("Round<float> AwayFromZero", floats, expected, vector => Vector64.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1128("Round<float> AwayFromZero", floats, expected, vector => Vector128.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1256("Round<float> AwayFromZero", floats, expected, vector => Vector256.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1512("Round<float> AwayFromZero", floats, expected, vector => Vector512.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1N("Round<float> AwayFromZero", floats, expected, vector => Vector.Round(vector, MidpointRounding.AwayFromZero), Number);
	}

	private static void RoundToZeroFloat()
	{
		float[] expected = Each(floats, value => MathF.Round(value, MidpointRounding.ToZero));
		Print("Round<float> ToZero", expected);
		Check164("Round<float> ToZero", floats, expected, vector => Vector64.Round(vector, MidpointRounding.ToZero), Number);
		Check1128("Round<float> ToZero", floats, expected, vector => Vector128.Round(vector, MidpointRounding.ToZero), Number);
		Check1256("Round<float> ToZero", floats, expected, vector => Vector256.Round(vector, MidpointRounding.ToZero), Number);
		Check1512("Round<float> ToZero", floats, expected, vector => Vector512.Round(vector, MidpointRounding.ToZero), Number);
		Check1N("Round<float> ToZero", floats, expected, vector => Vector.Round(vector, MidpointRounding.ToZero), Number);
	}

	private static void RoundToNegativeInfinityFloat()
	{
		float[] expected = Each(floats, value => MathF.Round(value, MidpointRounding.ToNegativeInfinity));
		Print("Round<float> ToNegativeInfinity", expected);
		Check164("Round<float> ToNegativeInfinity", floats, expected, vector => Vector64.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1128("Round<float> ToNegativeInfinity", floats, expected, vector => Vector128.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1256("Round<float> ToNegativeInfinity", floats, expected, vector => Vector256.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1512("Round<float> ToNegativeInfinity", floats, expected, vector => Vector512.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1N("Round<float> ToNegativeInfinity", floats, expected, vector => Vector.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
	}

	private static void RoundToPositiveInfinityFloat()
	{
		float[] expected = Each(floats, value => MathF.Round(value, MidpointRounding.ToPositiveInfinity));
		Print("Round<float> ToPositiveInfinity", expected);
		Check164("Round<float> ToPositiveInfinity", floats, expected, vector => Vector64.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1128("Round<float> ToPositiveInfinity", floats, expected, vector => Vector128.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1256("Round<float> ToPositiveInfinity", floats, expected, vector => Vector256.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1512("Round<float> ToPositiveInfinity", floats, expected, vector => Vector512.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1N("Round<float> ToPositiveInfinity", floats, expected, vector => Vector.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
	}

	private static void FusedMultiplyAddDouble()
	{
		double[] expected = Each(doubles, doublesOther, doublesThird, Plain.FusedMultiplyAdd);
		Print("FusedMultiplyAdd<double>", expected);
		Check364("FusedMultiplyAdd<double>", doubles, doublesOther, doublesThird, expected, Vector64.FusedMultiplyAdd, Number);
		Check3128("FusedMultiplyAdd<double>", doubles, doublesOther, doublesThird, expected, Vector128.FusedMultiplyAdd, Number);
		Check3256("FusedMultiplyAdd<double>", doubles, doublesOther, doublesThird, expected, Vector256.FusedMultiplyAdd, Number);
		Check3512("FusedMultiplyAdd<double>", doubles, doublesOther, doublesThird, expected, Vector512.FusedMultiplyAdd, Number);
		Check3N("FusedMultiplyAdd<double>", doubles, doublesOther, doublesThird, expected, Vector.FusedMultiplyAdd, Number);
	}

	private static void MultiplyAddEstimateDouble()
	{
		double[] expected = Each(doubles, doublesOther, doublesThird, Plain.FusedMultiplyAdd);
		Print("MultiplyAddEstimate<double>", expected);
		Check364("MultiplyAddEstimate<double>", doubles, doublesOther, doublesThird, expected, Vector64.MultiplyAddEstimate, Number);
		Check3128("MultiplyAddEstimate<double>", doubles, doublesOther, doublesThird, expected, Vector128.MultiplyAddEstimate, Number);
		Check3256("MultiplyAddEstimate<double>", doubles, doublesOther, doublesThird, expected, Vector256.MultiplyAddEstimate, Number);
		Check3512("MultiplyAddEstimate<double>", doubles, doublesOther, doublesThird, expected, Vector512.MultiplyAddEstimate, Number);
		Check3N("MultiplyAddEstimate<double>", doubles, doublesOther, doublesThird, expected, Vector.MultiplyAddEstimate, Number);
	}

	private static void LerpDouble()
	{
		double[] expected = Each(doubles, doublesOther, doublesTame, Plain.Lerp);
		Print("Lerp<double>", expected);
		Check364("Lerp<double>", doubles, doublesOther, doublesTame, expected, Vector64.Lerp, Number);
		Check3128("Lerp<double>", doubles, doublesOther, doublesTame, expected, Vector128.Lerp, Number);
		Check3256("Lerp<double>", doubles, doublesOther, doublesTame, expected, Vector256.Lerp, Number);
		Check3512("Lerp<double>", doubles, doublesOther, doublesTame, expected, Vector512.Lerp, Number);
		Check3N("Lerp<double>", doubles, doublesOther, doublesTame, expected, Vector.Lerp, Number);
	}

	private static void RoundToEvenDouble()
	{
		double[] expected = Each(doubles, value => Math.Round(value, MidpointRounding.ToEven));
		Print("Round<double> ToEven", expected);
		Check164("Round<double> ToEven", doubles, expected, vector => Vector64.Round(vector, MidpointRounding.ToEven), Number);
		Check1128("Round<double> ToEven", doubles, expected, vector => Vector128.Round(vector, MidpointRounding.ToEven), Number);
		Check1256("Round<double> ToEven", doubles, expected, vector => Vector256.Round(vector, MidpointRounding.ToEven), Number);
		Check1512("Round<double> ToEven", doubles, expected, vector => Vector512.Round(vector, MidpointRounding.ToEven), Number);
		Check1N("Round<double> ToEven", doubles, expected, vector => Vector.Round(vector, MidpointRounding.ToEven), Number);
	}

	private static void RoundAwayFromZeroDouble()
	{
		double[] expected = Each(doubles, value => Math.Round(value, MidpointRounding.AwayFromZero));
		Print("Round<double> AwayFromZero", expected);
		Check164("Round<double> AwayFromZero", doubles, expected, vector => Vector64.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1128("Round<double> AwayFromZero", doubles, expected, vector => Vector128.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1256("Round<double> AwayFromZero", doubles, expected, vector => Vector256.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1512("Round<double> AwayFromZero", doubles, expected, vector => Vector512.Round(vector, MidpointRounding.AwayFromZero), Number);
		Check1N("Round<double> AwayFromZero", doubles, expected, vector => Vector.Round(vector, MidpointRounding.AwayFromZero), Number);
	}

	private static void RoundToZeroDouble()
	{
		double[] expected = Each(doubles, value => Math.Round(value, MidpointRounding.ToZero));
		Print("Round<double> ToZero", expected);
		Check164("Round<double> ToZero", doubles, expected, vector => Vector64.Round(vector, MidpointRounding.ToZero), Number);
		Check1128("Round<double> ToZero", doubles, expected, vector => Vector128.Round(vector, MidpointRounding.ToZero), Number);
		Check1256("Round<double> ToZero", doubles, expected, vector => Vector256.Round(vector, MidpointRounding.ToZero), Number);
		Check1512("Round<double> ToZero", doubles, expected, vector => Vector512.Round(vector, MidpointRounding.ToZero), Number);
		Check1N("Round<double> ToZero", doubles, expected, vector => Vector.Round(vector, MidpointRounding.ToZero), Number);
	}

	private static void RoundToNegativeInfinityDouble()
	{
		double[] expected = Each(doubles, value => Math.Round(value, MidpointRounding.ToNegativeInfinity));
		Print("Round<double> ToNegativeInfinity", expected);
		Check164("Round<double> ToNegativeInfinity", doubles, expected, vector => Vector64.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1128("Round<double> ToNegativeInfinity", doubles, expected, vector => Vector128.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1256("Round<double> ToNegativeInfinity", doubles, expected, vector => Vector256.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1512("Round<double> ToNegativeInfinity", doubles, expected, vector => Vector512.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
		Check1N("Round<double> ToNegativeInfinity", doubles, expected, vector => Vector.Round(vector, MidpointRounding.ToNegativeInfinity), Number);
	}

	private static void RoundToPositiveInfinityDouble()
	{
		double[] expected = Each(doubles, value => Math.Round(value, MidpointRounding.ToPositiveInfinity));
		Print("Round<double> ToPositiveInfinity", expected);
		Check164("Round<double> ToPositiveInfinity", doubles, expected, vector => Vector64.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1128("Round<double> ToPositiveInfinity", doubles, expected, vector => Vector128.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1256("Round<double> ToPositiveInfinity", doubles, expected, vector => Vector256.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1512("Round<double> ToPositiveInfinity", doubles, expected, vector => Vector512.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
		Check1N("Round<double> ToPositiveInfinity", doubles, expected, vector => Vector.Round(vector, MidpointRounding.ToPositiveInfinity), Number);
	}

	private static void RoundWithAModeThatDoesNotExist()
	{
		try
		{
			Vector64.Round(Vector64<float>.Zero, (MidpointRounding)9);
			Fail("Vector64.Round with a mode that does not exist");
		}
		catch (ArgumentException)
		{
		}
		try
		{
			Vector128.Round(Vector128<float>.Zero, (MidpointRounding)9);
			Fail("Vector128.Round with a mode that does not exist");
		}
		catch (ArgumentException)
		{
		}
		try
		{
			Vector256.Round(Vector256<float>.Zero, (MidpointRounding)9);
			Fail("Vector256.Round with a mode that does not exist");
		}
		catch (ArgumentException)
		{
		}
		try
		{
			Vector512.Round(Vector512<float>.Zero, (MidpointRounding)9);
			Fail("Vector512.Round with a mode that does not exist");
		}
		catch (ArgumentException)
		{
		}
		try
		{
			Vector.Round(Vector<float>.Zero, (MidpointRounding)9);
			Fail("Vector.Round with a mode that does not exist");
		}
		catch (ArgumentException)
		{
		}
	}

	/// <summary>The functions. .NET computes them with vector code of its own and IL2X element by element with the functions of the C library, so the results are only held to be a few of the smallest steps apart, and none is printed.</summary>
	private static void CheckFunctions()
	{
		SinFloat();
		CosFloat();
		AsinFloat();
		ExpFloat();
		LogFloat();
		Log2Float();
		SinCosSineFloat();
		SinCosCosineFloat();
		DegreesToRadiansFloat();
		RadiansToDegreesFloat();
		HypotFloat();
		SinDouble();
		CosDouble();
		AsinDouble();
		ExpDouble();
		LogDouble();
		Log2Double();
		SinCosSineDouble();
		SinCosCosineDouble();
		DegreesToRadiansDouble();
		RadiansToDegreesDouble();
		HypotDouble();
		HypotOfLargeAndSmallNumbersDouble();
		Console.WriteLine("Sin, Cos, SinCos, Asin, Exp, Log, Log2, Hypot, DegreesToRadians, RadiansToDegrees: checked");
	}

	private static void SinFloat()
	{
		float[] expected = Each(floatsTame, value => MathF.Sin(value));
		Check164("Sin<float>", floatsTame, expected, Vector64.Sin, Close);
		Check1128("Sin<float>", floatsTame, expected, Vector128.Sin, Close);
		Check1256("Sin<float>", floatsTame, expected, Vector256.Sin, Close);
		Check1512("Sin<float>", floatsTame, expected, Vector512.Sin, Close);
		Check1N("Sin<float>", floatsTame, expected, Vector.Sin, Close);
	}

	private static void CosFloat()
	{
		float[] expected = Each(floatsTame, value => MathF.Cos(value));
		Check164("Cos<float>", floatsTame, expected, Vector64.Cos, Close);
		Check1128("Cos<float>", floatsTame, expected, Vector128.Cos, Close);
		Check1256("Cos<float>", floatsTame, expected, Vector256.Cos, Close);
		Check1512("Cos<float>", floatsTame, expected, Vector512.Cos, Close);
		Check1N("Cos<float>", floatsTame, expected, Vector.Cos, Close);
	}

	private static void AsinFloat()
	{
		float[] expected = Each(floatsTame, value => MathF.Asin(value));
		Check164("Asin<float>", floatsTame, expected, Vector64.Asin, Close);
		Check1128("Asin<float>", floatsTame, expected, Vector128.Asin, Close);
		Check1256("Asin<float>", floatsTame, expected, Vector256.Asin, Close);
		Check1512("Asin<float>", floatsTame, expected, Vector512.Asin, Close);
	}

	private static void ExpFloat()
	{
		float[] expected = Each(floatsThird, value => MathF.Exp(value));
		Check164("Exp<float>", floatsThird, expected, Vector64.Exp, Close);
		Check1128("Exp<float>", floatsThird, expected, Vector128.Exp, Close);
		Check1256("Exp<float>", floatsThird, expected, Vector256.Exp, Close);
		Check1512("Exp<float>", floatsThird, expected, Vector512.Exp, Close);
		Check1N("Exp<float>", floatsThird, expected, Vector.Exp, Close);
	}

	private static void LogFloat()
	{
		float[] expected = Each(floatsThird, value => MathF.Log(value));
		Check164("Log<float>", floatsThird, expected, Vector64.Log, Close);
		Check1128("Log<float>", floatsThird, expected, Vector128.Log, Close);
		Check1256("Log<float>", floatsThird, expected, Vector256.Log, Close);
		Check1512("Log<float>", floatsThird, expected, Vector512.Log, Close);
		Check1N("Log<float>", floatsThird, expected, Vector.Log, Close);
	}

	private static void Log2Float()
	{
		float[] expected = Each(floatsThird, value => MathF.Log2(value));
		Check164("Log2<float>", floatsThird, expected, Vector64.Log2, Close);
		Check1128("Log2<float>", floatsThird, expected, Vector128.Log2, Close);
		Check1256("Log2<float>", floatsThird, expected, Vector256.Log2, Close);
		Check1512("Log2<float>", floatsThird, expected, Vector512.Log2, Close);
		Check1N("Log2<float>", floatsThird, expected, Vector.Log2, Close);
	}

	private static void SinCosSineFloat()
	{
		float[] expected = Each(floatsTame, value => MathF.Sin(value));
		Check164("SinCos<float> sine", floatsTame, expected, vector => Vector64.SinCos(vector).Sin, Close);
		Check1128("SinCos<float> sine", floatsTame, expected, vector => Vector128.SinCos(vector).Sin, Close);
		Check1256("SinCos<float> sine", floatsTame, expected, vector => Vector256.SinCos(vector).Sin, Close);
		Check1512("SinCos<float> sine", floatsTame, expected, vector => Vector512.SinCos(vector).Sin, Close);
	}

	private static void SinCosCosineFloat()
	{
		float[] expected = Each(floatsTame, value => MathF.Cos(value));
		Check164("SinCos<float> cosine", floatsTame, expected, vector => Vector64.SinCos(vector).Cos, Close);
		Check1128("SinCos<float> cosine", floatsTame, expected, vector => Vector128.SinCos(vector).Cos, Close);
		Check1256("SinCos<float> cosine", floatsTame, expected, vector => Vector256.SinCos(vector).Cos, Close);
		Check1512("SinCos<float> cosine", floatsTame, expected, vector => Vector512.SinCos(vector).Cos, Close);
	}

	private static void DegreesToRadiansFloat()
	{
		float[] expected = Each(floatsThird, Plain.DegreesToRadians);
		Check164("DegreesToRadians<float>", floatsThird, expected, Vector64.DegreesToRadians, Close);
		Check1128("DegreesToRadians<float>", floatsThird, expected, Vector128.DegreesToRadians, Close);
		Check1256("DegreesToRadians<float>", floatsThird, expected, Vector256.DegreesToRadians, Close);
		Check1512("DegreesToRadians<float>", floatsThird, expected, Vector512.DegreesToRadians, Close);
		Check1N("DegreesToRadians<float>", floatsThird, expected, Vector.DegreesToRadians, Close);
	}

	private static void RadiansToDegreesFloat()
	{
		float[] expected = Each(floatsThird, Plain.RadiansToDegrees);
		Check164("RadiansToDegrees<float>", floatsThird, expected, Vector64.RadiansToDegrees, Close);
		Check1128("RadiansToDegrees<float>", floatsThird, expected, Vector128.RadiansToDegrees, Close);
		Check1256("RadiansToDegrees<float>", floatsThird, expected, Vector256.RadiansToDegrees, Close);
		Check1512("RadiansToDegrees<float>", floatsThird, expected, Vector512.RadiansToDegrees, Close);
		Check1N("RadiansToDegrees<float>", floatsThird, expected, Vector.RadiansToDegrees, Close);
	}

	private static void HypotFloat()
	{
		float[] expected = Each(floats, floatsOther, Plain.Hypot);
		Check264("Hypot<float>", floats, floatsOther, expected, Vector64.Hypot, Close);
		Check2128("Hypot<float>", floats, floatsOther, expected, Vector128.Hypot, Close);
		Check2256("Hypot<float>", floats, floatsOther, expected, Vector256.Hypot, Close);
		Check2512("Hypot<float>", floats, floatsOther, expected, Vector512.Hypot, Close);
		Check2N("Hypot<float>", floats, floatsOther, expected, Vector.Hypot, Close);
	}

	private static void SinDouble()
	{
		double[] expected = Each(doublesTame, value => Math.Sin(value));
		Check164("Sin<double>", doublesTame, expected, Vector64.Sin, Close);
		Check1128("Sin<double>", doublesTame, expected, Vector128.Sin, Close);
		Check1256("Sin<double>", doublesTame, expected, Vector256.Sin, Close);
		Check1512("Sin<double>", doublesTame, expected, Vector512.Sin, Close);
		Check1N("Sin<double>", doublesTame, expected, Vector.Sin, Close);
	}

	private static void CosDouble()
	{
		double[] expected = Each(doublesTame, value => Math.Cos(value));
		Check164("Cos<double>", doublesTame, expected, Vector64.Cos, Close);
		Check1128("Cos<double>", doublesTame, expected, Vector128.Cos, Close);
		Check1256("Cos<double>", doublesTame, expected, Vector256.Cos, Close);
		Check1512("Cos<double>", doublesTame, expected, Vector512.Cos, Close);
		Check1N("Cos<double>", doublesTame, expected, Vector.Cos, Close);
	}

	private static void AsinDouble()
	{
		double[] expected = Each(doublesTame, value => Math.Asin(value));
		Check164("Asin<double>", doublesTame, expected, Vector64.Asin, Close);
		Check1128("Asin<double>", doublesTame, expected, Vector128.Asin, Close);
		Check1256("Asin<double>", doublesTame, expected, Vector256.Asin, Close);
		Check1512("Asin<double>", doublesTame, expected, Vector512.Asin, Close);
	}

	private static void ExpDouble()
	{
		double[] expected = Each(doublesThird, value => Math.Exp(value));
		Check164("Exp<double>", doublesThird, expected, Vector64.Exp, Close);
		Check1128("Exp<double>", doublesThird, expected, Vector128.Exp, Close);
		Check1256("Exp<double>", doublesThird, expected, Vector256.Exp, Close);
		Check1512("Exp<double>", doublesThird, expected, Vector512.Exp, Close);
		Check1N("Exp<double>", doublesThird, expected, Vector.Exp, Close);
	}

	private static void LogDouble()
	{
		double[] expected = Each(doublesThird, value => Math.Log(value));
		Check164("Log<double>", doublesThird, expected, Vector64.Log, Close);
		Check1128("Log<double>", doublesThird, expected, Vector128.Log, Close);
		Check1256("Log<double>", doublesThird, expected, Vector256.Log, Close);
		Check1512("Log<double>", doublesThird, expected, Vector512.Log, Close);
		Check1N("Log<double>", doublesThird, expected, Vector.Log, Close);
	}

	private static void Log2Double()
	{
		double[] expected = Each(doublesThird, value => Math.Log2(value));
		Check164("Log2<double>", doublesThird, expected, Vector64.Log2, Close);
		Check1128("Log2<double>", doublesThird, expected, Vector128.Log2, Close);
		Check1256("Log2<double>", doublesThird, expected, Vector256.Log2, Close);
		Check1512("Log2<double>", doublesThird, expected, Vector512.Log2, Close);
		Check1N("Log2<double>", doublesThird, expected, Vector.Log2, Close);
	}

	private static void SinCosSineDouble()
	{
		double[] expected = Each(doublesTame, value => Math.Sin(value));
		Check164("SinCos<double> sine", doublesTame, expected, vector => Vector64.SinCos(vector).Sin, Close);
		Check1128("SinCos<double> sine", doublesTame, expected, vector => Vector128.SinCos(vector).Sin, Close);
		Check1256("SinCos<double> sine", doublesTame, expected, vector => Vector256.SinCos(vector).Sin, Close);
		Check1512("SinCos<double> sine", doublesTame, expected, vector => Vector512.SinCos(vector).Sin, Close);
	}

	private static void SinCosCosineDouble()
	{
		double[] expected = Each(doublesTame, value => Math.Cos(value));
		Check164("SinCos<double> cosine", doublesTame, expected, vector => Vector64.SinCos(vector).Cos, Close);
		Check1128("SinCos<double> cosine", doublesTame, expected, vector => Vector128.SinCos(vector).Cos, Close);
		Check1256("SinCos<double> cosine", doublesTame, expected, vector => Vector256.SinCos(vector).Cos, Close);
		Check1512("SinCos<double> cosine", doublesTame, expected, vector => Vector512.SinCos(vector).Cos, Close);
	}

	private static void DegreesToRadiansDouble()
	{
		double[] expected = Each(doublesThird, Plain.DegreesToRadians);
		Check164("DegreesToRadians<double>", doublesThird, expected, Vector64.DegreesToRadians, Close);
		Check1128("DegreesToRadians<double>", doublesThird, expected, Vector128.DegreesToRadians, Close);
		Check1256("DegreesToRadians<double>", doublesThird, expected, Vector256.DegreesToRadians, Close);
		Check1512("DegreesToRadians<double>", doublesThird, expected, Vector512.DegreesToRadians, Close);
		Check1N("DegreesToRadians<double>", doublesThird, expected, Vector.DegreesToRadians, Close);
	}

	private static void RadiansToDegreesDouble()
	{
		double[] expected = Each(doublesThird, Plain.RadiansToDegrees);
		Check164("RadiansToDegrees<double>", doublesThird, expected, Vector64.RadiansToDegrees, Close);
		Check1128("RadiansToDegrees<double>", doublesThird, expected, Vector128.RadiansToDegrees, Close);
		Check1256("RadiansToDegrees<double>", doublesThird, expected, Vector256.RadiansToDegrees, Close);
		Check1512("RadiansToDegrees<double>", doublesThird, expected, Vector512.RadiansToDegrees, Close);
		Check1N("RadiansToDegrees<double>", doublesThird, expected, Vector.RadiansToDegrees, Close);
	}

	private static void HypotDouble()
	{
		double[] expected = Each(doublesThird, doublesTame, Plain.Hypot);
		Check264("Hypot<double>", doublesThird, doublesTame, expected, Vector64.Hypot, Close);
		Check2128("Hypot<double>", doublesThird, doublesTame, expected, Vector128.Hypot, Close);
		Check2256("Hypot<double>", doublesThird, doublesTame, expected, Vector256.Hypot, Close);
		Check2512("Hypot<double>", doublesThird, doublesTame, expected, Vector512.Hypot, Close);
		Check2N("Hypot<double>", doublesThird, doublesTame, expected, Vector.Hypot, Close);
	}

	private static void HypotOfLargeAndSmallNumbersDouble()
	{
		double[] x = { double.PositiveInfinity, double.NaN, double.NaN, 3e300, 3e-310, -5e-324, 0.0, 1e200, double.NegativeInfinity, -6e160, 1.0, 9e-200, 0.0, 2.5, 12.0, -8e250 };
		double[] y = { double.NaN, double.NegativeInfinity, 1.0, 4e300, 4e-310, 0.0, -0.0, 1.0, 2.0, 8e160, 1e-200, 1.2e-199, 7.0, double.NaN, -5.0, 1.5e251 };
		double[] expected = { double.PositiveInfinity, double.PositiveInfinity, double.NaN, 5e300, 5e-310, 5e-324, 0.0, 1e200, double.PositiveInfinity, 1e161, 1.0, 1.5e-199, 7.0, double.NaN, 13.0, 1.7e251 };
		Check264("Hypot<double> of large and small numbers", x, y, expected, Vector64.Hypot, Close);
		Check2128("Hypot<double> of large and small numbers", x, y, expected, Vector128.Hypot, Close);
		Check2256("Hypot<double> of large and small numbers", x, y, expected, Vector256.Hypot, Close);
		Check2512("Hypot<double> of large and small numbers", x, y, expected, Vector512.Hypot, Close);
		Check2N("Hypot<double> of large and small numbers", x, y, expected, Vector.Hypot, Close);
	}

	/// <summary>The methods that put the elements of one or two vectors into another order.</summary>
	private static void CheckOrder()
	{
		OrderSByte();
		OrderByte();
		OrderShort();
		OrderUShort();
		OrderInt();
		OrderUInt();
		OrderLong();
		OrderULong();
		OrderFloat();
		OrderDouble();
		Console.WriteLine("Reverse, Zip, ZipLower, ZipUpper, Unzip, UnzipEven, UnzipOdd, ConcatLowerLower, ConcatLowerUpper, ConcatUpperLower, ConcatUpperUpper: checked");
	}

	private static void OrderSByte()
	{
		Order64("sbyte", sbytes, sbytesOther);
		Order128("sbyte", sbytes, sbytesOther);
		Order256("sbyte", sbytes, sbytesOther);
		Order512("sbyte", sbytes, sbytesOther);
		OrderN("sbyte", sbytes, sbytesOther);
	}

	private static void OrderByte()
	{
		Order64("byte", bytes, bytesOther);
		Order128("byte", bytes, bytesOther);
		Order256("byte", bytes, bytesOther);
		Order512("byte", bytes, bytesOther);
		OrderN("byte", bytes, bytesOther);
	}

	private static void OrderShort()
	{
		Order64("short", shorts, shortsOther);
		Order128("short", shorts, shortsOther);
		Order256("short", shorts, shortsOther);
		Order512("short", shorts, shortsOther);
		OrderN("short", shorts, shortsOther);
	}

	private static void OrderUShort()
	{
		Order64("ushort", ushorts, ushortsOther);
		Order128("ushort", ushorts, ushortsOther);
		Order256("ushort", ushorts, ushortsOther);
		Order512("ushort", ushorts, ushortsOther);
		OrderN("ushort", ushorts, ushortsOther);
	}

	private static void OrderInt()
	{
		Order64("int", ints, intsOther);
		Order128("int", ints, intsOther);
		Order256("int", ints, intsOther);
		Order512("int", ints, intsOther);
		OrderN("int", ints, intsOther);
	}

	private static void OrderUInt()
	{
		Order64("uint", uints, uintsOther);
		Order128("uint", uints, uintsOther);
		Order256("uint", uints, uintsOther);
		Order512("uint", uints, uintsOther);
		OrderN("uint", uints, uintsOther);
	}

	private static void OrderLong()
	{
		Order64("long", longs, longsOther);
		Order128("long", longs, longsOther);
		Order256("long", longs, longsOther);
		Order512("long", longs, longsOther);
		OrderN("long", longs, longsOther);
	}

	private static void OrderULong()
	{
		Order64("ulong", ulongs, ulongsOther);
		Order128("ulong", ulongs, ulongsOther);
		Order256("ulong", ulongs, ulongsOther);
		Order512("ulong", ulongs, ulongsOther);
		OrderN("ulong", ulongs, ulongsOther);
	}

	private static void OrderFloat()
	{
		Order64("float", floats, floatsOther);
		Order128("float", floats, floatsOther);
		Order256("float", floats, floatsOther);
		Order512("float", floats, floatsOther);
		OrderN("float", floats, floatsOther);
	}

	private static void OrderDouble()
	{
		Order64("double", doubles, doublesOther);
		Order128("double", doubles, doublesOther);
		Order256("double", doubles, doublesOther);
		Order512("double", doubles, doublesOther);
		OrderN("double", doubles, doublesOther);
	}

	/// <summary>The methods that make elements of half or twice the size.</summary>
	private static void CheckSizes()
	{
		NarrowShort();
		NarrowWithSaturationShort();
		WidenSByte();
		NarrowUShort();
		NarrowWithSaturationUShort();
		WidenByte();
		NarrowInt();
		NarrowWithSaturationInt();
		WidenShort();
		NarrowUInt();
		NarrowWithSaturationUInt();
		WidenUShort();
		NarrowLong();
		NarrowWithSaturationLong();
		WidenInt();
		NarrowULong();
		NarrowWithSaturationULong();
		WidenUInt();
		NarrowDouble();
		NarrowWithSaturationDouble();
		WidenFloat();
	}

	private static void NarrowShort()
	{
		sbyte[] lower = Convert(shorts, value => (sbyte)value), upper = Convert(shortsOther, value => (sbyte)value);
		Print("Narrow<short>", lower);
		Print("Narrow<short> upper", upper);
		Narrow64("Narrow<short>", shorts, shortsOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<short>", shorts, shortsOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<short>", shorts, shortsOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<short>", shorts, shortsOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationShort()
	{
		sbyte[] lower = Convert(shorts, value => value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value), upper = Convert(shortsOther, value => value < sbyte.MinValue ? sbyte.MinValue : value > sbyte.MaxValue ? sbyte.MaxValue : (sbyte)value);
		Print("NarrowWithSaturation<short>", lower);
		Print("NarrowWithSaturation<short> upper", upper);
		Narrow64("NarrowWithSaturation<short>", shorts, shortsOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<short>", shorts, shortsOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<short>", shorts, shortsOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<short>", shorts, shortsOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenSByte()
	{
		short[] expected = Convert(sbytes, value => (short)value);
		Print("Widen<sbyte>", expected);
		Widen64("WidenLower<sbyte> and WidenUpper<sbyte>", sbytes, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<sbyte>", sbytes, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<sbyte> and WidenUpper<sbyte>", sbytes, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<sbyte>", sbytes, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<sbyte> and WidenUpper<sbyte>", sbytes, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<sbyte>", sbytes, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<sbyte> and WidenUpper<sbyte>", sbytes, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<sbyte>", sbytes, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	private static void NarrowUShort()
	{
		byte[] lower = Convert(ushorts, value => (byte)value), upper = Convert(ushortsOther, value => (byte)value);
		Print("Narrow<ushort>", lower);
		Print("Narrow<ushort> upper", upper);
		Narrow64("Narrow<ushort>", ushorts, ushortsOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<ushort>", ushorts, ushortsOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<ushort>", ushorts, ushortsOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<ushort>", ushorts, ushortsOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationUShort()
	{
		byte[] lower = Convert(ushorts, value => value > byte.MaxValue ? byte.MaxValue : (byte)value), upper = Convert(ushortsOther, value => value > byte.MaxValue ? byte.MaxValue : (byte)value);
		Print("NarrowWithSaturation<ushort>", lower);
		Print("NarrowWithSaturation<ushort> upper", upper);
		Narrow64("NarrowWithSaturation<ushort>", ushorts, ushortsOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<ushort>", ushorts, ushortsOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<ushort>", ushorts, ushortsOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<ushort>", ushorts, ushortsOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenByte()
	{
		ushort[] expected = Convert(bytes, value => (ushort)value);
		Print("Widen<byte>", expected);
		Widen64("WidenLower<byte> and WidenUpper<byte>", bytes, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<byte>", bytes, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<byte> and WidenUpper<byte>", bytes, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<byte>", bytes, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<byte> and WidenUpper<byte>", bytes, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<byte>", bytes, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<byte> and WidenUpper<byte>", bytes, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<byte>", bytes, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	private static void NarrowInt()
	{
		short[] lower = Convert(ints, value => (short)value), upper = Convert(intsOther, value => (short)value);
		Print("Narrow<int>", lower);
		Print("Narrow<int> upper", upper);
		Narrow64("Narrow<int>", ints, intsOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<int>", ints, intsOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<int>", ints, intsOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<int>", ints, intsOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationInt()
	{
		short[] lower = Convert(ints, value => value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value), upper = Convert(intsOther, value => value < short.MinValue ? short.MinValue : value > short.MaxValue ? short.MaxValue : (short)value);
		Print("NarrowWithSaturation<int>", lower);
		Print("NarrowWithSaturation<int> upper", upper);
		Narrow64("NarrowWithSaturation<int>", ints, intsOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<int>", ints, intsOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<int>", ints, intsOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<int>", ints, intsOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenShort()
	{
		int[] expected = Convert(shorts, value => (int)value);
		Print("Widen<short>", expected);
		Widen64("WidenLower<short> and WidenUpper<short>", shorts, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<short>", shorts, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<short> and WidenUpper<short>", shorts, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<short>", shorts, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<short> and WidenUpper<short>", shorts, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<short>", shorts, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<short> and WidenUpper<short>", shorts, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<short>", shorts, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	private static void NarrowUInt()
	{
		ushort[] lower = Convert(uints, value => (ushort)value), upper = Convert(uintsOther, value => (ushort)value);
		Print("Narrow<uint>", lower);
		Print("Narrow<uint> upper", upper);
		Narrow64("Narrow<uint>", uints, uintsOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<uint>", uints, uintsOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<uint>", uints, uintsOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<uint>", uints, uintsOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationUInt()
	{
		ushort[] lower = Convert(uints, value => value > ushort.MaxValue ? ushort.MaxValue : (ushort)value), upper = Convert(uintsOther, value => value > ushort.MaxValue ? ushort.MaxValue : (ushort)value);
		Print("NarrowWithSaturation<uint>", lower);
		Print("NarrowWithSaturation<uint> upper", upper);
		Narrow64("NarrowWithSaturation<uint>", uints, uintsOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<uint>", uints, uintsOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<uint>", uints, uintsOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<uint>", uints, uintsOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenUShort()
	{
		uint[] expected = Convert(ushorts, value => (uint)value);
		Print("Widen<ushort>", expected);
		Widen64("WidenLower<ushort> and WidenUpper<ushort>", ushorts, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<ushort>", ushorts, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<ushort> and WidenUpper<ushort>", ushorts, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<ushort>", ushorts, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<ushort> and WidenUpper<ushort>", ushorts, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<ushort>", ushorts, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<ushort> and WidenUpper<ushort>", ushorts, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<ushort>", ushorts, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	private static void NarrowLong()
	{
		int[] lower = Convert(longs, value => (int)value), upper = Convert(longsOther, value => (int)value);
		Print("Narrow<long>", lower);
		Print("Narrow<long> upper", upper);
		Narrow64("Narrow<long>", longs, longsOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<long>", longs, longsOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<long>", longs, longsOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<long>", longs, longsOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationLong()
	{
		int[] lower = Convert(longs, value => value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value), upper = Convert(longsOther, value => value < int.MinValue ? int.MinValue : value > int.MaxValue ? int.MaxValue : (int)value);
		Print("NarrowWithSaturation<long>", lower);
		Print("NarrowWithSaturation<long> upper", upper);
		Narrow64("NarrowWithSaturation<long>", longs, longsOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<long>", longs, longsOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<long>", longs, longsOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<long>", longs, longsOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenInt()
	{
		long[] expected = Convert(ints, value => (long)value);
		Print("Widen<int>", expected);
		Widen64("WidenLower<int> and WidenUpper<int>", ints, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<int>", ints, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<int> and WidenUpper<int>", ints, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<int>", ints, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<int> and WidenUpper<int>", ints, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<int>", ints, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<int> and WidenUpper<int>", ints, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<int>", ints, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	private static void NarrowULong()
	{
		uint[] lower = Convert(ulongs, value => (uint)value), upper = Convert(ulongsOther, value => (uint)value);
		Print("Narrow<ulong>", lower);
		Print("Narrow<ulong> upper", upper);
		Narrow64("Narrow<ulong>", ulongs, ulongsOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<ulong>", ulongs, ulongsOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<ulong>", ulongs, ulongsOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<ulong>", ulongs, ulongsOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationULong()
	{
		uint[] lower = Convert(ulongs, value => value > uint.MaxValue ? uint.MaxValue : (uint)value), upper = Convert(ulongsOther, value => value > uint.MaxValue ? uint.MaxValue : (uint)value);
		Print("NarrowWithSaturation<ulong>", lower);
		Print("NarrowWithSaturation<ulong> upper", upper);
		Narrow64("NarrowWithSaturation<ulong>", ulongs, ulongsOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<ulong>", ulongs, ulongsOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<ulong>", ulongs, ulongsOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<ulong>", ulongs, ulongsOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenUInt()
	{
		ulong[] expected = Convert(uints, value => (ulong)value);
		Print("Widen<uint>", expected);
		Widen64("WidenLower<uint> and WidenUpper<uint>", uints, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<uint>", uints, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<uint> and WidenUpper<uint>", uints, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<uint>", uints, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<uint> and WidenUpper<uint>", uints, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<uint>", uints, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<uint> and WidenUpper<uint>", uints, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<uint>", uints, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	private static void NarrowDouble()
	{
		float[] lower = Convert(doubles, value => (float)value), upper = Convert(doublesOther, value => (float)value);
		Print("Narrow<double>", lower);
		Print("Narrow<double> upper", upper);
		Narrow64("Narrow<double>", doubles, doublesOther, lower, upper, Vector64.Narrow);
		Narrow128("Narrow<double>", doubles, doublesOther, lower, upper, Vector128.Narrow);
		Narrow256("Narrow<double>", doubles, doublesOther, lower, upper, Vector256.Narrow);
		Narrow512("Narrow<double>", doubles, doublesOther, lower, upper, Vector512.Narrow);
	}

	private static void NarrowWithSaturationDouble()
	{
		float[] lower = Convert(doubles, value => (float)value), upper = Convert(doublesOther, value => (float)value);
		Print("NarrowWithSaturation<double>", lower);
		Print("NarrowWithSaturation<double> upper", upper);
		Narrow64("NarrowWithSaturation<double>", doubles, doublesOther, lower, upper, Vector64.NarrowWithSaturation);
		Narrow128("NarrowWithSaturation<double>", doubles, doublesOther, lower, upper, Vector128.NarrowWithSaturation);
		Narrow256("NarrowWithSaturation<double>", doubles, doublesOther, lower, upper, Vector256.NarrowWithSaturation);
		Narrow512("NarrowWithSaturation<double>", doubles, doublesOther, lower, upper, Vector512.NarrowWithSaturation);
	}

	private static void WidenFloat()
	{
		double[] expected = Convert(floats, value => (double)value);
		Print("Widen<float>", expected);
		Widen64("WidenLower<float> and WidenUpper<float>", floats, expected, Vector64.WidenLower, Vector64.WidenUpper);
		Widen64("Widen<float>", floats, expected, source => Vector64.Widen(source).Lower, source => Vector64.Widen(source).Upper);
		Widen128("WidenLower<float> and WidenUpper<float>", floats, expected, Vector128.WidenLower, Vector128.WidenUpper);
		Widen128("Widen<float>", floats, expected, source => Vector128.Widen(source).Lower, source => Vector128.Widen(source).Upper);
		Widen256("WidenLower<float> and WidenUpper<float>", floats, expected, Vector256.WidenLower, Vector256.WidenUpper);
		Widen256("Widen<float>", floats, expected, source => Vector256.Widen(source).Lower, source => Vector256.Widen(source).Upper);
		Widen512("WidenLower<float> and WidenUpper<float>", floats, expected, Vector512.WidenLower, Vector512.WidenUpper);
		Widen512("Widen<float>", floats, expected, source => Vector512.Widen(source).Lower, source => Vector512.Widen(source).Upper);
	}

	/// <summary>The vectors whose elements follow from their index, and the constants.</summary>
	private static void CheckSequences()
	{
		Sequence64SByte();
		Sequence128SByte();
		Sequence256SByte();
		Sequence512SByte();
		SequenceNSByte();
		Sequence64Byte();
		Sequence128Byte();
		Sequence256Byte();
		Sequence512Byte();
		SequenceNByte();
		Sequence64Short();
		Sequence128Short();
		Sequence256Short();
		Sequence512Short();
		SequenceNShort();
		Sequence64UShort();
		Sequence128UShort();
		Sequence256UShort();
		Sequence512UShort();
		SequenceNUShort();
		Sequence64Int();
		Sequence128Int();
		Sequence256Int();
		Sequence512Int();
		SequenceNInt();
		Sequence64UInt();
		Sequence128UInt();
		Sequence256UInt();
		Sequence512UInt();
		SequenceNUInt();
		Sequence64Long();
		Sequence128Long();
		Sequence256Long();
		Sequence512Long();
		SequenceNLong();
		Sequence64ULong();
		Sequence128ULong();
		Sequence256ULong();
		Sequence512ULong();
		SequenceNULong();
		Sequence64Float();
		Sequence128Float();
		Sequence256Float();
		Sequence512Float();
		SequenceNFloat();
		Sequence64Double();
		Sequence128Double();
		Sequence256Double();
		Sequence512Double();
		SequenceNDouble();
		Console.WriteLine("CreateAlternatingSequence, CreateGeometricSequence, CreateHarmonicSequence and the constants: checked");
	}

	private static void Sequence64SByte()
	{
		Sequence64("CreateAlternatingSequence<sbyte>", Vector64.CreateAlternatingSequence(sbytes[5], sbytes[9]), i => (i & 1) == 0 ? sbytes[5] : sbytes[9]);
		Sequence64("CreateGeometricSequence<sbyte>", Vector64.CreateGeometricSequence((sbyte)3, unchecked((sbyte)-2)), i => Plain.Geometric((sbyte)3, unchecked((sbyte)-2), i));
		Sequence64("CreateHarmonicSequence<sbyte>", Vector64.CreateHarmonicSequence((sbyte)1, (sbyte)2), i => (sbyte)(1 / ((sbyte)1 + (sbyte)i * (sbyte)2)));
		Sequence64("SignSequence<sbyte>", Vector64<sbyte>.SignSequence, i => (i & 1) == 0 ? (sbyte)1 : (sbyte)(-1));
		Sequence64("NegativeOne<sbyte>", Vector64<sbyte>.NegativeOne, i => (sbyte)(-1));
	}

	private static void Sequence128SByte()
	{
		Sequence128("CreateAlternatingSequence<sbyte>", Vector128.CreateAlternatingSequence(sbytes[5], sbytes[9]), i => (i & 1) == 0 ? sbytes[5] : sbytes[9]);
		Sequence128("CreateGeometricSequence<sbyte>", Vector128.CreateGeometricSequence((sbyte)3, unchecked((sbyte)-2)), i => Plain.Geometric((sbyte)3, unchecked((sbyte)-2), i));
		Sequence128("CreateHarmonicSequence<sbyte>", Vector128.CreateHarmonicSequence((sbyte)1, (sbyte)2), i => (sbyte)(1 / ((sbyte)1 + (sbyte)i * (sbyte)2)));
		Sequence128("SignSequence<sbyte>", Vector128<sbyte>.SignSequence, i => (i & 1) == 0 ? (sbyte)1 : (sbyte)(-1));
		Sequence128("NegativeOne<sbyte>", Vector128<sbyte>.NegativeOne, i => (sbyte)(-1));
	}

	private static void Sequence256SByte()
	{
		Sequence256("CreateAlternatingSequence<sbyte>", Vector256.CreateAlternatingSequence(sbytes[5], sbytes[9]), i => (i & 1) == 0 ? sbytes[5] : sbytes[9]);
		Sequence256("CreateGeometricSequence<sbyte>", Vector256.CreateGeometricSequence((sbyte)3, unchecked((sbyte)-2)), i => Plain.Geometric((sbyte)3, unchecked((sbyte)-2), i));
		Sequence256("CreateHarmonicSequence<sbyte>", Vector256.CreateHarmonicSequence((sbyte)1, (sbyte)2), i => (sbyte)(1 / ((sbyte)1 + (sbyte)i * (sbyte)2)));
		Sequence256("SignSequence<sbyte>", Vector256<sbyte>.SignSequence, i => (i & 1) == 0 ? (sbyte)1 : (sbyte)(-1));
		Sequence256("NegativeOne<sbyte>", Vector256<sbyte>.NegativeOne, i => (sbyte)(-1));
	}

	private static void Sequence512SByte()
	{
		Sequence512("CreateAlternatingSequence<sbyte>", Vector512.CreateAlternatingSequence(sbytes[5], sbytes[9]), i => (i & 1) == 0 ? sbytes[5] : sbytes[9]);
		Sequence512("CreateGeometricSequence<sbyte>", Vector512.CreateGeometricSequence((sbyte)3, unchecked((sbyte)-2)), i => Plain.Geometric((sbyte)3, unchecked((sbyte)-2), i));
		Sequence512("CreateHarmonicSequence<sbyte>", Vector512.CreateHarmonicSequence((sbyte)1, (sbyte)2), i => (sbyte)(1 / ((sbyte)1 + (sbyte)i * (sbyte)2)));
		Sequence512("SignSequence<sbyte>", Vector512<sbyte>.SignSequence, i => (i & 1) == 0 ? (sbyte)1 : (sbyte)(-1));
		Sequence512("NegativeOne<sbyte>", Vector512<sbyte>.NegativeOne, i => (sbyte)(-1));
	}

	private static void SequenceNSByte()
	{
		SequenceN("CreateAlternatingSequence<sbyte>", Vector.CreateAlternatingSequence(sbytes[5], sbytes[9]), i => (i & 1) == 0 ? sbytes[5] : sbytes[9]);
		SequenceN("CreateGeometricSequence<sbyte>", Vector.CreateGeometricSequence((sbyte)3, unchecked((sbyte)-2)), i => Plain.Geometric((sbyte)3, unchecked((sbyte)-2), i));
		SequenceN("CreateHarmonicSequence<sbyte>", Vector.CreateHarmonicSequence((sbyte)1, (sbyte)2), i => (sbyte)(1 / ((sbyte)1 + (sbyte)i * (sbyte)2)));
		SequenceN("SignSequence<sbyte>", Vector<sbyte>.SignSequence, i => (i & 1) == 0 ? (sbyte)1 : (sbyte)(-1));
		SequenceN("NegativeOne<sbyte>", Vector<sbyte>.NegativeOne, i => (sbyte)(-1));
	}

	private static void Sequence64Byte()
	{
		Sequence64("CreateAlternatingSequence<byte>", Vector64.CreateAlternatingSequence(bytes[5], bytes[9]), i => (i & 1) == 0 ? bytes[5] : bytes[9]);
		Sequence64("CreateGeometricSequence<byte>", Vector64.CreateGeometricSequence((byte)3, (byte)3), i => Plain.Geometric((byte)3, (byte)3, i));
		Sequence64("CreateHarmonicSequence<byte>", Vector64.CreateHarmonicSequence((byte)1, (byte)2), i => (byte)(1 / ((byte)1 + (byte)i * (byte)2)));
	}

	private static void Sequence128Byte()
	{
		Sequence128("CreateAlternatingSequence<byte>", Vector128.CreateAlternatingSequence(bytes[5], bytes[9]), i => (i & 1) == 0 ? bytes[5] : bytes[9]);
		Sequence128("CreateGeometricSequence<byte>", Vector128.CreateGeometricSequence((byte)3, (byte)3), i => Plain.Geometric((byte)3, (byte)3, i));
		Sequence128("CreateHarmonicSequence<byte>", Vector128.CreateHarmonicSequence((byte)1, (byte)2), i => (byte)(1 / ((byte)1 + (byte)i * (byte)2)));
	}

	private static void Sequence256Byte()
	{
		Sequence256("CreateAlternatingSequence<byte>", Vector256.CreateAlternatingSequence(bytes[5], bytes[9]), i => (i & 1) == 0 ? bytes[5] : bytes[9]);
		Sequence256("CreateGeometricSequence<byte>", Vector256.CreateGeometricSequence((byte)3, (byte)3), i => Plain.Geometric((byte)3, (byte)3, i));
		Sequence256("CreateHarmonicSequence<byte>", Vector256.CreateHarmonicSequence((byte)1, (byte)2), i => (byte)(1 / ((byte)1 + (byte)i * (byte)2)));
	}

	private static void Sequence512Byte()
	{
		Sequence512("CreateAlternatingSequence<byte>", Vector512.CreateAlternatingSequence(bytes[5], bytes[9]), i => (i & 1) == 0 ? bytes[5] : bytes[9]);
		Sequence512("CreateGeometricSequence<byte>", Vector512.CreateGeometricSequence((byte)3, (byte)3), i => Plain.Geometric((byte)3, (byte)3, i));
		Sequence512("CreateHarmonicSequence<byte>", Vector512.CreateHarmonicSequence((byte)1, (byte)2), i => (byte)(1 / ((byte)1 + (byte)i * (byte)2)));
	}

	private static void SequenceNByte()
	{
		SequenceN("CreateAlternatingSequence<byte>", Vector.CreateAlternatingSequence(bytes[5], bytes[9]), i => (i & 1) == 0 ? bytes[5] : bytes[9]);
		SequenceN("CreateGeometricSequence<byte>", Vector.CreateGeometricSequence((byte)3, (byte)3), i => Plain.Geometric((byte)3, (byte)3, i));
		SequenceN("CreateHarmonicSequence<byte>", Vector.CreateHarmonicSequence((byte)1, (byte)2), i => (byte)(1 / ((byte)1 + (byte)i * (byte)2)));
	}

	private static void Sequence64Short()
	{
		Sequence64("CreateAlternatingSequence<short>", Vector64.CreateAlternatingSequence(shorts[5], shorts[9]), i => (i & 1) == 0 ? shorts[5] : shorts[9]);
		Sequence64("CreateGeometricSequence<short>", Vector64.CreateGeometricSequence((short)3, unchecked((short)-2)), i => Plain.Geometric((short)3, unchecked((short)-2), i));
		Sequence64("CreateHarmonicSequence<short>", Vector64.CreateHarmonicSequence((short)1, (short)2), i => (short)(1 / ((short)1 + (short)i * (short)2)));
		Sequence64("SignSequence<short>", Vector64<short>.SignSequence, i => (i & 1) == 0 ? (short)1 : (short)(-1));
		Sequence64("NegativeOne<short>", Vector64<short>.NegativeOne, i => (short)(-1));
	}

	private static void Sequence128Short()
	{
		Sequence128("CreateAlternatingSequence<short>", Vector128.CreateAlternatingSequence(shorts[5], shorts[9]), i => (i & 1) == 0 ? shorts[5] : shorts[9]);
		Sequence128("CreateGeometricSequence<short>", Vector128.CreateGeometricSequence((short)3, unchecked((short)-2)), i => Plain.Geometric((short)3, unchecked((short)-2), i));
		Sequence128("CreateHarmonicSequence<short>", Vector128.CreateHarmonicSequence((short)1, (short)2), i => (short)(1 / ((short)1 + (short)i * (short)2)));
		Sequence128("SignSequence<short>", Vector128<short>.SignSequence, i => (i & 1) == 0 ? (short)1 : (short)(-1));
		Sequence128("NegativeOne<short>", Vector128<short>.NegativeOne, i => (short)(-1));
	}

	private static void Sequence256Short()
	{
		Sequence256("CreateAlternatingSequence<short>", Vector256.CreateAlternatingSequence(shorts[5], shorts[9]), i => (i & 1) == 0 ? shorts[5] : shorts[9]);
		Sequence256("CreateGeometricSequence<short>", Vector256.CreateGeometricSequence((short)3, unchecked((short)-2)), i => Plain.Geometric((short)3, unchecked((short)-2), i));
		Sequence256("CreateHarmonicSequence<short>", Vector256.CreateHarmonicSequence((short)1, (short)2), i => (short)(1 / ((short)1 + (short)i * (short)2)));
		Sequence256("SignSequence<short>", Vector256<short>.SignSequence, i => (i & 1) == 0 ? (short)1 : (short)(-1));
		Sequence256("NegativeOne<short>", Vector256<short>.NegativeOne, i => (short)(-1));
	}

	private static void Sequence512Short()
	{
		Sequence512("CreateAlternatingSequence<short>", Vector512.CreateAlternatingSequence(shorts[5], shorts[9]), i => (i & 1) == 0 ? shorts[5] : shorts[9]);
		Sequence512("CreateGeometricSequence<short>", Vector512.CreateGeometricSequence((short)3, unchecked((short)-2)), i => Plain.Geometric((short)3, unchecked((short)-2), i));
		Sequence512("CreateHarmonicSequence<short>", Vector512.CreateHarmonicSequence((short)1, (short)2), i => (short)(1 / ((short)1 + (short)i * (short)2)));
		Sequence512("SignSequence<short>", Vector512<short>.SignSequence, i => (i & 1) == 0 ? (short)1 : (short)(-1));
		Sequence512("NegativeOne<short>", Vector512<short>.NegativeOne, i => (short)(-1));
	}

	private static void SequenceNShort()
	{
		SequenceN("CreateAlternatingSequence<short>", Vector.CreateAlternatingSequence(shorts[5], shorts[9]), i => (i & 1) == 0 ? shorts[5] : shorts[9]);
		SequenceN("CreateGeometricSequence<short>", Vector.CreateGeometricSequence((short)3, unchecked((short)-2)), i => Plain.Geometric((short)3, unchecked((short)-2), i));
		SequenceN("CreateHarmonicSequence<short>", Vector.CreateHarmonicSequence((short)1, (short)2), i => (short)(1 / ((short)1 + (short)i * (short)2)));
		SequenceN("SignSequence<short>", Vector<short>.SignSequence, i => (i & 1) == 0 ? (short)1 : (short)(-1));
		SequenceN("NegativeOne<short>", Vector<short>.NegativeOne, i => (short)(-1));
	}

	private static void Sequence64UShort()
	{
		Sequence64("CreateAlternatingSequence<ushort>", Vector64.CreateAlternatingSequence(ushorts[5], ushorts[9]), i => (i & 1) == 0 ? ushorts[5] : ushorts[9]);
		Sequence64("CreateGeometricSequence<ushort>", Vector64.CreateGeometricSequence((ushort)3, (ushort)3), i => Plain.Geometric((ushort)3, (ushort)3, i));
		Sequence64("CreateHarmonicSequence<ushort>", Vector64.CreateHarmonicSequence((ushort)1, (ushort)2), i => (ushort)(1 / ((ushort)1 + (ushort)i * (ushort)2)));
	}

	private static void Sequence128UShort()
	{
		Sequence128("CreateAlternatingSequence<ushort>", Vector128.CreateAlternatingSequence(ushorts[5], ushorts[9]), i => (i & 1) == 0 ? ushorts[5] : ushorts[9]);
		Sequence128("CreateGeometricSequence<ushort>", Vector128.CreateGeometricSequence((ushort)3, (ushort)3), i => Plain.Geometric((ushort)3, (ushort)3, i));
		Sequence128("CreateHarmonicSequence<ushort>", Vector128.CreateHarmonicSequence((ushort)1, (ushort)2), i => (ushort)(1 / ((ushort)1 + (ushort)i * (ushort)2)));
	}

	private static void Sequence256UShort()
	{
		Sequence256("CreateAlternatingSequence<ushort>", Vector256.CreateAlternatingSequence(ushorts[5], ushorts[9]), i => (i & 1) == 0 ? ushorts[5] : ushorts[9]);
		Sequence256("CreateGeometricSequence<ushort>", Vector256.CreateGeometricSequence((ushort)3, (ushort)3), i => Plain.Geometric((ushort)3, (ushort)3, i));
		Sequence256("CreateHarmonicSequence<ushort>", Vector256.CreateHarmonicSequence((ushort)1, (ushort)2), i => (ushort)(1 / ((ushort)1 + (ushort)i * (ushort)2)));
	}

	private static void Sequence512UShort()
	{
		Sequence512("CreateAlternatingSequence<ushort>", Vector512.CreateAlternatingSequence(ushorts[5], ushorts[9]), i => (i & 1) == 0 ? ushorts[5] : ushorts[9]);
		Sequence512("CreateGeometricSequence<ushort>", Vector512.CreateGeometricSequence((ushort)3, (ushort)3), i => Plain.Geometric((ushort)3, (ushort)3, i));
		Sequence512("CreateHarmonicSequence<ushort>", Vector512.CreateHarmonicSequence((ushort)1, (ushort)2), i => (ushort)(1 / ((ushort)1 + (ushort)i * (ushort)2)));
	}

	private static void SequenceNUShort()
	{
		SequenceN("CreateAlternatingSequence<ushort>", Vector.CreateAlternatingSequence(ushorts[5], ushorts[9]), i => (i & 1) == 0 ? ushorts[5] : ushorts[9]);
		SequenceN("CreateGeometricSequence<ushort>", Vector.CreateGeometricSequence((ushort)3, (ushort)3), i => Plain.Geometric((ushort)3, (ushort)3, i));
		SequenceN("CreateHarmonicSequence<ushort>", Vector.CreateHarmonicSequence((ushort)1, (ushort)2), i => (ushort)(1 / ((ushort)1 + (ushort)i * (ushort)2)));
	}

	private static void Sequence64Int()
	{
		Sequence64("CreateAlternatingSequence<int>", Vector64.CreateAlternatingSequence(ints[5], ints[9]), i => (i & 1) == 0 ? ints[5] : ints[9]);
		Sequence64("CreateGeometricSequence<int>", Vector64.CreateGeometricSequence((int)3, unchecked((int)-2)), i => Plain.Geometric((int)3, unchecked((int)-2), i));
		Sequence64("CreateHarmonicSequence<int>", Vector64.CreateHarmonicSequence((int)1, (int)2), i => (int)(1 / ((int)1 + (int)i * (int)2)));
		Sequence64("SignSequence<int>", Vector64<int>.SignSequence, i => (i & 1) == 0 ? (int)1 : (int)(-1));
		Sequence64("NegativeOne<int>", Vector64<int>.NegativeOne, i => (int)(-1));
	}

	private static void Sequence128Int()
	{
		Sequence128("CreateAlternatingSequence<int>", Vector128.CreateAlternatingSequence(ints[5], ints[9]), i => (i & 1) == 0 ? ints[5] : ints[9]);
		Sequence128("CreateGeometricSequence<int>", Vector128.CreateGeometricSequence((int)3, unchecked((int)-2)), i => Plain.Geometric((int)3, unchecked((int)-2), i));
		Sequence128("CreateHarmonicSequence<int>", Vector128.CreateHarmonicSequence((int)1, (int)2), i => (int)(1 / ((int)1 + (int)i * (int)2)));
		Sequence128("SignSequence<int>", Vector128<int>.SignSequence, i => (i & 1) == 0 ? (int)1 : (int)(-1));
		Sequence128("NegativeOne<int>", Vector128<int>.NegativeOne, i => (int)(-1));
	}

	private static void Sequence256Int()
	{
		Sequence256("CreateAlternatingSequence<int>", Vector256.CreateAlternatingSequence(ints[5], ints[9]), i => (i & 1) == 0 ? ints[5] : ints[9]);
		Sequence256("CreateGeometricSequence<int>", Vector256.CreateGeometricSequence((int)3, unchecked((int)-2)), i => Plain.Geometric((int)3, unchecked((int)-2), i));
		Sequence256("CreateHarmonicSequence<int>", Vector256.CreateHarmonicSequence((int)1, (int)2), i => (int)(1 / ((int)1 + (int)i * (int)2)));
		Sequence256("SignSequence<int>", Vector256<int>.SignSequence, i => (i & 1) == 0 ? (int)1 : (int)(-1));
		Sequence256("NegativeOne<int>", Vector256<int>.NegativeOne, i => (int)(-1));
	}

	private static void Sequence512Int()
	{
		Sequence512("CreateAlternatingSequence<int>", Vector512.CreateAlternatingSequence(ints[5], ints[9]), i => (i & 1) == 0 ? ints[5] : ints[9]);
		Sequence512("CreateGeometricSequence<int>", Vector512.CreateGeometricSequence((int)3, unchecked((int)-2)), i => Plain.Geometric((int)3, unchecked((int)-2), i));
		Sequence512("CreateHarmonicSequence<int>", Vector512.CreateHarmonicSequence((int)1, (int)2), i => (int)(1 / ((int)1 + (int)i * (int)2)));
		Sequence512("SignSequence<int>", Vector512<int>.SignSequence, i => (i & 1) == 0 ? (int)1 : (int)(-1));
		Sequence512("NegativeOne<int>", Vector512<int>.NegativeOne, i => (int)(-1));
	}

	private static void SequenceNInt()
	{
		SequenceN("CreateAlternatingSequence<int>", Vector.CreateAlternatingSequence(ints[5], ints[9]), i => (i & 1) == 0 ? ints[5] : ints[9]);
		SequenceN("CreateGeometricSequence<int>", Vector.CreateGeometricSequence((int)3, unchecked((int)-2)), i => Plain.Geometric((int)3, unchecked((int)-2), i));
		SequenceN("CreateHarmonicSequence<int>", Vector.CreateHarmonicSequence((int)1, (int)2), i => (int)(1 / ((int)1 + (int)i * (int)2)));
		SequenceN("SignSequence<int>", Vector<int>.SignSequence, i => (i & 1) == 0 ? (int)1 : (int)(-1));
		SequenceN("NegativeOne<int>", Vector<int>.NegativeOne, i => (int)(-1));
	}

	private static void Sequence64UInt()
	{
		Sequence64("CreateAlternatingSequence<uint>", Vector64.CreateAlternatingSequence(uints[5], uints[9]), i => (i & 1) == 0 ? uints[5] : uints[9]);
		Sequence64("CreateGeometricSequence<uint>", Vector64.CreateGeometricSequence((uint)3, (uint)3), i => Plain.Geometric((uint)3, (uint)3, i));
		Sequence64("CreateHarmonicSequence<uint>", Vector64.CreateHarmonicSequence((uint)1, (uint)2), i => (uint)(1 / ((uint)1 + (uint)i * (uint)2)));
	}

	private static void Sequence128UInt()
	{
		Sequence128("CreateAlternatingSequence<uint>", Vector128.CreateAlternatingSequence(uints[5], uints[9]), i => (i & 1) == 0 ? uints[5] : uints[9]);
		Sequence128("CreateGeometricSequence<uint>", Vector128.CreateGeometricSequence((uint)3, (uint)3), i => Plain.Geometric((uint)3, (uint)3, i));
		Sequence128("CreateHarmonicSequence<uint>", Vector128.CreateHarmonicSequence((uint)1, (uint)2), i => (uint)(1 / ((uint)1 + (uint)i * (uint)2)));
	}

	private static void Sequence256UInt()
	{
		Sequence256("CreateAlternatingSequence<uint>", Vector256.CreateAlternatingSequence(uints[5], uints[9]), i => (i & 1) == 0 ? uints[5] : uints[9]);
		Sequence256("CreateGeometricSequence<uint>", Vector256.CreateGeometricSequence((uint)3, (uint)3), i => Plain.Geometric((uint)3, (uint)3, i));
		Sequence256("CreateHarmonicSequence<uint>", Vector256.CreateHarmonicSequence((uint)1, (uint)2), i => (uint)(1 / ((uint)1 + (uint)i * (uint)2)));
	}

	private static void Sequence512UInt()
	{
		Sequence512("CreateAlternatingSequence<uint>", Vector512.CreateAlternatingSequence(uints[5], uints[9]), i => (i & 1) == 0 ? uints[5] : uints[9]);
		Sequence512("CreateGeometricSequence<uint>", Vector512.CreateGeometricSequence((uint)3, (uint)3), i => Plain.Geometric((uint)3, (uint)3, i));
		Sequence512("CreateHarmonicSequence<uint>", Vector512.CreateHarmonicSequence((uint)1, (uint)2), i => (uint)(1 / ((uint)1 + (uint)i * (uint)2)));
	}

	private static void SequenceNUInt()
	{
		SequenceN("CreateAlternatingSequence<uint>", Vector.CreateAlternatingSequence(uints[5], uints[9]), i => (i & 1) == 0 ? uints[5] : uints[9]);
		SequenceN("CreateGeometricSequence<uint>", Vector.CreateGeometricSequence((uint)3, (uint)3), i => Plain.Geometric((uint)3, (uint)3, i));
		SequenceN("CreateHarmonicSequence<uint>", Vector.CreateHarmonicSequence((uint)1, (uint)2), i => (uint)(1 / ((uint)1 + (uint)i * (uint)2)));
	}

	private static void Sequence64Long()
	{
		Sequence64("CreateAlternatingSequence<long>", Vector64.CreateAlternatingSequence(longs[5], longs[9]), i => (i & 1) == 0 ? longs[5] : longs[9]);
		Sequence64("CreateGeometricSequence<long>", Vector64.CreateGeometricSequence((long)3, unchecked((long)-2)), i => Plain.Geometric((long)3, unchecked((long)-2), i));
		Sequence64("CreateHarmonicSequence<long>", Vector64.CreateHarmonicSequence((long)1, (long)2), i => (long)(1 / ((long)1 + (long)i * (long)2)));
		Sequence64("SignSequence<long>", Vector64<long>.SignSequence, i => (i & 1) == 0 ? (long)1 : (long)(-1));
		Sequence64("NegativeOne<long>", Vector64<long>.NegativeOne, i => (long)(-1));
	}

	private static void Sequence128Long()
	{
		Sequence128("CreateAlternatingSequence<long>", Vector128.CreateAlternatingSequence(longs[5], longs[9]), i => (i & 1) == 0 ? longs[5] : longs[9]);
		Sequence128("CreateGeometricSequence<long>", Vector128.CreateGeometricSequence((long)3, unchecked((long)-2)), i => Plain.Geometric((long)3, unchecked((long)-2), i));
		Sequence128("CreateHarmonicSequence<long>", Vector128.CreateHarmonicSequence((long)1, (long)2), i => (long)(1 / ((long)1 + (long)i * (long)2)));
		Sequence128("SignSequence<long>", Vector128<long>.SignSequence, i => (i & 1) == 0 ? (long)1 : (long)(-1));
		Sequence128("NegativeOne<long>", Vector128<long>.NegativeOne, i => (long)(-1));
	}

	private static void Sequence256Long()
	{
		Sequence256("CreateAlternatingSequence<long>", Vector256.CreateAlternatingSequence(longs[5], longs[9]), i => (i & 1) == 0 ? longs[5] : longs[9]);
		Sequence256("CreateGeometricSequence<long>", Vector256.CreateGeometricSequence((long)3, unchecked((long)-2)), i => Plain.Geometric((long)3, unchecked((long)-2), i));
		Sequence256("CreateHarmonicSequence<long>", Vector256.CreateHarmonicSequence((long)1, (long)2), i => (long)(1 / ((long)1 + (long)i * (long)2)));
		Sequence256("SignSequence<long>", Vector256<long>.SignSequence, i => (i & 1) == 0 ? (long)1 : (long)(-1));
		Sequence256("NegativeOne<long>", Vector256<long>.NegativeOne, i => (long)(-1));
	}

	private static void Sequence512Long()
	{
		Sequence512("CreateAlternatingSequence<long>", Vector512.CreateAlternatingSequence(longs[5], longs[9]), i => (i & 1) == 0 ? longs[5] : longs[9]);
		Sequence512("CreateGeometricSequence<long>", Vector512.CreateGeometricSequence((long)3, unchecked((long)-2)), i => Plain.Geometric((long)3, unchecked((long)-2), i));
		Sequence512("CreateHarmonicSequence<long>", Vector512.CreateHarmonicSequence((long)1, (long)2), i => (long)(1 / ((long)1 + (long)i * (long)2)));
		Sequence512("SignSequence<long>", Vector512<long>.SignSequence, i => (i & 1) == 0 ? (long)1 : (long)(-1));
		Sequence512("NegativeOne<long>", Vector512<long>.NegativeOne, i => (long)(-1));
	}

	private static void SequenceNLong()
	{
		SequenceN("CreateAlternatingSequence<long>", Vector.CreateAlternatingSequence(longs[5], longs[9]), i => (i & 1) == 0 ? longs[5] : longs[9]);
		SequenceN("CreateGeometricSequence<long>", Vector.CreateGeometricSequence((long)3, unchecked((long)-2)), i => Plain.Geometric((long)3, unchecked((long)-2), i));
		SequenceN("CreateHarmonicSequence<long>", Vector.CreateHarmonicSequence((long)1, (long)2), i => (long)(1 / ((long)1 + (long)i * (long)2)));
		SequenceN("SignSequence<long>", Vector<long>.SignSequence, i => (i & 1) == 0 ? (long)1 : (long)(-1));
		SequenceN("NegativeOne<long>", Vector<long>.NegativeOne, i => (long)(-1));
	}

	private static void Sequence64ULong()
	{
		Sequence64("CreateAlternatingSequence<ulong>", Vector64.CreateAlternatingSequence(ulongs[5], ulongs[9]), i => (i & 1) == 0 ? ulongs[5] : ulongs[9]);
		Sequence64("CreateGeometricSequence<ulong>", Vector64.CreateGeometricSequence((ulong)3, (ulong)3), i => Plain.Geometric((ulong)3, (ulong)3, i));
		Sequence64("CreateHarmonicSequence<ulong>", Vector64.CreateHarmonicSequence((ulong)1, (ulong)2), i => (ulong)(1 / ((ulong)1 + (ulong)i * (ulong)2)));
	}

	private static void Sequence128ULong()
	{
		Sequence128("CreateAlternatingSequence<ulong>", Vector128.CreateAlternatingSequence(ulongs[5], ulongs[9]), i => (i & 1) == 0 ? ulongs[5] : ulongs[9]);
		Sequence128("CreateGeometricSequence<ulong>", Vector128.CreateGeometricSequence((ulong)3, (ulong)3), i => Plain.Geometric((ulong)3, (ulong)3, i));
		Sequence128("CreateHarmonicSequence<ulong>", Vector128.CreateHarmonicSequence((ulong)1, (ulong)2), i => (ulong)(1 / ((ulong)1 + (ulong)i * (ulong)2)));
	}

	private static void Sequence256ULong()
	{
		Sequence256("CreateAlternatingSequence<ulong>", Vector256.CreateAlternatingSequence(ulongs[5], ulongs[9]), i => (i & 1) == 0 ? ulongs[5] : ulongs[9]);
		Sequence256("CreateGeometricSequence<ulong>", Vector256.CreateGeometricSequence((ulong)3, (ulong)3), i => Plain.Geometric((ulong)3, (ulong)3, i));
		Sequence256("CreateHarmonicSequence<ulong>", Vector256.CreateHarmonicSequence((ulong)1, (ulong)2), i => (ulong)(1 / ((ulong)1 + (ulong)i * (ulong)2)));
	}

	private static void Sequence512ULong()
	{
		Sequence512("CreateAlternatingSequence<ulong>", Vector512.CreateAlternatingSequence(ulongs[5], ulongs[9]), i => (i & 1) == 0 ? ulongs[5] : ulongs[9]);
		Sequence512("CreateGeometricSequence<ulong>", Vector512.CreateGeometricSequence((ulong)3, (ulong)3), i => Plain.Geometric((ulong)3, (ulong)3, i));
		Sequence512("CreateHarmonicSequence<ulong>", Vector512.CreateHarmonicSequence((ulong)1, (ulong)2), i => (ulong)(1 / ((ulong)1 + (ulong)i * (ulong)2)));
	}

	private static void SequenceNULong()
	{
		SequenceN("CreateAlternatingSequence<ulong>", Vector.CreateAlternatingSequence(ulongs[5], ulongs[9]), i => (i & 1) == 0 ? ulongs[5] : ulongs[9]);
		SequenceN("CreateGeometricSequence<ulong>", Vector.CreateGeometricSequence((ulong)3, (ulong)3), i => Plain.Geometric((ulong)3, (ulong)3, i));
		SequenceN("CreateHarmonicSequence<ulong>", Vector.CreateHarmonicSequence((ulong)1, (ulong)2), i => (ulong)(1 / ((ulong)1 + (ulong)i * (ulong)2)));
	}

	private static void Sequence64Float()
	{
		Sequence64("CreateAlternatingSequence<float>", Vector64.CreateAlternatingSequence(floats[5], floats[9]), i => (i & 1) == 0 ? floats[5] : floats[9]);
		Sequence64("CreateGeometricSequence<float>", Vector64.CreateGeometricSequence(1.5f, 1.25f), i => Plain.Geometric(1.5f, 1.25f, i), Close);
		Sequence64("CreateHarmonicSequence<float>", Vector64.CreateHarmonicSequence(0.5f, 0.25f), i => (float)(1 / (0.5f + (float)i * 0.25f)));
		Sequence64("SignSequence<float>", Vector64<float>.SignSequence, i => (i & 1) == 0 ? (float)1 : (float)(-1));
		Sequence64("NegativeOne<float>", Vector64<float>.NegativeOne, i => (float)(-1));
		Sequence64("E<float>", Vector64<float>.E, i => MathF.E);
		Sequence64("Pi<float>", Vector64<float>.Pi, i => MathF.PI);
		Sequence64("Tau<float>", Vector64<float>.Tau, i => MathF.Tau);
		Sequence64("Epsilon<float>", Vector64<float>.Epsilon, i => float.Epsilon);
		Sequence64("NaN<float>", Vector64<float>.NaN, i => float.NaN, Number);
		Sequence64("PositiveInfinity<float>", Vector64<float>.PositiveInfinity, i => float.PositiveInfinity);
		Sequence64("NegativeInfinity<float>", Vector64<float>.NegativeInfinity, i => float.NegativeInfinity);
		Sequence64("NegativeZero<float>", Vector64<float>.NegativeZero, i => -0.0f);
	}

	private static void Sequence128Float()
	{
		Sequence128("CreateAlternatingSequence<float>", Vector128.CreateAlternatingSequence(floats[5], floats[9]), i => (i & 1) == 0 ? floats[5] : floats[9]);
		Sequence128("CreateGeometricSequence<float>", Vector128.CreateGeometricSequence(1.5f, 1.25f), i => Plain.Geometric(1.5f, 1.25f, i), Close);
		Sequence128("CreateHarmonicSequence<float>", Vector128.CreateHarmonicSequence(0.5f, 0.25f), i => (float)(1 / (0.5f + (float)i * 0.25f)));
		Sequence128("SignSequence<float>", Vector128<float>.SignSequence, i => (i & 1) == 0 ? (float)1 : (float)(-1));
		Sequence128("NegativeOne<float>", Vector128<float>.NegativeOne, i => (float)(-1));
		Sequence128("E<float>", Vector128<float>.E, i => MathF.E);
		Sequence128("Pi<float>", Vector128<float>.Pi, i => MathF.PI);
		Sequence128("Tau<float>", Vector128<float>.Tau, i => MathF.Tau);
		Sequence128("Epsilon<float>", Vector128<float>.Epsilon, i => float.Epsilon);
		Sequence128("NaN<float>", Vector128<float>.NaN, i => float.NaN, Number);
		Sequence128("PositiveInfinity<float>", Vector128<float>.PositiveInfinity, i => float.PositiveInfinity);
		Sequence128("NegativeInfinity<float>", Vector128<float>.NegativeInfinity, i => float.NegativeInfinity);
		Sequence128("NegativeZero<float>", Vector128<float>.NegativeZero, i => -0.0f);
	}

	private static void Sequence256Float()
	{
		Sequence256("CreateAlternatingSequence<float>", Vector256.CreateAlternatingSequence(floats[5], floats[9]), i => (i & 1) == 0 ? floats[5] : floats[9]);
		Sequence256("CreateGeometricSequence<float>", Vector256.CreateGeometricSequence(1.5f, 1.25f), i => Plain.Geometric(1.5f, 1.25f, i), Close);
		Sequence256("CreateHarmonicSequence<float>", Vector256.CreateHarmonicSequence(0.5f, 0.25f), i => (float)(1 / (0.5f + (float)i * 0.25f)));
		Sequence256("SignSequence<float>", Vector256<float>.SignSequence, i => (i & 1) == 0 ? (float)1 : (float)(-1));
		Sequence256("NegativeOne<float>", Vector256<float>.NegativeOne, i => (float)(-1));
		Sequence256("E<float>", Vector256<float>.E, i => MathF.E);
		Sequence256("Pi<float>", Vector256<float>.Pi, i => MathF.PI);
		Sequence256("Tau<float>", Vector256<float>.Tau, i => MathF.Tau);
		Sequence256("Epsilon<float>", Vector256<float>.Epsilon, i => float.Epsilon);
		Sequence256("NaN<float>", Vector256<float>.NaN, i => float.NaN, Number);
		Sequence256("PositiveInfinity<float>", Vector256<float>.PositiveInfinity, i => float.PositiveInfinity);
		Sequence256("NegativeInfinity<float>", Vector256<float>.NegativeInfinity, i => float.NegativeInfinity);
		Sequence256("NegativeZero<float>", Vector256<float>.NegativeZero, i => -0.0f);
	}

	private static void Sequence512Float()
	{
		Sequence512("CreateAlternatingSequence<float>", Vector512.CreateAlternatingSequence(floats[5], floats[9]), i => (i & 1) == 0 ? floats[5] : floats[9]);
		Sequence512("CreateGeometricSequence<float>", Vector512.CreateGeometricSequence(1.5f, 1.25f), i => Plain.Geometric(1.5f, 1.25f, i), Close);
		Sequence512("CreateHarmonicSequence<float>", Vector512.CreateHarmonicSequence(0.5f, 0.25f), i => (float)(1 / (0.5f + (float)i * 0.25f)));
		Sequence512("SignSequence<float>", Vector512<float>.SignSequence, i => (i & 1) == 0 ? (float)1 : (float)(-1));
		Sequence512("NegativeOne<float>", Vector512<float>.NegativeOne, i => (float)(-1));
		Sequence512("E<float>", Vector512<float>.E, i => MathF.E);
		Sequence512("Pi<float>", Vector512<float>.Pi, i => MathF.PI);
		Sequence512("Tau<float>", Vector512<float>.Tau, i => MathF.Tau);
		Sequence512("Epsilon<float>", Vector512<float>.Epsilon, i => float.Epsilon);
		Sequence512("NaN<float>", Vector512<float>.NaN, i => float.NaN, Number);
		Sequence512("PositiveInfinity<float>", Vector512<float>.PositiveInfinity, i => float.PositiveInfinity);
		Sequence512("NegativeInfinity<float>", Vector512<float>.NegativeInfinity, i => float.NegativeInfinity);
		Sequence512("NegativeZero<float>", Vector512<float>.NegativeZero, i => -0.0f);
	}

	private static void SequenceNFloat()
	{
		SequenceN("CreateAlternatingSequence<float>", Vector.CreateAlternatingSequence(floats[5], floats[9]), i => (i & 1) == 0 ? floats[5] : floats[9]);
		SequenceN("CreateGeometricSequence<float>", Vector.CreateGeometricSequence(1.5f, 1.25f), i => Plain.Geometric(1.5f, 1.25f, i), Close);
		SequenceN("CreateHarmonicSequence<float>", Vector.CreateHarmonicSequence(0.5f, 0.25f), i => (float)(1 / (0.5f + (float)i * 0.25f)));
		SequenceN("SignSequence<float>", Vector<float>.SignSequence, i => (i & 1) == 0 ? (float)1 : (float)(-1));
		SequenceN("NegativeOne<float>", Vector<float>.NegativeOne, i => (float)(-1));
		SequenceN("E<float>", Vector<float>.E, i => MathF.E);
		SequenceN("Pi<float>", Vector<float>.Pi, i => MathF.PI);
		SequenceN("Tau<float>", Vector<float>.Tau, i => MathF.Tau);
		SequenceN("Epsilon<float>", Vector<float>.Epsilon, i => float.Epsilon);
		SequenceN("NaN<float>", Vector<float>.NaN, i => float.NaN, Number);
		SequenceN("PositiveInfinity<float>", Vector<float>.PositiveInfinity, i => float.PositiveInfinity);
		SequenceN("NegativeInfinity<float>", Vector<float>.NegativeInfinity, i => float.NegativeInfinity);
		SequenceN("NegativeZero<float>", Vector<float>.NegativeZero, i => -0.0f);
	}

	private static void Sequence64Double()
	{
		Sequence64("CreateAlternatingSequence<double>", Vector64.CreateAlternatingSequence(doubles[5], doubles[9]), i => (i & 1) == 0 ? doubles[5] : doubles[9]);
		Sequence64("CreateGeometricSequence<double>", Vector64.CreateGeometricSequence(1.5, 1.25), i => Plain.Geometric(1.5, 1.25, i), Close);
		Sequence64("CreateHarmonicSequence<double>", Vector64.CreateHarmonicSequence(0.5, 0.25), i => (double)(1 / (0.5 + (double)i * 0.25)));
		Sequence64("SignSequence<double>", Vector64<double>.SignSequence, i => (i & 1) == 0 ? (double)1 : (double)(-1));
		Sequence64("NegativeOne<double>", Vector64<double>.NegativeOne, i => (double)(-1));
		Sequence64("E<double>", Vector64<double>.E, i => Math.E);
		Sequence64("Pi<double>", Vector64<double>.Pi, i => Math.PI);
		Sequence64("Tau<double>", Vector64<double>.Tau, i => Math.Tau);
		Sequence64("Epsilon<double>", Vector64<double>.Epsilon, i => double.Epsilon);
		Sequence64("NaN<double>", Vector64<double>.NaN, i => double.NaN, Number);
		Sequence64("PositiveInfinity<double>", Vector64<double>.PositiveInfinity, i => double.PositiveInfinity);
		Sequence64("NegativeInfinity<double>", Vector64<double>.NegativeInfinity, i => double.NegativeInfinity);
		Sequence64("NegativeZero<double>", Vector64<double>.NegativeZero, i => -0.0);
	}

	private static void Sequence128Double()
	{
		Sequence128("CreateAlternatingSequence<double>", Vector128.CreateAlternatingSequence(doubles[5], doubles[9]), i => (i & 1) == 0 ? doubles[5] : doubles[9]);
		Sequence128("CreateGeometricSequence<double>", Vector128.CreateGeometricSequence(1.5, 1.25), i => Plain.Geometric(1.5, 1.25, i), Close);
		Sequence128("CreateHarmonicSequence<double>", Vector128.CreateHarmonicSequence(0.5, 0.25), i => (double)(1 / (0.5 + (double)i * 0.25)));
		Sequence128("SignSequence<double>", Vector128<double>.SignSequence, i => (i & 1) == 0 ? (double)1 : (double)(-1));
		Sequence128("NegativeOne<double>", Vector128<double>.NegativeOne, i => (double)(-1));
		Sequence128("E<double>", Vector128<double>.E, i => Math.E);
		Sequence128("Pi<double>", Vector128<double>.Pi, i => Math.PI);
		Sequence128("Tau<double>", Vector128<double>.Tau, i => Math.Tau);
		Sequence128("Epsilon<double>", Vector128<double>.Epsilon, i => double.Epsilon);
		Sequence128("NaN<double>", Vector128<double>.NaN, i => double.NaN, Number);
		Sequence128("PositiveInfinity<double>", Vector128<double>.PositiveInfinity, i => double.PositiveInfinity);
		Sequence128("NegativeInfinity<double>", Vector128<double>.NegativeInfinity, i => double.NegativeInfinity);
		Sequence128("NegativeZero<double>", Vector128<double>.NegativeZero, i => -0.0);
	}

	private static void Sequence256Double()
	{
		Sequence256("CreateAlternatingSequence<double>", Vector256.CreateAlternatingSequence(doubles[5], doubles[9]), i => (i & 1) == 0 ? doubles[5] : doubles[9]);
		Sequence256("CreateGeometricSequence<double>", Vector256.CreateGeometricSequence(1.5, 1.25), i => Plain.Geometric(1.5, 1.25, i), Close);
		Sequence256("CreateHarmonicSequence<double>", Vector256.CreateHarmonicSequence(0.5, 0.25), i => (double)(1 / (0.5 + (double)i * 0.25)));
		Sequence256("SignSequence<double>", Vector256<double>.SignSequence, i => (i & 1) == 0 ? (double)1 : (double)(-1));
		Sequence256("NegativeOne<double>", Vector256<double>.NegativeOne, i => (double)(-1));
		Sequence256("E<double>", Vector256<double>.E, i => Math.E);
		Sequence256("Pi<double>", Vector256<double>.Pi, i => Math.PI);
		Sequence256("Tau<double>", Vector256<double>.Tau, i => Math.Tau);
		Sequence256("Epsilon<double>", Vector256<double>.Epsilon, i => double.Epsilon);
		Sequence256("NaN<double>", Vector256<double>.NaN, i => double.NaN, Number);
		Sequence256("PositiveInfinity<double>", Vector256<double>.PositiveInfinity, i => double.PositiveInfinity);
		Sequence256("NegativeInfinity<double>", Vector256<double>.NegativeInfinity, i => double.NegativeInfinity);
		Sequence256("NegativeZero<double>", Vector256<double>.NegativeZero, i => -0.0);
	}

	private static void Sequence512Double()
	{
		Sequence512("CreateAlternatingSequence<double>", Vector512.CreateAlternatingSequence(doubles[5], doubles[9]), i => (i & 1) == 0 ? doubles[5] : doubles[9]);
		Sequence512("CreateGeometricSequence<double>", Vector512.CreateGeometricSequence(1.5, 1.25), i => Plain.Geometric(1.5, 1.25, i), Close);
		Sequence512("CreateHarmonicSequence<double>", Vector512.CreateHarmonicSequence(0.5, 0.25), i => (double)(1 / (0.5 + (double)i * 0.25)));
		Sequence512("SignSequence<double>", Vector512<double>.SignSequence, i => (i & 1) == 0 ? (double)1 : (double)(-1));
		Sequence512("NegativeOne<double>", Vector512<double>.NegativeOne, i => (double)(-1));
		Sequence512("E<double>", Vector512<double>.E, i => Math.E);
		Sequence512("Pi<double>", Vector512<double>.Pi, i => Math.PI);
		Sequence512("Tau<double>", Vector512<double>.Tau, i => Math.Tau);
		Sequence512("Epsilon<double>", Vector512<double>.Epsilon, i => double.Epsilon);
		Sequence512("NaN<double>", Vector512<double>.NaN, i => double.NaN, Number);
		Sequence512("PositiveInfinity<double>", Vector512<double>.PositiveInfinity, i => double.PositiveInfinity);
		Sequence512("NegativeInfinity<double>", Vector512<double>.NegativeInfinity, i => double.NegativeInfinity);
		Sequence512("NegativeZero<double>", Vector512<double>.NegativeZero, i => -0.0);
	}

	private static void SequenceNDouble()
	{
		SequenceN("CreateAlternatingSequence<double>", Vector.CreateAlternatingSequence(doubles[5], doubles[9]), i => (i & 1) == 0 ? doubles[5] : doubles[9]);
		SequenceN("CreateGeometricSequence<double>", Vector.CreateGeometricSequence(1.5, 1.25), i => Plain.Geometric(1.5, 1.25, i), Close);
		SequenceN("CreateHarmonicSequence<double>", Vector.CreateHarmonicSequence(0.5, 0.25), i => (double)(1 / (0.5 + (double)i * 0.25)));
		SequenceN("SignSequence<double>", Vector<double>.SignSequence, i => (i & 1) == 0 ? (double)1 : (double)(-1));
		SequenceN("NegativeOne<double>", Vector<double>.NegativeOne, i => (double)(-1));
		SequenceN("E<double>", Vector<double>.E, i => Math.E);
		SequenceN("Pi<double>", Vector<double>.Pi, i => Math.PI);
		SequenceN("Tau<double>", Vector<double>.Tau, i => Math.Tau);
		SequenceN("Epsilon<double>", Vector<double>.Epsilon, i => double.Epsilon);
		SequenceN("NaN<double>", Vector<double>.NaN, i => double.NaN, Number);
		SequenceN("PositiveInfinity<double>", Vector<double>.PositiveInfinity, i => double.PositiveInfinity);
		SequenceN("NegativeInfinity<double>", Vector<double>.NegativeInfinity, i => double.NegativeInfinity);
		SequenceN("NegativeZero<double>", Vector<double>.NegativeZero, i => -0.0);
	}

	/// <summary>Shuffles with indices inside the vector, the loads and stores for memory that is not read again soon, and conversions of numbers the result type holds.</summary>
	private static void CheckRest()
	{
		ShuffleAndNonTemporalSByte();
		ShuffleAndNonTemporalByte();
		ShuffleAndNonTemporalShort();
		ShuffleAndNonTemporalUShort();
		ShuffleAndNonTemporalInt();
		ShuffleAndNonTemporalUInt();
		ShuffleAndNonTemporalLong();
		ShuffleAndNonTemporalULong();
		ShuffleAndNonTemporalFloat();
		ShuffleAndNonTemporalDouble();
		ConvertToInt64NativeDouble();
		ConvertToUInt64NativeDouble();
		ConvertToUInt32NativeFloat();
		Console.WriteLine("ShuffleNative, LoadAlignedNonTemporal, StoreAlignedNonTemporal: checked");
	}

	private static void ShuffleAndNonTemporalSByte()
	{
		Shuffle64<sbyte, sbyte>("sbyte", sbytes, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("sbyte", sbytes);
		Shuffle128<sbyte, sbyte>("sbyte", sbytes, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("sbyte", sbytes);
		Shuffle256<sbyte, sbyte>("sbyte", sbytes, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("sbyte", sbytes);
		Shuffle512<sbyte, sbyte>("sbyte", sbytes, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("sbyte", sbytes);
	}

	private static void ShuffleAndNonTemporalByte()
	{
		Shuffle64<byte, byte>("byte", bytes, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("byte", bytes);
		Shuffle128<byte, byte>("byte", bytes, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("byte", bytes);
		Shuffle256<byte, byte>("byte", bytes, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("byte", bytes);
		Shuffle512<byte, byte>("byte", bytes, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("byte", bytes);
	}

	private static void ShuffleAndNonTemporalShort()
	{
		Shuffle64<short, short>("short", shorts, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("short", shorts);
		Shuffle128<short, short>("short", shorts, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("short", shorts);
		Shuffle256<short, short>("short", shorts, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("short", shorts);
		Shuffle512<short, short>("short", shorts, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("short", shorts);
	}

	private static void ShuffleAndNonTemporalUShort()
	{
		Shuffle64<ushort, ushort>("ushort", ushorts, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("ushort", ushorts);
		Shuffle128<ushort, ushort>("ushort", ushorts, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("ushort", ushorts);
		Shuffle256<ushort, ushort>("ushort", ushorts, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("ushort", ushorts);
		Shuffle512<ushort, ushort>("ushort", ushorts, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("ushort", ushorts);
	}

	private static void ShuffleAndNonTemporalInt()
	{
		Shuffle64<int, int>("int", ints, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("int", ints);
		Shuffle128<int, int>("int", ints, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("int", ints);
		Shuffle256<int, int>("int", ints, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("int", ints);
		Shuffle512<int, int>("int", ints, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("int", ints);
	}

	private static void ShuffleAndNonTemporalUInt()
	{
		Shuffle64<uint, uint>("uint", uints, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("uint", uints);
		Shuffle128<uint, uint>("uint", uints, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("uint", uints);
		Shuffle256<uint, uint>("uint", uints, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("uint", uints);
		Shuffle512<uint, uint>("uint", uints, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("uint", uints);
	}

	private static void ShuffleAndNonTemporalLong()
	{
		NonTemporal64("long", longs);
		Shuffle128<long, long>("long", longs, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("long", longs);
		Shuffle256<long, long>("long", longs, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("long", longs);
		Shuffle512<long, long>("long", longs, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("long", longs);
	}

	private static void ShuffleAndNonTemporalULong()
	{
		NonTemporal64("ulong", ulongs);
		Shuffle128<ulong, ulong>("ulong", ulongs, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("ulong", ulongs);
		Shuffle256<ulong, ulong>("ulong", ulongs, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("ulong", ulongs);
		Shuffle512<ulong, ulong>("ulong", ulongs, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("ulong", ulongs);
	}

	private static void ShuffleAndNonTemporalFloat()
	{
		Shuffle64<float, int>("float", floats, Vector64.Shuffle, Vector64.ShuffleNative);
		NonTemporal64("float", floats);
		Shuffle128<float, int>("float", floats, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("float", floats);
		Shuffle256<float, int>("float", floats, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("float", floats);
		Shuffle512<float, int>("float", floats, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("float", floats);
	}

	private static void ShuffleAndNonTemporalDouble()
	{
		NonTemporal64("double", doubles);
		Shuffle128<double, long>("double", doubles, Vector128.Shuffle, Vector128.ShuffleNative);
		NonTemporal128("double", doubles);
		Shuffle256<double, long>("double", doubles, Vector256.Shuffle, Vector256.ShuffleNative);
		NonTemporal256("double", doubles);
		Shuffle512<double, long>("double", doubles, Vector512.Shuffle, Vector512.ShuffleNative);
		NonTemporal512("double", doubles);
	}

	private static void ConvertToInt64NativeDouble()
	{
		long[] expected = Convert(doublesThird, value => (long)value);
		Print("ConvertToInt64Native<double>", expected);
		Convert64("ConvertToInt64Native", doublesThird, expected, Vector64.ConvertToInt64Native);
		Convert128("ConvertToInt64Native", doublesThird, expected, Vector128.ConvertToInt64Native);
		Convert256("ConvertToInt64Native", doublesThird, expected, Vector256.ConvertToInt64Native);
		Convert512("ConvertToInt64Native", doublesThird, expected, Vector512.ConvertToInt64Native);
	}

	private static void ConvertToUInt64NativeDouble()
	{
		double[] positive = Each(doublesThird, value => Math.Abs(value));
		ulong[] expected = Convert(positive, value => (ulong)value);
		Print("ConvertToUInt64Native<double>", expected);
		Convert64("ConvertToUInt64Native", positive, expected, Vector64.ConvertToUInt64Native);
		Convert128("ConvertToUInt64Native", positive, expected, Vector128.ConvertToUInt64Native);
		Convert256("ConvertToUInt64Native", positive, expected, Vector256.ConvertToUInt64Native);
		Convert512("ConvertToUInt64Native", positive, expected, Vector512.ConvertToUInt64Native);
	}

	private static void ConvertToUInt32NativeFloat()
	{
		float[] positive = Each(floatsThird, value => MathF.Abs(value));
		uint[] expected = Convert(positive, value => (uint)value);
		Print("ConvertToUInt32Native<float>", expected);
		Convert64("ConvertToUInt32Native", positive, expected, Vector64.ConvertToUInt32Native);
		Convert128("ConvertToUInt32Native", positive, expected, Vector128.ConvertToUInt32Native);
		Convert256("ConvertToUInt32Native", positive, expected, Vector256.ConvertToUInt32Native);
		Convert512("ConvertToUInt32Native", positive, expected, Vector512.ConvertToUInt32Native);
	}
}
