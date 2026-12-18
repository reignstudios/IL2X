using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Protected regions: try with catch, finally, fault and filter.
///
/// They work as on the C target, with the exception frames of the runtime (il2x_exception_frame) and
/// setjmp/longjmp. A region is entered through code that links a frame of the function into the chain of
/// the thread and calls setjmp for it; il2x_throw unlinks the innermost frame and jumps to its setjmp, which
/// returns a second time, and the code behind it picks the handler. A leave unlinks the frames of the
/// regions it exits and runs their finally handlers on the way.
///
/// What comes back from setjmp the second time is the function as it was at the first return, except for
/// memory. LLVM keeps the slots of variables in registers where it can, and a register then holds what the
/// variable was when the region was entered. So a variable that is written inside a region or a handler is
/// read and written as volatile, which keeps it in its slot; and the slots of structs and of variables
/// whose address is taken are made known to the frames (their 'locals' member), so that LLVM has to take
/// every call for one that reads and writes them. The same two measures as in the C emitter, for the same
/// variables.
/// </summary>
internal sealed partial class LlvmMethodEmitter
{
	/// <summary>The addresses of the slots that the exception frames of the function are told of.</summary>
	private const string HandlerLocals = "%handlerlocals";

	private readonly HashSet<IRVariable> volatileVariables = [];
	private readonly List<IRVariable> escapedVariables = [];
	private readonly HashSet<IRHandler> handlersUsingException = [];

	/// <summary>The regions whose entry code is jumped to, and those of them that still have to be written.</summary>
	private readonly HashSet<IRProtectedRegion> requestedEntries = [];
	private readonly Queue<IRProtectedRegion> pendingEntries = new();

	/// <summary>For a region with a finally handler: where each leave that runs the handler goes on after it, by the number the leave stores.</summary>
	private readonly Dictionary<IRProtectedRegion, List<string>> continuations = [];

	/// <summary>The regions with a finally or fault handler whose end is jumped to.</summary>
	private readonly List<IRProtectedRegion> handlerEnds = [];

	private readonly HashSet<string> exceptionSlots = new(StringComparer.Ordinal);

	// ---- which variables a handler can see changed ----

	/// <summary>
	/// The parameters and locals that need care in a method with protected regions (see the class). Temporaries
	/// and stack slots never carry a value from a protected part into a handler.
	/// </summary>
	private void FindHandlerVariables()
	{
		if (body.Regions.Count == 0) return;

		foreach (var node in body.AllNodes())
		{
			if (node is IRCaughtException caught) handlersUsingException.Add(caught.Handler);
			else if (node is IRRethrow rethrow) handlersUsingException.Add(rethrow.Handler);
		}

		foreach (var block in body.Blocks)
		{
			if (block.Region == null) continue;
			foreach (var statement in block.Statements)
			{
				if (statement is IRAssign { Target.Kind: IRVariableKind.Parameter or IRVariableKind.Local } assign) volatileVariables.Add(assign.Target);
			}
		}

		// Every struct, without asking where it is written, and every variable whose address is taken: what is
		// read or written through an address is not volatile, however the variable itself is accessed.
		foreach (var variable in body.Parameters.Concat(body.Locals))
		{
			if (!LlvmEmitState.IsInMemory(state.ValueType(variable.Type)) && !variable.IsAddressTaken) continue;
			volatileVariables.Remove(variable);
			escapedVariables.Add(variable);
		}
		if (escapedVariables.Count == 0) return;

		// the frames get the address of this array: whoever has a frame can reach every slot it names
		string count = Number(escapedVariables.Count);
		var stores = new StringBuilder();
		for (int i = 0; i != escapedVariables.Count; ++i)
		{
			string slot = Slot(escapedVariables[i]);
			string element = HandlerLocals + "." + Number(i);
			stores.Append("  ").Append(element).Append(" = getelementptr ptr, ptr ").Append(HandlerLocals).Append(", i64 ").Append(Number(i)).Append('\n');
			stores.Append("  store ptr ").Append(slot).Append(", ptr ").Append(element).Append(", align 8\n");
		}
		entry.Append("  ").Append(HandlerLocals).Append(" = alloca [").Append(count).Append(" x ptr], align 8\n").Append(stores);
	}

	private Value LoadVariable(IRVariable variable)
	{
		string slot = Slot(variable);
		int alignment = state.Layout.AlignOf(variable.Type);
		if (!volatileVariables.Contains(variable)) return Load(slot, variable.Type, alignment);
		return LoadVolatile(slot, state.ValueType(variable.Type), alignment);
	}

