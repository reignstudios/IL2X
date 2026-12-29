using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// What a SIMD level (--simd-level, --simd-vector) means to the LLVM target: the options Clang compiles the C files
/// with, the features every function of IR names, and the vector type of C a vector struct is passed to an
/// intrinsic as.
///
/// The two have to agree. Clang only compiles an intrinsic when its instruction set is switched on, and
/// LLVM only makes a function part of another one (the bridge function of an intrinsic part of the method
/// that calls it) when the caller has every feature the callee has. So the IR names exactly the features
/// Clang gives the functions of the C files for the options of the level, the ones each instruction set
/// brings with it included; <see cref="LayoutChecks"/> holds the C files to the same level.
/// </summary>
internal static class LlvmSimd
{
	/// <summary>The features of a function Clang compiles for x64 without an option.</summary>
	private static readonly string[] baseFeatures = ["cmov", "cx8", "fxsr", "mmx", "sse", "sse2", "x87"];

	/// <summary>
	/// The instruction sets of the x86 levels: the options of Clang that switch one on (those the C target gives
	/// Clang), the features Clang then gives a function (what the set brings with it of its own accord: CRC32
	/// with SSE4.2, XSAVE with AVX, F16C with AVX-512), and the macros Clang defines for it.
	/// </summary>
	private static readonly (InstructionSet Set, string Options, string[] Features, string[] Macros)[] sets =
	[
		(InstructionSet.Sse, "-msse", ["sse"], ["__SSE__"]),
		(InstructionSet.Sse2, "-msse2", ["sse2"], ["__SSE2__"]),
		(InstructionSet.Sse3, "-msse3", ["sse3"], ["__SSE3__"]),
		(InstructionSet.Ssse3, "-mssse3", ["ssse3"], ["__SSSE3__"]),
		(InstructionSet.Sse41, "-msse4.1", ["sse4.1"], ["__SSE4_1__"]),
		(InstructionSet.Sse42, "-msse4.2", ["sse4.2", "crc32"], ["__SSE4_2__"]),
		(InstructionSet.Popcnt, "-mpopcnt", ["popcnt"], ["__POPCNT__"]),
		(InstructionSet.Avx, "-mavx", ["avx", "xsave"], ["__AVX__"]),
		(InstructionSet.Avx2, "-mavx2", ["avx2"], ["__AVX2__"]),
		(InstructionSet.Fma, "-mfma", ["fma"], ["__FMA__"]),
		(InstructionSet.Bmi1, "-mbmi", ["bmi"], ["__BMI__"]),
		(InstructionSet.Bmi2, "-mbmi2", ["bmi2"], ["__BMI2__"]),
		(InstructionSet.Lzcnt, "-mlzcnt", ["lzcnt"], ["__LZCNT__"]),

		// AVX-512 is one unit in IL2X (see InstructionSet.Avx512F), which includes VL
		(InstructionSet.Avx512F, "-mavx512f -mavx512vl", ["avx512f", "avx512vl", "f16c"], ["__AVX512F__", "__AVX512VL__"]),
		(InstructionSet.Avx512BW, "-mavx512bw", ["avx512bw"], ["__AVX512BW__"]),
		(InstructionSet.Avx512CD, "-mavx512cd", ["avx512cd"], ["__AVX512CD__"]),
		(InstructionSet.Avx512DQ, "-mavx512dq", ["avx512dq"], ["__AVX512DQ__"]),

		// the extensions (--simd-extension)
		(InstructionSet.Avx512Vbmi, "-mavx512vbmi", ["avx512vbmi"], ["__AVX512VBMI__"]),
		(InstructionSet.X86Aes, "-maes", ["aes"], ["__AES__"]),
		(InstructionSet.Pclmulqdq, "-mpclmul", ["pclmul"], ["__PCLMUL__"]),
		(InstructionSet.AvxVnni, "-mavxvnni", ["avxvnni"], ["__AVXVNNI__"]),
		(InstructionSet.Avx512Vbmi2, "-mavx512vbmi2", ["avx512vbmi2"], ["__AVX512VBMI2__"]),
		(InstructionSet.Avx512Vnni, "-mavx512vnni", ["avx512vnni"], ["__AVX512VNNI__"]),
		// LLVM knows the first from 16 on and the second from 17 on (LlvmVersion.FirstWith)
		(InstructionSet.AvxVnniInt8, "-mavxvnniint8", ["avxvnniint8"], ["__AVXVNNIINT8__"]),
		(InstructionSet.AvxVnniInt16, "-mavxvnniint16", ["avxvnniint16"], ["__AVXVNNIINT16__"]),
		(InstructionSet.X86Serialize, "-mserialize", ["serialize"], ["__SERIALIZE__"]),

		// the sets of System.Runtime.Intrinsics.Extensions.X86 (LLVM knows the last five from 16 or 17 on: LlvmVersion.FirstWith)
		(InstructionSet.F16c, "-mf16c", ["f16c"], ["__F16C__"]),
		(InstructionSet.X86Sha, "-msha", ["sha"], ["__SHA__"]),
		(InstructionSet.Vaes, "-mvaes", ["vaes"], ["__VAES__"]),
		(InstructionSet.Avx512Ifma, "-mavx512ifma", ["avx512ifma"], ["__AVX512IFMA__"]),
		(InstructionSet.Avx512Bitalg, "-mavx512bitalg", ["avx512bitalg"], ["__AVX512BITALG__"]),
		(InstructionSet.Avx512Vpopcntdq, "-mavx512vpopcntdq", ["avx512vpopcntdq"], ["__AVX512VPOPCNTDQ__"]),
		(InstructionSet.Avx512Vp2intersect, "-mavx512vp2intersect", ["avx512vp2intersect"], ["__AVX512VP2INTERSECT__"]),
		(InstructionSet.Avx512Bf16, "-mavx512bf16", ["avx512bf16"], ["__AVX512BF16__"]),
		(InstructionSet.AvxIfma, "-mavxifma", ["avxifma"], ["__AVXIFMA__"]),
		(InstructionSet.AvxNeConvert, "-mavxneconvert", ["avxneconvert"], ["__AVXNECONVERT__"]),
		(InstructionSet.X86Sha512, "-msha512", ["sha512"], ["__SHA512__"]),
		(InstructionSet.X86Sm3, "-msm3", ["sm3"], ["__SM3__"]),
		(InstructionSet.X86Sm4, "-msm4", ["sm4"], ["__SM4__"]),

		// One option for every width: the wider forms (GfniV256, PclmulqdqV512, ...) are the same feature with
		// the registers of the level. -mvpclmulqdq brings pclmul with it, as the extension brings Pclmulqdq.
		(InstructionSet.Gfni, "-mgfni", ["gfni"], ["__GFNI__"]),
		(InstructionSet.PclmulqdqV256, "-mvpclmulqdq", ["vpclmulqdq"], ["__VPCLMULQDQ__"])
	];

