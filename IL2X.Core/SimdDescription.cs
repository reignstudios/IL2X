using System.Runtime.InteropServices;

namespace IL2X.Core;

/// <summary>CPU families a target can generate hardware intrinsics for.</summary>
public enum TargetArchitecture
{
	/// <summary>Not known, or a CPU without intrinsics support in IL2X: only portable code is generated.</summary>
	Unknown,
	X86,
	X64,
	Arm,
	Arm64,
	/// <summary>RISC-V with 64 bit registers (RV64GC and what a build adds to it).</summary>
	RiscV64
}

/// <summary>The vector types whose instructions a build chooses (see <see cref="SimdDescription.VectorChoice"/>).</summary>
public enum VectorType
{
	Vector64,
	Vector128,
	Vector256,
	Vector512,
	/// <summary>System.Numerics.Vector&lt;T&gt;.</summary>
	Vector
}

/// <summary>What the operations of a vector type run on.</summary>
public enum VectorSet
{
	/// <summary>Portable code, element by element.</summary>
	Software,
	/// <summary>128 bit instructions of x86-64-v1 (SSE and SSE2), and none above them. Needs x86-64-v1.</summary>
	Sse2,
	/// <summary>128 bit instructions up to x86-64-v2 (SSE2 and the forms SSE3, SSSE3, SSE4.1 and SSE4.2 add). Needs x86-64-v2.</summary>
	Sse42,
	/// <summary>256 bit instructions. Needs x86-64-v3.</summary>
	Avx2,
	/// <summary>512 bit instructions. Needs x86-64-v4.</summary>
	Avx512,
	/// <summary>128 bit instructions of ARM (NEON). Needs armv8-a, or armv7-a with the extension neon.</summary>
	Neon,
	/// <summary>The vector extension of RISC-V, on 128 bits (every CPU with the extension has registers that wide). Needs rv64gcv.</summary>
	Rvv,
	/// <summary>The vector extension of RISC-V on 256 bits, for a CPU with registers that wide. Needs rv64gcv with the extension zvl256b.</summary>
	Rvv256
}

/// <summary>
/// The SIMD side of one build: the CPU instruction sets the generated code may use, and what each vector type
/// runs on.
///
/// IL2X models what .NET Native AOT does for a fixed set of instruction sets: <c>Sse2.IsSupported</c>,
/// <c>Vector128.IsHardwareAccelerated</c>, <c>Vector&lt;T&gt;.Count</c> and the like are constants of the build,
/// and code behind a check that is false is not compiled at all. Nothing is checked at run time, not at launch
/// either: a program needs a CPU that has its build level and ends with an illegal instruction on one that does
/// not. A publish makes one build (see <see cref="TargetDescription.Simd"/>); to cover CPUs with different
/// capabilities a program is published once for each. <see cref="None"/>, the default, uses no intrinsics at all:
/// every vector operation runs its portable implementation, on any CPU and with any C compiler.
///
/// Two things are kept apart:
///  - The build level (<see cref="BuildLevel"/>, <see cref="InstructionSets"/>): what the CPU has to have. The
///    intrinsics classes (<c>Avx2.IsSupported</c>), the C compiler flags and the C types of the vectors follow it.
///  - The choice for each vector type (<see cref="VectorChoice"/>): what its operations run on.
///    <c>IsHardwareAccelerated</c> and the size of <c>Vector&lt;T&gt;</c> follow it.
/// A level alone gives every type the widest instructions the level has for it, and the build level is that level.
/// A choice may be given for a single type: below the level it takes instructions away from that type only; above
/// the level it raises the build level to the lowest level that has the set, for the whole program, because the
/// C compiler flags cannot be limited to one type.
/// </summary>
public sealed class SimdDescription
{
	private static readonly TargetArchitecture[] x86 = [TargetArchitecture.X64, TargetArchitecture.X86];
	private static readonly TargetArchitecture[] arm64 = [TargetArchitecture.Arm64];
	private static readonly TargetArchitecture[] arm = [TargetArchitecture.Arm];
	private static readonly TargetArchitecture[] riscv64 = [TargetArchitecture.RiscV64];

	/// <summary>
	/// The levels: (architecture, level) -> instruction sets. A row names what its level adds to the rows of the
	/// same architecture before it.
	///
	/// x86 and x64: the levels of the x86-64 psABI, with the instruction sets IL2X has classes for. AVX-512 only
	/// exists as the unit x86-64-v4 defines (F, BW, CD, DQ and VL, which has no member of its own).
	/// What a CPU can have on top of a level is an extension (<see cref="extensions"/>).
	///
	/// ARM has no such standard: the levels follow the versions of the architecture (ARMv8.0-A and ARMv9.0-A
	/// for arm64, ARMv7-A for arm).
	///
	/// A level has only what its specification requires of every CPU (a decision of the owner). Anything a CPU
	/// of the level may lack is off until the user names it with --simd-extension, also where the C compilers
	/// would switch it on with the name of the level:
	///  - armv9-a is ARMv9.0-A, which is ARMv8.5-A and so has CRC32, the rounding doubling multiplies, the dot
	///    product, the complex number instructions, the conversion of JavaScript and the rounding to a whole
	///    number of 32 or 64 bits. SVE and SVE2 are options of it (no CPU of Apple has them), but Clang and
	///    GCC switch both on for -march=armv9-a and then make SVE code of ordinary loops: the build is told
	///    '+nosve', and 'sve' and 'sve2' are the extensions they are for armv8-a.
	///  - armv7-a has no NEON: it is an option of ARMv7-A (NVIDIA Tegra 2 has none), and the extension 'neon'.
	///  - armv8-a has NEON although ARMv8.0-A allows a CPU without it: no system IL2X builds for runs on one.
	///
	/// RISC-V: rv64gcv is RV64GC with the vector extension (V 1.0), which is what a CPU has to have for
	/// vector code at all. The profiles of RISC-V (RVA22, RVA23) are not levels here: the vector extension is
	/// an option of RVA22, and nearly no CPU has RVA23 yet. .NET has no intrinsics classes for RISC-V, so the
	/// level changes what the vector types run on and nothing a program can ask an IsSupported for.
	/// </summary>
	private static readonly (string Name, TargetArchitecture[] Architectures, InstructionSet[] Adds)[] levels =
	[
		("x86-64-v1", x86, [InstructionSet.X86Base, InstructionSet.Sse, InstructionSet.Sse2]),
		("x86-64-v2", x86, [InstructionSet.Sse3, InstructionSet.Ssse3, InstructionSet.Sse41, InstructionSet.Sse42, InstructionSet.Popcnt]),
		("x86-64-v3", x86, [InstructionSet.Avx, InstructionSet.Avx2, InstructionSet.Fma, InstructionSet.Bmi1, InstructionSet.Bmi2, InstructionSet.Lzcnt, InstructionSet.F16c]),
		("x86-64-v4", x86, [InstructionSet.Avx512F, InstructionSet.Avx512BW, InstructionSet.Avx512CD, InstructionSet.Avx512DQ]),
		("armv8-a", arm64, [InstructionSet.ArmBase, InstructionSet.AdvSimd, InstructionSet.ArmHalfConvert]),
		("armv9-a", arm64, [InstructionSet.ArmCrc32, InstructionSet.ArmRdm, InstructionSet.ArmDp, InstructionSet.ArmFcma, InstructionSet.ArmJscvt, InstructionSet.ArmFrintts]),
		("armv7-a", arm, [InstructionSet.ArmBase]),
		("rv64gcv", riscv64, [InstructionSet.RiscVVector]),
	];

