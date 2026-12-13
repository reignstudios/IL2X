using System.Text;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>
/// Clang and GCC, which share their command line. Generated code is compiled with -std=c89 -pedantic,
/// which makes these compilers the check that the output really is C89.
/// Clang can build a package for the JIT of LLVM instead of an executable, see GnuToolchain.LlvmJit.cs.
/// </summary>
internal sealed partial class GnuToolchain : CToolchain
{
	private readonly CCompiler compiler;
	private readonly LlvmJitOptions? jit;
	private readonly CToolLocations? tools;
	private string? executable;
	private bool located;

	public GnuToolchain(CCompiler compiler, LlvmJitOptions? jit = null, CToolLocations? tools = null)
	{
		if (jit != null && compiler != CCompiler.Clang) throw new ArgumentException("Only Clang compiles to LLVM bitcode", nameof(jit));
		this.compiler = compiler;
		this.jit = jit;
		this.tools = tools;
	}

	public override CCompiler Compiler => compiler;

	public override string Name => jit != null ? JitName : base.Name;

	private string? Locate()
	{
		if (located) return executable;
		located = true;

		string name = compiler == CCompiler.Clang ? "clang" : "gcc";

		// --gcc: the compiler that was named is the only one tried
		if (compiler == CCompiler.Gcc && tools?.Gcc is string given)
		{
			executable = File.Exists(given) ? Path.GetFullPath(given) : null;
			return executable;
		}

		// Explicit override (portable across Windows MinGW and Linux): IL2X_GCC / IL2X_CLANG, then CC when it names this tool.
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

		executable = FindOnPath(name, Environment.GetEnvironmentVariable("PATH"));

		// Visual Studio ships Clang as an optional component
		if (executable == null && compiler == CCompiler.Clang && VisualStudioEnvironment.Current is { } visualStudio)
		{
			string bundled = Path.Combine(visualStudio.InstallationPath, "VC", "Tools", "Llvm", "x64", "bin", "clang.exe");
			if (File.Exists(bundled)) executable = bundled;
		}

		// Windows: MinGW-w64 GCC of an MSYS2 install when it is not on PATH (same binary Linux finds via PATH).
		if (executable == null && compiler == CCompiler.Gcc && OperatingSystem.IsWindows())
		{
			executable = FindWindowsMingwGcc();
		}
		return executable;
	}

