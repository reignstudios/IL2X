using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Lowering stores every evaluation stack value in its own temp. This pass folds those temps back into the
/// expressions that use them, propagates constants and drops temps nobody reads.
///
/// A value may only move when nothing observable changes. Emitters are free to evaluate the operands of an
/// expression in any order (C leaves the order unspecified), so a value is folded into an expression only when
/// it commutes with every other operand it could be reordered with:
///  - something that writes memory never moves across anything that reads, writes or can throw
///  - two things that can throw are never reordered, because which exception is thrown would change
/// </summary>
public sealed class ExpressionFoldingPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		foreach (var block in method.Blocks) PropagateConstants(block);

		// counted after propagation, which changes how often temps are used
		var useCounts = new Dictionary<IRVariable, int>();
		foreach (var node in method.AllNodes())
		{
			if (node is IRVariableRef { Variable.Kind: IRVariableKind.Temp } reference)
			{
				useCounts[reference.Variable] = useCounts.GetValueOrDefault(reference.Variable) + 1;
			}
		}

		foreach (var block in method.Blocks)
		{
			FoldSingleUseTemps(block, useCounts, context.Options.PreciseGcBaselineRooting);
			RemoveUnusedTemps(block);
		}
	}

	private static bool IsGcRef(ResolvedType type) =>
		type.IsObjectReference || type.Kind == ResolvedTypeKind.ByRef;

	// ---- constants and copies ----

	/// <summary>A value that is the same wherever and however often it is evaluated.</summary>
	private static bool IsConstant(IRExpression expression)
	{
		return expression is IRConstInt or IRConstFloat or IRConstNull or IRConstString
			or IRFunctionPointer or IRStaticFieldAddress or IRVariableAddress;
	}

	/// <summary>Another temp that cannot change behind our back: temps are assigned once, before they are used.</summary>
	private static bool IsTempCopy(IRExpression expression)
	{
		return expression is IRVariableRef { Variable: { Kind: IRVariableKind.Temp, IsAddressTaken: false, IsPinned: false } };
	}

	/// <summary>Uses of temps that only hold a constant or a copy of another temp are replaced by that value.</summary>
	private static void PropagateConstants(IRBlock block)
	{
		Dictionary<IRVariable, IRExpression>? constants = null;

		for (int i = 0; i < block.Statements.Count; ++i)
		{
			var statement = block.Statements[i];
			if (constants != null) ReplaceConstants(statement, constants);

			if (statement is IRAssign { Target: { Kind: IRVariableKind.Temp, IsAddressTaken: false, IsPinned: false } } assign
				&& (IsConstant(assign.Value) || IsTempCopy(assign.Value)) && assign.Value.Type == assign.Target.Type)
			{
				(constants ??= []).Add(assign.Target, assign.Value);
				block.Statements.RemoveAt(i--);
			}
		}

		if (constants != null) ReplaceConstants(block.Terminator, constants);
	}

	private static void ReplaceConstants(IRNode node, Dictionary<IRVariable, IRExpression> constants)
	{
		for (int i = 0; i < node.Operands.Length; ++i)
		{
			var operand = node.Operands[i];
			if (operand is IRVariableRef reference && constants.TryGetValue(reference.Variable, out var constant))
			{
				node.Operands[i] = constant is IRVariableRef copied ? new IRVariableRef(copied.Variable) : constant;
			}
			else
			{
				ReplaceConstants(operand, constants);
			}
		}
	}

	// ---- single use temps ----

	private static void FoldSingleUseTemps(IRBlock block, Dictionary<IRVariable, int> useCounts, bool preciseGcBaselineRooting)
	{
		var statements = block.Statements;

		// index statements.Count stands for the terminator
		for (int i = 0; i <= statements.Count; ++i)
		{
			IRNode user = i < statements.Count ? statements[i] : block.Terminator;

			// A call into native code stays a statement of its own with operands that are already computed:
			// the thread is outside compiled code from right before the call to right after it.
			if (IsNativeCall(user)) continue;

			while (true)
			{
				// look back for the temp definition closest to the user, stepping over plain stack slot stores
				int definitionIndex = i - 1;
				while (definitionIndex >= 0 && IsPlainSlotStore(statements[definitionIndex])) --definitionIndex;
				if (definitionIndex < 0) break;

				if (statements[definitionIndex] is not IRAssign { Target: { Kind: IRVariableKind.Temp, IsAddressTaken: false, IsPinned: false } } definition) break;
				if (useCounts.GetValueOrDefault(definition.Target) != 1) break;
				if (IsNativeCall(definition)) break;
				// PortableGC baseline: leave every managed ref/byref in its own temp so the emitter can root it.
				if (preciseGcBaselineRooting && IsGcRef(definition.Target.Type)) break;
				if (!CanStepOverSlotStores(definition.Value, statements, definitionIndex + 1, i)) break;
				if (!TryFold(user, definition.Target, definition.Value)) break;

				statements.RemoveAt(definitionIndex);
				--i;
			}
		}
	}

	/// <summary>The statement is a call with <see cref="IRCallIndirect.GcTransition"/>, with or without a result.</summary>
	private static bool IsNativeCall(IRNode statement)
	{
		return statement is IRAssign { Value: IRCallIndirect { GcTransition: true } }
			or IREvaluate { Expression: IRCallIndirect { GcTransition: true } };
	}

	/// <summary>'slot = temp' or 'slot = constant': has no effect other than setting the slot.</summary>
	private static bool IsPlainSlotStore(IRStatement statement)
	{
		// variables whose address is taken (such as parameters and locals of inlined methods) can be
		// read and written through pointers by whatever is moved across the store
		return statement is IRAssign { Target: { Kind: IRVariableKind.StackSlot, IsAddressTaken: false, IsPinned: false } } assign
			&& (IsConstant(assign.Value) || IsTempCopy(assign.Value));
	}

	/// <summary>The value does not read any of the slots stored between its definition and its user.</summary>
	private static bool CanStepOverSlotStores(IRExpression value, List<IRStatement> statements, int start, int end)
	{
		for (int i = start; i < end; ++i)
		{
			var slot = ((IRAssign)statements[i]).Target;
			foreach (var node in value.SelfAndDescendants())
			{
				if (node is IRVariableRef reference && reference.Variable == slot) return false;
			}
		}
		return true;
	}

	/// <summary>Replaces the single use of the temp inside the user by the value when that is safe.</summary>
	private static bool TryFold(IRNode user, IRVariable temp, IRExpression value)
	{
		var path = new List<(IRNode Node, int Index)>();
		if (!FindUse(user, temp, path)) return false;

		// path runs from the node holding the use up to the user
		var (parent, parentIndex) = path[0];
		if (parent.RequiresSimpleOperand(parentIndex) && !value.IsSimple) return false;

		// stack memory can only be allocated by a statement of its own, not in the middle of an expression
		if (value is IRLocalAlloc && !(path.Count == 1 && user is IRAssign)) return false;

		var valueEffects = TotalEffects(value);
		if (valueEffects != IREffects.None)
		{
			foreach (var (ancestor, index) in path)
			{
				if (!Commutes(valueEffects, ancestor.OperandCheckEffects)) return false;

				for (int i = 0; i < ancestor.Operands.Length; ++i)
				{
					if (i != index && !Commutes(valueEffects, TotalEffects(ancestor.Operands[i]))) return false;
				}
			}
		}

		parent.Operands[parentIndex] = value;
		return true;
	}

	private static bool FindUse(IRNode node, IRVariable temp, List<(IRNode Node, int Index)> path)
	{
		for (int i = 0; i < node.Operands.Length; ++i)
		{
			var operand = node.Operands[i];
			if ((operand is IRVariableRef reference && reference.Variable == temp) || FindUse(operand, temp, path))
			{
				path.Add((node, i));
				return true;
			}
		}
		return false;
	}

	private static IREffects TotalEffects(IRNode node)
	{
		var effects = node.Effects | node.OperandCheckEffects;
		foreach (var operand in node.Operands) effects |= TotalEffects(operand);
		return effects;
	}

	private static bool Commutes(IREffects first, IREffects second)
	{
		if ((first & IREffects.WritesMemory) != 0 && second != IREffects.None) return false;
		if ((second & IREffects.WritesMemory) != 0 && first != IREffects.None) return false;
		if ((first & IREffects.MayThrow) != 0 && (second & IREffects.MayThrow) != 0) return false;
		return true;
	}

	// ---- unused temps ----

	private static void RemoveUnusedTemps(IRBlock block)
	{
		// temps are only read inside the block that assigns them
		var used = new HashSet<IRVariable>();
		foreach (var statement in block.Statements) CollectTemps(statement, used);
		CollectTemps(block.Terminator, used);

		for (int i = 0; i < block.Statements.Count; ++i)
		{
			if (block.Statements[i] is not IRAssign { Target.Kind: IRVariableKind.Temp } assign) continue;
			if (used.Contains(assign.Target) || assign.Target.IsAddressTaken || assign.Target.IsPinned) continue;

			// the value is not needed, but what computing it does (calls, checks that throw) still is
			var effects = TotalEffects(assign.Value);
			if ((effects & (IREffects.WritesMemory | IREffects.MayThrow)) != 0) block.Statements[i] = new IREvaluate(assign.Value);
			else block.Statements.RemoveAt(i--);
		}
	}

	private static void CollectTemps(IRNode node, HashSet<IRVariable> used)
	{
		foreach (var operand in node.Operands)
		{
			if (operand is IRVariableRef { Variable.Kind: IRVariableKind.Temp } reference) used.Add(reference.Variable);
			else CollectTemps(operand, used);
		}
	}
}
