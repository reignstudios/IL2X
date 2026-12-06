using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Simplifies the block graph: jumps to blocks that do nothing but jump on are redirected to the final target,
/// blocks that can no longer be reached are removed together with protected regions that became empty,
/// and a block that is only entered by the jump at the end of one other block becomes part of that block.
/// </summary>
public sealed class BlockCleanupPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		if (method.Blocks.Count == 0) return;

		ThreadJumps(method);
		RemoveUnreachable(method);
		MergeBlocks(method);
	}

	/// <summary>
	/// Joins straight line code that is spread over several blocks, which is what inlined calls leave behind.
	/// Expressions are only folded inside a block, so this is what lets inlined code turn into expressions again.
	/// </summary>
	private static void MergeBlocks(IRMethod method)
	{
		var blocks = method.Blocks;
		var predecessors = new Dictionary<IRBlock, int>();
		foreach (var block in blocks)
		{
			foreach (var successor in block.Terminator.Successors) predecessors[successor] = predecessors.GetValueOrDefault(successor) + 1;
		}

		// blocks control reaches in other ways than through a terminator naming them
		var entries = new HashSet<IRBlock> { blocks[0] };
		foreach (var region in method.Regions)
		{
			entries.Add(region.TryEntry);
			foreach (var handler in region.Handlers)
			{
				entries.Add(handler.Entry);
				if (handler.Filter != null) entries.Add(handler.Filter);
			}
		}

		HashSet<IRBlock>? merged = null;
		foreach (var block in blocks)
		{
			if (merged != null && merged.Contains(block)) continue;

			while (block.Terminator is IRJump jump)
			{
				var target = jump.Target;
				if (target == block || predecessors[target] != 1 || entries.Contains(target)) break;
				if (target.Region != block.Region || target.Handler != block.Handler) break;

				block.Statements.AddRange(target.Statements);
				block.Terminator = target.Terminator;
				(merged ??= []).Add(target);
			}
		}

		if (merged != null) blocks.RemoveAll(merged.Contains);
	}

	private static void ThreadJumps(IRMethod method)
	{
		foreach (var block in method.Blocks)
		{
			foreach (var successor in block.Terminator.Successors.ToArray())
			{
				// entering or leaving a protected region or handler has meaning, so only jumps that stay inside are touched
				if (successor.Region != block.Region || successor.Handler != block.Handler) continue;

				var target = FinalTarget(successor);
				if (target != successor) block.Terminator.ReplaceSuccessor(successor, target);
			}
		}
	}

	private static IRBlock FinalTarget(IRBlock block)
	{
		// bounded so that an empty infinite loop cannot keep us here forever
		for (int steps = 0; steps < 64; ++steps)
		{
			if (block.Statements.Count != 0 || block.Terminator is not IRJump jump) break;
			if (jump.Target.Region != block.Region || jump.Target.Handler != block.Handler) break;
			if (jump.Target == block) break;
			block = jump.Target;
		}
		return block;
	}

	private static void RemoveUnreachable(IRMethod method)
	{
		var reachable = new HashSet<IRBlock>();
		var pending = new Stack<IRBlock>();

		void Visit(IRBlock block)
		{
			if (reachable.Add(block)) pending.Push(block);
		}

		Visit(method.Blocks[0]);
		while (pending.Count != 0)
		{
			var block = pending.Pop();
			foreach (var successor in block.Terminator.Successors) Visit(successor);

			// code in a protected part can enter the handlers of every region around it
			var region = block.Region;
			var handler = block.Handler;
			while (region != null)
			{
				if (handler == null)
				{
					foreach (var regionHandler in region.Handlers)
					{
						Visit(regionHandler.Entry);
						if (regionHandler.Filter != null) Visit(regionHandler.Filter);
					}
				}
				handler = region.ParentHandler;
				region = region.Parent;
			}
		}

		if (reachable.Count == method.Blocks.Count) return;

		method.Blocks.RemoveAll(block => !reachable.Contains(block));
		method.Regions.RemoveAll(region => !reachable.Contains(region.TryEntry));
	}
}