	/// <summary>
	/// The extensions: instruction sets that are in no level, because the CPUs of a level have them or not, one
	/// by one. A build has an extension only when it is named (--simd-extension), and its build level has to be
	/// at least <c>Level</c>, the level whose instructions the extension builds on. The names are those of the
	/// command line; one name can stand for different sets on different architectures.
	/// </summary>
	private static readonly (string Name, TargetArchitecture[] Architectures, string Level, InstructionSet[] Adds)[] extensions =
	[
		// x86: AES-NI and PCLMULQDQ came with the CPUs of 2010 and are in nearly every CPU since, but in no
		// level; AVX-VNNI is in the Intel CPUs from the 12th generation on and in AMD's from Zen 5 on. GFNI,
		// VPCLMULQDQ, AVX-512 VBMI2 and AVX-512 VNNI came with Ice Lake and with Zen 4 (VPCLMULQDQ with
		// Zen 3); GFNI and VPCLMULQDQ are also in the Intel CPUs without AVX-512 from the 12th generation on.
		// A CPU with VPCLMULQDQ has PCLMULQDQ and one with VBMI2 has VBMI, as the classes of .NET say
		// (Avx512Vbmi2 : Avx512Vbmi), so those two bring the older set with them.
		("aes", x86, "x86-64-v1", [InstructionSet.X86Aes]),
		("pclmulqdq", x86, "x86-64-v1", [InstructionSet.Pclmulqdq]),
		("gfni", x86, "x86-64-v2", [InstructionSet.Gfni]),
		("avxvnni", x86, "x86-64-v3", [InstructionSet.AvxVnni]),
		("vpclmulqdq", x86, "x86-64-v3", [InstructionSet.Pclmulqdq, InstructionSet.PclmulqdqV256]),
		("avx512vbmi", x86, "x86-64-v4", [InstructionSet.Avx512Vbmi]),
		("avx512vbmi2", x86, "x86-64-v4", [InstructionSet.Avx512Vbmi, InstructionSet.Avx512Vbmi2]),
		("avx512vnni", x86, "x86-64-v4", [InstructionSet.Avx512Vnni]),

		// AVX-VNNI-INT8 and AVX-VNNI-INT16 are the sums of products of AVX-VNNI for the signs it does not have
		// (Intel CPUs from Arrow Lake and Lunar Lake on, and INT8 in the E-core Xeons from Sierra Forest on;
		// no AMD CPU so far). Their forms on 512 bit vectors are part of AVX10.2 and of no build. SERIALIZE
		// is one instruction that waits for everything before it (Intel CPUs from the 12th generation on).
		("avxvnniint8", x86, "x86-64-v3", [InstructionSet.AvxVnniInt8]),
		("avxvnniint16", x86, "x86-64-v3", [InstructionSet.AvxVnniInt16]),
		("serialize", x86, "x86-64-v1", [InstructionSet.X86Serialize]),

		// The sets .NET has no class for (System.Runtime.Intrinsics.Extensions.X86). The SHA instructions are
		// in the Intel CPUs from Ice Lake on and in every Ryzen; VAES came with Ice Lake and Zen 3 and is in
		// the Intel CPUs without AVX-512 from the 12th generation on, and a CPU with it has AES-NI, so it
		// brings that set with it. The four of AVX-512 are in Ice Lake and later and in Zen 4 and later
		// (VP2INTERSECT only in Tiger Lake and Zen 5, BF16 in Cooper Lake, Sapphire Rapids and Zen 4). The
		// last five came with Arrow Lake and Lunar Lake (AVX-IFMA and AVX-NE-CONVERT also with Sierra
		// Forest); no CPU of AMD has them so far.
		("sha", x86, "x86-64-v1", [InstructionSet.X86Sha]),
		("vaes", x86, "x86-64-v3", [InstructionSet.X86Aes, InstructionSet.Vaes]),
		("avx512ifma", x86, "x86-64-v4", [InstructionSet.Avx512Ifma]),
		("avx512bitalg", x86, "x86-64-v4", [InstructionSet.Avx512Bitalg]),
		("avx512vpopcntdq", x86, "x86-64-v4", [InstructionSet.Avx512Vpopcntdq]),
		("avx512vp2intersect", x86, "x86-64-v4", [InstructionSet.Avx512Vp2intersect]),
		("avx512bf16", x86, "x86-64-v4", [InstructionSet.Avx512Bf16]),
		("avxifma", x86, "x86-64-v3", [InstructionSet.AvxIfma]),
		("avxneconvert", x86, "x86-64-v3", [InstructionSet.AvxNeConvert]),
		("sha512", x86, "x86-64-v3", [InstructionSet.X86Sha512]),
		("sm3", x86, "x86-64-v3", [InstructionSet.X86Sm3]),
		("sm4", x86, "x86-64-v3", [InstructionSet.X86Sm4]),

		// ARMv8-A has these as options of the CPU: the cryptography instructions (a CPU without them is the
		// one of the Raspberry Pi 4), CRC32 (in every CPU from ARMv8.1 on) and the dot product (ARMv8.2, in
		// every CPU from ARMv8.4 on). SHA-1 and SHA-256 are one extension, because a CPU has both or none.
		// Only for 64 bit so far: on 32 bit ARM they need the options of ARMv8, which no build has there.
		// 32 bit ARM: NEON is an option of ARMv7-A, so it is in no level there. It is the one extension that
		// changes what the vector types run on: with it Vector128 is on NEON unless --simd-vector says otherwise.
		("neon", arm, "armv7-a", [InstructionSet.AdvSimd]),
		("aes", arm64, "armv8-a", [InstructionSet.ArmAes]),
		("crc32", arm64, "armv8-a", [InstructionSet.ArmCrc32]),
		("dp", arm64, "armv8-a", [InstructionSet.ArmDp]),
		("sha", arm64, "armv8-a", [InstructionSet.ArmSha1, InstructionSet.ArmSha256]),

		// What came after ARMv8.0 and is in no level either. The rounding doubling multiply accumulate
		// instructions are part of ARMv8.1, so every CPU from then on has them (the Cortex-A55 and A75 and
		// everything later, every CPU of Apple and of Qualcomm's PCs); a build with them is one for ARMv8.1.
		// The SHA-3 and SM4 instructions are options of ARMv8.2: the CPUs of Apple have SHA-3 and no SM4, the
		// Cortex-A720 has both, the Snapdragon 8cx has neither.
		("rdm", arm64, "armv8-a", [InstructionSet.ArmRdm]),
		("sha3", arm64, "armv8-a", [InstructionSet.ArmSha3]),
		("sm4", arm64, "armv8-a", [InstructionSet.ArmSm4]),

		// SVE (an option of ARMv8.2-A, part of ARMv9.0-A): the CPUs of servers since 2020 and those of ARMv9
		// phones and boards have it, the CPUs of Apple and of Qualcomm's PCs do not. The registers have the
		// width the CPU gives them, from 128 bits up; a build is for 128 bits, which every CPU with SVE can
		// run at (the program asks the system for that width when it starts).
		("sve", arm64, "armv8-a", [InstructionSet.ArmSve]),

		// SVE2 (part of ARMv9.0-A): every CPU of ARMv9 has it (the Cortex-A510, A710 and X2 and everything
		// later, the Nvidia N1X), the first CPUs with SVE do not (the A64FX, the Neoverse V1). A CPU with SVE2
		// has SVE, and the class Sve2 derives from Sve, so the extension is both. The SHA-3 and SM4
		// instructions of SVE2 are options of such a CPU; the compilers turn SVE2 on with either, so these
		// two bring it with them.
		("sve2", arm64, "armv8-a", [InstructionSet.ArmSve, InstructionSet.ArmSve2]),
		("svesha3", arm64, "armv8-a", [InstructionSet.ArmSve, InstructionSet.ArmSve2, InstructionSet.ArmSveSha3]),
		("svesm4", arm64, "armv8-a", [InstructionSet.ArmSve, InstructionSet.ArmSve2, InstructionSet.ArmSveSm4]),

		// What .NET has no class for: the classes of these are IL2X's own (System.Runtime.Intrinsics.Extensions.Arm). The sums of
		// products of bytes with mixed signs and the BFloat16 instructions are options of ARMv8.2 and part of
		// ARMv8.6: the CPUs of Apple from the M2 on have them, and so do those of ARMv9 (the Cortex-A510 and
		// A710 and everything later, the Nvidia N1X). The complex number instructions and the conversion of
		// JavaScript are part of ARMv8.3, the rounding to a whole number of 32 or 64 bits is part of ARMv8.5:
		// a build with one of them is one for that architecture. The table lookups with small indices and the
		// minimum and maximum of absolute values are options of ARMv9.2 and part of ARMv9.5 (the Apple M6;
		// Clang has them from version 20 on, GCC from 15 on, and no test machine with Linux or Windows has them).
		// Two more classes need no name here: Sha512 goes by 'sha3' and Sm3 by 'sm4', because a CPU has each
		// pair together and the compilers switch each pair on with one option.
		("i8mm", arm64, "armv8-a", [InstructionSet.ArmI8mm]),
		("bf16", arm64, "armv8-a", [InstructionSet.ArmBf16]),
		("fcma", arm64, "armv8-a", [InstructionSet.ArmFcma]),
		("jscvt", arm64, "armv8-a", [InstructionSet.ArmJscvt]),
		("frintts", arm64, "armv8-a", [InstructionSet.ArmFrintts]),
		("lut", arm64, "armv8-a", [InstructionSet.ArmLut]),
		("faminmax", arm64, "armv8-a", [InstructionSet.ArmFaminmax]),

		// Three options of SVE2 .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm): the AES instructions on SVE
		// registers, the product of polynomials of 64 bits, and the bit permutations. Each is an option of a
		// CPU with SVE2 and brings SVE2 with it, as 'svesha3' and 'svesm4' do. A CPU can have the AES
		// instructions without the product of 64 bits (the Nvidia N1X), never the other way round, and the
		// compilers have one option for the two, so 'svepmull128' is 'sveaes' and its own set. The Cortex-A720
		// has all three.
		("sveaes", arm64, "armv8-a", [InstructionSet.ArmSve, InstructionSet.ArmSve2, InstructionSet.ArmSveAes]),
		("svepmull128", arm64, "armv8-a", [InstructionSet.ArmSve, InstructionSet.ArmSve2, InstructionSet.ArmSveAes, InstructionSet.ArmSvePmull128]),
		("svebitperm", arm64, "armv8-a", [InstructionSet.ArmSve, InstructionSet.ArmSve2, InstructionSet.ArmSveBitperm]),

		// SME2: the matrix extension, with the streaming mode and the ZA array (the class Sme of
		// System.Runtime.Intrinsics.Extensions.Arm; the CPUs of Apple from the M4 on). The outer products of
		// double precision numbers are an option of a CPU with SME and bring SME2 with them here (the CPUs of
		// Apple have them). Run on the Apple M6 only: no test machine with Linux has SME.
		("sme2", arm64, "armv8-a", [InstructionSet.ArmSme2]),
		("smef64f64", arm64, "armv8-a", [InstructionSet.ArmSme2, InstructionSet.ArmSmeF64f64]),
		// Half precision numbers (the classes Fp16 and Fp16Fml of System.Runtime.Intrinsics.Extensions.Arm): the
		// arithmetic is an option of ARMv8.2 and of every later architecture, ARMv9 included, and the widening
		// products need it, as in both compilers. The conversions to and from float are in the level.
		("fp16", arm64, "armv8-a", [InstructionSet.ArmFp16]),
		("fp16fml", arm64, "armv8-a", [InstructionSet.ArmFp16, InstructionSet.ArmFp16Fml]),

		// The bit manipulation extensions of RISC-V (the classes Zba, Zbb, Zbc and Zbs of
		// System.Runtime.Intrinsics.Extensions.RiscV). They work on the integer registers and have nothing to
		// do with vectors, but an extension needs a level and RISC-V has the one. RVA22 requires Zba, Zbb and
		// Zbs and leaves Zbc open; the SpacemiT X60 has all four.
		("zba", riscv64, "rv64gcv", [InstructionSet.RiscVZba]),
		("zbb", riscv64, "rv64gcv", [InstructionSet.RiscVZbb]),
		("zbc", riscv64, "rv64gcv", [InstructionSet.RiscVZbc]),
		("zbs", riscv64, "rv64gcv", [InstructionSet.RiscVZbs]),
		// The width of the registers is an option of the vector extension and so an extension here, not a level.
		// It is one of the two that give vector types other instructions (see Parse): Vector256 and Vector<T>.
		("zvl256b", riscv64, "rv64gcv", [InstructionSet.RiscVVector256]),
	];

