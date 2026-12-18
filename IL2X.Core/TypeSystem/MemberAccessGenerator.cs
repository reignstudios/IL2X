using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Generates what reflection does with the members of a type in .NET, for the types a program was published
/// with as reflectable (see <see cref="ReflectableSet"/>):
///  - 'static object Get(object target, int field)': the value of a field as an object;
///  - 'static void Set(object target, int field, object value)': stores a value in a field.
/// A field is named by its index among the fields the type declares, which is its index in the field table
/// emitters write. The target is the object, the box of a value, or anything for a static field.
///
/// The methods are generated as IL like the code of <see cref="MethodDescriptionGenerator"/>, so every emitter
/// gets them without knowing about them. They make every field they access part of the program.
///
/// Deviations from .NET (also documented with System.Reflection.FieldInfo of the core library): fields of
/// pointer and ref struct types cannot be accessed, and what is stored has to be of the type of the field
/// (the caller converts it).
/// </summary>
internal sealed class MemberAccessGenerator
{
	// row ids of real methods are far below this; ids only have to be unique within their type
	private const uint FirstSyntheticRowId = 0x00E00000;

	private readonly TypeSystemContext types;
	private readonly Dictionary<ResolvedType, TypeDefinition> holders = [];
	private readonly Dictionary<ResolvedType, MethodDefinition?> fieldGetters = [];
	private readonly Dictionary<ResolvedType, MethodDefinition?> fieldSetters = [];
	private uint nextRowId = FirstSyntheticRowId;

	public MemberAccessGenerator(TypeSystemContext types)
	{
		this.types = types;
	}

	private TypeDefinition Holder(ResolvedType type)
	{
		if (!holders.TryGetValue(type, out var holder))
		{
			holder = new TypeDefinition("IL2X.Reflection", "Members_" + type.FullName,
				TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, types.Object.Definition!);
			holders.Add(type, holder);
		}
		return holder;
	}

	/// <summary>Types whose fields are accessed through generated code: classes and structs. (The values of an enum are in its tables.)</summary>
	private bool HasFieldAccess(ResolvedType type)
	{
		if (type.Definition == null || types.IsMissingType(type) || type.Kind is not (ResolvedTypeKind.Class or ResolvedTypeKind.Struct)) return false;

		// the blocks of constant data the C# compiler declares
		return type.Fields.Count != 0 && !type.Definition.Name.StartsWith("<PrivateImplementationDetails>", StringComparison.Ordinal);
	}

	/// <summary>A value of the type of the field can be an object.</summary>
	private bool CanAccess(ResolvedField field)
	{
		try
		{
			var type = field.FieldType;
			if (type.IsPointerLike || type.Kind == ResolvedTypeKind.Void || types.IsMissingType(type)) return false;
			if (type.Kind == ResolvedTypeKind.Struct && type.Definition is { HasCustomAttributes: true } definition)
			{
				foreach (var attribute in definition.CustomAttributes)
				{
					if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsByRefLikeAttribute") return false;
				}
			}
			return true;
		}
		catch (CompilationException)
		{
			return false;
		}
	}

	/// <summary>The method 'static object Get(object target, int field)' of a type, or null for a type without fields that can be read.</summary>
	public ResolvedMethod? GetFieldGetter(ResolvedType type)
	{
		if (!fieldGetters.TryGetValue(type, out var getter))
		{
			getter = HasFieldAccess(type) ? CreateFieldGetter(type) : null;
			fieldGetters.Add(type, getter);
		}
		return getter != null ? types.ResolveMethod(getter, GenericContext.Empty) : null;
	}

	/// <summary>The method 'static void Set(object target, int field, object value)' of a type, or null for a type without fields that can be written.</summary>
	public ResolvedMethod? GetFieldSetter(ResolvedType type)
	{
		if (!fieldSetters.TryGetValue(type, out var setter))
		{
			setter = HasFieldAccess(type) ? CreateFieldSetter(type) : null;
			fieldSetters.Add(type, setter);
		}
		return setter != null ? types.ResolveMethod(setter, GenericContext.Empty) : null;
	}

	private MethodDefinition Fail()
	{
		return types.CoreLibModule.GetType("System.Reflection", "RuntimeFieldInfo")?.Methods.FirstOrDefault(method => method.Name == "ThrowNoAccess")
			?? throw new CompilationException("The core library does not define System.Reflection.RuntimeFieldInfo.ThrowNoAccess");
	}

