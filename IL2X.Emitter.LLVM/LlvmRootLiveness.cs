using IL2X.Core.IR;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Which variables of a method are still read later, at every statement: what <c>--gc-roots precise</c> needs
/// to know to take a reference out of the frame of the method once nothing uses it any more
/// (LlvmMethodEmitter.Roots.cs). The rules are those of the C target for its shadow stack.
///
/// A variable is used where it is read or its address is taken, and defined where it is assigned as a whole.
/// A pinned variable (fixed of C#) keeps its object from each assignment to the next one, read or not: the
/// program holds the address of the object as a number meanwhile.
///
/// An exception can leave a statement at any call, so what a handler reads is used at every statement the
/// handler stands behind: everything that is used when one of those handlers or filters begins stays in the
/// frame for the whole of the code it protects.
/// </summary>
internal sealed class LlvmRootLiveness
{
	private static readonly IRVariable[] none = [];

	private readonly Func<IRVariable, bool> tracked;
	private readonly Dictionary<IRBlock, HashSet<IRVariable>> liveIn = [];
	private readonly Dictionary<IRBlock, HashSet<IRVariable>> liveOut = [];
	private readonly Dictionary<IRBlock, List<IRBlock>> successors = [];
	private readonly Dictionary<IRBlock, List<IRBlock>> handlersBehind = [];
	private readonly Dictionary<IRStatement, IRVariable[]> deadAfter = [];
	private readonly Dictionary<IRBlock, IRVariable[]> deadAfterTerminator = [];
	private readonly Dictionary<IRBlock, IRVariable[]> deadAtEntry = [];

	private LlvmRootLiveness(Func<IRVariable, bool> tracked) => this.tracked = tracked;

	/// <param name="tracked">The variables the frame of the method holds, and that no address was taken of.</param>
	public static LlvmRootLiveness Analyze(IRMethod body, Func<IRVariable, bool> tracked)
	{
		var analysis = new LlvmRootLiveness(tracked);
		analysis.Run(body);
		return analysis;
	}

	/// <summary>The variables whose last use is the statement, or that the statement assigns and nothing reads.</summary>
	public IReadOnlyList<IRVariable> DeadAfter(IRStatement statement) => deadAfter.TryGetValue(statement, out var dead) ? dead : none;

	/// <summary>The variables whose last use is the end of the block (the condition of its branch).</summary>
	public IReadOnlyList<IRVariable> DeadAfterTerminator(IRBlock block) => deadAfterTerminator.TryGetValue(block, out var dead) ? dead : none;

	/// <summary>The variables a block before this one still used, and that nothing reads from here on.</summary>
	public IReadOnlyList<IRVariable> DeadAtEntry(IRBlock block) => deadAtEntry.TryGetValue(block, out var dead) ? dead : none;

	/// <summary>
	/// The variables that are in use at one of the given statements or ends of blocks: read there, or read
	/// later without being assigned there.
	/// </summary>
	/// <param name="handlers">Also what the handlers and filters behind a block read: in use in the whole block.</param>
	public HashSet<IRVariable> InUseAt(HashSet<IRStatement> statements, HashSet<IRBlock> terminators, bool handlers)
	{
		var found = new HashSet<IRVariable>();
		if (statements.Count == 0 && terminators.Count == 0 && !handlers) return found;

		foreach (var block in liveOut.Keys)
		{
			var behind = new HashSet<IRVariable>();
			foreach (var handler in handlersBehind[block]) behind.UnionWith(liveIn[handler]);
			if (handlers) found.UnionWith(behind);

			var live = new HashSet<IRVariable>(liveOut[block]);
			live.UnionWith(behind);
			live.UnionWith(Uses(block.Terminator));
			if (terminators.Contains(block)) found.UnionWith(live);

			for (int i = block.Statements.Count - 1; i >= 0; --i)
			{
				var statement = block.Statements[i];
				var (uses, definitions) = UsesAndDefinitions(statement);
				live.ExceptWith(definitions);
				live.UnionWith(uses);
				live.UnionWith(behind);
				if (statements.Contains(statement)) found.UnionWith(live);
			}
		}
		return found;
	}

