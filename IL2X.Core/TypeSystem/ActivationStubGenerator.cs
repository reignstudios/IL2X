using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Generates what Activator.CreateInstance(Type, object[]) does with reflection in .NET: for a type that is
/// known when the program is compiled (typeof(X) at the call), a method 'static object Create(object[] args)'
/// that picks the public constructor whose parameters match the arguments and calls it.
///
/// The method is generated as IL like the code of <see cref="ValueTypeMethodSynthesizer"/>, so every emitter
/// gets it without knowing about it. It makes every public constructor of the type part of the program.
///
/// Deviations from .NET (also documented with System.Activator of the core library): arguments are not converted
/// (an int does not match a long parameter), the first constructor that matches is taken instead of the best
/// one, constructors with by-ref or pointer parameters are never chosen, and instantiations of generic types
/// are only supported where the program was published with them as reflectable.
///
/// For a type the program was published with as reflectable (see <see cref="ReflectableSet"/>) and for
/// Activator.CreateInstance(Type, bool), the method is 'static object Create(object[] args, bool nonPublic)'
/// and knows every constructor of the type; the runtime finds it through the type object.
///
/// The same for IL2X.Runtime.ServiceActivator.Create(Type, ServiceResolver), which is what dependency
/// injection is built on: a method 'static object Create(ServiceResolver resolver)' that calls the public
/// constructor with the most parameters among the ones the resolver has an object for every parameter of.
/// </summary>
internal sealed class ActivationStubGenerator
{
	// row ids of real methods are far below this; ids only have to be unique within their type
	private const uint FirstSyntheticRowId = 0x00D00000;

	private readonly TypeSystemContext types;
	private readonly Dictionary<ResolvedType, MethodDefinition> factories = [];
	private readonly Dictionary<ResolvedType, MethodDefinition> allConstructorFactories = [];
	private readonly Dictionary<ResolvedType, MethodDefinition> serviceFactories = [];
	private uint nextRowId = FirstSyntheticRowId;

	public ActivationStubGenerator(TypeSystemContext types)
	{
		this.types = types;
	}

	/// <summary>The method 'static object Create(object[] args)' of a type; args may be null for no arguments.</summary>
	public ResolvedMethod GetFactory(ResolvedType type)
	{
		if (!factories.TryGetValue(type, out var factory))
		{
			factory = CreateFactory(type, false);
			factories.Add(type, factory);
		}
		return types.ResolveMethod(factory, GenericContext.Empty);
	}

	/// <summary>
	/// The method 'static object Create(object[] args, bool nonPublic)' of a type, which also picks constructors
	/// that are not public when it is asked to. It makes every constructor of the type part of the program.
	/// </summary>
	public ResolvedMethod GetFactoryOfAllConstructors(ResolvedType type)
	{
		if (!allConstructorFactories.TryGetValue(type, out var factory))
		{
			factory = CreateFactory(type, true);
			allConstructorFactories.Add(type, factory);
		}
		return types.ResolveMethod(factory, GenericContext.Empty);
	}

	/// <summary>The method 'static object Create(ServiceResolver resolver)' of a type.</summary>
	public ResolvedMethod GetServiceFactory(ResolvedType type)
	{
		if (!serviceFactories.TryGetValue(type, out var factory))
		{
			factory = CreateServiceFactory(type);
			serviceFactories.Add(type, factory);
		}
		return types.ResolveMethod(factory, GenericContext.Empty);
	}

	private TypeDefinition CheckCreatable(ResolvedType type, string what, bool instantiations = false)
	{
		var definition = type.Definition;
		if (definition == null || type.IsArray || type.IsPointerLike || types.IsMissingType(type))
		{
			throw new CompilationException($"{what} cannot create instances of '{type.FullName}'");
		}
		if (instantiations ? type.GenericArguments.Count != definition.GenericParameters.Count : type.GenericArguments.Count != 0 || definition.HasGenericParameters)
		{
			throw new CompilationException($"{what} is not supported for instantiations of generic types: '{type.FullName}'");
		}
		return definition;
	}

