using IL2X.Core.IR;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

// Exception handling: the protected regions of the IR as entries of the exception table of the method.
//
//   * Every region has one entry point for exceptions, its pad, which takes every Throwable thrown in its
//     protected part. The pads stand behind the blocks of the method.
//   * The pad of a region with catch handlers first has the core library make the .NET exception of what
//     was thrown ("exception.caught": a NullPointerException of the JVM is a NullReferenceException to the
//     program), then goes through the handlers in their order and throws the exception again when none takes
//     it. A filter (catch ... when) runs there, which is after the finally blocks between the throw and the
//     handler, as on the C target and not as in .NET (SPEC.md).
//   * A finally handler is in the method once. Code that leaves the protected part says where the handler
//     goes on afterwards (a number in a variable of the region, where there is more than one such place) and
//     jumps to it; the pad stores the exception and jumps to it; the end of the handler throws the exception
//     again when there is one and goes on otherwise.
//   * An exception thrown in a pad (the one no handler took) has to arrive at the regions around it, so the
//     pad of a region is covered by the entries of those.
//   * A lock statement is written as a Java compiler writes a synchronized statement (FindLocks): the JVM
//     compiles a method with monitors to machine code only when it can see that each monitor is given back
//     on every way out of the method, and it only interprets the method otherwise.
internal sealed partial class JavaMethodEmitter
{
	private sealed class RegionCode
	{
		/// <summary>The variable with the exception the region caught; null in a finally handler that was entered without one.</summary>
		public int Exception;

		/// <summary>The variable that says where a finally handler goes on; -1 when there is at most one such place.</summary>
		public int Selector = -1;

		public Label Pad = null!;

		/// <summary>Where a finally handler goes on when it ends, each place once.</summary>
		public readonly List<Label> Continuations = [];

		/// <summary>For each handler with a filter: where the pad goes on when the filter says no.</summary>
		public readonly Dictionary<IRHandler, Label> AfterFilter = [];

		/// <summary>For each handler with a filter: where an exception thrown in the filter arrives.</summary>
		public readonly Dictionary<IRHandler, Label> FilterGuard = [];
	}

	private readonly Dictionary<IRProtectedRegion, RegionCode> regionCode = [];

	/// <summary>
	/// A stretch of the code and what protects it: the region whose protected part it counts as being in
	/// (with <paramref name="Handler"/> null), or the handler it is in.
	/// </summary>
	private readonly record struct Item(Label Start, IRProtectedRegion? Region, IRHandler? Handler, IRBlock? Block);

	// the stretches of the code in the order they are written: the blocks, what is written for locks, the pads
	private readonly List<Item> items = [];

	/// <summary>What is written for a lock statement (<see cref="FindLocks"/>).</summary>
	private sealed class LockCode
	{
		/// <summary>The variable of the JVM with the object whose monitor the method holds.</summary>
		public int Object;

		/// <summary>The statement that calls Monitor.Enter.</summary>
		public IRStatement Enter = null!;

		public IRExpression Locked = null!;
	}

	private readonly Dictionary<IRProtectedRegion, LockCode> lockCode = [];

	// the first block of the protected part of each lock statement
	private readonly Dictionary<IRBlock, IRProtectedRegion> lockEntries = [];

	// the blocks of the finally handlers of lock statements, which are not written
	private readonly HashSet<IRBlock> lockHandlerBlocks = [];

	// what gives monitors back between a finally handler and where the code goes on: by the innermost lock and that place
	private readonly Dictionary<(IRProtectedRegion First, IRBlock Next), (Label Start, List<IRProtectedRegion> Locks)> lockExits = [];

	private bool IsMonitorCall(IRStatement? statement, JavaBindingKind kind, out IRCall call)
	{
		call = null!;
		if (statement is not IREvaluate { Expression: IRCall found }) return false;
		if (state.BindingOf(found.Method) is not { } binding || binding.Kind != kind) return false;
		call = found;
		return true;
	}

	private static int CountUses(IRNode node, IRVariable variable)
	{
		int count = node is IRVariableRef read && read.Variable == variable || node is IRVariableAddress address && address.Variable == variable ? 1 : 0;
		foreach (var operand in node.Operands) count += CountUses(operand, variable);
		return count;
	}

