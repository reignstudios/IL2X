using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Protected regions: try with catch, finally, fault and filter.
///
/// Exceptions travel with the unwinder of the system (il2x_unwind.h), and the IR says what Clang says for
/// __try of C. A call inside a try block is an 'invoke' that names where an exception of the callee goes:
/// the pad of the innermost region around the call. Entering and leaving a try block is no code at all.
///
/// A region with catch handlers is a pad the system asks, while it looks for the handler, whether it takes
/// the exception: its filter, a function that compares the class of the exception with the classes the
/// handlers catch. When it does, the stack is unwound to the function and the code behind the pad goes on
/// as ordinary code of it, with the exception at hand (il2x_unwind_caught): it picks the handler. The pad
/// is one for all handlers of the region and stands behind a cleanup pad, see LlvmEmitState.CatchPad.
///
/// A region with a filter (catch ... when) has a filter function of its own, which runs the filters of the
/// region while the system looks for the handler: before any finally block between the throw and the
/// handler has run, as in .NET (FilterFunction).
///
/// A finally handler is written twice. Code that leaves the try block runs it in place: the leave stores
/// which continuation to resume and jumps to the handler, whose end jumps to that continuation. An
/// exception runs it as a function of its own, which the pad of the region calls while the system unwinds
/// the stack, with the addresses of the variables of the method it uses as arguments. (A function of its
/// own, because a handler can have try blocks itself, and the tables the system reads describe the try
/// blocks of functions; LLVM writes none for those of a pad.) A fault handler only has the function.
///
/// The variables need no care: unlike a setjmp, an invoke tells LLVM where control goes, and so which
/// values the handler sees. They are plain memory of the function, which LLVM keeps in registers where
/// it can.
/// </summary>
internal sealed partial class LlvmMethodEmitter
{
	/// <summary>
	/// A function that is being written: the one of the method, the one of a finally or fault handler as
	/// an exception runs it (<see cref="Handler"/>), or the one that says whether a region with filters
	/// takes an exception (<see cref="FilterRegion"/>).
	/// </summary>
	private sealed class Part(Part? parent, IRHandler? handler, IRProtectedRegion? filterRegion, string function)
	{
		public Part? Parent { get; } = parent;
		public IRHandler? Handler { get; } = handler;
		public IRProtectedRegion? FilterRegion { get; } = filterRegion;

		/// <summary>The function as a value ('@name').</summary>
		public string Function { get; } = function;

		/// <summary>The entry block: the memory of the function.</summary>
		public StringBuilder Entry { get; } = new();
		public StringBuilder Code { get; } = new();

		/// <summary>The memory for exception handling the function has made (<see cref="ExceptionSlot"/>).</summary>
		public HashSet<string> Defined { get; } = new(StringComparer.Ordinal);

		/// <summary>
		/// The memory of the functions around it that the function uses. The function of a handler takes the
		/// addresses as its parameters, in this order; a filter function finds them in the frame of the
		/// function around it.
		/// </summary>
		public List<Capture> Captured { get; } = [];
		public HashSet<string> CapturedNames { get; } = new(StringComparer.Ordinal);

		/// <summary>The memory of the function that the filter functions inside it reach through its frame (llvm.localescape), in the order of their numbers there.</summary>
		public List<string> Escaped { get; } = [];

		public Dictionary<int, string> LengthArrays { get; } = [];

		/// <summary>For a region with a finally handler: where each leave that runs the handler goes on after it, by the number the leave stores.</summary>
		public Dictionary<IRProtectedRegion, List<string>> Continuations { get; } = [];

		/// <summary>The regions with a finally handler whose end is jumped to.</summary>
		public List<IRProtectedRegion> HandlerEnds { get; } = [];

		/// <summary>The pads something unwinds to, by their labels, and the code of those that still have to be written.</summary>
		public HashSet<string> Pads { get; } = new(StringComparer.Ordinal);
		public Queue<Action> PendingPads { get; } = new();

		/// <summary>For each pad the region it is the pad of; null for a pad that takes every exception and has nothing further out.</summary>
		public Dictionary<string, IRProtectedRegion?> PadRegions { get; } = new(StringComparer.Ordinal);

		/// <summary>The filter functions of the regions with filters that are written (<see cref="FilterFunction"/>).</summary>
		public Dictionary<IRProtectedRegion, string> FilterFunctions { get; } = [];

		/// <summary>Landing pads: an exception that no pad of the function takes goes on to the caller from one block.</summary>
		public bool Resumes { get; set; }

		/// <summary>What the checks of the function jump to: one call for each helper and each place its exception goes.</summary>
		public List<(string Label, string Helper, string? Unwind)> ThrowBlocks { get; } = [];

		// ---- precise roots (LlvmMethodEmitter.Roots.cs) ----

		/// <summary>The slots of the frame of the function, by the names its code uses for them, in their order in the frame.</summary>
		public List<string> RootSlots { get; } = [];
		public HashSet<string> RootSlotNames { get; } = new(StringComparer.Ordinal);

		/// <summary>The memory of the function that holds structs with references, which its frame names with the type.</summary>
		public List<(string Memory, ResolvedType Type)> TypedRoots { get; } = [];

		/// <summary>The function calls something a collection can start in.</summary>
		public bool NeedsFrame { get; set; }
	}

	/// <summary>Memory of a function that the function of a handler inside it uses: a variable of the method (no region), or memory for exception handling.</summary>
	private sealed record Capture(string Name, IRProtectedRegion? Region, string Type, int Alignment);

	/// <summary>The function of a finally or fault handler as an exception runs it, and what it is called with.</summary>
	private sealed record UnwindHandler(string Function, List<Capture> Captures);

	private readonly Part root;
	private Part part;

	/// <summary>The functions of the handlers of the method, which follow its own.</summary>
	private readonly StringBuilder handlerFunctions = new();
	private readonly Dictionary<IRHandler, UnwindHandler> unwindHandlers = [];

	private readonly HashSet<IRHandler> handlersUsingException = [];