	/// <summary>
	/// The forms of an extension on wider registers (the classes V256 and V512 of .NET): a build has
	/// <c>Set</c> when it has <c>Of</c> and its build level is at least <c>Level</c>. They have no name of
	/// their own on the command line, because the instruction is the same one with a wider register: a CPU
	/// with the extension and with the registers has it.
	/// </summary>
	private static readonly (InstructionSet Set, InstructionSet Of, string Level)[] widerForms =
	[
		(InstructionSet.GfniV256, InstructionSet.Gfni, "x86-64-v3"),
		(InstructionSet.GfniV512, InstructionSet.Gfni, "x86-64-v4"),
		(InstructionSet.PclmulqdqV512, InstructionSet.PclmulqdqV256, "x86-64-v4"),
		(InstructionSet.VaesV512, InstructionSet.Vaes, "x86-64-v4"),
	];

	/// <summary>
	/// The forms of an extension on SVE registers (System.Runtime.Intrinsics.Extensions.Arm.SveI8mm, SveBf16): a build has
	/// <c>Set</c> when it has <c>Of</c> and SVE. They have no name of their own on the command line: a CPU
	/// with the extension and with SVE has the instructions on SVE registers too, and the compilers have
	/// them with the two options.
	/// </summary>
	private static readonly (InstructionSet Set, InstructionSet Of)[] sveForms =
	[
		(InstructionSet.ArmSveI8mm, InstructionSet.ArmI8mm),
		(InstructionSet.ArmSveBf16, InstructionSet.ArmBf16),
	];