	private MethodDefinition CreateFieldGetter(ResolvedType type)
	{
		var system = types.CoreLibModule.TypeSystem;
		var getter = SyntheticCode.CreateStaticMethod("Get", system.Object, ref nextRowId);
		var target = new ParameterDefinition("target", ParameterAttributes.None, system.Object);
		var index = new ParameterDefinition("field", ParameterAttributes.None, system.Int32);
		getter.Parameters.Add(target);
		getter.Parameters.Add(index);
		Holder(type).Methods.Add(getter);

		var il = getter.Body.GetILProcessor();
		var declaring = SyntheticCode.Reference(type);
		var fields = type.Fields;
		var none = il.Create(OpCodes.Nop);
		var cases = new Instruction[fields.Count];
		for (int i = 0; i != cases.Length; ++i) cases[i] = CanAccess(fields[i]) ? il.Create(OpCodes.Nop) : none;

		il.Emit(OpCodes.Ldarg, index);
		il.Emit(OpCodes.Switch, cases);
		il.Emit(OpCodes.Br, none);

		for (int i = 0; i != cases.Length; ++i)
		{
			if (cases[i] == none) continue;
			var field = fields[i];
			var fieldType = SyntheticCode.Reference(field.FieldType);
			il.Append(cases[i]);

			if (field.IsLiteral)
			{
				// a constant has no storage: its value is written here
				EmitConstant(il, field);
			}
			else if (field.IsStatic)
			{
				il.Emit(OpCodes.Ldsfld, SyntheticCode.Reference(field));
			}
			else
			{
				// a value is read in its box
				il.Emit(OpCodes.Ldarg, target);
				il.Emit(type.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, declaring);
				il.Emit(OpCodes.Ldfld, SyntheticCode.Reference(field));
			}
			if (field.FieldType.IsValueType && !(field.IsLiteral && field.Definition.Constant == null)) il.Emit(OpCodes.Box, fieldType);
			il.Emit(OpCodes.Ret);
		}

		il.Append(none);
		il.Emit(OpCodes.Call, Fail());
		il.Emit(OpCodes.Ldnull);
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(getter);
		return getter;
	}

	private MethodDefinition CreateFieldSetter(ResolvedType type)
	{
		var system = types.CoreLibModule.TypeSystem;
		var setter = SyntheticCode.CreateStaticMethod("Set", system.Void, ref nextRowId);
		var target = new ParameterDefinition("target", ParameterAttributes.None, system.Object);
		var index = new ParameterDefinition("field", ParameterAttributes.None, system.Int32);
		var value = new ParameterDefinition("value", ParameterAttributes.None, system.Object);
		setter.Parameters.Add(target);
		setter.Parameters.Add(index);
		setter.Parameters.Add(value);
		Holder(type).Methods.Add(setter);

		var il = setter.Body.GetILProcessor();
		var declaring = SyntheticCode.Reference(type);
		var fields = type.Fields;
		var none = il.Create(OpCodes.Nop);
		var cases = new Instruction[fields.Count];

		// constants and the readonly static fields of a type cannot be written, like in .NET; the caller says so
		for (int i = 0; i != cases.Length; ++i)
		{
			var field = fields[i];
			bool writable = !field.IsLiteral && !(field.IsStatic && field.Definition.IsInitOnly) && CanAccess(field);
			cases[i] = writable ? il.Create(OpCodes.Nop) : none;
		}

		il.Emit(OpCodes.Ldarg, index);
		il.Emit(OpCodes.Switch, cases);
		il.Emit(OpCodes.Br, none);

		for (int i = 0; i != cases.Length; ++i)
		{
			if (cases[i] == none) continue;
			var field = fields[i];
			il.Append(cases[i]);

			if (!field.IsStatic)
			{
				// a value is written in its box
				il.Emit(OpCodes.Ldarg, target);
				il.Emit(type.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, declaring);
			}
			il.Emit(OpCodes.Ldarg, value);
			il.Emit(OpCodes.Unbox_Any, SyntheticCode.Reference(field.FieldType));
			il.Emit(field.IsStatic ? OpCodes.Stsfld : OpCodes.Stfld, SyntheticCode.Reference(field));
			il.Emit(OpCodes.Ret);
		}

		il.Append(none);
		il.Emit(OpCodes.Call, Fail());
		il.Emit(OpCodes.Ret);
		SyntheticCode.Finish(setter);
		return setter;
	}

	/// <summary>Leaves the value of a constant field on the stack, as a value of the type of the field (null for a constant without value).</summary>
	private static void EmitConstant(ILProcessor il, ResolvedField field)
	{
		switch (field.Definition.Constant)
		{
			case null: il.Emit(OpCodes.Ldnull); break;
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
			default: throw new CompilationException($"The constant of field '{field.FullName}' cannot be written as code");
		}
	}
}
