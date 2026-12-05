using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Simplifies the block graph: jumps to blocks that do nothing but jump on are redirected to the final target,
/// and blocks that can no longer be reached are removed together with protected regions that became empty.
/// </summary>
public sealed class BlockCleanupPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		if (method.Blocks.Count == 0) return;

		ThreadJumps(method);
		RemoveUnreachable(method);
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
					foreach (var regionHandler in region.Handlers) Visit(regionHandler.Entry);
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