	/// <summary>The level a set of <see cref="VectorSet"/> of x86 needs, as an index into the x86 rows of <see cref="levels"/>; -1 for none.</summary>
	private static int LevelIndex(VectorSet set) => set switch
	{
		VectorSet.Sse2 => 0,
		VectorSet.Sse42 => 1,
		VectorSet.Avx2 => 2,
		VectorSet.Avx512 => 3,
		_ => -1
	};

	/// <summary>
	/// The row of <see cref="levels"/> with the first level of an architecture that has one set of vector
	/// instructions (ARM, RISC-V), which is the one <see cref="VectorSet.Neon"/> or <see cref="VectorSet.Rvv"/>
	/// needs there; -1 for x86 and for an architecture without levels.
	/// </summary>
	private static int OneSetLevelIndex(TargetArchitecture architecture) => Array.FindIndex(levels, level => level.Architectures != x86 && level.Architectures.Contains(architecture));

	/// <summary>The set of vector instructions of an architecture that has one (see <see cref="OneSetLevelIndex"/>).</summary>
	private static VectorSet OneSet(TargetArchitecture architecture) => architecture == TargetArchitecture.RiscV64 ? VectorSet.Rvv : VectorSet.Neon;

	private readonly SortedSet<InstructionSet> instructionSets;
	private readonly VectorSet[] vectorChoices;

	private SimdDescription(string name, string givenChoices, string givenExtensions, string buildLevel, TargetArchitecture architecture, IEnumerable<InstructionSet> instructionSets, VectorSet[] vectorChoices)
	{
		Name = name;
		GivenVectorChoices = givenChoices;
		GivenExtensions = givenExtensions;
		BuildLevel = buildLevel;
		this.instructionSets = new SortedSet<InstructionSet>(instructionSets);
		this.vectorChoices = vectorChoices;
		Architecture = this.instructionSets.Count == 0 ? TargetArchitecture.Unknown : architecture;
	}

	/// <summary>The level without intrinsics: portable code only. The default on every architecture.</summary>
	public static SimdDescription None { get; } = new("none", "", "", "none", TargetArchitecture.Unknown, [], new VectorSet[5]);

	/// <summary>The name of the level that was asked for.</summary>
	public string Name { get; }

	/// <summary>
	/// The choices that were given for single vector types, as the command line takes them and in the order of
	/// <see cref="VectorType"/> ("vector256=sse4.2,vector=sse4.2"); empty when there are none.
	/// </summary>
	public string GivenVectorChoices { get; }

	/// <summary>
	/// The extensions that were given, as the command line takes them and in the order of the table
	/// ("avx512vbmi"); empty when there are none.
	/// </summary>
	public string GivenExtensions { get; }

	/// <summary>
	/// What was asked for in one name: the level, after a '+' the choices given for vector types, and after
	/// another '+' each extension ("x86-64-v3", "x86-64-v3+vector256=sse4.2,vector=sse4.2", "x86-64-v4+avx512vbmi").
	/// The test command looks for the expected output of a SIMD run under this name.
	/// </summary>
	public string FullName => Name + (GivenVectorChoices.Length == 0 ? "" : "+" + GivenVectorChoices) + (GivenExtensions.Length == 0 ? "" : "+" + GivenExtensions);

	/// <summary>
	/// The name of the level the program is built for and a CPU has to have to run it: <see cref="Name"/>, or the
	/// lowest level above it that has every set a vector type was put on. <see cref="InstructionSets"/> are its
	/// sets and those of the extensions that were given.
	/// </summary>
	public string BuildLevel { get; }

	/// <summary>
	/// The build is one for ARMv9.0-A (the level armv9-a): the C compilers are told that architecture, and
	/// with it that SVE and SVE2 are off unless an extension has them.
	/// </summary>
	public bool IsArmV9 => BuildLevel == "armv9-a";

	/// <summary>The CPU family the intrinsics are for; <see cref="TargetArchitecture.Unknown"/> when there are none.</summary>
	public TargetArchitecture Architecture { get; }

	public IReadOnlyCollection<InstructionSet> InstructionSets => instructionSets;

	/// <summary>False for <see cref="None"/>.</summary>
	public bool IsEnabled => instructionSets.Count != 0;

	public bool IsX86 => Architecture is TargetArchitecture.X86 or TargetArchitecture.X64;
	public bool IsArm => Architecture is TargetArchitecture.Arm or TargetArchitecture.Arm64;
	public bool IsRiscV => Architecture is TargetArchitecture.RiscV64;
	public bool Is64Bit => Architecture is TargetArchitecture.X64 or TargetArchitecture.Arm64 or TargetArchitecture.RiscV64;

	/// <summary>Whether the build level has the instruction set: what the intrinsics classes and the C compiler flags go by.</summary>
	public bool IsSupported(InstructionSet instructionSet) => instructionSets.Contains(instructionSet);

