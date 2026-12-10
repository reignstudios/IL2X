namespace IL2X.Core.Emitters.C;

/// <summary>C compilers the generated code can be built with. Add an entry and a toolchain to support another one.</summary>
public enum CCompiler
{
	/// <summary>Microsoft Visual C++ (cl.exe).</summary>
	Msvc,
	Clang,
	Gcc,

	/// <summary>Emscripten (emcc) to WebAssembly; run with Node (suite runner).</summary>
	Wasm,

	/// <summary>Emscripten (emcc) to asm.js (<c>-sWASM=0</c>); run with Node or Firefox.</summary>
	AsmJs,

	/// <summary>Portable Native Client (pnacl-clang → .pexe / translated .nexe); run with sel_ldr or Chrome.</summary>
	PNaCl,

	/// <summary>Native Client (x86-64 nacl-clang/gcc → .nexe); run with sel_ldr or Chrome.</summary>
	NaCl
}

/// <summary>Garbage collector backends. All of them implement the functions declared in il2x_gc.h.</summary>
public enum CGarbageCollector
{
	/// <summary>Boehm-Demers-Weiser conservative collector (3rdParty/bdwgc).</summary>
	Boehm,

	/// <summary>
	/// Precise, non-moving PortableGC: shadow-stack roots and compiler-emitted type reference maps (see AGENTS.md).
	/// </summary>
	Portable,

	/// <summary>Allocates and never frees. For short running programs and for bringing up new platforms.</summary>
	None
}

/// <summary>
/// How PortableGC roots managed references in generated C. Baseline ignores cost and satisfies the shadow-stack
/// invariant by construction; Optimized re-enables live-slot clearing, slot sharing and folding once verified.
/// </summary>
public enum PortableGcRootingMode
{
	/// <summary>
	/// Spill every ref-typed IR value to its own rooted slot as soon as it is produced; disable live-slot
	/// clearing and ref-related expression folding. Retain is only a callee→caller return bridge.
	/// Runs <c>IRGcRootFlatten</c> before emit.
	/// </summary>
	Baseline,

	/// <summary>Allow live-slot clearing, slot sharing and skipping slots for values that cannot span a safepoint.</summary>
	Optimized
}

public enum CBuildConfiguration
{
	Debug,
	Release
}

/// <summary>IDE project formats that can be generated next to the C code.</summary>
public enum CIdeProject
{
	/// <summary>Visual Studio solution and C++ project (.sln, .vcxproj).</summary>
	VisualStudio
}

/// <summary>Options of the C89 target.</summary>
public sealed class CTargetDescription : TargetDescription
{
	public override string TargetName => "c";

	/// <summary>Compilers to build the generated code with, one executable each. Leave empty to only generate code.</summary>
	public List<CCompiler> Compilers { get; } = [];

	/// <summary>
	/// CPU family the output is for; decides which SIMD instruction sets exist and what the baseline is.
	/// Defaults to the machine the compiler runs on. The bundled toolchains only build for that machine,
	/// so another architecture can be generated (and built by hand or from an IDE project) but not built here.
	/// </summary>
	public TargetArchitecture Architecture { get; set; } = SimdDescription.HostArchitecture;

	/// <summary>
	/// Without explicit permutations the output uses what every CPU of the architecture has (SSE2 on x86/x64,
	/// NEON on ARM64), like .NET does by default. Use <see cref="SimdDescription.None"/> for portable code only.
	/// </summary>
	public override SimdDescription DefaultSimd => SimdDescription.Baseline(Architecture);

	public CGarbageCollector GarbageCollector { get; set; } = CGarbageCollector.Portable;

	/// <summary>PortableGC only: collect on every managed allocation (compile-time <c>IL2X_GC_STRESS</c>).</summary>
	public bool GcStress { get; set; }

	/// <summary>PortableGC only: per-thread heaps without a global stop-the-world pause (unsafe).</summary>
	public bool UnsafePerThreadGc { get; set; }

	/// <summary>
	/// PortableGC only: rooting strategy. Default is <see cref="PortableGcRootingMode.Optimized"/>
	/// (live-slot clearing, slot sharing) after desktop stress + emitter verifier proof
	/// (GCC Vectors Clamp under dense retain_reset covered by <c>-fno-ipa-ra</c>).
	/// Pass <c>--portable-gc-rooting baseline</c> for the conservative spill-everything mode.
	/// </summary>
	public PortableGcRootingMode PortableGcRooting { get; set; } = PortableGcRootingMode.Optimized;

