using System.Globalization;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

// The tables of the runtime a program has when it asks at run time what only the compiler knows: its
// assemblies and their resources, the methods and members of its reflectable types, the types it finds by
// a name, an element type or a signature. Each is a module of constants with the content the C emitter
// writes for the same program (CEmitter.GenerateAssemblies and the functions behind it); the runtime that
// reads them is the same C. The rows are structs of the runtime, written member by member, and the layout
// check of the program holds the runtime to every one of them (LlvmRuntime.CheckStruct).
public sealed partial class LlvmEmitter
{
	private const string AssembliesModuleName = "il2x_assemblies";
	private const string MethodsModuleName = "il2x_methods";
	private const string MembersModuleName = "il2x_members";
	private const string ArrayTypesModuleName = "il2x_arraytypes";
	private const string TypeNamesModuleName = "il2x_typenames";
	private const string DelegateTypesModuleName = "il2x_delegatetypes";
	private const string ComDetailsModuleName = "il2x_comdetails";
	private const string DataDirectoryName = "data";

	/// <summary>il2x_method of il2x_method.h.</summary>
	private const string MethodType = "{ ptr, ptr, ptr, ptr, i32, i32, ptr, ptr, ptr, ptr, ptr }";

	/// <summary>il2x_property of il2x_member.h and il2x_event of il2x_memberevent.h: a name and two rows of the method table.</summary>
	private const string AccessorsType = "{ ptr, i32, i32 }";

	/// <summary>il2x_members of il2x_member.h.</summary>
	private const string MembersType = "{ ptr, ptr, ptr, i32, i32, i32, ptr, ptr }";

	/// <summary>il2x_events of il2x_memberevent.h.</summary>
	private const string EventsType = "{ i32, ptr }";

	/// <summary>il2x_generic of il2x_generic.h.</summary>
	private const string GenericType = "{ ptr, ptr, ptr }";

	/// <summary>il2x_generic_method of il2x_genericmethod.h.</summary>
	private const string GenericMethodType = "{ i32, i32, ptr }";

	/// <summary>il2x_delegate_type of il2x_delegate.h.</summary>
	private const string DelegateTypeType = "{ ptr, ptr, i32, ptr }";

	/// <summary>il2x_resource of il2x_assembly.h.</summary>
	private const string ResourceType = "{ ptr, ptr, i64, ptr }";

	/// <summary>il2x_assembly of il2x_assembly.h.</summary>
	private const string AssemblyType = "{ ptr, ptr, ptr, i32, ptr, i32, ptr }";

	/// <summary>il2x_com_details of il2x_com_details.h.</summary>
	private const string ComDetailsType = "{ ptr, i32, ptr }";

	/// <summary>Characters that cannot be part of a file name on one of the supported systems.</summary>
	private const string InvalidFileNameCharacters = "\\/:*?\"<>|";

	/// <summary>The manifest resources that are files next to the executable: where each goes from there, and its content.</summary>
	private readonly List<(string RelativePath, byte[] Data)> dataFiles = [];

	/// <summary>Of the reflectable types with methods in the table of il2x_method.h: their first row and how many rows they have.</summary>
	private readonly Dictionary<ResolvedType, (int First, int Count)> memberMethodRows = [];

	/// <summary>The rows of the methods and constructors of the reflectable types in the table of il2x_method.h.</summary>
	private readonly Dictionary<ResolvedMethod, int> memberMethodRow = [];

	private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

	/// <summary>The tables of the program, in the order the C emitter writes them: the table of members names rows of the table of methods.</summary>
	private void GenerateTables()
	{
		if (state.FindsArrayTypes) GenerateTypeList(ArrayTypesModuleName, "il2x_arraytype.h", "il2x_array_type_table", "il2x_array_type_count", type => type.IsArray);
		if (state.FindsTypesByName) GenerateTypeList(TypeNamesModuleName, "il2x_typename.h", "il2x_named_type_table", "il2x_named_type_count", type => !type.IsPointerLike);
		if (state.BindsDelegates || state.ReadsDelegateTable) GenerateDelegateTypes();
		if (state.UsesAssemblies) GenerateAssemblies();
		if (state.DescribesMethods || state.ReflectsMethods || state.ReadsMethodTable || state.ReadsGenericMethodTable) GenerateMethods();
		if (state.ReflectsMembers || state.ReadsMemberTable || state.ReflectsEvents) GenerateMembers();
		if (state.FindsComDetails) GenerateComDetails();
	}

