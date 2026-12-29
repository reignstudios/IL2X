using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Analysis;

/// <summary>
/// Finds everything a program needs, starting from its roots (rapid type analysis):
/// which methods can run, which types are used, which types are instantiated and which static fields are touched.
/// Virtual and interface calls only pull in implementations of types that are actually instantiated.
///
/// The analysis runs twice: first while method bodies are lowered, and again after the IL optimizer,
/// which usually makes more code unreachable (for example by devirtualizing calls).
/// </summary>
public sealed class ProgramAnalyzer
{
	private readonly TypeSystemContext types;
	private readonly Func<ResolvedMethod, IRMethod?> getBody;

	private readonly HashSet<ResolvedType> usedTypes = [];
	private readonly HashSet<ResolvedType> runtimeTypes = [];
	private readonly List<ResolvedType> constructedTypes = [];
	private readonly HashSet<ResolvedMethod> reachableMethods = [];
	private readonly HashSet<ResolvedMethod> calledVirtualSlots = [];
	private readonly HashSet<ResolvedMethod> calledInterfaceMethods = [];
	private readonly HashSet<ResolvedMethod> calledGenericVirtuals = [];
	private readonly Queue<ResolvedMethod> queue = new();

	// delegates made from native functions by a type that is only known at run time
	private readonly List<ResolvedType> describedDelegateTypes = [];
	private bool findsDelegateFactories;

	// the methods delegates are made of, which are described in a program that asks delegates for their methods
	private readonly List<ResolvedMethod> delegateTargets = [];
	private readonly HashSet<ResolvedMethod> knownDelegateTargets = [];
	private readonly HashSet<ResolvedMethod> delegatedVirtualSlots = [];
	private readonly HashSet<ResolvedMethod> delegatedInterfaceMethods = [];
	private bool describesMethods;

	// the program lists the types of assemblies (Assembly.GetTypes): every type of those is described
	private readonly Dictionary<Mono.Cecil.AssemblyDefinition, List<ResolvedType>> listedTypes = [];
	private readonly List<ResolvedType> allListedTypes = [];
	private readonly HashSet<Mono.Cecil.ModuleDefinition> startedModules = [];
	private readonly Dictionary<Mono.Cecil.AssemblyDefinition, ResolvedType> moduleInitializers = [];
	private bool runsTypeInitializers;

	// what the program was published with as reflectable, and whether it creates objects of types it only knows at run time
	private readonly List<ResolvedType> reflectableTypes = [];
	private bool activatesTypes;
	private bool createsUninitialized;

	// the program asks types it only knows at run time for their members: the reflectable types keep theirs
	private readonly List<ResolvedType> reflectedTypes = [];
	private bool reflectsMembers;
	private bool reflectsMethods;
	private bool reflectsAttributes;

	// the program lists the fields of types: the types of the fields of every described type are described too
	private bool listsFields;
	private bool listsInterfaces;
	private bool describesGenerics;

	// the program finds array types by their element type at run time: every described array type can be created
	private bool findsArrayTypes;

	// The runtime boxes values for the program, of types that are only known when it runs. An object of a value
	// type needs the virtual methods of that type, which are otherwise only kept for the types the code boxes:
	//  - elements of arrays read as objects (Array.GetValue): the value types that are elements of its arrays
	//  - values of a type given as an object (Enum.ToObject, Marshal.PtrToStructure, ...): every described value type
	private bool boxesArrayElements;
	private bool boxesDescribedValues;

	// the program makes delegates of methods and of delegate types it only knows at run time (MethodInfo.CreateDelegate):
	// every described delegate type can be created, and a method of a reflectable value type can be called on a box
	private bool bindsDelegates;

	// the program makes instantiations of generic methods at run time: the reflectable types list their generic methods
	private bool makesGenericMethods;
	private bool keepsNamedGenericMethods;
	private readonly List<ResolvedMethod> namedGenericMethods = [];
	private readonly HashSet<ResolvedType> typesWithGenericMembers = [];
	private int fieldTypeDepth;
	private const int MaxFieldTypeDepth = 64;

	// the program creates objects of a class with a finalizer
	private bool hasFinalizers;

	// the program asks for what the .NET SDK wrote for COM interfaces and COM classes: the described types
	// that have the attribute which names it keep the code that creates that attribute
	private bool findsComDetails;

	// the program creates objects that say at run time which interfaces they can be used through
	// (IDynamicInterfaceCastable): the interfaces that hold the code for them, and what those implement
	private bool hasDynamicCasts;
	private readonly List<ResolvedType> dynamicImplementations = [];
	private readonly HashSet<ResolvedType> dynamicInterfaces = [];

	/// <param name="getBody">Returns the body of a method, or null when it has none (extern, abstract, failed to lower).</param>
	public ProgramAnalyzer(TypeSystemContext types, Func<ResolvedMethod, IRMethod?> getBody)
	{
		this.types = types;
		this.getBody = getBody;
	}

	/// <summary>Used types, ordered by name so output is stable between runs.</summary>
	public IReadOnlyList<ResolvedType> UsedTypes { get; private set; } = [];

	/// <summary>Reachable methods, grouped by declaring type in declaration order.</summary>
	public IReadOnlyList<ResolvedMethod> ReachableMethods { get; private set; } = [];

	/// <summary>Types that are instantiated somewhere in the program.</summary>
	public IReadOnlyList<ResolvedType> ConstructedTypes => constructedTypes;

	/// <summary>The generic virtual methods (instantiations of the declarations named by call sites) that are called through a dispatcher.</summary>
	public IReadOnlyList<ResolvedMethod> GenericVirtualCalls { get; private set; } = [];

	/// <summary>
	/// The types of the assemblies whose types the program lists (Assembly.GetTypes), in the order of the
	/// metadata of each assembly. Empty for every other program.
	/// </summary>
	public IReadOnlyDictionary<Mono.Cecil.AssemblyDefinition, IReadOnlyList<ResolvedType>> ListedTypes { get; private set; }
		= new Dictionary<Mono.Cecil.AssemblyDefinition, IReadOnlyList<ResolvedType>>();

	/// <summary>
	/// The reflectable types that keep their members, ordered by name: the rows of the member table. Empty
	/// unless the program asks types it only knows at run time for their members.
	/// </summary>
	public IReadOnlyList<ResolvedType> ReflectedTypes { get; private set; } = [];

