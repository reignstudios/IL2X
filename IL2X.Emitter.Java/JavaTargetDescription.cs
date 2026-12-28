namespace IL2X.Emitter.Java;

/// <summary>
/// Options of the Java target: the program becomes class files of the JVM in one jar, which any Java of
/// the release the run names (<c>--target jvm-17</c>), or a newer one, runs with <c>java -jar</c>. The compiler writes the class
/// files itself: no Java source, no Java compiler, and publishing needs no Java on the machine.
///
/// The target is a subset of IL2X: unsafe code is not compiled, and the core library is one of its own
/// (IL2X.CoreLib.Java), which keeps its own copy of every file it has.
/// </summary>
public sealed class JavaTargetDescription : TargetDescription
{
	public override string TargetName => "java";

	public override string CoreLibFileName => "IL2X.CoreLib.Java.dll";

	/// <summary>The release of Java the class files are written for (<c>--target jvm-17</c>).</summary>
	public JavaVersion Version { get; set; } = JavaVersion.Default;

	/// <summary>
	/// The processor of the system the program is for (<c>--arch</c>). The class files are the same for every
	/// processor; it is checked against the platform, and it is there for the day the program calls the system.
	/// </summary>
	public TargetArchitecture Architecture { get; set; } = SimdDescription.HostArchitecture;

	public override bool CanBuild(out string reason)
	{
		reason = "";
		if (Platform.IsHosted)
		{
			reason = $"The Java target writes a program for a JVM of Windows, Linux or macOS, not for {Platform.Id}";
			return false;
		}
		if (Platform.ProblemWith(Architecture) is { } noSuchSystem)
		{
			reason = noSuchSystem;
			return false;
		}
		if (Simd.InstructionSets.Count != 0)
		{
			reason = "The Java target has no SIMD levels: the JVM compiles for the processor it runs on";
			return false;
		}
		return true;
	}

	/// <summary>A host of a library of this target is a program of Java: it calls the exported method, and no function for native code.</summary>
	public override bool ExportsAreNativeEntries => false;

	public override string ExportPointerProblem => "which a program of the Java target does not have: a host of Java has no pointer to pass";

	/// <summary>What calls an exported method of this target is a program of Java, not native code.</summary>
	public override string ExportCaller => "a host of Java";

	private static readonly HashSet<string> javaWords = new(StringComparer.Ordinal)
	{
		"abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default", "do", "double",
		"else", "enum", "extends", "final", "finally", "float", "for", "goto", "if", "implements", "import", "instanceof", "int", "interface",
		"long", "native", "new", "package", "private", "protected", "public", "return", "short", "static", "strictfp", "super", "switch",
		"synchronized", "this", "throw", "throws", "transient", "try", "void", "volatile", "while", "true", "false", "null", "_"
	};

	private static readonly HashSet<string> objectMethods = new(StringComparer.Ordinal)
	{
		"getClass", "hashCode", "equals", "toString", "clone", "notify", "notifyAll", "wait", "finalize"
	};

	/// <summary>
	/// An exported method is a public static method of that name of the class <c>IL2X.Main</c>
	/// (<see cref="JavaEmitter"/>), so the name has to be one a method of Java can have and one the class does
	/// not have already. The letters are those the other targets take (ASCII), so that one program is a
	/// library with every compiler.
	/// </summary>
	public override string? ExportNameProblem(string name)
	{
		if (!LibraryHeader.IsCName(name)) return "that is not a name an exported method can have (letters of ASCII, digits and '_', and no digit first)";
		if (javaWords.Contains(name)) return "that is a word of the Java language";
		if (name is "IL2X_Main" or "IL2X_Shutdown" or "main") return "the class IL2X.Main of every library has a method of that name";
		if (name.StartsWith("il2x", StringComparison.OrdinalIgnoreCase)) return "the names that begin with 'il2x' or 'IL2X' are those of IL2X";
		if (objectMethods.Contains(name)) return "every class of Java has a method of that name";
		return null;
	}

	public override IEmitter CreateEmitter() => new JavaEmitter();
}