	/// <summary>
	/// Finds the lock statements of the method: what the C# compiler writes for <c>lock (x) { ... }</c>,
	/// <code>
	/// taken = false;
	/// try { Monitor.Enter(x, ref taken); ... } finally { if (taken) Monitor.Exit(x); }
	/// </code>
	/// with a flag that is used for nothing else. Such a region is written as a Java compiler writes
	/// <c>synchronized (x) { ... }</c>: the monitor is taken in front of the protected range, the object is
	/// kept in a variable of its own, every way out of the range gives the monitor back with an instruction
	/// of its own, and so does the pad, without a test. The handler of the IR is not written. A program
	/// cannot tell the two forms apart: the flag is true exactly while the code is in the range.
	///
	/// Why: HotSpot compiles a method to machine code only when its monitors are balanced, which it decides by
	/// following the object from each monitorenter to a monitorexit on every path, exceptions included
	/// (GenerateOopMap; "COMPILE SKIPPED: not compilable (unbalanced monitors)" with -XX:+PrintCompilation).
	/// With the handler of the IR, an exception of the call that checks the object arrives at the handler
	/// without the monitor, and the handler gives it back behind a test, and such a method stays interpreted.
	/// A use of Monitor.Enter and Monitor.Exit that is no such statement is written where it stands.
	/// </summary>
	private void FindLocks()
	{
		foreach (var region in body.Regions)
		{
			if (region.Kind != IRRegionKind.Finally || region.Handlers.Count != 1) continue;
			var handler = region.Handlers[0];
			var entry = region.TryEntry;
			if (entry.Region != region || entry.Handler != null) continue;

			var first = entry.Statements.FirstOrDefault(statement => statement is not IREnsureStaticInit);
			if (!IsMonitorCall(first, JavaBindingKind.MonitorEnter, out var enter) || enter.Operands.Length != 2) continue;
			if (enter.Operands[0] is not IRVariableRef { Variable: var locked } || enter.Operands[1] is not IRVariableAddress { Variable: var taken }) continue;
			if (locked.IsAddressTaken || locked == taken) continue;

			// ---- the handler: if (taken) Monitor.Exit(locked);
			var test = handler.Entry;
			if (test.Statements.Count != 0 || test.Terminator is not IRBranch branch) continue;
			IRBlock exit, end;
			switch (branch.Condition)
			{
				case IRVariableRef read when read.Variable == taken:
					(exit, end) = (branch.IfTrue, branch.IfFalse);
					break;
				case IRCompare { Op: IRCompareOp.NotEqual, Left: IRVariableRef read, Right: IRConstInt { Value: 0 } } when read.Variable == taken:
					(exit, end) = (branch.IfTrue, branch.IfFalse);
					break;
				case IRCompare { Op: IRCompareOp.Equal, Left: IRVariableRef read, Right: IRConstInt { Value: 0 } } when read.Variable == taken:
					(exit, end) = (branch.IfFalse, branch.IfTrue);
					break;
				default:
					continue;
			}
			if (exit == end || exit == test || end == test) continue;
			if (exit.Statements.Count != 1 || !IsMonitorCall(exit.Statements[0], JavaBindingKind.MonitorExit, out var leave)) continue;
			if (leave.Operands[0] is not IRVariableRef given || given.Variable != locked) continue;
			if (exit.Terminator is not IRJump { Target: var behind } || behind != end) continue;
			if (end.Statements.Count != 0 || end.Terminator is not IREndFinally) continue;

			bool fits = true;
			int uses = 0;
			foreach (var block in body.Blocks)
			{
				bool inHandler = block == test || block == exit || block == end;
				bool inside = IsProtectedBy(block.Region, block.Handler, region);

				// the handler is these three blocks, and nothing else leads into them
				if (!inHandler && block.Region == region && block.Handler == handler) fits = false;
				if (!inHandler && block.Terminator is not IRLeave && block.Terminator.Successors.Any(next => next == test || next == exit || next == end)) fits = false;

				// the monitor is taken once: nothing in the protected part leads back to its start
				if (inside && block.Terminator.Successors.Contains(entry)) fits = false;

				foreach (var statement in block.Statements)
				{
					uses += CountUses(statement, taken);
					if (statement is not IRAssign assign) continue;

					// the flag is only ever set to false by the method itself, and the object stays the same while it is locked
					if (assign.Target == taken && assign.Value is not IRConstInt { Value: 0 }) fits = false;
					if (assign.Target == locked && inside) fits = false;
				}
				uses += CountUses(block.Terminator, taken);
			}

			// the flag is named by the call that takes the monitor and by the test of the handler, and nowhere else
			if (!fits || uses != 2 || cells.Contains(taken) || cells.Contains(locked)) continue;

			lockCode.Add(region, new LockCode { Object = code.DeclareLocal("Ljava/lang/Object;"), Enter = first!, Locked = enter.Operands[0] });
			lockEntries.Add(entry, region);
			lockHandlerBlocks.Add(test);
			lockHandlerBlocks.Add(exit);
			lockHandlerBlocks.Add(end);
		}
	}

