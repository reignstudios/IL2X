using System.Text;
using IL2X.Emitter.C.Toolchains;
using IL2X.Core.Interop;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.C;

/// <summary>
/// The C89 emitter. Generates the code of every used type, writes it in the requested layout together with the
/// IL2X runtime, optionally generates IDE projects and builds the result with the C compiler of the run.
/// </summary>
public sealed partial class CEmitter : IEmitter
{
	private const string ArraysUnitName = "il2x_arrays";
	private const string AssembliesUnitName = "il2x_assemblies";
	private const string MethodsUnitName = "il2x_methods";
	private const string MembersUnitName = "il2x_members";
	private const string GenericsUnitName = "il2x_generics";
	private const string ArrayTypesUnitName = "il2x_arraytypes";
	private const string TypeNamesUnitName = "il2x_typenames";
	private const string DelegateTypesUnitName = "il2x_delegatetypes";
	private const string ComDetailsUnitName = "il2x_comdetails";
	private const string VoidUnitName = "il2x_void";
	private const string ResourceUnitPrefix = "il2x_resource_";
	private const string DataDirectoryName = "data";
	private const string MainUnitName = "il2x_main";

	/// <summary>The header of a library with what a host application calls of it (<c>--output-type library</c>).</summary>
	internal const string LibraryHeaderName = "il2x_library.h";

	private CEmitState state = null!;
	private CTargetDescription target = null!;
	private readonly Dictionary<ResolvedType, CUnit> unitsByType = [];
	private readonly List<CUnit> units = [];
	private CUnit? arraysUnit;
	private CUnit? stringsUnit;

	// large manifest resources: content and path relative to the executable
	private readonly List<(string RelativePath, byte[] Data)> dataFiles = [];

