using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Removes assignments to variables that are never read anywhere in the method: stack slots whose value
/// is dropped by the successor block, temps left over by other passes, and locals that are only written.
/// What computing an assigned value does (calls, checks that throw) is kept.
/// </summary>
public sealed class DeadStoreEliminationPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		// removing a store can leave the variables read by its value without readers, so repeat until nothing changes
		while (RemoveDeadStores(method))
		{
		}
	}

	private static bool RemoveDeadStores(IRMethod method)
	{
		// a variable can only be read through a pointer while a node taking its address exists,
		// so both plain uses and taken addresses count as reads
		var read = new HashSet<IRVariable>();
		foreach (var block in method.Blocks)
		{
			foreach (var statement in block.Statements)
			{
				// the address a whole variable is overwritten through is not a read of it
				bool skipFirst = WholeVariableStore(statement, out _, out _);
				for (int i = skipFirst ? 1 : 0; i < statement.Operands.Length; ++i) CollectReads(statement.Operands[i], read);
			}
			CollectReads(block.Terminator, read);
		}

		bool changed = false;
		foreach (var block in method.Blocks)
		{
			var statements = block.Statements;
			for (int i = 0; i < statements.Count; ++i)
			{
				IRVariable target;
				IRExpression? value;
				if (statements[i] is IRAssign assign)
				{
					target = assign.Target;
					value = assign.Value;
				}
				else if (!WholeVariableStore(statements[i], out target, out value))
				{
					continue;
				}
				if (read.Contains(target)) continue;

				if (value != null && HasEffects(value)) statements[i] = new IREvaluate(value);
				else statements.RemoveAt(i--);
				changed = true;
			}
		}
		return changed;
	}

	/// <summary>'*&amp;variable = value' and 'initobj &amp;variable' written for the type of the variable itself.</summary>
	private static bool WholeVariableStore(IRStatement statement, out IRVariable target, out IRExpression? value)
	{
		switch (statement)
		{
			case IRStoreIndirect { Address: IRVariableAddress address } store when store.ValueType == address.Variable.Type:
				target = address.Variable;
				value = store.Value;
				return true;

			case IRInitObject { Address: IRVariableAddress address } init when init.ValueType == address.Variable.Type:
				target = address.Variable;
				value = null;
				return true;
		}
		target = null!;
		value = null;
		return false;
	}

	private static void CollectReads(IRNode node, HashSet<IRVariable> read)
	{
		if (node is IRVariableRef reference) read.Add(reference.Variable);
		else if (node is IRVariableAddress address) read.Add(address.Variable);
		foreach (var operand in node.Operands) CollectReads(operand, read);
	}

	private static bool HasEffects(IRNode node)
	{
		if (((node.Effects | node.OperandCheckEffects) & (IREffects.WritesMemory | IREffects.MayThrow)) != 0) return true;
		foreach (var operand in node.Operands)
		{
			if (HasEffects(operand)) return true;
		}
		return false;
	}
}
