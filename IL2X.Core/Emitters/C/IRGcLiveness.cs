using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// Bitset-free liveness of selected variables over an <see cref="IRMethod"/> CFG.
/// Used by PortableGC to clear shadow-stack slots once a root is dead (live-slots-only).
///
/// Exception and leave edges are modelled conservatively: a root read in a catch, filter, fault or
/// finally (or only after a try via leave/longjmp) stays live for the whole try region, because any
/// call in the try may throw and collect.
/// </summary>
internal sealed class IRGcLiveness
{
	private readonly HashSet<IRVariable> tracked;
	private readonly Dictionary<IRBlock, HashSet<IRVariable>> liveIn = [];
	private readonly Dictionary<IRBlock, HashSet<IRVariable>> liveOut = [];
	private readonly Dictionary<IRStatement, HashSet<IRVariable>> liveOutAfter = [];
	private readonly Dictionary<IRBlock, List<IRBlock>> livenessSuccessors = [];

	private IRGcLiveness(HashSet<IRVariable> tracked)
	{
		this.tracked = tracked;
	}

	public static IRGcLiveness? Analyze(IRMethod body, IEnumerable<IRVariable> trackedVariables)
	{
		var tracked = new HashSet<IRVariable>(trackedVariables);
		if (tracked.Count == 0) return null;
		var analysis = new IRGcLiveness(tracked);
		analysis.Run(body);
		return analysis;
	}

	public IReadOnlyCollection<IRVariable> LiveIn(IRBlock block) => liveIn[block];
	public IReadOnlyCollection<IRVariable> LiveOut(IRBlock block) => liveOut[block];

	/// <summary>Variables that must stay rooted after <paramref name="statement"/> (until a later kill).</summary>
	public IReadOnlyCollection<IRVariable> LiveAfter(IRStatement statement) =>
		liveOutAfter.TryGetValue(statement, out var set) ? set : [];

	/// <summary>Variables live after evaluating the terminator's uses (i.e. block live-out).</summary>
	public IReadOnlyCollection<IRVariable> LiveAfterTerminator(IRBlock block) => liveOut[block];

	private void Run(IRMethod body)
	{
		BuildLivenessSuccessors(body);

		var use = new Dictionary<IRBlock, HashSet<IRVariable>>();
		var def = new Dictionary<IRBlock, HashSet<IRVariable>>();
		foreach (var block in body.Blocks)
		{
			var blockUse = new HashSet<IRVariable>();
			var blockDef = new HashSet<IRVariable>();
			foreach (var statement in block.Statements)
				Accumulate(statement, blockUse, blockDef);
			AccumulateNode(block.Terminator, blockUse, blockDef);
			use[block] = blockUse;
			def[block] = blockDef;
			liveIn[block] = [];
			liveOut[block] = [];
		}

		var entry = body.Blocks[0];
		foreach (var parameter in body.Parameters)
		{
			if (tracked.Contains(parameter)) def[entry].Add(parameter);
		}

		// Roots used only in handlers must stay live across the whole try (any call may throw).
		var handlerUsesByRegion = new Dictionary<IRProtectedRegion, HashSet<IRVariable>>();
		foreach (var region in body.Regions)
		{
			var handlerUses = new HashSet<IRVariable>();
			foreach (var handler in region.Handlers)
				CollectUsesInHandler(body, handler, handlerUses);
			handlerUsesByRegion[region] = handlerUses;
		}

		bool changed;
		do
		{
			changed = false;
			for (int i = body.Blocks.Count - 1; i >= 0; --i)
			{
				var block = body.Blocks[i];
				var newOut = new HashSet<IRVariable>();
				foreach (var successor in livenessSuccessors[block])
					newOut.UnionWith(liveIn[successor]);

				if (block.Region != null && block.Handler == null)
				{
					for (var region = block.Region; region != null; region = region.Parent)
						newOut.UnionWith(handlerUsesByRegion[region]);
				}

				var newIn = new HashSet<IRVariable>(use[block]);
				foreach (var variable in newOut)
				{
					if (!def[block].Contains(variable)) newIn.Add(variable);
				}

				if (!newOut.SetEquals(liveOut[block]) || !newIn.SetEquals(liveIn[block]))
				{
					liveOut[block] = newOut;
					liveIn[block] = newIn;
					changed = true;
				}
			}
		}
		while (changed);

		foreach (var block in body.Blocks)
		{
			var live = new HashSet<IRVariable>(liveOut[block]);
			AccumulateNodeReverseKill(block.Terminator, live);

			for (int i = block.Statements.Count - 1; i >= 0; --i)
			{
				var statement = block.Statements[i];
				liveOutAfter[statement] = new HashSet<IRVariable>(live);
				AccumulateStatementReverse(statement, live);
				if (block.Region != null && block.Handler == null)
				{
					for (var region = block.Region; region != null; region = region.Parent)
						live.UnionWith(handlerUsesByRegion[region]);
				}
			}
		}
	}

	private void BuildLivenessSuccessors(IRMethod body)
	{
		foreach (var block in body.Blocks)
		{
			var successors = new HashSet<IRBlock>();
			foreach (var successor in block.Terminator.Successors)
				successors.Add(successor);

			foreach (var region in ExceptionRegionsFrom(block))
			{
				foreach (var handler in region.Handlers)
				{
					successors.Add(handler.Entry);
					if (handler.Filter != null) successors.Add(handler.Filter);
				}
			}

			if (block.Terminator is IRLeave leave)
			{
				foreach (var finallyEntry in FinallyEntriesOnLeave(block, leave.Target))
					successors.Add(finallyEntry);
			}

			if (block.Terminator is IREndFinally endFinally)
			{
				foreach (var target in LeaveTargetsThroughFinally(body, endFinally.Handler.Region))
					successors.Add(target);
			}

			livenessSuccessors[block] = successors.ToList();
		}
	}

