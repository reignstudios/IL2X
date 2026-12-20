using IL2X.Runtime;

namespace System
{
	/// <summary>The kinds of operating systems <see cref="OperatingSystem.Platform"/> tells apart.</summary>
	public enum PlatformID
	{
		Win32S = 0,
		Win32Windows = 1,
		Win32NT = 2,
		WinCE = 3,
		Unix = 4,
		Xbox = 5,
		MacOSX = 6,
		Other = 7
	}

	/// <summary>
	/// An operating system and its version, and questions about the system the program runs on.
	/// Which system that is was decided when the C code was compiled (see RuntimeInformation); only the
	/// version is asked from the system.
	/// </summary>
	public sealed class OperatingSystem : ICloneable
	{
		private readonly PlatformID _platform;
		private readonly Version _version;
		private string? _versionString;

		public OperatingSystem(PlatformID platform, Version version)
		{
			if (platform < PlatformID.Win32S || platform > PlatformID.Other) throw new ArgumentOutOfRangeException("platform");
			if (version == null) throw new ArgumentNullException("version");
			_platform = platform;
			_version = version;
		}

		public PlatformID Platform => _platform;

		public Version Version => _version;

		/// <summary>Always empty: service packs are not looked up.</summary>
		public string ServicePack => string.Empty;

		/// <summary>The name of the kind of system and its version, for example "Microsoft Windows NT 10.0.19045.0" or "Unix 6.8.0.45".</summary>
		public string VersionString
		{
			get
			{
				if (_versionString == null)
				{
					string name;
					switch (_platform)
					{
						case PlatformID.Win32S: name = "Microsoft Win32S "; break;
						case PlatformID.Win32Windows: name = _version.Major > 4 || (_version.Major == 4 && _version.Minor > 0) ? "Microsoft Windows 98 " : "Microsoft Windows 95 "; break;
						case PlatformID.Win32NT: name = "Microsoft Windows NT "; break;
						case PlatformID.WinCE: name = "Microsoft Windows CE "; break;
						case PlatformID.Unix: name = "Unix "; break;
						case PlatformID.Xbox: name = "Xbox "; break;
						case PlatformID.MacOSX: name = "Mac OS X "; break;
						default: name = "Other "; break;
					}
					_versionString = name + _version.ToString();
				}
				return _versionString;
			}
		}

		public object Clone() => new OperatingSystem(_platform, _version);

		public override string ToString() => VersionString;

		// ---- the system the program runs on ----

		private static OperatingSystem? s_current;

		/// <summary>What <see cref="Environment.OSVersion"/> returns.</summary>
		internal static unsafe OperatingSystem Current
		{
			get
			{
				if (s_current == null)
				{
					int* parts = stackalloc int[4];
					InteropNative.OSVersion(parts);
					PlatformID platform = InteropNative.OSPlatform() == OSInfoPlatform.Windows ? PlatformID.Win32NT
						: InteropNative.OSPlatform() == OSInfoPlatform.Unknown ? PlatformID.Other
						: PlatformID.Unix;
					s_current = new OperatingSystem(platform, new Version(parts[0], parts[1], parts[2], parts[3]));
				}
				return s_current;
			}
		}

		/// <summary>Whether the program runs on the named system: "windows", "linux", "macos" and so on, in any case.</summary>
		public static bool IsOSPlatform(string platform)
		{
			if (platform == null) throw new ArgumentNullException("platform");
			int current = InteropNative.OSPlatform();
			if (platform.Equals("WINDOWS", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.Windows;
			if (platform.Equals("LINUX", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.Linux;
			if (platform.Equals("OSX", StringComparison.OrdinalIgnoreCase) || platform.Equals("MACOS", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.OSX;
			if (platform.Equals("FREEBSD", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.FreeBSD;
			if (platform.Equals("BROWSER", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.Browser;
			if (platform.Equals("ANDROID", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.Android;
			if (platform.Equals("IOS", StringComparison.OrdinalIgnoreCase)) return current == OSInfoPlatform.IOS;
			return false;
		}

		public static bool IsWindows() => InteropNative.OSPlatform() == OSInfoPlatform.Windows;

		public static bool IsLinux() => InteropNative.OSPlatform() == OSInfoPlatform.Linux;

		public static bool IsMacOS() => InteropNative.OSPlatform() == OSInfoPlatform.OSX;

		public static bool IsFreeBSD() => InteropNative.OSPlatform() == OSInfoPlatform.FreeBSD;

		public static bool IsAndroid() => InteropNative.OSPlatform() == OSInfoPlatform.Android;

		public static bool IsIOS() => InteropNative.OSPlatform() == OSInfoPlatform.IOS;

		public static bool IsBrowser() => InteropNative.OSPlatform() == OSInfoPlatform.Browser;

		/// <summary>Always false: IL2X does not tell these systems apart from the ones they are built on.</summary>
		public static bool IsMacCatalyst() => false;

		/// <summary>Always false, see <see cref="IsMacCatalyst"/>.</summary>
		public static bool IsTvOS() => false;

		/// <summary>Always false, see <see cref="IsMacCatalyst"/>.</summary>
		public static bool IsWatchOS() => false;

		/// <summary>Always false, see <see cref="IsMacCatalyst"/>.</summary>
		public static bool IsWasi() => false;

		/// <summary>Whether the program runs on the named system in this version or a later one.</summary>
		public static bool IsOSPlatformVersionAtLeast(string platform, int major, int minor = 0, int build = 0, int revision = 0)
		{
			return IsOSPlatform(platform) && IsVersionAtLeast(major, minor, build, revision);
		}

		public static bool IsWindowsVersionAtLeast(int major, int minor = 0, int build = 0, int revision = 0)
		{
			return IsWindows() && IsVersionAtLeast(major, minor, build, revision);
		}

		private static bool IsVersionAtLeast(int major, int minor, int build, int revision)
		{
			Version current = Current.Version;
			if (current.Major != major) return current.Major > major;
			if (current.Minor != minor) return current.Minor > minor;
			if (current.Build != build) return current.Build > build;
			return current.Revision >= revision;
		}
	}
}
