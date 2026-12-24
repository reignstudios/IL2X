namespace IL2X.Core;

/// <summary>C language standards a platform can compile the generated code as.</summary>
public enum CLanguageStandard
{
	C89,
	C99
}

/// <summary>
/// OS / API floor for an emit target (<c>--platform</c>). Orthogonal to the emit backend (<c>--target</c>),
/// the C toolchain (<c>--compiler</c>), and the CPU family (<c>--arch</c>). Every platform-dependent choice of
/// the desktop C path is made here: the C standard and the OS API floor macros.
/// </summary>
public sealed class PlatformDescription : IEquatable<PlatformDescription>
{
	private PlatformDescription(string id, string defineSuffix, string? windowsVersion, int? javaRelease = null)
	{
		Id = id;
		DefineSuffix = defineSuffix;
		WindowsVersion = windowsVersion;
		JavaRelease = javaRelease;
	}

	/// <summary>Canonical id, for example <c>win-11</c>.</summary>
	public string Id { get; }

	/// <summary>Suffix for <c>IL2X_PLATFORM_*</c> (uppercase with underscores), for example <c>WIN_11</c>.</summary>
	public string DefineSuffix { get; }

	/// <summary>Preprocessor symbol of the platform, e.g. <c>IL2X_PLATFORM_WIN_11</c>.</summary>
	public string Define => "IL2X_PLATFORM_" + DefineSuffix;

	/// <summary>
	/// The Windows API floor (<c>_WIN32_WINNT</c> / <c>WINVER</c>) of a Windows platform, null elsewhere. Windows 11
	/// has no value of its own and shares Windows 10's.
	/// </summary>
	public string? WindowsVersion { get; }

	/// <summary>
	/// The release of Java of a Java platform (17 for <c>javase-17</c>), null elsewhere. A program for such a
	/// platform runs on the JVM of that release and of every newer one, on any system and processor, so the
	/// platform names no system. Only the Java target compiles for it, and for nothing else.
	/// </summary>
	public int? JavaRelease { get; }

	/// <summary>
	/// The C standard the generated code is compiled as. C89 on every platform today; a platform that needs
	/// a newer standard (C99) gets it here, never through a separate option.
	/// </summary>
	public CLanguageStandard CStandard => CLanguageStandard.C89;

	/// <summary>Preprocessor definitions of the platform: its <see cref="Define"/> and its OS API floor.</summary>
	public IEnumerable<string> Defines
	{
		get
		{
			yield return Define;
			if (WindowsVersion != null)
			{
				yield return "_WIN32_WINNT=" + WindowsVersion;
				yield return "WINVER=" + WindowsVersion;
			}
		}
	}

	public static PlatformDescription Win11 { get; } = new("win-11", "WIN_11", windowsVersion: "0x0A00");
	public static PlatformDescription Win10 { get; } = new("win-10", "WIN_10", windowsVersion: "0x0A00");
	public static PlatformDescription Win7 { get; } = new("win-7", "WIN_7", windowsVersion: "0x0601");
	public static PlatformDescription Linux { get; } = new("linux", "LINUX", windowsVersion: null);
	public static PlatformDescription MacOs { get; } = new("macos", "MACOS", windowsVersion: null);
	public static PlatformDescription JavaSe17 { get; } = new("javase-17", "JAVASE_17", windowsVersion: null, javaRelease: 17);

	/// <summary>Known platforms accepted by <c>--platform</c> today.</summary>
	public static IReadOnlyList<PlatformDescription> All { get; } =
	[
		Win11, Win10, Win7, Linux, MacOs, JavaSe17
	];

	/// <summary>
	/// Host OS floor when <c>--platform</c> is omitted. Windows uses the OS version
	/// (≥10.0.22000 → win-11, else win-10 on modern NT; older → win-7). Other OSes map to
	/// <see cref="Linux"/> / <see cref="MacOs"/>; unknown hosts default to <see cref="Linux"/>.
	/// </summary>
	public static PlatformDescription HostDefault
	{
		get
		{
			if (OperatingSystem.IsWindows())
			{
				var version = Environment.OSVersion.Version;
				// Windows 11 is still reported as 10.0 with build ≥ 22000.
				if (version.Major > 10 || (version.Major == 10 && version.Build >= 22000)) return Win11;
				if (version.Major == 10) return Win10;
				return Win7;
			}
			if (OperatingSystem.IsMacOS()) return MacOs;
			if (OperatingSystem.IsLinux()) return Linux;
			return Linux;
		}
	}

	public static PlatformDescription Parse(string value)
	{
		string key = value.Trim().ToLowerInvariant().Replace('_', '-');
		foreach (var platform in All)
		{
			if (platform.Id.Equals(key, StringComparison.OrdinalIgnoreCase)) return platform;
			if (platform.Id.Replace('_', '-').Equals(key, StringComparison.OrdinalIgnoreCase)) return platform;
		}
		throw new FormatException(
			$"Unknown platform '{value}' (expected win-11, win-10, win-7, linux, macos, or javase-17)");
	}

	public bool Equals(PlatformDescription? other) => other != null && Id == other.Id;
	public override bool Equals(object? obj) => Equals(obj as PlatformDescription);
	public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);
	public override string ToString() => Id;
}