	public EmitResult Emit(EmitContext context)
	{
		target = context.Target as CTargetDescription
			?? throw new ArgumentException($"The C emitter needs a {nameof(CTargetDescription)}", nameof(context));
		state = new CEmitState(context.Program, target, context.Diagnostics);

		// Asm.js + reachable Thread.Start (il2x_thread_start): logical-thread emulation (no pthreads)
		// and resumable method emit. Programs that never start threads stay on today's emit/runtime.
		bool canStartThreads = CEmitState.ProgramCanStartThreads(context.Program);
		if (target.Compiler == CCompiler.AsmJs && canStartThreads)
			target.ThreadEmulation = true;

		// Native / calli / C-expression → managed: C-ABI stubs that push resumable frames
		// (Thread.Run, reflection invokers, RuntimeType.FromHandle for typeof / IRTypeObject, functions native code calls).
		if (state.ResumableEmit)
		{
			var typeObjectFactory = state.Types.TypeObjectFactory;
			if (state.UsesResumableAbi(typeObjectFactory))
				typeObjectFactory.NeedsManagedEntryStub = true;

			foreach (var method in context.Program.Methods)
			{
				if (method.DescriptionInvoker is { } invoker && state.UsesResumableAbi(invoker))
					invoker.NeedsManagedEntryStub = true;
				if (method.DescriptionDetails is { } details && state.UsesResumableAbi(details))
					details.NeedsManagedEntryStub = true;
				if (state.UsesResumableAbi(method)
					&& method.Name == "Run"
					&& method.IsStatic
					&& method.DeclaringType.FullName == "System.Threading.Thread")
					method.NeedsManagedEntryStub = true;
				// what the runtime calls to ask an object which interfaces it can be used through
				if (method.DeclaringType == context.Program.DynamicCastStarter && !method.IsStaticConstructor && state.UsesResumableAbi(method))
					method.NeedsManagedEntryStub = true;
				// what native code is given as a function pointer: a delegate's callback, an [UnmanagedCallersOnly] method
				if (method.IsNativeEntry && state.UsesResumableAbi(method))
					method.NeedsManagedEntryStub = true;
			}

			foreach (var type in context.Program.UsedTypes)
			{
				if (type.TypeInitializerRunner is { } runner && state.UsesResumableAbi(runner))
					runner.NeedsManagedEntryStub = true;
				if (type.ReflectionActivator is { } activator && state.UsesResumableAbi(activator))
					activator.NeedsManagedEntryStub = true;
				if (type.FieldGetter is { } fieldGetter && state.UsesResumableAbi(fieldGetter))
					fieldGetter.NeedsManagedEntryStub = true;
				if (type.FieldSetter is { } fieldSetter && state.UsesResumableAbi(fieldSetter))
					fieldSetter.NeedsManagedEntryStub = true;
				if (type.AttributeFactory is { } attributeFactory && state.UsesResumableAbi(attributeFactory))
					attributeFactory.NeedsManagedEntryStub = true;
				if (type.ComDetailsFactory is { } comDetailsFactory && state.UsesResumableAbi(comDetailsFactory))
					comDetailsFactory.NeedsManagedEntryStub = true;
				foreach (var member in type.MemberMethods)
				{
					if (member.DescriptionInvoker is { } invoker && state.UsesResumableAbi(invoker))
						invoker.NeedsManagedEntryStub = true;
					if (member.DescriptionDetails is { } details && state.UsesResumableAbi(details))
						details.NeedsManagedEntryStub = true;
				}
				foreach (var member in type.GenericMemberMethods)
				{
					if (member.DescriptionInvoker is { } invoker && state.UsesResumableAbi(invoker))
						invoker.NeedsManagedEntryStub = true;
				}
				foreach (var described in type.GenericMemberDefinitions)
				{
					if (described.Details is { } details && state.UsesResumableAbi(details))
						details.NeedsManagedEntryStub = true;
				}
			}
		}

		var result = new EmitResult { TargetName = target.TargetName, Simd = context.Simd, OutputDirectory = context.OutputDirectory };

		// ---- generate ----
		GenerateUnits();
		if (context.Diagnostics.HasErrors) return result;

		// ---- write ----
		string sourceDirectory = Path.Combine(context.OutputDirectory, "src");
		Directory.CreateDirectory(sourceDirectory);
		foreach (string stale in Directory.EnumerateFiles(sourceDirectory).Where(file => Path.GetExtension(file) is ".c" or ".h")) File.Delete(stale);

		var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (target.SingleFile) WriteSingleFile(files);
		else WritePerTypeFiles(files);
		AddDirectImportFiles(files);
		if (target.IsLibrary) files.Add(LibraryHeaderName, LibraryHeader());

		foreach (var file in files.OrderBy(file => file.Key, StringComparer.Ordinal))
		{
			File.WriteAllText(Path.Combine(sourceDirectory, file.Key), file.Value);
			result.GeneratedFiles.Add(Path.Combine("src", file.Key));
		}

		// files the program reads at run time; builds copy them next to the executable
		string dataDirectory = Path.Combine(context.OutputDirectory, DataDirectoryName);
		if (Directory.Exists(dataDirectory)) Directory.Delete(dataDirectory, recursive: true);
		foreach (var (relativePath, data) in dataFiles)
		{
			string path = Path.Combine(dataDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, data);
			result.GeneratedFiles.Add(Path.GetRelativePath(context.OutputDirectory, path));
		}

		// ---- IDE projects and build ----
		var request = CreateBuildRequest(context, sourceDirectory, files.Keys, out string? buildProblem);
		foreach (var (relativePath, _) in dataFiles)
		{
			request.DataFiles.Add((Path.Combine(dataDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar)), relativePath));
		}
		foreach (var ide in target.IdeProjects.Distinct())
		{
			if (ide != CIdeProject.VisualStudio) continue;
			var headers = files.Keys.Where(file => file.EndsWith(".h", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(file => Path.Combine(sourceDirectory, file));
			foreach (string written in VisualStudioProjectGenerator.Generate(context.OutputDirectory, request, headers))
			{
				result.GeneratedFiles.Add(Path.GetRelativePath(context.OutputDirectory, written));
			}
		}

		result.Success = true;
		if (target.Compiler is not { } compiler) return result;

		if (!HostedPlatform.CanUseGarbageCollector(compiler, target.GarbageCollector, out string gcReason))
		{
			context.Diagnostics.Error(gcReason);
			result.Success = false;
			return result;
		}
		if (target.GenerateOnly) return result;

		if (buildProblem != null)
		{
			context.Diagnostics.Error(buildProblem);
			result.Success = false;
			return result;
		}

		// a desktop toolchain says itself whether it builds for the architecture of the target on this machine
		var toolchain = CToolchain.Create(compiler, target);
		if (!toolchain.IsAvailable(out string problem))
		{
			context.Diagnostics.Error($"Cannot build with {toolchain.Name}: {problem}");
			result.Success = false;
			return result;
		}

		var build = toolchain.Build(new CBuildRequest
		{
			Name = request.Name,
			ObjectDirectory = Path.Combine(context.OutputDirectory, "obj", toolchain.Name),
			OutputDirectory = Path.Combine(context.OutputDirectory, "bin", toolchain.Name),
			Configuration = request.Configuration,
			Simd = request.Simd,
			CStandard = request.CStandard,
			OptimizationLevel = request.OptimizationLevel,
			Output = request.Output
		}.CopyFrom(request));

		foreach (string issue in toolchain.KnownIssues(request.Configuration, request.Simd, request.OptimizationLevel)) context.Diagnostics.SummaryWarning(issue);
		if (build.Success)
		{
			CopyDataFiles(request, Path.GetDirectoryName(build.ExecutablePath!)!);
			if (target.IsLibrary)
			{
				// the header a host includes lies next to the library it is linked with
				string header = Path.Combine(Path.GetDirectoryName(build.ExecutablePath!)!, LibraryHeaderName);
				File.Copy(Path.Combine(sourceDirectory, LibraryHeaderName), header, overwrite: true);
				result.Library = new BuiltLibrary(toolchain.Name, build.ExecutablePath!, header, build.HostLibraries)
				{
					Dynamic = target.Output == OutputKind.DynamicLibrary,
					ImportLibrary = build.ImportLibrary,
					HostCompileOptions = build.HostCompileOptions
				};
				if (request.DataFiles.Count != 0)
				{
					context.Diagnostics.Info("The data files of the program were written next to the library. The program looks for them next to the executable it runs in, which is the host application.");
				}
			}
			else result.Executable = new BuiltExecutable(toolchain.Name, build.ExecutablePath!);
			string warnings = build.Output.Trim();
			if (warnings.Length != 0) context.Diagnostics.Warning($"{toolchain.Name} reported:\n{warnings}");
			if (build.LargeFunctions.Count != 0) context.Diagnostics.SummaryWarning(DescribeLargeAsmJsFunctions(build.LargeFunctions));
			if (build.Note != null)
			{
				context.Diagnostics.Info(build.Note + (request.DataFiles.Count != 0 ? " The data files of the program in that directory belong to it as well." : ""));
			}
		}
		else
		{
			string output = build.Output.Trim();
			context.Diagnostics.Error($"Building with {toolchain.Name} failed:\n{output}");
			foreach (string missing in DirectImportErrors.DescribeMissing(state.DirectImports.Select(entry => entry.Import).ToList(), output)) context.Diagnostics.Error(missing);
			result.Success = false;
		}
		return result;
	}

	/// <summary>
	/// What to say about the functions of an asm.js program that are too large for Firefox (see
	/// <see cref="AsmJsModule"/>): each with the method it was generated for, or as the C function when it is
	/// not the body of a method.
	/// </summary>
	private string DescribeLargeAsmJsFunctions(IReadOnlyList<CLargeFunction> functions)
	{
		var culture = System.Globalization.CultureInfo.InvariantCulture;
		const double megabyte = 1024 * 1024;
		var text = new StringBuilder();
		text.Append(functions.Count == 1 ? "1 function of the program is" : $"{functions.Count} functions of the program are");
		text.Append(" too large for Firefox as asm.js. Firefox takes several GB of memory to compile a function of ");
		text.Append((AsmJsModule.FirefoxFunctionSize / megabyte).ToString("0.0", culture));
		text.Append(" MB or more, compiles several at the same time, and compiles none with more than ");
		text.Append(AsmJsModule.FirefoxLocalsLimit.ToString("N0", culture));
		text.Append(" local variables. When it cannot compile a function, it runs the whole program as ordinary JavaScript, ");
		text.Append("which is slower and loses the bits of a NaN, and does not say so. Split into smaller methods:");
		foreach (var function in functions)
		{
			var method = state.Names.MethodOfFunction(function.Name);
			text.Append("\n  ").Append((function.Size / megabyte).ToString("0.00", culture)).Append(" MB, ");
			text.Append(function.Locals.ToString("N0", culture)).Append(" local variables: ");
			text.Append(method != null ? $"{method.FullName} (C function {function.Name})" : $"C function {function.Name}");
		}
		return text.ToString();
	}

	/// <summary>Copies the files the program reads at run time next to an executable.</summary>
	private static void CopyDataFiles(CBuildRequest request, string executableDirectory)
	{
		foreach (var (source, relativePath) in request.DataFiles)
		{
			string destination = Path.Combine(executableDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
			File.Copy(source, destination, overwrite: true);
		}
	}

	/// <summary>
	/// The header of a library: the entry points <see cref="GenerateMain"/> writes in place of main. It is
	/// included by the file that defines them, so a C compiler holds the two to each other.
	/// </summary>
	private string LibraryHeader()
	{
		return "/*\n"
			+ " * Generated by IL2X: what a host application calls of the library " + CNames.Sanitize(state.Program.Name) + ".\n"
			+ " *\n"
			+ " * IL2X_Main starts the runtime of the program and runs its Main. The arguments are those of the main of C:\n"
			+ " * argv[0] is the name of the program and the arguments of Main follow. Every text is UTF-8, on every system.\n"
			+ " * It returns what Main returned, when Main has returned and the foreground threads of the program have ended.\n"
			+ " *\n"
			+ " * It is called once, usually on a thread of the host's own, since it returns only when the program has\n"
			+ " * ended. After it has returned nothing of the library may be called any more.\n"
			+ " *\n"
			+ " * On Windows IL2X_MainW is the same with texts of UTF-16. One of the two is called, not both.\n"
			+ " *\n"
			+ " * IL2X_Shutdown asks the program to end: from then on Environment.HasShutdownStarted is true in the program,\n"
			+ " * which is expected to look at it, finish its work and return from Main. The call only makes the request and\n"
			+ " * returns at once. Any thread may call it, any number of times, also before IL2X_Main is called and after it\n"
			+ " * has returned.\n"
			+ (Exports.Count != 0 ? ExportHeaderComment : "")
			+ " */\n"
			+ "#ifndef IL2X_LIBRARY_H\n#define IL2X_LIBRARY_H\n\n"
			+ "#if defined(_WIN32)\n#include <stddef.h>\n#define IL2X_LIBRARY_CALL __cdecl\n#else\n#define IL2X_LIBRARY_CALL\n#endif\n\n"
			+ "#ifdef __cplusplus\nextern \"C\" {\n#endif\n\n"
			+ "int IL2X_LIBRARY_CALL IL2X_Main(int argc, char** argv);\n"
			+ "#if defined(_WIN32)\nint IL2X_LIBRARY_CALL IL2X_MainW(int argc, wchar_t** argv);\n#endif\n"
			+ "void IL2X_LIBRARY_CALL IL2X_Shutdown(void);\n\n"
			+ (Exports.Count != 0 ? "void IL2X_LIBRARY_CALL il2x_thread_detach(void);\n\n" : "")
			+ "#ifdef __cplusplus\n}\n#endif\n\n"
			+ "#endif\n";
	}

	// ---- generation ----

	private void GenerateUnits()
	{
		var program = state.Program;
		var typeEmitter = new CTypeEmitter(state);

		foreach (var type in program.UsedTypes)
		{
			if (type.Definition == null || type.Kind == ResolvedTypeKind.Void) continue;
			var unit = typeEmitter.Emit(type);
			if (unit.IsEmpty) continue;
			units.Add(unit);
			unitsByType.Add(type, unit);
		}

		// ---- runtime descriptions of array types ----
		var arrayTypes = program.UsedTypes.Where(type => type.IsArray && type.RequiresRuntimeType).ToList();
		if (arrayTypes.Count != 0)
		{
			arraysUnit = new CUnit(ArraysUnitName);
			if (arrayTypes.Any(type => type.IsMultiDimArray)) arraysUnit.NativeHeaders.Add(CRuntimeFiles.MultiDimArrayHeader); // their descriptions use its macros
			var declarations = new StringBuilder();
			var code = new StringBuilder();
			state.Names.Uses = arraysUnit.CodeDependencies;
			foreach (var arrayType in arrayTypes)
			{
				declarations.Append("extern const il2x_type ").Append(state.Names.TypeInfo(arrayType)).Append(";\n");
				if (code.Length != 0) code.Append('\n');
				typeEmitter.EmitRuntimeType(arrayType, code);
			}
			state.Names.Uses = null;
			arraysUnit.Declarations = declarations.ToString();
			arraysUnit.Code = code.ToString();
			units.Add(arraysUnit);
		}

		// ---- typeof(void): the one type without values a program can have a runtime description of ----
		var voidType = state.Types.Void;
		if (voidType.RequiresRuntimeType)
		{
			var voidUnit = new CUnit(VoidUnitName, voidType);
			var code = new StringBuilder();
			state.Names.Uses = voidUnit.CodeDependencies;
			typeEmitter.EmitRuntimeType(voidType, code);
			state.Names.Uses = null;
			voidUnit.Declarations = "extern const il2x_type " + state.Names.TypeInfo(voidType) + ";\n";
			voidUnit.Code = code.ToString();
			units.Add(voidUnit);
			unitsByType.Add(voidType, voidUnit);
		}

		GenerateGenerics();
		if (state.FindsArrayTypes) GenerateArrayTypes();
		if (state.FindsTypesByName) GenerateTypeNames();
		if (state.BindsDelegates || state.ReadsDelegateTable) GenerateDelegateTypes();
		if (state.UsesAssemblies) GenerateAssemblies();
		if (state.DescribesMethods || state.ReflectsMethods || state.ReadsMethodTable || state.ReadsGenericMethodTable) GenerateMethods();
		if (state.ReflectsMembers || state.ReadsMemberTable || state.ReflectsEvents) GenerateMembers();
		if (state.FindsComDetails) GenerateComDetails();
		units.Add(GenerateMain());
		if (state.ResumableEmit) units.Add(GenerateResumableMeta());

		// ---- string table: last, when every literal is known ----
		if (units.Any(unit => unit.CodeUsesStrings))
		{
			stringsUnit = new CUnit(CStringTable.UnitName);
			var declarations = new StringBuilder();
			var code = new StringBuilder();
			state.Names.Uses = stringsUnit.HeaderDependencies;
			state.Strings.EmitDeclarations(declarations);
			state.Names.Uses = stringsUnit.CodeDependencies;
			try
			{
				state.Strings.EmitDefinitions(code);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message);
			}
			state.Names.Uses = null;
			stringsUnit.Declarations = declarations.ToString();
			stringsUnit.Code = code.ToString();
			units.Insert(units.Count - 1, stringsUnit);
		}
	}

	/// <summary>
	/// The tables of il2x_assembly.h: the name of every assembly of the program and, in programs that read
	/// manifest resources, the resources. A resource up to the size limit of the target is a constant array in
	/// a unit of its own; a larger one becomes a file next to the executable (see CTargetDescription.MaxEmbeddedResourceSize).
	/// </summary>
	private void GenerateAssemblies()
	{
		var invariant = System.Globalization.CultureInfo.InvariantCulture;
		var assemblies = state.Assemblies;
		string programName = CNames.Sanitize(state.Program.Name);
		var tables = new StringBuilder();
		var rows = new StringBuilder();
		var declarations = new StringBuilder();
		var usedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		int resourceId = 0;
		var names = state.Names;
		var unit = new CUnit(AssembliesUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.AssemblyHeader);
		names.Uses = unit.CodeDependencies;

		for (int i = 0; i != assemblies.Count; ++i)
		{
			var assembly = assemblies[i];
			var resources = state.UsesResources
				? assembly.Modules.SelectMany(module => module.Resources).OfType<Mono.Cecil.EmbeddedResource>().ToList()
				: [];

			string resourceTable = "0";
			if (resources.Count != 0)
			{
				resourceTable = "il2x_assembly_" + i.ToString(invariant) + "_resources";
				tables.Append("/* ").Append(CTypeEmitter.Comment(assembly.Name.Name)).Append(" */\n");
				tables.Append("static const il2x_resource ").Append(resourceTable).Append("[] =\n{\n");
				for (int r = 0; r != resources.Count; ++r)
				{
					var resource = resources[r];
					byte[] data = resource.GetResourceData();
					string dataReference = "0";
					string fileReference = "0";

					if (target.MaxEmbeddedResourceSize < 0 || data.LongLength <= target.MaxEmbeddedResourceSize)
					{
						// C has no arrays without elements: an empty resource is one byte that is never read
						string dataName = ResourceUnitPrefix + resourceId++.ToString(invariant);
						string length = Math.Max(data.Length, 1).ToString(invariant);
						var code = new StringBuilder();
						code.Append("/* manifest resource ").Append(CTypeEmitter.Comment(resource.Name)).Append(" of ").Append(CTypeEmitter.Comment(assembly.Name.Name)).Append(" */\n");
						code.Append("const il2x_u8 ").Append(dataName).Append('[').Append(length).Append("] =\n{\n");
						CTypeEmitter.AppendBytes(code, data.Length != 0 ? data : [0]);
						code.Append("};\n");
						units.Add(new CUnit(dataName) { Code = code.ToString() });

						declarations.Append("extern const il2x_u8 ").Append(dataName).Append('[').Append(length).Append("];\n");
						dataReference = dataName;
					}
					else
					{
						// '/' separates directories on every platform; the file is named like the resource where a file can be
						string fileName = new string(resource.Name.Select(character => character < 0x20 || InvalidFileNameCharacters.Contains(character) ? '_' : character).ToArray());
						string directory = programName + ".resources/" + assembly.Name.Name + "/";
						string relativePath = directory + fileName;
						for (int n = 1; !usedFiles.Add(relativePath); ++n) relativePath = directory + n.ToString(invariant) + "_" + fileName;
						dataFiles.Add((relativePath, data));
						fileReference = CEmitState.StringLiteral(relativePath);
					}

					tables.Append("\t{ ").Append(CEmitState.StringLiteral(resource.Name)).Append(", ").Append(dataReference).Append(", ")
						.Append(CEmitState.Int64Literal(data.LongLength)).Append(", ").Append(fileReference).Append(r + 1 != resources.Count ? " },\n" : " }\n");
				}
				tables.Append("};\n\n");
			}

			// the types of the assembly, for programs that list them (Assembly.GetTypes)
			string typeTable = "0";
			int typeCount = 0;
			if (state.Program.ListedTypes.TryGetValue(assembly, out var listed))
			{
				var described = listed.Where(type => type.RequiresRuntimeType).ToList();
				typeCount = described.Count;
				if (typeCount != 0)
				{
					typeTable = "il2x_assembly_" + i.ToString(invariant) + "_types";
					tables.Append("/* ").Append(CTypeEmitter.Comment(assembly.Name.Name)).Append(" */\n");
					tables.Append("static const il2x_type* const ").Append(typeTable).Append("[] =\n{\n");
					for (int t = 0; t != typeCount; ++t)
					{
						tables.Append("\t&").Append(names.TypeInfo(described[t])).Append(t + 1 != typeCount ? ",\n" : "\n");
					}
					tables.Append("};\n\n");
				}
			}

			rows.Append("\t{ ").Append(CEmitState.StringLiteral(assembly.Name.Name)).Append(", ").Append(CEmitState.StringLiteral(assembly.Name.FullName)).Append(", ")
				.Append(CEmitState.StringLiteral(assembly.MainModule.Name)).Append(", ").Append(resources.Count.ToString(invariant))
				.Append(", ").Append(resourceTable).Append(", ").Append(typeCount.ToString(invariant)).Append(", ").Append(typeTable)
				.Append(i + 1 != assemblies.Count ? " },\n" : " }\n");
		}
		names.Uses = null;

		int entryIndex = 0;
		var entryAssembly = state.Program.EntryPoint.DeclaringType.Definition?.Module?.Assembly;
		for (int i = 0; i != assemblies.Count; ++i)
		{
			if (assemblies[i] == entryAssembly) entryIndex = i;
		}

		var output = new StringBuilder();
		if (declarations.Length != 0) output.Append(declarations).Append('\n');
		output.Append(tables);
		output.Append("const il2x_assembly il2x_assemblies[] =\n{\n").Append(rows).Append("};\n\n");
		output.Append("const il2x_u32 il2x_assembly_count = ").Append(assemblies.Count.ToString(invariant)).Append(";\n");
		output.Append("const il2x_u32 il2x_assembly_entry_index = ").Append(entryIndex.ToString(invariant)).Append(";\n");
		unit.Code = output.ToString();
		units.Add(unit);
	}

	/// <summary>Of the reflectable types with methods in the table of il2x_method.h: their first row and how many rows they have.</summary>
	private readonly Dictionary<ResolvedType, (int First, int Count)> memberMethodRows = [];

	/// <summary>The rows of the methods and constructors of the reflectable types in the table of il2x_method.h.</summary>
	private readonly Dictionary<ResolvedMethod, int> memberMethodRow = [];

	/// <summary>
	/// The table of il2x_method.h: the methods delegates are made of and the methods and constructors of the reflectable types, with the names and types of their
	/// parameters and the generated functions that call them and create their attributes (see
	/// MethodDescriptionGenerator). Only programs that ask a delegate for its method or a type for its methods have it.
	///
	/// In a program that also makes instantiations of generic methods at run time the reflectable types list
	/// their generic methods as well. The instantiations of those that are part of the program follow the
	/// rows of the types, and the table of il2x_genericmethod.h names the generic method and the type
	/// arguments of each.
	/// </summary>
	private void GenerateMethods()
	{
		var invariant = System.Globalization.CultureInfo.InvariantCulture;
		var names = state.Names;
		bool withNames = !target.StripTypeNames;
		bool withGenerics = state.ReflectsMethods && state.MakesGenericMethods;
		var unit = new CUnit(MethodsUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.MethodHeader);
		names.Uses = unit.CodeDependencies;

		var tables = new StringBuilder();
		var rows = new StringBuilder();
		int count = 0;
		var genericDefinitionRows = new Dictionary<(ResolvedType, Mono.Cecil.MethodDefinition), int>();

		// the members of the reflectable types first: the rows of a type follow each other, and its row of the member table names them
		memberMethodRows.Clear();
		memberMethodRow.Clear();
		if (state.ReflectsMethods)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				int first = count;
				foreach (var method in type.MemberMethods)
				{
					if (method.IsMember && method.DescriptionInvoker is { IsReachable: true } invoker && CEmitState.HasFunction(invoker)) AppendRow(method, invoker, true);
				}
				if (withGenerics)
				{
					foreach (var described in type.GenericMemberDefinitions)
					{
						genericDefinitionRows.Add((type, described.Definition), count);
						AppendDefinitionRow(type, described);
					}
				}
				if (count != first) memberMethodRows.Add(type, (first, count - first));
			}
		}