	private MethodDefinition CreateServiceFactory(ResolvedType type)
	{
		var definition = CheckCreatable(type, "ServiceActivator.Create");
		var coreLib = types.CoreLibModule;
		var objectType = coreLib.TypeSystem.Object;
		var typeType = coreLib.GetType("System", "Type") ?? throw new CompilationException("The core library does not define System.Type");
		var fromHandle = typeType.Methods.FirstOrDefault(method => method.Name == "GetTypeFromHandle")
			?? throw new CompilationException("The core library does not define System.Type.GetTypeFromHandle");
		var resolverType = coreLib.GetType("IL2X.Runtime", "ServiceResolver") ?? throw new CompilationException("The core library does not define IL2X.Runtime.ServiceResolver");
		var canResolve = resolverType.Methods.First(method => method.Name == "CanResolve");
		var resolve = resolverType.Methods.First(method => method.Name == "Resolve");
		var fail = coreLib.GetType("IL2X.Runtime", "ServiceActivator")?.Methods.FirstOrDefault(method => method.Name == "ThrowNoConstructor")
			?? throw new CompilationException("The core library does not define IL2X.Runtime.ServiceActivator.ThrowNoConstructor");

		var holder = new TypeDefinition("IL2X.Reflection", "ServiceActivation_" + type.FullName,
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
		var factory = SyntheticCode.CreateStaticMethod("Create", objectType, ref nextRowId);
		var resolver = new ParameterDefinition("resolver", ParameterAttributes.None, resolverType);
		factory.Parameters.Add(resolver);
		holder.Methods.Add(factory);

		var il = factory.Body.GetILProcessor();

		// the type of the first parameter nothing is there for, of the constructor that is tried first: what the error names
		var missing = SyntheticCode.Local(il, typeType);
		il.Emit(OpCodes.Ldnull);
		il.Emit(OpCodes.Stloc, missing);

		bool creatable = !type.IsValueType && !type.IsAbstract && !type.IsInterface && type != types.String && !type.IsDelegate;
		if (creatable)
		{
			var constructors = definition.Methods
				.Where(method => method.IsConstructor && !method.IsStatic && method.IsPublic && method.Parameters.All(parameter => IsSupported(parameter.ParameterType)))
				.OrderByDescending(method => method.Parameters.Count)
				.ToList();

			foreach (var constructor in constructors)
			{
				var next = il.Create(OpCodes.Nop);
				foreach (var parameter in constructor.Parameters)
				{
					var available = il.Create(OpCodes.Nop);
					il.Emit(OpCodes.Ldarg, resolver);
					il.Emit(OpCodes.Ldtoken, parameter.ParameterType);
					il.Emit(OpCodes.Call, fromHandle);
					il.Emit(OpCodes.Callvirt, canResolve);
					il.Emit(OpCodes.Brtrue, available);
					if (constructor == constructors[0])
					{
						il.Emit(OpCodes.Ldtoken, parameter.ParameterType);
						il.Emit(OpCodes.Call, fromHandle);
						il.Emit(OpCodes.Stloc, missing);
					}
					il.Emit(OpCodes.Br, next);
					il.Append(available);
				}

				foreach (var parameter in constructor.Parameters)
				{
					bool isValue = types.ResolveType(parameter.ParameterType, GenericContext.Empty).IsValueType;
					il.Emit(OpCodes.Ldarg, resolver);
					il.Emit(OpCodes.Ldtoken, parameter.ParameterType);
					il.Emit(OpCodes.Call, fromHandle);
					il.Emit(OpCodes.Callvirt, resolve);
					il.Emit(isValue ? OpCodes.Unbox_Any : OpCodes.Castclass, parameter.ParameterType);
				}
				il.Emit(OpCodes.Newobj, constructor);
				il.Emit(OpCodes.Ret);
				il.Append(next);
			}
		}

		il.Emit(OpCodes.Ldtoken, definition);
		il.Emit(OpCodes.Call, fromHandle);
		il.Emit(OpCodes.Ldloc, missing);
		il.Emit(OpCodes.Call, fail);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(factory);
		return factory;
	}

	private MethodDefinition CreateFactory(ResolvedType type, bool allConstructors)
	{
		// an instantiation of a generic type can only be reflectable (the factory of all constructors)
		var definition = CheckCreatable(type, "Activator.CreateInstance(Type)", allConstructors);
		var created = SyntheticCode.Reference(type);

		var coreLib = types.CoreLibModule;
		var objectType = coreLib.TypeSystem.Object;
		var fail = coreLib.GetType("System", "Activator")?.Methods.FirstOrDefault(method => method.Name == "ThrowMissingConstructor")
			?? throw new CompilationException("The core library does not define System.Activator.ThrowMissingConstructor");

		var holder = new TypeDefinition("IL2X.Reflection", (allConstructors ? "Activator_" : "Activation_") + type.FullName,
			TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
		var factory = SyntheticCode.CreateStaticMethod("Create", objectType, ref nextRowId);
		var arguments = new ParameterDefinition("args", ParameterAttributes.None, new ArrayType(objectType));
		factory.Parameters.Add(arguments);
		ParameterDefinition? nonPublic = null;
		if (allConstructors)
		{
			nonPublic = new ParameterDefinition("nonPublic", ParameterAttributes.None, coreLib.TypeSystem.Boolean);
			factory.Parameters.Add(nonPublic);
		}
		holder.Methods.Add(factory);

		var il = factory.Body.GetILProcessor();
		var count = SyntheticCode.Local(il, coreLib.TypeSystem.Int32);

		// the number of arguments; null is no arguments
		var counted = il.Create(OpCodes.Nop);
		il.Emit(OpCodes.Ldc_I4_0);
		il.Emit(OpCodes.Stloc, count);
		il.Emit(OpCodes.Ldarg, arguments);
		il.Emit(OpCodes.Brfalse, counted);
		il.Emit(OpCodes.Ldarg, arguments);
		il.Emit(OpCodes.Ldlen);
		il.Emit(OpCodes.Conv_I4);
		il.Emit(OpCodes.Stloc, count);
		il.Append(counted);

		// abstract classes, interfaces, strings and delegates have no constructor that could be called like this
		bool creatable = type.IsValueType || (!type.IsAbstract && !type.IsInterface && type != types.String && !type.IsDelegate);
		if (creatable)
		{
			// the parameters of a constructor of a generic type are looked at with the type arguments in place
			var constructors = definition.Methods
				.Where(method => method.IsConstructor && !method.IsStatic && (method.IsPublic || allConstructors)
					&& method.Parameters.All(parameter => IsSupported(parameter.ParameterType, type.GenericArguments.Count != 0)))
				.OrderBy(method => method.Parameters.Count);

			foreach (var constructor in constructors)
			{
				var parameters = type.GetMethod(constructor).ParameterTypes;
				var next = il.Create(OpCodes.Nop);
				il.Emit(OpCodes.Ldloc, count);
				il.Emit(OpCodes.Ldc_I4, parameters.Count);
				il.Emit(OpCodes.Bne_Un, next);
				if (!constructor.IsPublic)
				{
					il.Emit(OpCodes.Ldarg, nonPublic!);
					il.Emit(OpCodes.Brfalse, next);
				}

				// every argument has to be of the type of its parameter; null goes with every reference type
				for (int i = 0; i != parameters.Count; ++i)
				{
					var matches = il.Create(OpCodes.Nop);
					if (!parameters[i].IsValueType)
					{
						EmitLoadArgument(il, arguments, i);
						il.Emit(OpCodes.Brfalse, matches);
					}
					EmitLoadArgument(il, arguments, i);
					il.Emit(OpCodes.Isinst, SyntheticCode.Reference(parameters[i]));
					il.Emit(OpCodes.Brfalse, next);
					il.Append(matches);
				}

				for (int i = 0; i != parameters.Count; ++i)
				{
					EmitLoadArgument(il, arguments, i);
					il.Emit(parameters[i].IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, SyntheticCode.Reference(parameters[i]));
				}
				il.Emit(OpCodes.Newobj, SyntheticCode.Reference(type.GetMethod(constructor)));
				if (type.IsValueType) il.Emit(OpCodes.Box, created);
				il.Emit(OpCodes.Ret);
				il.Append(next);
			}

			if (type.IsValueType)
			{
				// every value type can be created without arguments: the zeroed value
				var withArguments = il.Create(OpCodes.Nop);
				var value = SyntheticCode.Local(il, created);
				il.Emit(OpCodes.Ldloc, count);
				il.Emit(OpCodes.Brtrue, withArguments);
				il.Emit(OpCodes.Ldloca, value);
				il.Emit(OpCodes.Initobj, created);
				il.Emit(OpCodes.Ldloc, value);
				il.Emit(OpCodes.Box, created);
				il.Emit(OpCodes.Ret);
				il.Append(withArguments);
			}
		}

		il.Emit(OpCodes.Ldstr, type.FullName);
		il.Emit(OpCodes.Call, fail);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(factory);
		return factory;
	}

	private static void EmitLoadArgument(ILProcessor il, ParameterDefinition arguments, int index)
	{
		il.Emit(OpCodes.Ldarg, arguments);
		il.Emit(OpCodes.Ldc_I4, index);
		il.Emit(OpCodes.Ldelem_Ref);
	}

	/// <summary>Types an element of the argument array can be converted to.</summary>
	private static bool IsSupported(TypeReference type, bool ofInstantiation = false)
	{
		if (type is ByReferenceType or PointerType or FunctionPointerType or RequiredModifierType or OptionalModifierType) return false;
		return ofInstantiation || (type is not GenericParameter && !type.ContainsGenericParameter);
	}
}