	/// <summary>
	/// A table the runtime reads under a name of its headers, and the number of its rows. C has no arrays
	/// without elements and the headers declare arrays, so a table without rows has one that is never read.
	/// </summary>
	private static void AppendTable(LlvmModule module, string name, string rowType, List<string> rows, string? countName)
	{
		int count = rows.Count;
		module.Define(name);
		module.Globals.Append('@').Append(name).Append(" = constant [").Append(Number(Math.Max(count, 1))).Append(" x ").Append(rowType).Append("] ");
		if (count == 0) module.Globals.Append("zeroinitializer");
		else module.Globals.Append("[\n  ").Append(string.Join(",\n  ", rows.Select(row => rowType + " " + row))).Append("\n]");
		module.Globals.Append(", align 8\n");
		if (countName != null) AppendNumber(module, countName, count);
	}

	/// <summary>A number the runtime reads under a name of its headers (il2x_u32).</summary>
	private static void AppendNumber(LlvmModule module, string name, int value)
	{
		module.Define(name);
		module.Globals.Append('@').Append(name).Append(" = constant i32 ").Append(Number(value)).Append(", align 4\n");
	}

	/// <summary>A list only its module reads, as the value of a member of a row; null for an empty one.</summary>
	private static string AppendList(LlvmModule module, string name, string elementType, IReadOnlyList<string> values, int alignment, string? comment = null)
	{
		if (values.Count == 0) return "null";
		if (comment != null) module.Globals.Append("; ").Append(comment.ReplaceLineEndings(" ")).Append('\n');
		module.Globals.Append('@').Append(name).Append(" = internal constant [").Append(Number(values.Count)).Append(" x ").Append(elementType).Append("] [")
			.Append(string.Join(", ", values.Select(value => elementType + " " + value))).Append("], align ").Append(Number(alignment)).Append('\n');
		return "@" + name;
	}

	/// <summary>
	/// A table of types and their number: the array types of a program that finds them by their element type
	/// (il2x_arraytype.h), every type of a program that finds types by a name (il2x_typename.h). The tables
	/// add no descriptions: a type is in them when the program describes it anyway.
	/// </summary>
	private void GenerateTypeList(string moduleName, string header, string tableName, string countName, Func<ResolvedType, bool> listed)
	{
		var module = new LlvmModule(moduleName);
		var rows = state.Program.UsedTypes.Where(type => type.RequiresRuntimeType && listed(type)).Select(type => state.TypeInfo(module, type)).ToList();
		state.Runtime.UseHeader(header);
		AppendTable(module, tableName, "ptr", rows, countName);
		modules.Add(module);
	}

	/// <summary>
	/// The table of il2x_delegate.h, in a program that makes delegates of delegate types it only knows at run
	/// time: a row for each delegate type that has a runtime description, with the types its Invoke method
	/// returns and takes. A type without a description (by reference, pointers) is null, and nothing matches it.
	/// </summary>
	private void GenerateDelegateTypes()
	{
		var module = new LlvmModule(DelegateTypesModuleName);
		var rows = new List<string>();
		if (state.BindsDelegates)
		{
			foreach (var type in state.Program.UsedTypes)
			{
				if (!type.IsDelegate || !type.RequiresRuntimeType || !type.IsConstructed || type.IsGenericDefinition) continue;
				if (type.FindMethod("Invoke") is not { } invoke) continue;

				string parameters = AppendList(module, "il2x_delegate_type_" + Number(rows.Count) + "_parameters", "ptr",
					invoke.ParameterTypes.Select(parameter => state.TypeInfoOrNull(module, parameter)).ToList(), 8);
				rows.Add("{ ptr " + state.TypeInfo(module, type) + ", ptr " + state.TypeInfoOrNull(module, invoke.ReturnType) + ", i32 "
					+ Number(invoke.ParameterTypes.Count) + ", ptr " + parameters + " }");
			}
		}

		state.Runtime.CheckStruct("il2x_delegate.h", "il2x_delegate_type", 32, ("type", 0), ("returnType", 8), ("parameterCount", 16), ("parameterTypes", 24));
		AppendTable(module, "il2x_delegate_types", DelegateTypeType, rows, "il2x_delegate_type_count");
		modules.Add(module);
	}

