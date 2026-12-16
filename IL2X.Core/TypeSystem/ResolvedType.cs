using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

public enum ResolvedTypeKind
{
	Void,

	// primitives (order matters: see ResolvedType.IsPrimitive)
	Boolean,
	Char,
	SByte,
	Byte,
	Int16,
	UInt16,
	Int32,
	UInt32,
	Int64,
	UInt64,
	IntPtr,
	UIntPtr,
	Single,
	Double,

	Class,
	Struct,
	Enum,
	Interface,

	/// <summary>Single dimensional zero based array.</summary>
	Array,

	/// <summary>Unmanaged pointer.</summary>
	Pointer,

	/// <summary>Managed pointer (ref, out, the 'this' of a value type method).</summary>
	ByRef,

	FunctionPointer
}

/// <summary>An entry of a virtual method table.</summary>
public sealed class VTableSlot
{
	internal VTableSlot(int index, ResolvedMethod declaration, ResolvedMethod implementation)
	{
		Index = index;
		Declaration = declaration;
		Implementation = implementation;
	}

	public int Index { get; }

	/// <summary>The method that introduced the slot.</summary>
	public ResolvedMethod Declaration { get; }

	/// <summary>The method the type owning this table runs for the slot; abstract when the type does not implement it.</summary>
	public ResolvedMethod Implementation { get; internal set; }
}

/// <summary>
/// A type with all generic parameters replaced by concrete types.
/// There is exactly one instance per distinct type, so types can be compared by reference.
/// </summary>
public sealed class ResolvedType
{
	private static readonly string instructionSetAttributeName = typeof(InstructionSetAttribute).FullName!;
	private static readonly string nativeVectorAttributeName = typeof(NativeVectorAttribute).FullName!;
	private static readonly string vectorSizeFieldAttributeName = typeof(VectorSizeFieldAttribute).FullName!;

	private readonly Dictionary<string, ResolvedMethod> methods = [];
	private List<ResolvedField>? fields;
	private List<ResolvedType>? interfaces;
	private List<VTableSlot>? vtable;
	private List<ResolvedMethod>? interfaceMethods;
	private bool? containsReferences;
	private bool? isVariantInterface;
	private Dictionary<ResolvedType, ResolvedType?>? variants;
	private bool? instanceContainsReferences;
	private ResolvedMethod? staticConstructor;
	private bool staticConstructorResolved;
	private bool simdAttributesRead;
	private InstructionSet instructionSet;
	private bool instructionSetIs64Bit;
	private int declaredVectorBits = -1;

	internal ResolvedType(TypeSystemContext context, int id, ResolvedTypeKind kind, string fullName)
	{
		Context = context;
		Id = id;
		Kind = kind;
		FullName = fullName;
	}

	public TypeSystemContext Context { get; }

	/// <summary>Unique number in creation order.</summary>
	public int Id { get; }

	public ResolvedTypeKind Kind { get; }

	/// <summary>Name in .NET reflection notation, for example <c>System.Collections.Generic.List`1[System.Int32]</c>.</summary>
	public string FullName { get; }

	/// <summary>Metadata definition; null for arrays, pointers, by-refs and function pointers.</summary>
	public TypeDefinition? Definition { get; internal set; }

	public ResolvedType? BaseType { get; internal set; }

	/// <summary>Element of an array, pointer or by-ref; underlying integer type of an enum.</summary>
	public ResolvedType? ElementType { get; internal set; }

	public IReadOnlyList<ResolvedType> GenericArguments { get; internal set; } = [];

	/// <summary>
	/// Set for the stand-in of a generic type without type arguments (typeof(List&lt;&gt;)), see
	/// <see cref="TypeSystemContext.GetGenericDefinitionType"/>: the generic type. Such a type has no
	/// <see cref="Definition"/>, base type or members; all there is of it is its runtime description.
	/// </summary>
	public TypeDefinition? GenericDefinition { get; internal init; }

	public bool IsGenericDefinition => GenericDefinition != null;

	public GenericContext GenericContext => new(GenericArguments, []);

	// ---- classification ----

	public bool IsPrimitive => Kind >= ResolvedTypeKind.Boolean && Kind <= ResolvedTypeKind.Double;
	public bool IsValueType => IsPrimitive || Kind is ResolvedTypeKind.Struct or ResolvedTypeKind.Enum;
	public bool IsInterface => Kind == ResolvedTypeKind.Interface;
	public bool IsArray => Kind == ResolvedTypeKind.Array;

	/// <summary>Set for multi-dimensional array types only, see <see cref="TypeSystemContext.GetMultiDimArrayType"/>.</summary>
	internal int MultiDimArrayRank { get; init; }

	/// <summary>The number of dimensions of an array type: 1 for T[], 2 for T[,], ...; 0 for every other type.</summary>
	public int ArrayRank => IsArray ? Math.Max(MultiDimArrayRank, 1) : 0;

