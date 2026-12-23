using System;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;

#nullable disable // the generic helpers box numbers, which are never null

// The methods of System.Runtime.Intrinsics.Arm.AdvSimd and AdvSimd.Arm64 (NEON), each for every element type it has,
// and those of the extensions whose methods work on vectors: Dp, Rdm, Sha3 and Sm4 (--simd-extension dp, rdm, sha3,
// sm4), which run in a build that has them.
//
// Calls.cs has one method for each: it calls the method three times, with vectors and numbers read from the lists
// below (special numbers among them) and with the lowest, the highest and a middle value of an immediate operand,
// and makes one number of the three results. Expected.cs has the number .NET itself computed for each: the program is
// a plain .NET program too, and 'Neon record' under .NET 11 on an ARM64 CPU prints that file. So a method here has to
// do what the method of .NET does, and what is printed is the same on every CPU and at every SIMD level: a build
// without NEON calls nothing. The CPU that records has to have all of it: a class it does not have gets no numbers.
//
// Every NaN counts as the same number: which of two NaN operands an instruction hands on depends on their order, and
// a compiler may swap the operands of an addition.
internal static unsafe partial class Program
{
	private static readonly sbyte[] sbytes = new sbyte[96], smallSBytes = new sbyte[96];
	private static readonly byte[] bytes = new byte[96], smallBytes = new byte[96];
	private static readonly short[] shorts = new short[96], smallShorts = new short[96];
	private static readonly ushort[] ushorts = new ushort[96], smallUShorts = new ushort[96];
	private static readonly int[] ints = new int[96], smallInts = new int[96];
	private static readonly uint[] uints = new uint[96], smallUInts = new uint[96];
	private static readonly long[] longs = new long[96], smallLongs = new long[96];
	private static readonly ulong[] ulongs = new ulong[96], smallULongs = new ulong[96];
	private static readonly float[] floats = new float[96];
	private static readonly double[] doubles = new double[96];

	private static byte* memory, scratch;
	private static uint seed = 2463534242;
	private static bool record;
	private static int differences;
	private static readonly uint[] results = new uint[Methods];

	private static int Main(string[] args)
	{
		record = args.Length != 0 && args[0] == "record";
		Fill();
		if (AdvSimd.IsSupported) RunAdvSimd();
		if (AdvSimd.Arm64.IsSupported) RunArm64();
		if (Dp.IsSupported) RunDp();
		if (Rdm.IsSupported) RunRdm();
		if (Rdm.Arm64.IsSupported) RunRdmArm64();
		if (Sha3.IsSupported) RunSha3();
		if (Sm4.IsSupported) RunSm4();

		if (record)
		{
			if (!(AdvSimd.Arm64.IsSupported && Dp.IsSupported && Rdm.Arm64.IsSupported && Sha3.IsSupported && Sm4.IsSupported))
			{
				Console.Error.WriteLine("this CPU or this .NET does not have every class of the test: nothing recorded");
				return 1;
			}
			Console.WriteLine("// The numbers .NET 11 computed for the methods of Calls.cs, printed by 'Neon record' on an ARM64 CPU.");
			Console.WriteLine("internal static unsafe partial class Program");
			Console.WriteLine("{");
			Console.WriteLine("\tprivate static readonly uint[] expected =");
			Console.WriteLine("\t{");
			for (int i = 0; i < results.Length; i += 8)
			{
				string line = "\t\t";
				for (int j = i; j < results.Length && j < i + 8; j++) line += "0x" + results[j].ToString("X8") + ", ";
				Console.WriteLine(line.TrimEnd());
			}
			Console.WriteLine("\t};");
			Console.WriteLine("}");
			return 0;
		}

		Console.WriteLine(differences + " results differ from what .NET 11 computed");
		return differences > 100 ? 100 : differences;
	}

	private static uint Next()
	{
		seed ^= seed << 13;
		seed ^= seed >> 17;
		seed ^= seed << 5;
		return seed;
	}

