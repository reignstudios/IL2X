namespace IL2X.Core;

/// <summary>C language standards a platform can compile the generated code as.</summary>
public enum CLanguageStandard
{
	C89,
	C99
}

/// <summary>The kinds of systems a platform can be a version of.</summary>
public enum PlatformSystem
{
	Windows,
	Linux,
	MacOs,

	/// <summary>WebAssembly: a host of a C program without a processor of its own (<c>--arch none</c>).</summary>
	Wasm,

	/// <summary>asm.js in a browser: no processor.</summary>
	AsmJs,

	/// <summary>Native Client: a sandbox for code of one processor (x64).</summary>
	NaCl,

	/// <summary>Portable Native Client: no processor.</summary>
	PNaCl
}

/// <summary>
/// The system a program is built for (<c>--platform</c>): a version of Windows, of macOS or of the Linux kernel,
/// or a host without a system of its own (wasm-2.0, asmjs, nacl, pnacl). The same for every compiler
/// (<c>--compiler</c>, which also says what is generated); the processor (<c>--arch</c>) is named apart from it.
///
/// A platform is the oldest system the program runs on, and a program uses the system calls of that version:
/// what a newer system added is not looked for when the program runs. Every choice that depends on the
/// version is made when the program is compiled, from what this class says: the definitions the C files are
/// compiled with, the version the linker writes into a Windows program, the deployment target of macOS.
/// A version never refuses a compiler.
/// </summary>
public sealed class PlatformDescription : IEquatable<PlatformDescription>
{
	private static readonly TargetArchitecture[] none = [];

	private PlatformDescription(string id, PlatformSystem system, int version, TargetArchitecture[] architectures)
	{
		Id = id;
		System = system;
		Version = version;
		Architectures = architectures;
	}

	/// <summary>The name of the platform, as <c>--platform</c> takes it: <c>win-11</c>, <c>linux-standard-7</c>, <c>mac-26</c>, <c>wasm-2.0</c>.</summary>
	public string Id { get; }

	public PlatformSystem System { get; }

	/// <summary>
	/// The version the name carries: of Windows as <c>_WIN32_WINNT</c> counts it (0x0601 for Windows 7; 0x0A00
	/// for Windows 10 and 11, which differ in <see cref="WindowsBuild"/>), the major version of the Linux
	/// kernel, the major version of macOS. 0 for a hosted platform, whose version, where it has one, is part
	/// of its name only (<c>wasm-2.0</c>).
	/// </summary>
	public int Version { get; }

	/// <summary>The build of Windows a Windows 10 or 11 platform begins with (10240, 22000), 0 elsewhere.</summary>
	public int WindowsBuild { get; private init; }

	/// <summary>
	/// The processors the system exists for. Empty for a platform without a processor (wasm, asmjs, pnacl),
	/// whose <c>--arch</c> is <c>none</c>.
	/// </summary>
	public IReadOnlyList<TargetArchitecture> Architectures { get; }

	public bool HasProcessor => Architectures.Count != 0;

	public bool IsWindows => System == PlatformSystem.Windows;
	public bool IsLinux => System == PlatformSystem.Linux;
	public bool IsMacOs => System == PlatformSystem.MacOs;

	/// <summary>A host of a C program that is no system of a machine: wasm, asmjs, nacl, pnacl.</summary>
	public bool IsHosted => System is PlatformSystem.Wasm or PlatformSystem.AsmJs or PlatformSystem.NaCl or PlatformSystem.PNaCl;

	/// <summary>
	/// A program for the platform can be built as a library a host application runs (<c>--output-type library</c>),
	/// of either kind. The hosted platforms build executables only (a decision of the owner, 2026-12-28).
	/// </summary>
	public bool BuildsLibraries => !IsHosted;

	/// <summary>
	/// Whether the platform is a version of the system this machine runs. A program for a system of a machine
	/// is built on that system (its code can be generated anywhere); a hosted platform is built wherever its SDK is.
	/// </summary>
	public bool IsOfThisMachine => System switch
	{
		PlatformSystem.Windows => OperatingSystem.IsWindows(),
		PlatformSystem.Linux => OperatingSystem.IsLinux(),
		PlatformSystem.MacOs => OperatingSystem.IsMacOS(),
		_ => false
	};

	/// <summary>
	/// The name of the system without a version: <c>windows</c>, <c>linux</c>, <c>macos</c>, and the name of a
	/// hosted platform (<c>wasm</c>). The tests name the expected output of a system with it
	/// (ExpectedOutput.linux.txt), and <c>--platform</c> takes the one of a hosted platform for its newest version.
	/// </summary>
	public string SystemName => System switch
	{
		PlatformSystem.Windows => "windows",
		PlatformSystem.Linux => "linux",
		PlatformSystem.MacOs => "macos",
		PlatformSystem.Wasm => "wasm",
		_ => Id
	};

