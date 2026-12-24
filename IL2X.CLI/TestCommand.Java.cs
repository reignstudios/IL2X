using System.Diagnostics;
using System.Text;
using IL2X.Core;
using IL2X.Emitter.Java;
using IL2X.Emitter.Java.Toolchains;

namespace IL2X.CLI;

// The tests on the Java target: every test is compiled to a jar and run with a Java of this machine.
//
// The target is a subset of IL2X, so a run has three kinds of tests it leaves out, each with its reason:
//   * not for this target: tests of what a program of this target does not have (native code, the
//     collector of IL2X, the instruction sets of a processor), by name, and tests with unsafe code, which
//     the compiler says of the program;
//   * later: tests of a part of .NET the first version of the target leaves out and a later one can have
//     (reflection over members, the vector types, sockets and HTTP, processes and pipes), by name;
//   * not yet: tests that need something the target does not have so far, by what the compiler says. No
//     test is of that kind when the target is whole.
// A test of the last two kinds that runs and passes all the same counts as passed. What is left has to pass.
internal static partial class TestCommand
{
	/// <summary>The options of a test run on the Java target: it has none of the options of the C target.</summary>
	private static readonly HashSet<string> javaTestOptions =
	[
		"--tests", "--filter", "--target", "--platform", "--no-build-tests", "--timeout", "--3rdparty", "--java-home",
		"--no-inline", "--no-optimize", "-v", "--verbose"
	];

	private const string NoNativeCode = "calls native code, which a program of the Java target does not have";
	private const string NoDynamicCasts = "tests IDynamicInterfaceCastable; an object of the JVM is of the interfaces its class names and of no other";
	private const string NoTryEnter = "tests Monitor.TryEnter; a lock of the Java target is the monitor of the JVM, which a thread can only wait for";
	private const string OwnCollector = "tests the collector of IL2X; the collector of a program of the Java target is the one of the JVM";
	private const string ProcessorInstructions = "tests the instruction sets of a processor; the JVM compiles for the one it runs on";

	/// <summary>The tests of what a program of the Java target does not have, with the reason.</summary>
	private static readonly Dictionary<string, string> NotForJava = new(StringComparer.Ordinal)
	{
		["BStrStrings"] = NoNativeCode,
		["BuiltInComMethods"] = NoNativeCode,
		["CallbackException"] = NoNativeCode,
		["CallbackThreads"] = NoNativeCode,
		["ComDataTypes"] = NoNativeCode,
		["ComDetails"] = NoNativeCode,
		["ComStrategies"] = NoNativeCode,
		["ComWrappersNative"] = NoNativeCode,
		["ComWrappersObjects"] = NoNativeCode,
		["DirectPInvoke"] = NoNativeCode,
		["FixedArrayFields"] = NoNativeCode,
		["DirectPInvokeMissing"] = NoNativeCode,
		["DllImportResolvers"] = NoNativeCode,
		["GeneratedCom"] = NoNativeCode,
		["GeneratedInteropHelpers"] = NoNativeCode,
		["HResultImports"] = NoNativeCode,
		["Interop"] = NoNativeCode,
		["InteropMemory"] = NoNativeCode,
		["LibraryImport"] = NoNativeCode,
		["MarshalEnums"] = NoNativeCode,
		["MarshalObjectTypes"] = NoNativeCode,
		["NativeCallRoots"] = NoNativeCode,
		["NativeInterop"] = NoNativeCode,
		["NativeLibrary"] = NoNativeCode,
		["NativeMethodPointers"] = NoNativeCode,
		["NativeThreadDetach"] = NoNativeCode,
		["NativeThreadDetachNoThreads"] = NoNativeCode,
		["PInvoke"] = NoNativeCode,

		["GcCells"] = OwnCollector,
		["GcConservativeHazards"] = OwnCollector,
		["GcDirectoryOutOfMemory"] = OwnCollector,
		["GcMutatorBench"] = OwnCollector,
		["GcNativeHeapBusy"] = OwnCollector,
		["GcPageTableGrowth"] = OwnCollector,
		["GcTransitions"] = OwnCollector,
		["LiveSlots"] = OwnCollector,

		["DynamicInterfaceCasts"] = NoDynamicCasts,
		["DynamicInterfaceCastsThreads"] = NoDynamicCasts,

		["Monitors"] = NoTryEnter,
		["SyncWithoutThreads"] = NoTryEnter,

		["ArrayValues"] = "tests Array.GetValue and SetValue on arrays of enums and of Nullable<T>; an array of an enum is the array of its integer type to the JVM",

		["HardwareIntrinsics"] = ProcessorInstructions,
		["Neon"] = ProcessorInstructions,
		["Sve"] = ProcessorInstructions,
		["Sve2"] = ProcessorInstructions,
		["VectorBench"] = ProcessorInstructions
	};

