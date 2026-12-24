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
internal sealed partial class JavaMethodEmitter
{
	private sealed class RegionCode
	{
		/// <summary>The variable with the exception the region caught; null in a finally handler that was entered without one.</summary>
		public int Exception;

		/// <summary>The variable that says where a finally handler goes on; -1 when there is at most one such place.</summary>
		public int Selector = -1;

		public Label Pad = null!;

		/// <summary>The blocks a finally handler goes on with when it ends, each once.</summary>
		public readonly List<IRBlock> Continuations = [];

		/// <summary>For each handler with a filter: where the pad goes on when the filter says no.</summary>
		public readonly Dictionary<IRHandler, Label> AfterFilter = [];

		/// <summary>For each handler with a filter: where an exception thrown in the filter arrives.</summary>
		public readonly Dictionary<IRHandler, Label> FilterGuard = [];
	}

	private readonly Dictionary<IRProtectedRegion, RegionCode> regionCode = [];

	// what stands in front of each block and each pad, in the order they are written, and behind the last one
	private readonly List<Label> itemStarts = [];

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
			if (block.Terminator is not IRLeave leave) continue;
			var left = FinallyRegionsLeft(block, leave.Target);
			for (int i = 0; i < left.Count; ++i)
			{
				var next = i + 1 < left.Count ? left[i + 1].Handlers[0].Entry : leave.Target;
				var continuations = regionCode[left[i]].Continuations;
				if (!continuations.Contains(next)) continuations.Add(next);
			}
		}
		foreach (var made in regionCode.Values)
		{
			if (made.Continuations.Count > 1) made.Selector = code.DeclareLocal("I");
		}
	}

	/// <summary>Called in front of each block and each pad.</summary>
	private void BeginItem()
	{
		var start = code.NewLabel();
		code.Mark(start);
		itemStarts.Add(start);
	}

	/// <summary>The pads, behind the last block, and the exception table.</summary>
	private void EmitPads()
	{
		int blockCount = body.Blocks.Count;
		foreach (var region in body.Regions)
		{
			var made = regionCode[region];
			BeginItem();
			code.MarkHandler(made.Pad, null);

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
		itemStarts.Add(end);

		// ---- the exception table: the JVM takes the first entry that fits, so what lies further in comes first
		void Cover(Func<int, bool> covered, Label pad)
		{
			int count = itemStarts.Count - 1;
			for (int i = 0; i < count; ++i)
			{
				if (!covered(i)) continue;
				int first = i;
				while (i + 1 < count && covered(i + 1)) ++i;
				code.AddHandler(itemStarts[first], itemStarts[i + 1], pad, null);
			}
		}

		foreach (var region in body.Regions)
		{
			foreach (var handler in region.Handlers)
			{
				if (handler.Filter == null) continue;
				var blocks = FilterBlocks(handler);
				Cover(i => i < blockCount && blocks.Contains(body.Blocks[i]), regionCode[region].FilterGuard[handler]);
			}
		}

		var ordered = new List<IRProtectedRegion>(body.Regions);
		ordered.Sort((a, b) => DepthOf(b).CompareTo(DepthOf(a)));
		foreach (var region in ordered)
		{
			Cover(i =>
			{
				if (i < blockCount) return IsProtectedBy(body.Blocks[i].Region, body.Blocks[i].Handler, region);
				var inner = body.Regions[i - blockCount];
				return inner != region && IsProtectedBy(inner.Parent, inner.ParentHandler, region);
			}, regionCode[region].Pad);
		}
	}

	private void EmitLeave(IRBlock from, IRLeave leave, IRBlock? next)
	{
		var left = FinallyRegionsLeft(from, leave.Target);
		if (left.Count == 0)
		{
			if (leave.Target != next) code.Jump(labels[leave.Target]);
			return;
		}

		for (int i = 0; i < left.Count; ++i)
		{
			var made = regionCode[left[i]];
			code.PushNull();
			code.Store(made.Exception);
			if (made.Selector < 0) continue;
			var goesOn = i + 1 < left.Count ? left[i + 1].Handlers[0].Entry : leave.Target;
			code.PushInt(made.Continuations.IndexOf(goesOn));
			code.Store(made.Selector);
		}
		var first = left[0].Handlers[0].Entry;
		if (first != next) code.Jump(labels[first]);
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
			code.Branch(Opcode.Ifnull, labels[made.Continuations[0]]);
		}
		else
		{
			var thrown = code.NewLabel();
			code.Branch(Opcode.Ifnonnull, thrown);
			code.Load(made.Selector);
			var cases = new List<KeyValuePair<int, Label>>(made.Continuations.Count - 1);
			for (int i = 0; i + 1 < made.Continuations.Count; ++i) cases.Add(new KeyValuePair<int, Label>(i, labels[made.Continuations[i]]));
			code.Switch(cases, labels[made.Continuations[^1]]);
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
