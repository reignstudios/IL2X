using IL2X.Core;
using IL2X.Core.Toolchains;
using IL2X.Emitter.C;
using IL2X.Emitter.C.Toolchains;
using IL2X.Emitter.Java;
using IL2X.Emitter.LLVM;

namespace IL2X.CLI;

/// <summary>Thrown for invalid command line input; the message is shown to the user together with a hint to the help.</summary>
internal sealed class UsageException : Exception
{
	public UsageException(string message) : base(message) { }
}

/// <summary>What a run generates. The compiler of the run says which (<c>--compiler</c>): a C compiler, <c>llvm</c> or <c>javac</c>.</summary>
internal enum EmitTarget
{
	C,
	Llvm,
	Java
}

/// <summary>Reads command line arguments one option at a time.</summary>
internal sealed class ArgumentReader
{
	private readonly string[] arguments;
	private int position;

	public ArgumentReader(string[] arguments, int start)
	{
		this.arguments = arguments;
		position = start;
	}

	public bool HasMore => position < arguments.Length;

	public string Next() => arguments[position++];

	/// <summary>The value following an option.</summary>
	public string Value(string option)
	{
		if (!HasMore) throw new UsageException($"Option '{option}' needs a value");
		return arguments[position++];
	}
}

/// <summary>
/// The SIMD options of a run, kept as the texts the command line has until <see cref="Resolve"/> reads them.
/// Both commands hand their options to <see cref="TryRead"/> and ask for the result once the whole command
/// line is read: this is the one place that turns SIMD off, for <c>--no-simd</c> and for the hosted
/// compilers, before a text is parsed or checked, so nothing behind it has a case for that.
/// </summary>
internal sealed class SimdOptions
{
	/// <summary>The options as they were given, each with its value ("--simd-level x86-64-v3"), in their order.</summary>
	private readonly List<string> given = new();
	private readonly List<string> levels = new();
	private readonly List<string> vectorChoices = new();
	private readonly List<string> extensions = new();
	private bool off;

	/// <summary>Takes <paramref name="option"/> when it is one of the SIMD options. Returns false when it is not.</summary>
	public bool TryRead(string option, ArgumentReader reader)
	{
		switch (option)
		{
			case "--simd-level":
			{
				string value = reader.Value(option);
				levels.Add(value);
				given.Add($"{option} {value}");
				return true;
			}
			case "--simd-vector":
			{
				string value = reader.Value(option);
				vectorChoices.Add(value);
				given.Add($"{option} {value}");
				return true;
			}
			case "--simd-extension":
			{
				string value = reader.Value(option);
				extensions.Add(value);
				given.Add($"{option} {value}");
				return true;
			}
			case "--no-simd": off = true; return true;
			default: return false;
		}
	}

	/// <summary>
	/// What the build is compiled for. SIMD is off with <c>--no-simd</c> and for the hosted platforms (wasm,
	/// asmjs, nacl, pnacl; <paramref name="compiler"/> is the compiler of the run), which have no intrinsics.
	/// The other options are then dropped as the texts they are, wherever they stand and whatever they say
	/// (a level that does not exist is no error then), and a note names them so that nobody is left thinking
	/// they applied.
	/// </summary>
	public SimdDescription Resolve(TargetArchitecture architecture, CCompiler? compiler)
	{
		string? reason = off ? "--no-simd"
			: compiler is { } named && HostedPlatform.IsHosted(named) ? $"the platform {HostedPlatform.PlatformOf(named).Id} has no SIMD support"
			: null;
		if (reason != null)
		{
			if (given.Count != 0) Console.WriteLine($"note: {reason}: ignoring {string.Join(", ", given)}");
			given.Clear();
			levels.Clear();
			vectorChoices.Clear();
			extensions.Clear();
		}
		return CommandLine.ParseSimd(levels, vectorChoices, extensions, architecture);
	}
}

