using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// A generic method of a reflectable type as the type lists it: without type arguments. The return type and
/// the type of a parameter are null when a type parameter of the method is part of them; the details are the
/// generated method that creates the attributes and default values, which the instantiations share.
/// </summary>
public sealed record GenericMemberDefinition(MethodDefinition Definition, ResolvedType? ReturnType, IReadOnlyList<ResolvedType?> ParameterTypes, ResolvedMethod? Details);

/// <summary>
/// Generates what System.Delegate.Method and DynamicInvoke do with reflection in .NET. A program that asks a
/// delegate for its method gets, for every method a delegate is made of:
///  - 'static object Invoke(object target, object[] arguments)': converts the arguments, calls the method and
///    returns its result as an object;
///  - 'static object[][] Describe()' when the method or its parameters have custom attributes or default
///    values: the attributes of the method, the attributes of each parameter, then the default values.
///
/// The methods are generated as IL like the code of <see cref="ActivationStubGenerator"/>, so every emitter
/// gets them without knowing about them. Names, types and flags of the parameters are data emitters write.
///
/// A program that asks the types it was published with as reflectable for their methods gets the same for
/// every method and constructor those types declare (<see cref="GetMemberInvoker"/>): the function calls
/// the implementation of the type the target has, and the one of a constructor creates the object.
///
/// In a program that also makes instantiations of generic methods at run time (MethodInfo.MakeGenericMethod)
/// those types list their generic methods (<see cref="DescribeGenericDefinition"/>), which have nothing to
/// call, and the instantiations of them that are part of the program get the same as any other member
/// (<see cref="CanDescribeGenericMember"/>).
///
/// The attributes of the assemblies a program was published with as reflectable are created the same way
/// (<see cref="GetAssemblyAttributes"/>).
///
/// Deviations from .NET (also documented with System.Reflection.MethodInfo of the core library): methods with
/// by-ref, pointer or ref struct parameters and, for delegates, generic methods and methods of generic
/// types are not described; attributes of the namespaces the compilers use for themselves are left out, as are attributes
/// with arguments that cannot be written as code.
/// </summary>
internal sealed class MethodDescriptionGenerator
{
	// row ids of real methods are far below this; ids only have to be unique within their type
	private const uint FirstSyntheticRowId = 0x00C00000;

	/// <summary>The parameter has a default value (IL2X_PARAMETER_HAS_DEFAULT of il2x_method.h).</summary>
	public const int ParameterHasDefault = 0x1;
	public const int ParameterOptional = 0x2;

	/// <summary>A reference type that is annotated as nullable ("string?").</summary>
	public const int ParameterNullable = 0x4;

	/// <summary>A reference type that is annotated as not nullable ("string" where nullable annotations are on).</summary>
	public const int ParameterNotNull = 0x8;

	private static readonly string[] skippedAttributeNamespaces =
	[
		"System.Runtime.CompilerServices",
		"System.Runtime.InteropServices",
		"System.Diagnostics",
		"System.Diagnostics.CodeAnalysis"
	];

	private readonly TypeSystemContext types;
	private readonly Dictionary<ResolvedType, TypeDefinition> holders = [];
	private readonly Dictionary<ResolvedMethod, MethodDefinition> invokers = [];
	private readonly Dictionary<ResolvedMethod, MethodDefinition> memberInvokers = [];
	private readonly Dictionary<ResolvedType, MethodDefinition?> memberAttributes = [];
	private readonly Dictionary<ResolvedType, (MethodDefinition? Factory, int Kind)> comDetails = [];
	private readonly Dictionary<ResolvedMethod, MethodDefinition?> details = [];
	private readonly Dictionary<(ResolvedType, MethodDefinition), MethodDefinition?> genericDetails = [];
	private MethodDefinition? assemblyAttributes;
	private uint nextRowId = FirstSyntheticRowId;

	public MethodDescriptionGenerator(TypeSystemContext types)
	{
		this.types = types;
	}

