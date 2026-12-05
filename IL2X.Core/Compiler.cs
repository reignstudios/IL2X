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

	/// <summary>One result per target that was emitted, in the order of <see cref="CompilerDescription.Targets"/>.</summary>
	public List<EmitResult> Targets { get; } = [];
}

/// <summary>
/// The IL2X pipeline: load assemblies, resolve and lower everything reachable from the entry point,
/// run the IL optimizer over the whole program, then hand the result to the emitter of each target in turn.
/// </summary>
public sealed class Compiler
{
	private const string CoreLibFileName = "IL2X.CoreLib.dll";

	public CompilationResult Compile(CompilerDescription description)
	{
		var result = new CompilationResult();
		var diagnostics = result.Diagnostics;
		AssemblyLoader? loader = null;

		try
		{
			// ---- load ----
			string inputPath = Path.GetFullPath(description.InputAssemblyPath);
			string inputDirectory = Path.GetDirectoryName(inputPath)!;
			string? coreLibPath = FindCoreLib(description, inputDirectory);
			if (coreLibPath == null)
			{
				diagnostics.Error($"{CoreLibFileName} was not found next to the input assembly or the compiler");
				return result;
			}

			loader = new AssemblyLoader(coreLibPath);
			loader.AddSearchDirectory(inputDirectory);
			foreach (string directory in description.ReferenceSearchPaths) loader.AddSearchDirectory(directory);

			var input = loader.Load(inputPath);
			if (input.EntryPoint == null)
			{
				diagnostics.Error($"'{input.Name.Name}' has no entry point; IL2X compiles executables");
				return result;
			}
			LoadReferences(loader, input, diagnostics);

			// ---- resolve roots ----
			var types = new TypeSystemContext(loader);
			var entryPoint = types.ResolveMethod(input.EntryPoint, GenericContext.Empty);
			var roots = new List<ResolvedMethod> { entryPoint };
			ResolvedMethod? createArguments = null;
			if (!CheckEntryPoint(types, entryPoint, diagnostics)) return result;

			if (entryPoint.ParameterTypes.Count != 0)
			{
				createArguments = types.GetCoreType("IL2X.Runtime", "Startup").FindMethod("CreateArguments")
					?? throw new CompilationException("IL2X.CoreLib does not define IL2X.Runtime.Startup.CreateArguments");
				roots.Add(createArguments);
			}

			// nothing calls into the type of Main before Main runs, so a precise static constructor is started by the entry point
			var entryType = entryPoint.DeclaringType;
			if (entryType.StaticConstructor != null && !entryType.IsBeforeFieldInit) roots.Add(entryType.StaticConstructor);

			// methods native code calls by name
			roots.AddRange(FindNativeExports(loader, types));

			// ---- lower and analyze ----
			var attempted = new HashSet<ResolvedMethod>();
			IRMethod? Lower(ResolvedMethod method)
			{
				if (!method.HasILBody) return null;
				if (attempted.Add(method))
				{
					try
					{
						method.Body = IRBuilder.Build(method);
					}
					catch (CompilationException exception)
					{
						diagnostics.Error(exception.Message, method.FullName);
					}
				}
				return method.Body;
			}

			var analyzer = new ProgramAnalyzer(types, Lower);
			analyzer.Run(roots);
			if (diagnostics.HasErrors) return result;

			// ---- optimize, then find out what is still needed ----
			var optimizer = new ILOptimizer(description.Optimization);
			optimizer.Optimize(analyzer.ReachableMethods, new OptimizationContext(types, description.Optimization, analyzer.ConstructedTypes));

			analyzer = new ProgramAnalyzer(types, method => method.Body);
			analyzer.Run(roots);

			var program = new CompiledProgram(input.Name.Name, types, entryPoint, createArguments, analyzer.UsedTypes, analyzer.ReachableMethods, description.Optimization);

			// ---- emit each target ----
			if (description.Targets.Count == 0) diagnostics.Warning("No emit targets were given; nothing was written");

			bool success = true;
			foreach (var target in description.Targets)
			{
				string outputDirectory = Path.GetFullPath(Path.Combine(description.OutputDirectory, target.OutputDirectory ?? target.TargetName));
				Directory.CreateDirectory(outputDirectory);

				var emitResult = target.CreateEmitter().Emit(new EmitContext
				{
					Program = program,
					Compiler = description,
					Target = target,
					OutputDirectory = outputDirectory,
					Diagnostics = diagnostics
				});
				result.Targets.Add(emitResult);
				success &= emitResult.Success;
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
			loader?.Dispose();
		}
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
