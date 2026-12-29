using System.Globalization;
using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.C;

/// <summary>State shared by the parts of the C emitter while one program is emitted.</summary>
internal sealed class CEmitState
{
	public CEmitState(CompiledProgram program, CTargetDescription target, DiagnosticBag diagnostics)
	{
		Program = program;
		Target = target;
		Diagnostics = diagnostics;
		Names = new CNames(program, target.MaxIdentifierLength);
		Strings = new CStringTable(this);
	}

	public CompiledProgram Program { get; }
	public CTargetDescription Target { get; }
	public DiagnosticBag Diagnostics { get; }
	public CNames Names { get; }
	public CStringTable Strings { get; }
	public TypeSystemContext Types => Program.Types;

	/// <summary>The SIMD level the program was compiled for.</summary>
	public SimdDescription Simd => Program.Simd;

	/// <summary>Native headers needed by the code generated since this was set (from NativeExtern attributes).</summary>
	public SortedSet<string>? NativeHeaders { get; set; }

	/// <summary>The code generated since this was reset refers to the string table.</summary>
	public bool UsesStrings { get; set; }

	/// <summary>The address fields of the P/Invoke methods the linker binds, as far as the program uses them.</summary>
	internal List<(ResolvedField Field, IL2X.Core.Interop.DirectImport Import)> DirectImports { get; } = [];

	private int nextDataId;

	/// <summary>Name for a constant data table; unique in the whole program so files can be merged.</summary>
	public string NewDataName() => "il2x_data_" + nextDataId++.ToString(CultureInfo.InvariantCulture);

	public void UseNativeHeader(string? header)
	{
		if (!string.IsNullOrEmpty(header)) NativeHeaders?.Add(header);
	}

	/// <summary>
	/// Whether the program can reach code that starts a thread (<c>il2x_thread_start</c> via
	/// <c>Thread.Start</c> / <c>UnsafeStart</c>, including ThreadPool/Task/Timer paths that call them).
	/// Uses the analyzer's reachable method set. Merely using <c>Thread</c> (<c>CurrentThread</c>,
	/// <c>Sleep</c>, …) does not count. When uncertain, callers should treat a positive
	/// <see cref="CUnit"/> <c>il2x_thread.h</c> include from a start call as on as well.
	/// </summary>
	public static bool ProgramCanStartThreads(CompiledProgram program, CTargetDescription target) => ThreadStarts.CanStartThreads(program.Methods, target.HostHasThreads);

	// ---- SIMD vectors ----