	/// <summary>What Clang 22 writes on a function of C for -march=armv8.3-a, on top of NEON. (Declared before the table that uses it.)</summary>
	private static readonly string[] armV83 = ["ccidx", "complxnum", "crc", "jsconv", "lse", "pauth", "ras", "rcpc", "rdm", "v8.1a", "v8.2a", "v8.3a"];

	/// <summary>The same for -march=armv8.5-a.</summary>
	private static readonly string[] armV85 = [.. armV83, "bti", "dit", "dotprod", "flagm", "predres", "sb", "ssbs", "v8.4a", "v8.5a"];

	/// <summary>
	/// The extensions of ARM64 (--simd-extension): the part of -march that switches one on in Clang, the feature
	/// Clang then gives a function, and the macro it defines. Clang 15 and Clang 22 have the same names for
	/// all of them. SHA-1 and SHA-256 are one extension and one feature. SVE has one thing more: the width of
	/// its registers, which the C files are told (<see cref="SveWidthOption"/>) and the functions of the IR
	/// too (<see cref="SveWidthAttribute"/>).
	///
	/// The rounding doubling multiply accumulate instructions have no part of -march that is enough: Clang has
	/// their intrinsics only when it compiles for ARMv8.1 (<see cref="ArmArchitecture"/>), and it then gives a
	/// function the features of that architecture: the CRC32 instructions and the atomic instructions besides
	/// (Clang 22 writes each, Clang 15 writes 'v8.1a' alone, which is the same to LLVM). SHA-3 brings 'sha2'
	/// with it in Clang.
	///
	/// SVE2 is in a build together with SVE (SimdDescription), so its row names only its own feature, and the
	/// two options of SVE2 likewise. Clang 22 writes more for those two than Clang 15 ('sve-sha3', 'sha3' and
	/// 'sha2' for '+sve2-sha3', 'sve-sm4' and 'sm4' for '+sve2-sm4'), all of which LLVM takes as part of the
	/// one feature named here, in both versions.
	///
	/// The extensions .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm): 'i8mm' and 'bf16' are parts of -march and
	/// features of their own. The complex number instructions and the conversion of JavaScript have no part
	/// of -march: Clang has their intrinsics when it compiles for ARMv8.3, and the rounding to a whole number
	/// of 32 or 64 bits when it compiles for ARMv8.5 (<see cref="ArmArchitecture"/>); the features are the
	/// ones Clang 22 writes for that architecture, where Clang 15 writes 'v8.3a' or 'v8.5a' alone. 'lut' and
	/// 'faminmax' are known to Clang from version 20 on, which defines no macro for them.
	///
	/// The options of SVE2 only IL2X has classes for: '+sve2-aes' is the AES instructions on SVE registers and
	/// the product of polynomials of 64 bits together (SvePmull128 has no row of its own), and Clang 22
	/// writes more for it and for '+sve2-bitperm' than Clang 15 ('aes' and 'sve-aes', 'sve-bitperm'), which
	/// LLVM takes as part of the one feature named here. The forms of 'i8mm' and 'bf16' on SVE registers
	/// have no option and no feature of their own: Clang has them with '+sve' and the option of the
	/// extension, and their rows are only the macros that hold the C files to it.
	/// </summary>
	private static readonly (InstructionSet Set, string Option, string[] Features, string Macro)[] armExtensions =
	[
		(InstructionSet.ArmAes, "+aes", ["aes"], "__ARM_FEATURE_AES"),
		(InstructionSet.ArmCrc32, "+crc", ["crc"], "__ARM_FEATURE_CRC32"),
		(InstructionSet.ArmDp, "+dotprod", ["dotprod"], "__ARM_FEATURE_DOTPROD"),
		(InstructionSet.ArmSha1, "+sha2", ["sha2"], "__ARM_FEATURE_SHA2"),
		(InstructionSet.ArmSve, "+sve", ["sve"], "__ARM_FEATURE_SVE"),
		(InstructionSet.ArmRdm, "", ["crc", "lse", "rdm", "v8.1a"], "__ARM_FEATURE_QRDMX"),
		(InstructionSet.ArmSha3, "+sha3", ["sha2", "sha3"], "__ARM_FEATURE_SHA3"),
		(InstructionSet.ArmSm4, "+sm4", ["sm4"], "__ARM_FEATURE_SM4"),
		(InstructionSet.ArmSve2, "+sve2", ["sve2"], "__ARM_FEATURE_SVE2"),
		(InstructionSet.ArmSveSha3, "+sve2-sha3", ["sve2-sha3"], "__ARM_FEATURE_SVE2_SHA3"),
		(InstructionSet.ArmSveSm4, "+sve2-sm4", ["sve2-sm4"], "__ARM_FEATURE_SVE2_SM4"),
		(InstructionSet.ArmI8mm, "+i8mm", ["i8mm"], "__ARM_FEATURE_MATMUL_INT8"),
		(InstructionSet.ArmBf16, "+bf16", ["bf16"], "__ARM_FEATURE_BF16_VECTOR_ARITHMETIC"),
		(InstructionSet.ArmFcma, "", armV83, "__ARM_FEATURE_COMPLEX"),
		(InstructionSet.ArmJscvt, "", armV83, "__ARM_FEATURE_JCVT"),
		(InstructionSet.ArmFrintts, "", armV85, "__ARM_FEATURE_FRINT"),
		(InstructionSet.ArmLut, "+lut", ["lut"], ""),
		(InstructionSet.ArmFaminmax, "+faminmax", ["faminmax"], ""),
		(InstructionSet.ArmSveAes, "+sve2-aes", ["sve2-aes"], "__ARM_FEATURE_SVE2_AES"),
		(InstructionSet.ArmSveBitperm, "+sve2-bitperm", ["sve2-bitperm"], "__ARM_FEATURE_SVE2_BITPERM"),
		(InstructionSet.ArmSveI8mm, "", [], "__ARM_FEATURE_SVE_MATMUL_INT8"),
		(InstructionSet.ArmSveBf16, "", [], "__ARM_FEATURE_SVE_BF16"),
		// what Clang 22 writes for '+sme2' on top of ARMv8.0, and for '+sme-f64f64' on top of that; it defines
		// no macro for the second
		(InstructionSet.ArmSme2, "+sme2", ["bf16", "fullfp16", "sme", "sme2"], "__ARM_FEATURE_SME2"),
		(InstructionSet.ArmSmeF64f64, "+sme-f64f64", ["sme-f64f64"], ""),
		// Half precision arithmetic and the widening products (Clang 15 and 22 write the same). No macro: the
		// compilers have half precision arithmetic in a build for ARMv9 or with SVE or SME too, where no class
		// reports it. Not after the first CPU of Apple, which has both.
		(InstructionSet.ArmFp16, "+fp16", ["fullfp16"], ""),
		(InstructionSet.ArmFp16Fml, "+fp16fml", ["fp16fml", "fullfp16"], "")
	];