	/// <summary>
	/// What the operations of a vector type run on. A type that is not on the instructions of its own width runs
	/// on the next narrower type and has that type's choice: Vector256 on <see cref="VectorSet.Sse42"/> is two
	/// Vector128 halves, Vector512 on <see cref="VectorSet.Avx2"/> two Vector256 halves.
	///
	/// A level gives every type the widest instructions it has for it: Vector128 SSE from x86-64-v1, Vector256
	/// AVX2 from x86-64-v3, Vector512 AVX-512 with x86-64-v4. Vector&lt;T&gt; is on AVX2 (256 bits) from x86-64-v3
	/// and goes with Vector128 below it. Vector64 is portable code in every level.
	///
	/// On ARM a level gives Vector128 NEON (<see cref="VectorSet.Neon"/>), and the wider types and Vector&lt;T&gt;
	/// run on it: Vector256 is two Vector128 halves there and Vector512 two Vector256 halves, as in .NET, which
	/// has no wider instructions for them on ARM either.
	///
	/// Deviation from .NET: Vector64 is <see cref="VectorSet.Software"/> with NEON too, where .NET runs it on
	/// the 64 bit forms of NEON.
	///
	/// On RISC-V the level gives Vector128 the vector extension (<see cref="VectorSet.Rvv"/>), on 128 bits
	/// whatever the width of the registers of the CPU, and the wider types and Vector&lt;T&gt; run on it as on
	/// ARM. .NET itself has no vector code for RISC-V. The extension zvl256b says that the registers have at
	/// least 256 bits and gives Vector256 and Vector&lt;T&gt; those (<see cref="VectorSet.Rvv256"/>), as
	/// x86-64-v3 gives them AVX2; Vector512 is two Vector256 halves then.
	/// </summary>
	public VectorSet VectorChoice(VectorType type) => vectorChoices[(int)type];

	/// <summary>
	/// Whether the code of a vector type may use an instruction set: the build level has it, and it is not above
	/// what the type runs on. The build level alone would not do: with Vector256 put on
	/// <see cref="VectorSet.Sse42"/> in a build for x86-64-v3, <c>Avx2.IsSupported</c> is true for the program, but
	/// the code of Vector256 has to take the path of the two halves. <see cref="VectorSet.Sse2"/> covers the sets
	/// of x86-64-v1, <see cref="VectorSet.Sse42"/> those up to x86-64-v2, <see cref="VectorSet.Avx2"/> up to x86-64-v3 and <see cref="VectorSet.Avx512"/> all of
	/// them; a type on <see cref="VectorSet.Software"/> uses none. On ARM there is one set of instructions so
	/// far, and a type on <see cref="VectorSet.Neon"/> uses all the build level has. The set of an extension
	/// counts as one of the level the extension builds on.
	/// </summary>
	public bool IsSupportedIn(VectorType type, InstructionSet instructionSet)
	{
		if (!IsSupported(instructionSet)) return false;
		if (IsArm) return VectorChoice(type) == VectorSet.Neon;
		// a type on the 256 bit form uses the 128 bit form too (its halves, and what Vector128 does for it)
		if (IsRiscV) return instructionSet == InstructionSet.RiscVVector256 ? VectorChoice(type) == VectorSet.Rvv256 : VectorChoice(type) is VectorSet.Rvv or VectorSet.Rvv256;

		// the x86 levels are the first rows of the table, so an index is a level there
		int highest = VectorChoice(type) switch
		{
			VectorSet.Sse2 => 0,
			VectorSet.Sse42 => 1,
			VectorSet.Avx2 => 2,
			VectorSet.Avx512 => 3,
			_ => -1
		};
		int needed = Array.FindIndex(levels, level => level.Adds.Contains(instructionSet));
		if (needed < 0)
		{
			int wider = Array.FindIndex(widerForms, form => form.Set == instructionSet);
			string level = wider >= 0 ? widerForms[wider].Level : Array.Find(extensions, extension => extension.Adds.Contains(instructionSet)).Level;
			needed = Array.FindIndex(levels, entry => entry.Name == level);
		}
		return needed <= highest;
	}

	/// <summary>Vector&lt;T&gt; operations run on SIMD instructions, of 128 or 256 bits.</summary>
	public bool IsVectorAccelerated => VectorChoice(VectorType.Vector) != VectorSet.Software;

	/// <summary>Vector128 operations run on SIMD instructions. As in .NET this needs SSE2 on x86 and NEON on ARM.</summary>
	public bool IsVector128Accelerated => VectorChoice(VectorType.Vector128) is VectorSet.Sse2 or VectorSet.Sse42 or VectorSet.Neon or VectorSet.Rvv;

	/// <summary>Vector256 operations run on 256 bit instructions. As in .NET this needs AVX2 (AVX alone has no integer operations).</summary>
	public bool IsVector256Accelerated => VectorChoice(VectorType.Vector256) is VectorSet.Avx2 or VectorSet.Rvv256;

	/// <summary>
	/// Vector512 operations run on 512 bit instructions. As in .NET this needs x86-64-v4 (AVX-512 F, BW, CD, DQ
	/// and VL on top of x86-64-v3).
	///
	/// Deviation from .NET, which reports false on the CPUs that lower their clock rate for 512 bit instructions
	/// (the first Intel generations with AVX-512): a level does not know the CPU it will run on, so
	/// naming x86-64-v4 is taken as the wish to use it.
	/// </summary>
	public bool IsVector512Accelerated => VectorChoice(VectorType.Vector512) == VectorSet.Avx512;

	/// <summary>
	/// Size of System.Numerics.Vector&lt;T&gt;: 256 bits on AVX2 and 128 bits otherwise. As in .NET it stays at
	/// 256 bits with AVX-512; programs that want 512 bit vectors use Vector512.
	/// </summary>
	public int VectorBits => VectorChoice(VectorType.Vector) is VectorSet.Avx2 or VectorSet.Rvv256 ? 256 : 128;

	/// <summary>
	/// The processor of this machine: the one its system runs on, not the one this process was built for. They
	/// differ when .NET itself runs emulated (an x64 .NET on Windows ARM64 or under Rosetta, a 32 bit .NET on a
	/// 64 bit system), and a program built for the processor of such a process would not start here.
	/// </summary>
	public static TargetArchitecture HostArchitecture => RuntimeInformation.OSArchitecture switch
	{
		System.Runtime.InteropServices.Architecture.X86 => TargetArchitecture.X86,
		System.Runtime.InteropServices.Architecture.X64 => TargetArchitecture.X64,
		System.Runtime.InteropServices.Architecture.Arm => TargetArchitecture.Arm,
		System.Runtime.InteropServices.Architecture.Arm64 => TargetArchitecture.Arm64,
		System.Runtime.InteropServices.Architecture.RiscV64 => TargetArchitecture.RiscV64,
		_ => TargetArchitecture.Unknown
	};

