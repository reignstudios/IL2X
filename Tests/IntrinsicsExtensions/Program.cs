using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.Extensions.Arm;

// The intrinsics classes of IL2X's own, for instructions .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm): Sha512,
// Sm3, I8mm, Bf16, Fcma, Frintts, Jscvt, Lut and Faminmax, and for SVE registers SveAes, SvePmull128, SveBitperm,
// SveI8mm and SveBf16, and the whole operations of SME2 in Sme and SmeF64f64 (Sme.cs).
//
// As in the test HardwareIntrinsics, every operation is computed twice: by plain code, whose result is printed,
// and by the intrinsic, when the build has its extension (--simd-extension). The two must agree; the exit
// code is the number of operations where they did not. So the expected output is one file for every build.
// Which of the classes the build has is a line on standard error, which no test compares: whoever runs the
// test on a new machine reads it there. Sha512 and Sm3 have no extension of their own: they go by 'sha3' and
// 'sm4', and SveI8mm and SveBf16 are there in a build with 'sve' and with 'i8mm' or 'bf16'.
//
// The classes of x86 (System.Runtime.Intrinsics.Extensions.X86) are in X86.cs, under the same rule.
internal static partial class Program
{
	private static int failures;
	private static ulong seed = 0x9E3779B97F4A7C15;

	// ---- helpers ----

	private static ulong Next()
	{
		seed ^= seed << 13;
		seed ^= seed >> 7;
		seed ^= seed << 17;
		return seed;
	}

	private static T[] Each<T>(int count, Func<int, T> element)
	{
		T[] result = new T[count];
		for (int i = 0; i < count; i++) result[i] = element(i);
		return result;
	}

	private static string Hex(ulong value, int digits)
	{
		char[] text = new char[digits];
		for (int i = digits - 1; i >= 0; i--, value >>= 4) text[i] = "0123456789abcdef"[(int)(value & 15)];
		return new string(text);
	}

	/// <summary>Prints what an operation gives, computed without intrinsics.</summary>
	private static T[] Expect<T>(string name, T[] values)
	{
		string line = name + ":";
		for (int i = 0; i < values.Length; i++) line += " " + values[i]!.ToString();
		Console.WriteLine(line);
		return values;
	}

	private static ulong[] ExpectHex(string name, ulong[] values)
	{
		string line = name + ":";
		for (int i = 0; i < values.Length; i++) line += " " + Hex(values[i], 16);
		Console.WriteLine(line);
		return values;
	}

	private static uint[] ExpectHex(string name, uint[] values)
	{
		string line = name + ":";
		for (int i = 0; i < values.Length; i++) line += " " + Hex(values[i], 8);
		Console.WriteLine(line);
		return values;
	}

	private static ushort[] ExpectHex(string name, ushort[] values)
	{
		string line = name + ":";
		for (int i = 0; i < values.Length; i++) line += " " + Hex(values[i], 4);
		Console.WriteLine(line);
		return values;
	}

	// a floating point number is printed and compared as its bits, and every NaN counts as the same number
	private static uint Bits(float value) => float.IsNaN(value) ? 0x7FC00000u : (uint)BitConverter.SingleToInt32Bits(value);
	private static ulong Bits(double value) => double.IsNaN(value) ? 0x7FF8000000000000ul : (ulong)BitConverter.DoubleToInt64Bits(value);

	private static float[] Expect(string name, float[] values)
	{
		ExpectHex(name, Each(values.Length, i => Bits(values[i])));
		return values;
	}