	/// <summary>Takes the monitor of a lock statement. What follows is the protected range.</summary>
	private void EmitLockEnter(IRProtectedRegion region, IRBlock block)
	{
		var made = lockCode[region];
		EmitAs(made.Locked, types.Object);
		code.Op(Opcode.Dup);
		code.Store(made.Object);
		code.Op(Opcode.Dup);
		CallExport("monitor.object");
		code.Op(Opcode.Monitorenter);
		BeginItem(block.Region, block.Handler, block);
	}

	private void EmitLockExit(IRProtectedRegion region)
	{
		code.Load(lockCode[region].Object);
		code.Op(Opcode.Monitorexit);
	}

	/// <summary>
	/// Where a finally handler goes on when code left it on its way to <paramref name="target"/>:
	/// <paramref name="left"/> are the finally regions that are left, the innermost first, and
	/// <paramref name="index"/> names the handler. That is the next handler, the target, or code that first
	/// gives back the monitors of the lock statements in between.
	/// </summary>
	private Label ContinuationAfter(List<IRProtectedRegion> left, int index, IRBlock target)
	{
		int next = index + 1;
		while (next < left.Count && lockCode.ContainsKey(left[next])) ++next;
		var goal = next < left.Count ? left[next].Handlers[0].Entry : target;
		if (next == index + 1) return labels[goal];

		var key = (left[index + 1], goal);
		if (!lockExits.TryGetValue(key, out var exits))
		{
			exits = (code.NewBlockLabel(), left.GetRange(index + 1, next - index - 1));
			lockExits.Add(key, exits);
		}
		return exits.Start;
	}

	private void EmitLockExits()
	{
		foreach (var (key, exits) in lockExits)
		{
			// (no instruction of this can throw in a program whose monitors are balanced; what the JVM throws
			// otherwise belongs to what is around the outermost of these locks)
			var outermost = exits.Locks[^1];
			BeginItem(outermost.Parent, outermost.ParentHandler);
			code.Mark(exits.Start);
			foreach (var held in exits.Locks) EmitLockExit(held);
			code.Jump(labels[key.Next]);
		}
	}

	private bool HasHandlers => body.Regions.Count != 0;

	/// <summary>The block is in the protected part of the region, or in a region or a handler inside that part.</summary>
	private static bool IsProtectedBy(IRProtectedRegion? region, IRHandler? handler, IRProtectedRegion by)
	{
		while (region != null)
		{
			if (region == by) return handler == null;
			handler = region.ParentHandler;
			region = region.Parent;
		}
		return false;
	}

	private static int DepthOf(IRProtectedRegion region)
	{
		int depth = 0;
		for (var parent = region.Parent; parent != null; parent = parent.Parent) ++depth;
		return depth;
	}

	/// <summary>The finally regions code leaves on its way from one block to another, the innermost first.</summary>
	private static List<IRProtectedRegion> FinallyRegionsLeft(IRBlock from, IRBlock to)
	{
		var left = new List<IRProtectedRegion>();
		var region = from.Region;
		var handler = from.Handler;
		while (region != null)
		{
			if (region.Kind == IRRegionKind.Finally && handler == null && !IsProtectedBy(to.Region, to.Handler, region)) left.Add(region);
			handler = region.ParentHandler;
			region = region.Parent;
		}
		return left;
	}

