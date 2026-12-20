using System.Text;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.C.Toolchains;

/// <summary>
/// Clang and GCC, which share their command line. Generated code is compiled with -std=c89 -pedantic,
/// which makes these compilers the check that the output really is C89.
/// </summary>
internal sealed class GnuToolchain : CToolchain
{
	private readonly CCompiler compiler;
	private readonly CToolLocations? tools;
	private string? executable;
	private bool located;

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

		string name = compiler == CCompiler.Clang ? "clang" : "gcc";

		// --gcc, --clang: the compiler that was named is the only one tried
		if ((compiler == CCompiler.Gcc ? tools?.Gcc : tools?.Clang) is string given)
		{
			executable = File.Exists(given) ? Path.GetFullPath(given) : null;
			return executable;
		}

		// Explicit override: IL2X_GCC / IL2X_CLANG, then CC when it names this tool.
		string? fromEnv = Environment.GetEnvironmentVariable(compiler == CCompiler.Clang ? "IL2X_CLANG" : "IL2X_GCC");
		if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv))
		{
			executable = fromEnv;
			return executable;
		}
		string? cc = Environment.GetEnvironmentVariable("CC");
		if (!string.IsNullOrWhiteSpace(cc)
			&& Path.GetFileNameWithoutExtension(cc).Equals(name, StringComparison.OrdinalIgnoreCase)
			&& File.Exists(cc))
		{
			executable = cc;
			return executable;
		}

		// On Windows the Clang is the one Microsoft provides: an optional component of Visual Studio. No other
		// one is looked for, so a Clang that happens to be on PATH (MSYS2, a stand-alone LLVM) is never picked
		// up; it is used when it is named, with --clang or one of the variables above.
		if (compiler == CCompiler.Clang && OperatingSystem.IsWindows())
		{
			executable = VisualStudioEnvironment.Current?.FindLlvmTool("clang");
			return executable;
		}

		executable = FindOnPath(name, Environment.GetEnvironmentVariable("PATH"));
		return executable;
	}

	/// <summary>On Windows, Clang uses the headers and libraries of Visual Studio.</summary>
	private IReadOnlyDictionary<string, string>? ToolEnvironment =>
		compiler == CCompiler.Clang && OperatingSystem.IsWindows() ? VisualStudioEnvironment.Current?.Variables : null;

	public override bool IsAvailable(out string problem)
	{
		problem = Locate() != null ? ""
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
		var environment = ToolEnvironment;
		var output = new StringBuilder();
		var objects = new List<string>();

		string optimization = request.Configuration == CBuildConfiguration.Release ? "-O2 -DNDEBUG" : "-O0 -g";

		// Managed code may reinterpret memory through pointers of another type, which C compilers are allowed
		// to assume never happens unless told otherwise.
		string common = " -fno-strict-aliasing";
		// Diagnostic / experiment hook (Vectors GCC probe, etc.): space-separated flags from the environment.
		string? extraCFlags = Environment.GetEnvironmentVariable("IL2X_EXTRA_CFLAGS");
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
		string threadOption = OperatingSystem.IsWindows() ? "" : " -pthread";

		// When targeting the Microsoft ABI, Clang gives volatile accesses atomic semantics like cl does. For the
		// volatile structs of methods with exception handling that means calls to __atomic_load/__atomic_store,
		// which no library provides there. Only the ISO C meaning of volatile is needed.
		if (compiler == CCompiler.Clang && OperatingSystem.IsWindows()) common += " -fno-ms-volatile";

		string objectExtension = ".o";
		string compile = "-c";

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);

		// ---- third party ----
		foreach (var thirdParty in request.ThirdParty)
		{
			var defines = thirdParty.DefinesFor(compiler).ToList();
			string settings = optimization;
			string? directory = GetThirdPartyObjects(thirdParty, settings, objectExtension, out string thirdPartyOutput, cache =>
			{
				string responseFile = WriteResponseFile(Path.Combine(cache, "sources.rsp"), thirdParty.Sources);
				string arguments = compile + " -w " + optimization + common + (thirdParty.Threads ? threadOption : "")
					+ Options(thirdParty.IncludeDirectoriesFor(compiler), defines) + " @\"" + responseFile + "\"";
				var (exitCode, text) = Run(tool, arguments, cache, environment);
				return new CBuildResult(exitCode == 0, null, text);
			});
			output.Append(thirdPartyOutput);
			if (directory == null) return new CBuildResult(false, null, output.ToString());
			objects.AddRange(thirdParty.Sources.Select(source => Path.Combine(directory, Path.GetFileNameWithoutExtension(source) + objectExtension)));
		}

		// ---- generated code: one compiler process per batch of files, batches in parallel ----
		{
			string standard = request.CStandard == CLanguageStandard.C99 ? "c99" : "c89";
			string options = compile + " -std=" + standard + " -pedantic -Wall " + optimization + common + SimdOptions(request.Simd) + (request.Threads ? threadOption : "")
				+ Options(request.IncludeDirectories, request.Defines);
			foreach (string directory in request.ThirdParty.SelectMany(thirdParty => thirdParty.PublicIncludeDirectories))
			{
				options += " -isystem \"" + directory.TrimEnd('\\', '/').Replace('\\', '/') + "\"";
			}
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
			objects.AddRange(request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + objectExtension)));
		}

		// ---- link ----
		{
			string executablePath = Path.Combine(request.OutputDirectory, request.Name + ExecutableExtension);
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			// The Clang of Windows links with the linker of Visual Studio, and a library is given to that
			// linker as it is named, so that it looks the library up where it looks for libraries
			// (user32.lib), as with cl: Clang would take the name for a file and look for it itself. What
			// begins with '-' is an option of Clang (-luser32). Everywhere else the compiler gets the value.
			bool linkerNames = compiler == CCompiler.Clang && OperatingSystem.IsWindows();
			string arguments = "@\"" + responseFile + "\" -o \"" + executablePath + "\""
				+ (request.Configuration == CBuildConfiguration.Release ? "" : " -g")
				+ (request.Threads ? threadOption : "")
				+ string.Concat(request.Libraries.Select(library => linkerNames && !library.StartsWith('-') ? " -Xlinker \"" + library + "\"" : " \"" + library + "\""))
				+ (OperatingSystem.IsWindows() ? "" : " -lm")
				// dlopen of il2x_interop.c: a library of its own before glibc 2.34, an empty one since
				+ (OperatingSystem.IsLinux() ? " -ldl" : "");
			var (exitCode, text) = Run(tool, arguments, request.ObjectDirectory, environment);
			output.Append(text);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? executablePath : null, output.ToString());
		}
	}

	public override CBuildResult BuildStaticLibrary(CStaticLibraryRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		string tool = Locate()!;
		var environment = ToolEnvironment;

		// the archiver that comes with the compiler, then the one of the system; on Windows only the first,
		// like the compiler itself is not looked for on PATH there
		string? archiver = FindOnPath("llvm-ar", Path.GetDirectoryName(tool))
			?? (OperatingSystem.IsWindows() ? null : FindOnPath("ar", Environment.GetEnvironmentVariable("PATH")));
		if (archiver == null)
		{
			return new CBuildResult(false, null, OperatingSystem.IsWindows()
				? $"No archiver was found (llvm-ar next to {Path.GetFileName(tool)})"
				: $"No archiver was found (llvm-ar next to {Path.GetFileName(tool)}, or ar on PATH)");
		}

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);
		var output = new StringBuilder();

		string sources = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
		var (compileExit, compileText) = Run(tool, "-c -Wall -O2 -DNDEBUG" + Options([], request.Defines) + " @\"" + sources + "\"", request.ObjectDirectory, environment);
		output.Append(compileText);
		if (compileExit != 0) return new CBuildResult(false, null, output.ToString());

		string library = Path.Combine(request.OutputDirectory, OperatingSystem.IsWindows() ? request.Name + ".lib" : "lib" + request.Name + ".a");
		var (exitCode, text) = Archive(archiver, library,
			request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".o")), request.ObjectDirectory, environment);
		output.Append(text);
		return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString());
	}

	/// <summary>
	/// Clang and GCC only compile an intrinsic when its instruction set is switched on, and then also use the
	/// instruction set for ordinary code. The level therefore has to match the CPUs the program runs on.
	/// </summary>
	internal static string SimdOptions(SimdDescription simd)
	{
		var builder = new StringBuilder();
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

				// NEON is always there on ARM64 and an option of the floating point unit on 32 bit ARM
				InstructionSet.AdvSimd when simd.Architecture == TargetArchitecture.Arm => "-mfpu=neon",
				_ => null
			};
			if (option != null) builder.Append(' ').Append(option);
		}
		return builder.ToString();
	}

	private static string Options(IEnumerable<string> includeDirectories, IEnumerable<string> defines)
	{
		var builder = new StringBuilder();
		foreach (string directory in includeDirectories) builder.Append(" -I\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
		foreach (string define in defines) builder.Append(" -D").Append(define);
		return builder.ToString();
	}
}
