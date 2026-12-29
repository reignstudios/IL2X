using IL2X.Core.Toolchains;

namespace IL2X.Emitter.LLVM;

/// <summary>The garbage collectors of the LLVM target.</summary>
public enum LlvmGarbageCollector
{
	/// <summary>The collector of IL2X (il2x_gc_portable.c). It finds the references on the stacks by scanning them.</summary>
	Portable,

	/// <summary>No collection: memory is only released when the program ends.</summary>
	None
}

/// <summary>
/// Options of the LLVM target: the program becomes LLVM IR (text, one module per type) that Clang compiles
/// and links, together with the runtime, which is C for this target too.
///
/// The Clang is found, not named with its file: on Windows the one of the LLVM toolset of Visual Studio, on
/// Linux and macOS the one on the PATH. A version behind the name of the compiler (<c>--compiler llvm-22</c>,
/// <see cref="ClangVersion"/>) picks among the Clangs that are found there.
/// </summary>
public sealed class LlvmTargetDescription : TargetDescription
{
	public override string TargetName => "llvm";

	public override string CoreLibFileName => "IL2X.CoreLib.LLVM.dll";

	/// <summary>Every [NativeExtern] method has a function of the bridge, which a delegate or a function pointer names.</summary>
	public override bool NativeMethodsHaveAddresses => true;

	/// <summary>CPU family of the output. Only x64 so far.</summary>
	public TargetArchitecture Architecture { get; set; } = SimdDescription.HostArchitecture;

	public LlvmGarbageCollector GarbageCollector { get; set; } = LlvmGarbageCollector.Portable;

	/// <summary>PortableGC only: collect on every managed allocation (the runtime is compiled with <c>IL2X_GC_STRESS</c>).</summary>
	public bool GcStress { get; set; }

	/// <summary>
	/// PortableGC only (<c>--gc-roots precise</c>): every method keeps a list of the references it holds, in a
	/// frame the collector reads, and the stacks are not scanned. An object is then alive only as long as a
	/// method still uses it. Programs that start threads or are called by native code are an error so far.
	/// </summary>
	public bool PreciseRoots { get; set; }

	/// <summary>How the message of the error ends that a program gets which <see cref="PreciseRoots"/> cannot build yet.</summary>
	public const string PreciseRootsNotYet = "is not supported with --gc-roots precise yet";

	/// <summary>
	/// Whether the build writes debug information for the C files of the runtime and the program file
	/// (<c>--debug</c>): -g, which is a .pdb beside the program on Windows. It changes nothing else and goes
	/// with every <see cref="OptimizationLevel"/>. The modules of IR carry no debug information.
	/// </summary>
	public bool DebugInformation { get; set; }

	/// <summary>
	/// How far a release build is optimized (<c>--optimization-level</c>): 2, the default, or 3, the number
	/// behind -O of Clang. It is the level of the C files, of the modules of IR and of the link, which
	/// optimizes the program as a whole, and with <see cref="Jit"/> the level the compile step optimizes at
	/// on the machine the program runs on.
	/// </summary>
	public int OptimizationLevel { get; set; } = 2;

	/// <summary>
	/// Write the package of <c>--jit</c> next to the executable (<see cref="Toolchains.LlvmJitPackage"/>): the
	/// program as LLVM bitcode and the LLVM of the toolset, for compiling the program again on the machine it
	/// runs on, for the processor found there. Release builds only. The executable then holds a loader in place
	/// of the program, and the program does not run without that package.
	/// </summary>
	public bool Jit { get; set; }

	/// <summary>Leave type names out of the binary.</summary>
	public bool StripTypeNames { get; set; }

	/// <summary>
	/// The largest manifest resource, in bytes, that becomes part of the executable (as a constant of the IR).
	/// Larger resources are written as files into the directory "NAME.resources" next to the executable,
	/// where the program opens them when the resource is read; that directory has to be shipped with the
	/// executable. The default is 1 MiB, as on the C target, so that a program has the same files whichever
	/// target built it. -1 makes every resource part of the executable, 0 none.
	/// Resources are only kept at all in programs that read manifest resources.
	/// </summary>
	public long MaxEmbeddedResourceSize { get; set; } = 1024 * 1024;

	/// <summary>Preprocessor definitions for the C files of the program: the runtime and the bridge to it.</summary>
	public List<string> Defines { get; } = [];

	/// <summary>Additional include directories for the C files of the program: where the headers named by NativeExtern attributes are.</summary>
	public List<string> IncludeDirectories { get; } = [];

	/// <summary>Additional C source files to compile and link, for example the implementation of NativeExtern functions.</summary>
	public List<string> AdditionalSourceFiles { get; } = [];

