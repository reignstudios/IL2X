using IL2X.Core.Analysis;
using IL2X.Core.Emitters;
using IL2X.Core.IR;
using IL2X.Core.Optimization;
using IL2X.Core.TypeSystem;
using Mono.Cecil;

namespace IL2X.Core;

public sealed class CompilationResult
{
	public bool Success { get; internal set; }
	public DiagnosticBag Diagnostics { get; } = new();

	/// <summary>One result per target and SIMD permutation that was emitted, in the order of <see cref="CompilerDescription.Targets"/>.</summary>
	public List<EmitResult> Targets { get; } = [];
}

/// <summary>
/// The IL2X pipeline: load assemblies, resolve and lower everything reachable from the entry point,
/// run the IL optimizer over the whole program, then hand the result to the emitter of each target in turn.
/// The pipeline runs once per SIMD permutation a target asks for, because the permutation decides which
/// code paths exist (see <see cref="SimdDescription"/>).
/// </summary>
public sealed class Compiler
{
	private const string CoreLibFileName = "IL2X.CoreLib.C.dll";

	public CompilationResult Compile(CompilerDescription description)
	{
		var result = new CompilationResult();
		var diagnostics = result.Diagnostics;

		// The metadata of a program is loaded once per SIMD permutation: resolved types carry the results of
		// the analysis and the lowered code, both of which differ between permutations.
		var loaders = new List<AssemblyLoader>();
		var programs = new Dictionary<string, CompiledProgram?>(StringComparer.Ordinal);

		try
		{
			if (description.Targets.Count == 0) diagnostics.Warning("No emit targets were given; nothing was written");

			// a compiler this machine cannot build with is an error before anything is read or written
			foreach (var compiler in description.Targets.OfType<Emitters.C.CTargetDescription>().SelectMany(target => target.Compilers).Distinct())
			{
				if (Emitters.C.Toolchains.HostedPlatform.CanUseCompiler(compiler, out string reason)) continue;
				diagnostics.Error(reason);
				return result;
			}

			var directPInvokes = ReadDirectPInvokes(description, diagnostics);
			if (directPInvokes == null) return result;

			// what was given is the assembly of the program, its launcher, or a single-file app
			var input = ProgramInput.Open(description.InputAssemblyPath);
			DescribeInput(input, diagnostics);

			bool success = true;
			foreach (var target in description.Targets)
			{
				string targetDirectory = Path.GetFullPath(Path.Combine(description.OutputDirectory, target.OutputDirectory ?? target.TargetName));
				IReadOnlyList<SimdDescription> permutations = target.Simd.Count != 0 ? target.Simd : [target.DefaultSimd];

				foreach (var simd in permutations)
				{
					// targets that ask for the same instruction sets share one compiled program
					if (!programs.TryGetValue(simd.Key, out var program))
					{
						program = CompileProgram(description, input, simd, directPInvokes, diagnostics, loaders);
						programs.Add(simd.Key, program);
					}
					if (program == null) return result;

					string outputDirectory = permutations.Count == 1 ? targetDirectory : Path.Combine(targetDirectory, DirectoryName(simd));
					Directory.CreateDirectory(outputDirectory);

					var emitResult = target.CreateEmitter().Emit(new EmitContext
					{
						Program = program,
						Compiler = description,
						Target = target,
						Simd = simd,
						OutputDirectory = outputDirectory,
						Diagnostics = diagnostics
					});
					result.Targets.Add(emitResult);
					success &= emitResult.Success;
				}
			}

			result.Success = success && !diagnostics.HasErrors;
			return result;
		}
		catch (CompilationException exception)
		{
			diagnostics.Error(exception.Message);
			return result;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or BadImageFormatException or AssemblyResolutionException)
		{
			diagnostics.Error(exception.Message);
			return result;
		}
		finally
		{
			foreach (var loader in loaders) loader.Dispose();
		}
	}

	/// <summary>
	/// The P/Invoke methods the linker binds: the entries of the list files, then the ones that were given
	/// directly, as .NET reads them. Returns null after reporting what cannot be read.
	/// </summary>
	private static Interop.DirectPInvokeSet? ReadDirectPInvokes(CompilerDescription description, DiagnosticBag diagnostics)
	{
		var set = new Interop.DirectPInvokeSet();
		bool valid = true;

		foreach (string file in description.DirectPInvokeLists)
		{
			if (!File.Exists(file))
			{
				diagnostics.Error($"The direct P/Invoke list '{file}' was not found");
				valid = false;
				continue;
			}

			int number = 0;
			foreach (string line in File.ReadLines(file))
			{
				++number;
				if (set.Add(line)) continue;
				diagnostics.Error($"{file}({number}): '{line.Trim()}' is neither a library nor library!function");
				valid = false;
			}
		}

		foreach (string entry in description.DirectPInvokes)
		{
			if (set.Add(entry)) continue;
			diagnostics.Error($"Direct P/Invoke '{entry}' is neither a library nor library!function");
			valid = false;
		}
		return valid ? set : null;
	}

