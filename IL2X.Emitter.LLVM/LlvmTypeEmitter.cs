using System.Globalization;
using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Generates the module of one type: its static fields, the function that runs its static constructor, its
/// runtime description with the tables calls are dispatched through, and the functions of its methods.
///
/// The types themselves need no declarations: a module of IR says where a field lies by its offset
/// (<see cref="LlvmLayout"/>) where it reads or writes it, and a reference is an address whatever class it
/// names. What a module uses of another one it declares itself (<see cref="LlvmModule.Declare"/>), so there
/// are no headers and no order between the modules.
/// </summary>
internal sealed class LlvmTypeEmitter
{
	private readonly LlvmEmitState state;
	private readonly LlvmNames names;
	private Dictionary<Mono.Cecil.TypeDefinition, List<ResolvedType>>? variantInterfaces;

	public LlvmTypeEmitter(LlvmEmitState state)
	{
		this.state = state;
		names = state.Names;
	}

	public LlvmModule Emit(ResolvedType type)
	{
		string name = names.Type(type);
		var module = new LlvmModule(name);
		var methods = state.Program.MethodsOf(type);
		var staticConstructor = type.StaticConstructor is { IsReachable: true } constructor ? constructor : null;

		if (type.Kind == ResolvedTypeKind.Class && type.HasExplicitLayout && !LlvmNames.IsBuiltInClass(type) && !LlvmNames.IsStaticClass(type))
		{
			// Deviation from .NET: the fields are laid out one after the other. Only matters to code that relies on fields overlapping.
			state.Diagnostics.Warning("Explicit layout of classes is not supported; the fields do not overlap", type.FullName);
		}

		// ---- static fields ----
		foreach (var field in type.StaticFields)
		{
			if (!field.IsUsed) continue;
			try
			{
				EmitStaticField(module, field);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message, field.FullName);
			}
		}

		// ---- static constructor ----
		if (staticConstructor != null)
		{
			// Deviation from .NET: a static constructor that throws is not run again and no
			// TypeInitializationException is raised; the original exception propagates.
			string flag = names.StaticInitFlag(type), run = names.StaticInitFunction(type);
			module.Define(flag);
			module.Define(run);
			module.Globals.Append('@').Append(flag).Append(" = global i8 0, align 1\n");

			string function = state.Function(module, staticConstructor);
			var code = module.Functions;
			code.Append("\n; Runs the static constructor of ").Append(Comment(type.FullName)).Append('\n');
			code.Append("define void @").Append(run).Append("() #0 {\n");
			code.Append("entry:\n");
			if (state.Threads)
			{
				// the runtime makes other threads wait until the constructor has finished
				code.Append("  call void ").Append(state.Runtime.Function(module, "il2x_static_init")).Append("(ptr @").Append(flag).Append(", ptr ").Append(function).Append(")\n");
			}
			else
			{
				// the flag is set first: code the constructor calls sees the type as initialized
				code.Append("  store i8 1, ptr @").Append(flag).Append(", align 1\n");
				code.Append("  call void ").Append(function).Append("()\n");
			}
			code.Append("  ret void\n}\n");
		}

