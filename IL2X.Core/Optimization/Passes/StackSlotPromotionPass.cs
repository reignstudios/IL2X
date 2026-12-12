using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Turns stack slots that do not carry a value between blocks after all into temps: slots that are assigned
/// once and only read later in the same block. That is what the parameters and the result of an inlined call
/// are once the blocks of the copy were merged into the calling block, and as temps they can be folded into
/// the expressions that use them.
/// </summary>
public sealed class StackSlotPromotionPass : IOptimizationPass
{
	private sealed class SlotUse
	{
		public IRBlock? Block;
		public int AssignmentIndex;
		public bool Promotable = true;
	}

	public void Run(IRMethod method, OptimizationContext context)
	{
		if (method.StackSlots.Count == 0) return;

		var uses = new Dictionary<IRVariable, SlotUse>();
		foreach (var block in method.Blocks)
		{
			var statements = block.Statements;
			for (int i = 0; i < statements.Count; ++i)
			{
				foreach (var operand in statements[i].Operands) VisitReads(operand, block, uses);

				if (statements[i] is IRAssign { Target.Kind: IRVariableKind.StackSlot } assign)
				{
					var use = GetUse(assign.Target, uses);
					if (use.Block != null) use.Promotable = false;
					use.Block = block;
					use.AssignmentIndex = i;
				}
			}
			VisitReads(block.Terminator, block, uses);
		}

		Dictionary<IRBlock, IRCloneMap>? maps = null;
		foreach (var (slot, use) in uses)
		{
			// Pinned locals must keep IsPinned through emission (live until overwritten). Promoting to a
			// fresh temp would drop that flag and let live-slots clear the interior root mid-fixed.
			if (!use.Promotable || use.Block == null || slot.IsAddressTaken || slot.IsPinned) continue;

			maps ??= [];
			if (!maps.TryGetValue(use.Block, out var map)) maps.Add(use.Block, map = new IRCloneMap());
			var temp = method.NewTemp(slot.Type);
			temp.IsPinned = slot.IsPinned;
			temp.IsAddressTaken = slot.IsAddressTaken;
			map.Variables.Add(slot, temp);
		}
		if (maps == null) return;

		foreach (var (block, map) in maps)
		{
			foreach (var statement in block.Statements) statement.Rewrite(map);
			block.Terminator.Rewrite(map);
		}
	}

	private static SlotUse GetUse(IRVariable slot, Dictionary<IRVariable, SlotUse> uses)
	{
		if (!uses.TryGetValue(slot, out var use)) uses.Add(slot, use = new SlotUse());
		return use;
	}

	/// <summary>A read is fine when the one assignment of the slot comes earlier in the same block.</summary>
	private static void VisitReads(IRNode node, IRBlock block, Dictionary<IRVariable, SlotUse> uses)
	{
		switch (node)
		{
			case IRVariableRef { Variable.Kind: IRVariableKind.StackSlot } reference:
			{
				var use = GetUse(reference.Variable, uses);
				if (use.Block != block) use.Promotable = false;
				break;
			}

			// the slot is written or read through its address
			case IRVariableAddress { Variable.Kind: IRVariableKind.StackSlot } address:
				GetUse(address.Variable, uses).Promotable = false;
				break;
		}
		foreach (var operand in node.Operands) VisitReads(operand, block, uses);
	}
}
