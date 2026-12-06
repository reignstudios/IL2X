using System.Text;
using IL2X.Core.Emitters.C.Toolchains;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// The C89 emitter. Generates the code of every used type, writes it in the requested layout together with the
/// IL2X runtime, optionally generates IDE projects and builds the result with each requested C compiler.
/// </summary>
public sealed class CEmitter : IEmitter
{
	private const string ArraysUnitName = "il2x_arrays";
	private const string AssembliesUnitName = "il2x_assemblies";
	private const string ResourceUnitPrefix = "il2x_resource_";
	private const string DataDirectoryName = "data";
	private const string MainUnitName = "il2x_main";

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
		var request = CreateBuildRequest(context, sourceDirectory, files.Keys, out string? thirdPartyProblem);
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
		if (target.Compilers.Count == 0) return result;

		if (target.LlvmJit && !target.Compilers.Contains(CCompiler.Clang))
		{
			context.Diagnostics.Warning("The LLVM JIT is an option of Clang, which is not among the compilers to build with: no JIT package is built");
		}

		if (thirdPartyProblem != null)
		{
			context.Diagnostics.Error(thirdPartyProblem);
			result.Success = false;
			return result;
		}

		if (target.Architecture != SimdDescription.HostArchitecture)
		{
			context.Diagnostics.Error($"The C compilers are only driven for the architecture of this machine ({SimdDescription.HostArchitecture}); "
				+ $"code for {target.Architecture} can be generated without naming a compiler and built on the target or from an IDE project");
			result.Success = false;
			return result;
		}

		foreach (var compiler in target.Compilers.Distinct())
		{
			var toolchain = CToolchain.Create(compiler, target);
			if (!toolchain.IsAvailable(out string problem))
			{
				context.Diagnostics.Error($"Cannot build with {toolchain.Name}: {problem}");
				result.Success = false;
				continue;
			}

			var build = toolchain.Build(new CBuildRequest
			{
				Name = request.Name,
				ObjectDirectory = Path.Combine(context.OutputDirectory, "obj", toolchain.Name),
				OutputDirectory = Path.Combine(context.OutputDirectory, "bin", toolchain.Name),
				Configuration = request.Configuration,
				Simd = request.Simd
			}.CopyFrom(request));

			if (build.Success)
			{
				CopyDataFiles(request, Path.GetDirectoryName(build.ExecutablePath!)!);
				result.Executables.Add(new BuiltExecutable(toolchain.Name, build.ExecutablePath!));
				string warnings = build.Output.Trim();
				if (warnings.Length != 0) context.Diagnostics.Warning($"{toolchain.Name} reported:\n{warnings}");
				if (build.Note != null)
				{
					context.Diagnostics.Info(build.Note + (request.DataFiles.Count != 0 ? " The data files of the program in that directory belong to it as well." : ""));
				}
			}
			else
			{
				context.Diagnostics.Error($"Building with {toolchain.Name} failed:\n{build.Output.Trim()}");
				result.Success = false;
			}
		}
		return result;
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

		if (state.UsesAssemblies) GenerateAssemblies();
		units.Add(GenerateMain());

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

