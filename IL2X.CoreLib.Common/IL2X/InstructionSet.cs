using System;

namespace IL2X
{
	/// <summary>
	/// CPU instruction sets hardware intrinsic classes (System.Runtime.Intrinsics.X86.Sse2, ...) stand for.
	///
	/// IL2X decides at compile time which of them a program may use: the SIMD level a program is published
	/// for stands for its instruction sets, and <c>IsSupported</c> of a class is a constant in the code of that
	/// program. This is what .NET Native AOT does for the instruction sets it was told to target; unlike
	/// Native AOT there are no checks left for run time, so a program must only run on CPUs that have
	/// everything it was built for.
	/// </summary>
	public enum InstructionSet
	{
		None = 0,

		// ---- x86 and x64 ----
		/// <summary>Instructions every x86 CPU has; supported whenever intrinsics are compiled for x86 or x64.</summary>
		X86Base = 1,
		Sse,
		Sse2,
		Sse3,
		Ssse3,
		Sse41,
		Sse42,
		Avx,
		Avx2,
		Fma,
		Bmi1,
		Bmi2,
		Lzcnt,
		Popcnt,

		/// <summary>
		/// AVX-512 Foundation. IL2X only knows AVX-512 as the unit every CPU with 512 bit vectors has: F, BW, CD,
		/// DQ and VL together, on top of AVX2 with FMA, BMI1, BMI2 and LZCNT (the level
		/// x86-64-v4 of --simd-level). So the nested VL classes are supported exactly when their outer class is, and there is
		/// no member for VL here. Deviation from the .NET versions that accept any combination of the AVX-512
		/// instruction sets (.NET 10 treats them as one unit as well).
		/// </summary>
		Avx512F,
		Avx512BW,
		Avx512CD,
		Avx512DQ,

		// ---- x86 and x64, extensions: in no level of --simd-level, supported when --simd-extension names them ----
		/// <summary>AVX-512 VBMI (--simd-extension avx512vbmi, on top of x86-64-v4).</summary>
		Avx512Vbmi,
		/// <summary>AES-NI (--simd-extension aes, on top of x86-64-v1).</summary>
		X86Aes,
		/// <summary>PCLMULQDQ, the product of polynomials (--simd-extension pclmulqdq, on top of x86-64-v1).</summary>
		Pclmulqdq,
		/// <summary>AVX-VNNI (--simd-extension avxvnni, on top of x86-64-v3).</summary>
		AvxVnni,
		/// <summary>AVX-512 VBMI2 (--simd-extension avx512vbmi2, on top of x86-64-v4; it brings <see cref="Avx512Vbmi"/> with it).</summary>
		Avx512Vbmi2,
		/// <summary>AVX-512 VNNI, the class AvxVnni.V512 (--simd-extension avx512vnni, on top of x86-64-v4).</summary>
		Avx512Vnni,
		/// <summary>GFNI on 128 bit vectors (--simd-extension gfni, on top of x86-64-v2).</summary>
		Gfni,
		/// <summary>GFNI on 256 bit vectors, the class Gfni.V256: there in a build with gfni for x86-64-v3.</summary>
		GfniV256,
		/// <summary>GFNI on 512 bit vectors, the class Gfni.V512: there in a build with gfni for x86-64-v4.</summary>
		GfniV512,
		/// <summary>
		/// VPCLMULQDQ on 256 bit vectors, the class Pclmulqdq.V256 (--simd-extension vpclmulqdq, on top of
		/// x86-64-v3; it brings <see cref="Pclmulqdq"/> with it).
		/// </summary>
		PclmulqdqV256,
		/// <summary>VPCLMULQDQ on 512 bit vectors, the class Pclmulqdq.V512: there in a build with vpclmulqdq for x86-64-v4.</summary>
		PclmulqdqV512,
		/// <summary>AVX-VNNI-INT8: the sums of products of AVX-VNNI for the other signs of bytes (--simd-extension avxvnniint8, on top of x86-64-v3).</summary>
		AvxVnniInt8,
		/// <summary>AVX-VNNI-INT16: the same for 16 bit numbers with an unsigned side (--simd-extension avxvnniint16, on top of x86-64-v3).</summary>
		AvxVnniInt16,
		/// <summary>
		/// AVX10.2, of which IL2X has only the classes AvxVnniInt8.V512 and AvxVnniInt16.V512: the instructions of
		/// those two sets on 512 bit vectors exist in no other form. No option names it and no build has it, so
		/// the two classes report false and their methods throw.
		/// </summary>
		Avx10v2,
		/// <summary>SERIALIZE, the class X86Serialize (--simd-extension serialize, on top of x86-64-v1).</summary>
		X86Serialize,