/// <summary>
/// What a run compiles for and with, from <see cref="SystemOptions"/>: what is generated, the platform, the
/// processor, and what <c>--compiler</c> and <c>--target</c> named.
/// </summary>
/// <param name="Target">What the run generates, which the compiler says: C for a C compiler, LLVM IR for <c>llvm</c>, class files for <c>javac</c>.</param>
/// <param name="Architecture">The processor. For a platform without one (wasm, asmjs, pnacl) it is the one of this machine, which nothing reads.</param>
/// <param name="ArchitectureNamed">Whether <c>--arch</c> named a processor.</param>
/// <param name="Compiler">C: the compiler that was named, or the one of a hosted platform; null when the run looks for one.</param>
/// <param name="CompilerVersion">The version behind the name of the compiler (<c>msvc-14.29</c>, <c>llvm-22</c>), or null for the newest.</param>
/// <param name="Java">Java: the release of Java the class files are written for (<c>--target jvm-17</c>).</param>
internal sealed record SystemChoice(EmitTarget Target, PlatformDescription Platform, TargetArchitecture Architecture, bool ArchitectureNamed, CCompiler? Compiler, CompilerVersion? CompilerVersion, JavaVersion Java);

/// <summary>
/// The options that say how the generated code is built: <c>--optimization-level</c> (0 to 3, 2 without
/// it), <c>--debug</c> (the build writes debug information and is the same otherwise) and
/// <c>--configuration</c>, whose value debug is the two together: <c>--debug --optimization-level 0</c>.
/// Both commands hand their options to <see cref="TryRead"/> and ask for the result once the whole command
/// line is read, since the options depend on each other wherever they stand.
/// </summary>
internal sealed class BuildOptions
{
	private int? level;
	private bool debug;
	private bool configurationDebug;

	/// <summary>Takes <paramref name="option"/> when it is one of the three. Returns false when it is not.</summary>
	public bool TryRead(string option, ArgumentReader reader)
	{
		switch (option)
		{
			case "--optimization-level": level = CommandLine.ParseOptimizationLevel(reader.Value(option)); return true;
			case "--debug": debug = true; return true;
			case "--configuration": configurationDebug = CommandLine.ParseConfiguration(reader.Value(option)); return true;
			default: return false;
		}
	}

	/// <summary>The level of the build and whether it writes debug information.</summary>
	public (int OptimizationLevel, bool DebugInformation) Resolve()
	{
		if (!configurationDebug) return (level ?? 2, debug);
		if (level is { } named && named != 0)
		{
			throw new UsageException($"--optimization-level {named} cannot be used with --configuration debug, which is --debug --optimization-level 0: name --debug and the level without --configuration");
		}
		return (0, true);
	}
}

/// <summary>
/// The options that say what a program is built for and with, which mean the same whatever is generated:
/// <c>--platform</c> (the system: win-11, mac-26, wasm-2.0; auto is this machine), <c>--compiler</c> (the
/// tool, which also says what is generated: msvc, clang and gcc write C, llvm LLVM IR, javac class files;
/// msvc-14.29 or clang-22 names its version), <c>--arch</c> (the processor: x64, arm64; none for a platform
/// without one) and <c>--target</c> (the runtime where it is apart from the compiler: jvm-17 for javac).
/// They are kept as the texts the command line has until <see cref="Resolve"/> reads them together, since
/// each depends on the others wherever it stands. A run compiles for one of each: a list or a second one is an error.
/// </summary>
internal sealed class SystemOptions
{
	private string? platform;
	private string? compiler;
	private string? architecture;
	private string? runtime;

	/// <summary>Takes <paramref name="option"/> when it is one of the four. Returns false when it is not.</summary>
	public bool TryRead(string option, ArgumentReader reader)
	{
		switch (option)
		{
			case "--platform": platform = One(option, platform, reader.Value(option), "platform"); return true;
			// -c is the short form, and every message names the long one, so the two give the same errors
			case "-c" or "--compiler": compiler = One("--compiler", compiler, reader.Value("--compiler"), "compiler"); return true;
			case "--arch": architecture = One(option, architecture, reader.Value(option), "processor"); return true;
			case "--target": runtime = One(option, runtime, reader.Value(option), "runtime"); return true;
			default: return false;
		}
	}

