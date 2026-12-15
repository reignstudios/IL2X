using System.Diagnostics;
using System.Text;
using System.Xml.Linq;
using IL2X.Core;
using IL2X.Core.Emitters.C;
using IL2X.Core.Emitters.C.Toolchains;

namespace IL2X.CLI;

/// <summary>
/// The test command: builds the console programs under Tests/, compiles each with IL2X in every requested
/// configuration, runs the result and compares its exit code and output with what the test expects.
/// </summary>
internal static class TestCommand
{
	public const string Help = """
		IL2X.CLI test [options]

		Builds the test programs, compiles them with IL2X, runs them and checks exit code and output.
		A test is a console project in the tests directory. Its project file states the expected exit
		code (<IL2XExpectedExitCode>, default 0), optional program arguments (<IL2XArguments>,
		separated by ';'), an optional size limit for manifest resources that become part of the
		executable (<IL2XEmbedResources>, see --embed-resources of 'help publish'), the assemblies and
		types that stay reflectable (<IL2XReflect>, see --reflect of 'help publish') and messages the
		compiler has to give for the program (<IL2XExpectedDiagnostics>, one per line as printed); a file
		ExpectedOutput.txt next to it holds the expected standard output and
		a file Input.txt what the program reads from its standard input (empty when there is no file).
		A test whose output depends on the SIMD permutation has one file per permutation instead,
		named after its instruction sets: ExpectedOutput.none.txt, ExpectedOutput.sse2.txt, ...
		The compiler is given the assembly of a test; with <IL2XInput> in the project file it is given
		the executable of the program instead ('launcher') or the program published as a single file
		('single-file', which the project publishes to the directory 'single' of its output).
		The P/Invoke methods the linker binds are items of the project file under the names .NET Native
		AOT gives them: <DirectPInvoke Include="library" /> or "library!function", and
		<DirectPInvokeList Include="file" /> (see --direct-pinvoke of 'help publish'). A static library
		that becomes part of the program is the item <NativeLibrary Include="file" /> (--native-library).
		A test has no library for every compiler, so it names a C source there instead (Native.c), which
		is built into a static library with the compiler of the run before the program is linked.
		A test for a program the compiler has to refuse lists the errors (<IL2XExpectedErrors>, one per
		line as printed): it passes when no executable is built and every one of them was given.

		Options:
		  --tests <dir>            Directory with the test projects (default: 'Tests', found automatically).
		  --filter <text>          Only run tests whose name contains the text. Repeatable.
		  --compiler <list>        C compilers to test: msvc, clang, gcc, wasm, asmjs, pnacl, nacl
		                           (default: every installed desktop one). Hosted compilers are only used when named.
		                           gcc is not supported on Windows and is an error there.
		  --gc <list>              Garbage collectors to test: portable, boehm, none
		                           (default: portable). Boehm only on Windows, macOS, and Linux.
		  --gc-stress              PortableGC: collect on every managed allocation (compile-time).
		  --platform <name>        OS / API floor: win-11, win-10, win-7, linux, macos
		                           (default: inferred from the host OS). Same meaning as publish --platform.
		  --layout <list>          Output layouts to test: types, single (default: types).
		  --simd <list>            SIMD permutations to test, see 'help publish' (default: baseline). Permutations
		                           the CPU of this machine cannot run are skipped.
		  --configuration <cfg>    debug or release (default: release).
		  --ide <vs>               Also generate IDE projects for every test.
		  --no-build-tests         Do not rebuild the test programs with dotnet first.
		  --timeout <seconds>      Time limit for one test run (default: 60).
		  --host <name>            Where the programs run instead of the default of their compiler:
		                           firefox: asm.js in headless Firefox instead of node (--firefox or IL2X_FIREFOX
		                           names firefox.exe). Only with --compiler asmjs.
		                           chrome: NaCl and PNaCl in a page of a Chrome that still has Native Client
		                           instead of sel_ldr (--chrome or IL2X_CHROME names its chrome.exe). Only with
		                           --compiler nacl and pnacl. Tests that need arguments or standard input are
		                           skipped.
		  --3rdparty <dir>         The 3rdParty directory with native libraries (default: found automatically).
		  --gcc, --clang, --emsdk, --emsdk-node, --asmjs-emsdk, --nacl-sdk, --nacl-sel-ldr, --python27, --firefox,
		  --chrome
		                           Where a compiler, its SDK or the tool that runs its output is, as in
		                           'help publish' (default: the environment variable of the tool, then PATH).
		  --remove-bounds-checks, --remove-null-checks, --no-stack-nulling, --no-inline, --no-optimize
		                           Compile the tests with these pipeline options.
		  -v, --verbose            Print compiler warnings and the output of failed builds in full.
		""";

