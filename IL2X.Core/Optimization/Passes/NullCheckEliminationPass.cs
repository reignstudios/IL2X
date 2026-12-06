using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Removes null checks on references that cannot be null: 'this', fresh allocations, string literals,
/// and variables that already passed a null check earlier in the same block.
/// </summary>
public sealed class NullCheckEliminationPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		var neverNull = new HashSet<IRVariable>();

		// 'this' of a class method is never null unless the method assigns it (callers check before calling)
		if (!method.Method.IsStatic && method.Parameters.Count != 0)
		{
			var self = method.Parameters[0];
			bool assigned = method.AllNodes().Any(node => node is IRAssign assign && assign.Target == self);
			if (self.Type.IsObjectReference && !self.IsAddressTaken && !assigned) neverNull.Add(self);
		}

		var checkedInBlock = new HashSet<IRVariable>();
		foreach (var block in method.Blocks)
		{
			checkedInBlock.Clear();
			var statements = block.Statements;
			for (int i = 0; i < statements.Count; ++i)
			{
				var statement = statements[i];
				Visit(statement, neverNull, checkedInBlock);

				if (statement is IRAssign assign)
				{
					var target = assign.Target;
					bool valueIsNonNull = IsNonNull(assign.Value, neverNull, checkedInBlock);
					checkedInBlock.Remove(target);

					if (!valueIsNonNull || target.IsAddressTaken) continue;

					// temps are assigned once, so the fact holds everywhere; other variables only until reassigned
					if (target.Kind == IRVariableKind.Temp) neverNull.Add(target);
					else checkedInBlock.Add(target);
				}
				else if (statement is IRNullCheck check)
				{
					// the receiver check of an inlined call
					if (IsNonNull(check.Reference, neverNull, checkedInBlock)) statements.RemoveAt(i--);
					else if (check.Reference is IRVariableRef { Variable.IsAddressTaken: false } reference) checkedInBlock.Add(reference.Variable);
				}
				else if (statement is IRInitObject { Address: IRVariableAddress cleared })
				{
					// zeroed in place
					checkedInBlock.Remove(cleared.Variable);
				}
			}
			Visit(block.Terminator, neverNull, checkedInBlock);
		}
	}

	private static bool IsNonNull(IRExpression expression, HashSet<IRVariable> neverNull, HashSet<IRVariable> checkedInBlock)
	{
		return expression switch
		{
			IRConstString or IRAllocateObject or IRNewArray or IRNewMultiDimArray or IRBox => true,
			IRVariableRef reference => neverNull.Contains(reference.Variable) || checkedInBlock.Contains(reference.Variable),
			_ => false
		};
	}

	/// <summary>Visits operands before the node itself, which is the order checks happen in.</summary>
	private static void Visit(IRNode node, HashSet<IRVariable> neverNull, HashSet<IRVariable> checkedInBlock)
	{
		foreach (var operand in node.Operands) Visit(operand, neverNull, checkedInBlock);

		bool hasCheck = node switch
		{
			IRLoadField load => load.NullCheck,
			IRFieldAddress address => address.NullCheck,
			IRStoreField store => store.NullCheck,
			IRLoadElement load => load.NullCheck,
			IRElementAddress address => address.NullCheck,
			IRStoreElement store => store.NullCheck,
			IRMultiDimElementAddress address => address.NullCheck,
			IRArrayLength length => length.NullCheck,
			IRCall call => call.NullCheck,
			_ => false
		};
		if (!hasCheck) return;

		var receiver = node.Operands[0];
		if (IsNonNull(receiver, neverNull, checkedInBlock))
		{
			switch (node)
			{
				case IRLoadField load: load.NullCheck = false; break;
				case IRFieldAddress address: address.NullCheck = false; break;
				case IRStoreField store: store.NullCheck = false; break;
				case IRLoadElement load: load.NullCheck = false; break;
				case IRElementAddress address: address.NullCheck = false; break;
				case IRStoreElement store: store.NullCheck = false; break;
				case IRMultiDimElementAddress address: address.NullCheck = false; break;
				case IRArrayLength length: length.NullCheck = false; break;
				case IRCall call: call.NullCheck = false; break;
			}
		}
		else if (receiver is IRVariableRef { Variable.IsAddressTaken: false } reference)
		{
			// the check passed if execution continues, so later checks of the same variable are redundant
			checkedInBlock.Add(reference.Variable);
		}
	}
}
