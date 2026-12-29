namespace IL2X.Core.Toolchains;

/// <summary>
/// The environment of a Visual Studio developer command prompt for one processor architecture, captured once
/// per process and architecture. Every emitter that builds with a tool of Visual Studio (cl, the Clang of its
/// LLVM toolset) finds the installation and the headers and libraries of Windows through it.
///
/// A machine can have several Visual Studio installations side by side, each with one or more Visual C++
/// compilers (VC\Tools\MSVC\14.29.30133). A Windows platform is built with the newest Visual C++ of the
/// machine that builds for that Windows (<see cref="For(TargetArchitecture, PlatformDescription, CompilerVersion?, out string?, out string?)"/>,
/// a decision of the owner), whose C library is made for it:
///
///   platform             Visual C++     Visual Studio
///   win-xp, win-vista    up to 14.1x    2017; for win-xp its Windows XP setup
///   win-7, win-8         up to 14.2x    2019
///   win-10, win-11       any            the newest on the machine
///
/// <c>--compiler msvc-14.29</c> names the Visual C++ (<see cref="CompilerVersion"/>): the newest one of the
/// machine of that version builds, and one that is newer than the platform takes is an error, as is one the
/// machine does not have.
///
/// The Windows XP setup is what Visual Studio calls the platform toolset v141_xp: the compiler and the
/// libraries of Visual Studio 2017, the headers and libraries of Windows SDK 7.1A in place of those of the
/// Windows 10 SDK, the macro _USING_V110_SDK71_, and a Universal CRT of Windows 10 up to 10.0.19041.0 (a
/// program linked with a newer one imports functions Windows XP does not have: FlsAlloc,
/// InitializeCriticalSectionEx). It comes with the component 'C++ Windows XP Support for VS 2017 (v141) tools'.
///
/// Where no version was named and a machine has no Visual C++ that is old enough for the platform, the
/// newest one builds it and the build says so: that is a first choice and never a refusal.
/// </summary>
public sealed class VisualStudioEnvironment
{
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<TargetArchitecture, Lazy<VisualStudioEnvironment?>> environments = new();
	private static readonly System.Collections.Concurrent.ConcurrentDictionary<(TargetArchitecture, string, string), Lazy<(VisualStudioEnvironment?, string?)>> ofPlatforms = new();

	private VisualStudioEnvironment(string installationPath, TargetArchitecture architecture, Dictionary<string, string> variables)
	{
		InstallationPath = installationPath;
		Architecture = architecture;
		Variables = variables;
	}

	/// <summary>
	/// The Visual Studio a Windows platform is built with when no version of Visual C++ was named, set up to
	/// build for an architecture: the newest Visual C++ of the table above. Null when the machine has no
	/// Visual Studio that builds for the platform and the architecture, with what is missing in
	/// <paramref name="problem"/> where it is a Visual C++ old enough for the platform: no newer one stands
	/// in, since its programs can need a newer Windows than the platform. A platform that is no Windows, and
	/// Windows 10 and 11, are built with the newest one.
	/// </summary>
	public static VisualStudioEnvironment? For(TargetArchitecture architecture, PlatformDescription platform, out string? problem) =>
		For(architecture, platform, null, out problem);

	/// <summary>
	/// The Visual Studio a Windows platform is built with, set up to build for an architecture with the
	/// Visual C++ <paramref name="version"/> names (<c>--compiler msvc-14.29</c>), or with the newest one for
	/// the platform when it is null. Null with the reason in <paramref name="problem"/> when the machine has
	/// no Visual C++ that builds for the platform and the architecture, of the version that was named or of
	/// any; the reason lists what the machine has.
	/// </summary>
	public static VisualStudioEnvironment? For(TargetArchitecture architecture, PlatformDescription platform, CompilerVersion? version, out string? problem)
	{
		problem = null;
		if (version == null && NewestMinorFor(platform) == null) return For(architecture);
		var found = ofPlatforms.GetOrAdd((architecture, platform.Id, version?.ToString() ?? ""),
			key => new Lazy<(VisualStudioEnvironment?, string?)>(() => CaptureFor(key.Item1, platform, version))).Value;
		problem = found.Item2;
		return found.Item1;
	}