		// ---- x86 and x64: the sets .NET has no class for (the classes of System.Runtime.Intrinsics.Extensions.X86) ----
		/// <summary>
		/// F16C, the conversions between numbers of 16 and of 32 bits (half precision): the class F16c. It is part
		/// of the level x86-64-v3, which the psABI defines with it, so no extension names it.
		/// </summary>
		F16c,
		/// <summary>The SHA instructions, for SHA-1 and SHA-256 (--simd-extension sha, on top of x86-64-v1): the class Sha.</summary>
		X86Sha,
		/// <summary>
		/// VAES, the rounds of AES on every 128 bits of a 256 bit vector (--simd-extension vaes, on top of
		/// x86-64-v3; it brings <see cref="X86Aes"/> with it): the class Vaes.
		/// </summary>
		Vaes,
		/// <summary>VAES on 512 bit vectors, the class Vaes.V512: there in a build with vaes for x86-64-v4.</summary>
		VaesV512,
		/// <summary>AVX-512 IFMA, products of 52 bit numbers (--simd-extension avx512ifma, on top of x86-64-v4): the class Avx512Ifma.</summary>
		Avx512Ifma,
		/// <summary>AVX-IFMA, the same on 128 and 256 bit vectors without AVX-512 (--simd-extension avxifma, on top of x86-64-v3): the class AvxIfma.</summary>
		AvxIfma,
		/// <summary>AVX-512 BITALG, bit counts of bytes and 16 bit numbers and the bit shuffle (--simd-extension avx512bitalg, on top of x86-64-v4): the class Avx512Bitalg.</summary>
		Avx512Bitalg,
		/// <summary>AVX-512 VPOPCNTDQ, bit counts of 32 and 64 bit numbers (--simd-extension avx512vpopcntdq, on top of x86-64-v4): the class Avx512Vpopcntdq.</summary>
		Avx512Vpopcntdq,
		/// <summary>AVX-512 VP2INTERSECT, which elements of two vectors are in the other one (--simd-extension avx512vp2intersect, on top of x86-64-v4): the class Avx512Vp2intersect.</summary>
		Avx512Vp2intersect,
		/// <summary>AVX-512 BF16, BFloat16 numbers (--simd-extension avx512bf16, on top of x86-64-v4): the class Avx512Bf16.</summary>
		Avx512Bf16,
		/// <summary>The SHA-512 instructions (--simd-extension sha512, on top of x86-64-v3): the class Sha512 of the X86 namespace.</summary>
		X86Sha512,
		/// <summary>The SM3 instructions (--simd-extension sm3, on top of x86-64-v3): the class Sm3 of the X86 namespace.</summary>
		X86Sm3,
		/// <summary>The SM4 instructions (--simd-extension sm4, on top of x86-64-v3): the class Sm4 of the X86 namespace.</summary>
		X86Sm4,
		/// <summary>AVX-NE-CONVERT, conversions of half precision and BFloat16 numbers in memory (--simd-extension avxneconvert, on top of x86-64-v3): the class AvxNeConvert.</summary>
		AvxNeConvert,

		// ---- ARM ----
		/// <summary>Instructions every ARM CPU has; supported whenever intrinsics are compiled for ARM.</summary>
		ArmBase = 64,

		/// <summary>NEON.</summary>
		AdvSimd,

		// ---- ARM, extensions: in no level of --simd-level, supported when --simd-extension names them ----
		/// <summary>AES and PMULL (--simd-extension aes): the class Arm.Aes.</summary>
		ArmAes,
		/// <summary>CRC32 (--simd-extension crc32): the class Arm.Crc32.</summary>
		ArmCrc32,
		/// <summary>The dot product instructions (--simd-extension dp): the class Arm.Dp.</summary>
		ArmDp,
		/// <summary>SHA-1 (--simd-extension sha, which is this and <see cref="ArmSha256"/>: a CPU has both or none): the class Arm.Sha1.</summary>
		ArmSha1,
		/// <summary>SHA-256 (--simd-extension sha): the class Arm.Sha256.</summary>
		ArmSha256,
		/// <summary>
		/// The Scalable Vector Extension with registers of 128 bits (--simd-extension sve): the class Arm.Sve,
		/// whose vectors are Vector&lt;T&gt;. The vector types themselves stay on NEON.
		/// </summary>
		ArmSve,
		/// <summary>The rounding doubling multiply accumulate instructions of ARMv8.1 (--simd-extension rdm): the class Arm.Rdm.</summary>
		ArmRdm,
		/// <summary>
		/// The SHA-3 instructions of ARMv8.2: EOR3, BCAX, RAX1 and XAR (--simd-extension sha3): the class Arm.Sha3.
		/// A CPU has them together with the SHA-512 instructions, and the compilers switch both on with one
		/// option, so the class System.Runtime.Intrinsics.Extensions.Arm.Sha512 goes by this set too.
		/// </summary>
		ArmSha3,
		/// <summary>
		/// The SM4 instructions of ARMv8.2 (--simd-extension sm4): the class Arm.Sm4. A CPU has them together with
		/// the SM3 instructions, and the compilers switch both on with one option, so the class
		/// System.Runtime.Intrinsics.Extensions.Arm.Sm3 goes by this set too.
		/// </summary>
		ArmSm4,
		/// <summary>
		/// SVE2 with registers of 128 bits (--simd-extension sve2, which is this and <see cref="ArmSve"/>: a CPU
		/// with SVE2 has SVE): the class Arm.Sve2.
		/// </summary>
		ArmSve2,
		/// <summary>The SHA-3 instruction of SVE2, RAX1 (--simd-extension svesha3, which brings <see cref="ArmSve2"/> with it): the class Arm.SveSha3.</summary>
		ArmSveSha3,
		/// <summary>The SM4 instructions of SVE2 (--simd-extension svesm4, which brings <see cref="ArmSve2"/> with it): the class Arm.SveSm4.</summary>
		ArmSveSm4,