	/// <summary>
	/// PortableGC only: walk IR before emit and fail the build on incomplete typed roots (including
	/// InlineArray leaf coverage), Optimized use-after-live-slot-clear, and — in baseline — unrooted
	/// refs held across may-safepoint evaluation. Defaults to on.
	/// </summary>
	public bool VerifyGcRooting { get; set; } = true;

	public CBuildConfiguration Configuration { get; set; } = CBuildConfiguration.Release;

	/// <summary>
	/// Emit all generated code and the IL2X runtime into one .c file instead of a header pair and a .c file per type.
	/// Third party code (the Boehm collector) stays separate.
	/// </summary>
	public bool SingleFile { get; set; }

	/// <summary>IDE projects to generate so the output can be built and debugged by hand.</summary>
	public List<CIdeProject> IdeProjects { get; } = [];

	/// <summary>Leave type names out of the runtime type descriptions to save space (unhandled exceptions then print no name).</summary>
	public bool StripTypeNames { get; set; }

	/// <summary>
	/// Longest identifier to generate, for compilers and linkers with a limit. 0 means unlimited.
	/// Values below 24 are raised to 24.
	/// </summary>
	public int MaxIdentifierLength { get; set; }

	/// <summary>
	/// The largest manifest resource, in bytes, that becomes part of the executable (as a constant array in a C
	/// file of its own). Larger resources are written as files into the directory "NAME.resources" next to the
	/// executable, where the program opens them when the resource is read; that directory has to be shipped
	/// with the executable. The default is 1 MiB: C compilers get slow and memory hungry with large arrays,
	/// and some have limits. -1 makes every resource part of the executable, 0 none.
	/// Resources are only kept at all in programs that read manifest resources.
	/// </summary>
	public long MaxEmbeddedResourceSize { get; set; } = 1024 * 1024;

	/// <summary>
	/// Clang only: instead of an executable with the machine code of the program, Clang compiles the C code to
	/// LLVM bitcode, and the output is a package that runs it in the JIT compiler of LLVM (directory
	/// "bin/clang-jit"): the bitcode of the whole program ("NAME.bc": generated code, IL2X runtime and garbage
	/// collector), a small native launcher ("NAME" / "NAME.exe") and the LLVM library the launcher loads. The
	/// launcher compiles the program when it starts and keeps the result in a cache file ("NAME.bc.jitcache"
	/// next to it, or in the directory for temporary files when it cannot write there), so later starts do
	/// not compile again. Other compilers of <see cref="Compilers"/> build their executables as always.
	///
	/// What is different from a linked executable:
	///  - Bitcode is not portable: it is for the operating system, CPU family and SIMD permutation it was
	///    compiled for, like an executable. What the package gains is that machine code is generated on
	///    the machine the program runs on.
	///  - Libraries to link (<see cref="Libraries"/>) are not supported; P/Invoke loads libraries at run time.
	///  - Debuggers do not see the code: the debug configuration is built without optimizations, but also
	///    without debug information. On 64 bit Windows the code has no unwind information registered with
	///    the system either, so crash handlers cannot walk its stack. Managed exceptions do not depend on it.
	///  - Thread local variables of the runtime are reached through a function call instead of the storage
	///    of the operating system, which makes exception handling in programs that start threads slower.
	/// </summary>
	public bool LlvmJit { get; set; }

	/// <summary>
	/// The LLVM shared library with the C API to ship with <see cref="LlvmJit"/> packages ("LLVM-C.dll",
	/// "libLLVM.so", "libLLVM.dylib"). By default the one of the Clang installation that compiles the program.
	/// </summary>
	public string? LlvmLibraryPath { get; set; }

	/// <summary>
	/// Whether the LLVM library (tens of megabytes) is copied into <see cref="LlvmJit"/> packages. Without it
	/// the launcher uses the library where it is on this machine, so the package only runs here, or where
	/// a library with the same file name is found by the system or named by the variable IL2X_JIT_LLVM.
	/// </summary>
	public bool ShipLlvmLibrary { get; set; } = true;

	/// <summary>Additional include directories for native headers named by NativeExtern attributes.</summary>
	public List<string> IncludeDirectories { get; } = [];

	/// <summary>Additional preprocessor definitions (NAME or NAME=VALUE).</summary>
	public List<string> Defines { get; } = [];

	/// <summary>Additional C source files to compile and link, for example the implementation of NativeExtern functions.</summary>
	public List<string> AdditionalSourceFiles { get; } = [];

	/// <summary>Additional libraries to link.</summary>
	public List<string> Libraries { get; } = [];

	public override IEmitter CreateEmitter() => new CEmitter();
}
