using IL2X.Core;
using IL2X.Core.Toolchains;
using IL2X.Emitter.C.Toolchains;

namespace IL2X.Emitter.C;

/// <summary>
/// The file with the build settings (<see cref="BuildSettingsFile"/>) a run writes that writes code and builds
/// nothing (<c>--output-type exe-source</c>, <c>library-source</c>). It lies with the code, and its file names
/// are relative to the directory of the code.
///
/// What it says of a compiler is written by the toolchain of that compiler (<see cref="CToolchain.Describe"/>),
/// from the request a build is made with (<see cref="CreateBuildRequest"/>), with the paths of this machine
/// replaced. A run without <c>--compiler</c> writes code for every C compiler of the platform, and the file
/// then describes each of them.
/// </summary>
public sealed partial class CEmitter
{
	/// <summary>How the file names the directory of third party code (3rdParty of IL2X), which is not part of the output.</summary>
	private const string ThirdPartyPlaceholder = "<3rdParty>";

	/// <summary>The C compilers a program for a system of a machine is built with, the native one first.</summary>
	private static CCompiler[] CompilersOf(PlatformDescription platform) =>
		platform.IsWindows ? [CCompiler.Msvc, CCompiler.Clang] : platform.IsMacOs ? [CCompiler.Clang, CCompiler.Gcc] : [CCompiler.Gcc, CCompiler.Clang];