		// ---- ARM, extensions .NET has no class for: their classes are in System.Runtime.Intrinsics.Extensions.Arm ----
		/// <summary>The 8 bit integer matrix multiply instructions of ARMv8.6: USDOT, SUDOT, SMMLA, UMMLA and USMMLA (--simd-extension i8mm): the class System.Runtime.Intrinsics.Extensions.Arm.I8mm.</summary>
		ArmI8mm,
		/// <summary>The BFloat16 instructions of ARMv8.6: BFDOT, BFMMLA, BFMLALB, BFMLALT and BFCVT (--simd-extension bf16): the class System.Runtime.Intrinsics.Extensions.Arm.Bf16.</summary>
		ArmBf16,
		/// <summary>The complex number instructions of ARMv8.3: FCADD and FCMLA (--simd-extension fcma): the class System.Runtime.Intrinsics.Extensions.Arm.Fcma.</summary>
		ArmFcma,
		/// <summary>The conversion of JavaScript of ARMv8.3, FJCVTZS (--simd-extension jscvt): the class System.Runtime.Intrinsics.Extensions.Arm.Jscvt.</summary>
		ArmJscvt,
		/// <summary>The rounding to a whole number of 32 or 64 bits of ARMv8.5: FRINT32X, FRINT32Z, FRINT64X and FRINT64Z (--simd-extension frintts): the class System.Runtime.Intrinsics.Extensions.Arm.Frintts.</summary>
		ArmFrintts,
		/// <summary>The table lookups with indices of 2 and 4 bits of ARMv9.5: LUTI2 and LUTI4 (--simd-extension lut): the class System.Runtime.Intrinsics.Extensions.Arm.Lut.</summary>
		ArmLut,
		/// <summary>The minimum and maximum of absolute values of ARMv9.5: FAMIN and FAMAX (--simd-extension faminmax): the class System.Runtime.Intrinsics.Extensions.Arm.Faminmax.</summary>
		ArmFaminmax,
		/// <summary>The AES instructions of SVE2: AESE, AESD, AESMC and AESIMC on SVE registers (--simd-extension sveaes, which brings <see cref="ArmSve2"/> with it): the class System.Runtime.Intrinsics.Extensions.Arm.SveAes.</summary>
		ArmSveAes,
		/// <summary>
		/// The products of polynomials of 64 bits of SVE2, PMULLB and PMULLT with a result of 128 bits
		/// (--simd-extension svepmull128, which brings <see cref="ArmSveAes"/> with it): the class
		/// System.Runtime.Intrinsics.Extensions.Arm.SvePmull128.
		/// </summary>
		ArmSvePmull128,
		/// <summary>The bit permutation instructions of SVE2: BDEP, BEXT and BGRP (--simd-extension svebitperm, which brings <see cref="ArmSve2"/> with it): the class System.Runtime.Intrinsics.Extensions.Arm.SveBitperm.</summary>
		ArmSveBitperm,
		/// <summary>
		/// The instructions of <see cref="ArmI8mm"/> on SVE registers. No name on the command line: a build has
		/// it when it has the extensions i8mm and sve, as a CPU with both has them. The class
		/// System.Runtime.Intrinsics.Extensions.Arm.SveI8mm.
		/// </summary>
		ArmSveI8mm,
		/// <summary>
		/// The instructions of <see cref="ArmBf16"/> on SVE registers. No name on the command line: a build has
		/// it when it has the extensions bf16 and sve, as a CPU with both has them. The class
		/// System.Runtime.Intrinsics.Extensions.Arm.SveBf16.
		/// </summary>
		ArmSveBf16,
		/// <summary>
		/// SME2, the matrix extension of ARMv9.2 with its second version (--simd-extension sme2): the instructions
		/// of the streaming mode and of the ZA array. No class has them as methods, since no other code can run
		/// in that mode: the class System.Runtime.Intrinsics.Extensions.Arm.Sme has whole operations made of them.
		/// </summary>
		ArmSme2,
		/// <summary>
		/// The outer products of double precision numbers of SME (FEAT_SME_F64F64; --simd-extension smef64f64,
		/// which brings <see cref="ArmSme2"/> with it): the class System.Runtime.Intrinsics.Extensions.Arm.SmeF64f64.
		/// </summary>
		ArmSmeF64f64,

