using IL2X.Core.Interop;
using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Turns Cecil metadata references into resolved, fully instantiated types and members.
/// Generic parameters are substituted here, so every later stage works on concrete types only.
/// </summary>
public sealed partial class TypeSystemContext
{
	/// <summary>Deeper nesting of generic arguments than this means a type that would expand forever.</summary>
	private const int MaxGenericDepth = 24;

	private static readonly Dictionary<string, ResolvedTypeKind> primitiveKinds = new()
	{
		["Void"] = ResolvedTypeKind.Void,
		["Boolean"] = ResolvedTypeKind.Boolean,
		["Char"] = ResolvedTypeKind.Char,
		["SByte"] = ResolvedTypeKind.SByte,
		["Byte"] = ResolvedTypeKind.Byte,
		["Int16"] = ResolvedTypeKind.Int16,
		["UInt16"] = ResolvedTypeKind.UInt16,
		["Int32"] = ResolvedTypeKind.Int32,
		["UInt32"] = ResolvedTypeKind.UInt32,
		["Int64"] = ResolvedTypeKind.Int64,
		["UInt64"] = ResolvedTypeKind.UInt64,
		["IntPtr"] = ResolvedTypeKind.IntPtr,
		["UIntPtr"] = ResolvedTypeKind.UIntPtr,
		["Single"] = ResolvedTypeKind.Single,
		["Double"] = ResolvedTypeKind.Double
	};

	private readonly Dictionary<(TypeDefinition Definition, string Arguments), ResolvedType> definitionTypes = [];
	private readonly Dictionary<ResolvedType, ResolvedType> arrayTypes = [];
	private readonly Dictionary<TypeDefinition, ResolvedType> genericDefinitionTypes = [];
	private readonly Dictionary<ResolvedType, ResolvedType> pointerTypes = [];
	private readonly Dictionary<ResolvedType, ResolvedType> byRefTypes = [];
	private readonly Dictionary<ResolvedType, int> genericDepths = [];
	private readonly List<ResolvedType> allTypes = [];
	private readonly ValueTypeMethodSynthesizer valueTypeMethods;

