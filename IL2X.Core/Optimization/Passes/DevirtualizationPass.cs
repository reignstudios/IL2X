using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Turns virtual and interface calls into direct calls when the whole program has only one method the call can reach.
/// This is where auto sealing pays off: a class nothing derives from behaves as if it were declared sealed.
/// </summary>
public sealed class DevirtualizationPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		foreach (var node in method.AllNodes())
		{
			if (node is not IRCall call || call.Kind == IRCallKind.Direct) continue;

			var target = FindOnlyTarget(call.Method, call.Kind, context);
			if (target == null) continue;

			// the receiver still gets its null check; only the table lookup is removed
			call.Method = target;
			call.Kind = IRCallKind.Direct;
		}
	}

	private static ResolvedMethod? FindOnlyTarget(ResolvedMethod method, IRCallKind kind, OptimizationContext context)
	{
		var receiverType = method.DeclaringType;
		ResolvedMethod? target = null;

		// the object decides when the call runs what implements the interface for it (IDynamicInterfaceCastable)
		if (receiverType.IsInterface && context.DynamicInterfaces.Contains(receiverType)) return null;

		foreach (var type in context.ConstructedTypes)
		{
			ResolvedMethod? implementation;
			if (kind == IRCallKind.Interface)
			{
				if (!type.Implements(receiverType)) continue;
				implementation = type.FindInterfaceImplementation(method);
			}
			else if (kind == IRCallKind.GenericVirtual)
			{
				if (!type.IsAssignableTo(receiverType)) continue;
				implementation = type.FindGenericVirtualImplementation(method);
			}
			else
			{
				if (!type.IsAssignableTo(receiverType)) continue;
				implementation = type.VTable[method.VTableSlot].Implementation;
			}

			if (implementation == null || implementation.IsAbstract) return null;

			// methods of value types take the address of the value, not the boxed object the call site has
			if (implementation.DeclaringType.IsValueType) return null;

			if (target != null && target != implementation) return null;
			target = implementation;
		}

		return target;
	}
}
