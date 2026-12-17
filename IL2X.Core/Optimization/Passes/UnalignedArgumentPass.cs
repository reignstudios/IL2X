using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// For targets that read and write values at aligned addresses only (<see cref="OptimizationDescription.NeedsAlignedAddresses"/>).
/// A method that takes a reference ('ref', 'out', 'in', or the 'this' of a struct) is compiled for an aligned
/// one. Where a call passes the address of a field that lies unaligned in its struct
/// (<see cref="IRUnalignedAddresses"/>), the method gets the address of a copy instead:
///
///   copy = *address; call(&amp;copy); *address = copy;
///
/// Inside the calling method the two accesses are made to work at any address by the emitter.
///
/// Deviations from .NET that come with the copy: the field has its new value when the call returns, not
/// while it runs; it keeps its old value when the call throws; and an Interlocked method no longer changes
/// it in one step. Methods that work with the address as such get it unchanged
/// (<see cref="IRUnalignedAddresses.KeepsAddresses"/>).
///
/// Runs on every method right after lowering, where every call is still a statement of its own, so it does
/// not depend on what is inlined later.
/// </summary>
public sealed class UnalignedArgumentPass : IOptimizationPass
{
	private const string readOnlyAttributeName = "System.Runtime.CompilerServices.IsReadOnlyAttribute";
	private const string requiresLocationAttributeName = "System.Runtime.CompilerServices.RequiresLocationAttribute";

	public void Run(IRMethod method, OptimizationContext context)
	{
		var unaligned = IRUnalignedAddresses.Find(method);
		if (unaligned == null) return;

		foreach (var block in method.Blocks)
		{
			var statements = block.Statements;
			for (int i = 0; i < statements.Count; ++i)
			{
				IRExpression? call = statements[i] switch
				{
					IRAssign assign => assign.Value,
					IREvaluate evaluate => evaluate.Expression,
					_ => null
				};
				bool takesCopies = call switch
				{
					IRCall direct => !IRUnalignedAddresses.KeepsAddresses(direct.Method),
					IRCallIndirect indirect => indirect.Type.Kind is not (ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer),
					_ => false
				};
				if (!takesCopies) continue;

				List<IRStatement>? copiesBack = null;
				int argumentCount = call is IRCallIndirect ? call!.Operands.Length - 1 : call!.Operands.Length;
				for (int index = 0; index != argumentCount; ++index)
				{
					var pointee = Pointee(call, index, out bool readOnly);
					if (pointee == null || !IRUnalignedAddresses.NeedsAlignment(pointee) || !unaligned.Contains(call.Operands[index])) continue;

					// the address is used up to three times: it has to be a value that cannot change in between
					var address = call.Operands[index];
					if (address is not IRVariableRef { Variable.Kind: IRVariableKind.Temp })
					{
						var temp = method.NewTemp(address.Type.StackType);
						statements.Insert(i++, new IRAssign(temp, address));
						address = new IRVariableRef(temp);
					}
					var addressVariable = ((IRVariableRef)address).Variable;

					var copy = method.NewStackSlot(pointee);
					copy.IsAddressTaken = true;
					statements.Insert(i++, new IRAssign(copy, new IRLoadIndirect(new IRVariableRef(addressVariable), pointee)));
					call.Operands[index] = new IRVariableAddress(copy, context.Types.GetByRefType(pointee));
					if (!readOnly) (copiesBack ??= []).Add(new IRStoreIndirect(new IRVariableRef(addressVariable), new IRVariableRef(copy), pointee));
				}

				if (copiesBack != null)
				{
					statements.InsertRange(i + 1, copiesBack);
					i += copiesBack.Count;
				}
			}
		}
	}

	/// <summary>The type a reference parameter of the called method refers to, or null when the parameter is not a reference.</summary>
	private static ResolvedType? Pointee(IRExpression call, int index, out bool readOnly)
	{
		readOnly = false;
		if (call is IRCallIndirect indirect)
		{
			var type = index < indirect.ParameterTypes.Count ? indirect.ParameterTypes[index] : null;
			return type is { Kind: ResolvedTypeKind.ByRef } ? type.ElementType : null;
		}

		var method = ((IRCall)call).Method;
		if (!method.IsStatic && index == 0)
		{
			if (!method.DeclaringType.IsValueType) return null;
			// a method of a readonly struct, or one declared readonly, does not change the struct; a constructor fills it
			readOnly = !method.Definition.IsConstructor
				&& (HasAttribute(method.Definition, readOnlyAttributeName) || HasAttribute(method.DeclaringType.Definition, readOnlyAttributeName));
			return method.DeclaringType;
		}

		int parameterIndex = method.IsStatic ? index : index - 1;
		if (parameterIndex >= method.ParameterTypes.Count || method.ParameterTypes[parameterIndex].Kind != ResolvedTypeKind.ByRef) return null;

		// 'in' and 'ref readonly' parameters: nothing to write back
		if (parameterIndex < method.Definition.Parameters.Count)
		{
			var parameter = method.Definition.Parameters[parameterIndex];
			readOnly = HasAttribute(parameter, readOnlyAttributeName) || HasAttribute(parameter, requiresLocationAttributeName);
		}
		return method.ParameterTypes[parameterIndex].ElementType;
	}

	private static bool HasAttribute(Mono.Cecil.ICustomAttributeProvider? provider, string name)
	{
		if (provider is not { HasCustomAttributes: true }) return false;
		foreach (var attribute in provider.CustomAttributes)
		{
			if (attribute.AttributeType.FullName == name) return true;
		}
		return false;
	}
}
