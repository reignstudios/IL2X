using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Turns Cecil metadata references into resolved, fully instantiated types and members.
/// Generic parameters are substituted here, so every later stage works on concrete types only.
/// </summary>
public sealed class TypeSystemContext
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

		FunctionPointer = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.FunctionPointer, "method*"), []);
	}

	public AssemblyLoader Loader { get; }

	/// <summary>
	/// The SIMD permutation everything resolved here is compiled for. It is part of the type system because it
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

	/// <summary>
	/// The one function pointer type. Signatures are not tracked: a function pointer is cast to the
	/// signature of the call site, which always knows it.
	/// </summary>
	public ResolvedType FunctionPointer { get; }

	/// <summary>Every type resolved so far, in creation order.</summary>
	public IReadOnlyList<ResolvedType> AllTypes => allTypes;

	/// <summary>Returns a non generic type of IL2X.CoreLib.</summary>
	public ResolvedType GetCoreType(string @namespace, string name)
	{
		var definition = CoreLibModule.GetType(@namespace, name)
			?? throw new CompilationException($"IL2X.CoreLib does not define {@namespace}.{name}");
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
				if (!array.IsVector) throw new CompilationException($"Multi dimensional arrays are not supported: {reference.FullName}");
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
		if (declaringType.IsArray) throw new CompilationException($"Multi dimensional arrays are not supported: {reference.FullName}");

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

	private static TypeDefinition ResolveDefinition(TypeReference reference)
	{
		TypeDefinition? definition;
		try
		{
			definition = reference.Resolve();
		}
		catch (AssemblyResolutionException exception)
		{
			throw new CompilationException($"Cannot resolve '{reference.FullName}': {exception.Message}");
		}
		return definition ?? throw new CompilationException($"Type not found: {reference.FullName}");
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
