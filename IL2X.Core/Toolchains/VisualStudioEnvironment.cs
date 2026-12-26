namespace IL2X.Core.Toolchains;

/// <summary>
/// The environment of a Visual Studio developer command prompt for one processor architecture, captured once
/// per process and architecture. Every emitter that builds with a tool of Visual Studio (cl, the Clang of its
/// LLVM toolset) finds the installation and the headers and libraries of Windows through it.
///
/// A machine can have several Visual Studio installations side by side, and a Windows platform is built with
/// the one of its time (<see cref="For(TargetArchitecture, PlatformDescription, out string?)"/>, a decision of
/// the owner), whose C library is made for that Windows:
///
///   platform             Visual Studio   compiler (VC\Tools\MSVC)
///   win-xp, win-vista    2017            14.1x; for win-xp its Windows XP setup
///   win-7, win-8         2019            14.2x
///   win-10, win-11       the newest on the machine
///
/// The Windows XP setup is what Visual Studio calls the platform toolset v141_xp: the compiler and the
/// libraries of Visual Studio 2017, the headers and libraries of Windows SDK 7.1A in place of those of the
/// Windows 10 SDK, the macro _USING_V110_SDK71_, and a Universal CRT of Windows 10 up to 10.0.19041.0 (a
/// program linked with a newer one imports functions Windows XP does not have: FlsAlloc,
/// InitializeCriticalSectionEx). It comes with the component 'C++ Windows XP Support for VS 2017 (v141) tools'.
///
/// This is a first choice and never a refusal: where a machine does not have the Visual Studio of a platform,
/// the newest one builds it and the build says which one is missing.
/// </summary>
public sealed class VisualStudioEnvironment
{
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<TargetArchitecture, Lazy<VisualStudioEnvironment?>> environments = new();
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<(TargetArchitecture, string), Lazy<(VisualStudioEnvironment?, string?)>> ofPlatforms = new();

	private VisualStudioEnvironment(string installationPath, TargetArchitecture architecture, Dictionary<string, string> variables)
	{
		InstallationPath = installationPath;
		Architecture = architecture;
		Variables = variables;
	}

	/// <summary>
	/// The Visual Studio a Windows platform is built with, set up to build for an architecture: the one of
	/// the table above, and where this machine does not have it, the newest one, with what is missing in
	/// <paramref name="note"/>. Null when the machine has no Visual Studio that builds for the architecture.
	/// A platform that is no Windows, and Windows 10 and 11, are built with the newest one.
	/// </summary>
	public static VisualStudioEnvironment? For(TargetArchitecture architecture, PlatformDescription platform, out string? note)
	{
		note = null;
		if (ChoiceFor(platform) == null) return For(architecture);
		var found = ofPlatforms.GetOrAdd((architecture, platform.Id), key => new Lazy<(VisualStudioEnvironment?, string?)>(() => CaptureFor(key.Item1, platform))).Value;
		note = found.Item2;
		return found.Item1;
	}

	/// <summary>The row of the table above for a platform: the name of the Visual Studio and its compilers (14.10 to 14.19), or null for the newest.</summary>
	private static (string Product, int FirstMinor, int LastMinor)? ChoiceFor(PlatformDescription platform)
	{
		if (!platform.IsWindows) return null;
		if (platform.Version < 0x0601) return ("Visual Studio 2017", 10, 19);
		if (platform.Version < 0x0A00) return ("Visual Studio 2019", 20, 29);
		return null;
	}

	/// <summary>The Universal CRT versions of the Windows XP setup: the one Visual Studio builds it with, and the newest whose programs import nothing Windows XP lacks.</summary>
	private static readonly Version xpUniversalCrtFirst = new(10, 0, 10240, 0);
	private static readonly Version xpUniversalCrtLast = new(10, 0, 19041, 0);

