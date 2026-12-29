using System.Diagnostics;
using System.Text;
using System.Xml.Linq;
using IL2X.Core;
using IL2X.Core.Emitters;
using IL2X.Core.Toolchains;
using IL2X.Emitter.C;
using IL2X.Emitter.C.Toolchains;
using IL2X.Emitter.LLVM;
using IL2X.Emitter.LLVM.Toolchains;

namespace IL2X.CLI;

/// <summary>
/// The test command: builds the console programs under Tests/, compiles each with IL2X for one target (the C
/// target with one C compiler, or the LLVM target) in every requested configuration, runs the result and
/// compares its exit code and output with what the test expects.
/// </summary>
internal static partial class TestCommand
{
	public const string Help = """
		il2x test [options]

		Builds the test programs, compiles them with IL2X, runs them and checks exit code and output.
		The build of the test programs defines the symbol IL2X, as the build of a project publish is given.
		A test is a console project in the tests directory. Its project file states the expected exit
		code (<IL2XExpectedExitCode>, default 0), optional program arguments (<IL2XArguments>,
		separated by ';'), an optional size limit for manifest resources that become part of the
		executable (<IL2XEmbedResources>, see --embed-resources of 'help publish'), the assemblies and
		types that stay reflectable (<IL2XReflect>, see --reflect of 'help publish') and messages the
		compiler has to give for the program (<IL2XExpectedDiagnostics>, one per line as printed); a file
		ExpectedOutput.txt next to it holds the expected standard output and
		a file Input.txt what the program reads from its standard input (empty when there is no file).
		A test whose output depends on the SIMD level can have a file for a run with that level
		next to it, named after the level: ExpectedOutput.x86-64-v1.txt, ...
		A test whose output differs on the LLVM target has ExpectedOutput.llvm.txt for it, and one
		whose output differs on the Java target ExpectedOutput.java.txt.
		A test that a known bug of a compiler fails names the bug, the line of its expected output the
		bug changes and what that line then reads (<KnownCompilerBug Include="name" Expected="line"
		Actual="line" />). A run whose compiler has that bug reports exactly that output as a known
		compiler bug, with a count of its own, and not as a failure.
		The compiler is given the assembly of a test; with <IL2XInput> in the project file it is given
		the executable of the program instead ('launcher') or the program published as a single file
		('single-file', which the project publishes to the directory 'single' of its output).
		The P/Invoke methods the linker binds are items of the project file under the names .NET Native
		AOT gives them: <DirectPInvoke Include="library" /> or "library!function", and
		<DirectPInvokeList Include="file" /> (see --direct-pinvoke of 'help publish'). A static library
		that becomes part of the program is the item <NativeLibrary Include="file" /> (--native-library).
		A test has no library for every compiler, so it names a C source there instead (Native.c), which
		is built into a static library with the compiler of the run before the program is linked.
		A test of library output says what its program is built as (<IL2XOutputType>library and
		<IL2XOutputLibrary>static or dynamic, the values of --output-type and --output-library of
		'help publish') and names the C file of the application that hosts it
		(<LibraryHost Include="Host.c" />): that file is built with the compiler of the run and linked
		with the library, and the host is what is run and compared. A dynamic library is copied next to
		the host. With <IL2XLibraryHostLoads>true the host is built without the library and loads it
		itself when it runs (LoadLibrary, dlopen). A project that names no kind is built as the kind
		publish writes when none is named, the dynamic one. A run for a hosted platform skips the test:
		those platforms build executables only.
		A library test of the Java target names a Java file (<LibraryHost Include="Host.java" />, a
		class Host without a package): a run with --compiler javac compiles it against the jar with the
		javac of the Java that runs the tests and starts its main with the jar on the class path. Such a
		test is skipped with every other compiler, and a test with a host in C is skipped with javac.
		A test for a program the compiler has to refuse lists the errors (<IL2XExpectedErrors>, one per
		line as printed): it passes when no executable is built and every one of them was given.
		A test of something only a special build of the runtime can show names the preprocessor
		definitions of that build (<IL2XDefines>, separated by ';', see --define of 'help publish').

		Options:
		  --tests <dir>            Directory with the test projects (default: 'Tests', found automatically).
		  --filter <text>          Only run tests whose name contains the text. Repeatable.
		  -c, --compiler <name>[-<version>]
		                           The compiler to test, which says what the tests are compiled to, as for
		                           publish: msvc, clang or gcc for C (default: the first one installed),
		                           llvm for LLVM IR, javac for the class files of a JVM. One per run: a list
		                           is an error. A version behind msvc, clang, gcc or llvm names the compiler
		                           of this machine that builds (msvc-14.29, clang-22, llvm-22), see 'help
		                           publish'. gcc is not supported on Windows and is an error there. A hosted
		                           platform (--platform wasm-2.0, asmjs, nacl, pnacl) is tested with its own
		                           compiler and needs no name.
		                           llvm is built with the Clang it finds on its own (the one of the Visual
		                           Studio LLVM toolset on Windows, the one on the PATH on Linux and macOS),
		                           in one layout. With it the options of a run are --tests, --filter, --gc
		                           (portable, none), --gc-stress, --gc-roots, --platform, --arch,
		                           --configuration, --optimization-level, --debug, --no-build-tests, --timeout,
		                           --3rdparty, --simd-level, --simd-vector, --simd-extension, --no-simd,
		                           --jit, --package, the pipeline options and --verbose: every other one is
		                           an error.
		                           javac compiles every test to a jar and runs it with a Java of this
		                           machine (--java-home). Its tests are in one of four groups: passed,
		                           failed, not yet (the test needs something the target does not have so
		                           far, by what the compiler says) and not for this target (native code, the
		                           collector of IL2X, instruction sets of a processor, unsafe code). With it
		                           the options of a run are --tests, --filter, --platform, --target, --arch,
		                           --configuration, --java-home, --no-build-tests, --timeout, --3rdparty, --no-inline,
		                           --no-optimize and --verbose: every other one is an error.
		  --target <name>          With --compiler javac: the Java the programs are written for, jvm-17 (the
		                           default and the only one so far). An error with every other compiler.
		  --java-home <dir>        Java target: the Java that runs the programs, by the directory its bin
		                           directory is in (default: the environment variable IL2X_JAVA_HOME, then
		                           java on the PATH, then JAVA_HOME). It has to be the release --target
		                           names or a newer one. One per run: another Java is another run.
		  --jit                    LLVM target, optimization levels 2 and 3: build every test with --jit and start it
		                           three times. The first start has to compile the program, the second and
		                           third have to run it from the cache without compiling. The cache of the
		                           run is Tests/out/jit/cache, emptied when the run starts.
		  --gc <list>              Garbage collectors to test: portable, boehm, none
		                           (default: portable). Boehm only on Windows, macOS, and Linux.
		  --gc-stress              PortableGC: collect on every managed allocation (compile-time).
		  --gc-roots <mode>        LLVM target, PortableGC: conservative (the default) or precise, see
		                           'help publish'. With precise, a test whose program starts threads or is
		                           called by native code is skipped, since such a program is not built yet,
		                           and LiveSlots runs. It writes into the directories of a run without it.
		  --platform <name>        The system the tests are built for, with its version: auto (the default: the
		                           system of this machine in its version), win-xp to win-11, linux-standard-6,
		                           linux-standard-7, mac-11 to mac-27, or a hosted platform (wasm-2.0, asmjs,
		                           nacl, pnacl). Same meaning as publish --platform. The tests of a system are
		                           built on that system, and they run on this machine when its system is of
		                           the version or a later one.
		  --optimization-level <0|1|2|3>
		                           How far the tests are optimized, see 'help publish' (default: 2).
		  --debug                  Build the tests with debug information, see 'help publish'.
		  --arch <name>            The processor the tests are built for: x64, x86, arm64, arm, riscv64, or none
		                           for a platform without a processor (wasm-2.0, asmjs, pnacl) (default: the one
		                           of this machine, none for such a platform). The compiler of the run has to build for it here
		                           (see --arch of 'help publish'). A program only runs on the processor it was
		                           built for, so the tests of another one are built and not run: they are
		                           skipped, or with --package made ready for a machine that can run them.
		  --package <dir>          Do not run the tests: put every program that was built into the directory,
		                           with its arguments, its input and what is expected of it, and with the
		                           script run-tests.sh. Copy the directory to the machine the programs are for
		                           and run the script there (sh run-tests.sh; it needs a POSIX shell and no
		                           IL2X, no .NET and no compiler), copy it back and give it to
		                           --package-results. The directory is emptied first. Desktop compilers of
		                           Linux and macOS only.
		  --package-results <dir>  Nothing is built: reads what run-tests.sh left in the directory of a package
		                           and says for every test whether it passed, as a test run does.
		  --layout <list>          Output layouts to test: types, single (default: types).
		  --simd-level <level>     The SIMD level the tests are built for, see 'help publish' (default: none).
		                           One value. The CPU of this machine has to have the level: nothing checks
		                           that, and a program built for more ends with an illegal instruction.
		  --simd-vector <type>=<set>[,...]
		                           Puts single vector types on other instructions, see 'help publish'. The CPU
		                           of this machine has to have the level this raises the build to.
		  --simd-extension <name>[,...]
		                           Instruction sets on top of the level, see 'help publish'. The CPU of this
		                           machine has to have each of them.
		  --no-simd                Build the tests without intrinsics, whatever else the command line says:
		                           --simd-level, --simd-vector and --simd-extension are dropped unread, with a
		                           note. The run is the default one.
		                           Always on for the hosted platforms, which have no intrinsics.
		  --configuration <name>   The configuration dotnet builds the test programs in (default: release).
		                           Any other one is written to Tests/bin/<Configuration>, so the programs of a
		                           default run stay what they are. It is the configuration of the C# build
		                           and of nothing else: the tests are compiled and run as without it. A run
		                           that is not optimized is --optimization-level 0, with --debug for debug
		                           information.
		  --ide <vs>               Also generate IDE projects for every test.
		  --no-build-tests         Do not rebuild the test programs with dotnet first.
		  --timeout <seconds>      Time limit for one test run (default: 60).
		  --host <name>            Where the programs run instead of the default of their compiler:
		                           chrome: NaCl and PNaCl in a page of a Chrome that still has Native Client
		                           instead of sel_ldr (--chrome or IL2X_CHROME names its chrome.exe). Only with
		                           --platform nacl or pnacl. Tests that need arguments or standard input are
		                           skipped.
		                           The defaults can be named too: node (wasm), firefox (asmjs). asm.js has no
		                           other host.
		  --3rdparty <dir>         The 3rdParty directory with native libraries (default: found automatically).
		  --firefox <file>         The Firefox that runs the asm.js programs (IL2X_FIREFOX): they run in a page of
		                           it, headless, on a temporary profile, and nowhere else. It has to be named:
		                           no installed Firefox is looked for, and a run of --platform asmjs without
		                           one is an error before any test. The run prints which Firefox it uses and
		                           its version. A program that Firefox does not compile as asm.js fails, with
		                           what Firefox said.
		  --gcc, --clang, --emsdk, --emsdk-node, --asmjs-emsdk, --nacl-sdk, --nacl-sel-ldr, --python27, --chrome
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

		/// <summary>Preprocessor definitions the program is compiled with (IL2XDefines), as --define of publish gives them.</summary>
		public string[] Defines { get; init; } = [];

		/// <summary>
		/// What known bugs of compilers do to the output of the test (KnownCompilerBug items): the name of the bug
		/// as its toolchain reports it (<see cref="CompilerIssue.Name"/>), the line of the expected output it
		/// changes and what that line reads with the bug. A run whose toolchain reported the bug counts exactly
		/// that output as a known compiler bug and not as a failure.
		/// </summary>
		public (string Issue, string Expected, string Actual)[] KnownCompilerBugs { get; init; } = [];

		/// <summary>
		/// What the program is built as (IL2XOutputType and IL2XOutputLibrary, as --output-type and --output-library
		/// of publish give them). A library is tested through the application that hosts it: <see cref="LibraryHost"/>.
		/// </summary>
		public OutputKind Output { get; init; } = OutputKind.Executable;

		/// <summary>
		/// The C source of the application that hosts a test built as a library (the LibraryHost item). It is
		/// built with the compiler of the run and linked with the library, and it is what the test runs. A
		/// test of the Java target names a Java source (<see cref="HostIsJava"/>).
		/// </summary>
		public string? LibraryHost { get; init; }

		/// <summary>The host application is written in Java: the test is one of the Java target, and of no other.</summary>
		public bool HostIsJava => LibraryHost != null && LibraryHost.EndsWith(".java", StringComparison.OrdinalIgnoreCase);

		/// <summary>
		/// The host application loads the library itself when it runs (IL2XLibraryHostLoads; LoadLibrary, dlopen):
		/// it is built without the library, which is put next to it. Only for a dynamic library.
		/// </summary>
		public bool HostLoadsLibrary { get; init; }

		/// <summary>
		/// The output expected from a run: ExpectedOutput.stress.txt under --gc-stress, ExpectedOutput.llvm.txt
		/// on the LLVM target (where it differs from the C target on purpose, see SPEC.md), for a hosted compiler
		/// ExpectedOutput.wasm.txt / .hosted.txt / .unix.txt, for a SIMD level ExpectedOutput.&lt;level&gt;.txt
		/// (with choices for vector types ExpectedOutput.&lt;level&gt;+&lt;choices&gt;.txt, the choices in the order
		/// vector64, vector128, vector256, vector512, vector: ExpectedOutput.x86-64-v3+vector256=sse4.2,vector=sse4.2.txt),
		/// and for a desktop program of Linux or macOS ExpectedOutput.linux.txt / .macos.txt, then .unix.txt
		/// (line ends, paths and what else those systems do differently, see SPEC.md),
		/// each when the test has it; otherwise the common file.
		/// </summary>
		public string? ExpectedOutputFor(SimdDescription simd, CCompiler? compiler, PlatformDescription platform, bool singleFile = false, bool gcStress = false, bool llvm = false)
		{
			if (gcStress)
			{
				string stressPath = Path.Combine(ProjectDirectory, "ExpectedOutput.stress.txt");
				if (File.Exists(stressPath)) return Normalize(File.ReadAllText(stressPath));
			}
			if (llvm)
			{
				string llvmPath = Path.Combine(ProjectDirectory, "ExpectedOutput.llvm.txt");
				if (File.Exists(llvmPath)) return Normalize(File.ReadAllText(llvmPath));
			}
			if (compiler is CCompiler hosted && HostedPlatform.IsHosted(hosted))
			{
				foreach (string suffix in HostedPlatform.ExpectedOutputSuffixes(hosted, singleFile))
				{
					string hostedPath = Path.Combine(ProjectDirectory, "ExpectedOutput." + suffix + ".txt");
					if (File.Exists(hostedPath)) return Normalize(File.ReadAllText(hostedPath));
				}
			}
			if (simd.IsEnabled)
			{
				string path = Path.Combine(ProjectDirectory, "ExpectedOutput." + simd.FullName + ".txt");
				if (File.Exists(path)) return Normalize(File.ReadAllText(path));

				// armv9-a is armv8-a with six instruction sets more: a test that has no file for such a build
				// has the output of the same build at armv8-a (the tests of an extension, whose output does
				// not depend on the level; SimdSupport, which prints the sets of the level, has its own file)
				const string newer = "armv9-a", older = "armv8-a";
				if (simd.Name == newer)
				{
					path = Path.Combine(ProjectDirectory, "ExpectedOutput." + older + simd.FullName[newer.Length..] + ".txt");
					if (File.Exists(path)) return Normalize(File.ReadAllText(path));
				}
			}
			if (!(compiler is CCompiler ofRun && HostedPlatform.IsHosted(ofRun)) && !platform.IsWindows)
			{
				foreach (string suffix in new[] { platform.SystemName, "unix" })
				{
					string unixPath = Path.Combine(ProjectDirectory, "ExpectedOutput." + suffix + ".txt");
					if (File.Exists(unixPath)) return Normalize(File.ReadAllText(unixPath));
				}
			}
			return ExpectedOutput;
		}
	}

	private sealed record Variant(CGarbageCollector GarbageCollector, bool SingleFile)
	{
		public string Name => GarbageCollector.ToString().ToLowerInvariant() + "-" + (SingleFile ? "single" : "types");
	}

	/// <summary>
	/// The options of a run for the LLVM target. Every other option is an error with it, so that none is given
	/// and then has no effect.
	/// </summary>
	private static readonly HashSet<string> llvmOptions =
	[
		"--tests", "--filter", "--gc", "--gc-stress", "--gc-roots", "--platform", "-c", "--compiler", "--configuration", "--optimization-level", "--debug", "--no-build-tests", "--timeout", "--3rdparty",
		"--simd-level", "--simd-vector", "--simd-extension", "--no-simd", "--jit", "--arch", "--package",
		"--remove-bounds-checks", "--remove-null-checks", "--no-stack-nulling", "--no-inline", "--no-optimize", "-v", "--verbose"
	];

	public static int Run(string[] arguments)
	{
		var reader = new ArgumentReader(arguments, 1);
		string? testsDirectory = null;
		string? thirdParty = null;
		var filters = new List<string>();
		var given = new List<string>();
		string? javaHome = null;
		var systemOptions = new SystemOptions();
		var buildOptions = new BuildOptions();
		var collectors = new List<CGarbageCollector>();
		var layouts = new List<bool>();
		var simdOptions = new SimdOptions();
		var optimization = new OptimizationDescription();
		var tools = new CToolLocations();
		bool visualStudio = false;
		bool buildTests = true;
		bool verbose = false;
		bool gcStress = false;
		bool jit = false;
		bool? preciseRootsNamed = null;
		PortableGcRootingMode? portableGcRootingOverride = null;
		bool? verifyGcRooting = null;
		int timeoutSeconds = 60;
		string? host = null;
		string? packageDirectory = null;
		string? packageResults = null;

		while (reader.HasMore)
		{
			string option = reader.Next();
			given.Add(option);
			if (CommandLine.TryParseOptimizationOption(option, optimization)) continue;
			if (CommandLine.TryParseToolLocation(option, reader, tools)) continue;
			if (simdOptions.TryRead(option, reader)) continue;
			if (systemOptions.TryRead(option, reader)) continue;
			if (buildOptions.TryRead(option, reader)) continue;

			switch (option)
			{
				case "--tests": testsDirectory = reader.Value(option); break;
				case "--filter": filters.Add(reader.Value(option)); break;
				case "--java-home": javaHome = reader.Value(option); break;
				case "--3rdparty": thirdParty = reader.Value(option); break;
				case "--no-build-tests": buildTests = false; break;
				case "-v" or "--verbose": verbose = true; break;
				case "--package": packageDirectory = reader.Value(option); break;
				case "--package-results": packageResults = reader.Value(option); break;

				case "--gc":
					foreach (string name in CommandLine.Split(reader.Value(option))) collectors.Add(CommandLine.ParseGarbageCollector(name));
					break;
				case "--gc-stress": gcStress = true; break;
				case "--gc-roots": preciseRootsNamed = CommandLine.ParseGcRoots(reader.Value(option)); break;
				case "--jit": jit = true; break;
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
					host = value.ToLowerInvariant();
					if (host != "node" && host != "firefox" && host != "chrome") throw new UsageException($"Unknown host '{value}' (expected node, firefox or chrome)");
					break;
				}

				default: throw new UsageException($"Unknown option '{option}'");
			}
		}
		if (packageResults != null)
		{
			if (given.Count != 1) throw new UsageException("--package-results reads the results of a package and builds nothing: it takes no other option");
			return CheckPackage(packageResults);
		}

		var (optimizationLevel, debugInformation) = buildOptions.Resolve();
		// the configuration of the C# build of the test programs, and of nothing that is generated from them
		string configuration = DotNetProject.ConfigurationOf(buildOptions.Configuration);

		// what the tests are compiled to and built for: read together, since each of the options depends on the others
		var system = systemOptions.Resolve();
		bool llvm = system.Target == EmitTarget.Llvm;
		bool java = system.Target == EmitTarget.Java;
		var platform = system.Platform;
		var architecture = system.Architecture;
		CCompiler? named = system.Compiler;
		LlvmTargetDescription.ClangVersion = llvm ? system.CompilerVersion : null;

		if (javaHome != null && !java) throw new UsageException("--java-home is an option of the Java target and needs --compiler javac");
		if (java) return RunJavaTests(testsDirectory, filters, given, system, configuration, javaHome, buildTests, verbose, timeoutSeconds, thirdParty, optimization);
		if (jit && !llvm) throw new UsageException("--jit is an option of the LLVM target and needs --compiler llvm");
		if (preciseRootsNamed != null && !llvm) throw new UsageException(CommandLine.GcRootsNeedsLlvm);
		bool preciseRoots = preciseRootsNamed == true;
		if (llvm)
		{
			CommandLine.RequireLlvmOptions(given, llvmOptions);
			foreach (var collector in collectors) CommandLine.ToLlvmGarbageCollector(collector);
			if (preciseRoots && collectors.Any(collector => collector != CGarbageCollector.Portable)) throw new UsageException(CommandLine.GcRootsNeedsPortable);
		}

		// asm.js programs run in Firefox and nowhere else
		bool firefox = named == CCompiler.AsmJs;
		bool chrome = host == "chrome";
		if (host == "firefox" && !firefox)
			throw new UsageException("--host firefox runs asm.js programs only; use it with --platform asmjs");
		if (firefox && host != null && host != "firefox")
			throw new UsageException($"asm.js programs run in Firefox only; --host {host} cannot be used with --platform asmjs");
		if (chrome && named != CCompiler.PNaCl && named != CCompiler.NaCl)
			throw new UsageException("--host chrome runs NaCl and PNaCl programs only; use it with --platform nacl or --platform pnacl");

		if (!java && !platform.IsHosted && !platform.IsOfThisMachine)
			throw new UsageException($"The tests of {platform.Id} are built on that system: a compiler of this machine builds for its own system");
		if (platform.IsHosted && packageDirectory != null)
			throw new UsageException("--package is for the programs of a system of a machine; the programs of a hosted platform run on this machine");
		if (packageDirectory != null && platform.IsWindows)
			throw new UsageException("--package makes a package for Linux and macOS: its script is a POSIX shell script");

		// every test is built once, for this level (a hosted compiler is only used when it is named)
		var simd = simdOptions.Resolve(architecture, named);

		// ---- what to run ----
		testsDirectory = testsDirectory != null ? Path.GetFullPath(testsDirectory) : FindTestsDirectory();
		if (testsDirectory == null || !Directory.Exists(testsDirectory))
		{
			Console.Error.WriteLine("error: The tests directory was not found. Pass it with --tests <dir>.");
			return 1;
		}

		// the options that decide how a compiler builds (and what its results are listed as)
		var options = new CTargetDescription { GcStress = gcStress, Tools = tools, Architecture = architecture, Platform = platform, CompilerVersion = llvm ? null : system.CompilerVersion };
		string ToolchainName(CCompiler compiler) => CToolchain.Create(compiler, options).Name;

		// The C compiler of the run, null in a run for the LLVM target, which has one toolchain and none to choose.
		CCompiler? compiler = null;
		string toolchain;
		string? firefoxPath = null;
		if (llvm)
		{
			// without the toolchain no test can be built: an error of the run, before anything is built, not of every test
			var probe = new LlvmTargetDescription
			{
				Jit = jit,
				OptimizationLevel = optimizationLevel,
				DebugInformation = debugInformation,
				Platform = platform,
				Architecture = architecture
			};
			if (!probe.CanBuild(out string cannotBuild))
			{
				Console.Error.WriteLine("error: " + cannotBuild);
				return 1;
			}
			toolchain = probe.TargetName;
		}
		else
		{
			// a run tests one compiler: the one that was named, else the first desktop one that is installed
			if (named == null)
			{
				named = CommandLine.FindDefaultCompiler(options);
				if (named == null)
				{
					Console.Error.WriteLine($"error: No C compiler that builds the tests for {platform.Id} and {architecture.ToString().ToLowerInvariant()} was found ({CommandLine.DesktopCompilerProblems(options)}).");
					return 1;
				}
			}
			else if (!HostedPlatform.IsHosted(named.Value) && (architecture != SimdDescription.HostArchitecture || options.CompilerVersion != null)
				&& !CToolchain.Create(named.Value, options).IsAvailable(out string cannotCross))
			{
				// a compiler that does not build for the processor, or is not there in the version that was named, is an error of the run, not of every test
				Console.Error.WriteLine("error: " + cannotCross);
				return 1;
			}
			compiler = named.Value;
			if (!HostedPlatform.CanUseCompiler(named.Value, out string unusable))
			{
				Console.Error.WriteLine("error: " + unusable);
				return 1;
			}
			// a level the compiler does not have is an error of the run, not of every test
			if (new CTargetDescription { Compiler = named.Value, Platform = platform, OptimizationLevel = optimizationLevel }.OptimizationProblem() is { } noLevel)
			{
				Console.Error.WriteLine("error: " + noLevel);
				return 1;
			}
			// no Firefox for the asm.js programs is an error of the run, before anything is built, not of every test
			if (firefox)
			{
				firefoxPath = HostedPlatform.FindFirefox(tools, out string noFirefox);
				if (firefoxPath == null)
				{
					Console.Error.WriteLine("error: " + noFirefox);
					return 1;
				}
			}
			toolchain = ToolchainName(named.Value);
		}
		if (collectors.Count == 0) collectors.Add(CGarbageCollector.Portable);
		if (layouts.Count == 0) layouts.Add(false);

		var variants = new List<Variant>();
		foreach (var collector in collectors.Distinct())
		{
			foreach (bool singleFile in layouts.Distinct()) variants.Add(new Variant(collector, singleFile));
		}

		// ---- build the test programs ----
		if (buildTests && !BuildTestPrograms(testsDirectory, configuration, verbose)) return 1;

		var tests = FindTests(testsDirectory, filters, configuration);
		if (tests.Count == 0)
		{
			Console.Error.WriteLine($"error: No tests were found in {testsDirectory}" + (filters.Count != 0 ? " that match the filter" : ""));
			return 1;
		}

		// A test cannot name its own compiler, so the error for gcc on Windows is checked here in every run of the C target.
		if (!llvm && OperatingSystem.IsWindows() && GccRefusalProblem(tests[0], testsDirectory) is string refusalProblem)
		{
			Console.Error.WriteLine("error: The compiler has to refuse gcc on Windows: " + refusalProblem);
			return 1;
		}

		TestPackage? package = null;
		if (packageDirectory != null)
		{
			package = new TestPackage(packageDirectory, timeoutSeconds);
			if (package.Begin() is string noPackage)
			{
				Console.Error.WriteLine("error: " + noPackage);
				return 1;
			}
		}

		// said once for the run, not for every test: the machine has no Visual C++ that is old enough for the platform
		IReadOnlyList<CompilerIssue> issuesOfRun;
		if (compiler == null)
		{
			if (OperatingSystem.IsWindows() && platform.IsWindows)
			{
				VisualStudioEnvironment.For(SimdDescription.HostArchitecture, platform, out string? platformNote);
				if (platformNote != null) Console.WriteLine("warning: " + platformNote);
			}
			var ofRun = new LlvmTargetDescription
			{
				OptimizationLevel = optimizationLevel,
				Platform = platform,
				Architecture = architecture,
				Simd = simd
			};
			issuesOfRun = ofRun.KnownIssues();
		}
		else
		{
			// and the known bugs of the compiler of the run, which the tests that meet them fail with
			var ofRun = CToolchain.Create(compiler.Value, options);
			issuesOfRun = ofRun.KnownIssues(simd, optimizationLevel);
		}
		foreach (var issue in issuesOfRun) Console.WriteLine("warning: " + issue.Text);

		// ---- compile and run ----
		Console.WriteLine($"{(package != null ? "Building" : "Running")} {tests.Count} tests with {toolchain}{(chrome ? " in Chrome" : "")} in {variants.Count} configuration(s): {string.Join(", ", variants.Select(variant => variant.Name))}{(preciseRoots ? ", precise roots" : "")}{(simd.IsEnabled ? ", simd " + simd.FullName + (simd.BuildLevel == simd.Name ? "" : " (build level " + simd.BuildLevel + ")") : "")}");
		if (firefoxPath != null)
			Console.WriteLine("The programs run in Firefox " + (HostedPlatform.FirefoxVersion(firefoxPath) ?? "of an unknown version") + ": " + firefoxPath);
		Console.WriteLine();

		int passed = 0;
		int skipped = 0;
		int packaged = 0;
		var failures = new List<string>();
		var skipReasons = new Dictionary<string, int>(StringComparer.Ordinal);
		// tests whose output was the one a known bug of the compiler of the run gives them, by the warning of that bug
		var knownBugs = new Dictionary<string, int>(StringComparer.Ordinal);
		var stopwatch = Stopwatch.StartNew();

		// the native libraries of the tests that are built from C source, by the compiler of the run
		var nativeLibraries = new Dictionary<string, CBuildResult>();
		var llvmNativeLibraries = new Dictionary<string, LlvmStaticLibraryResult>();

		// --jit: the cache of the run, empty at its start so that the first start of every program compiles,
		// and the one LLVM-C.dll all packages of the run share
		string jitDirectory = Path.Combine(testsDirectory, "out", "jit");
		string jitCache = Path.Combine(jitDirectory, "cache");
		bool jitCacheChecked = false;
		string? jitCacheProblem = null;   // of the test that was just run: empty when the cache did all it has to
		if (jit)
		{
			if (Directory.Exists(jitCache)) Directory.Delete(jitCache, recursive: true);
			Directory.CreateDirectory(jitCache);
		}

		foreach (var test in tests)
		{
			foreach (var variant in variants)
			{
				string label = $"{test.Name} [{toolchain}{(chrome ? "/chrome" : "")}, {variant.Name}]";

				// skip before compiling when the test cannot run in this configuration
				string unrunnable = NoLibraries;
				// a library, for a platform that builds none: one reason for every such test, whatever else it needs
				bool runnable = (test.Output == OutputKind.Executable || platform.BuildsLibraries)
					&& (compiler is CCompiler tested
						? HostedPlatform.CanRunTest(test.Name, tested, variant.GarbageCollector, portableGcRootingOverride ?? CTargetDescription.PortableGcRootingForCompiler(tested), out unrunnable)
						: CanRunLlvmTest(test.Name, variant.GarbageCollector, preciseRoots, out unrunnable));
				if (runnable && !platform.IsWindows && !(compiler is CCompiler ofHost && HostedPlatform.IsHosted(ofHost))
					&& WindowsOnlyTests.TryGetValue(test.Name, out string? windowsOnly))
				{
					runnable = false;
					unrunnable = windowsOnly;
				}
				if (runnable && !platform.IsWindows && WindowsLibraryTests.TryGetValue(test.Name, out string? windowsLibrary))
				{
					runnable = false;
					unrunnable = windowsLibrary;
				}
				// the package of --jit is an executable: publish refuses a library with it
				if (runnable && jit && test.Output != OutputKind.Executable)
				{
					runnable = false;
					unrunnable = "--jit is for executables: a library is not built with it";
				}
				// a library of the Java target has a host written in Java
				if (runnable && test.HostIsJava)
				{
					runnable = false;
					unrunnable = "a library with a host application written in Java (--compiler javac)";
				}
				if (!runnable)
				{
					++skipped;
					skipReasons[unrunnable] = skipReasons.GetValueOrDefault(unrunnable) + 1;
					Console.WriteLine($"SKIP  {test.Name} [{toolchain}, {variant.Name}]: {unrunnable}");
					continue;
				}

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

				// what keeps the test from being compiled at all
				string? problem = null;
				CTargetDescription? cTarget = null;
				if (compiler is CCompiler ofRun)
				{
					var target = new CTargetDescription
					{
						GarbageCollector = variant.GarbageCollector,
						SingleFile = variant.SingleFile,
						OptimizationLevel = optimizationLevel,
						DebugInformation = debugInformation,
						GcStress = options.GcStress,
						Tools = tools,
						Architecture = architecture,
						VerifyGcRooting = verifyGcRooting ?? true,
						Platform = platform
					};
					target.Compiler = ofRun;
					target.CompilerVersion = options.CompilerVersion;
					if (portableGcRootingOverride is { } rootingOverride)
					{
						target.PortableGcRooting = rootingOverride;
						target.PortableGcRootingOverride = true;
					}
					else target.ApplyPortableGcRootingForCompiler();
					if (test.MaxEmbeddedResourceSize is long resourceLimit) target.MaxEmbeddedResourceSize = resourceLimit;
					target.Simd = simd;
					target.Defines.AddRange(test.Defines);
					if (visualStudio) target.IdeProjects.Add(CIdeProject.VisualStudio);
					description.Target = cTarget = target;

					foreach (string library in test.NativeLibraries)
					{
						if (!IsCSource(library))
						{
							target.NativeLibraries.Add(library);
							continue;
						}

						if (!nativeLibraries.TryGetValue(library, out var built))
						{
							var librarian = CToolchain.Create(ofRun, target);
							string directory = Path.Combine(testsDirectory, "out", test.Name, "native", toolchain);
							var request = new CStaticLibraryRequest
							{
								Name = Path.GetFileNameWithoutExtension(library),
								ObjectDirectory = Path.Combine(directory, "obj"),
								OutputDirectory = directory
							};
							request.Sources.Add(library);
							nativeLibraries[library] = built = librarian.BuildStaticLibrary(request);
						}
						if (built.Success) target.NativeLibraries.Add(built.ExecutablePath!);
						else problem ??= $"The native library of {Path.GetFileName(library)} was not built:\n{built.Output.Trim()}";
					}
				}
				else
				{
					var llvmTarget = new LlvmTargetDescription
					{
						GarbageCollector = CommandLine.ToLlvmGarbageCollector(variant.GarbageCollector),
						GcStress = options.GcStress,
						PreciseRoots = preciseRoots,
						OptimizationLevel = optimizationLevel,
						DebugInformation = debugInformation,
						Platform = platform,
						Architecture = architecture,
						Simd = simd,
						Jit = jit
					};
					llvmTarget.Defines.AddRange(test.Defines);
					description.Target = llvmTarget;

					foreach (string library in test.NativeLibraries)
					{
						if (!IsCSource(library))
						{
							llvmTarget.NativeLibraries.Add(library);
							continue;
						}

						if (!llvmNativeLibraries.TryGetValue(library, out var built))
						{
							string directory = Path.Combine(testsDirectory, "out", test.Name, "native", toolchain);
							var request = new LlvmStaticLibraryRequest
							{
								Name = Path.GetFileNameWithoutExtension(library),
								ObjectDirectory = Path.Combine(directory, "obj"),
								OutputDirectory = directory,
								Architecture = architecture,
								Platform = platform
							};
							request.Sources.Add(library);
							llvmNativeLibraries[library] = built = LlvmStaticLibrary.Build(request);
						}
						if (built.Success) llvmTarget.NativeLibraries.Add(built.LibraryPath!);
						else problem ??= $"The native library of {Path.GetFileName(library)} was not built:\n{built.Output.Trim()}";
					}
					if (test.MaxEmbeddedResourceSize is long resourceLimit) llvmTarget.MaxEmbeddedResourceSize = resourceLimit;
				}

				description.Target.Output = test.Output;

				CompilationResult result;
				try
				{
					if (problem != null)
					{
						result = new CompilationResult();
						result.Diagnostics.Error(problem);
					}
					else result = new Compiler().Compile(description);
				}
				catch (Exception exception)
				{
					// a crash of the compiler is a failure of this test, not of the test run
					result = new CompilationResult();
					result.Diagnostics.Error("Internal compiler error: " + exception);
				}

				string? executable = result.Output?.Executable?.Path;
				string? failure;
				CompilerIssue? knownBug = null;

				// a library is tested through the application that hosts it, which is what is run from here on
				if (result.Output?.Library is { } builtLibrary)
				{
					// The host is a program of C whatever wrote the library: it is built with the C compiler of the
					// run, and for a library of the LLVM target with Clang, which is what builds that target.
					var hostToolchain = cTarget != null && compiler is CCompiler hostCompiler ? CToolchain.Create(hostCompiler, cTarget)
						: CToolchain.Create(CCompiler.Clang, new CTargetDescription { Tools = tools, Architecture = architecture, Platform = platform });
					var hostBuild = BuildLibraryHost(test, builtLibrary, hostToolchain, optimizationLevel, debugInformation, platform, architecture);
					if (hostBuild.Success) executable = hostBuild.ExecutablePath;
					else result.Diagnostics.Error($"The host application of the library ({Path.GetFileName(test.LibraryHost)}) was not built:\n{hostBuild.Output.Trim()}");
				}

				// --gc-roots precise: a program that starts threads or is called by native code is not built so far
				if (preciseRoots && executable == null
					&& result.Diagnostics.All.Select(diagnostic => diagnostic.Message).FirstOrDefault(message => message.EndsWith(LlvmTargetDescription.PreciseRootsNotYet, StringComparison.Ordinal)) is { } notYet)
				{
					++skipped;
					skipReasons[notYet] = skipReasons.GetValueOrDefault(notYet) + 1;
					Console.WriteLine($"SKIP  {label}: {notYet}");
					continue;
				}

				if (test.ExpectedErrors.Length != 0)
				{
					// a program the compiler has to refuse: there is nothing to run
					var said = result.Diagnostics.All.Select(diagnostic => diagnostic.ToString()).ToHashSet();
					string? unsaid = test.ExpectedErrors.FirstOrDefault(expected => !said.Contains(expected));
					if (executable != null) failure = "was built, but the compiler has to refuse the program with: " + test.ExpectedErrors[0];
					else if (unsaid != null) failure = "the compiler did not say: " + unsaid + "\nit said:\n" + DescribeErrors(result.Diagnostics, verbose);
					else failure = null;
				}
				else if (executable != null)
				{
					string? expectedOfRun = test.ExpectedOutputFor(simd, compiler, platform, variant.SingleFile, options.GcStress, llvm);
					if (package != null)
					{
						// built for a machine that runs it later: what the compiler had to say is checked here, the rest there
						var said = result.Diagnostics.All.Select(diagnostic => diagnostic.ToString()).ToHashSet();
						string? unsaid = test.ExpectedDiagnostics.FirstOrDefault(expected => !said.Contains(expected));
						string? notAdded = unsaid != null ? "the compiler did not say: " + unsaid
							: package.Add(test.Name, variant.Name, label, executable, test.Arguments, test.Input, expectedOfRun, test.ExpectedExitCode);
						if (notAdded == null)
						{
							++packaged;
							Console.WriteLine($"BUILT {label}");
						}
						else
						{
							failures.Add(label);
							Console.WriteLine($"FAIL  {label}: {Indent(notAdded)}");
						}
						continue;
					}

					// Build may succeed for another --arch; only run when it matches this machine's native family.
					if ((llvm ? architecture : cTarget != null && compiler is CCompiler desktop && !HostedPlatform.IsHosted(desktop) ? cTarget.Architecture : SimdDescription.HostArchitecture)
						!= SimdDescription.HostArchitecture)
					{
						++skipped;
						string reason = $"compiled for {architecture}; host is {SimdDescription.HostArchitecture} (a program runs only on the processor it was built for; --package makes the tests ready for a machine that has it)";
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
					string? expected = expectedOfRun;
					if (jit)
					{
						failure = ShareJitLibrary(executable, jitDirectory) ?? RunJitTest(test, executable, expected, timeoutSeconds, tools, jitCache);
						// how the cache behaves is checked once in a run, with the first program that passed
						if (failure == null && !jitCacheChecked)
						{
							jitCacheChecked = true;
							jitCacheProblem = JitCacheProblem(test, executable, expected, timeoutSeconds, tools, jitCache) ?? "";
						}
					}
					else failure = firefox ? RunTestInFirefox(test, executable, expected, timeoutSeconds, tools, verbose)
						: chrome ? RunTestInChrome(test, compiler!.Value, executable, expected, timeoutSeconds, tools)
						: RunTest(test, compiler, executable, expected, timeoutSeconds, tools, issuesOfRun, out knownBug);
				}
				else
				{
					failure = "did not compile\n" + DescribeErrors(result.Diagnostics, verbose);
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
				else if (knownBug != null)
				{
					// neither passed nor failed: the program is right, and the compiler of the run is known to get it wrong
					knownBugs[knownBug.Text] = knownBugs.GetValueOrDefault(knownBug.Text) + 1;
					Console.WriteLine($"KNOWN {label}: {Indent(failure)}");
				}
				else
				{
					failures.Add(label);
					Console.WriteLine($"FAIL  {label}: {Indent(failure)}");
				}

				if (jitCacheProblem != null)
				{
					// counted as a test of its own
					string cacheLabel = "the cache of --jit, with " + label;
					if (jitCacheProblem.Length == 0)
					{
						++passed;
						Console.WriteLine($"PASS  {cacheLabel}");
					}
					else
					{
						failures.Add(cacheLabel);
						Console.WriteLine($"FAIL  {cacheLabel}: {Indent(jitCacheProblem)}");
					}
					jitCacheProblem = null;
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
		// a count of its own, and only in a run that has such a test
		int known = knownBugs.Values.Sum();
		string knownCount = known == 0 ? "" : $", {known} with a known compiler bug";
		if (package != null)
		{
			Console.WriteLine($"{packaged} built, {passed} passed here, {failures.Count} failed, {skipped} skipped{knownCount} in {stopwatch.Elapsed.TotalSeconds:F1}s");
			Console.WriteLine($"  the package: {Path.GetFullPath(packageDirectory!)}");
			Console.WriteLine($"  run it where the programs run (sh {TestPackage.ScriptName}), then: il2x test --package-results <the directory, copied back>");
		}
		else Console.WriteLine($"{passed} passed, {failures.Count} failed, {skipped} skipped{knownCount} in {stopwatch.Elapsed.TotalSeconds:F1}s");
		foreach (var pair in skipReasons.OrderByDescending(pair => pair.Value)) Console.WriteLine($"  skipped ({pair.Value}): {pair.Key}");
		foreach (var pair in knownBugs.OrderByDescending(pair => pair.Value)) Console.WriteLine($"  known compiler bug ({pair.Value}): {pair.Key}");
		foreach (string failure in failures) Console.WriteLine($"  failed: {failure}");
		return failures.Count == 0 ? 0 : 1;
	}

	/// <summary>The verdict for a package that was run on another machine (<c>--package-results</c>).</summary>
	private static int CheckPackage(string directory)
	{
		directory = Path.GetFullPath(directory);
		if (!Directory.Exists(Path.Combine(directory, "tests")))
		{
			Console.Error.WriteLine($"error: {directory} is not a test package (see --package).");
			return 1;
		}
		if (!Directory.Exists(Path.Combine(directory, "results")))
		{
			Console.Error.WriteLine($"error: The package was not run: {directory} has no results. Run {TestPackage.ScriptName} on the machine the programs are for and copy the directory back.");
			return 1;
		}

		int passed = 0;
		var failures = new List<string>();
		foreach (var (label, failure) in TestPackage.Check(directory))
		{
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

		Console.WriteLine();
		Console.WriteLine($"{passed} passed, {failures.Count} failed");
		foreach (string failure in failures) Console.WriteLine($"  failed: {failure}");
		return failures.Count == 0 ? 0 : 1;
	}

	/// <summary>
	/// Tests whose program is written against Windows itself and has nothing to do elsewhere, with the reason
	/// they are skipped for on the other desktop systems.
	/// </summary>
	private static readonly Dictionary<string, string> WindowsOnlyTests = new(StringComparer.Ordinal)
	{
		["LibraryImport"] = "LibraryImport calls functions of the C runtime of Windows (msvcrt.dll) and of kernel32.dll"
	};

	/// <summary>Why a test of library output is skipped in a run for a hosted platform.</summary>
	private const string NoLibraries = "not for this platform: a library, and the hosted platforms (wasm, asmjs, nacl, pnacl) build executables only";

	/// <summary>
	/// Library tests whose host calls what only a library for Windows has, with the reason they are skipped for
	/// on every other platform, the hosted ones included.
	/// </summary>
	private static readonly Dictionary<string, string> WindowsLibraryTests = new(StringComparer.Ordinal)
	{
		["LibraryArgumentsWide"] = "the host calls IL2X_MainW, which only a library for Windows has"
	};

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
		target.Compiler = CCompiler.Gcc;
		var description = new CompilerDescription { InputAssemblyPath = test.ProgramPath, OutputDirectory = output };
		description.Target = target;
		var result = new Compiler().Compile(description);

		string said = string.Join(" | ", result.Diagnostics.All.Select(diagnostic => diagnostic.ToString()).DefaultIfEmpty("nothing"));
		if (result.Success) return "the compilation succeeded";
		if (said != expected) return "it said: " + said;
		if (Directory.Exists(output)) return "it wrote to " + output;
		return null;
	}


	/// <summary>
	/// Whether a test can pass on the LLVM target at all. LiveSlots checks that a local that is no longer used
	/// does not keep its object alive, which a stack that is scanned conservatively cannot promise: it runs
	/// with <c>--gc-roots precise</c> only. GcConservativeHazards is its mirror image: an array that only a
	/// number names stays alive with the conservative scan alone, so it runs without the option only.
	/// </summary>
	private static bool CanRunLlvmTest(string testName, CGarbageCollector gc, bool preciseRoots, out string reason)
	{
		reason = testName == "LiveSlots" && !preciseRoots ? "LiveSlots requires precise liveness of stack slots (the LLVM target scans its stacks conservatively without --gc-roots precise)"
			: testName == "GcConservativeHazards" && preciseRoots && gc == CGarbageCollector.Portable ? "GcConservativeHazards requires the conservative stack scan (a number keeps no object alive with --gc-roots precise)"
			: testName == "GcDirectoryOutOfMemory" && gc != CGarbageCollector.Portable ? "GcDirectoryOutOfMemory tests the page directory of PortableGC"
			: testName == "GcPageTableGrowth" && gc != CGarbageCollector.Portable ? "GcPageTableGrowth tests the page directory of PortableGC"
			: testName == "GcCells" && gc != CGarbageCollector.Portable ? "GcCells tests the blocks of cells of PortableGC"
			: testName == "GcThreadPools" && gc != CGarbageCollector.Portable ? "GcThreadPools tests the blocks of cells the threads of PortableGC have"
			: "";
		return reason.Length == 0;
	}

	/// <summary>
	/// Runs one compiled test. Returns null when it behaved as expected, otherwise what went wrong.
	/// <paramref name="compiler"/> is null for a program of the LLVM target, which is an executable of this machine.
	/// </summary>
	private static string? RunTest(TestCase test, CCompiler? compiler, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools)
		=> RunTest(test, compiler, executable, expectedOutput, timeoutSeconds, tools, null, out _, out _, out _);

	/// <summary>
	/// As above for a test that did not pass, with the known bug of the compiler of the run that explains it
	/// (<paramref name="knownBug"/>), when there is one: the test names that bug in its project
	/// (<see cref="TestCase.KnownCompilerBugs"/>), the toolchain reported it for this build
	/// (<paramref name="issuesOfRun"/>), the exit code is the expected one, and the output is the expected output
	/// but for the one line the test names, which reads as the test says the bug makes it read. Anything else
	/// that differs is a failure like any other, and so is that difference in a build without the bug.
	/// </summary>
	private static string? RunTest(TestCase test, CCompiler? compiler, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools,
		IReadOnlyList<CompilerIssue> issuesOfRun, out CompilerIssue? knownBug)
	{
		knownBug = null;
		string? failure = RunTest(test, compiler, executable, expectedOutput, timeoutSeconds, tools, null, out _, out string? output, out int? exitCode);
		if (failure == null || expectedOutput == null || output == null || exitCode != test.ExpectedExitCode) return failure;

		foreach (var bug in test.KnownCompilerBugs)
		{
			if (issuesOfRun.FirstOrDefault(issue => issue.Name == bug.Issue) is not { } issue) continue;
			string[] lines = expectedOutput.Split('\n');
			int line = Array.IndexOf(lines, bug.Expected);
			if (line < 0 || Array.IndexOf(lines, bug.Expected, line + 1) >= 0) continue;
			lines[line] = bug.Actual;
			if (string.Join('\n', lines) != output) continue;

			knownBug = issue;
			return $"line {line + 1} of the output is \"{bug.Actual}\" where \"{bug.Expected}\" is right, which is what the known bug {issue.Name} of the compiler of this run does to this test";
		}
		return failure;
	}

	/// <summary>
	/// As above, with variables added to the environment of the program, and with what it wrote to standard error.
	/// </summary>
	private static string? RunTest(TestCase test, CCompiler? compiler, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools,
		IReadOnlyDictionary<string, string>? environment, out string standardError)
		=> RunTest(test, compiler, executable, expectedOutput, timeoutSeconds, tools, environment, out standardError, out _, out _);

	/// <summary>
	/// As above, with what the program wrote to standard output and its exit code, where it started and ended in time.
	/// </summary>
	private static string? RunTest(TestCase test, CCompiler? compiler, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools,
		IReadOnlyDictionary<string, string>? environment, out string standardError, out string? standardOutput, out int? exitCode)
	{
		standardError = "";
		standardOutput = null;
		exitCode = null;
		bool hosted = compiler is CCompiler ofRun && HostedPlatform.IsHosted(ofRun);
		ProcessStartInfo startInfo = (compiler is CCompiler started ? HostedPlatform.CreateStartInfo(started, executable, test.Arguments, tools) : null)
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
		if (environment != null)
		{
			foreach (var pair in environment) startInfo.Environment[pair.Key] = pair.Value;
		}
		if (hosted)
		{
			startInfo.StandardOutputEncoding = Encoding.UTF8;
			startInfo.StandardErrorEncoding = Encoding.UTF8;
		}
		else
		{
			foreach (string argument in test.Arguments) startInfo.ArgumentList.Add(argument);
		}
		return RunProcess(test, startInfo, expectedOutput, timeoutSeconds, out standardError, out standardOutput, out exitCode);
	}

	private static string? RunProcess(TestCase test, ProcessStartInfo startInfo, string? expectedOutput, int timeoutSeconds, out string standardError)
		=> RunProcess(test, startInfo, expectedOutput, timeoutSeconds, out standardError, out _, out _);

	/// <summary>
	/// Starts the process of one test, gives it the input of the test and compares its exit code and its
	/// output with what the test expects. Returns null when both are right, otherwise what went wrong.
	/// </summary>
	private static string? RunProcess(TestCase test, ProcessStartInfo startInfo, string? expectedOutput, int timeoutSeconds, out string standardError,
		out string? standardOutput, out int? exitCode)
	{
		standardError = "";
		standardOutput = null;
		exitCode = null;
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
		standardError = error;
		standardOutput = output;
		exitCode = process.ExitCode;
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

	// ---- --jit ------------------------------------------------------------------------------------------------

	private const string JitCompiled = "compiled the program in ";
	private const string JitRan = "il2x jit: running the code of ";

	private static Dictionary<string, string> JitEnvironment(string cache)
		=> new() { ["IL2X_JIT_CACHE"] = cache, ["IL2X_JIT_LOG"] = "1" };

	/// <summary>
	/// Runs a program built with --jit three times with the cache of the run: the first start has to compile the
	/// program and run it, the second and third have to run the entry without compiling. Each has to behave as
	/// the test expects. The loader says what it did on standard error (IL2X_JIT_LOG=1).
	/// </summary>
	private static string? RunJitTest(TestCase test, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools, string cache)
	{
		var environment = JitEnvironment(cache);
		for (int start = 1; start <= 3; start++)
		{
			string name = start == 1 ? "the first start (it compiles)" : start == 2 ? "the second start (from the cache)" : "the third start (from the cache)";
			string? failure = RunTest(test, null, executable, expectedOutput, timeoutSeconds, tools, environment, out string error);
			if (failure != null) return name + ": " + failure;
			bool compiled = error.Contains(JitCompiled, StringComparison.Ordinal);
			if (!error.Contains(JitRan, StringComparison.Ordinal)) return name + ": the loader did not say that it ran the compiled code\nstandard error:\n" + error;
			if (start == 1 && !compiled) return name + ": the program was not compiled, the cache had an entry for it\nstandard error:\n" + error;
			if (start != 1 && compiled) return name + ": the program was compiled again\nstandard error:\n" + error;
		}
		return null;
	}

	/// <summary>
	/// The entry of the cache a start ran, as the loader names it.
	/// </summary>
	private static string? JitEntry(string standardError)
	{
		int at = standardError.IndexOf(JitRan, StringComparison.Ordinal);
		if (at < 0) return null;
		at += JitRan.Length;
		int end = standardError.IndexOf(".il2x-jit (", at, StringComparison.Ordinal);
		return end < 0 ? null : standardError.Substring(at, end - at + ".il2x-jit".Length);
	}

	/// <summary>
	/// What the cache of --jit has to do, with a program that has just passed: an entry that is damaged is made
	/// again and the program runs; the start after it does not compile; and a program file next to the executable
	/// that is not the one of the build is an error with exit code 125 and nothing on standard output. Returns
	/// null when all of it held, otherwise what did not.
	/// </summary>
	private static string? JitCacheProblem(TestCase test, string executable, string? expectedOutput, int timeoutSeconds, CToolLocations tools, string cache)
	{
		var environment = JitEnvironment(cache);
		string? failure = RunTest(test, null, executable, expectedOutput, timeoutSeconds, tools, environment, out string error);
		if (failure != null) return "a start with an entry: " + failure;
		string? entry = JitEntry(error);
		if (entry == null || !File.Exists(entry)) return "the loader did not name the entry it ran\nstandard error:\n" + error;

		// a damaged entry: one bit of its last byte
		byte[] bytes = File.ReadAllBytes(entry);
		bytes[^1] ^= 1;
		File.WriteAllBytes(entry, bytes);
		failure = RunTest(test, null, executable, expectedOutput, timeoutSeconds, tools, environment, out error);
		if (failure != null) return "a start with a damaged entry: " + failure;
		if (!error.Contains("its content does not have the hash it names", StringComparison.Ordinal) || !error.Contains(JitCompiled, StringComparison.Ordinal))
			return "a start with a damaged entry did not make the entry again\nstandard error:\n" + error;
		failure = RunTest(test, null, executable, expectedOutput, timeoutSeconds, tools, environment, out error);
		if (failure != null) return "the start after a damaged entry: " + failure;
		if (error.Contains(JitCompiled, StringComparison.Ordinal)) return "the start after a damaged entry compiled again\nstandard error:\n" + error;

		// a program file of another build, and no entry: the header names another hash
		string programFile = Path.ChangeExtension(executable, ".il2x-ir");
		byte[] program = File.ReadAllBytes(programFile);
		try
		{
			byte[] stale = (byte[])program.Clone();
			stale[24] ^= 1;
			File.WriteAllBytes(programFile, stale);
			File.Delete(entry);
			var refused = new TestCase(test.Name, test.ProjectDirectory, test.ProgramPath, 125, "", test.Input, test.Arguments);
			failure = RunTest(refused, null, executable, "", timeoutSeconds, tools, environment, out error);
			if (failure != null) return "a start with the program file of another build: " + failure;
			if (!error.Contains(": cannot start: ", StringComparison.Ordinal) || !error.Contains("is not the program this executable was built with", StringComparison.Ordinal))
				return "a start with the program file of another build did not say so\nstandard error:\n" + error;
			if (File.Exists(entry)) return "a start with the program file of another build made an entry";
		}
		finally
		{
			File.WriteAllBytes(programFile, program);
		}

		// and with the right file again the program runs, after compiling
		failure = RunTest(test, null, executable, expectedOutput, timeoutSeconds, tools, environment, out error);
		if (failure != null) return "a start with the program file of the build again: " + failure;
		if (!error.Contains(JitCompiled, StringComparison.Ordinal)) return "a start without an entry did not compile\nstandard error:\n" + error;
		return null;
	}

	[System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
	private static extern bool CreateHardLinkW(string newFile, string existingFile, IntPtr securityAttributes);

	/// <summary>
	/// The packages of a run share one LLVM-C.dll: the file next to each executable becomes a second name of the
	/// same file (a hard link) in place of a copy of 71 MB for every test. Publish leaves such a file alone when
	/// the test is built again, since it has the size and the time of the DLL of the toolset. Returns null, or
	/// why the file could not be shared.
	/// </summary>
	private static string? ShareJitLibrary(string executable, string jitDirectory)
	{
		string library = Path.Combine(Path.GetDirectoryName(executable)!, "LLVM-C.dll");
		string shared = Path.Combine(jitDirectory, "LLVM-C.dll");
		try
		{
			var own = new FileInfo(library);
			if (!own.Exists) return "the package has no LLVM-C.dll: " + library;
			var common = new FileInfo(shared);
			if (!common.Exists || common.Length != own.Length || common.LastWriteTimeUtc != own.LastWriteTimeUtc)
			{
				// the first package of the run gives its file
				Directory.CreateDirectory(jitDirectory);
				File.Copy(library, shared, overwrite: true);
			}
			File.Delete(library);
			// a file system without hard links: the package keeps a copy of its own
			if (!CreateHardLinkW(library, shared, IntPtr.Zero)) File.Copy(shared, library);
			return null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return "LLVM-C.dll of the package could not be shared with the other tests: " + exception.Message;
		}
	}

	/// <summary>
	/// Runs one compiled asm.js test in Firefox. Returns null when it behaved as expected and Firefox ran it as
	/// asm.js, otherwise what went wrong, with what Firefox itself wrote during the run.
	/// </summary>
	private static string? RunTestInFirefox(TestCase test, string script, string? expectedOutput, int timeoutSeconds, CToolLocations tools, bool verbose)
	{
		var run = HostedBrowserRunner.RunInFirefox(script, test.Arguments, test.Input, timeoutSeconds, out string problem, tools);
		if (run == null) return problem;

		// a program that prints and returns what it should, but as ordinary JavaScript, has not passed
		string? behaved = DescribeBrowserRun(test, run, expectedOutput);
		if (behaved == null && run.AsmJsProblem == null) return null;

		var problems = new StringBuilder();
		if (run.AsmJsProblem != null) problems.Append("Firefox did not run the program as asm.js: ").Append(run.AsmJsProblem).Append('\n');
		if (behaved != null) problems.Append(behaved).Append('\n');
		if (run.BrowserOutput.Length != 0)
		{
			const int MaxLines = 30;
			string[] lines = run.BrowserOutput.Split('\n');
			problems.Append("Firefox wrote:\n").Append(verbose || lines.Length <= MaxLines
				? run.BrowserOutput
				: string.Join("\n", lines.Take(MaxLines)) + $"\n... {lines.Length - MaxLines} more lines (use --verbose to see all)");
		}
		return problems.ToString().TrimEnd();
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

	internal static string DescribeOutputDifference(string expected, string actual)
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

	/// <summary>The errors that explain why no executable was built; long compiler output is cut unless verbose.</summary>
	private static string DescribeErrors(DiagnosticBag diagnostics, bool verbose)
	{
		const int MaxLines = 25;
		var errors = diagnostics.All.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Select(diagnostic => diagnostic.ToString()).ToList();

		// the errors of IL2X itself first, then what the C compiler said
		static bool IsOfBuild(string error) => error.Contains("Building with ", StringComparison.Ordinal) || error.Contains("Cannot build with ", StringComparison.Ordinal);
		string[] lines = string.Join("\n", errors.Where(error => !IsOfBuild(error)).Concat(errors.Where(IsOfBuild))).Split('\n');

		if (verbose || lines.Length <= MaxLines) return string.Join("\n", lines);
		return string.Join("\n", lines.Take(MaxLines)) + $"\n... {lines.Length - MaxLines} more lines (use --verbose to see all)";
	}

	/// <summary>
	/// The file an item of a project names. A project file is written with '\' between directories, which
	/// MSBuild reads as the separator on every system, so it is one here too.
	/// </summary>
	private static string ProjectPath(string file, string projectDirectory)
		=> Path.GetFullPath(Path.DirectorySeparatorChar == '\\' ? file : file.Replace('\\', Path.DirectorySeparatorChar), projectDirectory);

	private static bool IsCSource(string file) => Path.GetExtension(file).Equals(".c", StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Builds the application that hosts a test built as a library: the C file of the test, compiled with the
	/// compiler of the run and linked with the library and with what the library says a host has to link
	/// besides. The header of the library is found where the compiler wrote it, next to the library. A dynamic
	/// library is copied next to the host, which looks for it there when it runs: Windows does that by
	/// itself, and on Linux and macOS the host is given a run path that names its own directory.
	/// </summary>
	private static CBuildResult BuildLibraryHost(TestCase test, BuiltLibrary library, CToolchain toolchain, int optimizationLevel, bool debugInformation, PlatformDescription platform, TargetArchitecture architecture)
	{
		string directory = Path.Combine(Path.GetDirectoryName(library.Path)!, "host");
		var request = new CBuildRequest
		{
			Name = test.Name,
			ObjectDirectory = Path.Combine(directory, "obj"),
			OutputDirectory = directory,
			// the level of the run up to 2, which every compiler has
			OptimizationLevel = Math.Min(optimizationLevel, 2),
			DebugInformation = debugInformation,
			// the host starts a thread of its own
			Threads = true
		};
		request.Sources.Add(test.LibraryHost!);
		request.IncludeDirectories.Add(Path.GetDirectoryName(library.Header)!);
		request.Defines.AddRange(platform.DefinesFor(architecture));
		if (library.Dynamic)
		{
			string beside = Path.Combine(directory, Path.GetFileName(library.Path));
			Directory.CreateDirectory(directory);
			File.Copy(library.Path, beside, overwrite: true);
			if (test.HostLoadsLibrary)
			{
				// the host is not linked with the library: it loads the file next to itself (dlopen is in libdl on an older Linux)
				if (OperatingSystem.IsLinux()) request.Libraries.Add("-ldl");
			}
			else
			{
				request.Libraries.Add(library.ImportLibrary ?? beside);
				if (OperatingSystem.IsLinux()) request.Libraries.Add("-Wl,-rpath,$ORIGIN");
				else if (OperatingSystem.IsMacOS()) request.Libraries.Add("-Wl,-rpath,@loader_path");
			}
		}
		else request.Libraries.Add(library.Path);
		request.Libraries.AddRange(library.HostLibraries);
		return toolchain.Build(request);
	}

	internal static string Normalize(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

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
	/// <summary>
	/// Builds the test programs with dotnet in <paramref name="configuration"/>. The projects write a build
	/// that is not the release one into a directory of its own (<see cref="BuiltTests"/>), so the programs of
	/// a default run are never those of another configuration.
	/// </summary>
	private static bool BuildTestPrograms(string testsDirectory, string configuration, bool verbose)
	{
		string project = Path.Combine(testsDirectory, TestsProjectFileName);
		if (!File.Exists(project))
		{
			Console.Error.WriteLine($"error: {project} was not found; it builds the test programs. Use --no-build-tests when they are built already.");
			return false;
		}

		bool release = configuration == DotNetProject.DefaultConfiguration;
		Console.WriteLine(release ? "Building the test programs..." : $"Building the test programs ({configuration})...");
		// the project file builds the release configuration when it is told none, which is the command of a default run
		var arguments = new List<string> { "msbuild", project, "-nologo", "-v:quiet", "-m" };
		if (!release) arguments.Add("-p:Configuration=" + configuration);
		// the symbol IL2X, as for a project publish builds
		if (DotNetProject.SymbolArguments(out string noSymbol) is not { } symbol)
		{
			Console.Error.WriteLine("error: " + noSymbol);
			return false;
		}
		arguments.AddRange(symbol);

		if (DotNetProject.Run(testsDirectory, arguments, out string notStarted) is not { } build)
		{
			Console.Error.WriteLine($"error: Could not run 'dotnet' to build the test programs: {notStarted}");
			return false;
		}
		if (build.ExitCode != 0)
		{
			Console.Error.WriteLine(build.Output);
			Console.Error.WriteLine("error: Building the test programs failed.");
			return false;
		}
		if (verbose && build.Output.Length != 0) Console.WriteLine(build.Output);
		return true;
	}

	/// <summary>
	/// Where the built test programs of a configuration are: Tests/bin for the release configuration, and
	/// Tests/bin/&lt;configuration&gt; for any other (Tests/Directory.Build.props writes them there).
	/// </summary>
	private static string BuiltTests(string testsDirectory, string configuration) => configuration == DotNetProject.DefaultConfiguration
		? Path.Combine(testsDirectory, "bin")
		: Path.Combine(testsDirectory, "bin", configuration);

	private static List<TestCase> FindTests(string testsDirectory, List<string> filters, string configuration)
	{
		string built = BuiltTests(testsDirectory, configuration);
		var tests = new List<TestCase>();
		foreach (string directory in Directory.EnumerateDirectories(testsDirectory).Order(StringComparer.OrdinalIgnoreCase))
		{
			string name = Path.GetFileName(directory);
			string project = Path.Combine(directory, name + ".csproj");
			if (!File.Exists(project)) continue;
			if (filters.Count != 0 && !filters.Any(filter => name.Contains(filter, StringComparison.OrdinalIgnoreCase))) continue;

			string assembly = Path.Combine(built, name, name + ".dll");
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
				"launcher" => Path.Combine(built, name, executableName),
				"single-file" => Path.Combine(built, name, "single", executableName),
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

			// the program as a library, with the application that hosts it
			string outputType = (Property("IL2XOutputType") ?? "").ToLowerInvariant();
			string outputLibrary = (Property("IL2XOutputLibrary") ?? "").ToLowerInvariant();
			if (outputType is not ("" or "exe" or "library")) throw new UsageException($"{project}: IL2XOutputType '{Property("IL2XOutputType")}' is not exe or library");
			if (outputLibrary is not ("" or "dynamic" or "static")) throw new UsageException($"{project}: IL2XOutputLibrary '{Property("IL2XOutputLibrary")}' is not dynamic or static");
			if (outputLibrary.Length != 0 && outputType != "library") throw new UsageException($"{project}: IL2XOutputLibrary needs IL2XOutputType library");
			string? libraryHost = Items("LibraryHost").Select(file => ProjectPath(file, directory)).FirstOrDefault();
			if ((outputType == "library") != (libraryHost != null))
			{
				throw new UsageException($"{project}: a test that is built as a library (IL2XOutputType) names the C or Java file of the application that hosts it (a LibraryHost item), and no other test does");
			}

			var knownCompilerBugs = items.Where(element => element.Name.LocalName == "KnownCompilerBug")
				.Select(element => (Issue: element.Attribute("Include")?.Value ?? "", Expected: element.Attribute("Expected")?.Value ?? "", Actual: element.Attribute("Actual")?.Value ?? "")).ToArray();
			if (knownCompilerBugs.Any(bug => bug.Issue.Length == 0 || bug.Expected.Length == 0 || bug.Actual.Length == 0 || bug.Expected == bug.Actual))
			{
				throw new UsageException($"{project}: a KnownCompilerBug item names the bug (Include), the line of the expected output it changes (Expected) and what that line reads with the bug (Actual)");
			}

			bool hostLoads = string.Equals(Property("IL2XLibraryHostLoads"), "true", StringComparison.OrdinalIgnoreCase);
			if (hostLoads && outputLibrary != "dynamic") throw new UsageException($"{project}: IL2XLibraryHostLoads is for a library the host loads when it runs, and needs IL2XOutputLibrary dynamic");

			tests.Add(new TestCase(name, directory, program, expectedExitCode, expectedOutput, input, programArguments)
			{
				HostLoadsLibrary = hostLoads,
				Output = outputType != "library" ? OutputKind.Executable : outputLibrary == "static" ? OutputKind.StaticLibrary : OutputKind.DynamicLibrary,
				LibraryHost = libraryHost,
				MaxEmbeddedResourceSize = resourceLimit,
				Reflectable = CommandLine.SplitNames(Property("IL2XReflect") ?? ""),
				ExpectedDiagnostics = (Property("IL2XExpectedDiagnostics") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
				ExpectedErrors = (Property("IL2XExpectedErrors") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
				DirectPInvokes = Items("DirectPInvoke"),
				DirectPInvokeLists = Items("DirectPInvokeList").Select(file => ProjectPath(file, directory)).ToArray(),
				NativeLibraries = Items("NativeLibrary").Select(file => ProjectPath(file, directory)).ToArray(),
				Defines = (Property("IL2XDefines") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
				KnownCompilerBugs = knownCompilerBugs
			});
		}
		return tests;
	}
}