	private static void Fill()
	{
		long[] special = { 0, 1, -1, 2, -2, 3, 127, -128, 128, 255, 256, 32767, -32768, 32768, 65535, 65536, int.MaxValue, int.MinValue, 2147483648, 4294967295, long.MaxValue, long.MinValue, 100, -100 };
		for (int i = 0; i < 96; i++)
		{
			// every third number is a special one, so that each vector has some; the others have any number of bits
			long value = i % 3 == 0 ? special[i / 3 % special.Length] : (long)(((ulong)Next() << 32 | Next()) >> (int)(Next() % 60));
			if (i % 3 == 2) value = -value;
			sbytes[i] = (sbyte)value;
			bytes[i] = (byte)value;
			shorts[i] = (short)value;
			ushorts[i] = (ushort)value;
			ints[i] = (int)value;
			uints[i] = (uint)value;
			longs[i] = value;
			ulongs[i] = (ulong)value;

			// shift counts in both directions and past the size of an element, and indexes into tables of 16 to 64 bytes
			long small = (long)(Next() % 80) - 12;
			smallSBytes[i] = (sbyte)small;
			smallBytes[i] = (byte)(small < 0 ? 200 - small : small);
			smallShorts[i] = (short)small;
			smallUShorts[i] = (ushort)(small < 0 ? -small : small);
			smallInts[i] = (int)small;
			smallUInts[i] = (uint)(small < 0 ? -small : small);
			smallLongs[i] = small;
			smallULongs[i] = (ulong)(small < 0 ? -small : small);
		}

		float[] specialFloats =
		{
			0f, -0f, 1f, -1f, 0.5f, -0.5f, 1.5f, -1.5f, 2.5f, -2.5f, float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.Epsilon, 1e-40f,
			1.17549435E-38f, float.MaxValue, float.MinValue, 16777216f, 8388609f, 0.49999997f, 2147483648f, -2147483648f, 4294967296f, 1e30f, -1e-30f, 65535.5f, -32768.5f,
		};
		double[] specialDoubles =
		{
			0.0, -0.0, 1.0, -1.0, 0.5, -0.5, 1.5, -1.5, 2.5, -2.5, double.NaN, double.PositiveInfinity, double.NegativeInfinity, double.Epsilon, 1e-310,
			2.2250738585072014E-308, double.MaxValue, double.MinValue, 9007199254740992.0, 4503599627370497.0, 0.49999999999999994, 9223372036854775808.0, -9223372036854775808.0,
			18446744073709551616.0, 1e300, -1e-300, 65535.5, -2147483648.5,
		};
		for (int i = 0; i < 96; i++)
		{
			// sixteenths between -1000 and 1000, some of them scaled far up or down
			float number = ((int)(Next() % 32001) - 16000) / 16f;
			uint scale = Next() % 8;
			if (scale == 0) number *= 1e20f;
			if (scale == 1) number *= 1e-20f;
			floats[i] = i % 3 == 0 ? specialFloats[i / 3 % specialFloats.Length] : number;
			doubles[i] = i % 3 == 0 ? specialDoubles[i / 3 % specialDoubles.Length] : scale == 0 ? number * 1e200 : scale == 1 ? number * 1e-200 : number;
		}

		// what the loads read, at any address, and where the stores write
		memory = (byte*)NativeMemory.Alloc(512);
		scratch = (byte*)NativeMemory.Alloc(128);
		for (int i = 0; i < 512; i++) memory[i] = (byte)(Next() >> 11);
	}

	// ---- what the calls are written with ----

	private static T[] Values<T>()
	{
		if (typeof(T) == typeof(sbyte)) return (T[])(object)sbytes;
		if (typeof(T) == typeof(byte)) return (T[])(object)bytes;
		if (typeof(T) == typeof(short)) return (T[])(object)shorts;
		if (typeof(T) == typeof(ushort)) return (T[])(object)ushorts;
		if (typeof(T) == typeof(int)) return (T[])(object)ints;
		if (typeof(T) == typeof(uint)) return (T[])(object)uints;
		if (typeof(T) == typeof(long)) return (T[])(object)longs;
		if (typeof(T) == typeof(ulong)) return (T[])(object)ulongs;
		if (typeof(T) == typeof(float)) return (T[])(object)floats;
		if (typeof(T) == typeof(double)) return (T[])(object)doubles;
		throw new NotSupportedException();
	}