	/// <summary>
	/// The tables of il2x_assembly.h: the name of every assembly of the program and, in programs that read
	/// manifest resources, the resources. A resource up to the size limit of the target is a constant of the
	/// module; a larger one becomes a file next to the executable (see LlvmTargetDescription.MaxEmbeddedResourceSize).
	/// </summary>
	private void GenerateAssemblies()
	{
		var module = new LlvmModule(AssembliesModuleName);
		var globals = module.Globals;
		var assemblies = state.Assemblies;
		string programName = LlvmNames.Sanitize(state.Program.Name);
		var usedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var rows = new List<string>();
		int resourceId = 0;

		for (int i = 0; i != assemblies.Count; ++i)
		{
			var assembly = assemblies[i];
			var resources = state.UsesResources
				? assembly.Modules.SelectMany(part => part.Resources).OfType<Mono.Cecil.EmbeddedResource>().ToList()
				: [];

			var resourceRows = new List<string>();
			foreach (var resource in resources)
			{
				byte[] data = resource.GetResourceData();
				string dataReference = "null", fileReference = "null";
				if (target.MaxEmbeddedResourceSize < 0 || data.LongLength <= target.MaxEmbeddedResourceSize)
				{
					// an embedded resource has data, also when it is empty: one byte that is never read
					dataReference = "@il2x_resource_" + Number(resourceId++);
					globals.Append("; manifest resource ").Append(resource.Name.ReplaceLineEndings(" ")).Append(" of ").Append(assembly.Name.Name.ReplaceLineEndings(" ")).Append('\n');
					globals.Append(dataReference).Append(" = internal constant ").Append(LlvmMethodEmitter.ByteArray(data.Length != 0 ? data : [0])).Append(", align 1\n");
				}
				else
				{
					// '/' separates directories on every platform; the file is named like the resource where a file can be
					string fileName = new string(resource.Name.Select(character => character < 0x20 || InvalidFileNameCharacters.Contains(character) ? '_' : character).ToArray());
					string directory = programName + ".resources/" + assembly.Name.Name + "/";
					string relativePath = directory + fileName;
					for (int n = 1; !usedFiles.Add(relativePath); ++n) relativePath = directory + Number(n) + "_" + fileName;
					dataFiles.Add((relativePath, data));
					fileReference = LlvmTypeEmitter.Text(module, relativePath);
				}
				resourceRows.Add("{ ptr " + LlvmTypeEmitter.Text(module, resource.Name) + ", ptr " + dataReference + ", i64 " + Number(data.LongLength) + ", ptr " + fileReference + " }");
			}
			string resourceTable = AppendList(module, "il2x_assembly_" + Number(i) + "_resources", ResourceType, resourceRows, 8, assembly.Name.Name);

			// the types of the assembly, for programs that list them (Assembly.GetTypes)
			var typeRows = state.Program.ListedTypes.TryGetValue(assembly, out var listed)
				? listed.Where(type => type.RequiresRuntimeType).Select(type => state.TypeInfo(module, type)).ToList()
				: [];
			string typeTable = AppendList(module, "il2x_assembly_" + Number(i) + "_types", "ptr", typeRows, 8, assembly.Name.Name);

			rows.Add("{ ptr " + LlvmTypeEmitter.Text(module, assembly.Name.Name) + ", ptr " + LlvmTypeEmitter.Text(module, assembly.Name.FullName) + ", ptr "
				+ LlvmTypeEmitter.Text(module, assembly.MainModule.Name) + ", i32 " + Number(resourceRows.Count) + ", ptr " + resourceTable + ", i32 " + Number(typeRows.Count)
				+ ", ptr " + typeTable + " }");
		}

		int entryIndex = 0;
		var entryAssembly = state.Program.EntryPoint.DeclaringType.Definition?.Module?.Assembly;
		for (int i = 0; i != assemblies.Count; ++i)
		{
			if (assemblies[i] == entryAssembly) entryIndex = i;
		}

		state.Runtime.CheckStruct(LlvmRuntimeFiles.AssemblyHeader, "il2x_resource", 32, ("name", 0), ("data", 8), ("size", 16), ("file", 24));
		state.Runtime.CheckStruct(LlvmRuntimeFiles.AssemblyHeader, "il2x_assembly", 56,
			("name", 0), ("fullName", 8), ("moduleName", 16), ("resourceCount", 24), ("resources", 32), ("typeCount", 40), ("types", 48));
		AppendTable(module, "il2x_assemblies", AssemblyType, rows, "il2x_assembly_count");
		AppendNumber(module, "il2x_assembly_entry_index", entryIndex);
		modules.Add(module);
	}

