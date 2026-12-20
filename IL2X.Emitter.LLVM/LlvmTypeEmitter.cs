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
internal sealed partial class LlvmTypeEmitter
{
	/// <summary>The longest name a module gets from its type. A longer one is cut and ends in the number of the type, as the files of the C target do.</summary>
	private const int MaxModuleNameLength = 80;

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

		// the name of a generic instantiation can be longer than the name of a file may be
		var module = new LlvmModule(name.Length <= MaxModuleNameLength ? name : name[..(MaxModuleNameLength - 10)].TrimEnd('_') + "_" + type.Id.ToString(CultureInfo.InvariantCulture));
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
			// il2x_static_init (il2x_runtime.h) runs the constructor once and, with threads, makes other
			// threads wait until it has finished. A constructor that throws has failed, as in .NET: the
			// runtime keeps a TypeInitializationException for the type in the variable it is given here,
			// and every access to the type throws it.
			string flag = names.StaticInitFlag(type), run = names.StaticInitFunction(type), failure = flag + "_failure", guarded = run + "_guarded";
			module.Define(flag);
			module.Define(run);
			module.Define(failure);
			module.Define(guarded);
			module.Globals.Append('@').Append(flag).Append(" = global i8 0, align 1\n");
			module.Globals.Append('@').Append(failure).Append(" = internal global ptr null, align 8\n");
			string typeName = state.Target.StripTypeNames ? "null" : Text(module, type.FullName);

			// The runtime has to hear of it when an exception ends the constructor, and no exception may
			// pass through it: the constructor is called through a function that catches what it throws,
			// has the exception for the type made (a function of the core library, which can throw as
			// well: then the type fails with that exception) and tells the runtime.
			var code = module.Functions;
			string failed = state.Runtime.Function(module, "il2x_static_init_failed"), caught = state.Runtime.Function(module, "il2x_unwind_caught");
			code.Append("\n; The static constructor of ").Append(Comment(type.FullName)).Append(" as the runtime calls it\n");
			code.Append("define internal void @").Append(guarded).Append("() #0 ").Append(state.Personality(module)).Append(" {\n");
			code.Append("entry:\n");

			// precise roots: the list of frames of the thread is set back to where it is now when an exception arrives here
			string Caught(string exception) => state.PreciseRoots
				? "  " + exception + " = load ptr, ptr " + state.Runtime.Global(module, "il2x_exception_current") + ", align 8\n"
					+ "  call void " + state.Runtime.Function(module, "il2x_gc_unwind_shadow") + "(ptr %frames)\n"
				: "  " + exception + " = call ptr " + caught + "()\n";
			if (state.PreciseRoots) code.Append("  %frames = call ptr ").Append(state.Runtime.Function(module, "il2x_gc_shadow_checkpoint")).Append("()\n");
			code.Append("  invoke void ").Append(state.Function(module, staticConstructor)).Append("()\n");
			code.Append("          to label %done unwind label %thrown\n");
			code.Append("done:\n");
			code.Append("  ret void\n");
			code.Append(state.CatchAll(module, "thrown"));
			code.Append(Caught("%exception"));
			code.Append("  %failure = invoke ptr ").Append(state.Runtime.Function(module, "il2x_static_init_failure")).Append("(ptr ").Append(typeName).Append(", ptr %exception)\n");
			code.Append("          to label %wrapped unwind label %unwrapped\n");
			code.Append("wrapped:\n");
			code.Append("  call void ").Append(failed).Append("(ptr %failure)\n");
			code.Append("  ret void\n");
			code.Append(state.CatchAll(module, "unwrapped"));
			code.Append(Caught("%other"));
			code.Append("  call void ").Append(failed).Append("(ptr %other)\n");
			code.Append("  ret void\n");
			code.Append("}\n");