	/// <summary>Says what is compiled when that is not the file that was given.</summary>
	private static void DescribeInput(ProgramInput input, DiagnosticBag diagnostics)
	{
		string name = Path.GetFileName(input.Path);
		switch (input.Kind)
		{
			case ProgramInputKind.Launcher:
				diagnostics.Info($"'{name}' is the launcher of '{input.AssemblyName}': that assembly is compiled");
				break;

			case ProgramInputKind.SingleFile:
				diagnostics.Info($"'{name}' is a single-file app: '{input.AssemblyName}' is compiled, one of the {input.Bundle!.Assemblies.Count()} assemblies in it");
				break;
		}

		if (input.RuntimeAssemblies.Count != 0)
		{
			diagnostics.Info($"The program carries the .NET runtime with it (self-contained): {CoreLibFileName} is used in place of its {input.RuntimeAssemblies.Count} assemblies");
		}
	}

	/// <summary>Name of the output sub directory of a permutation.</summary>
	private static string DirectoryName(SimdDescription simd)
	{
		char[] invalid = Path.GetInvalidFileNameChars();
		return new string(simd.Name.Select(character => invalid.Contains(character) ? '_' : character).ToArray());
	}

	/// <summary>
	/// Runs the shared pipeline for one SIMD permutation: load, resolve and lower everything reachable from the
	/// entry point, optimize, and find out what is still needed. Returns null after reporting errors.
	/// </summary>
	private static CompiledProgram? CompileProgram(CompilerDescription description, ProgramInput program, SimdDescription simd, Interop.DirectPInvokeSet directPInvokes, DiagnosticBag diagnostics, List<AssemblyLoader> loaders)
	{
		// ---- load ----
		string inputDirectory = program.Directory;
		string? coreLibPath = FindCoreLib(description, inputDirectory);
		if (coreLibPath == null)
		{
			diagnostics.Error($"{CoreLibFileName} was not found next to the input assembly or the compiler");
			return null;
		}

		var loader = new AssemblyLoader(coreLibPath);
		loaders.Add(loader);
		loader.AddLibraryDirectory(Path.Combine(AppContext.BaseDirectory, AssemblyLoader.LibraryDirectoryName));
		loader.AddRuntimeAssemblyNames(program.RuntimeAssemblies);
		if (program.Bundle != null) loader.SetBundle(program.Bundle, inputDirectory);
		loader.AddSearchDirectory(inputDirectory);
		if (program.AssemblyPath != null) loader.AddSearchDirectory(Path.GetDirectoryName(program.AssemblyPath)!);
		foreach (string directory in description.ReferenceSearchPaths) loader.AddSearchDirectory(directory);

		var input = program.Bundle != null ? loader.Load(program.BundleAssembly!) : loader.Load(program.AssemblyPath!);
		if (input.EntryPoint == null)
		{
			diagnostics.Error($"'{input.Name.Name}' has no entry point; IL2X compiles executables");
			return null;
		}
		LoadReferences(loader, input, diagnostics);

		var loadedByName = LoadedAssemblyNames.Find(loader, diagnostics, assembly => LoadReferences(loader, assembly, diagnostics));
		var reflectable = ReflectableSet.Resolve(loader, description.Reflectable, loadedByName, diagnostics, assembly => LoadReferences(loader, assembly, diagnostics));
		if (reflectable == null) return null;

		// ---- resolve roots ----
		var types = new TypeSystemContext(loader, simd) { Reflectable = reflectable, DirectPInvokes = directPInvokes };
		var entryPoint = types.ResolveMethod(input.EntryPoint, GenericContext.Empty);
		var roots = new List<ResolvedMethod> { entryPoint };
		ResolvedMethod? createArguments = null;
		if (!CheckEntryPoint(types, entryPoint, diagnostics)) return null;

		if (entryPoint.ParameterTypes.Count != 0)
		{
			createArguments = types.GetCoreType("IL2X.Runtime", "Startup").FindMethod("CreateArguments")
				?? throw new CompilationException("IL2X.CoreLib.C does not define IL2X.Runtime.Startup.CreateArguments");
			roots.Add(createArguments);
		}

		// nothing calls into the type of Main before Main runs, so a precise static constructor is started by the entry point
		var entryType = entryPoint.DeclaringType;
		if (entryType.StaticConstructor != null && !entryType.IsBeforeFieldInit) roots.Add(entryType.StaticConstructor);

		// methods native code calls by name
		roots.AddRange(FindNativeExports(loader, types));

		// ---- lower and analyze ----
		// Code that cannot be compiled does not stop the build unless asked to: like .NET Native AOT, the place
		// is replaced by code that throws when it is reached, and reported as a warning. Programs carry code
		// for platforms and features they never use at run time (the backends of a windowing library, ...).
		bool strict = description.TreatUnsupportedCodeAsError;
		int unsupportedPlaces = 0;
		void ReportUnsupported(string message, ResolvedMethod method)
		{
			++unsupportedPlaces;
			if (strict) diagnostics.Error(message, method.FullName);
			else diagnostics.Warning(message + " (throws NotSupportedException when reached)", method.FullName);
		}

		if (!strict)
		{
			types.MissingTypeReporter = message => diagnostics.Warning(message + " (code that uses the type throws NotSupportedException when reached)");
		}

		var attempted = new HashSet<ResolvedMethod>();
		IRMethod? Lower(ResolvedMethod method)
		{
			if (!method.HasILBody) return null;
			if (attempted.Add(method))
			{
				try
				{
					method.Body = IRBuilder.Build(method, message => ReportUnsupported(message, method));
				}
				catch (CompilationException exception)
				{
					// the method as a whole cannot be compiled: it throws when it is called
					ReportUnsupported(exception.Message, method);
					if (!strict) method.Body = IRBuilder.BuildStub(method, exception.Message);
				}
			}
			return method.Body;
		}

		var analyzer = new ProgramAnalyzer(types, Lower);
		analyzer.Run(roots);
		if (diagnostics.HasErrors) return null;
		if (unsupportedPlaces != 0)
		{
			diagnostics.Info($"{unsupportedPlaces} place(s) in the program use something IL2X cannot compile; they throw NotSupportedException "
				+ "when reached. The warnings list them (--verbose); --strict turns them into errors.");
		}

		// before methods are copied into their callers: a library whose methods all are is in the program too
		ReportLibrariesNotMarkedAotCompatible(analyzer.ReachableMethods, input, loader.CoreLib, diagnostics);

		// ---- optimize, then find out what is still needed ----
		// PortableGC baseline needs ref-typed temps left in place so the C emitter can root them by construction.
		if (description.Targets.OfType<Emitters.C.CTargetDescription>().Any(target =>
			    target.GarbageCollector == Emitters.C.CGarbageCollector.Portable
			    && target.PortableGcRooting == Emitters.C.PortableGcRootingMode.Baseline))
		{
			description.Optimization.PreciseGcBaselineRooting = true;
		}

		var optimizer = new ILOptimizer(description.Optimization);
		optimizer.Optimize(analyzer.ReachableMethods, new OptimizationContext(types, description.Optimization, analyzer.ConstructedTypes) { DynamicInterfaces = analyzer.DynamicInterfaces });

		// an assembly whose methods were all copied into their callers still has code in the program
		roots.AddRange(analyzer.ModuleInitializers.Select(type => type.StaticConstructor!));
		analyzer = new ProgramAnalyzer(types, method => method.Body) { KeptGenericMembers = analyzer.GenericMembers };
		analyzer.Run(roots);

		return new CompiledProgram(input.Name.Name, types, entryPoint, createArguments, analyzer.UsedTypes, analyzer.ReachableMethods,
			analyzer.GenericVirtualCalls, description.Optimization)
		{
			ListedTypes = analyzer.ListedTypes,
			ReflectedTypes = analyzer.ReflectedTypes,
			ModuleInitializers = analyzer.ModuleInitializers,
			FinalizerStarter = analyzer.FinalizerStarter,
			NativeThreadStarter = analyzer.NativeThreadStarter,
			DynamicCastStarter = analyzer.DynamicCastStarter,
			DynamicInterfaces = analyzer.DynamicInterfaces
		};
	}

