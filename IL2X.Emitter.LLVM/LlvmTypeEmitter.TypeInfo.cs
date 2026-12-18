using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

// What System.Type and System.Enum need beyond the runtime description of a type.
internal sealed partial class LlvmTypeEmitter
{
	/// <summary>il2x_type_info of il2x_runtime.h, member by member; the layout check of every program holds the runtime to it.</summary>
	private const string TypeInfoType = "{ i32, i32, i32, ptr, ptr, i32, ptr, ptr, i32, ptr, ptr }";

	/// <summary>il2x_field of il2x_runtime.h.</summary>
	private const string FieldType = "{ ptr, ptr, i32 }";

	/// <summary>
	/// What System.Type and System.Enum need beyond the runtime type description: the size of a value, the
	/// members of an enum, the GUID. Only programs that create System.Type objects carry it. The members are
	/// the ones the C emitter writes (CTypeEmitter.EmitTypeInfo). Returns the value of the info member of
	/// il2x_type.
	/// </summary>
	private string EmitTypeInfo(LlvmModule module, ResolvedType type, string name)
	{
		if (!state.UsesReflection || type.Definition == null) return "null";

		bool isEnum = type.Kind == ResolvedTypeKind.Enum;
		string? guid = null;
		bool flagsEnum = false;
		foreach (var attribute in type.Definition.CustomAttributes)
		{
			string attributeName = attribute.AttributeType.FullName;
			if (attributeName == "System.Runtime.InteropServices.GuidAttribute" && attribute.ConstructorArguments.Count == 1) guid = attribute.ConstructorArguments[0].Value as string;
			else if (attributeName == "System.FlagsAttribute") flagsEnum = true;
		}

		// the function that makes a delegate of this type from a native function, where the program looks for it
		var delegateFactory = type.NativeDelegateFactory is { IsReachable: true } factory && LlvmEmitState.HasFunction(factory) ? factory : null;
		bool hasFields = state.ListsFields && (type.Fields.Count != 0 || isEnum);

		// the function that runs the static constructor of the type, where the program runs those by reflection
		var initializer = type.TypeInitializerRunner is { IsReachable: true } runner && LlvmEmitState.HasFunction(runner) ? runner : null;
		var activator = ReflectionActivator(type);
		if (!type.IsValueType && guid == null && delegateFactory == null && !hasFields && initializer == null && activator == null) return "null";

		var globals = module.Globals;
		bool namesKept = !state.Target.StripTypeNames;

		// the fields the type declares, for programs that list them
		string fields = "null";
		int fieldCount = 0;
		if (hasFields)
		{
			var rows = new List<string>();
			if (isEnum)
			{
				// the value of an enum is its one instance field; it is not a field of the type as it is laid out
				var underlying = type.ElementType!;
				rows.Add(FieldType + " { ptr " + (namesKept ? Text(module, "value__") : "null") + ", ptr " + state.TypeInfoOrNull(module, underlying) + ", i32 1 }"); // IL2X_FIELD_PUBLIC
			}
			foreach (var field in type.Fields)
			{
				var definition = field.Definition;

				// types without a runtime description (pointers, and what the analysis did not get to) have no entry
				ResolvedType? fieldType = null;
				try
				{
					fieldType = field.FieldType;
				}
				catch (CompilationException)
				{
				}
				if (fieldType != null && (!fieldType.RequiresRuntimeType || fieldType.IsPointerLike)) fieldType = null;

				uint fieldFlags = 0;
				if (definition.IsPublic) fieldFlags |= 0x1; // IL2X_FIELD_PUBLIC
				if (definition.IsPrivate) fieldFlags |= 0x2; // IL2X_FIELD_PRIVATE
				if (definition.IsInitOnly) fieldFlags |= 0x4; // IL2X_FIELD_INITONLY
				if (definition.IsStatic) fieldFlags |= 0x8; // IL2X_FIELD_STATIC
				if (definition.IsLiteral) fieldFlags |= 0x10; // IL2X_FIELD_LITERAL

				rows.Add(FieldType + " { ptr " + (namesKept ? Text(module, field.Name) : "null") + ", ptr " + state.TypeInfoOrNull(module, fieldType) + ", i32 " + Number(fieldFlags) + " }");
			}

			fieldCount = rows.Count;
			fields = "@" + name + "__fields";
			globals.Append(fields).Append(" = internal constant [").Append(Number(fieldCount)).Append(" x ").Append(FieldType).Append("] [\n  ")
				.Append(string.Join(",\n  ", rows)).Append("\n], align 8\n");
		}

		string enumNames = "null", enumValues = "null";
		int enumCount = 0;
		if (isEnum && namesKept)
		{
			var members = type.Definition.Fields.Where(field => field.IsStatic && field.IsLiteral && field.HasConstant).ToList();
			enumCount = members.Count;
			if (enumCount != 0)
			{
				// the texts first: each one is a constant of its own
				var texts = members.Select(member => "ptr " + Text(module, member.Name)).ToList();
				enumNames = "@" + name + "__enum_names";
				enumValues = "@" + name + "__enum_values";
				globals.Append(enumNames).Append(" = internal constant [").Append(Number(enumCount)).Append(" x ptr] [").Append(string.Join(", ", texts)).Append("], align 8\n");
				globals.Append(enumValues).Append(" = internal constant [").Append(Number(enumCount)).Append(" x i64] [")
					.Append(string.Join(", ", members.Select(member => "i64 " + Number(EnumValue(member.Constant))))).Append("], align 8\n");
			}
		}

		uint enumFlags = (flagsEnum ? 0x1u : 0) | (isEnum && LlvmEmitState.IsUnsigned(type.ElementType!) ? 0x2u : 0); // IL2X_ENUM_FLAGS, IL2X_ENUM_UNSIGNED
		string guidText = guid != null ? Text(module, guid) : "null";

		var info = new StringBuilder();
		info.Append(TypeInfoType).Append(" {\n");
		info.Append("  i32 ").Append(Number(type.IsValueType ? state.Layout.SizeOf(type) : 0)).Append(", ; value size\n");
		info.Append("  i32 ").Append(Number(type.IsValueType ? state.Layout.BoxedValueOffset(type) : 0)).Append(", ; value offset\n");
		info.Append("  i32 ").Append(Number(enumCount)).Append(", ptr ").Append(enumNames).Append(", ptr ").Append(enumValues).Append(", i32 ").Append(Number(enumFlags)).Append(", ; enum members\n");
		info.Append("  ptr ").Append(guidText).Append(", ; GUID\n");
		info.Append("  ptr ").Append(delegateFactory != null ? state.Function(module, delegateFactory) : "null").Append(", ; delegate factory\n");
		info.Append("  i32 ").Append(Number(fieldCount)).Append(", ptr ").Append(fields).Append(", ; fields\n");
		info.Append("  ptr ").Append(initializer != null ? state.Function(module, initializer) : "null").Append(" ; type initializer\n");
		info.Append('}');

		// A reflectable type has the function that creates its objects behind the info (il2x_type_reflection),
		// which is the first member: the address of both is the same.
		string infoName = "@" + name + "__info";
		if (activator != null)
		{
			globals.Append(infoName).Append(" = internal constant { ").Append(TypeInfoType).Append(", ptr } {\n").Append(info).Append(",\n  ptr ")
				.Append(state.Function(module, activator)).Append(" ; activator\n}, align 8\n");
		}
		else
		{
			globals.Append(infoName).Append(" = internal constant ").Append(info).Append(", align 8\n");
		}
		return infoName;
	}