			code.Append("\n; Runs the static constructor of ").Append(Comment(type.FullName)).Append(", or throws what the type has failed with\n");
			code.Append("define void @").Append(run).Append("() #0 {\n");
			code.Append("entry:\n");
			code.Append("  %failure = call ptr ").Append(state.Runtime.Function(module, "il2x_static_init")).Append("(ptr @").Append(flag).Append(", ptr @").Append(failure)
				.Append(", ptr @").Append(guarded).Append(", ptr ").Append(typeName).Append(")\n");
			code.Append("  %failed = icmp ne ptr %failure, null\n");
			code.Append("  br i1 %failed, label %throw, label %done\n");
			code.Append("throw:\n");
			code.Append("  call void ").Append(state.Runtime.Function(module, "il2x_unwind_throw")).Append("(ptr %failure) #1\n");
			code.Append("  unreachable\n");
			code.Append("done:\n");
			code.Append("  ret void\n}\n");
		}

		// ---- runtime description ----
		// the methods of a value type its tables name are called with the boxed value: through a function for each
		var thunks = new List<ResolvedMethod>();
		if (type.RequiresRuntimeType)
		{
			try
			{
				EmitRuntimeType(module, type, thunks);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message, type.FullName);
			}
		}

		// and so are the ones a delegate is made of
		foreach (var method in methods)
		{
			if (method.NeedsUnboxingEntry && LlvmEmitState.HasFunction(method) && !thunks.Contains(method)) thunks.Add(method);
		}
		foreach (var method in thunks) EmitUnboxThunk(module, method);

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
				if (method.Body != null) LlvmMethodEmitter.Emit(state, module, method);
				else EmitDelegateMethod(module, method);
			}
			catch (CompilationException exception)
			{
				state.Diagnostics.Error(exception.Message, method.FullName);
			}
		}

		foreach (var method in state.Program.GenericVirtualCalls)
		{
			if (method.DeclaringType == type) EmitGenericVirtualDispatcher(module, method);
		}
		return module;
	}

	private void EmitStaticField(LlvmModule module, ResolvedField field)
	{
		// The address of a function the linker binds (direct P/Invoke): the stub of the method calls the
		// function through this field like every other stub, but nothing looks the function up. The field
		// starts as the address of the function, which is declared here without its types: only its address
		// is taken, and the stub calls it with the types it passes. The name is an identifier of C, or the
		// method would not be a direct one.
		if (state.Types.GetDirectImport(field.Definition) is { } import)
		{
			state.DirectImports.Add(import);
			string variable = names.StaticField(field), function = "@" + import.Symbol;
			module.Define(variable);
			module.Declare(import.Symbol, "declare void " + function + "()");
			module.Globals.Append("; ").Append(Comment(import.Method.DeclaringType.FullName + "::" + import.Method.Name + " of " + import.Library)).Append('\n');
			module.Globals.Append('@').Append(variable).Append(" = global ptr ").Append(function).Append(", align 8\n");
			return;
		}

		// a thread static field is a place in the block of each thread (il2x_runtime.h): what the module has is where
		if (field.IsThreadStatic)
		{
			string offset = names.ThreadStaticOffset(field);
			module.Define(offset);
			module.Globals.Append('@').Append(offset).Append(" = global i64 0, align 8\n");
			return;
		}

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
	/// <param name="thunks">Takes the methods of the value type its tables name: the caller emits the functions the tables call them through.</param>
	public void EmitRuntimeType(LlvmModule module, ResolvedType type, List<ResolvedMethod>? thunks = null)
	{
		thunks ??= [];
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
				EmitTable(module, vtable, null, thunks, type.VTable.Select(slot => ((ResolvedMethod?)slot.Implementation, slot.Index.ToString(CultureInfo.InvariantCulture) + ": " + slot.Declaration.Name)));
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
					EmitTable(module, methods, implemented.FullName, thunks, implemented.InterfaceMethods.Select(method => (type.FindInterfaceImplementation(method), method.Name)));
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
					EmitTable(module, methods, variant.FullName, thunks, variant.InterfaceMethods.Select(method => (type.FindInterfaceImplementation(method), method.Name)));
					methodTables.Add(type.FindVariantOf(variant)!, methods);
				}
				maps.Add("{ ptr, ptr } { ptr " + state.TypeInfo(module, variant) + ", ptr " + methods + " }");
			}

			EmitInterfaceMaps(maps);
		}
		else if (state.Program.DynamicCastStarter != null && type.IsDynamicImplementation)
		{
			// An interface an object can name as its implementation of the interfaces it extends
			// (IDynamicInterfaceCastable): the methods it has for each of those, and in the place of the
			// virtual table of a class the ones for itself.
			if (type.InterfaceMethods.Count != 0)
			{
				vtable = "@" + name + "__vtable";
				EmitTable(module, vtable, null, thunks, type.InterfaceMethods.Select(method => (type.FindInterfaceImplementation(method), method.Name)));
			}

			var maps = new List<string>();
			foreach (var implemented in type.Interfaces)
			{
				if (!implemented.RequiresRuntimeType) continue;

				string methods = "null";
				if (implemented.InterfaceMethods.Count != 0)
				{
					methods = "@" + name + "__imap_" + maps.Count.ToString(CultureInfo.InvariantCulture);
					EmitTable(module, methods, implemented.FullName, thunks, implemented.InterfaceMethods.Select(method => (type.FindInterfaceImplementation(method), method.Name)));
				}
				maps.Add("{ ptr, ptr } { ptr " + state.TypeInfo(module, implemented) + ", ptr " + methods + " }");
			}
			EmitInterfaceMaps(maps);
		}
		else if ((state.ListsInterfaces || state.ComparesTypes) && type.Kind != ResolvedTypeKind.Void)
		{
			// a type without instances in a program that lists interfaces or compares types: what it implements, without anything to call
			var maps = type.Interfaces.Where(implemented => implemented.RequiresRuntimeType)
				.Select(implemented => "{ ptr, ptr } { ptr " + state.TypeInfo(module, implemented) + ", ptr null }").ToList();
			var variants = VariantInterfaces(type);
			if (variants.Count != 0) maps.Add("{ ptr, ptr } zeroinitializer");
			foreach (var variant in variants) maps.Add("{ ptr, ptr } { ptr " + state.TypeInfo(module, variant) + ", ptr null }");
			EmitInterfaceMaps(maps);
		}

		void EmitInterfaceMaps(List<string> maps)
		{
			if (maps.Count == 0) return;
			interfaces = "@" + name + "__interfaces";
			interfaceCount = maps.Count;
			globals.Append(interfaces).Append(" = internal constant [").Append(maps.Count.ToString(CultureInfo.InvariantCulture)).Append(" x { ptr, ptr }] [\n  ")
				.Append(string.Join(",\n  ", maps)).Append("\n], align 8\n");
		}

		string reflection = EmitTypeInfo(module, type, name);

		int size = 0;
		if (type.IsArray) size = LlvmLayout.ArrayHeaderSize;
		else if (type.IsValueType) size = state.Layout.BoxedSize(type);
		else if (type.Kind == ResolvedTypeKind.Class && !LlvmNames.IsStaticClass(type)) size = state.Layout.InstanceSize(type);

		uint flags = 0;

		// the size of an array type is where the elements start: behind the lengths of the dimensions in an
		// array of more than one, which its flags count (IL2X_TYPE_ARRAY_RANK of il2x_mdarray.h)
		if (type.IsMultiDimArray)
		{
			state.Runtime.UseMultiDimRank(type.ArrayRank);
			size = LlvmLayout.MultiDimDataOffset(type.ArrayRank);
			flags |= (uint)type.ArrayRank << 24;
		}

		if (!type.IsInterface && !type.InstanceContainsReferences) flags |= 0x1; // IL2X_TYPE_NO_REFERENCES
		if (type.IsValueType || type.Kind == ResolvedTypeKind.Void) flags |= 0x2; // IL2X_TYPE_VALUE_TYPE
		if (type.IsInterface) flags |= 0x4; // IL2X_TYPE_INTERFACE
		if (type.IsArray) flags |= 0x8; // IL2X_TYPE_ARRAY
		if (type.Kind == ResolvedTypeKind.Enum) flags |= 0x10; // IL2X_TYPE_ENUM
		if (type.IsAbstract && !type.IsInterface) flags |= 0x20; // IL2X_TYPE_ABSTRACT
		if (type.GenericArguments.Count != 0 && !type.IsArray) flags |= 0x40; // IL2X_TYPE_GENERIC
		if (IsPrimitive(type)) flags |= 0x80; // IL2X_TYPE_PRIMITIVE

		// a generic type without type arguments (typeof(List<>)): what the type is, said by its definition
		if (type.GenericDefinition is { } open)
		{
			flags = 0x40 | 0x800; // IL2X_TYPE_GENERIC | IL2X_TYPE_GENERIC_DEFINITION
			if (open.IsInterface) flags |= 0x4;
			else if (open.IsValueType) flags |= 0x2;
			if (open.IsEnum) flags |= 0x10;
			if (open.IsAbstract && !open.IsInterface) flags |= 0x20;
		}

		// a Nullable<T> names T where an array names its elements
		bool isNullable = TypeSystemContext.IsNullable(type);
		if (isNullable) flags |= 0x100; // IL2X_TYPE_NULLABLE
		if (ReflectionActivator(type) != null) flags |= 0x200; // IL2X_TYPE_REFLECTABLE
		if (state.TellsSealed && (type.GenericDefinition is { } sealable ? sealable.IsSealed : type.IsSealed)) flags |= 0x400; // IL2X_TYPE_SEALED
		if (state.CreatesUninitialized && type.IsConstructed && !type.IsArray && type != state.Types.String) flags |= 0x1000; // IL2X_TYPE_CREATED
		if (state.Program.FinalizerStarter != null && type.IsConstructed && type.HasFinalizer) flags |= 0x2000; // IL2X_TYPE_FINALIZABLE
		if (state.Program.DynamicCastStarter != null)
		{
			// a class whose objects are asked, and the interfaces such an object can be used through
			if (type.IsInterface ? state.Program.DynamicInterfaces.Contains(type)
				: type.IsConstructed && type.Kind == ResolvedTypeKind.Class && type.Interfaces.Contains(state.Types.DynamicCastable))
			{
				flags |= 0x4000; // IL2X_TYPE_DYNAMIC
			}
			if (type.IsDynamicImplementation) flags |= 0x8000; // IL2X_TYPE_DYNAMIC_IMPLEMENTATION
		}

		// which assembly defined the type, for programs that ask (System.Type.Assembly)
		flags |= (uint)state.AssemblyIndex(type) << 16; // IL2X_TYPE_ASSEMBLY_SHIFT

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
		int elementSize = type.IsArray ? state.Layout.SizeOf(type.ElementType!)
			: type.GenericDefinition is { } parameterized ? parameterized.GenericParameters.Count : 0;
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
		globals.Append("  ptr ").Append(reflection).Append(", ; reflection\n");
		globals.Append("  i32 ").Append(gcRefCount.ToString(CultureInfo.InvariantCulture)).Append(", ; references the collector follows\n");
		globals.Append("  ptr ").Append(gcRefs).Append(",\n");
		globals.Append("  i32 ").Append(gcBoxOffset.ToString(CultureInfo.InvariantCulture)).Append(" ; where the value of a boxed value type starts\n");
		globals.Append("}, align 8\n");
	}

	/// <summary>A table of functions calls are dispatched through: one entry for each method, null for methods that are never called.</summary>
	private void EmitTable(LlvmModule module, string name, string? comment, List<ResolvedMethod> thunks, IEnumerable<(ResolvedMethod? Implementation, string Comment)> entries)
	{
		var rows = entries.ToList();
		var globals = module.Globals;
		if (comment != null) globals.Append("; ").Append(Comment(comment)).Append('\n');
		globals.Append(name).Append(" = internal constant [").Append(rows.Count.ToString(CultureInfo.InvariantCulture)).Append(" x ptr] [\n");
		for (int i = 0; i != rows.Count; ++i)
		{
			globals.Append("  ptr ").Append(TableEntry(module, rows[i].Implementation, thunks)).Append(i + 1 != rows.Count ? ", ; " : " ; ").Append(Comment(rows[i].Comment)).Append('\n');
		}
		globals.Append("], align 8\n");
	}

	private string TableEntry(LlvmModule module, ResolvedMethod? implementation, List<ResolvedMethod> thunks)
	{
		// methods that are never called have no function; neither do abstract ones
		if (implementation == null || !implementation.IsReachable || !LlvmEmitState.HasFunction(implementation)) return "null";

		// Methods of value types take the address of the value, and tables are called with the boxed object
		if (implementation.DeclaringType.IsValueType)
		{
			if (!thunks.Contains(implementation)) thunks.Add(implementation);
			return state.UnboxThunk(module, implementation);
		}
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
