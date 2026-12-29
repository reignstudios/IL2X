using System.Text;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.C.Toolchains;

/// <summary>
/// Microsoft Visual C++. MSVC has no strict C89 mode that works with its own headers, so sources are compiled as C (/TC).
/// The Visual C++ is the newest one of the machine that builds for the platform (<see cref="VisualStudioEnvironment"/>:
/// up to 14.1x, of Visual Studio 2017, for win-xp and win-vista, up to 14.2x, of 2019, for win-7 and win-8,
/// any for win-10 and win-11), or the newest of the version that was named (<c>--compiler msvc-14.29</c>).
/// The program file says which Windows it is for (the subsystem version), so an older Windows refuses to start it.
/// </summary>
internal sealed class MsvcToolchain : CToolchain
{
	/// <summary>
	/// cl silently compiles a function without any optimization once it is larger than some limit (warning C4883,
	/// which is off by default). Generated functions get that large where the program asks for a lot of inlining,
	/// and unoptimized they are slower by an order of magnitude and need a stack frame of hundreds of kilobytes.
	/// This option of the code generator lifts the limit.
	/// </summary>
	internal const string OptimizeHugeFunctions = "/d2OptimizeHugeFunctions";

	/// <summary>
	/// Every function is a section of its own in an object file (that is what lets the linker drop the unused ones),
	/// and the plain object file format has room for 65279 of them: a large program in a single .c file has more
	/// (error C1128). This option selects the format without that limit, which every linker since Visual C++ 2005 reads.
	/// </summary>
	internal const string BigObjects = "/bigobj";

	public override CCompiler Compiler => CCompiler.Msvc;

	public override bool IsAvailable(out string problem)
	{
		problem = "";
		if (!OperatingSystem.IsWindows())
		{
			problem = "MSVC is only available on Windows";
			return false;
		}

		var environment = Environment(out string? missing);
		if (environment == null && missing != null)
		{
			problem = missing;
			return false;
		}
		if (environment == null || FindOnPath("cl", environment.Path) == null)
		{
			problem = Architecture is TargetArchitecture.X64 or TargetArchitecture.X86
				? "Visual Studio with the 'Desktop development with C++' workload was not found"
				: Architecture is TargetArchitecture.Arm64 or TargetArchitecture.Arm
					? $"Visual Studio with the C++ build tools for {Architecture.ToString().ToUpperInvariant()} was not found (a component of the 'Desktop development with C++' workload)"
					: $"MSVC does not build for {Architecture.ToString().ToLowerInvariant()}";
			return false;
		}
		return true;
	}

	/// <summary>
	/// The Visual Studio of the platform or of the version that was named, set up for the processor; null
	/// with the reason in <paramref name="problem"/> where the machine has none that builds for the platform.
	/// </summary>
	private VisualStudioEnvironment? Environment(out string? problem) => VisualStudioEnvironment.For(Architecture, Platform, CompilerVersion, out problem);

	public override IReadOnlyList<CompilerIssue> KnownIssues(SimdDescription simd, int optimizationLevel) =>
		Environment(out _)?.KnownCompilerIssues(optimizationLevel) ?? [];

	protected override string ToolsKey => Environment(out _)?.ToolsVersion ?? "";

	/// <summary>The definitions of the platform and of the headers of its Visual Studio.</summary>
	private IEnumerable<string> SystemDefines(VisualStudioEnvironment environment) => PlatformDefines.Concat(environment.Defines);

	/// <summary>The Windows the program file is for, as the linker takes it; empty for a platform that is no Windows (only generated code).</summary>
	private string Subsystem => Platform.IsWindows ? " /SUBSYSTEM:CONSOLE," + Platform.SubsystemVersionFor(Architecture) : "";

	public override CBuildResult Build(CBuildRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		var environment = Environment(out _)!;
		string compiler = FindOnPath("cl", environment.Path)!;
		var output = new StringBuilder();
		var objects = new List<string>();
		var thirdPartyObjects = new List<(string Name, List<string> Objects)>();
		var programObjects = new List<string>();

		string optimization = Optimization(request);
		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);

		// ---- third party ----
		foreach (var thirdParty in request.ThirdParty)
		{
			string? directory = GetThirdPartyObjects(thirdParty, optimization, ".obj", out string thirdPartyOutput, cache =>
			{
				string responseFile = WriteResponseFile(Path.Combine(cache, "sources.rsp"), thirdParty.Sources);
				string arguments = ThirdPartyOptions(optimization) + Options(thirdParty.IncludeDirectoriesFor(Compiler), thirdParty.DefinesFor(Compiler).Concat(SystemDefines(environment)))
					+ " /Fo\"" + cache + "\\\\\" /Fd\"" + Path.Combine(cache, "thirdparty.pdb") + "\" @\"" + responseFile + "\"";
				var (exitCode, text) = Run(compiler, arguments, cache, environment.Variables);
				return new CBuildResult(exitCode == 0, null, text);
			});
			output.Append(FilterCompilerOutput(thirdPartyOutput, thirdParty.Sources));
			if (directory == null) return new CBuildResult(false, null, output.ToString());
			thirdPartyObjects.Add((thirdParty.Name, thirdParty.Sources.Select(source => Path.Combine(directory, Path.GetFileNameWithoutExtension(source) + ".obj")).ToList()));
			objects.AddRange(thirdPartyObjects[^1].Objects);
		}