	/// <param name="ProgramPath">What the compiler is given: the assembly of the test, its launcher or its single-file app.</param>
	private sealed record TestCase(string Name, string ProjectDirectory, string ProgramPath, int ExpectedExitCode, string? ExpectedOutput, byte[] Input, string[] Arguments)
	{
		/// <summary>The size limit of manifest resources that are part of the executable, or null for the default of the target.</summary>
		public long? MaxEmbeddedResourceSize { get; init; }

		/// <summary>The assemblies and types the program is compiled with as reflectable.</summary>
		public string[] Reflectable { get; init; } = [];

		/// <summary>Messages the compiler has to give for the program, each as it is printed ("warning: ...").</summary>
		public string[] ExpectedDiagnostics { get; init; } = [];

		/// <summary>Errors the compiler has to end with for the program, each as it is printed ("error: ..."): such a test builds no executable.</summary>
		public string[] ExpectedErrors { get; init; } = [];

		/// <summary>The P/Invoke methods the linker binds (DirectPInvoke items) and the files that list more (DirectPInvokeList items).</summary>
		public string[] DirectPInvokes { get; init; } = [];
		public string[] DirectPInvokeLists { get; init; } = [];

		/// <summary>The static libraries that become part of the program (NativeLibrary items): library files, or C sources to build one from.</summary>
		public string[] NativeLibraries { get; init; } = [];

		/// <summary>The output expected from a SIMD permutation: its own file when the test has one, otherwise the common one.</summary>
		public string? ExpectedOutputFor(SimdDescription simd) => ExpectedOutputFor(simd, compiler: null);

		/// <summary>Hosted compilers may have ExpectedOutput.wasm.txt / .hosted.txt / .unix.txt before the desktop file.</summary>
		public string? ExpectedOutputFor(SimdDescription simd, CCompiler? compiler, bool singleFile = false, bool gcStress = false)
		{
			if (gcStress)
			{
				string stressPath = Path.Combine(ProjectDirectory, "ExpectedOutput.stress.txt");
				if (File.Exists(stressPath)) return Normalize(File.ReadAllText(stressPath));
			}
			if (compiler is CCompiler hosted && HostedPlatform.IsHosted(hosted))
			{
				foreach (string suffix in HostedPlatform.ExpectedOutputSuffixes(hosted, singleFile))
				{
					string hostedPath = Path.Combine(ProjectDirectory, "ExpectedOutput." + suffix + ".txt");
					if (File.Exists(hostedPath)) return Normalize(File.ReadAllText(hostedPath));
				}
			}
			foreach (string name in new[] { simd.Name, simd.CanonicalName })
			{
				string path = Path.Combine(ProjectDirectory, "ExpectedOutput." + name + ".txt");
				if (File.Exists(path)) return Normalize(File.ReadAllText(path));
			}
			return ExpectedOutput;
		}
	}

	/// <param name="Simd">The SIMD permutation, or null for the default of the target (not part of the name then).</param>
	private sealed record Variant(CGarbageCollector GarbageCollector, bool SingleFile, SimdDescription? Simd)
	{
		public string Name => GarbageCollector.ToString().ToLowerInvariant() + "-" + (SingleFile ? "single" : "types") + (Simd != null ? "-" + Simd.Name : "");
	}

