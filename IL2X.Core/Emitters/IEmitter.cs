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

	/// <summary>Files a build wrote next to the executable that are shipped with it, besides the data files of the program; as full paths.</summary>
	public List<string> PackageFiles { get; } = [];
}