	/// <summary>Preprocessor symbol of the platform, e.g. <c>IL2X_PLATFORM_WIN_11</c>.</summary>
	public string Define => "IL2X_PLATFORM_" + Id.ToUpperInvariant().Replace('-', '_').Replace('.', '_');

	/// <summary>
	/// The C standard the generated code is compiled as. C89 on every platform today; a platform that needs
	/// a newer standard (C99) gets it here, never through a separate option.
	/// </summary>
	public CLanguageStandard CStandard => CLanguageStandard.C89;

	/// <summary>
	/// The version of Windows a program for a processor is built for, as <c>_WIN32_WINNT</c> counts it; 0 for
	/// a platform that is no Windows. Windows XP for x64 is version 5.2 (the system is Windows Server 2003),
	/// for x86 it is 5.1.
	/// </summary>
	public int WindowsVersionFor(TargetArchitecture architecture) =>
		!IsWindows ? 0 : Version == 0x0501 && architecture != TargetArchitecture.X86 ? 0x0502 : Version;

	/// <summary>
	/// The version the linker writes into a Windows program as the oldest Windows that starts it
	/// (<c>/SUBSYSTEM:CONSOLE,6.01</c>); null for a platform that is no Windows. Windows itself refuses a
	/// program on an older version.
	/// </summary>
	public string? SubsystemVersionFor(TargetArchitecture architecture)
	{
		if (!IsWindows) return null;
		int version = WindowsVersionFor(architecture);
		return (version >> 8).ToString(global::System.Globalization.CultureInfo.InvariantCulture) + "."
			+ (version & 0xFF).ToString("00", global::System.Globalization.CultureInfo.InvariantCulture);
	}

	/// <summary>The deployment target of a macOS platform (<c>11.0</c>), null elsewhere. macOS itself refuses a program on an older version.</summary>
	public string? MacDeploymentTarget => IsMacOs ? Version.ToString(global::System.Globalization.CultureInfo.InvariantCulture) + ".0" : null;

	/// <summary>
	/// The preprocessor definitions the C files of a program for a processor are compiled with: the
	/// <see cref="Define"/> of the platform and the version of the system, in the names the headers of the
	/// system read (<c>_WIN32_WINNT</c>, <c>WINVER</c>, <c>NTDDI_VERSION</c>) or in a name of IL2X
	/// (<c>IL2X_LINUX_KERNEL</c>, <c>IL2X_MACOS_VERSION</c>). The runtime chooses its system calls by them.
	/// </summary>
	public IEnumerable<string> DefinesFor(TargetArchitecture architecture)
	{
		yield return Define;
		if (IsWindows)
		{
			int version = WindowsVersionFor(architecture);
			string text = "0x" + version.ToString("X4", global::System.Globalization.CultureInfo.InvariantCulture);
			yield return "_WIN32_WINNT=" + text;
			yield return "WINVER=" + text;
			// the last digits are the update of Windows 10 the headers count from (0x0A00000B: Windows 11)
			yield return "NTDDI_VERSION=" + text + (WindowsBuild >= 22000 ? "000B" : "0000");
		}
		else if (IsLinux) yield return "IL2X_LINUX_KERNEL=" + Version.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
		else if (IsMacOs) yield return "IL2X_MACOS_VERSION=" + Version.ToString(global::System.Globalization.CultureInfo.InvariantCulture);
	}

	private static readonly TargetArchitecture[] pc = [TargetArchitecture.X64, TargetArchitecture.X86];
	private static readonly TargetArchitecture[] linux = [TargetArchitecture.X64, TargetArchitecture.X86, TargetArchitecture.Arm64, TargetArchitecture.Arm, TargetArchitecture.RiscV64];
	private static readonly TargetArchitecture[] mac = [TargetArchitecture.X64, TargetArchitecture.Arm64];

	public static PlatformDescription WinXp { get; } = new("win-xp", PlatformSystem.Windows, 0x0501, pc);
	public static PlatformDescription WinVista { get; } = new("win-vista", PlatformSystem.Windows, 0x0600, pc);
	public static PlatformDescription Win7 { get; } = new("win-7", PlatformSystem.Windows, 0x0601, pc);
	public static PlatformDescription Win8 { get; } = new("win-8", PlatformSystem.Windows, 0x0602, pc);
	public static PlatformDescription Win10 { get; } = new("win-10", PlatformSystem.Windows, 0x0A00, [TargetArchitecture.X64, TargetArchitecture.X86, TargetArchitecture.Arm64, TargetArchitecture.Arm]) { WindowsBuild = 10240 };
	public static PlatformDescription Win11 { get; } = new("win-11", PlatformSystem.Windows, 0x0A00, [TargetArchitecture.X64, TargetArchitecture.Arm64]) { WindowsBuild = 22000 };