	public static int Run(string[] arguments)
	{
		var reader = new ArgumentReader(arguments, 1);
		string? testsDirectory = null;
		string? thirdParty = null;
		var filters = new List<string>();
		var compilers = new List<CCompiler>();
		var collectors = new List<CGarbageCollector>();
		var layouts = new List<bool>();
		string? simdList = null;
		var configuration = CBuildConfiguration.Release;
		var optimization = new OptimizationDescription();
		var tools = new CToolLocations();
		bool visualStudio = false;
		bool buildTests = true;
		bool verbose = false;
		bool gcStress = false;
		PlatformDescription? platform = null;
		PortableGcRootingMode? portableGcRootingOverride = null;
		bool? verifyGcRooting = null;
		int timeoutSeconds = 60;
		bool firefox = false;
		bool chrome = false;

		while (reader.HasMore)
		{
			string option = reader.Next();
			if (CommandLine.TryParseOptimizationOption(option, optimization)) continue;
			if (CommandLine.TryParseToolLocation(option, reader, tools)) continue;

			switch (option)
			{
				case "--tests": testsDirectory = reader.Value(option); break;
				case "--filter": filters.Add(reader.Value(option)); break;
				case "--compiler": compilers.AddRange(CommandLine.ParseCompilers(reader.Value(option))); break;
				case "--configuration": configuration = CommandLine.ParseConfiguration(reader.Value(option)); break;
				case "--3rdparty": thirdParty = reader.Value(option); break;
				case "--no-build-tests": buildTests = false; break;
				case "--simd": simdList = reader.Value(option); break;
				case "-v" or "--verbose": verbose = true; break;
				case "--platform": platform = CommandLine.ParsePlatform(reader.Value(option)); break;

				case "--gc":
					foreach (string name in CommandLine.Split(reader.Value(option))) collectors.Add(CommandLine.ParseGarbageCollector(name));
					break;
				case "--gc-stress": gcStress = true; break;
				/* Undocumented suite/debug overrides — root mode is the internal platform table. */
				case "--portable-gc-rooting":
					portableGcRootingOverride = CommandLine.ParsePortableGcRooting(reader.Value(option));
					break;
				case "--verify-gc-rooting": verifyGcRooting = true; break;
				case "--no-verify-gc-rooting": verifyGcRooting = false; break;

				case "--layout":
					foreach (string name in CommandLine.Split(reader.Value(option)))
					{
						layouts.Add(name.ToLowerInvariant() switch
						{
							"types" => false,
							"single" => true,
							_ => throw new UsageException($"Unknown layout '{name}' (expected types or single)")
						});
					}
					break;

				case "--ide":
					foreach (string ide in CommandLine.Split(reader.Value(option)))
					{
						if (ide.ToLowerInvariant() is not ("vs" or "visualstudio")) throw new UsageException($"Unknown IDE '{ide}' (expected vs)");
						visualStudio = true;
					}
					break;

				case "--timeout":
				{
					string value = reader.Value(option);
					if (!int.TryParse(value, out timeoutSeconds) || timeoutSeconds <= 0) throw new UsageException($"'{value}' is not a valid timeout");
					break;
				}

				case "--host":
				{
					string value = reader.Value(option);
					string host = value.ToLowerInvariant();
					if (host != "node" && host != "firefox" && host != "chrome") throw new UsageException($"Unknown host '{value}' (expected node, firefox or chrome)");
					firefox = host == "firefox";
					chrome = host == "chrome";
					break;
				}

				default: throw new UsageException($"Unknown option '{option}'");
			}
		}
		if (firefox && (compilers.Count == 0 || compilers.Any(compiler => compiler != CCompiler.AsmJs)))
			throw new UsageException("--host firefox runs asm.js programs only; use it with --compiler asmjs alone");
		if (chrome && (compilers.Count == 0 || compilers.Any(compiler => compiler != CCompiler.PNaCl && compiler != CCompiler.NaCl)))
			throw new UsageException("--host chrome runs NaCl and PNaCl programs only; use it with --compiler nacl, --compiler pnacl or both, and no other");

		// ---- what to run ----
		testsDirectory = testsDirectory != null ? Path.GetFullPath(testsDirectory) : FindTestsDirectory();
		if (testsDirectory == null || !Directory.Exists(testsDirectory))
		{
			Console.Error.WriteLine("error: The tests directory was not found. Pass it with --tests <dir>.");
			return 1;
		}

		// the options that decide how a compiler builds (and what its results are listed as)
		var options = new CTargetDescription { GcStress = gcStress, Tools = tools };
		string ToolchainName(CCompiler compiler) => CToolchain.Create(compiler, options).Name;

		if (compilers.Count == 0)
		{
			foreach (var compiler in CommandLine.AllCompilers)
			{
				var toolchain = CToolchain.Create(compiler, options);
				if (toolchain.IsAvailable(out string problem)) compilers.Add(compiler);
				else Console.WriteLine($"Skipping {toolchain.Name}: {problem}");
			}
			if (compilers.Count == 0)
			{
				Console.Error.WriteLine($"error: No C compiler was found (looked for {CommandLine.AllCompilerNames}).");
				return 1;
			}
		}
		compilers = compilers.Distinct().ToList();
		foreach (var compiler in compilers)
		{
			if (HostedPlatform.CanUseCompiler(compiler, out string reason)) continue;
			Console.Error.WriteLine("error: " + reason);
			return 1;
		}

		if (collectors.Count == 0)
			collectors.Add(HostedPlatform.DefaultGarbageCollectorFor(compilers));
		if (layouts.Count == 0) layouts.Add(false);
		var permutations = new List<SimdDescription?>();
		if (simdList != null)
		{
			foreach (var permutation in CommandLine.ParseSimd(simdList, SimdDescription.HostArchitecture))
			{
				if (permutation.CanRunOnHost) permutations.Add(permutation);
				else Console.WriteLine($"Skipping the SIMD permutation '{permutation.Name}': the CPU of this machine does not support it");
			}
			if (permutations.Count == 0)
			{
				Console.Error.WriteLine("error: None of the SIMD permutations can run on this machine.");
				return 1;
			}
		}
		else
		{
			permutations.Add(null);
		}

		var variants = new List<Variant>();
		foreach (var collector in collectors.Distinct())
		{
			foreach (bool singleFile in layouts.Distinct())
			{
				foreach (var permutation in permutations) variants.Add(new Variant(collector, singleFile, permutation));
			}
		}

		// ---- build the test programs ----
		if (buildTests && !BuildTestPrograms(testsDirectory, verbose)) return 1;

		var tests = FindTests(testsDirectory, filters);
		if (tests.Count == 0)
		{
			Console.Error.WriteLine($"error: No tests were found in {testsDirectory}" + (filters.Count != 0 ? " that match the filter" : ""));
			return 1;
		}

		// A test cannot name its own compiler, so the error for gcc on Windows is checked here in every run.
		if (OperatingSystem.IsWindows() && GccRefusalProblem(tests[0], testsDirectory) is string refusalProblem)
		{
			Console.Error.WriteLine("error: The compiler has to refuse gcc on Windows: " + refusalProblem);
			return 1;
		}

		// ---- compile and run ----
		string compilerNames = string.Join(", ", compilers.Select(ToolchainName)) + (firefox ? " in Firefox" : chrome ? " in Chrome" : "");
		Console.WriteLine($"Running {tests.Count} tests with {compilerNames} in {variants.Count} configuration(s): {string.Join(", ", variants.Select(variant => variant.Name))}");
		Console.WriteLine();

		int passed = 0;
		int skipped = 0;
		var failures = new List<string>();
		var skipReasons = new Dictionary<string, int>(StringComparer.Ordinal);
		var stopwatch = Stopwatch.StartNew();
		bool hostedRun = compilers.All(HostedPlatform.IsHosted);

		var nativeLibraries = new Dictionary<(string Source, CCompiler Compiler), CBuildResult>();

		foreach (var test in tests)
		{
			// A native library that is built from C source is built by the compiler that links it, so a test
			// with one is compiled for one compiler at a time.
			List<List<CCompiler>> compilerSets = test.NativeLibraries.Any(IsCSource) ? compilers.Select(compiler => new List<CCompiler> { compiler }).ToList() : [compilers];

			foreach (var variant in variants)
			foreach (var compilerSet in compilerSets)
			{
				// Skip before compiling when every requested compiler cannot run this test.
				PortableGcRootingMode RootingFor(CCompiler compiler) =>
					portableGcRootingOverride ?? CTargetDescription.PortableGcRootingForCompiler(compiler);
				var runnable = compilerSet.Where(compiler => HostedPlatform.CanRunTest(test.Name, compiler, variant.GarbageCollector, RootingFor(compiler), out _)).ToList();
				foreach (var compiler in compilerSet.Except(runnable))
				{
					HostedPlatform.CanRunTest(test.Name, compiler, variant.GarbageCollector, RootingFor(compiler), out string reason);
					string label = $"{test.Name} [{ToolchainName(compiler)}, {variant.Name}]";
					++skipped;
					skipReasons[reason] = skipReasons.GetValueOrDefault(reason) + 1;
					Console.WriteLine($"SKIP  {label}: {reason}");
				}
				if (runnable.Count == 0) continue;

				var target = new CTargetDescription
				{
					GarbageCollector = variant.GarbageCollector,
					SingleFile = variant.SingleFile,
					Configuration = configuration,
					GcStress = options.GcStress,
					Tools = tools,
					VerifyGcRooting = verifyGcRooting ?? true,
					Platform = platform ?? PlatformDescription.HostDefault
				};
				target.Compilers.AddRange(runnable);
				if (portableGcRootingOverride is { } rootingOverride)
				{
					target.PortableGcRooting = rootingOverride;
					target.PortableGcRootingOverride = true;
				}
				else target.ApplyPortableGcRootingForCompilers();
				if (test.MaxEmbeddedResourceSize is long resourceLimit) target.MaxEmbeddedResourceSize = resourceLimit;
				if (hostedRun) target.Simd.Add(SimdDescription.None);
				else if (variant.Simd != null) target.Simd.Add(variant.Simd);
				if (visualStudio) target.IdeProjects.Add(CIdeProject.VisualStudio);

				var description = new CompilerDescription
				{
					InputAssemblyPath = test.ProgramPath,
					OutputDirectory = Path.Combine(testsDirectory, "out", test.Name, variant.Name),
					ThirdPartyDirectory = thirdParty,
					// a test must compile completely: code that would throw at run time is a failure here
					TreatUnsupportedCodeAsError = true
				};
				description.Optimization.OptimizeIL = optimization.OptimizeIL;
				description.Optimization.InlineMethods = optimization.InlineMethods;
				description.Optimization.RemoveBoundsChecks = optimization.RemoveBoundsChecks;
				description.Optimization.RemoveNullChecks = optimization.RemoveNullChecks;
				description.Optimization.DisableStackNulling = optimization.DisableStackNulling;
				description.Reflectable.AddRange(test.Reflectable);
				description.DirectPInvokes.AddRange(test.DirectPInvokes);
				description.DirectPInvokeLists.AddRange(test.DirectPInvokeLists);
				description.Targets.Add(target);

				string? nativeProblem = null;
				foreach (string library in test.NativeLibraries)
				{
					if (!IsCSource(library))
					{
						target.NativeLibraries.Add(library);
						continue;
					}

					var key = (library, runnable[0]);
					if (!nativeLibraries.TryGetValue(key, out var built))
					{
						var toolchain = CToolchain.Create(runnable[0], target);
						string directory = Path.Combine(testsDirectory, "out", test.Name, "native", toolchain.Name);
						var request = new CStaticLibraryRequest
						{
							Name = Path.GetFileNameWithoutExtension(library),
							ObjectDirectory = Path.Combine(directory, "obj"),
							OutputDirectory = directory
						};
						request.Sources.Add(library);
						nativeLibraries[key] = built = toolchain.BuildStaticLibrary(request);
					}
					if (built.Success) target.NativeLibraries.Add(built.ExecutablePath!);
					else nativeProblem ??= $"The native library of {Path.GetFileName(library)} was not built:\n{built.Output.Trim()}";
				}

				CompilationResult result;
				try
				{
					if (nativeProblem != null)
					{
						result = new CompilationResult();
						result.Diagnostics.Error(nativeProblem);
					}
					else result = new Compiler().Compile(description);
				}
				catch (Exception exception)
				{
					// a crash of the compiler is a failure of this test, not of the test run
					result = new CompilationResult();
					result.Diagnostics.Error("Internal compiler error: " + exception);
				}

				var executables = result.Targets.SelectMany(emitted => emitted.Executables).ToDictionary(executable => executable.Toolchain, executable => executable.Path);
				foreach (var compiler in runnable)
				{
					string toolchain = ToolchainName(compiler);
					string label = $"{test.Name} [{toolchain}{(firefox ? "/firefox" : chrome ? "/chrome" : "")}, {variant.Name}]";
					string? failure;

					if (test.ExpectedErrors.Length != 0)
					{
						// a program the compiler has to refuse: there is nothing to run
						var said = result.Diagnostics.All.Select(diagnostic => diagnostic.ToString()).ToHashSet();
						string? unsaid = test.ExpectedErrors.FirstOrDefault(expected => !said.Contains(expected));
						if (executables.ContainsKey(toolchain)) failure = "was built, but the compiler has to refuse the program with: " + test.ExpectedErrors[0];
						else if (unsaid != null) failure = "the compiler did not say: " + unsaid + "\nit said:\n" + DescribeErrors(result.Diagnostics, toolchain, verbose);
						else failure = null;
					}
					else if (executables.TryGetValue(toolchain, out string? executable))
					{
						// Build may succeed for another --arch; only run when it matches this machine's native family.
						if (!HostedPlatform.IsHosted(compiler)
							&& target.Architecture != SimdDescription.HostArchitecture)
						{
							++skipped;
							string reason = $"compiled for {target.Architecture}; host is {SimdDescription.HostArchitecture} (native architecture required at launch)";
							skipReasons[reason] = skipReasons.GetValueOrDefault(reason) + 1;
							Console.WriteLine($"SKIP  {label}: {reason}");
							continue;
						}
						if (chrome && (test.Arguments.Length != 0 || test.Input.Length != 0))
						{
							++skipped;
							string reason = "needs arguments or standard input, which a Native Client module in a page does not get";
							skipReasons[reason] = skipReasons.GetValueOrDefault(reason) + 1;
							Console.WriteLine($"SKIP  {label}: {reason}");
							continue;
						}
						var expectedSimd = hostedRun ? SimdDescription.None : (variant.Simd ?? target.DefaultSimd);
						string? expected = test.ExpectedOutputFor(expectedSimd, compiler, variant.SingleFile, options.GcStress);
						failure = firefox ? RunTestInFirefox(test, executable, expected, timeoutSeconds, tools)
							: chrome ? RunTestInChrome(test, compiler, executable, expected, timeoutSeconds, tools)
							: RunTest(test, compiler, executable, expected, timeoutSeconds, tools);
					}
					else
					{
						failure = "did not compile\n" + DescribeErrors(result.Diagnostics, toolchain, verbose);
					}

					if (failure == null)
					{
						var printed = result.Diagnostics.All.Select(diagnostic => diagnostic.ToString()).ToHashSet();
						string? missing = test.ExpectedDiagnostics.FirstOrDefault(expected => !printed.Contains(expected));
						if (missing != null)
						{
							failure = "the compiler did not say: " + missing + "\nit said: "
								+ string.Join("\n          ", result.Diagnostics.All.Where(diagnostic => diagnostic.Summary || diagnostic.Severity != DiagnosticSeverity.Warning).Select(diagnostic => diagnostic.ToString()).DefaultIfEmpty("nothing"));
						}
					}

					if (failure == null)
					{
						++passed;
						Console.WriteLine($"PASS  {label}");
					}
					else
					{
						failures.Add(label);
						Console.WriteLine($"FAIL  {label}: {Indent(failure)}");
					}
				}

				if (verbose)
				{
					foreach (var diagnostic in result.Diagnostics.All.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning))
					{
						Console.WriteLine("      " + Indent(diagnostic.ToString()));
					}
				}
			}
		}

