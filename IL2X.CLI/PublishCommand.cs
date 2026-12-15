using IL2X.Core;
using IL2X.Core.Emitters.C;
using IL2X.Core.Emitters.C.Toolchains;

namespace IL2X.CLI;

/// <summary>The publish command: compiles one .NET assembly for one or more emit targets.</summary>
internal static class PublishCommand
{
	public const string Help = """
		IL2X.CLI publish <program> [options]

		Compiles a .NET program ahead of time. The program is given as the assembly with the entry point
		(App.dll), as its executable (App.exe on Windows, App elsewhere), which starts the assembly next
		to it, or as a single-file app, which has its assemblies inside. The .NET runtime a self-contained
		program carries with it is not compiled: IL2X.CoreLib.C takes its place.
		Targets are emitted one after the other; options that follow a --target apply to that target.

		General options:
		  -o, --output <dir>           Output directory (default: 'il2x' next to the program).
		  --corelib <path>             IL2X.CoreLib.C.dll to use (default: next to the program, then next to the compiler).
		  --reference-path <dir>       Additional directory to search for referenced assemblies. Repeatable.
		  --3rdparty <dir>             The 3rdParty directory with native libraries (default: found automatically).
		  --reflect <names>            Assemblies and types that stay reflectable, separated by ',' or ';'. Repeatable.
		                               An assembly is named like its file without the extension, a type with its
		                               namespace (nested types as Outer+Inner), an instantiation of a generic type
		                               with its type arguments (System.Collections.Generic.List<System.Int32>, in
		                               quotes where the shell reads '<'). What code that finds things at run
		                               time needs is kept for them; everything else is compiled as without the option.
		                               An assembly whose name is written where Assembly.Load is called needs no naming.
		  --direct-pinvoke <entry>     P/Invoke methods the linker binds, as DirectPInvoke of .NET Native AOT does:
		                               'library' for every function a [DllImport] method imports from it, or
		                               'library!function' for one. Repeatable; several entries are separated by ';'.
		                               What defines the functions has to be linked (--native-library, --lib, --source).
		                               The case of a library name and the extension .dll, .so or .dylib do not matter.
		                               Methods that are not named look their function up when they are called first.
		  --direct-pinvoke-list <file> A file with one such entry per line (DirectPInvokeList of .NET). Lines that
		                               start with '#' are comments. Repeatable.
		  --remove-bounds-checks       Do not check array indices.
		  --remove-null-checks         Do not check references for null.
		  --no-stack-nulling           Never zero locals, whatever the assemblies ask for.
		  --no-inline                  Do not copy small and AggressiveInlining methods into their callers.
		  --no-optimize                Skip the IL optimizer (for debugging the compiler).
		  --strict                     Code IL2X cannot compile is an error. By default such a place throws
		                               NotSupportedException when it is reached and is listed as a warning.
		  -v, --verbose                Print warnings, including those of the C compilers. Printed without
		                               it: the libraries of the program that are not marked AOT compatible
		                               (IsAotCompatible in their project), which are compiled anyway.

		Tool locations (each is the only place tried when given; otherwise the environment variable, then PATH):
		  --gcc <file>                 The gcc executable (IL2X_GCC, then gcc on PATH). Not on Windows.
		  --clang <file>               A clang executable to use in place of the Clang of Visual Studio
		                               (IL2X_CLANG). On Windows no other Clang is looked for, not on PATH either.
		  --emsdk <dir>                Emscripten SDK of the wasm compiler (EMSDK / IL2X_EMSDK, then emcc on PATH).
		  --emsdk-node <file>          Node that runs wasm output (EMSDK_NODE, then node on PATH).
		  --asmjs-emsdk <dir>          Fastcomp Emscripten SDK of the asmjs compiler (IL2X_ASMJS_EMSDK).
		  --nacl-sdk <dir>             Pepper SDK (pepper_*) of the nacl and pnacl compilers (NACL_SDK_ROOT / IL2X_NACL_SDK).
		  --nacl-sel-ldr <file>        sel_ldr that runs nacl and pnacl output (IL2X_NACL_SEL_LDR).
		  --python27 <file>            Python 2.7 of the pnacl drivers (IL2X_PYTHON27, then python on PATH, then C:\Python27).
		  --firefox <file>             Firefox for 'test --host firefox' (IL2X_FIREFOX).
		  --chrome <file>              A Chrome with Native Client for 'test --host chrome' (IL2X_CHROME).

		Targets:
		  --target <name>              Start a new emit target. Supported: c (default when no target is given).
		  --target-output <dir>        Output directory of the target, relative to --output (default: target name).
		  --platform <name>            OS / API floor for this target: win-11, win-10, win-7, linux,
		                               macos (default: inferred from the host OS). Orthogonal to --target.

		Options of the C target:
		  --compiler <list>            C compilers to build with: msvc, clang, gcc, wasm, asmjs, pnacl, nacl
		                               (default: first desktop one installed). Hosted compilers are only used when named.
		                               gcc is not supported on Windows and is an error there: use msvc or clang.
		  --no-build                   Only generate C code.
		  --simd <list>                SIMD permutations to publish, each a complete output of its own:
		                                 none      no intrinsics: portable code that runs on any CPU
		                                 baseline  what every CPU of the architecture has: sse2 on x64/x86, neon on arm64 (default)
		                                 native    everything the CPU of this machine supports
		                                 sse, sse2, sse3, ssse3, sse4.1, sse4.2, avx, avx2, avx512,
		                                 x86-64-v2, x86-64-v3, x86-64-v4, neon
		                               A level includes the ones before it; avx512 is x86-64-v4 (AVX-512 F, BW, CD, DQ, VL).
		                               Single instruction sets are added with '+': fma, bmi1, bmi2, lzcnt, popcnt,
		                               vbmi (for example avx2+fma+bmi2). As in .NET Native AOT,
		                               IsSupported checks are constants of a permutation and nothing is checked at run
		                               time, so a permutation only runs on CPUs that have all of its instruction sets.
		                               With more than one permutation each is written to a sub directory with its name.
		  --arch <x64|x86|arm64|arm>   CPU family of the output (default: this machine). Code for another architecture
		                               is generated but not built: build it on the target or from an IDE project.
		  --gc <portable|boehm|none>   Garbage collector (default: portable).
		                               Boehm is only allowed on Windows, macOS, and Linux.
		  --gc-stress                  PortableGC: collect on every managed allocation (compile-time).
		  --gc-unsafe-per-thread       PortableGC: per-thread heaps without a global STW (unsafe).
		  --configuration <cfg>        debug or release (default: release).
		  --single-file                Emit one .c file instead of headers and a .c file per type.
		  --ide <vs>                   Also generate IDE projects: vs (Visual Studio solution and project).
		  --strip-type-names           Leave type names out of the binary.
		  --max-identifier-length <n>  Limit the length of generated identifiers.
		  --embed-resources <limit>    Manifest resources up to this many bytes become part of the executable; larger
		                               ones are written to the directory <name>.resources next to it, which has to be
		                               shipped with the executable (default: 1048576). 'all' embeds every resource,
		                               'none' no resource. Only programs that read manifest resources carry them.
		  --define <NAME[=VALUE]>      Preprocessor definition. Repeatable.
		  --include-dir <dir>          Include directory for native headers. Repeatable.
		  --source <file.c>            Additional C source to compile and link. Repeatable.
		  --lib <library>              Additional library to link. Repeatable.
		  --native-library <file>      Static library that becomes part of the executable, as NativeLibrary of .NET
		                               Native AOT does: with --direct-pinvoke the program needs no separate file
		                               for its native code. The file is one built for the compilers of the target.
		                               Repeatable.
		""";

