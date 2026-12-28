namespace IL2X.Emitter.C;

/// <summary>C compilers the generated code can be built with. Add an entry and a toolchain to support another one.</summary>
public enum CCompiler
{
	/// <summary>Microsoft Visual C++ (cl.exe).</summary>
	Msvc,
	Clang,
	Gcc,

	/// <summary>Emscripten (emcc) to WebAssembly; run with Node (suite runner).</summary>
	Wasm,

	/// <summary>Fastcomp Emscripten (emcc) to asm.js (<c>-sWASM=0</c>); run in a page of Firefox (suite runner).</summary>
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
/// How PortableGC roots managed references in generated C.
/// Product selection is an internal platform→mode table (not a user CLI): WASM/asm.js → Optimized shadow;
/// everyone else → Conservative once that path is the table default. Baseline remains only for suite/debug overrides.
/// </summary>
public enum PortableGcRootingMode
{
	/// <summary>
	/// Spill every ref-typed IR value to its own rooted slot as soon as it is produced; disable live-slot
	/// clearing and ref-related expression folding. Retain is only a callee→caller return bridge.
	/// Suite/debug override only — not a platform-table product mode.
	/// </summary>
	Baseline,

	/// <summary>
	/// Shadow stack with live-slot clearing. Fixed shadow variant for current shadow-stack platforms (WASM, asm.js).
	/// </summary>
	Optimized,

	/// <summary>
	/// Conservative native stack + register-spill scan; precise heap. No shadow frames emitted.
	/// Default for desktop / NaCl / PNaCl (and any platform not on the shadow-stack list).
	/// </summary>
	Conservative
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

	public override string CoreLibFileName => "IL2X.CoreLib.C.dll";

	/// <summary>
	/// The compiler the generated code is built with. Null to only generate code. A target has one: code for
	/// another compiler is another run.
	/// </summary>
	public CCompiler? Compiler { get; set; }

	/// <summary>
	/// The version of <see cref="Compiler"/> that was named behind its name (<c>--compiler msvc-14.29</c>,
	/// <c>clang-22</c>, <c>gcc-16</c>): the newest compiler of the machine whose version begins with it builds,
	/// and a machine without one is an error that lists what it has. Null for the newest compiler of the
	/// machine that builds for the platform. The compilers of the hosted platforms have none.
	/// </summary>
	public IL2X.Core.Toolchains.CompilerVersion? CompilerVersion { get; set; }

	/// <summary>
	/// The code is written for <see cref="Compiler"/> and not built. What depends on the compiler (how
	/// PortableGC finds roots, thread emulation on asm.js, the inlining preference) is as in a build, so the
	/// code can be built with that compiler by hand.
	/// </summary>
	public bool GenerateOnly { get; set; }

	/// <summary>Where compilers, their SDKs and the tools that run their output are, when named explicitly.</summary>
	public CToolLocations Tools { get; set; } = new();

	/// <summary>
	/// CPU family the output is for; decides which SIMD levels exist.
	/// Defaults to the machine the compiler runs on. A toolchain builds for another architecture where the
	/// system has a compiler and libraries for it (<see cref="Toolchains.CToolchain.IsAvailable"/>); where it
	/// has none, the code can still be generated and built by hand or from an IDE project. The program runs
	/// only on a machine of that architecture.
	/// </summary>
	public TargetArchitecture Architecture { get; set; } = SimdDescription.HostArchitecture;

	public CGarbageCollector GarbageCollector { get; set; } = CGarbageCollector.Portable;

	/// <summary>PortableGC only: collect on every managed allocation (compile-time <c>IL2X_GC_STRESS</c>).</summary>
	public bool GcStress { get; set; }

	/// <summary>PortableGC only: per-thread heaps without a global stop-the-world pause (unsafe).</summary>
	public bool UnsafePerThreadGc { get; set; }

	/// <summary>
	/// PortableGC only: rooting strategy from the internal platform table (or an undocumented suite override).
	/// Not a documented user publish flag. Default <see cref="PortableGcRootingMode.Conservative"/> matches
	/// non-shadow platforms; call <see cref="ApplyPortableGcRootingForCompiler"/> before emit when the compiler is known.
	/// </summary>
	public PortableGcRootingMode PortableGcRooting { get; set; } = PortableGcRootingMode.Conservative;

	/// <summary>
	/// When true, <see cref="PortableGcRooting"/> was set by an undocumented suite/debug override and must not be
	/// overwritten by the platform table.
	/// </summary>
	public bool PortableGcRootingOverride { get; set; }