	private void Run(IRMethod body)
	{
		FindSuccessors(body);

		var use = new Dictionary<IRBlock, HashSet<IRVariable>>();
		var definition = new Dictionary<IRBlock, HashSet<IRVariable>>();
		foreach (var block in body.Blocks)
		{
			var blockUse = new HashSet<IRVariable>();
			var blockDefinition = new HashSet<IRVariable>();
			foreach (var statement in block.Statements)
			{
				var (uses, definitions) = UsesAndDefinitions(statement);
				foreach (var variable in uses)
				{
					if (!blockDefinition.Contains(variable)) blockUse.Add(variable);
				}
				blockDefinition.UnionWith(definitions);
			}
			foreach (var variable in Uses(block.Terminator))
			{
				if (!blockDefinition.Contains(variable)) blockUse.Add(variable);
			}
			use[block] = blockUse;
			definition[block] = blockDefinition;
			liveIn[block] = [];
			liveOut[block] = [];
		}

		bool changed;
		do
		{
			changed = false;
			for (int i = body.Blocks.Count - 1; i >= 0; --i)
			{
				var block = body.Blocks[i];
				var newOut = new HashSet<IRVariable>();
				foreach (var successor in successors[block]) newOut.UnionWith(liveIn[successor]);

				var newIn = new HashSet<IRVariable>(use[block]);
				foreach (var variable in newOut)
				{
					if (!definition[block].Contains(variable)) newIn.Add(variable);
				}

				// an exception leaves the block from the middle: what its handlers read was not assigned by the block for them
				foreach (var handler in handlersBehind[block]) newIn.UnionWith(liveIn[handler]);

				if (!newOut.SetEquals(liveOut[block]) || !newIn.SetEquals(liveIn[block]))
				{
					liveOut[block] = newOut;
					liveIn[block] = newIn;
					changed = true;
				}
			}
		}
		while (changed);

		// ---- what ends where ----
		var predecessorsOut = new Dictionary<IRBlock, HashSet<IRVariable>>();
		foreach (var block in body.Blocks)
		{
			foreach (var successor in successors[block])
			{
				if (!predecessorsOut.TryGetValue(successor, out var arriving)) predecessorsOut.Add(successor, arriving = []);
				arriving.UnionWith(liveOut[block]);

				// an exception arrives with everything that was in use anywhere in the block it left
				if (handlersBehind[block].Contains(successor)) arriving.UnionWith(liveIn[block]);
			}
		}

		foreach (var block in body.Blocks)
		{
			var behind = new HashSet<IRVariable>();
			foreach (var handler in handlersBehind[block]) behind.UnionWith(liveIn[handler]);

			var live = new HashSet<IRVariable>(liveOut[block]);
			live.UnionWith(behind);

			var terminatorUses = Uses(block.Terminator);
			var ending = terminatorUses.Where(variable => !live.Contains(variable)).ToArray();
			if (ending.Length != 0) deadAfterTerminator[block] = ending;
			live.UnionWith(terminatorUses);

			for (int i = block.Statements.Count - 1; i >= 0; --i)
			{
				var statement = block.Statements[i];
				var (uses, definitions) = UsesAndDefinitions(statement);

				// in use before the statement or assigned by it, and not in use behind it
				var dead = uses.Concat(definitions).Where(variable => !live.Contains(variable)).Distinct().ToArray();
				if (dead.Length != 0) deadAfter[statement] = dead;

				live.ExceptWith(definitions);
				live.UnionWith(uses);
				live.UnionWith(behind);
			}

			var entering = new HashSet<IRVariable>();
			if (predecessorsOut.TryGetValue(block, out var arrived)) entering.UnionWith(arrived);
			if (block == body.Blocks[0])
			{
				foreach (var parameter in body.Parameters)
				{
					if (tracked(parameter)) entering.Add(parameter);
				}
			}
			entering.ExceptWith(liveIn[block]);
			if (entering.Count != 0) deadAtEntry[block] = [.. entering];
		}
	}

	// ---- where a block goes on ----