		Console.WriteLine();
		Console.WriteLine($"{passed} passed, {failures.Count} failed, {skipped} skipped in {stopwatch.Elapsed.TotalSeconds:F1}s");
		foreach (var pair in skipReasons.OrderByDescending(pair => pair.Value)) Console.WriteLine($"  skipped ({pair.Value}): {pair.Key}");
		foreach (string failure in failures) Console.WriteLine($"  failed: {failure}");
		return failures.Count == 0 ? 0 : 1;
	}

	/// <summary>
	/// Asks the compiler for a gcc build of a test, as publish does. Returns null when it gave the one error
	/// for that and wrote nothing, otherwise what it did instead.
	/// </summary>
	private static string? GccRefusalProblem(TestCase test, string testsDirectory)
	{
		const string expected = "error: gcc is not supported on Windows. Use --compiler msvc or --compiler clang.";
		string output = Path.Combine(testsDirectory, "out", test.Name, "gcc-refused");
		if (Directory.Exists(output)) Directory.Delete(output, recursive: true);

		var target = new CTargetDescription();
		target.Compilers.Add(CCompiler.Gcc);
		var description = new CompilerDescription { InputAssemblyPath = test.ProgramPath, OutputDirectory = output };
		description.Targets.Add(target);
		var result = new Compiler().Compile(description);

		string said = string.Join(" | ", result.Diagnostics.All.Select(diagnostic => diagnostic.ToString()).DefaultIfEmpty("nothing"));
		if (result.Success) return "the compilation succeeded";
		if (said != expected) return "it said: " + said;
		if (Directory.Exists(output)) return "it wrote to " + output;
		return null;
	}

	/// <summary>Runs one compiled test. Returns null when it behaved as expected, otherwise what went wrong.</summary>
	private static string? RunTest(TestCase test, CCompiler compiler, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools)
	{
		ProcessStartInfo startInfo = HostedPlatform.CreateStartInfo(compiler, executable, test.Arguments, tools)
			?? new ProcessStartInfo(executable)
			{
				WorkingDirectory = Path.GetDirectoryName(executable)!,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				StandardOutputEncoding = Encoding.UTF8,
				StandardErrorEncoding = Encoding.UTF8
			};
		if (HostedPlatform.IsHosted(compiler))
		{
			startInfo.StandardOutputEncoding = Encoding.UTF8;
			startInfo.StandardErrorEncoding = Encoding.UTF8;
		}
		else
		{
			foreach (string argument in test.Arguments) startInfo.ArgumentList.Add(argument);
		}

		using var process = new Process { StartInfo = startInfo };
		try
		{
			process.Start();
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			return $"could not be started: {exception.Message}";
		}

		var outputTask = process.StandardOutput.ReadToEndAsync();
		var errorTask = process.StandardError.ReadToEndAsync();

		// the input is always redirected and ended, so a test that reads more than it is given fails instead of waiting
		try
		{
			process.StandardInput.BaseStream.Write(test.Input, 0, test.Input.Length);
			process.StandardInput.Close();
		}
		catch (IOException)
		{
			// the program ended without reading all of its input
		}

		if (!process.WaitForExit(timeoutSeconds * 1000))
		{
			process.Kill(entireProcessTree: true);
			return $"did not finish within {timeoutSeconds} seconds";
		}
		process.WaitForExit();

		string output = Normalize(outputTask.Result);
		string error = Normalize(errorTask.Result);
		var problems = new StringBuilder();

		if (process.ExitCode != test.ExpectedExitCode)
		{
			problems.Append($"exit code {process.ExitCode} (0x{process.ExitCode:X8}), expected {test.ExpectedExitCode}\n");
		}
		if (expectedOutput != null && output != expectedOutput)
		{
			problems.Append(DescribeOutputDifference(expectedOutput, output));
		}
		if (problems.Length == 0) return null;

		if (error.Length != 0) problems.Append("standard error:\n").Append(error).Append('\n');
		return problems.ToString().TrimEnd();
	}

	/// <summary>Runs one compiled asm.js test in Firefox. Returns null when it behaved as expected, otherwise what went wrong.</summary>
	private static string? RunTestInFirefox(TestCase test, string script, string? expectedOutput, int timeoutSeconds, CToolLocations tools)
	{
		var run = HostedBrowserRunner.RunInFirefox(script, test.Arguments, test.Input, timeoutSeconds, out string problem, tools);
		return run == null ? problem : DescribeBrowserRun(test, run, expectedOutput);
	}

	/// <summary>
	/// Runs one compiled NaCl or PNaCl test in Chrome. NaCl: the .nexe sel_ldr runs. PNaCl: the .pexe next
	/// to that program, which Chrome translates itself. Returns null when it behaved as expected, otherwise
	/// what went wrong.
	/// </summary>
	private static string? RunTestInChrome(TestCase test, CCompiler compiler, string program, string? expectedOutput, int timeoutSeconds, CToolLocations tools)
	{
		bool portable = compiler == CCompiler.PNaCl;
		if (portable)
		{
			program = Path.ChangeExtension(program, ".pexe");
			if (!File.Exists(program)) return "there is no .pexe next to " + Path.ChangeExtension(program, ".nexe");
		}

		var run = HostedBrowserRunner.RunNaClInChrome(program, portable, timeoutSeconds, out string problem, tools);
		return run == null ? problem : DescribeBrowserRun(test, run, expectedOutput);
	}

	private static string? DescribeBrowserRun(TestCase test, BrowserRunResult run, string? expectedOutput)
	{
		string output = Normalize(new UTF8Encoding(false).GetString(run.Output));
		string error = Normalize(new UTF8Encoding(false).GetString(run.Error));
		var problems = new StringBuilder();
		if (run.ExitCode != test.ExpectedExitCode)
			problems.Append($"exit code {run.ExitCode} (0x{run.ExitCode:X8}), expected {test.ExpectedExitCode}\n");
		if (expectedOutput != null && output != expectedOutput)
			problems.Append(DescribeOutputDifference(expectedOutput, output));
		if (problems.Length == 0) return null;

		if (run.Note.Length != 0) problems.Append("browser: ").Append(run.Note).Append('\n');
		if (error.Length != 0) problems.Append("standard error:\n").Append(error).Append('\n');
		return problems.ToString().TrimEnd();
	}

	private static string DescribeOutputDifference(string expected, string actual)
	{
		string[] expectedLines = expected.Split('\n');
		string[] actualLines = actual.Split('\n');
		int line = 0;
		while (line < expectedLines.Length && line < actualLines.Length && expectedLines[line] == actualLines[line]) ++line;

		var text = new StringBuilder($"output differs at line {line + 1}\n");
		text.Append("  expected: ").Append(line < expectedLines.Length ? expectedLines[line] : "<end of output>").Append('\n');
		text.Append("  actual:   ").Append(line < actualLines.Length ? actualLines[line] : "<end of output>").Append('\n');
		return text.ToString();
	}

	/// <summary>The errors that explain why a toolchain produced no executable; long compiler output is cut unless verbose.</summary>
	private static string DescribeErrors(DiagnosticBag diagnostics, string toolchain, bool verbose)
	{
		const int MaxLines = 25;
		var errors = diagnostics.All.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).ToList();

		// with several compilers, only show the build output of this one; errors of IL2X itself concern all of them
		var own = errors.Where(error => error.Contains("with " + toolchain, StringComparison.Ordinal)).ToList();
		var general = errors.Where(error => !error.Contains("Building with ", StringComparison.Ordinal) && !error.Contains("Cannot build with ", StringComparison.Ordinal)).ToList();
		string[] lines = string.Join("\n", general.Concat(own)).Split('\n');

		if (verbose || lines.Length <= MaxLines) return string.Join("\n", lines);
		return string.Join("\n", lines.Take(MaxLines)) + $"\n... {lines.Length - MaxLines} more lines (use --verbose to see all)";
	}

	private static bool IsCSource(string file) => Path.GetExtension(file).Equals(".c", StringComparison.OrdinalIgnoreCase);

	private static string Normalize(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

	private static string Indent(string text) => text.Replace("\n", "\n      ");

	// ---- discovery ----

	private static string? FindTestsDirectory()
	{
		foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
		{
			for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
			{
				string candidate = Path.Combine(directory.FullName, "Tests");
				if (File.Exists(Path.Combine(candidate, TestsProjectFileName))) return candidate;
			}
		}
		return null;
	}

	private const string TestsProjectFileName = "Tests.proj";

	/// <summary>Builds every test program with one msbuild invocation (Tests.proj builds all projects below it).</summary>
	private static bool BuildTestPrograms(string testsDirectory, bool verbose)
	{
		string project = Path.Combine(testsDirectory, TestsProjectFileName);
		if (!File.Exists(project))
		{
			Console.Error.WriteLine($"error: {project} was not found; it builds the test programs. Use --no-build-tests when they are built already.");
			return false;
		}

		Console.WriteLine("Building the test programs...");
		var startInfo = new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = testsDirectory,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		foreach (string argument in new[] { "msbuild", project, "-nologo", "-v:quiet", "-m" }) startInfo.ArgumentList.Add(argument);

		// the SDK that runs this tool must not be forced onto the child build
		startInfo.Environment.Remove("MSBuildSDKsPath");
		startInfo.Environment.Remove("MSBUILD_EXE_PATH");
		startInfo.Environment.Remove("MSBuildExtensionsPath");

		try
		{
			using var process = Process.Start(startInfo)!;
			var outputTask = process.StandardOutput.ReadToEndAsync();
			var errorTask = process.StandardError.ReadToEndAsync();
			process.WaitForExit();

			string output = (outputTask.Result + errorTask.Result).Trim();
			if (process.ExitCode != 0)
			{
				Console.Error.WriteLine(output);
				Console.Error.WriteLine("error: Building the test programs failed.");
				return false;
			}
			if (verbose && output.Length != 0) Console.WriteLine(output);
			return true;
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			Console.Error.WriteLine($"error: Could not run 'dotnet' to build the test programs: {exception.Message}");
			return false;
		}
	}

	private static List<TestCase> FindTests(string testsDirectory, List<string> filters)
	{
		var tests = new List<TestCase>();
		foreach (string directory in Directory.EnumerateDirectories(testsDirectory).Order(StringComparer.OrdinalIgnoreCase))
		{
			string name = Path.GetFileName(directory);
			string project = Path.Combine(directory, name + ".csproj");
			if (!File.Exists(project)) continue;
			if (filters.Count != 0 && !filters.Any(filter => name.Contains(filter, StringComparison.OrdinalIgnoreCase))) continue;

			string assembly = Path.Combine(testsDirectory, "bin", name, name + ".dll");
			if (!File.Exists(assembly))
			{
				Console.Error.WriteLine($"warning: Test '{name}' is skipped because it has not been built ({assembly} is missing)");
				continue;
			}

			var document = XDocument.Load(project);
			var properties = document.Descendants().Where(element => element.Parent?.Name.LocalName == "PropertyGroup").ToList();
			string? Property(string propertyName) => properties.LastOrDefault(element => element.Name.LocalName == propertyName)?.Value.Trim();

			// items the test names like .NET does; the project is not evaluated, so what they include is read as it is written
			var items = document.Descendants().Where(element => element.Parent?.Name.LocalName == "ItemGroup").ToList();
			string[] Items(string itemName) => items.Where(element => element.Name.LocalName == itemName)
				.SelectMany(element => CommandLine.SplitEntries(element.Attribute("Include")?.Value ?? "")).ToArray();

			int expectedExitCode = 0;
			string? exitCodeText = Property("IL2XExpectedExitCode");
			if (!string.IsNullOrEmpty(exitCodeText) && !int.TryParse(exitCodeText, out expectedExitCode))
			{
				throw new UsageException($"{project}: IL2XExpectedExitCode '{exitCodeText}' is not a number");
			}

			// the same program in the other forms a program has on disk
			string executableName = name + (OperatingSystem.IsWindows() ? ".exe" : "");
			string program = (Property("IL2XInput") ?? "").ToLowerInvariant() switch
			{
				"" or "assembly" => assembly,
				"launcher" => Path.Combine(testsDirectory, "bin", name, executableName),
				"single-file" => Path.Combine(testsDirectory, "bin", name, "single", executableName),
				_ => throw new UsageException($"{project}: IL2XInput '{Property("IL2XInput")}' is not assembly, launcher or single-file")
			};
			if (!File.Exists(program))
			{
				Console.Error.WriteLine($"warning: Test '{name}' is skipped because it has not been built ({program} is missing)");
				continue;
			}

			string expectedOutputPath = Path.Combine(directory, "ExpectedOutput.txt");
			string? expectedOutput = File.Exists(expectedOutputPath) ? Normalize(File.ReadAllText(expectedOutputPath)) : null;
			string inputPath = Path.Combine(directory, "Input.txt");
			byte[] input = File.Exists(inputPath) ? File.ReadAllBytes(inputPath) : [];
			string[] programArguments = (Property("IL2XArguments") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

			long? resourceLimit = null;
			string? resourceLimitText = Property("IL2XEmbedResources");
			if (!string.IsNullOrEmpty(resourceLimitText))
			{
				if (resourceLimitText.Equals("all", StringComparison.OrdinalIgnoreCase)) resourceLimit = -1;
				else if (resourceLimitText.Equals("none", StringComparison.OrdinalIgnoreCase)) resourceLimit = 0;
				else if (long.TryParse(resourceLimitText, out long limit) && limit >= 0) resourceLimit = limit;
				else throw new UsageException($"{project}: IL2XEmbedResources '{resourceLimitText}' is not a number of bytes, all or none");
			}

			tests.Add(new TestCase(name, directory, program, expectedExitCode, expectedOutput, input, programArguments)
			{
				MaxEmbeddedResourceSize = resourceLimit,
				Reflectable = CommandLine.SplitNames(Property("IL2XReflect") ?? ""),
				ExpectedDiagnostics = (Property("IL2XExpectedDiagnostics") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
				ExpectedErrors = (Property("IL2XExpectedErrors") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
				DirectPInvokes = Items("DirectPInvoke"),
				DirectPInvokeLists = Items("DirectPInvokeList").Select(file => Path.GetFullPath(file, directory)).ToArray(),
				NativeLibraries = Items("NativeLibrary").Select(file => Path.GetFullPath(file, directory)).ToArray()
			});
		}
		return tests;
	}
}
