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
	public required LlvmBuildConfiguration Configuration { get; init; }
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

	/// <summary>How far a release build is optimized: 2 or 3, the number behind -O.</summary>
	public int OptimizationLevel { get; init; } = 2;

	/// <summary>Where the C files find headers, besides <see cref="SourceDirectory"/>.</summary>
	public List<string> IncludeDirectories { get; } = [];

	/// <summary>Libraries the program is linked with, as the linker is given them: names or paths. One that begins with '-' is an option of Clang instead.</summary>
	public List<string> Libraries { get; } = [];

	/// <summary>The program can start threads: on the systems where threads are an option of the compiler and the linker, it is given.</summary>
	public bool Threads { get; init; }

	/// <summary>
	/// Called between compiling and linking with the object files of the program, in the order the linker would
	/// get them (--jit: <see cref="LlvmJitPackage"/>). It returns the files the executable is linked of in
	/// their place, as they stand on the command line of the link, or that it failed and what to say. The
	/// libraries are linked as always. Null: the executable is made of the object files of the program.
	/// </summary>
	public Func<IReadOnlyList<string>, (bool Success, string Text)>? LinkedInstead { get; set; }
}

/// <param name="Objects">What the linker was given of the program itself, in its order: the object files of the C files and of the modules. In a release build they hold IR.</param>
internal sealed record LlvmBuildResult(bool Success, string? ExecutablePath, string Output, IReadOnlyList<string>? Objects = null);

/// <summary>
/// Builds a program of the LLVM target with the Clang of this machine (the one of the LLVM toolset of Visual
/// Studio on Windows, the one on the PATH on Linux): it compiles the modules of IR and the C files of the
/// runtime, and links them with the libraries of the system. One tool that reads both, so the IR is the IR
/// of the LLVM version the runtime is compiled with.
/// </summary>
internal sealed class LlvmToolchain
{
	private readonly string? clang = LlvmTargetDescription.FindClang();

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
		bool windows = OperatingSystem.IsWindows(), mac = OperatingSystem.IsMacOS();
		// the oldest macOS the program runs on: Clang gives it to the headers, and the linker writes it into the program
		string macVersion = mac && request.Platform.IsMacOs ? " -mmacosx-version-min=" + request.Platform.MacDeploymentTarget : "";
		string level = "-O" + request.OptimizationLevel;
		var cross = LlvmCross.For(request.Architecture);
		if (cross.Problem != null) return new LlvmBuildResult(false, null, cross.Problem);
		string architecture = cross.Compile;
		string macProcessor = mac && request.Architecture == TargetArchitecture.X64 ? MacProcessor : "";

		// POSIX threads are an option of the compiler and the linker
		string threads = request.Threads && !windows ? " -pthread" : "";
		var output = new StringBuilder();
		var objects = new List<string>();
		bool release = request.Configuration == LlvmBuildConfiguration.Release;

		// A release build is optimized as one program when it is linked (ThinLTO): what Clang writes for a
		// file is its IR, and the linker of LLVM generates the code. That is what makes a call of the bridge
		// cost nothing: the function behind it, C that was compiled to IR as well, is inlined into its
		// caller, and so is what the runtime keeps in its own files, the collector among them: the functions
		// of PortableGC that must stay functions of their own say so themselves (IL2X_GC_STOP_FRAME). A debug
		// build stays as it is written.
		string wholeProgram = release ? " -flto=thin" : "";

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
			// Managed code may reinterpret memory through pointers of another type; a multiplication followed by
			// an addition stays two operations that are each rounded; volatile has the meaning of ISO C and not
			// the atomic one cl gives it (see GnuToolchain of the C target). Exceptions of the program pass
			// through functions of the runtime (a division that throws, a method the runtime calls), so no
			// function of C says of itself that it throws nothing (-fexceptions): LLVM would drop the
			// handlers around its calls.
			string standard = request.CStandard == CLanguageStandard.C99 ? "c99" : "c89";
			var options = new StringBuilder("-c -std=" + standard + " -pedantic -Wall " + (release ? level + " -DNDEBUG" : "-O0 -g")
				+ " -fno-strict-aliasing -ffp-contract=off" + (windows ? " -fno-ms-volatile" : "") + " -fexceptions" + threads + macProcessor + macVersion + architecture + request.SimdOptions);
			foreach (string directory in request.IncludeDirectories.Prepend(request.SourceDirectory))
			{
				options.Append(" -I\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
			}
			foreach (string define in request.Defines.Concat(visualStudio?.Defines ?? [])) options.Append(" -D").Append(define);

			options.Append(wholeProgram);
			if (!Compile(tool, options.ToString(), request.Sources, sourceObjects, environment, output)) return new LlvmBuildResult(false, null, output.ToString());
			objects.AddRange(request.Sources.Select(source => Path.Combine(sourceObjects, Path.GetFileNameWithoutExtension(source) + ".o")));
		}