	/// <summary>The blocks of the filter of a handler: what is reached from its first block up to the end of the filter.</summary>
	private static HashSet<IRBlock> FilterBlocks(IRHandler handler)
	{
		var blocks = new HashSet<IRBlock>();
		var open = new Stack<IRBlock>();
		open.Push(handler.Filter!);
		while (open.Count != 0)
		{
			var block = open.Pop();
			if (!blocks.Add(block)) continue;
			if (block.Region != handler.Region || block.Handler != handler) throw NotYet("A try block inside the filter of an exception handler");
			if (block.Terminator is IREndFilter) continue;
			foreach (var next in block.Terminator.Successors) open.Push(next);
		}
		return blocks;
	}

	private void PrepareRegions()
	{
		FindLocks();
		foreach (var region in body.Regions)
		{
			var made = new RegionCode
			{
				Exception = code.DeclareLocal("Ljava/lang/Throwable;"),
				Pad = code.NewLabel()
			};
			regionCode.Add(region, made);
			foreach (var handler in region.Handlers)
			{
				if (handler.Filter == null) continue;
				made.AfterFilter.Add(handler, code.NewLabel());
				made.FilterGuard.Add(handler, code.NewLabel());
			}
		}

		// where the finally handlers go on: the next handler on the way out, or the block that is left for
		foreach (var block in body.Blocks)
		{
			if (block.Terminator is not IRLeave leave || lockHandlerBlocks.Contains(block)) continue;
			var left = FinallyRegionsLeft(block, leave.Target);
			for (int i = 0; i < left.Count; ++i)
			{
				if (lockCode.ContainsKey(left[i])) continue;
				var next = ContinuationAfter(left, i, leave.Target);
				var continuations = regionCode[left[i]].Continuations;
				if (!continuations.Contains(next)) continuations.Add(next);
			}
		}
		foreach (var made in regionCode.Values)
		{
			if (made.Continuations.Count > 1) made.Selector = code.DeclareLocal("I");
		}
	}

	/// <summary>Called in front of each stretch of the code that has its own answer to what protects it.</summary>
	private void BeginItem(IRProtectedRegion? region, IRHandler? handler, IRBlock? block = null)
	{
		var start = code.NewLabel();
		code.Mark(start);
		items.Add(new Item(start, region, handler, block));
	}

	/// <summary>The pads, behind the last block, and the exception table.</summary>
	private void EmitPads()
	{
		EmitLockExits();
		foreach (var region in body.Regions)
		{
			// a pad is where the region around its own region is
			var made = regionCode[region];
			BeginItem(region.Parent, region.ParentHandler);
			code.MarkHandler(made.Pad, null);

			if (lockCode.ContainsKey(region))
			{
				// every instruction of the range holds the monitor, so there is nothing to ask
				code.Store(made.Exception);
				EmitLockExit(region);
				code.Load(made.Exception);
				code.Throw();
				continue;
			}

			if (region.Kind != IRRegionKind.Catch)
			{
				code.Store(made.Exception);
				code.Jump(labels[region.Handlers[0].Entry]);
				continue;
			}

			CallExport("exception.caught");
			code.CheckCast("java/lang/Throwable");
			code.Store(made.Exception);
			string exception = names.HomeClass(types.Exception);
			foreach (var handler in region.Handlers)
			{
				code.Load(made.Exception);
				if (handler.Filter != null)
				{
					// a filter sees the exceptions of the program only
					var after = made.AfterFilter[handler];
					code.InstanceOf(exception);
					code.Branch(Opcode.Ifeq, after);
					code.Jump(labels[handler.Filter]);
					code.Mark(after);
				}
				else
				{
					var caught = handler.CatchType;
					code.InstanceOf(caught == null || caught == types.Object ? exception : names.ClassName(caught));
					code.Branch(Opcode.Ifne, labels[handler.Entry]);
				}
			}
			code.Load(made.Exception);
			code.Throw();

			// an exception thrown in a filter is the answer no
			foreach (var handler in region.Handlers)
			{
				if (handler.Filter == null) continue;
				code.MarkHandler(made.FilterGuard[handler], null);
				code.Op(Opcode.Pop);
				code.Jump(made.AfterFilter[handler]);
			}
		}

		var end = code.NewLabel();
		code.Mark(end);

		// ---- the exception table: the JVM takes the first entry that fits, so what lies further in comes first
		void Cover(Func<Item, bool> covered, Label pad)
		{
			for (int i = 0; i < items.Count; ++i)
			{
				if (!covered(items[i])) continue;
				int first = i;
				while (i + 1 < items.Count && covered(items[i + 1])) ++i;
				code.AddHandler(items[first].Start, i + 1 < items.Count ? items[i + 1].Start : end, pad, null);
			}
		}

		foreach (var region in body.Regions)
		{
			foreach (var handler in region.Handlers)
			{
				if (handler.Filter == null) continue;
				var blocks = FilterBlocks(handler);
				Cover(item => item.Block != null && blocks.Contains(item.Block), regionCode[region].FilterGuard[handler]);
			}
		}

		var ordered = new List<IRProtectedRegion>(body.Regions);
		ordered.Sort((a, b) => DepthOf(b).CompareTo(DepthOf(a)));
		foreach (var region in ordered)
		{
			Cover(item => IsProtectedBy(item.Region, item.Handler, region), regionCode[region].Pad);
		}
	}