	/// <summary>
	/// Name of the native vector type a vector struct converts to in the SIMD level being emitted, as used
	/// by the IL2X_SIMD_VECTOR_* macros of il2x_simd.h; null when the level has no such type.
	///
	/// Vector128&lt;T&gt;, Vector256&lt;T&gt; and Vector512&lt;T&gt; are plain structs in generated code (so they need no SIMD support,
	/// have no alignment requirements and can live in arrays and objects like any other struct). Only where one
	/// is passed to a hardware intrinsic it is loaded into a register of the type the intrinsic takes; C compilers
	/// remove the copies. il2x_simd.h defines the two conversion functions per vector type.
	/// </summary>
	public string? NativeVectorKind(ResolvedType type)
	{
		if (!type.IsNativeVector || type.GenericArguments.Count != 1) return null;
		var simd = Simd;
		var element = type.GenericArguments[0].Kind;
		int bits = type.VectorBits;

		if (simd.IsX86)
		{
			string suffix = element switch
			{
				ResolvedTypeKind.Single => "",
				ResolvedTypeKind.Double => "D",
				_ => "I"
			};
			if (bits == 128 && (simd.IsSupported(InstructionSet.Sse2) || (suffix.Length == 0 && simd.IsSupported(InstructionSet.Sse)))) return "M128" + suffix;
			if (bits == 256 && simd.IsSupported(InstructionSet.Avx)) return "M256" + suffix;
			if (bits == 512 && simd.IsSupported(InstructionSet.Avx512F)) return "M512" + suffix;
			return null;
		}

		// ARM and RISC-V have one vector type for each element type, under the same names
		if (bits == 128 && ((simd.IsArm && simd.IsSupported(InstructionSet.AdvSimd)) || (simd.IsRiscV && simd.IsSupported(InstructionSet.RiscVVector))))
		{
			return element switch
			{
				ResolvedTypeKind.SByte => "S8X16",
				ResolvedTypeKind.Byte => "U8X16",
				ResolvedTypeKind.Int16 => "S16X8",
				ResolvedTypeKind.UInt16 => "U16X8",
				ResolvedTypeKind.Int32 => "S32X4",
				ResolvedTypeKind.UInt32 => "U32X4",
				ResolvedTypeKind.Int64 => "S64X2",
				ResolvedTypeKind.UInt64 => "U64X2",
				ResolvedTypeKind.IntPtr => simd.Is64Bit ? "S64X2" : "S32X4",
				ResolvedTypeKind.UIntPtr => simd.Is64Bit ? "U64X2" : "U32X4",
				ResolvedTypeKind.Single => "F32X4",
				ResolvedTypeKind.Double => simd.Is64Bit ? "F64X2" : null,
				_ => null
			};
		}

		// RISC-V with registers of 256 bits has the same for twice the width
		if (bits == 256 && simd.IsRiscV && simd.IsSupported(InstructionSet.RiscVVector256))
		{
			return element switch
			{
				ResolvedTypeKind.SByte => "S8X32",
				ResolvedTypeKind.Byte => "U8X32",
				ResolvedTypeKind.Int16 => "S16X16",
				ResolvedTypeKind.UInt16 => "U16X16",
				ResolvedTypeKind.Int32 => "S32X8",
				ResolvedTypeKind.UInt32 => "U32X8",
				ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr => "S64X4",
				ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr => "U64X4",
				ResolvedTypeKind.Single => "F32X8",
				ResolvedTypeKind.Double => "F64X4",
				_ => null
			};
		}

		// NEON has the same for half the width, which is Vector64<T>: the methods of the ARM classes take and return it
		if (bits == 64 && simd.IsArm && simd.IsSupported(InstructionSet.AdvSimd))
		{
			return element switch
			{
				ResolvedTypeKind.SByte => "S8X8",
				ResolvedTypeKind.Byte => "U8X8",
				ResolvedTypeKind.Int16 => "S16X4",
				ResolvedTypeKind.UInt16 => "U16X4",
				ResolvedTypeKind.Int32 => "S32X2",
				ResolvedTypeKind.UInt32 => "U32X2",
				ResolvedTypeKind.Int64 => "S64X1",
				ResolvedTypeKind.UInt64 => "U64X1",
				ResolvedTypeKind.Single => "F32X2",
				ResolvedTypeKind.Double => simd.Is64Bit ? "F64X1" : null,
				_ => null
			};
		}
		return null;
	}

	/// <summary>Turns the header of a NativeExtern attribute into an include directive.</summary>
	public static string IncludeDirective(string header)
	{
		return header.StartsWith('<') || header.StartsWith('"') ? "#include " + header : "#include \"" + header + "\"";
	}

	/// <summary>Asm.js thread-emulation resumable method ABI is active when the emulation gate is on.</summary>
	public bool ResumableEmit => Target.ThreadEmulation;

	/// <summary>
	/// Whether this method uses the resumable frame ABI. Under <see cref="CEmitState.ResumableEmit"/> every
	/// managed method with a generated body uses that ABI — CoreLib included (Monitor, WaitHandle, Thread, …).
	/// NativeExport methods keep the ordinary C signature (runtime macros / throw helpers call them by name).
	/// Native or calli entry uses <see cref="ResolvedMethod.NeedsManagedEntryStub"/> wrappers.
	/// </summary>
	public bool UsesResumableAbi(ResolvedMethod method) =>
		ResumableEmit && HasFunction(method) && method.GetNativeExport(NativeTarget.C) == null;

