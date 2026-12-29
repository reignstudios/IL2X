using IL2X.Core.Emitters;

namespace IL2X.Core;

/// <summary>
/// Everything the compiler needs for one publish run: the input, the options of the shared pipeline and
/// the <see cref="TargetDescription"/> of the target to emit. A run has one target; another target is
/// another run.
/// </summary>
public sealed class CompilerDescription
{
	/// <summary>
	/// The program: the assembly containing the entry point, the native launcher of it (App.exe on Windows, App
	/// elsewhere) or a single-file app, which has its assemblies inside (see <see cref="TypeSystem.ProgramInput"/>).
	/// </summary>
	public required string InputAssemblyPath { get; init; }

	/// <summary>
	/// Path of the core library to use in place of the one of the target (<see cref="TargetDescription.CoreLibFileName"/>).
	/// When null the copy next to the input assembly is used, falling back to the one shipped next to the compiler.
	/// </summary>
	public string? CoreLibPath { get; init; }

	/// <summary>Additional directories searched for referenced assemblies.</summary>
	public List<string> ReferenceSearchPaths { get; } = [];

	/// <summary>Root output directory; the target writes into its own sub directory unless it overrides it.</summary>
	public required string OutputDirectory { get; init; }

	/// <summary>Directory holding third party native libraries (3rdParty). Located automatically when null.</summary>
	public string? ThirdPartyDirectory { get; init; }

	/// <summary>
	/// Names of assemblies and types that stay reflectable: what code that finds things at run time needs is
	/// kept for them although nothing in the program names it. An assembly is named like its file without the
	/// extension, a type with its namespace (nested types as Outer+Inner). See <see cref="TypeSystem.ReflectableSet"/>.
	/// </summary>
	public List<string> Reflectable { get; } = [];

	/// <summary>
	/// P/Invoke methods the linker binds instead of the program looking them up when they are called for the
	/// first time (DirectPInvoke of .NET Native AOT): the name of a library for all of its functions, or
	/// <c>library!function</c> for one. What defines the functions has to be linked: a static library, an
	/// import library or C source of the target. See <see cref="Interop.DirectPInvokeSet"/>.
	/// </summary>
	public List<string> DirectPInvokes { get; } = [];

	/// <summary>Files with one entry of <see cref="DirectPInvokes"/> per line; lines that start with '#' are comments.</summary>
	public List<string> DirectPInvokeLists { get; } = [];

	public OptimizationDescription Optimization { get; } = new();

	/// <summary>
	/// By default, code IL2X cannot compile (an unsupported IL instruction, a missing member, P/Invoke on a target
	/// without it) is replaced by code that throws NotSupportedException when it is reached and is reported as a
	/// warning, the way .NET Native AOT treats code it cannot compile. With this option it is an error instead.
	/// </summary>
	public bool TreatUnsupportedCodeAsError { get; set; }

	/// <summary>The target to emit. Without one nothing is written.</summary>
	public TargetDescription? Target { get; set; }
}

/// <summary>Options applied to the shared IL pipeline, independent of the emit target and of project settings.</summary>
public sealed class OptimizationDescription
{
	/// <summary>Run the IL optimizer before emitting. Turning it off is only useful to debug the compiler.</summary>
	public bool OptimizeIL { get; set; } = true;

	/// <summary>
	/// Copy small methods, and methods marked [MethodImpl(MethodImplOptions.AggressiveInlining)], into their callers.
	/// Part of the IL optimizer, so it works the same for every target, C compiler and output layout.
	/// </summary>
	public bool InlineMethods { get; set; } = true;

	/// <summary>
	/// What copying methods into their callers aims at. Not an option of the user: the compiler sets it from
	/// the target (<see cref="TargetDescription.InliningPreference"/>).
	/// </summary>
	public InliningPreference InliningPreference { get; set; } = InliningPreference.Speed;

	/// <summary>
	/// A method that is given the address of a field that lies unaligned in its struct gets the address of a
	/// copy instead. Not an option of the user: the compiler sets it from the target
	/// (<see cref="TargetDescription.NeedsAlignedAddresses"/>).
	/// </summary>
	public bool NeedsAlignedAddresses { get; set; }

