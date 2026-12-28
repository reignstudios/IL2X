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
		// the target writes no library yet
		if (IsLibrary)
		{
			reason = LibraryNotYet("--compiler javac");
			return false;
		}
		return true;
	}

	public override IEmitter CreateEmitter() => new JavaEmitter();
}