	/// <summary>
	/// One warning that names the libraries with code in the program that do not say they are AOT compatible.
	/// A library says so with [assembly: AssemblyMetadata("IsAotCompatible", "True")], which the .NET SDK writes
	/// for a project with IsAotCompatible set; such a library was checked by the analyzers of .NET to do
	/// without the reflection and code generation a compiled program has to carry tables for or cannot do.
	/// The others are compiled all the same. The assembly of the program itself is not a library, and the
	/// core library of IL2X stands in for .NET.
	/// </summary>
	private static void ReportLibrariesNotMarkedAotCompatible(IReadOnlyList<ResolvedMethod> methods, AssemblyDefinition program, AssemblyDefinition coreLib, DiagnosticBag diagnostics)
	{
		var libraries = new HashSet<AssemblyDefinition>();
		foreach (var method in methods)
		{
			// methods the compiler makes up have no definition
			var assembly = method.Definition?.Module?.Assembly;
			if (assembly != null && assembly != program && assembly != coreLib) libraries.Add(assembly);
		}

		var notMarked = libraries.Where(library => !IsMarkedAotCompatible(library)).Select(library => library.Name.Name).OrderBy(name => name, StringComparer.Ordinal).ToList();
		if (notMarked.Count == 0) return;

		diagnostics.SummaryWarning($"{notMarked.Count} of {libraries.Count} {(libraries.Count == 1 ? "library" : "libraries")} in the program {(notMarked.Count == 1 ? "is" : "are")} not marked AOT compatible "
			+ $"(IsAotCompatible in the project). {(notMarked.Count == 1 ? "It is" : "They are")} compiled anyway, but the reflection such libraries use can make the program larger: "
			+ string.Join(", ", notMarked));
	}