	/// <summary>C name of the per-method frame struct used when <see cref="ResumableEmit"/> is on.</summary>
	public string FrameTypeName(ResolvedMethod method) => Names.Method(method) + "_frame";

	/// <summary>Header-visible prefix of a resumable frame (base, return slot, parameters) for cross-TU call setup.</summary>
	public string CallFrameTypeName(ResolvedMethod method) => Names.Method(method) + "_callframe";

	/// <summary>Exported <c>sizeof</c> of the full method frame (defined next to the method body).</summary>
	public string FrameBytesName(ResolvedMethod method) => Names.Method(method) + "_frame_bytes";

	/// <summary>Appends the call-frame typedef (base + ret + params) used by callers to fill arguments.</summary>
	public void AppendCallFrameTypedef(ResolvedMethod method, StringBuilder output, HashSet<ResolvedType>? completeTypes = null)
	{
		void NeedComplete(ResolvedType type)
		{
			type = RootType(type);
			if (type.Kind == ResolvedTypeKind.Struct || type.IsValueType) completeTypes?.Add(type);
		}

		output.Append("typedef struct ").Append(CallFrameTypeName(method)).Append("\n{\n");
		output.Append("\til2x_resumable_frame base;\n");
		if (method.ReturnType.Kind != ResolvedTypeKind.Void)
		{
			NeedComplete(method.ReturnType);
			output.Append('\t').Append(Names.CType(method.ReturnType)).Append(" il2x_ret;\n");
		}
		if (!method.IsStatic)
		{
			NeedComplete(method.ThisType!);
			output.Append('\t').Append(Names.CType(method.ThisType!)).Append(" self;\n");
		}
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
		{
			NeedComplete(method.ParameterTypes[i]);
			output.Append('\t').Append(Names.CType(method.ParameterTypes[i])).Append(" p")
				.Append(i.ToString(CultureInfo.InvariantCulture)).Append(";\n");
		}
		output.Append("} ").Append(CallFrameTypeName(method)).Append(";\n");
	}

	private static ResolvedType RootType(ResolvedType type)
	{
		while (type.Kind is ResolvedTypeKind.Pointer or ResolvedTypeKind.ByRef) type = type.ElementType!;
		return type;
	}

	/// <summary>C parameter types of a method, the receiver included. <paramref name="receiverType"/> replaces the type of 'this'.</summary>
	public string ParameterTypes(ResolvedMethod method, string? receiverType = null)
	{
		if (UsesResumableAbi(method)) return "il2x_resumable_frame*";
		return OrdinaryParameterTypes(method, receiverType);
	}

	/// <summary>Ordinary C parameter list (ignores resumable ABI) for managed-entry stubs and non-resumable callers.</summary>
	public string OrdinaryParameterTypes(ResolvedMethod method, string? receiverType = null)
	{
		var builder = new StringBuilder();
		if (!method.IsStatic) builder.Append(receiverType ?? Names.CType(method.ThisType!));
		foreach (var parameter in method.ParameterTypes)
		{
			if (builder.Length != 0) builder.Append(", ");
			builder.Append(Names.CType(parameter));
		}
		return builder.Length == 0 ? "void" : builder.ToString();
	}

	/// <summary>C-ABI prototype of a <see cref="ResolvedMethod.NeedsManagedEntryStub"/> wrapper.</summary>
	public string ManagedEntryStubPrototype(ResolvedMethod method)
	{
		string parameters = OrdinaryParameterTypes(method);
		var builder = new StringBuilder();
		builder.Append(Names.CType(method.ReturnType)).Append(' ').Append(Names.ManagedEntryStub(method)).Append('(');
		if (!method.IsStatic)
		{
			builder.Append(Names.CType(method.ThisType!)).Append(" self");
			for (int i = 0; i != method.ParameterTypes.Count; ++i)
				builder.Append(", ").Append(Names.CType(method.ParameterTypes[i])).Append(" p").Append(i.ToString(CultureInfo.InvariantCulture));
		}
		else
		{
			for (int i = 0; i != method.ParameterTypes.Count; ++i)
			{
				if (i != 0) builder.Append(", ");
				builder.Append(Names.CType(method.ParameterTypes[i])).Append(" p").Append(i.ToString(CultureInfo.InvariantCulture));
			}
			if (method.ParameterTypes.Count == 0) builder.Append("void");
		}
		return builder.Append(')').ToString();
	}