	/// <summary>The function that creates an object of a reflectable type, where the program creates objects of types it only knows at run time.</summary>
	private ResolvedMethod? ReflectionActivator(ResolvedType type)
	{
		if (!state.UsesReflection || type.Definition == null) return null;
		return type.ReflectionActivator is { IsReachable: true } activator && LlvmEmitState.HasFunction(activator) ? activator : null;
	}

	/// <summary>A text as a constant of the module that ends with a zero, in UTF-8: what the runtime reads names as.</summary>
	internal static string Text(LlvmModule module, string text)
	{
		string name = module.NewPrivateName("text");
		module.Globals.Append(name).Append(" = private unnamed_addr constant ").Append(LlvmMethodEmitter.ByteArray(Encoding.UTF8.GetBytes(text + "\0"))).Append(", align 1\n");
		return name;
	}

	/// <summary>The value of an enum member as the runtime keeps it: sign extended, or zero extended for unsigned types.</summary>
	private static long EnumValue(object constant) => constant switch
	{
		ulong value => unchecked((long)value),
		uint value => value,
		ushort value => value,
		byte value => value,
		char value => value,
		bool value => value ? 1 : 0,
		_ => Convert.ToInt64(constant, System.Globalization.CultureInfo.InvariantCulture)
	};
}
