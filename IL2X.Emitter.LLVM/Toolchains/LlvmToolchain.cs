using System.Text;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.LLVM.Toolchains;

/// <summary>What the toolchain builds a program from.</summary>
internal sealed class LlvmBuildRequest
{
	/// <summary>File name of the executable without its extension.</summary>
	public required string Name { get; init; }

	/// <summary>The directory of the generated files: the modules of IR, the bridge and the runtime.</summary>
	public required string SourceDirectory { get; init; }

	public required string ObjectDirectory { get; init; }
	public required string OutputDirectory { get; init; }

	/// <summary>Whether the build writes debug information (<c>--debug</c>); it changes nothing else of the build.</summary>
	public bool DebugInformation { get; init; }
	public required CLanguageStandard CStandard { get; init; }

	/// <summary>The modules of IR (.ll), as paths.</summary>
	public List<string> Modules { get; } = [];

	/// <summary>The C files: the runtime and the bridge, as paths.</summary>
	public List<string> Sources { get; } = [];


	/// <summary>Preprocessor definitions of the C files.</summary>
	public List<string> Defines { get; } = [];

	/// <summary>The options that switch on the instruction sets of the SIMD level for the C files, each with a space before it (<see cref="LlvmSimd.ClangOptions"/>). The modules of IR name the level themselves.</summary>
	public string SimdOptions { get; init; } = "";

	/// <summary>The processor the program is for. The Clang is told when it is not the one of this machine (<see cref="LlvmCross"/>).</summary>
	public TargetArchitecture Architecture { get; init; } = SimdDescription.HostArchitecture;

	/// <summary>
	/// The platform the program is for: on Windows the Visual Studio whose headers and libraries it is built
	/// with and the Windows version of the program file, on macOS the oldest macOS it runs on.
	/// </summary>
	public PlatformDescription Platform { get; init; } = PlatformDescription.HostDefault;

	/// <summary>
	/// How far the build is optimized: 0 to 3, the number behind -O. From level 1 up the program is optimized
	/// as a whole when it is linked and the C files are compiled with NDEBUG.
	/// </summary>
	public int OptimizationLevel { get; init; } = 2;

	/// <summary>Where the C files find headers, besides <see cref="SourceDirectory"/>.</summary>
	public List<string> IncludeDirectories { get; } = [];

	/// <summary>Libraries the program is linked with, as the linker is given them: names or paths. One that begins with '-' is an option of Clang instead.</summary>
	public List<string> Libraries { get; } = [];

	/// <summary>The program can start threads: on the systems where threads are an option of the compiler and the linker, it is given.</summary>
	public bool Threads { get; init; }

	/// <summary>What is built: an executable, or a library a host application is linked with or loads (<c>--output-type library</c>).</summary>
	public OutputKind Output { get; init; } = OutputKind.Executable;

	/// <summary>
	/// Of a dynamic library: the names it shows its host. The linker is given the list, and every other name
	/// of the program, of the runtime and of the libraries that are linked in stays inside.
	/// </summary>
	public List<string> Shown { get; } = [];

	/// <summary>
	/// Called between compiling and linking with the object files of the program, in the order the linker would
	/// get them (--jit: <see cref="LlvmJitPackage"/>). It returns the files the executable is linked of in
	/// their place, as they stand on the command line of the link, or that it failed and what to say. The
	/// libraries are linked as always. Null: the executable is made of the object files of the program.
	/// </summary>
	public Func<IReadOnlyList<string>, (bool Success, string Text)>? LinkedInstead { get; set; }
}

/// <param name="ExecutablePath">The executable, or the library of a build that writes one.</param>
/// <param name="Objects">What the linker was given of the program itself, in its order: the object files of the C files and of the modules. In a release build they hold IR.</param>
internal sealed record LlvmBuildResult(bool Success, string? ExecutablePath, string Output, IReadOnlyList<string>? Objects = null)
{
	/// <summary>Of a static library: what a host that is linked with it has to link besides, each as a linker is given it.</summary>
	public IReadOnlyList<string> HostLibraries { get; init; } = [];