	/// <summary>A single dimensional, zero based array (T[]): what <c>newarr</c> creates and <c>ldelem</c>, <c>stelem</c> and <c>ldlen</c> work on.</summary>
	public bool IsSZArray => IsArray && MultiDimArrayRank == 0;

	/// <summary>
	/// A multi-dimensional array (T[,], T[,,], ...). Same <see cref="Kind"/> as T[] (a reference to an array
	/// object whose base type is System.Array), but another type with another layout: created with newobj and
	/// accessed through the methods Get, Set and Address, and it implements none of the generic collection interfaces
	/// (only the non generic IList, see <see cref="TypeSystemContext.GetInterfaceHelperOfArray"/>).
	/// </summary>
	public bool IsMultiDimArray => IsArray && MultiDimArrayRank != 0;

	/// <summary>Values of this type are references to objects on the managed heap.</summary>
	public bool IsObjectReference => Kind is ResolvedTypeKind.Class or ResolvedTypeKind.Interface or ResolvedTypeKind.Array;

	/// <summary>Values of this type are addresses (managed, unmanaged or function pointers).</summary>
	public bool IsPointerLike => Kind is ResolvedTypeKind.Pointer or ResolvedTypeKind.ByRef or ResolvedTypeKind.FunctionPointer;

	public bool IsIntegerLike => (Kind >= ResolvedTypeKind.Boolean && Kind <= ResolvedTypeKind.UIntPtr) || Kind == ResolvedTypeKind.Enum;
	public bool IsFloatingPoint => Kind is ResolvedTypeKind.Single or ResolvedTypeKind.Double;

	public bool IsAbstract => Definition != null && Definition.IsAbstract;

	/// <summary>Sealed as declared in metadata. See <see cref="IsEffectivelySealed"/> for the result of auto sealing.</summary>
	public bool IsSealed => Kind == ResolvedTypeKind.Array || IsValueType || (Definition != null && Definition.IsSealed);

	public bool IsDelegate
	{
		get
		{
			if (Kind != ResolvedTypeKind.Class) return false;
			for (var type = BaseType; type != null; type = type.BaseType)
			{
				if (type == Context.Delegate) return true;
			}
			return false;
		}
	}

	public bool HasExplicitLayout => Definition != null && Definition.IsExplicitLayout;

	/// <summary>The type this one is represented as on the evaluation stack and in arithmetic.</summary>
	public ResolvedType StackType => Kind switch
	{
		ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or
		ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16 or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 => Context.Int32,
		ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64 => Context.Int64,
		ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr => Context.IntPtr,
		ResolvedTypeKind.Enum => ElementType!.StackType,
		_ => this
	};

	// ---- SIMD ----

	/// <summary>The instruction set a hardware intrinsics class stands for ([InstructionSet]); None for every other type.</summary>
	public InstructionSet InstructionSet
	{
		get
		{
			ReadSimdAttributes();
			return instructionSet;
		}
	}

	/// <summary>A hardware intrinsics class, whether its methods can be used in the SIMD level of the build or not.</summary>
	public bool IsInstructionSetClass => InstructionSet != InstructionSet.None;

	/// <summary>The methods of this hardware intrinsics class can be used in the SIMD level of the build.</summary>
	public bool IsInstructionSetSupported
	{
		get
		{
			var simd = Context.Simd;
			return IsInstructionSetClass && simd.IsSupported(instructionSet) && (!instructionSetIs64Bit || simd.Is64Bit);
		}
	}

	/// <summary>
	/// The methods of this hardware intrinsics class can be used in the code of a type. That is
	/// <see cref="IsInstructionSetSupported"/> everywhere but in the code of Vector128, Vector256 and Vector512
	/// (the static class and the struct of each): there the instruction set also has to be one the vector type
	/// runs on (see <see cref="SimdDescription.IsSupportedIn"/>), so that a vector type that was taken off its
	/// instructions goes down its other path although the program is built for them.
	/// </summary>
	public bool IsInstructionSetSupportedIn(ResolvedType user)
	{
		if (!IsInstructionSetSupported) return false;
		return user.VectorCodeType is not { } vectorType || Context.Simd.IsSupportedIn(vectorType, instructionSet);
	}

	/// <summary>Vector128, Vector256 or Vector512 for the static class and the struct of that name in System.Runtime.Intrinsics; null for every other type.</summary>
	private VectorType? VectorCodeType
	{
		get
		{
			if ((Definition ?? GenericDefinition) is not { Namespace: "System.Runtime.Intrinsics", DeclaringType: null } definition) return null;
			return definition.Name switch
			{
				"Vector128" or "Vector128`1" => VectorType.Vector128,
				"Vector256" or "Vector256`1" => VectorType.Vector256,
				"Vector512" or "Vector512`1" => VectorType.Vector512,
				_ => null
			};
		}
	}

