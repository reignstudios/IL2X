using IL2X.Core;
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

/// <summary>The emit backends <c>--target</c> can name.</summary>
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
/// What a run compiles for, from <see cref="SystemOptions"/>: the platform, the processor, and what
/// <c>--compiler</c> named for the target of the run.
/// </summary>
/// <param name="Architecture">The processor. For a platform without one (wasm, asmjs, pnacl) it is the one of this machine, which nothing reads.</param>
/// <param name="ArchitectureNamed">Whether <c>--arch</c> named a processor.</param>
/// <param name="Compiler">C target: the compiler that was named, or the one of a hosted platform; null when the run looks for one.</param>
/// <param name="Java">Java target: the release of Java the class files are written for.</param>
internal sealed record SystemChoice(PlatformDescription Platform, TargetArchitecture Architecture, bool ArchitectureNamed, CCompiler? Compiler, JavaVersion Java);

/// <summary>
/// The three options that say what a program is built for and with, which mean the same for every target:
/// <c>--platform</c> (the system: win-11, macos-26, wasm; auto is this machine), <c>--compiler</c> (msvc,
/// clang, gcc, javac) and <c>--arch</c> (the processor: x64, arm64; none for a platform without one). They
/// are kept as the texts the command line has until <see cref="Resolve"/> reads them together, since each
/// depends on the others wherever it stands. A run compiles for one of each: a list or a second one is an error.
/// </summary>
internal sealed class SystemOptions
{
	private string? platform;
	private string? compiler;
	private string? architecture;