	/// <summary>The blocks of each filter (catch ... when), with those of the regions inside it.</summary>
	private readonly Dictionary<IRHandler, HashSet<IRBlock>> filterBlocks = [];

	/// <summary>For a block of a filter: the region the filter belongs to, the innermost one when filters are nested.</summary>
	private readonly Dictionary<IRBlock, IRProtectedRegion> filterRegions = [];

	/// <summary>The parameters that are the address of a struct: memory of the method that is not an alloca of its function.</summary>
	private readonly HashSet<string> addressParameters = new(StringComparer.Ordinal);

	/// <summary>The method is one native code calls: an exception that leaves it has nowhere to go.</summary>
	private bool calledByNativeCode;

	// Where an exception of the code being written goes: worked out from the place of that code in the
	// regions of the method when the first call asks, or set for code that belongs to no block of the IR.
	private IRBlock? contextAnchor;
	private IRProtectedRegion? contextRegion;
	private IRHandler? contextHandler;
	private string? unwind;
	private bool unwindKnown = true;

	private StringBuilder entry => part.Entry;
	private StringBuilder code => part.Code;

	// ---- what the method has ----

	private void FindHandlers()
	{
		calledByNativeCode = types.CallbackEnter is { } enter && body.AllNodes().Any(node => node is IRCall call && call.Method == enter);
		if (body.Regions.Count == 0) return;

		foreach (var node in body.AllNodes())
		{
			if (node is IRCaughtException caught) handlersUsingException.Add(caught.Handler);
			else if (node is IRRethrow rethrow) handlersUsingException.Add(rethrow.Handler);
		}

		// outer regions first, so that a block of a filter inside a filter ends up with the inner one
		foreach (var handler in body.Regions.OrderBy(Depth).SelectMany(region => region.Handlers))
		{
			if (handler.Filter == null) continue;

			// everything the filter reaches before it ends; what a try block inside it reaches is found through the block that enters it
			var blocks = new HashSet<IRBlock>();
			var pending = new Stack<IRBlock>();
			pending.Push(handler.Filter);
			while (pending.Count != 0)
			{
				var block = pending.Pop();
				if (!blocks.Add(block) || block.Terminator is IREndFilter) continue;
				foreach (var successor in block.Terminator.Successors) pending.Push(successor);
			}

			// the handlers of a region inside the filter are only reached by an exception
			foreach (var block in body.Blocks)
			{
				for (var region = block.Region; region != null; region = region.Parent)
				{
					if (region.ParentHandler != handler || !blocks.Contains(region.TryEntry)) continue;
					blocks.Add(block);
					break;
				}
			}
			filterBlocks.Add(handler, blocks);
			foreach (var block in blocks) filterRegions[block] = handler.Region;
		}
	}

	private static int Depth(IRProtectedRegion region)
	{
		int depth = 0;
		for (var current = region.Parent; current != null; current = current.Parent) ++depth;
		return depth;
	}

	// ---- where blocks are ----

	/// <summary>The block is in the given part of the region: a handler, or the protected part when handler is null.</summary>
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

	/// <summary>The region is inside the handler, however deep.</summary>
	private static bool IsNestedIn(IRProtectedRegion region, IRHandler handler)
	{
		for (var current = region; current != null; current = current.Parent)
		{
			if (current.ParentHandler == handler) return true;
		}
		return false;
	}

	/// <summary>
	/// The block is code only an exception runs, inside the function being written: it is in a fault handler,
	/// which has a function of its own.
	/// </summary>
	private bool IsInFaultHandler(IRBlock block)
	{
		var region = block.Region;
		var handler = block.Handler;
		while (region != null)
		{
			if (handler != null)
			{
				// the function being written is the one of this handler, or of the filters of this region
				if (handler == part.Handler || (handler.Filter != null && region == part.FilterRegion)) return false;
				if (region.Kind == IRRegionKind.Fault) return true;
			}
			handler = region.ParentHandler;
			region = region.Parent;
		}
		return false;
	}

	private static string HandlerNumber(IRHandler handler) => Number(handler.Region.Id) + "_" + Number(handler.Region.Handlers.IndexOf(handler));

	/// <summary>Where the search for a handler goes on when a filter has turned the exception down.</summary>
	private static string FilterEndLabel(IRHandler handler) => "nofilter" + HandlerNumber(handler);

	// ---- where exceptions go ----

	/// <summary>The code written from here on is at this place of the method: in the block, or where a leave has got to.</summary>
	private void SetContext(IRBlock anchor, IRProtectedRegion? region, IRHandler? handler)
	{
		contextAnchor = anchor;
		contextRegion = region;
		contextHandler = handler;
		unwindKnown = false;
	}

	/// <summary>The code written from here on passes its exceptions to the pad, or to the caller of the function.</summary>
	private void SetUnwind(string? label)
	{
		unwind = label;
		unwindKnown = true;
	}

	/// <summary>The pad an exception of the code being written goes to; null when it leaves the function.</summary>
	private string? Unwind()
	{
		if (!unwindKnown) SetUnwind(UnwindLabel(contextAnchor!, contextRegion, contextHandler));
		return unwind;
	}

	/// <summary>
	/// The pad an exception goes to that is raised in a part of a region: the protected part when handler is
	/// null. <paramref name="anchor"/> is the block the code is in, or the first block of the region it is in,
	/// directly inside that part.
	/// </summary>
	private string? UnwindLabel(IRBlock anchor, IRProtectedRegion? region, IRHandler? handler)
	{
		while (region != null)
		{
			if (handler == null) return PadLabel(region);

			// the function of a handler ends where the handler does
			if (handler == part.Handler) return null;
			if (filterBlocks.TryGetValue(handler, out var blocks) && blocks.Contains(anchor)) return FilterPadLabel(handler);

			// a handler runs in the context its region is nested in
			anchor = region.TryEntry;
			handler = region.ParentHandler;
			region = region.Parent;
		}
		return part == root && calledByNativeCode ? BarrierLabel() : null;
	}