	/// <summary>Additional libraries to link.</summary>
	public List<string> Libraries { get; } = [];

	/// <summary>
	/// Static libraries that become part of the executable (NativeLibrary of .NET Native AOT): what defines the
	/// functions of direct P/Invoke methods, so that the program needs no separate file for them. Each is a file
	/// the linker of LLVM reads (object files of Clang or of the compiler of Visual Studio); a relative path is
	/// relative to the current directory.
	/// </summary>
	public List<string> NativeLibraries { get; } = [];

	/// <summary>The program is for Windows: its calls, its exceptions and its entry point are those of Windows.</summary>
	public bool ForWindows => Platform.IsWindows;

	/// <summary>
	/// The layout of objects, the calls and the exceptions are those of Windows, of Linux or of macOS on x64,
	/// or of Linux or macOS on ARM64, so nothing else is generated, built or not. Building needs the system the program is for, and its
	/// Clang. Linux and macOS have the same calls and exceptions there (the System V rules, the unwinder of
	/// the Itanium C++ ABI), so the code generated for the two is the same.
	/// </summary>
	public override bool CanBuild(out string reason)
	{
		reason = "";
		bool known = Architecture is TargetArchitecture.X64 or TargetArchitecture.Arm64
			|| (Architecture == TargetArchitecture.RiscV64 && Platform.IsLinux);
		if (!known)
		{
			reason = $"The LLVM target only generates code for x64 and ARM64, and for RISC-V on Linux, so far, not for {Architecture.ToString().ToLowerInvariant()} on {Platform.Id}";
			return false;
		}
		if (!ForWindows && !Platform.IsLinux && !Platform.IsMacOs)
		{
			reason = $"The LLVM target only generates code for Windows, Linux and macOS so far, not for {Platform.Id}";
			return false;
		}
		if (Jit && IsLibrary)
		{
			reason = "--jit cannot be used with --output-type " + (SourceOnly ? "library-source" : "library") + ": its package is an executable that loads the program";
			return false;
		}
		if (Jit && Platform.IsWindows && Platform.Version < 0x0A00)
		{
			reason = $"--jit is for Windows 10 and later (--platform win-10, win-11), not for {Platform.Id}: the loader and the LLVM it loads need that Windows";
			return false;
		}
		if (!SourceOnly && !Platform.IsOfThisMachine)
		{
			reason = $"The LLVM target builds a program for {Platform.Id} on that system only; use --output-type {SourceOutputType} to only write the code";
			return false;
		}
		if (!SourceOnly && Toolchains.LlvmCross.For(Architecture).Problem is string cannotCross)
		{
			reason = cannotCross + "; use --output-type " + SourceOutputType + " to only write the code";
			return false;
		}
		if (!SourceOnly && FindClang() == null)
		{
			reason = "The LLVM target builds with " + ClangNotFound + ", or use --output-type " + SourceOutputType + " to only write the code";
			return false;
		}
		if (!SourceOnly)
		{
			// Clang builds with the headers and libraries of the Visual C++ of the platform, and no newer one stands in
			VisualStudioFor(Platform, out string? noVisualStudio);
			if (noVisualStudio != null)
			{
				reason = "The LLVM target cannot build for " + Platform.Id + " here: " + noVisualStudio + "; use --output-type " + SourceOutputType + " to only write the code";
				return false;
			}
		}
		if (!SourceOnly && Llvm.Major < LlvmVersion.Oldest)
		{
			reason = $"The LLVM target needs LLVM {LlvmVersion.Oldest} or newer, and the Clang it found is older: {Llvm.Text} ({FindClang()})";
			return false;
		}
		if (!SourceOnly)
		{
			foreach (InstructionSet set in Simd.InstructionSets)
			{
				if (Llvm.Major >= LlvmVersion.FirstWith(set)) continue;
				reason = $"The instruction set {set} needs LLVM {LlvmVersion.FirstWith(set)} or newer, and the Clang the LLVM target found is older: {Llvm.Text} ({FindClang()})";
				return false;
			}
		}
		if (Jit && (!ForWindows || Architecture != TargetArchitecture.X64))
		{
			reason = "--jit is only for Windows on x64 so far: the loader it puts into the executable is one for that system";
			return false;
		}
		if (PreciseRoots && GarbageCollector != LlvmGarbageCollector.Portable)
		{
			reason = "--gc-roots precise is an option of the collector of IL2X and needs --gc portable";
			return false;
		}
		if (Jit)
		{
			// the package is made of what an optimized build gives the linker (object files that hold IR), the
			// compile step optimizes at level 2 or 3, and the code it makes is not for a debugger
			if (OptimizationLevel < 2) reason = $"--jit cannot be used with --optimization-level {OptimizationLevel}: the compile step on the machine of the program optimizes at level 2 or 3";
			else if (DebugInformation) reason = "--jit cannot be used with --debug: the code of the program is compiled on the machine it runs on, where no debug information is written for it";
			else if (SourceOnly) reason = "--jit cannot be used with --output-type " + SourceOutputType + ": the package is made from what the build compiles";
			else if (Toolchains.LlvmLibrary.Find() == null) reason = "--jit puts the LLVM of the toolset into the package, but " + Toolchains.LlvmLibrary.NotFound;
			if (reason.Length != 0) return false;
		}
		return true;
	}

