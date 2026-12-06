using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// 'default' of a value type is a zeroed temporary in IL, which is then copied to where the value is wanted:
///
///     initobj &amp;temp;  *address = temp          becomes          initobj address
///
/// The temporary only exists for that one copy, so the destination is zeroed directly instead. Inlined code is
/// full of this (Vector&lt;T&gt;.Zero, 'out' parameters set to default, ...), and besides being less code for every
/// C compiler it avoids a pattern that cl 19.52 (Visual Studio 2026) compiles wrongly: after inlining a function
/// several times into one caller, that compiler can lose the store of such a zeroed temporary through a pointer.
///
/// The pass also drops an initobj that directly follows another one of the same variable, which is what a local
/// of an inlined method that is zeroed on entry and then assigned 'default' looks like.
/// </summary>
public sealed class ZeroStoreForwardingPass : IOptimizationPass
{
	private sealed class Use
	{
		/// <summary>Reads of the value of the variable.</summary>
		public int Reads;

		/// <summary>The variable is written by an assignment, or its address is used for something else than zeroing it.</summary>
		public bool Escapes;
	}

	public void Run(IRMethod method, OptimizationContext context)
	{
		if (!HasZeroedVariable(method)) return;

		var uses = new Dictionary<IRVariable, Use>();
		foreach (var block in method.Blocks)
		{
			foreach (var statement in block.Statements)
			{
				if (statement is IRAssign assign) GetUse(assign.Target, uses).Escapes = true;

				// the address a whole variable is zeroed through is neither a read nor an escape
				bool skipFirst = ZeroedVariable(statement) != null;
				for (int i = skipFirst ? 1 : 0; i < statement.Operands.Length; ++i) Visit(statement.Operands[i], uses);
			}
			Visit(block.Terminator, uses);
		}

		var types = context.Types;
		foreach (var block in method.Blocks)
		{
			var statements = block.Statements;
			for (int i = 0; i < statements.Count; ++i)
			{
				var variable = ZeroedVariable(statements[i]);
				if (variable == null) continue;

				while (i + 1 < statements.Count && ZeroedVariable(statements[i + 1]) == variable) statements.RemoveAt(i + 1);
				if (i + 1 == statements.Count) continue;

				// the value of a parameter comes from the caller; everything else is only what the method makes of it
				if (variable.Kind == IRVariableKind.Parameter) continue;
				if (!uses.TryGetValue(variable, out var use) || use.Reads != 1 || use.Escapes) continue;

				// the one read of the variable is the value copied by the next statement
				IRStatement? replacement = null;
				switch (statements[i + 1])
				{
					case IRStoreIndirect { Value: IRVariableRef value } store when value.Variable == variable && store.ValueType == variable.Type:
						replacement = new IRInitObject(store.Address, store.ValueType);
						break;

					// only into variables that are accessed through their address anyway: the others are
					// values the following passes can move around, which zeroing in place would end
					case IRAssign { Value: IRVariableRef value } assign when value.Variable == variable
						&& assign.Target.IsAddressTaken && assign.Target.Type == variable.Type:
						replacement = new IRInitObject(new IRVariableAddress(assign.Target, types.GetByRefType(assign.Target.Type)), assign.Target.Type);
						break;
				}
				if (replacement == null) continue;

				statements[i + 1] = replacement;
				statements.RemoveAt(i);

				// look at the replacement next: it zeroes a variable too when it came from an assignment
				--i;
			}
		}
	}

	private static bool HasZeroedVariable(IRMethod method)
	{
		foreach (var block in method.Blocks)
		{
			foreach (var statement in block.Statements)
			{
				if (ZeroedVariable(statement) != null) return true;
			}
		}
		return false;
	}

	/// <summary>The variable of 'initobj &amp;variable' written for the type of the variable itself.</summary>
	private static IRVariable? ZeroedVariable(IRStatement statement)
	{
		return statement is IRInitObject { Address: IRVariableAddress address } init && init.ValueType == address.Variable.Type
			? address.Variable
			: null;
	}

	private static Use GetUse(IRVariable variable, Dictionary<IRVariable, Use> uses)
	{
		if (!uses.TryGetValue(variable, out var use)) uses.Add(variable, use = new Use());
		return use;
	}

	private static void Visit(IRNode node, Dictionary<IRVariable, Use> uses)
	{
		if (node is IRVariableRef reference) ++GetUse(reference.Variable, uses).Reads;
		else if (node is IRVariableAddress address) GetUse(address.Variable, uses).Escapes = true;
		foreach (var operand in node.Operands) Visit(operand, uses);
	}
}
