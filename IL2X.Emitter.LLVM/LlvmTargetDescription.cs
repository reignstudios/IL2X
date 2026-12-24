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

public enum LlvmBuildConfiguration
{
	Debug,
	Release
}

/// <summary>
/// Options of the LLVM target: the program becomes LLVM IR (text, one module per type) that Clang compiles
/// and links, together with the runtime, which is C for this target too.
///
/// The Clang is found, not named, and the target has no option for another: on Windows the one of the LLVM
/// toolset of Visual Studio, on Linux the one on the PATH.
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

	public LlvmBuildConfiguration Configuration { get; set; } = LlvmBuildConfiguration.Release;

	/// <summary>Write the IR and the runtime, build nothing.</summary>
	public bool GenerateOnly { get; set; }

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
	public bool ForWindows => Platform.WindowsVersion != null;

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
			|| (Architecture == TargetArchitecture.RiscV64 && Platform.Equals(PlatformDescription.Linux));
		if (!known)
		{
			reason = $"The LLVM target only generates code for x64 and ARM64, and for RISC-V on Linux, so far, not for {Architecture.ToString().ToLowerInvariant()} on {Platform.Id}";
			return false;
		}
		if (!ForWindows && !Platform.Equals(PlatformDescription.Linux) && !Platform.Equals(PlatformDescription.MacOs))
		{
			reason = $"The LLVM target only generates code for Windows, Linux and macOS so far, not for {Platform.Id}";
			return false;
		}
		bool onItsSystem = ForWindows ? OperatingSystem.IsWindows() : Platform.Equals(PlatformDescription.MacOs) ? OperatingSystem.IsMacOS() : OperatingSystem.IsLinux();
		if (!GenerateOnly && !onItsSystem)
		{
			reason = $"The LLVM target builds a program for {Platform.Id} on that system only; pass --no-build to only generate the code";
			return false;
		}
		if (!GenerateOnly && Toolchains.LlvmCross.For(Architecture).Problem is string cannotCross)
		{
			reason = cannotCross + "; pass --no-build to only generate the code";
			return false;
		}
		if (!GenerateOnly && FindClang() == null)
		{
			reason = "The LLVM target builds with " + ClangNotFound + ", or pass --no-build to only generate the code";
			return false;
		}
		if (!GenerateOnly && Llvm.Major < LlvmVersion.Oldest)
		{
			reason = $"The LLVM target needs LLVM {LlvmVersion.Oldest} or newer, and the Clang it found is older: {Llvm.Text} ({FindClang()})";
			return false;
		}
		if (!GenerateOnly)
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
			// the package is made of what a release build gives the linker, and its code is not for a debugger
			if (Configuration == LlvmBuildConfiguration.Debug) reason = "--jit cannot be used with --configuration debug: the package is made from a release build";
			else if (GenerateOnly) reason = "--jit cannot be used with --no-build: the package is made from what the build compiles";
			else if (Toolchains.LlvmLibrary.Find() == null) reason = "--jit puts the LLVM of the toolset into the package, but " + Toolchains.LlvmLibrary.NotFound;
			if (reason.Length != 0) return false;
		}
		return true;
	}

	/// <summary>
	/// The LLVM the IR of the run is written for: the one of the Clang that builds it, or the newest form
	/// when the run only generates code.
	/// </summary>
	internal LlvmVersion Llvm => !GenerateOnly && FindClang() is string clang ? LlvmVersion.Of(clang) : LlvmVersion.Newest;

	/// <summary>
	/// The processor and the features the Clang of the run gives the C files, where the functions of the
	/// program take them from it: macOS on ARM64 (<see cref="LlvmSimd.Processor"/>). Null everywhere else, and
	/// when the run only generates code.
	/// </summary>
	internal string? ProcessorOfClang => !GenerateOnly && Architecture == TargetArchitecture.Arm64 && Platform.Equals(PlatformDescription.MacOs) && FindClang() is string clang
		? LlvmSimd.OfClang(clang, Toolchains.LlvmCross.For(Architecture).Compile + LlvmSimd.ClangOptions(Simd, mac: true))
		: null;

	/// <summary>What to say when <see cref="FindClang"/> finds nothing.</summary>
	internal static string ClangNotFound => OperatingSystem.IsWindows()
		? "the Clang of Visual Studio, which was not found: install its component 'C++ Clang tools for Windows'"
		: "Clang, which was not found on the PATH";

	/// <summary>The Clang of this machine: the clang.exe of the LLVM toolset of Visual Studio on Windows, the one on the PATH elsewhere. Null when there is none.</summary>
	internal static string? FindClang() => OperatingSystem.IsWindows()
		? VisualStudioEnvironment.Current?.FindLlvmTool("clang")
		: ToolRunner.FindOnPath("clang", Environment.GetEnvironmentVariable("PATH"));

	/// <summary>A tool that comes with <see cref="FindClang"/> (llvm-ar, ld.lld), or null.</summary>
	internal static string? FindLlvmTool(string name) => OperatingSystem.IsWindows()
		? VisualStudioEnvironment.Current?.FindLlvmTool(name)
		: ToolRunner.FindOnPath(name, Environment.GetEnvironmentVariable("PATH"));

	/// <summary>The environment the tools run in: the one of Visual Studio on Windows, the one of this process elsewhere.</summary>
	internal static IReadOnlyDictionary<string, string>? ToolEnvironment => OperatingSystem.IsWindows() ? VisualStudioEnvironment.Current?.Variables : null;

	public override IEmitter CreateEmitter() => new LlvmEmitter();
}
