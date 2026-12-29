using System.Globalization;
using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.Interop;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>What the parts of the LLVM emitter share while one program is generated.</summary>
internal sealed class LlvmEmitState
{
	public LlvmEmitState(CompiledProgram program, LlvmTargetDescription target, DiagnosticBag diagnostics)
	{
		Calls = new LlvmCallRules(this, target.Platform.IsWindows, target.Architecture, target.Platform.IsMacOs, target.Llvm);
		Program = program;
		Target = target;
		Diagnostics = diagnostics;
		Names = new LlvmNames(program);
		Strings = new LlvmStringTable(this);
		Bridge = new LlvmBridge(this);
		Threads = ThreadStarts.CanStartThreads(program.Methods);
		Runtime = new LlvmRuntime(Threads, program.Simd, target.Llvm, target.Architecture == TargetArchitecture.RiscV64);
	}

	public CompiledProgram Program { get; }
	public TypeSystemContext Types => Program.Types;
	public LlvmTargetDescription Target { get; }
	public DiagnosticBag Diagnostics { get; }
	public LlvmNames Names { get; }
	public LlvmLayout Layout { get; } = new();
	public LlvmRuntime Runtime { get; }
	public LlvmStringTable Strings { get; }
	public LlvmBridge Bridge { get; }

	public bool PortableGc => Target.GarbageCollector == LlvmGarbageCollector.Portable;

	/// <summary>
	/// The methods of the program keep lists of the references they hold (<c>--gc-roots precise</c>, see
	/// LlvmMethodEmitter.Roots.cs), and the collector reads those instead of the stacks.
	/// </summary>
	public bool PreciseRoots => PortableGc && Target.PreciseRoots;

	/// <summary>
	/// A thread that leaves for native code saves its registers through a function without a frame, which
	/// the method itself calls (<c>IL2X_GC_NATIVE_CAPTURE</c> of il2x_gc.h): where the collector reads the
	/// stacks, on every processor this target builds for. <c>--define IL2X_GC_NO_NATIVE_CAPTURE</c> builds
	/// the runtime without it, and il2x_layout_check.c does not compile when the two disagree.
	/// </summary>
	public bool NativeCapture => !PreciseRoots && !Target.Defines.Contains("IL2X_GC_NO_NATIVE_CAPTURE");

	/// <summary>
	/// Negative control of <see cref="PreciseRoots"/> (<c>--define IL2X_GC_NEG_NO_ROOT_SLOTS</c>): every frame
	/// says that it has no slots, so a collection frees what only a variable of a method refers to.
	/// </summary>
	public bool NoRootSlots => Target.Defines.Contains("IL2X_GC_NEG_NO_ROOT_SLOTS");

	/// <summary>
	/// With <c>IL2X_GC_NEG_NEVER_COLLECTS</c> every method of the program counts as one no collection can
	/// start in: the negative control of <see cref="NeverCollect"/>.
	/// </summary>
	public bool AllNeverCollect => Target.Defines.Contains("IL2X_GC_NEG_NEVER_COLLECTS");

	/// <summary>
	/// With <c>IL2X_GC_NEG_LOOP_CHECKS</c> the question of a loop whether a collection waits does not count as
	/// a place a collection starts in: the negative control of the frames of methods with loops, in a program
	/// with threads.
	/// </summary>
	public bool LoopChecksUncounted => Target.Defines.Contains("IL2X_GC_NEG_LOOP_CHECKS");

	/// <summary>
	/// With <c>IL2X_GC_NEG_RETURN_UNROOTED</c> the value a function returns is not kept while its frame
	/// leaves the list of the thread: the negative control of that slot, in a program with threads.
	/// </summary>
	public bool ReturnsUnrooted => Target.Defines.Contains("IL2X_GC_NEG_RETURN_UNROOTED");

	/// <summary>What the callers of a method have to know of it for precise roots.</summary>
	public sealed class RootSummaryOf
	{
		/// <summary>It calls something a collection can start in that is no method of the program called by name, or it has handlers.</summary>
		public bool Collects;

		/// <summary>On a way to a throw that leaves it, it calls something and can still use an address it was given.</summary>
		public bool ThrowsWithAddresses;

		/// <summary>It has variables whose addresses it passes to the methods it calls.</summary>
		public bool PassesAddresses;

		/// <summary>The methods of the program it calls by name.</summary>
		public HashSet<string> Callees { get; } = new(StringComparer.Ordinal);
	}

	private readonly Dictionary<string, RootSummaryOf> rootSummaries = new(StringComparer.Ordinal);
	private HashSet<string>? neverCollect, neverCollectOrPass;

	/// <summary>The functions of methods that are written when every method has its summary.</summary>
	public List<Action> DeferredFunctions { get; } = [];

	public RootSummaryOf RootSummary(string function)
	{
		if (neverCollect != null) throw new CompilationException($"Internal error: the method '{function}' is written after the methods no collection can start in were decided");
		if (!rootSummaries.TryGetValue(function, out var summary)) rootSummaries.Add(function, summary = new RootSummaryOf());
		return summary;
	}