	private static string One(string option, string? given, string value, string what)
	{
		string oneOnly = $"A run compiles for one {what}; run once for each {what}.";
		if (value.Contains(',') || value.Contains(';')) throw new UsageException($"'{option} {value}' names more than one {what}. {oneOnly}");
		if (given != null) throw new UsageException($"{option} was given more than once. {oneOnly}");
		return value.Trim();
	}

	/// <summary>
	/// Reads the options together. The compiler says what is generated, and C without one. Without
	/// <c>--platform</c>, or with <c>--platform auto</c>, the platform is the one of this machine, and an error
	/// where the machine has none. Without <c>--arch</c> the processor is the one of this machine, or the one
	/// processor of a platform that has only one. A platform and a processor that do not exist together, a
	/// compiler that does not build for the platform, and a runtime for a compiler that has none apart from
	/// itself are errors.
	/// </summary>
	public SystemChoice Resolve()
	{
		var (target, namedCompiler, version) = CommandLine.ParseCompiler(compiler);
		bool noProcessor = architecture != null && architecture.Equals("none", StringComparison.OrdinalIgnoreCase);
		TargetArchitecture? named = architecture == null || noProcessor ? null : CommandLine.ParseArchitecture(architecture);
		var machine = SimdDescription.HostArchitecture;

		PlatformDescription resolved;
		if (platform == null || platform.Equals(PlatformDescription.AutoName, StringComparison.OrdinalIgnoreCase))
		{
			if (noProcessor) throw new UsageException("--arch none is for a platform without a processor (wasm-2.0, asmjs, pnacl), and the platform of this machine has one: name the platform with --platform");
			resolved = PlatformDescription.Auto(named ?? machine, out string problem)
				?? throw new UsageException(char.ToUpperInvariant(problem[0]) + problem[1..]);
		}
		else resolved = CommandLine.ParsePlatform(platform);

		TargetArchitecture processor;
		if (!resolved.HasProcessor)
		{
			if (named != null) throw new UsageException($"The platform {resolved.Id} has no processor: --arch is none with it, or left out");
			processor = machine;
		}
		else
		{
			if (noProcessor) throw new UsageException($"--arch none is for a platform without a processor, and {resolved.Id} has one: {resolved.ArchitectureNames}");
			processor = named ?? (resolved.Architectures.Contains(machine) || resolved.Architectures.Count != 1 ? machine : resolved.Architectures[0]);
			if (resolved.ProblemWith(processor) is { } noSuchSystem) throw new UsageException(noSuchSystem);
		}

		CCompiler? cCompiler = null;
		var java = JavaVersion.Default;
		if (target == EmitTarget.Java)
		{
			if (runtime != null)
			{
				java = JavaVersion.OfTarget(runtime)
					?? throw new UsageException($"Unknown target '{runtime}' (expected {JavaVersion.TargetNames}). It names the Java the class files of --compiler javac are written for; without it that is the newest one IL2X has.");
			}
		}
		else if (runtime != null)
		{
			string with = compiler != null ? "--compiler " + compiler : "a run without --compiler, which writes C";
			throw new UsageException($"--target names the runtime of a program whose compiler has one apart from itself: the JVM of --compiler javac ({JavaVersion.TargetNames}). It cannot be used with {with}: what a C compiler or llvm builds runs without one");
		}

		if (target == EmitTarget.C)
		{
			cCompiler = namedCompiler ?? HostedPlatform.CompilerOf(resolved);
			// what does not go together is an error of the command line, before anything is read or built
			if (new CTargetDescription { Platform = resolved, Architecture = processor, Compiler = cCompiler, CompilerVersion = version, SourceOnly = true }.PlatformProblem() is { } mismatch)
				throw new UsageException(mismatch);
		}
		return new SystemChoice(target, resolved, processor, named != null, cCompiler, version, java);
	}
}