	private string Pad(string label, Action emit)
	{
		if (part.Pads.Add(label)) part.PendingPads.Enqueue(emit);
		return label;
	}

	private string PadLabel(IRProtectedRegion region)
	{
		string label = "pad" + Number(region.Id);
		part.PadRegions.TryAdd(label, region);
		return Pad(label, () => EmitPad(region));
	}

	private string FilterPadLabel(IRHandler handler)
	{
		string label = "filterpad" + HandlerNumber(handler);
		part.PadRegions.TryAdd(label, null);
		return Pad(label, () => EmitFilterPad(handler));
	}

	private string BarrierLabel()
	{
		part.PadRegions.TryAdd("barrier", null);
		return Pad("barrier", EmitBarrier);
	}

	// ---- landing pads: the unwinder of the Itanium C++ ABI (every system but Windows) ----
	//
	// There a function has no pads the system enters one after the other. An exception arrives at one
	// place, the landing pad of the call it left, and that pad names all the questions the unwinder has to
	// ask on behalf of the function: the filter of every region with catch handlers around the call,
	// innermost first, and whether a finally or fault handler has to run when the exception passes. So the
	// landing pad of a region names what the regions around it in the same function take as well, and its
	// code goes on with theirs: after the block that takes the exception or runs the handler ('.dispatch')
	// comes the '.dispatch' of the region further out, and after the outermost the exception goes on to the
	// caller (resume). The number the unwinder hands the landing pad (the selector) says which filter said
	// yes; 0 when the exception only passes.
	//
	// What a pad names as the type it catches is the filter function itself, the one the pad of Windows
	// names: il2x_unwind_personality of the runtime reads the tables and calls it.

	/// <summary>The filter function of a pad of the function being written, null for one that only runs a handler, and the pad further out.</summary>
	private (string? Filter, string? Outer) PadChain(string label)
	{
		var region = part.PadRegions[label];
		if (region == null) return (state.Runtime.Function(module, "il2x_unwind_catch_all"), null);

		string? outer = UnwindLabel(region.TryEntry, region.Parent, region.ParentHandler);
		return (region.Kind == IRRegionKind.Catch ? RegionFilter(region) : null, outer);
	}

	/// <summary>The function that says whether a region with catch handlers takes an exception.</summary>
	private string RegionFilter(IRProtectedRegion region)
	{
		if (!region.Handlers.Any(handler => handler.Filter != null)) return state.CatchFilter(module, [.. region.Handlers.Select(handler => handler.CatchType!)]);
		if (!part.FilterFunctions.TryGetValue(region, out string? function)) part.FilterFunctions.Add(region, function = FilterFunction(region));
		return function;
	}

	/// <summary>Where the exception and the selector of the landing pad that was reached last are kept.</summary>
	private string LandingSlot(string name, string type, int alignment)
	{
		if (part.Defined.Add(name)) part.Entry.Append("  ").Append(name).Append(" = alloca ").Append(type).Append(", align ").Append(Number(alignment)).Append('\n');
		return name;
	}

	/// <summary>Where the code of a pad goes on when its region does not take the exception: the pad further out, or the caller.</summary>
	private string PassOn(string? outer)
	{
		if (outer != null) return outer + ".dispatch";
		part.Resumes = true;
		return "eh.resume";
	}

	/// <summary>
	/// The landing pad of a region and the start of its code ('.dispatch'). With a filter, the code written
	/// next is run when that filter took the exception, as ordinary code of the function with the exception
	/// in il2x_exception_current; without one, it is run for every exception that arrives.
	/// </summary>
	private void Landing(string label, string? filter, string? outer)
	{
		var clauses = new StringBuilder();
		bool passes = filter == null;
		if (filter != null) clauses.Append("\n          catch ptr ").Append(filter);
		for (string? further = outer; further != null;)
		{
			var (question, next) = PadChain(further);
			if (question != null) clauses.Append("\n          catch ptr ").Append(question);
			else passes = true;
			further = next;
		}
		// 'cleanup' stands in front of the catches
		if (passes) clauses.Insert(0, "\n          cleanup");

		string exception = LandingSlot("%eh.exception", "ptr", 8), selector = LandingSlot("%eh.selector", "i32", 4);
		string name = "%" + label;
		StartBlock(label);
		Raw(name + ".landed = landingpad { ptr, i32 }" + clauses);
		Raw(name + ".exception = extractvalue { ptr, i32 } " + name + ".landed, 0");
		Raw("store ptr " + name + ".exception, ptr " + exception + ", align 8");
		Raw(name + ".selector = extractvalue { ptr, i32 } " + name + ".landed, 1");
		Raw("store i32 " + name + ".selector, ptr " + selector + ", align 4");

		// precise roots: the functions the exception left are gone, and their frames with them. A function
		// without a frame (one native code calls) ends the program at its pad, which drops every frame.
		if (precise) FrameOnlyLine("call void " + state.Runtime.Function(module, "il2x_gc_unwind_shadow") + "(ptr " + Frame + ")");
		Raw("br label %" + label + ".dispatch");
		StartBlock(label + ".dispatch");
		if (filter == null) return;

		Raw(name + ".question = call i32 " + state.Runtime.Function(module, "llvm.eh.typeid.for.p0") + "(ptr " + filter + ")");
		Raw(name + ".answer = load i32, ptr " + selector + ", align 4");
		Raw(name + ".taken = icmp eq i32 " + name + ".answer, " + name + ".question");
		Raw("br i1 " + name + ".taken, label %" + label + ".caught, label %" + PassOn(outer));
		StartBlock(label + ".caught");
		Raw(name + ".arrived = load ptr, ptr " + exception + ", align 8");
		Raw("call void " + state.Runtime.Function(module, "il2x_unwind_landed") + "(ptr " + name + ".arrived)");
	}