	/// <summary>
	/// The methods no collection can start in, by the names of their functions: a method without handlers
	/// that calls nothing but methods of this set by name and functions that never collect. It calls nothing
	/// of the runtime that creates an object, runs a static constructor or leaves for native code, and
	/// nothing through a table or a pointer, except in a block that ends in a throw: a method without
	/// handlers does not go on after an exception, and neither do its callers of this set; a caller with
	/// handlers keeps what they read (<see cref="LlvmRootLiveness.InUseAt"/>).
	/// The set is the largest one there is, so methods that only call each other are in it.
	/// </summary>
	public HashSet<string> NeverCollect
	{
		get
		{
			if (neverCollect == null) FindNeverCollect();
			return neverCollect!;
		}
	}

	/// <summary>
	/// The methods of <see cref="NeverCollect"/> that also use no address they were given on a way to a throw
	/// on which something collects, themselves or through what they call: a variable whose address such a
	/// method is given is not used after a collection.
	/// </summary>
	public HashSet<string> NeverCollectOrPass
	{
		get
		{
			if (neverCollect == null) FindNeverCollect();
			return neverCollectOrPass!;
		}
	}

	private void FindNeverCollect()
	{
		var never = new HashSet<string>(StringComparer.Ordinal);
		var strict = new HashSet<string>(StringComparer.Ordinal);
		foreach (var (function, summary) in rootSummaries)
		{
			if (AllNeverCollect || !summary.Collects) never.Add(function);
		}
		strict.UnionWith(never);

		bool changed = !AllNeverCollect;
		while (changed)
		{
			changed = false;
			foreach (var (function, summary) in rootSummaries)
			{
				if (!never.Contains(function)) continue;
				bool inStrict = strict.Contains(function);
				if (inStrict && (summary.ThrowsWithAddresses || !summary.Callees.IsSubsetOf(strict)))
				{
					strict.Remove(function);
					inStrict = false;
					changed = true;
				}

				// a method that would have to keep a variable for its callees is not in the set: a method of the set has no frame
				if (!summary.Callees.IsSubsetOf(never) || (summary.PassesAddresses && !inStrict))
				{
					never.Remove(function);
					strict.Remove(function);
					changed = true;
				}
			}
		}
		neverCollect = never;
		neverCollectOrPass = strict;

	}

	private readonly Dictionary<(LlvmModule, ResolvedType), string> rootOffsets = [];

	/// <summary>
	/// Where the references of a value of a struct type lie, as a constant of the module: what the frame of a
	/// method names for a variable of the type (ref_offsets of il2x_gc_typed_root).
	/// </summary>
	public string RootOffsets(LlvmModule module, ResolvedType type, out int count)
	{
		var offsets = Layout.ValueReferenceOffsets(type);
		count = offsets.Count;
		if (rootOffsets.TryGetValue((module, type), out string? known)) return known;

		string name = module.NewPrivateName("gcrefs");
		module.Globals.Append(name).Append(" = private unnamed_addr constant [").Append(count.ToString(CultureInfo.InvariantCulture)).Append(" x i32] [")
			.Append(string.Join(", ", offsets.Select(offset => "i32 " + offset.ToString(CultureInfo.InvariantCulture)))).Append("], align 4\n");
		rootOffsets.Add((module, type), name);
		return name;
	}

	/// <summary>The SIMD level the program was compiled for.</summary>
	public SimdDescription Simd => Program.Simd;

	/// <summary>The P/Invoke methods of the program the linker binds (direct P/Invoke): what has to be linked for it to build.</summary>
	public List<DirectImport> DirectImports { get; } = [];

	/// <summary>
	/// The program can start threads, so it is built with the thread safe runtime and its static constructors
	/// run once whatever thread comes first. The same question the analysis asks (see <see cref="ThreadStarts"/>).
	/// </summary>
	public bool Threads { get; }

	// ---- what the program asks types at run time, and so what their descriptions carry ----

	private bool? usesReflection, listsFields, tellsSealed, createsUninitialized, listsInterfaces, comparesTypes;

