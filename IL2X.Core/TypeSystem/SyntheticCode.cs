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