	/// <summary>A SIMD vector struct ([NativeVector]): Vector64&lt;T&gt;, Vector128&lt;T&gt;, Vector256&lt;T&gt;, Vector512&lt;T&gt; or System.Numerics.Vector&lt;T&gt;.</summary>
	public bool IsVector
	{
		get
		{
			ReadSimdAttributes();
			return declaredVectorBits >= 0;
		}
	}

	/// <summary>Size of a vector struct in bits; for System.Numerics.Vector&lt;T&gt; the size the SIMD level gives it. 0 for other types.</summary>
	public int VectorBits
	{
		get
		{
			ReadSimdAttributes();
			return declaredVectorBits == 0 ? Context.Simd.VectorBits : Math.Max(declaredVectorBits, 0);
		}
	}

	/// <summary>
	/// A vector struct of a fixed size, which has a counterpart among the vector types of native compilers
	/// and is converted to it where it is passed to or returned from a native function.
	/// </summary>
	public bool IsNativeVector
	{
		get
		{
			ReadSimdAttributes();
			return declaredVectorBits > 0;
		}
	}

	private void ReadSimdAttributes()
	{
		if (simdAttributesRead) return;
		simdAttributesRead = true;
		if (Definition == null || !Definition.HasCustomAttributes) return;

		foreach (var attribute in Definition.CustomAttributes)
		{
			string name = attribute.AttributeType.FullName;
			if (name == instructionSetAttributeName)
			{
				instructionSet = (InstructionSet)Convert.ToInt32(attribute.ConstructorArguments[0].Value);
				foreach (var property in attribute.Properties)
				{
					if (property.Name == nameof(InstructionSetAttribute.Is64Bit)) instructionSetIs64Bit = property.Argument.Value is true;
				}
			}
			else if (name == nativeVectorAttributeName)
			{
				declaredVectorBits = Convert.ToInt32(attribute.ConstructorArguments[0].Value);
			}
		}
	}

	/// <summary>
	/// The number of elements of an inline array ([InlineArray(N)]: a struct whose one field is there N times,
	/// one after the other), or 0 for every other type.
	/// </summary>
	public int InlineArrayLength
	{
		get
		{
			if (inlineArrayLength < 0)
			{
				inlineArrayLength = 0;
				if (Kind == ResolvedTypeKind.Struct && Definition is { HasCustomAttributes: true })
				{
					foreach (var attribute in Definition.CustomAttributes)
					{
						if (attribute.AttributeType.FullName != "System.Runtime.CompilerServices.InlineArrayAttribute" || attribute.ConstructorArguments.Count != 1) continue;
						inlineArrayLength = Math.Max(Convert.ToInt32(attribute.ConstructorArguments[0].Value), 0);
					}
				}
			}
			return inlineArrayLength;
		}
	}

	private int inlineArrayLength = -1;

	// ---- members ----

	/// <summary>Declared fields. Primitives and enums only list their static fields: their value is the type itself.</summary>
	public IReadOnlyList<ResolvedField> Fields => fields ??= CreateFields();

	public IEnumerable<ResolvedField> InstanceFields => Fields.Where(member => !member.IsStatic);
	public IEnumerable<ResolvedField> StaticFields => Fields.Where(member => member.IsStatic && !member.IsLiteral);

	/// <summary>Every interface the type implements, inherited ones included.</summary>
	public IReadOnlyList<ResolvedType> Interfaces => interfaces ??= CreateInterfaces();

	/// <summary>Virtual method table: the slots of the base type followed by the slots this type introduces.</summary>
	public IReadOnlyList<VTableSlot> VTable => vtable ??= CreateVTable();

	/// <summary>For interfaces: the instance methods in dispatch order.</summary>
	public IReadOnlyList<ResolvedMethod> InterfaceMethods => interfaceMethods ??= CreateInterfaceMethods();

	/// <summary>Methods of this type that have been instantiated so far.</summary>
	public IReadOnlyCollection<ResolvedMethod> InstantiatedMethods => methods.Values;

	public ResolvedMethod? StaticConstructor
	{
		get
		{
			if (!staticConstructorResolved)
			{
				staticConstructorResolved = true;
				var definition = Definition?.Methods.FirstOrDefault(method => method.IsConstructor && method.IsStatic);
				if (definition != null) staticConstructor = GetMethod(definition);
			}
			return staticConstructor;
		}
	}

	private bool? isDynamicImplementation;

	/// <summary>
	/// An interface marked [DynamicInterfaceCastableImplementation]: the bodies it gives the methods of the
	/// interfaces it extends are what runs for an object that names it as its implementation of one of them
	/// (System.Runtime.InteropServices.IDynamicInterfaceCastable).
	/// </summary>
	public bool IsDynamicImplementation => isDynamicImplementation ??= IsInterface && Definition is { HasCustomAttributes: true } definition
		&& definition.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Runtime.InteropServices.DynamicInterfaceCastableImplementationAttribute");

	private bool? hasFinalizer;