	private const string LaterReflection = "reflection over members, assemblies, attributes and generic types (the first version has typeof, GetType, the names of types and the members of enums)";
	private const string LaterVectors = "the vector types (Vector<T>, Vector64 to Vector512, the vectors of System.Numerics)";
	private const string LaterNetwork = "sockets, HTTP and WebSockets";
	private const string LaterProcesses = "processes, named pipes and serial ports";

	/// <summary>
	/// The tests of a part of .NET the first version of the Java target leaves out and a later one can have,
	/// with the part. Such a test is still compiled and run: it is in this group when it does not pass.
	/// </summary>
	private static readonly Dictionary<string, string> LaterOnJava = new(StringComparer.Ordinal)
	{
		["AppDomains"] = LaterReflection,
		["ArrayCreation"] = LaterReflection,
		["BindingLists"] = LaterReflection,
		["CreatedDelegates"] = LaterReflection,
		["DefaultValues"] = LaterReflection,
		["DelegateMethods"] = LaterReflection,
		["GenericMake"] = LaterReflection,
		["GenericMethods"] = LaterReflection,
		["GenericTypes"] = LaterReflection,
		["Json"] = LaterReflection,
		["LoadedByName"] = LaterReflection,
		["PropertyDescriptors"] = LaterReflection,
		["Reflectable"] = LaterReflection,
		["ReflectedAttributes"] = LaterReflection,
		["ReflectedEvents"] = LaterReflection,
		["ReflectedFields"] = LaterReflection,
		["ReflectedGenerics"] = LaterReflection,
		["ReflectedMethods"] = LaterReflection,
		["ReflectedProperties"] = LaterReflection,
		["Reflection"] = LaterReflection,
		["RuntimeBoxing"] = LaterReflection,
		["ThreadStatics"] = LaterReflection,
		["TypeConverters"] = LaterReflection,
		["TypeListing"] = LaterReflection,
		["TypeListingAll"] = LaterReflection,
		["TypeQueries"] = LaterReflection,
		["TypesByName"] = LaterReflection,
		["UninitializedObjects"] = LaterReflection,

		["InlineLocalZero"] = LaterVectors,
		["Numerics"] = LaterVectors,
		["SimdSupport"] = LaterVectors,
		["Unaligned"] = LaterVectors,
		["Vector64"] = LaterVectors,
		["VectorMethods"] = LaterVectors,
		["Vectors"] = LaterVectors,

		["AsyncIO"] = LaterNetwork,
		["HttpListener"] = LaterNetwork,
		["HttpServer"] = LaterNetwork,
		["MinimalApi"] = LaterNetwork,
		["Udp"] = LaterNetwork,
		["WebSockets"] = LaterNetwork,

		["NamedPipes"] = LaterProcesses,
		["Processes"] = LaterProcesses,
		["SerialPort"] = LaterProcesses
	};

	/// <summary>
	/// The tests of what a program of the Java target does not have on Windows only. The <c>java</c> of
	/// Windows reads its command line in the code page of the system, so a character outside that code page
	/// is a question mark before any code of the program runs.
	/// </summary>
	private static readonly Dictionary<string, string> NotForJavaOnWindows = new(StringComparer.Ordinal)
	{
		["CommandLineUnicode"] = "the java launcher of Windows gives a program its arguments in the code page of the system"
	};

	/// <summary>
	/// What the compiler says of a program that needs something the Java target does not have yet: the
	/// messages of its emitter, and those for a member or a type its core library does not have.
	/// </summary>
	private static string? NotYetOnJava(DiagnosticBag diagnostics)
	{
		static bool Fits(Diagnostic diagnostic) =>
			!diagnostic.Message.Contains(JavaDiagnostics.Unsafe, StringComparison.Ordinal)
			&& (diagnostic.Message.Contains(JavaDiagnostics.NotYet, StringComparison.Ordinal)
				|| diagnostic.Message.Contains("throws NotSupportedException when reached)", StringComparison.Ordinal)
				|| diagnostic.Message.Contains(" is named as reflectable, but ", StringComparison.Ordinal)
				|| diagnostic.Message.StartsWith("The core library does not define ", StringComparison.Ordinal)
				|| diagnostic.Message.StartsWith("The core library has no ", StringComparison.Ordinal));

		// an error says why nothing was built; without one, the first place that was left out
		var found = diagnostics.All.FirstOrDefault(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && Fits(diagnostic))
			?? diagnostics.All.FirstOrDefault(diagnostic => !diagnostic.Summary && diagnostic.Severity != DiagnosticSeverity.Info && Fits(diagnostic));
		if (found == null) return null;

		string message = found.Message.Replace(" (throws NotSupportedException when reached)", "").Replace(" (code that uses the type throws NotSupportedException when reached)", "");
		const int most = 160;
		return message.Length <= most ? message : message[..most] + "...";
	}