		// ---- the program: IR ----
		{
			// A module carries no target triple: it is compiled for the one this Clang compiles C for, which is
			// what the runtime is compiled for. Clang says so for every file.
			string options = "-c " + (release ? level : "-O0") + " -Wno-override-module" + wholeProgram + macVersion + architecture + (mac && !release ? " -f" + MacUnwindTables : "");
			if (!Compile(tool, options, request.Modules, moduleObjects, environment, output)) return new LlvmBuildResult(false, null, output.ToString());
			objects.AddRange(request.Modules.Select(module => Path.Combine(moduleObjects, Path.GetFileNameWithoutExtension(module) + ".o")));
		}

		// ---- link ----
		{
			string executablePath = Path.Combine(request.OutputDirectory, request.Name + (windows ? ".exe" : ""));
			string responseFile = ToolRunner.WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			// A library is given to the linker as it is named, so that the linker looks it up where it looks
			// for libraries (user32.lib): Clang would take the name for a file and look for it itself. What
			// begins with '-' is an option of Clang (-luser32).
			string inputs = "@\"" + responseFile + "\"";
			if (request.LinkedInstead != null)
			{
				// --jit: the executable is not made of the program
				var (success, instead) = request.LinkedInstead(objects);
				if (!success) return new LlvmBuildResult(false, null, output.Append(instead).ToString());
				inputs = instead;
			}
			// the Windows the program file is for: an older one refuses to start it
			string subsystem = windows && request.Platform.IsWindows ? " -Xlinker /SUBSYSTEM:CONSOLE," + request.Platform.SubsystemVersionFor(request.Architecture) : "";
			string arguments = inputs + " -o \"" + executablePath + "\"" + (release ? "" : " -g") + threads + macVersion + subsystem + cross.Link
				+ string.Concat(request.Libraries.Select(library => library.StartsWith('-') ? " " + library : windows ? " -Xlinker \"" + library + "\"" : " \"" + library + "\""));

			// the mathematics of C, and dlopen of il2x_interop.c, which was a library of its own before glibc 2.34
			if (!windows) arguments += " -lm -ldl";
			if (release)
			{
				string cache = Path.Combine(request.ObjectDirectory, "lto");
				Directory.CreateDirectory(cache);
				arguments += " " + level + wholeProgram;
				if (windows)
				{
					// The linker of LLVM, which reads IR; the one of Visual Studio does not. It keeps the code it
					// generated for a module, so that a program that is built again only pays for what changed.
					// Clang hands it no level, and its own is 2.
					arguments += " -fuse-ld=lld \"-Wl,/lldltocache:" + cache.Replace('\\', '/') + "\""
						+ (request.OptimizationLevel != 2 ? " -Wl,/opt:lldlto=" + request.OptimizationLevel : "");
				}
				else if (mac)
				{
					// the linker of Xcode reads IR itself (libLTO) and has a cache of its own; it generates the code,
					// so the option about the unwind tables goes to it
					arguments += " \"-Wl,-cache_path_lto," + cache + "\" -Wl,-mllvm,-" + MacUnwindTables + "=true";
				}
				else if (LlvmTargetDescription.FindLlvmTool("ld.lld") != null)
				{
					// The same where the linker of LLVM is installed. Without it the linker of the system reads
					// the IR through the plugin of LLVM, and generates all the code at every build.
					arguments += " -fuse-ld=lld \"-Wl,--thinlto-cache-dir=" + cache + "\"";
				}
			}
			var (exitCode, text) = ToolRunner.Run(tool, arguments, request.ObjectDirectory, environment);
			output.Append(text);
			return new LlvmBuildResult(exitCode == 0, exitCode == 0 ? executablePath : null, output.ToString(), objects);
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
