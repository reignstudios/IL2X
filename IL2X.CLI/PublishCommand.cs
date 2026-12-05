using IL2X.Core;
using IL2X.Core.Emitters.C;
using IL2X.Core.Emitters.C.Toolchains;

namespace IL2X.CLI;

/// <summary>The publish command: compiles one .NET assembly for one or more emit targets.</summary>
internal static class PublishCommand
{
	public const string Help = """
		IL2X.CLI publish <assembly.dll> [options]

		Compiles a .NET executable assembly ahead of time. Targets are emitted one after the other;
		options that follow a --target apply to that target.

		General options:
		  -o, --output <dir>           Output directory (default: 'il2x' next to the assembly).
		  --corelib <path>             IL2X.CoreLib.dll to use (default: next to the assembly, then next to the compiler).
		  --reference-path <dir>       Additional directory to search for referenced assemblies. Repeatable.
		  --3rdparty <dir>             The 3rdParty directory with native libraries (default: found automatically).
		  --remove-bounds-checks       Do not check array indices.
		  --remove-null-checks         Do not check references for null.
		  --no-stack-nulling           Never zero locals, whatever the assemblies ask for.
		  --no-inline                  Do not copy small and AggressiveInlining methods into their callers.
		  --no-optimize                Skip the IL optimizer (for debugging the compiler).
		  -v, --verbose                Print warnings, including those of the C compilers.

		Targets:
		  --target <name>              Start a new emit target. Supported: c (default when no target is given).
		  --target-output <dir>        Output directory of the target, relative to --output (default: target name).

		Options of the C target:
		  --compiler <list>            C compilers to build with: msvc, clang, gcc (default: first one installed).
		  --no-build                   Only generate C code.
		  --gc <boehm|none>            Garbage collector (default: boehm).
		  --configuration <cfg>        debug or release (default: release).
		  --single-file                Emit one .c file instead of headers and a .c file per type.
		  --ide <vs>                   Also generate IDE projects: vs (Visual Studio solution and project).
		  --strip-type-names           Leave type names out of the binary.
		  --max-identifier-length <n>  Limit the length of generated identifiers.
		  --define <NAME[=VALUE]>      Preprocessor definition. Repeatable.
		  --include-dir <dir>          Include directory for native headers. Repeatable.
		  --source <file.c>            Additional C source to compile and link. Repeatable.
		  --lib <library>              Additional library to link. Repeatable.
		""";

	public static int Run(string[] arguments)
	{
		var reader = new ArgumentReader(arguments, 1);
		string? input = null;
		string? output = null;
		string? coreLib = null;
		string? thirdParty = null;
		bool verbose = false;
		var referencePaths = new List<string>();
		var optimization = new OptimizationDescription();
		var targets = new List<CTargetDescription>();
		var noBuild = new HashSet<CTargetDescription>();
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

			switch (option)
			{
				case "-o" or "--output": output = reader.Value(option); break;
				case "--corelib": coreLib = reader.Value(option); break;
				case "--reference-path": referencePaths.Add(reader.Value(option)); break;
				case "--3rdparty": thirdParty = reader.Value(option); break;
				case "-v" or "--verbose": verbose = true; break;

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

				case "--compiler": Target().Compilers.AddRange(CommandLine.ParseCompilers(reader.Value(option))); break;
				case "--no-build": noBuild.Add(Target()); break;
				case "--gc": Target().GarbageCollector = CommandLine.ParseGarbageCollector(reader.Value(option)); break;
				case "--configuration": Target().Configuration = CommandLine.ParseConfiguration(reader.Value(option)); break;
				case "--single-file": Target().SingleFile = true; break;
				case "--strip-type-names": Target().StripTypeNames = true; break;
				case "--define": Target().Defines.Add(reader.Value(option)); break;
				case "--include-dir": Target().IncludeDirectories.Add(reader.Value(option)); break;
				case "--source": Target().AdditionalSourceFiles.Add(reader.Value(option)); break;
				case "--lib": Target().Libraries.Add(reader.Value(option)); break;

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
					if (input != null) throw new UsageException($"Only one input assembly can be given (found '{input}' and '{option}')");
					input = option;
					break;
			}
		}

		if (input == null) throw new UsageException("No input assembly was given");
		if (!File.Exists(input))
		{
			Console.Error.WriteLine($"error: Assembly not found: {Path.GetFullPath(input)}");
			return 1;
		}
		if (targets.Count == 0) Target();

		foreach (var target in targets)
		{
			if (noBuild.Contains(target))
			{
				target.Compilers.Clear();
			}
			else if (target.Compilers.Count == 0)
			{
				var available = FindDefaultCompiler();
				if (available == null)
				{
					Console.Error.WriteLine("error: No C compiler was found (looked for msvc, clang and gcc). Install one or pass --no-build to only generate C code.");
					return 1;
				}
				target.Compilers.Add(available.Value);
			}
		}

		var description = new CompilerDescription
		{
			InputAssemblyPath = input,
			OutputDirectory = output ?? Path.Combine(Path.GetDirectoryName(Path.GetFullPath(input))!, "il2x"),
			CoreLibPath = coreLib,
			ThirdPartyDirectory = thirdParty
		};
		description.ReferenceSearchPaths.AddRange(referencePaths);
		description.Optimization.OptimizeIL = optimization.OptimizeIL;
		description.Optimization.RemoveBoundsChecks = optimization.RemoveBoundsChecks;
		description.Optimization.RemoveNullChecks = optimization.RemoveNullChecks;
		description.Optimization.DisableStackNulling = optimization.DisableStackNulling;
		description.Targets.AddRange(targets);

		var result = new Compiler().Compile(description);
		CommandLine.PrintDiagnostics(result.Diagnostics, verbose);

		foreach (var target in result.Targets)
		{
			Console.WriteLine($"{target.TargetName}: {target.GeneratedFiles.Count} files written to {target.OutputDirectory}");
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
	private static CCompiler? FindDefaultCompiler()
	{
		CCompiler[] order = OperatingSystem.IsWindows()
			? [CCompiler.Msvc, CCompiler.Clang, CCompiler.Gcc]
			: OperatingSystem.IsMacOS() ? [CCompiler.Clang, CCompiler.Gcc] : [CCompiler.Gcc, CCompiler.Clang];

		foreach (var compiler in order)
		{
			if (CToolchain.Create(compiler).IsAvailable(out _)) return compiler;
		}
		return null;
	}
}