	/// <summary>The program has unsafe code, which the Java target never compiles.</summary>
	private static bool HasUnsafeCode(DiagnosticBag diagnostics)
	{
		return diagnostics.All.Any(diagnostic => diagnostic.Message.Contains(JavaDiagnostics.Unsafe, StringComparison.Ordinal));
	}

	private static int RunJavaTests(string? testsDirectory, List<string> filters, List<string> given, PlatformDescription? platform, string? javaHome,
		bool buildTests, bool verbose, int timeoutSeconds, string? thirdParty, OptimizationDescription optimization)
	{
		CommandLine.RequireJavaOptions(given, javaTestOptions);

		var probe = new JavaTargetDescription();
		if (platform != null) probe.Platform = platform;
		if (!probe.CanBuild(out string cannotBuild))
		{
			Console.Error.WriteLine("error: " + cannotBuild);
			return 1;
		}

		// without a Java no test can run: an error of the run, before anything is built, not of every test
		var java = JavaRuntime.Find(javaHome, out string noJava);
		if (java == null)
		{
			Console.Error.WriteLine("error: " + noJava + ". The tests of the Java target run each program with a Java of this machine; --java-home <dir> names one.");
			return 1;
		}
		if (java.Version.Release < probe.Version.Release)
		{
			Console.Error.WriteLine($"error: The programs are compiled for {probe.Version} ({probe.Platform.Id}), and {java.Executable} is {java.Version}, which does not run them.");
			return 1;
		}

		testsDirectory = testsDirectory != null ? Path.GetFullPath(testsDirectory) : FindTestsDirectory();
		if (testsDirectory == null || !Directory.Exists(testsDirectory))
		{
			Console.Error.WriteLine("error: The tests directory was not found. Pass it with --tests <dir>.");
			return 1;
		}
		if (buildTests && !BuildTestPrograms(testsDirectory, verbose)) return 1;

		var tests = FindTests(testsDirectory, filters);
		if (tests.Count == 0)
		{
			Console.Error.WriteLine($"error: No tests were found in {testsDirectory}" + (filters.Count != 0 ? " that match the filter" : ""));
			return 1;
		}

		string toolchain = probe.TargetName;
		Console.WriteLine($"Running {tests.Count} tests with {toolchain} for {probe.Platform.Id}");
		Console.WriteLine($"The programs run on {java.VersionText}: {java.Executable}");
		Console.WriteLine();

		int passed = 0;
		int notForTarget = 0;
		int later = 0;
		int notYet = 0;
		var failures = new List<string>();
		var skipReasons = new Dictionary<string, int>(StringComparer.Ordinal);
		var stopwatch = Stopwatch.StartNew();

		void Skip(string label, string kind, string reason, ref int count)
		{
			++count;
			string text = kind + ": " + reason;
			skipReasons[text] = skipReasons.GetValueOrDefault(text) + 1;
			Console.WriteLine($"SKIP  {label}: {text}");
		}

		foreach (var test in tests)
		{
			string label = $"{test.Name} [{toolchain}]";
			if (NotForJava.TryGetValue(test.Name, out string? never) || (OperatingSystem.IsWindows() && NotForJavaOnWindows.TryGetValue(test.Name, out never)))
			{
				Skip(label, "not for this target", never, ref notForTarget);
				continue;
			}
			if (test.ExpectedErrors.Length != 0)
			{
				Skip(label, "not for this target", "a program the C target has to refuse", ref notForTarget);
				continue;
			}

			var description = new CompilerDescription
			{
				InputAssemblyPath = test.ProgramPath,
				OutputDirectory = Path.Combine(testsDirectory, "out", test.Name),
				ThirdPartyDirectory = thirdParty
			};
			description.Optimization.OptimizeIL = optimization.OptimizeIL;
			description.Optimization.InlineMethods = optimization.InlineMethods;
			description.Reflectable.AddRange(test.Reflectable);

			var target = new JavaTargetDescription();
			if (platform != null) target.Platform = platform;
			description.Target = target;

			CompilationResult result;
			try
			{
				result = new Compiler().Compile(description);
			}
			catch (Exception exception)
			{
				// a crash of the compiler is a failure of this test, not of the test run
				result = new CompilationResult();
				result.Diagnostics.Error("Internal compiler error: " + exception);
			}

			string? jar = result.Output?.Executable?.Path;
			string? failure;
			if (jar != null)
			{
				string? expected = null;
				string ownOutput = Path.Combine(test.ProjectDirectory, "ExpectedOutput.java.txt");
				if (test.ExpectedOutput != null) expected = File.Exists(ownOutput) ? Normalize(File.ReadAllText(ownOutput)) : test.ExpectedOutput;
				failure = RunJavaTest(test, java, jar, expected, timeoutSeconds, out string standardError);

				// a program that ended as expected because it ran into code that was left out has not passed
				// (a test that expects an unhandled exception gets one from the code that stands in, too)
				if (failure == null && LeftOutCodeIn(standardError) is { } reached) failure = "ran into code the target does not compile: " + reached;
			}
			else
			{
				failure = "did not compile\n" + DescribeErrors(result.Diagnostics, verbose);
			}

			if (failure == null)
			{
				++passed;
				Console.WriteLine($"PASS  {label}");
			}
			else if (LaterOnJava.TryGetValue(test.Name, out string? part))
			{
				Skip(label, "later", part, ref later);
			}
			else if (NotYetOnJava(result.Diagnostics) is { } missing)
			{
				// before unsafe code: a number in place of a reference is also what is left of a type the core library does not have
				Skip(label, "not yet", missing, ref notYet);
			}
			else if (HasUnsafeCode(result.Diagnostics))
			{
				Skip(label, "not for this target", "has unsafe code", ref notForTarget);
			}
			else
			{
				failures.Add(label);
				Console.WriteLine($"FAIL  {label}: {Indent(failure)}");
			}

			if (verbose)
			{
				foreach (var diagnostic in result.Diagnostics.All.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning))
				{
					Console.WriteLine("      " + Indent(diagnostic.ToString()));
				}
			}
		}