	/// <summary>Of a dynamic library on Windows: the import library, which is what a host is linked with there.</summary>
	public string? ImportLibrary { get; init; }
}

/// <summary>
/// Builds a program of the LLVM target with the Clang of this machine (the one of the LLVM toolset of Visual
/// Studio on Windows, the one on the PATH on Linux): it compiles the modules of IR and the C files of the
/// runtime, and links them with the libraries of the system. One tool that reads both, so the IR is the IR
/// of the LLVM version the runtime is compiled with.
/// </summary>
internal sealed class LlvmToolchain
{
	private readonly string? clang;

	/// <summary>
	/// True for a toolchain that only says how it builds (<see cref="Describe"/>): it looks for no Clang, and
	/// decides by the system of the platform where a build decides by the system of this machine. The two
	/// are the same in a build, since a program is built on its system.
	/// </summary>
	public bool Describes { get; }

	public LlvmToolchain(bool describes = false)
	{
		Describes = describes;
		clang = describes ? null : LlvmTargetDescription.FindClang();
	}

	/// <summary>The name builds are reported under.</summary>
	public string Name => "clang";

	public bool IsAvailable(out string problem)
	{
		problem = clang != null ? "" : LlvmTargetDescription.ClangNotFound;
		return problem.Length == 0;
	}

	public LlvmBuildResult Build(LlvmBuildRequest request)
	{
		if (!IsAvailable(out string problem)) return new LlvmBuildResult(false, null, problem);

		string tool = clang!;
		var visualStudio = LlvmTargetDescription.VisualStudioFor(request.Platform, out _);
		var environment = visualStudio?.Variables;
		var parts = PartsOf(request);
		bool windows = parts.Windows;
		var cross = LlvmCross.For(request.Architecture);
		if (cross.Problem != null) return new LlvmBuildResult(false, null, cross.Problem);
		string architecture = cross.Compile;

		var output = new StringBuilder();
		var objects = new List<string>();

		// A module and a file of the runtime can have the same name; their object files cannot
		string moduleObjects = Path.Combine(request.ObjectDirectory, "ir");
		string sourceObjects = Path.Combine(request.ObjectDirectory, "c");
		foreach (string directory in new[] { moduleObjects, sourceObjects })
		{
			if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
			Directory.CreateDirectory(directory);
		}
		Directory.CreateDirectory(request.OutputDirectory);

		// ---- the runtime and the bridge: C, with the options the C target compiles it with ----
		{
			if (!Compile(tool, CSourceOptions(request, parts, architecture, visualStudio?.Defines ?? []), request.Sources, sourceObjects, environment, output)) return new LlvmBuildResult(false, null, output.ToString());
			objects.AddRange(request.Sources.Select(source => Path.Combine(sourceObjects, Path.GetFileNameWithoutExtension(source) + ".o")));
		}

		// ---- the program: IR ----
		{
			if (!Compile(tool, ModuleOptions(parts, architecture), request.Modules, moduleObjects, environment, output)) return new LlvmBuildResult(false, null, output.ToString());
			objects.AddRange(request.Modules.Select(module => Path.Combine(moduleObjects, Path.GetFileNameWithoutExtension(module) + ".o")));
		}

		// ---- a static library: the object files in an archive, in place of the link ----
		if (parts.StaticLibrary)
		{
			string? archiver = LlvmTargetDescription.FindLlvmTool("llvm-ar") ?? (windows ? null : LlvmTargetDescription.FindLlvmTool("ar"));
			if (archiver == null)
			{
				return new LlvmBuildResult(false, null, output.Append(windows ? $"No archiver was found (llvm-ar next to {Path.GetFileName(tool)})" : "No archiver was found (llvm-ar or ar on the PATH)").ToString());
			}

			// the archiver adds to a library that exists
			string library = Path.Combine(request.OutputDirectory, OutputFileName(request, parts));
			if (File.Exists(library)) File.Delete(library);
			// llvm-ar reads the names of the files from a file, which a Windows command line needs for a program
			// of many types. The ar of macOS does not, and gets the names themselves, relative to the directory
			// it runs in.
			string members = Path.GetFileName(archiver).StartsWith("llvm-ar", StringComparison.OrdinalIgnoreCase)
				? " @\"" + ToolRunner.WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects) + "\""
				: string.Concat(objects.Select(file => " \"" + Path.GetRelativePath(request.ObjectDirectory, file).Replace('\\', '/') + "\""));
			var (archiveExit, archiveText) = ToolRunner.Run(archiver, ArchiveOptions + " \"" + library.Replace('\\', '/') + "\"" + members, request.ObjectDirectory, environment);
			output.Append(archiveText);

			return new LlvmBuildResult(archiveExit == 0, archiveExit == 0 ? library : null, output.ToString(), objects) { HostLibraries = HostLibraries(request, parts) };
		}