	public TypeSystemContext(AssemblyLoader loader, SimdDescription? simd = null)
	{
		Loader = loader;
		Simd = simd ?? SimdDescription.None;
		CoreLibModule = loader.CoreLib.MainModule;
		valueTypeMethods = new ValueTypeMethodSynthesizer(CoreLibModule);

		Object = GetCoreType("System", "Object");
		ValueType = GetCoreType("System", "ValueType");
		Enum = GetCoreType("System", "Enum");
		Void = GetCoreType("System", "Void");
		Boolean = GetCoreType("System", "Boolean");
		Char = GetCoreType("System", "Char");
		SByte = GetCoreType("System", "SByte");
		Byte = GetCoreType("System", "Byte");
		Int16 = GetCoreType("System", "Int16");
		UInt16 = GetCoreType("System", "UInt16");
		Int32 = GetCoreType("System", "Int32");
		UInt32 = GetCoreType("System", "UInt32");
		Int64 = GetCoreType("System", "Int64");
		UInt64 = GetCoreType("System", "UInt64");
		IntPtr = GetCoreType("System", "IntPtr");
		UIntPtr = GetCoreType("System", "UIntPtr");
		Single = GetCoreType("System", "Single");
		Double = GetCoreType("System", "Double");
		String = GetCoreType("System", "String");
		Array = GetCoreType("System", "Array");
		Delegate = GetCoreType("System", "Delegate");
		Exception = GetCoreType("System", "Exception");
		TypeClass = GetCoreType("System", "Type");

		FunctionPointer = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.FunctionPointer, "method*"), []);
	}

	public AssemblyLoader Loader { get; }

	/// <summary>
	/// When set, a type that does not exist in the loaded assemblies does not stop the compilation: it is
	/// reported here once and resolves to the class IL2X.Runtime.MissingType of the core library, which has no
	/// members and no instances. A field of such a type is a reference that stays null, a cast to it fails,
	/// and using a member of it is code that cannot be compiled (it throws when it is reached).
	/// Programs carry such types in code for platforms and features they never use at run time.
	/// </summary>
	public Action<string>? MissingTypeReporter { get; set; }

	private readonly HashSet<string> missingTypes = [];
	private TypeDefinition? missingTypeDefinition;

	/// <summary>Whether the type is the stand-in for a type that does not exist (see <see cref="MissingTypeReporter"/>).</summary>
	public bool IsMissingType(ResolvedType type) => missingTypeDefinition != null && type.Definition == missingTypeDefinition;

	/// <summary>
	/// The SIMD level everything resolved here is compiled for. It is part of the type system because it
	/// decides the size of System.Numerics.Vector&lt;T&gt; and the value of the constants code is specialized on.
	/// </summary>
	public SimdDescription Simd { get; }
	public ModuleDefinition CoreLibModule { get; }

	public ResolvedType Object { get; }
	public ResolvedType ValueType { get; }
	public ResolvedType Enum { get; }
	public ResolvedType Void { get; }
	public ResolvedType Boolean { get; }
	public ResolvedType Char { get; }
	public ResolvedType SByte { get; }
	public ResolvedType Byte { get; }
	public ResolvedType Int16 { get; }
	public ResolvedType UInt16 { get; }
	public ResolvedType Int32 { get; }
	public ResolvedType UInt32 { get; }
	public ResolvedType Int64 { get; }
	public ResolvedType UInt64 { get; }
	public ResolvedType IntPtr { get; }
	public ResolvedType UIntPtr { get; }
	public ResolvedType Single { get; }
	public ResolvedType Double { get; }
	public ResolvedType String { get; }
	public ResolvedType Array { get; }
	public ResolvedType Delegate { get; }
	public ResolvedType Exception { get; }

	/// <summary>System.Type.</summary>
	public ResolvedType TypeClass { get; }

	/// <summary>
	/// The one function pointer type. Signatures are not tracked: a function pointer is cast to the
	/// signature of the call site, which always knows it.
	/// </summary>
	public ResolvedType FunctionPointer { get; }

	/// <summary>The P/Invoke methods the linker binds; all others are looked up when they are called for the first time.</summary>
	public DirectPInvokeSet DirectPInvokes { get; init; } = new();

	/// <summary>What the target of the run says of the address of a [NativeExtern] method (<see cref="TargetDescription.NativeMethodsHaveAddresses"/>).</summary>
	public bool NativeMethodsHaveAddresses { get; init; }

	/// <summary>Whether the program is built as a library a host application runs (<see cref="TargetDescription.IsLibrary"/>).</summary>
	public bool IsLibrary { get; init; }

	/// <summary>Whether the host of a library can call it from several threads (<see cref="TargetDescription.HostHasThreads"/>).</summary>
	public bool HostHasThreads { get; init; } = true;

	private InteropStubGenerator? interop;

	/// <summary>Generates the methods that call native functions and the entry points native code calls (P/Invoke, delegates as function pointers).</summary>
	internal InteropStubGenerator Interop => interop ??= new InteropStubGenerator(this);

	/// <summary>The P/Invoke method the linker binds whose address the generated field holds, or null (see <see cref="DirectImport"/>).</summary>
	public DirectImport? GetDirectImport(FieldDefinition field) => Interop.GetDirectImport(field);

	private ActivationStubGenerator? activation;

	/// <summary>Generates the methods that create objects of a type from an array of arguments (Activator.CreateInstance(Type, object[])).</summary>
	internal ActivationStubGenerator Activation => activation ??= new ActivationStubGenerator(this);

	/// <summary>
	/// The type a name refers to the way Type.GetType(string) reads it: "Namespace.Name" is looked for in the
	/// given assembly and then in the core library, "Namespace.Name, Assembly" in the named assembly. Nested
	/// types are written "Outer+Inner". Returns null when there is no such type, like Type.GetType does.
	/// </summary>
	public ResolvedType? FindTypeByName(string name, AssemblyDefinition callingAssembly)
	{
		// generic types, arrays, pointers and references: looked up when the program runs
		if (name.Contains('[') || name.Contains('`') || name.Contains('*') || name.Contains('&')) return null;

		string typeName = name;
		string? assemblyName = null;
		int comma = name.IndexOf(',');
		if (comma >= 0)
		{
			typeName = name[..comma];
			string rest = name[(comma + 1)..];
			int next = rest.IndexOf(',');
			assemblyName = (next < 0 ? rest : rest[..next]).Trim();
		}
		typeName = typeName.Trim().Replace('+', '/');
		if (typeName.Length == 0) return null;

		IEnumerable<AssemblyDefinition> candidates;
		if (assemblyName != null)
		{
			candidates = Loader.Assemblies.Where(assembly => string.Equals(assembly.Name.Name, assemblyName, StringComparison.OrdinalIgnoreCase));
			// the names of the framework assemblies all mean the core library
			if (!candidates.Any() && Loader.IsFrameworkAssemblyName(assemblyName)) candidates = [Loader.CoreLib];
		}
		else
		{
			candidates = [callingAssembly, Loader.CoreLib];
		}

		foreach (var assembly in candidates)
		{
			foreach (var module in assembly.Modules)
			{
				var definition = module.GetType(typeName);
				if (definition == null) continue;
				if (definition.HasGenericParameters) return null;
				return GetDefinitionType(definition, []);
			}
		}
		return null;
	}

	private ResolvedMethod? typeObjectFactory;

	/// <summary>System.RuntimeType.FromHandle(void*): returns the System.Type object for the runtime description of a type.</summary>
	public ResolvedMethod TypeObjectFactory => typeObjectFactory ??= GetCoreType("System", "RuntimeType").FindMethod("FromHandle")
		?? throw new CompilationException("The core library does not define System.RuntimeType.FromHandle");

	private CustomAttributeIndex? customAttributes;

	/// <summary>What the program was published with as reflectable; empty unless names were given.</summary>
	internal ReflectableSet Reflectable { get; init; } = ReflectableSet.Empty;

	/// <summary>The type a name of the reflectable set stands for.</summary>
	internal ResolvedType GetNamedType(ReflectableTypeName name)
	{
		var type = name.Arguments.Count == 0 ? ResolveType(name.Definition, GenericContext.Empty)
			: GetDefinitionType(name.Definition, [.. name.Arguments.Select(GetNamedType)]);
		foreach (int rank in name.ArrayRanks) type = rank == 1 ? GetArrayType(type) : GetMultiDimArrayType(type, rank);
		return type;
	}

	/// <summary>Which attribute types are applied somewhere in the program.</summary>
	internal CustomAttributeIndex CustomAttributes => customAttributes ??= new CustomAttributeIndex(this);

	private ResolvedMethod? fieldTableLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.FieldCount(void*): a program that calls it lists the fields of types
	/// (System.Type.GetFields) and needs the field tables of its types. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? FieldTableLookup => fieldTableLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "FieldCount");

	private ResolvedMethod? arrayElementBoxer;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.ArrayGetValue(Array, int): a program that calls it reads elements of arrays
	/// as objects (System.Array.GetValue), and the runtime boxes those that are values. Null when the core
	/// library has no such method.
	/// </summary>
	public ResolvedMethod? ArrayElementBoxer => arrayElementBoxer ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "ArrayGetValue");

	private ResolvedMethod? valueBoxer;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.BoxBytesOrNull(void*, void*, int): a program that calls it boxes values of
	/// types it only knows at run time (Enum.ToObject, Marshal.PtrToStructure with a Type, ...). Null when the
	/// core library has no such method.
	/// </summary>
	public ResolvedMethod? ValueBoxer => valueBoxer ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "BoxBytesOrNull");

	private ResolvedMethod? sealedLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.TypeFlagsWithSealed(void*): a program that calls it asks types whether
	/// they are sealed (System.Type.IsSealed) and needs that in the descriptions of its types. Null when the
	/// core library has no such method.
	/// </summary>
	public ResolvedMethod? SealedLookup => sealedLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "TypeFlagsWithSealed");

	private ResolvedMethod? interfaceTableLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.InterfaceCount(void*): a program that calls it lists the interfaces of
	/// types (System.Type.GetInterfaces) and needs every interface of every described type. Null when the
	/// core library has no such method.
	/// </summary>
	public ResolvedMethod? InterfaceTableLookup => interfaceTableLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "InterfaceCount");

	private ResolvedMethod? typeAssignableLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.TypeIsAssignable(void*, void*): a program that calls it compares types
	/// (System.Type.IsAssignableFrom), also ones it has no objects of, so those name the interfaces they
	/// implement as well. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? TypeAssignableLookup => typeAssignableLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "TypeIsAssignable");

	private ResolvedMethod? delegateFactoryLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.DelegateFactory(void*): finds the function that makes a delegate of a type
	/// given as an object from a native function. A program that calls it needs those functions for the
	/// delegate types it creates type objects of. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? DelegateFactoryLookup => delegateFactoryLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "DelegateFactory");

	private ResolvedMethod? methodTableLookup;
	private bool methodTableLookupSearched;

	/// <summary>
	/// IL2X.Runtime.MethodNative.Find(delegate*): finds the description of the method a delegate is made of
	/// (System.Delegate.Method). A program that calls it needs the descriptions of the methods it makes
	/// delegates of. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? MethodTableLookup
	{
		get
		{
			if (!methodTableLookupSearched)
			{
				methodTableLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "MethodNative") != null) methodTableLookup = GetCoreType("IL2X.Runtime", "MethodNative").FindMethod("Find");
			}
			return methodTableLookup;
		}
	}

	private MethodDescriptionGenerator? methodDescriptions;

	/// <summary>Generates the code behind the descriptions of methods.</summary>
	internal MethodDescriptionGenerator MethodDescriptions => methodDescriptions ??= new MethodDescriptionGenerator(this);

	/// <summary>The IL2X_PARAMETER flags of a parameter of a described method.</summary>
	public int ParameterFlags(ResolvedMethod method, int index) => MethodDescriptions.ParameterFlags(method, index);

	/// <summary>The IL2X_PARAMETER flags of a parameter of a described method that is known by its definition alone.</summary>
	public int ParameterFlags(MethodDefinition definition, int index, bool isReference) => MethodDescriptions.ParameterFlags(definition, index, isReference);

	private TypeListingGenerator? typeListing;

	/// <summary>Generates the code behind Assembly.GetTypes and the static constructors reflection can run.</summary>
	internal TypeListingGenerator TypeListing => typeListing ??= new TypeListingGenerator(this);

	private ResolvedMethod? allTypesLister;
	private bool allTypesListerSearched;

	/// <summary>
	/// System.Reflection.RuntimeAssembly.GetTypes(): what a call of Assembly.GetTypes reaches when the compiler
	/// does not know which assembly it is called on. A program that contains it keeps the types of every
	/// assembly. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? AllTypesLister
	{
		get
		{
			if (!allTypesListerSearched)
			{
				allTypesListerSearched = true;
				if (CoreLibModule.GetType("System.Reflection", "RuntimeAssembly") != null) allTypesLister = GetCoreType("System.Reflection", "RuntimeAssembly").FindMethod("GetTypes", []);
			}
			return allTypesLister;
		}
	}

	private ResolvedMethod? typeInitializerLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.TypeInitializer(void*): finds the function that runs the static constructor
	/// of a type given as an object. A program that calls it keeps the static constructors of the types it
	/// lists. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? TypeInitializerLookup => typeInitializerLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "TypeInitializer");

	private ResolvedMethod? typeActivatorLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.TypeActivator(void*): finds the function that creates an object of a type
	/// given as an object. A program that calls it keeps the constructors of its reflectable types (see
	/// <see cref="ReflectableSet"/>). Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? TypeActivatorLookup => typeActivatorLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "TypeActivator");

	private ResolvedMethod? objectFinalize;

	/// <summary>System.Object.Finalize(): the method a finalizer (~T) overrides.</summary>
	public ResolvedMethod ObjectFinalize => objectFinalize ??= Object.FindMethod("Finalize")
		?? throw new CompilationException("The core library has no System.Object.Finalize");

	/// <summary>
	/// IL2X.Runtime.FinalizerThread and FinalizerMain: the static constructor of one of them runs before Main in
	/// a program that creates objects of a class with a finalizer (see <see cref="Analysis.ProgramAnalyzer.FinalizerStarter"/>).
	/// </summary>
	public ResolvedType FinalizerThreadType => GetCoreType("IL2X.Runtime", "FinalizerThread");
	public ResolvedType FinalizerMainType => GetCoreType("IL2X.Runtime", "FinalizerMain");

	private ResolvedMethod? callbackEnter;

	/// <summary>
	/// IL2X.Runtime.CallbackTransition.Enter(void*): the first thing every function does that native code
	/// can call. A program that has it can be called by native code, also on threads native code started.
	/// </summary>
	public ResolvedMethod? CallbackEnter => callbackEnter ??= FindOptionalCoreMethod("IL2X.Runtime", "CallbackTransition", "Enter");

	/// <summary>
	/// IL2X.Runtime.NativeThreads: its static constructor runs before Main in a program that native code can
	/// call and that can start threads (see <see cref="Analysis.ProgramAnalyzer.NativeThreadStarter"/>).
	/// </summary>
	public ResolvedType NativeThreadsType => GetCoreType("IL2X.Runtime", "NativeThreads");

	private ResolvedType? dynamicCastable;

	/// <summary>
	/// System.Runtime.InteropServices.IDynamicInterfaceCastable: an object of a class that implements it is
	/// asked when it is cast to an interface its class does not implement, or called through one.
	/// </summary>
	public ResolvedType DynamicCastable => dynamicCastable ??= GetCoreType("System.Runtime.InteropServices", "IDynamicInterfaceCastable");

	/// <summary>
	/// IL2X.Runtime.DynamicCasts: its static constructor runs before Main in a program that creates objects of
	/// a class that implements <see cref="DynamicCastable"/> (see <see cref="Analysis.ProgramAnalyzer.DynamicCastStarter"/>).
	/// </summary>
	public ResolvedType DynamicCastsType => GetCoreType("IL2X.Runtime", "DynamicCasts");

	private ResolvedMethod? uninitializedLookup;

	/// <summary>
	/// IL2X.Runtime.ReflectionNative.NewUninitialized(void*): makes an object of a type given as an object
	/// without a constructor. In a program that calls it the reflectable types count as created (see
	/// <see cref="ReflectableSet"/>) and the descriptions of types say which of them the program has objects
	/// of. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? UninitializedLookup => uninitializedLookup ??= FindOptionalCoreMethod("IL2X.Runtime", "ReflectionNative", "NewUninitialized");

	private ResolvedMethod? memberTableLookup;
	private bool memberTableLookupSearched;

	/// <summary>
	/// IL2X.Runtime.MemberNative.Find(void*): finds the members of a type given as an object. A program that
	/// calls it keeps the members of its reflectable types (see <see cref="ReflectableSet"/>). Null when the
	/// core library has no such method.
	/// </summary>
	public ResolvedMethod? MemberTableLookup
	{
		get
		{
			if (!memberTableLookupSearched)
			{
				memberTableLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "MemberNative") != null) memberTableLookup = GetCoreType("IL2X.Runtime", "MemberNative").FindMethod("Find");
			}
			return memberTableLookup;
		}
	}

	/// <summary>
	/// IL2X.Runtime.MemberNative.MethodCount(int): the number of methods and constructors of a reflectable
	/// type. A program that calls it keeps every method and constructor of its reflectable types. Null when
	/// the core library has no such method.
	/// </summary>
	public ResolvedMethod? MemberMethodsLookup => MemberTableLookup?.DeclaringType.FindMethod("MethodCount");

	/// <summary>
	/// IL2X.Runtime.MemberNative.PropertyCount(int): the number of properties of a reflectable type. A program
	/// that calls it keeps the properties of its reflectable types and, for their accessors, the methods.
	/// Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? MemberPropertiesLookup => MemberTableLookup?.DeclaringType.FindMethod("PropertyCount");

	/// <summary>
	/// IL2X.Runtime.EventNative.Count(int): the number of events of a reflectable type. A program that calls
	/// it keeps the events of its reflectable types and, for the methods that add and remove handlers, the
	/// methods. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? MemberEventsLookup
	{
		get
		{
			if (!memberEventsLookupSearched)
			{
				memberEventsLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "EventNative") != null) memberEventsLookup = GetCoreType("IL2X.Runtime", "EventNative").FindMethod("Count");
			}
			return memberEventsLookup;
		}
	}

	private ResolvedMethod? memberEventsLookup;
	private bool memberEventsLookupSearched;

	/// <summary>
	/// IL2X.Runtime.MemberNative.Attributes(int): the code that creates the custom attributes of a reflectable
	/// type and of its fields and properties. A program that calls it keeps those attributes. Null when the
	/// core library has no such method.
	/// </summary>
	public ResolvedMethod? MemberAttributesLookup => MemberTableLookup?.DeclaringType.FindMethod("Attributes");

	/// <summary>
	/// IL2X.Runtime.ComDetailsNative.Find(void*, int): what the .NET SDK wrote for a COM interface or COM class
	/// ([GeneratedComInterface], [GeneratedComClass]), which .NET finds through an attribute of the type. In a
	/// program that calls it, the described types with such an attribute keep the code that creates it.
	/// Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? ComDetailsLookup
	{
		get
		{
			if (!comDetailsLookupSearched)
			{
				comDetailsLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "ComDetailsNative") != null) comDetailsLookup = GetCoreType("IL2X.Runtime", "ComDetailsNative").FindMethod("Find");
			}
			return comDetailsLookup;
		}
	}

	private ResolvedMethod? comDetailsLookup;
	private bool comDetailsLookupSearched;

	private MemberAccessGenerator? memberAccess;

	/// <summary>Generates the code that reads and writes the members of reflectable types.</summary>
	internal MemberAccessGenerator MemberAccess => memberAccess ??= new MemberAccessGenerator(this);

	/// <summary>System.Nullable&lt;T&gt; for some T.</summary>
	public static bool IsNullable(ResolvedType type) => type.GenericArguments.Count == 1 && type.Definition is { Name: "Nullable`1", Namespace: "System" };

	/// <summary>Every type resolved so far, in creation order.</summary>
	public IReadOnlyList<ResolvedType> AllTypes => allTypes;

	/// <summary>Returns a non generic type of the core library.</summary>
	/// <summary>
	/// A method of a type a core library may leave out, by its name: null when the core library of the
	/// target has no such type or the type no such method (a target without reflection tables, or one
	/// native code cannot call).
	/// </summary>
	private ResolvedMethod? FindOptionalCoreMethod(string @namespace, string typeName, string methodName)
	{
		return CoreLibModule.GetType(@namespace, typeName) is { } definition ? GetDefinitionType(definition, []).FindMethod(methodName) : null;
	}

	public ResolvedType GetCoreType(string @namespace, string name)
	{
		var definition = CoreLibModule.GetType(@namespace, name)
			?? throw new CompilationException($"The core library does not define {@namespace}.{name}");
		return GetDefinitionType(definition, []);
	}

	public ResolvedType GetPrimitiveType(ResolvedTypeKind kind) => kind switch
	{
		ResolvedTypeKind.Void => Void,
		ResolvedTypeKind.Boolean => Boolean,
		ResolvedTypeKind.Char => Char,
		ResolvedTypeKind.SByte => SByte,
		ResolvedTypeKind.Byte => Byte,
		ResolvedTypeKind.Int16 => Int16,
		ResolvedTypeKind.UInt16 => UInt16,
		ResolvedTypeKind.Int32 => Int32,
		ResolvedTypeKind.UInt32 => UInt32,
		ResolvedTypeKind.Int64 => Int64,
		ResolvedTypeKind.UInt64 => UInt64,
		ResolvedTypeKind.IntPtr => IntPtr,
		ResolvedTypeKind.UIntPtr => UIntPtr,
		ResolvedTypeKind.Single => Single,
		ResolvedTypeKind.Double => Double,
		_ => throw new ArgumentOutOfRangeException(nameof(kind))
	};

	public ResolvedType GetArrayType(ResolvedType elementType)
	{
		if (!arrayTypes.TryGetValue(elementType, out var type))
		{
			type = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.Array, elementType.FullName + "[]")
			{
				ElementType = elementType,
				BaseType = Array
			}, [elementType]);
			arrayTypes.Add(elementType, type);
		}
		return type;
	}

	/// <summary>
	/// The class of the core library whose methods implement the generic collection interfaces for arrays of the
	/// element type (IL2X.Runtime.SZArrayHelper&lt;T&gt;); null when arrays of the type implement none.
	/// The methods are compiled like those of any class, but only ever run with an array as 'this'.
	/// </summary>
	public ResolvedType? GetArrayInterfaceHelper(ResolvedType elementType)
	{
		// pointers cannot be type arguments
		if (elementType.IsPointerLike) return null;
		var definition = CoreLibModule.GetType("IL2X.Runtime", "SZArrayHelper`1");
		return definition != null ? GetDefinitionType(definition, [elementType]) : null;
	}

	/// <summary>
	/// The method of the core library that stands in for a helper the C# compiler writes into the program
	/// to reach the elements of an inline array (<c>&lt;PrivateImplementationDetails&gt;.InlineArrayAsSpan</c>,
	/// <c>InlineArrayElementRef</c>, ...), or null. Those helpers reinterpret the address of the struct
	/// (Unsafe.As, Unsafe.Add), which a target without addresses cannot compile: its core library has the
	/// class IL2X.Runtime.InlineArrays with a method of the same name and shape for each, and every call of
	/// a helper is a call of that method. A core library without the class (C, LLVM) compiles the helpers
	/// as they are.
	/// </summary>
	private MethodDefinition? InlineArrayHelper(MethodDefinition definition)
	{
		if (!definition.Name.StartsWith("InlineArray", StringComparison.Ordinal) || definition.DeclaringType.Name != "<PrivateImplementationDetails>") return null;
		if (!inlineArrayHelpersKnown)
		{
			inlineArrayHelpers = CoreLibModule.GetType("IL2X.Runtime", "InlineArrays");
			inlineArrayHelpersKnown = true;
		}
		if (inlineArrayHelpers == null) return null;

		foreach (var candidate in inlineArrayHelpers.Methods)
		{
			if (candidate.Name == definition.Name && candidate.GenericParameters.Count == definition.GenericParameters.Count
				&& candidate.Parameters.Count == definition.Parameters.Count) return candidate;
		}
		return null;
	}

	private TypeDefinition? inlineArrayHelpers;
	private bool inlineArrayHelpersKnown;

	/// <summary>The class of the core library that compares the values of a Nullable&lt;T&gt; of the given T.</summary>
	public ResolvedType GetNullableComparer(ResolvedType valueType)
	{
		var definition = CoreLibModule.GetType("System.Collections.Generic", "NullableComparer`1")
			?? throw new CompilationException("The core library has no System.Collections.Generic.NullableComparer<T>");
		return GetDefinitionType(definition, [valueType]);
	}

	/// <summary>
	/// The stand-in of a generic type without type arguments, which is what typeof(List&lt;&gt;) names. Nothing
	/// of such a type can be compiled; a program can only compare it with what an instantiation says it was
	/// made of and find instantiations by it (System.Type.GetGenericTypeDefinition, MakeGenericType). It is
	/// an interface without methods to everything that does not look at <see cref="ResolvedType.GenericDefinition"/>.
	/// </summary>
	public ResolvedType GetGenericDefinitionType(TypeDefinition definition)
	{
		if (!genericDefinitionTypes.TryGetValue(definition, out var type))
		{
			type = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.Interface, definition.FullName.Replace('/', '+')) { GenericDefinition = definition }, []);
			genericDefinitionTypes.Add(definition, type);
		}
		return type;
	}

	/// <summary>The stand-in of the generic type a reference names without type arguments (see <see cref="GetGenericDefinitionType"/>); null for every other reference.</summary>
	public ResolvedType? FindGenericDefinitionType(TypeReference reference)
	{
		if (reference is TypeSpecification or GenericParameter) return null;
		var definition = ResolveDefinition(reference);
		return definition.HasGenericParameters && definition != missingTypeDefinition ? GetGenericDefinitionType(definition) : null;
	}

	private ResolvedMethod? genericTableLookup;
	private bool genericTableLookupSearched;

	/// <summary>
	/// IL2X.Runtime.GenericNative.Find(void*): finds what generic type a type was made of and with which type
	/// arguments. A program that calls it keeps that for every instantiation of a generic type it has a
	/// runtime description of. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? GenericTableLookup
	{
		get
		{
			if (!genericTableLookupSearched)
			{
				genericTableLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "GenericNative") != null) genericTableLookup = GetCoreType("IL2X.Runtime", "GenericNative").FindMethod("Find");
			}
			return genericTableLookup;
		}
	}

	private ResolvedMethod? arrayTypeTableLookup;
	private bool arrayTypeTableLookupSearched;

	/// <summary>
	/// IL2X.Runtime.ArrayTypeNative.Find(void*, int): finds the array type of an element type. A program that
	/// calls it carries the table of its array types, and every array type it has a runtime description of
	/// counts as one it creates. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? ArrayTypeTableLookup
	{
		get
		{
			if (!arrayTypeTableLookupSearched)
			{
				arrayTypeTableLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "ArrayTypeNative") != null) arrayTypeTableLookup = GetCoreType("IL2X.Runtime", "ArrayTypeNative").FindMethod("Find");
			}
			return arrayTypeTableLookup;
		}
	}

	private ResolvedMethod? typeNameTableLookup;
	private bool typeNameTableLookupSearched;

	/// <summary>
	/// IL2X.Runtime.TypeNameNative.Find(byte*, int, bool): finds a type by its name. A program that calls it
	/// carries the table of the types that have a runtime description. Null when the core library has no
	/// such method.
	/// </summary>
	public ResolvedMethod? TypeNameTableLookup
	{
		get
		{
			if (!typeNameTableLookupSearched)
			{
				typeNameTableLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "TypeNameNative") != null) typeNameTableLookup = GetCoreType("IL2X.Runtime", "TypeNameNative").FindMethod("Find");
			}
			return typeNameTableLookup;
		}
	}

	private ResolvedMethod? delegateTypeLookup;
	private bool delegateTypeLookupSearched;

	/// <summary>
	/// IL2X.Runtime.DelegateNative.Find(void*): finds what the Invoke method of a delegate type returns and
	/// takes (System.Reflection.MethodInfo.CreateDelegate). A program that calls it makes delegates of methods
	/// and of delegate types it only knows at run time: it carries the table of its delegate types, every
	/// delegate type it has a runtime description of counts as one it creates, and the instance methods of
	/// its reflectable value types have the entry that takes the boxed value. Null when the core library has
	/// no such method.
	/// </summary>
	public ResolvedMethod? DelegateTypeLookup
	{
		get
		{
			if (!delegateTypeLookupSearched)
			{
				delegateTypeLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "DelegateNative") != null) delegateTypeLookup = GetCoreType("IL2X.Runtime", "DelegateNative").FindMethod("Find");
			}
			return delegateTypeLookup;
		}
	}

	private ResolvedMethod? genericMethodLookup;
	private bool genericMethodLookupSearched;

	/// <summary>
	/// IL2X.Runtime.GenericMethodNative.Find(int, void**): finds the instantiation of a generic method with the
	/// given type arguments. In a program that calls it the reflectable types list their generic methods, and
	/// the instantiations of those that are part of the program can be found (see <see cref="ReflectableSet"/>).
	/// Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? GenericMethodLookup
	{
		get
		{
			if (!genericMethodLookupSearched)
			{
				genericMethodLookupSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "GenericMethodNative") != null) genericMethodLookup = GetCoreType("IL2X.Runtime", "GenericMethodNative").FindMethod("Find");
			}
			return genericMethodLookup;
		}
	}

	private ResolvedMethod? genericTableMaker;
	private bool genericTableMakerSearched;

	/// <summary>
	/// IL2X.Runtime.GenericNative.Make(void*, void**): finds the instantiation of a generic type with the given
	/// type arguments. It reads the same table as <see cref="GenericTableLookup"/>, so a program that calls it
	/// keeps the same. Null when the core library has no such method.
	/// </summary>
	public ResolvedMethod? GenericTableMaker
	{
		get
		{
			if (!genericTableMakerSearched)
			{
				genericTableMakerSearched = true;
				if (CoreLibModule.GetType("IL2X.Runtime", "GenericNative") != null) genericTableMaker = GetCoreType("IL2X.Runtime", "GenericNative").FindMethod("Make");
			}
			return genericTableMaker;
		}
	}

	public ResolvedType GetPointerType(ResolvedType elementType)
	{
		if (!pointerTypes.TryGetValue(elementType, out var type))
		{
			type = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.Pointer, elementType.FullName + "*") { ElementType = elementType }, [elementType]);
			pointerTypes.Add(elementType, type);
		}
		return type;
	}

	public ResolvedType GetByRefType(ResolvedType elementType)
	{
		if (!byRefTypes.TryGetValue(elementType, out var type))
		{
			type = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.ByRef, elementType.FullName + "&") { ElementType = elementType }, [elementType]);
			byRefTypes.Add(elementType, type);
		}
		return type;
	}

	/// <summary>Resolves a type reference, substituting generic parameters from <paramref name="context"/>.</summary>
	public ResolvedType ResolveType(TypeReference reference, GenericContext context)
	{
		switch (reference)
		{
			case GenericParameter parameter:
			{
				var arguments = parameter.Type == GenericParameterType.Type ? context.TypeArguments : context.MethodArguments;
				if (parameter.Position >= arguments.Count) throw new CompilationException($"Generic parameter '{parameter.FullName}' has no argument; open generic types cannot be compiled ahead of time");
				return arguments[parameter.Position];
			}

			case ArrayType array:
				if (!array.IsVector) return GetMultiDimArrayType(array, ResolveType(array.ElementType, context));
				return GetArrayType(ResolveType(array.ElementType, context));

			case PointerType pointer:
				return GetPointerType(ResolveType(pointer.ElementType, context));

			case ByReferenceType byRef:
				return GetByRefType(ResolveType(byRef.ElementType, context));

			case FunctionPointerType:
				return FunctionPointer;

			// pinning and custom modifiers do not change how a value is represented
			case PinnedType pinned:
				return ResolveType(pinned.ElementType, context);
			case RequiredModifierType required:
				return ResolveType(required.ElementType, context);
			case OptionalModifierType optional:
				return ResolveType(optional.ElementType, context);
			case SentinelType sentinel:
				return ResolveType(sentinel.ElementType, context);

			case GenericInstanceType instance:
			{
				var definition = ResolveDefinition(instance.ElementType);
				if (definition == missingTypeDefinition) return GetDefinitionType(definition, []);
				var arguments = new ResolvedType[instance.GenericArguments.Count];
				for (int i = 0; i != arguments.Length; ++i) arguments[i] = ResolveType(instance.GenericArguments[i], context);
				return GetDefinitionType(definition, arguments);
			}

			default:
			{
				var definition = ResolveDefinition(reference);
				if (definition.HasGenericParameters) throw new CompilationException($"Open generic type '{reference.FullName}' cannot be compiled ahead of time");
				return GetDefinitionType(definition, []);
			}
		}
	}

	/// <summary>Resolves a method reference to the method instantiation it denotes.</summary>
	public ResolvedMethod ResolveMethod(MethodReference reference, GenericContext context)
	{
		IReadOnlyList<ResolvedType> methodArguments = [];
		if (reference is GenericInstanceMethod instance)
		{
			var arguments = new ResolvedType[instance.GenericArguments.Count];
			for (int i = 0; i != arguments.Length; ++i) arguments[i] = ResolveType(instance.GenericArguments[i], context);
			methodArguments = arguments;
		}

		var declaringType = ResolveType(reference.DeclaringType, context);
		if (declaringType.IsArray) throw new CompilationException($"The methods of array types have no definition; they can only be called (Get, Set, Address) or used with newobj (.ctor): {reference.FullName}");

		MethodDefinition? definition;
		try
		{
			definition = reference.Resolve();
		}
		catch (AssemblyResolutionException exception)
		{
			throw new CompilationException($"Cannot resolve '{reference.FullName}': {exception.Message}");
		}
		if (definition == null) throw new CompilationException($"Method not found: {reference.FullName}");
		if (InlineArrayHelper(definition) is { } helper)
		{
			definition = helper;
			declaringType = ResolveType(helper.DeclaringType, GenericContext.Empty);
		}
		if (definition.HasGenericParameters && methodArguments.Count == 0) throw new CompilationException($"Open generic method '{reference.FullName}' cannot be compiled ahead of time");

		// the reference may name a derived type for an inherited method
		var owner = FindDeclaringType(declaringType, definition.DeclaringType)
			?? throw new CompilationException($"Method '{reference.FullName}' is not a member of '{declaringType.FullName}'");
		return owner.GetMethod(definition, methodArguments);
	}

	/// <summary>Resolves a field reference to the field of the instantiated type that declares it.</summary>
	public ResolvedField ResolveField(FieldReference reference, GenericContext context)
	{
		var declaringType = ResolveType(reference.DeclaringType, context);

		FieldDefinition? definition;
		try
		{
			definition = reference.Resolve();
		}
		catch (AssemblyResolutionException exception)
		{
			throw new CompilationException($"Cannot resolve '{reference.FullName}': {exception.Message}");
		}
		if (definition == null) throw new CompilationException($"Field not found: {reference.FullName}");

		var owner = FindDeclaringType(declaringType, definition.DeclaringType)
			?? throw new CompilationException($"Field '{reference.FullName}' is not a member of '{declaringType.FullName}'");
		return owner.GetField(definition);
	}

	private static ResolvedType? FindDeclaringType(ResolvedType type, TypeDefinition declaringDefinition)
	{
		for (var current = type; current != null; current = current.BaseType)
		{
			if (current.Definition == declaringDefinition) return current;
		}
		return null;
	}

	private TypeDefinition ResolveDefinition(TypeReference reference)
	{
		TypeDefinition? definition = null;
		string problem;
		try
		{
			definition = reference.Resolve();
			problem = $"Type not found: {reference.FullName}";
		}
		catch (AssemblyResolutionException exception)
		{
			problem = $"Cannot resolve '{reference.FullName}': {exception.Message}";
		}
		if (definition != null) return definition;

		if (MissingTypeReporter != null && (missingTypeDefinition ??= CoreLibModule.GetType("IL2X.Runtime", "MissingType")) != null)
		{
			if (missingTypes.Add(reference.FullName)) MissingTypeReporter(problem);
			return missingTypeDefinition;
		}
		throw new CompilationException(problem);
	}

	/// <summary>The definition a method reference names, or null when it (or the assembly it is in) does not exist.</summary>
	internal static MethodDefinition? TryResolve(MethodReference reference)
	{
		try
		{
			return reference.Resolve();
		}
		catch (AssemblyResolutionException)
		{
			return null;
		}
	}

	/// <summary>The definition a type reference names, or null when it (or the assembly it is in) does not exist.</summary>
	internal static TypeDefinition? TryResolve(TypeReference reference)
	{
		try
		{
			return reference.Resolve();
		}
		catch (AssemblyResolutionException)
		{
			return null;
		}
	}

	private ResolvedType GetDefinitionType(TypeDefinition definition, IReadOnlyList<ResolvedType> arguments)
	{
		var key = (definition, arguments.Count == 0 ? "" : string.Join(",", arguments.Select(argument => argument.Id)));
		if (definitionTypes.TryGetValue(key, out var type)) return type;

		// must happen before members of the type are looked at: adds the generated Equals/GetHashCode of value types
		valueTypeMethods.AddMissingMethods(definition);

		string fullName = definition.FullName.Replace('/', '+');
		if (arguments.Count != 0) fullName += "[" + string.Join(",", arguments.Select(argument => argument.FullName)) + "]";

		type = Register(new ResolvedType(this, allTypes.Count, GetKind(definition), fullName)
		{
			Definition = definition,
			GenericArguments = arguments
		}, arguments);

		// registered before the base type is resolved: a base type may refer back to this type (class A : Base<A>)
		definitionTypes.Add(key, type);

		if (definition.BaseType != null) type.BaseType = ResolveType(definition.BaseType, type.GenericContext);
		if (type.Kind == ResolvedTypeKind.Enum)
		{
			var valueField = definition.Fields.First(field => !field.IsStatic);
			type.ElementType = ResolveType(valueField.FieldType, GenericContext.Empty);
		}
		return type;
	}

	private ResolvedType Register(ResolvedType type, IReadOnlyList<ResolvedType> composedOf)
	{
		int depth = 0;
		foreach (var part in composedOf) depth = Math.Max(depth, genericDepths[part] + 1);
		if (depth > MaxGenericDepth) throw new CompilationException($"Type '{type.FullName}' is nested too deeply; a generic type that expands recursively cannot be compiled ahead of time");

		genericDepths.Add(type, depth);
		allTypes.Add(type);
		return type;
	}

	private ResolvedTypeKind GetKind(TypeDefinition definition)
	{
		if (definition.IsInterface) return ResolvedTypeKind.Interface;
		if (definition.IsEnum) return ResolvedTypeKind.Enum;
		if (!definition.IsValueType) return ResolvedTypeKind.Class;

		if (definition.Module == CoreLibModule && definition.Namespace == "System" && !definition.IsNested
			&& primitiveKinds.TryGetValue(definition.Name, out var kind))
		{
			return kind;
		}
		return ResolvedTypeKind.Struct;
	}
}