	/// <summary>A line that is written as it is: a call that throws nothing stays a call inside a try block.</summary>
	private void Raw(string text)
	{
		if (precise && text.StartsWith("ret ", StringComparison.Ordinal)) BeforeReturn();

		// landing pads: a function whose filter functions were given its memory takes that back
		if (filterBlocks.Count != 0 && !state.WindowsUnwinder && text.StartsWith("ret ", StringComparison.Ordinal))
		{
			code.Append(FiltersOnly).Append("  call void ").Append(state.Runtime.Function(module, "il2x_unwind_frame_pop")).Append("(ptr %eh.frame)\n");
		}
		code.Append("  ").Append(text).Append('\n');
	}

	private static bool IsCall(string text)
	{
		return (text.StartsWith("call ", StringComparison.Ordinal) || text.Contains(" = call ", StringComparison.Ordinal))
			&& !text.Contains("@llvm.", StringComparison.Ordinal);
	}

	/// <summary>The call as an invoke that passes an exception of the callee to the pad; the code goes on in a block of its own.</summary>
	private void Invoke(string text, string pad)
	{
		int call = text.StartsWith("call ", StringComparison.Ordinal) ? 0 : text.IndexOf(" = call ", StringComparison.Ordinal) + 3;
		string next = NewLabel();
		code.Append("  ").Append(text, 0, call).Append("invoke ").Append(text, call + 5, text.Length - call - 5)
			.Append("\n          to label %").Append(next).Append(" unwind label %").Append(pad).Append('\n');
		StartBlock(next);
	}

	// ---- the memory of the function that exception handling uses ----

	/// <summary>
	/// Memory for the handling of a region, in the function the region is in. The function of a handler
	/// inside that region is given its address, as it is given those of the variables.
	/// </summary>
	private string ExceptionSlot(string name, string type, int alignment, IRProtectedRegion region)
	{
		var owner = part;
		while (!Contains(owner, region)) owner = owner.Parent!;
		if (owner.Defined.Add(name))
		{
			// with precise roots, the exception a handler has taken lies in a slot of the frame of the function
			if (precise && type == "ptr") RootSlot(owner, name);
			else owner.Entry.Append("  ").Append(name).Append(" = alloca ").Append(type).Append(", align ").Append(Number(alignment)).Append('\n');
		}
		CaptureFrom(owner, new Capture(name, region, type, alignment));
		return name;
	}

	/// <summary>The region lies in the code the function is written from.</summary>
	private bool Contains(Part function, IRProtectedRegion region)
	{
		if (function.FilterRegion != null) return filterRegions.TryGetValue(region.TryEntry, out var filtered) && filtered == function.FilterRegion;
		return function.Handler == null || IsNestedIn(region, function.Handler);
	}

	/// <summary>The function being written uses memory of a function around it: every function between the two is given the address.</summary>
	private void CaptureFrom(Part owner, Capture capture)
	{
		for (var current = part; current != owner; current = current.Parent!)
		{
			if (current.CapturedNames.Add(capture.Name)) current.Captured.Add(capture);
		}
	}

	/// <summary>Which leave runs a finally handler: the number of its continuation.</summary>
	private string ContinuationSlot(IRProtectedRegion region) => ExceptionSlot("%continuation" + Number(region.Id), "i32", 4, region);

	/// <summary>Which handler of a region with filters has taken the exception: its number, which the filter function of the region stores.</summary>
	private string TakenSlot(IRProtectedRegion region) => ExceptionSlot("%taken" + Number(region.Id), "i32", 4, region);

	/// <summary>The exception a catch handler has taken.</summary>
	private string CaughtSlot(IRHandler handler) => ExceptionSlot("%caught" + HandlerNumber(handler), "ptr", 8, handler.Region);

	private Value LoadCaught(IRHandler handler)
	{
		string result = NewValue();
		Line(result + " = load ptr, ptr " + CaughtSlot(handler) + ", align 8");
		return new Value(result, "ptr");
	}

	/// <summary>The address of a variable of the runtime that every thread has its own copy of in a program with threads.</summary>
	private string ThreadVariable(string name)
	{
		string global = state.Runtime.Global(module, name);
		if (!state.Runtime.IsThreadLocal(name)) return global;

		string address = NewValue();
		Line(address + " = call ptr " + state.Runtime.Function(module, "llvm.threadlocal.address.p0") + "(ptr " + global + ")");
		return address;
	}

	private void EmitThrow(string exception)
	{
		Line("call void " + state.Runtime.Function(module, "il2x_unwind_throw") + "(ptr " + exception + ") #1");
		Line("unreachable");
	}

	/// <summary>The block a check jumps to when it fails: the call of the helper that throws, for the place the check is at.</summary>
	private string ThrowLabel(string name, string helper)
	{
		string? pad = Unwind();
		string label = pad == null ? name : name + "." + pad;
		if (!part.ThrowBlocks.Any(block => block.Label == label)) part.ThrowBlocks.Add((label, helper, pad));
		return label;
	}

	// ---- the blocks of a function ----

	private void EmitBlocks(IEnumerable<IRBlock> blocks)
	{
		foreach (var block in blocks)
		{
			// a fault handler and the filters of a region have functions of their own
			if (IsInFaultHandler(block)) continue;
			if (filterRegions.TryGetValue(block, out var filtered) && filtered != part.FilterRegion) continue;
			StartBlock(BlockLabel(block));
			SetContext(block, block.Region, block.Handler);
			if (liveness != null)
			{
				// a block that ended with a throw left its last values behind
				ForgetInFlight();
				Empty(liveness.DeadAtEntry(block));
				leavingBlock = !hasRegions && block.Terminator is IRThrow ? block : null;
				leavingNoted = false;
			}
			foreach (var statement in block.Statements)
			{
				EmitStatement(statement);
				EndStatement(liveness?.DeadAfter(statement));
				if (precise && TakeCalls() is { } called) statementCalls[statement] = called;
			}
			EmitTerminator(block);
			if (precise && TakeCalls() is { } calledAtEnd) terminatorCalls[block] = calledAtEnd;
			leavingBlock = null;
		}
	}