	/// <summary>
	/// The table of il2x_method.h: the methods delegates are made of and the methods and constructors of the
	/// reflectable types, with the names and types of their parameters and the generated functions that call
	/// them and create their attributes (see MethodDescriptionGenerator). Only programs that ask a delegate
	/// for its method or a type for its methods have it.
	///
	/// In a program that also makes instantiations of generic methods at run time the reflectable types list
	/// their generic methods as well. The instantiations of those that are part of the program follow the
	/// rows of the types, and the table of il2x_genericmethod.h names the generic method and the type
	/// arguments of each.
	/// </summary>
	private void GenerateMethods()
	{
		const uint Static = 0x1, Public = 0x2, Constructor = 0x4, Member = 0x8, GenericDefinition = 0x10, Generic = 0x20;

		var module = new LlvmModule(MethodsModuleName);
		bool withNames = !target.StripTypeNames;
		bool withGenerics = state.ReflectsMethods && state.MakesGenericMethods;
		var rows = new List<string>();
		var genericDefinitionRows = new Dictionary<(ResolvedType, Mono.Cecil.MethodDefinition), int>();

		// the members of the reflectable types first: the rows of a type follow each other, and its row of the member table names them
		memberMethodRows.Clear();
		memberMethodRow.Clear();
		if (state.ReflectsMethods)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				int first = rows.Count;
				foreach (var method in type.MemberMethods)
				{
					if (method.IsMember && method.DescriptionInvoker is { IsReachable: true } invoker && LlvmEmitState.HasFunction(invoker)) AppendRow(method, invoker, true);
				}
				if (withGenerics)
				{
					foreach (var described in type.GenericMemberDefinitions)
					{
						genericDefinitionRows.Add((type, described.Definition), rows.Count);
						AppendDefinitionRow(type, described);
					}
				}
				if (rows.Count != first) memberMethodRows.Add(type, (first, rows.Count - first));
			}
		}

		// the instantiations of generic methods: no type lists them, they are found by their generic method and type arguments
		var genericRows = new List<string>();
		if (withGenerics)
		{
			foreach (var type in state.Program.ReflectedTypes)
			{
				if (!type.RequiresRuntimeType) continue;
				foreach (var method in type.GenericMemberMethods)
				{
					if (!method.IsMember || method.DescriptionInvoker is not { IsReachable: true } invoker || !LlvmEmitState.HasFunction(invoker)) continue;
					if (!genericDefinitionRows.TryGetValue((type, method.Definition), out int definitionRow)) continue;
					if (method.GenericArguments.Any(argument => !argument.RequiresRuntimeType)) continue;

					string arguments = AppendList(module, "il2x_method_" + Number(rows.Count) + "_arguments", "ptr",
						method.GenericArguments.Select(argument => state.TypeInfo(module, argument)).ToList(), 8);
					genericRows.Add("{ i32 " + Number(definitionRow) + ", i32 " + Number(rows.Count) + ", ptr " + arguments + " }");
					AppendRow(method, invoker, true);
				}
			}
		}

		if (state.DescribesMethods)
		{
			foreach (var method in state.Program.Methods)
			{
				if (!method.IsDescribed || method.IsMember || method.DescriptionInvoker is not { IsReachable: true } invoker) continue;
				if (!LlvmEmitState.HasFunction(method) || !LlvmEmitState.HasFunction(invoker)) continue;
				AppendRow(method, invoker, false);
			}
		}

		void AppendRow(ResolvedMethod method, ResolvedMethod invoker, bool member)
		{
			bool generic = method.GenericArguments.Count != 0;
			uint flags = (method.IsStatic ? Static : 0) | (method.Definition.IsPublic ? Public : 0);
			if (member)
			{
				// the attributes of the metadata in the upper half
				flags |= (method.IsConstructor ? Constructor : 0) | Member | MetadataAttributes(method.Definition);
				if (generic) flags |= Generic | TypeParameterCount(method.GenericArguments.Count);
			}

			// A delegate of a method of a value type holds the entry that takes the boxed value; a method no
			// delegate is made of has no such entry. A delegate does not tell that it is made of an
			// instantiation of a generic method.
			string function;
			if (generic) function = "null";
			else if (method.NeedsUnboxingEntry) function = state.UnboxThunk(module, method);
			else if (!member) function = state.Function(module, method);
			else if (method.IsReachable && LlvmEmitState.HasFunction(method) && (method.IsStatic || !method.DeclaringType.IsValueType)) function = state.Function(module, method);
			else function = "null";

			if (member && !generic) memberMethodRow[method] = rows.Count;
			AppendCells(function, method.Definition, method.DeclaringType, method.ReturnType, method.ParameterTypes, flags,
				index => state.Types.ParameterFlags(method, index), state.Function(module, invoker), state.GeneratedFunction(module, method.DescriptionDetails));
		}

		// a generic method without type arguments: nothing can call it
		void AppendDefinitionRow(ResolvedType type, GenericMemberDefinition described)
		{
			var definition = described.Definition;
			uint flags = (definition.IsStatic ? Static : 0) | (definition.IsPublic ? Public : 0) | Member | GenericDefinition
				| TypeParameterCount(definition.GenericParameters.Count) | MetadataAttributes(definition);
			AppendCells("null", definition, type, described.ReturnType, described.ParameterTypes, flags,
				index => state.Types.ParameterFlags(definition, index, described.ParameterTypes[index] is { IsValueType: false }), "null",
				state.GeneratedFunction(module, described.Details));
		}

		static uint TypeParameterCount(int typeParameters) => (uint)typeParameters << 8; // IL2X_METHOD_ARITY_SHIFT

		static uint MetadataAttributes(Mono.Cecil.MethodDefinition definition) => ((uint)definition.Attributes & 0xFFFF) << 16;

		// a type without a description here is one with a type parameter of a generic method in it
		void AppendCells(string function, Mono.Cecil.MethodDefinition definition, ResolvedType declaringType, ResolvedType? returnType,
			IReadOnlyList<ResolvedType?> signature, uint flags, Func<int, int> parameterFlagsOf, string invoker, string details)
		{
			string prefix = "il2x_method_" + Number(rows.Count);
			string parameterTypes = AppendList(module, prefix + "_types", "ptr", signature.Select(type => state.TypeInfoOrNull(module, type)).ToList(), 8);
			string parameterNames = withNames && signature.Count != 0
				? AppendList(module, prefix + "_names", "ptr", definition.Parameters.Select(parameter => LlvmTypeEmitter.Text(module, parameter.Name)).ToList(), 8)
				: "null";
			string parameterFlags = AppendList(module, prefix + "_flags", "i8", Enumerable.Range(0, signature.Count).Select(index => Number(parameterFlagsOf(index))).ToList(), 1);

			rows.Add("{ ptr " + function + ", ptr " + (withNames ? LlvmTypeEmitter.Text(module, definition.Name) : "null") + ", ptr " + state.TypeInfo(module, declaringType)
				+ ", ptr " + state.TypeInfoOrNull(module, returnType) + ", i32 " + Number(flags) + ", i32 " + Number(signature.Count) + ", ptr " + parameterTypes
				+ ", ptr " + parameterNames + ", ptr " + parameterFlags + ", ptr " + invoker + ", ptr " + details + " }");
		}

		state.Runtime.CheckStruct("il2x_method.h", "il2x_method", 80,
			("function", 0), ("name", 8), ("declaringType", 16), ("returnType", 24), ("flags", 32), ("parameterCount", 36), ("parameterTypes", 40),
			("parameterNames", 48), ("parameterFlags", 56), ("invoker", 64), ("details", 72));
		state.Runtime.Check("il2x_method.h", "method_flags", "IL2X_METHOD_STATIC == 0x1 && IL2X_METHOD_PUBLIC == 0x2 && IL2X_METHOD_CONSTRUCTOR == 0x4 && IL2X_METHOD_MEMBER == 0x8"
			+ " && IL2X_METHOD_GENERIC_DEFINITION == 0x10 && IL2X_METHOD_GENERIC == 0x20 && IL2X_METHOD_ARITY_SHIFT == 8");
		AppendTable(module, "il2x_methods", MethodType, rows, "il2x_method_count");

		if (withGenerics || state.ReadsGenericMethodTable)
		{
			state.Runtime.CheckStruct("il2x_genericmethod.h", "il2x_generic_method", 16, ("definition", 0), ("method", 4), ("arguments", 8));
			AppendTable(module, "il2x_generic_methods", GenericMethodType, genericRows, "il2x_generic_method_count");
		}
		modules.Add(module);
	}

	/// <summary>
	/// The table of il2x_member.h: a row for each reflectable type that keeps its members, with the generated
	/// functions that read and write its fields (see MemberAccessGenerator). Only programs that ask types they
	/// only know at run time for their members have it. A program that asks such types for their events has
	/// the table of il2x_memberevent.h as well, with the same rows.
	/// </summary>
	private void GenerateMembers()
	{
		var module = new LlvmModule(MembersModuleName);
		var rows = new List<string>();
		var eventRows = new List<string>();
		foreach (var type in state.Program.ReflectedTypes)
		{
			if (!type.RequiresRuntimeType) continue;
			memberMethodRows.TryGetValue(type, out var methods);
			string prefix = "il2x_members_" + Number(rows.Count);

			// the properties the type declares: each names its accessors among the methods
			var properties = new List<string>();
			if (state.ReflectsProperties && methods.Count != 0 && type.Definition is { HasProperties: true } definition)
			{
				foreach (var property in definition.Properties) properties.Add(Accessors(property.Name, property.GetMethod, property.SetMethod));
			}
			string propertyTable = AppendList(module, prefix + "_properties", AccessorsType, properties, 8, type.FullName);

			// the events the type declares: each names the methods that add and remove handlers
			if (state.ReflectsEvents)
			{
				var events = new List<string>();
				if (methods.Count != 0 && type.Definition is { HasEvents: true } withEvents)
				{
					foreach (var declared in withEvents.Events) events.Add(Accessors(declared.Name, declared.AddMethod, declared.RemoveMethod));
				}
				eventRows.Add("{ i32 " + Number(events.Count) + ", ptr " + AppendList(module, prefix + "_events", AccessorsType, events, 8, type.FullName) + " }");
			}

			rows.Add("{ ptr " + state.TypeInfo(module, type) + ", ptr " + state.GeneratedFunction(module, type.FieldGetter) + ", ptr " + state.GeneratedFunction(module, type.FieldSetter)
				+ ", i32 " + Number(methods.First) + ", i32 " + Number(methods.Count) + ", i32 " + Number(properties.Count) + ", ptr " + propertyTable + ", ptr "
				+ (state.ReflectsAttributes ? state.GeneratedFunction(module, type.AttributeFactory) : "null") + " }");

			// a name and the rows of two methods of the type in the table of il2x_method.h; -1 for one that is not described
			string Accessors(string name, Mono.Cecil.MethodDefinition? first, Mono.Cecil.MethodDefinition? second)
			{
				int Row(Mono.Cecil.MethodDefinition? accessor) => accessor != null && memberMethodRow.TryGetValue(type.GetMethod(accessor), out int row) ? row : -1;
				return "{ ptr " + (target.StripTypeNames ? "null" : LlvmTypeEmitter.Text(module, name)) + ", i32 " + Number(Row(first)) + ", i32 " + Number(Row(second)) + " }";
			}
		}

		state.Runtime.CheckStruct("il2x_member.h", "il2x_property", 16, ("name", 0), ("getter", 8), ("setter", 12));
		state.Runtime.CheckStruct("il2x_member.h", "il2x_members", 56,
			("type", 0), ("fieldGetter", 8), ("fieldSetter", 16), ("firstMethod", 24), ("methodCount", 28), ("propertyCount", 32), ("properties", 40), ("attributes", 48));
		AppendTable(module, "il2x_member_table", MembersType, rows, "il2x_member_count");
		if (state.ReflectsEvents)
		{
			state.Runtime.CheckStruct("il2x_memberevent.h", "il2x_event", 16, ("name", 0), ("adder", 8), ("remover", 12));
			state.Runtime.CheckStruct("il2x_memberevent.h", "il2x_events", 16, ("count", 0), ("events", 8));
			AppendTable(module, "il2x_member_events", EventsType, eventRows, null);
		}
		modules.Add(module);
	}

	/// <summary>
	/// The table of il2x_generic.h, in a program that asks types what generic type they were made of: a row
	/// for each instantiation of a generic type that has a runtime description. It is part of the module of
	/// the generic types without type arguments, which its rows name.
	/// </summary>
	private void GenerateGenericTable(LlvmModule module)
	{
		var rows = new List<string>();
		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.RequiresRuntimeType || type.Definition == null || type.GenericArguments.Count == 0 || type.IsArray) continue;
			var definition = state.Types.GetGenericDefinitionType(type.Definition);
			if (!definition.RequiresRuntimeType) continue;

			string arguments = AppendList(module, "il2x_generic_" + Number(rows.Count) + "_arguments", "ptr",
				type.GenericArguments.Select(argument => state.TypeInfoOrNull(module, argument)).ToList(), 8, type.FullName);
			rows.Add("{ ptr " + state.TypeInfo(module, type) + ", ptr " + state.TypeInfo(module, definition) + ", ptr " + arguments + " }");
		}

		state.Runtime.CheckStruct("il2x_generic.h", "il2x_generic", 24, ("type", 0), ("definition", 8), ("arguments", 16));
		AppendTable(module, "il2x_generic_table", GenericType, rows, "il2x_generic_count");
	}

	/// <summary>
	/// The table of il2x_com_details.h, in a program that asks for what the .NET SDK wrote for a COM interface
	/// or COM class it only knows at run time: a row for each type that has a runtime description and the
	/// attribute that names it, with the generated function that creates the attribute.
	/// </summary>
	private void GenerateComDetails()
	{
		var module = new LlvmModule(ComDetailsModuleName);
		var rows = new List<string>();
		foreach (var type in state.Program.UsedTypes)
		{
			if (!type.RequiresRuntimeType || type.ComDetailsFactory == null) continue;
			string factory = state.GeneratedFunction(module, type.ComDetailsFactory);
			if (factory == "null") continue;
			rows.Add("{ ptr " + state.TypeInfo(module, type) + ", i32 " + Number(type.ComDetailsKind) + ", ptr " + factory + " }");
		}

		state.Runtime.CheckStruct("il2x_com_details.h", "il2x_com_details", 24, ("type", 0), ("kind", 8), ("factory", 16));
		AppendTable(module, "il2x_com_details_table", ComDetailsType, rows, "il2x_com_details_count");
		modules.Add(module);
	}

	/// <summary>Writes the files the program reads at run time into the output directory, where a build finds them; returns where each goes next to the executable.</summary>
	private List<(string Source, string RelativePath)> WriteDataFiles(string outputDirectory, EmitResult result)
	{
		string dataDirectory = Path.Combine(outputDirectory, DataDirectoryName);
		if (Directory.Exists(dataDirectory)) Directory.Delete(dataDirectory, recursive: true);

		var written = new List<(string Source, string RelativePath)>();
		foreach (var (relativePath, data) in dataFiles)
		{
			string path = Path.Combine(dataDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, data);
			result.GeneratedFiles.Add(Path.GetRelativePath(outputDirectory, path));
			written.Add((path, relativePath));
		}
		return written;
	}

	private static void CopyDataFiles(List<(string Source, string RelativePath)> files, string executableDirectory)
	{
		foreach (var (source, relativePath) in files)
		{
			string destination = Path.Combine(executableDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
			File.Copy(source, destination, overwrite: true);
		}
	}
}