		// ---- runtime description ----
		if (type.RequiresRuntimeType)
		{
			try
			{
				EmitRuntimeType(module, type);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message, type.FullName);
			}
		}

		// ---- methods ----
		foreach (var method in methods)
		{
			if (!LlvmEmitState.HasFunction(method))
			{
				if (!method.IsAbstract && method.GetNativeExtern(NativeTarget.C) == null && method.IntrinsicName == null)
				{
					state.Diagnostics.Error("The method has no body and is not mapped to a C function with [NativeExtern]", method.FullName);
				}
				continue;
			}

			try
			{
				// the entry a delegate calls an instance method of a value type through
				if (method.NeedsUnboxingEntry) throw LlvmEmitState.NotSupported("Delegates of methods of value types are");
				if (method.Body == null) throw LlvmEmitState.NotSupported("Delegates are");
				LlvmMethodEmitter.Emit(state, module, method);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message, method.FullName);
			}
		}

		foreach (var method in state.Program.GenericVirtualCalls)
		{
			if (method.DeclaringType == type) state.Diagnostics.Error(LlvmEmitState.NotSupported("Generic virtual methods are").Message, method.FullName);
		}
		return module;
	}

	private void EmitStaticField(LlvmModule module, ResolvedField field)
	{
		if (state.Types.GetDirectImport(field.Definition) != null) throw LlvmEmitState.NotSupported("Functions of native libraries the linker binds (direct P/Invoke) are");
		if (field.IsThreadStatic) throw LlvmEmitState.NotSupported("Thread static fields are");

		string type = state.ValueType(field.FieldType);
		string name = names.StaticField(field);
		module.Define(name);

		// Constant data the C# compiler keeps in a field (array and stackalloc initializers, ReadOnlySpan<byte>
		// literals): a struct is its bytes, so the field starts with them. The data of a field of a primitive
		// type is copied into it when the program starts (see LlvmEmitter).
		string value = type + " " + LlvmEmitState.Zero(type);
		if (field.InitialValue is { } data && field.FieldType.Kind == ResolvedTypeKind.Struct)
		{
			byte[] bytes = new byte[state.Layout.SizeOf(field.FieldType)];
			Array.Copy(data, bytes, Math.Min(data.Length, bytes.Length));
			value = LlvmMethodEmitter.ByteArray(bytes);
		}
		module.Globals.Append('@').Append(name).Append(" = global ").Append(value)
			.Append(", align ").Append(state.Layout.AlignOf(field.FieldType).ToString(CultureInfo.InvariantCulture)).Append('\n');
	}

	/// <summary>
	/// The runtime description of a type (il2x_type of il2x_runtime.h) and the tables it names. The members
	/// are the ones the C emitter writes (CTypeEmitter.EmitRuntimeType); the runtime reads both the same way.
	/// </summary>
	public void EmitRuntimeType(LlvmModule module, ResolvedType type)
	{
		if (type.GenericDefinition != null) throw LlvmEmitState.NotSupported("Descriptions of generic types without type arguments (typeof(List<>)) are");

		string name = names.Type(type);
		var globals = module.Globals;
		string vtable = "null", interfaces = "null";
		int interfaceCount = 0;

		// only types with instances are ever dispatched on
		if (type.IsConstructed)
		{
			if (type.VTable.Count != 0)
			{
				vtable = "@" + name + "__vtable";
				EmitTable(module, vtable, null, type.VTable.Select(slot => ((ResolvedMethod?)slot.Implementation, slot.Index.ToString(CultureInfo.InvariantCulture) + ": " + slot.Declaration.Name)));
			}

			var maps = new List<string>();
			var methodTables = new Dictionary<ResolvedType, string>();
			foreach (var implemented in type.Interfaces)
			{
				// interfaces nobody casts to or calls through are never looked up
				if (!implemented.RequiresRuntimeType) continue;

				string methods = "null";
				if (implemented.InterfaceMethods.Count != 0)
				{
					methods = "@" + name + "__imap_" + maps.Count.ToString(CultureInfo.InvariantCulture);
					EmitTable(module, methods, implemented.FullName, implemented.InterfaceMethods.Select(method => (type.FindInterfaceImplementation(method), method.Name)));
				}
				methodTables.Add(implemented, methods);
				maps.Add("{ ptr, ptr } { ptr " + state.TypeInfo(module, implemented) + ", ptr " + methods + " }");
			}

			// variance: the interfaces the type can be used through without implementing them, behind an empty entry
			// that ends the list of those it implements. They are called through the methods of the one it implements.
			var variants = VariantInterfaces(type);
			if (variants.Count != 0) maps.Add("{ ptr, ptr } zeroinitializer");
			foreach (var variant in variants)
			{
				string methods = "null";
				if (variant.InterfaceMethods.Count != 0 && !methodTables.TryGetValue(type.FindVariantOf(variant)!, out methods!))
				{
					methods = "@" + name + "__imap_" + maps.Count.ToString(CultureInfo.InvariantCulture);
					EmitTable(module, methods, variant.FullName, variant.InterfaceMethods.Select(method => (type.FindInterfaceImplementation(method), method.Name)));
					methodTables.Add(type.FindVariantOf(variant)!, methods);
				}
				maps.Add("{ ptr, ptr } { ptr " + state.TypeInfo(module, variant) + ", ptr " + methods + " }");
			}

			if (maps.Count != 0)
			{
				interfaces = "@" + name + "__interfaces";
				interfaceCount = maps.Count;
				globals.Append(interfaces).Append(" = internal constant [").Append(maps.Count.ToString(CultureInfo.InvariantCulture)).Append(" x { ptr, ptr }] [\n  ")
					.Append(string.Join(",\n  ", maps)).Append("\n], align 8\n");
			}
		}

		int size = 0;
		if (type.IsArray) size = LlvmLayout.ArrayHeaderSize;
		else if (type.IsValueType) size = state.Layout.BoxedSize(type);
		else if (type.Kind == ResolvedTypeKind.Class && !LlvmNames.IsStaticClass(type)) size = state.Layout.InstanceSize(type);
		if (type.IsMultiDimArray) throw LlvmEmitState.NotSupported("Multi-dimensional arrays are");

		uint flags = 0;
		if (!type.IsInterface && !type.InstanceContainsReferences) flags |= 0x1; // IL2X_TYPE_NO_REFERENCES
		if (type.IsValueType || type.Kind == ResolvedTypeKind.Void) flags |= 0x2; // IL2X_TYPE_VALUE_TYPE
		if (type.IsInterface) flags |= 0x4; // IL2X_TYPE_INTERFACE
		if (type.IsArray) flags |= 0x8; // IL2X_TYPE_ARRAY
		if (type.Kind == ResolvedTypeKind.Enum) flags |= 0x10; // IL2X_TYPE_ENUM
		if (type.IsAbstract && !type.IsInterface) flags |= 0x20; // IL2X_TYPE_ABSTRACT
		if (type.GenericArguments.Count != 0 && !type.IsArray) flags |= 0x40; // IL2X_TYPE_GENERIC
		if (IsPrimitive(type)) flags |= 0x80; // IL2X_TYPE_PRIMITIVE

		// a Nullable<T> names T where an array names its elements
		bool isNullable = TypeSystemContext.IsNullable(type);
		if (isNullable) flags |= 0x100; // IL2X_TYPE_NULLABLE
		if (state.Program.FinalizerStarter != null && type.IsConstructed && type.HasFinalizer) flags |= 0x2000; // IL2X_TYPE_FINALIZABLE

		string typeName = "null";
		if (!state.Target.StripTypeNames)
		{
			byte[] text = Encoding.UTF8.GetBytes(type.FullName + "\0");
			typeName = "@" + name + "__name";
			globals.Append(typeName).Append(" = private unnamed_addr constant ").Append(LlvmMethodEmitter.ByteArray(text)).Append(", align 1\n");
		}

		string gcRefs = "null";
		int gcRefCount = 0, gcBoxOffset = 0;
		if (state.PortableGc)
		{
			// where the references lie in an object of the type: what the collector follows
			IReadOnlyList<int> offsets = [];
			if (type.IsArray)
			{
				offsets = state.Layout.ValueReferenceOffsets(type.ElementType!);
			}
			else if (type.IsValueType)
			{
				offsets = state.Layout.ValueReferenceOffsets(type);
				if (type.IsBoxed || type.RequiresRuntimeType) gcBoxOffset = state.Layout.BoxedValueOffset(type);
			}
			else if (type.Kind == ResolvedTypeKind.Class && !LlvmNames.IsStaticClass(type))
			{
				offsets = state.Layout.ClassReferenceOffsets(type);
			}

			gcRefCount = offsets.Count;
			if (gcRefCount != 0)
			{
				gcRefs = "@" + name + "__gc_refs";
				globals.Append(gcRefs).Append(" = internal constant [").Append(gcRefCount.ToString(CultureInfo.InvariantCulture)).Append(" x i32] [")
					.Append(string.Join(", ", offsets.Select(offset => "i32 " + offset.ToString(CultureInfo.InvariantCulture)))).Append("], align 4\n");
			}
		}

		string elementType = type.IsArray || type.Kind == ResolvedTypeKind.Enum ? state.TypeInfoOrNull(module, type.ElementType)
			: isNullable ? state.TypeInfoOrNull(module, type.GenericArguments[0]) : "null";
		int elementSize = type.IsArray ? state.Layout.SizeOf(type.ElementType!) : 0;
		string baseType = state.TypeInfoOrNull(module, type.BaseType);

		string info = names.TypeInfo(type);
		module.Define(info);
		module.UsesTypeDescription = true;
		globals.Append("; ").Append(Comment(type.FullName)).Append('\n');
		globals.Append('@').Append(info).Append(" = constant ").Append(LlvmModule.TypeDescription).Append(" {\n");
		globals.Append("  ptr ").Append(baseType).Append(", ; base type\n");
		globals.Append("  ptr ").Append(elementType).Append(", ; element type\n");
		globals.Append("  ptr ").Append(typeName).Append(", ; name\n");
		globals.Append("  i32 ").Append(size.ToString(CultureInfo.InvariantCulture)).Append(", ; size\n");
		globals.Append("  i32 ").Append(elementSize.ToString(CultureInfo.InvariantCulture)).Append(", ; element size\n");
		globals.Append("  i32 ").Append(flags.ToString(CultureInfo.InvariantCulture)).Append(", ; flags\n");
		globals.Append("  i32 ").Append(interfaceCount.ToString(CultureInfo.InvariantCulture)).Append(", ; interfaces\n");
		globals.Append("  ptr ").Append(interfaces).Append(",\n");
		globals.Append("  ptr ").Append(vtable).Append(", ; virtual table\n");
		globals.Append("  ptr null, ; reflection\n");
		globals.Append("  i32 ").Append(gcRefCount.ToString(CultureInfo.InvariantCulture)).Append(", ; references the collector follows\n");
		globals.Append("  ptr ").Append(gcRefs).Append(",\n");
		globals.Append("  i32 ").Append(gcBoxOffset.ToString(CultureInfo.InvariantCulture)).Append(" ; where the value of a boxed value type starts\n");
		globals.Append("}, align 8\n");
	}

	/// <summary>A table of functions calls are dispatched through: one entry for each method, null for methods that are never called.</summary>
	private void EmitTable(LlvmModule module, string name, string? comment, IEnumerable<(ResolvedMethod? Implementation, string Comment)> entries)
	{
		var rows = entries.ToList();
		var globals = module.Globals;
		if (comment != null) globals.Append("; ").Append(Comment(comment)).Append('\n');
		globals.Append(name).Append(" = internal constant [").Append(rows.Count.ToString(CultureInfo.InvariantCulture)).Append(" x ptr] [\n");
		for (int i = 0; i != rows.Count; ++i)
		{
			globals.Append("  ptr ").Append(TableEntry(module, rows[i].Implementation)).Append(i + 1 != rows.Count ? ", ; " : " ; ").Append(Comment(rows[i].Comment)).Append('\n');
		}
		globals.Append("], align 8\n");
	}

	private string TableEntry(LlvmModule module, ResolvedMethod? implementation)
	{
		// methods that are never called have no function; neither do abstract ones
		if (implementation == null || !implementation.IsReachable || !LlvmEmitState.HasFunction(implementation)) return "null";

		// Methods of value types take the address of the value, and tables are called with the boxed object
		if (implementation.DeclaringType.IsValueType) throw LlvmEmitState.NotSupported("Virtual and interface methods of value types are");
		return state.Function(module, implementation);
	}

	/// <summary>
	/// The interfaces of the program a type can be used through because of variance: it implements another
	/// interface made of the same generic interface, with type arguments that can stand for theirs.
	/// </summary>
	private List<ResolvedType> VariantInterfaces(ResolvedType type)
	{
		if (variantInterfaces == null)
		{
			variantInterfaces = [];
			foreach (var used in state.Program.UsedTypes)
			{
				if (!used.RequiresRuntimeType || !used.IsVariantTarget || !used.IsVariantInterface) continue;
				if (!variantInterfaces.TryGetValue(used.Definition!, out var list)) variantInterfaces.Add(used.Definition!, list = []);
				list.Add(used);
			}
		}

		var result = new List<ResolvedType>();
		if (variantInterfaces.Count == 0) return result;

		if (type.IsVariantInterface) Add(type);
		foreach (var implemented in type.Interfaces)
		{
			if (implemented.IsVariantInterface) Add(implemented);
		}
		return result;

		void Add(ResolvedType implemented)
		{
			if (!variantInterfaces.TryGetValue(implemented.Definition!, out var candidates)) return;
			foreach (var candidate in candidates)
			{
				if (candidate == type || result.Contains(candidate) || type.Interfaces.Contains(candidate) || type.FindVariantOf(candidate) == null) continue;
				result.Add(candidate);
			}
		}
	}

	/// <summary>What System.Type.IsPrimitive says.</summary>
	private static bool IsPrimitive(ResolvedType type) => type.Kind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Char
		or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16
		or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64
		or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr or ResolvedTypeKind.Single or ResolvedTypeKind.Double;

	/// <summary>Text that is safe inside a comment of one line.</summary>
	private static string Comment(string text) => text.ReplaceLineEndings(" ");
}