	/// <summary>A class with a finalizer (~T), its own or the one of a base class: its objects have it run when they are found dead.</summary>
	public bool HasFinalizer
	{
		get
		{
			if (hasFinalizer == null)
			{
				bool result = false;
				if (Kind == ResolvedTypeKind.Class && !IsGenericDefinition)
				{
					var finalize = Context.ObjectFinalize;
					int slot = finalize.VTableSlot;
					result = slot >= 0 && slot < VTable.Count && VTable[slot].Implementation != finalize;
				}
				hasFinalizer = result;
			}
			return hasFinalizer.Value;
		}
	}

	/// <summary>The static constructor may run any time before the first static field access instead of at a precise point.</summary>
	public bool IsBeforeFieldInit => Definition != null && Definition.IsBeforeFieldInit;

	/// <summary>A value of this type stored in a field, element or local holds a reference to a managed object.</summary>
	public bool ContainsReferences
	{
		get
		{
			if (containsReferences == null)
			{
				containsReferences = false; // guards against recursion through invalid metadata
				/* ByRef is a managed interior (Span/ReadOnlySpan._reference): PortableGC must root it so
				 * mark_pointer can resolve the containing object. Without this, Utf8JsonReader.buffer and
				 * similar spans keep only a raw pointer and the backing array is swept under stress. */
				containsReferences = IsObjectReference
					|| Kind == ResolvedTypeKind.ByRef
					|| (Kind == ResolvedTypeKind.Struct && InstanceFields.Any(member => member.FieldType.ContainsReferences));
			}
			return containsReferences.Value;
		}
	}

	/// <summary>A heap instance of this type (object, array or boxed value) holds a reference to a managed object.</summary>
	public bool InstanceContainsReferences
	{
		get
		{
			instanceContainsReferences ??= Kind switch
			{
				ResolvedTypeKind.Array => ElementType!.ContainsReferences,
				ResolvedTypeKind.Class => InstanceFields.Any(member => member.FieldType.ContainsReferences) || (BaseType != null && BaseType.InstanceContainsReferences),
				_ => ContainsReferences
			};
			return instanceContainsReferences.Value;
		}
	}

	// ---- results of the program analysis ----

	/// <summary>Referenced by reachable code.</summary>
	public bool IsUsed { get; internal set; }

	/// <summary>Instances are created somewhere in the program.</summary>
	public bool IsConstructed { get; internal set; }

	/// <summary>Value type that is boxed somewhere in the program.</summary>
	public bool IsBoxed { get; internal set; }

	/// <summary>
	/// Delegate types: the generated method 'static D (IntPtr function)' the runtime finds through the type
	/// object, for Marshal.GetDelegateForFunctionPointer(IntPtr, Type) with a type only known at run time.
	/// Null when the program does not do that or the type has no type object.
	/// </summary>
	public ResolvedMethod? NativeDelegateFactory { get; internal set; }

	/// <summary>
	/// The generated method 'static void Run()' that runs the static constructor of the type if it has not run
	/// yet, which the runtime finds through the type object (Type.TypeInitializer). Null unless the program
	/// lists the type (Assembly.GetTypes) and runs static constructors by reflection.
	/// </summary>
	public ResolvedMethod? TypeInitializerRunner { get; internal set; }

	/// <summary>
	/// The generated method 'static object Create(object[] args, bool nonPublic)' that creates an object of the
	/// type with any of its constructors, which the runtime finds through the type object
	/// (Activator.CreateInstance with a type only known at run time). Null unless the type is reflectable
	/// (see <see cref="ReflectableSet"/>) and the program creates objects like that.
	/// </summary>
	public ResolvedMethod? ReflectionActivator { get; internal set; }

	/// <summary>
	/// Set by the program analysis for a type that is reflectable (see <see cref="ReflectableSet"/>) in a program
	/// that asks types it only knows at run time for their members: emitters write a row of the member table for it.
	/// </summary>
	public bool HasMembers { get; internal set; }

	/// <summary>Of a type with members: the generated method 'static object Get(object target, int field)' (see MemberAccessGenerator); null for a type without fields that can be read.</summary>
	public ResolvedMethod? FieldGetter { get; internal set; }

	/// <summary>Of a type with members: the generated method 'static void Set(object target, int field, object value)'; null for a type without fields that can be written.</summary>
	public ResolvedMethod? FieldSetter { get; internal set; }

	/// <summary>
	/// Of a type with members, in a program that asks types it only knows at run time for their methods: the
	/// methods and constructors the type declares that are described (see MethodDescriptionGenerator), in
	/// declaration order.
	/// </summary>
	public IReadOnlyList<ResolvedMethod> MemberMethods { get; internal set; } = [];

	/// <summary>
	/// Of a type with members, in a program that also makes instantiations of generic methods at run time
	/// (MethodInfo.MakeGenericMethod): the generic methods the type declares that it lists, in declaration order.
	/// </summary>
	public IReadOnlyList<GenericMemberDefinition> GenericMemberDefinitions { get; internal set; } = [];