	/// <summary>
	/// The extensions that came after the first CPU of Apple, which is the one Clang compiles for on macOS:
	/// there they are added to that CPU by name (-mcpu=apple-m1+i8mm), where every other extension is part of
	/// it and needs no option.
	/// </summary>
	private static readonly InstructionSet[] afterFirstOfApple = [InstructionSet.ArmI8mm, InstructionSet.ArmBf16, InstructionSet.ArmLut, InstructionSet.ArmFaminmax, InstructionSet.ArmSme2, InstructionSet.ArmSmeF64f64];

	/// <summary>
	/// The architecture Clang is told for a build with extensions: the one the newest of them is a part of
	/// (ARMv8.5 for 'frintts', ARMv8.3 for 'fcma' and 'jscvt', ARMv8.1 for 'rdm'), ARMv8.0 otherwise.
	/// </summary>
	private static string ArmArchitecture(SimdDescription simd) => simd.IsSupported(InstructionSet.ArmFrintts) ? "armv8.5-a"
		: simd.IsSupported(InstructionSet.ArmFcma) || simd.IsSupported(InstructionSet.ArmJscvt) ? "armv8.3-a"
		: simd.IsSupported(InstructionSet.ArmRdm) ? "armv8.1-a" : "armv8-a";

	/// <summary>
	/// A build with SVE is one for registers of 128 bits: only with a width the compiler knows does Clang
	/// take a vector of NEON for one of SVE without going through memory (il2x_simd.h).
	/// </summary>
	private const string SveWidthOption = " -msve-vector-bits=128";