	private static double[] Expect(string name, double[] values)
	{
		ExpectHex(name, Each(values.Length, i => Bits(values[i])));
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

	private static void Check<T>(string name, T[] expected, Vector64<T> actual)
	{
		if (!actual.Equals(Vector64.Create(expected))) Fail(name + " " + actual.ToString());
	}

	private static void Check(string name, float[] expected, Vector128<float> actual)
	{
		for (int i = 0; i < 4; i++)
		{
			if (Bits(expected[i]) != Bits(actual.GetElement(i))) { Fail(name + " " + actual.AsUInt32().ToString()); return; }
		}
	}

	private static void Check(string name, float[] expected, Vector64<float> actual)
	{
		for (int i = 0; i < 2; i++)
		{
			if (Bits(expected[i]) != Bits(actual.GetElement(i))) { Fail(name + " " + actual.AsUInt32().ToString()); return; }
		}
	}

	private static void Check(string name, double[] expected, Vector128<double> actual)
	{
		for (int i = 0; i < 2; i++)
		{
			if (Bits(expected[i]) != Bits(actual.GetElement(i))) { Fail(name + " " + actual.AsUInt64().ToString()); return; }
		}
	}

	private static void Check(string name, float expected, float actual)
	{
		if (Bits(expected) != Bits(actual)) Fail(name + " " + Hex(Bits(actual), 8));
	}

	private static void Check(string name, double expected, double actual)
	{
		if (Bits(expected) != Bits(actual)) Fail(name + " " + Hex(Bits(actual), 16));
	}

	private static void Check(string name, long expected, long actual)
	{
		if (expected != actual) Fail(name + " " + actual.ToString());
	}

	private static void Check(string name, bool expected, bool actual)
	{
		if (expected != actual) Fail(name);
	}

	private static T[] Part<T>(T[] values, int start, int count) => Each(count, i => values[start + i]);

	// The test is a program of .NET too, built with the library System.Runtime.Intrinsics.Extensions, which stands
	// in for the classes of IL2X there: every one of them says no, also where a class of .NET they go by says yes.
	private static bool CompiledByIL2X => System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription == "IL2X";

	private static int Main()
	{
		// the classes without an extension of their own
		Console.WriteLine("Sha512 goes by Sha3: " + (Sha512.IsSupported == (CompiledByIL2X && Sha3.IsSupported) ? "true" : "false"));
		Console.WriteLine("Sm3 goes by Sm4: " + (Sm3.IsSupported == (CompiledByIL2X && Sm4.IsSupported) ? "true" : "false"));

		// what differs between builds goes to standard error
		string extensions = "";
		if (I8mm.IsSupported) extensions += " i8mm";
		if (Bf16.IsSupported) extensions += " bf16";
		if (Fcma.IsSupported) extensions += " fcma";
		if (Jscvt.IsSupported) extensions += " jscvt";
		if (Frintts.IsSupported) extensions += " frintts";
		if (Lut.IsSupported) extensions += " lut";
		if (Faminmax.IsSupported) extensions += " faminmax";
		if (Sha512.IsSupported) extensions += " sha512";
		if (Sm3.IsSupported) extensions += " sm3";
		if (SveAes.IsSupported) extensions += " sveaes";
		if (SvePmull128.IsSupported) extensions += " svepmull128";
		if (SveBitperm.IsSupported) extensions += " svebitperm";
		if (SveI8mm.IsSupported) extensions += " svei8mm";
		if (SveBf16.IsSupported) extensions += " svebf16";
		if (Sme.IsSupported) extensions += " sme2";
		if (SmeF64f64.IsSupported) extensions += " smef64f64";
		extensions += X86Classes();
		Console.Error.WriteLine("extension classes this build has:" + (extensions.Length == 0 ? " none" : extensions));

		// a class for 64 bit processes says what its outer class says: every one of these is for ARM64 only
		Check("Sha512.Arm64", Sha512.IsSupported, Sha512.Arm64.IsSupported);
		Check("Sm3.Arm64", Sm3.IsSupported, Sm3.Arm64.IsSupported);
		Check("I8mm.Arm64", I8mm.IsSupported, I8mm.Arm64.IsSupported);
		Check("Bf16.Arm64", Bf16.IsSupported, Bf16.Arm64.IsSupported);
		Check("Fcma.Arm64", Fcma.IsSupported, Fcma.Arm64.IsSupported);
		Check("Jscvt.Arm64", Jscvt.IsSupported, Jscvt.Arm64.IsSupported);
		Check("Frintts.Arm64", Frintts.IsSupported, Frintts.Arm64.IsSupported);
		Check("Lut.Arm64", Lut.IsSupported, Lut.Arm64.IsSupported);
		Check("Faminmax.Arm64", Faminmax.IsSupported, Faminmax.Arm64.IsSupported);
		Check("SveAes.Arm64", SveAes.IsSupported, SveAes.Arm64.IsSupported);
		Check("SvePmull128.Arm64", SvePmull128.IsSupported, SvePmull128.Arm64.IsSupported);
		Check("SveBitperm.Arm64", SveBitperm.IsSupported, SveBitperm.Arm64.IsSupported);
		Check("SveI8mm.Arm64", SveI8mm.IsSupported, SveI8mm.Arm64.IsSupported);
		Check("SveBf16.Arm64", SveBf16.IsSupported, SveBf16.Arm64.IsSupported);

		// the forms on SVE registers are there with SVE and the extension, and the product of 64 bits never without the AES instructions
		Check("SveI8mm goes by I8mm and Sve", I8mm.IsSupported && Sve.IsSupported, SveI8mm.IsSupported);
		Check("SveBf16 goes by Bf16 and Sve", Bf16.IsSupported && Sve.IsSupported, SveBf16.IsSupported);
		Check("SvePmull128 has SveAes", SvePmull128.IsSupported, SvePmull128.IsSupported && SveAes.IsSupported);
		Check("SveAes has Sve2", SveAes.IsSupported, SveAes.IsSupported && Sve2.IsSupported);
		Check("SveBitperm has Sve2", SveBitperm.IsSupported, SveBitperm.IsSupported && Sve2.IsSupported);

		TestSha512();
		TestSm3();
		TestI8mm();
		TestBf16();
		TestFcma();
		TestFrintts();
		TestJscvt();
		TestLut();
		TestFaminmax();
		TestSveAes();
		TestSvePmull128();
		TestSveBitperm();
		TestX86();
		TestSme();
		TestHalf();
		TestRiscV();

		Console.WriteLine(failures == 0 ? "all intrinsics agree with the plain code" : failures.ToString() + " mismatches");
		return failures;
	}
}
