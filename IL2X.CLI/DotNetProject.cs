using System.Diagnostics;
using System.Text.Json;

namespace IL2X.CLI;

/// <summary>
/// The C# build in front of a run: <c>publish</c> builds a project it is given with dotnet and compiles the
/// assembly msbuild names for it, and <c>test</c> builds the test programs the same way. <c>--configuration</c>
/// is the configuration of that build and of nothing else: what IL2X generates and compiles does not depend
/// on it. Nothing here knows a path of a machine: dotnet is the one on the PATH.
/// </summary>
internal static class DotNetProject
{
	/// <summary>The configuration of a build that names none, as in <c>dotnet publish</c>.</summary>
	public const string DefaultConfiguration = "Release";

	/// <summary>Whether <paramref name="path"/> is a project publish builds first: a C# project file.</summary>
	public static bool IsProject(string path) => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Whether <paramref name="path"/> is a file of msbuild that publish does not build: a solution, or a
	/// project that is no C# project. Such a file is no program either, and the error says what to do.
	/// </summary>
	public static bool IsOtherBuildFile(string path) => Path.GetExtension(path).ToLowerInvariant() is ".sln" or ".slnx" or ".slnf" or ".vbproj" or ".fsproj" or ".proj";

	/// <summary>
	/// The configuration dotnet is given for the value of <c>--configuration</c>: Debug and Release for those
	/// two names in any case, since a system with file names in upper and lower case has a folder for each
	/// spelling, and any other name as it is written, which is a configuration the project defines.
	/// </summary>
	public static string ConfigurationOf(string? named) => named == null ? DefaultConfiguration : named.ToLowerInvariant() switch
	{
		"debug" => "Debug",
		"release" => "Release",
		_ => named
	};

	/// <summary>The file next to the compiler that defines the symbol <c>IL2X</c> in a C# build (IL2X.targets of this project).</summary>
	private const string SymbolTargetsFileName = "IL2X.targets";

	/// <summary>
	/// What every C# build that IL2X starts is given, so that the code can tell: the symbol <c>IL2X</c> for
	/// <c>#if IL2X</c> in a file, and the property <c>IL2X</c> with the value true for a condition in a
	/// project file. The symbol is added by a file msbuild reads at the end of each project of the build
	/// (the property <c>CustomAfterMicrosoftCommonTargets</c>): a property of the command line cannot add
	/// to the symbols a project defines, it could only replace them. Both reach the projects a project
	/// references too. Null with the reason in <paramref name="problem"/> when the file is not there.
	/// </summary>
	public static string[]? SymbolArguments(out string problem)
	{
		problem = "";
		string targets = Path.Combine(AppContext.BaseDirectory, SymbolTargetsFileName);
		if (!File.Exists(targets))
		{
			problem = $"{targets} was not found: it is part of the compiler and defines the symbol IL2X for the C# build.";
			return null;
		}
		// msbuild reads a semicolon in the value of a property as the end of the value
		return ["-p:IL2X=true", "-p:CustomAfterMicrosoftCommonTargets=" + targets.Replace("%", "%25").Replace(";", "%3B")];
	}

	/// <summary>
	/// Builds <paramref name="project"/> in <paramref name="configuration"/> and returns the assembly msbuild
	/// names for it (its target path), never a path put together from folder names. Null when there is none:
	/// what dotnet said and the error are printed then, and the run ends.
	/// </summary>
	public static string? Build(string project, string configuration, bool verbose)
	{
		project = Path.GetFullPath(project);
		if (SymbolArguments(out string noSymbol) is not { } symbol)
		{
			Console.Error.WriteLine("error: " + noSymbol);
			return null;
		}
		if (Evaluate(project, configuration, null, symbol) is not { } properties) return null;

		// a project with a list of frameworks builds an assembly for each: one framework is no choice, more are
		string? framework = null;
		string[] frameworks = properties.TargetFrameworks.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		if (properties.TargetFramework.Length == 0 && frameworks.Length > 1)
		{
			Console.Error.WriteLine($"error: {project} has several target frameworks ({string.Join(", ", frameworks)}), so it builds an assembly for each and publish cannot tell which one is meant. "
				+ $"Build it for one of them (dotnet build -c {configuration} -f <framework>) and publish that assembly.");
			return null;
		}
		if (properties.TargetFramework.Length == 0 && frameworks.Length == 1)
		{
			framework = frameworks[0];
			if (Evaluate(project, configuration, framework, symbol) is not { } ofFramework) return null;
			properties = ofFramework;
		}
		if (properties.TargetPath.Length == 0)
		{
			Console.Error.WriteLine($"error: msbuild names no assembly for {project} (its TargetPath is empty): it is not a project that builds one.");
			return null;
		}

		Console.WriteLine($"Building {Path.GetFileName(project)} with dotnet ({configuration})...");
		var arguments = new List<string> { "build", project, "-nologo", "-v:quiet", "-c", configuration };
		if (framework != null) arguments.AddRange(["-f", framework]);
		arguments.AddRange(symbol);
		if (Run(Path.GetDirectoryName(project)!, arguments, out string notStarted) is not { } build)
		{
			Console.Error.WriteLine($"error: Could not run 'dotnet' to build {project}: {notStarted}");
			return null;
		}
		if (build.ExitCode != 0)
		{
			// what dotnet said is the message: an unknown configuration and an error of the C# compiler alike
			Console.Error.WriteLine(build.Output);
			Console.Error.WriteLine($"error: Building {project} with dotnet failed (dotnet {string.Join(' ', arguments.Skip(2).Prepend("build <project>").Select(argument => argument.Contains(' ') ? '"' + argument + '"' : argument))}).");
			return null;
		}
		if (verbose && build.Output.Length != 0) Console.WriteLine(build.Output);

		if (!File.Exists(properties.TargetPath))
		{
			Console.Error.WriteLine($"error: dotnet built {project}, but the assembly msbuild names for it was not written: {properties.TargetPath}");
			return null;
		}
		return properties.TargetPath;
	}