	/// <summary>What Clang writes on a function of C for <see cref="SveWidthOption"/>: a register of SVE is one block of 128 bits.</summary>
	private const string SveWidthAttribute = "vscale_range(1,1) ";

	/// <summary>
	/// The options Clang compiles the C files of a program of the level with, each with a space before it.
	/// On ARM64 the extensions are parts of -march, on top of the ARMv8-A Clang compiles for anyway. On macOS
	/// nothing is named for what the CPU Clang compiles for there has, the first of Apple; what came after it
	/// is added to that CPU by name.
	/// </summary>
	public static string ClangOptions(SimdDescription simd, bool mac)
	{
		if (simd.Architecture == TargetArchitecture.Arm64)
		{
			if (simd.IsArmV9)
			{
				// ARMv9.0-A on every system, with every extension by its name and, behind them, the options of
				// the architecture Clang switches on with its name taken away (GnuToolchain.ArmExtensionOptions)
				bool sve = simd.IsSupported(InstructionSet.ArmSve);
				string off = !sve ? "+nosve" : simd.IsSupported(InstructionSet.ArmSve2) ? "" : "+nosve2";
				return " -march=armv9-a" + string.Concat(armExtensions.Where(entry => simd.IsSupported(entry.Set)).Select(entry => entry.Option).Distinct()) + off + (sve ? SveWidthOption : "");
			}
			if (mac)
			{
				var later = armExtensions.Where(entry => simd.IsSupported(entry.Set) && afterFirstOfApple.Contains(entry.Set)).Select(entry => entry.Option).ToArray();
				return later.Length == 0 ? "" : " -mcpu=apple-m1" + string.Concat(later);
			}
			var parts = armExtensions.Where(entry => simd.IsSupported(entry.Set)).Select(entry => entry.Option).ToArray();
			// Clang switches the widening products of half precision numbers on with '+fp16' from ARMv8.4 on
			// (Clang 15 and 22: -march=armv8.5-a+fp16 has 'fp16fml'), and a function of the IR has them only
			// with their own extension, so they are taken away again, behind everything that is added
			string noWidening = ArmArchitecture(simd) == "armv8.5-a" && simd.IsSupported(InstructionSet.ArmFp16) && !simd.IsSupported(InstructionSet.ArmFp16Fml) ? "+nofp16fml" : "";
			return parts.Length == 0 ? "" : " -march=" + ArmArchitecture(simd) + string.Concat(parts) + noWidening + (simd.IsSupported(InstructionSet.ArmSve) ? SveWidthOption : "");
		}
		if (simd.IsSupported(InstructionSet.RiscVVector)) return RiscVectorOption + string.Concat(riscExtensions.Where(entry => simd.IsSupported(entry.Set)).Select(entry => entry.Option));
		return string.Concat(sets.Where(entry => simd.IsSupported(entry.Set)).Select(entry => " " + entry.Options));
	}

	/// <summary>
	/// The features of RV64GC: the positive ones of the list Clang 23 writes for a C file of
	/// riscv64-linux-gnu. The list of Clang also switches off every extension it knows and the program does
	/// not use, which changes nothing.
	/// </summary>
	private const string RiscFeatures = "+64bit,+a,+c,+d,+f,+i,+m,+relax,+zaamo,+zalrsc,+zca,+zcd,+zicsr,+zmmul";