	/// <summary>Do not check array indices. Out of range accesses become undefined behaviour.</summary>
	public bool RemoveBoundsChecks { get; set; }

	/// <summary>Do not check references for null. Null dereferences become undefined behaviour.</summary>
	public bool RemoveNullChecks { get; set; }

	/// <summary>
	/// Never zero method locals, even when a method asks for it (.locals init).
	/// Applies to every assembly regardless of how it was compiled.
	/// </summary>
	public bool DisableStackNulling { get; set; }

	/// <summary>
	/// PortableGC baseline: do not fold managed ref/byref temps back into surrounding expressions, so every
	/// ref-typed value stays in a shadow slot across may-safepoint evaluations. Not an option of the user: the
	/// compiler sets it from the target (<see cref="TargetDescription.RootsReferenceTemporaries"/>).
	/// </summary>
	public bool PreciseGcBaselineRooting { get; set; }
}

/// <summary>What the optimizer aims at where it decides whether a method is small enough to be copied into its callers.</summary>
public enum InliningPreference
{
	/// <summary>The fastest program.</summary>
	Speed,

	/// <summary>
	/// A smaller program where that costs little speed: a method that throws counts as larger than it is, so
	/// fewer methods with a check that throws are copied. For programs that are downloaded.
	/// </summary>
	Size,
}

/// <summary>What a run writes of the program (<c>--output-type</c>, <c>--output-library</c>).</summary>
public enum OutputKind
{
	/// <summary>A program that starts itself: an executable, or a jar with a class to start. The default.</summary>
	Executable,

	/// <summary>
	/// A library a host application loads when it runs: a .dll, .so or .dylib, a jar without a class to start. The kind a library has unless the static one is asked
	/// for.
	/// </summary>
	DynamicLibrary,

	/// <summary>A library a host application is linked with: a .lib or .a.</summary>
	StaticLibrary
}

/// <summary>Base of the per target option sets (C, LLVM, later Java, JS, ...).</summary>
public abstract class TargetDescription
{
	/// <summary>Short name of the target, also the default output sub directory.</summary>
	public abstract string TargetName { get; }

	/// <summary>
	/// File name of the core library of the target (IL2X.CoreLib.C.dll, IL2X.CoreLib.LLVM.dll). The program is
	/// compiled with it whichever core library its assemblies were built against: a reference to the core
	/// library of another target means this one (see <see cref="TypeSystem.AssemblyLoader"/>).
	/// </summary>
	public abstract string CoreLibFileName { get; }

	/// <summary>Output directory for this target; relative paths are relative to <see cref="CompilerDescription.OutputDirectory"/>.</summary>
	public string? OutputDirectory { get; set; }

	/// <summary>
	/// OS / API floor (<c>--platform</c>). Defaults to <see cref="PlatformDescription.HostDefault"/> so everyday
	/// commands need no flag. Orthogonal to the emit backend name and to <c>--arch</c> / <c>--compiler</c>.
	/// </summary>
	public PlatformDescription Platform { get; set; } = PlatformDescription.HostDefault;

	/// <summary>
	/// What is written of the program: an executable, which is the default and starts itself, or a library a
	/// host application loads or is linked with. The same question whatever is generated; each target says in
	/// <see cref="CanBuild"/> what it does not write.
	/// </summary>
	public OutputKind Output { get; set; } = OutputKind.Executable;

	/// <summary>The program is written as a library (<see cref="Output"/>), not as an executable.</summary>
	public bool IsLibrary => Output != OutputKind.Executable;

	/// <summary>
	/// The run writes the source of the program and builds nothing (<c>--output-type exe-source</c>,
	/// <c>library-source</c>): the C files, or the modules of IR, with the runtime, for someone to build with
	/// tools of their own. <see cref="Output"/> says what the source is of. What depends on the compiler of
	/// the run is as in a build, so the code can be built with that compiler by hand.
	/// </summary>
	public bool SourceOnly { get; set; }