	private static T[] SmallValues<T>()
	{
		if (typeof(T) == typeof(sbyte)) return (T[])(object)smallSBytes;
		if (typeof(T) == typeof(byte)) return (T[])(object)smallBytes;
		if (typeof(T) == typeof(short)) return (T[])(object)smallShorts;
		if (typeof(T) == typeof(ushort)) return (T[])(object)smallUShorts;
		if (typeof(T) == typeof(int)) return (T[])(object)smallInts;
		if (typeof(T) == typeof(uint)) return (T[])(object)smallUInts;
		if (typeof(T) == typeof(long)) return (T[])(object)smallLongs;
		if (typeof(T) == typeof(ulong)) return (T[])(object)smallULongs;
		throw new NotSupportedException();
	}

	/// <summary>The vector that begins at a place of the list which the index picks.</summary>
	private static Vector64<T> V64<T>(int index) where T : struct => Vector64.Create(Values<T>(), index * 7 % 80);
	private static Vector128<T> V128<T>(int index) where T : struct => Vector128.Create(Values<T>(), index * 7 % 80);
	private static Vector64<T> Small64<T>(int index) where T : struct => Vector64.Create(SmallValues<T>(), index * 7 % 80);
	private static Vector128<T> Small128<T>(int index) where T : struct => Vector128.Create(SmallValues<T>(), index * 7 % 80);
	private static T Number<T>(int index) => Values<T>()[index * 7 % 96];

	/// <summary>An address a load reads at: any address, with 256 bytes behind it.</summary>
	private static byte* Memory(int index) => memory + index * 13 % 256;

	/// <summary>The address a store writes at, in memory that is all zero.</summary>
	private static byte* Scratch()
	{
		for (int i = 0; i < 128; i++) scratch[i] = 0;
		return scratch + 3;
	}

	/// <summary>The bits of a number of any element type, every NaN as the same.</summary>
	private static ulong Bits<T>(T value)
	{
		if (typeof(T) == typeof(sbyte)) return (byte)(sbyte)(object)value;
		if (typeof(T) == typeof(byte)) return (byte)(object)value;
		if (typeof(T) == typeof(short)) return (ushort)(short)(object)value;
		if (typeof(T) == typeof(ushort)) return (ushort)(object)value;
		if (typeof(T) == typeof(int)) return (uint)(int)(object)value;
		if (typeof(T) == typeof(uint)) return (uint)(object)value;
		if (typeof(T) == typeof(long)) return (ulong)(long)(object)value;
		if (typeof(T) == typeof(ulong)) return (ulong)(object)value;
		if (typeof(T) == typeof(float))
		{
			float number = (float)(object)value;
			return number != number ? 0x7FC00000u : BitConverter.SingleToUInt32Bits(number);
		}
		if (typeof(T) == typeof(double))
		{
			double number = (double)(object)value;
			return number != number ? 0x7FF8000000000000ul : BitConverter.DoubleToUInt64Bits(number);
		}
		throw new NotSupportedException();
	}

	private static uint Mix(uint hash, ulong bits)
	{
		hash = (hash ^ (uint)bits) * 16777619;
		return (hash ^ (uint)(bits >> 32)) * 16777619;
	}

	private static uint MixNumber<T>(uint hash, T value) => Mix(hash, Bits(value));

	private static uint MixVector<T>(uint hash, Vector64<T> value) where T : struct
	{
		for (int i = 0; i < Vector64<T>.Count; i++) hash = Mix(hash, Bits(value.GetElement(i)));
		return hash;
	}

	private static uint MixVector<T>(uint hash, Vector128<T> value) where T : struct
	{
		for (int i = 0; i < Vector128<T>.Count; i++) hash = Mix(hash, Bits(value.GetElement(i)));
		return hash;
	}

	/// <summary>What a store wrote, with the bytes around it.</summary>
	private static uint MixScratch(uint hash)
	{
		for (int i = 0; i < 128; i++) hash = (hash ^ scratch[i]) * 16777619;
		return hash;
	}

	private static void Check(int index, string name, uint hash)
	{
		if (record)
		{
			results[index] = hash;
			return;
		}
		if (expected.Length != Methods)
		{
			if (differences++ == 0) Console.WriteLine("Expected.cs has " + expected.Length + " numbers for " + Methods + " methods: record it again");
			return;
		}
		if (expected[index] == hash) return;
		differences++;
		if (differences <= 60) Console.WriteLine("differs from .NET: " + name + ": " + hash.ToString("X8") + " in place of " + expected[index].ToString("X8"));
	}
}