	/// <summary>
	/// One feature the functions of the IR have on RISC-V and the functions of C do not: a number of 16, 32 or
	/// 64 bits is read and written with one instruction at any address. The emitter says of an address the
	/// program computed that it is a multiple of nothing ('align 1': a 'ref', a span, a field of a struct
	/// behind an address), and without the feature LLVM reads such a number byte by byte (four 'lbu' and three
	/// shifts for an 'int' of a span), where Clang reads a number of C through a pointer with one instruction.
	/// Linux runs such an instruction at an odd address too (the processor does, or the kernel in its place).
	/// It says nothing about vectors: one that LLVM makes of such reads is read as bytes, which a processor
	/// that refuses wider elements at an odd address (SpacemiT X60) takes. A function with the feature still
	/// takes copies of the functions of C, which have fewer features, not more.
	/// </summary>
	private const string RiscUnalignedReads = ",+unaligned-scalar-mem";

	/// <summary>
	/// The option Clang compiles the C files of a program for rv64gcv with, and the features it then gives a
	/// function (Clang 23, the positive ones again): RV64GC with the vector extension, which brings its parts
	/// with it (the 'zve' and 'zvl' names). Naming the architecture also brings 'zifencei', which Clang leaves
	/// out when it is told nothing.
	/// </summary>
	private const string RiscVectorOption = " -march=rv64gcv";
	private const string RiscVectorFeatures = "+64bit,+a,+c,+d,+f,+i,+m,+relax,+v,+zaamo,+zalrsc,+zca,+zcd,+zicsr,+zifencei,+zmmul,+zve32f,+zve32x,+zve64d,+zve64f,+zve64x,+zvl128b,+zvl32b,+zvl64b";

	/// <summary>
	/// The extensions of RISC-V (--simd-extension): the part of -march Clang takes for each, behind the
	/// architecture and with '_' in front of it, the features Clang 23 then gives a function of C, and the
	/// macro both compilers define for it. Zbc brings 'zbkc' with it, the two products of it that the
	/// cryptography extensions have too. And Clang names one feature more, 'b', for a function that has Zba,
	/// Zbb and Zbs together (<see cref="RiscFeaturesOf"/>). Zvl256b is the width of the vector registers, which
	/// the compilers take as the length of a vector that fits one register.
	/// </summary>
	private static readonly (InstructionSet Set, string Option, string Features, string Macro)[] riscExtensions =
	[
		(InstructionSet.RiscVZba, "_zba", ",+zba", "__riscv_zba"),
		(InstructionSet.RiscVZbb, "_zbb", ",+zbb", "__riscv_zbb"),
		(InstructionSet.RiscVZbc, "_zbc", ",+zbc,+zbkc", "__riscv_zbc"),
		(InstructionSet.RiscVZbs, "_zbs", ",+zbs", "__riscv_zbs"),
		(InstructionSet.RiscVVector256, "_zvl256b", ",+zvl256b", "__riscv_zvl256b")
	];

	/// <summary>The features of a function of a build for RISC-V, as Clang writes them for the options of <see cref="ClangOptions"/>.</summary>
	private static string RiscFeaturesOf(SimdDescription simd)
	{
		if (!simd.IsSupported(InstructionSet.RiscVVector)) return RiscFeatures;
		string extensions = string.Concat(riscExtensions.Where(entry => simd.IsSupported(entry.Set)).Select(entry => entry.Features));
		bool all = simd.IsSupported(InstructionSet.RiscVZba) && simd.IsSupported(InstructionSet.RiscVZbb) && simd.IsSupported(InstructionSet.RiscVZbs);
		return RiscVectorFeatures + extensions + (all ? ",+b" : "");
	}

	/// <summary>
	/// What a module says about the whole of itself, as the last lines of its file; empty for most. RISC-V:
	/// the calling rules its code is generated for ('lp64d': floating point values travel in the floating
	/// point registers). The code generator reads them from the module when the program is linked as IR, and
	/// would take the rules without those registers for a module that says nothing. The number of the node
	/// is far from the ones of <see cref="LlvmAlias"/>.
	/// </summary>
	public static string ModuleFlags(TargetArchitecture architecture)
	{
		return architecture == TargetArchitecture.RiscV64 ? "\n!llvm.module.flags = !{!900}\n!900 = !{i32 1, !\"target-abi\", !\"lp64d\"}\n" : "";
	}