		// ---- link ----
		{
			// A dynamic library is linked like an executable, with all it needs, so a host links nothing but it.
			string fileName = OutputFileName(request, parts);
			string executablePath = Path.Combine(request.OutputDirectory, fileName);
			string responseFile = ToolRunner.WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			string inputs = "@\"" + responseFile + "\"";
			if (request.LinkedInstead != null)
			{
				// --jit: the executable is not made of the program
				var (success, instead) = request.LinkedInstead(objects);
				if (!success) return new LlvmBuildResult(false, null, output.Append(instead).ToString());
				inputs = instead;
			}

			// what a dynamic library shows: a list the linker is given, as a file of the object directory
			string dynamicLibrary = "";
			if (parts.DynamicLibrary)
			{
				var (listName, listText) = ShownList(request, parts);
				string list = Path.Combine(request.ObjectDirectory, listName);
				File.WriteAllText(list, listText);
				dynamicLibrary = DynamicLibraryOptions(fileName, list.Replace('\\', '/'), parts);
			}

			string cache = Path.Combine(request.ObjectDirectory, "lto");
			if (parts.Optimized) Directory.CreateDirectory(cache);
			// The linker of LLVM where it is installed. Without it the linker of the system reads the IR through
			// the plugin of LLVM, and generates all the code at every build.
			bool lld = parts.Optimized && !windows && !parts.Mac && LlvmTargetDescription.FindLlvmTool("ld.lld") != null;
			string arguments = inputs + " -o \"" + executablePath + "\"" + LinkOptions(request, parts, dynamicLibrary, cross.Link, cache, lld);
			var (exitCode, text) = ToolRunner.Run(tool, arguments, request.ObjectDirectory, environment);
			output.Append(text);

			// the linker writes the import library of a DLL next to it, under its name, and an export file nothing reads
			string? importLibrary = parts.DynamicLibrary && windows && exitCode == 0 ? Path.ChangeExtension(executablePath, ".lib") : null;
			if (importLibrary != null)
			{
				try
				{
					File.Delete(Path.ChangeExtension(importLibrary, ".exp"));
				}
				catch (IOException)
				{
					// a file that stays is of no consequence
				}
			}
			return new LlvmBuildResult(exitCode == 0, exitCode == 0 ? executablePath : null, output.ToString(), objects) { ImportLibrary = importLibrary };
		}
	}

	/// <summary>
	/// What the command lines of a build are put together of. <see cref="Build"/> and <see cref="Describe"/>
	/// both take every option from the functions below, so the file with the build settings says what a
	/// build does: a new option goes into one of those functions, never into <see cref="Build"/> alone.
	/// </summary>
	/// <param name="Windows">The system is Windows: the one of this machine in a build, the one of the platform in a description.</param>
	/// <param name="Mac">The system is macOS, on the same terms.</param>
	/// <param name="Optimized">The level is 1 or higher: the build is optimized as a whole when it is linked, and its C files are compiled with NDEBUG.</param>
	/// <param name="Debug">The build writes debug information (-g for the C files and the link).</param>
	/// <param name="Level">The optimization level, as the option (-O2).</param>
	/// <param name="Threads">POSIX threads are an option of the compiler and the linker; with a leading space, or empty.</param>
	/// <param name="MacVersion">The oldest macOS the program runs on: Clang gives it to the headers, and the linker writes it into the program.</param>
	/// <param name="MacProcessor"><see cref="LlvmToolchain.MacProcessor"/> for the C files of an x64 program on macOS.</param>
	/// <param name="WholeProgram">
	/// A build from level 1 up is optimized as one program when it is linked (ThinLTO): what Clang writes for a file
	/// is its IR, and the linker of LLVM generates the code. That is what makes a call of the bridge cost
	/// nothing: the function behind it, C that was compiled to IR as well, is inlined into its caller, and so
	/// is what the runtime keeps in its own files, the collector among them: the functions of PortableGC that
	/// must stay functions of their own say so themselves (IL2X_GC_STOP_FRAME). A build at level 0 stays as it
	/// is written. Neither does a static library: its object files hold machine code, so that a host can be
	/// linked with it by any linker, also one that reads no IR of this LLVM. Each file of it is optimized on
	/// its own.
	/// </param>
	/// <param name="LibraryCode">
	/// The code of a dynamic library runs wherever the system loads it. Linux asks for that when a file is
	/// compiled; on Windows and macOS all code is of that kind.
	/// </param>
	private sealed record Parts(bool Windows, bool Mac, bool Optimized, bool Debug, bool StaticLibrary, bool DynamicLibrary, string Level, string Threads, string MacVersion, string MacProcessor, string WholeProgram, string LibraryCode);

	private Parts PartsOf(LlvmBuildRequest request)
	{
		bool windows = Describes ? request.Platform.IsWindows : OperatingSystem.IsWindows();
		bool mac = Describes ? request.Platform.IsMacOs : OperatingSystem.IsMacOS();
		bool optimized = request.OptimizationLevel >= 1;
		bool staticLibrary = request.Output == OutputKind.StaticLibrary, dynamicLibrary = request.Output == OutputKind.DynamicLibrary;
		return new Parts(windows, mac, optimized, request.DebugInformation, staticLibrary, dynamicLibrary,
			Level: "-O" + request.OptimizationLevel,
			Threads: request.Threads && !windows ? " -pthread" : "",
			MacVersion: mac && request.Platform.IsMacOs ? " -mmacosx-version-min=" + request.Platform.MacDeploymentTarget : "",
			MacProcessor: mac && request.Architecture == TargetArchitecture.X64 ? MacProcessor : "",
			WholeProgram: optimized && !staticLibrary ? " -flto=thin" : "",
			LibraryCode: dynamicLibrary && !windows && !mac ? " -fPIC" : "");
	}

	/// <summary>
	/// The options of the C files: the runtime and the bridge, with the options the C target compiles them
	/// with. Managed code may reinterpret memory through pointers of another type; a multiplication followed
	/// by an addition stays two operations that are each rounded; volatile has the meaning of ISO C and not
	/// the atomic one cl gives it (see GnuToolchain of the C target). Exceptions of the program pass through
	/// functions of the runtime (a division that throws, a method the runtime calls), so no function of C
	/// says of itself that it throws nothing (-fexceptions): LLVM would drop the handlers around its calls.
	/// </summary>
	/// <param name="architecture">What tells the Clang the processor, where it is not the one of its machine (<see cref="LlvmCross.Compile"/>).</param>
	/// <param name="systemDefines">The definitions the headers of the system need (those of the Visual Studio of the platform).</param>
	private static string CSourceOptions(LlvmBuildRequest request, Parts parts, string architecture, IEnumerable<string> systemDefines)
	{
		string standard = request.CStandard == CLanguageStandard.C99 ? "c99" : "c89";
		var options = new StringBuilder("-c -std=" + standard + " -pedantic -Wall " + (parts.Optimized ? parts.Level + " -DNDEBUG" : "-O0") + (parts.Debug ? " -g" : "")
			+ " -fno-strict-aliasing -ffp-contract=off" + (parts.Windows ? " -fno-ms-volatile" : "") + " -fexceptions" + parts.Threads + parts.LibraryCode + parts.MacProcessor + parts.MacVersion + architecture + request.SimdOptions);
		foreach (string directory in request.IncludeDirectories.Prepend(request.SourceDirectory))
		{
			options.Append(" -I\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
		}
		foreach (string define in request.Defines.Concat(systemDefines)) options.Append(" -D").Append(define);

		options.Append(parts.WholeProgram);
		return options.ToString();
	}

	/// <summary>
	/// The options of the modules of IR. A module carries no target triple: it is compiled for the one this
	/// Clang compiles C for, which is what the runtime is compiled for. Clang says so for every file
	/// (-Wno-override-module). The unwind tables of macOS are written by whoever generates the code: Clang
	/// here, unless the linker does (<see cref="MacUnwindTables"/>).
	/// </summary>
	private static string ModuleOptions(Parts parts, string architecture) =>
		"-c " + parts.Level + " -Wno-override-module" + parts.WholeProgram + parts.LibraryCode + parts.MacVersion + architecture + (parts.Mac && parts.WholeProgram.Length == 0 ? " -f" + MacUnwindTables : "");

	/// <summary>How the archiver is told to make a static library of object files.</summary>
	private const string ArchiveOptions = "rcs";

	/// <summary>The file a build writes: the program, or the library of either kind.</summary>
	private static string OutputFileName(LlvmBuildRequest request, Parts parts) =>
		parts.StaticLibrary ? parts.Windows ? request.Name + ".lib" : "lib" + request.Name + ".a"
		: !parts.DynamicLibrary ? request.Name + (parts.Windows ? ".exe" : "")
		: parts.Windows ? request.Name + ".dll" : parts.Mac ? "lib" + request.Name + ".dylib" : "lib" + request.Name + ".so";

	/// <summary>Of a static library: what the link of an executable names, the host has to name for the library.</summary>
	private static List<string> HostLibraries(LlvmBuildRequest request, Parts parts)
	{
		var hostLibraries = new List<string>();
		if (parts.Threads.Length != 0) hostLibraries.Add(parts.Threads.Trim());
		hostLibraries.AddRange(request.Libraries);
		if (!parts.Windows) hostLibraries.Add("-lm");
		if (!parts.Windows && !parts.Mac) hostLibraries.Add("-ldl");
		return hostLibraries;
	}

	/// <summary>
	/// The options of the link behind its files and the name of its output, with a leading space.
	/// </summary>
	/// <param name="dynamicLibrary">What makes the link one of a dynamic library (<see cref="DynamicLibraryOptions"/>), or empty.</param>
	/// <param name="crossLink">What tells the Clang the processor, where it is not the one of its machine (<see cref="LlvmCross.Link"/>).</param>
	/// <param name="cache">The directory the linker keeps the code of a release build in.</param>
	/// <param name="lld">Linux: the linker of LLVM is installed and links a release build.</param>
	private static string LinkOptions(LlvmBuildRequest request, Parts parts, string dynamicLibrary, string crossLink, string cache, bool lld)
	{
		bool windows = parts.Windows;
		// the Windows the program file is for: an older one refuses to start it
		string subsystem = windows && request.Platform.IsWindows ? " -Xlinker /SUBSYSTEM:CONSOLE," + request.Platform.SubsystemVersionFor(request.Architecture) : "";
		// A library is given to the linker as it is named, so that the linker looks it up where it looks
		// for libraries (user32.lib): Clang would take the name for a file and look for it itself. What
		// begins with '-' is an option of Clang (-luser32).
		string arguments = dynamicLibrary + (parts.Debug ? " -g" : "") + parts.Threads + parts.MacVersion + subsystem + crossLink
			+ string.Concat(request.Libraries.Select(library => library.StartsWith('-') ? " " + library : windows ? " -Xlinker \"" + library + "\"" : " \"" + library + "\""));

		// the mathematics of C, and dlopen of il2x_interop.c, which was a library of its own before glibc 2.34
		if (!windows) arguments += " -lm -ldl";
		if (parts.Optimized)
		{
			arguments += " " + parts.Level + parts.WholeProgram;
			if (windows)
			{
				// The linker of LLVM, which reads IR; the one of Visual Studio does not. It keeps the code it
				// generated for a module, so that a program that is built again only pays for what changed.
				// Clang hands it no level, and its own is 2.
				arguments += " -fuse-ld=lld \"-Wl,/lldltocache:" + cache.Replace('\\', '/') + "\""
					+ (request.OptimizationLevel != 2 ? " -Wl,/opt:lldlto=" + request.OptimizationLevel : "");
			}
			else if (parts.Mac)
			{
				// the linker of Xcode reads IR itself (libLTO) and has a cache of its own; it generates the code,
				// so the option about the unwind tables goes to it
				arguments += " \"-Wl,-cache_path_lto," + cache + "\" -Wl,-mllvm,-" + MacUnwindTables + "=true";
			}
			else if (lld)
			{
				arguments += " -fuse-ld=lld \"-Wl,--thinlto-cache-dir=" + cache + "\"";
			}
		}
		return arguments;
	}

	/// <summary>
	/// What a host sees of a dynamic library is a list the linker is given, in the form of each system: a
	/// module definition file on Windows, a version script on Linux, where every other name becomes a local
	/// one, and a list of exported symbols on macOS. So nothing of the IR or of the runtime is marked, the
	/// code is what it is in an executable, and the linker that generates the code of a release build knows
	/// that nothing but the listed functions is called from outside. Returns the name of the file and its text.
	/// </summary>
	private static (string FileName, string Text) ShownList(LlvmBuildRequest request, Parts parts)
	{
		var text = new StringBuilder();
		if (parts.Windows)
		{
			text.Append("EXPORTS\n");
			foreach (string name in request.Shown) text.Append("  ").Append(name).Append('\n');
		}
		else if (parts.Mac)
		{
			// the names of C have an underscore in front of them there
			foreach (string name in request.Shown) text.Append('_').Append(name).Append('\n');
		}
		else
		{
			text.Append("{\n  global:\n");
			foreach (string name in request.Shown) text.Append("    ").Append(name).Append(";\n");
			text.Append("  local:\n    *;\n};\n");
		}
		return (parts.Windows ? "shown.def" : parts.Mac ? "shown.txt" : "shown.map", text.ToString());
	}

	/// <summary>
	/// What makes the link one of a dynamic library, with a leading space: the name a host that was linked
	/// with the library looks for when it runs, as on the C target, and the list of the names the library
	/// shows (<see cref="ShownList"/>, <paramref name="list"/>).
	/// <list type="bullet">
	/// <item>Linux: the name is the file name (the soname), which the host finds in a directory of its run path
	/// or of the system, and a name the library does not define itself is an error of this link and not of the
	/// start of the host (<c>-z defs</c>).</item>
	/// <item>macOS: the name is <c>@rpath/</c> and the file name, so the host says with its run paths where the
	/// library is.</item>
	/// <item>Windows: the name of a DLL is its file name anyway.</item>
	/// </list>
	/// </summary>
	private static string DynamicLibraryOptions(string fileName, string list, Parts parts) =>
		parts.Mac ? " -dynamiclib -install_name \"@rpath/" + fileName + "\" \"-Wl,-exported_symbols_list," + list + "\""
			: parts.Windows ? " -shared -Xlinker \"/DEF:" + list + "\""
			: " -shared \"-Wl,-soname," + fileName + "\" -Wl,-z,defs \"-Wl,--version-script=" + list + "\"";

	/// <summary>
	/// Writes how a build of IL2X compiles and links the code of <paramref name="request"/> into the file a
	/// run writes that builds nothing (<c>--output-type exe-source</c>, <c>library-source</c>). The request
	/// is the one of a build with the paths of this machine replaced, and the toolchain is one that describes
	/// (<see cref="Describes"/>).
	/// </summary>
	public void Describe(LlvmBuildRequest request, BuildSettingsFile file)
	{
		var parts = PartsOf(request);
		string fileName = OutputFileName(request, parts);
		string? triple = LlvmCross.TripleOf(request.Platform, request.Architecture);
		IEnumerable<string> systemDefines = parts.Windows ? VisualStudioEnvironment.DefinesFor(request.Platform) : [];

		file.Section("Build with clang");
		file.Line("One Clang builds all of it, the C files and the modules of LLVM IR.");
		file.Line("Compile each C file, which are the runtime, the bridge and the check of the layout (the object files are <file>.o):");
		file.Item("clang " + BuildSettingsFile.Flags(CSourceOptions(request, parts, "", systemDefines)) + " <file>.c");
		file.Line("Compile each module of LLVM IR (a module and a C file can have the same name, so IL2X keeps the object files of the two in folders of their own):");
		file.Item("clang " + BuildSettingsFile.Flags(ModuleOptions(parts, "")) + " <file>.ll");
		if (parts.WholeProgram.Length != 0)
		{
			file.Line("With -flto=thin an object file holds LLVM IR, and the link generates the code of the whole program: that is what makes the functions of the runtime part of the code that calls them. Without it, in both commands and in the link, the program is the same and slower.");
		}

		if (parts.StaticLibrary)
		{
			// Windows has no ar of its own: there the archiver is the llvm-ar beside the Clang
			file.Line(parts.Windows ? "Collect the object files in the library (llvm-ar is beside the Clang):"
				: "Collect the object files in the library (IL2X takes llvm-ar where the Clang has one beside it, else the ar of the system):");
			file.Item((parts.Windows ? "llvm-ar " : "ar ") + ArchiveOptions + " " + fileName + " <object files>");
			var hostLibraries = HostLibraries(request, parts);
			file.Line(hostLibraries.Count == 0 ? "A host application links the library and nothing more for it." : "A host application links the library and, behind it:");
			if (hostLibraries.Count != 0) file.Item(string.Join(' ', hostLibraries));
			file.Line("The object files of a static library hold machine code, also in a release build, so any linker links a host application with it.");
		}
		else
		{
			string dynamicLibrary = "";
			if (parts.DynamicLibrary)
			{
				var (listName, listText) = ShownList(request, parts);
				file.Line($"What the library shows a host application is a list the linker is given. IL2X writes it as the file {listName}:");
				file.Items(listText.TrimEnd('\n').Split('\n'));
				dynamicLibrary = DynamicLibraryOptions(fileName, listName, parts);
			}
			file.Line("Link the object files to the " + (parts.DynamicLibrary ? "library:" : "program:"));
			file.Item("clang <object files> -o " + fileName + " " + BuildSettingsFile.Flags(LinkOptions(request, parts, dynamicLibrary, "", "lto-cache", lld: true)));
			if (parts.Optimized)
			{
				file.Line("lto-cache is a folder the linker keeps the code of the modules in, so that a second build generates only what changed"
					+ (parts.Windows || parts.Mac ? "." : "; -fuse-ld=lld and the cache are given where the linker of LLVM (ld.lld) is installed, and left out where it is not: the linker of the system then reads the IR through the plugin of LLVM."));
			}
			if (parts.DynamicLibrary)
			{
				file.Line(parts.Windows
					? "The linker writes the import library " + request.Name + ".lib next to the DLL: a host application links that and nothing more, and has the DLL next to itself when it runs."
					: "A host application links the library and nothing more for it, and finds it when it runs by a run path (-Wl,-rpath) or where the system looks for libraries.");
			}
		}

		file.Line("What a build of IL2X takes from the machine it runs on:");
		if (parts.Windows)
		{
			string limit = VisualStudioEnvironment.LimitFor(request.Platform);
			file.Item("The Clang is clang.exe of the LLVM toolset of Visual Studio (its component 'C++ Clang tools for Windows'), the newest or the one --compiler llvm-<n> names, run in the environment of vcvarsall.bat, with the headers and libraries of "
				+ (limit.Length != 0 ? "a Visual C++ the platform takes: " + limit + "." : "the newest Visual C++ of the machine."));
			if (VisualStudioEnvironment.NeedsXpSetup(request.Platform))
				file.Item("For this platform that is the Windows XP setup of Visual Studio 2017: the Windows SDK 7.1A and a Universal CRT up to 10.0.19041 as the include and library directories.");
			file.Item("The processor is the one of the machine: IL2X builds a program of this target on Windows for no other.");
		}
		else
		{
			file.Item("The Clang is the newest clang or clang-<n> on the PATH (macOS: the Clang of Xcode), or the one --compiler llvm-<n> names; llvm-ar and ld.lld are the ones beside it.");
			file.Item(parts.Mac
				? "A Clang on a Mac with the other processor is told the processor, when it compiles and when it links: " + (request.Architecture == TargetArchitecture.X64 ? "-arch x86_64" : "-arch arm64")
				: "A Clang on a machine with another processor is told the target, when it compiles and when it links: --target=" + triple + ". The C library, its headers and the unwinder are then those of " + triple + "-gcc (where they are no system root, the folders that GCC names: -isystem, -L, -B, -Wl,-rpath-link; where its shared runtime has no name the linker looks for: --unwindlib=none -l:libgcc_s.so.1).");
		}
	}

	/// <summary>
	/// On macOS Clang compiles C for the oldest Mac with an Intel processor that the system still runs on
	/// (penryn, with SSE4.1), where it compiles for any x64 processor on Windows and Linux. The functions of
	/// the IR name the features of the SIMD level of the run (<see cref="LlvmSimd"/>), which begins at SSE2,
	/// and LLVM makes a function of C part of one of the IR only when the two agree. So the C files are
	/// compiled for the same processor as everywhere else, and the level adds to it as everywhere else.
	/// </summary>
	private const string MacProcessor = " -march=x86-64 -mtune=generic";

	/// <summary>
	/// On macOS LLVM describes how a function is unwound in the compact form of the system only when the
	/// function has one of the personalities it knows (those of C, C++ and Objective-C), and in the DWARF
	/// form otherwise. The functions of a program have the personality of IL2X (il2x_unwind_personality),
	/// and the linker of Xcode 26 (ld-1230), when it generates the code of a release build itself, then
	/// writes no unwind information at all for some of the functions next to them, with or without a
	/// personality: an exception that has to pass one of those functions finds no handler and ends the
	/// program as unhandled (ExceptionFiltersThreads and ExceptionEdges: an exception thrown in a filter;
	/// 'objdump --unwind-info' of the program shows the functions with the encoding 0). The object files
	/// are right, and so is a link of them by the classic linker. With this option LLVM writes the compact
	/// form for every personality, which the system reads as well, and no function is left out. It is an
	/// option of Clang where Clang generates the code (-f..., a debug build) and one of LLVM where the
	/// linker does (-mllvm, a release build; Clang itself does not know it under that name). The code
	/// cache of the linker does not ask for it: code it made without the option is used again with it.
	/// </summary>
	private const string MacUnwindTables = "emit-compact-unwind-non-canonical";

	/// <summary>Compiles files into object files of a directory: one compiler process per batch of files, batches in parallel.</summary>
	private static bool Compile(string tool, string options, List<string> files, string objectDirectory, IReadOnlyDictionary<string, string>? environment, StringBuilder output)
	{
		if (files.Count == 0) return true;

		int batchCount = Math.Clamp(Environment.ProcessorCount, 1, files.Count);
		var batches = Enumerable.Range(0, batchCount)
			.Select(batch => files.Where((_, index) => index % batchCount == batch).ToList())
			.ToList();
		var results = new (int ExitCode, string Output)[batchCount];

		Parallel.For(0, batchCount, batch =>
		{
			string responseFile = ToolRunner.WriteResponseFile(Path.Combine(objectDirectory, "sources" + batch + ".rsp"), batches[batch]);
			results[batch] = ToolRunner.Run(tool, options + " @\"" + responseFile + "\"", objectDirectory, environment);
		});

		foreach (var result in results) output.Append(result.Output);
		return results.All(result => result.ExitCode == 0);
	}
}