	/// <summary>Parameters of the function that dispatches a generic virtual method: the receiver as an object, then the declared parameters.</summary>
	public string DispatcherPrototype(ResolvedMethod method)
	{
		if (ResumableEmit)
			return "int " + Names.GenericVirtualDispatcher(method) + "(il2x_resumable_frame* bf)";

		var builder = new StringBuilder();
		builder.Append(Names.CType(method.ReturnType)).Append(' ').Append(Names.GenericVirtualDispatcher(method)).Append("(il2x_object* self");
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
		{
			builder.Append(", ").Append(Names.CType(method.ParameterTypes[i])).Append(" p").Append(i.ToString(CultureInfo.InvariantCulture));
		}
		return builder.Append(')').ToString();
	}

	/// <summary>The program uses System.Type or the members of enums, so runtime type descriptions carry the details reflection needs.</summary>
	public bool UsesReflection => usesReflection ??= Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C)?.Header == CRuntimeFiles.ReflectionHeader);

	private bool? usesReflection;

	/// <summary>The program lists the fields of types (System.Type.GetFields), so the types carry field tables.</summary>
	public bool ListsFields => listsFields ??= Types.FieldTableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? listsFields;

	/// <summary>The program asks types whether they are sealed (System.Type.IsSealed), so the types say it.</summary>
	public bool TellsSealed => tellsSealed ??= Types.SealedLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? tellsSealed;

	/// <summary>The program makes objects of types it only knows at run time without a constructor (RuntimeHelpers.GetUninitializedObject), so the types say whether the program has objects of them.</summary>
	public bool CreatesUninitialized => createsUninitialized ??= Types.UninitializedLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? createsUninitialized;

	/// <summary>The program lists the interfaces of types (System.Type.GetInterfaces), so every described type names all of its interfaces.</summary>
	public bool ListsInterfaces => listsInterfaces ??= Types.InterfaceTableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? listsInterfaces;

	private Dictionary<Mono.Cecil.TypeDefinition, List<ResolvedType>>? variantInterfaces;

	/// <summary>
	/// The interfaces with variant type parameters that are cast to, called through or named with typeof, by the generic interface
	/// they are made of: a type that implements another one of the same generic interface can be one of them.
	/// </summary>
	public IReadOnlyDictionary<Mono.Cecil.TypeDefinition, List<ResolvedType>> VariantInterfaces
	{
		get
		{
			if (variantInterfaces != null) return variantInterfaces;
			variantInterfaces = [];
			foreach (var type in Program.UsedTypes)
			{
				if (!type.RequiresRuntimeType || !type.IsVariantTarget || !type.IsVariantInterface) continue;
				if (!variantInterfaces.TryGetValue(type.Definition!, out var list)) variantInterfaces.Add(type.Definition!, list = []);
				list.Add(type);
			}
			return variantInterfaces;
		}
	}

	/// <summary>
	/// The program asks whether a type can be assigned to another (System.Type.IsAssignableFrom), so a type
	/// without instances names the interfaces it implements among those the program describes.
	/// </summary>
	public bool ComparesTypes => comparesTypes ??= Types.TypeAssignableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? comparesTypes;

	/// <summary>The program asks delegates for their methods (System.Delegate.Method), so it carries the table of the methods delegates are made of.</summary>
	public bool DescribesMethods => describesMethods ??= Types.MethodTableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? describesMethods;

	/// <summary>
	/// Code of the program reads the table of described methods (il2x_method.h) although nothing is in it: a
	/// question about a method that cannot be answered before the program runs. The table has to be there.
	/// </summary>
	public bool ReadsMethodTable => readsMethodTable ??= CallsNativeOf(Types.MethodTableLookup);

	private bool? readsMethodTable;

	/// <summary>Like <see cref="ReadsMethodTable"/>, for the table of the members of the reflectable types (il2x_member.h).</summary>
	public bool ReadsMemberTable => readsMemberTable ??= CallsNativeOf(Types.MemberTableLookup);

	private bool? readsMemberTable;

	/// <summary>Whether the program calls a native function of the class a table lookup is declared in.</summary>
	private bool CallsNativeOf(ResolvedMethod? lookup)
	{
		if (lookup == null) return false;
		var native = lookup.DeclaringType;
		foreach (var method in Program.Methods)
		{
			if (method.DeclaringType == native && !method.HasILBody) return true;
		}
		return false;
	}

	/// <summary>The program asks types it only knows at run time for their members, so it carries the table of the members of its reflectable types.</summary>
	public bool ReflectsMembers => reflectsMembers ??= Types.MemberTableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? reflectsMembers;

	/// <summary>The program asks types it only knows at run time for their methods and constructors, so its reflectable types keep theirs.</summary>
	public bool ReflectsMethods => reflectsMethods ??= (Types.MemberMethodsLookup is { } lookup && Program.Methods.Contains(lookup)) || ReflectsProperties || ReflectsEvents;

	private bool? reflectsMethods;

	/// <summary>The program asks types it only knows at run time for their properties, so its reflectable types keep theirs, and their methods for the accessors.</summary>
	public bool ReflectsProperties => reflectsProperties ??= Types.MemberPropertiesLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? reflectsProperties;

	/// <summary>The program asks types it only knows at run time for their events, so its reflectable types keep theirs, and their methods for the ones that add and remove handlers.</summary>
	public bool ReflectsEvents => reflectsEvents ??= Types.MemberEventsLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? reflectsEvents;

	/// <summary>The program asks types what generic type they were made of or makes instantiations of generic types, so it has the table of the instantiations of generic types.</summary>
	public bool DescribesGenerics => describesGenerics ??= (Types.GenericTableLookup is { } lookup && Program.Methods.Contains(lookup))
		|| (Types.GenericTableMaker is { } maker && Program.Methods.Contains(maker));

	private bool? describesGenerics;

	/// <summary>The program finds array types by their element type at run time, so it has the table of its array types.</summary>
	public bool FindsArrayTypes => findsArrayTypes ??= Types.ArrayTypeTableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? findsArrayTypes;

	/// <summary>
	/// The program makes delegates of methods and of delegate types it only knows at run time
	/// (MethodInfo.CreateDelegate), so it has the table of its delegate types.
	/// </summary>
	public bool BindsDelegates => bindsDelegates ??= Types.DelegateTypeLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? bindsDelegates;

	/// <summary>Like <see cref="ReadsMethodTable"/>, for the table of the delegate types (il2x_delegate.h).</summary>
	public bool ReadsDelegateTable => readsDelegateTable ??= CallsNativeOf(Types.DelegateTypeLookup);

	private bool? readsDelegateTable;

	/// <summary>Whether the program finds types by a name of the running program (Type.GetType, Assembly.GetType) and needs the table of its types for it.</summary>
	public bool FindsTypesByName => findsTypesByName ??= Types.TypeNameTableLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? findsTypesByName;

	/// <summary>
	/// The program makes instantiations of generic methods at run time (MethodInfo.MakeGenericMethod), so its
	/// reflectable types list their generic methods and it has the table of the instantiations of those.
	/// </summary>
	public bool MakesGenericMethods => makesGenericMethods ??= Types.GenericMethodLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? makesGenericMethods;

	/// <summary>Like <see cref="ReadsMethodTable"/>, for the table of the instantiations of generic methods (il2x_genericmethod.h).</summary>
	public bool ReadsGenericMethodTable => readsGenericMethodTable ??= CallsNativeOf(Types.GenericMethodLookup);

	private bool? readsGenericMethodTable;

	/// <summary>The program asks types it only knows at run time for their attributes, so its reflectable types keep theirs.</summary>
	public bool ReflectsAttributes => reflectsAttributes ??= Types.MemberAttributesLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? reflectsAttributes;

	/// <summary>The program asks for what the .NET SDK wrote for COM interfaces and classes, so it has the table of il2x_com_details.h.</summary>
	public bool FindsComDetails => findsComDetails ??= Types.ComDetailsLookup is { } lookup && Program.Methods.Contains(lookup);

	private bool? findsComDetails;

	// ---- assemblies ----

	/// <summary>The program uses System.Reflection.Assembly, so it carries the table of its assemblies and types say which one defined them.</summary>
	public bool UsesAssemblies => usesAssemblies ??= Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C)?.Header == CRuntimeFiles.AssemblyHeader);

	/// <summary>The program reads manifest resources, so it carries them.</summary>
	public bool UsesResources => usesResources ??= Program.Methods.Any(method =>
		method.GetNativeExtern(NativeTarget.C) is { Header: CRuntimeFiles.AssemblyHeader } native && native.Name.StartsWith(CRuntimeFiles.ResourceFunctionPrefix, StringComparison.Ordinal));

	private bool? usesAssemblies;
	private bool? usesResources;
	private List<Mono.Cecil.AssemblyDefinition>? assemblies;

	/// <summary>The assemblies of the program in the order of the assembly table: the core library first, the others by name.</summary>
	public IReadOnlyList<Mono.Cecil.AssemblyDefinition> Assemblies
	{
		get
		{
			if (assemblies == null)
			{
				var loader = Types.Loader;
				assemblies = [loader.CoreLib];
				assemblies.AddRange(loader.Assemblies.Where(assembly => assembly != loader.CoreLib).OrderBy(assembly => assembly.Name.Name, StringComparer.Ordinal));
			}
			return assemblies;
		}
	}

	/// <summary>
	/// The index of the assembly that defined a type in the assembly table; 0 (the core library) in programs
	/// without the table and for types the compiler made up. Arrays belong to the assembly of their elements.
	/// </summary>
	public int AssemblyIndex(ResolvedType type)
	{
		if (!UsesAssemblies) return 0;
		while (type.Definition == null && type.ElementType != null) type = type.ElementType;

		var assembly = (type.Definition ?? type.GenericDefinition)?.Module?.Assembly;
		if (assembly == null) return 0;
		for (int i = 0; i != Assemblies.Count; ++i)
		{
			if (Assemblies[i] == assembly) return i;
		}
		return 0;
	}

	/// <summary>The C function pointer type to cast to before calling a method through a table.</summary>
	public string FunctionPointerType(ResolvedMethod method, string? receiverType = null)
	{
		if (UsesResumableAbi(method)) return "il2x_resumable_fn";
		return Names.CType(method.ReturnType) + " (*)(" + ParameterTypes(method, receiverType) + ")";
	}

	public string Prototype(ResolvedMethod method)
	{
		if (UsesResumableAbi(method))
			return NoInlining(method) + "int " + CallingConvention(method) + Names.Method(method) + "(il2x_resumable_frame* bf)";
		return NoInlining(method) + Names.CType(method.ReturnType) + " " + CallingConvention(method) + Names.Method(method) + "(" + ParameterTypes(method) + ")";
	}

	/// <summary>
	/// What stands in front of the function of a method marked [MethodImpl(MethodImplOptions.NoInlining)], in
	/// its declaration and in its definition: IL2X_NOINLINE of il2x_platform.h, which keeps the C compiler
	/// from copying the function into its callers. The inliner of IL2X leaves such a method alone already;
	/// the C compiler sees the callers too where the program is one C file or is optimized when it is linked.
	/// Empty for every other method.
	/// </summary>
	public static string NoInlining(ResolvedMethod method) => method.Definition.NoInlining ? "IL2X_NOINLINE " : "";

	/// <summary>
	/// The calling convention keyword of a function native code calls (the entry points generated for delegates
	/// that are passed to native code, see InteropStubGenerator); empty for every other method.
	/// </summary>
	public static string CallingConvention(ResolvedMethod method) => method.Definition.CallingConvention switch
	{
		Mono.Cecil.MethodCallingConvention.C => "IL2X_CDECL ",
		Mono.Cecil.MethodCallingConvention.StdCall => "IL2X_STDCALL ",
		Mono.Cecil.MethodCallingConvention.ThisCall => "IL2X_THISCALL ",
		Mono.Cecil.MethodCallingConvention.FastCall => "IL2X_FASTCALL ",
		Mono.Cecil.MethodCallingConvention.Unmanaged => "IL2X_CALL_UNMANAGED ",
		_ => ""
	};

	/// <summary>
	/// Whether the emitter writes a C function for the method. Methods mapped to native functions, intrinsics
	/// and abstract methods have none.
	/// </summary>
	public static bool HasFunction(ResolvedMethod method)
	{
		if (method.GetNativeExtern(NativeTarget.C) != null) return false;

		// an intrinsic with a body is an optional one: calls the compiler did not replace run the body
		return method.HasILBody || method.IsRuntimeImplemented;
	}

	// ---- literals ----

	public static string Int32Literal(int value)
	{
		if (value == int.MinValue) return "(-2147483647 - 1)";
		string text = value.ToString(CultureInfo.InvariantCulture);
		return value < 0 ? "(" + text + ")" : text;
	}

	public static string Int64Literal(long value)
	{
		if (value == long.MinValue) return "(-IL2X_I64_C(9223372036854775807) - 1)";
		if (value < 0) return "(-IL2X_I64_C(" + (-value).ToString(CultureInfo.InvariantCulture) + "))";
		return "IL2X_I64_C(" + value.ToString(CultureInfo.InvariantCulture) + ")";
	}

	/// <summary>A floating point constant, or null when the value has no literal in C89 (NaN and infinities).</summary>
	public static string? FloatLiteral(double value, bool single)
	{
		if (double.IsNaN(value) || double.IsInfinity(value)) return null;

		// the shortest text that reads back as the same value
		string text = single
			? ((float)value).ToString("R", CultureInfo.InvariantCulture)
			: value.ToString("R", CultureInfo.InvariantCulture);

		bool negative = text.StartsWith('-');
		if (negative) text = text[1..];
		// The largest float: its shortest text (3.4028235E+38) names a number above it, which rounds to it. The
		// C compilers of Visual Studio 2017 and 2019, which build the programs for the Windows versions before
		// win-10, refuse a constant above the largest float before they round it ("constant too big"). This
		// is the text of FLT_MAX in their float.h, a number below it that rounds to it too. No other float
		// has a shortest text above the largest one.
		if (single && Math.Abs((float)value) == float.MaxValue) text = "3.402823466E+38";
		if (!text.Contains('.') && !text.Contains('E')) text += ".0";
		if (single) text += "f";
		return negative ? "(-" + text + ")" : text;
	}

	public static string StringLiteral(string text)
	{
		var builder = new StringBuilder("\"");
		foreach (byte b in Encoding.UTF8.GetBytes(text))
		{
			if (b == '"' || b == '\\') builder.Append('\\').Append((char)b);
			else if (b == '?') builder.Append("\\?"); // no trigraphs
			else if (b >= 0x20 && b < 0x7F) builder.Append((char)b);
			else builder.Append('\\').Append(Convert.ToString(b, 8).PadLeft(3, '0'));
		}
		return builder.Append('"').ToString();
	}
}
