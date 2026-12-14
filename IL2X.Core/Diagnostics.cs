namespace IL2X.Core;

public enum DiagnosticSeverity
{
	Info,
	Warning,
	Error
}

/// <summary>
/// A message produced while compiling, optionally tied to the member it was found in. A summary is a warning
/// about the program as a whole, of which there is at most a handful: it is shown like an error or an info,
/// whether or not the warnings about single places are.
/// </summary>
public sealed record Diagnostic(DiagnosticSeverity Severity, string Message, string? Location = null, bool Summary = false)
{
	public override string ToString()
	{
		string severity = Severity switch
		{
			DiagnosticSeverity.Error => "error",
			DiagnosticSeverity.Warning => "warning",
			_ => "info"
		};
		return Location == null ? $"{severity}: {Message}" : $"{severity}: {Message} [{Location}]";
	}
}

public sealed class DiagnosticBag
{
	private readonly List<Diagnostic> diagnostics = [];
	private readonly HashSet<Diagnostic> seen = [];

	public IReadOnlyList<Diagnostic> All => diagnostics;
	public bool HasErrors { get; private set; }

	public void Add(Diagnostic diagnostic)
	{
		// the same unsupported construct is often hit once per generic instantiation; report it once
		if (!seen.Add(diagnostic)) return;
		diagnostics.Add(diagnostic);
		if (diagnostic.Severity == DiagnosticSeverity.Error) HasErrors = true;
	}

	public void Error(string message, string? location = null) => Add(new Diagnostic(DiagnosticSeverity.Error, message, location));
	public void Warning(string message, string? location = null) => Add(new Diagnostic(DiagnosticSeverity.Warning, message, location));
	public void Info(string message, string? location = null) => Add(new Diagnostic(DiagnosticSeverity.Info, message, location));

	/// <summary>A warning about the program as a whole, see <see cref="Diagnostic"/>.</summary>
	public void SummaryWarning(string message) => Add(new Diagnostic(DiagnosticSeverity.Warning, message, null, true));
}

/// <summary>
/// Thrown when the input uses something IL2X cannot compile ahead of time.
/// The compiler converts it into an error diagnostic for the member being processed.
/// </summary>
public sealed class CompilationException : Exception
{
	public CompilationException(string message) : base(message) { }
}