	/// <summary>
	/// The processor every function of a program names: the attributes "target-cpu", "target-features" and
	/// "tune-cpu" as Clang writes them for the C files of the program.
	///
	/// ARM64 (Linux): Clang compiles for 'generic' with NEON, and for atomic operations that are functions of
	/// the C library where the processor of the run has better ones ('outline-atomics'). Clang 22 names two
	/// more features, '+fp-armv8', which NEON brings with it, and '-fmv', which switches off what is off;
	/// Clang 15 does not know the second. The three here are what every LLVM from 15 on reads, and they are
	/// the same set of features to LLVM as what either Clang writes, which is what counts when LLVM makes a
	/// function part of another one. The SIMD levels add nothing there: armv8-a is NEON.
	/// </summary>
	/// <param name="ofClang">
	/// The processor and the features the Clang of the run gives a function of C (<see cref="OfClang"/>), for
	/// the one platform whose list is not written here; null where it was not asked.
	/// </param>
	public static string Processor(SimdDescription simd, TargetArchitecture architecture, bool mac, bool windows, string? ofClang = null)
	{
		// macOS: every Mac with an ARM64 processor has at least the one Clang compiles C for there. The Clang
		// of Xcode gives a function of C that processor and, by name, a list of features that is longer than
		// what the processor brings to LLVM (bti, v8.5a and others), and LLVM makes a function part of
		// another one only when the caller has every feature of the callee: a function that names the
		// processor alone gets no function of the runtime and no intrinsic copied into it (VectorBench on
		// the M6: 931 ps for each float of a sum, 144 with the C target). The names of the features are
		// those of the LLVM of an Xcode, so the list is not written here: the Clang of the run is asked for
		// it. Code that is only written (--output-type exe-source, library-source) names the processor alone.
		// Its unwind tables are for calls only and it keeps the frame pointer, both as Clang writes it for C
		// there. The compact unwind tables of macOS describe an ARM64 function only when it has a frame
		// pointer and nothing is said about the instructions that end it; LLVM writes the DWARF form for any
		// other, the linker of Xcode loses that form for some functions (LlvmToolchain.MacUnwindTables), and
		// an exception thrown in a filter then ends the program. LlvmModule takes the table attribute from
		// here.
		if (architecture == TargetArchitecture.Arm64 && mac) return "uwtable(sync) \"frame-pointer\"=\"non-leaf\" " + (ofClang ?? "\"target-cpu\"=\"apple-m1\"");

		// RISC-V: RV64GC, the processor Linux distributions are built for, as Clang 23 names its features
		if (architecture == TargetArchitecture.RiscV64) return "\"target-cpu\"=\"generic-rv64\" \"target-features\"=\"" + RiscFeaturesOf(simd) + RiscUnalignedReads + "\"";
		// Windows: the same processor without the atomic operations of the C library, which Clang does not ask for there
		// The extensions (--simd-extension) are features of their own, which Clang writes for the parts of
		// -march of ClangOptions.
		if (architecture == TargetArchitecture.Arm64)
		{
			var features = new SortedSet<string>(windows ? ["neon", "v8a"] : ["neon", "outline-atomics", "v8a"], StringComparer.Ordinal);
			features.UnionWith(armExtensions.Where(entry => simd.IsSupported(entry.Set)).SelectMany(entry => entry.Features));
			// From ARMv8.4 on Clang takes a CPU with half precision numbers, which SVE brings, to have their
			// widening products too, and writes that feature on a function of C. Without it here LLVM copied no
			// function of C into the functions of a program with 'frintts' and SVE: every intrinsic, and every
			// function of the runtime, stayed a call (Tests/IntrinsicsExtensions on the Cortex-A720: 129 calls of
			// bridge functions, none with either extension alone).
			bool sve = simd.IsSupported(InstructionSet.ArmSve), v9 = simd.IsArmV9;
			if (sve && !v9 && features.Contains("v8.4a")) features.Add("fp16fml");
			// ARMv9.0-A: ARMv8.5-A under its own name. Clang takes the options of the architecture away by
			// name behind it (ClangOptions), and the functions of the IR have to say the same: to LLVM 15
			// 'v9a' is a CPU with SVE2, and without the names it would make SVE code of the loops of a program.
			string off = "";
			if (v9)
			{
				features.UnionWith(armV85);
				features.Add("v9a");
				features.Add("fullfp16");
				off = !sve ? ",-sve,-sve2" : simd.IsSupported(InstructionSet.ArmSve2) ? "" : ",-sve2";
			}
			return (sve ? SveWidthAttribute : "") + "\"target-cpu\"=\"generic\" \"target-features\"=\"" + string.Join(",", features.Select(feature => "+" + feature)) + off + "\"";
		}
		return "\"target-cpu\"=\"x86-64\" \"target-features\"=\"" + Features(simd) + "\" \"tune-cpu\"=\"generic\"";
	}

