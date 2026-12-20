namespace IL2X.Core.Toolchains;

/// <summary>
/// The environment of a Visual Studio developer command prompt, captured once per process. Every emitter
/// that builds with a tool of Visual Studio (cl, the Clang of its LLVM toolset) finds the installation and
/// the headers and libraries of Windows through it.
/// </summary>
public sealed class VisualStudioEnvironment
{
	private static readonly Lazy<VisualStudioEnvironment?> current = new(Capture);

	private VisualStudioEnvironment(string installationPath, Dictionary<string, string> variables)
	{
		InstallationPath = installationPath;
		Variables = variables;
	}

	/// <summary>The newest Visual Studio installation with the C++ tools, or null when there is none.</summary>
	public static VisualStudioEnvironment? Current => current.Value;

	public string InstallationPath { get; }
	public IReadOnlyDictionary<string, string> Variables { get; }

	public string? Path => Variables.TryGetValue("PATH", out string? value) ? value : null;

	/// <summary>
	/// A tool of the LLVM toolset of the installation (the component 'C++ Clang tools for Windows'), such as
	/// clang or llvm-ar; null when the component is not installed.
	/// </summary>
	public string? FindLlvmTool(string name)
	{
		string file = System.IO.Path.Combine(InstallationPath, "VC", "Tools", "Llvm", "x64", "bin", name + ".exe");
		return File.Exists(file) ? file : null;
	}

	private static VisualStudioEnvironment? Capture()
	{
		if (!OperatingSystem.IsWindows()) return null;

		string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
		string vswhere = System.IO.Path.Combine(programFiles, "Microsoft Visual Studio", "Installer", "vswhere.exe");
		if (!File.Exists(vswhere)) return null;

		string? installationPath = RunAndRead(vswhere,
			"-latest -prerelease -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath")
			?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
		if (string.IsNullOrEmpty(installationPath)) return null;

		string script = System.IO.Path.Combine(installationPath, "VC", "Auxiliary", "Build", "vcvars64.bat");
		if (!File.Exists(script)) return null;

		// run the setup script and dump the environment it leaves behind
		string? dump = RunAndRead(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", "/d /s /c \"\"" + script + "\" >nul 2>&1 && set\"");
		if (dump == null) return null;

		var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string line in dump.Split('\n'))
		{
			int separator = line.IndexOf('=');
			if (separator > 0) variables[line[..separator]] = line[(separator + 1)..].TrimEnd('\r');
		}
		return variables.ContainsKey("VCINSTALLDIR") || variables.ContainsKey("VCToolsInstallDir")
			? new VisualStudioEnvironment(installationPath, variables)
			: null;
	}

	private static string? RunAndRead(string fileName, string arguments)
	{
		try
		{
			using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(fileName, arguments)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true
			});
			if (process == null) return null;
			string output = process.StandardOutput.ReadToEnd();
			process.WaitForExit();
			return process.ExitCode == 0 ? output : null;
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			return null;
		}
	}
}