	/// <summary>The program uses System.Type or the members of enums, so runtime type descriptions carry the details reflection needs.</summary>
	public bool UsesReflection => usesReflection ??= Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C)?.Header == LlvmRuntimeFiles.ReflectionHeader);

	/// <summary>The program lists the fields of types (System.Type.GetFields), so the types carry field tables.</summary>
	public bool ListsFields => listsFields ??= Types.FieldTableLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program asks types whether they are sealed (System.Type.IsSealed), so the types say it.</summary>
	public bool TellsSealed => tellsSealed ??= Types.SealedLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program makes objects of types it only knows at run time without a constructor (RuntimeHelpers.GetUninitializedObject), so the types say whether the program has objects of them.</summary>
	public bool CreatesUninitialized => createsUninitialized ??= Types.UninitializedLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program lists the interfaces of types (System.Type.GetInterfaces), so every described type names all of its interfaces.</summary>
	public bool ListsInterfaces => listsInterfaces ??= Types.InterfaceTableLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>
	/// The program asks whether a type can be assigned to another (System.Type.IsAssignableFrom), so a type
	/// without instances names the interfaces it implements among those the program describes.
	/// </summary>
	public bool ComparesTypes => comparesTypes ??= Types.TypeAssignableLookup is { } lookup && Program.Methods.Contains(lookup);

	// ---- what the program asks at run time about methods, members and assemblies, and so which tables it has ----
	//
	// A table is part of a program whose code can reach the method of the core library that reads it
	// (TypeSystemContext names those). The questions are the ones the C emitter asks (CEmitState).

	private bool? describesMethods, readsMethodTable, readsMemberTable, reflectsMembers, reflectsMethods, reflectsProperties, reflectsEvents,
		describesGenerics, findsArrayTypes, bindsDelegates, readsDelegateTable, findsTypesByName, makesGenericMethods, readsGenericMethodTable,
		reflectsAttributes, findsComDetails, usesAssemblies, usesResources;

	private List<Mono.Cecil.AssemblyDefinition>? assemblies;

	/// <summary>The program asks delegates for their methods (System.Delegate.Method), so it carries the table of the methods delegates are made of.</summary>
	public bool DescribesMethods => describesMethods ??= Types.MethodTableLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>
	/// Code of the program reads the table of described methods (il2x_method.h) although nothing is in it: a
	/// question about a method that cannot be answered before the program runs. The table has to be there.
	/// </summary>
	public bool ReadsMethodTable => readsMethodTable ??= CallsNativeOf(Types.MethodTableLookup);

	/// <summary>Like <see cref="ReadsMethodTable"/>, for the table of the members of the reflectable types (il2x_member.h).</summary>
	public bool ReadsMemberTable => readsMemberTable ??= CallsNativeOf(Types.MemberTableLookup);

	/// <summary>The program asks types it only knows at run time for their members, so it carries the table of the members of its reflectable types.</summary>
	public bool ReflectsMembers => reflectsMembers ??= Types.MemberTableLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program asks types it only knows at run time for their methods and constructors, so its reflectable types keep theirs.</summary>
	public bool ReflectsMethods => reflectsMethods ??= (Types.MemberMethodsLookup is { } lookup && Program.Methods.Contains(lookup)) || ReflectsProperties || ReflectsEvents;

	/// <summary>The program asks types it only knows at run time for their properties, so its reflectable types keep theirs, and their methods for the accessors.</summary>
	public bool ReflectsProperties => reflectsProperties ??= Types.MemberPropertiesLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program asks types it only knows at run time for their events, so its reflectable types keep theirs, and their methods for the ones that add and remove handlers.</summary>
	public bool ReflectsEvents => reflectsEvents ??= Types.MemberEventsLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program asks types what generic type they were made of or makes instantiations of generic types, so it has the table of the instantiations of generic types.</summary>
	public bool DescribesGenerics => describesGenerics ??= (Types.GenericTableLookup is { } lookup && Program.Methods.Contains(lookup))
		|| (Types.GenericTableMaker is { } maker && Program.Methods.Contains(maker));

	/// <summary>The program finds array types by their element type at run time, so it has the table of its array types.</summary>
	public bool FindsArrayTypes => findsArrayTypes ??= Types.ArrayTypeTableLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>
	/// The program makes delegates of methods and of delegate types it only knows at run time
	/// (MethodInfo.CreateDelegate), so it has the table of its delegate types.
	/// </summary>
	public bool BindsDelegates => bindsDelegates ??= Types.DelegateTypeLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>Like <see cref="ReadsMethodTable"/>, for the table of the delegate types (il2x_delegate.h).</summary>
	public bool ReadsDelegateTable => readsDelegateTable ??= CallsNativeOf(Types.DelegateTypeLookup);

	/// <summary>Whether the program finds types by a name of the running program (Type.GetType, Assembly.GetType) and needs the table of its types for it.</summary>
	public bool FindsTypesByName => findsTypesByName ??= Types.TypeNameTableLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>
	/// The program makes instantiations of generic methods at run time (MethodInfo.MakeGenericMethod), so its
	/// reflectable types list their generic methods and it has the table of the instantiations of those.
	/// </summary>
	public bool MakesGenericMethods => makesGenericMethods ??= Types.GenericMethodLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>Like <see cref="ReadsMethodTable"/>, for the table of the instantiations of generic methods (il2x_genericmethod.h).</summary>
	public bool ReadsGenericMethodTable => readsGenericMethodTable ??= CallsNativeOf(Types.GenericMethodLookup);

	/// <summary>The program asks types it only knows at run time for their attributes, so its reflectable types keep theirs.</summary>
	public bool ReflectsAttributes => reflectsAttributes ??= Types.MemberAttributesLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program asks for what the .NET SDK wrote for COM interfaces and classes, so it has the table of il2x_com_details.h.</summary>
	public bool FindsComDetails => findsComDetails ??= Types.ComDetailsLookup is { } lookup && Program.Methods.Contains(lookup);

	/// <summary>The program uses System.Reflection.Assembly, so it carries the table of its assemblies and types say which one defined them.</summary>
	public bool UsesAssemblies => usesAssemblies ??= Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C)?.Header == LlvmRuntimeFiles.AssemblyHeader);

	/// <summary>The program reads manifest resources, so it carries them.</summary>
	public bool UsesResources => usesResources ??= Program.Methods.Any(method =>
		method.GetNativeExtern(NativeTarget.C) is { Header: LlvmRuntimeFiles.AssemblyHeader } native && native.Name.StartsWith(LlvmRuntimeFiles.ResourceFunctionPrefix, StringComparison.Ordinal));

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
		for (int i = 0; assembly != null && i != Assemblies.Count; ++i)
		{
			if (Assemblies[i] == assembly) return i;
		}
		return 0;
	}

	/// <summary>Whether the program calls a native function of the class a table lookup is declared in.</summary>
	private bool CallsNativeOf(ResolvedMethod? lookup)
	{
		if (lookup == null) return false;
		var native = lookup.DeclaringType;
		return Program.Methods.Any(method => method.DeclaringType == native && !method.HasILBody);
	}

	/// <summary>
	/// A generated method as an entry of a table of the runtime: the function native code calls, or null when
	/// the program does not contain it.
	/// </summary>
	public string GeneratedFunction(LlvmModule module, ResolvedMethod? method)
	{
		return method is { IsReachable: true } && HasFunction(method) ? Function(module, method) : "null";
	}

	/// <summary>What the emitter cannot generate yet: an error that names the feature, so that no program is built without it.</summary>
	public static CompilationException NotSupported(string what) => new(what + " not supported by the LLVM target yet");

	/// <summary>
	/// Whether the emitter writes a function for the method. Methods mapped to native functions, intrinsics
	/// and abstract methods have none.
	/// </summary>
	public static bool HasFunction(ResolvedMethod method)
	{
		if (method.GetNativeExtern(NativeTarget.C) != null) return false;

		// an intrinsic with a body is an optional one: calls the compiler did not replace run the body
		return method.HasILBody || method.IsRuntimeImplemented;
	}

	// ---- types of values ----

	/// <summary>
	/// The LLVM type of a value of the type. Integers have no sign in LLVM: whether a value is extended with
	/// its sign is said by the instruction that widens it, from the managed type (<see cref="IsUnsigned"/>).
	///
	/// A struct is the bytes it is made of ('[16 x i8]'): where its fields lie is worked out by
	/// <see cref="LlvmLayout"/> and not by LLVM. That is the type of the memory a struct lies in. Code never
	/// holds a struct as a value of LLVM; it holds the address of memory that has the value and copies the
	/// bytes (<see cref="IsInMemory"/>), as Clang does for the structs of C.
	/// </summary>
	public string ValueType(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Void: return "void";
			case ResolvedTypeKind.Boolean:
			case ResolvedTypeKind.SByte:
			case ResolvedTypeKind.Byte: return "i8";
			case ResolvedTypeKind.Char:
			case ResolvedTypeKind.Int16:
			case ResolvedTypeKind.UInt16: return "i16";
			case ResolvedTypeKind.Int32:
			case ResolvedTypeKind.UInt32: return "i32";
			case ResolvedTypeKind.Int64:
			case ResolvedTypeKind.UInt64:
			case ResolvedTypeKind.IntPtr:
			case ResolvedTypeKind.UIntPtr: return "i64";
			case ResolvedTypeKind.Single: return "float";
			case ResolvedTypeKind.Double: return "double";
			case ResolvedTypeKind.Enum: return ValueType(type.ElementType!);
			case ResolvedTypeKind.Struct: return "[" + Layout.SizeOf(type).ToString(CultureInfo.InvariantCulture) + " x i8]";
			default: return "ptr";
		}
	}

	/// <summary>Whether values of the LLVM type are handled through the address of the memory they lie in: the structs.</summary>
	public static bool IsInMemory(string valueType) => valueType.StartsWith('[');

	// ---- how values are passed ----
	//
	// Functions take and return values the way the C compiler of the platform passes the same values, so
	// that generated code and native code can call each other through function pointers and the bridge
	// without anything in between: LlvmCallRules has the rules of each platform.

	/// <summary>The calling rules of the platform the program is for.</summary>
	public LlvmCallRules Calls { get; }

	/// <summary>The parameters of a function that returns a value of the type, to ask how each is passed, in their order.</summary>
	public LlvmPassing NewPassing(ResolvedType returnType) => new(Calls, returnType);

	/// <summary>Whether a function returns a value of the type into memory its caller names with a hidden first argument.</summary>
	public bool ReturnsIntoMemory(ResolvedType type) => type.Kind == ResolvedTypeKind.Struct && Calls.Returned(type).ByAddress;

	/// <summary>The LLVM type of what a function returns for a value of the type; 'ptr' for a struct it returns into memory.</summary>
	public string ReturnedType(ResolvedType type) => Calls.Returned(type).Type;

	/// <summary>The result of a function as its signature begins: the type, behind what says that a small integer is returned widened.</summary>
	private string ResultOf(ResolvedType type)
	{
		string extension = Calls.Extension(type);
		return (extension.Length != 0 ? extension[1..] + " " : "") + ReturnedType(type);
	}

	/// <summary>How the parameters of the function of a method are passed, the receiver first.</summary>
	public IReadOnlyList<LlvmPassed> ParametersPassed(ResolvedMethod method)
	{
		var passing = NewPassing(method.ReturnType);
		return [.. ParameterTypes(method).Select(passing.Next)];
	}

	/// <summary>The hidden first argument of a function that returns a struct into memory of its caller, without the name of the value.</summary>
	public string ReturnBuffer(ResolvedType type)
	{
		return "ptr sret(" + ValueType(type) + ") align " + Layout.AlignOf(type).ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// 'RESULT (PARAMETERS)' of a function with the given result and parameters, with a name for each
	/// parameter when <paramref name="named"/>: '%sret' for the memory of the result and '%p0', '%p1', ... in
	/// the order of <paramref name="parameterTypes"/>. With <paramref name="ofC"/> it is the type Clang gives
	/// the function when it is written in C (<see cref="LlvmCallRules.PairOf"/>: each half of a pair is a
	/// parameter of its own there); such a type has no names. With <paramref name="vectorsAt"/> it is the
	/// type of the bridge function that takes the address of each vector struct, and first that of the memory
	/// for a vector it returns (<see cref="LlvmBridge.VectorsAt"/>).
	/// </summary>
	public string FunctionType(ResolvedType returnType, IEnumerable<ResolvedType> parameterTypes, string name, bool named, bool ofC = false, bool vectorsAt = false)
	{
		var builder = new StringBuilder();
		bool vectorResultAt = vectorsAt && returnType.IsNativeVector;
		bool returnsIntoMemory = !vectorResultAt && ReturnsIntoMemory(returnType);
		builder.Append(returnsIntoMemory || vectorResultAt ? "void" : ResultOf(returnType)).Append(' ').Append(name).Append('(');
		var passing = NewPassing(returnType);

		bool first = true;
		if (returnsIntoMemory)
		{
			builder.Append(ReturnBuffer(returnType));
			if (named) builder.Append(" %sret");
			first = false;
		}
		if (vectorResultAt)
		{
			builder.Append("ptr");
			first = false;
		}
		int index = 0;
		foreach (var parameterType in parameterTypes)
		{
			if (!first) builder.Append(", ");
			first = false;
			var passed = passing.Next(parameterType);
			if (vectorsAt && parameterType.IsNativeVector) builder.Append("ptr");
			else if (ofC && passed.Parts == null && LlvmCallRules.PairOf(passed.Type) is { } pair) builder.Append(pair[0]).Append(", ").Append(pair[1]);
			else builder.Append(passed.Text);
			if (named) builder.Append(" %p").Append(index.ToString(CultureInfo.InvariantCulture));
			++index;
		}
		return builder.Append(')').ToString();
	}

	/// <summary>Whether a value of the integer type is widened with zeros, as C does for its unsigned types.</summary>
	public static bool IsUnsigned(ResolvedType type)
	{
		return type.Kind switch
		{
			ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.Byte or ResolvedTypeKind.UInt16
				or ResolvedTypeKind.UInt32 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr => true,
			ResolvedTypeKind.Enum => IsUnsigned(type.ElementType!),
			_ => false
		};
	}

	/// <summary>The value every variable of the LLVM type starts with when its method asks for zeroed locals.</summary>
	public static string Zero(string valueType) => valueType switch
	{
		"ptr" => "null",
		"float" or "double" => "0.0",
		_ => IsInMemory(valueType) ? "zeroinitializer" : "0"
	};

	// ---- symbols of the program, declared in the module that uses them ----

	/// <summary>The runtime description of a type as an address.</summary>
	public string TypeInfo(LlvmModule module, ResolvedType type)
	{
		string name = Names.TypeInfo(type);
		module.UsesTypeDescription = true;
		module.Declare(name, "@" + name + " = external constant " + LlvmModule.TypeDescription);
		return "@" + name;
	}

	/// <summary>The runtime description of a type as the value of a member of a table: null for a type the program has no description of.</summary>
	public string TypeInfoOrNull(LlvmModule module, ResolvedType? type)
	{
		return type is { RequiresRuntimeType: true } ? TypeInfo(module, type) : "null";
	}

	/// <summary>The function generated for a method as the operand of a call.</summary>
	public string Function(LlvmModule module, ResolvedMethod method)
	{
		string name = Names.Method(method);
		module.Declare(name, "declare " + Signature(method, name, named: false));
		return "@" + name;
	}

	/// <summary>
	/// 'RESULT @name(PARAMETERS)' of the function of a method. The receiver comes first. Parameters are passed
	/// as the platform passes the same values of C, which is what the functions of the runtime are called with:
	/// small integers as they are (no extension the callee could rely on), references and addresses as pointers,
	/// structs as <see cref="PassedType"/> says.
	/// </summary>
	public string Signature(ResolvedMethod method, string name, bool named)
	{
		return FunctionType(method.ReturnType, ParameterTypes(method), "@" + name, named);
	}

	/// <summary>
	/// 'RESULT @name(PARAMETERS)' of a function that is called in the place of an instance method with the
	/// receiver as an object: what a table or a delegate calls for a method of a value type, and what a call
	/// of a generic virtual method goes through.
	/// </summary>
	public string ObjectReceiverSignature(ResolvedMethod method, string name, bool named)
	{
		return FunctionType(method.ReturnType, method.ParameterTypes.Prepend(Types.Object), "@" + name, named);
	}

	/// <summary>
	/// What a catch of the type asks an exception that looks for its handler, as the filter of a pad: a
	/// function of the runtime (il2x_unwind.h), given the type where the catch names one.
	/// </summary>
	public string CatchFilter(LlvmModule module, IReadOnlyList<ResolvedType> types)
	{
		// IL can throw objects of any class, and a catch of System.Object takes them all
		if (types.Contains(Types.Object)) return Runtime.Function(module, "il2x_unwind_catch_all");

		string name = "il2x_catch_" + string.Join("_or_", types.Select(Names.TypeInfo));
		if (module.Define(name))
		{
			var code = module.Functions;
			code.Append("\n; Whether a catch of ").Append(string.Join(" or ", types.Select(type => type.FullName.ReplaceLineEndings(" ")))).Append(" takes an exception that looks for its handler\n");
			code.Append("define internal ").Append(Calls.Int32Result).Append(" @").Append(name).Append("(ptr %information, ptr %frame) #0 {\n");
			code.Append("entry:\n");
			for (int i = 0; i != types.Count; ++i)
			{
				var type = types[i];
				string taken = "%taken" + i.ToString(CultureInfo.InvariantCulture);
				code.Append("  ").Append(taken).Append(" = call i32 ").Append(Runtime.Function(module, type.IsInterface ? "il2x_unwind_catch_interface" : "il2x_unwind_catch_class"))
					.Append("(ptr %information, ptr ").Append(TypeInfo(module, type)).Append(")\n");
				if (i + 1 == types.Count)
				{
					code.Append("  ret i32 ").Append(taken).Append('\n');
					break;
				}
				string index = i.ToString(CultureInfo.InvariantCulture);
				code.Append("  %is").Append(index).Append(" = icmp ne i32 ").Append(taken).Append(", 0\n");
				code.Append("  br i1 %is").Append(index).Append(", label %yes, label %next").Append(index).Append('\n');
				code.Append("next").Append(index).Append(":\n");
			}
			if (types.Count > 1) code.Append("yes:\n  ret i32 1\n");
			code.Append("}\n");
		}
		return "@" + name;
	}

	/// <summary>
	/// The blocks of a function that take the exceptions of IL2X that arrive at <paramref name="label"/> and
	/// that <paramref name="filter"/> says yes to; the others go on to <paramref name="next"/> (to the caller
	/// when it is null). What follows is ordinary code of the function, run when the stack has been unwound
	/// to it.
	///
	/// A region has one such pad however many catch handlers it has (the personality function of C knows one
	/// handler for a pad), and the pad stands behind a cleanup pad that does nothing. That cleanup pad is
	/// what the calls of the function unwind to, so the catchswitch has one way into it and LLVM never has
	/// to merge values there (a phi). LLVM 22 loses such a value: when a phi on a catchswitch is used by the
	/// phi of a pad further out, WinEHPrepare stores poison for it, and a variable written in a try reads as
	/// garbage after the catch of an outer region in optimized builds (seen with TryHandlerLocals). A phi on
	/// a cleanup pad is handled correctly. llvm.sideeffect produces no code and keeps the pad from being
	/// removed as empty, which would bring the calls back to the catchswitch.
	/// </summary>
	public string CatchPad(LlvmModule module, string label, string filter, string? next)
	{
		if (!WindowsUnwinder)
		{
			// A landing pad that names the filter as what it catches: il2x_unwind_personality asks it while the
			// unwinder looks for the handler, and the pad is only reached with an exception it said yes to.
			if (next != null) throw new CompilationException("Internal error: a landing pad that passes exceptions on is written by the method it is in");
			return label + ":\n"
				+ "  %" + label + ".landed = landingpad { ptr, i32 }\n"
				+ "          catch ptr " + filter + "\n"
				+ "  %" + label + ".arrived = extractvalue { ptr, i32 } %" + label + ".landed, 0\n"
				+ "  call void " + Runtime.Function(module, "il2x_unwind_landed") + "(ptr %" + label + ".arrived)\n";
		}
		return label + ":\n"
			+ "  %" + label + ".passing = cleanuppad within none []\n"
			+ "  call void " + Runtime.Function(module, "llvm.sideeffect") + "() [ \"funclet\"(token %" + label + ".passing) ]\n"
			+ "  cleanupret from %" + label + ".passing unwind label %" + label + ".take\n"
			+ label + ".take:\n"
			+ "  %" + label + ".switch = catchswitch within none [label %" + label + ".catch] unwind " + (next != null ? "label %" + next : "to caller") + "\n"
			+ label + ".catch:\n"
			+ "  %" + label + ".pad = catchpad within %" + label + ".switch [ptr " + filter + "]\n"
			+ "  catchret from %" + label + ".pad to label %" + label + ".caught\n"
			+ label + ".caught:\n";
	}

	/// <summary>A pad that takes every exception of IL2X that arrives at <paramref name="label"/> (<see cref="CatchPad"/>).</summary>
	public string CatchAll(LlvmModule module, string label) => CatchPad(module, label, Runtime.Function(module, "il2x_unwind_catch_all"), null);

	/// <summary>'personality ptr @function' of a function with pads: who reads its tables when an exception passes.</summary>
	public string Personality(LlvmModule module) => "personality ptr " + Runtime.Function(module, WindowsUnwinder ? LlvmRuntime.Personality : LlvmRuntime.LandingPersonality);

	/// <summary>
	/// Exceptions travel with the unwinder of Windows, and the functions have its pads (cleanuppad,
	/// catchswitch). False for the unwinder of the Itanium C++ ABI, whose functions have landing pads
	/// (LlvmMethodEmitter, protected regions).
	/// </summary>
	public bool WindowsUnwinder => Calls.Windows;

	/// <summary>
	/// The filter functions are marked as in use for the linker (<see cref="LlvmModule.Keep"/>): macOS on
	/// ARM64. The linker of Xcode 26 (ld-1230) drops the unwind tables of every function of a release build
	/// that it reaches from no function in use, and it does not follow the way a filter function is reached:
	/// the tables of the method name it as the type of a catch. A filter function has tables of its own and
	/// keeps them, but what only filters call lost them, and an exception thrown there never arrived at the
	/// pad of the filter: it ended the program. On x64 the same functions are found through the DWARF tables,
	/// which the object files of ARM64 do not have beside the compact ones.
	/// </summary>
	public bool LinkerForgetsFilters => Calls.Mac && Calls.Arm64;

	/// <summary>
	/// The function the runtime is given in the place of a method it calls with nothing of the program below
	/// it on the stack (<see cref="LlvmRuntimeFiles.TakesEntryFunction"/>), as a value: it calls the method,
	/// and an exception that leaves the method is reported and ends the program there, before the system
	/// unwinds the functions of the runtime that called it.
	/// </summary>
	public string EntryGuard(LlvmModule module, ResolvedMethod method)
	{
		string name = Names.Method(method) + "__entry";
		if (!module.Define(name)) return "@" + name;

		if (ReturnsIntoMemory(method.ReturnType)) throw new CompilationException($"Internal error: '{method.FullName}' returns a struct and is called by the runtime");
		string returnType = ReturnedType(method.ReturnType);
		var parameters = ParametersPassed(method).Select((passed, index) => passed.Text + " %p" + index.ToString(CultureInfo.InvariantCulture)).ToList();

		var code = module.Functions;
		code.Append("\n; ").Append(method.FullName.ReplaceLineEndings(" ")).Append(" as the runtime calls it: an exception that leaves it ends the program\n");
		code.Append("define internal ").Append(ResultOf(method.ReturnType)).Append(" @").Append(name).Append('(').Append(string.Join(", ", parameters)).Append(") #0 ").Append(Personality(module)).Append(" {\n");
		code.Append("entry:\n");
		code.Append(returnType == "void" ? "  invoke void " : "  %result = invoke " + returnType + " ").Append(Function(module, method)).Append('(').Append(string.Join(", ", parameters)).Append(")\n");
		code.Append("          to label %done unwind label %unhandled\n");
		code.Append("done:\n");
		code.Append(returnType == "void" ? "  ret void\n" : "  ret " + returnType + " %result\n");
		code.Append(CatchAll(module, "unhandled"));
		code.Append("  call void ").Append(Runtime.Function(module, "il2x_unwind_unhandled")).Append("() #1\n");
		code.Append("  unreachable\n");
		code.Append("}\n");
		return "@" + name;
	}

	/// <summary>The function a table or a delegate calls for an instance method of a value type, as the operand of a call.</summary>
	public string UnboxThunk(LlvmModule module, ResolvedMethod method)
	{
		string name = Names.UnboxThunk(method);
		module.Declare(name, "declare " + ObjectReceiverSignature(method, name, named: false));
		return "@" + name;
	}

	/// <summary>The function a generic virtual method is called through, as the operand of a call.</summary>
	public string GenericVirtualDispatcher(LlvmModule module, ResolvedMethod method)
	{
		string name = Names.GenericVirtualDispatcher(method);
		module.Declare(name, "declare " + ObjectReceiverSignature(method, name, named: false));
		return "@" + name;
	}

	// ---- calls that are dispatched on the type of the receiver, with few types it can be ----

	/// <summary>The most types a receiver can have for its call to compare types in the place of reading a table (<see cref="FewTargets"/>).</summary>
	private const int MostReceiverTypes = 3;

	private readonly Dictionary<(ResolvedMethod Method, bool ThroughInterface), IReadOnlyList<(ResolvedMethod Implementation, IReadOnlyList<ResolvedType> Types)>?> fewTargets = [];
	private List<ResolvedType>? constructedTypes;

	/// <summary>
	/// What a virtual or an interface call of the method runs, when the program has objects of at most
	/// <see cref="MostReceiverTypes"/> types the receiver can be: each implementation with the types that run
	/// it. Null for every other call. The whole program is known, so the types are all there are (the same
	/// the devirtualization pass relies on, which made a direct call of every call with one implementation).
	///
	/// Such a call compares the type of its receiver and calls the implementations by name, which LLVM can
	/// copy into the caller; a call through a table it can only leave as it is. Null as well when a table
	/// would not hold the plain function of an implementation (a method of a value type is called through a
	/// function that takes the box, a method nothing calls has no function) or when the interface is one an
	/// object names its implementation for when the call runs.
	/// </summary>
	public IReadOnlyList<(ResolvedMethod Implementation, IReadOnlyList<ResolvedType> Types)>? FewTargets(ResolvedMethod method, bool throughInterface)
	{
		if (fewTargets.TryGetValue((method, throughInterface), out var known)) return known;

		var found = FindFewTargets(method, throughInterface);
		fewTargets.Add((method, throughInterface), found);
		return found;
	}

	private IReadOnlyList<(ResolvedMethod Implementation, IReadOnlyList<ResolvedType> Types)>? FindFewTargets(ResolvedMethod method, bool throughInterface)
	{
		var receiverType = method.DeclaringType;
		if (throughInterface && Program.DynamicInterfaces.Contains(receiverType)) return null;

		constructedTypes ??= Program.UsedTypes.Where(type => type.IsConstructed).ToList();
		string signature = ObjectReceiverSignature(method, "", named: false);
		var targets = new List<(ResolvedMethod Implementation, List<ResolvedType> Types)>();
		int count = 0;
		foreach (var type in constructedTypes)
		{
			if (throughInterface ? !type.Implements(receiverType) : !type.IsAssignableTo(receiverType)) continue;
			if (++count > MostReceiverTypes) return null;

			var implementation = throughInterface ? type.FindInterfaceImplementation(method) : type.VTable[method.VTableSlot].Implementation;
			if (implementation == null || implementation.IsAbstract || !implementation.IsReachable || !HasFunction(implementation)) return null;
			if (implementation.DeclaringType.IsValueType || ObjectReceiverSignature(implementation, "", named: false) != signature) return null;

			var entry = targets.FirstOrDefault(target => target.Implementation == implementation);
			if (entry.Implementation == null) targets.Add(entry = (implementation, []));
			entry.Types.Add(type);
		}
		return count == 0 ? null : targets.Select(target => (target.Implementation, (IReadOnlyList<ResolvedType>)target.Types)).ToList();
	}

	/// <summary>The types of what a method is called with: the receiver, when it has one, and its parameters.</summary>
	public static IEnumerable<ResolvedType> ParameterTypes(ResolvedMethod method)
	{
		return method.IsStatic ? method.ParameterTypes : method.ParameterTypes.Prepend(method.ThisType!);
	}

	/// <summary>The global variable of a static field as an address. Not for a thread static field, which has no variable (<see cref="ThreadStaticOffset"/>).</summary>
	public string StaticField(LlvmModule module, ResolvedField field)
	{
		if (field.IsThreadStatic) throw new CompilationException($"Internal error: the thread static field '{field.FullName}' was taken for a variable");
		string name = Names.StaticField(field);
		module.Declare(name, "@" + name + " = external global " + ValueType(field.FieldType));
		return "@" + name;
	}

	/// <summary>
	/// The variable that holds where a thread static field lies in the block of a thread, as an address. The
	/// startup code sets it before any code of the program runs.
	/// </summary>
	public string ThreadStaticOffset(LlvmModule module, ResolvedField field)
	{
		string name = Names.ThreadStaticOffset(field);
		module.Declare(name, "@" + name + " = external global i64");
		return "@" + name;
	}

	/// <summary>How the value of a thread static field is aligned in the block: what il2x_thread_static_add of the runtime gives it, at most.</summary>
	public int ThreadStaticAlignment(ResolvedField field)
	{
		return Math.Min(Layout.AlignOf(field.FieldType), Layout.SizeOf(field.FieldType) >= 16 ? 16 : 8);
	}

	/// <summary>
	/// The function of a module that returns the address of a thread static field of the running thread from
	/// the offset of the field, as the operand of a call. It is il2x_thread_static of il2x_runtime.h, a macro:
	/// the block of the thread, which is created the first time the thread touches such a field.
	/// </summary>
	public string ThreadStaticAddressFunction(LlvmModule module)
	{
		const string name = "il2x_thread_static";
		if (!module.Define(name)) return "@" + name;

		string block = Runtime.AddressOf(module, "il2x_thread_statics", "%variable", out string? variable);
		var code = module.Functions;
		code.Append("\n; The address of a thread static field of the running thread.\n");
		code.Append("define internal ptr @").Append(name).Append("(i64 %offset) #0 {\n");
		code.Append("entry:\n");
		if (variable != null) code.Append("  ").Append(variable).Append('\n');
		code.Append("  %block = load ptr, ptr ").Append(block).Append(", align 8\n");
		code.Append("  %missing = icmp eq ptr %block, null\n");
		code.Append("  br i1 %missing, label %create, label %found\n");
		code.Append("create:\n");
		code.Append("  %created = call ptr ").Append(Runtime.Function(module, "il2x_thread_statics_create")).Append("()\n");
		code.Append("  br label %found\n");
		code.Append("found:\n");
		code.Append("  %fields = phi ptr [ %block, %entry ], [ %created, %create ]\n");
		code.Append("  %address = getelementptr i8, ptr %fields, i64 %offset\n");
		code.Append("  ret ptr %address\n");
		code.Append("}\n");
		return "@" + name;
	}

	/// <summary>The flag that says whether the static constructor of a type has run, as an address.</summary>
	public string StaticInitFlag(LlvmModule module, ResolvedType type)
	{
		string name = Names.StaticInitFlag(type);
		module.Declare(name, "@" + name + " = external global i8");
		return "@" + name;
	}

	/// <summary>The function that runs the static constructor of a type, as the operand of a call.</summary>
	public string StaticInitFunction(LlvmModule module, ResolvedType type)
	{
		string name = Names.StaticInitFunction(type);
		module.Declare(name, "declare void @" + name + "()");
		return "@" + name;
	}
}
