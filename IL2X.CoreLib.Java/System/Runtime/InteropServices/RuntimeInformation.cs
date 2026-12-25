using IL2X.Java.Lang;

namespace System.Runtime.InteropServices
{
	/// <summary>A processor architecture. The values are those of .NET.</summary>
	public enum Architecture
	{
		X86 = 0,
		X64 = 1,
		Arm = 2,
		Arm64 = 3,
		Wasm = 4,
		S390x = 5,
		LoongArch64 = 6,
		Armv6 = 7,
		Ppc64le = 8,
		RiscV64 = 9
	}

	/// <summary>The name of an operating system. Names are compared without regard to (ASCII) case, like in .NET.</summary>
	public readonly struct OSPlatform : IEquatable<OSPlatform>
	{
		private readonly string? _name;

		private OSPlatform(string name)
		{
			_name = name;
		}

		public static OSPlatform FreeBSD { get; } = new OSPlatform("FREEBSD");
		public static OSPlatform Linux { get; } = new OSPlatform("LINUX");
		public static OSPlatform OSX { get; } = new OSPlatform("OSX");
		public static OSPlatform Windows { get; } = new OSPlatform("WINDOWS");

		internal string Name => _name ?? "";

		/// <summary>A platform with any name, for example "ANDROID" or "BROWSER".</summary>
		public static OSPlatform Create(string osPlatform)
		{
			if (osPlatform == null) throw new ArgumentNullException("osPlatform");
			if (osPlatform.Length == 0) throw new ArgumentException("Value cannot be empty.", "osPlatform");
			return new OSPlatform(osPlatform);
		}

		public bool Equals(OSPlatform other) => EqualsIgnoreCase(Name, other.Name);
		public override bool Equals(object? obj) => obj is OSPlatform other && Equals(other);

		public override int GetHashCode()
		{
			// of the upper case name, so names that are equal have the same hash code
			string name = Name;
			int hash = 5381;
			for (int i = 0; i < name.Length; ++i) hash = unchecked(hash * 33 + char.ToUpper(name[i]));
			return hash;
		}

		public override string ToString() => Name;

		public static bool operator ==(OSPlatform left, OSPlatform right) => left.Equals(right);
		public static bool operator !=(OSPlatform left, OSPlatform right) => !left.Equals(right);

		internal static bool EqualsIgnoreCase(string a, string b)
		{
			if (a.Length != b.Length) return false;
			for (int i = 0; i < a.Length; ++i)
			{
				if (char.ToUpper(a[i]) != char.ToUpper(b[i])) return false;
			}
			return true;
		}
	}

	/// <summary>
	/// What the program runs on. The Java target: a jar runs wherever a JVM does, so everything is what the
	/// JVM says about the machine it runs on, by its properties os.name, os.version and os.arch.
	///
	/// Deviations from .NET:
	/// - <see cref="OSDescription"/> is the name and the version the JVM gives.
	/// - <see cref="OSArchitecture"/> is the architecture of the JVM: a 32 bit JVM on a 64 bit system reports
	///   the 32 bit architecture.
	/// - On a system or architecture the library does not know, <see cref="IsOSPlatform"/> is false for every
	///   name and the architecture is (Architecture)(-1).
	/// </summary>
	public static class RuntimeInformation
	{
		private static string? s_osDescription;
		private static string? s_runtimeIdentifier;
		private static int s_architecture = -2;

		/// <summary>The name of the runtime: "IL2X".</summary>
		public static string FrameworkDescription => "IL2X";

		public static Architecture ProcessArchitecture => (Architecture)ArchitectureOfJvm();

		public static Architecture OSArchitecture => (Architecture)ArchitectureOfJvm();

		/// <summary>The name and the version of the operating system as the JVM gives them, for example "Windows 11 10.0".</summary>
		public static string OSDescription
		{
			get
			{
				return s_osDescription ??= ((JavaProperties.Get("os.name") ?? "Unknown") + " " + (JavaProperties.Get("os.version") ?? string.Empty)).Trim();
			}
		}

		/// <summary>The system and the processor the JVM runs on in the form of .NET, for example "win-x64" or "linux-arm64".</summary>
		public static string RuntimeIdentifier
		{
			get
			{
				return s_runtimeIdentifier ??= PlatformIdentifier(OperatingSystem.OSPlatform()) + "-" + ArchitectureIdentifier(ArchitectureOfJvm());
			}
		}

		/// <summary>
		/// Whether the program runs on the platform. Like in .NET, "OSX" and "MACOS" name the same system.
		/// </summary>
		public static bool IsOSPlatform(OSPlatform osPlatform)
		{
			string name = osPlatform.Name;
			switch (OperatingSystem.OSPlatform())
			{
				case OSInfoPlatform.Windows: return Is(name, "WINDOWS");
				case OSInfoPlatform.Linux: return Is(name, "LINUX");
				case OSInfoPlatform.OSX: return Is(name, "OSX") || Is(name, "MACOS");
				case OSInfoPlatform.FreeBSD: return Is(name, "FREEBSD");
				default: return false;
			}
		}

		/// <summary>The processor the JVM was built for, by the property os.arch: a value of <see cref="Architecture"/>, or -1.</summary>
		private static int ArchitectureOfJvm()
		{
			if (s_architecture == -2)
			{
				switch (JavaProperties.Get("os.arch") ?? string.Empty)
				{
					case "amd64": case "x86_64": s_architecture = (int)Architecture.X64; break;
					case "x86": case "i386": case "i486": case "i586": case "i686": s_architecture = (int)Architecture.X86; break;
					case "aarch64": case "arm64": s_architecture = (int)Architecture.Arm64; break;
					case "arm": case "arm32": s_architecture = (int)Architecture.Arm; break;
					case "riscv64": s_architecture = (int)Architecture.RiscV64; break;
					case "ppc64le": s_architecture = (int)Architecture.Ppc64le; break;
					case "s390x": s_architecture = (int)Architecture.S390x; break;
					case "loongarch64": s_architecture = (int)Architecture.LoongArch64; break;
					default: s_architecture = -1; break;
				}
			}
			return s_architecture;
		}

		private static bool Is(string name, string platform) => OSPlatform.EqualsIgnoreCase(name, platform);

		private static string PlatformIdentifier(int platform)
		{
			switch (platform)
			{
				case OSInfoPlatform.Windows: return "win";
				case OSInfoPlatform.Linux: return "linux";
				case OSInfoPlatform.OSX: return "osx";
				case OSInfoPlatform.FreeBSD: return "freebsd";
				case OSInfoPlatform.Browser: return "browser";
				case OSInfoPlatform.Android: return "android";
				case OSInfoPlatform.IOS: return "ios";
				case OSInfoPlatform.Unix: return "unix";
				default: return "unknown";
			}
		}

		private static string ArchitectureIdentifier(int architecture)
		{
			switch (architecture)
			{
				case (int)Architecture.X86: return "x86";
				case (int)Architecture.X64: return "x64";
				case (int)Architecture.Arm: return "arm";
				case (int)Architecture.Arm64: return "arm64";
				case (int)Architecture.Wasm: return "wasm";
				case (int)Architecture.S390x: return "s390x";
				case (int)Architecture.LoongArch64: return "loongarch64";
				case (int)Architecture.Armv6: return "armv6";
				case (int)Architecture.Ppc64le: return "ppc64le";
				case (int)Architecture.RiscV64: return "riscv64";
				default: return "unknown";
			}
		}
	}
}