	/// <summary>
	/// The processor and the features a Clang gives a function of C, as the two attributes it writes
	/// ("target-cpu"="..." "target-features"="..."), asked once for each Clang and set of options: the Clang
	/// compiles one function to IR, and its attributes are read. Null when the Clang does not say; the
	/// functions of the program then name what is written here, and LLVM may make no function of C part of
	/// them.
	/// </summary>
	/// <param name="clang">The Clang of the run.</param>
	/// <param name="options">The options that choose the processor of the C files, with a space before them.</param>
	public static string? OfClang(string clang, string options) => ofClang.GetOrAdd((clang, options), static key =>
	{
		string source = Path.Combine(Path.GetTempPath(), "il2x-features-" + Guid.NewGuid().ToString("N") + ".c");
		try
		{
			File.WriteAllText(source, "int il2x_features(int value) { return value; }\n");
			var (exitCode, output) = IL2X.Core.Toolchains.ToolRunner.Run(key.Clang, "-S -emit-llvm -o -" + key.Options + " \"" + source + "\"", Path.GetTempPath(), LlvmTargetDescription.ToolEnvironment);
			return exitCode == 0 ? ReadAttributes(output) : null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return null;
		}
		finally
		{
			try { File.Delete(source); } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
		}
	});

	private static readonly System.Collections.Concurrent.ConcurrentDictionary<(string Clang, string Options), string?> ofClang = new();

	/// <summary>
	/// Reads the processor and the features out of the IR of a function, as Clang prints it:
	/// attributes #0 = { ... "target-cpu"="apple-m1" "target-features"="+aes,..." }. Null when one is missing.
	/// </summary>
	internal static string? ReadAttributes(string text)
	{
		string? Of(string name)
		{
			string key = "\"" + name + "\"=\"";
			int start = text.IndexOf(key, StringComparison.Ordinal);
			if (start < 0) return null;
			int end = text.IndexOf('"', start + key.Length);
			if (end < 0) return null;
			string value = text[(start + key.Length)..end];
			// what is taken over is written into every module: nothing but the characters such a list has
			return value.Length != 0 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '+' or '-' or ',' or '.' or '_') ? value : null;
		}