	/// <summary>The row of the table above for a platform: the newest Visual C++ that builds for it, as the number behind "14." (19 for 14.1x), or null for any.</summary>
	private static int? NewestMinorFor(PlatformDescription platform)
	{
		if (!platform.IsWindows) return null;
		if (platform.Version < 0x0601) return 19;
		if (platform.Version < 0x0A00) return 29;
		return null;
	}

	/// <summary>The Visual Studio a Visual C++ 14 came with, by the number behind "14.".</summary>
	/// <summary>The Visual C++ a platform is built with at most, as a sentence part ("win-7 is built with Visual C++ up to 14.29 (...)"); empty for a platform any Visual C++ builds.</summary>
	public static string LimitFor(PlatformDescription platform) =>
		NewestMinorFor(platform) is { } minor ? $"{platform.Id} is built with Visual C++ up to 14.{minor} ({ProductOf(minor)})" : "";

	/// <summary>The platform is built with the Windows XP setup of Visual Studio 2017: the Windows SDK 7.1A and an older Universal CRT.</summary>
	public static bool NeedsXpSetup(PlatformDescription platform) => platform.IsWindows && platform.Version < 0x0600;

	/// <summary>
	/// The definitions the headers a platform is built with need besides those of the platform itself, which
	/// is what <see cref="Defines"/> of the environment of that platform has: the headers of the Windows XP
	/// setup say with a macro that they are the old ones. Known without a Visual Studio on the machine.
	/// </summary>
	public static IReadOnlyList<string> DefinesFor(PlatformDescription platform) => NeedsXpSetup(platform) ? ["_USING_V110_SDK71_"] : [];

	private static string ProductOf(int minor) => "Visual Studio " + (minor < 20 ? "2017" : minor < 30 ? "2019" : minor < 50 ? "2022" : "2026");

	private static bool BuildsFor(int? newestMinor, int major, int minor) => newestMinor is not { } newest || major < 14 || (major == 14 && minor <= newest);

	/// <summary>
	/// What keeps a named version of Visual C++ from building for a platform, or null: a version that is newer
	/// than the platform takes is an error wherever it is asked for, on a machine without it too.
	/// </summary>
	public static string? ProblemWith(PlatformDescription platform, CompilerVersion version)
	{
		if (NewestMinorFor(platform) is not { } newest) return null;
		// a version of one number (msvc-14) names no compiler that is too new by itself
		if (BuildsFor(newest, version.Parts[0], version.Parts.Count > 1 ? version.Parts[1] : 0)) return null;
		return $"Visual C++ {version} is too new for {platform.Id}: the platform is built with Visual C++ up to 14.{newest} ({ProductOf(newest)})";
	}

	/// <summary>The Visual C++ compilers of this machine that build for a processor, each with its installation.</summary>
	private static List<(string Installation, Version Tools)> Toolsets(string processor)
	{
		var found = new List<(string, Version)>();
		foreach (string installation in Installations())
		{
			string tools = System.IO.Path.Combine(installation, "VC", "Tools", "MSVC");
			if (!Directory.Exists(tools) || !File.Exists(System.IO.Path.Combine(installation, "VC", "Auxiliary", "Build", "vcvarsall.bat"))) continue;
			foreach (string directory in Directory.GetDirectories(tools))
			{
				if (!Version.TryParse(System.IO.Path.GetFileName(directory), out Version? version)) continue;
				if (!File.Exists(System.IO.Path.Combine(directory, "lib", processor, "libcmt.lib"))) continue;
				string bin = System.IO.Path.Combine(directory, "bin");
				if (!Directory.Exists(bin) || !Directory.GetDirectories(bin, "Host*").Any(folder => File.Exists(System.IO.Path.Combine(folder, processor, "cl.exe")))) continue;
				found.Add((installation, version));
			}
		}
		return found;
	}

