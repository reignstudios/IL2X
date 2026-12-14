using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// What the parts of the compiler that generate code as IL share (native interop, object creation by type).
///
/// Generated types are not part of any module: they only exist as definitions the type system resolves like
/// loaded ones. Generated methods are static methods of such types; a method only has to be told apart from
/// the other methods of its type, which its row id does.
/// </summary>
internal static class SyntheticCode
{
	/// <summary>A static method with an empty body. Row ids of real methods are far below the ones callers start with.</summary>
	public static MethodDefinition CreateStaticMethod(string name, TypeReference returnType, ref uint nextRowId)
	{
		var method = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig, returnType)
		{
			MetadataToken = new MetadataToken(TokenType.Method, nextRowId++)
		};

		// locals are set before they are read, also when zeroing the stack is switched off
		method.Body = new MethodBody(method) { InitLocals = false };
		return method;
	}

	public static VariableDefinition Local(ILProcessor il, TypeReference type)
	{
		var local = new VariableDefinition(type);
		il.Body.Variables.Add(local);
		return local;
	}

	/// <summary>The type as generated IL names it, with the type arguments it was resolved with.</summary>
	public static TypeReference Reference(ResolvedType type)
	{
		if (type.Definition is { } definition)
		{
			if (type.GenericArguments.Count == 0) return definition;
			var instance = new GenericInstanceType(definition);
			foreach (var argument in type.GenericArguments) instance.GenericArguments.Add(Reference(argument));
			return instance;
		}

		return type.Kind switch
		{
			ResolvedTypeKind.Array => type.IsMultiDimArray ? new ArrayType(Reference(type.ElementType!), type.ArrayRank) : new ArrayType(Reference(type.ElementType!)),
			ResolvedTypeKind.Pointer => new PointerType(Reference(type.ElementType!)),
			ResolvedTypeKind.ByRef => new ByReferenceType(Reference(type.ElementType!)),
			_ => throw new CompilationException($"Generated code cannot name the type '{type.FullName}'")
		};
	}

	/// <summary>The field as generated IL names it: a field of the type its declaring type was resolved to.</summary>
	public static FieldReference Reference(ResolvedField field)
	{
		var definition = field.Definition;
		return field.DeclaringType.GenericArguments.Count == 0 ? definition : new FieldReference(definition.Name, definition.FieldType, Reference(field.DeclaringType));
	}

	/// <summary>
	/// The method as generated IL names it: a method of the type its declaring type was resolved to, and for
	/// an instantiation of a generic method with the type arguments it was resolved with.
	/// </summary>
	public static MethodReference Reference(ResolvedMethod method)
	{
		var definition = method.Definition;
		MethodReference reference = definition;
		if (method.DeclaringType.GenericArguments.Count != 0)
		{
			reference = new MethodReference(definition.Name, definition.ReturnType, Reference(method.DeclaringType))
			{
				HasThis = definition.HasThis,
				ExplicitThis = definition.ExplicitThis,
				CallingConvention = definition.CallingConvention
			};
			foreach (var parameter in definition.Parameters) reference.Parameters.Add(new ParameterDefinition(parameter.ParameterType));
			foreach (var parameter in definition.GenericParameters) reference.GenericParameters.Add(new GenericParameter(parameter.Name, reference));
		}
		if (method.GenericArguments.Count == 0) return reference;

		var instance = new GenericInstanceMethod(reference);
		foreach (var argument in method.GenericArguments) instance.GenericArguments.Add(Reference(argument));
		return instance;
	}

	/// <summary>Cecil only computes instruction offsets when it writes a module; the IR builder identifies blocks by them.</summary>
	public static void Finish(MethodDefinition method)
	{
		int offset = 0;
		foreach (var instruction in method.Body.Instructions)
		{
			instruction.Offset = offset;
			offset += instruction.GetSize();
		}
	}
}