	/// <summary>
	/// PortableGC shadow only: walk IR before emit and fail the build on incomplete typed roots.
	/// Ignored for <see cref="PortableGcRootingMode.Conservative"/>. Not a documented user flag.
	/// </summary>
	public bool VerifyGcRooting { get; set; } = true;

	/// <summary>
	/// Asm.js only: the program can reach <c>il2x_thread_start</c> (managed <c>Thread.Start</c> / paths through
	/// ThreadPool, Task, Timer). Set by the emitter from reachability — not a user flag. When true, the
	/// toolchain defines <c>IL2X_THREAD_EMULATION</c> (no pthreads).
	/// </summary>
	public bool ThreadEmulation { get; set; }

	/// <summary>
	/// Internal platform→root-mode table. Current shadow-stack rows (may grow): WASM, asm.js → Optimized.
	/// Everything else → Conservative. Adding a shadow platform later is an edit here.
	/// </summary>
	public static PortableGcRootingMode PortableGcRootingForCompiler(CCompiler compiler) => compiler switch
	{
		CCompiler.Wasm or CCompiler.AsmJs => PortableGcRootingMode.Optimized,
		_ => PortableGcRootingMode.Conservative
	};

	/// <summary>
	/// The hosted compilers (wasm, asm.js, NaCl, PNaCl) build programs that are downloaded, and their code
	/// for a copied method with a check that throws is large: size comes first there. The PC compilers get
	/// the fastest program.
	/// </summary>
	public override InliningPreference InliningPreference =>
		Compiler is { } compiler && Toolchains.HostedPlatform.IsHosted(compiler) ? InliningPreference.Size : InliningPreference.Speed;

	/// <summary>
	/// asm.js reads and writes memory through typed arrays, which drop the low bits of an address that is not
	/// a multiple of the size of the value. And a RISC-V processor may refuse a vector of numbers at an address
	/// that is no multiple of their size (the SpacemiT X60 does, with a bus error), while the C compiler, once
	/// it has the vector extension, reads two fields that lie side by side as one vector through a pointer it
	/// takes for an aligned one (Tests/PackedFieldRefs with Clang 23 at rv64gcv). Every other build is for
	/// a machine that reads the address as it is.
	/// </summary>
	public override bool NeedsAlignedAddresses => Compiler == CCompiler.AsmJs || Simd.IsSupported(InstructionSet.RiscVVector);

	/// <summary>PortableGC baseline needs ref-typed temps left in place so the C emitter can root them by construction.</summary>
	public override bool RootsReferenceTemporaries =>
		GarbageCollector == CGarbageCollector.Portable && PortableGcRooting == PortableGcRootingMode.Baseline;

	/// <summary>A compiler this machine cannot build with (GCC on Windows) is an error before anything is read or written.</summary>
	public override bool CanBuild(out string reason)
	{
		reason = "";
		if (PlatformProblem() is { } platformProblem)
		{
			reason = platformProblem;
			return false;
		}
		if (Platform.ProblemWith(Output) is { } outputProblem)
		{
			reason = outputProblem;
			return false;
		}
		// The compilers of the systems of a machine write a library of either kind, and the compilers of the
		// hosted platforms a static one. The dynamic kind of wasm and asm.js, a module a page or a script
		// loads, is not there yet (nacl and pnacl have no dynamic kind: Platform.ProblemWith above).
		if (Output == OutputKind.DynamicLibrary && Compiler is { } named && Toolchains.HostedPlatform.IsHosted(named))
		{
			reason = LibraryNotYet("the dynamic kind with --compiler " + Toolchains.HostedPlatform.CompilerName(named));
			return false;
		}
		// The functions of SVE in il2x_simd.h take a vector of NEON for one of SVE of the same size, which needs
		// SVE types of a fixed width (arm_sve_vector_bits of Clang and GCC). The C compiler of Microsoft has none.
		if (Compiler == CCompiler.Msvc && Simd.IsSupported(InstructionSet.ArmSve))
		{
			reason = "SVE (the SIMD extensions 'sve', 'sve2', 'svesha3', 'svesm4', 'sveaes', 'svepmull128' and 'svebitperm') is not for the compiler msvc, which has no SVE vectors of a fixed width: use --compiler clang or --compiler llvm";
			return false;
		}
		// arm64_neon.h of the C compiler of Microsoft (14.52) has no function for BFloat16. It has none for
		// 'jscvt' and 'frintts' either, which the level armv9-a has: those are C code with it (il2x_simd.h).
		if (Compiler == CCompiler.Msvc && Simd.IsSupported(InstructionSet.ArmBf16))
		{
			reason = "The SIMD extension 'bf16' is not for the compiler msvc, which has no functions for its instructions: use --compiler clang or --compiler llvm";
			return false;
		}
		if (Compiler is { } compiler && !Toolchains.HostedPlatform.CanUseCompiler(compiler, out reason)) return false;
		if (OptimizationProblem() is { } optimizationProblem)
		{
			reason = optimizationProblem;
			return false;
		}
		return true;
	}