		return Of("target-cpu") is string processor && Of("target-features") is string features
			? "\"target-cpu\"=\"" + processor + "\" \"target-features\"=\"" + features + "\""
			: null;
	}

	/// <summary>The value of "target-features" of every function of a program of the level, as Clang writes it for <see cref="ClangOptions"/>.</summary>
	private static string Features(SimdDescription simd)
	{
		var features = new SortedSet<string>(baseFeatures, StringComparer.Ordinal);
		foreach (var entry in sets)
		{
			if (simd.IsSupported(entry.Set)) features.UnionWith(entry.Features);
		}
		return string.Join(",", features.Select(feature => "+" + feature));
	}

	/// <summary>
	/// What the layout check of a program says about the level, as conditions of the preprocessor: the C files
	/// are compiled with every instruction set of the level and with no other one of the table. A C file that
	/// is compiled for less does not have the intrinsics; one that is compiled for more has functions LLVM does
	/// not make part of the functions of the IR.
	/// </summary>
	public static IEnumerable<(string Condition, string Message)> LayoutChecks(SimdDescription simd)
	{
		foreach (var entry in sets)
		{
			bool supported = simd.IsSupported(entry.Set);

			// every x64 CPU has SSE and SSE2, and Clang uses them at every level
			if (!supported && entry.Set is InstructionSet.Sse or InstructionSet.Sse2) continue;
			foreach (string macro in entry.Macros)
			{
				yield return supported
					? ("!defined(" + macro + ")", "the IR of the program was generated for the SIMD level " + simd.BuildLevel + ", which has " + entry.Set + ", but this file is compiled without it")
					: ("defined(" + macro + ")", "the IR of the program was generated for the SIMD level " + simd.BuildLevel + ", which does not have " + entry.Set + ", but this file is compiled with it");
			}
		}

		// The extensions of ARM64 are checked when the program has them, and not the other way round: on
		// macOS the C files have all of them at every level, as the functions of the IR do there.
		foreach (var entry in armExtensions)
		{
			if (simd.IsSupported(entry.Set) && entry.Macro.Length != 0) yield return ("!defined(" + entry.Macro + ")", "the IR of the program was generated with the SIMD extension of " + entry.Set + ", but this file is compiled without it");
		}

		if (simd.IsSupported(InstructionSet.ArmSve))
		{
			yield return ("!defined(__ARM_FEATURE_SVE_BITS) || __ARM_FEATURE_SVE_BITS != 128", "the IR of the program was generated for SVE registers of 128 bits, but this file is compiled for another width or for any");
		}

		// RISC-V: checked when the program has the vector extension, so that the code of every other program stays what it is
		if (simd.IsSupported(InstructionSet.RiscVVector))
		{
			yield return ("!defined(__riscv_vector)", "the IR of the program was generated for the SIMD level " + simd.BuildLevel + ", which has the vector extension of RISC-V, but this file is compiled without it");
			foreach (var entry in riscExtensions)
			{
				string name = entry.Option.Substring(1);
				yield return simd.IsSupported(entry.Set)
					? ("!defined(" + entry.Macro + ")", "the IR of the program was generated with the SIMD extension " + name + ", but this file is compiled without it")
					: ("defined(" + entry.Macro + ")", "this file is compiled with the extension " + name + " of RISC-V, but the IR of the program was generated without it");
			}
		}
	}

	/// <summary>
	/// The vector type of the C compiler a vector struct is passed to an intrinsic as, as the
	/// IL2X_SIMD_VECTOR_* macros of il2x_simd.h name it; null when the level has no such type. The same types
	/// the C emitter converts to (CEmitState.NativeVectorKind).
	/// </summary>
	public static string? NativeVectorKind(ResolvedType type, SimdDescription simd)
	{
		if (!type.IsNativeVector || type.GenericArguments.Count != 1) return null;
		// ARM and RISC-V have one vector type for each element type, under the same names
		if (simd.IsArm || simd.IsRiscV)
		{
			if (!simd.IsSupported(simd.IsArm ? InstructionSet.AdvSimd : InstructionSet.RiscVVector)) return null;

			// NEON has a type of half the width for each element type, which is Vector64<T>
			if (type.VectorBits == 64 && simd.IsArm)
			{
				return type.GenericArguments[0].Kind switch
				{
					ResolvedTypeKind.SByte => "S8X8",
					ResolvedTypeKind.Byte => "U8X8",
					ResolvedTypeKind.Int16 => "S16X4",
					ResolvedTypeKind.UInt16 => "U16X4",
					ResolvedTypeKind.Int32 => "S32X2",
					ResolvedTypeKind.UInt32 => "U32X2",
					ResolvedTypeKind.Int64 => "S64X1",
					ResolvedTypeKind.UInt64 => "U64X1",
					ResolvedTypeKind.Single => "F32X2",
					ResolvedTypeKind.Double => simd.Is64Bit ? "F64X1" : null,
					_ => null
				};
			}
			// RISC-V with registers of 256 bits has a type of twice the width for each element type
			if (type.VectorBits == 256 && simd.IsRiscV && simd.IsSupported(InstructionSet.RiscVVector256))
			{
				return type.GenericArguments[0].Kind switch
				{
					ResolvedTypeKind.SByte => "S8X32",
					ResolvedTypeKind.Byte => "U8X32",
					ResolvedTypeKind.Int16 => "S16X16",
					ResolvedTypeKind.UInt16 => "U16X16",
					ResolvedTypeKind.Int32 => "S32X8",
					ResolvedTypeKind.UInt32 => "U32X8",
					ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr => "S64X4",
					ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr => "U64X4",
					ResolvedTypeKind.Single => "F32X8",
					ResolvedTypeKind.Double => "F64X4",
					_ => null
				};
			}
			if (type.VectorBits != 128) return null;
			return type.GenericArguments[0].Kind switch
			{
				ResolvedTypeKind.SByte => "S8X16",
				ResolvedTypeKind.Byte => "U8X16",
				ResolvedTypeKind.Int16 => "S16X8",
				ResolvedTypeKind.UInt16 => "U16X8",
				ResolvedTypeKind.Int32 => "S32X4",
				ResolvedTypeKind.UInt32 => "U32X4",
				ResolvedTypeKind.Int64 => "S64X2",
				ResolvedTypeKind.UInt64 => "U64X2",
				ResolvedTypeKind.IntPtr => simd.Is64Bit ? "S64X2" : "S32X4",
				ResolvedTypeKind.UIntPtr => simd.Is64Bit ? "U64X2" : "U32X4",
				ResolvedTypeKind.Single => "F32X4",
				ResolvedTypeKind.Double => simd.Is64Bit ? "F64X2" : null,
				_ => null
			};
		}
		if (!simd.IsX86) return null;

		string suffix = type.GenericArguments[0].Kind switch
		{
			ResolvedTypeKind.Single => "",
			ResolvedTypeKind.Double => "D",
			_ => "I"
		};
		return type.VectorBits switch
		{
			128 when simd.IsSupported(InstructionSet.Sse2) || (suffix.Length == 0 && simd.IsSupported(InstructionSet.Sse)) => "M128" + suffix,
			256 when simd.IsSupported(InstructionSet.Avx) => "M256" + suffix,
			512 when simd.IsSupported(InstructionSet.Avx512F) => "M512" + suffix,
			_ => null
		};
	}
}
