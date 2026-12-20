using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Gives value types that do not override Equals(object) and GetHashCode() generated overrides that work field
/// by field. .NET implements these defaults in ValueType with reflection, which is not available ahead of time.
///
/// The methods are added to the loaded metadata as ordinary IL before a type is resolved, so every later stage
/// (and every emitter) treats them like methods written by hand. They are only compiled when something calls them.
/// </summary>
internal sealed class ValueTypeMethodSynthesizer
{
	// row ids of real methods are far below this; ids only have to be unique within their type
	private const uint FirstSyntheticRowId = 0x00F00000;

	private readonly HashSet<TypeDefinition> processed = [];
	private readonly TypeDefinition objectType;
	private readonly TypeReference booleanType;
	private readonly TypeReference int32Type;
	private readonly MethodDefinition? fieldEquals;
	private readonly MethodDefinition? combineHash;
	private uint nextRowId = FirstSyntheticRowId;

	public ValueTypeMethodSynthesizer(ModuleDefinition coreLib)
	{
		objectType = coreLib.GetType("System", "Object") ?? throw new CompilationException("The core library does not define System.Object");
		booleanType = coreLib.TypeSystem.Boolean;
		int32Type = coreLib.TypeSystem.Int32;

		// optional: a reduced core library without the helpers keeps the reference equality inherited from Object
		var helpers = coreLib.GetType("IL2X.Runtime", "ValueTypeHelpers");
		fieldEquals = helpers?.Methods.FirstOrDefault(method => method.Name == "FieldEquals" && method.GenericParameters.Count == 1);
		combineHash = helpers?.Methods.FirstOrDefault(method => method.Name == "CombineHash" && method.GenericParameters.Count == 1);
	}

	/// <summary>Adds the missing overrides to a value type. Does nothing for other types and on repeated calls.</summary>
	public void AddMissingMethods(TypeDefinition type)
	{
		if (!type.IsValueType || !processed.Add(type)) return;

		// inside its own methods a generic type is referred to by its instantiation over its own parameters
		TypeReference self = type;
		if (type.HasGenericParameters)
		{
			var instance = new GenericInstanceType(type);
			foreach (var parameter in type.GenericParameters) instance.GenericArguments.Add(parameter);
			self = instance;
		}
		var fields = type.Fields.Where(field => !field.IsStatic).ToList();

		bool hasEquals = type.Methods.Any(method => method is { Name: "Equals", IsStatic: false, IsVirtual: true, Parameters.Count: 1 }
			&& method.Parameters[0].ParameterType.FullName == "System.Object");
		bool hasGetHashCode = type.Methods.Any(method => method is { Name: "GetHashCode", IsStatic: false, IsVirtual: true, Parameters.Count: 0 });

		if (!hasEquals && fieldEquals != null) type.Methods.Add(CreateEquals(self, fields));
		if (!hasGetHashCode && combineHash != null) type.Methods.Add(CreateGetHashCode(self, fields));
	}

	/// <summary>
	/// bool Equals(object obj): obj is a boxed value of the same type and every field equals the field of this value.
	/// </summary>
	private MethodDefinition CreateEquals(TypeReference self, List<FieldDefinition> fields)
	{
		var method = CreateMethod("Equals", booleanType);
		method.Parameters.Add(new ParameterDefinition("obj", ParameterAttributes.None, objectType));

		var body = method.Body;
		var other = new VariableDefinition(self);
		body.Variables.Add(other);
		var il = body.GetILProcessor();
		var notEqual = il.Create(OpCodes.Ldc_I4_0);

		il.Emit(OpCodes.Ldarg_1);
		il.Emit(OpCodes.Isinst, self);
		il.Emit(OpCodes.Brfalse, notEqual);
		il.Emit(OpCodes.Ldarg_1);
		il.Emit(OpCodes.Unbox_Any, self);
		il.Emit(OpCodes.Stloc_0);

		foreach (var field in fields)
		{
			var reference = FieldOf(self, field);
			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Ldfld, reference);
			il.Emit(OpCodes.Ldloca, other);
			il.Emit(OpCodes.Ldfld, reference);

			if (IsComparedByValue(field.FieldType))
			{
				il.Emit(OpCodes.Bne_Un, notEqual);
			}
			else
			{
				il.Emit(OpCodes.Call, Instantiate(fieldEquals!, field.FieldType));
				il.Emit(OpCodes.Brfalse, notEqual);
			}
		}

		il.Emit(OpCodes.Ldc_I4_1);
		il.Emit(OpCodes.Ret);
		il.Append(notEqual);
		il.Emit(OpCodes.Ret);

		AssignOffsets(body);
		return method;
	}

	/// <summary>int GetHashCode(): combines the hash codes of the fields.</summary>
	private MethodDefinition CreateGetHashCode(TypeReference self, List<FieldDefinition> fields)
	{
		var method = CreateMethod("GetHashCode", int32Type);
		var body = method.Body;
		var il = body.GetILProcessor();

		il.Emit(OpCodes.Ldc_I4_0);
		foreach (var field in fields)
		{
			// pointer fields cannot be passed to the generic helper and do not take part in the hash
			if (IsComparedByValue(field.FieldType)) continue;

			il.Emit(OpCodes.Ldarg_0);
			il.Emit(OpCodes.Ldfld, FieldOf(self, field));
			il.Emit(OpCodes.Call, Instantiate(combineHash!, field.FieldType));
		}
		il.Emit(OpCodes.Ret);

		AssignOffsets(body);
		return method;
	}

	private MethodDefinition CreateMethod(string name, TypeReference returnType)
	{
		// virtual without 'newslot': takes the slot of the method inherited from Object
		var method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.Virtual, returnType)
		{
			MetadataToken = new MetadataToken(TokenType.Method, nextRowId++)
		};
		method.Body = new MethodBody(method) { InitLocals = true };
		return method;
	}

	/// <summary>Pointers and function pointers cannot be generic arguments of the helpers; their values are compared directly.</summary>
	private static bool IsComparedByValue(TypeReference type)
	{
		while (type is RequiredModifierType or OptionalModifierType) type = ((TypeSpecification)type).ElementType;
		return type is PointerType or ByReferenceType or FunctionPointerType;
	}

	private static FieldReference FieldOf(TypeReference self, FieldDefinition field)
	{
		return self is GenericInstanceType ? new FieldReference(field.Name, field.FieldType, self) : field;
	}

	private static MethodReference Instantiate(MethodDefinition helper, TypeReference argument)
	{
		var instance = new GenericInstanceMethod(helper);
		instance.GenericArguments.Add(argument);
		return instance;
	}

	/// <summary>Cecil only computes instruction offsets when it writes a module; the IR builder identifies blocks by them.</summary>
	private static void AssignOffsets(MethodBody body)
	{
		int offset = 0;
		foreach (var instruction in body.Instructions)
		{
			instruction.Offset = offset;
			offset += instruction.GetSize();
		}
	}
}