/// <summary>
/// The options that say what a run writes of the program: <c>--output-type</c> (exe, the default: a program
/// that starts itself; library: one a host application loads) and <c>--output-library</c> (the kind of a
/// library: dynamic or static). They are kept as the texts the command line has until <see cref="Resolve"/>
/// reads them together with what the program is for, since the platform says which kinds of library exist.
/// A run writes one output: a list or a second one is an error.
/// </summary>
internal sealed class OutputOptions
{
	private string? type;
	private string? library;

	/// <summary>
	/// The run writes the source of what <see cref="Resolve"/> returned and builds nothing
	/// (<c>--output-type exe-source</c>, <c>library-source</c>). Set by <see cref="Resolve"/>.
	/// </summary>
	public bool SourceOnly { get; private set; }

	/// <summary>Takes <paramref name="option"/> when it is one of the two. Returns false when it is not.</summary>
	public bool TryRead(string option, ArgumentReader reader)
	{
		switch (option)
		{
			case "--output-type": type = One(option, type, reader.Value(option)); return true;
			case "--output-library": library = One(option, library, reader.Value(option)); return true;
			default: return false;
		}
	}

	private static string One(string option, string? given, string value)
	{
		const string oneOnly = "A run writes one output; run once for each.";
		if (value.Contains(',') || value.Contains(';')) throw new UsageException($"'{option} {value}' names more than one output. {oneOnly}");
		if (given != null) throw new UsageException($"{option} was given more than once. {oneOnly}");
		return value.Trim();
	}

	/// <summary>
	/// Reads the two together. Without <c>--output-type</c> the output is an executable. A library is dynamic
	/// unless <c>--output-library</c> says otherwise. The two source values write the code of either and
	/// build nothing (<see cref="SourceOnly"/>); they are errors with the Java target, which has no step
	/// between its code and the jar. <c>--output-library</c> without a library and with the Java target,
	/// whose library is a jar, are errors, and so is a library of either kind for a platform that builds none
	/// (the hosted platforms).
	/// </summary>
	public OutputKind Resolve(SystemChoice system)
	{
		string? value = type?.ToLowerInvariant();
		bool isLibrary = value switch
		{
			null or "exe" or "exe-source" => false,
			"library" or "library-source" => true,
			_ => throw new UsageException($"Unknown output type '{type}' (expected exe, a program that starts itself, library, which a host application loads, or exe-source or library-source, the source code of either to build with tools of your own)")
		};
		SourceOnly = value is "exe-source" or "library-source";
		if (SourceOnly && system.Target == EmitTarget.Java)
		{
			throw new UsageException($"--output-type {value} cannot be used with --compiler javac: the Java target has no separate build step, the compiler writes the jar itself (use --output-type {(isLibrary ? "library" : "exe")})");
		}
		OutputKind? kind = library?.ToLowerInvariant() switch
		{
			null => null,
			"dynamic" => OutputKind.DynamicLibrary,
			"static" => OutputKind.StaticLibrary,
			_ => throw new UsageException($"Unknown kind of library '{library}' (expected dynamic or static)")
		};
		if (kind != null && !isLibrary) throw new UsageException("--output-library names the kind of a library and needs --output-type library or library-source");
		if (kind != null && system.Target == EmitTarget.Java) throw new UsageException("--output-library cannot be used with --compiler javac: a library of the Java target is a jar, which is one kind");
		if (!isLibrary) return OutputKind.Executable;

		// the code of a library for a platform that builds none is the static form, the one a host of such a platform can use
		var output = kind ?? (SourceOnly && !system.Platform.BuildsLibraries ? OutputKind.StaticLibrary : OutputKind.DynamicLibrary);
		if (system.Platform.ProblemWith(output, SourceOnly) is { } noLibrary) throw new UsageException(noLibrary);
		return output;
	}
}