	/// <summary>The instantiations of <see cref="GenericMemberDefinitions"/> that are part of the program and described: the ones that can be made at run time.</summary>
	public IReadOnlyList<ResolvedMethod> GenericMemberMethods { get; internal set; } = [];

	/// <summary>
	/// Of a type with members, in a program that asks types it only knows at run time for their attributes: the
	/// generated method 'static object[] Create(int kind, int index)' (see MethodDescriptionGenerator); null
	/// when neither the type nor its fields and properties have attributes.
	/// </summary>
	public ResolvedMethod? AttributeFactory { get; internal set; }

	/// <summary>
	/// Of a COM interface or COM class the .NET SDK wrote code for, in a program that asks for it: the generated
	/// method 'static object Create()' that creates the attribute the SDK put on the type (see
	/// MethodDescriptionGenerator.GetComDetails); null for every other type.
	/// </summary>
	public ResolvedMethod? ComDetailsFactory { get; internal set; }

	/// <summary>With <see cref="ComDetailsFactory"/>: which of the two attributes it creates (the kinds of il2x_com_details.h).</summary>
	public int ComDetailsKind { get; internal set; }

	/// <summary>
	/// For an interface with variant type parameters: the program casts to it, calls through it or names it
	/// with typeof, so types that can be used through it by variance are found (see <see cref="FindVariantOf"/>).
	/// </summary>
	public bool IsVariantTarget { get; internal set; }

	/// <summary>A runtime type description is needed (instances exist, or the type takes part in casts or dispatch).</summary>
	public bool RequiresRuntimeType { get; internal set; }

	/// <summary>Another used type derives from this one.</summary>
	public bool HasDerivedTypes { get; internal set; }

	/// <summary>
	/// No used type derives from this class, so it is treated as sealed even when it was not declared sealed (auto sealing).
	/// Only valid after the program analysis has run.
	/// </summary>
	public bool IsEffectivelySealed => IsSealed || (Kind == ResolvedTypeKind.Class && !HasDerivedTypes);

	// ---- queries ----

	public bool IsSubclassOf(ResolvedType other)
	{
		for (var type = BaseType; type != null; type = type.BaseType)
		{
			if (type == other) return true;
		}
		return false;
	}

	/// <summary>An instance of this type can be referenced through <paramref name="other"/>.</summary>
	public bool IsAssignableTo(ResolvedType other)
	{
		if (this == other) return true;

		// array covariance: an array of references is an array of everything its elements are
		if (other.IsArray)
		{
			return IsArray && MultiDimArrayRank == other.MultiDimArrayRank
				&& ElementType is { IsValueType: false, IsPointerLike: false } && other.ElementType is { IsValueType: false, IsPointerLike: false }
				&& ElementType.IsAssignableTo(other.ElementType);
		}
		return other.IsInterface ? Implements(other) : IsSubclassOf(other);
	}

	/// <summary>
	/// Instances of this type can be used through the interface: it is one of <see cref="Interfaces"/>, or
	/// the type arguments of one of them can stand for those of the interface (see <see cref="FindVariantOf"/>).
	/// </summary>
	public bool Implements(ResolvedType interfaceType)
	{
		return Interfaces.Contains(interfaceType) || FindVariantOf(interfaceType) != null;
	}

	/// <summary>The interface has type parameters that are declared with <c>in</c> or <c>out</c>.</summary>
	public bool IsVariantInterface => isVariantInterface ??= IsInterface && GenericArguments.Count != 0 && Definition != null
		&& Definition.GenericParameters.Any(parameter => parameter.IsCovariant || parameter.IsContravariant);

	/// <summary>
	/// Variance of generic interfaces: the interface of this type (or the type itself, for an interface) that is not
	/// <paramref name="interfaceType"/> but can be used as it, because its type arguments can stand for the ones asked
	/// about (an <c>IEnumerable&lt;string&gt;</c> is an <c>IEnumerable&lt;object&gt;</c>). Null when there is none.
	/// Deviation from .NET: delegate types with variant type parameters are not converted by a cast or type test.
	/// </summary>
	public ResolvedType? FindVariantOf(ResolvedType interfaceType)
	{
		if (!interfaceType.IsVariantInterface) return null;
		variants ??= [];
		if (variants.TryGetValue(interfaceType, out var variant)) return variant;

		if (IsInterface && this != interfaceType && CanStandFor(interfaceType)) variant = this;
		else
		{
			foreach (var implemented in Interfaces)
			{
				if (implemented == interfaceType || !implemented.CanStandFor(interfaceType)) continue;
				variant = implemented;
				break;
			}
		}
		variants.Add(interfaceType, variant);
		return variant;
	}