			rows.Append("\t{ ").Append(CEmitState.StringLiteral(assembly.Name.Name)).Append(", ").Append(CEmitState.StringLiteral(assembly.Name.FullName)).Append(", ")
				.Append(CEmitState.StringLiteral(assembly.MainModule.Name)).Append(", ").Append(resources.Count.ToString(invariant))
				.Append(", ").Append(resourceTable).Append(i + 1 != assemblies.Count ? " },\n" : " }\n");
		}

		int entryIndex = 0;
		var entryAssembly = state.Program.EntryPoint.DeclaringType.Definition?.Module?.Assembly;
		for (int i = 0; i != assemblies.Count; ++i)
		{
			if (assemblies[i] == entryAssembly) entryIndex = i;
		}

		var unit = new CUnit(AssembliesUnitName);
		unit.NativeHeaders.Add(CRuntimeFiles.AssemblyHeader);
		var output = new StringBuilder();
		if (declarations.Length != 0) output.Append(declarations).Append('\n');
		output.Append(tables);
		output.Append("const il2x_assembly il2x_assemblies[] =\n{\n").Append(rows).Append("};\n\n");
		output.Append("const il2x_u32 il2x_assembly_count = ").Append(assemblies.Count.ToString(invariant)).Append(";\n");
		output.Append("const il2x_u32 il2x_assembly_entry_index = ").Append(entryIndex.ToString(invariant)).Append(";\n");
		unit.Code = output.ToString();
		units.Add(unit);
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

	/// <summary>The C entry point: starts the runtime, registers static fields as GC roots and calls the managed Main.</summary>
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

		code.Append("int main(int argc, char** argv)\n{\n");
		if (returnsValue) code.Append("\til2x_i32 result;\n");
		code.Append("\til2x_runtime_init();\n");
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
				if (!field.IsUsed || !field.FieldType.ContainsReferences) continue;
				string variable = names.StaticField(field);
				code.Append("\til2x_gc_add_roots(&").Append(variable).Append(", &").Append(variable).Append(" + 1);\n");
			}
		}

		// nothing calls into the type of Main first, so its static constructor is triggered here
		var entryType = entryPoint.DeclaringType;
		if (entryType.StaticConstructor is { IsReachable: true } && !entryType.IsBeforeFieldInit)
		{
			code.Append("\tif (!IL2X_STATIC_INIT_DONE(").Append(names.StaticInitFlag(entryType)).Append(")) ").Append(names.StaticInitFunction(entryType)).Append("();\n");
		}

		string arguments = "";
		if (takesArguments)
		{
			arguments = names.Method(program.CreateArguments!) + "((il2x_i32)argc, (il2x_u8**)argv)";
		}
		else
		{
			code.Append("\t(void)argc;\n\t(void)argv;\n");
		}

		code.Append('\t').Append(returnsValue ? "result = " : "").Append(names.Method(entryPoint)).Append('(').Append(arguments).Append(");\n");
		code.Append("\til2x_runtime_shutdown();\n");
		code.Append(returnsValue ? "\treturn (int)result;\n" : "\treturn 0;\n");
		code.Append("}\n");

		names.Uses = null;
		unit.Code = code.ToString();
		return unit;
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

	/// <summary>Default layout: N_decl.h (name of the type), N.h (struct and declarations) and N.c per type.</summary>
	private void WritePerTypeFiles(Dictionary<string, string> files)
	{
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
				AppendIncludes(header, unit.StructDependencies.Select(CompleteHeader), included);

				if (unit.Structs.Length != 0) header.Append('\n').Append(unit.Structs);
				if (unit.Declarations.Length != 0) header.Append('\n').Append(unit.Declarations);
				header.Append("\n#endif\n");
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
	/// Adds the runtime files the program needs: the core runtime, the selected GC backend, and the files behind
	/// runtime headers named by NativeExtern attributes (a header NAME.h brings NAME.c along when it exists).
	/// </summary>
	private void AddRuntimeFiles(Dictionary<string, string> files)
	{
		var needed = new List<string>
		{
			CRuntimeFiles.PlatformHeader, CRuntimeFiles.GCHeader, CRuntimeFiles.RuntimeHeader, CRuntimeFiles.RuntimeSource,
			CRuntimeFiles.GCSource(target.GarbageCollector),

			// Included by GC backends in every build; its content only exists in programs built for the LLVM JIT
			CRuntimeFiles.JitHeader
		};
		if (target.LlvmJit) needed.Add(CRuntimeFiles.JitSource);

		foreach (string header in units.SelectMany(unit => unit.AllNativeHeaders).Distinct())
		{
			if (!CRuntimeFiles.Exists(header)) continue;
			needed.Add(header);
			string source = Path.ChangeExtension(header, ".c");
			if (CRuntimeFiles.Exists(source)) needed.Add(source);
		}

		// A runtime file can include headers of other parts of the runtime for their types (the network
		// interfaces use the address of the sockets). Those headers come along; the code behind them only
		// when the program itself uses it.
		for (int i = 0; i < needed.Count; i++)
		{
			foreach (string included in CRuntimeFiles.RuntimeIncludes(needed[i]))
			{
				if (!needed.Contains(included) && CRuntimeFiles.Exists(included)) needed.Add(included);
			}
		}

		foreach (string file in needed.Distinct()) files[file] = CRuntimeFiles.Read(file);
	}

	// ---- build ----

	private CBuildRequest CreateBuildRequest(EmitContext context, string sourceDirectory, IEnumerable<string> files, out string? thirdPartyProblem)
	{
		thirdPartyProblem = null;
		var request = new CBuildRequest
		{
			Name = CNames.Sanitize(state.Program.Name),
			ObjectDirectory = Path.Combine(context.OutputDirectory, "obj"),
			OutputDirectory = Path.Combine(context.OutputDirectory, "bin"),
			Configuration = target.Configuration,
			Simd = context.Simd
		};

		request.Sources.AddRange(files.Where(file => file.EndsWith(".c", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(file => Path.Combine(sourceDirectory, file)));
		request.Sources.AddRange(target.AdditionalSourceFiles.Select(Path.GetFullPath));
		request.IncludeDirectories.Add(sourceDirectory);
		request.IncludeDirectories.AddRange(target.IncludeDirectories.Select(Path.GetFullPath));
		request.Defines.AddRange(target.Defines);
		request.Libraries.AddRange(target.Libraries);

		// A program that can start threads gets the thread safe variant of the runtime; every other program
		// is built without locks, thread local storage and the thread support of the garbage collector.
		bool threads = units.Any(unit => unit.NativeHeaders.Contains(CRuntimeFiles.ThreadHeader));
		if (threads)
		{
			request.Threads = true;
			if (!request.Defines.Contains(CRuntimeFiles.ThreadsDefine)) request.Defines.Add(CRuntimeFiles.ThreadsDefine);
		}

		if (target.GarbageCollector == CGarbageCollector.Boehm)
		{
			string? thirdParty = FindThirdPartyDirectory(context.Compiler.ThirdPartyDirectory);
			string collector = thirdParty != null ? Path.Combine(thirdParty, "bdwgc") : "";
			if (thirdParty == null || !File.Exists(Path.Combine(collector, "extra", "gc.c")))
			{
				thirdPartyProblem = "The Boehm GC sources were not found (3rdParty/bdwgc). Run 'git submodule update --init', "
					+ "pass the 3rdParty directory explicitly, or select another garbage collector.";
				return request;
			}

			// static build; interior pointers are needed for references into objects and arrays
			var sources = new CThirdPartySources { Name = "bdwgc" };
			sources.Sources.Add(Path.Combine(collector, "extra", "gc.c"));
			sources.IncludeDirectories.Add(Path.Combine(collector, "include"));
			sources.Defines.AddRange(["GC_NOT_DLL", "ALL_INTERIOR_POINTERS", "DONT_USE_USER32_DLL", "NO_DEBUGGING"]);

			// with threads: the collector stops all threads to collect, and every thread allocates from lists of its own
			if (threads)
			{
				sources.Defines.AddRange(["GC_THREADS", "THREAD_LOCAL_ALLOC"]);
				if (!OperatingSystem.IsWindows()) sources.Defines.Add("_REENTRANT");
				sources.Threads = true;

				// The collector keeps the allocation lists of a thread in thread local storage. In the JIT of LLVM
				// variables of that kind are emulated (il2x_jit.c) and cost a function call that takes a lock the
				// first time; the storage functions of the operating system, which the collector can use as well,
				// are faster there and keep it independent of the runtime.
				sources.JitDefines.Add(OperatingSystem.IsWindows() ? "USE_WIN32_SPECIFIC" : "USE_PTHREAD_SPECIFIC");

				// The collector needs atomic operations for that. Clang and GCC have them built in; for other
				// compilers they come from libatomic_ops, of which only the headers are used.
				sources.CompilerDefines[CCompiler.Clang] = ["GC_BUILTIN_ATOMIC"];
				sources.CompilerDefines[CCompiler.Gcc] = ["GC_BUILTIN_ATOMIC"];

				string atomicOps = Path.Combine(thirdParty, "libatomic_ops", "src");
				if (File.Exists(Path.Combine(atomicOps, "atomic_ops.h")))
				{
					sources.CompilerIncludeDirectories[CCompiler.Msvc] = [atomicOps];
				}
				else if (target.Compilers.Contains(CCompiler.Msvc) || target.IdeProjects.Contains(CIdeProject.VisualStudio))
				{
					thirdPartyProblem = "The program starts threads, for which the Boehm GC needs libatomic_ops when it is built with MSVC, "
						+ "and its sources were not found (3rdParty/libatomic_ops). Run 'git submodule update --init', "
						+ "build with Clang or GCC, or select another garbage collector.";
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
		request.Threads = other.Threads;
		return request;
	}
}
