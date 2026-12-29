using System.Text;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.C.Toolchains;

/// <summary>
/// Clang and GCC, which share their command line. Generated code is compiled with -std=c89 -pedantic,
/// which makes these compilers the check that the output really is C89.
///
/// Both build for another processor than the one of this machine where the system has what that takes
/// (<c>--arch</c>). Clang is one compiler for every processor and is told which one: <c>-arch</c> on macOS,
/// whose SDK has the libraries of both of its processors, and <c>--target</c> elsewhere, where the libraries
/// of the other processor have to be installed. A GCC builds for one processor, so the GCC for another one is
/// another program, found by the name its packages give it (<c>riscv64-linux-gnu-gcc</c>).
/// </summary>
internal sealed class GnuToolchain : CToolchain
{
	private readonly CCompiler compiler;
	private readonly CToolLocations? tools;
	private string? executable;
	private bool located;

	/// <summary>Why <see cref="Locate"/> found no compiler of the version that was named, with the versions the machine has; null when that is not the reason.</summary>
	private string? noSuchVersion;

	public GnuToolchain(CCompiler compiler, CToolLocations? tools = null)
	{
		this.compiler = compiler;
		this.tools = tools;
	}

	public override CCompiler Compiler => compiler;

	private string? Locate()
	{
		if (located) return executable;
		located = true;

		string name = compiler == CCompiler.Clang ? "clang" : CrossGccName ?? "gcc";

		// --gcc, --clang: the compiler that was named with its file is the only one tried
		string? file = null;
		bool byFile = false;
		if ((compiler == CCompiler.Gcc ? tools?.Gcc : tools?.Clang) is string given)
		{
			file = File.Exists(given) ? Path.GetFullPath(given) : null;
			byFile = true;
		}
		else
		{
			// Explicit override: IL2X_GCC / IL2X_CLANG, then CC when it names this tool.
			string? fromEnv = Environment.GetEnvironmentVariable(compiler == CCompiler.Clang ? "IL2X_CLANG" : "IL2X_GCC");
			string? cc = Environment.GetEnvironmentVariable("CC");
			if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv))
			{
				file = fromEnv;
				byFile = true;
			}
			else if (!string.IsNullOrWhiteSpace(cc)
				&& Path.GetFileNameWithoutExtension(cc).Equals(name, StringComparison.OrdinalIgnoreCase)
				&& File.Exists(cc))
			{
				file = cc;
				byFile = true;
			}
		}

		// On Windows the Clang is the one Microsoft provides: an optional component of Visual Studio. No other
		// one is looked for, so a Clang that happens to be on PATH (MSYS2, a stand-alone LLVM) is never picked
		// up; it is used when it is named, with --clang or one of the variables above.
		bool ofVisualStudio = compiler == CCompiler.Clang && OperatingSystem.IsWindows();
		// a GCC for another processor is not looked for on other systems: only Linux has packages of them under one name
		bool noCrossGcc = compiler == CCompiler.Gcc && IsCross && CrossGccName == null;

		if (CompilerVersion == null)
		{
			executable = byFile ? file
				: ofVisualStudio ? VisualStudioEnvironment.For(Architecture)?.FindLlvmTool("clang")
				: noCrossGcc ? null
				// the newest of what the PATH has as gcc or gcc-<version> (clang, clang-<version>)
				: InstalledCompilers.NewestOnPath(name, candidate => compiler == CCompiler.Gcc ? InstalledCompilers.VersionOfGcc(candidate) : InstalledCompilers.VersionOfClang(candidate));
			return executable;
		}

		// a version was named (--compiler clang-22): the newest compiler of that version among those of the
		// machine, which on Windows are the Clangs of all its Visual Studio installations and elsewhere what
		// the PATH has under the name of the compiler, with or without a version behind it (gcc, gcc-14)
		IEnumerable<string> files = byFile ? (file != null ? [file] : [])
			: ofVisualStudio ? VisualStudioEnvironment.LlvmToolsOfInstallations("clang")
			: noCrossGcc ? []
			: InstalledCompilers.OnPath(name);
		var installed = new List<InstalledCompiler>();
		foreach (string candidate in files)
		{
			if ((compiler == CCompiler.Gcc ? InstalledCompilers.VersionOfGcc(candidate) : InstalledCompilers.VersionOfClang(candidate)) is { } version)
				installed.Add(new InstalledCompiler(candidate, version));
		}
		executable = InstalledCompilers.Newest(installed, CompilerVersion)?.Path;
		if (executable == null && (file != null || !byFile) && !noCrossGcc)
		{
			string label = compiler == CCompiler.Gcc ? "GCC" : "Clang";
			string where = byFile ? $"the {name} that was named ({file}) is {label} {InstalledCompilers.Versions(installed)}"
				: ofVisualStudio ? $"the Visual Studio installations of this machine have {label} {InstalledCompilers.Versions(installed)}"
				: $"the PATH has {label} {InstalledCompilers.Versions(installed)} ({name}, {name}-<version>)";
			noSuchVersion = $"{label} {CompilerVersion} (--compiler {(compiler == CCompiler.Gcc ? "gcc" : "clang")}-{CompilerVersion}) was not found: {where}";
		}
		return executable;
	}

	/// <summary>
	/// The name of the bug of GCC 15 and 16 for x64 in a loop over vectors of ints (<see cref="CompilerIssue.Name"/>).
	/// </summary>
	public const string VectorLoopOfX64 = "gcc-x64-vector-loop";

	/// <summary>
	/// The confirmed bugs of GCC and Clang that a build can meet (DOCS.md has each with the versions it was
	/// seen with; none is worked around). The compiler is asked for its version only when the build is of
	/// a kind that has one. The levels are the ones each bug was seen at when the levels 0 and 1 were added:
	/// GCC 16.2 for x64 counts wrongly at -O2 and at no other level, GCC 16.2 for RISC-V is right at -O0 and
	/// -O1 (Vectors, Unaligned and Numerics on the SpacemiT X60), and Clang 22.1.3 computes sveorv as 0 at
	/// -O1 and -O2 (Tests/Sve on the Cortex-A720).
	/// </summary>
	public override IReadOnlyList<CompilerIssue> KnownIssues(SimdDescription simd, int optimizationLevel)
	{
		bool gcc = compiler == CCompiler.Gcc;
		// GCC 15 and 16 for x64 count wrongly in one kind of loop over vectors of ints below SSE4.1, at -O2 (Tests/Vectors)
		bool loopOfX64 = gcc && optimizationLevel == 2 && Architecture == TargetArchitecture.X64 && !simd.IsSupported(InstructionSet.Sse41);
		// GCC 14 to 16 for RISC-V with the vector extension: unaligned reads of vectors, and vfmadd in spite of -ffp-contract=off
		bool vectorsOfRisc = gcc && optimizationLevel >= 2 && simd.IsSupported(InstructionSet.RiscVVector);
		// SVE: GCC 12 folds svwhilele of two constants wrongly (at every level), LLVM 22 computes sveorv as 0 (from -O1 up)
		bool optimized = optimizationLevel >= 1;
		bool sve = simd.IsSupported(InstructionSet.ArmSve) && (gcc || optimized);
		if (!loopOfX64 && !vectorsOfRisc && !sve) return [];

		if (Locate() is not { } tool) return [];
		string version = Run(tool, gcc ? "-dumpfullversion" : "-dumpversion", Directory.GetCurrentDirectory(), null).Output.Trim();
		if (!Version.TryParse(version, out Version? parsed)) return [];

		var issues = new List<CompilerIssue>();
		if (gcc)
		{
			string name = $"GCC {version}, which builds this program,";
			if (loopOfX64 && parsed.Major is 15 or 16)
			{
				issues.Add(new(VectorLoopOfX64, $"{name} has a known bug for x64 at --optimization-level 2 below SSE4.1: a loop over Vector<int> or Vector512<int> values can count wrongly. --compiler clang, --simd-level x86-64-v2 or higher and the optimization levels 0, 1 and 3 do not have it (DOCS.md, C target options)."));
			}
			if (vectorsOfRisc && parsed.Major is >= 14 and <= 16)
			{
				const string avoided = " --compiler clang, --compiler llvm and --optimization-level 0 and 1 do not have it (DOCS.md, --simd-level levels).";
				issues.Add(new("gcc-riscv-unaligned-vectors", $"{name} has a known bug for RISC-V at --optimization-level 2 and 3 with the vector extension: it reads and writes a vector at an address that is no multiple of 8 with an instruction that needs an aligned one, and the program can end with a bus error there.{avoided}"));
				issues.Add(new("gcc-riscv-fused-multiply", $"{name} has a known bug for RISC-V at --optimization-level 2 and 3 with the vector extension: it joins a multiplication and an addition of float or double vectors into one instruction, so a result can differ from .NET in its last bit.{avoided}"));
			}
			if (sve && parsed.Major == 12)
			{
				issues.Add(new("gcc-sve-whilele", $"{name} has a known bug with SVE: a mask of Sve.CreateWhileLessThanOrEqualMask* whose two numbers are constants is computed wrongly where the counter passes the largest number of its type. --compiler clang and --compiler llvm do not have it (DOCS.md, --simd-extension)."));
			}
		}
		else if (sve && optimized && parsed.Major == 22)
		{
			issues.Add(new("clang-sve-eorv", $"Clang {version}, which builds this program, has a known bug in optimized builds (--optimization-level 1 and higher) with SVE: the XOR of all elements of a vector (Sve.XorAcross) can come out as 0. Clang 15 and 23 and --optimization-level 0 do not have it (DOCS.md, --simd-extension)."));
		}
		return issues;
	}

	/// <summary>
	/// On Windows, Clang uses the headers and libraries of Visual Studio, those of the processor it builds for
	/// and of the Visual C++ of the platform. The Clang itself is the newest one of the machine, or the newest
	/// of the version that was named. <paramref name="problem"/> says what is missing where the machine has
	/// no Visual C++ that builds for the platform.
	/// </summary>
	private VisualStudioEnvironment? VisualStudio(out string? problem)
	{
		problem = null;
		return compiler == CCompiler.Clang && OperatingSystem.IsWindows() ? VisualStudioEnvironment.For(Architecture, Platform, out problem) : null;
	}

	private IReadOnlyDictionary<string, string>? ToolEnvironment => VisualStudio(out _)?.Variables;

	protected override string ToolsKey => VisualStudio(out _)?.ToolsVersion ?? "";

	/// <summary>
	/// The definitions the headers of the Visual Studio of the platform need, which Clang builds with on
	/// Windows. A toolchain that only describes takes them from the platform, without a Visual Studio.
	/// </summary>
	private IEnumerable<string> VisualStudioDefines => compiler != CCompiler.Clang || !ForWindows ? []
		: Describes ? VisualStudioEnvironment.DefinesFor(Platform) : VisualStudio(out _)?.Defines ?? [];

	/// <summary>The definitions of the platform, and on Windows those the headers of its Visual Studio need.</summary>
	private IEnumerable<string> SystemDefines => PlatformDefines.Concat(VisualStudioDefines);

	/// <summary>
	/// What makes the program one for the version of the system the platform names, with a leading space:
	/// on macOS the oldest version it runs on, which Clang gives the headers and the linker writes into the
	/// program, so that an older macOS refuses to start it. On Windows the linker gets its part
	/// (<see cref="WindowsSubsystem"/>), and Linux has nothing of the kind: the runtime checks the kernel
	/// when the program starts.
	/// </summary>
	private string PlatformOptions => Platform.IsMacOs && ForMacOs ? " -mmacosx-version-min=" + Platform.MacDeploymentTarget : "";

	/// <summary>The Windows the program file is for, as the linker of Visual Studio takes it.</summary>
	private string WindowsSubsystem => Platform.IsWindows && ForWindows && compiler == CCompiler.Clang
		? " -Xlinker /SUBSYSTEM:CONSOLE," + Platform.SubsystemVersionFor(Architecture) : "";

	/// <summary>The name Linux distributions give the tools that build for a processor (<c>&lt;name&gt;-gcc</c>, <c>&lt;name&gt;-ar</c>).</summary>
	private string? LinuxTriple => Architecture switch
	{
		TargetArchitecture.X64 => "x86_64-linux-gnu",
		TargetArchitecture.X86 => "i686-linux-gnu",
		TargetArchitecture.Arm64 => "aarch64-linux-gnu",
		TargetArchitecture.Arm => "arm-linux-gnueabihf",
		TargetArchitecture.RiscV64 => "riscv64-linux-gnu",
		_ => null
	};

	/// <summary>The GCC that builds for another processor on Linux; null when the build is for this machine or the system is not Linux.</summary>
	private string? CrossGccName => compiler == CCompiler.Gcc && IsCross && OperatingSystem.IsLinux() && LinuxTriple is string triple ? triple + "-gcc" : null;

	/// <summary>
	/// What tells Clang the processor to build for, with a leading space; empty for GCC, which builds for one,
	/// and for a Clang that builds for this machine. On Windows the Clang of Visual Studio is told always,
	/// except on x64 for x64: its x64 and ARM64 programs each build for their own processor when nothing is said.
	/// </summary>
	private string TargetOptions => TargetOptionsFor(IsCross);

	/// <summary><see cref="TargetOptions"/> of a Clang whose machine has the processor of the program, or another one (<paramref name="cross"/>).</summary>
	private string TargetOptionsFor(bool cross)
	{
		if (compiler != CCompiler.Clang) return "";
		if (ForWindows)
		{
			if (!cross && Architecture == TargetArchitecture.X64) return "";
			return Architecture switch
			{
				TargetArchitecture.X64 => " --target=x86_64-pc-windows-msvc",
				TargetArchitecture.X86 => " --target=i686-pc-windows-msvc",
				TargetArchitecture.Arm64 => " --target=aarch64-pc-windows-msvc",
				TargetArchitecture.Arm => " --target=thumbv7-pc-windows-msvc",
				_ => ""
			};
		}
		if (!cross) return "";
		if (ForMacOs)
		{
			return Architecture switch
			{
				TargetArchitecture.X64 => " -arch x86_64",
				TargetArchitecture.Arm64 => " -arch arm64",
				_ => ""
			};
		}
		return LinuxTriple is string triple ? " --target=" + triple : "";
	}

	private (string Compile, string Link)? crossLibraries;

	/// <summary>
	/// A Clang on Linux that builds for another processor needs the C library and the GCC runtime of that
	/// processor. Where a distribution keeps them in the form of a system root, Clang finds them by itself.
	/// Where they are the files of the cross GCC (<c>/usr/&lt;triple&gt;/include</c> and <c>lib</c> on Fedora),
	/// that GCC says where they are and Clang is told: the headers for compiling, and for linking the
	/// libraries, the startup files and where the linker finds the libraries the C library needs itself.
	/// Without the shared GCC runtime to link against (<c>libgcc_s.so</c>), Clang leaves the unwinder out,
	/// which C code does not use. Empty when there is no such GCC, and for every other build.
	/// </summary>
	private (string Compile, string Link) CrossLibraries
	{
		get
		{
			if (crossLibraries is { } known) return known;
			var found = ("", "");
			if (compiler == CCompiler.Clang && IsCross && OperatingSystem.IsLinux() && LinuxTriple is string triple
				&& FindOnPath(triple + "-gcc", Environment.GetEnvironmentVariable("PATH")) is string gcc)
			{
				var (exit, startup) = Run(gcc, "-print-file-name=crt1.o", Path.GetTempPath());
				startup = startup.Trim();
				// a file the compiler does not find is printed as it was asked for
				if (exit == 0 && startup != "crt1.o" && File.Exists(startup))
				{
					string libraries = Path.GetFullPath(Path.GetDirectoryName(startup)!);
					string headers = Path.Combine(Path.GetDirectoryName(libraries)!, "include");
					// the directories of a system root are the ones Clang looks into anyway
					if (libraries.StartsWith("/usr/" + triple, StringComparison.Ordinal) && Directory.Exists(headers))
					{
						var (runtimeExit, runtime) = Run(gcc, "-print-file-name=libgcc_s.so", Path.GetTempPath());
						bool sharedRuntime = runtimeExit == 0 && runtime.Trim() != "libgcc_s.so";
						found = (" -isystem \"" + headers + "\"",
							" -L\"" + libraries + "\" -B\"" + libraries + "\" -Wl,-rpath-link,\"" + libraries + "\"" + (sharedRuntime ? "" : " --unwindlib=none"));
					}
				}
			}
			crossLibraries = found;
			return found;
		}
	}

	/// <summary>Whether this compiler can be told to build for <see cref="CToolchain.Architecture"/> on this system at all.</summary>
	private bool KnowsArchitecture =>
		!IsCross
		|| (compiler == CCompiler.Gcc ? CrossGccName != null || tools?.Gcc != null
			: OperatingSystem.IsWindows() ? Architecture is TargetArchitecture.X64 or TargetArchitecture.X86 or TargetArchitecture.Arm64 or TargetArchitecture.Arm
			: OperatingSystem.IsMacOS() ? Architecture is TargetArchitecture.X64 or TargetArchitecture.Arm64
			: LinuxTriple != null);

	/// <summary>
	/// A GCC whose own rules link a library for atomic operations where it is needed (GCC 16) fails every link
	/// when that library was not installed with it, which is how some distributions package the GCC for another
	/// processor. Such a GCC is told not to: the runtime uses no operation the processors IL2X builds for lack.
	/// </summary>
	private string AtomicLibraryOption(string tool)
	{
		if (compiler != CCompiler.Gcc || !IsCross) return "";
		var (specsExit, specs) = Run(tool, "-dumpspecs", Path.GetTempPath());
		if (specsExit != 0 || !specs.Contains("fno-link-libatomic", StringComparison.Ordinal)) return "";
		foreach (string file in new[] { "libatomic_asneeded.so", "libatomic_asneeded.a" })
		{
			var (exit, found) = Run(tool, "-print-file-name=" + file, Path.GetTempPath());
			// a file the compiler does not find is printed as it was asked for
			if (exit == 0 && found.Trim() != file) return "";
		}
		return " -fno-link-libatomic";
	}

	public override bool IsAvailable(out string problem)
	{
		string architecture = Architecture.ToString().ToLowerInvariant();
		VisualStudio(out string? noVisualStudio);
		problem = !KnowsArchitecture
				? compiler == CCompiler.Gcc
					? $"a gcc for {architecture} is only looked for on Linux; build for it on a machine of that architecture, or name the compiler for it with --gcc <file>"
					: $"clang is not driven for {architecture} on this system"
			// Clang builds with the headers and libraries of the Visual C++ of the platform
			: Locate() != null ? noVisualStudio ?? ""
			: noSuchVersion != null ? noSuchVersion
			: CrossGccName is string crossGcc && tools?.Gcc == null
				? $"'{crossGcc}', the gcc for {architecture}, was not found (install it, pass --gcc <file>, or set IL2X_GCC)"
			: compiler == CCompiler.Clang && OperatingSystem.IsWindows() && IsCross && VisualStudioEnvironment.For(Architecture) == null
				? $"Visual Studio with the C++ build tools for {Architecture.ToString().ToUpperInvariant()} was not found"
			: compiler == CCompiler.Clang && tools?.Clang is string givenClang ? $"the clang given with --clang was not found: {givenClang}"
			: compiler == CCompiler.Clang && OperatingSystem.IsWindows()
				? "the Clang of Visual Studio was not found (install its component 'C++ Clang tools for Windows'; another Clang is only used when it is named: pass --clang <file> or set IL2X_CLANG)"
			: compiler == CCompiler.Clang ? "'clang' was not found (pass --clang <file>, set IL2X_CLANG, or put clang on PATH)"
			: tools?.Gcc is string given ? $"the gcc given with --gcc was not found: {given}"
			: "'gcc' was not found (pass --gcc <file>, set IL2X_GCC, or put gcc on PATH)";
		return problem.Length == 0;
	}

	public override CBuildResult Build(CBuildRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		string tool = Locate()!;
		var environment = VisualStudio(out _)?.Variables;
		var output = new StringBuilder();
		var objects = new List<string>();
		var thirdPartyObjects = new List<(string Name, List<string> Objects)>();
		var programObjects = new List<string>();

		var (optimization, common, threadOption, libraryCode) = CompileParts(request);
		bool dynamicLibrary = request.Output == OutputKind.DynamicLibrary;

		string objectExtension = ".o";

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);

		// ---- third party ----
		foreach (var thirdParty in request.ThirdParty)
		{
			var defines = thirdParty.DefinesFor(compiler).Concat(SystemDefines).ToList();
			string settings = optimization + libraryCode;
			string? directory = GetThirdPartyObjects(thirdParty, settings, objectExtension, out string thirdPartyOutput, cache =>
			{
				string responseFile = WriteResponseFile(Path.Combine(cache, "sources.rsp"), thirdParty.Sources);
				string arguments = ThirdPartyOptions(thirdParty, optimization, common, threadOption)
					+ Options(thirdParty.IncludeDirectoriesFor(compiler), defines) + " @\"" + responseFile + "\"";
				var (exitCode, text) = Run(tool, arguments, cache, environment);
				return new CBuildResult(exitCode == 0, null, text);
			});
			output.Append(thirdPartyOutput);
			if (directory == null) return new CBuildResult(false, null, output.ToString());
			thirdPartyObjects.Add((thirdParty.Name, thirdParty.Sources.Select(source => Path.Combine(directory, Path.GetFileNameWithoutExtension(source) + objectExtension)).ToList()));
			objects.AddRange(thirdPartyObjects[^1].Objects);
		}

		// ---- generated code: one compiler process per batch of files, batches in parallel ----
		{
			string options = GeneratedCodeOptions(request, optimization, common, threadOption)
				+ Options(request.IncludeDirectories, request.Defines.Concat(VisualStudioDefines)) + SystemIncludeOptions(request);
			int batchCount = Math.Clamp(Environment.ProcessorCount, 1, Math.Max(1, request.Sources.Count));
			var batches = Enumerable.Range(0, batchCount)
				.Select(batch => request.Sources.Where((_, index) => index % batchCount == batch).ToList())
				.ToList();
			var results = new (int ExitCode, string Output)[batchCount];

			Parallel.For(0, batchCount, batch =>
			{
				string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources" + batch + ".rsp"), batches[batch]);
				results[batch] = Run(tool, options + " @\"" + responseFile + "\"", request.ObjectDirectory, environment);
			});

			foreach (var result in results) output.Append(result.Output);
			if (results.Any(result => result.ExitCode != 0)) return new CBuildResult(false, null, output.ToString());
			programObjects.AddRange(request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + objectExtension)));
			objects.AddRange(programObjects);
		}

		// ---- a static library: the object files in an archive, in place of the link ----
		if (request.Output == OutputKind.StaticLibrary)
		{
			string? archiver = FindArchiver(tool, out string noArchiver);
			if (archiver == null) return new CBuildResult(false, null, output.Append(noArchiver).ToString());

			// third party code is a library of its own next to it, which the host is linked with as well
			var hostLibraries = new List<string>();
			foreach (var (name, members) in thirdPartyObjects)
			{
				string thirdPartyLibrary = Path.Combine(request.OutputDirectory, StaticLibraryFileName(name));
				var (thirdPartyExit, thirdPartyText) = Archive(archiver, thirdPartyLibrary, members, request.ObjectDirectory, environment);
				output.Append(thirdPartyText);
				if (thirdPartyExit != 0) return new CBuildResult(false, null, output.ToString());
				hostLibraries.Add(thirdPartyLibrary);
			}

			string library = Path.Combine(request.OutputDirectory, OutputFileName(request));
			var (exitCode, text) = Archive(archiver, library, programObjects, request.ObjectDirectory, environment);
			output.Append(text);

			hostLibraries.AddRange(HostLibraries(request, threadOption));
			return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString()) { HostLibraries = hostLibraries };
		}

		// ---- link ----
		{
			// A dynamic library is linked like an executable, with all it needs, so a host links nothing but it.
			string fileName = OutputFileName(request);
			string executablePath = Path.Combine(request.OutputDirectory, fileName);
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			string arguments = "@\"" + responseFile + "\" -o \"" + executablePath + "\"" + LinkOptions(request, fileName, threadOption, tool);
			var (exitCode, text) = Run(tool, arguments, request.ObjectDirectory, environment);
			output.Append(text);

			// the linker of Visual Studio writes the import library of a DLL next to it, under its name
			string? importLibrary = dynamicLibrary && ForWindows && exitCode == 0 ? Path.ChangeExtension(executablePath, ".lib") : null;
			if (importLibrary != null) DeleteExportFile(importLibrary);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? executablePath : null, output.ToString()) { ImportLibrary = importLibrary };
		}
	}

	/// <summary>
	/// What makes the link one of a dynamic library, with a leading space, and gives the library the name a
	/// host that was linked with it looks for when it runs.
	/// <list type="bullet">
	/// <item>Linux: the name is the file name (the soname), which the host finds in a directory of its run path
	/// or of the system. A name the library does not define itself is an error of this link and not of the
	/// start of the host (<c>-z defs</c>), and the names of the static libraries that are linked in
	/// (<c>--native-library</c>) stay inside (<c>--exclude-libs</c>), as the names of the program do.</item>
	/// <item>macOS: the name is <c>@rpath/</c> and the file name, so the host says with its run paths where the
	/// library is.</item>
	/// <item>Windows: the name of a DLL is its file name anyway.</item>
	/// </list>
	/// </summary>
	private string DynamicLibraryOptions(string fileName) =>
		ForMacOs ? " -dynamiclib -install_name \"@rpath/" + fileName + "\""
		: ForWindows ? " -shared"
		: " -shared \"-Wl,-soname," + fileName + "\" -Wl,-z,defs -Wl,--exclude-libs,ALL";

	public override IEnumerable<string> DescribedDefines(CBuildRequest request) => VisualStudioDefines;

	public override void Describe(CBuildRequest request, BuildSettingsFile file)
	{
		string name = compiler == CCompiler.Clang ? "clang" : "gcc";
		var (optimization, common, threadOption, _) = CompileParts(request);
		string fileName = OutputFileName(request);

		file.Section("Build with " + name);
		file.Line("Compile each C file (several in one command work too; the object files are <file>.o):");
		file.Item(name + " " + BuildSettingsFile.Flags(GeneratedCodeOptions(request, optimization, common, threadOption)
			+ Options(request.IncludeDirectories, request.Defines.Concat(VisualStudioDefines)) + SystemIncludeOptions(request)) + " <file>.c");
		foreach (var thirdParty in request.ThirdParty)
		{
			file.Line($"Compile the third party code {thirdParty.Name}, which is not held to the checks of the code above:");
			file.Item(name + " " + BuildSettingsFile.Flags(ThirdPartyOptions(thirdParty, optimization, common, threadOption)
				+ Options(thirdParty.IncludeDirectoriesFor(compiler), thirdParty.DefinesFor(compiler).Concat(SystemDefines))) + " " + string.Join(' ', thirdParty.Sources));
		}

		if (request.Output == OutputKind.StaticLibrary)
		{
			// Windows has no ar of its own: there the archiver is the llvm-ar beside the Clang
			string archiver = ForWindows ? "llvm-ar" : "ar";
			file.Line(ForWindows ? "Collect the object files of the C files in the library (llvm-ar is beside the Clang):"
				: "Collect the object files of the C files in the library (IL2X takes llvm-ar where the compiler has one beside it, else ar):");
			file.Item(archiver + " rcs " + fileName + " <object files>");
			var hostLibraries = new List<string>();
			foreach (var thirdParty in request.ThirdParty)
			{
				string library = ForWindows ? thirdParty.Name + ".lib" : "lib" + thirdParty.Name + ".a";
				file.Line($"The object files of {thirdParty.Name} are a library of their own:");
				file.Item(archiver + " rcs " + library + " <object files of " + thirdParty.Name + ">");
				hostLibraries.Add(library);
			}
			hostLibraries.AddRange(HostLibraries(request, threadOption));
			file.Line(hostLibraries.Count == 0 ? "A host application links the library and nothing more for it." : "A host application links the library and, behind it:");
			if (hostLibraries.Count != 0) file.Item(string.Join(' ', hostLibraries));
		}
		else
		{
			file.Line((request.ThirdParty.Count != 0 ? "Link all object files, those of the third party code too, to the " : "Link the object files to the ")
				+ (request.Output == OutputKind.DynamicLibrary ? "library:" : "program:"));
			file.Item(name + " <object files> -o " + fileName + " " + BuildSettingsFile.Flags(LinkOptions(request, fileName, threadOption, null)));
			if (request.Output == OutputKind.DynamicLibrary)
			{
				file.Line(ForWindows
					? "The linker writes the import library " + request.Name + ".lib next to the DLL: a host application links that and nothing more, and has the DLL next to itself when it runs."
					: "A host application links the library and nothing more for it, and finds it when it runs by a run path (-Wl,-rpath) or where the system looks for libraries.");
			}
		}

		file.Line("What a build of IL2X takes from the machine it runs on:");
		if (compiler == CCompiler.Clang && ForWindows)
		{
			string limit = VisualStudioEnvironment.LimitFor(Platform);
			file.Item("The Clang is the one of Visual Studio (its component 'C++ Clang tools for Windows'), run in the environment of vcvarsall.bat, with the headers and libraries of "
				+ (limit.Length != 0 ? "a Visual C++ the platform takes: " + limit + "." : "the newest Visual C++ of the machine."));
			if (VisualStudioEnvironment.NeedsXpSetup(Platform))
				file.Item("For this platform that is the Windows XP setup of Visual Studio 2017: the Windows SDK 7.1A and a Universal CRT up to 10.0.19041 as the include and library directories.");
		}
		else if (ForWindows) file.Item("Nothing: GCC is not a compiler IL2X builds with on Windows.");
		else
		{
			file.Item(compiler == CCompiler.Clang
				? "The compiler is the newest clang or clang-<n> on the PATH (macOS: the Clang of Xcode), or the one named with --clang."
				: "The compiler is the newest gcc or gcc-<n> on the PATH, or the one named with --gcc.");
		}
		string otherProcessor = TargetOptionsFor(cross: true);
		if (compiler == CCompiler.Clang && otherProcessor != TargetOptionsFor(cross: false))
		{
			file.Item("A Clang on a machine with another processor is told the processor, when it compiles and when it links:" + otherProcessor
				+ (ForLinux ? " (and where the libraries of that processor are those of its GCC and no system root, the folders that GCC names: -isystem, -L, -B, -Wl,-rpath-link)" : ""));
		}
		if (compiler == CCompiler.Gcc && ForLinux && LinuxTriple is string triple)
		{
			file.Item("On a machine with another processor the compiler is " + triple + "-gcc and the archiver " + triple + "-ar; such a GCC gets -fno-link-libatomic where it links libatomic by itself and that library is not installed.");
		}
	}

	// ---- the options of a build, which Build runs and Describe writes down ----

	/// <summary>
	/// The parts the options of every compile are put together of: how far the code is optimized, what all
	/// files are compiled with, the option of POSIX threads (given to the files and the link of a program
	/// with threads) and, already part of the second, what the code of a dynamic library is compiled with.
	/// The first three have a space in front of each option but the first.
	/// </summary>
	private (string Optimization, string Common, string ThreadOption, string LibraryCode) CompileParts(CBuildRequest request)
	{
		string optimization = (request.OptimizationLevel >= 1 ? "-O" + request.OptimizationLevel + " -DNDEBUG" : "-O0") + (request.DebugInformation ? " -g" : "");

		// Managed code may reinterpret memory through pointers of another type, which C compilers are allowed
		// to assume never happens unless told otherwise.
		string common = TargetOptions + PlatformOptions + CrossLibraries.Compile + " -fno-strict-aliasing";
		// Diagnostic / experiment hook (Vectors GCC probe, etc.): space-separated flags from the environment.
		// It belongs to the machine and the run, so a description of a build has none.
		string? extraCFlags = Describes ? null : Environment.GetEnvironmentVariable("IL2X_EXTRA_CFLAGS");
		if (!string.IsNullOrWhiteSpace(extraCFlags)) common += " " + extraCFlags.Trim();

		// GCC only, shadow-stack PortableGC: disable interprocedural register allocation across dense
		// same-TU il2x_gc_retain_reset barriers (Vectors Clamp). Not needed for conservative roots
		// (no retain_reset call density from shadow frames). Clang rejects this flag.
		bool conservativeGc = request.Defines.Any(d => d == "IL2X_GC_CONSERVATIVE" || d.StartsWith("IL2X_GC_CONSERVATIVE=", StringComparison.Ordinal));
		if (compiler == CCompiler.Gcc && !conservativeGc) common += " -fno-ipa-ra";

		// A multiplication followed by an addition stays two operations that are each rounded, like in .NET. On
		// processors with a combined instruction (ARM64, x86 with FMA) the compilers would use it otherwise,
		// and floating point results would differ from those of other targets in the last bit.
		common += " -ffp-contract=off";

		// POSIX threads are an option of the compiler and the linker
		string threadOption = ForWindows ? "" : " -pthread";

		// When targeting the Microsoft ABI, Clang gives volatile accesses atomic semantics like cl does. For the
		// volatile structs of methods with exception handling that means calls to __atomic_load/__atomic_store,
		// which no library provides there. Only the ISO C meaning of volatile is needed.
		if (compiler == CCompiler.Clang && ForWindows) common += " -fno-ms-volatile";

		// A dynamic library shows a host only what the generated code marks for it (the functions of
		// il2x_library.h), and on Linux its code has to run at whatever address it is loaded at; on macOS all
		// code does. On Windows a library exports what is marked and nothing else anyway. Third party code is
		// compiled the same way, so its object files are other ones than those of an executable.
		bool dynamicLibrary = request.Output == OutputKind.DynamicLibrary;
		string libraryCode = !dynamicLibrary || ForWindows ? "" : " -fvisibility=hidden" + (ForLinux ? " -fPIC" : "");
		common += libraryCode;
		return (optimization, common, threadOption, libraryCode);
	}

	/// <summary>What the generated code and the runtime are compiled with, up to the include directories and the definitions.</summary>
	private string GeneratedCodeOptions(CBuildRequest request, string optimization, string common, string threadOption)
	{
		string standard = request.CStandard == CLanguageStandard.C99 ? "c99" : "c89";
		return "-c -std=" + standard + " -pedantic -Wall " + optimization + common + SimdOptions(request.Simd, compiler, ForMacOs) + (request.Threads ? threadOption : "");
	}

	/// <summary>The headers of third party code generated code includes, as headers of the system: they are not held to the strict checks.</summary>
	private static string SystemIncludeOptions(CBuildRequest request)
	{
		string options = "";
		foreach (string directory in request.ThirdParty.SelectMany(thirdParty => thirdParty.PublicIncludeDirectories))
		{
			options += " -isystem \"" + directory.TrimEnd('\\', '/').Replace('\\', '/') + "\"";
		}
		return options;
	}

	/// <summary>What third party code is compiled with, up to its include directories and definitions.</summary>
	private static string ThirdPartyOptions(CThirdPartySources thirdParty, string optimization, string common, string threadOption) =>
		"-c -w " + optimization + common + (thirdParty.Threads ? threadOption : "");

	/// <summary>
	/// What the link is given behind the object files and the name of its output, with a leading space.
	/// <paramref name="tool"/> is the compiler, which a GCC for another processor is asked about its
	/// library for atomic operations; null when the link is only described.
	/// </summary>
	private string LinkOptions(CBuildRequest request, string fileName, string threadOption, string? tool)
	{
		// The Clang of Windows links with the linker of Visual Studio, and a library is given to that
		// linker as it is named, so that it looks the library up where it looks for libraries
		// (user32.lib), as with cl: Clang would take the name for a file and look for it itself. What
		// begins with '-' is an option of Clang (-luser32). Everywhere else the compiler gets the value.
		bool linkerNames = compiler == CCompiler.Clang && ForWindows;
		return (request.Output == OutputKind.DynamicLibrary ? DynamicLibraryOptions(fileName) : "")
			+ (request.DebugInformation ? " -g" : "")
			+ (request.Threads ? threadOption : "")
			+ string.Concat(request.Libraries.Select(library => linkerNames && !library.StartsWith('-') ? " -Xlinker \"" + library + "\"" : " \"" + library + "\""))
			+ TargetOptions + PlatformOptions + WindowsSubsystem + CrossLibraries.Link + (tool != null ? AtomicLibraryOption(tool) : "")
			+ (ForWindows ? "" : " -lm")
			// dlopen of il2x_interop.c: a library of its own before glibc 2.34, an empty one since
			+ (ForLinux ? " -ldl" : "");
	}

	/// <summary>
	/// What a host that is linked with the static library of a program links behind it, besides the libraries
	/// of third party code: what the link names for an executable.
	/// </summary>
	private List<string> HostLibraries(CBuildRequest request, string threadOption)
	{
		var hostLibraries = new List<string>();
		if (request.Threads && threadOption.Length != 0) hostLibraries.Add(threadOption.Trim());
		hostLibraries.AddRange(request.Libraries);
		if (!ForWindows) hostLibraries.Add("-lm");
		if (ForLinux) hostLibraries.Add("-ldl");
		return hostLibraries;
	}

	/// <summary>
	/// The archiver that comes with the compiler, then the one of the system; on Windows only the first,
	/// like the compiler itself is not looked for on PATH there. Null with what was looked for when there is none.
	/// </summary>
	private string? FindArchiver(string tool, out string problem)
	{
		string? archiver = FindOnPath("llvm-ar", Path.GetDirectoryName(tool))
			?? (OperatingSystem.IsWindows() ? null
				: (CrossGccName != null && LinuxTriple is string triple ? FindOnPath(triple + "-ar", Environment.GetEnvironmentVariable("PATH")) : null)
					?? FindOnPath("ar", Environment.GetEnvironmentVariable("PATH")));
		problem = archiver != null ? ""
			: OperatingSystem.IsWindows() ? $"No archiver was found (llvm-ar next to {Path.GetFileName(tool)})"
			: $"No archiver was found (llvm-ar next to {Path.GetFileName(tool)}, or ar on PATH)";
		return archiver;
	}

	public override CBuildResult BuildStaticLibrary(CStaticLibraryRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		string tool = Locate()!;
		var environment = ToolEnvironment;

		string? archiver = FindArchiver(tool, out string noArchiver);
		if (archiver == null) return new CBuildResult(false, null, noArchiver);

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);
		var output = new StringBuilder();

		string sources = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
		var (compileExit, compileText) = Run(tool, "-c -Wall -O2 -DNDEBUG" + TargetOptions + PlatformOptions + CrossLibraries.Compile + Options([], request.Defines.Concat(SystemDefines)) + " @\"" + sources + "\"", request.ObjectDirectory, environment);
		output.Append(compileText);
		if (compileExit != 0) return new CBuildResult(false, null, output.ToString());

		string library = Path.Combine(request.OutputDirectory, StaticLibraryFileName(request.Name));
		var (exitCode, text) = Archive(archiver, library,
			request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".o")), request.ObjectDirectory, environment);
		output.Append(text);
		return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString());
	}

	/// <summary>
	/// Clang and GCC only compile an intrinsic when its instruction set is switched on, and then also use the
	/// instruction set for ordinary code. The level therefore has to match the CPUs the program runs on.
	/// </summary>
	internal static string SimdOptions(SimdDescription simd, CCompiler compiler, bool macOs)
	{
		var builder = new StringBuilder();
		builder.Append(ArmExtensionOptions(simd, compiler, macOs));
		foreach (var instructionSet in simd.InstructionSets)
		{
			string? option = instructionSet switch
			{
				InstructionSet.Sse => "-msse",
				InstructionSet.Sse2 => "-msse2",
				InstructionSet.Sse3 => "-msse3",
				InstructionSet.Ssse3 => "-mssse3",
				InstructionSet.Sse41 => "-msse4.1",
				InstructionSet.Sse42 => "-msse4.2",
				InstructionSet.Avx => "-mavx",
				InstructionSet.Avx2 => "-mavx2",
				InstructionSet.Fma => "-mfma",
				InstructionSet.Bmi1 => "-mbmi",
				InstructionSet.Bmi2 => "-mbmi2",
				InstructionSet.Lzcnt => "-mlzcnt",
				InstructionSet.Popcnt => "-mpopcnt",

				// AVX-512 is one unit in IL2X (see InstructionSet.Avx512F), which includes VL
				InstructionSet.Avx512F => "-mavx512f -mavx512vl",
				InstructionSet.Avx512BW => "-mavx512bw",
				InstructionSet.Avx512CD => "-mavx512cd",
				InstructionSet.Avx512DQ => "-mavx512dq",
				InstructionSet.Avx512Vbmi => "-mavx512vbmi",
				InstructionSet.X86Aes => "-maes",
				InstructionSet.Pclmulqdq => "-mpclmul",
				InstructionSet.AvxVnni => "-mavxvnni",
				InstructionSet.Avx512Vbmi2 => "-mavx512vbmi2",
				InstructionSet.Avx512Vnni => "-mavx512vnni",
				// Clang has the first from 16 on and the second from 17 on, GCC from 13 and from 14 on; an
				// older compiler refuses the option
				InstructionSet.AvxVnniInt8 => "-mavxvnniint8",
				InstructionSet.AvxVnniInt16 => "-mavxvnniint16",
				InstructionSet.X86Serialize => "-mserialize",
				// the sets of System.Runtime.Intrinsics.Extensions.X86. Clang has -mavxifma and -mavxneconvert from 16
				// on and -msha512, -msm3 and -msm4 from 17 on, GCC from 13 and from 14 on.
				InstructionSet.F16c => "-mf16c",
				InstructionSet.X86Sha => "-msha",
				InstructionSet.Vaes => "-mvaes",
				InstructionSet.Avx512Ifma => "-mavx512ifma",
				InstructionSet.Avx512Bitalg => "-mavx512bitalg",
				InstructionSet.Avx512Vpopcntdq => "-mavx512vpopcntdq",
				InstructionSet.Avx512Vp2intersect => "-mavx512vp2intersect",
				InstructionSet.Avx512Bf16 => "-mavx512bf16",
				InstructionSet.AvxIfma => "-mavxifma",
				InstructionSet.AvxNeConvert => "-mavxneconvert",
				InstructionSet.X86Sha512 => "-msha512",
				InstructionSet.X86Sm3 => "-msm3",
				InstructionSet.X86Sm4 => "-msm4",
				// one option for every width: the wider forms (GfniV256, PclmulqdqV512, ...) come with the level
				InstructionSet.Gfni => "-mgfni",
				InstructionSet.PclmulqdqV256 => "-mvpclmulqdq",

				// NEON is always there on ARM64 and an option of the floating point unit on 32 bit ARM
				InstructionSet.AdvSimd when simd.Architecture == TargetArchitecture.Arm => "-mfpu=neon",
				// RV64GC, which the compilers build for anyway, with the vector extension and, behind it,
				// the extensions of the build by their names (rv64gcv_zba_zbb)
				InstructionSet.RiscVVector => "-march=rv64gcv" + RiscExtensions(simd),
				_ => null
			};
			if (option != null) builder.Append(' ').Append(option);
		}
		return builder.ToString();
	}

	/// <summary>
	/// The extensions of RISC-V (--simd-extension) as -march of Clang and GCC names them, each with '_' in
	/// front of it, in the order the compilers ask for (the 'z' names by their second letter, then by name).
	/// </summary>
	public static string RiscExtensions(SimdDescription simd)
	{
		var builder = new StringBuilder();
		if (simd.IsSupported(InstructionSet.RiscVZba)) builder.Append("_zba");
		if (simd.IsSupported(InstructionSet.RiscVZbb)) builder.Append("_zbb");
		if (simd.IsSupported(InstructionSet.RiscVZbc)) builder.Append("_zbc");
		if (simd.IsSupported(InstructionSet.RiscVZbs)) builder.Append("_zbs");
		if (simd.IsSupported(InstructionSet.RiscVVector256)) builder.Append("_zvl256b");
		return builder.ToString();
	}

	/// <summary>
	/// The extensions of ARM64 (--simd-extension) are parts of -march, which names the version of the
	/// architecture and what the CPU has on top of it. What each compiler takes was tried with Clang 15 and 22
	/// and with GCC 12:
	///  - Clang has a name for each: +aes (with PMULL), +sha2 (SHA-1 and SHA-256), +crc, +dotprod.
	///  - GCC 12 has the AES and the SHA intrinsics only under +crypto, which is both, and the dot product
	///    intrinsics only for ARMv8.2. So a GCC build with one of the two cryptography extensions may use the
	///    other in the C compiler too (the classes still report what was named), and a GCC build with the dot
	///    product is one for ARMv8.2: every CPU that has those instructions is one.
	///  - Clang has the intrinsics of 'rdm' only when it compiles for ARMv8.1 (-march=armv8.1-a, which also
	///    lets it use the CRC32 instructions and the atomic instructions of ARMv8.1: every CPU with these
	///    multiplies has them). GCC has a name for them alone (+rdma), and its intrinsics of SHA-3 and SM4
	///    only for ARMv8.2, as for the dot product.
	///  - Both take +sve, and with it the width of the registers the build is for (-msve-vector-bits=128):
	///    the functions of il2x_simd.h cast between a NEON vector and an SVE vector, which a compiler only
	///    allows when it knows that the two have the same size. The extension is for Linux and Windows
	///    (SimdDescription.ProblemOn), so the line about macOS below never meets it.
	///  - The extensions .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm; tried with Clang 15 and 22 and with
	///    GCC 12): both have a name for the sums of products of bytes with mixed signs (+i8mm) and for
	///    BFloat16 (+bf16), GCC for ARMv8.2 only. Neither has a name for the complex number instructions, the
	///    conversion of JavaScript or the rounding to a whole number of 32 or 64 bits: their intrinsics are
	///    there when the compiler compiles for the architecture they are a part of (ARMv8.3, ARMv8.3 and
	///    ARMv8.5), which also lets it use everything else of that architecture, as with 'rdm'. The table
	///    lookups (+lut) and the minimum and maximum of absolute values (+faminmax) are known to Clang from
	///    version 20 on and to GCC from version 15 on; an older compiler refuses the option.
	/// On macOS nothing is named for what the first CPU of Apple has, which is the one Clang compiles for
	/// there: all of the above but four. Those four are added to that CPU by name
	/// (-mcpu=apple-m1+i8mm+bf16+lut+faminmax, tried with Apple Clang 21).
	///
	/// The level armv9-a is -march=armv9-a on every system, macOS included (Apple Clang then compiles for the
	/// architecture and no longer for what its first CPU has, so every extension is named there too). Both
	/// compilers switch SVE and SVE2 on with that name, which are options of ARMv9.0-A: the build ends in
	/// '+nosve', or in '+nosve2' when it has SVE without SVE2. What is taken away stands behind what is
	/// added: the assembler of GCC refuses '+nosve+sve' ("must specify extensions to add before specifying
	/// those to remove", binutils 2.40). Tried with GCC 12, Clang 15 and 22 and Apple Clang 21: a loop the
	/// compilers make SVE code of at -march=armv9-a has none with it.
	/// Half precision numbers are the third thing the compilers switch on with the name, and they stay on:
	/// GCC ties the widening products of such numbers to ARMv8.4 and has the intrinsics of ARMv8.5 (the
	/// rounding of 'frintts') only in a build that has them ('+nofp16': "inlining failed in call to
	/// 'always_inline' 'vrnd32xq_f32': target specific option mismatch", GCC 12). No compiler makes such an
	/// instruction of code without half precision types, IL2X has none, and no class reports them.
	/// </summary>
	private static string ArmExtensionOptions(SimdDescription simd, CCompiler compiler, bool macOs)
	{
		if (simd.Architecture != TargetArchitecture.Arm64) return "";

		// what came after the first CPU of Apple, under the names both compilers have
		var later = new List<string>();
		bool i8mm = simd.IsSupported(InstructionSet.ArmI8mm), bf16 = simd.IsSupported(InstructionSet.ArmBf16);
		if (i8mm) later.Add("+i8mm");
		if (bf16) later.Add("+bf16");
		if (simd.IsSupported(InstructionSet.ArmLut)) later.Add("+lut");
		if (simd.IsSupported(InstructionSet.ArmFaminmax)) later.Add("+faminmax");
		// SME2 and the outer products of double precision numbers, under the names both compilers have (Clang
		// from version 18 on, GCC from 14 on; tried with Apple Clang 21 only)
		if (simd.IsSupported(InstructionSet.ArmSme2)) later.Add("+sme2");
		if (simd.IsSupported(InstructionSet.ArmSmeF64f64)) later.Add("+sme-f64f64");
		bool v9 = simd.IsArmV9;
		if (macOs && !v9) return later.Count == 0 ? "" : " -mcpu=apple-m1" + string.Concat(later);

		bool gcc = compiler == CCompiler.Gcc;
		var parts = new List<string>();
		if (simd.IsSupported(InstructionSet.ArmAes)) parts.Add(gcc ? "+crypto" : "+aes");
		if (simd.IsSupported(InstructionSet.ArmSha1)) parts.Add(gcc ? "+crypto" : "+sha2");
		if (simd.IsSupported(InstructionSet.ArmCrc32)) parts.Add("+crc");
		bool dotProduct = simd.IsSupported(InstructionSet.ArmDp);
		if (dotProduct) parts.Add("+dotprod");

		// What came after ARMv8.0. Clang has the intrinsics of the rounding doubling multiply accumulate
		// instructions only for ARMv8.1, of which they are a part, and GCC has those of SHA-3 and SM4 only for
		// ARMv8.2 (tried with GCC 12, Clang 15 and Clang 22), so such a build is one for that architecture.
		bool rdm = simd.IsSupported(InstructionSet.ArmRdm);
		if (rdm && gcc) parts.Add("+rdma");
		bool sha3 = simd.IsSupported(InstructionSet.ArmSha3), sm4 = simd.IsSupported(InstructionSet.ArmSm4);
		if (sha3) parts.Add("+sha3");
		if (sm4) parts.Add("+sm4");

		// SVE with registers of 128 bits: only with a width the compiler knows can a vector of NEON be
		// taken for one of SVE and back without going through memory (il2x_simd.h)
		bool sve = simd.IsSupported(InstructionSet.ArmSve);
		if (sve) parts.Add("+sve");
		// SVE2 and its two options, under the names both compilers have for them (tried with GCC 12, Clang 15
		// and Clang 22; GCC 12 and Clang 22 turn SHA-3 or SM4 on with the option of SVE2 for it, Clang 15 does
		// not)
		if (simd.IsSupported(InstructionSet.ArmSve2)) parts.Add("+sve2");
		bool sveSha3 = simd.IsSupported(InstructionSet.ArmSveSha3);
		if (sveSha3) parts.Add("+sve2-sha3");
		if (simd.IsSupported(InstructionSet.ArmSveSm4)) parts.Add("+sve2-sm4");
		// the options of SVE2 only IL2X has classes for; '+sve2-aes' is the AES instructions and the product of
		// polynomials of 64 bits together, in both compilers
		if (simd.IsSupported(InstructionSet.ArmSveAes)) parts.Add("+sve2-aes");
		if (simd.IsSupported(InstructionSet.ArmSveBitperm)) parts.Add("+sve2-bitperm");
		// Half precision arithmetic and the widening products, under the names both compilers have (tried with
		// GCC 12, Clang 15 and Clang 22). GCC has the intrinsics only for ARMv8.2. Nothing is named on macOS:
		// the first CPU of Apple has both.
		bool fp16 = simd.IsSupported(InstructionSet.ArmFp16);
		if (fp16) parts.Add("+fp16");
		if (simd.IsSupported(InstructionSet.ArmFp16Fml)) parts.Add("+fp16fml");
		parts.AddRange(later);

		// The architecture: the one the newest part of the build belongs to
		bool v83 = simd.IsSupported(InstructionSet.ArmFcma) || simd.IsSupported(InstructionSet.ArmJscvt), v85 = simd.IsSupported(InstructionSet.ArmFrintts);
		if (v9)
		{
			string off = !sve ? "+nosve" : simd.IsSupported(InstructionSet.ArmSve2) ? "" : "+nosve2";
			return " -march=armv9-a" + string.Concat(parts.Distinct()) + off + (sve ? " -msve-vector-bits=128" : "");
		}
		if (parts.Count == 0 && !rdm && !v83 && !v85) return "";
		// With +sve2-sha3 GCC 12 joins two XORs of NEON vectors into EOR3 of SHA-3 on its own, and for ARMv8.0
		// its assembler then refuses the instruction (binutils 2.40: "selected processor does not support
		// `eor3 ...'", Tests/VectorMethods did not compile). So that is a build for ARMv8.2 with GCC too.
		string architecture = v85 ? "armv8.5-a" : v83 ? "armv8.3-a"
			: gcc ? (dotProduct || sha3 || sm4 || sveSha3 || i8mm || bf16 || fp16 ? "armv8.2-a" : "armv8-a") : (rdm ? "armv8.1-a" : "armv8-a");
		return " -march=" + architecture + string.Concat(parts.Distinct()) + (sve ? " -msve-vector-bits=128" : "");
	}

	private static string Options(IEnumerable<string> includeDirectories, IEnumerable<string> defines)
	{
		var builder = new StringBuilder();
		foreach (string directory in includeDirectories) builder.Append(" -I\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
		foreach (string define in defines) builder.Append(" -D").Append(define);
		return builder.ToString();
	}
}