	/// <summary>Both are made of the same generic interface, and every type argument of this one fits the variance of its parameter.</summary>
	private bool CanStandFor(ResolvedType interfaceType)
	{
		if (Definition != interfaceType.Definition || Definition == null || GenericArguments.Count != interfaceType.GenericArguments.Count) return false;
		for (int i = 0; i != GenericArguments.Count; ++i)
		{
			var from = GenericArguments[i];
			var to = interfaceType.GenericArguments[i];
			if (from == to) continue;

			// only references can stand for each other: a value of a value type has no other form
			var parameter = Definition.GenericParameters[i];
			if (!from.IsObjectReference || !to.IsObjectReference) return false;
			if (parameter.IsCovariant ? !from.IsAssignableTo(to) : !parameter.IsContravariant || !to.IsAssignableTo(from)) return false;
		}
		return true;
	}

	/// <summary>Returns the instantiation of a method declared by this type.</summary>
	public ResolvedMethod GetMethod(MethodDefinition definition, IReadOnlyList<ResolvedType>? methodArguments = null)
	{
		if (definition.DeclaringType != Definition) throw new ArgumentException($"{definition.FullName} is not declared by {FullName}");

		methodArguments ??= [];
		string key = methodArguments.Count == 0
			? definition.MetadataToken.RID.ToString()
			: definition.MetadataToken.RID + "<" + string.Join(",", methodArguments.Select(argument => argument.Id)) + ">";

		if (!methods.TryGetValue(key, out var method))
		{
			method = new ResolvedMethod(this, definition, methodArguments);
			methods.Add(key, method);
		}
		return method;
	}

	public ResolvedField GetField(FieldDefinition definition)
	{
		foreach (var field in Fields)
		{
			if (field.Definition == definition) return field;
		}

		// instance field of a primitive or enum (m_value, value__): not part of Fields, see CreateFields
		if (definition.DeclaringType == Definition && (IsPrimitive || Kind == ResolvedTypeKind.Enum)) return new ResolvedField(this, definition);
		if (definition.DeclaringType == Definition) throw new CompilationException($"Field '{definition.FullName}' does not exist in the SIMD level of the build");
		throw new ArgumentException($"{definition.FullName} is not declared by {FullName}");
	}

	public ResolvedField? FindField(string name)
	{
		return Fields.FirstOrDefault(field => field.Name == name);
	}

	/// <summary>Finds a non generic method by name and, when given, exact parameter types.</summary>
	public ResolvedMethod? FindMethod(string name, IReadOnlyList<ResolvedType>? parameterTypes = null)
	{
		if (Definition == null) return null;
		foreach (var definition in Definition.Methods)
		{
			if (definition.Name != name || definition.HasGenericParameters) continue;
			var method = GetMethod(definition);
			if (parameterTypes == null || method.ParameterTypes.SequenceEqual(parameterTypes)) return method;
		}
		return null;
	}