	/// <summary>Linux by the major version of its kernel. A platform is added when a test machine has the kernel.</summary>
	public static PlatformDescription LinuxStandard6 { get; } = new("linux-standard-6", PlatformSystem.Linux, 6, linux);
	public static PlatformDescription LinuxStandard7 { get; } = new("linux-standard-7", PlatformSystem.Linux, 7, linux);

	/// <summary>macOS by its version. Apple went from 15 to 26; 26 is the last for Intel Macs.</summary>
	public static PlatformDescription MacOs11 { get; } = new("mac-11", PlatformSystem.MacOs, 11, mac);
	public static PlatformDescription MacOs12 { get; } = new("mac-12", PlatformSystem.MacOs, 12, mac);
	public static PlatformDescription MacOs13 { get; } = new("mac-13", PlatformSystem.MacOs, 13, mac);
	public static PlatformDescription MacOs14 { get; } = new("mac-14", PlatformSystem.MacOs, 14, mac);
	public static PlatformDescription MacOs15 { get; } = new("mac-15", PlatformSystem.MacOs, 15, mac);
	public static PlatformDescription MacOs26 { get; } = new("mac-26", PlatformSystem.MacOs, 26, mac);
	public static PlatformDescription MacOs27 { get; } = new("mac-27", PlatformSystem.MacOs, 27, [TargetArchitecture.Arm64]);

	/// <summary>WebAssembly by the version of its specification (2.0: what the Emscripten of the platform writes).</summary>
	public static PlatformDescription Wasm { get; } = new("wasm-2.0", PlatformSystem.Wasm, 0, none);
	public static PlatformDescription AsmJs { get; } = new("asmjs", PlatformSystem.AsmJs, 0, none);
	public static PlatformDescription NaCl { get; } = new("nacl", PlatformSystem.NaCl, 0, [TargetArchitecture.X64]);
	public static PlatformDescription PNaCl { get; } = new("pnacl", PlatformSystem.PNaCl, 0, none);

	/// <summary>The platforms <c>--platform</c> takes, those of a system from the oldest to the newest.</summary>
	public static IReadOnlyList<PlatformDescription> All { get; } =
	[
		WinXp, WinVista, Win7, Win8, Win10, Win11,
		LinuxStandard6, LinuxStandard7,
		MacOs11, MacOs12, MacOs13, MacOs14, MacOs15, MacOs26, MacOs27,
		Wasm, AsmJs, NaCl, PNaCl
	];

	/// <summary>The value of <c>--platform</c> that stands for the system of this machine, and the default of the option.</summary>
	public const string AutoName = "auto";

	/// <summary>The names of all platforms, for messages.</summary>
	public static string Names => string.Join(", ", All.Select(platform => platform.Id));

	/// <summary>The processors of the platform by the names of <c>--arch</c>, for messages; <c>none</c> for a platform without one.</summary>
	public string ArchitectureNames => HasProcessor ? string.Join(", ", Architectures.Select(NameOf)) : "none";

	/// <summary>The name <c>--arch</c> has for a processor.</summary>
	public static string NameOf(TargetArchitecture architecture) => architecture switch
	{
		TargetArchitecture.RiscV64 => "riscv64",
		_ => architecture.ToString().ToLowerInvariant()
	};

	/// <summary>
	/// The version of the system of this machine, in the numbers the platforms of the system count in:
	/// Windows as (<c>_WIN32_WINNT</c>, build), Linux and macOS as (major version, 0). Null on any other system.
	/// </summary>
	private static (PlatformSystem System, int Version, int Build)? ThisMachine
	{
		get
		{
			var version = Environment.OSVersion.Version;
			if (OperatingSystem.IsWindows()) return (PlatformSystem.Windows, (version.Major << 8) | (version.Minor & 0xFF), version.Build);
			// .NET reports the version of the kernel on Linux and the version of the system on macOS
			if (OperatingSystem.IsLinux()) return (PlatformSystem.Linux, version.Major, 0);
			if (OperatingSystem.IsMacOS()) return (PlatformSystem.MacOs, version.Major, 0);
			return null;
		}
	}