	private static (VisualStudioEnvironment?, string?) CaptureFor(TargetArchitecture architecture, PlatformDescription platform)
	{
		var choice = ChoiceFor(platform)!.Value;
		bool xp = platform.Version < 0x0600;
		string processor = PlatformDescription.NameOf(architecture);
		string missing = $"{platform.Id} is built with {choice.Product} (Visual C++ 14.{choice.FirstMinor / 10}x)"
			+ (xp ? " and its Windows XP setup (the component 'C++ Windows XP Support for VS 2017 (v141) tools')" : "")
			+ $", which this machine does not have for {processor}";
		(VisualStudioEnvironment?, string?) Newest(string why) => (For(architecture), For(architecture) == null ? null : why + ": the newest Visual C++ of the machine builds it, with the C library of its own time");

		if (!OperatingSystem.IsWindows() || NamesOf(architecture) is not { } target || NamesOf(SimdDescription.HostArchitecture) is not { } host) return (null, null);

		// the newest compiler of the row that has a compiler and a C library for the processor
		(string Installation, Version Tools)? best = null;
		foreach (string installation in Installations())
		{
			string tools = System.IO.Path.Combine(installation, "VC", "Tools", "MSVC");
			if (!Directory.Exists(tools) || !File.Exists(System.IO.Path.Combine(installation, "VC", "Auxiliary", "Build", "vcvarsall.bat"))) continue;
			foreach (string directory in Directory.GetDirectories(tools))
			{
				if (!Version.TryParse(System.IO.Path.GetFileName(directory), out Version? version)) continue;
				if (version.Major != 14 || version.Minor < choice.FirstMinor || version.Minor > choice.LastMinor) continue;
				if (!File.Exists(System.IO.Path.Combine(directory, "lib", processor, "libcmt.lib"))) continue;
				string bin = System.IO.Path.Combine(directory, "bin");
				if (!Directory.Exists(bin) || !Directory.GetDirectories(bin, "Host*").Any(folder => File.Exists(System.IO.Path.Combine(folder, processor, "cl.exe")))) continue;
				if (best == null || version > best.Value.Tools) best = (installation, version);
			}
		}
		if (best == null) return Newest(missing);

		string argument = host.Tools == target.Tools ? target.Tools : host.Tools + "_" + target.Tools;
		var variables = Dump(System.IO.Path.Combine(best.Value.Installation, "VC", "Auxiliary", "Build", "vcvarsall.bat"), argument + " -vcvars_ver=" + best.Value.Tools.ToString(2));
		if (variables == null || !variables.TryGetValue("VCToolsInstallDir", out string? toolsDirectory)
			|| !System.IO.Path.GetFileName(toolsDirectory.TrimEnd('\\')).Equals(best.Value.Tools.ToString(), StringComparison.OrdinalIgnoreCase))
		{
			return Newest($"{platform.Id} is built with {choice.Product}, whose setup for {processor} failed on this machine (vcvarsall.bat {argument} -vcvars_ver={best.Value.Tools.ToString(2)})");
		}

		var environment = new VisualStudioEnvironment(best.Value.Installation, architecture, variables) { Product = choice.Product };
		if (!xp) return (environment, null);

		// the Windows XP setup: the include and library directories as the platform toolset v141_xp has them
		string? sdk = WindowsSdk71A();
		string kits = WindowsKits10();
		string? universal = XpUniversalCrt(kits, processor);
		if (sdk == null || universal == null) return Newest(missing + (sdk == null ? " (Windows SDK 7.1A was not found)" : $" (no Universal CRT from {xpUniversalCrtFirst} to {xpUniversalCrtLast} was found: Windows 10 SDK 10.0.19041 has one)"));

		string toolset = toolsDirectory.TrimEnd('\\');
		variables["INCLUDE"] = string.Join(";", System.IO.Path.Combine(toolset, "include"), System.IO.Path.Combine(kits, "Include", universal, "ucrt"), System.IO.Path.Combine(sdk, "Include"));
		variables["LIB"] = string.Join(";", System.IO.Path.Combine(toolset, "lib", processor), System.IO.Path.Combine(kits, "Lib", universal, "ucrt", processor),
			architecture == TargetArchitecture.X86 ? System.IO.Path.Combine(sdk, "Lib") : System.IO.Path.Combine(sdk, "Lib", "x64"));
		// the tools of that SDK (rc.exe) are not needed; its headers say with this macro that they are the old ones
		environment.Defines = ["_USING_V110_SDK71_"];
		environment.WindowsXp = true;
		return (environment, null);
	}

	/// <summary>The directories of all Visual Studio installations of the machine, as vswhere lists them.</summary>
	private static IEnumerable<string> Installations()
	{
		string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
		string vswhere = System.IO.Path.Combine(programFiles, "Microsoft Visual Studio", "Installer", "vswhere.exe");
		if (!File.Exists(vswhere)) return [];
		return (RunAndRead(vswhere, "-all -prerelease -products * -property installationPath") ?? "")
			.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(Directory.Exists).ToArray();
	}

	/// <summary>Windows SDK 7.1A, which the Windows XP setup uses, or null.</summary>
	private static string? WindowsSdk71A()
	{
		var candidates = new List<string>();
		if (OperatingSystem.IsWindows()) candidates.AddRange(RegistryValues(@"Microsoft\Microsoft SDKs\Windows\v7.1A", "InstallationFolder"));
		candidates.Add(System.IO.Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)", "Microsoft SDKs", "Windows", "v7.1A"));
		return candidates.Select(candidate => candidate.TrimEnd('\\'))
			.FirstOrDefault(candidate => File.Exists(System.IO.Path.Combine(candidate, "Include", "Windows.h")) && File.Exists(System.IO.Path.Combine(candidate, "Lib", "Kernel32.Lib")));
	}

	/// <summary>The root of the Windows 10 and 11 SDKs, where the Universal CRT is.</summary>
	private static string WindowsKits10()
	{
		if (OperatingSystem.IsWindows())
		{
			foreach (string root in RegistryValues(@"Microsoft\Windows Kits\Installed Roots", "KitsRoot10"))
			{
				if (Directory.Exists(root)) return root.TrimEnd('\\');
			}
		}
		return System.IO.Path.Combine(Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? @"C:\Program Files (x86)", "Windows Kits", "10");
	}