	/// <summary>The accepted levels, for help texts and error messages.</summary>
	public const string Syntax = "none, x86-64-v1, x86-64-v2, x86-64-v3, x86-64-v4, armv8-a, armv9-a, armv7-a or rv64gcv";

	/// <summary>
	/// The level of a name (see <see cref="Syntax"/>) for an architecture. A level has the instruction sets of the
	/// levels of its architecture before it; the four x86-64 levels are the same for x86 and x64.
	/// Throws <see cref="FormatException"/> for a name that is not a level, is reserved for later, or belongs to
	/// another architecture.
	/// </summary>
	public static SimdDescription Parse(string text, TargetArchitecture architecture) => Parse(text, architecture, [], []);

	/// <summary>
	/// Why a program of this description cannot be built for a platform, or null. SVE is for Linux and
	/// Windows: no CPU of Apple has it outside the streaming mode of SME. On Linux the program asks the system
	/// for registers of 128 bits when it starts, on Windows, which has no call for that, it ends on a CPU
	/// with wider ones (il2x_require_sve_width in il2x_runtime.c). The C compiler of Microsoft has no SVE
	/// vectors of a fixed width, which the C target says itself (CTargetDescription.CanBuild). SM4 is not
	/// for macOS: the compilers are told no extension there, because the CPU they compile for has all the
	/// others, and no CPU of Apple has SM4.
	/// </summary>
	public string? ProblemOn(PlatformDescription platform)
	{
		if (IsSupported(InstructionSet.ArmSve) && !platform.Equals(PlatformDescription.Linux) && platform.WindowsVersion == null)
		{
			return $"SVE (the SIMD extensions 'sve', 'sve2', 'svesha3', 'svesm4', 'sveaes', 'svepmull128' and 'svebitperm') is for Linux and Windows, not for {platform.Id}";
		}
		if (IsSupported(InstructionSet.ArmSm4) && platform.Equals(PlatformDescription.MacOs))
		{
			return "The SIMD extension 'sm4' is not for macos: no CPU of Apple has the SM4 instructions";
		}
		if (IsSupported(InstructionSet.ArmSme2))
		{
			// Windows keeps no ZA array for a thread that IL2X knows of, and no C compiler of it was tried
			if (platform.WindowsVersion != null) return $"SME (the SIMD extensions 'sme2' and 'smef64f64') is for macOS and Linux, not for {platform.Id}";
			// a build with SVE is one for registers of 128 bits, and the compilers would take the registers of
			// the streaming mode for that wide too
			if (IsSupported(InstructionSet.ArmSve)) return "SME (the SIMD extensions 'sme2' and 'smef64f64') is not for a build with SVE yet: the registers of the streaming mode have a width of their own";
		}
		return null;
	}

	/// <summary>The form of a list of extensions, for help texts and error messages.</summary>
	public static string ExtensionSyntax => "<name>[,<name>...], with the names " + string.Join(", ", extensions.Select(extension => extension.Name).Distinct());

	/// <summary>
	/// Reads a list of extensions (see <see cref="ExtensionSyntax"/>) into their names. Throws
	/// <see cref="FormatException"/> for a name that is no extension of any architecture. Whether the build can
	/// have an extension is for
	/// <see cref="Parse(string, TargetArchitecture, IReadOnlyList{KeyValuePair{VectorType, VectorSet}}, IReadOnlyList{string})"/>
	/// to say.
	/// </summary>
	public static IReadOnlyList<string> ParseExtensions(string text)
	{
		var names = new List<string>();
		foreach (string part in text.Split(','))
		{
			string name = part.Trim().ToLowerInvariant();
			if (name.Length == 0) throw new FormatException($"'{text.Trim()}' has an empty name in it (expected {ExtensionSyntax})");
			if (!Array.Exists(extensions, extension => extension.Name == name))
			{
				string hint = Array.Exists(levels, level => level.Name == name) || name == "none" ? $": '{name}' is a SIMD level, which --simd-level takes" : "";
				throw new FormatException($"Unknown SIMD extension '{part.Trim()}'{hint} (expected {ExtensionSyntax})");
			}
			names.Add(name);
		}
		return names;
	}

	/// <summary>The form of the choices for vector types, for help texts and error messages.</summary>
	public const string VectorChoiceSyntax = "<type>=<set>[,<type>=<set>...], with the types vector64, vector128, vector256, vector512 and vector, and the sets software, sse2, sse4.2, avx2, avx512, neon and rvv";

	/// <summary>
	/// Reads choices for vector types (see <see cref="VectorChoiceSyntax"/>). Throws <see cref="FormatException"/>
	/// for a type or a set that does not exist. Whether a choice can be built is for
	/// <see cref="Parse(string, TargetArchitecture, IReadOnlyList{KeyValuePair{VectorType, VectorSet}})"/> to say.
	/// </summary>
	public static IReadOnlyList<KeyValuePair<VectorType, VectorSet>> ParseVectorChoices(string text)
	{
		var choices = new List<KeyValuePair<VectorType, VectorSet>>();
		foreach (string part in text.Split(','))
		{
			string entry = part.Trim().ToLowerInvariant();
			int separator = entry.IndexOf('=');
			if (separator <= 0 || separator == entry.Length - 1)
			{
				throw new FormatException($"'{part.Trim()}' does not put a vector type on a set (expected {VectorChoiceSyntax})");
			}

			string typeName = entry[..separator].Trim();
			string setName = entry[(separator + 1)..].Trim();
			int type = Array.IndexOf(vectorTypeNames, typeName);
			if (type < 0) throw new FormatException($"Unknown vector type '{typeName}' (expected {string.Join(", ", vectorTypeNames[..^1])} or {vectorTypeNames[^1]})");
			int set = Array.IndexOf(vectorSetNames, setName);
			if (set < 0)
			{
				throw new FormatException($"Unknown set '{setName}' for a vector type (expected {string.Join(", ", vectorSetNames[..^1])} or {vectorSetNames[^1]})");
			}
			choices.Add(new((VectorType)type, (VectorSet)set));
		}
		return choices;
	}

	/// <summary>The names of <see cref="VectorType"/> and <see cref="VectorSet"/> on the command line, in the order of their values.</summary>
	private static readonly string[] vectorTypeNames = ["vector64", "vector128", "vector256", "vector512", "vector"];
	private static readonly string[] vectorSetNames = ["software", "sse2", "sse4.2", "avx2", "avx512", "neon", "rvv", "rvv256"];

	/// <summary>What the documentation calls a vector type.</summary>
	private static readonly string[] vectorTypeTitles = ["Vector64", "Vector128", "Vector256", "Vector512", "Vector<T>"];

	private static string ChoiceText(VectorType type, VectorSet set) => vectorTypeNames[(int)type] + "=" + vectorSetNames[(int)set];