	/// <summary>Takes <paramref name="option"/> when it is one of the three. Returns false when it is not.</summary>
	public bool TryRead(string option, ArgumentReader reader)
	{
		switch (option)
		{
			case "--platform": platform = One(option, platform, reader.Value(option), "platform"); return true;
			case "--compiler": compiler = One(option, compiler, reader.Value(option), "compiler"); return true;
			case "--arch": architecture = One(option, architecture, reader.Value(option), "processor"); return true;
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
	/// Reads the three options for a target. Without <c>--platform</c>, or with <c>--platform auto</c>, the
	/// platform is the one of this machine, and an error where the machine has none. Without <c>--arch</c> the
	/// processor is the one of this machine, or the one processor of a platform that has only one. A platform
	/// and a processor that do not exist together, and a compiler that does not build for the platform, are errors.
	/// </summary>
	public SystemChoice Resolve(EmitTarget target)
	{
		bool noProcessor = architecture != null && architecture.Equals("none", StringComparison.OrdinalIgnoreCase);
		TargetArchitecture? named = architecture == null || noProcessor ? null : CommandLine.ParseArchitecture(architecture);
		var machine = SimdDescription.HostArchitecture;

		PlatformDescription resolved;
		if (platform == null || platform.Equals(PlatformDescription.AutoName, StringComparison.OrdinalIgnoreCase))
		{
			if (noProcessor) throw new UsageException("--arch none is for a platform without a processor (wasm, asmjs, pnacl), and the platform of this machine has one: name the platform with --platform");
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
		switch (target)
		{
			case EmitTarget.C:
				cCompiler = compiler != null ? CommandLine.ParseCompiler(compiler) : HostedPlatform.CompilerOf(resolved);
				// what does not go together is an error of the command line, before anything is read or built
				if (new CTargetDescription { Platform = resolved, Architecture = processor, Compiler = cCompiler, GenerateOnly = true }.PlatformProblem() is { } mismatch)
					throw new UsageException(mismatch);
				break;
			case EmitTarget.Llvm:
				if (compiler != null && !compiler.Equals("clang", StringComparison.OrdinalIgnoreCase))
					throw new UsageException($"The compiler of the LLVM target is clang, not '{compiler}': {CommandLine.OwnClang}");
				break;
			case EmitTarget.Java:
				if (compiler != null)
				{
					java = JavaVersion.OfCompiler(compiler)
						?? throw new UsageException($"Unknown compiler '{compiler}' of the Java target (expected one of {JavaVersion.CompilerNames}). It names the Java the class files are written for; no Java compiler runs.");
				}
				break;
		}
		return new SystemChoice(resolved, processor, named != null, cCompiler, java);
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

	/// <summary>The names of <see cref="DesktopCompilers"/> for the error that none of them was found.</summary>
	public static string DesktopCompilerNames => string.Join(" and ", DesktopCompilers.Select(HostedPlatform.CompilerName));

	/// <summary>The first of <see cref="DesktopCompilers"/> that is installed, or null when none is.</summary>
	public static CCompiler? FindDefaultCompiler(CTargetDescription options)
	{
		foreach (var compiler in DesktopCompilers)
		{
			if (CToolchain.Create(compiler, options).IsAvailable(out _)) return compiler;
		}
		return null;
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
	/// The value of <c>--compiler</c> for the C target: msvc, clang or gcc for a system of a machine, and the
	/// compiler of a hosted platform by the name its SDK has for it. A hosted platform needs no naming of its
	/// compiler: it has one.
	/// </summary>
	public static CCompiler ParseCompiler(string value)
	{
		string name = value.Trim();
		return name.ToLowerInvariant() switch
		{
			"msvc" or "vc" or "vc++" or "cl" => CCompiler.Msvc,
			"clang" => CCompiler.Clang,
			"gcc" => CCompiler.Gcc,
			"emcc" => CCompiler.Wasm,
			"emcc-fastcomp" => CCompiler.AsmJs,
			"pnacl-clang" => CCompiler.PNaCl,
			"nacl-clang" => CCompiler.NaCl,
			_ => throw new UsageException($"Unknown C compiler '{name}' (expected msvc, clang or gcc; a hosted platform has its own: emcc for wasm, emcc-fastcomp for asmjs, nacl-clang for nacl, pnacl-clang for pnacl)")
		};
	}

	/// <summary>Where the Clang of the LLVM target comes from, for messages.</summary>
	public const string OwnClang = "the LLVM target builds with a Clang it finds on its own: the one of the Visual Studio LLVM toolset on Windows, the one on the PATH on Linux and macOS";

	/// <summary>
	/// The value of <c>--target</c>, the emit backend of the run. A run compiles for one target, so the option
	/// given a second time is an error (<paramref name="given"/> says whether an earlier one was read).
	/// </summary>
	public static EmitTarget ParseTarget(string value, bool given)
	{
		if (given) throw new UsageException("--target was given more than once. A run compiles for one target; run once for each target.");
		return value.ToLowerInvariant() switch
		{
			"c" => EmitTarget.C,
			"llvm" => EmitTarget.Llvm,
			"java" => EmitTarget.Java,
			_ => throw new UsageException($"Unknown target '{value}' (expected c, llvm or java)")
		};
	}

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
				"--clang" or "--gcc" => $"{option} cannot be used with --target java: the compiler writes the class files itself, and no other compiler runs",
				"--no-build" => "--no-build cannot be used with --target java: there is nothing to build, the compiler writes the jar itself",
				"--simd-level" or "--simd-vector" or "--simd-extension" or "--no-simd" =>
					$"{option} cannot be used with --target java: the JVM compiles for the processor it runs on",
				"--gc" or "--gc-stress" or "--gc-roots" or "--gc-unsafe-per-thread" => $"{option} cannot be used with --target java: the collector of the program is the one of the JVM",
				"--remove-bounds-checks" or "--remove-null-checks" => $"{option} cannot be used with --target java: the JVM checks every array index and every reference itself",
				"--no-stack-nulling" => "--no-stack-nulling cannot be used with --target java: the JVM accepts no variable without a value",
				_ => $"{option} is not an option of the Java target and cannot be used with --target java"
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
				"--clang" => $"--clang cannot be used with --target llvm: {OwnClang}; it has no option for another one",
				"--layout" => "--layout cannot be used with --target llvm: the LLVM target has one layout, a module for every type",
				_ => $"{option} is an option of the C target and cannot be used with --target llvm"
			});
		}
	}

	/// <summary>The collector of the LLVM target for a value of <c>--gc</c>.</summary>
	public static LlvmGarbageCollector ToLlvmGarbageCollector(CGarbageCollector collector) => collector switch
	{
		CGarbageCollector.Portable => LlvmGarbageCollector.Portable,
		CGarbageCollector.None => LlvmGarbageCollector.None,
		_ => throw new UsageException("--gc boehm cannot be used with --target llvm: the collectors of the LLVM target are portable and none")
	};

	/// <summary>The value of <c>--gc-roots</c>: whether the methods of the program keep lists of their references (precise).</summary>
	public static bool ParseGcRoots(string value) => value.ToLowerInvariant() switch
	{
		"conservative" => false,
		"precise" => true,
		_ => throw new UsageException($"Unknown value '{value}' of --gc-roots (expected conservative or precise)")
	};

	public const string GcRootsNeedsLlvm = "--gc-roots is an option of the LLVM target and needs --target llvm";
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

	public static CBuildConfiguration ParseConfiguration(string value) => value.ToLowerInvariant() switch
	{
		"debug" => CBuildConfiguration.Debug,
		"release" => CBuildConfiguration.Release,
		_ => throw new UsageException($"Unknown configuration '{value}' (expected debug or release)")
	};

	/// <summary>The value of <c>--optimization-level</c>: 2 or 3, the number behind -O of the C compilers.</summary>
	public static int ParseOptimizationLevel(string value) => value.Trim() switch
	{
		"2" => 2,
		"3" => 3,
		_ => throw new UsageException($"Unknown optimization level '{value}' (expected 2 or 3: the level of a release build, 2 unless it is named)")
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