	/// <summary>The Universal CRT versions of the Windows XP setup: the one Visual Studio builds it with, and the newest whose programs import nothing Windows XP lacks.</summary>
	private static readonly Version xpUniversalCrtFirst = new(10, 0, 10240, 0);
	private static readonly Version xpUniversalCrtLast = new(10, 0, 19041, 0);

	private static (VisualStudioEnvironment?, string?) CaptureFor(TargetArchitecture architecture, PlatformDescription platform, CompilerVersion? named)
	{
		int? newestMinor = NewestMinorFor(platform);
		bool xp = NeedsXpSetup(platform);
		string processor = PlatformDescription.NameOf(architecture);
		if (!OperatingSystem.IsWindows() || NamesOf(architecture) is not { } target || NamesOf(SimdDescription.HostArchitecture) is not { } host) return (null, null);

		var installed = Toolsets(processor);
		string has = installed.Count == 0 ? $"this machine has no Visual C++ for {processor}"
			: $"this machine has Visual C++ {string.Join(", ", installed.Select(toolset => toolset.Tools).Distinct().OrderByDescending(version => version))} for {processor}";
		string limit = LimitFor(platform);

		var candidates = installed;
		if (named != null)
		{
			candidates = installed.Where(toolset => named.Matches(toolset.Tools)).ToList();
			if (candidates.Count == 0) return (null, $"Visual C++ {named} (--compiler msvc-{named}) was not found: {has}");
		}
		var fitting = candidates.Where(toolset => BuildsFor(newestMinor, toolset.Tools.Major, toolset.Tools.Minor)).ToList();
		if (fitting.Count == 0)
		{
			// no newer Visual C++ stands in: the newest that can build for the platform builds it, or none
			return (null, named != null
				? $"Visual C++ {named} is too new for {platform.Id}: {limit}, and {has}"
				: $"{limit}, which was not found: {has}");
		}
		var best = fitting.MaxBy(toolset => toolset.Tools);
		string product = best.Tools.Major == 14 ? ProductOf(best.Tools.Minor) : "Visual Studio";

		string argument = host.Tools == target.Tools ? target.Tools : host.Tools + "_" + target.Tools;
		// a version of three numbers names one compiler of several of a Visual Studio; two numbers are enough for the newest of them
		string toolsOption = " -vcvars_ver=" + (named is { Parts.Count: 3 } ? best.Tools.ToString() : best.Tools.ToString(2));
		var variables = Dump(System.IO.Path.Combine(best.Installation, "VC", "Auxiliary", "Build", "vcvarsall.bat"), argument + toolsOption);
		if (variables == null || !variables.TryGetValue("VCToolsInstallDir", out string? toolsDirectory)
			|| !System.IO.Path.GetFileName(toolsDirectory.TrimEnd('\\')).Equals(best.Tools.ToString(), StringComparison.OrdinalIgnoreCase))
		{
			return (null, $"the setup of Visual C++ {best.Tools} ({product}) for {processor} failed on this machine (vcvarsall.bat {argument}{toolsOption})");
		}

		var environment = new VisualStudioEnvironment(best.Installation, architecture, variables) { Product = product };
		if (!xp) return (environment, null);

		// the Windows XP setup: the include and library directories as the platform toolset v141_xp has them
		string? sdk = WindowsSdk71A();
		string kits = WindowsKits10();
		string? universal = XpUniversalCrt(kits, processor);
		if (sdk == null || universal == null)
		{
			return (null, limit + " and its Windows XP setup (the component 'C++ Windows XP Support for VS 2017 (v141) tools'), which was not found for " + processor
				+ (sdk == null ? ": Windows SDK 7.1A is missing" : $": no Universal CRT from {xpUniversalCrtFirst} to {xpUniversalCrtLast} was found (Windows 10 SDK 10.0.19041 has one)"));
		}

		string toolset = toolsDirectory.TrimEnd('\\');
		variables["INCLUDE"] = string.Join(";", System.IO.Path.Combine(toolset, "include"), System.IO.Path.Combine(kits, "Include", universal, "ucrt"), System.IO.Path.Combine(sdk, "Include"));
		variables["LIB"] = string.Join(";", System.IO.Path.Combine(toolset, "lib", processor), System.IO.Path.Combine(kits, "Lib", universal, "ucrt", processor),
			architecture == TargetArchitecture.X86 ? System.IO.Path.Combine(sdk, "Lib") : System.IO.Path.Combine(sdk, "Lib", "x64"));
		// the tools of that SDK (rc.exe) are not needed; its headers say with this macro that they are the old ones
		environment.Defines = DefinesFor(platform);
		environment.WindowsXp = true;
		return (environment, null);
	}