		// the instantiations of generic methods: no type lists them, they are found by their generic method and type arguments
		var genericRows = new StringBuilder();
		int genericCount = 0;
		if (withGenerics)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				foreach (var method in type.GenericMemberMethods)
				{
					if (!method.IsMember || method.DescriptionInvoker is not { IsReachable: true } invoker || !CEmitState.HasFunction(invoker)) continue;
					if (!genericDefinitionRows.TryGetValue((type, method.Definition), out int definitionRow)) continue;
					if (method.GenericArguments.Any(argument => !argument.RequiresRuntimeType)) continue;

					string arguments = "il2x_method_" + count.ToString(invariant) + "_arguments";
					tables.Append("static const il2x_type* const ").Append(arguments).Append("[] = { ")
						.Append(string.Join(", ", method.GenericArguments.Select(argument => "&" + names.TypeInfo(argument)))).Append(" };\n");
					if (genericCount != 0) genericRows.Append(",\n");
					genericRows.Append("\t{ ").Append(definitionRow.ToString(invariant)).Append(", ").Append(count.ToString(invariant)).Append(", ").Append(arguments).Append(" }");
					++genericCount;
					AppendRow(method, invoker, true);
				}
			}
		}

		if (state.DescribesMethods)
		{
			foreach (var method in state.Program.Methods)
			{
				if (!method.IsDescribed || method.IsMember || method.DescriptionInvoker is not { IsReachable: true } invoker) continue;
				if (!CEmitState.HasFunction(method) || !CEmitState.HasFunction(invoker)) continue;
				AppendRow(method, invoker, false);
			}
		}
		names.Uses = null;

		void AppendRow(ResolvedMethod method, ResolvedMethod invoker, bool member)
		{
			bool generic = method.GenericArguments.Count != 0;
			var flags = new List<string>();
			if (method.IsStatic) flags.Add("IL2X_METHOD_STATIC");
			if (method.Definition.IsPublic) flags.Add("IL2X_METHOD_PUBLIC");
			if (member)
			{
				// the attributes of the metadata in the upper half
				if (method.IsConstructor) flags.Add("IL2X_METHOD_CONSTRUCTOR");
				flags.Add("IL2X_METHOD_MEMBER");
				if (generic)
				{
					flags.Add("IL2X_METHOD_GENERIC");
					flags.Add(TypeParameterCount(method.GenericArguments.Count));
				}
				flags.Add(MetadataAttributes(method.Definition));
			}

			// a delegate of a method of a value type holds the entry that takes the boxed value; a method no delegate is made of has no such entry.
			// A delegate does not tell that it is made of an instantiation of a generic method.
			string function;
			if (generic) function = "0";
			else if (method.NeedsUnboxingEntry) function = "(il2x_fnptr)" + names.UnboxThunk(method);
			else if (!member) function = "(il2x_fnptr)" + names.Method(method);
			else if (method.IsReachable && CEmitState.HasFunction(method) && (method.IsStatic || !method.DeclaringType.IsValueType)) function = "(il2x_fnptr)" + names.Method(method);
			else function = "0";
			var details = method.DescriptionDetails is { IsReachable: true } reachable && CEmitState.HasFunction(reachable) ? reachable : null;

			if (member && !generic) memberMethodRow[method] = count;
			string invokerFn = invoker.NeedsManagedEntryStub ? names.ManagedEntryStub(invoker) : names.Method(invoker);
			AppendCells(function, method.Definition, method.DeclaringType, method.ReturnType, method.ParameterTypes, flags,
				index => state.Types.ParameterFlags(method, index), "(il2x_fnptr)" + invokerFn, DetailsCell(details));
		}

		// a generic method without type arguments: nothing can call it
		void AppendDefinitionRow(ResolvedType type, GenericMemberDefinition described)
		{
			var definition = described.Definition;
			var flags = new List<string>();
			if (definition.IsStatic) flags.Add("IL2X_METHOD_STATIC");
			if (definition.IsPublic) flags.Add("IL2X_METHOD_PUBLIC");
			flags.Add("IL2X_METHOD_MEMBER");
			flags.Add("IL2X_METHOD_GENERIC_DEFINITION");
			flags.Add(TypeParameterCount(definition.GenericParameters.Count));
			flags.Add(MetadataAttributes(definition));

			var details = described.Details is { IsReachable: true } reachable && CEmitState.HasFunction(reachable) ? reachable : null;
			AppendCells("0", definition, type, described.ReturnType, described.ParameterTypes, flags,
				index => state.Types.ParameterFlags(definition, index, described.ParameterTypes[index] is { IsValueType: false }), "0", DetailsCell(details));
		}

		string TypeParameterCount(int typeParameters) => "0x" + (typeParameters << 8).ToString("X4", invariant);

		string MetadataAttributes(Mono.Cecil.MethodDefinition definition) => "0x" + ((uint)definition.Attributes & 0xFFFF).ToString("X4", invariant) + "0000";

		string DetailsCell(ResolvedMethod? details)
		{
			return details == null ? "0" : "(il2x_fnptr)" + (details.NeedsManagedEntryStub ? names.ManagedEntryStub(details) : names.Method(details));
		}

		// a type without a description here is one with a type parameter of a generic method in it
		void AppendCells(string function, Mono.Cecil.MethodDefinition definition, ResolvedType declaringType, ResolvedType? returnType,
			IReadOnlyList<ResolvedType?> signature, List<string> flags, Func<int, int> parameterFlagsOf, string invokerCell, string detailsCell)
		{
			string prefix = "il2x_method_" + count.ToString(invariant);
			int parameterCount = signature.Count;
			string parameterTypes = "0", parameterNames = "0", parameterFlags = "0";
			if (parameterCount != 0)
			{
				parameterTypes = prefix + "_types";
				tables.Append("static const il2x_type* const ").Append(parameterTypes).Append("[] = { ")
					.Append(string.Join(", ", signature.Select(type => type is { RequiresRuntimeType: true } ? "&" + names.TypeInfo(type) : "0"))).Append(" };\n");
				if (withNames)
				{
					parameterNames = prefix + "_names";
					tables.Append("static const char* const ").Append(parameterNames).Append("[] = { ")
						.Append(string.Join(", ", definition.Parameters.Select(parameter => CEmitState.StringLiteral(parameter.Name)))).Append(" };\n");
				}
				parameterFlags = prefix + "_flags";
				tables.Append("static const il2x_u8 ").Append(parameterFlags).Append("[] = { ")
					.Append(string.Join(", ", Enumerable.Range(0, parameterCount).Select(index => parameterFlagsOf(index).ToString(invariant)))).Append(" };\n");
			}

			if (count != 0) rows.Append(",\n");
			rows.Append("\t{ ").Append(function).Append(", ").Append(withNames ? CEmitState.StringLiteral(definition.Name) : "0").Append(", &")
				.Append(names.TypeInfo(declaringType)).Append(", ")
				.Append(returnType is { RequiresRuntimeType: true } ? "&" + names.TypeInfo(returnType) : "0").Append(", ")
				.Append(flags.Count == 0 ? "0" : string.Join(" | ", flags)).Append(", ").Append(parameterCount.ToString(invariant)).Append(", ")
				.Append(parameterTypes).Append(", ").Append(parameterNames).Append(", ").Append(parameterFlags)
				.Append(", ").Append(invokerCell).Append(", ")
				.Append(detailsCell).Append(" }");
			++count;
		}

		// C has no arrays without elements
		if (count == 0) rows.Append("\t{ 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }");

		var output = new StringBuilder();
		if (tables.Length != 0) output.Append(tables).Append('\n');
		output.Append("const il2x_method il2x_methods[] =\n{\n").Append(rows).Append("\n};\n\n");
		output.Append("const il2x_u32 il2x_method_count = ").Append(count.ToString(invariant)).Append(";\n");

		if (withGenerics || state.ReadsGenericMethodTable)
		{
			unit.NativeHeaders.Add(CRuntimeFiles.GenericMethodHeader);
			if (genericCount == 0) genericRows.Append("\t{ 0, 0, 0 }");
			output.Append("\nconst il2x_generic_method il2x_generic_methods[] =\n{\n").Append(genericRows).Append("\n};\n\n");
			output.Append("const il2x_u32 il2x_generic_method_count = ").Append(genericCount.ToString(invariant)).Append(";\n");
		}
		unit.Code = output.ToString();
		units.Add(unit);
	}

	/// <summary>
	/// The table of il2x_member.h: a row for each reflectable type that keeps its members, with the generated
	/// functions that read and write its fields (see MemberAccessGenerator). Only programs that ask types they
	/// only know at run time for their members have it. A program that asks such types for their events has
	/// the table of il2x_memberevent.h as well, with the same rows.
	/// </summary>
	private void GenerateMembers()
	{
		var invariant = System.Globalization.CultureInfo.InvariantCulture;
		var names = state.Names;
		var unit = new CUnit(MembersUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.MemberHeader);
		names.Uses = unit.CodeDependencies;

		var tables = new StringBuilder();
		var rows = new StringBuilder();
		var eventTables = new StringBuilder();
		var eventRows = new StringBuilder();
		int count = 0;
		foreach (var type in state.Program.ReflectedTypes)
		{
			if (!type.RequiresRuntimeType) continue;
			if (count != 0) rows.Append(",\n");
			memberMethodRows.TryGetValue(type, out var methods);

			// the properties the type declares: each names its accessors among the methods
			int propertyCount = 0;
			string propertyTable = "0";
			if (state.ReflectsProperties && methods.Count != 0 && type.Definition is { HasProperties: true } definition)
			{
				var properties = new StringBuilder();
				foreach (var property in definition.Properties)
				{
					int getter = property.GetMethod != null && memberMethodRow.TryGetValue(type.GetMethod(property.GetMethod), out int getterRow) ? getterRow : -1;
					int setter = property.SetMethod != null && memberMethodRow.TryGetValue(type.GetMethod(property.SetMethod), out int setterRow) ? setterRow : -1;
					if (propertyCount != 0) properties.Append(",\n");
					properties.Append("\t{ ").Append(target.StripTypeNames ? "0" : CEmitState.StringLiteral(property.Name)).Append(", ")
						.Append(getter.ToString(invariant)).Append(", ").Append(setter.ToString(invariant)).Append(" }");
					++propertyCount;
				}
				if (propertyCount != 0)
				{
					propertyTable = "il2x_members_" + count.ToString(invariant) + "_properties";
					tables.Append("/* ").Append(CTypeEmitter.Comment(type.FullName)).Append(" */\n");
					tables.Append("static const il2x_property ").Append(propertyTable).Append("[] =\n{\n").Append(properties).Append("\n};\n\n");
				}
			}

			// the events the type declares: each names the methods that add and remove handlers
			if (state.ReflectsEvents)
			{
				int eventCount = 0;
				string eventTable = "0";
				if (methods.Count != 0 && type.Definition is { HasEvents: true } withEvents)
				{
					var events = new StringBuilder();
					foreach (var declared in withEvents.Events)
					{
						int adder = declared.AddMethod != null && memberMethodRow.TryGetValue(type.GetMethod(declared.AddMethod), out int adderRow) ? adderRow : -1;
						int remover = declared.RemoveMethod != null && memberMethodRow.TryGetValue(type.GetMethod(declared.RemoveMethod), out int removerRow) ? removerRow : -1;
						if (eventCount != 0) events.Append(",\n");
						events.Append("\t{ ").Append(target.StripTypeNames ? "0" : CEmitState.StringLiteral(declared.Name)).Append(", ")
							.Append(adder.ToString(invariant)).Append(", ").Append(remover.ToString(invariant)).Append(" }");
						++eventCount;
					}
					eventTable = "il2x_members_" + count.ToString(invariant) + "_events";
					eventTables.Append("/* ").Append(CTypeEmitter.Comment(type.FullName)).Append(" */\n");
					eventTables.Append("static const il2x_event ").Append(eventTable).Append("[] =\n{\n").Append(events).Append("\n};\n\n");
				}
				if (count != 0) eventRows.Append(",\n");
				eventRows.Append("\t{ ").Append(eventCount.ToString(invariant)).Append(", ").Append(eventTable).Append(" }");
			}

			rows.Append("\t{ &").Append(names.TypeInfo(type)).Append(", ").Append(GeneratedFunction(type.FieldGetter)).Append(", ")
				.Append(GeneratedFunction(type.FieldSetter)).Append(", ").Append(methods.First.ToString(invariant)).Append(", ")
				.Append(methods.Count.ToString(invariant)).Append(", ").Append(propertyCount.ToString(invariant)).Append(", ").Append(propertyTable).Append(", ")
				.Append(state.ReflectsAttributes ? GeneratedFunction(type.AttributeFactory) : "0").Append(" }");
			++count;
		}
		names.Uses = null;

		// C has no arrays without elements
		if (count == 0) rows.Append("\t{ 0, 0, 0, 0, 0, 0, 0, 0 }");

		var output = new StringBuilder();
		output.Append(tables);
		output.Append("const il2x_members il2x_member_table[] =\n{\n").Append(rows).Append("\n};\n\n");
		output.Append("const il2x_u32 il2x_member_count = ").Append(count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(";\n");
		if (state.ReflectsEvents)
		{
			unit.NativeHeaders.Add(CRuntimeFiles.MemberEventHeader);
			if (count == 0) eventRows.Append("\t{ 0, 0 }");
			output.Append('\n').Append(eventTables);
			output.Append("const il2x_events il2x_member_events[] =\n{\n").Append(eventRows).Append("\n};\n");
		}
		unit.Code = output.ToString();
		units.Add(unit);
	}

	/// <summary>
	/// The runtime descriptions of the generic types without type arguments the program names (typeof(List&lt;&gt;))
	/// and, in a program that asks types what generic type they were made of, the table of il2x_generic.h: a
	/// row for each instantiation of a generic type that has a runtime description.
	/// </summary>
	private void GenerateGenerics()
	{
		var names = state.Names;
		var definitions = state.Program.UsedTypes.Where(type => type.IsGenericDefinition && type.RequiresRuntimeType).ToList();
		if (definitions.Count == 0 && !state.DescribesGenerics) return;

		var unit = new CUnit(GenericsUnitName);
		var typeEmitter = new CTypeEmitter(state);
		var declarations = new StringBuilder();
		var code = new StringBuilder();
		names.Uses = unit.CodeDependencies;
		foreach (var definition in definitions)
		{
			declarations.Append("extern const il2x_type ").Append(names.TypeInfo(definition)).Append(";\n");
			typeEmitter.EmitRuntimeType(definition, code);
			code.Append('\n');
			unitsByType.Add(definition, unit);
		}

		if (state.DescribesGenerics)
		{
			unit.NativeHeaders.Add(CRuntimeFiles.GenericHeader);
			var tables = new StringBuilder();
			var rows = new StringBuilder();
			int count = 0;
			foreach (var type in state.Program.UsedTypes)
			{
				if (!type.RequiresRuntimeType || type.Definition == null || type.GenericArguments.Count == 0 || type.IsArray) continue;
				var definition = state.Types.GetGenericDefinitionType(type.Definition);
				if (!definition.RequiresRuntimeType) continue;

				string arguments = "il2x_generic_" + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "_arguments";
				tables.Append("/* ").Append(CTypeEmitter.Comment(type.FullName)).Append(" */\n");
				tables.Append("static const il2x_type* const ").Append(arguments).Append("[] = { ")
					.Append(string.Join(", ", type.GenericArguments.Select(argument => argument.RequiresRuntimeType ? "&" + names.TypeInfo(argument) : "0"))).Append(" };\n");
				if (count != 0) rows.Append(",\n");
				rows.Append("\t{ &").Append(names.TypeInfo(type)).Append(", &").Append(names.TypeInfo(definition)).Append(", ").Append(arguments).Append(" }");
				++count;
			}

			// C has no arrays without elements
			if (count == 0) rows.Append("\t{ 0, 0, 0 }");
			code.Append(tables).Append('\n');
			code.Append("const il2x_generic il2x_generic_table[] =\n{\n").Append(rows).Append("\n};\n\n");
			code.Append("const il2x_u32 il2x_generic_count = ").Append(count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(";\n");
		}
		names.Uses = null;

		unit.Declarations = declarations.ToString();
		unit.Code = code.ToString();
		units.Add(unit);
	}

	/// <summary>
	/// The table of il2x_arraytype.h, in a program that finds array types by their element type at run time:
	/// every array type that has a runtime description.
	/// </summary>
	private void GenerateArrayTypes()
	{
		var names = state.Names;
		var unit = new CUnit(ArrayTypesUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.ArrayTypeHeader);
		names.Uses = unit.CodeDependencies;

		var rows = new StringBuilder();
		int count = 0;
		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.IsArray || !type.RequiresRuntimeType) continue;
			if (count != 0) rows.Append(",\n");
			rows.Append("\t&").Append(names.TypeInfo(type));
			++count;
		}
		names.Uses = null;

		// C has no arrays without elements
		if (count == 0) rows.Append("\t0");

		var code = new StringBuilder();
		code.Append("const il2x_type* const il2x_array_type_table[] =\n{\n").Append(rows).Append("\n};\n\n");
		code.Append("const il2x_u32 il2x_array_type_count = ").Append(count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(";\n");
		unit.Code = code.ToString();
		units.Add(unit);
	}

	/// <summary>
	/// The table of il2x_delegate.h, in a program that makes delegates of delegate types it only knows at run
	/// time: a row for each delegate type that has a runtime description, with the types its Invoke method
	/// returns and takes. A type without a description (by reference, pointers) is 0, and nothing matches it.
	/// </summary>
	private void GenerateDelegateTypes()
	{
		var invariant = System.Globalization.CultureInfo.InvariantCulture;
		var names = state.Names;
		var unit = new CUnit(DelegateTypesUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.DelegateHeader);
		names.Uses = unit.CodeDependencies;

		var tables = new StringBuilder();
		var rows = new StringBuilder();
		int count = 0;
		if (state.BindsDelegates)
		{
			foreach (var type in state.Program.UsedTypes)
			{
				if (!type.IsDelegate || !type.RequiresRuntimeType || !type.IsConstructed || type.IsGenericDefinition) continue;
				if (type.FindMethod("Invoke") is not { } invoke) continue;

				string Cell(ResolvedType described) => described.RequiresRuntimeType ? "&" + names.TypeInfo(described) : "0";

				string parameters = "0";
				if (invoke.ParameterTypes.Count != 0)
				{
					parameters = "il2x_delegate_type_" + count.ToString(invariant) + "_parameters";
					tables.Append("static const il2x_type* const ").Append(parameters).Append("[] = { ")
						.Append(string.Join(", ", invoke.ParameterTypes.Select(Cell))).Append(" };\n");
				}
				if (count != 0) rows.Append(",\n");
				rows.Append("\t{ &").Append(names.TypeInfo(type)).Append(", ").Append(Cell(invoke.ReturnType)).Append(", ")
					.Append(invoke.ParameterTypes.Count.ToString(invariant)).Append(", ").Append(parameters).Append(" }");
				++count;
			}
		}
		names.Uses = null;

		// C has no arrays without elements
		if (count == 0) rows.Append("\t{ 0, 0, 0, 0 }");

		var code = new StringBuilder();
		if (tables.Length != 0) code.Append(tables).Append('\n');
		code.Append("const il2x_delegate_type il2x_delegate_types[] =\n{\n").Append(rows).Append("\n};\n\n");
		code.Append("const il2x_u32 il2x_delegate_type_count = ").Append(count.ToString(invariant)).Append(";\n");
		unit.Code = code.ToString();
		units.Add(unit);
	}

	/// <summary>
	/// The table of il2x_typename.h, in a program that finds types by a name of the running program: every
	/// type that has a runtime description. The table adds no descriptions.
	/// </summary>
	private void GenerateTypeNames()
	{
		var names = state.Names;
		var unit = new CUnit(TypeNamesUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.TypeNameHeader);
		names.Uses = unit.CodeDependencies;

		var rows = new StringBuilder();
		int count = 0;
		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.RequiresRuntimeType || type.IsPointerLike) continue;
			if (count != 0) rows.Append(",\n");
			rows.Append("\t&").Append(names.TypeInfo(type));
			++count;
		}
		names.Uses = null;

		// C has no arrays without elements
		if (count == 0) rows.Append("\t0");

		var code = new StringBuilder();
		code.Append("const il2x_type* const il2x_named_type_table[] =\n{\n").Append(rows).Append("\n};\n\n");
		code.Append("const il2x_u32 il2x_named_type_count = ").Append(count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(";\n");
		unit.Code = code.ToString();
		units.Add(unit);
	}

	/// <summary>
	/// The table of il2x_com_details.h, in a program that asks for what the .NET SDK wrote for a COM interface
	/// or COM class it only knows at run time: a row for each type that has a runtime description and the
	/// attribute that names it, with the generated function that creates the attribute.
	/// </summary>
	private void GenerateComDetails()
	{
		var names = state.Names;
		var unit = new CUnit(ComDetailsUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.ComDetailsHeader);
		names.Uses = unit.CodeDependencies;

		var rows = new StringBuilder();
		int count = 0;
		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.RequiresRuntimeType || type.ComDetailsFactory == null) continue;
			string factory = GeneratedFunction(type.ComDetailsFactory);
			if (factory == "0") continue;
			if (count != 0) rows.Append(",\n");
			rows.Append("\t{ &").Append(names.TypeInfo(type)).Append(", ")
				.Append(type.ComDetailsKind.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(", ").Append(factory).Append(" }");
			++count;
		}
		names.Uses = null;

		// C has no arrays without elements
		if (count == 0) rows.Append("\t{ 0, 0, 0 }");

		var code = new StringBuilder();
		code.Append("const il2x_com_details il2x_com_details_table[] =\n{\n").Append(rows).Append("\n};\n\n");
		code.Append("const il2x_u32 il2x_com_details_count = ").Append(count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(";\n");
		unit.Code = code.ToString();
		units.Add(unit);
	}

	/// <summary>A generated method as an entry of a table of the runtime: the function native code calls, or 0 when the program does not contain it.</summary>
	private string GeneratedFunction(ResolvedMethod? method)
	{
		if (method is not { IsReachable: true } || !CEmitState.HasFunction(method)) return "0";
		return "(il2x_fnptr)" + (method.NeedsManagedEntryStub ? state.Names.ManagedEntryStub(method) : state.Names.Method(method));
	}

	/// <summary>Characters that cannot be part of a file name on one of the supported systems.</summary>
	private const string InvalidFileNameCharacters = "\\/:*?\"<>|";

	private bool EmitExceptionMessage(StringBuilder code, ResolvedField messageField, ResolvedField lengthField, ResolvedField firstCharField)
	{
		var names = state.Names;
		var exceptionType = state.Types.Exception;
		var stringType = state.Types.String;
		names.Uses?.Add(exceptionType);
		names.Uses?.Add(stringType);
		code.Append("static const il2x_char* il2x_main_exception_message(il2x_object* exception, il2x_i32* length)\n{\n");
		code.Append('\t').Append(names.Type(stringType)).Append("* message;\n");
		// IL can throw objects of any class
		code.Append("\tif (il2x_is_instance_of_class(exception, &").Append(names.TypeInfo(exceptionType)).Append(") == 0) return 0;\n");
		code.Append("\tmessage = ((").Append(names.Type(exceptionType)).Append("*)exception)->").Append(names.Field(messageField)).Append(";\n");
		code.Append("\tif (message == 0) return 0;\n");
		code.Append("\t*length = message->").Append(names.Field(lengthField)).Append(";\n");
		code.Append("\treturn &message->").Append(names.Field(firstCharField)).Append(";\n}\n\n");
		return true;
	}

	/// <summary>Lookup table from resumable function pointer to full frame size (virtual / delegate invokes).</summary>
	private CUnit GenerateResumableMeta()
	{
		var names = state.Names;
		var unit = new CUnit("il2x_resumable_meta");
		unit.NativeHeaders.Add(CRuntimeFiles.ResumableHeader);
		names.Uses = unit.CodeDependencies;

		var code = new StringBuilder();
		code.Append("size_t il2x_resumable_frame_bytes(il2x_resumable_fn fn)\n{\n");

		foreach (var method in state.Program.Methods)
		{
			if (!state.UsesResumableAbi(method)) continue;
			names.Uses?.Add(method.DeclaringType);
			code.Append("\tif (fn == (il2x_resumable_fn)").Append(names.Method(method)).Append(") return ")
				.Append(state.FrameBytesName(method)).Append(";\n");
			if (method.NeedsUnboxingEntry)
			{
				code.Append("\tif (fn == (il2x_resumable_fn)").Append(names.UnboxThunk(method)).Append(") return ")
					.Append(names.UnboxThunk(method)).Append("_frame_bytes;\n");
			}
		}

		foreach (var method in state.Program.GenericVirtualCalls)
		{
			names.Uses?.Add(method.DeclaringType);
			code.Append("\tif (fn == (il2x_resumable_fn)").Append(names.GenericVirtualDispatcher(method)).Append(") return ")
				.Append(names.GenericVirtualDispatcher(method)).Append("_frame_bytes;\n");
		}

		code.Append("\treturn sizeof(il2x_resumable_frame);\n}\n");
		names.Uses = null;
		unit.Code = code.ToString();
		return unit;
	}

	/// <summary>
	/// The C entry point: starts the runtime, registers static fields as GC roots and calls the managed Main.
	/// In a library (<c>--output-type library</c>) it is not main: the same function is what IL2X_Main and, on
	/// Windows, IL2X_MainW call, which a host application calls (<see cref="LibraryHeader"/>).
	/// </summary>
	private CUnit GenerateMain()
	{
		var program = state.Program;
		var names = state.Names;
		var entryPoint = program.EntryPoint;
		var unit = new CUnit(MainUnitName);
		names.Uses = unit.CodeDependencies;

		bool returnsValue = entryPoint.ReturnType.Kind != ResolvedTypeKind.Void;
		bool takesArguments = entryPoint.ParameterTypes.Count != 0;

		var code = new StringBuilder();

		// Constant data of static fields that are not initialized where they are defined (see CNames.IsDataBlock):
		// fields of primitive types. The bytes are copied as they are in the assembly, which is the memory of the
		// value on a little endian machine.
		var dataFields = new List<(ResolvedField Field, string Data)>();
		foreach (var type in program.UsedTypes)
		{
			if (type.Definition == null) continue;
			foreach (var field in type.StaticFields)
			{
				if (!field.IsUsed || field.InitialValue is not { } data || names.IsDataBlock(field.FieldType, data.Length)) continue;
				string dataName = state.NewDataName();
				code.Append("static const il2x_u8 ").Append(dataName).Append("[] =\n{\n");
				CTypeEmitter.AppendBytes(code, data);
				code.Append("};\n\n");
				dataFields.Add((field, dataName));
			}
		}

		// The message of an exception for the report of an unhandled one: read from the fields, no managed code runs.
		var exceptionType = state.Types.Exception;
		var stringType = state.Types.String;
		bool reportsMessage = exceptionType.IsUsed && stringType.IsUsed
			&& exceptionType.FindField("_message") is { IsStatic: false } messageField && messageField.FieldType == stringType
			&& stringType.FindField("_length") is { } lengthField && stringType.FindField("_firstChar") is { } firstCharField
			&& EmitExceptionMessage(code, messageField, lengthField, firstCharField);

		// The arguments are texts of UTF-16 on Windows: the ones of main are in the code page of the system
		// there and lose every character that is not in it. IL2X.Runtime.Startup converts either form.
		if (target.IsLibrary)
		{
			// A library has no main. Its host says with the function it calls which form its texts have, and
			// Startup converts either form on every system, so the function of UTF-8 needs no code of its own
			// on Windows.
			if (target.Output == OutputKind.DynamicLibrary)
			{
				// A dynamic library shows a host the functions of the header and nothing else: on Windows what
				// is marked is exported, and everywhere else the files are compiled with every name hidden
				// that is not marked (GnuToolchain). The marks stand here, in front of the header, which
				// declares the functions again without them: so the header is one for both kinds of library,
				// and a host needs no mark to call a function of a library it is linked with.
				code.Append("#if defined(_WIN32)\n#include <stddef.h>\n");
				code.Append("__declspec(dllexport) int __cdecl IL2X_Main(int argc, char** argv);\n");
				code.Append("__declspec(dllexport) int __cdecl IL2X_MainW(int argc, wchar_t** argv);\n");
				code.Append("__declspec(dllexport) void __cdecl IL2X_Shutdown(void);\n");
				code.Append("#else\n__attribute__((visibility(\"default\"))) int IL2X_Main(int argc, char** argv);\n");
				code.Append("__attribute__((visibility(\"default\"))) void IL2X_Shutdown(void);\n#endif\n");
			}
			// the request IL2X_Shutdown makes, which Environment.HasShutdownStarted reads where the program asks
			unit.NativeHeaders.Add(CRuntimeFiles.ShutdownHeader);
			code.Append("#include \"").Append(LibraryHeaderName).Append("\"\n\n");
			code.Append("#define IL2X_MAIN_UTF16 utf16\nstatic int il2x_library_main(int argc, void** argv, il2x_i32 utf16)\n{\n");
		}
		else
		{
			code.Append("#if defined(_WIN32)\n#define IL2X_MAIN_UTF16 1\nint wmain(int argc, wchar_t** argv)\n");
			code.Append("#else\n#define IL2X_MAIN_UTF16 0\nint main(int argc, char** argv)\n#endif\n{\n");
		}
		if (returnsValue) code.Append("\til2x_i32 result;\n");
		code.Append("\til2x_runtime_init();\n");

		// where each thread static field lies in the block of a thread: fixed before any code of the program runs
		foreach (var type in program.UsedTypes)
		{
			if (!HasThreadStatics(type)) continue;
			code.Append('\t').Append(names.ThreadStaticsFunction(type)).Append("();\n");
		}

		// Environment.GetCommandLineArgs reads the arguments later: kept in a program that calls it
		var startupType = state.Types.GetCoreType("IL2X.Runtime", "Startup");
		if (startupType.FindField("s_arguments") is { IsUsed: true } argumentsField
			&& startupType.FindField("s_argumentCount") is { } argumentCountField
			&& startupType.FindField("s_argumentsUtf16") is { } argumentsUtf16Field)
		{
			code.Append('\t').Append(names.StaticField(argumentCountField)).Append(" = (il2x_i32)argc;\n");
			code.Append('\t').Append(names.StaticField(argumentsField)).Append(" = (void**)argv;\n");
			code.Append('\t').Append(names.StaticField(argumentsUtf16Field)).Append(" = IL2X_MAIN_UTF16;\n");
		}

		// Thread.GetApartmentState of the main thread reads what Main declares
		if (startupType.FindField("s_mainSingleThreaded") is { IsUsed: true } singleThreadedField
			&& entryPoint.Definition.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.STAThreadAttribute"))
		{
			code.Append('\t').Append(names.StaticField(singleThreadedField)).Append(" = 1;\n");
		}
		code.Append("#if defined(IL2X_GC_ENTRY_FRAME_CHECK)\n\t{\n\t\tvolatile char il2x_entry_local = 0;\n\t\til2x_gc_stress_check_entry_frame(&il2x_entry_local);\n\t}\n#endif\n");
		if (reportsMessage) code.Append("\til2x_exception_message = il2x_main_exception_message;\n");
		foreach (var (field, dataName) in dataFields)
		{
			string variable = names.StaticField(field);
			if (field.FieldType.Kind == ResolvedTypeKind.Struct) names.Uses?.Add(field.FieldType);
			code.Append("\tmemcpy(&").Append(variable).Append(", ").Append(dataName).Append(", sizeof(").Append(variable).Append(") < sizeof(").Append(dataName)
				.Append(") ? sizeof(").Append(variable).Append(") : sizeof(").Append(dataName).Append("));\n");
		}

		// collectors that do not scan the data segment on their own learn about static fields here
		foreach (var type in program.UsedTypes)
		{
			if (type.Definition == null) continue;
			foreach (var field in type.StaticFields)
			{
				// the block of a thread, which holds its thread static fields, is known to the collector as a whole
				if (!field.IsUsed || !field.FieldType.ContainsReferences || field.IsThreadStatic) continue;
				string variable = names.StaticField(field);
				// the size of a struct is part of the range, so its definition has to be known here
				if (field.FieldType.Kind == ResolvedTypeKind.Struct) names.Uses?.Add(field.FieldType);
				code.Append("\til2x_gc_add_roots(&").Append(variable).Append(", &").Append(variable).Append(" + 1);\n");
			}
		}

		// module initializers run before any other code of their assembly
		foreach (var module in program.ModuleInitializers)
		{
			code.Append("\tif (!IL2X_STATIC_INIT_DONE(").Append(names.StaticInitFlag(module)).Append(")) ").Append(names.StaticInitFunction(module)).Append("();\n");
		}

		// who runs finalizers is set before the program can create an object with one
		if (program.FinalizerStarter is { } finalizerStarter)
		{
			code.Append("\tif (!IL2X_STATIC_INIT_DONE(").Append(names.StaticInitFlag(finalizerStarter)).Append(")) ").Append(names.StaticInitFunction(finalizerStarter)).Append("();\n");
		}

		// how an object is asked which interfaces it can be used through is set before the program can create one
		if (program.DynamicCastStarter is { } dynamicCastStarter)
		{
			code.Append("\tif (!IL2X_STATIC_INIT_DONE(").Append(names.StaticInitFlag(dynamicCastStarter)).Append(")) ").Append(names.StaticInitFunction(dynamicCastStarter)).Append("();\n");
		}

		// what is done for a thread native code started when it ends is set before native code can call the program
		if (program.NativeThreadStarter is { } nativeThreadStarter)
		{
			code.Append("\tif (!IL2X_STATIC_INIT_DONE(").Append(names.StaticInitFlag(nativeThreadStarter)).Append(")) ").Append(names.StaticInitFunction(nativeThreadStarter)).Append("();\n");
		}

		// nothing calls into the type of Main first, so its static constructor is triggered here
		var entryType = entryPoint.DeclaringType;
		if (entryType.StaticConstructor is { IsReachable: true } && !entryType.IsBeforeFieldInit)
		{
			code.Append("\tif (!IL2X_STATIC_INIT_DONE(").Append(names.StaticInitFlag(entryType)).Append(")) ").Append(names.StaticInitFunction(entryType)).Append("();\n");
		}

		if (state.ResumableEmit)
		{
			unit.NativeHeaders.Add(CRuntimeFiles.ResumableHeader);
			if (takesArguments)
			{
				var createArgs = program.CreateArguments!;
				code.Append("\t{\n");
				code.Append("\t\t").Append(state.CallFrameTypeName(createArgs)).Append("* args_frame;\n");
				code.Append("\t\t").Append(state.CallFrameTypeName(entryPoint)).Append("* entry_frame;\n");
				code.Append("\t\t").Append(names.CType(createArgs.ReturnType)).Append(" argv_managed;\n");
				code.Append("\t\til2x_resumable_init();\n");
				code.Append("\t\targs_frame = (").Append(state.CallFrameTypeName(createArgs))
					.Append("*)il2x_resumable_push((il2x_resumable_fn)").Append(names.Method(createArgs))
					.Append(", ").Append(state.FrameBytesName(createArgs)).Append(");\n");
				code.Append("\t\targs_frame->p0 = (il2x_i32)argc;\n");
				code.Append("\t\targs_frame->p1 = (void**)argv;\n");
				code.Append("\t\targs_frame->p2 = IL2X_MAIN_UTF16;\n");
				code.Append("\t\tif (il2x_resumable_invoke(&args_frame->base) == IL2X_RESUMABLE_EXCEPTION)\n");
				code.Append("\t\t{\n\t\t\til2x_resumable_pop();\n\t\t\til2x_throw(il2x_exception_current);\n\t\t}\n");
				code.Append("\t\targv_managed = args_frame->il2x_ret;\n");
				code.Append("\t\til2x_resumable_pop();\n");
				code.Append("\t\tentry_frame = (").Append(state.CallFrameTypeName(entryPoint))
					.Append("*)il2x_resumable_push((il2x_resumable_fn)").Append(names.Method(entryPoint))
					.Append(", ").Append(state.FrameBytesName(entryPoint)).Append(");\n");
				code.Append("\t\tentry_frame->p0 = argv_managed;\n");
				code.Append("\t\tif (il2x_resumable_invoke(&entry_frame->base) == IL2X_RESUMABLE_EXCEPTION)\n");
				code.Append("\t\t{\n\t\t\til2x_resumable_pop();\n\t\t\til2x_throw(il2x_exception_current);\n\t\t}\n");
				if (returnsValue) code.Append("\t\tresult = entry_frame->il2x_ret;\n");
				code.Append("\t\til2x_resumable_pop();\n\t}\n");
			}
			else
			{
				code.Append("\t(void)argc;\n\t(void)argv;\n");
				if (returnsValue)
				{
					code.Append("\t{\n\t\t").Append(state.CallFrameTypeName(entryPoint)).Append("* entry_frame;\n");
					code.Append("\t\til2x_resumable_init();\n");
					code.Append("\t\tentry_frame = (").Append(state.CallFrameTypeName(entryPoint))
						.Append("*)il2x_resumable_push((il2x_resumable_fn)").Append(names.Method(entryPoint))
						.Append(", ").Append(state.FrameBytesName(entryPoint)).Append(");\n");
					code.Append("\t\tif (il2x_resumable_invoke(&entry_frame->base) == IL2X_RESUMABLE_EXCEPTION)\n");
					code.Append("\t\t{\n\t\t\til2x_resumable_pop();\n\t\t\til2x_throw(il2x_exception_current);\n\t\t}\n");
					code.Append("\t\tresult = entry_frame->il2x_ret;\n");
					code.Append("\t\til2x_resumable_pop();\n\t}\n");
				}
				else
				{
					code.Append("\tif (il2x_resumable_run((il2x_resumable_fn)").Append(names.Method(entryPoint))
						.Append(", ").Append(state.FrameBytesName(entryPoint))
						.Append(") == IL2X_RESUMABLE_EXCEPTION)\n");
					code.Append("\t\til2x_throw(il2x_exception_current);\n");
				}
			}
		}
		else
		{
			string arguments = "";
			if (takesArguments)
			{
				arguments = names.Method(program.CreateArguments!) + "((il2x_i32)argc, (void**)argv, IL2X_MAIN_UTF16)";
			}
			else
			{
				code.Append("\t(void)argc;\n\t(void)argv;\n");
			}

			code.Append('\t').Append(returnsValue ? "result = " : "").Append(names.Method(entryPoint)).Append('(').Append(arguments).Append(");\n");
		}
		code.Append("\til2x_runtime_shutdown();\n");

		// A Main that returns nothing ends the program with Environment.ExitCode, in a program that uses it
		string exitCode = "0";
		if (!returnsValue && state.Types.GetCoreType("System", "Environment").FindField("s_exitCode") is { IsUsed: true } exitCodeField)
		{
			exitCode = "(int)" + names.StaticField(exitCodeField);
		}
		code.Append(returnsValue ? "\treturn (int)result;\n" : "\treturn " + exitCode + ";\n");
		code.Append("}\n");
		if (target.IsLibrary)
		{
			code.Append("\nint IL2X_LIBRARY_CALL IL2X_Main(int argc, char** argv)\n{\n\treturn il2x_library_main(argc, (void**)argv, 0);\n}\n");
			code.Append("\n#if defined(_WIN32)\nint IL2X_LIBRARY_CALL IL2X_MainW(int argc, wchar_t** argv)\n{\n\treturn il2x_library_main(argc, (void**)argv, 1);\n}\n#endif\n");

			// It writes one number and nothing else: no lock, no code of the program, no call of the runtime.
			// So it is right from any thread at any time, before the runtime has started and after it has ended.
			code.Append("\nvoid IL2X_LIBRARY_CALL IL2X_Shutdown(void)\n{\n\til2x_shutdown_request = 1;\n}\n");
			AppendExportFunctions(code);
		}

		names.Uses = null;
		unit.Code = code.ToString();
		return unit;
	}

	/// <summary>The program uses a thread static field of the type.</summary>
	private static bool HasThreadStatics(ResolvedType type)
	{
		return type.Definition != null && type.StaticFields.Any(field => field.IsUsed && field.IsThreadStatic);
	}

	// ---- includes ----

	private static ResolvedType RootType(ResolvedType type)
	{
		while (type.Kind is ResolvedTypeKind.Pointer or ResolvedTypeKind.ByRef) type = type.ElementType!;
		return type;
	}

	/// <summary>Header that makes the type complete, or null when it needs none.</summary>
	private string? CompleteHeader(ResolvedType type)
	{
		type = RootType(type);
		if (type.IsArray) return arraysUnit != null ? arraysUnit.FileName + ".h" : null;
		if (!unitsByType.TryGetValue(type, out var unit)) return null;
		if (unit.HasHeader) return unit.FileName + ".h";
		return unit.HasForwardDeclaration ? unit.FileName + "_decl.h" : null;
	}

	/// <summary>Header that declares the name of the type, or null when it needs none.</summary>
	private string? ForwardHeader(ResolvedType type)
	{
		type = RootType(type);
		return unitsByType.TryGetValue(type, out var unit) && unit.HasForwardDeclaration ? unit.FileName + "_decl.h" : null;
	}

	private static void AppendIncludes(StringBuilder output, IEnumerable<string?> headers, HashSet<string> alreadyIncluded)
	{
		foreach (string header in headers.Where(header => header != null).Select(header => header!).Distinct().Order(StringComparer.Ordinal))
		{
			if (alreadyIncluded.Add(header)) output.Append("#include \"").Append(header).Append("\"\n");
		}
	}

	private static string Guard(string fileName) => "IL2X_GUARD_" + CNames.Sanitize(fileName);

	// ---- layouts ----

	private const string Banner = "/* Generated by IL2X. Do not edit: changes are overwritten when the program is published again. */\n";

	/// <summary>
	/// Default layout: N_decl.h (name of the type), N.h (struct and declarations) and N.c per type.
	///
	/// With call frames (the resumable ABI) the declarations of a header need complete types too, and those
	/// can go in circles: a method of A returns a B, and a method of B returns an A or B has a field of type A.
	/// The headers then have two parts with a guard each. The first holds the structs and includes the headers
	/// of the embedded types with IL2X_STRUCTS_ONLY defined, which keeps them from going on to their second
	/// part. The second holds the declarations and is only read once all structs it needs are complete.
	/// </summary>
	private void WritePerTypeFiles(Dictionary<string, string> files)
	{
		bool twoParts = units.Any(unit => unit.FrameDependencies.Count != 0);

		foreach (var unit in units)
		{
			string name = unit.FileName;

			if (unit.HasForwardDeclaration)
			{
				string guard = Guard(name + "_decl_h");
				files.Add(name + "_decl.h", Banner + "#ifndef " + guard + "\n#define " + guard + "\n\n#include \"" + CRuntimeFiles.RuntimeHeader + "\"\n\n"
					+ unit.ForwardDeclaration + "\n#endif\n");
			}

			if (unit.HasHeader)
			{
				string guard = Guard(name + "_h");
				var header = new StringBuilder(Banner);
				header.Append("#ifndef ").Append(guard).Append("\n#define ").Append(guard).Append("\n\n");

				var included = new HashSet<string>(StringComparer.Ordinal) { name + ".h" };
				header.Append("#include \"").Append(CRuntimeFiles.RuntimeHeader).Append("\"\n");
				foreach (string nativeHeader in unit.HeaderNativeHeaders) header.Append(CEmitState.IncludeDirective(nativeHeader)).Append('\n');
				if (unit.HasForwardDeclaration) AppendIncludes(header, [name + "_decl.h"], included);
				AppendIncludes(header, unit.HeaderDependencies.Select(ForwardHeader), included);

				if (!twoParts)
				{
					AppendIncludes(header, unit.StructDependencies.Select(CompleteHeader), included);
					if (unit.Structs.Length != 0) header.Append('\n').Append(unit.Structs);
					if (unit.Declarations.Length != 0) header.Append('\n').Append(unit.Declarations);
					header.Append("\n#endif\n");
				}
				else
				{
					var structIncludes = new StringBuilder();
					AppendIncludes(structIncludes, unit.StructDependencies.Select(CompleteHeader), included);
					if (structIncludes.Length != 0)
					{
						header.Append("#ifdef IL2X_STRUCTS_ONLY\n").Append(structIncludes)
							.Append("#else\n#define IL2X_STRUCTS_ONLY\n").Append(structIncludes).Append("#undef IL2X_STRUCTS_ONLY\n#endif\n");
					}
					if (unit.Structs.Length != 0) header.Append('\n').Append(unit.Structs);
					header.Append("\n#endif\n");

					// everything the header included before this split still comes with it: the embedded types with their declarations too
					string declarationsGuard = Guard(name + "_h_declarations");
					header.Append("\n#if !defined(IL2X_STRUCTS_ONLY) && !defined(").Append(declarationsGuard).Append(")\n#define ").Append(declarationsGuard).Append("\n\n");
					var declarationIncludes = new HashSet<string>(StringComparer.Ordinal) { name + ".h" };
					AppendIncludes(header, unit.StructDependencies.Concat(unit.FrameDependencies).Select(CompleteHeader), declarationIncludes);
					if (unit.Declarations.Length != 0) header.Append('\n').Append(unit.Declarations);
					header.Append("\n#endif\n");
				}
				files.Add(name + ".h", header.ToString());
			}

			if (unit.HasCode)
			{
				var source = new StringBuilder(Banner);
				var included = new HashSet<string>(StringComparer.Ordinal);
				source.Append("#include \"").Append(CRuntimeFiles.RuntimeHeader).Append("\"\n");
				AppendIncludes(source, [unit.HasHeader ? name + ".h" : unit.HasForwardDeclaration ? name + "_decl.h" : null], included);
				AppendIncludes(source, unit.CodeDependencies.Select(CompleteHeader), included);
				if (unit.CodeUsesStrings && stringsUnit != null) AppendIncludes(source, [stringsUnit.FileName + ".h"], included);
				foreach (string nativeHeader in unit.NativeHeaders)
				{
					if (nativeHeader != CRuntimeFiles.RuntimeHeader) source.Append(CEmitState.IncludeDirective(nativeHeader)).Append('\n');
				}
				source.Append('\n').Append(unit.Code);
				files.Add(name + ".c", source.ToString());
			}
		}

		AddRuntimeFiles(files);
	}

	/// <summary>
	/// Single file layout: the runtime and all generated code in one translation unit named after the program.
	/// Sections are ordered so everything is declared before it is used.
	/// </summary>
	private void WriteSingleFile(Dictionary<string, string> files)
	{
		var output = new StringBuilder(Banner);
		if (ShowsThreadDetach) output.Append('\n').Append(ThreadDetachMarks);
		var runtimeFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		AddRuntimeFiles(runtimeFiles);

		// the platform header comes before any system header: it decides what those declare
		Section(output, "IL2X runtime: declarations");
		string[] firstHeaders = [CRuntimeFiles.PlatformHeader, CRuntimeFiles.GCHeader, CRuntimeFiles.RuntimeHeader];
		var runtimeHeaders = firstHeaders.Concat(runtimeFiles.Keys.Where(file => file.EndsWith(".h", StringComparison.Ordinal) && !firstHeaders.Contains(file)).Order(StringComparer.Ordinal));
		foreach (string header in CRuntimeFiles.OrderByIncludes(runtimeHeaders)) output.Append(CRuntimeFiles.ReadForMerging(header)).Append('\n');

		// system headers named by NativeExtern attributes; the runtime headers they name are merged above
		foreach (string header in units.SelectMany(unit => unit.AllNativeHeaders).Distinct().Order(StringComparer.Ordinal))
		{
			if (!runtimeFiles.ContainsKey(header)) output.Append(CEmitState.IncludeDirective(header)).Append('\n');
		}

		Section(output, "Type names");
		foreach (var unit in units) output.Append(unit.ForwardDeclaration);

		Section(output, "Types");
		var emitted = new HashSet<CUnit>();
		foreach (var unit in units) AppendStructs(output, unit, emitted);

		Section(output, "Declarations");
		foreach (var unit in units)
		{
			if (unit.Declarations.Length != 0) output.Append(unit.Declarations).Append('\n');
		}

		Section(output, "Code");
		foreach (var unit in units)
		{
			if (unit.Code.Length != 0) output.Append(unit.Code).Append('\n');
		}

		Section(output, "IL2X runtime: implementation");
		foreach (string source in runtimeFiles.Keys.Where(file => file.EndsWith(".c", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
		{
			output.Append(CRuntimeFiles.ReadForMerging(source)).Append('\n');
		}

		files.Add(CNames.Sanitize(state.Program.Name) + ".c", output.ToString());
	}

	private static void Section(StringBuilder output, string title)
	{
		output.Append("\n/* ==== ").Append(title).Append(" ==== */\n\n");
	}

	/// <summary>Appends the structs of a unit after the structs they embed.</summary>
	private void AppendStructs(StringBuilder output, CUnit unit, HashSet<CUnit> emitted)
	{
		if (!emitted.Add(unit)) return;
		foreach (var dependency in unit.StructDependencies)
		{
			if (unitsByType.TryGetValue(RootType(dependency), out var dependencyUnit)) AppendStructs(output, dependencyUnit, emitted);
		}
		if (unit.Structs.Length != 0) output.Append(unit.Structs).Append('\n');
	}

	/// <summary>
	/// The program is built with the thread safe runtime (IL2X_THREADS): it can reach Thread.Start
	/// (il2x_thread_start), matching CoreLib; CurrentThread / Sleep alone do not count. Also err towards on if
	/// emit pulled in il2x_thread.h (a start call was generated) even when the early scan missed it.
	/// </summary>
	private bool BuiltWithThreads => CEmitState.ProgramCanStartThreads(state.Program)
		|| units.Any(unit => unit.NativeHeaders.Contains(CRuntimeFiles.ThreadHeader));

	/// <summary>
	/// Adds the runtime files the program needs: the core runtime, the selected GC backend, and the files behind
	/// runtime headers named by NativeExtern attributes (a header NAME.h brings NAME.c along when it exists).
	/// </summary>
	private void AddRuntimeFiles(Dictionary<string, string> files)
	{
		var needed = new List<string>
		{
			CRuntimeFiles.PlatformHeader, CRuntimeFiles.GCHeader, CRuntimeFiles.RuntimeHeader, CRuntimeFiles.RuntimeSource,
			CRuntimeFiles.GCSource(target.GarbageCollector)
		};
		if (target.GarbageCollector == CGarbageCollector.Portable) needed.Add(CRuntimeFiles.PortableGCHeader);
		if (target.ThreadEmulation)
		{
			needed.Add(CRuntimeFiles.ResumableHeader);
			needed.Add(CRuntimeFiles.ResumableSource);
		}

		var headers = units.SelectMany(unit => unit.AllNativeHeaders).Distinct().ToList();

		// Native code that started a thread and called the program on it can say when that thread ends
		// (il2x_thread_detach). Native code that is linked into the program may refer to that function
		// whether the program can be called or not.
		if (!headers.Contains(CRuntimeFiles.NativeThreadHeader)
			&& (target.NativeLibraries.Count != 0 || target.AdditionalSourceFiles.Count != 0 || target.Libraries.Count != 0
				|| state.Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C)?.Name == CRuntimeFiles.CallbackEnterNativeName)))
		{
			headers.Add(CRuntimeFiles.NativeThreadHeader);
		}

		foreach (string header in headers)
		{
			if (!CRuntimeFiles.Exists(header)) continue;
			needed.Add(header);
			string source = Path.ChangeExtension(header, ".c");
			if (CRuntimeFiles.Exists(source)) needed.Add(source);
		}

		// A runtime file can include headers of other parts of the runtime for their types (the network
		// interfaces use the address of the sockets). Those headers come along; the code behind them only
		// when the program itself uses it.
		// PortableGC's header is listed from il2x_runtime.h behind #if IL2X_PORTABLE_GC; RuntimeIncludes is
		// textual and would pull it into every GC. Keep it opt-in so boehm/none single-file does not see the
		// il2x_gc_safepoint() macro (which breaks void il2x_gc_safepoint(void) stubs).
		for (int i = 0; i < needed.Count; i++)
		{
			foreach (string included in CRuntimeFiles.RuntimeIncludes(needed[i]))
			{
				if (included == CRuntimeFiles.PortableGCHeader
					&& target.GarbageCollector != CGarbageCollector.Portable)
				{
					continue;
				}
				// The header of threads is named behind #if IL2X_THREADS (il2x_finalizer.c) and is no part of a
				// program that is built without threads: it refuses to be compiled there, which the one file
				// of the single file layout, where every header of the program is written out, then did.
				if (included == CRuntimeFiles.ThreadHeader && !BuiltWithThreads) continue;
				if (!needed.Contains(included) && CRuntimeFiles.Exists(included)) needed.Add(included);
			}
		}

		foreach (string file in needed.Distinct()) files[file] = CRuntimeFiles.Read(file);

		// a host of a dynamic library with exported methods calls il2x_thread_detach, which is marked where it is defined
		string nativeThreadSource = Path.ChangeExtension(CRuntimeFiles.NativeThreadHeader, ".c");
		if (ShowsThreadDetach && files.TryGetValue(nativeThreadSource, out string? nativeThreads)) files[nativeThreadSource] = ThreadDetachMarks + nativeThreads;
	}

	// ---- build ----

	private CBuildRequest CreateBuildRequest(EmitContext context, string sourceDirectory, IEnumerable<string> files, out string? buildProblem)
	{
		buildProblem = null;
		var request = new CBuildRequest
		{
			Name = CNames.Sanitize(state.Program.Name),
			ObjectDirectory = Path.Combine(context.OutputDirectory, "obj"),
			OutputDirectory = Path.Combine(context.OutputDirectory, "bin"),
			Configuration = target.Configuration,
			Simd = context.Simd,
			CStandard = target.Platform.CStandard,
			OptimizationLevel = target.OptimizationLevel,
			Output = target.Output
		};

		request.Sources.AddRange(files.Where(file => file.EndsWith(".c", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(file => Path.Combine(sourceDirectory, file)));
		request.Sources.AddRange(target.AdditionalSourceFiles.Select(Path.GetFullPath));
		request.IncludeDirectories.Add(sourceDirectory);
		request.IncludeDirectories.AddRange(target.IncludeDirectories.Select(Path.GetFullPath));
		request.Defines.AddRange(target.Defines);
		request.Libraries.AddRange(target.Libraries);
		foreach (string library in target.NativeLibraries.Select(Path.GetFullPath))
		{
			// the linker would name the file too, among the messages for every function the library was to define
			if (!File.Exists(library)) buildProblem ??= $"The native library was not found: {library}";
			request.Libraries.Add(library);
		}
		foreach (string define in target.Platform.DefinesFor(target.Architecture))
		{
			if (!request.Defines.Contains(define)) request.Defines.Add(define);
		}
		string archDefine = target.Architecture switch
		{
			TargetArchitecture.X64 => "IL2X_TARGET_ARCH_X64",
			TargetArchitecture.X86 => "IL2X_TARGET_ARCH_X86",
			TargetArchitecture.Arm64 => "IL2X_TARGET_ARCH_ARM64",
			TargetArchitecture.Arm => "IL2X_TARGET_ARCH_ARM",
			TargetArchitecture.RiscV64 => "IL2X_TARGET_ARCH_RISCV64",
			_ => ""
		};
		if (archDefine.Length != 0 && !request.Defines.Contains(archDefine))
			request.Defines.Add(archDefine);

		bool threads = BuiltWithThreads;
		if (threads)
		{
			request.Threads = true;
			if (!request.Defines.Contains(CRuntimeFiles.ThreadsDefine)) request.Defines.Add(CRuntimeFiles.ThreadsDefine);
		}
		if (state.Program.UsedTypes.Any(HasThreadStatics)) request.Defines.Add(CRuntimeFiles.ThreadStaticsDefine);
		if (state.Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C) is { } native && CRuntimeFiles.IsWeakSlotFunction(native.Name)))
		{
			request.Defines.Add(CRuntimeFiles.WeakReferencesDefine);
		}
		if (state.Program.FinalizerStarter != null
			|| state.Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C) is { } native && CRuntimeFiles.IsFinalizerFunction(native.Name)))
		{
			request.Defines.Add(CRuntimeFiles.FinalizersDefine);
		}
		if (state.Program.DynamicCastStarter != null) request.Defines.Add(CRuntimeFiles.DynamicCastsDefine);

		// Asm.js: any threaded build uses emulation (no -pthread). Primary gate is reachable Thread.Start;
		// ThreadHeader from emit is the err-towards-on safety net (same as threads above).
		if (threads && target.Compiler == CCompiler.AsmJs)
			target.ThreadEmulation = true;
		request.ThreadEmulation = target.ThreadEmulation;
		if (target.SetjmpPerCall) request.Defines.Add(CRuntimeFiles.SetjmpPerCallDefine);

		if (target.GarbageCollector == CGarbageCollector.Portable)
		{
			request.Defines.Add("IL2X_PORTABLE_GC");
			if (target.GcStress) request.Defines.Add("IL2X_GC_STRESS");
			if (target.UnsafePerThreadGc) request.Defines.Add("IL2X_GC_UNSAFE_PER_THREAD");
			if (target.PortableGcRooting == PortableGcRootingMode.Conservative)
				request.Defines.Add("IL2X_GC_CONSERVATIVE");
		}

		if (target.GarbageCollector == CGarbageCollector.Boehm)
		{
			string? thirdParty = FindThirdPartyDirectory(context.Compiler.ThirdPartyDirectory);
			string collector = thirdParty != null ? Path.Combine(thirdParty, "bdwgc") : "";
			if (thirdParty == null || !File.Exists(Path.Combine(collector, "extra", "gc.c")))
			{
				buildProblem = "The Boehm GC sources were not found (3rdParty/bdwgc). Run 'git submodule update --init', "
					+ "pass the 3rdParty directory explicitly, or select another garbage collector.";
				return request;
			}

			// static build; interior pointers are needed for references into objects and arrays.
			// NO_EXECUTE_PERMISSION: the memory of the collector is asked for as memory to read and write. Without
			// it the collector asks for memory that can also be executed (os_dep.c), which no program of IL2X
			// needs, since nothing of one is code made at run time, and which macOS on ARM64 refuses: the
			// collector then ends the program at its first allocation ("Cannot allocate executable pages").
			// The collector's own build files (configure, CMake) define it too.
			var sources = new CThirdPartySources { Name = "bdwgc" };
			sources.Sources.Add(Path.Combine(collector, "extra", "gc.c"));
			sources.IncludeDirectories.Add(Path.Combine(collector, "include"));
			sources.Defines.AddRange(["GC_NOT_DLL", "ALL_INTERIOR_POINTERS", "DONT_USE_USER32_DLL", "NO_DEBUGGING", "NO_EXECUTE_PERMISSION"]);

			// A library runs on the thread of its host that calls IL2X_Main. Built without threads, the collector
			// takes the stack of the first thread of the process for the stack of the program on Linux, and with
			// this option of its own the stack of the thread that starts it. An executable is started on the
			// first thread and is built as before.
			if (target.IsLibrary && target.Platform.IsLinux) sources.Defines.Add("USE_GET_STACKBASE_FOR_MAIN");

			// with threads: the collector stops all threads to collect, and every thread allocates from lists of its own.
			// Boehm is allow-listed for desktop PC only (Windows/macOS/Linux); hosted targets never reach here.
			if (threads)
			{
				sources.Defines.AddRange(["GC_THREADS", "THREAD_LOCAL_ALLOC"]);
				if (!OperatingSystem.IsWindows()) sources.Defines.Add("_REENTRANT");
				sources.Threads = true;

				// The collector needs atomic operations for that. Clang and GCC have them built in; for other
				// compilers they come from libatomic_ops, of which only the headers are used.
				sources.CompilerDefines[CCompiler.Clang] = ["GC_BUILTIN_ATOMIC"];
				sources.CompilerDefines[CCompiler.Gcc] = ["GC_BUILTIN_ATOMIC"];

				string atomicOps = Path.Combine(thirdParty, "libatomic_ops", "src");
				if (File.Exists(Path.Combine(atomicOps, "atomic_ops.h")))
				{
					sources.CompilerIncludeDirectories[CCompiler.Msvc] = [atomicOps];
				}
				else if (target.Compiler == CCompiler.Msvc || target.IdeProjects.Contains(CIdeProject.VisualStudio))
				{
					buildProblem = "The program starts threads, for which the Boehm GC needs libatomic_ops when it is built with MSVC, "
						+ "and its sources were not found (3rdParty/libatomic_ops). Run 'git submodule update --init', "
						+ "build with Clang, or select another garbage collector.";
					return request;
				}
			}
			sources.PublicIncludeDirectories.Add(Path.Combine(collector, "include"));
			request.ThirdParty.Add(sources);
			request.Defines.Add("GC_NOT_DLL");
		}
		return request;
	}

	/// <summary>Finds the 3rdParty directory: as given, or next to / above the compiler and the current directory.</summary>
	private static string? FindThirdPartyDirectory(string? configured)
	{
		if (configured != null) return Directory.Exists(configured) ? Path.GetFullPath(configured) : null;

		foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
		{
			for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
			{
				string candidate = Path.Combine(directory.FullName, "3rdParty");
				if (Directory.Exists(Path.Combine(candidate, "bdwgc"))) return candidate;
			}
		}
		return null;
	}
}

internal static class CBuildRequestExtensions
{
	/// <summary>Copies the inputs of a build (not its output locations) from another request.</summary>
	public static CBuildRequest CopyFrom(this CBuildRequest request, CBuildRequest other)
	{
		request.Sources.AddRange(other.Sources);
		request.ThirdParty.AddRange(other.ThirdParty);
		request.IncludeDirectories.AddRange(other.IncludeDirectories);
		request.Defines.AddRange(other.Defines);
		request.Libraries.AddRange(other.Libraries);
		request.DataFiles.AddRange(other.DataFiles);
		request.Threads = other.Threads;
		request.ThreadEmulation = other.ThreadEmulation;
		return request;
	}
}
