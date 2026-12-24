namespace IL2X.Emitter.Java;

/// <summary>
/// Options of the Java target: the program becomes class files of the JVM in one jar, which any Java of
/// the release the platform names, or a newer one, runs with <c>java -jar</c>. The compiler writes the class
/// files itself: no Java source, no Java compiler, and publishing needs no Java on the machine.
///
/// The target is a subset of IL2X: unsafe code is not compiled, and the core library is one of its own
/// (IL2X.CoreLib.Java), which keeps its own copy of every file it has.
/// </summary>
public sealed class JavaTargetDescription : TargetDescription
{
	public JavaTargetDescription()
	{
		// the platform of this target is a release of Java, never the system of the machine
		Platform = PlatformDescription.JavaSe17;
	}

	public override string TargetName => "java";

	public override string CoreLibFileName => "IL2X.CoreLib.Java.dll";

	/// <summary>The release of Java the class files are written for.</summary>
	public JavaVersion Version => JavaVersion.Of(Platform) ?? JavaVersion.Default;

	public override bool CanBuild(out string reason)
	{
		reason = "";
		if (JavaVersion.Of(Platform) == null)
		{
			reason = $"The Java target compiles for a release of Java, not for {Platform.Id}: the platforms of this target are {string.Join(", ", PlatformDescription.All.Where(platform => platform.JavaRelease != null).Select(platform => platform.Id))}";
			return false;
		}
		if (Simd.InstructionSets.Count != 0)
		{
			reason = "The Java target has no SIMD levels: the JVM compiles for the processor it runs on";
			return false;
		}
		return true;
	}

	public override IEmitter CreateEmitter() => new JavaEmitter();
}