	private void FindSuccessors(IRMethod body)
	{
		// the blocks of each filter: everything it reaches before it ends
		var filterStarts = new Dictionary<IRBlock, IRBlock>();
		foreach (var region in body.Regions)
		{
			foreach (var handler in region.Handlers)
			{
				if (handler.Filter == null) continue;
				var pending = new Stack<IRBlock>();
				pending.Push(handler.Filter);
				while (pending.Count != 0)
				{
					var block = pending.Pop();
					if (!filterStarts.TryAdd(block, handler.Filter) || block.Terminator is IREndFilter) continue;
					foreach (var successor in block.Terminator.Successors) pending.Push(successor);
				}
			}
		}

		foreach (var block in body.Blocks)
		{
			var next = new HashSet<IRBlock>();
			foreach (var successor in block.Terminator.Successors) next.Add(successor);

			// where an exception of the block goes: the handlers and filters of every region around it
			var behind = new List<IRBlock>();
			var region = block.Region;
			var handler = block.Handler;
			while (region != null)
			{
				if (handler == null)
				{
					foreach (var candidate in region.Handlers)
					{
						behind.Add(candidate.Entry);
						if (candidate.Filter != null) behind.Add(candidate.Filter);
					}
				}
				handler = region.ParentHandler;
				region = region.Parent;
			}
			handlersBehind[block] = behind;
			foreach (var entry in behind) next.Add(entry);

			if (block.Terminator is IRLeave leave)
			{
				foreach (var entry in FinallyEntriesOnLeave(block, leave.Target)) next.Add(entry);
			}
			else if (block.Terminator is IREndFinally endFinally)
			{
				// the handler goes on where a leave that ran it was going
				foreach (var other in body.Blocks)
				{
					if (other.Terminator is not IRLeave through) continue;
					if (FinallyEntriesOnLeave(other, through.Target).Any(entry => entry.Region == endFinally.Handler.Region)) next.Add(through.Target);
				}
			}
			else if (block.Terminator is IREndFilter endFilter)
			{
				// the filter takes the exception, or the next handler of the region is asked
				next.Add(endFilter.Handler.Entry);
				foreach (var candidate in endFilter.Handler.Region.Handlers)
				{
					next.Add(candidate.Entry);
					if (candidate.Filter != null) next.Add(candidate.Filter);
				}
			}

			successors[block] = [.. next];
		}
	}

	private static IEnumerable<IRBlock> FinallyEntriesOnLeave(IRBlock from, IRBlock to)
	{
		var region = from.Region;
		var handler = from.Handler;
		while (region != null && !IsInside(to, region, handler))
		{
			if (handler == null && region.Kind == IRRegionKind.Finally && region.Handlers.Count != 0) yield return region.Handlers[0].Entry;
			handler = region.ParentHandler;
			region = region.Parent;
		}
	}

	private static bool IsInside(IRBlock block, IRProtectedRegion region, IRHandler? handler)
	{
		var current = block.Region;
		var currentHandler = block.Handler;
		while (current != null)
		{
			if (current == region) return currentHandler == handler;
			currentHandler = current.ParentHandler;
			current = current.Parent;
		}
		return false;
	}

	// ---- what a statement reads and assigns ----

	private (HashSet<IRVariable> Uses, HashSet<IRVariable> Definitions) UsesAndDefinitions(IRStatement statement)
	{
		var definitions = new HashSet<IRVariable>();
		HashSet<IRVariable> uses;
		switch (statement)
		{
			case IRAssign assign:
				uses = Uses(assign.Value);
				if (tracked(assign.Target))
				{
					definitions.Add(assign.Target);
					if (assign.Target.IsPinned) uses.Add(assign.Target);
				}
				break;

			case IRInitObject { Address: IRVariableAddress address } when tracked(address.Variable):
				uses = [];
				definitions.Add(address.Variable);
				if (address.Variable.IsPinned) uses.Add(address.Variable);
				break;

			default:
				uses = Uses(statement);
				break;
		}
		return (uses, definitions);
	}

	private HashSet<IRVariable> Uses(IRNode node)
	{
		var uses = new HashSet<IRVariable>();
		foreach (var descendant in node.SelfAndDescendants())
		{
			if (descendant is IRVariableRef reference && tracked(reference.Variable)) uses.Add(reference.Variable);
			else if (descendant is IRVariableAddress address && tracked(address.Variable)) uses.Add(address.Variable);
		}
		return uses;
	}
}