	/// <summary>
	/// The instantiations of generic methods of the reflectable types that can be made at run time
	/// (MethodInfo.MakeGenericMethod): the ones the program calls or was published with. Empty for a program
	/// that makes none.
	/// </summary>
	public IReadOnlyList<ResolvedMethod> GenericMembers { get; private set; } = [];

	/// <summary>
	/// The <see cref="GenericMembers"/> of an earlier run over the same program that stay part of it: a call
	/// of the program that was there before its methods were copied into their callers counts.
	/// </summary>
	public IReadOnlyList<ResolvedMethod> KeptGenericMembers { get; init; } = [];

	/// <summary>
	/// The &lt;Module&gt; types with a static constructor (the module initializer, which C# makes of the methods
	/// marked [ModuleInitializer]) of the assemblies with code in the program, in the order they run in before
	/// Main: an assembly after the ones it refers to.
	/// </summary>
	public IReadOnlyList<ResolvedType> ModuleInitializers { get; private set; } = [];

	/// <summary>
	/// In a program that creates objects of a class with a finalizer: the type of the core library whose
	/// static constructor, run before Main, sets up who runs the finalizers. That is a thread of its own in a
	/// program that can start threads and the main thread in one that cannot. Null in every other program,
	/// which has nothing of finalizers in it.
	/// </summary>
	public ResolvedType? FinalizerStarter { get; private set; }

	/// <summary>
	/// In a program that native code can call and that can start threads: the type of the core library whose
	/// static constructor, run before Main, tells the runtime what to do for a thread native code started
	/// when native code says that the thread ends (il2x_thread_detach). Null in every other program.
	/// </summary>
	public ResolvedType? NativeThreadStarter { get; private set; }

	/// <summary>
	/// In a program that creates objects of a class that implements IDynamicInterfaceCastable: the type of the
	/// core library whose static constructor, run before Main, tells the runtime how to ask such an object.
	/// Null in every other program, whose casts and interface calls only look at the class of an object.
	/// </summary>
	public ResolvedType? DynamicCastStarter { get; private set; }

	/// <summary>
	/// In a program with <see cref="DynamicCastStarter"/>: the interfaces marked
	/// [DynamicInterfaceCastableImplementation] that the program has a runtime description of, and every
	/// interface they extend. A call through one of these can land in code no class of the program has.
	/// </summary>
	public IReadOnlySet<ResolvedType> DynamicInterfaces => dynamicInterfaces;