	/// <summary>
	/// What keeps the platform, the compiler and the processor of the target from going together, or null: a
	/// hosted platform has its own compiler and no other, msvc builds for Windows only, a platform exists for
	/// its processors only, and a program is built on the system it is for (generating the code is not).
	/// The version of a platform refuses no compiler.
	/// </summary>
	public string? PlatformProblem()
	{
		var ofPlatform = Toolchains.HostedPlatform.CompilerOf(Platform);
		if (Compiler is { } compiler)
		{
			string name = Toolchains.HostedPlatform.CompilerName(compiler);
			if (ofPlatform is { } hosted && compiler != hosted)
				return $"The platform {Platform.Id} is built with its own compiler ({Toolchains.HostedPlatform.CompilerName(hosted)}), not with {name}";
			if (ofPlatform == null && Toolchains.HostedPlatform.IsHosted(compiler))
				return $"The compiler {name} builds for the platform {Toolchains.HostedPlatform.PlatformOf(compiler).Id}, not for {Platform.Id}";
			if (compiler == CCompiler.Msvc && !Platform.IsWindows) return $"The compiler msvc builds for Windows, not for {Platform.Id}";
			// a Visual C++ that is newer than the platform takes, whether this machine has it or not
			if (compiler == CCompiler.Msvc && CompilerVersion != null && IL2X.Core.Toolchains.VisualStudioEnvironment.ProblemWith(Platform, CompilerVersion) is { } tooNew) return tooNew;
		}
		if (ofPlatform != null) return null;

		if (Platform.ProblemWith(Architecture) is { } noSuchSystem) return noSuchSystem;
		if (!GenerateOnly && Compiler != null && !Platform.IsOfThisMachine) return BuiltOnItsSystem(Platform);
		return null;
	}

	/// <summary>
	/// asm.js: a method runs setjmp once per call of its C function and arms the frames of its protected
	/// regions from that one context, instead of one setjmp per entry of a region. The fastcomp compiler has
	/// no setjmp of its own. After every call that can throw it writes a jump to each setjmp call of the
	/// function, with the copies of the variables each jump needs, so a method with several regions became a
	/// JavaScript function of tens of megabytes; and it keeps a table of the setjmps a function has run that
	/// it searches from the start, so a region entered n times in one call took n * n / 2 steps. Every other
	/// compiler has a setjmp that costs the same wherever it is called, and keeps one per entry of a region.
	/// </summary>
	public bool SetjmpPerCall => Compiler == CCompiler.AsmJs;

	/// <summary>
	/// Sets <see cref="PortableGcRooting"/> from <see cref="PortableGcRootingForCompiler"/> unless
	/// <see cref="PortableGcRootingOverride"/> is set.
	/// </summary>
	public void ApplyPortableGcRootingForCompiler()
	{
		if (PortableGcRootingOverride || GarbageCollector != CGarbageCollector.Portable) return;
		PortableGcRooting = Compiler is { } compiler ? PortableGcRootingForCompiler(compiler) : PortableGcRootingMode.Conservative;
	}

	/// <summary>The error for a build of a program for a system this machine does not run.</summary>
	public static string BuiltOnItsSystem(PlatformDescription platform) =>
		$"The C target builds a program for {platform.Id} on that system only; pass --no-build to only generate the code";

	public CBuildConfiguration Configuration { get; set; } = CBuildConfiguration.Release;

	/// <summary>
	/// How far the C compiler optimizes a release build (<c>--optimization-level</c>): 2, the default, or 3,
	/// the number behind -O of Clang and GCC and of the compilers of the hosted platforms. The C compiler of
	/// Microsoft has no level above /O2.
	/// </summary>
	public int OptimizationLevel { get; set; } = 2;

