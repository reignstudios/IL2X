using IL2X.Core.Analysis;

namespace IL2X.Core.Emitters;

/// <summary>
/// Translates an analyzed and optimized program into the output of one target (C, later Java, JS, ...).
/// Everything target specific lives behind this interface, in the namespace of the target.
/// </summary>
public interface IEmitter
{
	EmitResult Emit(EmitContext context);
}

/// <summary>Input of one emitter run.</summary>
public sealed class EmitContext
{
	public required CompiledProgram Program { get; init; }
	public required CompilerDescription Compiler { get; init; }
	public required TargetDescription Target { get; init; }

	/// <summary>The SIMD level <see cref="Program"/> was compiled for.</summary>
	public required SimdDescription Simd { get; init; }

	/// <summary>Absolute directory the target writes its output into.</summary>
	public required string OutputDirectory { get; init; }

	public required DiagnosticBag Diagnostics { get; init; }
}

/// <summary>An executable built from emitted code.</summary>
public sealed record BuiltExecutable(string Toolchain, string Path);

/// <summary>
/// A library built from emitted code (<c>--output-type library</c>): its file, the header with what a host
/// application calls of it (null where the target has none: a jar), and what a host that is linked with it has to link besides, each as a linker is
/// given it (the file of another library, the name of one of the system, an option). A static library cannot
/// carry those itself; a dynamic one is linked with them and names none.
/// </summary>
public sealed record BuiltLibrary(string Toolchain, string Path, string? Header, IReadOnlyList<string> HostLibraries)
{
	/// <summary>
	/// What a host does with the library, as one sentence, where that is not linking it: a library of a
	/// target without a linker (a jar) has no header and names nothing to link, and says here how it is used.
	/// </summary>
	public string? Usage { get; init; }

	/// <summary>
	/// Options the files of a host that is linked with the library are compiled with as well, because the
	/// library was. Only a platform whose compiler asks for an option in every file of a program has one
	/// (wasm: <c>-pthread</c> in a program with threads).
	/// </summary>
	public IReadOnlyList<string> HostCompileOptions { get; init; } = [];

	/// <summary>The library is one a host loads when it runs (<c>--output-library dynamic</c>), not one it is linked with.</summary>
	public bool Dynamic { get; init; }

	/// <summary>
	/// Of a dynamic library on Windows: the import library, which is what a host is linked with there. Null
	/// everywhere else, where a host is linked with the library itself.
	/// </summary>
	public string? ImportLibrary { get; init; }
}

public sealed class EmitResult
{
	public required string TargetName { get; init; }

	/// <summary>The SIMD level this output was generated for.</summary>
	public required SimdDescription Simd { get; init; }

	public required string OutputDirectory { get; init; }
	public bool Success { get; set; }

	/// <summary>Files written by the emitter, relative to <see cref="OutputDirectory"/>.</summary>
	public List<string> GeneratedFiles { get; } = [];

	/// <summary>What the compiler of the target built from the output; null when it was not built.</summary>
	public BuiltExecutable? Executable { get; set; }

	/// <summary>The library the compiler of the target built from the output, in a run that writes one; null otherwise.</summary>
	public BuiltLibrary? Library { get; set; }

	/// <summary>Files a build wrote next to the executable that are shipped with it, besides the data files of the program; as full paths.</summary>
	public List<string> PackageFiles { get; } = [];
}
