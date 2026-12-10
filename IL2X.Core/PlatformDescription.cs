namespace IL2X.Core;

/// <summary>
/// OS / API floor for an emit target (<c>--platform</c>). Orthogonal to the emit backend (<c>--target</c>),
/// the C toolchain (<c>--compiler</c>), and the CPU family (<c>--arch</c>).
/// </summary>
public sealed class PlatformDescription : IEquatable<PlatformDescription>
{
	private PlatformDescription(string id, string defineSuffix, bool preferC89)
	{
		Id = id;
		DefineSuffix = defineSuffix;
		PreferC89 = preferC89;
	}

	/// <summary>Canonical id, for example <c>win-11</c>.</summary>
	public string Id { get; }

	/// <summary>Suffix for <c>IL2X_PLATFORM_*</c> (uppercase with underscores), for example <c>WIN_11</c>.</summary>
	public string DefineSuffix { get; }

	/// <summary>When true, emitters should prefer a C89 dialect; otherwise C99+ is allowed.</summary>
	public bool PreferC89 { get; }

	/// <summary>Preprocessor symbol emitters may add, e.g. <c>IL2X_PLATFORM_WIN_11</c>.</summary>
	public string Define => "IL2X_PLATFORM_" + DefineSuffix;

	public static PlatformDescription Win11 { get; } = new("win-11", "WIN_11", preferC89: false);
	public static PlatformDescription Win10 { get; } = new("win-10", "WIN_10", preferC89: false);
	public static PlatformDescription Win7 { get; } = new("win-7", "WIN_7", preferC89: false);
	public static PlatformDescription ClassicMacOs9 { get; } = new("classic_mac-os9", "CLASSIC_MAC_OS9", preferC89: true);
	public static PlatformDescription Linux { get; } = new("linux", "LINUX", preferC89: false);
	public static PlatformDescription MacOs { get; } = new("macos", "MACOS", preferC89: false);

	/// <summary>Known platforms accepted by <c>--platform</c> today.</summary>
	public static IReadOnlyList<PlatformDescription> All { get; } =
	[
		Win11, Win10, Win7, ClassicMacOs9, Linux, MacOs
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
		// Accept classic_mac_os9 / classic-mac-os9 spellings.
		if (key is "classic-mac-os9" or "classicmacos9" or "macos9" or "mac-os9") return ClassicMacOs9;
		throw new FormatException(
			$"Unknown platform '{value}' (expected win-11, win-10, win-7, classic_mac-os9, linux, or macos)");
	}

	public bool Equals(PlatformDescription? other) => other != null && Id == other.Id;
	public override bool Equals(object? obj) => Equals(obj as PlatformDescription);
	public override int GetHashCode() => Id.GetHashCode(StringComparison.Ordinal);
	public override string ToString() => Id;
}
