using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>Generates the C code of one type: its struct, runtime type description, static fields and methods.</summary>
internal sealed class CTypeEmitter
{
	private readonly CEmitState state;
	private readonly CNames names;
	private readonly TypeSystemContext types;

	public CTypeEmitter(CEmitState state)
	{
		this.state = state;
		names = state.Names;
		types = state.Types;
	}

	/// <summary>Generates the unit of a type that has metadata (class, struct, enum, interface or primitive).</summary>
	public CUnit Emit(ResolvedType type)
	{
		names.Uses = null;
		string name = names.Type(type);
		var unit = new CUnit(name, type);
		var methods = state.Program.MethodsOf(type);
		var staticFields = type.StaticFields.Where(field => field.IsUsed).ToList();
		var staticConstructor = type.StaticConstructor is { IsReachable: true } constructor ? constructor : null;
		bool hasBoxedForm = type.IsValueType && (type.IsBoxed || type.RequiresRuntimeType);

		// ---- forward declaration ----
		if (CNames.HasDeclaredName(type))
		{
			unit.ForwardDeclaration = type.Kind == ResolvedTypeKind.Enum
				? "typedef " + names.CType(type.ElementType!) + " " + name + ";\n"
				: "typedef struct " + name + " " + name + ";\n";
		}

		// ---- structs ----
		names.Uses = unit.HeaderDependencies;
		var structs = new StringBuilder();
		if (type.Kind == ResolvedTypeKind.Struct || (type.Kind == ResolvedTypeKind.Class && CNames.HasDeclaredName(type)))
		{
			EmitStruct(type, name, unit, structs);
		}
		if (hasBoxedForm)
		{
			structs.Append("\n/* ").Append(Comment(type.FullName)).Append(" as an object on the heap */\n");
			structs.Append("typedef struct ").Append(names.Boxed(type)).Append("\n{\n\til2x_object object;\n\t")
				.Append(names.CType(type)).Append(" value;\n} ").Append(names.Boxed(type)).Append(";\n");
		}
		unit.Structs = structs.ToString();

		// ---- declarations ----
		var declarations = new StringBuilder();
		if (type.RequiresRuntimeType) declarations.Append("extern const il2x_type ").Append(names.TypeInfo(type)).Append(";\n");
		if (type.IsBoxed) declarations.Append("il2x_object* ").Append(names.BoxFunction(type)).Append('(').Append(names.CType(type)).Append(" value);\n");

		// a vector struct that has a native vector type in this SIMD permutation gets its conversion functions
		if (state.NativeVectorKind(type) is { } vectorKind)
		{
			unit.HeaderNativeHeaders.Add(CRuntimeFiles.SimdHeader);
			declarations.Append("IL2X_SIMD_VECTOR_").Append(vectorKind).Append('(').Append(name).Append(")\n");
		}

		foreach (var field in staticFields)
		{
			declarations.Append("extern ").Append(names.CType(field.FieldType)).Append(' ').Append(names.StaticField(field)).Append(";\n");
		}
		if (staticConstructor != null)
		{
			declarations.Append("extern il2x_bool ").Append(names.StaticInitFlag(type)).Append(";\n");
			declarations.Append("void ").Append(names.StaticInitFunction(type)).Append("(void);\n");
		}

		foreach (var method in methods)
		{
			if (CEmitState.HasFunction(method))
			{
				declarations.Append(state.Prototype(method)).Append(";\n");
			}
			else if (!method.IsAbstract && method.GetNativeExtern(NativeTarget.C) == null && method.IntrinsicName == null)
			{
				state.Diagnostics.Error("The method has no body and is not mapped to a C function with [NativeExtern]", method.FullName);
			}
		}
		unit.Declarations = declarations.ToString();

		// ---- code ----
		names.Uses = unit.CodeDependencies;
		state.NativeHeaders = unit.NativeHeaders;
		state.UsesStrings = false;
		var code = new StringBuilder();

		foreach (var field in staticFields)
		{
			code.Append(names.CType(field.FieldType)).Append(' ').Append(names.StaticField(field)).Append(";\n");
		}
		if (staticConstructor != null)
		{
			// Deviation from .NET: a static constructor that throws is not run again and no
			// TypeInitializationException is raised; the original exception propagates.
			// IL2X_STATIC_INIT (il2x_runtime.h) sets the flag and calls the constructor; in programs with
			// threads it also makes other threads wait until the constructor has finished.
			Separate(code);
			code.Append("il2x_bool ").Append(names.StaticInitFlag(type)).Append(";\n\n");
			code.Append("void ").Append(names.StaticInitFunction(type)).Append("(void)\n{\n\tIL2X_STATIC_INIT(")
				.Append(names.StaticInitFlag(type)).Append(", ").Append(names.Method(staticConstructor)).Append(");\n}\n");
		}

		if (type.RequiresRuntimeType)
		{
			Separate(code);
			EmitRuntimeType(type, code);
		}
		if (type.IsBoxed)
		{
			Separate(code);
			code.Append("il2x_object* ").Append(names.BoxFunction(type)).Append('(').Append(names.CType(type)).Append(" value)\n{\n");
			code.Append('\t').Append(names.Boxed(type)).Append("* box = (").Append(names.Boxed(type)).Append("*)il2x_new_object(&")
				.Append(names.TypeInfo(type)).Append(");\n\tbox->value = value;\n\treturn (il2x_object*)box;\n}\n");
		}

		foreach (var method in methods)
		{
			if (!CEmitState.HasFunction(method)) continue;

			var function = new StringBuilder();
			try
			{
				if (method.Body != null) CMethodEmitter.Emit(state, method, function);
				else EmitDelegateMethod(method, function);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message, method.FullName);
				continue;
			}
			Separate(code);
			code.Append(function);
		}