	private static bool IsMarkedAotCompatible(AssemblyDefinition assembly)
	{
		foreach (var attribute in assembly.CustomAttributes)
		{
			if (attribute.AttributeType.FullName != "System.Reflection.AssemblyMetadataAttribute" || attribute.ConstructorArguments.Count != 2) continue;
			if (attribute.ConstructorArguments[0].Value is string key && key == "IsAotCompatible"
				&& attribute.ConstructorArguments[1].Value is string value && value.Equals("true", StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static string? FindCoreLib(CompilerDescription description, string inputDirectory)
	{
		if (description.CoreLibPath != null) return File.Exists(description.CoreLibPath) ? description.CoreLibPath : null;

		foreach (string directory in new[] { inputDirectory, AppContext.BaseDirectory })
		{
			string candidate = Path.Combine(directory, CoreLibFileName);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	/// <summary>Loads everything the input references up front, so the whole program is known before analysis starts.</summary>
	private static void LoadReferences(AssemblyLoader loader, AssemblyDefinition input, DiagnosticBag diagnostics)
	{
		var pending = new Queue<AssemblyDefinition>();
		var visited = new HashSet<AssemblyDefinition> { input };
		pending.Enqueue(input);

		while (pending.Count != 0)
		{
			var assembly = pending.Dequeue();
			foreach (var reference in assembly.MainModule.AssemblyReferences)
			{
				try
				{
					var resolved = loader.Resolve(reference);
					if (visited.Add(resolved)) pending.Enqueue(resolved);
				}
				catch (AssemblyResolutionException)
				{
					// only an error when something reachable actually uses the assembly, which is reported then
					diagnostics.Warning($"Referenced assembly '{reference.Name}' was not found", assembly.Name.Name);
				}
			}
		}
	}

	private static bool CheckEntryPoint(TypeSystemContext types, ResolvedMethod entryPoint, DiagnosticBag diagnostics)
	{
		bool validReturn = entryPoint.ReturnType == types.Void || entryPoint.ReturnType == types.Int32;
		bool validParameters = entryPoint.ParameterTypes.Count == 0
			|| (entryPoint.ParameterTypes.Count == 1 && entryPoint.ParameterTypes[0] == types.GetArrayType(types.String));
		if (validReturn && validParameters) return true;

		diagnostics.Error("The entry point must return void or int and take no parameters or a string[] (async Main is not supported)", entryPoint.FullName);
		return false;
	}

	/// <summary>Methods marked [NativeExport] are called by native code under a fixed name, so they are always compiled.</summary>
	private static IEnumerable<ResolvedMethod> FindNativeExports(AssemblyLoader loader, TypeSystemContext types)
	{
		string attributeName = typeof(NativeExportAttribute).FullName!;
		var exports = new List<ResolvedMethod>();

		foreach (var assembly in loader.Assemblies.OrderBy(assembly => assembly.Name.Name, StringComparer.Ordinal))
		{
			foreach (var type in assembly.MainModule.GetTypes())
			{
				if (type.HasGenericParameters || !type.HasMethods) continue;
				foreach (var method in type.Methods)
				{
					if (!method.HasCustomAttributes || method.HasGenericParameters) continue;
					if (method.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == attributeName))
					{
						exports.Add(types.ResolveMethod(method, GenericContext.Empty));
					}
				}
			}
		}
		return exports;
	}
}