	/// <summary>What the blocks of the function being written jump to and unwind to: the pads, the ends of the finally handlers and the calls of failed checks.</summary>
	private void FinishPart()
	{
		while (part.PendingPads.Count != 0) part.PendingPads.Dequeue()();
		foreach (var region in part.HandlerEnds) EmitHandlerEnd(region);
		if (part.Resumes)
		{
			StartBlock("eh.resume");
			Raw("%eh.resume.exception = load ptr, ptr %eh.exception, align 8");
			Raw("%eh.resume.selector = load i32, ptr %eh.selector, align 4");
			Raw("%eh.resume.first = insertvalue { ptr, i32 } poison, ptr %eh.resume.exception, 0");
			Raw("%eh.resume.both = insertvalue { ptr, i32 } %eh.resume.first, i32 %eh.resume.selector, 1");
			Raw("resume { ptr, i32 } %eh.resume.both");
		}
		foreach (var (label, helper, pad) in part.ThrowBlocks)
		{
			StartBlock(label);
			SetUnwind(pad);
			Line("call void " + state.Runtime.Function(module, helper) + "() #1");
			Line("unreachable");
		}
	}

	private string Personality() => " " + state.Personality(module);

	// ---- pads ----

	/// <summary>
	/// A pad that takes the exceptions its filter says yes to, and passes the others on. The code that follows
	/// is ordinary code of the function, run when the stack has been unwound to it.
	/// </summary>
	private void StartCatch(string label, string filter, string? next)
	{
		if (state.WindowsUnwinder) code.Append(state.CatchPad(module, label, filter, next));
		else Landing(label, filter, next);
	}

	/// <summary>The exception the pad before this code has taken.</summary>
	private string Caught()
	{
		string exception = NewValue();
		if (precise)
		{
			// what il2x_unwind_caught does, with the frame of this function as the one the thread is back in:
			// the frames of the functions the exception left are still in its list
			string current = ThreadVariable("il2x_exception_current");
			Raw(exception + " = load ptr, ptr " + current + ", align 8");
			Raw("call void " + state.Runtime.Function(module, "il2x_gc_unwind_shadow") + "(ptr " + Frame + ")");
			return exception;
		}
		Raw(exception + " = call ptr " + state.Runtime.Function(module, "il2x_unwind_caught") + "()");
		return exception;
	}

	/// <summary>Where an exception that is raised in the protected part of the region arrives.</summary>
	private void EmitPad(IRProtectedRegion region)
	{
		string label = "pad" + Number(region.Id);

		// where an exception goes that the region does not take, and one of the code that follows the pads
		string? outer = UnwindLabel(region.TryEntry, region.Parent, region.ParentHandler);

		if (region.Kind != IRRegionKind.Catch)
		{
			// The handler runs while the system unwinds the stack, then the exception goes on. The call is
			// never inlined: see the class.
			var handler = UnwindHandlerFunction(region.Handlers[0]);
			if (!state.WindowsUnwinder)
			{
				// the handler runs when the stack is unwound to the function, then the exception goes on;
				// an exception of the handler itself takes its place and arrives further out
				string handlerCall = "void " + handler.Function + "(" + string.Join(", ", handler.Captures.Select(capture => "ptr " + capture.Name)) + ")";
				Landing(label, null, outer);
				if (outer == null)
				{
					Raw("call " + handlerCall);
				}
				else
				{
					Raw("invoke " + handlerCall + "\n          to label %" + label + ".end unwind label %" + outer);
					StartBlock(label + ".end");
				}
				Raw("br label %" + PassOn(outer));
				return;
			}
			string pad = "%" + label + ".pad";
			string call = "void " + handler.Function + "(" + string.Join(", ", handler.Captures.Select(capture => "ptr " + capture.Name)) + ") #3 [ \"funclet\"(token " + pad + ") ]";
			StartBlock(label);
			Raw(pad + " = cleanuppad within none []");
			if (outer == null)
			{
				Raw("call " + call);
			}
			else
			{
				// LLVM reads from the cleanupret which regions the pad lies in: the tables of the function
				// say with it where an exception of the handler itself goes on. A handler that never
				// returns (it always throws) would take the cleanupret away as unreachable, and its
				// exception would pass over the regions around it. So the pad asks a question LLVM cannot
				// answer (il2x_unwind_handlers_run, always 1), and the cleanupret stays reachable.
				Raw("%" + label + ".run = load volatile i8, ptr " + state.Runtime.Global(module, "il2x_unwind_handlers_run") + ", align 1");
				Raw("%" + label + ".runs = icmp ne i8 %" + label + ".run, 0");
				Raw("br i1 %" + label + ".runs, label %" + label + ".handler, label %" + label + ".end");
				StartBlock(label + ".handler");
				Raw("invoke " + call + "\n          to label %" + label + ".end unwind label %" + outer);
				StartBlock(label + ".end");
			}
			Raw("cleanupret from " + pad + " unwind " + (outer != null ? "label %" + outer : "to caller"));
			return;
		}

		if (region.Handlers.Any(handler => handler.Filter != null))
		{
			// The filter function of the region has run the filters and has stored which handler takes the
			// exception, before anything was unwound.
			string function = RegionFilter(region);
			StartCatch(label, function, outer);
			SetUnwind(outer);
			string taken = Caught(), which = NewValue();
			Raw(which + " = load i32, ptr " + TakenSlot(region) + ", align 4");
			var cases = new StringBuilder();
			for (int i = 1; i != region.Handlers.Count; ++i) cases.Append(" i32 ").Append(Number(i)).Append(", label %enter").Append(HandlerNumber(region.Handlers[i]));
			Raw("switch i32 " + which + ", label %enter" + HandlerNumber(region.Handlers[0]) + " [" + cases + " ]");
			foreach (var handler in region.Handlers)
			{
				StartBlock("enter" + HandlerNumber(handler));
				EmitHandlerEntry(handler, taken);
			}
			return;
		}

		// The pad takes what one of the handlers takes, and the code behind it picks the handler: the catch
		// types are compared in the order of the handlers.
		StartCatch(label, state.CatchFilter(module, [.. region.Handlers.Select(handler => handler.CatchType!)]), outer);
		SetUnwind(outer);
		string exception = Caught();

		foreach (var handler in region.Handlers)
		{
			// the last handler is the one left when the pad took the exception
			var catchType = handler.CatchType!;
			if (catchType == types.Object || handler == region.Handlers[^1])
			{
				EmitHandlerEntry(handler, exception);
				return;
			}

			string instance = NewValue(), matches = NewValue();
			string enter = "catch" + HandlerNumber(handler), next = "nocatch" + HandlerNumber(handler);
			Raw(instance + " = call ptr " + state.Runtime.Function(module, InstanceTest(catchType)) + "(ptr " + exception + ", ptr " + state.TypeInfo(module, catchType) + ")");
			Raw(matches + " = icmp ne ptr " + instance + ", null");
			Raw("br i1 " + matches + ", label %" + enter + ", label %" + next);
			StartBlock(enter);
			EmitHandlerEntry(handler, exception);
			StartBlock(next);
		}
	}

