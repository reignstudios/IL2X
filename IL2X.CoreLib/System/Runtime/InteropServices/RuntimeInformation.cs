using IL2X.Runtime;

namespace System.Runtime.InteropServices
{
	/// <summary>A processor architecture. The values are those of .NET; il2x_osinfo.h uses the same numbers.</summary>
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
	/// What the program runs on. Everything is what the program was compiled for: the C compiler tells it
	/// through its predefined macros (il2x_osinfo.c), nothing is asked from the system at run time.
	///
	/// Deviations from .NET:
	/// - <see cref="OSDescription"/> is only the name of the system without its version.
	/// - <see cref="OSArchitecture"/> is the architecture of the process: a 32 bit program on a 64 bit system
	///   reports the 32 bit architecture.
	/// - On a platform or architecture the runtime does not know, <see cref="IsOSPlatform"/> is false for every
	///   name and the architecture is (Architecture)(-1).
	/// </summary>
	public static class RuntimeInformation
	{
		private static string? s_osDescription;
		private static string? s_runtimeIdentifier;

		/// <summary>The name of the runtime: "IL2X".</summary>
		public static string FrameworkDescription => "IL2X";

		public static Architecture ProcessArchitecture => (Architecture)InteropNative.OSArchitecture();

		public static Architecture OSArchitecture => (Architecture)InteropNative.OSArchitecture();

		/// <summary>The name of the operating system, for example "Microsoft Windows" or "Linux".</summary>
		public static unsafe string OSDescription
		{
			get
			{
				return s_osDescription ??= string.CreateFromUtf8(InteropNative.OSDescription());
			}
		}

		/// <summary>The platform the program was built for in the form of .NET, for example "win-x64" or "linux-arm64".</summary>
		public static string RuntimeIdentifier
		{
			get
			{
				return s_runtimeIdentifier ??= PlatformIdentifier(InteropNative.OSPlatform()) + "-" + ArchitectureIdentifier(InteropNative.OSArchitecture());
			}
		}

		/// <summary>
		/// Whether the program runs on the platform. Like in .NET, Android is also Linux, "OSX" and "MACOS" name the
		/// same system, and iOS includes Mac Catalyst only by its own name.
		/// </summary>
		public static bool IsOSPlatform(OSPlatform osPlatform)
		{
			string name = osPlatform.Name;
			switch (InteropNative.OSPlatform())
			{
				case OSInfoPlatform.Windows: return Is(name, "WINDOWS");
				case OSInfoPlatform.Linux: return Is(name, "LINUX");
				case OSInfoPlatform.OSX: return Is(name, "OSX") || Is(name, "MACOS");
				case OSInfoPlatform.FreeBSD: return Is(name, "FREEBSD");
				case OSInfoPlatform.Browser: return Is(name, "BROWSER");
				case OSInfoPlatform.Android: return Is(name, "ANDROID") || Is(name, "LINUX");
				case OSInfoPlatform.IOS: return Is(name, "IOS");
				default: return false;
			}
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