/// <summary>Parsing of the options that are shared by the publish and test commands.</summary>
internal static class CommandLine
{
	/// <summary>
	/// The desktop compilers this machine can build with (no GCC on Windows), the native one of the system
	/// first: the order they are looked for in when <c>--compiler</c> is omitted. A hosted platform (wasm,
	/// asmjs, pnacl, nacl) has its own compiler.
	/// </summary>
	public static readonly CCompiler[] DesktopCompilers =
		(OperatingSystem.IsWindows() ? new[] { CCompiler.Msvc, CCompiler.Clang }
			: OperatingSystem.IsMacOS() ? new[] { CCompiler.Clang, CCompiler.Gcc } : new[] { CCompiler.Gcc, CCompiler.Clang })
		.Where(compiler => HostedPlatform.CanUseCompiler(compiler, out _)).ToArray();

	/// <summary>The first of <see cref="DesktopCompilers"/> that is installed, or null when none is.</summary>
	public static CCompiler? FindDefaultCompiler(CTargetDescription options)
	{
		foreach (var compiler in DesktopCompilers)
		{
			if (CToolchain.Create(compiler, options).IsAvailable(out _)) return compiler;
		}
		return null;
	}

	/// <summary>
	/// Whether a desktop compiler of this machine builds for the processor at all, which it is asked for the
	/// newest platform of the machine: then a run that found none lacks a compiler for its platform (a Visual
	/// C++ old enough for win-7), not one for the processor.
	/// </summary>
	public static bool HasCompilerForProcessor(CTargetDescription options)
	{
		if (PlatformDescription.Auto(options.Architecture, out _) is not { } newest || newest.Id == options.Platform.Id) return false;
		var platform = options.Platform;
		options.Platform = newest;
		try
		{
			return FindDefaultCompiler(options) != null;
		}
		finally
		{
			options.Platform = platform;
		}
	}

	/// <summary>What keeps each of <see cref="DesktopCompilers"/> from building, for the error of a run that found none.</summary>
	public static string DesktopCompilerProblems(CTargetDescription options)
	{
		var problems = new List<string>();
		foreach (var compiler in DesktopCompilers)
		{
			if (!CToolchain.Create(compiler, options).IsAvailable(out string problem)) problems.Add(HostedPlatform.CompilerName(compiler) + ": " + problem);
		}
		return string.Join("; ", problems);
	}

	/// <summary>Handles an option of the shared IL pipeline. Returns false when the option is not one of them.</summary>
	public static bool TryParseOptimizationOption(string option, OptimizationDescription optimization)
	{
		switch (option)
		{
			case "--remove-bounds-checks": optimization.RemoveBoundsChecks = true; return true;
			case "--remove-null-checks": optimization.RemoveNullChecks = true; return true;
			case "--no-stack-nulling": optimization.DisableStackNulling = true; return true;
			case "--no-inline": optimization.InlineMethods = false; return true;
			case "--no-optimize": optimization.OptimizeIL = false; return true;
			default: return false;
		}
	}

	/// <summary>Handles an option that names where a tool of the C target is. Returns false when the option is not one of them.</summary>
	public static bool TryParseToolLocation(string option, ArgumentReader reader, CToolLocations tools)
	{
		switch (option)
		{
			case "--gcc": tools.Gcc = reader.Value(option); return true;
			case "--clang": tools.Clang = reader.Value(option); return true;
			case "--emsdk": tools.EmscriptenSdk = reader.Value(option); return true;
			case "--emsdk-node": tools.EmscriptenNode = reader.Value(option); return true;
			case "--asmjs-emsdk": tools.AsmJsEmscriptenSdk = reader.Value(option); return true;
			case "--nacl-sdk": tools.NaClSdk = reader.Value(option); return true;
			case "--nacl-sel-ldr": tools.NaClSelLdr = reader.Value(option); return true;
			case "--python27": tools.Python27 = reader.Value(option); return true;
			case "--firefox": tools.Firefox = reader.Value(option); return true;
			case "--chrome": tools.Chrome = reader.Value(option); return true;
			default: return false;
		}
	}