	private static string InstanceTest(ResolvedType type) => type.IsInterface ? "il2x_is_instance_of_interface" : "il2x_is_instance_of_class";

	/// <summary>
	/// The filter function of a region with filters (catch ... when): what the system asks while it looks for
	/// the handler of an exception, before anything is unwound, as .NET runs its filters. It goes through
	/// the handlers in their order, compares the catch types and runs the filters, and when one takes the
	/// exception it stores the number of that handler for the code behind the pad.
	///
	/// The filters are code of the method that runs in another function while the method waits in a call, so
	/// they reach the variables of the method through its frame: the function around this one names the
	/// memory (llvm.localescape, <see cref="EntryOf"/>) and this one finds it by number (llvm.localrecover).
	/// LLVM then keeps that memory up to date around every call, and never inlines the function around.
	/// </summary>
	private string FilterFunction(IRProtectedRegion region)
	{
		var (outerPart, outerAnchor, outerRegion, outerHandler, outerUnwind, outerKnown) = (part, contextAnchor, contextRegion, contextHandler, unwind, unwindKnown);
		var function = new Part(outerPart, null, region, outerPart.Function + "__filter" + Number(region.Id));
		part = function;
		SetUnwind(null);

		// an exception of the system that is not one of the program passes
		Raw("%thrown = call ptr " + state.Runtime.Function(module, "il2x_unwind_thrown") + "(ptr %information)");

		// precise roots: a filter can throw and catch exceptions of its own, and the one it is asked about is still on its way
		if (precise) Raw("store ptr %thrown, ptr " + OwnSlot("%gcthrown") + ", align 8");
		Raw("%ours = icmp ne ptr %thrown, null");
		Raw("br i1 %ours, label %search, label %pass");
		StartBlock("search");
		foreach (var handler in region.Handlers)
		{
			string take = "take" + HandlerNumber(handler);
			if (handler.Filter != null)
			{
				// The filter ends with IREndFilter, which takes the exception or comes back here. An exception
				// that leaves a filter means that the handler does not take the exception, like in .NET.
				if (handlersUsingException.Contains(handler)) Raw("store ptr %thrown, ptr " + CaughtSlot(handler) + ", align 8");
				Raw("br label %" + BlockLabel(handler.Filter));
				StartBlock(FilterEndLabel(handler));
				continue;
			}

			var catchType = handler.CatchType!;
			if (catchType == types.Object)
			{
				// the handlers behind a catch of everything are never asked
				Raw("br label %" + take);
				StartBlock("behind" + HandlerNumber(handler));
				continue;
			}

			string instance = NewValue(), matches = NewValue(), next = "nocatch" + HandlerNumber(handler);
			Raw(instance + " = call ptr " + state.Runtime.Function(module, InstanceTest(catchType)) + "(ptr %thrown, ptr " + state.TypeInfo(module, catchType) + ")");
			Raw(matches + " = icmp ne ptr " + instance + ", null");
			Raw("br i1 " + matches + ", label %" + take + ", label %" + next);
			StartBlock(next);
		}
		if (precise) SetThrown("%thrown");
		Raw("br label %pass");
		StartBlock("pass");
		Raw("ret i32 0");
		for (int i = 0; i != region.Handlers.Count; ++i)
		{
			StartBlock("take" + HandlerNumber(region.Handlers[i]));
			Raw("store i32 " + Number(i) + ", ptr " + TakenSlot(region) + ", align 4");
			Raw("call void " + state.Runtime.Function(module, "il2x_unwind_take") + "(ptr %thrown)");
			if (precise) SetThrown("%thrown");
			Raw("ret i32 1");
		}
		EmitBlocks(body.Blocks.Where(block => filterRegions.TryGetValue(block, out var filtered) && filtered == region));
		FinishPart();

		// the memory of the function around this one, found in its frame
		var recover = new StringBuilder();
		if (function.Captured.Count != 0)
		{
			if (state.WindowsUnwinder) recover.Append("  %around = call ptr ").Append(state.Runtime.Function(module, "llvm.eh.recoverfp")).Append("(ptr ").Append(outerPart.Function).Append(", ptr %frame)\n");
			foreach (var capture in function.Captured)
			{
				int index = outerPart.Escaped.IndexOf(capture.Name);
				if (index < 0)
				{
					index = outerPart.Escaped.Count;
					outerPart.Escaped.Add(capture.Name);
				}
				if (!state.WindowsUnwinder)
				{
					// landing pads: the function around this one has put the addresses into an array, which is what this one was given
					recover.Append("  ").Append(capture.Name).Append(".found = getelementptr i8, ptr %frame, i64 ").Append(Number(8 * (index + 1))).Append('\n');
					recover.Append("  ").Append(capture.Name).Append(" = load ptr, ptr ").Append(capture.Name).Append(".found, align 8\n");
					continue;
				}
				string found = "call ptr " + state.Runtime.Function(module, "llvm.localrecover") + "(ptr " + outerPart.Function + ", ptr %around, i32 " + Number(index) + ")";
				if (IsAddressIn(outerPart, capture.Name))
				{
					// what the frame holds is the address the function around was given
					recover.Append("  ").Append(capture.Name).Append(".found = ").Append(found).Append('\n');
					recover.Append("  ").Append(capture.Name).Append(" = load ptr, ptr ").Append(capture.Name).Append(".found, align 8\n");
				}
				else
				{
					recover.Append("  ").Append(capture.Name).Append(" = ").Append(found).Append('\n');
				}
			}
		}

		handlerFunctions.Append("\n; Whether region ").Append(Number(region.Id)).Append(" of ").Append(outerPart.Function)
			.Append(" takes an exception: its filters, which the system runs while it looks for the handler\n");
		handlerFunctions.Append("define internal i32 ").Append(function.Function).Append("(ptr %information, ptr %frame) #0");
		if (function.Pads.Count != 0) handlerFunctions.Append(Personality());
		handlerFunctions.Append(" {\nentry:\n").Append(EntryOf(function, recover.ToString())).Append(CodeOf(function)).Append("}\n");

		(part, contextAnchor, contextRegion, contextHandler, unwind, unwindKnown) = (outerPart, outerAnchor, outerRegion, outerHandler, outerUnwind, outerKnown);
		return function.Function;
	}