	/// <summary>
	/// The confirmed bugs of the LLVM of the run that this build can meet, each with the text of a warning
	/// (DOCS.md has them with the versions they were seen with; none is worked around). Both are of the
	/// levels from 1 up: LLVM 22.1.3 computes sveorv as 0 at -O1 and -O2 (Tests/Sve on the Cortex-A720), and
	/// the funclet of Windows is written wrongly at every level (the C file of DOCS.md), which a program of
	/// this target meets where LLVM has copied code with SVE values into a function with handlers: seen at
	/// level 2 (Tests/Cryptography on the Nvidia N1X, which passes at 0 and 1), and level 1 is linked as one
	/// program too.
	/// </summary>
	public IReadOnlyList<CompilerIssue> KnownIssues()
	{
		if (SourceOnly || OptimizationLevel == 0 || !Simd.IsSupported(InstructionSet.ArmSve)) return [];
		LlvmVersion llvm = Llvm;
		var issues = new List<CompilerIssue>();
		if (llvm.Major == 22)
		{
			issues.Add(new("llvm-sve-eorv", $"LLVM 22 ({llvm.Text}), which builds this program, has a known bug in optimized builds (--optimization-level 1 and higher) with SVE: the XOR of all elements of a vector (Sve.XorAcross) can come out as 0. LLVM 15 and 23 and --optimization-level 0 do not have it (DOCS.md, --simd-extension)."));
		}
		if (ForWindows && Architecture == TargetArchitecture.Arm64 && llvm.Major is 22 or 23)
		{
			issues.Add(new("llvm-sve-windows-funclet", $"LLVM {llvm.Major} ({llvm.Text}), which builds this program, has a known bug for Windows on ARM64 in optimized builds (--optimization-level 1 and higher) with SVE: an exception that passes a function with stack memory of a size known only at run time (stackalloc) can end the program (exit code 0xC00000AA). --compiler clang and --optimization-level 0 do not have it (DOCS.md, --simd-extension)."));
		}
		return issues;
	}

	/// <summary>
	/// The LLVM the IR of the run is written for: the one of the Clang that builds it, or the newest form
	/// when the run only generates code.
	/// </summary>
	internal LlvmVersion Llvm => !SourceOnly && FindClang() is string clang ? LlvmVersion.Of(clang) : LlvmVersion.Newest;

	/// <summary>
	/// The processor and the features the Clang of the run gives the C files, where the functions of the
	/// program take them from it: macOS on ARM64 (<see cref="LlvmSimd.Processor"/>). Null everywhere else, and
	/// when the run only generates code.
	/// </summary>
	internal string? ProcessorOfClang => !SourceOnly && Architecture == TargetArchitecture.Arm64 && Platform.IsMacOs && FindClang() is string clang
		? LlvmSimd.OfClang(clang, Toolchains.LlvmCross.For(Architecture).Compile + LlvmSimd.ClangOptions(Simd, mac: true))
		: null;

	private static CompilerVersion? clangVersion;
	private static (string? Clang, string? Problem)? picked;

	/// <summary>
	/// The version that was named behind the name of the compiler (<c>--compiler llvm-22</c>, <c>llvm-22.1</c>):
	/// the newest Clang of the machine whose version begins with it builds, and a machine without one is an
	/// error that lists what it has. The version is the one the Clang reports, so on macOS it is the number
	/// Apple gives its Clang. Null for the Clang the target finds without it. A run has one compiler, so this
	/// is one value for the process, which every place that looks for the Clang or a tool beside it reads.
	/// </summary>
	public static CompilerVersion? ClangVersion
	{
		get => clangVersion;
		set
		{
			clangVersion = value;
			picked = null;
		}
	}

