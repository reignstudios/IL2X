using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using ArmAes = System.Runtime.Intrinsics.Arm.Aes;
using ArmCrc32 = System.Runtime.Intrinsics.Arm.Crc32;
using ArmDp = System.Runtime.Intrinsics.Arm.Dp;
using ArmSha1 = System.Runtime.Intrinsics.Arm.Sha1;
using ArmSha256 = System.Runtime.Intrinsics.Arm.Sha256;
using System.Runtime.Intrinsics.X86;
using X86Aes = System.Runtime.Intrinsics.X86.Aes;

// What a SIMD level is: the answers of IsSupported, IsHardwareAccelerated and Vector<T>.Count, which are
// constants of the compiled program, and the code path each of them selects.
//
// The output differs per level: ExpectedOutput.txt holds it for the default (none),
// ExpectedOutput.<level>.txt for a level and ExpectedOutput.<level>+<choices>.txt for a level with vector
// types put on other instructions (--simd-vector). On .NET, where the CPU decides, the exit code counts the
// answers that contradict each other.
internal static class Program
{
	private static int failures;

	private static bool Report(string name, bool supported)
	{
		Console.WriteLine(name + ": " + (supported ? "yes" : "no"));
		return supported;
	}

	/// <summary>An instruction set is only there together with the one it extends.</summary>
	private static void Implies(string name, bool set, bool needed)
	{
		if (!set || needed) return;
		Console.WriteLine("CONTRADICTION " + name);
		failures++;
	}

	/// <summary>
	/// Calls a method of a hardware intrinsics class without asking IsSupported: it gives its result (always 3)
	/// where the instruction set is supported and throws everywhere else.
	/// </summary>
	private static void Call(string name, bool supported, Func<double> call)
	{
		string result;
		bool thrown = false;
		try
		{
			double value = call();
			result = value.ToString();
			if (value != 3) failures++;
		}
		catch (PlatformNotSupportedException)
		{
			result = "PlatformNotSupportedException";
			thrown = true;
		}

		Console.WriteLine(name + ": " + result);
		if (thrown == supported)
		{
			Console.WriteLine("CONTRADICTION " + name);
			failures++;
		}
	}

	/// <summary>The way code is written for several instruction sets: the checks cost nothing, one path is compiled.</summary>
	private static unsafe float Sum(float[] values, out string path)
	{
		float sum = 0;
		int i = 0;
		fixed (float* source = values)
		{
			if (Avx512F.IsSupported)
			{
				path = "avx512";
				Vector512<float> total = Vector512<float>.Zero;
				for (; i + 16 <= values.Length; i += 16) total = Avx512F.Add(total, Avx512F.LoadVector512(source + i));
				Vector256<float> half = Avx.Add(total.GetLower(), total.GetUpper());
				Vector128<float> quarter = Sse.Add(half.GetLower(), half.GetUpper());
				quarter = Sse.Add(quarter, Sse.MoveHighToLow(quarter, quarter));
				sum = quarter.ToScalar() + quarter.GetElement(1);
			}
			else if (Avx.IsSupported)
			{
				path = "avx";
				Vector256<float> total = Vector256<float>.Zero;
				for (; i + 8 <= values.Length; i += 8) total = Avx.Add(total, Avx.LoadVector256(source + i));
				Vector128<float> half = Sse.Add(total.GetLower(), total.GetUpper());
				half = Sse.Add(half, Sse.MoveHighToLow(half, half));
				sum = half.ToScalar() + half.GetElement(1);
			}
			else if (Sse.IsSupported)
			{
				path = "sse";
				Vector128<float> total = Vector128<float>.Zero;
				for (; i + 4 <= values.Length; i += 4) total = Sse.Add(total, Sse.LoadVector128(source + i));
				total = Sse.Add(total, Sse.MoveHighToLow(total, total));
				sum = total.ToScalar() + total.GetElement(1);
			}
			else if (AdvSimd.IsSupported)
			{
				path = "neon";
				Vector128<float> total = Vector128<float>.Zero;
				for (; i + 4 <= values.Length; i += 4) total = AdvSimd.Add(total, AdvSimd.LoadVector128(source + i));
				sum = total.ToScalar() + total.GetElement(1) + total.GetElement(2) + total.GetElement(3);
			}
			else
			{
				path = "portable";
			}
		}

		for (; i < values.Length; i++) sum += values[i];
		return sum;
	}