		// ---- RISC-V ----
		/// <summary>
		/// The vector extension of RISC-V (V 1.0, with registers of at least 128 bits). .NET has no intrinsics
		/// classes for RISC-V: the set is what the vector types of a build for rv64gcv run on, through the
		/// internal class IL2X.Runtime.RiscVVector.
		/// </summary>
		RiscVVector = 96,
		/// <summary>The conversions between half precision numbers and floats in the vector registers of ARM64 (FCVTL, FCVTN), which every CPU of the level armv8-a has: the class System.Runtime.Intrinsics.Extensions.Arm.HalfConvert.</summary>
		ArmHalfConvert,
		/// <summary>FEAT_FP16 of ARM64, arithmetic on half precision numbers (--simd-extension fp16): the class System.Runtime.Intrinsics.Extensions.Arm.Fp16.</summary>
		ArmFp16,
		/// <summary>FEAT_FHM of ARM64, products of half precision numbers added to floats (--simd-extension fp16fml): the class System.Runtime.Intrinsics.Extensions.Arm.Fp16Fml.</summary>
		ArmFp16Fml,
		/// <summary>Zba of RISC-V, a number shifted by 1 to 3 bits and added (--simd-extension zba): the class System.Runtime.Intrinsics.Extensions.RiscV.Zba.</summary>
		RiscVZba,
		/// <summary>Zbb of RISC-V, the basic bit manipulation: counts of bits, minimum and maximum, rotations, bytes reversed (--simd-extension zbb): the class System.Runtime.Intrinsics.Extensions.RiscV.Zbb.</summary>
		RiscVZbb,
		/// <summary>Zbc of RISC-V, the product of two polynomials (--simd-extension zbc): the class System.Runtime.Intrinsics.Extensions.RiscV.Zbc.</summary>
		RiscVZbc,
		/// <summary>Zbs of RISC-V, one bit of a number cleared, read, inverted or set (--simd-extension zbs): the class System.Runtime.Intrinsics.Extensions.RiscV.Zbs.</summary>
		RiscVZbs,
		/// <summary>The vector extension of RISC-V on registers of at least 256 bits (Zvl256b; --simd-extension zvl256b). The set is what Vector256 and Vector&lt;T&gt; run on in such a build, through the internal class IL2X.Runtime.RiscVVector256.</summary>
		RiscVVector256
	}

	/// <summary>
	/// Marks a hardware intrinsics class with the instruction set its methods need. The compiler answers
	/// <c>IsSupported</c> from it and replaces calls to methods of a class that is not supported in the
	/// SIMD level of the build with code throwing <see cref="PlatformNotSupportedException"/>.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
	public sealed class InstructionSetAttribute : Attribute
	{
		public InstructionSetAttribute(InstructionSet instructionSet)
		{
			InstructionSet = instructionSet;
		}

		public InstructionSet InstructionSet { get; }

		/// <summary>The class is only supported in 64 bit processes (the nested X64 and Arm64 classes).</summary>
		public bool Is64Bit { get; set; }
	}

	/// <summary>
	/// Marks a SIMD vector struct. <see cref="Bits"/> is its size (64, 128, 256 or 512), or 0 for System.Numerics.Vector&lt;T&gt;
	/// whose size is chosen by the SIMD level of the build.
	///
	/// Vectors are ordinary structs in generated code, so they work without any SIMD support. Vectors of a fixed
	/// size are converted to and from the vector type of the C compiler (__m128, __m512i, float32x4_t, ...) where they are
	/// passed to or returned from a native function, which is what the methods of the hardware intrinsic classes
	/// are mapped to with <see cref="NativeExternAttribute"/>.
	/// </summary>
	[AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
	public sealed class NativeVectorAttribute : Attribute
	{
		public NativeVectorAttribute(int bits)
		{
			Bits = bits;
		}

		public int Bits { get; }
	}

	/// <summary>
	/// The field only exists in SIMD levels whose System.Numerics.Vector&lt;T&gt; has at least
	/// <see cref="MinimumBits"/> bits. This is how Vector&lt;T&gt; has a different size per level.
	/// </summary>
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
	public sealed class VectorSizeFieldAttribute : Attribute
	{
		public VectorSizeFieldAttribute(int minimumBits)
		{
			MinimumBits = minimumBits;
		}

		public int MinimumBits { get; }
	}
}
