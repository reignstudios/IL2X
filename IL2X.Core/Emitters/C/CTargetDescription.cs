namespace IL2X.Core.Emitters.C;

/// <summary>C compilers the generated code can be built with. Add an entry and a toolchain to support another one.</summary>
public enum CCompiler
{
	/// <summary>Microsoft Visual C++ (cl.exe).</summary>
	Msvc,
	Clang,
	Gcc
}

/// <summary>Garbage collector backends. All of them implement the functions declared in il2x_gc.h.</summary>
public enum CGarbageCollector
{
	/// <summary>Boehm-Demers-Weiser conservative collector (3rdParty/bdwgc).</summary>
	Boehm,

	/// <summary>Allocates and never frees. For short running programs and for bringing up new platforms.</summary>
	None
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

	public CGarbageCollector GarbageCollector { get; set; } = CGarbageCollector.Boehm;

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