		// ---- generated code ----
		{
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
			string arguments = GeneratedCodeOptions(request, optimization) + Options(IncludeDirectories(request), request.Defines.Concat(environment.Defines))
				+ " /Fo\"" + request.ObjectDirectory + "\\\\\" /Fd\"" + Path.Combine(request.ObjectDirectory, request.Name + ".pdb") + "\" @\"" + responseFile + "\"";
			var (exitCode, text) = Run(compiler, arguments, request.ObjectDirectory, environment.Variables);
			output.Append(FilterCompilerOutput(text, request.Sources));
			if (exitCode != 0) return new CBuildResult(false, null, output.ToString());
			programObjects.AddRange(request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".obj")));
			objects.AddRange(programObjects);
		}

		// ---- a static library: the object files in an archive, in place of the link ----
		if (request.Output == OutputKind.StaticLibrary)
		{
			string? librarian = FindOnPath("lib", environment.Path);
			if (librarian == null) return new CBuildResult(false, null, output.Append("lib.exe of Visual Studio was not found").ToString());

			(int ExitCode, string Output) Collect(string file, IEnumerable<string> members, string listName)
			{
				string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, listName), members);
				return Run(librarian, "/NOLOGO /OUT:\"" + file + "\" @\"" + responseFile + "\"", request.ObjectDirectory, environment.Variables);
			}

			// third party code is a library of its own next to it, which the host is linked with as well
			var hostLibraries = new List<string>();
			foreach (var (name, members) in thirdPartyObjects)
			{
				string thirdPartyLibrary = Path.Combine(request.OutputDirectory, name + ".lib");
				var (thirdPartyExit, thirdPartyText) = Collect(thirdPartyLibrary, members, name + ".rsp");
				output.Append(thirdPartyText);
				if (thirdPartyExit != 0) return new CBuildResult(false, null, output.ToString());
				hostLibraries.Add(thirdPartyLibrary);
			}

			string library = Path.Combine(request.OutputDirectory, request.Name + ".lib");
			var (exitCode, text) = Collect(library, programObjects, "objects.rsp");
			output.Append(text);

			// the libraries of Windows the runtime needs are named by its object files, so the host names none
			hostLibraries.AddRange(request.Libraries);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString()) { HostLibraries = hostLibraries };
		}

		// ---- link ----
		{
			// A dynamic library is linked like an executable, with all it needs: the C runtime library is the
			// static one in both, so a host may use any. What it exports is marked in the generated code, and
			// a host is linked with the import library the linker writes next to it.
			bool dynamicLibrary = request.Output == OutputKind.DynamicLibrary;
			string executable = Path.Combine(request.OutputDirectory, request.Name + (dynamicLibrary ? ".dll" : ".exe"));
			string importLibrary = Path.Combine(request.OutputDirectory, request.Name + ".lib");
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			string arguments = LinkOptions(request) + "/Fe\"" + executable + "\" @\"" + responseFile + "\""
				+ string.Concat(request.Libraries.Select(library => " \"" + library + "\""))
				+ LinkerOptions(request, importLibrary);
			var (exitCode, text) = Run(compiler, arguments, request.ObjectDirectory, environment.Variables);
			output.Append(dynamicLibrary ? WithoutLibraryNote(text) : text);
			if (dynamicLibrary && exitCode == 0) DeleteExportFile(importLibrary);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? executable : null, output.ToString())
			{
				ImportLibrary = dynamicLibrary && exitCode == 0 ? importLibrary : null
			};
		}
	}

	// ---- the options of a build, which Build runs and Describe writes down ----

	/// <summary>
	/// How far the code is optimized, and the debug information: /Od, /O1 or /O2 for the levels 0 to 2 (cl has
	/// none above), NDEBUG from level 1 up, and for debug information /Zi with /FS, which lets the compilers
	/// that /MP starts write one .pdb.
	/// </summary>
	private static string Optimization(CBuildRequest request) =>
		(request.OptimizationLevel switch { 0 => "/Od", 1 => "/O1 /DNDEBUG", _ => "/O2 /DNDEBUG" }) + (request.DebugInformation ? " /Zi /FS" : "");

	/// <summary>What third party code is compiled with, up to its include directories and definitions.</summary>
	private static string ThirdPartyOptions(string optimization) => "/nologo /c /MP /W0 " + optimization;

	/// <summary>What the generated code and the runtime are compiled with, up to the include directories and the definitions.</summary>
	private static string GeneratedCodeOptions(CBuildRequest request, string optimization)
	{
		// C4723 (potential divide by 0) is switched off: managed floating point division by zero is well defined
		// MSVC has no C89 or C99 switch: C89 is its default C, and /std:c11 is the first that includes C99.
		string standard = request.CStandard == CLanguageStandard.C99 ? " /std:c11" : "";
		return "/nologo /c /TC /MP /W3 /wd4723 /D_CRT_SECURE_NO_WARNINGS" + standard + " " + BigObjects + " " + optimization
			+ (request.OptimizationLevel >= 1 ? " " + OptimizeHugeFunctions : "")
			+ SimdOptions(request.Simd);
	}

	/// <summary>The include directories of generated code: its own and those third party code has for it.</summary>
	private static IEnumerable<string> IncludeDirectories(CBuildRequest request) =>
		request.IncludeDirectories.Concat(request.ThirdParty.SelectMany(thirdParty => thirdParty.PublicIncludeDirectories));

	/// <summary>What cl is given for the link in front of the name of its output, with a space behind it.</summary>
	private static string LinkOptions(CBuildRequest request) =>
		"/nologo " + (request.DebugInformation ? "/Zi " : "") + (request.Output == OutputKind.DynamicLibrary ? "/LD " : "");

	/// <summary>What the linker is given, behind the object files and the libraries; <paramref name="importLibrary"/> is the file of the import library of a DLL.</summary>
	private string LinkerOptions(CBuildRequest request, string importLibrary) =>
		" /link /INCREMENTAL:NO" + Subsystem + (request.Output == OutputKind.DynamicLibrary ? " /IMPLIB:\"" + importLibrary + "\"" : "")
		+ (request.OptimizationLevel >= 1 ? " /OPT:REF /OPT:ICF" : "") + (request.DebugInformation ? " /DEBUG" : "");

	public override IEnumerable<string> DescribedDefines(CBuildRequest request) => VisualStudioEnvironment.DefinesFor(Platform);

	public override void Describe(CBuildRequest request, BuildSettingsFile file)
	{
		string optimization = Optimization(request);
		var headerDefines = VisualStudioEnvironment.DefinesFor(Platform);
		string fileName = OutputFileName(request);

		file.Section("Build with msvc");
		file.Line("Compile each C file (several in one command work too; the object files are <file>.obj):");
		file.Item("cl " + BuildSettingsFile.Flags(GeneratedCodeOptions(request, optimization) + Options(IncludeDirectories(request), request.Defines.Concat(headerDefines))) + " <file>.c");
		foreach (var thirdParty in request.ThirdParty)
		{
			file.Line($"Compile the third party code {thirdParty.Name}, which is not held to the checks of the code above:");
			file.Item("cl " + BuildSettingsFile.Flags(ThirdPartyOptions(optimization) + Options(thirdParty.IncludeDirectoriesFor(Compiler), thirdParty.DefinesFor(Compiler).Concat(PlatformDefines).Concat(headerDefines)))
				+ " " + string.Join(' ', thirdParty.Sources));
		}

		if (request.Output == OutputKind.StaticLibrary)
		{
			file.Line("Collect the object files of the C files in the library:");
			file.Item("lib /NOLOGO /OUT:" + fileName + " <object files>");
			var hostLibraries = new List<string>();
			foreach (var thirdParty in request.ThirdParty)
			{
				file.Line($"The object files of {thirdParty.Name} are a library of their own:");
				file.Item("lib /NOLOGO /OUT:" + thirdParty.Name + ".lib <object files of " + thirdParty.Name + ">");
				hostLibraries.Add(thirdParty.Name + ".lib");
			}
			hostLibraries.AddRange(request.Libraries);
			file.Line(hostLibraries.Count == 0
				? "A host application links the library and nothing more for it: the libraries of Windows the runtime needs are named by its object files."
				: "A host application links the library and, behind it (the libraries of Windows the runtime needs are named by its object files):");
			if (hostLibraries.Count != 0) file.Item(string.Join(' ', hostLibraries));
		}
		else
		{
			bool dynamicLibrary = request.Output == OutputKind.DynamicLibrary;
			file.Line((request.ThirdParty.Count != 0 ? "Link all object files, those of the third party code too, to the " : "Link the object files to the ")
				+ (dynamicLibrary ? "library:" : "program:"));
			file.Item("cl " + LinkOptions(request) + "/Fe" + fileName + " <object files>" + string.Concat(request.Libraries.Select(library => " \"" + library + "\""))
				+ BuildSettingsFile.Flags(LinkerOptions(request, request.Name + ".lib")).Insert(0, " ").Replace("\"", ""));
			if (dynamicLibrary)
			{
				file.Line("The linker writes the import library " + request.Name + ".lib next to the DLL: a host application links that and nothing more, and has the DLL next to itself when it runs.");
				file.Line("The C runtime library is the static one (the default of cl), so a host application may use any.");
			}
		}

		file.Line("What a build of IL2X takes from the machine it runs on:");
		string limit = VisualStudioEnvironment.LimitFor(Platform);
		file.Item("cl, lib and the linker are those of a Visual C++ of the machine, run in the environment of vcvarsall.bat for the processor: "
			+ (limit.Length != 0 ? "the newest the platform takes (" + limit + ")" : "the newest one") + ", or the version named with --compiler msvc-<version>.");
		if (VisualStudioEnvironment.NeedsXpSetup(Platform))
			file.Item("For this platform that is the Windows XP setup of Visual Studio 2017: the Windows SDK 7.1A and a Universal CRT up to 10.0.19041 as the include and library directories.");
	}

	/// <summary>The linker says that it wrote the import library of a DLL, which is no warning of the build.</summary>
	private static string WithoutLibraryNote(string text) =>
		string.Join('\n', text.Split('\n').Where(line => !line.TrimStart().StartsWith("Creating library ", StringComparison.Ordinal)));

	public override CBuildResult BuildStaticLibrary(CStaticLibraryRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		var environment = Environment(out _)!;
		string compiler = FindOnPath("cl", environment.Path)!;
		string? librarian = FindOnPath("lib", environment.Path);
		if (librarian == null) return new CBuildResult(false, null, "lib.exe of Visual Studio was not found");

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);
		var output = new StringBuilder();

		// the C runtime library is the one programs are linked with: the default of cl, as for generated code
		string sources = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
		var (compileExit, compileText) = Run(compiler, "/nologo /c /TC /MP /W3 /O2 /DNDEBUG" + Options([], request.Defines.Concat(SystemDefines(environment)))
			+ " /Fo\"" + request.ObjectDirectory + "\\\\\" @\"" + sources + "\"", request.ObjectDirectory, environment.Variables);
		output.Append(FilterCompilerOutput(compileText, request.Sources));
		if (compileExit != 0) return new CBuildResult(false, null, output.ToString());

		string library = Path.Combine(request.OutputDirectory, request.Name + ".lib");
		string objects = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"),
			request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".obj")));
		var (exitCode, text) = Run(librarian, "/NOLOGO /OUT:\"" + library + "\" @\"" + objects + "\"", request.ObjectDirectory, environment.Variables);
		output.Append(text);
		return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString());
	}

	/// <summary>
	/// cl compiles every intrinsic regardless of options. /arch only decides what ordinary code may use, and with
	/// AVX it makes the 128 bit intrinsics use the VEX encoding too, which avoids the cost of mixing encodings.
	/// The level armv9-a is /arch:armv9.0: cl has no option for SVE and makes no SVE code of a loop with it
	/// (tried with cl 19.52 on the Nvidia N1X).
	/// </summary>
	private static string SimdOptions(SimdDescription simd)
	{
		if (simd.IsArmV9) return " /arch:armv9.0";
		if (simd.IsSupported(InstructionSet.Avx512F)) return " /arch:AVX512";
		if (simd.IsSupported(InstructionSet.Avx2)) return " /arch:AVX2";
		if (simd.IsSupported(InstructionSet.Avx)) return " /arch:AVX";
		return "";
	}

	private static string Options(IEnumerable<string> includeDirectories, IEnumerable<string> defines)
	{
		var builder = new StringBuilder();
		foreach (string directory in includeDirectories) builder.Append(" /I\"").Append(directory.TrimEnd('\\', '/')).Append('"');
		foreach (string define in defines) builder.Append(" /D").Append(define);
		return builder.ToString();
	}

	/// <summary>cl prints the name of every file it compiles; drop those lines so only diagnostics remain.</summary>
	private static string FilterCompilerOutput(string text, IEnumerable<string> sources)
	{
		var fileNames = new HashSet<string>(sources.Select(Path.GetFileName)!, StringComparer.OrdinalIgnoreCase);
		var builder = new StringBuilder();
		foreach (string line in text.Split('\n'))
		{
			string trimmed = line.Trim();
			if (trimmed.Length == 0 || fileNames.Contains(trimmed) || trimmed == "Generating Code..." || trimmed == "Compiling...") continue;
			builder.AppendLine(trimmed);
		}
		return builder.ToString();
	}
}
