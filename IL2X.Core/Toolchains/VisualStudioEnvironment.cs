namespace IL2X.Core.Toolchains;

/// <summary>
/// The environment of a Visual Studio developer command prompt for one processor architecture, captured once
/// per process and architecture. Every emitter that builds with a tool of Visual Studio (cl, the Clang of its
/// LLVM toolset) finds the installation and the headers and libraries of Windows through it.
/// </summary>
public sealed class VisualStudioEnvironment
{
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<TargetArchitecture, Lazy<VisualStudioEnvironment?>> environments = new();

	private VisualStudioEnvironment(string installationPath, TargetArchitecture architecture, Dictionary<string, string> variables)
	{
		InstallationPath = installationPath;
		Architecture = architecture;
		Variables = variables;
	}

	/// <summary>
	/// The newest Visual Studio installation with the C++ tools for the architecture of this machine, or null
	/// when there is none. On Windows ARM64 these are the ARM64 tools: the x64 tools run there too, emulated,
	/// and build programs for x64, which IL2X programs refuse to run as on ARM64.
	/// </summary>
	public static VisualStudioEnvironment? Current => For(SimdDescription.HostArchitecture);

	/// <summary>
	/// The newest Visual Studio installation with the C++ tools that build for an architecture, set up to
	/// build for it (the tools themselves are the ones for this machine); null when there is none.
	/// </summary>
	public static VisualStudioEnvironment? For(TargetArchitecture architecture) =>
		environments.GetOrAdd(architecture, target => new Lazy<VisualStudioEnvironment?>(() => Capture(target))).Value;

	public string InstallationPath { get; }

	/// <summary>The architecture cl, the linker and the libraries of this environment build for.</summary>
	public TargetArchitecture Architecture { get; }

	public IReadOnlyDictionary<string, string> Variables { get; }

	public string? Path => Variables.TryGetValue("PATH", out string? value) ? value : null;

	/// <summary>
	/// A tool of the LLVM toolset of the installation (the component 'C++ Clang tools for Windows'), such as
	/// clang or llvm-ar; null when the component is not installed. The tool is the one that runs on this
	/// machine without emulation where the toolset has it (it has x64 and ARM64 tools); what it builds for
	/// is an option of the tool.
	/// </summary>
	public string? FindLlvmTool(string name)
	{
		string[] folders = SimdDescription.HostArchitecture == TargetArchitecture.Arm64 ? ["ARM64", "x64"] : ["x64"];
		foreach (string folder in folders)
		{
			string file = System.IO.Path.Combine(InstallationPath, "VC", "Tools", "Llvm", folder, "bin", name + ".exe");
			if (File.Exists(file)) return file;
		}
		return null;
	}

	/// <summary>The name vcvarsall.bat and the component names of Visual Studio have for an architecture.</summary>
	private static (string Tools, string Component)? NamesOf(TargetArchitecture architecture) => architecture switch
	{
		TargetArchitecture.X64 => ("amd64", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64"),
		TargetArchitecture.X86 => ("x86", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64"),
		TargetArchitecture.Arm64 => ("arm64", "Microsoft.VisualStudio.Component.VC.Tools.ARM64"),
		TargetArchitecture.Arm => ("arm", "Microsoft.VisualStudio.Component.VC.Tools.ARM"),
		_ => null
	};

	private static VisualStudioEnvironment? Capture(TargetArchitecture architecture)
	{
		if (!OperatingSystem.IsWindows()) return null;
		if (NamesOf(architecture) is not { } target || NamesOf(SimdDescription.HostArchitecture) is not { } host) return null;

		string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
		string vswhere = System.IO.Path.Combine(programFiles, "Microsoft Visual Studio", "Installer", "vswhere.exe");
		if (!File.Exists(vswhere)) return null;

		string? installationPath = RunAndRead(vswhere,
			"-latest -prerelease -products * -requires " + target.Component + " -property installationPath")
			?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
		if (string.IsNullOrEmpty(installationPath)) return null;

		string script = System.IO.Path.Combine(installationPath, "VC", "Auxiliary", "Build", "vcvarsall.bat");
		if (!File.Exists(script)) return null;

		// the tools of this machine that build for the target: "amd64", "arm64", or "<host>_<target>" for another one
		string argument = host.Tools == target.Tools ? target.Tools : host.Tools + "_" + target.Tools;

		// run the setup script and dump the environment it leaves behind
		string? dump = RunAndRead(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", "/d /s /c \"\"" + script + "\" " + argument + " >nul 2>&1 && set\"");
		if (dump == null) return null;

		var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string line in dump.Split('\n'))
		{
			int separator = line.IndexOf('=');
			if (separator > 0) variables[line[..separator]] = line[(separator + 1)..].TrimEnd('\r');
		}
		if (!variables.ContainsKey("VCINSTALLDIR") && !variables.ContainsKey("VCToolsInstallDir")) return null;

		// the script says what it set up; when the tools for the target are not installed it sets up nothing or something else
		string expected = architecture == TargetArchitecture.X64 ? "x64" : target.Tools;
		if (variables.TryGetValue("VSCMD_ARG_TGT_ARCH", out string? setUp) && !setUp.Equals(expected, StringComparison.OrdinalIgnoreCase)) return null;
		return new VisualStudioEnvironment(installationPath, architecture, variables);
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