	/// <summary>
	/// The Clang of <see cref="ClangVersion"/>: among the Clangs of all Visual Studio installations on Windows,
	/// and elsewhere among what the PATH has as clang or clang-&lt;version&gt;. Without one, what the machine has.
	/// On Linux and macOS also the Clang of a run that named no version: the newest of the PATH.
	/// </summary>
	private static (string? Clang, string? Problem) Picked
	{
		get
		{
			if (picked is { } known) return known;
			if (clangVersion == null)
			{
				picked = (InstalledCompilers.NewestOnPath("clang", file => InstalledCompilers.VersionOfClang(file)), null);
				return picked.Value;
			}
			var version = clangVersion;
			var installed = new List<InstalledCompiler>();
			foreach (string file in OperatingSystem.IsWindows() ? VisualStudioEnvironment.LlvmToolsOfInstallations("clang") : InstalledCompilers.OnPath("clang"))
			{
				if (InstalledCompilers.VersionOfClang(file) is { } reported) installed.Add(new InstalledCompiler(file, reported));
			}
			string? clang = InstalledCompilers.Newest(installed, version)?.Path;
			string? problem = clang != null ? null
				: $"Clang {version} (--compiler llvm-{version}), which was not found: "
					+ (OperatingSystem.IsWindows() ? $"the Visual Studio installations of this machine have Clang {InstalledCompilers.Versions(installed)}"
						: $"the PATH has Clang {InstalledCompilers.Versions(installed)} (clang, clang-<version>)");
			picked = (clang, problem);
			return (clang, problem);
		}
	}

	/// <summary>What to say when <see cref="FindClang"/> finds nothing.</summary>
	internal static string ClangNotFound => clangVersion != null ? Picked.Problem ?? ""
		: OperatingSystem.IsWindows()
			? "the Clang of Visual Studio, which was not found: install its component 'C++ Clang tools for Windows'"
			: "Clang, which was not found on the PATH";

	/// <summary>
	/// The Clang of this machine: the clang.exe of the LLVM toolset of the newest Visual Studio on Windows,
	/// the newest of the PATH elsewhere (clang, clang-&lt;version&gt;), or the newest one of the version that
	/// was named (<see cref="ClangVersion"/>). Null when there is none.
	/// </summary>
	internal static string? FindClang() => clangVersion == null && OperatingSystem.IsWindows()
		? VisualStudioEnvironment.Current?.FindLlvmTool("clang")
		: Picked.Clang;

	/// <summary>
	/// A tool that comes with <see cref="FindClang"/> (llvm-ar, ld.lld), or null. A tool of an LLVM reads only
	/// what its own LLVM wrote (the linker of LLVM 15 refuses the IR of Clang 23), so on a machine with more
	/// than one Clang it is taken from beside the Clang of the run and from nowhere else.
	/// </summary>
	internal static string? FindLlvmTool(string name)
	{
		if ((clangVersion != null || !OperatingSystem.IsWindows()) && FindClang() is string clang)
		{
			// the tools of a Clang lie beside it, or beside the file its name leads to
			foreach (string file in new[] { clang, InstalledCompilers.RealPath(clang) })
			{
				if (ToolRunner.FindOnPath(name, Path.GetDirectoryName(file)) is string beside) return beside;
			}
			bool ofLlvm = name.StartsWith("llvm-", StringComparison.Ordinal) || name == "ld.lld";
			if (OperatingSystem.IsWindows() || (ofLlvm && InstalledCompilers.OnPath("clang").Count > 1)) return null;
		}
		return OperatingSystem.IsWindows()
			? VisualStudioEnvironment.Current?.FindLlvmTool(name)
			: ToolRunner.FindOnPath(name, Environment.GetEnvironmentVariable("PATH"));
	}

	/// <summary>The environment the tools run in: the one of Visual Studio on Windows, the one of this process elsewhere.</summary>
	internal static IReadOnlyDictionary<string, string>? ToolEnvironment => OperatingSystem.IsWindows() ? VisualStudioEnvironment.Current?.Variables : null;

	/// <summary>
	/// The Visual Studio whose headers and libraries a program for a Windows platform is built with, by the
	/// Clang of the run (<see cref="VisualStudioEnvironment"/>: Visual C++ up to 14.1x, of 2017, for win-xp
	/// and win-vista, up to 14.2x, of 2019, for win-7 and win-8). Null where the machine is no Windows, and where it
	/// does not have a Visual C++ that builds for the platform, with what is missing in <paramref name="problem"/>.
	/// </summary>
	internal static VisualStudioEnvironment? VisualStudioFor(PlatformDescription platform, out string? problem)
	{
		problem = null;
		return OperatingSystem.IsWindows() ? VisualStudioEnvironment.For(SimdDescription.HostArchitecture, platform, out problem) : null;
	}

	public override IEmitter CreateEmitter() => new LlvmEmitter();

	/// <summary>
	/// A method is exported as a function of exactly that name, which a host declares in C: the rules every
	/// library of IL2X has (<see cref="LibraryHeader.ExportNameProblem"/>), the same as on the C target.
	/// </summary>
	public override string? ExportNameProblem(string name) => LibraryHeader.ExportNameProblem(name);
}