	public void Run(IEnumerable<ResolvedMethod> roots)
	{
		ResetFlags();

		foreach (var root in roots) MarkMethod(root);
		KeepReflectable();

		do
		{
			while (queue.Count != 0)
			{
				var body = getBody(queue.Dequeue());
				if (body != null) ScanBody(body);
			}
		}
		while (DescribeGenericMembers() || StartFinalizers() || StartNativeThreads());

		foreach (var type in usedTypes)
		{
			if (type.BaseType != null) type.BaseType.HasDerivedTypes = true;
		}

		UsedTypes = [.. usedTypes.OrderBy(type => type.FullName, StringComparer.Ordinal)];
		ReachableMethods =
		[
			.. reachableMethods
				.OrderBy(method => method.DeclaringType.FullName, StringComparer.Ordinal)
				.ThenBy(method => method.Definition.MetadataToken.RID)
				.ThenBy(method => method.FullName, StringComparer.Ordinal)
		];
		GenericVirtualCalls = [.. calledGenericVirtuals.OrderBy(method => method.FullName, StringComparer.Ordinal)];
		ListedTypes = listedTypes.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<ResolvedType>)pair.Value);
		ReflectedTypes = [.. reflectedTypes.OrderBy(type => type.FullName, StringComparer.Ordinal)];
		GenericMembers = [.. ReflectedTypes.SelectMany(type => type.GenericMemberMethods)];
		ModuleInitializers = OrderModuleInitializers();
	}

	/// <summary>
	/// Code of a module runs or a static field of it is used: its initializer is part of the program. .NET
	/// runs the initializer at that moment or earlier; here it runs before Main, as in .NET Native AOT.
	/// </summary>
	private void MarkModule(Mono.Cecil.ModuleDefinition? module)
	{
		if (module == null || !startedModules.Add(module)) return;
		var definition = module.GetType("<Module>");
		if (definition == null || !definition.Methods.Any(method => method.IsConstructor && method.IsStatic)) return;

		var type = types.ResolveType(definition, GenericContext.Empty);
		moduleInitializers.Add(module.Assembly, type);
		MarkMethod(type.StaticConstructor!);
	}

	private List<ResolvedType> OrderModuleInitializers()
	{
		var ordered = new List<ResolvedType>();
		if (moduleInitializers.Count == 0) return ordered;

		var loaded = types.Loader.Assemblies.ToDictionary(assembly => assembly.Name.Name, StringComparer.Ordinal);
		var visited = new HashSet<Mono.Cecil.AssemblyDefinition>();
		void Visit(Mono.Cecil.AssemblyDefinition assembly)
		{
			if (!visited.Add(assembly)) return;
			foreach (var module in assembly.Modules)
			{
				foreach (var reference in module.AssemblyReferences)
				{
					if (loaded.TryGetValue(reference.Name, out var referenced)) Visit(referenced);
				}
			}
			if (moduleInitializers.TryGetValue(assembly, out var type)) ordered.Add(type);
		}

		// every assembly refers to the core library, under whatever name
		Visit(types.Loader.CoreLib);
		foreach (var assembly in moduleInitializers.Keys.OrderBy(assembly => assembly.Name.Name, StringComparer.Ordinal)) Visit(assembly);
		return ordered;
	}

	private void ResetFlags()
	{
		foreach (var type in types.AllTypes)
		{
			type.IsUsed = false;
			type.IsConstructed = false;
			type.IsBoxed = false;
			type.RequiresRuntimeType = false;
			type.IsVariantTarget = false;
			type.NativeDelegateFactory = null;
			type.TypeInitializerRunner = null;
			type.ReflectionActivator = null;
			type.HasMembers = false;
			type.FieldGetter = null;
			type.FieldSetter = null;
			type.MemberMethods = [];
			type.GenericMemberDefinitions = [];
			type.GenericMemberMethods = [];
			type.AttributeFactory = null;
			type.ComDetailsFactory = null;
			type.HasDerivedTypes = false;
			foreach (var method in type.InstantiatedMethods)
			{
				method.IsReachable = false;
				method.NeedsUnboxingEntry = false;
				method.IsDescribed = false;
				method.IsMember = false;
				method.DescriptionInvoker = null;
				method.DescriptionDetails = null;
			}
			if (type.Definition != null)
			{
				foreach (var field in type.Fields) field.IsUsed = false;
			}
		}
	}

	// ---- marking ----

	private void MarkType(ResolvedType type)
	{
		if (!usedTypes.Add(type)) return;
		type.IsUsed = true;

		if (type.BaseType != null) MarkType(type.BaseType);
		if (type.ElementType != null) MarkType(type.ElementType);

		// instance fields decide the layout, so their types are needed whenever the type is
		if (type.Definition != null)
		{
			foreach (var field in type.InstanceFields) MarkType(field.FieldType);
		}
	}

	/// <summary>The type needs a runtime description: it is instantiated, or used in a cast, type test or dispatch.</summary>
	private void RequireRuntimeType(ResolvedType type)
	{
		if (type.IsPointerLike) return;
		if (!runtimeTypes.Add(type)) return;
		type.RequiresRuntimeType = true;
		MarkType(type);

		if (type.BaseType != null) RequireRuntimeType(type.BaseType);
		if (type.IsArray) RequireRuntimeType(type.ElementType!);

		// the description of an enum names its underlying type: a box of one unboxes as the other
		if (type.Kind == ResolvedTypeKind.Enum) RequireRuntimeType(type.ElementType!);

		// the description of a Nullable<T> names T (Nullable.GetUnderlyingType)
		if (TypeSystemContext.IsNullable(type)) RequireRuntimeType(type.GenericArguments[0]);
		if (listsFields) RequireFieldTypes(type);
		if (listsInterfaces) RequireInterfaces(type);
		if (describesGenerics) RequireGenericParts(type);
		if (findsArrayTypes && type.IsArray) MarkConstructed(type);
		if (bindsDelegates && type.IsDelegate) MarkBoundDelegateType(type);
		if (boxesDescribedValues && type.IsValueType && !type.IsGenericDefinition) MarkConstructed(type);
		if (hasDynamicCasts && type.IsDynamicImplementation) MarkDynamicImplementation(type);
		if (findsComDetails) MarkComDetails(type);
	}

	/// <summary>Makes the code that creates the COM attribute of a described type part of the program (see MethodDescriptionGenerator.GetComDetails).</summary>
	private void MarkComDetails(ResolvedType type)
	{
		if (type.ComDetailsFactory != null) return;
		try
		{
			type.ComDetailsFactory = types.MethodDescriptions.GetComDetails(type, out int kind);
			type.ComDetailsKind = kind;
		}
		catch (CompilationException)
		{
			// asking for the type finds nothing
			return;
		}
		if (type.ComDetailsFactory != null) MarkMethod(type.ComDetailsFactory);
	}

	/// <summary>
	/// An interface an object can name as its implementation of the interfaces it extends: the bodies it has
	/// for the methods the program calls through those are part of the program.
	/// </summary>
	private void MarkDynamicImplementation(ResolvedType type)
	{
		if (dynamicImplementations.Contains(type)) return;
		dynamicImplementations.Add(type);
		dynamicInterfaces.Add(type);
		foreach (var implemented in type.Interfaces) dynamicInterfaces.Add(implemented);

		foreach (var interfaceMethod in calledInterfaceMethods)
		{
			if (dynamicInterfaces.Contains(interfaceMethod.DeclaringType) && ImplementsDynamically(type, interfaceMethod.DeclaringType))
			{
				MarkInterfaceImplementation(type, interfaceMethod);
			}
		}
	}

	private static bool ImplementsDynamically(ResolvedType implementation, ResolvedType interfaceType) =>
		implementation == interfaceType || implementation.Interfaces.Contains(interfaceType);

	/// <summary>The runtime boxes elements of this array type that are values: of a Nullable&lt;T&gt; it boxes the T.</summary>
	private void MarkBoxedElement(ResolvedType arrayType)
	{
		var element = arrayType.ElementType!;
		if (!element.IsValueType) return;
		MarkConstructed(TypeSystemContext.IsNullable(element) ? element.GenericArguments[0] : element);
	}

	/// <summary>
	/// In a program that asks types what generic type they were made of, the description of an instantiation
	/// names that type and its type arguments.
	/// </summary>
	private void RequireGenericParts(ResolvedType type)
	{
		if (type.Definition == null || type.GenericArguments.Count == 0 || type.IsArray) return;
		RequireRuntimeType(types.GetGenericDefinitionType(type.Definition));
		foreach (var argument in type.GenericArguments) RequireRuntimeType(argument);
	}

	/// <summary>In a program that lists the interfaces of types, a described type names every interface it implements.</summary>
	private void RequireInterfaces(ResolvedType type)
	{
		if (type.Kind == ResolvedTypeKind.Void) return;
		try
		{
			foreach (var implemented in type.Interfaces) RequireRuntimeType(implemented);
		}
		catch (CompilationException)
		{
			// an interface that cannot be resolved is not listed
		}
	}

	/// <summary>
	/// The field table of a type names the types of its fields, so those need runtime descriptions as well.
	/// The depth is limited because generic types can name ever larger instantiations of themselves; a field
	/// whose type is not described has no type in the table.
	/// </summary>
	private void RequireFieldTypes(ResolvedType type)
	{
		if (type.Definition == null || fieldTypeDepth == MaxFieldTypeDepth) return;

		// the value of an enum is its one instance field
		if (type.Kind == ResolvedTypeKind.Enum) RequireRuntimeType(type.ElementType!);

		++fieldTypeDepth;
		foreach (var field in type.Fields)
		{
			try
			{
				RequireRuntimeType(field.FieldType);
			}
			catch (CompilationException)
			{
				// a type that cannot be resolved: the field has no type in the table
			}
		}
		--fieldTypeDepth;
	}

	/// <summary>
	/// Called when everything the program reaches is known, in a program with finalizers: decides who runs
	/// them. Returns whether it made more code part of the program. Finalizers can start threads themselves,
	/// which is why they are part of the program before this is decided; code that comes in later can only
	/// turn a program without threads into one with them.
	/// </summary>
	private bool StartFinalizers()
	{
		if (!hasFinalizers) return false;
		var starter = ThreadStarts.CanStartThreads(reachableMethods, types.HostHasThreads) ? types.FinalizerThreadType : types.FinalizerMainType;
		if (FinalizerStarter == starter || FinalizerStarter == types.FinalizerThreadType) return false;
		FinalizerStarter = starter;
		MarkMethod(starter.StaticConstructor!);
		return true;
	}

	/// <summary>
	/// Called when everything the program reaches is known: a program that native code can call and that can
	/// start threads gets the code that tidies up after a thread native code started. Returns whether it
	/// made more code part of the program.
	/// </summary>
	private bool StartNativeThreads()
	{
		if (NativeThreadStarter != null || types.CallbackEnter is not { } enter || !reachableMethods.Contains(enter)) return false;
		if (!ThreadStarts.CanStartThreads(reachableMethods, types.HostHasThreads)) return false;
		NativeThreadStarter = types.NativeThreadsType;
		MarkMethod(NativeThreadStarter.StaticConstructor!);
		return true;
	}

	private void MarkConstructed(ResolvedType type)
	{
		if (type.IsConstructed) return;
		type.IsConstructed = true;
		constructedTypes.Add(type);
		RequireRuntimeType(type);

		// the runtime calls the finalizers of the objects it finds dead
		if (!hasFinalizers && type.HasFinalizer)
		{
			hasFinalizers = true;
			MarkVirtualCall(types.ObjectFinalize);
		}
		if (boxesArrayElements && type.IsArray) MarkBoxedElement(type);

		// objects of the class are asked which interfaces they can be used through: the runtime calls them
		if (!hasDynamicCasts && type.Kind == ResolvedTypeKind.Class && type.Interfaces.Contains(types.DynamicCastable))
		{
			hasDynamicCasts = true;
			DynamicCastStarter = types.DynamicCastsType;
			MarkMethod(DynamicCastStarter.StaticConstructor!);
			foreach (var described in runtimeTypes.ToList())
			{
				if (described.IsDynamicImplementation) MarkDynamicImplementation(described);
			}
		}

		// implementations of everything that is already called dynamically
		foreach (var slot in type.VTable)
		{
			if (calledVirtualSlots.Contains(slot.Declaration)) MarkMethod(slot.Implementation);
		}
		foreach (var interfaceMethod in calledInterfaceMethods)
		{
			if (type.Implements(interfaceMethod.DeclaringType)) MarkInterfaceImplementation(type, interfaceMethod);
		}
		foreach (var declaration in calledGenericVirtuals) MarkGenericVirtualImplementation(type, declaration);

		// implementations of everything delegates are made of through the tables of their receivers
		if (delegatedVirtualSlots.Count != 0)
		{
			foreach (var slot in type.VTable)
			{
				if (delegatedVirtualSlots.Contains(slot.Declaration)) MarkDelegateTarget(slot.Implementation);
			}
		}
		foreach (var interfaceMethod in delegatedInterfaceMethods)
		{
			if (type.Implements(interfaceMethod.DeclaringType) && type.FindInterfaceImplementation(interfaceMethod) is { } implementation) MarkDelegateTarget(implementation);
		}
	}

	/// <summary>
	/// A delegate of a virtual or interface method: the method it calls is the implementation of the type its
	/// receiver has, so every implementation of an instantiated type is one a delegate can be made of.
	/// </summary>
	private void MarkVirtualDelegateTarget(ResolvedMethod method)
	{
		if (method.DeclaringType.IsInterface)
		{
			if (!delegatedInterfaceMethods.Add(method)) return;
			for (int i = 0; i < constructedTypes.Count; ++i)
			{
				var type = constructedTypes[i];
				if (type.Implements(method.DeclaringType) && type.FindInterfaceImplementation(method) is { } implementation) MarkDelegateTarget(implementation);
			}
			return;
		}

		int slot = method.VTableSlot;
		if (slot < 0) return;
		var declaration = method.DeclaringType.VTable[slot].Declaration;
		if (!delegatedVirtualSlots.Add(declaration)) return;
		for (int i = 0; i < constructedTypes.Count; ++i)
		{
			var table = constructedTypes[i].VTable;
			if (slot < table.Count && table[slot].Declaration == declaration) MarkDelegateTarget(table[slot].Implementation);
		}
	}

	/// <summary>A call of a generic virtual method can reach its implementation in every instantiated type the receiver can be.</summary>
	private void MarkGenericVirtualCall(ResolvedMethod method)
	{
		MarkSignature(method);
		if (!calledGenericVirtuals.Add(method)) return;

		for (int i = 0; i < constructedTypes.Count; ++i) MarkGenericVirtualImplementation(constructedTypes[i], method);
	}

	private void MarkGenericVirtualImplementation(ResolvedType type, ResolvedMethod declaration)
	{
		if (!type.IsAssignableTo(declaration.DeclaringType)) return;
		var implementation = type.FindGenericVirtualImplementation(declaration);
		if (implementation != null && !implementation.IsAbstract) MarkMethod(implementation);
	}

	private void MarkVirtualCall(ResolvedMethod method)
	{
		MarkSignature(method);
		int slot = method.VTableSlot;
		var declaration = method.DeclaringType.VTable[slot].Declaration;
		if (!calledVirtualSlots.Add(declaration)) return;

		// constructedTypes can grow while marking, so index instead of enumerating
		for (int i = 0; i < constructedTypes.Count; ++i)
		{
			var table = constructedTypes[i].VTable;
			if (slot < table.Count && table[slot].Declaration == declaration) MarkMethod(table[slot].Implementation);
		}
	}

	private void MarkInterfaceCall(ResolvedMethod method)
	{
		MarkSignature(method);
		RequireRuntimeType(method.DeclaringType);
		method.DeclaringType.IsVariantTarget = true;
		if (!calledInterfaceMethods.Add(method)) return;

		for (int i = 0; i < constructedTypes.Count; ++i)
		{
			if (constructedTypes[i].Implements(method.DeclaringType)) MarkInterfaceImplementation(constructedTypes[i], method);
		}
		for (int i = 0; i < dynamicImplementations.Count; ++i)
		{
			if (ImplementsDynamically(dynamicImplementations[i], method.DeclaringType)) MarkInterfaceImplementation(dynamicImplementations[i], method);
		}
	}

	private void MarkInterfaceImplementation(ResolvedType type, ResolvedMethod interfaceMethod)
	{
		var implementation = type.FindInterfaceImplementation(interfaceMethod);
		if (implementation != null) MarkMethod(implementation);
	}

	private void MarkSignature(ResolvedMethod method)
	{
		MarkType(method.DeclaringType);
		MarkType(method.ReturnType);
		foreach (var parameter in method.ParameterTypes) MarkType(parameter);
	}

	private void MarkMethod(ResolvedMethod method)
	{
		if (!reachableMethods.Add(method)) return;
		method.IsReachable = true;
		MarkSignature(method);
		MarkModule(method.Definition.Module);
		queue.Enqueue(method);

		// the runtime allocates strings on behalf of this method
		if (method.IntrinsicName == RuntimeIntrinsics.StringAllocate) MarkConstructed(types.String);

		// delegate constructors and Invoke are generated by emitters and work on the fields of System.Delegate
		if (method.IsRuntimeImplemented) MarkType(types.Delegate);

		// the program lists fields
		if (!listsFields && method == types.FieldTableLookup)
		{
			listsFields = true;
			foreach (var described in runtimeTypes.ToList()) RequireFieldTypes(described);
		}

		// the program lists the interfaces of types
		if (!listsInterfaces && method == types.InterfaceTableLookup)
		{
			listsInterfaces = true;
			foreach (var described in runtimeTypes.ToList()) RequireInterfaces(described);
		}

		// the program asks types what generic type they were made of, or makes instantiations of generic types
		if (!describesGenerics && (method == types.GenericTableLookup || method == types.GenericTableMaker))
		{
			describesGenerics = true;
			foreach (var described in runtimeTypes.ToList()) RequireGenericParts(described);
		}

		// the program reads elements of arrays as objects (Array.GetValue)
		if (!boxesArrayElements && method == types.ArrayElementBoxer)
		{
			boxesArrayElements = true;
			for (int i = 0; i < constructedTypes.Count; ++i)
			{
				if (constructedTypes[i].IsArray) MarkBoxedElement(constructedTypes[i]);
			}
		}

		// the program boxes values of types that are given as objects (Enum.ToObject, Marshal.PtrToStructure with a Type)
		if (!boxesDescribedValues && method == types.ValueBoxer)
		{
			boxesDescribedValues = true;
			foreach (var described in runtimeTypes.ToList())
			{
				if (described.IsValueType && !described.IsGenericDefinition) MarkConstructed(described);
			}
		}

		// the program finds array types by their element type (Array.CreateInstance, Type.MakeArrayType)
		if (!findsArrayTypes && method == types.ArrayTypeTableLookup)
		{
			findsArrayTypes = true;
			foreach (var described in runtimeTypes.ToList())
			{
				if (described.IsArray) MarkConstructed(described);
			}
		}

		// the program converts native functions to delegates of types it only knows at run time
		if (!findsDelegateFactories && method == types.DelegateFactoryLookup)
		{
			findsDelegateFactories = true;
			for (int i = 0; i < describedDelegateTypes.Count; ++i) MarkDelegateFactory(describedDelegateTypes[i]);
		}

		// the program makes delegates of methods and of delegate types it only knows at run time
		if (!bindsDelegates && method == types.DelegateTypeLookup)
		{
			bindsDelegates = true;
			foreach (var described in runtimeTypes.ToList())
			{
				if (described.IsDelegate) MarkBoundDelegateType(described);
			}
			for (int i = 0; i < reflectedTypes.Count; ++i)
			{
				foreach (var member in reflectedTypes[i].MemberMethods) MarkBoundMember(member);
			}
		}

		// the program asks delegates for their methods
		if (!describesMethods && method == types.MethodTableLookup)
		{
			describesMethods = true;
			for (int i = 0; i < delegateTargets.Count; ++i) DescribeMethod(delegateTargets[i]);
		}

		// the program lists the types of an assembly, or of every assembly when it is not known which
		if (types.TypeListing.ListedAssembly(method) is { } listed) ListTypes(listed);
		if (method == types.AllTypesLister)
		{
			foreach (var assembly in types.Loader.Assemblies) ListTypes(assembly);
		}

		// the program runs static constructors by reflection
		if (!runsTypeInitializers && method == types.TypeInitializerLookup)
		{
			runsTypeInitializers = true;
			for (int i = 0; i < allListedTypes.Count; ++i) MarkTypeInitializer(allListedTypes[i]);
		}

		// the program creates objects of types it only knows at run time
		if (!activatesTypes && method == types.TypeActivatorLookup)
		{
			activatesTypes = true;
			for (int i = 0; i < reflectableTypes.Count; ++i) MarkActivator(reflectableTypes[i]);
		}

		// the program makes objects of types it only knows at run time without a constructor
		if (!createsUninitialized && method == types.UninitializedLookup)
		{
			createsUninitialized = true;
			for (int i = 0; i < reflectableTypes.Count; ++i) MarkUninitialized(reflectableTypes[i]);
		}

		// the program asks types it only knows at run time for their members
		if (!reflectsMembers && method == types.MemberTableLookup)
		{
			reflectsMembers = true;
			for (int i = 0; i < reflectableTypes.Count; ++i) MarkMembers(reflectableTypes[i]);
		}

		// ... and for their methods and constructors
		if (!reflectsMethods && (method == types.MemberMethodsLookup || method == types.MemberPropertiesLookup || method == types.MemberEventsLookup))
		{
			reflectsMethods = true;
			for (int i = 0; i < reflectedTypes.Count; ++i) MarkMemberMethods(reflectedTypes[i]);
		}

		// the program makes instantiations of generic methods at run time (see DescribeGenericMembers)
		if (!makesGenericMethods && method == types.GenericMethodLookup) makesGenericMethods = true;

		// ... and for their attributes
		if (!reflectsAttributes && method == types.MemberAttributesLookup)
		{
			reflectsAttributes = true;
			for (int i = 0; i < reflectedTypes.Count; ++i) MarkMemberAttributes(reflectedTypes[i]);
		}

		// the program asks for what the .NET SDK wrote for COM interfaces and classes
		if (!findsComDetails && method == types.ComDetailsLookup)
		{
			findsComDetails = true;
			foreach (var described in runtimeTypes.ToList()) MarkComDetails(described);
		}
	}

	/// <summary>
	/// Every type an assembly defines gets a runtime description, whether anything else in the program uses
	/// it or not. Generic type definitions are left out: a type without type arguments does not exist here.
	/// </summary>
	private void ListTypes(Mono.Cecil.AssemblyDefinition assembly)
	{
		if (listedTypes.ContainsKey(assembly)) return;
		var listed = new List<ResolvedType>();
		listedTypes.Add(assembly, listed);

		foreach (var module in assembly.Modules)
		{
			// the order of the metadata, which is the order .NET lists them in
			foreach (var definition in module.GetTypes().OrderBy(definition => definition.MetadataToken.RID))
			{
				if (definition.HasGenericParameters || (definition.DeclaringType == null && definition.Name == "<Module>")) continue;

				ResolvedType type;
				try
				{
					type = types.ResolveType(definition, GenericContext.Empty);
					if (type.Definition != definition || type.IsPointerLike) continue;
					RequireRuntimeType(type);
				}
				catch (CompilationException)
				{
					// a type that cannot be resolved (its base type does not exist): it is not listed
					continue;
				}

				listed.Add(type);
				allListedTypes.Add(type);
				if (runsTypeInitializers) MarkTypeInitializer(type);
			}
		}
	}

	/// <summary>What the program was published with as reflectable is kept whether anything uses it or not (see <see cref="ReflectableSet"/>).</summary>
	private void KeepReflectable()
	{
		var reflectable = types.Reflectable;
		foreach (var assembly in reflectable.Assemblies)
		{
			ListTypes(assembly);
			reflectableTypes.AddRange(listedTypes[assembly]);
		}
		foreach (var definition in reflectable.Types)
		{
			try
			{
				var type = types.ResolveType(definition, GenericContext.Empty);
				RequireRuntimeType(type);
				if (!reflectable.Contains(definition.Module.Assembly)) reflectableTypes.Add(type);
			}
			catch (CompilationException)
			{
				// a type that cannot be resolved (its base type does not exist): nothing of it can be kept
			}
		}
		foreach (var name in reflectable.Instantiations)
		{
			try
			{
				var type = types.GetNamedType(name);
				RequireRuntimeType(type);

				// an array type has no constructors or members of its own to keep
				if (!type.IsArray && !reflectableTypes.Contains(type)) reflectableTypes.Add(type);
			}
			catch (CompilationException)
			{
				// as above
			}
		}

		foreach (var name in reflectable.Methods)
		{
			try
			{
				var type = types.GetNamedType(name.DeclaringType);
				RequireRuntimeType(type);
				if (!reflectableTypes.Contains(type)) reflectableTypes.Add(type);

				ResolvedType[] arguments = [.. name.Arguments.Select(types.GetNamedType)];
				foreach (var definition in type.Definition!.Methods)
				{
					if (definition.Name == name.Name && definition.GenericParameters.Count == arguments.Length) namedGenericMethods.Add(type.GetMethod(definition, arguments));
				}
			}
			catch (CompilationException)
			{
				// as above
			}
		}

		if (activatesTypes)
		{
			for (int i = 0; i < reflectableTypes.Count; ++i) MarkActivator(reflectableTypes[i]);
		}
		if (createsUninitialized)
		{
			for (int i = 0; i < reflectableTypes.Count; ++i) MarkUninitialized(reflectableTypes[i]);
		}
		if (reflectsMembers)
		{
			for (int i = 0; i < reflectableTypes.Count; ++i) MarkMembers(reflectableTypes[i]);
		}
	}

	/// <summary>
	/// In a program that makes instantiations of generic methods at run time (MethodInfo.MakeGenericMethod) and
	/// asks types for their methods: the reflectable types list their generic methods, and the instantiations
	/// of those that are part of the program (the program calls them, or it was published with them) get the
	/// code that calls them with objects as arguments, so that they are found. Called when everything the
	/// program reaches is known; returns whether it made more code part of the program.
	/// </summary>
	private bool DescribeGenericMembers()
	{
		if (!makesGenericMethods || !reflectsMethods) return false;
		var generator = types.MethodDescriptions;

		if (!keepsNamedGenericMethods)
		{
			keepsNamedGenericMethods = true;
			foreach (var method in namedGenericMethods.Concat(KeptGenericMembers))
			{
				if (generator.CanDescribeGenericMember(method)) MarkMethod(method);
			}
		}

		for (int i = 0; i < reflectedTypes.Count; ++i)
		{
			var type = reflectedTypes[i];
			if (type.Definition == null || type.IsDelegate || type.Kind is not (ResolvedTypeKind.Class or ResolvedTypeKind.Struct or ResolvedTypeKind.Interface)) continue;

			if (typesWithGenericMembers.Add(type))
			{
				var definitions = new List<GenericMemberDefinition>();
				foreach (var definition in type.Definition.Methods)
				{
					if (!definition.HasGenericParameters) continue;
					try
					{
						if (generator.DescribeGenericDefinition(type, definition) is not { } described) continue;
						if (described.ReturnType != null) RequireRuntimeType(described.ReturnType);
						foreach (var parameter in described.ParameterTypes)
						{
							if (parameter != null) RequireRuntimeType(parameter);
						}
						if (described.Details != null) MarkMethod(described.Details);
						definitions.Add(described);
					}
					catch (CompilationException)
					{
						// a method the type cannot be asked for
					}
				}
				type.GenericMemberDefinitions = definitions;
				type.GenericMemberMethods = new List<ResolvedMethod>();
			}
			if (type.GenericMemberDefinitions.Count == 0) continue;

			foreach (var method in type.InstantiatedMethods.ToList())
			{
				if (method.GenericArguments.Count == 0 || !method.IsReachable || method.IsMember) continue;

				GenericMemberDefinition? listed = null;
				foreach (var described in type.GenericMemberDefinitions)
				{
					if (described.Definition == method.Definition) listed = described;
				}
				if (listed == null) continue;

				ResolvedMethod invoker;
				try
				{
					if (!generator.CanDescribeGenericMember(method)) continue;
					invoker = generator.GetMemberInvoker(method);

					RequireRuntimeType(method.ReturnType);
					foreach (var parameter in method.ParameterTypes) RequireRuntimeType(parameter);
					foreach (var argument in method.GenericArguments) RequireRuntimeType(argument);
				}
				catch (CompilationException)
				{
					// an instantiation that cannot be made at run time
					continue;
				}

				method.IsDescribed = true;
				method.IsMember = true;
				method.DescriptionInvoker = invoker;
				method.DescriptionDetails = listed.Details;
				((List<ResolvedMethod>)type.GenericMemberMethods).Add(method);
				MarkMethod(invoker);
			}
		}
		return queue.Count != 0;
	}

	/// <summary>Makes the code that reads and writes the fields of a reflectable type part of the program, and with it the fields.</summary>
	private void MarkMembers(ResolvedType type)
	{
		if (type.HasMembers) return;
		type.HasMembers = true;
		reflectedTypes.Add(type);

		try
		{
			type.FieldGetter = types.MemberAccess.GetFieldGetter(type);
			type.FieldSetter = types.MemberAccess.GetFieldSetter(type);
		}
		catch (CompilationException)
		{
			// a type whose fields cannot be resolved: reading one at run time throws
			type.FieldGetter = null;
			type.FieldSetter = null;
		}
		if (type.FieldGetter != null) MarkMethod(type.FieldGetter);
		if (type.FieldSetter != null) MarkMethod(type.FieldSetter);
		if (reflectsMethods) MarkMemberMethods(type);
		if (reflectsAttributes) MarkMemberAttributes(type);
	}

	/// <summary>Makes the code that creates the attributes of a reflectable type and of its fields and properties part of the program.</summary>
	private void MarkMemberAttributes(ResolvedType type)
	{
		if (type.AttributeFactory != null) return;
		try
		{
			type.AttributeFactory = types.MethodDescriptions.GetMemberAttributes(type);
		}
		catch (CompilationException)
		{
			// asking the type for attributes finds none
			return;
		}
		if (type.AttributeFactory != null) MarkMethod(type.AttributeFactory);
	}

	/// <summary>
	/// Makes the methods and constructors a reflectable type declares part of the program, with the code that
	/// calls each of them with objects as arguments and the code that creates its attributes.
	/// </summary>
	private void MarkMemberMethods(ResolvedType type)
	{
		if (type.Definition == null || type.MemberMethods.Count != 0) return;
		if (type.Kind is not (ResolvedTypeKind.Class or ResolvedTypeKind.Struct or ResolvedTypeKind.Interface) || type.IsDelegate) return;

		var generator = types.MethodDescriptions;
		var members = new List<ResolvedMethod>();
		type.MemberMethods = members;
		foreach (var definition in type.Definition.Methods)
		{
			if (definition.HasGenericParameters) continue;

			ResolvedMethod method;
			ResolvedMethod invoker;
			ResolvedMethod? details;
			try
			{
				method = type.GetMethod(definition);
				if (!generator.CanDescribeMember(method)) continue;
				invoker = generator.GetMemberInvoker(method);
				details = generator.GetDetails(method);

				RequireRuntimeType(method.ReturnType);
				foreach (var parameter in method.ParameterTypes) RequireRuntimeType(parameter);
			}
			catch (CompilationException)
			{
				// a method the type cannot be asked for
				continue;
			}

			method.IsDescribed = true;
			method.IsMember = true;
			method.DescriptionInvoker = invoker;
			method.DescriptionDetails = details;
			if (bindsDelegates) MarkBoundMember(method);
			members.Add(method);
			MarkMethod(invoker);
			if (details != null) MarkMethod(details);
		}
	}

	/// <summary>
	/// A method of a reflectable type in a program that makes delegates of such methods at run time. A delegate
	/// holds the function of the method, so the method is part of the program even when the code that calls it
	/// with objects as arguments has a copy of it; and a delegate of an instance method of a value type has
	/// the box as its receiver, so such a method gets the entry that takes it.
	/// </summary>
	private void MarkBoundMember(ResolvedMethod method)
	{
		if (method.IsConstructor || !method.HasILBody) return;
		MarkMethod(method);
		if (method.DeclaringType.IsValueType && !method.IsStatic) method.NeedsUnboxingEntry = true;
	}

	/// <summary>
	/// A delegate type with a runtime description in a program that makes delegates of types it only knows at
	/// run time: objects of it can be made, and the types its Invoke method returns and takes are described,
	/// which is what a method is compared with.
	/// </summary>
	private void MarkBoundDelegateType(ResolvedType type)
	{
		if (type.IsGenericDefinition || type.IsAbstract || type.Definition == null) return;
		ResolvedMethod? invoke;
		try
		{
			invoke = type.FindMethod("Invoke");
			if (invoke == null) return;
			MarkConstructed(type);
			RequireRuntimeType(invoke.ReturnType);
			foreach (var parameter in invoke.ParameterTypes) RequireRuntimeType(parameter);
		}
		catch (CompilationException)
		{
			// a delegate type with a signature that cannot be resolved: nothing can be bound to it
		}
	}

	/// <summary>Makes the code that creates an object of a reflectable type part of the program, and with it every constructor of the type.</summary>
	private void MarkActivator(ResolvedType type)
	{
		if (type.ReflectionActivator != null) return;
		ResolvedMethod factory;
		try
		{
			factory = types.Activation.GetFactoryOfAllConstructors(type);
		}
		catch (CompilationException)
		{
			return;
		}
		type.ReflectionActivator = factory;
		MarkMethod(factory);
	}

	/// <summary>A reflectable type objects can be made of without a constructor counts as created: what objects of it need is part of the program.</summary>
	private void MarkUninitialized(ResolvedType type)
	{
		if (type.IsGenericDefinition || type.IsAbstract || type == types.String) return;
		if (type.Kind == ResolvedTypeKind.Class || type.IsValueType) MarkConstructed(type);
	}

	/// <summary>Makes the code that runs the static constructor of a listed type part of the program, and with it the constructor.</summary>
	private void MarkTypeInitializer(ResolvedType type)
	{
		ResolvedMethod runner;
		try
		{
			if (type.StaticConstructor == null) return;

			// which of the two runs the finalizers, and whether one does, is not for the program to say (StartFinalizers)
			if (type == types.FinalizerThreadType || type == types.FinalizerMainType) return;

			// the same for what is done for threads of native code (StartNativeThreads)
			if (type == types.NativeThreadsType) return;

			// ... and for how objects are asked which interfaces they can be used through (MarkConstructed)
			if (type == types.DynamicCastsType) return;
			runner = types.TypeListing.GetInitializerRunner(type);
		}
		catch (CompilationException)
		{
			return;
		}
		type.TypeInitializerRunner = runner;
		MarkMethod(runner);
	}

	/// <summary>A method whose address is taken, which is what a delegate is made of.</summary>
	private void MarkDelegateTarget(ResolvedMethod method)
	{
		if (!knownDelegateTargets.Add(method)) return;
		delegateTargets.Add(method);
		if (describesMethods) DescribeMethod(method);
	}

	/// <summary>
	/// Makes the code that calls the method with objects as arguments and the code that creates its attributes
	/// part of the program, and the types of its signature types the program has objects of.
	/// </summary>
	private void DescribeMethod(ResolvedMethod method)
	{
		var generator = types.MethodDescriptions;
		if (method.IsMember)
		{
			// described as a member of its type; a delegate of a method of a value type has the box as its receiver
			if (method.DeclaringType.IsValueType && !method.IsStatic) method.NeedsUnboxingEntry = true;
			return;
		}
		if (!generator.CanDescribe(method)) return;

		ResolvedMethod invoker;
		ResolvedMethod? details;
		try
		{
			invoker = generator.GetInvoker(method);
			details = generator.GetDetails(method);
		}
		catch (CompilationException)
		{
			// asking a delegate of this method for its method throws at run time
			return;
		}

		// a delegate of a method of a value type has the box as its receiver; the table names the function such delegates hold
		if (method.DeclaringType.IsValueType && !method.IsStatic) method.NeedsUnboxingEntry = true;

		method.IsDescribed = true;
		method.DescriptionInvoker = invoker;
		method.DescriptionDetails = details;
		MarkMethod(invoker);
		if (details != null) MarkMethod(details);

		RequireRuntimeType(method.DeclaringType);
		RequireRuntimeType(method.ReturnType);
		foreach (var parameter in method.ParameterTypes) RequireRuntimeType(parameter);
	}

	/// <summary>
	/// A delegate type the program has a type object of. The type object is all Marshal.GetDelegateForFunctionPointer(IntPtr, Type)
	/// gets when its argument is not a constant, so the code that makes such delegates has to be reachable from it.
	/// </summary>
	private void MarkDescribedDelegateType(ResolvedType type)
	{
		if (describedDelegateTypes.Contains(type)) return;
		describedDelegateTypes.Add(type);
		if (findsDelegateFactories) MarkDelegateFactory(type);
	}

	private void MarkDelegateFactory(ResolvedType type)
	{
		ResolvedMethod factory;
		try
		{
			factory = types.Interop.GetDelegateFactory(type);
		}
		catch (CompilationException)
		{
			// a signature native code cannot have (or System.Delegate itself): asking for it at run time throws
			return;
		}
		type.NativeDelegateFactory = factory;
		MarkMethod(factory);
	}

	private void MarkStaticField(ResolvedField field)
	{
		field.IsUsed = true;
		MarkModule(field.Definition.Module);
		MarkType(field.DeclaringType);
		MarkType(field.FieldType);
	}

	// ---- scanning ----

	private void ScanBody(IRMethod body)
	{
		foreach (var variable in body.Parameters) MarkType(variable.Type);
		foreach (var variable in body.Locals) MarkType(variable.Type);
		foreach (var variable in body.Temps) MarkType(variable.Type);
		foreach (var variable in body.StackSlots) MarkType(variable.Type);

		foreach (var region in body.Regions)
		{
			foreach (var handler in region.Handlers)
			{
				if (handler.CatchType != null) RequireRuntimeType(handler.CatchType);
			}
		}

		foreach (var node in body.AllNodes())
		{
			if (node is IRExpression expression) MarkType(expression.Type);

			switch (node)
			{
				case IRCall call:
					switch (call.Kind)
					{
						case IRCallKind.Direct: MarkMethod(call.Method); break;
						case IRCallKind.Virtual: MarkVirtualCall(call.Method); break;
						case IRCallKind.GenericVirtual: MarkGenericVirtualCall(call.Method); break;
						default: MarkInterfaceCall(call.Method); break;
					}
					break;

				case IRCallIndirect indirect:
					foreach (var parameterType in indirect.ParameterTypes) MarkType(parameterType);
					break;

				case IRFunctionPointer function:
					MarkMethod(function.Method);
					if (function.Unboxing)
					{
						// called with the boxed value as receiver
						function.Method.NeedsUnboxingEntry = true;
						RequireRuntimeType(function.Method.DeclaringType);
					}
					MarkDelegateTarget(function.Method);
					break;

				case IRTypeObject typeObject:
					// the object is created from the runtime description of the type by the core library
					RequireRuntimeType(typeObject.Described);
					typeObject.Described.IsVariantTarget = true;
					MarkMethod(types.TypeObjectFactory);
					if (typeObject.Described.IsDelegate) MarkDescribedDelegateType(typeObject.Described);
					break;

				case IRVirtualFunctionPointer function:
					if (function.Method.DeclaringType.IsInterface) MarkInterfaceCall(function.Method);
					else MarkVirtualCall(function.Method);
					MarkVirtualDelegateTarget(function.Method);
					break;

				case IRAllocateObject allocation:
					MarkConstructed(allocation.Type);
					break;

				case IRNewArray array:
					MarkConstructed(array.Type);
					break;

				case IRNewMultiDimArray array:
					MarkConstructed(array.Type);
					break;

				case IRConstString:
					MarkConstructed(types.String);
					break;

				case IRBox box:
					box.ValueType.IsBoxed = true;
					MarkConstructed(box.ValueType);
					break;

				case IRUnbox unbox:
					RequireRuntimeType(unbox.ValueType);
					break;

				case IRCastClass cast:
					RequireRuntimeType(cast.TargetType);
					cast.TargetType.IsVariantTarget = true;
					break;

				case IRIsInstance test:
					RequireRuntimeType(test.TargetType);
					test.TargetType.IsVariantTarget = true;
					break;

				case IRLoadStaticField load:
					MarkStaticField(load.Field);
					break;

				case IRStaticFieldAddress address:
					MarkStaticField(address.Field);
					break;

				case IRStoreStaticField store:
					MarkStaticField(store.Field);
					break;

				case IRLoadField load:
					MarkType(load.Field.DeclaringType);
					break;

				case IRFieldAddress address:
					MarkType(address.Field.DeclaringType);
					break;

				case IRStoreField store:
					MarkType(store.Field.DeclaringType);
					break;

				case IRElementAddress address:
					MarkType(address.ElementType);
					break;

				case IRMultiDimElementAddress address:
					MarkType(address.ElementType);
					break;

				case IRStoreElement store:
					MarkType(store.ElementType);
					break;

				case IRStoreIndirect store:
					MarkType(store.ValueType);
					break;

				case IRInitObject init:
					MarkType(init.ValueType);
					break;

				case IRSizeOf size:
					MarkType(size.MeasuredType);
					break;

				case IREnsureStaticInit init:
					MarkType(init.Type);
					MarkMethod(init.Type.StaticConstructor!);
					break;
			}
		}
	}
}