	public static int Run(string[] arguments)
	{
		var reader = new ArgumentReader(arguments, 1);
		string? input = null;
		string? output = null;
		string? coreLib = null;
		string? thirdParty = null;
		bool verbose = false;
		bool strict = false;
		var referencePaths = new List<string>();
		var reflectable = new List<string>();
		var directPInvokes = new List<string>();
		var directPInvokeLists = new List<string>();
		var optimization = new OptimizationDescription();
		var tools = new CToolLocations();
		var targets = new List<CTargetDescription>();
		var noBuild = new HashSet<CTargetDescription>();
		var simdLists = new Dictionary<CTargetDescription, string>();
		var gcExplicit = new HashSet<CTargetDescription>();
		CTargetDescription? current = null;

		CTargetDescription Target()
		{
			if (current == null) targets.Add(current = new CTargetDescription());
			return current;
		}

		while (reader.HasMore)
		{
			string option = reader.Next();
			if (CommandLine.TryParseOptimizationOption(option, optimization)) continue;
			if (CommandLine.TryParseToolLocation(option, reader, tools)) continue;

			switch (option)
			{
				case "-o" or "--output": output = reader.Value(option); break;
				case "--corelib": coreLib = reader.Value(option); break;
				case "--reference-path": referencePaths.Add(reader.Value(option)); break;
				case "--3rdparty": thirdParty = reader.Value(option); break;
				case "--reflect": reflectable.AddRange(CommandLine.SplitNames(reader.Value(option))); break;
				case "--direct-pinvoke": directPInvokes.AddRange(CommandLine.SplitEntries(reader.Value(option))); break;
				case "--direct-pinvoke-list": directPInvokeLists.Add(Path.GetFullPath(reader.Value(option))); break;
				case "-v" or "--verbose": verbose = true; break;
				case "--strict": strict = true; break;

				case "--target":
				{
					string name = reader.Value(option);
					if (!name.Equals("c", StringComparison.OrdinalIgnoreCase))
					{
						throw new UsageException($"Unknown target '{name}'. Only the C target is implemented so far.");
					}
					targets.Add(current = new CTargetDescription());
					break;
				}
				case "--target-output": Target().OutputDirectory = reader.Value(option); break;
				case "--platform": Target().Platform = CommandLine.ParsePlatform(reader.Value(option)); break;

				case "--compiler": Target().Compilers.AddRange(CommandLine.ParseCompilers(reader.Value(option))); break;
				case "--no-build": noBuild.Add(Target()); break;
				case "--simd": simdLists[Target()] = reader.Value(option); break;
				case "--arch": Target().Architecture = CommandLine.ParseArchitecture(reader.Value(option)); break;
				case "--gc":
					Target().GarbageCollector = CommandLine.ParseGarbageCollector(reader.Value(option));
					gcExplicit.Add(Target());
					break;
				case "--gc-stress": Target().GcStress = true; break;
				case "--gc-unsafe-per-thread": Target().UnsafePerThreadGc = true; break;
				/* Undocumented suite/debug overrides — root mode is the internal platform table. */
				case "--portable-gc-rooting":
					Target().PortableGcRooting = CommandLine.ParsePortableGcRooting(reader.Value(option));
					Target().PortableGcRootingOverride = true;
					break;
				case "--verify-gc-rooting": Target().VerifyGcRooting = true; break;
				case "--no-verify-gc-rooting": Target().VerifyGcRooting = false; break;
				case "--configuration": Target().Configuration = CommandLine.ParseConfiguration(reader.Value(option)); break;
				case "--single-file": Target().SingleFile = true; break;
				case "--strip-type-names": Target().StripTypeNames = true; break;
				case "--embed-resources":
				{
					string value = reader.Value(option);
					if (value.Equals("all", StringComparison.OrdinalIgnoreCase)) Target().MaxEmbeddedResourceSize = -1;
					else if (value.Equals("none", StringComparison.OrdinalIgnoreCase)) Target().MaxEmbeddedResourceSize = 0;
					else if (long.TryParse(value, out long limit) && limit >= 0) Target().MaxEmbeddedResourceSize = limit;
					else throw new UsageException($"'{value}' is not a valid resource size limit (expected a number of bytes, all or none)");
					break;
				}
				case "--define": Target().Defines.Add(reader.Value(option)); break;
				case "--include-dir": Target().IncludeDirectories.Add(reader.Value(option)); break;
				case "--source": Target().AdditionalSourceFiles.Add(reader.Value(option)); break;
				case "--lib": Target().Libraries.Add(reader.Value(option)); break;
				case "--native-library": Target().NativeLibraries.Add(Path.GetFullPath(reader.Value(option))); break;

				case "--max-identifier-length":
				{
					string value = reader.Value(option);
					if (!int.TryParse(value, out int length) || length < 0) throw new UsageException($"'{value}' is not a valid identifier length");
					Target().MaxIdentifierLength = length;
					break;
				}
				case "--ide":
					foreach (string ide in CommandLine.Split(reader.Value(option)))
					{
						if (ide.ToLowerInvariant() is not ("vs" or "visualstudio")) throw new UsageException($"Unknown IDE '{ide}' (expected vs)");
						Target().IdeProjects.Add(CIdeProject.VisualStudio);
					}
					break;

				default:
					if (option.StartsWith('-')) throw new UsageException($"Unknown option '{option}'");
					if (input != null) throw new UsageException($"Only one program can be given (found '{input}' and '{option}')");
					input = option;
					break;
			}
		}

		if (input == null) throw new UsageException("No program was given");
		if (!File.Exists(input))
		{
			Console.Error.WriteLine($"error: File not found: {Path.GetFullPath(input)}");
			return 1;
		}
		if (targets.Count == 0) Target();

		foreach (var target in targets)
		{
			// where tools are is a fact of this machine, not of a target
			target.Tools = tools;

			// parsed last: the names depend on the architecture, which may be given after them
			if (simdLists.TryGetValue(target, out string? simdList)) target.Simd.AddRange(CommandLine.ParseSimd(simdList, target.Architecture));

			if (noBuild.Contains(target))
			{
				target.Compilers.Clear();
			}
			else if (target.Compilers.Count == 0)
			{
				if (target.Architecture != SimdDescription.HostArchitecture)
				{
					// the C compilers are only driven for this machine
					Console.WriteLine($"note: C code for {target.Architecture} is generated but not built here; build it on the target or from an IDE project (--ide vs)");
					continue;
				}

				var available = FindDefaultCompiler(target);
				if (available == null)
				{
					Console.Error.WriteLine($"error: No C compiler was found (looked for {CommandLine.AllCompilerNames}). Install one or pass --no-build to only generate C code.");
					return 1;
				}
				target.Compilers.Add(available.Value);
			}

			if (!gcExplicit.Contains(target) && target.Compilers.Count != 0)
				target.GarbageCollector = HostedPlatform.DefaultGarbageCollectorFor(target.Compilers);

			target.ApplyPortableGcRootingForCompilers();
		}

		var description = new CompilerDescription
		{
			InputAssemblyPath = input,
			OutputDirectory = output ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(input))!, "il2x"),
			CoreLibPath = coreLib,
			ThirdPartyDirectory = thirdParty
		};
		description.ReferenceSearchPaths.AddRange(referencePaths);
		description.Reflectable.AddRange(reflectable);
		description.DirectPInvokes.AddRange(directPInvokes);
		description.DirectPInvokeLists.AddRange(directPInvokeLists);
		description.TreatUnsupportedCodeAsError = strict;
		description.Optimization.OptimizeIL = optimization.OptimizeIL;
		description.Optimization.InlineMethods = optimization.InlineMethods;
		description.Optimization.RemoveBoundsChecks = optimization.RemoveBoundsChecks;
		description.Optimization.RemoveNullChecks = optimization.RemoveNullChecks;
		description.Optimization.DisableStackNulling = optimization.DisableStackNulling;
		description.Targets.AddRange(targets);

		var result = new Compiler().Compile(description);
		CommandLine.PrintDiagnostics(result.Diagnostics, verbose);

		foreach (var target in result.Targets)
		{
			Console.WriteLine($"{target.TargetName} [simd {target.Simd.Name}]: {target.GeneratedFiles.Count} files written to {target.OutputDirectory}");
			foreach (var executable in target.Executables) Console.WriteLine($"  {executable.Toolchain}: {executable.Path}");
		}

		if (!result.Success)
		{
			Console.Error.WriteLine("Publish failed.");
			return 1;
		}
		return 0;
	}

	/// <summary>The compiler to use when none was asked for: the native one of the platform first.</summary>
	private static CCompiler? FindDefaultCompiler(CTargetDescription target)
	{
		CCompiler[] order = OperatingSystem.IsWindows()
			? [CCompiler.Msvc, CCompiler.Clang]
			: OperatingSystem.IsMacOS() ? [CCompiler.Clang, CCompiler.Gcc] : [CCompiler.Gcc, CCompiler.Clang];

		foreach (var compiler in order)
		{
			if (CToolchain.Create(compiler, target).IsAvailable(out _)) return compiler;
		}
		return null;
	}
}
