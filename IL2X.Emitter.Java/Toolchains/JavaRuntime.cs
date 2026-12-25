using IL2X.Core.Toolchains;

namespace IL2X.Emitter.Java.Toolchains;

/// <summary>
/// A Java on this machine: what runs the programs of the Java target. Publishing needs none, since the
/// compiler writes the class files and the jar itself; the tests need one to run what was published.
/// </summary>
public sealed class JavaRuntime
{
	private JavaRuntime(string executable, JavaVersion version, string versionText)
	{
		Executable = executable;
		Version = version;
		VersionText = versionText;
	}

	/// <summary>The <c>java</c> program.</summary>
	public string Executable { get; }

	public JavaVersion Version { get; }

	/// <summary>The first line of what <c>java -version</c> prints.</summary>
	public string VersionText { get; }

	/// <summary>Where the Java of a run is looked for when no directory is named, for the error that none was found.</summary>
	public const string Places = "the environment variable IL2X_JAVA_HOME, java on the PATH, then JAVA_HOME";

	/// <summary>
	/// The Java of a run. <paramref name="javaHome"/> is the directory of a Java installation (the one with
	/// <c>bin</c> in it) and the only place tried when given; otherwise <see cref="Places"/>. Null with the
	/// reason when there is none or it does not say which release it is.
	/// </summary>
	public static JavaRuntime? Find(string? javaHome, out string problem)
	{
		problem = "";
		string? executable;
		if (javaHome != null)
		{
			executable = InHome(javaHome);
			if (executable == null)
			{
				problem = $"No Java was found in '{javaHome}' (looked for {Path.Combine("bin", FileName)})";
				return null;
			}
		}
		else
		{
			executable = Environment.GetEnvironmentVariable("IL2X_JAVA_HOME") is { Length: > 0 } own ? InHome(own) : null;
			executable ??= ToolRunner.FindOnPath("java", Environment.GetEnvironmentVariable("PATH"));
			executable ??= Environment.GetEnvironmentVariable("JAVA_HOME") is { Length: > 0 } home ? InHome(home) : null;
			if (executable == null)
			{
				problem = $"No Java was found (looked at {Places})";
				return null;
			}
		}

		var (exitCode, output) = ToolRunner.Run(executable, "-version", Path.GetDirectoryName(executable)!);
		if (exitCode != 0 || JavaVersion.OfRuntime(output) is not { } version)
		{
			problem = $"'{executable} -version' did not say which Java it is: {output.Trim()}";
			return null;
		}
		string firstLine = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
		return new JavaRuntime(executable, version, firstLine);
	}

	private static string FileName => OperatingSystem.IsWindows() ? "java.exe" : "java";

	private static string? InHome(string home)
	{
		string candidate = Path.Combine(home, "bin", FileName);
		return File.Exists(candidate) ? candidate : null;
	}
}