	/// <summary>
	/// The value of <c>--compiler</c>, which says what a run generates and what builds it: msvc, clang or gcc
	/// for C; the compiler of a hosted platform by the name its SDK has for it (such a platform needs no
	/// naming of its compiler: it has one); llvm for LLVM IR, which the Clang of an LLVM builds; javac for
	/// the class files of a JVM. msvc, clang, gcc and llvm can have a version behind them (msvc-14.29,
	/// clang-22), which is matched against the compilers of the machine when the program is built. Without
	/// the option (null) the run generates C and looks for a compiler itself.
	/// </summary>
	public static (EmitTarget Target, CCompiler? Compiler, CompilerVersion? Version) ParseCompiler(string? value)
	{
		if (value == null) return (EmitTarget.C, null, null);
		string name = value.Trim().ToLowerInvariant();
		switch (name)
		{
			case "emcc": return (EmitTarget.C, CCompiler.Wasm, null);
			case "emcc-fastcomp": return (EmitTarget.C, CCompiler.AsmJs, null);
			case "pnacl-clang": return (EmitTarget.C, CCompiler.PNaCl, null);
			case "nacl-clang": return (EmitTarget.C, CCompiler.NaCl, null);
			case "javac": return (EmitTarget.Java, null, null);
		}

		int dash = name.IndexOf('-');
		string tool = dash < 0 ? name : name[..dash];
		(EmitTarget Target, CCompiler? Compiler)? known = tool switch
		{
			"msvc" or "vc" or "vc++" or "cl" => (EmitTarget.C, CCompiler.Msvc),
			"clang" => (EmitTarget.C, CCompiler.Clang),
			"gcc" => (EmitTarget.C, CCompiler.Gcc),
			"llvm" => (EmitTarget.Llvm, null),
			_ => null
		};
		if (known is not { } found)
		{
			// -c is the configuration in the commands of dotnet, so the one who wrote "-c Release" is told where that is
			string configuration = name is "debug" or "release"
				? ". debug and release are chosen with --configuration (--configuration debug|release): -c is the short form of --compiler, where the commands of dotnet have it for the configuration"
				: "";
			throw new UsageException($"Unknown compiler '{value.Trim()}' (expected msvc, clang or gcc, which write C; llvm, which writes LLVM IR; or javac, which writes the class files of a JVM. "
				+ "msvc, clang, gcc and llvm can name their version: msvc-14.29, clang-22. A hosted platform has its own compiler: emcc for wasm-2.0, emcc-fastcomp for asmjs, nacl-clang for nacl, pnacl-clang for pnacl)"
				+ configuration);
		}
		if (dash < 0) return (found.Target, found.Compiler, null);
		var version = CompilerVersion.Parse(name[(dash + 1)..])
			?? throw new UsageException($"Unknown version '{name[(dash + 1)..]}' of the compiler {tool} (expected one to three numbers, as in {tool}-14 or {tool}-14.29: the newest compiler of the machine whose version begins with them builds)");
		return (found.Target, found.Compiler, version);
	}

	/// <summary>Where the Clang of the LLVM target comes from, for messages.</summary>
	public const string OwnClang = "--compiler llvm builds with a Clang it finds on its own: the one of the Visual Studio LLVM toolset on Windows, the one on the PATH on Linux and macOS";

	/// <summary>
	/// Refuses the options of a run for the Java target that are not in <paramref name="allowed"/>. The commands
	/// read the options of the C target whatever the target is, and the Java target has next to none of them:
	/// the compiler writes the jar itself, and the JVM that runs it brings the collector, the checks and the
	/// code for the processor.
	/// </summary>
	public static void RequireJavaOptions(IEnumerable<string> given, HashSet<string> allowed)
	{
		foreach (string option in given)
		{
			if (allowed.Contains(option)) continue;
			throw new UsageException(option switch
			{
				"--clang" or "--gcc" => $"{option} cannot be used with --compiler javac: the compiler writes the class files itself, and no other compiler runs",
				"--simd-level" or "--simd-vector" or "--simd-extension" or "--no-simd" =>
					$"{option} cannot be used with --compiler javac: the JVM compiles for the processor it runs on",
				"--gc" or "--gc-stress" or "--gc-roots" or "--gc-unsafe-per-thread" => $"{option} cannot be used with --compiler javac: the collector of the program is the one of the JVM",
				"--remove-bounds-checks" or "--remove-null-checks" => $"{option} cannot be used with --compiler javac: the JVM checks every array index and every reference itself",
				"--no-stack-nulling" => "--no-stack-nulling cannot be used with --compiler javac: the JVM accepts no variable without a value",
				"--debug" => "--debug cannot be used with --compiler javac: it is the debug information a C compiler or an LLVM writes, and the class files of the Java target carry none",
				_ => $"{option} is not an option of the Java target and cannot be used with --compiler javac"
			});
		}
	}