	/// <summary>Whether a delegate of the method can say which method it is of.</summary>
	public bool CanDescribe(ResolvedMethod method)
	{
		var definition = method.Definition;
		if (method.GenericArguments.Count != 0 || method.DeclaringType.GenericArguments.Count != 0) return false;
		if (definition.HasGenericParameters || definition.DeclaringType.HasGenericParameters) return false;
		if (!method.HasILBody || definition.IsConstructor) return false;

		// code the compiler made up (entry points for native code), and functions native code calls
		if (definition.DeclaringType.Module == null || definition.CallingConvention is not (MethodCallingConvention.Default or MethodCallingConvention.Generic)) return false;
		if (method.HasNativeExports) return false;

		try
		{
			if (types.IsMissingType(method.DeclaringType)) return false;
			if (method.ReturnType.Kind != ResolvedTypeKind.Void && !IsSupported(method.ReturnType)) return false;
			foreach (var parameter in method.ParameterTypes)
			{
				if (parameter.Kind == ResolvedTypeKind.Void || !IsSupported(parameter)) return false;
			}
		}
		catch (CompilationException)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Whether a method or constructor of a reflectable type is one the type can be asked for. Unlike the
	/// methods of delegates these can be constructors, abstract methods and methods of generic types.
	/// </summary>
	public bool CanDescribeMember(ResolvedMethod method)
	{
		var definition = method.Definition;
		if (method.GenericArguments.Count != 0 || definition.HasGenericParameters) return false;
		if (method.IsStaticConstructor || method.HasNativeExports) return false;
		if (definition.CallingConvention is not (MethodCallingConvention.Default or MethodCallingConvention.Generic)) return false;

		// code the compiler made up (Equals and GetHashCode of a struct that declares none) is not a member the type declares
		if (definition.HasBody && definition.RVA == 0) return false;

		// a method without code is called through the tables of its receiver, which a static method does not have
		if (!method.HasILBody && (!method.IsAbstract || method.IsStatic)) return false;

		try
		{
			if (types.IsMissingType(method.DeclaringType)) return false;
			if (method.ReturnType.Kind != ResolvedTypeKind.Void && !IsSupported(method.ReturnType)) return false;
			foreach (var parameter in method.ParameterTypes)
			{
				if (parameter.Kind == ResolvedTypeKind.Void || !IsSupported(parameter)) return false;
			}
		}
		catch (CompilationException)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// A generic method of a reflectable type as the type lists it in a program that makes instantiations of
	/// generic methods at run time, or null for one that is not listed: a method without code, or one with a
	/// by-ref, pointer or ref struct in its signature.
	/// </summary>
	public GenericMemberDefinition? DescribeGenericDefinition(ResolvedType declaring, MethodDefinition definition)
	{
		if (!definition.HasGenericParameters || definition.GenericParameters.Count > 255 || definition.IsConstructor) return null;
		if (definition.CallingConvention is not (MethodCallingConvention.Default or MethodCallingConvention.Generic)) return null;
		if (!definition.HasBody || definition.RVA == 0 || definition.HasPInvokeInfo) return null;
		if (types.IsMissingType(declaring)) return null;

		var context = new GenericContext(declaring.GenericArguments, []);
		ResolvedType? returnType = null;
		if (NamesMethodParameter(definition.ReturnType))
		{
			if (WithoutModifiers(definition.ReturnType) is ByReferenceType or PointerType) return null;
		}
		else
		{
			returnType = types.ResolveType(definition.ReturnType, context);
			if (returnType.Kind != ResolvedTypeKind.Void && !IsSupported(returnType)) return null;
		}

		var parameterTypes = new ResolvedType?[definition.Parameters.Count];
		for (int i = 0; i != parameterTypes.Length; ++i)
		{
			var reference = definition.Parameters[i].ParameterType;
			if (NamesMethodParameter(reference))
			{
				if (WithoutModifiers(reference) is ByReferenceType or PointerType) return null;
				continue;
			}

			var type = types.ResolveType(reference, context);
			if (type.Kind == ResolvedTypeKind.Void || !IsSupported(type)) return null;
			parameterTypes[i] = type;
		}
		return new GenericMemberDefinition(definition, returnType, parameterTypes, GetGenericDetails(declaring, definition));
	}

	/// <summary>Whether a type parameter of a generic method is part of the type.</summary>
	private static bool NamesMethodParameter(TypeReference type)
	{
		switch (type)
		{
			case GenericParameter parameter:
				return parameter.Type == GenericParameterType.Method;
			case GenericInstanceType instance:
				foreach (var argument in instance.GenericArguments)
				{
					if (NamesMethodParameter(argument)) return true;
				}
				return false;
			case FunctionPointerType:
				return false;
			case TypeSpecification specification:
				return NamesMethodParameter(specification.ElementType);
			default:
				return false;
		}
	}

	/// <summary>
	/// Whether an instantiation of a generic method a reflectable type lists is one that can be made at run
	/// time: its type arguments and the types of its signature are ones values of which can be objects.
	/// </summary>
	public bool CanDescribeGenericMember(ResolvedMethod method)
	{
		if (method.GenericArguments.Count == 0 || method.HasNativeExports || !method.HasILBody) return false;
		try
		{
			foreach (var argument in method.GenericArguments)
			{
				if (argument.Kind == ResolvedTypeKind.Void || !IsSupported(argument)) return false;
			}
			if (method.ReturnType.Kind != ResolvedTypeKind.Void && !IsSupported(method.ReturnType)) return false;
			foreach (var parameter in method.ParameterTypes)
			{
				if (parameter.Kind == ResolvedTypeKind.Void || !IsSupported(parameter)) return false;
			}
		}
		catch (CompilationException)
		{
			return false;
		}
		return true;
	}

	/// <summary>A value of the type can be an object.</summary>
	private bool IsSupported(ResolvedType type)
	{
		if (type.IsPointerLike || types.IsMissingType(type)) return false;
		if (type.Kind == ResolvedTypeKind.Struct && type.Definition is { HasCustomAttributes: true } definition)
		{
			foreach (var attribute in definition.CustomAttributes)
			{
				if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsByRefLikeAttribute") return false;
			}
		}
		return true;
	}

	/// <summary>The IL2X_PARAMETER flags of a parameter of a described method.</summary>
	public int ParameterFlags(ResolvedMethod method, int index) => ParameterFlags(method.Definition, index, !method.ParameterTypes[index].IsValueType);

	/// <summary>The IL2X_PARAMETER flags of a parameter; nullable annotations are only read for a parameter of a reference type.</summary>
	public int ParameterFlags(MethodDefinition definition, int index, bool isReference)
	{
		var parameter = definition.Parameters[index];
		int flags = 0;
		if (parameter.HasConstant) flags |= ParameterHasDefault;
		if (parameter.IsOptional) flags |= ParameterOptional;

		if (isReference)
		{
			int annotation = NullableAnnotation(parameter) ?? NullableContext(definition);
			if (annotation == 2) flags |= ParameterNullable;
			else if (annotation == 1) flags |= ParameterNotNull;
		}
		return flags;
	}

	/// <summary>The first byte of a NullableAttribute: 1 for not null, 2 for nullable.</summary>
	private static int? NullableAnnotation(Mono.Cecil.ICustomAttributeProvider provider)
	{
		if (!provider.HasCustomAttributes) return null;
		foreach (var attribute in provider.CustomAttributes)
		{
			if (attribute.AttributeType.FullName != "System.Runtime.CompilerServices.NullableAttribute" || attribute.ConstructorArguments.Count != 1) continue;
			object value = attribute.ConstructorArguments[0].Value;
			if (value is byte single) return single;
			if (value is CustomAttributeArgument[] { Length: > 0 } several && several[0].Value is byte first) return first;
		}
		return null;
	}

	/// <summary>What the NullableContextAttribute of the method or of the types around it says; 0 without one.</summary>
	private static int NullableContext(MethodDefinition method)
	{
		if (Context(method) is { } ofMethod) return ofMethod;
		for (var type = method.DeclaringType; type != null; type = type.DeclaringType)
		{
			if (Context(type) is { } ofType) return ofType;
		}
		return 0;

		static int? Context(Mono.Cecil.ICustomAttributeProvider provider)
		{
			if (!provider.HasCustomAttributes) return null;
			foreach (var attribute in provider.CustomAttributes)
			{
				if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.NullableContextAttribute"
					&& attribute.ConstructorArguments.Count == 1 && attribute.ConstructorArguments[0].Value is byte value)
				{
					return value;
				}
			}
			return null;
		}
	}

	private TypeDefinition Holder(ResolvedType declaringType)
	{
		if (!holders.TryGetValue(declaringType, out var holder))
		{
			holder = new TypeDefinition("IL2X.Reflection", "Methods_" + declaringType.FullName.Replace('/', '+'),
				TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
			holders.Add(declaringType, holder);
		}
		return holder;
	}

	private static TypeReference WithoutModifiers(TypeReference type)
	{
		while (type is IModifierType modified) type = modified.ElementType;
		return type;
	}

	// ---- calling ----

	/// <summary>The method 'static object Invoke(object target, object[] arguments)' of a method that can be described.</summary>
	public ResolvedMethod GetInvoker(ResolvedMethod method)
	{
		if (!invokers.TryGetValue(method, out var invoker))
		{
			invoker = CreateInvoker(method);
			invokers.Add(method, invoker);
		}
		return types.ResolveMethod(invoker, GenericContext.Empty);
	}

	/// <summary>
	/// The method 'static object Invoke(object target, object[] arguments)' of a member of a reflectable type.
	/// Like MethodBase.Invoke of .NET it calls the implementation of the type the target has; for a
	/// constructor it creates the object (a value in a box) and returns it.
	/// </summary>
	public ResolvedMethod GetMemberInvoker(ResolvedMethod method)
	{
		if (!memberInvokers.TryGetValue(method, out var invoker))
		{
			invoker = CreateMemberInvoker(method);
			memberInvokers.Add(method, invoker);
		}
		return types.ResolveMethod(invoker, GenericContext.Empty);
	}

	private MethodDefinition CreateMemberInvoker(ResolvedMethod method)
	{
		var definition = method.Definition;
		var declaring = method.DeclaringType;
		var objectType = types.CoreLibModule.TypeSystem.Object;
		var declaringReference = SyntheticCode.Reference(declaring);
		var reference = SyntheticCode.Reference(method);

		string name = (method.IsConstructor ? "Create_" : "Call_") + definition.Name.TrimStart('.') + "_" + definition.MetadataToken.RID;
		var invoker = SyntheticCode.CreateStaticMethod(name, objectType, ref nextRowId);
		var target = new ParameterDefinition("target", ParameterAttributes.None, objectType);
		var arguments = new ParameterDefinition("arguments", ParameterAttributes.None, new ArrayType(objectType));
		invoker.Parameters.Add(target);
		invoker.Parameters.Add(arguments);
		Holder(declaring).Methods.Add(invoker);

		var il = invoker.Body.GetILProcessor();

		// an object of an abstract class cannot be created: the caller says so
		if (method.IsConstructor && (declaring.IsAbstract || declaring.IsInterface))
		{
			il.Emit(OpCodes.Ldnull);
			il.Emit(OpCodes.Ret);
			SyntheticCode.Finish(invoker);
			return invoker;
		}

		if (!method.IsStatic && !method.IsConstructor)
		{
			// a value is called through its box
			il.Emit(OpCodes.Ldarg, target);
			il.Emit(declaring.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, declaringReference);
		}
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
		{
			il.Emit(OpCodes.Ldarg, arguments);
			il.Emit(OpCodes.Ldc_I4, i);
			il.Emit(OpCodes.Ldelem_Ref);
			il.Emit(OpCodes.Unbox_Any, SyntheticCode.Reference(method.ParameterTypes[i]));
		}

		if (method.IsConstructor)
		{
			il.Emit(OpCodes.Newobj, reference);
			if (declaring.IsValueType) il.Emit(OpCodes.Box, declaringReference);
		}
		else
		{
			bool dispatched = method.IsVirtual && !method.IsStatic && !declaring.IsValueType;
			il.Emit(dispatched ? OpCodes.Callvirt : OpCodes.Call, reference);
			if (method.ReturnType.Kind == ResolvedTypeKind.Void) il.Emit(OpCodes.Ldnull);
			else if (method.ReturnType.IsValueType) il.Emit(OpCodes.Box, SyntheticCode.Reference(method.ReturnType));
		}
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(invoker);
		return invoker;
	}

	private MethodDefinition CreateInvoker(ResolvedMethod method)
	{
		var definition = method.Definition;
		var objectType = types.CoreLibModule.TypeSystem.Object;

		var invoker = SyntheticCode.CreateStaticMethod("Invoke_" + definition.Name + "_" + definition.MetadataToken.RID, objectType, ref nextRowId);
		var target = new ParameterDefinition("target", ParameterAttributes.None, objectType);
		var arguments = new ParameterDefinition("arguments", ParameterAttributes.None, new ArrayType(objectType));
		invoker.Parameters.Add(target);
		invoker.Parameters.Add(arguments);
		Holder(method.DeclaringType).Methods.Add(invoker);

		var il = invoker.Body.GetILProcessor();
		if (!definition.IsStatic)
		{
			// a value is called through its box
			il.Emit(OpCodes.Ldarg, target);
			il.Emit(method.DeclaringType.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, definition.DeclaringType);
		}
		foreach (var parameter in definition.Parameters)
		{
			il.Emit(OpCodes.Ldarg, arguments);
			il.Emit(OpCodes.Ldc_I4, parameter.Index);
			il.Emit(OpCodes.Ldelem_Ref);
			il.Emit(OpCodes.Unbox_Any, WithoutModifiers(parameter.ParameterType));
		}
		il.Emit(OpCodes.Call, definition);

		if (method.ReturnType.Kind == ResolvedTypeKind.Void) il.Emit(OpCodes.Ldnull);
		else if (method.ReturnType.IsValueType) il.Emit(OpCodes.Box, WithoutModifiers(definition.ReturnType));
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(invoker);
		return invoker;
	}

	// ---- attributes and default values ----

	/// <summary>
	/// The method 'static object[][] Describe()' of a method that can be described, or null when the method
	/// and its parameters have neither attributes nor default values. The array has an element for the method
	/// (its attributes), one for each parameter (its attributes) and a last one (the default values of the
	/// parameters); elements without content are null.
	/// </summary>
	public ResolvedMethod? GetDetails(ResolvedMethod method)
	{
		if (method.GenericArguments.Count != 0) return GetGenericDetails(method.DeclaringType, method.Definition);
		if (!details.TryGetValue(method, out var describer))
		{
			describer = CreateDetails(method.DeclaringType, method.Definition, index => method.ParameterTypes[index]);
			details.Add(method, describer);
		}
		return describer != null ? types.ResolveMethod(describer, GenericContext.Empty) : null;
	}

	/// <summary>
	/// <see cref="GetDetails"/> of a generic method: one method for the generic method and for all its
	/// instantiations, which have the same attributes and default values.
	/// </summary>
	public ResolvedMethod? GetGenericDetails(ResolvedType declaring, MethodDefinition definition)
	{
		var key = (declaring, definition);
		if (!genericDetails.TryGetValue(key, out var describer))
		{
			// a default value of a type with a type parameter of the method in it can only be null, which is what a parameter without a value has
			var context = new GenericContext(declaring.GenericArguments, []);
			describer = CreateDetails(declaring, definition, index =>
			{
				var reference = definition.Parameters[index].ParameterType;
				return NamesMethodParameter(reference) ? null : types.ResolveType(reference, context);
			});
			genericDetails.Add(key, describer);
		}
		return describer != null ? types.ResolveMethod(describer, GenericContext.Empty) : null;
	}

	private MethodDefinition? CreateDetails(ResolvedType declaring, MethodDefinition definition, Func<int, ResolvedType?> parameterTypeOf)
	{
		var objectType = types.CoreLibModule.TypeSystem.Object;
		var objectArray = new ArrayType(objectType);
		int parameterCount = definition.Parameters.Count;

		var rows = new List<CustomAttribute>?[parameterCount + 1];
		rows[0] = Attributes(definition);
		for (int i = 0; i != parameterCount; ++i) rows[i + 1] = Attributes(definition.Parameters[i]);
		var defaults = new ResolvedType?[parameterCount];
		foreach (var parameter in definition.Parameters)
		{
			if (parameter.HasConstant && parameter.Constant != null) defaults[parameter.Index] = parameterTypeOf(parameter.Index);
		}
		bool hasDefaults = defaults.Any(type => type != null);
		if (!hasDefaults && rows.All(row => row == null)) return null;

		var describer = SyntheticCode.CreateStaticMethod("Describe_" + definition.Name.TrimStart('.') + "_" + definition.MetadataToken.RID, new ArrayType(objectArray), ref nextRowId);
		Holder(declaring).Methods.Add(describer);
		var il = describer.Body.GetILProcessor();

		il.Emit(OpCodes.Ldc_I4, parameterCount + 2);
		il.Emit(OpCodes.Newarr, objectArray);
		for (int row = 0; row != rows.Length; ++row)
		{
			if (rows[row] is not { } attributes) continue;
			il.Emit(OpCodes.Dup);
			il.Emit(OpCodes.Ldc_I4, row);
			il.Emit(OpCodes.Ldc_I4, attributes.Count);
			il.Emit(OpCodes.Newarr, objectType);
			for (int i = 0; i != attributes.Count; ++i)
			{
				il.Emit(OpCodes.Dup);
				il.Emit(OpCodes.Ldc_I4, i);
				EmitAttribute(il, attributes[i]);
				il.Emit(OpCodes.Stelem_Ref);
			}
			il.Emit(OpCodes.Stelem_Ref);
		}

		if (hasDefaults)
		{
			il.Emit(OpCodes.Dup);
			il.Emit(OpCodes.Ldc_I4, parameterCount + 1);
			il.Emit(OpCodes.Ldc_I4, parameterCount);
			il.Emit(OpCodes.Newarr, objectType);
			foreach (var parameter in definition.Parameters)
			{
				if (defaults[parameter.Index] is not { } parameterType) continue;
				il.Emit(OpCodes.Dup);
				il.Emit(OpCodes.Ldc_I4, parameter.Index);
				EmitConstant(il, parameter.Constant, parameterType, parameterType.Kind == ResolvedTypeKind.Enum ? SyntheticCode.Reference(parameterType) : WithoutModifiers(parameter.ParameterType));
				il.Emit(OpCodes.Stelem_Ref);
			}
			il.Emit(OpCodes.Stelem_Ref);
		}

		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(describer);
		return describer;
	}

	// ---- attributes of assemblies ----

	/// <summary>
	/// The method 'static object[] Get(string name)': the attributes of the assembly with that simple name when
	/// the program was published with it as reflectable (see <see cref="ReflectableSet"/>), null for every
	/// other name. The attributes are created with every call, like .NET does.
	/// </summary>
	public ResolvedMethod GetAssemblyAttributes()
	{
		assemblyAttributes ??= CreateAssemblyAttributes();
		return types.ResolveMethod(assemblyAttributes, GenericContext.Empty);
	}

	private MethodDefinition CreateAssemblyAttributes()
	{
		var coreLib = types.CoreLibModule;
		var objectType = coreLib.TypeSystem.Object;
		var objectArray = new ArrayType(objectType);
		var equals = coreLib.GetType("System", "String")?.Methods.FirstOrDefault(method => method.Name == "op_Equality")
			?? throw new CompilationException("The core library does not define System.String.op_Equality");

		var holder = new TypeDefinition("IL2X.Reflection", "AssemblyAttributes",
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
		var lookup = SyntheticCode.CreateStaticMethod("Get", objectArray, ref nextRowId);
		var name = new ParameterDefinition("name", ParameterAttributes.None, coreLib.TypeSystem.String);
		lookup.Parameters.Add(name);
		holder.Methods.Add(lookup);
		var il = lookup.Body.GetILProcessor();

		int index = 0;
		foreach (var assembly in types.Reflectable.Assemblies)
		{
			var attributes = Attributes(assembly) ?? [];
			var creator = SyntheticCode.CreateStaticMethod("Of_" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), objectArray, ref nextRowId);
			holder.Methods.Add(creator);
			++index;

			var body = creator.Body.GetILProcessor();
			body.Emit(OpCodes.Ldc_I4, attributes.Count);
			body.Emit(OpCodes.Newarr, objectType);
			for (int i = 0; i != attributes.Count; ++i)
			{
				body.Emit(OpCodes.Dup);
				body.Emit(OpCodes.Ldc_I4, i);
				EmitAttribute(body, attributes[i]);
				body.Emit(OpCodes.Stelem_Ref);
			}
			body.Emit(OpCodes.Ret);
			SyntheticCode.Finish(creator);

			var next = il.Create(OpCodes.Nop);
			il.Emit(OpCodes.Ldarg, name);
			il.Emit(OpCodes.Ldstr, assembly.Name.Name);
			il.Emit(OpCodes.Call, equals);
			il.Emit(OpCodes.Brfalse, next);
			il.Emit(OpCodes.Call, creator);
			il.Emit(OpCodes.Ret);
			il.Append(next);
		}

		il.Emit(OpCodes.Ldnull);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(lookup);
		return lookup;
	}

	// ---- attributes of reflectable types, their fields and their properties ----

	/// <summary>What the first argument of the generated method of <see cref="GetMemberAttributes"/> asks for.</summary>
	public const int AttributesOfType = 0, AttributesOfField = 1, AttributesOfProperty = 2, AttributesInherited = 3, AttributesOfEvent = 4;

	/// <summary>
	/// The method 'static object[] Create(int kind, int index)' of a reflectable type: the attributes of the
	/// type (kind 0), of a field (kind 1, by its index in the field table emitters write), of a property
	/// (kind 2, by its index among the properties of the metadata), of an event (kind 4, by its index among
	/// the events of the metadata) or the attributes of the type that derived
	/// types inherit (kind 3); null for what has none. Null when nothing of the type has attributes. The
	/// attributes are created with every call, like .NET does.
	/// </summary>
	public ResolvedMethod? GetMemberAttributes(ResolvedType type)
	{
		if (!memberAttributes.TryGetValue(type, out var factory))
		{
			factory = type.Definition != null && !types.IsMissingType(type) ? CreateMemberAttributes(type, type.Definition) : null;
			memberAttributes.Add(type, factory);
		}
		return factory != null ? types.ResolveMethod(factory, GenericContext.Empty) : null;
	}

	private MethodDefinition? CreateMemberAttributes(ResolvedType type, TypeDefinition definition)
	{
		var system = types.CoreLibModule.TypeSystem;
		var objectArray = new ArrayType(system.Object);
		TypeDefinition? holder = null;
		int creatorCount = 0;

		// a method that creates the attributes of one thing; null when it has none
		MethodDefinition? Creator(List<CustomAttribute>? attributes)
		{
			if (attributes == null || attributes.Count == 0) return null;
			holder ??= new TypeDefinition("IL2X.Reflection", "Attributes_" + type.FullName.Replace('/', '+'),
				TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);

			var creator = SyntheticCode.CreateStaticMethod("Of_" + (creatorCount++).ToString(System.Globalization.CultureInfo.InvariantCulture), objectArray, ref nextRowId);
			holder.Methods.Add(creator);
			var body = creator.Body.GetILProcessor();
			body.Emit(OpCodes.Ldc_I4, attributes.Count);
			body.Emit(OpCodes.Newarr, system.Object);
			for (int i = 0; i != attributes.Count; ++i)
			{
				body.Emit(OpCodes.Dup);
				body.Emit(OpCodes.Ldc_I4, i);
				EmitAttribute(body, attributes[i]);
				body.Emit(OpCodes.Stelem_Ref);
			}
			body.Emit(OpCodes.Ret);
			SyntheticCode.Finish(creator);
			return creator;
		}

		var ofType = Attributes(definition);
		var inherited = ofType?.Where(IsInherited).ToList();
		var typeCreator = Creator(ofType);
		var inheritedCreator = inherited != null && inherited.Count == ofType!.Count ? typeCreator : Creator(inherited);

		// the field table of an enum starts with the field of its value, which is not one of the fields of the type here
		var fields = type.Fields;
		int firstField = type.Kind == ResolvedTypeKind.Enum ? 1 : 0;
		var fieldCreators = new MethodDefinition?[fields.Count + firstField];
		for (int i = 0; i != fields.Count; ++i) fieldCreators[i + firstField] = Creator(Attributes(fields[i].Definition));

		var propertyCreators = new MethodDefinition?[definition.Properties.Count];
		for (int i = 0; i != propertyCreators.Length; ++i) propertyCreators[i] = Creator(Attributes(definition.Properties[i]));

		var eventCreators = new MethodDefinition?[definition.Events.Count];
		for (int i = 0; i != eventCreators.Length; ++i) eventCreators[i] = Creator(Attributes(definition.Events[i]));

		if (holder == null) return null;

		var factory = SyntheticCode.CreateStaticMethod("Create", objectArray, ref nextRowId);
		var kind = new ParameterDefinition("kind", ParameterAttributes.None, system.Int32);
		var index = new ParameterDefinition("index", ParameterAttributes.None, system.Int32);
		factory.Parameters.Add(kind);
		factory.Parameters.Add(index);
		holder.Methods.Add(factory);

		var il = factory.Body.GetILProcessor();
		var none = il.Create(OpCodes.Nop);
		var kinds = new Instruction[5];
		kinds[AttributesOfType] = typeCreator != null ? il.Create(OpCodes.Nop) : none;
		kinds[AttributesOfField] = fieldCreators.Any(creator => creator != null) ? il.Create(OpCodes.Nop) : none;
		kinds[AttributesOfProperty] = propertyCreators.Any(creator => creator != null) ? il.Create(OpCodes.Nop) : none;
		kinds[AttributesInherited] = inheritedCreator != null ? il.Create(OpCodes.Nop) : none;
		kinds[AttributesOfEvent] = eventCreators.Any(creator => creator != null) ? il.Create(OpCodes.Nop) : none;

		il.Emit(OpCodes.Ldarg, kind);
		il.Emit(OpCodes.Switch, kinds);
		il.Emit(OpCodes.Br, none);

		void One(int which, MethodDefinition? creator)
		{
			if (creator == null) return;
			il.Append(kinds[which]);
			il.Emit(OpCodes.Call, creator);
			il.Emit(OpCodes.Ret);
		}

		void Several(int which, MethodDefinition?[] creators)
		{
			if (kinds[which] == none) return;
			var cases = new Instruction[creators.Length];
			for (int i = 0; i != cases.Length; ++i) cases[i] = creators[i] != null ? il.Create(OpCodes.Nop) : none;

			il.Append(kinds[which]);
			il.Emit(OpCodes.Ldarg, index);
			il.Emit(OpCodes.Switch, cases);
			il.Emit(OpCodes.Br, none);
			for (int i = 0; i != cases.Length; ++i)
			{
				if (creators[i] == null) continue;
				il.Append(cases[i]);
				il.Emit(OpCodes.Call, creators[i]!);
				il.Emit(OpCodes.Ret);
			}
		}

		One(AttributesOfType, typeCreator);
		Several(AttributesOfField, fieldCreators);
		Several(AttributesOfProperty, propertyCreators);
		One(AttributesInherited, inheritedCreator);
		Several(AttributesOfEvent, eventCreators);

		il.Append(none);
		il.Emit(OpCodes.Ldnull);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(factory);
		return factory;
	}

	/// <summary>The kinds of <see cref="GetComDetails"/>, as il2x_com_details.h has them.</summary>
	public const int ComDetailsOfInterface = 0, ComDetailsOfClass = 1;

	/// <summary>
	/// The method 'static object Create()' of a COM interface or COM class the .NET SDK wrote code for: it
	/// creates the attribute the SDK put on the type, IUnknownDerivedAttribute&lt;T, TImpl&gt; on an interface
	/// (kind 0) and ComExposedClassAttribute&lt;T&gt; on a class (kind 1). The attribute names what the SDK
	/// wrote through its type arguments, and .NET reads it by reflection. Null for a type without one.
	/// </summary>
	public ResolvedMethod? GetComDetails(ResolvedType type, out int kind)
	{
		if (!comDetails.TryGetValue(type, out var found))
		{
			found = type.Definition != null && type.GenericArguments.Count == 0 && !types.IsMissingType(type) ? CreateComDetails(type, type.Definition) : (null, 0);
			comDetails.Add(type, found);
		}
		kind = found.Kind;
		return found.Factory != null ? types.ResolveMethod(found.Factory, GenericContext.Empty) : null;
	}

	private (MethodDefinition? Factory, int Kind) CreateComDetails(ResolvedType type, TypeDefinition definition)
	{
		if (!definition.HasCustomAttributes) return (null, 0);

		foreach (var attribute in definition.CustomAttributes)
		{
			var attributeType = attribute.AttributeType;
			if (attributeType.Namespace != "System.Runtime.InteropServices.Marshalling") continue;

			int kind;
			if (attributeType.Name == "IUnknownDerivedAttribute`2") kind = ComDetailsOfInterface;
			else if (attributeType.Name == "ComExposedClassAttribute`1") kind = ComDetailsOfClass;
			else continue;

			var constructor = types.ResolveMethod(attribute.Constructor, GenericContext.Empty);
			if (types.IsMissingType(constructor.DeclaringType) || !constructor.HasILBody || attribute.Constructor.Parameters.Count != 0) continue;

			var holder = new TypeDefinition("IL2X.Reflection", "ComDetails_" + type.FullName.Replace('/', '+'),
				TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
			var factory = SyntheticCode.CreateStaticMethod("Create", types.CoreLibModule.TypeSystem.Object, ref nextRowId);
			holder.Methods.Add(factory);

			var il = factory.Body.GetILProcessor();
			il.Emit(OpCodes.Newobj, attribute.Constructor);
			il.Emit(OpCodes.Ret);
			SyntheticCode.Finish(factory);
			return (factory, kind);
		}
		return (null, 0);
	}

	/// <summary>Whether derived classes have the attribute of their base class too: what the AttributeUsage of its type says, true without one.</summary>
	private static bool IsInherited(CustomAttribute attribute)
	{
		try
		{
			for (var type = attribute.AttributeType.Resolve(); type != null; type = type.BaseType?.Resolve())
			{
				foreach (var usage in type.CustomAttributes)
				{
					if (usage.AttributeType.FullName != "System.AttributeUsageAttribute") continue;
					foreach (var property in usage.Properties)
					{
						if (property.Name == "Inherited" && property.Argument.Value is bool inherited) return inherited;
					}
					return true;
				}
			}
		}
		catch (AssemblyResolutionException)
		{
		}
		return true;
	}

	/// <summary>The attributes that can be created by generated code; null when there are none.</summary>
	private List<CustomAttribute>? Attributes(Mono.Cecil.ICustomAttributeProvider provider)
	{
		if (!provider.HasCustomAttributes) return null;

		List<CustomAttribute>? result = null;
		foreach (var attribute in provider.CustomAttributes)
		{
			if (CanCreate(attribute)) (result ??= []).Add(attribute);
		}
		return result;
	}

	private bool CanCreate(CustomAttribute attribute)
	{
		if (skippedAttributeNamespaces.Contains(attribute.AttributeType.Namespace) || attribute.AttributeType.FullName == "System.ParamArrayAttribute") return false;

		try
		{
			var constructor = types.ResolveMethod(attribute.Constructor, GenericContext.Empty);
			var type = constructor.DeclaringType;
			if (types.IsMissingType(type) || type.IsAbstract || type.GenericArguments.Count != 0 || !constructor.HasILBody) return false;

			foreach (var argument in attribute.ConstructorArguments)
			{
				if (!CanEmit(argument)) return false;
			}
			foreach (var property in attribute.Properties)
			{
				if (!CanEmit(property.Argument) || FindSetter(type, property.Name) == null) return false;
			}
			foreach (var field in attribute.Fields)
			{
				if (!CanEmit(field.Argument) || FindField(type, field.Name) == null) return false;
			}
		}
		catch (Exception exception) when (exception is CompilationException or AssemblyResolutionException or InvalidOperationException)
		{
			// an attribute of a type the program cannot contain
			return false;
		}
		return true;
	}

	private static MethodDefinition? FindSetter(ResolvedType type, string name)
	{
		for (var current = type; current?.Definition != null; current = current.BaseType)
		{
			if (current.GenericArguments.Count != 0) return null;
			var property = current.Definition.Properties.FirstOrDefault(candidate => candidate.Name == name);
			if (property != null) return property.SetMethod is { IsStatic: false } setter ? setter : null;
		}
		return null;
	}

	private static FieldDefinition? FindField(ResolvedType type, string name)
	{
		for (var current = type; current?.Definition != null; current = current.BaseType)
		{
			if (current.GenericArguments.Count != 0) return null;
			var field = current.Definition.Fields.FirstOrDefault(candidate => candidate.Name == name);
			if (field != null) return field.IsStatic ? null : field;
		}
		return null;
	}

	private bool CanEmit(CustomAttributeArgument argument)
	{
		switch (argument.Value)
		{
			case null:
				return !types.ResolveType(argument.Type, GenericContext.Empty).IsValueType;
			case CustomAttributeArgument boxed:
				return CanEmit(boxed);
			case CustomAttributeArgument[] elements:
				return argument.Type is ArrayType && elements.All(CanEmit);
			case TypeReference type:
				return !type.ContainsGenericParameter && !types.IsMissingType(types.ResolveType(type, GenericContext.Empty));
			case string:
				return true;
			default:
				return argument.Value.GetType().IsPrimitive;
		}
	}

	private void EmitAttribute(ILProcessor il, CustomAttribute attribute)
	{
		var type = types.ResolveMethod(attribute.Constructor, GenericContext.Empty).DeclaringType;
		foreach (var argument in attribute.ConstructorArguments) EmitArgument(il, argument);
		il.Emit(OpCodes.Newobj, attribute.Constructor);

		foreach (var property in attribute.Properties)
		{
			il.Emit(OpCodes.Dup);
			EmitArgument(il, property.Argument);
			il.Emit(OpCodes.Callvirt, FindSetter(type, property.Name)!);
		}
		foreach (var field in attribute.Fields)
		{
			il.Emit(OpCodes.Dup);
			EmitArgument(il, field.Argument);
			il.Emit(OpCodes.Stfld, FindField(type, field.Name)!);
		}
	}

	/// <summary>Leaves the value of an attribute argument on the stack, as a value of the type of the argument.</summary>
	private void EmitArgument(ILProcessor il, CustomAttributeArgument argument)
	{
		switch (argument.Value)
		{
			case null:
				il.Emit(OpCodes.Ldnull);
				break;

			case CustomAttributeArgument boxed:
				// an argument of type object: the value with its own type
				EmitArgument(il, boxed);
				if (boxed.Value != null && types.ResolveType(boxed.Type, GenericContext.Empty).IsValueType) il.Emit(OpCodes.Box, boxed.Type);
				break;

			case CustomAttributeArgument[] elements:
			{
				var elementType = ((ArrayType)argument.Type).ElementType;
				il.Emit(OpCodes.Ldc_I4, elements.Length);
				il.Emit(OpCodes.Newarr, elementType);
				for (int i = 0; i != elements.Length; ++i)
				{
					il.Emit(OpCodes.Dup);
					il.Emit(OpCodes.Ldc_I4, i);
					EmitArgument(il, elements[i]);
					il.Emit(OpCodes.Stelem_Any, elementType);
				}
				break;
			}

			case TypeReference type:
				EmitTypeObject(il, type);
				break;

			default:
				EmitPrimitive(il, argument.Value);
				break;
		}
	}

	private void EmitTypeObject(ILProcessor il, TypeReference type)
	{
		var fromHandle = types.CoreLibModule.GetType("System", "Type")?.Methods.FirstOrDefault(method => method.Name == "GetTypeFromHandle")
			?? throw new CompilationException("The core library does not define System.Type.GetTypeFromHandle");
		il.Emit(OpCodes.Ldtoken, type);
		il.Emit(OpCodes.Call, fromHandle);
	}

	private static void EmitPrimitive(ILProcessor il, object value)
	{
		switch (value)
		{
			case string text: il.Emit(OpCodes.Ldstr, text); break;
			case bool flag: il.Emit(OpCodes.Ldc_I4, flag ? 1 : 0); break;
			case char character: il.Emit(OpCodes.Ldc_I4, character); break;
			case sbyte number: il.Emit(OpCodes.Ldc_I4, (int)number); break;
			case byte number: il.Emit(OpCodes.Ldc_I4, (int)number); break;
			case short number: il.Emit(OpCodes.Ldc_I4, number); break;
			case ushort number: il.Emit(OpCodes.Ldc_I4, number); break;
			case int number: il.Emit(OpCodes.Ldc_I4, number); break;
			case uint number: il.Emit(OpCodes.Ldc_I4, unchecked((int)number)); break;
			case long number: il.Emit(OpCodes.Ldc_I8, number); break;
			case ulong number: il.Emit(OpCodes.Ldc_I8, unchecked((long)number)); break;
			case float number: il.Emit(OpCodes.Ldc_R4, number); break;
			case double number: il.Emit(OpCodes.Ldc_R8, number); break;
			default: throw new CompilationException($"A constant of type '{value.GetType()}' cannot be written as code");
		}
	}

	/// <summary>
	/// Leaves the default value of a parameter on the stack as an object: of the type of the parameter when
	/// that is an enum, otherwise of the type of the constant.
	/// </summary>
	private void EmitConstant(ILProcessor il, object value, ResolvedType parameterType, TypeReference parameterReference)
	{
		EmitPrimitive(il, value);
		if (value is string) return;

		var system = types.CoreLibModule.TypeSystem;
		TypeReference boxed = value switch
		{
			bool => system.Boolean,
			char => system.Char,
			sbyte => system.SByte,
			byte => system.Byte,
			short => system.Int16,
			ushort => system.UInt16,
			int => system.Int32,
			uint => system.UInt32,
			long => system.Int64,
			ulong => system.UInt64,
			float => system.Single,
			_ => system.Double
		};
		il.Emit(OpCodes.Box, parameterType.Kind == ResolvedTypeKind.Enum ? parameterReference : boxed);
	}
}