	/// <summary>
	/// Runs dotnet with <paramref name="arguments"/> and returns its exit code and what it wrote; null with
	/// the reason in <paramref name="notStarted"/> when it could not be started.
	/// </summary>
	public static (int ExitCode, string Output)? Run(string workingDirectory, IEnumerable<string> arguments, out string notStarted)
	{
		var result = RunApart(workingDirectory, arguments, out notStarted);
		return result is { } ran ? (ran.ExitCode, (ran.Output + ran.Errors).Trim()) : null;
	}

	private sealed record Properties(string TargetPath, string TargetFramework, string TargetFrameworks);

	/// <summary>What msbuild says of the project without building it; null after the error was printed.</summary>
	private static Properties? Evaluate(string project, string configuration, string? framework, string[] symbol)
	{
		var arguments = new List<string>
		{
			"msbuild", project, "-nologo", "-p:Configuration=" + configuration,
			"-getProperty:TargetPath", "-getProperty:TargetFramework", "-getProperty:TargetFrameworks"
		};
		if (framework != null) arguments.Add("-p:TargetFramework=" + framework);
		// a project may name another assembly for a build of IL2X
		arguments.AddRange(symbol);
		if (RunApart(Path.GetDirectoryName(project)!, arguments, out string notStarted) is not { } asked)
		{
			Console.Error.WriteLine($"error: Could not run 'dotnet' to build {project}: {notStarted}");
			return null;
		}
		string said = (asked.Output + asked.Errors).Trim();
		if (asked.ExitCode == 0)
		{
			try
			{
				// several properties are answered as JSON: { "Properties": { "TargetPath": "...", ... } }
				using var document = JsonDocument.Parse(asked.Output);
				var values = document.RootElement.GetProperty("Properties");
				string Value(string name) => values.TryGetProperty(name, out var value) ? (value.GetString() ?? "").Trim() : "";
				return new Properties(Value("TargetPath"), Value("TargetFramework"), Value("TargetFrameworks"));
			}
			catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
			{
				// an msbuild that does not know -getProperty (before the .NET 8 SDK) builds the project and answers nothing
			}
		}
		if (said.Length != 0) Console.Error.WriteLine(said);
		Console.Error.WriteLine($"error: dotnet could not say what {project} builds (dotnet msbuild <project> -p:Configuration={configuration} -getProperty:TargetPath; the .NET SDK has that from version 8 on).");
		return null;
	}

	private static (int ExitCode, string Output, string Errors)? RunApart(string workingDirectory, IEnumerable<string> arguments, out string notStarted)
	{
		notStarted = "";
		var startInfo = new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = workingDirectory,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		foreach (string argument in arguments) startInfo.ArgumentList.Add(argument);

		// the SDK that runs this tool must not be forced onto the child build
		startInfo.Environment.Remove("MSBuildSDKsPath");
		startInfo.Environment.Remove("MSBUILD_EXE_PATH");
		startInfo.Environment.Remove("MSBuildExtensionsPath");

		try
		{
			using var process = Process.Start(startInfo)!;
			var outputTask = process.StandardOutput.ReadToEndAsync();
			var errorTask = process.StandardError.ReadToEndAsync();
			process.WaitForExit();
			return (process.ExitCode, outputTask.Result, errorTask.Result);
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			notStarted = exception.Message;
			return null;
		}
	}
}
