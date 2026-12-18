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

	/// <summary>
	/// The files of <see cref="Sources"/> that are compiled to code of their own in every configuration: no
	/// function of theirs becomes part of a function of another file when the program is optimized as one.
	/// </summary>
	public HashSet<string> SeparateSources { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Preprocessor definitions of the C files.</summary>
	public List<string> Defines { get; } = [];

	/// <summary>The options that switch on the instruction sets of the SIMD level for the C files, each with a space before it (<see cref="LlvmSimd.ClangOptions"/>). The modules of IR name the level themselves.</summary>
	public string SimdOptions { get; init; } = "";

	/// <summary>Where the C files find headers, besides <see cref="SourceDirectory"/>.</summary>
	public List<string> IncludeDirectories { get; } = [];

	/// <summary>Libraries the program is linked with, as the linker is given them: names or paths. One that begins with '-' is an option of Clang instead.</summary>
	public List<string> Libraries { get; } = [];
}

internal sealed record LlvmBuildResult(bool Success, string? ExecutablePath, string Output);

/// <summary>
/// Builds a program of the LLVM target with the Clang of the LLVM toolset of Visual Studio: it compiles the
/// modules of IR and the C files of the runtime, and links them with the libraries of Windows. One tool that
/// reads both, so the IR is the IR of the LLVM version the runtime is compiled with.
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
		var environment = VisualStudioEnvironment.Current?.Variables;
		var output = new StringBuilder();
		var objects = new List<string>();
		bool release = request.Configuration == LlvmBuildConfiguration.Release;

		// A release build is optimized as one program when it is linked (ThinLTO): what Clang writes for a
		// file is its IR, and the linker of LLVM generates the code. That is what makes a call of the bridge
		// cost nothing: the function behind it, C that was compiled to IR as well, is inlined into its
		// caller, and so is what the runtime keeps in its own files. A debug build stays as it is written.
		// Files named by SeparateSources are compiled to code in both.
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
			// the atomic one cl gives it (see GnuToolchain of the C target).
			string standard = request.CStandard == CLanguageStandard.C99 ? "c99" : "c89";
			var options = new StringBuilder("-c -std=" + standard + " -pedantic -Wall " + (release ? "-O2 -DNDEBUG" : "-O0 -g")
				+ " -fno-strict-aliasing -ffp-contract=off -fno-ms-volatile" + request.SimdOptions);
			foreach (string directory in request.IncludeDirectories.Prepend(request.SourceDirectory))
			{
				options.Append(" -I\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
			}
			foreach (string define in request.Defines) options.Append(" -D").Append(define);

			var separate = request.Sources.Where(request.SeparateSources.Contains).ToList();
			var joined = request.Sources.Where(source => !request.SeparateSources.Contains(source)).ToList();
			if (!Compile(tool, options.ToString(), separate, sourceObjects, environment, output, "separate")
				|| !Compile(tool, options + wholeProgram, joined, sourceObjects, environment, output))
			{
				return new LlvmBuildResult(false, null, output.ToString());
			}
			objects.AddRange(request.Sources.Select(source => Path.Combine(sourceObjects, Path.GetFileNameWithoutExtension(source) + ".o")));
		}

		// ---- the program: IR ----
		{
			// A module carries no target triple: it is compiled for the one this Clang compiles C for, which is
			// what the runtime is compiled for. Clang says so for every file.
			string options = "-c " + (release ? "-O2" : "-O0") + " -Wno-override-module" + wholeProgram;
			if (!Compile(tool, options, request.Modules, moduleObjects, environment, output)) return new LlvmBuildResult(false, null, output.ToString());
			objects.AddRange(request.Modules.Select(module => Path.Combine(moduleObjects, Path.GetFileNameWithoutExtension(module) + ".o")));
		}

		// ---- link ----
		{
			string executablePath = Path.Combine(request.OutputDirectory, request.Name + ".exe");
			string responseFile = ToolRunner.WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			// A library is given to the linker as it is named, so that the linker looks it up where it looks
			// for libraries (user32.lib): Clang would take the name for a file and look for it itself. What
			// begins with '-' is an option of Clang (-luser32).
			string arguments = "@\"" + responseFile + "\" -o \"" + executablePath + "\"" + (release ? "" : " -g")
				+ string.Concat(request.Libraries.Select(library => library.StartsWith('-') ? " " + library : " -Xlinker \"" + library + "\""));
			if (release)
			{
				// The linker of LLVM, which reads IR; the one of Visual Studio does not. It keeps the code it
				// generated for a module, so that a program that is built again only pays for what changed.
				string cache = Path.Combine(request.ObjectDirectory, "lto");
				Directory.CreateDirectory(cache);
				arguments += " -O2" + wholeProgram + " -fuse-ld=lld \"-Wl,/lldltocache:" + cache.Replace('\\', '/') + "\"";
			}
			var (exitCode, text) = ToolRunner.Run(tool, arguments, request.ObjectDirectory, environment);
			output.Append(text);
			return new LlvmBuildResult(exitCode == 0, exitCode == 0 ? executablePath : null, output.ToString());
		}
	}

	/// <summary>Compiles files into object files of a directory: one compiler process per batch of files, batches in parallel.</summary>
	private static bool Compile(string tool, string options, List<string> files, string objectDirectory, IReadOnlyDictionary<string, string>? environment, StringBuilder output, string responseFileName = "sources")
	{
		if (files.Count == 0) return true;

		int batchCount = Math.Clamp(Environment.ProcessorCount, 1, files.Count);
		var batches = Enumerable.Range(0, batchCount)
			.Select(batch => files.Where((_, index) => index % batchCount == batch).ToList())
			.ToList();
		var results = new (int ExitCode, string Output)[batchCount];

		Parallel.For(0, batchCount, batch =>
		{
			string responseFile = ToolRunner.WriteResponseFile(Path.Combine(objectDirectory, responseFileName + batch + ".rsp"), batches[batch]);
			results[batch] = ToolRunner.Run(tool, options + " @\"" + responseFile + "\"", objectDirectory, environment);
		});

		foreach (var result in results) output.Append(result.Output);
		return results.All(result => result.ExitCode == 0);
	}
}