	/// <summary>The name is an address the function was given or has found, not memory of its own frame.</summary>
	/// <remarks>
	/// With precise roots every name counts as one: a slot of the frame is an address in an array, and the
	/// others go the same way because of what LLVM 22 makes of a filter function whose entry block the link
	/// has split (the frame is linked there, and the link inlines that call): an address that
	/// llvm.localrecover gives is then computed again in the block that uses it, without the distance of the
	/// frame pointer (TryHandlerLocals, "filter": the filter read other memory for its int variables). A
	/// pointer that is loaded in the entry block is an ordinary value.
	/// </remarks>
	private bool IsAddressIn(Part function, string name) => precise || function.CapturedNames.Contains(name) || addressParameters.Contains(name);

	/// <summary>
	/// The entry block of a function: its memory and, when filter functions inside it reach memory through
	/// its frame, the call that names that memory to them. Only memory of the frame can be named, so an
	/// address the function was given is stored in the frame first.
	/// </summary>
	private string EntryOf(Part function, string found = "")
	{
		var text = new StringBuilder();
		if (precise) text.Append(FramePrologue(function));
		text.Append(function.Entry).Append(found);

		// the frame is linked last: llvm.localescape has to stay in the entry block, and the call that links
		// the frame can become code with branches when the link inlines it
		if (function.Escaped.Count == 0) return precise ? text.Append(FrameLink(function)).ToString() : text.ToString();

		if (!state.WindowsUnwinder)
		{
			// Landing pads: the addresses stand in an array the runtime finds for the filter functions
			// (il2x_unwind_frame_push), whose first element is the runtime's own.
			text.Append("  %eh.frame = alloca [").Append(Number(function.Escaped.Count + 1)).Append(" x ptr], align 8\n");
			for (int i = 0; i != function.Escaped.Count; ++i)
			{
				string element = "%eh.frame." + Number(i);
				text.Append("  ").Append(element).Append(" = getelementptr i8, ptr %eh.frame, i64 ").Append(Number(8 * (i + 1))).Append('\n');
				text.Append("  store ptr ").Append(function.Escaped[i]).Append(", ptr ").Append(element).Append(", align 8\n");
			}
			text.Append("  call void ").Append(state.Runtime.Function(module, "il2x_unwind_frame_push")).Append("(ptr %eh.frame)\n");
			if (precise) text.Append(FrameLink(function));
			return text.ToString();
		}

		var named = new List<string>();
		foreach (string name in function.Escaped)
		{
			if (!IsAddressIn(function, name))
			{
				named.Add("ptr " + name);
				continue;
			}
			text.Append("  ").Append(name).Append(".kept = alloca ptr, align 8\n");
			text.Append("  store ptr ").Append(name).Append(", ptr ").Append(name).Append(".kept, align 8\n");
			named.Add("ptr " + name + ".kept");
		}
		text.Append("  call void (...) ").Append(state.Runtime.Function(module, "llvm.localescape")).Append('(').Append(string.Join(", ", named)).Append(")\n");
		if (precise) text.Append(FrameLink(function));
		return text.ToString();
	}

	private void EmitHandlerEntry(IRHandler handler, string exception)
	{
		// handlers that ignore the exception object ('catch (X)' without a variable) do not need it stored
		if (handlersUsingException.Contains(handler)) Raw("store ptr " + exception + ", ptr " + CaughtSlot(handler) + ", align 8");

		// precise roots: the exception has arrived, and only the handler keeps it alive from here on
		if (precise) SetThrown("null");
		Raw("br label %" + BlockLabel(handler.Entry));
	}

	/// <summary>Where an exception arrives that leaves a filter: the handler does not take the exception the filter was asked about.</summary>
	private void EmitFilterPad(IRHandler handler)
	{
		StartCatch("filterpad" + HandlerNumber(handler), state.CatchFilter(module, [types.Object]), null);
		Caught();
		Raw("br label %" + FilterEndLabel(handler));
	}

	/// <summary>Where an exception arrives that leaves a method native code called: it ends the program (il2x_callback_enter of the runtime).</summary>
	private void EmitBarrier()
	{
		StartCatch("barrier", state.CatchFilter(module, [types.Object]), null);
		Raw("call void " + state.Runtime.Function(module, "il2x_unwind_unhandled") + "() #1");
		Raw("unreachable");
	}

	// ---- the function of a handler ----