	[System.Runtime.Versioning.SupportedOSPlatform("windows")]
	private static IEnumerable<string> RegistryValues(string key, string value)
	{
		foreach (string software in new[] { @"SOFTWARE\Wow6432Node\", @"SOFTWARE\" })
		{
			string? text = null;
			try
			{
				using Microsoft.Win32.RegistryKey? opened = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(software + key);
				text = opened?.GetValue(value) as string;
			}
			catch (Exception exception) when (exception is System.Security.SecurityException or UnauthorizedAccessException or IOException)
			{
				// a key that cannot be read is a key that is not there
			}
			if (!string.IsNullOrEmpty(text)) yield return text;
		}
	}

	/// <summary>The Universal CRT of the Windows XP setup: 10.0.10240.0 when it is installed, else the newest installed one up to 10.0.19041.0.</summary>
	private static string? XpUniversalCrt(string kits, string processor)
	{
		var versions = new List<Version>();
		string lib = System.IO.Path.Combine(kits, "Lib");
		if (!Directory.Exists(lib)) return null;
		foreach (string directory in Directory.GetDirectories(lib))
		{
			string name = System.IO.Path.GetFileName(directory);
			if (!Version.TryParse(name, out Version? version)) continue;
			if (!File.Exists(System.IO.Path.Combine(directory, "ucrt", processor, "libucrt.lib"))) continue;
			if (!File.Exists(System.IO.Path.Combine(kits, "Include", name, "ucrt", "stdio.h"))) continue;
			versions.Add(version);
		}
		versions.Sort();
		return (versions.Contains(xpUniversalCrtFirst) ? xpUniversalCrtFirst
			: versions.LastOrDefault(version => version >= xpUniversalCrtFirst && version <= xpUniversalCrtLast))?.ToString();
	}

	/// <summary>The Visual Studio of a platform by its name ("Visual Studio 2019"); null for the newest one of the machine.</summary>
	public string? Product { get; private init; }

	/// <summary>Preprocessor definitions the headers of this environment need (the Windows XP setup has one).</summary>
	public IReadOnlyList<string> Defines { get; private set; } = [];

	/// <summary>The Windows XP setup: Windows SDK 7.1A and an old Universal CRT in place of the Windows 10 SDK.</summary>
	public bool WindowsXp { get; private set; }

	/// <summary>
	/// The known bugs of the C compiler (cl) of this Visual Studio that change what a release build computes,
	/// one text each, for a warning of the build; the build goes on all the same (a decision of the owner).
	/// DOCS.md (Platforms) has both with the small C files that show them: Visual C++ 14.1x and 14.2x (Visual
	/// Studio 2017 and 2019, the compilers of the Windows platforms before win-10) compute a comparison with a
	/// NaN they can see wrongly, and 14.2x also copies a struct as zero that a function wrote through its
	/// address. The Clang that builds with the headers and libraries of such a Visual Studio has neither.
	/// </summary>
	public IReadOnlyList<string> KnownCompilerIssues(bool release)
	{
		if (!release || !Version.TryParse(ToolsVersion, out Version? tools) || tools.Major != 14 || tools.Minor < 10 || tools.Minor > 29) return [];
		string compiler = $"The C compiler of Visual Studio {(tools.Minor < 20 ? "2017" : "2019")} (Visual C++ {tools.ToString(2)}), which builds this program, has a known bug in release builds: ";
		const string avoided = " --compiler clang, --target llvm and a debug build do not have it (DOCS.md, Platforms).";
		var issues = new List<string> { compiler + "a comparison with a NaN that it can see when it compiles (!(x >= 1.0)) can come out wrong." + avoided };
		if (tools.Minor >= 20)
		{
			issues.Add(compiler + "a struct that is set to zero, given to a function by its address and then copied can be copied as zero (an out parameter of a struct type next to inlined code)." + avoided);
		}
		return issues;
	}

	/// <summary>The version of the compiler and its libraries (14.29.30133), as the environment names it.</summary>
	public string ToolsVersion => Variables.TryGetValue("VCToolsVersion", out string? version) ? version : "";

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

		var variables = Dump(script, argument);
		if (variables == null) return null;
		if (!variables.ContainsKey("VCINSTALLDIR") && !variables.ContainsKey("VCToolsInstallDir")) return null;

		// the script says what it set up; when the tools for the target are not installed it sets up nothing or something else
		string expected = architecture == TargetArchitecture.X64 ? "x64" : target.Tools;
		if (variables.TryGetValue("VSCMD_ARG_TGT_ARCH", out string? setUp) && !setUp.Equals(expected, StringComparison.OrdinalIgnoreCase)) return null;
		return new VisualStudioEnvironment(installationPath, architecture, variables);
	}

	/// <summary>Runs a setup script of Visual Studio and returns the environment it leaves behind, or null when it fails.</summary>
	private static Dictionary<string, string>? Dump(string script, string arguments)
	{
		string? dump = RunAndRead(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", "/d /s /c \"\"" + script + "\" " + arguments + " >nul 2>&1 && set\"");
		if (dump == null) return null;

		var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string line in dump.Split('\n'))
		{
			int separator = line.IndexOf('=');
			if (separator > 0) variables[line[..separator]] = line[(separator + 1)..].TrimEnd('\r');
		}
		return variables;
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