	private void StoreVariable(IRVariable variable, Value value)
	{
		string slot = Slot(variable);
		int alignment = state.Layout.AlignOf(variable.Type);
		if (!volatileVariables.Contains(variable)) Store(value, slot, alignment);
		else StoreVolatile(value, slot, alignment);
	}

	private Value LoadVolatile(string address, string type, int alignment)
	{
		string result = NewValue();
		Line(result + " = load volatile " + type + ", ptr " + address + ", align " + Number(alignment));
		return new Value(result, type);
	}

	private void StoreVolatile(Value value, string address, int alignment)
	{
		Line("store volatile " + value.Type + " " + value.Text + ", ptr " + address + ", align " + Number(alignment));
	}

	// ---- where jumps go ----

	/// <summary>The block is in the protected part of the region (possibly nested deeper inside it).</summary>
	private static bool InTry(IRBlock block, IRProtectedRegion region)
	{
		var current = block.Region;
		var handler = block.Handler;
		while (current != null)
		{
			if (current == region) return handler == null;
			handler = current.ParentHandler;
			current = current.Parent;
		}
		return false;
	}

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

	/// <summary>
	/// The label a jump to a block goes to. Protected regions can only be entered through their first block;
	/// when the jump comes from outside, it goes to the code that enters the outermost region being entered.
	/// </summary>
	private string Target(IRBlock? from, IRBlock to)
	{
		IRProtectedRegion? outermost = null;
		var region = to.Region;
		var handler = to.Handler;
		while (region != null)
		{
			if (handler == null && region.TryEntry == to && (from == null || !InTry(from, region))) outermost = region;
			handler = region.ParentHandler;
			region = region.Parent;
		}
		return outermost != null ? EntryLabel(outermost) : BlockLabel(to);
	}

	/// <summary>The label of the code that enters a region, which is written when something jumps to it.</summary>
	private string EntryLabel(IRProtectedRegion region)
	{
		if (requestedEntries.Add(region)) pendingEntries.Enqueue(region);
		return "try" + Number(region.Id);
	}

	/// <summary>The first block of a handler; the handler runs in the context its region is nested in.</summary>
	private string HandlerLabel(IRHandler handler) => Target(handler.Region.TryEntry, handler.Entry);

	private static string HandlerNumber(IRHandler handler) => Number(handler.Region.Id) + "_" + Number(handler.Region.Handlers.IndexOf(handler));

	/// <summary>Where the search for a handler goes on when a filter has turned the exception down.</summary>
	private static string FilterEndLabel(IRHandler handler) => "nofilter" + HandlerNumber(handler);

	// ---- the memory of the function that exception handling uses ----

	private string ExceptionSlot(string name, string type, int alignment)
	{
		if (exceptionSlots.Add(name)) entry.Append("  ").Append(name).Append(" = alloca ").Append(type).Append(", align ").Append(Number(alignment)).Append('\n');
		return name;
	}

	private string Frame(string name)
	{
		state.Runtime.UseExceptionFrames();
		return ExceptionSlot(name, "[" + Number(LlvmLayout.ExceptionFrameSize) + " x i8]", LlvmLayout.ExceptionFrameAlignment);
	}

	private string RegionFrame(IRProtectedRegion region) => Frame("%frame" + Number(region.Id));

	private string FilterFrame(IRHandler handler) => Frame("%filterframe" + HandlerNumber(handler));

	// What handlers keep of an exception is volatile like the variables: a region nested in a handler comes
	// back to code that reads it.

	/// <summary>The exception that runs a finally or fault handler, which goes on when the handler ends.</summary>
	private string PendingSlot(IRProtectedRegion region) => ExceptionSlot("%pending" + Number(region.Id), "ptr", 8);

	/// <summary>Which leave runs a finally handler (the number of its continuation), or -1 for an exception.</summary>
	private string ContinuationSlot(IRProtectedRegion region) => ExceptionSlot("%continuation" + Number(region.Id), "i32", 4);

	/// <summary>The exception a catch handler has taken.</summary>
	private string CaughtSlot(IRHandler handler) => ExceptionSlot("%caught" + HandlerNumber(handler), "ptr", 8);

	/// <summary>The address of a variable of the runtime that every thread has its own copy of in a program with threads.</summary>
	private string ThreadVariable(string name)
	{
		string global = state.Runtime.Global(module, name);
		if (!state.Runtime.IsThreadLocal(name)) return global;

		string address = NewValue();
		Line(address + " = call ptr " + state.Runtime.Function(module, "llvm.threadlocal.address.p0") + "(ptr " + global + ")");
		return address;
	}

	// ---- frames ----

