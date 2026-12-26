using System.Text.RegularExpressions;

namespace IL2X.Emitter.Java;

/// <summary>
/// The release of Java a program is written for (the one <c>--compiler</c> names: 17 for <c>javac</c> and
/// <c>javac-17</c>), and the one place that knows what a release has. The emitter writes what the newest
/// JVM runs best. Where an older one needs something else, this gets a member that names the first release
/// with the newer form, and the place that writes the class asks that member: no release number is compared
/// anywhere else.
///
/// The class files of the emitter use nothing the JVM got after Java 8 (no method handles, no
/// <c>invokedynamic</c>, no dynamic constants, no nest mates, no records), so a lower floor is a matter of
/// the class library the core library calls, not of the code.
/// </summary>
public readonly partial record struct JavaVersion(int Release)
{
	/// <summary>The release the Java target is written for today, and the oldest it accepts.</summary>
	public static JavaVersion Default => new(17);

	/// <summary>The releases the Java target writes class files for, the oldest first.</summary>
	public static IReadOnlyList<JavaVersion> All { get; } = [new(17)];

	/// <summary>
	/// The names <c>--compiler</c> takes for the Java target: <c>javac</c> for the default release and
	/// <c>javac-&lt;release&gt;</c> for each one. No Java compiler runs: the name says which Java the class
	/// files are written for, as the name of a C compiler says whose C the files are.
	/// </summary>
	public static string CompilerNames => "javac, " + string.Join(", ", All.Select(version => "javac-" + version.Release));

	/// <summary>The release a value of <c>--compiler</c> names, or null when it names none.</summary>
	public static JavaVersion? OfCompiler(string name)
	{
		if (name.Equals("javac", StringComparison.OrdinalIgnoreCase)) return Default;
		foreach (var version in All)
		{
			if (name.Equals("javac-" + version.Release, StringComparison.OrdinalIgnoreCase)) return version;
		}
		return null;
	}

	/// <summary>
	/// The major version of the class files: 45 for Java 1.1, one more with each release since (52 for
	/// Java 8, 61 for Java 17). A JVM refuses a class file of a version above its own.
	/// </summary>
	public int ClassFileVersion => Release + 44;

	/// <summary>
	/// The class file says what the variables and the operand stack hold at every jump target (the
	/// StackMapTable, Java 6), and the JVM only checks it. A JVM for older class files finds that out itself
	/// and reads no such table.
	/// </summary>
	public bool HasStackMapFrames => Release >= 6;

	public override string ToString() => "Java " + Release;

	/// <summary>
	/// The release of the Java that printed <paramref name="output"/> for <c>java -version</c>, or null when
	/// the text names none. Java 8 and older call themselves 1.8 and so on.
	/// </summary>
	public static JavaVersion? OfRuntime(string output)
	{
		var match = VersionText().Match(output);
		if (!match.Success) return null;
		int first = int.Parse(match.Groups[1].Value);
		if (first == 1 && match.Groups[2].Success) return new JavaVersion(int.Parse(match.Groups[2].Value));
		return new JavaVersion(first);
	}

	[GeneratedRegex("version \"(\\d+)(?:\\.(\\d+))?")]
	private static partial Regex VersionText();
}
