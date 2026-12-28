using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.C;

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

		// a vector struct that has a native vector type in this SIMD level gets its conversion functions
		if (state.NativeVectorKind(type) is { } vectorKind)
		{
			unit.HeaderNativeHeaders.Add(CRuntimeFiles.SimdHeader);
			declarations.Append("IL2X_SIMD_VECTOR_").Append(vectorKind).Append('(').Append(name).Append(")\n");
		}

		var threadStaticFields = staticFields.Where(field => field.IsThreadStatic).ToList();
		foreach (var field in staticFields)
		{
			if (field.IsThreadStatic) declarations.Append("extern size_t ").Append(names.ThreadStaticOffset(field)).Append(";\n");
			else declarations.Append("extern ").Append(names.CType(field.FieldType)).Append(' ').Append(names.StaticField(field)).Append(";\n");
		}
		if (threadStaticFields.Count != 0) declarations.Append("void ").Append(names.ThreadStaticsFunction(type)).Append("(void);\n");
		if (staticConstructor != null)
		{
			declarations.Append("extern il2x_bool ").Append(names.StaticInitFlag(type)).Append(";\n");
			declarations.Append("void ").Append(names.StaticInitFunction(type)).Append("(void);\n");
		}

		foreach (var method in methods)
		{
			if (CEmitState.HasFunction(method))
			{
				if (state.UsesResumableAbi(method))
				{
					unit.HeaderNativeHeaders.Add(CRuntimeFiles.ResumableHeader);
					state.AppendCallFrameTypedef(method, declarations, unit.FrameDependencies);
					declarations.Append("extern const size_t ").Append(state.FrameBytesName(method)).Append(";\n");
				}
				declarations.Append(state.Prototype(method)).Append(";\n");
				if (method.NeedsManagedEntryStub)
					declarations.Append(state.ManagedEntryStubPrototype(method)).Append(";\n");

				// the entry a delegate calls an instance method of the value type through
				if (method.NeedsUnboxingEntry)
				{
					if (state.UsesResumableAbi(method))
					{
						string thunk = names.UnboxThunk(method);
						declarations.Append("typedef struct ").Append(thunk).Append("_callframe\n{\n");
						declarations.Append("\til2x_resumable_frame base;\n");
						if (method.ReturnType.Kind != ResolvedTypeKind.Void)
						{
							if (method.ReturnType.Kind == ResolvedTypeKind.Struct) unit.FrameDependencies.Add(method.ReturnType);
							declarations.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_ret;\n");
						}
						declarations.Append("\til2x_object* self;\n");
						for (int i = 0; i != method.ParameterTypes.Count; ++i)
						{
							if (method.ParameterTypes[i].Kind == ResolvedTypeKind.Struct) unit.FrameDependencies.Add(method.ParameterTypes[i]);
							declarations.Append('\t').Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i).Append(";\n");
						}
						declarations.Append("} ").Append(thunk).Append("_callframe;\n");
						declarations.Append("extern const size_t ").Append(thunk).Append("_frame_bytes;\n");
					}
					declarations.Append(UnboxThunkPrototype(method)).Append(";\n");
				}
			}
			else if (!method.IsAbstract && method.GetNativeExtern(NativeTarget.C) == null && method.IntrinsicName == null)
			{
				state.Diagnostics.Error("The method has no body and is not mapped to a C function with [NativeExtern]", method.FullName);
			}
		}

		var dispatchers = state.Program.GenericVirtualCalls.Where(method => method.DeclaringType == type).ToList();
		foreach (var method in dispatchers)
		{
			if (state.ResumableEmit)
			{
				unit.HeaderNativeHeaders.Add(CRuntimeFiles.ResumableHeader);
				AppendDispatcherCallFrame(method, declarations);
				declarations.Append("extern const size_t ").Append(names.GenericVirtualDispatcher(method)).Append("_frame_bytes;\n");
			}
			declarations.Append(state.DispatcherPrototype(method)).Append(";\n");
		}
		unit.Declarations = declarations.ToString();

		// ---- code ----
		names.Uses = unit.CodeDependencies;
		state.NativeHeaders = unit.NativeHeaders;
		state.UsesStrings = false;
		var code = new StringBuilder();

		foreach (var field in staticFields)
		{
			// the address of a function the linker binds: defined where the function is declared (CDirectImports)
			if (state.Types.GetDirectImport(field.Definition) is { } import)
			{
				state.DirectImports.Add((field, import));
				continue;
			}

			// a thread static field is a place in the block of each thread (il2x_runtime.h)
			if (field.IsThreadStatic)
			{
				code.Append("size_t ").Append(names.ThreadStaticOffset(field)).Append(";\n");
				continue;
			}

			code.Append(names.CType(field.FieldType)).Append(' ').Append(names.StaticField(field));

			// constant data the C# compiler keeps in a field (array and stackalloc initializers, ReadOnlySpan<byte> literals)
			if (field.InitialValue is { } data && names.IsDataBlock(field.FieldType, data.Length))
			{
				// the bytes are the first member of the union of the struct
				code.Append(" =\n{{{\n");
				AppendBytes(code, data);
				code.Append("}}}");
			}
			code.Append(";\n");
		}
		if (threadStaticFields.Count != 0)
		{
			// called once by the startup code, before anything else of the program runs
			Separate(code);
			code.Append("void ").Append(names.ThreadStaticsFunction(type)).Append("(void)\n{\n");
			foreach (var field in threadStaticFields)
			{
				code.Append('\t').Append(names.ThreadStaticOffset(field)).Append(" = il2x_thread_static_add(sizeof(")
					.Append(names.CType(field.FieldType)).Append("));\n");
			}
			code.Append("}\n");
		}
		if (staticConstructor != null)
		{
			// IL2X_STATIC_INIT (il2x_runtime.h) sets the flag and calls the constructor; in programs with
			// threads it also makes other threads wait until the constructor has finished. A constructor
			// that throws has failed, as in .NET: the runtime keeps a TypeInitializationException for the
			// type in the variable it is given here, and every access to the type throws it.
			Separate(code);
			string flag = names.StaticInitFlag(type), failure = flag + "_failure", failureName = "0";
			code.Append("il2x_bool ").Append(flag).Append(";\n");
			code.Append("static il2x_object* ").Append(failure).Append(";\n");
			if (!state.Target.StripTypeNames)
			{
				failureName = CEmitState.StringLiteral(type.FullName);
				if (failureName.Length - 2 > MaxStringLiteralLength)
				{
					// as for the name in the description of the type: an array of characters
					failureName = flag + "_name";
					code.Append("static const char ").Append(failureName).Append("[] =\n{\n");
					AppendBytes(code, Encoding.UTF8.GetBytes(type.FullName + "\0"));
					code.Append("};\n");
				}
			}
			code.Append('\n');
			if (state.UsesResumableAbi(staticConstructor))
			{
				// cctor is resumable; IL2X_STATIC_INIT still expects void(*)(void). Nested sync
				// il2x_resumable_run is correct until a scheduler exists: waiters that would block
				// then park by return-to-scheduler instead of nested run (see plan static-constructors).
				// Propagate uncaught exceptions: il2x_throw then marks the type as failed.
				string runner = names.StaticInitFunction(type) + "_run";
				code.Append("static void ").Append(runner).Append("(void)\n{\n");
				code.Append("\tif (il2x_resumable_run((il2x_resumable_fn)").Append(names.Method(staticConstructor))
					.Append(", ").Append(state.FrameBytesName(staticConstructor))
					.Append(") == IL2X_RESUMABLE_EXCEPTION)\n");
				code.Append("\t\til2x_throw(il2x_exception_current);\n}\n\n");
				code.Append("void ").Append(names.StaticInitFunction(type)).Append("(void)\n{\n\tIL2X_STATIC_INIT(")
					.Append(flag).Append(", ").Append(failure).Append(", ").Append(runner).Append(", ").Append(failureName).Append(");\n}\n");
			}
			else
			{
				code.Append("void ").Append(names.StaticInitFunction(type)).Append("(void)\n{\n\tIL2X_STATIC_INIT(")
					.Append(flag).Append(", ").Append(failure).Append(", ").Append(names.Method(staticConstructor)).Append(", ").Append(failureName).Append(");\n}\n");
			}
		}

		var emittedThunks = new HashSet<ResolvedMethod>();
		if (type.RequiresRuntimeType)
		{
			Separate(code);
			EmitRuntimeType(type, code, emittedThunks);
		}
		foreach (var method in methods)
		{
			if (!method.NeedsUnboxingEntry || !CEmitState.HasFunction(method) || !emittedThunks.Add(method)) continue;
			Separate(code);
			EmitUnboxThunk(method, code);
		}
		if (type.IsBoxed)
		{
			Separate(code);
			bool portableGc = state.Target.GarbageCollector == CGarbageCollector.Portable;
			code.Append("il2x_object* ").Append(names.BoxFunction(type)).Append('(').Append(names.CType(type)).Append(" value)\n{\n");
			/* PortableGC: new_object may collect before value is installed — retain ref leaves across the alloc. */
			if (portableGc && type.ContainsReferences)
			{
				foreach (string access in StructRefFieldAccesses(type, "value"))
					code.Append("\til2x_gc_retain((void*)(").Append(access).Append("));\n");
			}
			code.Append('\t').Append(names.Boxed(type)).Append("* box = (").Append(names.Boxed(type)).Append("*)il2x_new_object(&")
				.Append(names.TypeInfo(type)).Append(");\n\tbox->value = value;\n");
			if (portableGc && type.ContainsReferences)
			{
				/* Box (on retain) now roots the leaves via the type map — drop the per-field retains. */
				foreach (string access in StructRefFieldAccesses(type, "value"))
					code.Append("\til2x_gc_publish(0, 0, (void*)(").Append(access).Append("));\n");
			}
			code.Append("\treturn (il2x_object*)box;\n}\n");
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
			if (method.NeedsManagedEntryStub)
			{
				Separate(code);
				EmitManagedEntryStub(method, code);
			}
		}

		foreach (var method in dispatchers)
		{
			Separate(code);
			EmitGenericVirtualDispatcher(method, code);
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

	public static string Comment(string text) => text.Replace("*/", "* /");

	/// <summary>
	/// C-ABI wrapper: push a resumable frame, copy ordinary args, run to completion, return the value.
	/// Used when native code or managed calli must enter a resumable method (Thread.Run, reflection invokers).
	/// </summary>
	private void EmitManagedEntryStub(ResolvedMethod method, StringBuilder output)
	{
		string callframe = state.CallFrameTypeName(method);
		bool returnsValue = method.ReturnType.Kind != ResolvedTypeKind.Void;

		output.Append("/* native/calli → resumable entry for ").Append(Comment(method.FullName)).Append(" */\n");
		output.Append(state.ManagedEntryStubPrototype(method)).Append("\n{\n");
		output.Append('\t').Append(callframe).Append("* entry_frame;\n");
		if (returnsValue) output.Append('\t').Append(names.CType(method.ReturnType)).Append(" result;\n");
		output.Append("\tint il2x_entry_r;\n");
		output.Append("\til2x_resumable_init();\n");
		output.Append("\tentry_frame = (").Append(callframe).Append("*)il2x_resumable_push((il2x_resumable_fn)")
			.Append(names.Method(method)).Append(", ").Append(state.FrameBytesName(method)).Append(");\n");
		if (!method.IsStatic)
			output.Append("\tentry_frame->self = self;\n");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
			output.Append("\tentry_frame->p").Append(i).Append(" = p").Append(i).Append(";\n");
		/* Thread.Start bootstrap: only push; the scheduler enters the frame later. */
		if (method.ReturnType.Kind == ResolvedTypeKind.Struct)
		{
			// a struct has no cast from 0 (a method native code calls that returns a struct by value)
			output.Append("\tif (il2x_emulation_bootstrap_push())\n\t{\n\t\tmemset((void*)&result, 0, sizeof(result));\n\t\treturn result;\n\t}\n");
		}
		else
		{
			output.Append("\tif (il2x_emulation_bootstrap_push()) return");
			if (returnsValue) output.Append(" ((").Append(names.CType(method.ReturnType)).Append(")0)");
			output.Append(";\n");
		}
		output.Append("\til2x_entry_r = il2x_resumable_invoke(&entry_frame->base);\n");
		output.Append("\tif (il2x_entry_r == IL2X_RESUMABLE_EXCEPTION)\n");
		output.Append("\t{\n\t\til2x_resumable_pop();\n");
		// An exception that leaves a function native code called ends the program (il2x_callback_enter in
		// il2x_runtime.h): thrown with no handler in reach, it is reported as the unhandled exception it is.
		if (method.IsNativeEntry) output.Append("\t\til2x_exception_frame_top = 0;\n");
		output.Append("\t\til2x_throw(il2x_exception_current);\n\t}\n");
		if (returnsValue) output.Append("\tresult = entry_frame->il2x_ret;\n");
		output.Append("\til2x_resumable_pop();\n");
		if (returnsValue) output.Append("\treturn result;\n");
		output.Append("}\n");
	}

	// ---- struct ----

	private void EmitStruct(ResolvedType type, string name, CUnit unit, StringBuilder output)
	{
		if (type.Kind == ResolvedTypeKind.Class && type.HasExplicitLayout)
		{
			// Deviation from .NET: the fields are laid out one after the other. Only matters to code that relies on fields overlapping.
			state.Diagnostics.Warning("Explicit layout of classes is not supported; the fields do not overlap", type.FullName);
		}

		var layout = names.Layout(type);
		if (layout != null)
		{
			EmitLayoutStruct(type, name, layout, unit, output);
			return;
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
			output.Append('\t').Append(names.CType(field.FieldType)).Append(' ').Append(names.FieldMember(field)).Append(";\n");
			empty = false;

			// An inline array: the field is the first element, the others follow it. They have the type of the
			// field, so nothing lies between them, and code reaches them from the address of the first one.
			if (type.InlineArrayLength > 1)
			{
				output.Append('\t').Append(names.CType(field.FieldType)).Append(" il2x_more[").Append(type.InlineArrayLength - 1).Append("];\n");
			}
		}

		// C has no empty structs
		if (empty) output.Append("\til2x_u8 il2x_empty;\n");
		output.Append("};\n");
	}

	/// <summary>The longest string literal every C89 compiler has to accept (translation limits of the standard).</summary>
	private const int MaxStringLiteralLength = 509;

	public static void AppendBytes(StringBuilder output, byte[] data)
	{
		for (int i = 0; i != data.Length; ++i)
		{
			if (i % 32 == 0) output.Append('\t');
			output.Append(data[i].ToString(System.Globalization.CultureInfo.InvariantCulture));
			if (i + 1 != data.Length) output.Append(i % 32 == 31 ? ",\n" : ", ");
		}
		output.Append('\n');
	}

	/// <summary>A struct with [StructLayout] information (explicit offsets, size or packing) or a fixed size buffer; see <see cref="CStructLayout"/>.</summary>
	private void EmitLayoutStruct(ResolvedType type, string name, CStructLayout layout, CUnit unit, StringBuilder output)
	{
		foreach (var field in type.InstanceFields)
		{
			if (field.FieldType.Kind == ResolvedTypeKind.Struct) unit.StructDependencies.Add(field.FieldType);
		}
		string Declaration(ResolvedField field) => names.CType(field.FieldType) + " " + names.FieldMember(field) + ";\n";

		output.Append("/* ").Append(Comment(type.FullName)).Append(" */\n");

		if (!layout.UsesUnion)
		{
			// only packed
			output.Append("#pragma pack(push, ").Append(layout.Pack).Append(")\n");
			output.Append("struct ").Append(name).Append("\n{\n");
			foreach (var field in type.InstanceFields) output.Append('\t').Append(Declaration(field));
			output.Append("};\n#pragma pack(pop)\n");
			return;
		}

		if (!layout.IsExplicit)
		{
			// the fields in order, in a union with as many bytes as the size the struct was given
			if (layout.Pack != 0) output.Append("#pragma pack(push, ").Append(layout.Pack).Append(")\n");
			output.Append("struct ").Append(name).Append("\n{\n\tunion\n\t{\n");
			output.Append("\t\til2x_u8 ").Append(CStructLayout.Size).Append('[').Append(layout.ExplicitSize).Append("];\n");
			if (type.InstanceFields.Any())
			{
				output.Append("\t\tstruct\n\t\t{\n");
				foreach (var field in type.InstanceFields) output.Append("\t\t\t").Append(Declaration(field));
				output.Append("\t\t} ").Append(CStructLayout.Fields).Append(";\n");
			}
			output.Append("\t} ").Append(CStructLayout.Union).Append(";\n};\n");
			if (layout.Pack != 0) output.Append("#pragma pack(pop)\n");
			return;
		}

		// explicit offsets: a struct per field that starts with as many bytes as its offset
		foreach (var member in layout.Members)
		{
			if (member.Wrapper == null) continue;
			if (member.Packed) output.Append("#pragma pack(push, 1)\n");
			output.Append("struct ").Append(name).Append("__").Append(member.Wrapper).Append(" { il2x_u8 ").Append(CStructLayout.Padding).Append('[')
				.Append(member.Offset).Append("]; ").Append(Declaration(member.Field).TrimEnd('\n')).Append(" };\n");
			if (member.Packed) output.Append("#pragma pack(pop)\n");
		}

		output.Append("struct ").Append(name).Append("\n{\n\tunion\n\t{\n");
		if (layout.ExplicitSize != 0) output.Append("\t\til2x_u8 ").Append(CStructLayout.Size).Append('[').Append(layout.ExplicitSize).Append("];\n");

		// a block of constant data (the C# compiler declares those without fields) is aligned like the elements it holds
		if (layout.Members.Count == 0 && type.Definition is { HasLayoutInfo: true } definition)
		{
			string? aligned = definition.PackingSize switch { 2 => "il2x_i16", 4 => "il2x_i32", 8 => "il2x_i64", _ => null };
			if (aligned != null) output.Append("\t\t").Append(aligned).Append(" il2x_align;\n");
		}
		foreach (var member in layout.Members)
		{
			if (member.Wrapper == null)
			{
				output.Append("\t\t").Append(Declaration(member.Field));
				continue;
			}
			output.Append("\t\tstruct ").Append(name).Append("__").Append(member.Wrapper).Append(' ').Append(member.Wrapper).Append("; /* offset ")
				.Append(member.Offset).Append(" */\n");

			// a packed struct has no alignment of its own
			if (member.Packed) output.Append("\t\t").Append(names.CType(member.Field.FieldType)).Append(' ').Append(member.Alignment).Append(";\n");
		}
		if (layout.Members.Count == 0 && layout.ExplicitSize == 0) output.Append("\t\til2x_u8 il2x_empty;\n");
		output.Append("\t} ").Append(CStructLayout.Union).Append(";\n};\n");
	}

	// ---- runtime type description ----

	/// <summary>
	/// Emits the il2x_type constant of a type together with its virtual table, interface maps and the thunks
	/// they need. Also used for array types.
	/// </summary>
	public void EmitRuntimeType(ResolvedType type, StringBuilder output, HashSet<ResolvedMethod>? emittedThunks = null)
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
			var methodTables = new Dictionary<ResolvedType, string>();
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
				methodTables.Add(implemented, methods);
				maps.Add("\t{ &" + names.TypeInfo(implemented) + ", " + methods + " }");
			}

			// variance: the interfaces the type can be used through without implementing them, behind an empty entry
			// that ends the list of those it implements. They are called through the methods of the one it implements.
			var variants = VariantInterfaces(type);
			if (variants.Count != 0) maps.Add("\t{ 0, 0 }");
			foreach (var variant in variants)
			{
				string methods = "0";
				if (variant.InterfaceMethods.Count != 0 && !methodTables.TryGetValue(type.FindVariantOf(variant)!, out methods!))
				{
					methods = name + "__imap_" + maps.Count;
					tables.Append("/* ").Append(Comment(variant.FullName)).Append(" */\n");
					tables.Append("static const il2x_fnptr ").Append(methods).Append("[] =\n{\n");
					foreach (var interfaceMethod in variant.InterfaceMethods)
					{
						tables.Append('\t').Append(TableEntry(type.FindInterfaceImplementation(interfaceMethod), thunks)).Append(", /* ")
							.Append(Comment(interfaceMethod.Name)).Append(" */\n");
					}
					tables.Append("};\n\n");
					methodTables.Add(type.FindVariantOf(variant)!, methods);
				}
				maps.Add("\t{ &" + names.TypeInfo(variant) + ", " + methods + " }");
			}

			if (maps.Count != 0)
			{
				interfaces = name + "__interfaces";
				interfaceCount = maps.Count;
				tables.Append("static const il2x_interface_map ").Append(interfaces).Append("[] =\n{\n").Append(string.Join(",\n", maps)).Append("\n};\n\n");
			}
		}
		else if (state.Program.DynamicCastStarter != null && type.IsDynamicImplementation)
		{
			// An interface an object can name as its implementation of the interfaces it extends
			// (IDynamicInterfaceCastable): the methods it has for each of those, and in the place of the
			// virtual table of a class the ones for itself.
			if (type.InterfaceMethods.Count != 0)
			{
				vtable = name + "__vtable";
				tables.Append("static const il2x_fnptr ").Append(vtable).Append("[] =\n{\n");
				foreach (var interfaceMethod in type.InterfaceMethods)
				{
					tables.Append('\t').Append(TableEntry(type.FindInterfaceImplementation(interfaceMethod), thunks)).Append(", /* ")
						.Append(Comment(interfaceMethod.Name)).Append(" */\n");
				}
				tables.Append("};\n\n");
			}

			var maps = new List<string>();
			foreach (var implemented in type.Interfaces)
			{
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
		else if ((state.ListsInterfaces || state.ComparesTypes) && type.Kind != ResolvedTypeKind.Void)
		{
			// a type without instances in a program that lists interfaces or compares types: what it implements, without anything to call
			var maps = type.Interfaces.Where(implemented => implemented.RequiresRuntimeType).Select(implemented => "\t{ &" + names.TypeInfo(implemented) + ", 0 }").ToList();
			var variants = VariantInterfaces(type);
			if (variants.Count != 0) maps.Add("\t{ 0, 0 }");
			foreach (var variant in variants) maps.Add("\t{ &" + names.TypeInfo(variant) + ", 0 }");
			if (maps.Count != 0)
			{
				interfaces = name + "__interfaces";
				interfaceCount = maps.Count;
				tables.Append("static const il2x_interface_map ").Append(interfaces).Append("[] =\n{\n").Append(string.Join(",\n", maps)).Append("\n};\n\n");
			}
		}

		foreach (var method in thunks)
		{
			EmitUnboxThunk(method, output);
			emittedThunks?.Add(method);
		}
		output.Append(tables);
		string info = EmitTypeInfo(type, name, output);

		string size = "0";
		if (type.IsArray) size = "(il2x_u32)sizeof(il2x_array_header)";
		else if (type.IsValueType) size = "(il2x_u32)sizeof(" + names.Boxed(type) + ")";
		else if (type.Kind == ResolvedTypeKind.Class && !CNames.IsStaticClass(type)) size = "(il2x_u32)sizeof(" + names.StructName(type) + ")";

		// the size of an array type is where the elements start: behind the lengths of the dimensions in a multi-dimensional array
		if (type.IsMultiDimArray) size = "(il2x_u32)IL2X_MDARRAY_DATA_OFFSET(" + type.ArrayRank + ")";

		var flags = new List<string>();
		if (!type.IsInterface && !type.InstanceContainsReferences) flags.Add("IL2X_TYPE_NO_REFERENCES");
		if (type.IsValueType || type.Kind == ResolvedTypeKind.Void) flags.Add("IL2X_TYPE_VALUE_TYPE");
		if (type.IsInterface) flags.Add("IL2X_TYPE_INTERFACE");
		if (type.IsArray) flags.Add("IL2X_TYPE_ARRAY");
		if (type.IsMultiDimArray) flags.Add("IL2X_TYPE_ARRAY_RANK(" + type.ArrayRank + ")");
		if (type.Kind == ResolvedTypeKind.Enum) flags.Add("IL2X_TYPE_ENUM");
		if (type.IsAbstract && !type.IsInterface) flags.Add("IL2X_TYPE_ABSTRACT");
		if (type.GenericArguments.Count != 0 && !type.IsArray) flags.Add("IL2X_TYPE_GENERIC");
		if (IsPrimitive(type)) flags.Add("IL2X_TYPE_PRIMITIVE");

		// a generic type without type arguments: what the type is, said by its definition
		if (type.GenericDefinition is { } open)
		{
			flags.Clear();
			if (open.IsInterface) flags.Add("IL2X_TYPE_INTERFACE");
			else if (open.IsValueType) flags.Add("IL2X_TYPE_VALUE_TYPE");
			if (open.IsEnum) flags.Add("IL2X_TYPE_ENUM");
			if (open.IsAbstract && !open.IsInterface) flags.Add("IL2X_TYPE_ABSTRACT");
			flags.Add("IL2X_TYPE_GENERIC");
			flags.Add("IL2X_TYPE_GENERIC_DEFINITION");
		}

		// a Nullable<T> names T where an array names its elements
		bool isNullable = TypeSystemContext.IsNullable(type);
		if (isNullable) flags.Add("IL2X_TYPE_NULLABLE");
		if (ReflectionActivator(type) != null) flags.Add("IL2X_TYPE_REFLECTABLE");
		if (state.TellsSealed && (type.GenericDefinition is { } sealable ? sealable.IsSealed : type.IsSealed)) flags.Add("IL2X_TYPE_SEALED");
		if (state.CreatesUninitialized && type.IsConstructed && !type.IsArray && type != state.Types.String) flags.Add("IL2X_TYPE_CREATED");
		if (state.Program.FinalizerStarter != null && type.IsConstructed && type.HasFinalizer) flags.Add("IL2X_TYPE_FINALIZABLE");
		if (state.Program.DynamicCastStarter != null)
		{
			// a class whose objects are asked, and the interfaces such an object can be used through
			if (type.IsInterface ? state.Program.DynamicInterfaces.Contains(type)
				: type.IsConstructed && type.Kind == ResolvedTypeKind.Class && type.Interfaces.Contains(state.Types.DynamicCastable))
			{
				flags.Add("IL2X_TYPE_DYNAMIC");
			}
			if (type.IsDynamicImplementation) flags.Add("IL2X_TYPE_DYNAMIC_IMPLEMENTATION");
		}

		// which assembly defined the type, for programs that ask (System.Type.Assembly)
		int assembly = state.AssemblyIndex(type);
		if (assembly != 0) flags.Add("((il2x_u32)" + assembly.ToString(System.Globalization.CultureInfo.InvariantCulture) + " << IL2X_TYPE_ASSEMBLY_SHIFT)");

		string typeName = "0";
		if (!state.Target.StripTypeNames)
		{
			typeName = CEmitState.StringLiteral(type.FullName);
			if (typeName.Length - 2 > MaxStringLiteralLength)
			{
				// the names of deeply nested generic instances: written as an array of characters instead
				typeName = name + "__name";
				output.Append("static const char ").Append(typeName).Append("[] =\n{\n");
				AppendBytes(output, Encoding.UTF8.GetBytes(type.FullName + "\0"));
				output.Append("};\n\n");
			}
		}

		string gcRefs = "0";
		int gcRefCount = 0;
		string gcBoxOffset = "0";
		if (state.Target.GarbageCollector == CGarbageCollector.Portable)
		{
			var offsetExpressions = new List<string>();
			if (type.IsArray)
			{
				CollectValueRefOffsets(type.ElementType!, names.CType(type.ElementType!), offsetExpressions);
			}
			else if (type.IsValueType)
			{
				CollectValueRefOffsets(type, names.CType(type), offsetExpressions);
				if (type.IsBoxed || type.RequiresRuntimeType)
					gcBoxOffset = "(il2x_u32)offsetof(" + names.Boxed(type) + ", value)";
			}
			else if (type.Kind == ResolvedTypeKind.Class && !CNames.IsStaticClass(type))
			{
				CollectClassRefOffsets(type, offsetExpressions);
			}

			gcRefCount = offsetExpressions.Count;
			if (gcRefCount != 0)
			{
				gcRefs = name + "__gc_refs";
				output.Append("static const il2x_u32 ").Append(gcRefs).Append("[] = { ")
					.Append(string.Join(", ", offsetExpressions)).Append(" };\n\n");
			}
		}

		output.Append("const il2x_type ").Append(names.TypeInfo(type)).Append(" =\n{\n");
		output.Append('\t').Append(TypeInfoReference(type.BaseType)).Append(", /* base type */\n");
		output.Append('\t').Append(type.IsArray || type.Kind == ResolvedTypeKind.Enum ? TypeInfoReference(type.ElementType) : isNullable ? TypeInfoReference(type.GenericArguments[0]) : "0").Append(", /* element type */\n");
		output.Append('\t').Append(typeName).Append(",\n");
		output.Append('\t').Append(size).Append(", /* size */\n");
		output.Append('\t').Append(type.IsArray ? "(il2x_u32)sizeof(" + names.CType(type.ElementType!) + ")"
			: type.GenericDefinition is { } parameterized ? parameterized.GenericParameters.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) : "0").Append(", /* element size */\n");
		output.Append('\t').Append(flags.Count == 0 ? "0" : string.Join(" | ", flags)).Append(",\n");
		output.Append('\t').Append(interfaceCount).Append(",\n");
		output.Append('\t').Append(interfaces).Append(",\n");
		output.Append('\t').Append(vtable).Append(",\n");
		output.Append('\t').Append(info).Append(", /* reflection */\n");
		output.Append('\t').Append(gcRefCount.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(", ")
			.Append(gcRefCount == 0 ? "0" : gcRefs).Append(", ").Append(gcBoxOffset).Append(" /* PortableGC */\n};\n");
	}

	/// <summary>Flattened managed-reference offsets within a class instance (object layout, <c>base</c> first).</summary>
	private void CollectClassRefOffsets(ResolvedType type, List<string> offsets)
	{
		if (type.Kind != ResolvedTypeKind.Class) return;
		if (type.BaseType is { Kind: ResolvedTypeKind.Class } parent && !ReferenceEquals(parent, types.Object))
		{
			var nested = new List<string>();
			CollectClassRefOffsets(parent, nested);
			string derivedStruct = names.StructName(type);
			foreach (string inner in nested)
				offsets.Add("(il2x_u32)offsetof(" + derivedStruct + ", base) + (" + inner + ")");
		}

		AppendStructFieldRefOffsets(type, names.StructName(type), offsets);
	}

	/// <summary>C expressions for each managed-ref leaf of a struct value (e.g. value.f_Tag).</summary>
	private List<string> StructRefFieldAccesses(ResolvedType structType, string valueExpression)
	{
		var accesses = new List<string>();
		CollectStructRefFieldAccesses(structType, valueExpression, accesses);
		return accesses;
	}

	private void CollectStructRefFieldAccesses(ResolvedType structType, string prefix, List<string> accesses) =>
		IRGcStructRefLayout.AppendFieldAccesses(structType, prefix, names, accesses);

	/// <summary>Flattened managed-reference offsets within an unboxed value (struct or array element).</summary>
	private void CollectValueRefOffsets(ResolvedType type, string cTypeName, List<string> offsets)
	{
		if (type.IsObjectReference)
		{
			offsets.Add("0");
			return;
		}
		if (type.Kind != ResolvedTypeKind.Struct || !type.ContainsReferences) return;
		AppendStructFieldRefOffsets(type, cTypeName, offsets);
	}

	private void AppendStructFieldRefOffsets(ResolvedType structType, string cTypeName, List<string> offsets) =>
		IRGcStructRefLayout.AppendOffsetExpressions(structType, cTypeName, names, offsets);

	private List<string> StructRefOffsetLeaves(ResolvedType structType)
	{
		var leaves = new List<string>();
		AppendStructFieldRefOffsets(structType, names.CType(structType), leaves);
		return leaves;
	}

	/// <summary>
	/// What System.Type and System.Enum need beyond the runtime type description: the size of a value, the
	/// members of an enum, the GUID. Only programs that create System.Type objects carry it.
	/// Returns the expression for the info member of il2x_type.
	/// </summary>
	private string EmitTypeInfo(ResolvedType type, string name, StringBuilder output)
	{
		if (!state.UsesReflection || type.Definition == null) return "0";

		bool isEnum = type.Kind == ResolvedTypeKind.Enum;
		string? guid = null;
		bool flagsEnum = false;
		foreach (var attribute in type.Definition.CustomAttributes)
		{
			string attributeName = attribute.AttributeType.FullName;
			if (attributeName == "System.Runtime.InteropServices.GuidAttribute" && attribute.ConstructorArguments.Count == 1) guid = attribute.ConstructorArguments[0].Value as string;
			else if (attributeName == "System.FlagsAttribute") flagsEnum = true;
		}
		// the function that makes a delegate of this type from a native function, where the program looks for it
		var delegateFactory = type.NativeDelegateFactory is { IsReachable: true } factory && CEmitState.HasFunction(factory) ? factory : null;
		bool hasFields = state.ListsFields && (type.Fields.Count != 0 || isEnum);

		// the function that runs the static constructor of the type, where the program runs those by reflection
		var initializer = type.TypeInitializerRunner is { IsReachable: true } runner && CEmitState.HasFunction(runner) ? runner : null;
		var activator = ReflectionActivator(type);
		if (!type.IsValueType && guid == null && delegateFactory == null && !hasFields && initializer == null && activator == null) return "0";

		// the fields the type declares, for programs that list them
		string fields = "0";
		int fieldCount = hasFields ? type.Fields.Count : 0;
		if (hasFields)
		{
			fields = name + "__fields";
			output.Append("static const il2x_field ").Append(fields).Append("[] =\n{\n");
			if (isEnum)
			{
				// the value of an enum is its one instance field; it is not a field of the C type
				var underlying = type.ElementType!;
				output.Append("\t{ ").Append(state.Target.StripTypeNames ? "0" : "\"value__\"").Append(", ")
					.Append(underlying.RequiresRuntimeType ? "&" + names.TypeInfo(underlying) : "0").Append(", IL2X_FIELD_PUBLIC }").Append(type.Fields.Count != 0 ? ",\n" : "\n");
				++fieldCount;
			}
			for (int i = 0; i != type.Fields.Count; ++i)
			{
				var field = type.Fields[i];
				var definition = field.Definition;

				// types without a runtime description (pointers, and what the analysis did not get to) have no entry
				ResolvedType? fieldType = null;
				try
				{
					fieldType = field.FieldType;
				}
				catch (CompilationException)
				{
				}
				if (fieldType != null && (!fieldType.RequiresRuntimeType || fieldType.IsPointerLike)) fieldType = null;

				var fieldFlags = new List<string>();
				if (definition.IsPublic) fieldFlags.Add("IL2X_FIELD_PUBLIC");
				if (definition.IsPrivate) fieldFlags.Add("IL2X_FIELD_PRIVATE");
				if (definition.IsInitOnly) fieldFlags.Add("IL2X_FIELD_INITONLY");
				if (definition.IsStatic) fieldFlags.Add("IL2X_FIELD_STATIC");
				if (definition.IsLiteral) fieldFlags.Add("IL2X_FIELD_LITERAL");

				output.Append("\t{ ").Append(state.Target.StripTypeNames ? "0" : CEmitState.StringLiteral(field.Name)).Append(", ")
					.Append(fieldType != null ? "&" + names.TypeInfo(fieldType) : "0").Append(", ")
					.Append(fieldFlags.Count == 0 ? "0" : string.Join(" | ", fieldFlags)).Append(i + 1 != type.Fields.Count ? " },\n" : " }\n");
			}
			output.Append("};\n\n");
		}

		string enumNames = "0", enumValues = "0";
		int enumCount = 0;
		if (isEnum && !state.Target.StripTypeNames)
		{
			var members = type.Definition.Fields.Where(field => field.IsStatic && field.IsLiteral && field.HasConstant).ToList();
			enumCount = members.Count;
			if (enumCount != 0)
			{
				enumNames = name + "__enum_names";
				enumValues = name + "__enum_values";
				output.Append("static const char* const ").Append(enumNames).Append("[] = { ")
					.Append(string.Join(", ", members.Select(member => CEmitState.StringLiteral(member.Name)))).Append(" };\n");
				output.Append("static const il2x_i64 ").Append(enumValues).Append("[] = { ")
					.Append(string.Join(", ", members.Select(member => CEmitState.Int64Literal(EnumValue(member.Constant))))).Append(" };\n\n");
			}
		}

		string infoName = name + "__info";
		if (activator != null) output.Append("static const il2x_type_reflection ").Append(infoName).Append(" =\n{\n{\n");
		else output.Append("static const il2x_type_info ").Append(infoName).Append(" =\n{\n");
		output.Append('\t').Append(type.IsValueType ? "(il2x_u32)sizeof(" + names.CType(type) + ")" : "0").Append(", /* value size */\n");
		output.Append('\t').Append(type.IsValueType ? "(il2x_u32)offsetof(" + names.Boxed(type) + ", value)" : "0").Append(", /* value offset */\n");
		string enumFlags = (flagsEnum ? "IL2X_ENUM_FLAGS" : "0") + (isEnum && IsUnsignedInteger(type.ElementType!) ? " | IL2X_ENUM_UNSIGNED" : "");
		output.Append('\t').Append(enumCount).Append(", ").Append(enumNames).Append(", ").Append(enumValues).Append(", ").Append(enumFlags).Append(", /* enum members */\n");
		output.Append('\t').Append(guid != null ? CEmitState.StringLiteral(guid) : "0").Append(", /* GUID */\n");
		output.Append('\t').Append(delegateFactory != null ? "(il2x_fnptr)" + names.Method(delegateFactory) : "0").Append(", /* delegate factory */\n");
		output.Append('\t').Append(fieldCount.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(", ").Append(fields).Append(", /* fields */\n");
		output.Append('\t').Append(initializer != null ? "(il2x_fnptr)" + (initializer.NeedsManagedEntryStub ? names.ManagedEntryStub(initializer) : names.Method(initializer)) : "0")
			.Append(" /* type initializer */\n");
		if (activator == null)
		{
			output.Append("};\n\n");
			return "&" + infoName;
		}

		output.Append("},\n\t(il2x_fnptr)").Append(activator.NeedsManagedEntryStub ? names.ManagedEntryStub(activator) : names.Method(activator)).Append(" /* activator */\n};\n\n");
		return "&" + infoName + ".info";
	}

	/// <summary>The function that creates an object of a reflectable type, where the program creates objects of types it only knows at run time.</summary>
	private ResolvedMethod? ReflectionActivator(ResolvedType type)
	{
		if (!state.UsesReflection || type.Definition == null) return null;
		return type.ReflectionActivator is { IsReachable: true } activator && CEmitState.HasFunction(activator) ? activator : null;
	}

	/// <summary>What System.Type.IsPrimitive says.</summary>
	private static bool IsPrimitive(ResolvedType type) => type.Kind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Char
		or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16
		or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64
		or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr or ResolvedTypeKind.Single or ResolvedTypeKind.Double;

	private static bool IsUnsignedInteger(ResolvedType type) => type.Kind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.Byte
		or ResolvedTypeKind.UInt16 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr;

	/// <summary>The value of an enum member as the runtime keeps it: sign extended, or zero extended for unsigned types.</summary>
	private static long EnumValue(object constant) => constant switch
	{
		ulong value => unchecked((long)value),
		uint value => value,
		ushort value => value,
		byte value => value,
		char value => value,
		bool value => value ? 1 : 0,
		_ => Convert.ToInt64(constant, System.Globalization.CultureInfo.InvariantCulture)
	};

	/// <summary>
	/// The function a generic virtual method is called through: compares the type of the receiver with every
	/// instantiated type the receiver can be and calls the implementation of that type. (Tables cannot have a
	/// slot per instantiation of a generic method; the whole program is known, so the set of types is closed.)
	/// </summary>
	private void EmitGenericVirtualDispatcher(ResolvedMethod declaration, StringBuilder output)
	{
		// implementation -> the types that run it
		var targets = new List<(ResolvedMethod Implementation, List<ResolvedType> Types)>();
		foreach (var candidate in state.Program.UsedTypes)
		{
			if (!candidate.IsConstructed || !candidate.IsAssignableTo(declaration.DeclaringType)) continue;
			var implementation = candidate.FindGenericVirtualImplementation(declaration);
			if (implementation == null || !implementation.IsReachable || !CEmitState.HasFunction(implementation)) continue;

			var entry = targets.FirstOrDefault(target => target.Implementation == implementation);
			if (entry.Implementation == null) targets.Add(entry = (implementation, []));
			entry.Types.Add(candidate);
		}

		if (declaration.ReturnType.Kind == ResolvedTypeKind.Struct) names.Uses?.Add(declaration.ReturnType);
		if (state.ResumableEmit)
		{
			EmitResumableGenericVirtualDispatcher(declaration, targets, output);
			return;
		}

		bool returnsValue = declaration.ReturnType.Kind != ResolvedTypeKind.Void;
		string arguments = string.Concat(Enumerable.Range(0, declaration.ParameterTypes.Count).Select(i => ", p" + i));

		output.Append("/* ").Append(Comment(declaration.FullName)).Append(": dispatch on the type of the receiver */\n");
		output.Append(state.DispatcherPrototype(declaration)).Append("\n{\n");
		output.Append("\tconst il2x_type* type;\n");
		output.Append("\tif (self == 0) il2x_throw_null_reference();\n");
		output.Append("\ttype = self->type;\n");

		foreach (var (implementation, implementingTypes) in targets)
		{
			string receiver = implementation.DeclaringType.IsValueType
				? "&((" + names.Boxed(implementation.DeclaringType) + "*)self)->value"
				: "(" + names.CType(implementation.ThisType!) + ")self";
			string call = names.Method(implementation) + "(" + receiver + arguments + ")";

			output.Append("\tif (").Append(string.Join(" || ", implementingTypes.Select(candidate => "type == &" + names.TypeInfo(candidate)))).Append(")\n");
			if (returnsValue) output.Append("\t\treturn ").Append(call).Append(";\n");
			else output.Append("\t{\n\t\t").Append(call).Append(";\n\t\treturn;\n\t}\n");
		}

		// not reached: every type the receiver can be is listed above
		output.Append("\til2x_throw_invalid_cast();\n}\n");
	}

	private void EmitResumableGenericVirtualDispatcher(
		ResolvedMethod declaration,
		List<(ResolvedMethod Implementation, List<ResolvedType> Types)> targets,
		StringBuilder output)
	{
		bool returnsValue = declaration.ReturnType.Kind != ResolvedTypeKind.Void;
		string dispatcher = names.GenericVirtualDispatcher(declaration);
		string frame = dispatcher + "_frame";
		string callframe = dispatcher + "_callframe";

		output.Append("/* ").Append(Comment(declaration.FullName)).Append(": resumable dispatch on the type of the receiver */\n");
		output.Append("typedef struct ").Append(frame).Append("\n{\n\til2x_resumable_frame base;\n");
		if (returnsValue) output.Append('\t').Append(names.CType(declaration.ReturnType)).Append(" il2x_ret;\n");
		output.Append("\til2x_object* self;\n");
		for (int i = 0; i != declaration.ParameterTypes.Count; ++i)
			output.Append('\t').Append(names.CType(declaration.ParameterTypes[i])).Append(" p").Append(i).Append(";\n");
		output.Append("} ").Append(frame).Append(";\n");
		output.Append("typedef ").Append(frame).Append(' ').Append(callframe).Append(";\n");
		output.Append("const size_t ").Append(dispatcher).Append("_frame_bytes = sizeof(").Append(frame).Append(");\n");
		output.Append(state.DispatcherPrototype(declaration)).Append("\n{\n");
		output.Append('\t').Append(frame).Append("* f = (").Append(frame).Append("*)bf;\n");
		output.Append("\tconst il2x_type* type;\n\tint r;\n");
		output.Append("\tif (f->base.pc == 0)\n\t{\n");
		output.Append("\t\tif (f->self == 0) il2x_throw_null_reference();\n");
		output.Append("\t\ttype = f->self->type;\n");
		foreach (var (implementation, implementingTypes) in targets)
		{
			output.Append("\t\tif (").Append(string.Join(" || ", implementingTypes.Select(candidate => "type == &" + names.TypeInfo(candidate)))).Append(")\n\t\t{\n");
			output.Append("\t\t\t").Append(state.CallFrameTypeName(implementation)).Append("* c = (")
				.Append(state.CallFrameTypeName(implementation)).Append("*)il2x_resumable_push((il2x_resumable_fn)")
				.Append(names.Method(implementation)).Append(", ").Append(state.FrameBytesName(implementation)).Append(");\n");
			if (implementation.DeclaringType.IsValueType)
				output.Append("\t\t\tc->self = &((").Append(names.Boxed(implementation.DeclaringType)).Append("*)f->self)->value;\n");
			else
				output.Append("\t\t\tc->self = (").Append(names.CType(implementation.ThisType!)).Append(")f->self;\n");
			for (int i = 0; i != declaration.ParameterTypes.Count; ++i)
				output.Append("\t\t\tc->p").Append(i).Append(" = f->p").Append(i).Append(";\n");
			output.Append("\t\t\tf->base.pc = 1;\n\t\t}\n");
		}
		output.Append("\t\tif (f->base.pc == 0) il2x_throw_invalid_cast();\n");
		output.Append("\t}\n");
		EmitResumableCalleeInvoke(output, returnsValue, names.CType(declaration.ReturnType));
		output.Append("\treturn IL2X_RESUMABLE_OK;\n}\n");
	}

	private string TypeInfoReference(ResolvedType? type)
	{
		return type is { RequiresRuntimeType: true } ? "&" + names.TypeInfo(type) : "0";
	}

	/// <summary>
	/// The interfaces of the program a type can be used through because of variance: it implements another
	/// interface made of the same generic interface, with type arguments that can stand for theirs.
	/// </summary>
	private List<ResolvedType> VariantInterfaces(ResolvedType type)
	{
		var result = new List<ResolvedType>();
		if (state.VariantInterfaces.Count == 0) return result;

		if (type.IsVariantInterface) Add(type);
		foreach (var implemented in type.Interfaces)
		{
			if (implemented.IsVariantInterface) Add(implemented);
		}
		return result;

		void Add(ResolvedType implemented)
		{
			if (!state.VariantInterfaces.TryGetValue(implemented.Definition!, out var candidates)) return;
			foreach (var candidate in candidates)
			{
				if (candidate == type || result.Contains(candidate) || type.Interfaces.Contains(candidate) || type.FindVariantOf(candidate) == null) continue;
				result.Add(candidate);
			}
		}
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
	private string UnboxThunkPrototype(ResolvedMethod method)
	{
		if (state.UsesResumableAbi(method))
			return "int " + names.UnboxThunk(method) + "(il2x_resumable_frame* bf)";

		var builder = new StringBuilder();
		builder.Append(names.CType(method.ReturnType)).Append(' ').Append(names.UnboxThunk(method)).Append("(il2x_object* self");
		for (int i = 0; i != method.ParameterTypes.Count; ++i) builder.Append(", ").Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i);
		return builder.Append(')').ToString();
	}

	private void AppendDispatcherCallFrame(ResolvedMethod method, StringBuilder output)
	{
		string name = names.GenericVirtualDispatcher(method) + "_callframe";
		output.Append("typedef struct ").Append(name).Append("\n{\n");
		output.Append("\til2x_resumable_frame base;\n");
		if (method.ReturnType.Kind != ResolvedTypeKind.Void)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_ret;\n");
		output.Append("\til2x_object* self;\n");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
			output.Append('\t').Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i).Append(";\n");
		output.Append("} ").Append(name).Append(";\n");
	}

	private void EmitUnboxThunk(ResolvedMethod method, StringBuilder output)
	{
		var valueType = method.DeclaringType;
		// thunks only tables refer to stay private to the file; one a delegate is created from is declared in the header
		bool makeStatic = !method.NeedsUnboxingEntry;

		if (state.UsesResumableAbi(method))
		{
			string thunk = names.UnboxThunk(method);
			string frame = thunk + "_frame";
			string callframe = thunk + "_callframe";
			// NeedsUnboxingEntry: header already typedef'd callframe — do not redefine it (C89).
			if (method.NeedsUnboxingEntry)
			{
				output.Append("const size_t ").Append(thunk).Append("_frame_bytes = sizeof(").Append(callframe).Append(");\n");
			}
			else
			{
				output.Append("typedef struct ").Append(frame).Append("\n{\n\til2x_resumable_frame base;\n");
				if (method.ReturnType.Kind != ResolvedTypeKind.Void)
					output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_ret;\n");
				output.Append("\til2x_object* self;\n");
				for (int i = 0; i != method.ParameterTypes.Count; ++i)
					output.Append('\t').Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i).Append(";\n");
				output.Append("} ").Append(frame).Append(";\n");
				output.Append("typedef ").Append(frame).Append(' ').Append(callframe).Append(";\n");
				output.Append("const size_t ").Append(thunk).Append("_frame_bytes = sizeof(").Append(frame).Append(");\n");
			}
			if (makeStatic) output.Append("static ");
			output.Append(UnboxThunkPrototype(method)).Append("\n{\n");
			output.Append('\t').Append(callframe).Append("* f = (").Append(callframe).Append("*)bf;\n");
			output.Append("\t").Append(state.CallFrameTypeName(method)).Append("* c;\n\tint r;\n");
			output.Append("\tif (f->base.pc == 0)\n\t{\n");
			output.Append("\t\tf->base.pc = 1;\n");
			output.Append("\t\tc = (").Append(state.CallFrameTypeName(method)).Append("*)il2x_resumable_push((il2x_resumable_fn)")
				.Append(names.Method(method)).Append(", ").Append(state.FrameBytesName(method)).Append(");\n");
			output.Append("\t\tc->self = &((").Append(names.Boxed(valueType)).Append("*)f->self)->value;\n");
			for (int i = 0; i != method.ParameterTypes.Count; ++i)
				output.Append("\t\tc->p").Append(i).Append(" = f->p").Append(i).Append(";\n");
			output.Append("\t}\n");
			EmitResumableCalleeInvoke(output, method.ReturnType.Kind != ResolvedTypeKind.Void, names.CType(method.ReturnType), state.CallFrameTypeName(method));
			output.Append("\treturn IL2X_RESUMABLE_OK;\n}\n\n");
			return;
		}

		if (makeStatic) output.Append("static ");
		output.Append(UnboxThunkPrototype(method));
		output.Append("\n{\n\t");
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
		if (state.UsesResumableAbi(method))
		{
			EmitResumableDelegateMethod(method, output, baseStruct, targetField, functionField, returnType);
			return;
		}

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

			// a combined delegate calls the delegates of its list in order; the result is that of the last one
			if (types.Delegate.FindField("_invocationList") is { } listField)
			{
				string self = names.CType(delegateType);
				string item = "(" + self + ")IL2X_ARRAY_DATA(il2x_object*, list)[i]";
				string rest = arguments.Length == 0 ? "" : ", " + arguments;
				output.Append("\tif (instance->").Append(names.Field(listField)).Append(" != 0)\n\t{\n");
				output.Append("\t\til2x_array* list = (il2x_array*)instance->").Append(names.Field(listField)).Append(";\n");
				output.Append("\t\til2x_i32 last = list->length - 1;\n\t\til2x_i32 i;\n");
				output.Append("\t\tfor (i = 0; i < last; ++i) ").Append(names.Method(method)).Append('(').Append(item).Append(rest).Append(");\n");
				output.Append("\t\t").Append(result).Append(names.Method(method)).Append('(').Append(item).Append(rest).Append(");\n");
				if (result.Length == 0) output.Append("\t\treturn;\n");
				output.Append("\t}\n");
			}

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

	private void EmitResumableDelegateMethod(
		ResolvedMethod method,
		StringBuilder output,
		string baseStruct,
		ResolvedField targetField,
		ResolvedField functionField,
		string returnType)
	{
		string frame = state.FrameTypeName(method);
		bool returnsValue = method.ReturnType.Kind != ResolvedTypeKind.Void;

		output.Append("typedef struct ").Append(frame).Append("\n{\n\til2x_resumable_frame base;\n");
		if (returnsValue) output.Append('\t').Append(returnType).Append(" il2x_ret;\n");
		output.Append('\t').Append(names.CType(method.ThisType!)).Append(" self;\n");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
			output.Append('\t').Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i).Append(";\n");
		output.Append("} ").Append(frame).Append(";\n");
		output.Append("const size_t ").Append(state.FrameBytesName(method)).Append(" = sizeof(").Append(frame).Append(");\n");
		output.Append(state.Prototype(method)).Append("\n{\n");
		output.Append('\t').Append(frame).Append("* f = (").Append(frame).Append("*)bf;\n");
		output.Append('\t').Append(baseStruct).Append("* instance = (").Append(baseStruct).Append("*)f->self;\n");

		if (method.IsConstructor && method.ParameterTypes.Count == 2)
		{
			output.Append("\tinstance->").Append(names.Field(targetField)).Append(" = f->p0;\n");
			output.Append("\tinstance->").Append(names.Field(functionField)).Append(" = f->p1;\n");
			output.Append("\treturn IL2X_RESUMABLE_OK;\n}\n");
			return;
		}

		if (method.Name != "Invoke")
			throw new CompilationException("Asynchronous delegate invocation (BeginInvoke/EndInvoke) is not supported");

		string function = "instance->" + names.Field(functionField);
		string target = "instance->" + names.Field(targetField);

		// Multicast: walk the list by re-entering Invoke on each item (resumable).
		if (types.Delegate.FindField("_invocationList") is { } listField)
		{
			output.Append("\tif (f->base.pc == 0 && instance->").Append(names.Field(listField)).Append(" != 0)\n\t{\n");
			output.Append("\t\til2x_array* list = (il2x_array*)instance->").Append(names.Field(listField)).Append(";\n");
			output.Append("\t\til2x_i32 i;\n");
			output.Append("\t\tfor (i = 0; i < list->length; ++i)\n\t\t{\n");
			output.Append("\t\t\t").Append(state.CallFrameTypeName(method)).Append("* c = (")
				.Append(state.CallFrameTypeName(method)).Append("*)il2x_resumable_push((il2x_resumable_fn)")
				.Append(names.Method(method)).Append(", ").Append(state.FrameBytesName(method)).Append(");\n");
			output.Append("\t\t\tc->self = (").Append(names.CType(method.ThisType!))
				.Append(")IL2X_ARRAY_DATA(il2x_object*, list)[i];\n");
			for (int i = 0; i != method.ParameterTypes.Count; ++i)
				output.Append("\t\t\tc->p").Append(i).Append(" = f->p").Append(i).Append(";\n");
			output.Append("\t\t\t");
			EmitResumableCalleeInvoke(output, returnsValue, returnType, state.CallFrameTypeName(method), indent: "\t\t\t");
			output.Append("\t\t}\n\t\treturn IL2X_RESUMABLE_OK;\n\t}\n");
		}

		output.Append("\tif (f->base.pc == 0)\n\t{\n");
		output.Append("\t\til2x_resumable_fn fn = (il2x_resumable_fn)").Append(function).Append(";\n");
		output.Append("\t\tsize_t bytes = il2x_resumable_frame_bytes(fn);\n");
		output.Append("\t\tif (").Append(target).Append(" != 0)\n\t\t{\n");
		output.Append("\t\t\tstruct { il2x_resumable_frame base; ");
		if (returnsValue) output.Append(returnType).Append(" il2x_ret; ");
		output.Append("il2x_object* self;");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
			output.Append(' ').Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i).Append(';');
		output.Append(" } *c = il2x_resumable_push(fn, bytes);\n");
		output.Append("\t\t\tc->self = ").Append(target).Append(";\n");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
			output.Append("\t\t\tc->p").Append(i).Append(" = f->p").Append(i).Append(";\n");
		output.Append("\t\t}\n\t\telse\n\t\t{\n");
		output.Append("\t\t\tstruct { il2x_resumable_frame base; ");
		if (returnsValue) output.Append(returnType).Append(" il2x_ret; ");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
		{
			if (i != 0) output.Append(' ');
			output.Append(names.CType(method.ParameterTypes[i])).Append(" p").Append(i).Append(';');
		}
		output.Append(" } *c = il2x_resumable_push(fn, bytes);\n");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
			output.Append("\t\t\tc->p").Append(i).Append(" = f->p").Append(i).Append(";\n");
		output.Append("\t\t}\n\t\tf->base.pc = 1;\n\t}\n");
		EmitResumableCalleeInvoke(output, returnsValue, returnType);
		output.Append("\treturn IL2X_RESUMABLE_OK;\n}\n");
	}

	/// <summary>
	/// Resume a pushed callee via trampoline (CONTINUE / PC_DONE). Nested top->fn would blow the
	/// asm.js JS stack on deep recursion (GcRetainDepth, Async depth).
	/// </summary>
	private static void EmitResumableCalleeInvoke(StringBuilder output, bool returnsValue, string returnType, string? namedCallFrame = null, string indent = "\t")
	{
		output.Append(indent).Append("if (il2x_resumable_current()->top != bf)\n").Append(indent).Append("{\n");
		output.Append(indent).Append("\tif (il2x_resumable_current()->top->pc == IL2X_RESUMABLE_PC_EXCEPTION)\n")
			.Append(indent).Append("\t{\n")
			.Append(indent).Append("\t\til2x_resumable_pop();\n")
			.Append(indent).Append("\t\til2x_throw(il2x_exception_current);\n")
			.Append(indent).Append("\t}\n");
		output.Append(indent).Append("\tif (il2x_resumable_current()->top->pc != IL2X_RESUMABLE_PC_DONE)\n")
			.Append(indent).Append("\t\treturn IL2X_RESUMABLE_CONTINUE;\n");
		if (returnsValue)
		{
			if (namedCallFrame != null)
			{
				output.Append(indent).Append("\tf->il2x_ret = ((").Append(namedCallFrame)
					.Append("*)il2x_resumable_current()->top)->il2x_ret;\n");
			}
			else
			{
				output.Append(indent).Append("\tf->il2x_ret = ((struct { il2x_resumable_frame base; ").Append(returnType)
					.Append(" il2x_ret; } *)il2x_resumable_current()->top)->il2x_ret;\n");
			}
		}
		output.Append(indent).Append("\til2x_resumable_pop();\n");
		output.Append(indent).Append("}\n");
	}
}