	private static int Main()
	{
		Console.WriteLine("---- instruction sets ----");
		bool x86 = Report("X86Base", X86Base.IsSupported);
		bool sse = Report("Sse", Sse.IsSupported);
		bool sse2 = Report("Sse2", Sse2.IsSupported);
		bool sse3 = Report("Sse3", Sse3.IsSupported);
		bool ssse3 = Report("Ssse3", Ssse3.IsSupported);
		bool sse41 = Report("Sse41", Sse41.IsSupported);
		bool sse42 = Report("Sse42", Sse42.IsSupported);
		bool avx = Report("Avx", Avx.IsSupported);
		bool avx2 = Report("Avx2", Avx2.IsSupported);
		bool fma = Report("Fma", Fma.IsSupported);
		bool bmi1 = Report("Bmi1", Bmi1.IsSupported);
		bool bmi2 = Report("Bmi2", Bmi2.IsSupported);
		bool lzcnt = Report("Lzcnt", Lzcnt.IsSupported);
		bool popcnt = Report("Popcnt", Popcnt.IsSupported);
		bool avx512f = Report("Avx512F", Avx512F.IsSupported);
		bool avx512bw = Report("Avx512BW", Avx512BW.IsSupported);
		bool avx512cd = Report("Avx512CD", Avx512CD.IsSupported);
		bool avx512dq = Report("Avx512DQ", Avx512DQ.IsSupported);
		bool avx512vbmi = Report("Avx512Vbmi", Avx512Vbmi.IsSupported);
		bool arm = Report("ArmBase", ArmBase.IsSupported);
		bool neon = Report("AdvSimd", AdvSimd.IsSupported);

		Console.WriteLine("---- 64 bit instructions ----");
		bool x64 = Report("X86Base.X64", X86Base.X64.IsSupported);
		bool sse2x64 = Report("Sse2.X64", Sse2.X64.IsSupported);
		bool sse41x64 = Report("Sse41.X64", Sse41.X64.IsSupported);
		bool sse42x64 = Report("Sse42.X64", Sse42.X64.IsSupported);
		bool bmi1x64 = Report("Bmi1.X64", Bmi1.X64.IsSupported);
		bool bmi2x64 = Report("Bmi2.X64", Bmi2.X64.IsSupported);
		bool lzcntx64 = Report("Lzcnt.X64", Lzcnt.X64.IsSupported);
		bool popcntx64 = Report("Popcnt.X64", Popcnt.X64.IsSupported);
		bool avx512fx64 = Report("Avx512F.X64", Avx512F.X64.IsSupported);
		bool arm64 = Report("ArmBase.Arm64", ArmBase.Arm64.IsSupported);
		bool neon64 = Report("AdvSimd.Arm64", AdvSimd.Arm64.IsSupported);

		Console.WriteLine("---- 128 and 256 bit forms of AVX-512 ----");
		bool avx512fvl = Report("Avx512F.VL", Avx512F.VL.IsSupported);
		bool avx512bwvl = Report("Avx512BW.VL", Avx512BW.VL.IsSupported);
		bool avx512cdvl = Report("Avx512CD.VL", Avx512CD.VL.IsSupported);
		bool avx512dqvl = Report("Avx512DQ.VL", Avx512DQ.VL.IsSupported);
		bool avx512vbmivl = Report("Avx512Vbmi.VL", Avx512Vbmi.VL.IsSupported);

		Console.WriteLine("---- extensions of x86 ----");
		bool x86Aes = Report("X86.Aes", X86Aes.IsSupported);
		bool pclmulqdq = Report("X86.Pclmulqdq", Pclmulqdq.IsSupported);
		bool avxVnni = Report("X86.AvxVnni", AvxVnni.IsSupported);
		bool x86Aes64 = Report("X86.Aes.X64", X86Aes.X64.IsSupported);
		bool pclmulqdq64 = Report("X86.Pclmulqdq.X64", Pclmulqdq.X64.IsSupported);
		bool avxVnni64 = Report("X86.AvxVnni.X64", AvxVnni.X64.IsSupported);
		bool gfni = Report("X86.Gfni", Gfni.IsSupported);
		bool gfni256 = Report("X86.Gfni.V256", Gfni.V256.IsSupported);
		bool gfni512 = Report("X86.Gfni.V512", Gfni.V512.IsSupported);
		bool pclmulqdq256 = Report("X86.Pclmulqdq.V256", Pclmulqdq.V256.IsSupported);
		bool pclmulqdq512 = Report("X86.Pclmulqdq.V512", Pclmulqdq.V512.IsSupported);
		bool avx512vbmi2 = Report("X86.Avx512Vbmi2", Avx512Vbmi2.IsSupported);
		bool avx512vbmi2vl = Report("X86.Avx512Vbmi2.VL", Avx512Vbmi2.VL.IsSupported);
		bool avx512vnni = Report("X86.AvxVnni.V512", AvxVnni.V512.IsSupported);
		bool avxVnniInt8 = Report("X86.AvxVnniInt8", AvxVnniInt8.IsSupported);
		bool avxVnniInt8v512 = Report("X86.AvxVnniInt8.V512", AvxVnniInt8.V512.IsSupported);
		bool avxVnniInt864 = Report("X86.AvxVnniInt8.X64", AvxVnniInt8.X64.IsSupported);
		bool avxVnniInt16 = Report("X86.AvxVnniInt16", AvxVnniInt16.IsSupported);
		bool avxVnniInt16v512 = Report("X86.AvxVnniInt16.V512", AvxVnniInt16.V512.IsSupported);
		bool avxVnniInt1664 = Report("X86.AvxVnniInt16.X64", AvxVnniInt16.X64.IsSupported);
		bool serialize = Report("X86.X86Serialize", X86Serialize.IsSupported);
		bool serialize64 = Report("X86.X86Serialize.X64", X86Serialize.X64.IsSupported);

		Console.WriteLine("---- extensions of ARM ----");
		bool armAes = Report("Arm.Aes", ArmAes.IsSupported);
		bool armCrc32 = Report("Arm.Crc32", ArmCrc32.IsSupported);
		bool armDp = Report("Arm.Dp", ArmDp.IsSupported);
		bool armSha1 = Report("Arm.Sha1", ArmSha1.IsSupported);
		bool armSha256 = Report("Arm.Sha256", ArmSha256.IsSupported);
		bool armSve = Report("Arm.Sve", Sve.IsSupported);
		bool armAes64 = Report("Arm.Aes.Arm64", ArmAes.Arm64.IsSupported);
		bool armCrc3264 = Report("Arm.Crc32.Arm64", ArmCrc32.Arm64.IsSupported);
		bool armDp64 = Report("Arm.Dp.Arm64", ArmDp.Arm64.IsSupported);
		bool armSha164 = Report("Arm.Sha1.Arm64", ArmSha1.Arm64.IsSupported);
		bool armSha25664 = Report("Arm.Sha256.Arm64", ArmSha256.Arm64.IsSupported);
		bool armSve64 = Report("Arm.Sve.Arm64", Sve.Arm64.IsSupported);
		bool armRdm = Report("Arm.Rdm", Rdm.IsSupported);
		bool armRdm64 = Report("Arm.Rdm.Arm64", Rdm.Arm64.IsSupported);
		bool armSha3 = Report("Arm.Sha3", Sha3.IsSupported);
		bool armSha364 = Report("Arm.Sha3.Arm64", Sha3.Arm64.IsSupported);
		bool armSm4 = Report("Arm.Sm4", Sm4.IsSupported);
		bool armSm464 = Report("Arm.Sm4.Arm64", Sm4.Arm64.IsSupported);
		bool armSve2 = Report("Arm.Sve2", Sve2.IsSupported);
		bool armSve264 = Report("Arm.Sve2.Arm64", Sve2.Arm64.IsSupported);
		bool armSveSha3 = Report("Arm.SveSha3", SveSha3.IsSupported);
		bool armSveSha364 = Report("Arm.SveSha3.Arm64", SveSha3.Arm64.IsSupported);
		bool armSveSm4 = Report("Arm.SveSm4", SveSm4.IsSupported);
		bool armSveSm464 = Report("Arm.SveSm4.Arm64", SveSm4.Arm64.IsSupported);

		Implies("Sse", sse, x86);
		Implies("Sse2", sse2, sse);
		Implies("Sse3", sse3, sse2);
		Implies("Ssse3", ssse3, sse3);
		Implies("Sse41", sse41, ssse3);
		Implies("Sse42", sse42, sse41);
		Implies("Avx", avx, sse42);
		Implies("Avx2", avx2, avx);
		Implies("Fma", fma, avx);
		Implies("Bmi1", bmi1, x86);
		Implies("Bmi2", bmi2, x86);
		Implies("Lzcnt", lzcnt, x86);
		Implies("Popcnt", popcnt, x86);
		Implies("Popcnt of Sse42", sse42, popcnt);
		Implies("Avx512F", avx512f, avx2 && fma);
		Implies("Avx512BW", avx512bw, avx512f);
		Implies("Avx512CD", avx512cd, avx512f);
		Implies("Avx512DQ", avx512dq, avx512f);
		Implies("Avx512Vbmi", avx512vbmi, avx512bw);
		Implies("X86.Aes", x86Aes, sse2);
		Implies("X86.Pclmulqdq", pclmulqdq, sse2);
		Implies("X86.AvxVnni", avxVnni, avx2);
		Implies("X86.Aes.X64", x86Aes64, x86Aes && x64);
		Implies("X86.Pclmulqdq.X64", pclmulqdq64, pclmulqdq && x64);
		Implies("X86.AvxVnni.X64", avxVnni64, avxVnni && x64);
		Implies("X86.Gfni", gfni, sse41);
		Implies("X86.Gfni.V256", gfni256, gfni && avx);
		Implies("X86.Gfni.V512", gfni512, gfni && avx512f);
		Implies("X86.Pclmulqdq.V256", pclmulqdq256, pclmulqdq && avx);
		Implies("X86.Pclmulqdq.V512", pclmulqdq512, pclmulqdq256 && avx512f);
		Implies("X86.Avx512Vbmi2", avx512vbmi2, avx512vbmi);
		Implies("X86.Avx512Vbmi2.VL", avx512vbmi2vl, avx512vbmi2 && avx512vbmivl);
		Implies("X86.AvxVnni.V512", avx512vnni, avx512f);
		Implies("X86.AvxVnniInt8", avxVnniInt8, avx2);
		Implies("X86.AvxVnniInt8.V512", avxVnniInt8v512, avx512f);
		Implies("X86.AvxVnniInt8.X64", avxVnniInt864, avxVnniInt8 && x64);
		Implies("X86.AvxVnniInt16", avxVnniInt16, avx2);
		Implies("X86.AvxVnniInt16.V512", avxVnniInt16v512, avx512f);
		Implies("X86.AvxVnniInt16.X64", avxVnniInt1664, avxVnniInt16 && x64);
		Implies("X86.X86Serialize.X64", serialize64, serialize && x64);
		Implies("Avx512F.VL", avx512fvl, avx512f);
		Implies("Avx512BW.VL", avx512bwvl, avx512bw && avx512fvl);
		Implies("Avx512CD.VL", avx512cdvl, avx512cd && avx512fvl);
		Implies("Avx512DQ.VL", avx512dqvl, avx512dq && avx512fvl);
		Implies("Avx512Vbmi.VL", avx512vbmivl, avx512vbmi && avx512bwvl);
		Implies("Avx512F.X64", avx512fx64, avx512f && x64);
		Implies("AdvSimd", neon, arm);
		Implies("X86Base and ArmBase", x86, !arm);
		Implies("Sse2.X64", sse2x64, sse2 && x64);
		Implies("Sse41.X64", sse41x64, sse41 && x64);
		Implies("Sse42.X64", sse42x64, sse42 && x64);
		Implies("Bmi1.X64", bmi1x64, bmi1 && x64);
		Implies("Bmi2.X64", bmi2x64, bmi2 && x64);
		Implies("Lzcnt.X64", lzcntx64, lzcnt && x64);
		Implies("Popcnt.X64", popcntx64, popcnt && x64);
		Implies("AdvSimd.Arm64", neon64, neon && arm64);
		Implies("64 bit", x64 || arm64, IntPtr.Size == 8);
		Implies("Arm.Aes", armAes, arm);
		Implies("Arm.Crc32", armCrc32, arm);
		Implies("Arm.Dp", armDp, neon);
		Implies("Arm.Sha1", armSha1, arm && armSha256);
		Implies("Arm.Sha256", armSha256, arm && armSha1);
		Implies("Arm.Aes.Arm64", armAes64, armAes && arm64);
		Implies("Arm.Aes.Arm64 of Arm.Aes", armAes && arm64, armAes64);
		Implies("Arm.Crc32.Arm64", armCrc3264, armCrc32 && arm64);
		Implies("Arm.Dp.Arm64", armDp64, armDp && arm64);
		Implies("Arm.Sha1.Arm64", armSha164, armSha1 && arm64);
		Implies("Arm.Sha256.Arm64", armSha25664, armSha256 && arm64);
		Implies("Arm.Sve", armSve, neon64);
		Implies("Arm.Sve.Arm64", armSve64, armSve);
		Implies("Arm.Rdm", armRdm, neon);
		Implies("Arm.Rdm.Arm64", armRdm64, armRdm && arm64);
		Implies("Arm.Rdm.Arm64 of Arm.Rdm", armRdm && arm64, armRdm64);
		Implies("Arm.Sha3", armSha3, arm);
		Implies("Arm.Sha3.Arm64", armSha364, armSha3 && arm64);
		Implies("Arm.Sm4", armSm4, arm);
		Implies("Arm.Sm4.Arm64", armSm464, armSm4 && arm64);
		Implies("Arm.Sve2", armSve2, armSve);
		Implies("Arm.Sve2.Arm64", armSve264, armSve2 && armSve64);
		Implies("Arm.SveSha3", armSveSha3, armSve2);
		Implies("Arm.SveSha3.Arm64", armSveSha364, armSveSha3 && arm64);
		Implies("Arm.SveSm4", armSveSm4, armSve2);
		Implies("Arm.SveSm4.Arm64", armSveSm464, armSveSm4 && arm64);

		Console.WriteLine("---- vectors ----");
		bool vector64 = Report("Vector64.IsHardwareAccelerated", Vector64.IsHardwareAccelerated);
		bool vector128 = Report("Vector128.IsHardwareAccelerated", Vector128.IsHardwareAccelerated);
		bool vector256 = Report("Vector256.IsHardwareAccelerated", Vector256.IsHardwareAccelerated);
		bool vector512 = Report("Vector512.IsHardwareAccelerated", Vector512.IsHardwareAccelerated);
		bool vector = Report("Vector.IsHardwareAccelerated", Vector.IsHardwareAccelerated);
		Console.WriteLine("Vector<byte>.Count: " + Vector<byte>.Count.ToString());
		Console.WriteLine("Vector<short>.Count: " + Vector<short>.Count.ToString());
		Console.WriteLine("Vector<int>.Count: " + Vector<int>.Count.ToString());
		Console.WriteLine("Vector<float>.Count: " + Vector<float>.Count.ToString());
		Console.WriteLine("Vector<long>.Count: " + Vector<long>.Count.ToString());
		Console.WriteLine("Vector<double>.Count: " + Vector<double>.Count.ToString());
		Console.WriteLine("Vector64<float>.Count: " + Vector64<float>.Count.ToString());
		Console.WriteLine("Vector128<float>.Count: " + Vector128<float>.Count.ToString());
		Console.WriteLine("Vector256<float>.Count: " + Vector256<float>.Count.ToString());
		Console.WriteLine("Vector512<float>.Count: " + Vector512<float>.Count.ToString());

		// A vector type is accelerated with the instructions of its own width. A wider type says nothing about a
		// narrower one: a build can put Vector256 on AVX2 and leave Vector128 without SSE (--simd-vector).
		Implies("Vector64", vector64, neon);
		// RISC-V has no intrinsics classes: the vector extension is there when Vector128 says so
		bool riscv = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.RiscV64;
		Implies("Vector128", vector128, sse2 || neon || riscv);
		// and registers of 256 bits (the extension zvl256b) when Vector256 says so
		Implies("Vector256", vector256, avx2 || riscv);
		Implies("Vector512", vector512, avx512f && avx512bw && avx512cd && avx512dq && avx512fvl);

		// Vector<T> is Vector256 where it has 256 bits and Vector128 where it has 128
		bool wide = Vector<byte>.Count == 32;
		Implies("Vector<byte>.Count", true, wide || Vector<byte>.Count == 16);
		Implies("Vector<T> of 256 bits", wide, vector256);
		Implies("Vector", vector, wide ? vector256 : vector128);
		Implies("Vector128 without Vector", vector128 && !wide, vector);
		Implies("Vector<short>.Count", true, Vector<short>.Count * 2 == Vector<byte>.Count);
		Implies("Vector<int>.Count", true, Vector<int>.Count * 4 == Vector<byte>.Count);
		Implies("Vector<float>.Count", true, Vector<float>.Count * 4 == Vector<byte>.Count);
		Implies("Vector<long>.Count", true, Vector<long>.Count * 8 == Vector<byte>.Count);
		Implies("Vector<double>.Count", true, Vector<double>.Count * 8 == Vector<byte>.Count);
		Implies("Vector64<float>.Count", true, Vector64<float>.Count == 2);
		Implies("Vector128<float>.Count", true, Vector128<float>.Count == 4 && Vector256<float>.Count == 8);
		Implies("Vector512<float>.Count", true, Vector512<float>.Count == 16);

		// vectors work the same with and without acceleration
		Vector<int> sequence = Vector.Add(Vector<int>.One, Vector<int>.One);
		int total = 0;
		for (int i = 0; i < Vector<int>.Count; i++) total += sequence[i];
		Implies("Vector<int>", true, total == 2 * Vector<int>.Count);
		Implies("Vector64<int>", true, Vector64.Sum(Vector64.Create(1, 2) * Vector64.Create(2)) == 6);
		Implies("Vector128<int>", true, Vector128.Sum(Vector128.Create(1, 2, 3, 4) * Vector128.Create(2)) == 20);
		Implies("Vector256<int>", true, Vector256.Sum(Vector256.Create(1, 2, 3, 4, 5, 6, 7, 8) * Vector256.Create(2)) == 72);
		Implies("Vector512<int>", true, Vector512.Sum(Vector512.Create(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16) * Vector512.Create(2)) == 272);

		Console.WriteLine("---- calls without a check ----");
		Call("Sse", sse, () => Sse.Add(Vector128.Create(1f), Vector128.Create(2f)).ToScalar());
		Call("Sse2", sse2, () => Sse2.Add(Vector128.Create(1), Vector128.Create(2)).ToScalar());
		Call("Sse3", sse3, () => Sse3.HorizontalAdd(Vector128.Create(1f, 2f, 3f, 4f), Vector128.Create(5f)).ToScalar());
		Call("Ssse3", ssse3, () => Ssse3.Abs(Vector128.Create(-3)).ToScalar());
		Call("Sse41", sse41, () => Sse41.Max(Vector128.Create(3), Vector128.Create(-5)).ToScalar());
		Call("Sse42", sse42, () => Sse42.CompareGreaterThan(Vector128.Create(5L), Vector128.Create(2L)).ToScalar() + 4);
		Call("Avx", avx, () => Avx.Add(Vector256.Create(1f), Vector256.Create(2f)).ToScalar());
		Call("Avx2", avx2, () => Avx2.Add(Vector256.Create(1), Vector256.Create(2)).ToScalar());
		Call("Fma", fma, () => Fma.MultiplyAdd(Vector128.Create(1f), Vector128.Create(1f), Vector128.Create(2f)).ToScalar());
		Call("Bmi1", bmi1, () => Bmi1.TrailingZeroCount(8u));
		Call("Bmi2", bmi2, () => Bmi2.ZeroHighBits(0xFFu, 2));
		Call("Lzcnt", lzcnt, () => Lzcnt.LeadingZeroCount(0x1FFFFFFFu));
		Call("Popcnt", popcnt, () => Popcnt.PopCount(7u));
		Call("Avx512F", avx512f, () => Avx512F.Add(Vector512.Create(1f), Vector512.Create(2f)).ToScalar());
		Call("Avx512BW", avx512bw, () => Avx512BW.Add(Vector512.Create((short)1), Vector512.Create((short)2)).ToScalar());
		Call("Avx512CD", avx512cd, () => Avx512CD.LeadingZeroCount(Vector512.Create(0x1FFFFFFFu)).ToScalar());
		Call("Avx512DQ", avx512dq, () => Avx512DQ.MultiplyLow(Vector512.Create(1L), Vector512.Create(3L)).ToScalar());
		Call("Avx512Vbmi", avx512vbmi, () => Avx512Vbmi.PermuteVar64x8(Vector512.Create((byte)3), Vector512.Create((byte)5)).ToScalar());
		Call("Avx512F.VL", avx512fvl, () => Avx512F.VL.Abs(Vector128.Create(-3L)).ToScalar());
		Call("Avx512BW.VL", avx512bwvl, () => Avx512BW.VL.CompareGreaterThan(Vector128.Create((byte)5), Vector128.Create((byte)2)).ToScalar() - 252);
		Call("Avx512CD.VL", avx512cdvl, () => Avx512CD.VL.LeadingZeroCount(Vector128.Create(0x1FFFFFFFu)).ToScalar());
		Call("Avx512DQ.VL", avx512dqvl, () => Avx512DQ.VL.MultiplyLow(Vector128.Create(1L), Vector128.Create(3L)).ToScalar());
		Call("Avx512Vbmi.VL", avx512vbmivl, () => Avx512Vbmi.VL.PermuteVar16x8(Vector128.Create((byte)3), Vector128.Create((byte)5)).ToScalar());
		Call("Sse2.X64", sse2x64, () => Sse2.X64.ConvertToInt64(Vector128.Create(3L)));
		Call("Sse42.X64", sse42x64, () => Sse42.X64.Crc32(0ul, 0ul) + 3);
		Call("Bmi1.X64", bmi1x64, () => Bmi1.X64.TrailingZeroCount(8ul));
		Call("Bmi2.X64", bmi2x64, () => Bmi2.X64.ZeroHighBits(0xFFul, 2));
		Call("Lzcnt.X64", lzcntx64, () => Lzcnt.X64.LeadingZeroCount(0x1FFFFFFFFFFFFFFFul));
		Call("Popcnt.X64", popcntx64, () => Popcnt.X64.PopCount(7ul));
		Call("Avx512F.X64", avx512fx64, () => Avx512F.X64.ConvertToUInt64(Vector128.Create(3.0)));
		Call("ArmBase", arm, () => ArmBase.LeadingZeroCount(0x1FFFFFFF));
		Call("AdvSimd", neon, () => AdvSimd.Add(Vector128.Create(1), Vector128.Create(2)).ToScalar());
		Call("ArmBase.Arm64", arm64, () => ArmBase.Arm64.LeadingZeroCount(0x1FFFFFFFFFFFFFFFL));
		Call("AdvSimd.Arm64", neon64, () => AdvSimd.Arm64.Sqrt(Vector128.Create(9f)).ToScalar());
		Call("Arm.Aes", armAes, () => ArmAes.MixColumns(Vector128.Create((byte)3)).ToScalar());
		Call("Arm.Crc32", armCrc32, () => ArmCrc32.ComputeCrc32(0u, (byte)0) + 3);
		Call("Arm.Crc32.Arm64", armCrc3264, () => ArmCrc32.Arm64.ComputeCrc32C(0u, 0ul) + 3);
		Call("Arm.Dp", armDp, () => ArmDp.DotProduct(Vector128.Create(-1), Vector128.Create((sbyte)1), Vector128.Create((sbyte)1)).ToScalar());
		Call("Arm.Sha1", armSha1, () => ArmSha1.FixedRotate(Vector64.CreateScalar(12u)).ToScalar());
		Call("Arm.Sha256", armSha256, () => ArmSha256.ScheduleUpdate0(Vector128<uint>.Zero, Vector128<uint>.Zero).ToScalar() + 3);
		Call("Arm.Sve", armSve, () => (int)Sve.AddAcross(new Vector<int>(1)).ToScalar() - Vector<int>.Count + 3);
		Call("Arm.Rdm", armRdm, () => Rdm.MultiplyRoundedDoublingAndAddSaturateHigh(Vector128.Create(3), Vector128.Create(1), Vector128.Create(1)).ToScalar());
		Call("Arm.Sha3", armSha3, () => Sha3.Xor(Vector128.Create(1), Vector128.Create(4), Vector128.Create(6)).ToScalar());
		Call("Arm.Sm4", armSm4, () => Sm4.Encode(Vector128<uint>.Zero, Vector128<uint>.Zero).ToScalar() == Sm4.Encode(Vector128<uint>.Zero, Vector128<uint>.Zero).GetElement(0) ? 3 : 0);
		Call("Arm.Sve2", armSve2, () => (int)Sve2.AbsoluteDifferenceAdd(new Vector<int>(1), new Vector<int>(7), new Vector<int>(5)).ToScalar());
		Call("Arm.SveSha3", armSveSha3, () => (int)SveSha3.BitwiseRotateLeftBy1AndXor(new Vector<ulong>(1), new Vector<ulong>(1)).ToScalar());
		Call("Arm.SveSm4", armSveSm4, () => SveSm4.Encode(Vector<uint>.Zero, Vector<uint>.Zero).ToScalar() == SveSm4.Encode(Vector<uint>.Zero, Vector<uint>.Zero).GetElement(0) ? 3 : 0);
		Call("X86.Aes", x86Aes, () => X86Aes.InverseMixColumns(Vector128.Create((byte)3)).ToScalar());
		Call("X86.Pclmulqdq", pclmulqdq, () => Pclmulqdq.CarrylessMultiply(Vector128.Create(3ul), Vector128.Create(1ul), 0).ToScalar());
		Call("X86.AvxVnni", avxVnni, () => AvxVnni.MultiplyWideningAndAdd(Vector128.Create(-1), Vector128.Create((byte)1), Vector128.Create((sbyte)1)).ToScalar());
		Call("X86.Gfni", gfni, () => Gfni.GaloisFieldMultiply(Vector128.Create((byte)3), Vector128.Create((byte)1)).ToScalar());
		Call("X86.Gfni.V256", gfni256, () => Gfni.V256.GaloisFieldMultiply(Vector256.Create((byte)3), Vector256.Create((byte)1)).ToScalar());
		Call("X86.Gfni.V512", gfni512, () => Gfni.V512.GaloisFieldMultiply(Vector512.Create((byte)3), Vector512.Create((byte)1)).ToScalar());
		Call("X86.Pclmulqdq.V256", pclmulqdq256, () => Pclmulqdq.V256.CarrylessMultiply(Vector256.Create(3ul), Vector256.Create(1ul), 0).ToScalar());
		Call("X86.Pclmulqdq.V512", pclmulqdq512, () => Pclmulqdq.V512.CarrylessMultiply(Vector512.Create(3ul), Vector512.Create(1ul), 0).ToScalar());
		Call("X86.Avx512Vbmi2", avx512vbmi2, () => Avx512Vbmi2.Compress(Vector512.Create((byte)1), Vector512.Create((byte)0x80), Vector512.Create((byte)3)).ToScalar());
		Call("X86.Avx512Vbmi2.VL", avx512vbmi2vl, () => Avx512Vbmi2.VL.Compress(Vector128.Create((byte)1), Vector128.Create((byte)0x80), Vector128.Create((byte)3)).ToScalar());
		Call("X86.AvxVnni.V512", avx512vnni, () => AvxVnni.V512.MultiplyWideningAndAdd(Vector512.Create(-1), Vector512.Create((byte)1), Vector512.Create((sbyte)1)).ToScalar());
		Call("X86.AvxVnniInt8", avxVnniInt8, () => AvxVnniInt8.MultiplyWideningAndAdd(Vector128.Create(-1), Vector128.Create((sbyte)1), Vector128.Create((sbyte)1)).ToScalar());
		Call("X86.AvxVnniInt8.V512", avxVnniInt8v512, () => AvxVnniInt8.V512.MultiplyWideningAndAdd(Vector512.Create(-1), Vector512.Create((sbyte)1), Vector512.Create((sbyte)1)).ToScalar());
		Call("X86.AvxVnniInt16", avxVnniInt16, () => AvxVnniInt16.MultiplyWideningAndAdd(Vector128.Create(1), Vector128.Create((short)1), Vector128.Create((ushort)1)).ToScalar());
		Call("X86.AvxVnniInt16.V512", avxVnniInt16v512, () => AvxVnniInt16.V512.MultiplyWideningAndAdd(Vector512.Create(1), Vector512.Create((short)1), Vector512.Create((ushort)1)).ToScalar());
		Call("X86.X86Serialize", serialize, () => { X86Serialize.Serialize(); return 3; });

		Console.WriteLine("---- the path a program takes ----");
		float[] values = new float[19];
		for (int i = 0; i < values.Length; i++) values[i] = i + 1;
		float sum = Sum(values, out string path);
		Console.WriteLine("sum: " + sum.ToString() + " (" + path + ")");
		Implies("sum", true, sum == 190);
		Implies("path", true, path == (avx512f ? "avx512" : avx ? "avx" : (sse ? "sse" : (neon ? "neon" : "portable"))));

		if (failures != 0) Console.WriteLine(failures.ToString() + " contradictions");
		return failures;
	}
}