	/// <summary>
	/// Looks for <c>{ucrt64,mingw64,clang64}\bin\gcc.exe</c> under the MSYS2 root named by IL2X_MSYS2 / MSYS2_PATH,
	/// then under a per-user install (msys64 in the local application data folder), and last under the default
	/// install directory of MSYS2, <c>C:\msys64</c>.
	/// Preference order matches MSYS2 recommendations (UCRT64 first). Does not assume MSYS shell semantics.
	/// </summary>
	private static string? FindWindowsMingwGcc()
	{
		var roots = new List<string>();
		foreach (string? env in new[] { Environment.GetEnvironmentVariable("IL2X_MSYS2"), Environment.GetEnvironmentVariable("MSYS2_PATH") })
		{
			if (!string.IsNullOrWhiteSpace(env)) roots.Add(env);
		}
		roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "msys64"));
		roots.Add(@"C:\msys64");

		string[] environments = ["ucrt64", "mingw64", "clang64"];
		foreach (string root in roots.Distinct(StringComparer.OrdinalIgnoreCase))
		{
			foreach (string environment in environments)
			{
				string candidate = Path.Combine(root, environment, "bin", "gcc.exe");
				if (File.Exists(candidate)) return candidate;
			}
		}
		return null;
	}

	/// <summary>
	/// On Windows, Clang uses the headers and libraries of Visual Studio. For GCC, when the compiler was found
	/// outside PATH (e.g. MSYS2 MinGW-w64), put its <c>bin</c> first so as/ld and runtime DLLs resolve the same
	/// way they do when gcc is installed on PATH on Linux.
	/// </summary>
	private IReadOnlyDictionary<string, string>? ToolEnvironment
	{
		get
		{
			if (compiler == CCompiler.Clang && OperatingSystem.IsWindows()) return VisualStudioEnvironment.Current?.Variables;
			if (compiler != CCompiler.Gcc || !OperatingSystem.IsWindows()) return null;
			string? gcc = Locate();
			if (gcc == null) return null;
			string? bin = Path.GetDirectoryName(gcc);
			if (string.IsNullOrEmpty(bin)) return null;
			string path = Environment.GetEnvironmentVariable("PATH") ?? "";
			if (path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
				.Any(entry => string.Equals(entry.Trim().Trim('"'), bin, StringComparison.OrdinalIgnoreCase)))
			{
				return null; // already on PATH; inherit the process environment
			}
			var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
			{
				variables[entry.Key.ToString()!] = entry.Value?.ToString() ?? "";
			}
			variables["PATH"] = bin + Path.PathSeparator + path;
			return variables;
		}
	}

	public override bool IsAvailable(out string problem)
	{
		problem = Locate() != null ? ""
			: compiler == CCompiler.Clang ? "'clang' was not found on PATH"
			: tools?.Gcc is string given ? $"the gcc given with --gcc was not found: {given}"
			: OperatingSystem.IsWindows() ? "'gcc' was not found (pass --gcc <file>, set IL2X_GCC, put gcc on PATH, or install MSYS2 to C:\\msys64)"
			: "'gcc' was not found (pass --gcc <file>, set IL2X_GCC, or put gcc on PATH)";
		if (problem.Length == 0 && jit != null && LocateLlvmLibrary() == null) problem = LlvmLibraryProblem();
		return problem.Length == 0;
	}

	public override CBuildResult Build(CBuildRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		string tool = Locate()!;
		var environment = ToolEnvironment;
		var output = new StringBuilder();
		var objects = new List<string>();

		// Programs for the JIT of LLVM carry no debug information: the JIT does not make its code known to
		// debuggers, and the description of a thread local variable refers to the variable itself, which
		// does not exist where thread local storage is emulated (see il2x_jit.h).
		string optimization = request.Configuration == CBuildConfiguration.Release ? "-O2 -DNDEBUG" : jit != null ? "-O0" : "-O0 -g";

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

		// For the JIT of LLVM the compiler stops before it generates machine code: its output is LLVM bitcode
		string objectExtension = jit != null ? ".bc" : ".o";
		string compile = jit != null ? "-c -emit-llvm" : "-c";

		// The JIT places the program anywhere in memory, possibly far from the C library: its variables (stdout,
		// errno of some systems) must be reached the way a shared library reaches them. Windows has its own
		// mechanism for that, which the headers of its C library use.
		if (jit != null && !OperatingSystem.IsWindows()) common += " -fPIC";

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);

		// ---- third party ----
		foreach (var thirdParty in request.ThirdParty)
		{
			var defines = jit != null ? thirdParty.DefinesFor(compiler).Concat(thirdParty.JitDefines).ToList() : thirdParty.DefinesFor(compiler).ToList();
			string settings = optimization + (jit != null ? "|" + string.Join('|', thirdParty.JitDefines) : "");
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
				+ Options(request.IncludeDirectories, jit != null ? request.Defines.Append(CRuntimeFiles.JitDefine) : request.Defines);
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
		if (jit != null) return BuildJitPackage(request, tool, environment, objects, output);
		{
			string executablePath = Path.Combine(request.OutputDirectory, request.Name + ExecutableExtension);
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			string arguments = "@\"" + responseFile + "\" -o \"" + executablePath + "\""
				+ (request.Configuration == CBuildConfiguration.Release ? "" : " -g")
				+ (request.Threads ? threadOption : "")
				+ string.Concat(request.Libraries.Select(library => " \"" + library + "\""))
				+ (OperatingSystem.IsWindows() ? "" : " -lm")
				// dlopen of il2x_interop.c: a library of its own before glibc 2.34, an empty one since
				+ (OperatingSystem.IsLinux() ? " -ldl" : "");
			var (exitCode, text) = Run(tool, arguments, request.ObjectDirectory, environment);
			output.Append(text);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? executablePath : null, output.ToString());
		}
	}

	/// <summary>
	/// Clang and GCC only compile an intrinsic when its instruction set is switched on, and then also use the
	/// instruction set for ordinary code. The permutation therefore has to match the CPUs the program runs on.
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
				InstructionSet.Avx512Vbmi => "-mavx512vbmi",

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
