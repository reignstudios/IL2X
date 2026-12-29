using IL2X.Core.Toolchains;

namespace IL2X.Emitter.LLVM.Toolchains;

/// <summary>
/// What tells Clang to build for a processor that is not the one of this machine.
/// </summary>
/// <param name="Compile">The options of every compile, with a space before them; empty for a build for this machine.</param>
/// <param name="Link">The options of the link.</param>
/// <param name="Problem">Why this machine does not build for the processor, or null.</param>
internal sealed record LlvmCross(string Compile, string Link, string? Problem)
{
	private static readonly Dictionary<TargetArchitecture, LlvmCross> known = [];
	private static readonly LlvmCross own = new("", "", null);

	/// <summary>
	/// Windows: no other processor than the one of the machine, so far.
	///
	/// macOS: Xcode has the tools and the libraries of both processors, so the Clang is told the one that is
	/// not the machine's own ('-arch').
	///
	/// Linux: Clang generates code for every processor it was built with, and is told the one of the program
	/// ('--target'). The C library, its headers and the unwinder are those of the GCC for that processor
	/// ('riscv64-linux-gnu-gcc' on the PATH), which Clang looks for itself where they are a system root, and
	/// is told where they are when they lie next to that GCC ('/usr/riscv64-linux-gnu', as some distributions
	/// install them). A program of the LLVM target needs the unwinder for its exceptions: it is in the shared
	/// runtime of GCC, which is named with its file when it has no name the linker looks for
	/// ('libgcc_s.so.1' without 'libgcc_s.so').
	/// </summary>
	public static LlvmCross For(TargetArchitecture architecture)
	{
		if (architecture == SimdDescription.HostArchitecture) return own;
		lock (known)
		{
			if (!known.TryGetValue(architecture, out var cross)) known.Add(architecture, cross = Find(architecture));
			return cross;
		}
	}

	/// <summary>The target triple of a Linux program for a processor, as Clang and the cross compilers of GCC name it; null where the target builds none.</summary>
	private static string? LinuxTriple(TargetArchitecture architecture) => architecture switch
	{
		TargetArchitecture.X64 => "x86_64-linux-gnu",
		TargetArchitecture.Arm64 => "aarch64-linux-gnu",
		TargetArchitecture.RiscV64 => "riscv64-linux-gnu",
		_ => null
	};

	/// <summary>
	/// The target triple of a program for a platform and a processor, as a Clang that is not one of that
	/// machine is told it (<c>--target</c>); null where the target builds none. No build of IL2X names it
	/// but the cross build on Linux: a Clang compiles for its own machine, and the Clang of Xcode is told
	/// the processor alone. It is what the file with the build settings says the code is for.
	/// </summary>
	public static string? TripleOf(PlatformDescription platform, TargetArchitecture architecture) =>
		platform.IsWindows ? architecture switch
		{
			TargetArchitecture.X64 => "x86_64-pc-windows-msvc",
			TargetArchitecture.Arm64 => "aarch64-pc-windows-msvc",
			_ => null
		}
		: platform.IsMacOs ? architecture switch
		{
			TargetArchitecture.X64 => "x86_64-apple-macosx" + platform.MacDeploymentTarget,
			TargetArchitecture.Arm64 => "arm64-apple-macosx" + platform.MacDeploymentTarget,
			_ => null
		}
		: LinuxTriple(architecture);

	private static LlvmCross Find(TargetArchitecture architecture)
	{
		string name = architecture.ToString().ToLowerInvariant();
		if (OperatingSystem.IsWindows())
		{
			// the Clang of Visual Studio that the target finds is the one for the processor of this machine
			return new LlvmCross("", "", $"The LLVM target builds on Windows for the processor of the machine ({SimdDescription.HostArchitecture.ToString().ToLowerInvariant()}) only, not for {name}");
		}
		if (OperatingSystem.IsMacOS())
		{
			string? option = architecture switch
			{
				TargetArchitecture.Arm64 => " -arch arm64",
				TargetArchitecture.X64 => " -arch x86_64",
				_ => null
			};
			return option != null ? new LlvmCross(option, option, null) : new LlvmCross("", "", $"The Clang of Xcode does not build for {name}");
		}

		string? triple = LinuxTriple(architecture);
		if (triple == null) return new LlvmCross("", "", $"The LLVM target does not build for {name} on Linux");

		string needs = $"The LLVM target builds for {name} on this machine with the C library and the unwinder of the GCC for that processor: {triple}-gcc was ";
		if (ToolRunner.FindOnPath(triple + "-gcc", Environment.GetEnvironmentVariable("PATH")) is not string gcc) return new LlvmCross("", "", needs + "not found on the PATH");

		// a file the compiler does not find is printed as it was asked for
		string? Named(string file)
		{
			var (exit, text) = ToolRunner.Run(gcc, "-print-file-name=" + file, Path.GetTempPath(), null);
			text = text.Trim();
			return exit == 0 && text != file && File.Exists(text) ? Path.GetFullPath(text) : null;
		}

		if (Named("crt1.o") is not string startup) return new LlvmCross("", "", needs + "found, but it has no C library (crt1.o)");
		string target = " --target=" + triple, compile = target, link = target;
		string libraries = Path.GetDirectoryName(startup)!;
		string headers = Path.Combine(Path.GetDirectoryName(libraries)!, "include");

		// the directories of a system root are the ones Clang looks into anyway
		if (libraries.StartsWith("/usr/" + triple, StringComparison.Ordinal) && Directory.Exists(headers))
		{
			compile += " -isystem \"" + headers + "\"";
			link += " -L\"" + libraries + "\" -B\"" + libraries + "\" -Wl,-rpath-link,\"" + libraries + "\"";
		}
		if (Named("libgcc_s.so") == null)
		{
			// Clang would ask the linker for the name; the file is there for the programs that run
			if (!File.Exists(Path.Combine(libraries, "libgcc_s.so.1"))) return new LlvmCross("", "", needs + "found, but not its shared runtime with the unwinder (libgcc_s.so.1)");
			link += " --unwindlib=none -l:libgcc_s.so.1";
		}
		return new LlvmCross(compile, link, null);
	}
}