	/// <summary>
	/// Refuses the options of a run for the LLVM target that are not in <paramref name="allowed"/>. The commands
	/// read the options of the C target whatever the target is, and one the LLVM target does not have must not
	/// be accepted and then have no effect.
	/// </summary>
	public static void RequireLlvmOptions(IEnumerable<string> given, HashSet<string> allowed)
	{
		foreach (string option in given)
		{
			if (allowed.Contains(option)) continue;
			throw new UsageException(option switch
			{
				"--clang" => $"--clang cannot be used with --compiler llvm: {OwnClang}; a version behind the name picks among those (llvm-22)",
				"--layout" => "--layout cannot be used with --compiler llvm: the LLVM target has one layout, a module for every type",
				_ => $"{option} is an option of the C target and cannot be used with --compiler llvm"
			});
		}
	}

	/// <summary>The collector of the LLVM target for a value of <c>--gc</c>.</summary>
	public static LlvmGarbageCollector ToLlvmGarbageCollector(CGarbageCollector collector) => collector switch
	{
		CGarbageCollector.Portable => LlvmGarbageCollector.Portable,
		CGarbageCollector.None => LlvmGarbageCollector.None,
		_ => throw new UsageException("--gc boehm cannot be used with --compiler llvm: the collectors of the LLVM target are portable and none")
	};

	/// <summary>The value of <c>--gc-roots</c>: whether the methods of the program keep lists of their references (precise).</summary>
	public static bool ParseGcRoots(string value) => value.ToLowerInvariant() switch
	{
		"conservative" => false,
		"precise" => true,
		_ => throw new UsageException($"Unknown value '{value}' of --gc-roots (expected conservative or precise)")
	};

	public const string GcRootsNeedsLlvm = "--gc-roots is an option of the LLVM target and needs --compiler llvm";
	public const string GcRootsNeedsPortable = "--gc-roots precise is an option of the collector of IL2X and needs --gc portable";

	public static CGarbageCollector ParseGarbageCollector(string value) => value.ToLowerInvariant() switch
	{
		"boehm" => CGarbageCollector.Boehm,
		"portable" or "portablegc" => CGarbageCollector.Portable,
		"none" => CGarbageCollector.None,
		_ => throw new UsageException($"Unknown garbage collector '{value}' (expected boehm, portable or none)")
	};

	/// <summary>
	/// Undocumented suite/debug override only — root mode is otherwise the internal platform table.
	/// </summary>
	public static PortableGcRootingMode ParsePortableGcRooting(string value) => value.ToLowerInvariant() switch
	{
		"baseline" => PortableGcRootingMode.Baseline,
		"optimized" or "optimised" => PortableGcRootingMode.Optimized,
		"conservative" => PortableGcRootingMode.Conservative,
		_ => throw new UsageException($"Unknown PortableGC rooting mode '{value}' (suite override: baseline, optimized, or conservative)")
	};

	/// <summary>The value of <c>--configuration</c>: whether it is debug.</summary>
	public static bool ParseConfiguration(string value) => value.ToLowerInvariant() switch
	{
		"debug" => true,
		"release" => false,
		_ => throw new UsageException($"Unknown configuration '{value}' (expected debug or release)")
	};

	/// <summary>The value of <c>--optimization-level</c>: 0 to 3, the number behind -O of the C compilers.</summary>
	public static int ParseOptimizationLevel(string value) => value.Trim() switch
	{
		"0" => 0,
		"1" => 1,
		"2" => 2,
		"3" => 3,
		_ => throw new UsageException($"Unknown optimization level '{value}' (expected 0, 1, 2 or 3: how far the generated code is optimized, 2 unless it is named)")
	};