	/// <summary>
	/// The function that runs a finally or fault handler while an exception unwinds the stack. It takes the
	/// addresses of the memory of the functions around it that the handler uses, under the names that memory
	/// has there, so the code of the handler reads the same in both.
	///
	/// The handler may throw and catch exceptions of its own while the one that runs it is on its way to a
	/// catch that has already taken it (il2x_unwind_catch_class): what that catch will read is put back when
	/// the handler ends.
	/// </summary>
	private UnwindHandler UnwindHandlerFunction(IRHandler handler)
	{
		if (unwindHandlers.TryGetValue(handler, out var known))
		{
			// the handler is inside another one, which is written twice: the same function, called from both
			foreach (var capture in known.Captures)
			{
				if (capture.Region == null) CaptureFrom(root, capture);
				else ExceptionSlot(capture.Name, capture.Type, capture.Alignment, capture.Region);
			}
			return known;
		}

		var region = handler.Region;
		string name = state.Names.Method(method) + "__unwind" + Number(region.Id);
		var (outerPart, outerAnchor, outerRegion, outerHandler, outerUnwind, outerKnown) = (part, contextAnchor, contextRegion, contextHandler, unwind, unwindKnown);

		part = new Part(outerPart, handler, null, "@" + name);
		SetUnwind(null);
		Line("%unwinding = load ptr, ptr " + ThreadVariable("il2x_exception_current") + ", align 8");

		// precise roots: the handler can throw and catch exceptions of its own, and the one that runs it is still on its way
		if (precise) Raw("store ptr %unwinding, ptr " + OwnSlot("%gcunwinding") + ", align 8");
		Line("br label %" + BlockLabel(handler.Entry));
		EmitBlocks(body.Blocks.Where(block => IsInside(block, region, handler)));
		FinishPart();

		handlerFunctions.Append("\n; The ").Append(region.Kind == IRRegionKind.Fault ? "fault" : "finally").Append(" handler of region ").Append(Number(region.Id))
			.Append(" of the method above, as an exception runs it\n");
		handlerFunctions.Append("define internal void @").Append(name).Append('(').Append(string.Join(", ", part.Captured.Select(capture => "ptr " + capture.Name))).Append(')')
			.Append(part.Escaped.Count != 0 ? " #2" : " #0");
		if (part.Pads.Count != 0) handlerFunctions.Append(Personality());
		handlerFunctions.Append(" {\nentry:\n").Append(EntryOf(part)).Append(CodeOf(part)).Append("}\n");

		var result = new UnwindHandler("@" + name, part.Captured);
		unwindHandlers.Add(handler, result);
		(part, contextAnchor, contextRegion, contextHandler, unwind, unwindKnown) = (outerPart, outerAnchor, outerRegion, outerHandler, outerUnwind, outerKnown);
		return result;
	}

	// ---- leaving ----

	/// <summary>
	/// A leave runs the finally handler of every try block it exits: it stores which continuation to resume
	/// and jumps to the handler, and the rest of the leave is that continuation, which the end of the handler
	/// jumps to.
	/// </summary>
	private void EmitLeave(IRBlock from, IRBlock to)
	{
		var region = from.Region;
		var handler = from.Handler;
		while (region != null && !IsInside(to, region, handler))
		{
			if (handler == null)
			{
				if (region.Kind == IRRegionKind.Finally)
				{
					if (!part.Continuations.TryGetValue(region, out var list)) part.Continuations.Add(region, list = []);
					string continuation = "leave" + Number(region.Id) + "." + Number(list.Count);
					Line("store i32 " + Number(list.Count) + ", ptr " + ContinuationSlot(region) + ", align 4");
					list.Add(continuation);
					Line("br label %" + BlockLabel(region.Handlers[0].Entry));
					StartBlock(continuation);
				}
			}
			else if (handler.CatchType == null)
			{
				throw new CompilationException("A finally handler cannot be left with a jump");
			}

			// what follows is outside the region
			SetContext(region.TryEntry, region.Parent, region.ParentHandler);
			handler = region.ParentHandler;
			region = region.Parent;
		}

		// a leave can be the only way back to the start of a loop ('continue' inside a try block)
		EmitSafepointIfBackEdge(from, to);
		Line("br label %" + BlockLabel(to));
	}

	private static string HandlerEndLabel(IRProtectedRegion region) => "endfinally" + Number(region.Id);

	/// <summary>The end of a finally or fault handler.</summary>
	private void EmitEndFinally(IRProtectedRegion region)
	{
		if (part.Handler?.Region == region)
		{
			// the exception that ran the handler goes on
			Line("store ptr %unwinding, ptr " + ThreadVariable("il2x_exception_current") + ", align 8");

			// Landing pads: the functions the exception came through are gone when the handler runs, and with
			// them what kept its object alive while the handler threw and caught exceptions of its own.
			if (precise || (!state.WindowsUnwinder && state.PortableGc)) SetThrown("%unwinding");
			Line("ret void");
			return;
		}

		// where the handler goes on is only known when every leave of the function is written
		if (!part.HandlerEnds.Contains(region)) part.HandlerEnds.Add(region);
		Line("br label %" + HandlerEndLabel(region));
	}

	/// <summary>What follows a finally handler that a leave ran: the rest of that leave.</summary>
	private void EmitHandlerEnd(IRProtectedRegion region)
	{
		StartBlock(HandlerEndLabel(region));
		if (!part.Continuations.TryGetValue(region, out var list) || list.Count == 0)
		{
			// nothing leaves the try block: only an exception ends it, and that runs the function of the handler
			Raw("unreachable");
			return;
		}
		if (list.Count == 1)
		{
			Raw("br label %" + list[0]);
			return;
		}

		string continuation = NewValue();
		Raw(continuation + " = load i32, ptr " + ContinuationSlot(region) + ", align 4");
		var cases = new StringBuilder();
		for (int i = 1; i != list.Count; ++i) cases.Append(" i32 ").Append(Number(i)).Append(", label %").Append(list[i]);
		Raw("switch i32 " + continuation + ", label %" + list[0] + " [" + cases + " ]");
	}

	/// <summary>The end of a filter: its handler takes the exception, or the filter function of the region goes on with the next handler (<see cref="FilterFunction"/>).</summary>
	private void EmitEndFilter(IREndFilter endFilter)
	{
		var handler = endFilter.Handler;
		string taken = Condition(endFilter.Value);
		EndStatement(null);
		Line("br i1 " + taken + ", label %take" + HandlerNumber(handler) + ", label %" + FilterEndLabel(handler));
	}
}