		unit.Code = code.ToString();
		unit.CodeUsesStrings = state.UsesStrings;
		names.Uses = null;
		state.NativeHeaders = null;
		return unit;
	}

	private static void Separate(StringBuilder code)
	{
		if (code.Length != 0) code.Append('\n');
	}

	private static string Comment(string text) => text.Replace("*/", "* /");

	// ---- struct ----

	private void EmitStruct(ResolvedType type, string name, CUnit unit, StringBuilder output)
	{
		// the C# compiler gives structs without fields an explicit size of 1; those are emitted with a placeholder member
		bool emptyStruct = type.Definition is { ClassSize: 1 } && !type.InstanceFields.Any();
		if (type.HasExplicitLayout || (type.Definition is { HasLayoutInfo: true, ClassSize: > 0 } && !emptyStruct))
		{
			state.Diagnostics.Error("Types with explicit layout or explicit size (including fixed size buffers) are not supported yet", type.FullName);
		}

		output.Append("/* ").Append(Comment(type.FullName)).Append(" */\n");
		output.Append("struct ").Append(name).Append("\n{\n");

		bool empty = true;
		if (type.Kind == ResolvedTypeKind.Class)
		{
			// the base class comes first, so a pointer to an object is also a pointer to each of its base classes
			var baseType = type.BaseType!;
			if (!CNames.IsBuiltInClass(baseType)) unit.StructDependencies.Add(baseType);
			output.Append('\t').Append(names.StructName(baseType)).Append(" base;\n");
			empty = false;
		}

		foreach (var field in type.InstanceFields)
		{
			if (field.FieldType.Kind == ResolvedTypeKind.Struct) unit.StructDependencies.Add(field.FieldType);
			output.Append('\t').Append(names.CType(field.FieldType)).Append(' ').Append(names.Field(field)).Append(";\n");
			empty = false;
		}

		// C has no empty structs
		if (empty) output.Append("\til2x_u8 il2x_empty;\n");
		output.Append("};\n");
	}

	// ---- runtime type description ----

	/// <summary>
	/// Emits the il2x_type constant of a type together with its virtual table, interface maps and the thunks
	/// they need. Also used for array types.
	/// </summary>
	public void EmitRuntimeType(ResolvedType type, StringBuilder output)
	{
		string name = names.Type(type);
		var thunks = new List<ResolvedMethod>();
		var tables = new StringBuilder();
		string vtable = "0", interfaces = "0";
		int interfaceCount = 0;

		// only types with instances are ever dispatched on
		if (type.IsConstructed)
		{
			if (type.VTable.Count != 0)
			{
				vtable = name + "__vtable";
				tables.Append("static const il2x_fnptr ").Append(vtable).Append("[] =\n{\n");
				foreach (var slot in type.VTable)
				{
					tables.Append('\t').Append(TableEntry(slot.Implementation, thunks)).Append(", /* ").Append(slot.Index).Append(": ")
						.Append(Comment(slot.Declaration.Name)).Append(" */\n");
				}
				tables.Append("};\n\n");
			}

			var maps = new List<string>();
			foreach (var implemented in type.Interfaces)
			{
				// interfaces nobody casts to or calls through are never looked up
				if (!implemented.RequiresRuntimeType) continue;

				string methods = "0";
				if (implemented.InterfaceMethods.Count != 0)
				{
					methods = name + "__imap_" + maps.Count;
					tables.Append("/* ").Append(Comment(implemented.FullName)).Append(" */\n");
					tables.Append("static const il2x_fnptr ").Append(methods).Append("[] =\n{\n");
					foreach (var interfaceMethod in implemented.InterfaceMethods)
					{
						tables.Append('\t').Append(TableEntry(type.FindInterfaceImplementation(interfaceMethod), thunks)).Append(", /* ")
							.Append(Comment(interfaceMethod.Name)).Append(" */\n");
					}
					tables.Append("};\n\n");
				}
				maps.Add("\t{ &" + names.TypeInfo(implemented) + ", " + methods + " }");
			}

			if (maps.Count != 0)
			{
				interfaces = name + "__interfaces";
				interfaceCount = maps.Count;
				tables.Append("static const il2x_interface_map ").Append(interfaces).Append("[] =\n{\n").Append(string.Join(",\n", maps)).Append("\n};\n\n");
			}
		}

		foreach (var method in thunks) EmitUnboxThunk(method, output);
		output.Append(tables);

		string size = "0";
		if (type.IsArray) size = "(il2x_u32)sizeof(il2x_array_header)";
		else if (type.IsValueType) size = "(il2x_u32)sizeof(" + names.Boxed(type) + ")";
		else if (type.Kind == ResolvedTypeKind.Class && !CNames.IsStaticClass(type)) size = "(il2x_u32)sizeof(" + names.StructName(type) + ")";

		var flags = new List<string>();
		if (!type.IsInterface && !type.InstanceContainsReferences) flags.Add("IL2X_TYPE_NO_REFERENCES");
		if (type.IsValueType) flags.Add("IL2X_TYPE_VALUE_TYPE");
		if (type.IsInterface) flags.Add("IL2X_TYPE_INTERFACE");
		if (type.IsArray) flags.Add("IL2X_TYPE_ARRAY");

		output.Append("const il2x_type ").Append(names.TypeInfo(type)).Append(" =\n{\n");
		output.Append('\t').Append(TypeInfoReference(type.BaseType)).Append(", /* base type */\n");
		output.Append('\t').Append(type.IsArray ? TypeInfoReference(type.ElementType) : "0").Append(", /* element type */\n");
		output.Append('\t').Append(state.Target.StripTypeNames ? "0" : CEmitState.StringLiteral(type.FullName)).Append(",\n");
		output.Append('\t').Append(size).Append(", /* size */\n");
		output.Append('\t').Append(type.IsArray ? "(il2x_u32)sizeof(" + names.CType(type.ElementType!) + ")" : "0").Append(", /* element size */\n");
		output.Append('\t').Append(flags.Count == 0 ? "0" : string.Join(" | ", flags)).Append(",\n");
		output.Append('\t').Append(interfaceCount).Append(",\n");
		output.Append('\t').Append(interfaces).Append(",\n");
		output.Append('\t').Append(vtable).Append("\n};\n");
	}

	private string TypeInfoReference(ResolvedType? type)
	{
		return type is { RequiresRuntimeType: true } ? "&" + names.TypeInfo(type) : "0";
	}

	private string TableEntry(ResolvedMethod? implementation, List<ResolvedMethod> thunks)
	{
		// methods that are never called have no function; neither do abstract ones
		if (implementation == null || !implementation.IsReachable || !CEmitState.HasFunction(implementation)) return "0";

		if (implementation.DeclaringType.IsValueType)
		{
			if (!thunks.Contains(implementation)) thunks.Add(implementation);
			return "(il2x_fnptr)" + names.UnboxThunk(implementation);
		}
		return "(il2x_fnptr)" + names.Method(implementation);
	}

	/// <summary>
	/// Methods of value types take the address of the value. Tables are called with the boxed object,
	/// so they point at a thunk that passes the address of the value inside the box.
	/// </summary>
	private void EmitUnboxThunk(ResolvedMethod method, StringBuilder output)
	{
		var valueType = method.DeclaringType;
		output.Append("static ").Append(names.CType(method.ReturnType)).Append(' ').Append(names.UnboxThunk(method)).Append("(il2x_object* self");
		for (int i = 0; i != method.ParameterTypes.Count; ++i) output.Append(", ").Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i);
		output.Append(")\n{\n\t");
		if (method.ReturnType.Kind != ResolvedTypeKind.Void) output.Append("return ");
		output.Append(names.Method(method)).Append("(&((").Append(names.Boxed(valueType)).Append("*)self)->value");
		for (int i = 0; i != method.ParameterTypes.Count; ++i) output.Append(", p").Append(i);
		output.Append(");\n}\n\n");
	}

	// ---- delegates ----

	/// <summary>The constructor and Invoke method of a delegate type have no IL; the runtime (this emitter) provides them.</summary>
	private void EmitDelegateMethod(ResolvedMethod method, StringBuilder output)
	{
		var delegateType = method.DeclaringType;
		if (!delegateType.IsDelegate) throw new CompilationException("Only delegate types can have methods implemented by the runtime");

		var targetField = types.Delegate.FindField("_target") ?? throw new CompilationException("System.Delegate must declare the field _target");
		var functionField = types.Delegate.FindField("_functionPointer") ?? throw new CompilationException("System.Delegate must declare the field _functionPointer");
		string baseStruct = names.StructName(types.Delegate);
		string returnType = names.CType(method.ReturnType);

		output.Append("/* ").Append(Comment(method.FullName)).Append(" */\n");
		output.Append(returnType).Append(' ').Append(names.Method(method)).Append('(').Append(names.CType(delegateType)).Append(" self");
		for (int i = 0; i != method.ParameterTypes.Count; ++i) output.Append(", ").Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i);
		output.Append(")\n{\n");
		output.Append('\t').Append(baseStruct).Append("* instance = (").Append(baseStruct).Append("*)self;\n");

		if (method.IsConstructor && method.ParameterTypes.Count == 2)
		{
			output.Append("\tinstance->").Append(names.Field(targetField)).Append(" = p0;\n");
			output.Append("\tinstance->").Append(names.Field(functionField)).Append(" = p1;\n");
		}
		else if (method.Name == "Invoke")
		{
			// with a target the function is an instance method (or a closure) and takes the target first
			var parameterTypes = method.ParameterTypes.Select(names.CType).ToList();
			string withTarget = returnType + " (*)(" + string.Join(", ", parameterTypes.Prepend("il2x_object*")) + ")";
			string withoutTarget = returnType + " (*)(" + (parameterTypes.Count == 0 ? "void" : string.Join(", ", parameterTypes)) + ")";
			string arguments = string.Join(", ", Enumerable.Range(0, parameterTypes.Count).Select(i => "p" + i));
			string function = "instance->" + names.Field(functionField);
			string target = "instance->" + names.Field(targetField);
			string result = method.ReturnType.Kind == ResolvedTypeKind.Void ? "" : "return ";

			output.Append("\tif (").Append(target).Append(" != 0) ").Append(result).Append("((").Append(withTarget).Append(')').Append(function).Append(")(")
				.Append(target).Append(arguments.Length == 0 ? "" : ", " + arguments).Append(");\n");
			output.Append('\t').Append(result.Length == 0 ? "else " : result).Append("((").Append(withoutTarget).Append(')').Append(function).Append(")(")
				.Append(arguments).Append(");\n");
		}
		else
		{
			throw new CompilationException("Asynchronous delegate invocation (BeginInvoke/EndInvoke) is not supported");
		}
		output.Append("}\n");
	}
}