	public static TargetArchitecture ParseArchitecture(string value) => value.ToLowerInvariant() switch
	{
		"x64" or "amd64" or "x86-64" or "x86_64" => TargetArchitecture.X64,
		"x86" or "i386" or "i686" or "win32" => TargetArchitecture.X86,
		"arm64" or "aarch64" => TargetArchitecture.Arm64,
		"arm" or "arm32" => TargetArchitecture.Arm,
		"riscv64" or "rv64" => TargetArchitecture.RiscV64,
		_ => throw new UsageException($"Unknown architecture '{value}' (expected x64, x86, arm64, arm or riscv64, or none for a platform without a processor)")
	};

	public static PlatformDescription ParsePlatform(string value)
	{
		try
		{
			return PlatformDescription.Parse(value);
		}
		catch (FormatException exception)
		{
			throw new UsageException(exception.Message);
		}
	}

	/// <summary>
	/// The SIMD side of the build from what <c>--simd-level</c> and <c>--simd-vector</c> were given
	/// (<paramref name="values"/> and <paramref name="vectorChoices"/>, one entry each time the option was
	/// there; no level means none, which has no intrinsics). A run makes one build, so a list of levels is an
	/// error, and so is <c>--simd-level</c> given a second time. <c>--simd-vector</c> may be there more than once: the
	/// choices add up, and a type named twice is an error wherever it stands. The same holds for
	/// <c>--simd-extension</c> (<paramref name="extensions"/>) and an extension named twice.
	/// </summary>
	public static SimdDescription ParseSimd(IReadOnlyList<string> values, IReadOnlyList<string> vectorChoices, IReadOnlyList<string> extensions, TargetArchitecture architecture)
	{
		const string oneOnly = "A run makes one build; run once for each level.";
		if (values.Count > 1) throw new UsageException($"--simd-level was given more than once. {oneOnly}");

		string value = values.Count == 0 ? SimdDescription.None.Name : values[0];
		if (value.Contains(',') || value.Contains(';')) throw new UsageException($"'--simd-level {value}' names more than one SIMD level. {oneOnly}");
		try
		{
			var choices = new List<KeyValuePair<VectorType, VectorSet>>();
			foreach (string text in vectorChoices) choices.AddRange(SimdDescription.ParseVectorChoices(text));
			var names = new List<string>();
			foreach (string text in extensions) names.AddRange(SimdDescription.ParseExtensions(text));
			return SimdDescription.Parse(value, architecture, choices, names);
		}
		catch (FormatException exception)
		{
			throw new UsageException(exception.Message);
		}
	}

	public static string[] Split(string value) => value.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

	/// <summary>The entries of a list the way MSBuild writes one: separated by ';' only, so an entry can have a ','.</summary>
	public static string[] SplitEntries(string value) => value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

	/// <summary>Like <see cref="Split"/> for names of types: a ',' between the type arguments of a generic type (inside &lt;&gt; or []) does not end a name.</summary>
	public static string[] SplitNames(string value)
	{
		var names = new List<string>();
		int depth = 0;
		int start = 0;
		for (int i = 0; i <= value.Length; ++i)
		{
			char c = i == value.Length ? ';' : value[i];
			if (c is '<' or '[') ++depth;
			else if (c is '>' or ']') --depth;
			else if (c == ';' || (c == ',' && depth <= 0))
			{
				string name = value[start..i].Trim();
				if (name.Length != 0) names.Add(name);
				start = i + 1;
				depth = 0;
			}
		}
		return [.. names];
	}

	public static void PrintDiagnostics(DiagnosticBag diagnostics, bool verbose)
	{
		foreach (var diagnostic in diagnostics.All)
		{
			if (diagnostic.Severity == DiagnosticSeverity.Warning && !verbose && !diagnostic.Summary) continue;
			var stream = diagnostic.Severity == DiagnosticSeverity.Error ? Console.Error : Console.Out;
			stream.WriteLine(diagnostic.ToString());
		}
	}
}