	/// <summary>
	/// Writes the file into the directory of the code and returns its text. <paramref name="files"/> are the
	/// files of that directory, <paramref name="buildProblem"/> what would keep a build on this machine from
	/// starting (third party code that was not found), or null.
	/// </summary>
	private string WriteBuildSettings(EmitContext context, string sourceDirectory, IEnumerable<string> files, CBuildRequest request, string? buildProblem)
	{
		var file = new BuildSettingsFile();
		string? thirdPartyDirectory = FindThirdPartyDirectory(context.Compiler.ThirdPartyDirectory);

		string Relative(string path)
		{
			string full = Path.GetFullPath(path);
			if (thirdPartyDirectory != null && full.StartsWith(thirdPartyDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
				return ThirdPartyPlaceholder + "/" + Path.GetRelativePath(thirdPartyDirectory, full).Replace('\\', '/');
			return Path.GetRelativePath(sourceDirectory, full).Replace('\\', '/');
		}

		// the request of a build, with every path as someone with only the code has it
		var described = new CBuildRequest
		{
			Name = request.Name,
			ObjectDirectory = "obj",
			OutputDirectory = "bin",
			DebugInformation = request.DebugInformation,
			Simd = request.Simd,
			CStandard = request.CStandard,
			OptimizationLevel = request.OptimizationLevel,
			Output = request.Output
		};
		described.IncludeDirectories.AddRange(request.IncludeDirectories.Select(Relative));
		described.Defines.AddRange(request.Defines);
		var nativeLibraries = target.NativeLibraries.Select(Path.GetFullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
		described.Libraries.AddRange(request.Libraries.Select(library => nativeLibraries.Contains(library) ? Relative(library) : library));
		described.Threads = request.Threads;
		described.ThreadEmulation = request.ThreadEmulation;
		foreach (var (source, relativePath) in request.DataFiles) described.DataFiles.Add((Relative(source), relativePath));
		foreach (var thirdParty in request.ThirdParty)
		{
			var copy = new CThirdPartySources { Name = thirdParty.Name, Threads = thirdParty.Threads };
			copy.Sources.AddRange(thirdParty.Sources.Select(Relative));
			copy.IncludeDirectories.AddRange(thirdParty.IncludeDirectories.Select(Relative));
			copy.Defines.AddRange(thirdParty.Defines);
			copy.PublicIncludeDirectories.AddRange(thirdParty.PublicIncludeDirectories.Select(Relative));
			foreach (var (compiler, directories) in thirdParty.CompilerIncludeDirectories) copy.CompilerIncludeDirectories[compiler] = directories.Select(Relative).ToList();
			foreach (var (compiler, defines) in thirdParty.CompilerDefines) copy.CompilerDefines[compiler] = defines.ToList();
			described.ThirdParty.Add(copy);
		}

		var compilers = target.Compiler is { } named ? [named] : CompilersOf(target.Platform);
		string CompilerName(CCompiler compiler) => HostedPlatform.CompilerName(compiler);

		// ---- what the code is for ----
		file.Section("Generated for");
		file.Value("Program", request.Name);
		file.Value("Output", (target.Output switch
		{
			OutputKind.DynamicLibrary => "a dynamic library, which a host application loads",
			OutputKind.StaticLibrary => "a static library, which a host application is linked with",
			_ => "a program that starts itself"
		}) + " (--output-type " + target.SourceOutputType + (target.IsLibrary ? " --output-library " + (target.Output == OutputKind.DynamicLibrary ? "dynamic" : "static") : "") + ")");
		file.Value("Platform", target.Platform.Id);
		file.Value("Processor", PlatformDescription.NameOf(target.Architecture));
		file.Value("Compiler", target.Compiler is { } only
			? CompilerName(only) + (target.CompilerVersion != null ? "-" + target.CompilerVersion : "")
			: "none was named: the code is for every C compiler of the platform (" + string.Join(", ", compilers.Select(CompilerName)) + "), and each is described below");
		file.Value("Configuration", "release, optimization level " + target.OptimizationLevel + (target.DebugInformation ? ", with debug information" : ""));
		file.Value("C standard", request.CStandard == CLanguageStandard.C99 ? "C99" : "C89");
		file.Value("SIMD level", request.Simd.FullName);
		file.Value("Collector", target.GarbageCollector switch
		{
			CGarbageCollector.Portable => "PortableGC, roots " + (target.PortableGcRooting == PortableGcRootingMode.Conservative ? "by a scan of the stacks" : "by a shadow stack the code keeps"),
			CGarbageCollector.Boehm => "the Boehm collector (third party code, see below)",
			_ => "none: memory is never freed"
		});
		file.Value("Threads", request.ThreadEmulation ? "emulated: the program can start threads, and the platform has none (IL2X_THREAD_EMULATION)"
			: request.Threads ? "yes: the program can start threads, or is a library whose exported methods a host may call from several"
			: "no: nothing of the program can start a thread, and the runtime is built without locks");
		file.Value("Layout", target.SingleFile ? "all of the code in one C file" : "a C file and its headers for each type, and the files of the runtime");
		if (buildProblem != null)
		{
			file.Line();
			file.Line("A build on the machine that wrote this file would not start, and what follows may lack what it was missing:");
			file.Item(buildProblem);
		}

		// ---- the files ----
		var sources = files.Where(name => name.EndsWith(".c", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();
		var additional = target.AdditionalSourceFiles.Select(Relative).ToList();
		file.Section("Files");
		file.Line(sources.Count == 1 ? $"Compile {sources[0]}, the one C file of this folder." : $"Compile every .c file of this folder ({sources.Count} files).");
		if (additional.Count != 0)
		{
			file.Line("And the files the program was published with (--source), with the same options:");
			file.Items(additional);
		}
		file.Line("The include directories (in the command lines below):");
		file.Items(described.IncludeDirectories);
		if (target.IsLibrary) file.Line(LibraryHeaderName + " is the header a host application includes.");
		if (request.DataFiles.Count != 0)
		{
			file.Line("Files the program reads when it runs. It looks for each next to its executable, under the name behind the arrow:");
			file.Items(described.DataFiles.Select(data => data.Source + " -> " + data.RelativePath.Replace('\\', '/')));
		}
		if (request.ThirdParty.Count != 0 || described.IncludeDirectories.Concat(additional).Any(path => path.StartsWith(ThirdPartyPlaceholder, StringComparison.Ordinal)))
		{
			file.Line(ThirdPartyPlaceholder + " is the folder 3rdParty of IL2X, which is not part of this output.");
		}

		// ---- the definitions ----
		file.Section("Definitions");
		file.Line("Every C file is compiled with these (they are part of the command lines below):");
		file.Items(described.Defines);
		foreach (var compiler in compilers)
		{
			var more = CToolchain.Create(compiler, target, describes: true).DescribedDefines(described).ToList();
			if (more.Count == 0) continue;
			file.Line("And with " + CompilerName(compiler) + ":");
			file.Items(more);
		}

		// ---- a library ----
		if (target.IsLibrary)
		{
			file.Section("What the library shows a host application");
			var names = new List<string> { "IL2X_Main" };
			if (target.Platform.IsWindows) names.Add("IL2X_MainW");
			names.Add("IL2X_Shutdown");
			names.AddRange(Exports.Select(export => export.Name));
			if (ShowsThreadDetach) names.Add("il2x_thread_detach");
			file.Items(names);
			file.Line(LibraryHeaderName + " declares IL2X_Main and IL2X_Shutdown. A host application declares an exported method itself, from the signature of the method.");
			file.Line(target.Output == OutputKind.DynamicLibrary
				? "The code marks these names itself (__declspec(dllexport) on Windows, visibility(\"default\") elsewhere) and is compiled with every other name hidden, so no list is given to a linker."
				: "A static library hides nothing: every name of the program and the runtime is one the linker of the host application sees.");
		}

		// ---- third party code ----
		foreach (var thirdParty in described.ThirdParty)
		{
			if (thirdParty.Name != "bdwgc") continue;
			file.Section("The Boehm collector");
			file.Line("The collector is built with the program: " + string.Join(", ", thirdParty.Sources) + " of https://github.com/bdwgc/bdwgc, release v8.2.12.");
			file.Line("Its definitions, for every compiler:");
			file.Items(thirdParty.Defines);
			foreach (var (compiler, defines) in thirdParty.CompilerDefines.Where(entry => compilers.Contains(entry.Key)).OrderBy(entry => entry.Key))
			{
				file.Line("And with " + CompilerName(compiler) + ":");
				file.Items(defines);
			}
			file.Line("The command line of each compiler below has them, with the include directories.");
		}

		// ---- each compiler ----
		foreach (var compiler in compilers)
		{
			if (target.Compiler == null && target.ProblemOf(compiler) is { } problem)
			{
				file.Section("Build with " + CompilerName(compiler));
				file.Line("Not for this build: " + problem);
				continue;
			}
			CToolchain.Create(compiler, target, describes: true).Describe(described, file);
		}

		string text = file.ToString();
		File.WriteAllText(Path.Combine(sourceDirectory, BuildSettingsFile.FileName), text);
		return text;
	}
}
