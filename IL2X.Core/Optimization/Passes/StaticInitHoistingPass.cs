using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Moves the static constructor check of a class in front of a loop that makes it on every round.
///
/// The check is a read of a flag and a call when it is not set. In a loop it is more than that: the call
/// may write anything, so neither the flag nor a static field of the class can stay in a register from one
/// round to the next, and the loop is not vectorized.
///
/// Only a class that .NET marks 'beforefieldinit' is moved (one whose static fields have initializers and
/// that has no static constructor written out): .NET lets the initializers of such a class run at any time
/// before the first access to a static field. A class with a static constructor of its own runs it exactly
/// at the first access, and its checks stay where they are.
///
/// What is moved, so that as little changes as possible:
/// - a check that every round of the loop reaches (its block comes before every jump back to the start of
///   the loop), so a loop that makes one whole round would have run the initializers anyway;
/// - that stands in the same try block or handler as the start of the loop and as the places the loop is
///   entered from, so the handlers that can catch an exception of the initializers are the same.
///
/// What a program can notice: the initializers run before the first round instead of in it, so before what
/// the first round does ahead of the access, and also when the loop makes no round at all or leaves the
/// first round early.
/// </summary>
public sealed class StaticInitHoistingPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		if (method.Blocks.Count < 2 || !HasMovableCheck(method)) return;

		var graph = new FlowGraph(method);

		// the jumps back to a block that every way to them leads through: that block is the start of a loop
		var loops = new Dictionary<IRBlock, List<IRBlock>>();
		foreach (var block in graph.Blocks)
		{
			foreach (var successor in graph.Successors(block))
			{
				if (!graph.Dominates(successor, block)) continue;
				if (!loops.TryGetValue(successor, out var ends)) loops.Add(successor, ends = []);
				ends.Add(block);
			}
		}
		if (loops.Count == 0) return;

		// inner loops first: a check that leaves one lands in front of it, inside the loop around it
		var found = new List<(IRBlock Start, List<IRBlock> Ends, HashSet<IRBlock> Body)>();
		foreach (var block in graph.Blocks)
		{
			if (loops.TryGetValue(block, out var ends)) found.Add((block, ends, graph.LoopBody(block, ends)));
		}
		found.Sort((left, right) => left.Body.Count != right.Body.Count ? left.Body.Count.CompareTo(right.Body.Count) : graph.Position(left.Start).CompareTo(graph.Position(right.Start)));

		foreach (var (start, ends, body) in found) MoveChecks(graph, start, ends, body);
	}

	private static bool HasMovableCheck(IRMethod method)
	{
		foreach (var block in method.Blocks)
		{
			foreach (var statement in block.Statements)
			{
				if (statement is IREnsureStaticInit { Type.IsBeforeFieldInit: true }) return true;
			}
		}
		return false;
	}

	private static void MoveChecks(FlowGraph graph, IRBlock start, List<IRBlock> ends, HashSet<IRBlock> body)
	{
		// the loop is entered from blocks that do nothing but go on to its start, in the same try block or handler
		var entries = new List<IRBlock>();
		foreach (var predecessor in graph.Predecessors(start))
		{
			if (body.Contains(predecessor)) continue;
			if (predecessor.Terminator is not IRJump jump || jump.Target != start) return;
			if (predecessor.Region != start.Region || predecessor.Handler != start.Handler) return;
			entries.Add(predecessor);
		}
		if (entries.Count == 0) return;

		// in the order the loop reaches them, which is the order the initializers ran in before
		List<ResolvedType>? moved = null;
		foreach (var block in graph.Blocks)
		{
			if (!body.Contains(block) || block.Region != start.Region || block.Handler != start.Handler) continue;

			bool everyRound = true;
			foreach (var end in ends) everyRound &= graph.Dominates(block, end);
			if (!everyRound) continue;

			foreach (var statement in block.Statements)
			{
				if (statement is IREnsureStaticInit { Type.IsBeforeFieldInit: true } check && !(moved ??= []).Contains(check.Type)) moved.Add(check.Type);
			}
		}
		if (moved == null) return;

		foreach (var entry in entries)
		{
			foreach (var type in moved)
			{
				if (!entry.Statements.Exists(statement => statement is IREnsureStaticInit check && check.Type == type)) entry.Statements.Add(new IREnsureStaticInit(type));
			}
		}

		// every way into the loop now makes the check, so none of the loop needs it, in whatever try block it stands
		foreach (var block in body) block.Statements.RemoveAll(statement => statement is IREnsureStaticInit check && moved.Contains(check.Type));
	}

	/// <summary>
	/// The blocks of a method that can be reached and the ways from one to the next. An exception is a way
	/// too: from a block in a try block to the handlers of every region around it.
	/// </summary>
	private sealed class FlowGraph
	{
		private readonly Dictionary<IRBlock, int> order = [];
		private readonly Dictionary<IRBlock, List<IRBlock>> predecessors = [];
		private readonly Dictionary<IRBlock, List<IRBlock>> successors = [];
		private readonly int[] dominator;

		/// <summary>The blocks that can be reached, each after the blocks that lead to it (jumps back aside).</summary>
		public List<IRBlock> Blocks { get; } = [];

		public FlowGraph(IRMethod method)
		{
			// depth first; a block gets its place when everything behind it has one
			var entry = method.Blocks[0];
			var visited = new HashSet<IRBlock> { entry };
			var pending = new Stack<(IRBlock Block, int Next)>();
			pending.Push((entry, 0));
			while (pending.Count != 0)
			{
				var (block, next) = pending.Pop();
				var following = Successors(block);
				if (next < following.Count)
				{
					pending.Push((block, next + 1));
					if (visited.Add(following[next])) pending.Push((following[next], 0));
				}
				else Blocks.Add(block);
			}
			Blocks.Reverse();

			for (int i = 0; i < Blocks.Count; ++i)
			{
				order.Add(Blocks[i], i);
				predecessors.Add(Blocks[i], []);
			}
			foreach (var block in Blocks)
			{
				foreach (var successor in Successors(block)) predecessors[successor].Add(block);
			}

			// the nearest block every way to a block leads through (Cooper, Harvey and Kennedy)
			dominator = new int[Blocks.Count];
			Array.Fill(dominator, -1);
			dominator[0] = 0;
			for (bool changed = true; changed;)
			{
				changed = false;
				for (int i = 1; i < Blocks.Count; ++i)
				{
					int nearest = -1;
					foreach (var predecessor in predecessors[Blocks[i]])
					{
						int index = order[predecessor];
						if (dominator[index] < 0) continue;
						nearest = nearest < 0 ? index : Common(nearest, index);
					}
					if (nearest != dominator[i])
					{
						dominator[i] = nearest;
						changed = true;
					}
				}
			}
		}

		private int Common(int left, int right)
		{
			while (left != right)
			{
				while (left > right) left = dominator[left];
				while (right > left) right = dominator[right];
			}
			return left;
		}

		public List<IRBlock> Successors(IRBlock block)
		{
			if (successors.TryGetValue(block, out var following)) return following;

			following = [];
			foreach (var successor in block.Terminator.Successors)
			{
				if (!following.Contains(successor)) following.Add(successor);
			}

			var region = block.Region;
			var handler = block.Handler;
			while (region != null)
			{
				if (handler == null)
				{
					foreach (var regionHandler in region.Handlers)
					{
						if (!following.Contains(regionHandler.Entry)) following.Add(regionHandler.Entry);
						if (regionHandler.Filter != null && !following.Contains(regionHandler.Filter)) following.Add(regionHandler.Filter);
					}
				}
				handler = region.ParentHandler;
				region = region.Parent;
			}

			successors.Add(block, following);
			return following;
		}

		public List<IRBlock> Predecessors(IRBlock block) => predecessors[block];

		/// <summary>Where a block that can be reached stands in <see cref="Blocks"/>.</summary>
		public int Position(IRBlock block) => order[block];

		/// <summary>Every way from the start of the method to <paramref name="block"/> leads through <paramref name="through"/>.</summary>
		public bool Dominates(IRBlock through, IRBlock block)
		{
			int target = order[through], index = order[block];
			while (index > target) index = dominator[index];
			return index == target;
		}

		/// <summary>The blocks of the loop that starts at <paramref name="start"/>: those that lead to a jump back to it without passing it.</summary>
		public HashSet<IRBlock> LoopBody(IRBlock start, List<IRBlock> ends)
		{
			var body = new HashSet<IRBlock> { start };
			var pending = new Stack<IRBlock>();
			foreach (var end in ends)
			{
				if (body.Add(end)) pending.Push(end);
			}
			while (pending.Count != 0)
			{
				foreach (var predecessor in predecessors[pending.Pop()])
				{
					if (body.Add(predecessor)) pending.Push(predecessor);
				}
			}
			return body;
		}
	}
}