	private static IEnumerable<IRProtectedRegion> ExceptionRegionsFrom(IRBlock block)
	{
		if (block.Region == null) yield break;
		if (block.Handler == null)
		{
			for (var region = block.Region; region != null; region = region.Parent)
				yield return region;
		}
		else
		{
			for (var region = block.Region.Parent; region != null; region = region.Parent)
				yield return region;
		}
	}

	private static IEnumerable<IRBlock> FinallyEntriesOnLeave(IRBlock from, IRBlock to)
	{
		var region = from.Region;
		var handler = from.Handler;
		while (region != null && !IsInside(to, region, handler))
		{
			if (handler == null && region.Kind == IRRegionKind.Finally && region.Handlers.Count != 0)
				yield return region.Handlers[0].Entry;
			handler = region.ParentHandler;
			region = region.Parent;
		}
	}

	private static IEnumerable<IRBlock> LeaveTargetsThroughFinally(IRMethod body, IRProtectedRegion finallyRegion)
	{
		var seen = new HashSet<IRBlock>();
		foreach (var block in body.Blocks)
		{
			if (block.Terminator is not IRLeave leave) continue;
			foreach (var entry in FinallyEntriesOnLeave(block, leave.Target))
			{
				if (entry.Region == finallyRegion && seen.Add(leave.Target))
					yield return leave.Target;
			}
		}
	}

	private static bool IsInside(IRBlock block, IRProtectedRegion region, IRHandler? handler)
	{
		if (block.Region != region) return false;
		return handler == null ? block.Handler == null : block.Handler == handler;
	}

	private void CollectUsesInHandler(IRMethod body, IRHandler handler, HashSet<IRVariable> handlerUses)
	{
		foreach (var block in body.Blocks)
		{
			if (block.Handler != handler) continue;
			foreach (var statement in block.Statements) AccumulateUses(statement, handlerUses);
			AccumulateUses(block.Terminator, handlerUses);
		}
		if (handler.Filter != null)
		{
			foreach (var statement in handler.Filter.Statements) AccumulateUses(statement, handlerUses);
			AccumulateUses(handler.Filter.Terminator, handlerUses);
		}
	}

	private void Accumulate(IRStatement statement, HashSet<IRVariable> blockUse, HashSet<IRVariable> blockDef)
	{
		var localUse = new HashSet<IRVariable>();
		var localDef = new HashSet<IRVariable>();
		AccumulateStatement(statement, localUse, localDef);
		foreach (var variable in localUse)
		{
			if (!blockDef.Contains(variable)) blockUse.Add(variable);
		}
		blockDef.UnionWith(localDef);
	}

	private void AccumulateNode(IRNode node, HashSet<IRVariable> blockUse, HashSet<IRVariable> blockDef)
	{
		var localUse = new HashSet<IRVariable>();
		AccumulateUses(node, localUse);
		foreach (var variable in localUse)
		{
			if (!blockDef.Contains(variable)) blockUse.Add(variable);
		}
	}

	private void AccumulateStatement(IRStatement statement, HashSet<IRVariable> useSet, HashSet<IRVariable> defSet)
	{
		switch (statement)
		{
			case IRAssign assign:
				AccumulateUses(assign.Value, useSet);
				if (tracked.Contains(assign.Target))
				{
					defSet.Add(assign.Target);
					// Pinned locals (C# fixed): the store that ends the pin "uses" the prior value for GC
					// purposes, so the object/interior stays live from each store until the next one
					// even when the local is never read again. Raw char*/byte* from conv.u are not roots.
					if (assign.Target.IsPinned) useSet.Add(assign.Target);
				}
				break;
			case IRInitObject init:
				AccumulateUses(init.Address, useSet);
				if (init.Address is IRVariableAddress address && tracked.Contains(address.Variable))
				{
					defSet.Add(address.Variable);
					if (address.Variable.IsPinned) useSet.Add(address.Variable);
				}
				break;
			default:
				AccumulateUses(statement, useSet);
				break;
		}
	}

	private void AccumulateStatementReverse(IRStatement statement, HashSet<IRVariable> live)
	{
		var useSet = new HashSet<IRVariable>();
		var defSet = new HashSet<IRVariable>();
		AccumulateStatement(statement, useSet, defSet);
		live.ExceptWith(defSet);
		live.UnionWith(useSet);
	}

	private void AccumulateNodeReverseKill(IRNode node, HashSet<IRVariable> live)
	{
		var useSet = new HashSet<IRVariable>();
		AccumulateUses(node, useSet);
		live.UnionWith(useSet);
	}

	private void AccumulateUses(IRNode node, HashSet<IRVariable> useSet)
	{
		foreach (var descendant in node.SelfAndDescendants())
		{
			switch (descendant)
			{
				case IRVariableRef reference when tracked.Contains(reference.Variable):
					useSet.Add(reference.Variable);
					break;
				case IRVariableAddress address when tracked.Contains(address.Variable):
					useSet.Add(address.Variable);
					break;
			}
		}
	}
}