		Console.WriteLine();
		Console.WriteLine($"{passed} passed, {failures.Count} failed, {notYet} not yet, {later} later, {notForTarget} not for this target in {stopwatch.Elapsed.TotalSeconds:F1}s");
		foreach (var pair in skipReasons.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal)) Console.WriteLine($"  skipped ({pair.Value}): {pair.Key}");
		foreach (string failure in failures) Console.WriteLine($"  failed: {failure}");
		return failures.Count == 0 ? 0 : 1;
	}

	/// <summary>Runs the jar of one test with <c>java -jar</c>. Returns null when it behaved as expected, otherwise what went wrong.</summary>
	private static string? RunJavaTest(TestCase test, JavaRuntime java, string jar, string? expectedOutput, int timeoutSeconds, out string standardError)
	{
		var startInfo = new ProcessStartInfo(java.Executable)
		{
			WorkingDirectory = Path.GetDirectoryName(jar)!,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};

		// every class is verified, also where a JVM would trust it: a class file the emitter got wrong fails here
		startInfo.ArgumentList.Add("-Xverify:all");
		startInfo.ArgumentList.Add("-jar");
		startInfo.ArgumentList.Add(jar);
		foreach (string argument in test.Arguments) startInfo.ArgumentList.Add(argument);

		return RunProcess(test, startInfo, expectedOutput, timeoutSeconds, out standardError);
	}

	/// <summary>
	/// The line of what a program wrote to standard error that names code the compiler left out: the message
	/// of the exception such code throws, which is there when nothing of the program caught it.
	/// </summary>
	private static string? LeftOutCodeIn(string standardError)
	{
		foreach (string line in standardError.Split('\n'))
		{
			if (line.Contains("Method not found: ", StringComparison.Ordinal) || line.Contains("Type not found: ", StringComparison.Ordinal)
				|| line.Contains(JavaDiagnostics.NotYet, StringComparison.Ordinal) || line.Contains(JavaDiagnostics.Unsafe, StringComparison.Ordinal))
			{
				return line.Trim();
			}
		}
		return null;
	}
}