	/// <summary>
	/// IL2X_EXCEPTION_FRAME_PUSH and setjmp: links the frame into the chain of the thread and marks the point
	/// an exception that unwinds to it continues at, which is <paramref name="landing"/>. The frame has been
	/// unlinked by then (il2x_throw).
	/// </summary>
	private void EmitFramePush(string frame, string start, string landing)
	{
		string top = ThreadVariable("il2x_exception_frame_top");
		string previous = NewValue(), checkpoint = NewValue();
		Line(previous + " = load ptr, ptr " + top + ", align 8");
		Line("store ptr " + previous + ", ptr " + frame + ", align 8");
		Line(checkpoint + " = call ptr " + state.Runtime.Function(module, "il2x_gc_shadow_checkpoint") + "()");
		Line("store ptr " + checkpoint + ", ptr " + Offset(frame, LlvmLayout.ExceptionFrameShadowOffset) + ", align 8");
		if (escapedVariables.Count != 0) Line("store ptr " + HandlerLocals + ", ptr " + Offset(frame, LlvmLayout.ExceptionFrameLocalsOffset) + ", align 8");
		Line("store ptr " + frame + ", ptr " + top + ", align 8");

		string context = Offset(frame, LlvmLayout.ExceptionFrameContextOffset);
		string stack = NewValue(), again = NewValue(), first = NewValue();
		Line(stack + " = call ptr " + state.Runtime.Function(module, "llvm.frameaddress.p0") + "(i32 0)");
		Line(again + " = call i32 " + state.Runtime.Function(module, "_setjmp") + "(ptr " + context + ", ptr " + stack + ") returns_twice");
		Line(first + " = icmp eq i32 " + again + ", 0");
		Line("br i1 " + first + ", label %" + start + ", label %" + landing);
	}

	/// <summary>IL2X_EXCEPTION_FRAME_POP: the frame leaves the chain of the thread.</summary>
	private void EmitFramePop(string frame)
	{
		string previous = NewValue();
		Line(previous + " = load ptr, ptr " + frame + ", align 8");
		Line("store ptr " + previous + ", ptr " + ThreadVariable("il2x_exception_frame_top") + ", align 8");
	}

	private void EmitThrow(string exception)
	{
		Line("call void " + state.Runtime.Function(module, "il2x_throw") + "(ptr " + exception + ") #1");
		Line("unreachable");
	}

	// ---- regions ----

	/// <summary>Writes the code that enters the regions something jumps into, and the ends of their handlers.</summary>
	private void EmitRegionCode()
	{
		while (pendingEntries.Count != 0) EmitRegionEntry(pendingEntries.Dequeue());
		foreach (var region in handlerEnds) EmitHandlerEnd(region);
	}

	/// <summary>
	/// The code that enters a protected region, and where an exception that unwinds to the region arrives:
	/// the code that picks the handler.
	/// </summary>
	private void EmitRegionEntry(IRProtectedRegion region)
	{
		string id = Number(region.Id);
		string frame = RegionFrame(region);

		// a region starting at the same block directly inside this one is entered right after
		var inner = body.Regions.FirstOrDefault(candidate =>
			candidate.Parent == region && candidate.ParentHandler == null && candidate.TryEntry == region.TryEntry);
		string start = inner != null ? EntryLabel(inner) : BlockLabel(region.TryEntry);
		string landing = "try" + id + ".unwind";

		StartBlock("try" + id);
		EmitFramePush(frame, start, landing);

		StartBlock(landing);
		string exception = NewValue();
		Line(exception + " = load ptr, ptr " + ThreadVariable("il2x_exception_current") + ", align 8");

		if (region.Kind != IRRegionKind.Catch)
		{
			// finally and fault handlers run, then the exception continues at the end of the handler
			StoreVolatile(new Value(exception, "ptr"), PendingSlot(region), 8);
			if (region.Kind == IRRegionKind.Finally) StoreVolatile(new Value("-1", "i32"), ContinuationSlot(region), 4);
			Line("br label %" + HandlerLabel(region.Handlers[0]));
			return;
		}

		foreach (var handler in region.Handlers)
		{
			if (handler.Filter != null)
			{
				// The filter runs with a frame of its own: an exception that leaves a filter means that the
				// handler does not take the exception, like in .NET. The filter ends with IREndFilter.
				// (Filters run when the exception arrives here, not before the unwinding: see IRHandler.Filter.)
				string caught = CaughtSlot(handler);
				StoreVolatile(new Value(exception, "ptr"), caught, 8);
				EmitFramePush(FilterFrame(handler), Target(region.TryEntry, handler.Filter), FilterEndLabel(handler));
				StartBlock(FilterEndLabel(handler));
				// a filter can throw and catch exceptions of its own: this one is taken from where it was kept
				exception = LoadVolatile(caught, "ptr", 8).Text;
				continue;
			}

			var catchType = handler.CatchType!;
			if (catchType == types.Object)
			{
				EmitHandlerEntry(handler, exception);
				return;
			}

			string test = catchType.IsInterface ? "il2x_is_instance_of_interface" : "il2x_is_instance_of_class";
			string instance = NewValue(), matches = NewValue();
			string enter = "catch" + HandlerNumber(handler), next = "nocatch" + HandlerNumber(handler);
			Line(instance + " = call ptr " + state.Runtime.Function(module, test) + "(ptr " + exception + ", ptr " + state.TypeInfo(module, catchType) + ")");
			Line(matches + " = icmp ne ptr " + instance + ", null");
			Line("br i1 " + matches + ", label %" + enter + ", label %" + next);
			StartBlock(enter);
			EmitHandlerEntry(handler, exception);
			StartBlock(next);
		}

		// no handler matched: keep unwinding
		EmitThrow(exception);
	}