	/// <summary>
	/// The file of a tool of the LLVM toolset (clang) in every Visual Studio installation that has the
	/// component, the one that runs on this machine without emulation where an installation has it.
	/// </summary>
	public static IReadOnlyList<string> LlvmToolsOfInstallations(string name)
	{
		var found = new List<string>();
		string[] folders = SimdDescription.HostArchitecture == TargetArchitecture.Arm64 ? ["ARM64", "x64"] : ["x64"];
		foreach (string installation in Installations())
		{
			foreach (string folder in folders)
			{
				string file = System.IO.Path.Combine(installation, "VC", "Tools", "Llvm", folder, "bin", name + ".exe");
				if (!File.Exists(file)) continue;
				found.Add(file);
				break;
			}
		}
		return found;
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

	/// <summary>The Visual Studio of the Visual C++ that was picked for a platform or by its version, by its name ("Visual Studio 2019"); null for the newest one of the machine.</summary>
	public string? Product { get; private init; }

	/// <summary>Preprocessor definitions the headers of this environment need (the Windows XP setup has one).</summary>
	public IReadOnlyList<string> Defines { get; private set; } = [];

	/// <summary>The Windows XP setup: Windows SDK 7.1A and an old Universal CRT in place of the Windows 10 SDK.</summary>
	public bool WindowsXp { get; private set; }

	/// <summary>
	/// The known bugs of the C compiler (cl) of this Visual Studio that change what an optimized build
	/// computes, each with the text of the warning of the build; the build goes on all the same (a decision of
	/// the owner). Which levels have each was tried with both compilers (Tests/Arithmetic and
	/// Tests/BigIntegers at /Od, /O1 and /O2): the comparison is wrong at /O1 and /O2, the copy at /O2 only.
	/// DOCS.md (Platforms) has both with the small C files that show them: Visual C++ 14.1x and 14.2x (Visual
	/// Studio 2017 and 2019, the compilers of the Windows platforms before win-10) compute a comparison with a
	/// NaN they can see wrongly, and 14.2x also copies a struct as zero that a function wrote through its
	/// address. The Clang that builds with the headers and libraries of such a Visual Studio has neither.
	/// </summary>
	public IReadOnlyList<CompilerIssue> KnownCompilerIssues(int optimizationLevel)
	{
		if (optimizationLevel == 0 || !Version.TryParse(ToolsVersion, out Version? tools) || tools.Major != 14 || tools.Minor < 10 || tools.Minor > 29) return [];
		string compiler = $"The C compiler of Visual Studio {(tools.Minor < 20 ? "2017" : "2019")} (Visual C++ {tools.ToString(2)}), which builds this program, has a known bug ";
		var issues = new List<CompilerIssue> { new("msvc-nan-comparison", compiler + "in optimized builds (--optimization-level 1 and 2): a comparison with a NaN that it can see when it compiles (!(x >= 1.0)) can come out wrong. --compiler clang, --compiler llvm and --optimization-level 0 do not have it (DOCS.md, Platforms).") };
		if (tools.Minor >= 20 && optimizationLevel >= 2)
		{
			issues.Add(new("msvc-struct-copy", compiler + "at --optimization-level 2: a struct that is set to zero, given to a function by its address and then copied can be copied as zero (an out parameter of a struct type next to inlined code). --compiler clang, --compiler llvm and --optimization-level 0 and 1 do not have it (DOCS.md, Platforms)."));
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