	/// <summary>
	/// Finds the method instances of this type run when <paramref name="interfaceMethod"/> is called on them.
	/// For a static interface method (static abstract/virtual) that is the method the type implements it with.
	/// Generic interface methods are answered for the instantiation asked about.
	/// </summary>
	public ResolvedMethod? FindInterfaceImplementation(ResolvedMethod interfaceMethod)
	{
		var methodArguments = interfaceMethod.GenericArguments;

		// variance: the method of the interface the type does implement, see FindVariantOf
		if (interfaceMethod.DeclaringType.IsVariantInterface && !Interfaces.Contains(interfaceMethod.DeclaringType)
			&& interfaceMethod.Definition != null && FindVariantOf(interfaceMethod.DeclaringType) is { } variant)
		{
			return FindInterfaceImplementation(variant.GetMethod(interfaceMethod.Definition, methodArguments));
		}

		// arrays: IList<T> and the other generic interfaces are implemented by a class of the core library
		if (IsArray && Context.GetInterfaceHelperOfArray(this) is { } helper && helper.Interfaces.Contains(interfaceMethod.DeclaringType))
		{
			return helper.FindInterfaceImplementation(interfaceMethod);
		}

		// ... and, for what the elements also are (array covariance), by the class of that element type
		if (HasCovariantElements && interfaceMethod.DeclaringType.GenericArguments.Count == 1)
		{
			var covariantHelper = Context.GetArrayInterfaceHelper(interfaceMethod.DeclaringType.GenericArguments[0]);
			if (covariantHelper != null && covariantHelper.Interfaces.Contains(interfaceMethod.DeclaringType) && Interfaces.Contains(interfaceMethod.DeclaringType))
			{
				return covariantHelper.FindInterfaceImplementation(interfaceMethod);
			}
		}

		for (var type = this; type != null; type = type.BaseType)
		{
			if (type.Definition == null) continue;

			// explicit implementations
			foreach (var definition in type.Definition.Methods)
			{
				if (!definition.HasOverrides || definition.GenericParameters.Count != methodArguments.Count) continue;
				foreach (var overridden in definition.Overrides)
				{
					if (overridden.Name != interfaceMethod.Name) continue;
					if (!type.IsOverrideOf(overridden, interfaceMethod)) continue;
					var implementation = type.GetMethod(definition, methodArguments);
					if (IsInterface) return implementation.HasILBody ? implementation : null;
					return implementation.IsStatic ? implementation : FindMostDerivedOverride(implementation);
				}
			}

			// an interface implements methods of the interfaces it extends only by naming them
			if (IsInterface) break;

			// implicit implementations: a public method with the same name and signature (virtual unless static)
			foreach (var definition in type.Definition.Methods)
			{
				if (definition.IsStatic != interfaceMethod.IsStatic || !definition.IsPublic) continue;
				if (!definition.IsStatic && !definition.IsVirtual) continue;
				if (definition.Name != interfaceMethod.Name || definition.GenericParameters.Count != methodArguments.Count) continue;

				var candidate = type.GetMethod(definition, methodArguments);
				if (!candidate.HasSameSignature(interfaceMethod)) continue;

				// a more derived class may override the candidate
				return candidate.IsStatic ? candidate : FindMostDerivedOverride(candidate);
			}
		}

		// default interface methods: an interface can implement a method of an interface it extends, or declare
		// it abstract again. Of the interfaces of the type that do, the most derived one decides.
		ResolvedMethod? reimplemented = null;
		foreach (var candidate in Interfaces)
		{
			if (candidate.Definition == null || candidate == interfaceMethod.DeclaringType) continue;
			if (reimplemented != null && !candidate.Interfaces.Contains(reimplemented.DeclaringType)) continue;

			foreach (var definition in candidate.Definition.Methods)
			{
				if (!definition.HasOverrides || definition.GenericParameters.Count != methodArguments.Count) continue;
				if (!definition.Overrides.Any(overridden => overridden.Name == interfaceMethod.Name && candidate.IsOverrideOf(overridden, interfaceMethod))) continue;
				reimplemented = candidate.GetMethod(definition, methodArguments);
				break;
			}
		}
		if (reimplemented != null) return reimplemented.HasILBody ? reimplemented : null;

		// default interface method
		return interfaceMethod.HasILBody ? interfaceMethod : null;
	}

	/// <summary>Whether an .override directive of a method of this type names the given interface method.</summary>
	private bool IsOverrideOf(MethodReference overridden, ResolvedMethod interfaceMethod)
	{
		// compared by definition and declaring type: the reference to a generic method is open and cannot be resolved as a whole
		if (TypeSystemContext.TryResolve(overridden) != interfaceMethod.Definition) return false;
		return Context.ResolveType(overridden.DeclaringType, GenericContext) == interfaceMethod.DeclaringType;
	}

	/// <summary>The method instances of this type run for a virtual method declared by this type or one of its base types.</summary>
	private ResolvedMethod FindMostDerivedOverride(ResolvedMethod method)
	{
		if (!method.IsVirtual) return method;

		int slot = method.VTableSlot;
		if (slot >= 0) return VTable[slot].Implementation;
		return method.GenericArguments.Count != 0 ? FindGenericVirtualImplementation(method) ?? method : method;
	}

	/// <summary>
	/// Finds the method instances of this type run for a call of a generic virtual method (of a class or an
	/// interface). There are no table slots for those: the hierarchy is searched for the override.
	/// </summary>
	public ResolvedMethod? FindGenericVirtualImplementation(ResolvedMethod declaration)
	{
		if (declaration.DeclaringType.IsInterface) return FindInterfaceImplementation(declaration);

		for (var type = this; type != null && type != declaration.DeclaringType; type = type.BaseType)
		{
			if (type.Definition == null) continue;
			foreach (var definition in type.Definition.Methods)
			{
				if (!definition.IsVirtual || definition.IsStatic || definition.IsNewSlot) continue;
				if (definition.Name != declaration.Name || definition.GenericParameters.Count != declaration.GenericArguments.Count) continue;

				var candidate = type.GetMethod(definition, declaration.GenericArguments);
				if (candidate.HasSameSignature(declaration)) return candidate;
			}
		}
		return IsAssignableTo(declaration.DeclaringType) ? declaration : null;
	}

	// ---- lazy member creation ----

	private List<ResolvedField> CreateFields()
	{
		var result = new List<ResolvedField>();
		if (Definition == null) return result;

		bool valueIsTheType = IsPrimitive || Kind == ResolvedTypeKind.Enum;
		foreach (var definition in Definition.Fields)
		{
			if (valueIsTheType && !definition.IsStatic) continue;
			if (!IsFieldInVectorSize(definition)) continue;
			result.Add(new ResolvedField(this, definition));
		}
		return result;
	}