	/// <summary>
	/// The platform of <c>--platform auto</c>: the newest platform of the system of this machine that is not
	/// newer than that system and exists for the processor. Null with what is missing in
	/// <paramref name="problem"/> when this machine has none: a system IL2X has no platforms for, one older
	/// than all of them, or a processor none of them has.
	/// </summary>
	public static PlatformDescription? Auto(TargetArchitecture architecture, out string problem)
	{
		problem = "";
		const string nameIt = "Name the platform with --platform";
		if (ThisMachine is not { } machine)
		{
			problem = $"the platform cannot be told from this machine (--platform auto): IL2X has no platform for its system. {nameIt} (one of {Names}).";
			return null;
		}

		PlatformDescription? found = null;
		bool anyOfSystem = false;
		foreach (var platform in All)
		{
			if (platform.System != machine.System) continue;
			if (platform.Version > machine.Version || (platform.Version == machine.Version && platform.WindowsBuild > machine.Build)) continue;
			anyOfSystem = true;
			if (platform.Architectures.Contains(architecture)) found = platform;
		}
		if (found != null) return found;

		string system = machine.System switch
		{
			PlatformSystem.Windows => "Windows " + (machine.Version >> 8) + "." + (machine.Version & 0xFF),
			PlatformSystem.Linux => "a Linux kernel " + machine.Version,
			_ => "macOS " + machine.Version
		};
		problem = anyOfSystem
			? $"the platform cannot be told from this machine (--platform auto): no platform up to {system} is one for {NameOf(architecture)}. {nameIt}."
			: $"the platform cannot be told from this machine (--platform auto): this machine has {system}, which is older than every platform of its system. {nameIt} (one of {Names}).";
		return null;
	}

	/// <summary>
	/// The platform a description has before one is named: the one of <c>--platform auto</c> for the processor
	/// of this machine, and where this machine has none, the newest Linux. The commands of the compiler ask
	/// <see cref="Auto"/> themselves and report what is missing.
	/// </summary>
	public static PlatformDescription HostDefault { get; } = Auto(SimdDescription.HostArchitecture, out _) ?? LinuxStandard7;

	/// <summary>
	/// The platform of a name. A hosted platform that has versions can be named without one (<c>wasm</c>) and
	/// is then the newest of them, as a compiler named without its version is the newest one.
	/// <c>auto</c> is none of them: see <see cref="Auto"/>.
	/// </summary>
	public static PlatformDescription Parse(string value)
	{
		string key = value.Trim();
		foreach (var platform in All)
		{
			if (platform.Id.Equals(key, StringComparison.OrdinalIgnoreCase)) return platform;
		}
		if (All.LastOrDefault(platform => platform.IsHosted && platform.SystemName.Equals(key, StringComparison.OrdinalIgnoreCase)) is { } newest) return newest;
		throw new FormatException($"Unknown platform '{value}' (expected {AutoName} or one of {Names})");
	}

	/// <summary>
	/// What keeps a program for this platform from being one for a processor (<c>--arch</c>), or null when
	/// there is nothing: a platform and a processor that do not exist together are an error, whatever the target.
	/// </summary>
	public string? ProblemWith(TargetArchitecture architecture) =>
		!HasProcessor || Architectures.Contains(architecture) ? null
			: $"There is no {Id} for {NameOf(architecture)}: the processors of the platform are {ArchitectureNames} (--arch)";

	/// <summary>
	/// What keeps a program for this platform from being written as <paramref name="output"/>
	/// (<c>--output-type</c>, <c>--output-library</c>), or null when there is nothing: a library of either
	/// kind, for a platform that builds none (<see cref="BuildsLibraries"/>). The code of a library is
	/// written for such a platform all the same (<paramref name="sourceOnly"/>, <c>--output-type
	/// library-source</c>), in the static form: a host application of the platform is compiled and linked
	/// with it, and nothing there loads a library when it runs.
	/// </summary>
	public string? ProblemWith(OutputKind output, bool sourceOnly = false) =>
		output == OutputKind.Executable || BuildsLibraries ? null
			: sourceOnly ? output == OutputKind.StaticLibrary ? null
				: $"--output-library dynamic is not for the platform {Id}: the source code of a library for a hosted platform ({string.Join(", ", All.Where(platform => platform.IsHosted).Select(platform => platform.SystemName).Distinct())}) is the static form, which a host application is compiled and linked with, also without --output-library"
			: $"--output-type library is not for the platform {Id}: the hosted platforms ({string.Join(", ", All.Where(platform => platform.IsHosted).Select(platform => platform.SystemName).Distinct())}) build executables only. A library is for Windows, Linux and macOS (the C compilers and --compiler llvm) and for the Java target (--compiler javac). For a hosted platform the source code of a library can be written: --output-type library-source";

	public bool Equals(PlatformDescription? other) => other != null && Id == other.Id;
	public override bool Equals(object? obj) => Equals(obj as PlatformDescription);
	public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);
	public override string ToString() => Id;
}