	/// <summary>
	/// Whether the host application of a library of this target can call it from several threads, which is
	/// what makes a library with an exported method a program with threads whatever its own code starts
	/// (<see cref="Analysis.ThreadStarts.CanStartThreads"/>). False where the platform has one thread and
	/// the threads of a program are emulated (asm.js): a host there calls from that one thread, and only a
	/// program that starts threads itself is built with the emulation (a decision of the owner, 2026-12-28).
	/// </summary>
	public virtual bool HostHasThreads => true;

	/// <summary>The value of <c>--output-type</c> that writes the source of what this run is to build, for messages.</summary>
	public string SourceOutputType => IsLibrary ? "library-source" : "exe-source";

	/// <summary>
	/// Null, or why a method of a library cannot be exported under the name (the EntryPoint of
	/// [UnmanagedCallersOnly]): the text that follows "... cannot be exported as 'name': ". Each target knows
	/// what a name of its output can be and which names are its own.
	/// </summary>
	public virtual string? ExportNameProblem(string name) => null;

	/// <summary>
	/// Whether the host of a library reaches an exported method through a function for native code
	/// (InteropStubGenerator.GetUnmanagedCallersOnlyEntry): one with the calling convention of the platform
	/// that tells the collector where the thread is. False for a target without native code, whose host
	/// calls the method itself (the Java target: a host of Java calls a method of Java).
	/// </summary>
	public virtual bool ExportsAreNativeEntries => true;

	/// <summary>
	/// Null, or why an exported method of this target can have no pointer and no function pointer in its
	/// signature: the text that follows "its parameter 'name' is a pointer, ". A target whose host has no
	/// pointers says so here.
	/// </summary>
	public virtual string? ExportPointerProblem => null;

	/// <summary>
	/// Who calls an exported method of this target, in the errors about a type such a method cannot take or
	/// return: the text that follows "... cannot be passed to or from ". Native code, unless the target says
	/// otherwise.
	/// </summary>
	public virtual string ExportCaller => "native code";

	/// <summary>
	/// The SIMD level of the build: the instruction sets the program is compiled for. One publish makes one
	/// build. Without a value the output uses no intrinsics: portable code that runs on any CPU.
	/// </summary>
	public SimdDescription Simd { get; set; } = SimdDescription.None;

	/// <summary>What copying methods into their callers aims at for this target. Decided by the target, not by the user.</summary>
	public virtual InliningPreference InliningPreference => InliningPreference.Speed;

	/// <summary>
	/// The target reads and writes a value correctly only at an address that is a multiple of the alignment of
	/// its type. The fields of a struct with a Pack or with explicit offsets can lie elsewhere, so code that
	/// reaches one through its address is compiled differently for such a target (see
	/// <see cref="IR.IRUnalignedAddresses"/>). Decided by the target, not by the user; it can depend on the
	/// instruction sets of the build (<see cref="Simd"/>).
	/// </summary>
	public virtual bool NeedsAlignedAddresses => false;

	/// <summary>
	/// A method that is a function of the target's own language ([NativeExtern]) has an address there: a delegate
	/// or a function pointer can name it as it names any other method. Where it has none (in C the name can be a
	/// macro, or a function with other types than the method has), the address of such a method is the address of
	/// a method of the compiler that has its signature and calls it
	/// (<see cref="Interop.InteropStubGenerator.GetNativeMethodEntry"/>). Decided by the target, not by the user.
	/// </summary>
	public virtual bool NativeMethodsHaveAddresses => false;

	/// <summary>
	/// The target roots the temporaries that hold references where they are, so the optimizer must leave them
	/// in place (<see cref="OptimizationDescription.PreciseGcBaselineRooting"/>). Decided by the target, not by
	/// the user.
	/// </summary>
	public virtual bool RootsReferenceTemporaries => false;

	/// <summary>
	/// Whether this machine can build what the description asks for. When it cannot, the reason is an error
	/// before anything is read or written.
	/// </summary>
	public virtual bool CanBuild(out string reason)
	{
		reason = "";
		return true;
	}

	/// <summary>Creates the emitter that understands this description.</summary>
	public abstract IEmitter CreateEmitter();
}