	private void EmitHandlerEntry(IRHandler handler, string exception)
	{
		// handlers that ignore the exception object ('catch (X)' without a variable) do not need it stored
		if (handlersUsingException.Contains(handler)) StoreVolatile(new Value(exception, "ptr"), CaughtSlot(handler), 8);
		Line("br label %" + HandlerLabel(handler));
	}

	/// <summary>
	/// A leave unlinks the frame of every protected part it exits. When it exits a try/finally, the handler
	/// runs first: the leave stores which continuation to resume and jumps to the handler, and the rest of the
	/// leave is that continuation, which the end of the handler jumps to.
	/// </summary>
	private void EmitLeave(IRBlock from, IRBlock to)
	{
		var region = from.Region;
		var handler = from.Handler;
		while (region != null && !IsInside(to, region, handler))
		{
			if (handler == null)
			{
				EmitFramePop(RegionFrame(region));

				if (region.Kind == IRRegionKind.Finally)
				{
					if (!continuations.TryGetValue(region, out var list)) continuations.Add(region, list = []);
					string continuation = "leave" + Number(region.Id) + "." + Number(list.Count);
					StoreVolatile(new Value(Number(list.Count), "i32"), ContinuationSlot(region), 4);
					list.Add(continuation);
					Line("br label %" + HandlerLabel(region.Handlers[0]));
					StartBlock(continuation);
				}
			}
			else if (handler.CatchType == null)
			{
				throw new CompilationException("A finally handler cannot be left with a jump");
			}

			handler = region.ParentHandler;
			region = region.Parent;
		}

		// a leave can be the only way back to the start of a loop ('continue' inside a try block)
		EmitSafepointIfBackEdge(from, to);
		Line("br label %" + Target(from, to));
	}

	private static string HandlerEndLabel(IRProtectedRegion region) => "endfinally" + Number(region.Id);

	/// <summary>The end of a finally or fault handler. Where it goes on is only known when every leave of the method is written.</summary>
	private void EmitEndFinally(IRProtectedRegion region)
	{
		if (!handlerEnds.Contains(region)) handlerEnds.Add(region);
		Line("br label %" + HandlerEndLabel(region));
	}

	/// <summary>
	/// What follows a finally or fault handler: the rest of the leave that ran it, or the exception that ran it
	/// goes on to the next frame.
	/// </summary>
	private void EmitHandlerEnd(IRProtectedRegion region)
	{
		StartBlock(HandlerEndLabel(region));
		if (continuations.TryGetValue(region, out var list) && list.Count != 0)
		{
			string continuation = LoadVolatile(ContinuationSlot(region), "i32", 4).Text;
			var cases = new StringBuilder();
			for (int i = 0; i != list.Count; ++i) cases.Append(" i32 ").Append(Number(i)).Append(", label %").Append(list[i]);
			string unwind = HandlerEndLabel(region) + ".unwind";
			Line("switch i32 " + continuation + ", label %" + unwind + " [" + cases + " ]");
			StartBlock(unwind);
		}
		EmitThrow(LoadVolatile(PendingSlot(region), "ptr", 8).Text);
	}

	/// <summary>The end of a filter, which ran with a frame of its own (see <see cref="EmitRegionEntry"/>).</summary>
	private void EmitEndFilter(IREndFilter endFilter)
	{
		var handler = endFilter.Handler;
		// the code that goes on with the next handler belongs to the entry of the region
		EntryLabel(handler.Region);

		EmitFramePop(FilterFrame(handler));
		string taken = Condition(endFilter.Value);
		Line("br i1 " + taken + ", label %" + HandlerLabel(handler) + ", label %" + FilterEndLabel(handler));
	}
}