	/// <summary>What keeps <see cref="OptimizationLevel"/> from being used for this build, or null.</summary>
	public string? OptimizationProblem()
	{
		if (OptimizationLevel == 2) return null;
		if (Configuration == CBuildConfiguration.Debug) return "--optimization-level is for release builds: a debug build is not optimized";
		if (Compiler == CCompiler.Msvc) return $"--optimization-level {OptimizationLevel} is not for the compiler msvc, whose highest level is the one of the default (/O2): use --compiler clang or --compiler llvm";
		return null;
	}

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

	/// <summary>Additional include directories for native headers named by NativeExtern attributes.</summary>
	public List<string> IncludeDirectories { get; } = [];

	/// <summary>Additional preprocessor definitions (NAME or NAME=VALUE).</summary>
	public List<string> Defines { get; } = [];

	/// <summary>Additional C source files to compile and link, for example the implementation of NativeExtern functions.</summary>
	public List<string> AdditionalSourceFiles { get; } = [];

	/// <summary>Additional libraries to link.</summary>
	public List<string> Libraries { get; } = [];

	/// <summary>
	/// Static libraries that become part of the executable (NativeLibrary of .NET Native AOT): what defines the
	/// functions of direct P/Invoke methods, so that the program needs no separate file for them. Each is a file
	/// built for the compiler of this target; a relative path is relative to the current directory.
	/// </summary>
	public List<string> NativeLibraries { get; } = [];

	public override IEmitter CreateEmitter() => new CEmitter();

	/// <summary>Whether the text can be the name of something in C: ASCII letters, digits and '_', and no digit first.</summary>
	public static bool IsCName(string name)
	{
		return name.Length != 0 && !char.IsAsciiDigit(name[0]) && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
	}

	/// <summary>Whether a C or a C++ compiler reads the name as a word of the language (the header of a library is for both).</summary>
	public static bool IsCKeyword(string name) => keywords.Contains(name);

	private static readonly HashSet<string> keywords = new(StringComparer.Ordinal)
	{
		// C
		"auto", "break", "case", "char", "const", "continue", "default", "do", "double", "else", "enum", "extern", "float", "for", "goto",
		"if", "inline", "int", "long", "register", "restrict", "return", "short", "signed", "sizeof", "static", "struct", "switch", "typedef",
		"union", "unsigned", "void", "volatile", "while", "alignas", "alignof", "bool", "constexpr", "false", "nullptr", "static_assert",
		"thread_local", "true", "typeof", "typeof_unqual",
		// C++
		"and", "and_eq", "asm", "bitand", "bitor", "catch", "char8_t", "char16_t", "char32_t", "class", "compl", "concept", "consteval",
		"constinit", "const_cast", "co_await", "co_return", "co_yield", "decltype", "delete", "dynamic_cast", "explicit", "export", "friend",
		"mutable", "namespace", "new", "noexcept", "not", "not_eq", "operator", "or", "or_eq", "private", "protected", "public",
		"reinterpret_cast", "requires", "static_cast", "template", "this", "throw", "try", "typeid", "typename", "using", "virtual", "wchar_t",
		"xor", "xor_eq"
	};

	/// <summary>
	/// A method is exported as a C function of exactly that name, so the name has to be one C can declare and
	/// one that is free. The names of the program's own code cannot collide (CNames gives the name to the
	/// exported function first). The names that are refused are the ones IL2X knows to be taken in every
	/// library: its entry points, everything of its runtime, which begins with il2x in either case, and the
	/// Boehm collector, whose names begin with GC_ and are part of a library built with it. A name of the C
	/// library or of a file of --source is not known here: the C compiler or the linker says so.
	/// </summary>
	public override string? ExportNameProblem(string name)
	{
		if (!IsCName(name)) return "that is not a name a C function can have (letters of ASCII, digits and '_', and no digit first)";
		if (IsCKeyword(name)) return "that is a word of the C or C++ language";
		if (name is "IL2X_Main" or "IL2X_MainW" or "IL2X_Shutdown") return "every library of IL2X has a function of that name";
		if (name.StartsWith("il2x", StringComparison.OrdinalIgnoreCase)) return "the names that begin with 'il2x' or 'IL2X' are those of the IL2X runtime";
		if (name.StartsWith("GC_", StringComparison.Ordinal)) return "the names that begin with 'GC_' are those of the Boehm collector";
		if (name.StartsWith("__", StringComparison.Ordinal) || (name.Length > 1 && name[0] == '_' && char.IsAsciiLetterUpper(name[1])))
		{
			return "C keeps the names that begin with '__' or with '_' and a capital letter for the compiler and its library";
		}
		if (name is "main" or "wmain" or "WinMain" or "wWinMain" or "DllMain") return "that is the name of an entry point of C";
		return null;
	}
}