	private void EmitLeave(IRBlock from, IRLeave leave, IRBlock? next)
	{
		var left = FinallyRegionsLeft(from, leave.Target);

		// what each finally handler on the way needs to know
		for (int i = 0; i < left.Count; ++i)
		{
			if (lockCode.ContainsKey(left[i])) continue;
			var made = regionCode[left[i]];
			code.PushNull();
			code.Store(made.Exception);
			if (made.Selector < 0) continue;
			code.PushInt(made.Continuations.IndexOf(ContinuationAfter(left, i, leave.Target)));
			code.Store(made.Selector);
		}

		// the monitors of the lock statements that are left before the first handler runs
		int first = 0;
		for (; first < left.Count && lockCode.ContainsKey(left[first]); ++first) EmitLockExit(left[first]);

		var goal = first < left.Count ? left[first].Handlers[0].Entry : leave.Target;
		if (goal != next) code.Jump(labels[goal]);
	}

	private void EmitEndFinally(IREndFinally end)
	{
		var region = end.Handler.Region;
		var made = regionCode[region];

		if (region.Kind == IRRegionKind.Fault || made.Continuations.Count == 0)
		{
			// only an exception leads here
			code.Load(made.Exception);
			code.Throw();
			return;
		}

		code.Load(made.Exception);
		if (made.Continuations.Count == 1)
		{
			code.Branch(Opcode.Ifnull, made.Continuations[0]);
		}
		else
		{
			var thrown = code.NewLabel();
			code.Branch(Opcode.Ifnonnull, thrown);
			code.Load(made.Selector);
			var cases = new List<KeyValuePair<int, Label>>(made.Continuations.Count - 1);
			for (int i = 0; i + 1 < made.Continuations.Count; ++i) cases.Add(new KeyValuePair<int, Label>(i, made.Continuations[i]));
			code.Switch(cases, made.Continuations[^1]);
			code.Mark(thrown);
		}
		code.Load(made.Exception);
		code.Throw();
	}

	private void EmitEndFilter(IREndFilter end)
	{
		EmitJump(end.Value, labels[end.Handler.Entry], whenTrue: true);
		code.Jump(regionCode[end.Handler.Region].AfterFilter[end.Handler]);
	}

	/// <summary>The exception a handler was entered with, as an object of the class the handler catches.</summary>
	private void EmitCaughtException(IRCaughtException caught)
	{
		code.Load(regionCode[caught.Handler.Region].Exception);
		var type = caught.Handler.CatchType;
		if (caught.Handler.Filter == null && type != null && type != types.Object) code.CheckCast(names.ClassName(type));
	}
}