	/// <summary>Fields marked [VectorSizeField] only exist when the vectors of the SIMD level are large enough.</summary>
	private bool IsFieldInVectorSize(FieldDefinition definition)
	{
		if (!definition.HasCustomAttributes) return true;
		foreach (var attribute in definition.CustomAttributes)
		{
			if (attribute.AttributeType.FullName != vectorSizeFieldAttributeName) continue;
			if (Context.Simd.VectorBits < Convert.ToInt32(attribute.ConstructorArguments[0].Value)) return false;
		}
		return true;
	}

	private List<ResolvedType> CreateInterfaces()
	{
		var result = new List<ResolvedType>();
		if (BaseType != null) result.AddRange(BaseType.Interfaces);
		if (IsArray && Context.GetInterfaceHelperOfArray(this) is { } helper)
		{
			foreach (var implemented in helper.Interfaces)
			{
				if (!result.Contains(implemented)) result.Add(implemented);
			}

			// Array covariance: an array of references is also a collection of everything its elements are,
			// their base classes and their interfaces (a string[] is an IEnumerable<object>).
			// Deviation from .NET: through IList<T> and ICollection<T>, variance of the interfaces of the elements
			// themselves is not followed; through the variant ones it is, see FindVariantOf.
			if (HasCovariantElements)
			{
				var element = ElementType!;
				for (var baseType = element.BaseType; baseType != null; baseType = baseType.BaseType) AddArrayInterfaces(result, baseType);
				foreach (var elementInterface in element.Interfaces) AddArrayInterfaces(result, elementInterface);
				if (element.IsInterface) AddArrayInterfaces(result, Context.Object);
			}
		}
		if (Definition == null) return result;

		foreach (var implementation in Definition.Interfaces)
		{
			var type = Context.ResolveType(implementation.InterfaceType, GenericContext);
			// an interface that does not exist is not implemented: nothing can call through it
			if (Context.IsMissingType(type)) continue;
			if (!result.Contains(type)) result.Add(type);
			foreach (var inherited in type.Interfaces)
			{
				if (!result.Contains(inherited)) result.Add(inherited);
			}
		}
		return result;
	}

	/// <summary>A T[] of references: what is stored in it can be read as any type a T is.</summary>
	private bool HasCovariantElements => IsSZArray && ElementType is { IsValueType: false, IsPointerLike: false };

	/// <summary>Adds the generic collection interfaces an array of the given element type implements.</summary>
	private void AddArrayInterfaces(List<ResolvedType> result, ResolvedType elementType)
	{
		if (Context.GetArrayInterfaceHelper(elementType) is not { } helper) return;
		foreach (var implemented in helper.Interfaces)
		{
			if (implemented.GenericArguments.Count == 1 && !result.Contains(implemented)) result.Add(implemented);
		}
	}

	private List<VTableSlot> CreateVTable()
	{
		var slots = new List<VTableSlot>();
		if (Kind == ResolvedTypeKind.Interface || Kind == ResolvedTypeKind.Void || IsPointerLike) return slots;

		if (BaseType != null)
		{
			foreach (var slot in BaseType.VTable) slots.Add(new VTableSlot(slot.Index, slot.Declaration, slot.Implementation));
		}
		if (Definition == null) return slots;

		foreach (var definition in Definition.Methods)
		{
			// generic virtual methods cannot be dispatched through a table; calling one is reported as an error
			if (!definition.IsVirtual || definition.IsStatic || definition.HasGenericParameters) continue;

			var method = GetMethod(definition);
			VTableSlot? overridden = null;
			if (!definition.IsNewSlot)
			{
				for (int i = slots.Count - 1; i >= 0; --i)
				{
					var declaration = slots[i].Declaration;
					if (declaration.Name == method.Name && declaration.HasSameSignature(method))
					{
						overridden = slots[i];
						break;
					}
				}
			}

			if (overridden != null) overridden.Implementation = method;
			else slots.Add(new VTableSlot(slots.Count, method, method));
		}

		// explicit overrides of class methods (.override directives); interface methods are handled by FindInterfaceImplementation
		foreach (var definition in Definition.Methods)
		{
			if (!definition.HasOverrides || !definition.IsVirtual || definition.IsStatic || definition.HasGenericParameters) continue;
			foreach (var overriddenReference in definition.Overrides)
			{
				if (TypeSystemContext.TryResolve(overriddenReference.DeclaringType) is not { IsInterface: false }) continue;
				int slot = Context.ResolveMethod(overriddenReference, GenericContext).VTableSlot;
				if (slot >= 0 && slot < slots.Count) slots[slot].Implementation = GetMethod(definition);
			}
		}

		return slots;
	}

	private List<ResolvedMethod> CreateInterfaceMethods()
	{
		var result = new List<ResolvedMethod>();
		if (Kind != ResolvedTypeKind.Interface || Definition == null) return result;

		foreach (var definition in Definition.Methods)
		{
			if (definition.IsStatic || definition.HasGenericParameters) continue;
			result.Add(GetMethod(definition));
		}
		return result;
	}

	public override string ToString() => FullName;
}