	/// <summary>
	/// The build of a level (see <see cref="Parse(string, TargetArchitecture)"/>) with the vector types of
	/// <paramref name="vectorChoices"/> put on the set named for them. The other types keep what the level gives
	/// them (see <see cref="VectorChoice"/>). The build level is the level, or the lowest level above it that has
	/// every set named.
	///
	/// Throws <see cref="FormatException"/> for what cannot be built: a type named twice, a set of another
	/// architecture, a set there is no code for (one wider than the type, anything but software for Vector64), and
	/// a choice the next narrower type contradicts. A type that is not on the instructions of its own width runs
	/// on the next narrower type, so it can only be on what that type is on; the message names the choice that
	/// is missing.
	/// </summary>
	public static SimdDescription Parse(string text, TargetArchitecture architecture, IReadOnlyList<KeyValuePair<VectorType, VectorSet>> vectorChoices)
	{
		return Parse(text, architecture, vectorChoices, []);
	}

	/// <summary>
	/// The build of a level and its vector choices with the extensions of <paramref name="extensionNames"/>
	/// (names <see cref="ParseExtensions"/> read) on top. An extension adds its instruction sets to the build and
	/// changes nothing else: no vector type runs on other instructions because of it, and the build level stays.
	///
	/// Throws <see cref="FormatException"/> for an extension that is named twice, one of another architecture,
	/// and one whose level the build does not have: an extension never raises the build level, because the
	/// level is the larger decision and is not made in passing.
	/// </summary>
	public static SimdDescription Parse(string text, TargetArchitecture architecture, IReadOnlyList<KeyValuePair<VectorType, VectorSet>> vectorChoices, IReadOnlyList<string> extensionNames)
	{
		string name = text.Trim().ToLowerInvariant();
		int index = -1;
		if (name != "none")
		{
			index = Array.FindIndex(levels, level => level.Name == name);
			if (index < 0)
			{
				throw new FormatException($"Unknown SIMD level '{text.Trim()}' (expected {Syntax})");
			}

			var architectures = levels[index].Architectures;
			if (!architectures.Contains(architecture))
			{
				string family = string.Join(" and ", architectures.Select(ArchitectureName));
				throw new FormatException($"'{name}' is a SIMD level of {family}, but the target architecture is {ArchitectureName(architecture)}");
			}
		}

		// The build level: the level, raised to the one the sets named for vector types need. The x86 levels are
		// the first rows of the table, so an index is a level there; NEON needs the first level of its architecture.
		int buildIndex = index;
		var given = new SortedDictionary<VectorType, VectorSet>();
		foreach (var choice in vectorChoices)
		{
			var (type, set) = (choice.Key, choice.Value);
			string choiceText = ChoiceText(type, set);
			if (!given.TryAdd(type, set)) throw new FormatException($"{vectorTypeNames[(int)type]} is put on a set more than once");

			if (set == VectorSet.Software) continue;
			string title = vectorTypeTitles[(int)type];
			if (set is VectorSet.Neon or VectorSet.Rvv or VectorSet.Rvv256)
			{
				int neon = OneSetLevelIndex(architecture);
				if (neon < 0 || OneSet(architecture) != (set == VectorSet.Rvv256 ? VectorSet.Rvv : set))
				{
					var family = set == VectorSet.Neon ? arm64.Concat(arm) : riscv64;
					throw new FormatException($"'{choiceText}': {vectorSetNames[(int)set]} is an instruction set of {string.Join(" and ", family.Select(ArchitectureName))}, but the target architecture is {ArchitectureName(architecture)}");
				}
				if (type == VectorType.Vector64)
				{
					throw new FormatException($"'{choiceText}': {title} has no code for an instruction set yet and only takes software");
				}
				if (set == VectorSet.Rvv256 && type == VectorType.Vector128)
				{
					throw new FormatException($"'{choiceText}': {vectorSetNames[(int)set]} is wider than {title}, which takes software or rvv");
				}
				buildIndex = Math.Max(buildIndex, neon);
				continue;
			}

			int needed = LevelIndex(set);
			if (!x86.Contains(architecture))
			{
				throw new FormatException($"'{choiceText}': {vectorSetNames[(int)set]} is an instruction set of {string.Join(" and ", x86.Select(ArchitectureName))}, but the target architecture is {ArchitectureName(architecture)}");
			}

			// no code for it
			switch (type)
			{
				case VectorType.Vector64:
					throw new FormatException($"'{choiceText}': {title} has no code for an instruction set yet and only takes software");
				case VectorType.Vector128 when set > VectorSet.Sse42:
					throw new FormatException($"'{choiceText}': {vectorSetNames[(int)set]} is wider than {title}, which takes software, sse2 or sse4.2");
				case VectorType.Vector256 when set > VectorSet.Avx2:
					throw new FormatException($"'{choiceText}': {vectorSetNames[(int)set]} is wider than {title}, which takes software, sse2, sse4.2 or avx2");
				case VectorType.Vector when set > VectorSet.Avx2:
					throw new FormatException($"'{choiceText}': {title} has at most 256 bits and takes software, sse2, sse4.2 or avx2");
			}
			buildIndex = Math.Max(buildIndex, needed);
		}

		// The extensions, in the order of the table. Each needs its level in the build level.
		var givenExtensions = new SortedSet<int>();
		foreach (string extensionName in extensionNames)
		{
			int extension = Array.FindIndex(extensions, entry => entry.Name == extensionName && entry.Architectures.Contains(architecture));
			if (extension < 0)
			{
				var others = extensions.Where(entry => entry.Name == extensionName).SelectMany(entry => entry.Architectures).Distinct().Select(ArchitectureName).ToArray();
				throw new FormatException(others.Length == 0
					? $"Unknown SIMD extension '{extensionName}' (expected {ExtensionSyntax})"
					: $"'{extensionName}' is a SIMD extension of {string.Join(" and ", others)}, but the target architecture is {ArchitectureName(architecture)}");
			}
			if (!givenExtensions.Add(extension)) throw new FormatException($"The SIMD extension '{extensionName}' is named more than once");

			int needed = Array.FindIndex(levels, level => level.Name == extensions[extension].Level && level.Architectures.Contains(architecture));
			bool has = buildIndex >= needed && levels[buildIndex].Architectures == levels[needed].Architectures;
			if (!has)
			{
				string buildLevel = buildIndex < 0 ? "none" : levels[buildIndex].Name;
				throw new FormatException($"The SIMD extension '{extensionName}' needs the level {extensions[extension].Level}, and the build is for {buildLevel}: name the level with --simd-level");
			}
		}
		if (buildIndex < 0) return None;

		// 32 bit ARM: a vector type runs on NEON only in a build that names the extension
		bool neonNamed = givenExtensions.Any(extension => extensions[extension].Adds.Contains(InstructionSet.AdvSimd));
		if (architecture == TargetArchitecture.Arm && !neonNamed)
		{
			foreach (var choice in given)
			{
				if (choice.Value == VectorSet.Neon)
				{
					throw new FormatException($"'{ChoiceText(choice.Key, choice.Value)}' needs --simd-extension neon: NEON is an option of ARMv7-A and in no level of 32 bit ARM");
				}
			}
		}

		// RISC-V: a vector type runs on 256 bits only in a build that names the width of the registers
		bool wideNamed = givenExtensions.Any(extension => extensions[extension].Adds.Contains(InstructionSet.RiscVVector256));
		if (!wideNamed)
		{
			foreach (var choice in given)
			{
				if (choice.Value == VectorSet.Rvv256)
				{
					throw new FormatException($"'{ChoiceText(choice.Key, choice.Value)}' needs --simd-extension zvl256b: registers of 256 bits are an option of the vector extension");
				}
			}
		}

		var sets = new List<InstructionSet>();
		for (int i = 0; i <= buildIndex; ++i)
		{
			if (levels[i].Architectures == levels[buildIndex].Architectures) sets.AddRange(levels[i].Adds);
		}
		foreach (int extension in givenExtensions) sets.AddRange(extensions[extension].Adds);
		foreach (var form in widerForms)
		{
			if (sets.Contains(form.Of) && buildIndex >= Array.FindIndex(levels, level => level.Name == form.Level)) sets.Add(form.Set);
		}
		foreach (var form in sveForms)
		{
			if (sets.Contains(form.Of) && sets.Contains(InstructionSet.ArmSve)) sets.Add(form.Set);
		}

		// What the level asked for gives each type, narrowest first: a type without instructions of its own width
		// goes with the next narrower one, so a choice for that one reaches it too.
		var levelSets = new HashSet<InstructionSet>();
		for (int i = 0; i <= index; ++i)
		{
			if (levels[i].Architectures == levels[index].Architectures) levelSets.UnionWith(levels[i].Adds);
		}
		// the one extension that gives the vector types instructions (32 bit ARM)
		if (neonNamed) levelSets.Add(InstructionSet.AdvSimd);

		var choices = new VectorSet[5];
		VectorSet Choose(VectorType type, bool levelHasOwnWidth, VectorSet ownWidth, VectorType narrower)
		{
			if (given.TryGetValue(type, out var set)) return set;
			return levelHasOwnWidth ? ownWidth : choices[(int)narrower];
		}
		choices[(int)VectorType.Vector64] = given.GetValueOrDefault(VectorType.Vector64, VectorSet.Software);
		// The 128 bit instructions of x86 are the ones the build level has, which a set named for a wider type may
		// have raised above the level that was asked for: nothing is held back from Vector128 unless it is named.
		var widest128 = sets.Contains(InstructionSet.Sse42) ? VectorSet.Sse42 : VectorSet.Sse2;
		choices[(int)VectorType.Vector128] = given.GetValueOrDefault(VectorType.Vector128, levelSets.Contains(InstructionSet.Sse2) ? widest128 : levelSets.Contains(InstructionSet.AdvSimd) ? VectorSet.Neon
			: levelSets.Contains(InstructionSet.RiscVVector) ? VectorSet.Rvv : VectorSet.Software);
		// the 256 bit instructions of the build: AVX2 of the level, or those of RISC-V the extension zvl256b names
		var wide = wideNamed ? VectorSet.Rvv256 : VectorSet.Avx2;
		string wideTitle = wideNamed ? "the 256 bit form of the vector extension" : "AVX2";
		bool hasWide = wideNamed || levelSets.Contains(InstructionSet.Avx2);
		choices[(int)VectorType.Vector256] = Choose(VectorType.Vector256, hasWide, wide, VectorType.Vector128);
		choices[(int)VectorType.Vector512] = Choose(VectorType.Vector512, levelSets.Contains(InstructionSet.Avx512F), VectorSet.Avx512, VectorType.Vector256);
		choices[(int)VectorType.Vector] = Choose(VectorType.Vector, hasWide, wide, VectorType.Vector128);

		// A type below its own width runs on the next narrower type: it cannot be on anything but what that type
		// is on. A type nobody named follows by itself above, unless the level gives it its own width.
		void RunsOn(VectorType type, VectorSet ownWidth, VectorType narrower, string how)
		{
			var set = choices[(int)type];
			var needed = choices[(int)narrower];
			if (set == ownWidth || set == needed) return;
			throw new FormatException($"'{ChoiceText(type, set)}' needs '{ChoiceText(narrower, set)}': {vectorTypeTitles[(int)type]} {how} {vectorTypeTitles[(int)narrower]}, which is on {vectorSetNames[(int)needed]}");
		}
		RunsOn(VectorType.Vector256, wide, VectorType.Vector128, $"without {wideTitle} is two halves of");
		RunsOn(VectorType.Vector512, VectorSet.Avx512, VectorType.Vector256, "without AVX-512 is two halves of");

		// Vector<T> has no code of its own: with 256 bits it is Vector256 and has to find that on AVX2, with 128
		// bits it is Vector128.
		var vector = choices[(int)VectorType.Vector];
		if (vector == wide)
		{
			var vector256 = choices[(int)VectorType.Vector256];
			if (vector256 != wide)
			{
				// who has to give way is the one that was not named: Vector<T> when the level gave it 256 bits
				throw new FormatException(given.ContainsKey(VectorType.Vector)
					? $"'{ChoiceText(VectorType.Vector, vector)}' needs '{ChoiceText(VectorType.Vector256, wide)}': Vector<T> with 256 bits runs on Vector256, which is on {vectorSetNames[(int)vector256]}"
					: $"'{ChoiceText(VectorType.Vector256, vector256)}' needs '{ChoiceText(VectorType.Vector, choices[(int)VectorType.Vector128])}': Vector<T> has 256 bits in this build and runs on Vector256, which would not be on {wideTitle}");
			}
		}
		else
		{
			var vector128 = choices[(int)VectorType.Vector128];
			if (vector != vector128)
			{
				throw new FormatException($"'{ChoiceText(VectorType.Vector, vector)}' needs '{ChoiceText(VectorType.Vector128, vector)}': Vector<T> with 128 bits runs on Vector128, which is on {vectorSetNames[(int)vector128]}");
			}
		}

		string givenText = string.Join(",", given.Select(choice => ChoiceText(choice.Key, choice.Value)));
		string extensionText = string.Join("+", givenExtensions.Select(extension => extensions[extension].Name));
		return new SimdDescription(name, givenText, extensionText, levels[buildIndex].Name, architecture, sets, choices);
	}

	private static string ArchitectureName(TargetArchitecture architecture) => architecture.ToString().ToLowerInvariant();

	public override string ToString() => Name;
}
