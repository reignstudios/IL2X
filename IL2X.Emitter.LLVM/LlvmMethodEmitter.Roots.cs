using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Precise roots (<c>--gc-roots precise</c>): the function of a method tells the collector which references it
/// holds, and the collector does not read its stack. Without the option nothing of this file writes a line.
///
/// A function that can reach a collection has a frame (il2x_gc_frame of the runtime), linked into the list
/// of the thread while the function runs. The frame names
///  * slots: one for every variable that holds a reference or a managed address. The slot is the variable:
///    its name is an address in the array of slots in place of an alloca, and every read and write of the
///    variable is one of the slot.
///  * typed roots: the variables and temporaries of struct types with references, where they lie, with the
///    offsets of their references.
///
/// A function that calls nothing a collection can start in has no frame: nothing can collect while its
/// values are in use. Whether a function needs one is only known when its code is written, so what belongs
/// to the frame alone is written behind a marker and kept or dropped at the end (<see cref="CodeOf"/>).
///
/// What a statement holds between two of its calls is not in a variable: the receiver that was read before
/// an argument is evaluated, the address of a field of an object. Every such value is noted when its
/// expression has been evaluated and forgotten when the expression it is an operand of has (<see cref="Expr"/>);
/// before a call, the ones noted are written into slots of the frame that statements share, and those are
/// emptied when the statement ends. A call of a method of the program by name is the exception for its own
/// arguments: the callee writes its parameters into its frame before anything can collect, so that an
/// argument that is nowhere else is alive only as long as the callee uses it.
///
/// A variable is emptied behind the statement that used it last (<see cref="LlvmRootLiveness"/>), unless its
/// address was taken.
///
/// The runtime keeps every object it creates in a list of the thread until the code that asked for it has
/// stored it (the retain stack of il2x_gc_portable.c). The functions written here need nothing of that list,
/// since a value is in a slot before the next call, so they cut the list back to where it was when they
/// began: behind a statement that called something, before a method of the program is called by name, and
/// before they return.
///
/// Exceptions: the object on its way is the thread's "thrown" root from the throw on. A filter function and
/// the function of a finally handler keep it in a slot of their own frame while they run, since code in them
/// can throw and catch other exceptions, and name it again when they end. A catch sets the list of frames
/// back to its own function (the frames of the functions the exception left are still linked), stores the
/// exception in the slot of the handler and takes the "thrown" root away.
/// </summary>
internal sealed partial class LlvmMethodEmitter
{
	/// <summary>Starts a line that is only part of a function with a frame.</summary>
	private const string FrameOnly = ";@gc ";

	private const string Frame = "%gcframe";

	/// <summary>A value a statement has computed and not yet used up.</summary>
	private sealed class InFlight(string text)
	{
		public string Text { get; } = text;
		public bool Kept { get; set; }
	}

	private readonly bool precise;
	private LlvmRootLiveness? liveness;

	private readonly List<InFlight> inFlight = [];

	/// <summary>The values in flight from this one on are the arguments of a call whose callee keeps them itself; -1 for any other call.</summary>
	private int consumedFrom = -1;

	/// <summary>How many of the slots that statements share the statement being written has used.</summary>
	private int scratchUsed;

	/// <summary>Something was called since the list of retained objects was last cut back.</summary>
	private bool retainsPossible;

	/// <summary>The temporaries with references the statement being written has used: emptied when it ends.</summary>
	private readonly List<(string Memory, int Size)> statementTemporaries = [];

	/// <summary>The names of the memory of the method: its variables and temporaries. An address of it keeps no object alive.</summary>
	private readonly HashSet<string> ownMemory = new(StringComparer.Ordinal);

	private static bool IsRootValue(ResolvedType type) => type.IsObjectReference || type.Kind == ResolvedTypeKind.ByRef;

	private static bool IsRootStruct(ResolvedType type) => type.Kind == ResolvedTypeKind.Struct && type.ContainsReferences;

	/// <summary>
	/// A variable the frame holds and that is emptied when nothing reads it any more: one whose address nobody
	/// has, and that is not pinned (the program holds the address of a pinned object as a number).
	/// </summary>
	private static bool IsTracked(IRVariable variable) => !variable.IsAddressTaken && !variable.IsPinned && (IsRootValue(variable.Type) || IsRootStruct(variable.Type));

	/// <summary>The function has a frame. The function of the method has none when it has no handlers and calls nothing a collection can start in.</summary>
	private bool HasFrame(Part function) => function != root || body.Regions.Count != 0 || function.NeedsFrame;

	// ---- the memory of the frame ----

	/// <summary>A slot of the frame of a function under a name, which is used like the name of an alloca.</summary>
	private void RootSlot(Part function, string name)
	{
		if (!function.RootSlotNames.Add(name)) return;
		function.RootSlots.Add(name);
		ownMemory.Add(name);
	}

	/// <summary>A slot of the function being written that no variable stands for.</summary>
	private string OwnSlot(string name)
	{
		RootSlot(part, name);
		return name;
	}

	/// <summary>Memory of a function for a value of a type: when the type has references, the frame names it, and it starts as zero.</summary>
	private void RootMemory(Part function, string memory, ResolvedType type, bool zero)
	{
		ownMemory.Add(memory);
		if (!IsRootStruct(type)) return;
		function.TypedRoots.Add((memory, type));
		if (zero)
		{
			function.Entry.Append("  call void ").Append(state.Runtime.Function(module, "llvm.memset.p0.i64")).Append("(ptr ").Append(memory).Append(", i8 0, i64 ")
				.Append(Number(state.Layout.SizeOf(type))).Append(", i1 false)\n");
		}
	}

	/// <summary>The start of the entry block of a function: the frame and its slots, or plain memory for them in a function without a frame.</summary>
	private string FramePrologue(Part function)
	{
		var text = new StringBuilder();
		if (!HasFrame(function))
		{
			foreach (string name in function.RootSlots) text.Append("  ").Append(name).Append(" = alloca ptr, align 8\n");
			return text.ToString();
		}

		state.Runtime.UseRootFrames();
		int count = function.RootSlots.Count, typed = function.TypedRoots.Count;
		text.Append("  ").Append(Frame).Append(" = alloca [").Append(Number(LlvmRuntime.RootFrameSize)).Append(" x i8], align 8\n");
		text.Append("  ").Append(Frame).Append(".base = getelementptr inbounds i8, ptr ").Append(Frame).Append(", i64 ").Append(Number(LlvmRuntime.RootFrameRetainBase)).Append('\n');
		if (count != 0)
		{
			text.Append("  %gcslots = alloca [").Append(Number(count)).Append(" x ptr], align 8\n");
			text.Append("  call void ").Append(state.Runtime.Function(module, "llvm.memset.p0.i64")).Append("(ptr %gcslots, i8 0, i64 ").Append(Number(8L * count)).Append(", i1 false)\n");
			for (int i = 0; i != count; ++i)
			{
				text.Append("  ").Append(function.RootSlots[i]).Append(" = getelementptr inbounds ptr, ptr %gcslots, i64 ").Append(Number(i)).Append('\n');
			}
		}
		if (typed != 0) text.Append("  %gctyped = alloca [").Append(Number((long)typed * LlvmRuntime.TypedRootSize)).Append(" x i8], align 8\n");
		return text.ToString();
	}

	/// <summary>The end of the entry block of a function with a frame: the frame is filled in and linked. The parameters are in their slots by then.</summary>
	private string FrameLink(Part function)
	{
		if (!HasFrame(function)) return "";

		var text = new StringBuilder();
		int count = function.RootSlots.Count, typed = function.TypedRoots.Count;

		void Member(string name, string address, long offset, string type, string value)
		{
			text.Append("  ").Append(name).Append(" = getelementptr inbounds i8, ptr ").Append(address).Append(", i64 ").Append(Number(offset)).Append('\n');
			text.Append("  store ").Append(type).Append(' ').Append(value).Append(", ptr ").Append(name).Append(", align ").Append(type == "ptr" ? "8" : "4").Append('\n');
		}

		Member(Frame + ".count", Frame, LlvmRuntime.RootFrameCount, "i32", state.NoRootSlots ? "0" : Number(count));
		Member(Frame + ".slots", Frame, LlvmRuntime.RootFrameSlots, "ptr", count != 0 ? "%gcslots" : "null");
		Member(Frame + ".typedcount", Frame, LlvmRuntime.RootFrameTypedCount, "i32", Number(typed));
		Member(Frame + ".typed", Frame, LlvmRuntime.RootFrameTyped, "ptr", typed != 0 ? "%gctyped" : "null");
		for (int i = 0; i != typed; ++i)
		{
			var (memory, type) = function.TypedRoots[i];
			string offsets = state.RootOffsets(module, type, out int references);
			string name = "%gctyped." + Number(i);
			long start = (long)i * LlvmRuntime.TypedRootSize;
			Member(name + ".address", "%gctyped", start + LlvmRuntime.TypedRootAddress, "ptr", memory);
			Member(name + ".type", "%gctyped", start + LlvmRuntime.TypedRootType, "ptr", "null");
			Member(name + ".offsets", "%gctyped", start + LlvmRuntime.TypedRootOffsets, "ptr", offsets);
			Member(name + ".count", "%gctyped", start + LlvmRuntime.TypedRootOffsetCount, "i32", Number(references));
		}
		text.Append("  call void ").Append(state.Runtime.Function(module, "il2x_gc_frame_push")).Append("(ptr ").Append(Frame).Append(")\n");
		return text.ToString();
	}

	/// <summary>The code of a function: what is only for its frame stays when it has one, and goes when it has none.</summary>
	private string CodeOf(Part function)
	{
		string text = function.Code.ToString();
		if (!precise || !text.Contains(FrameOnly, StringComparison.Ordinal)) return text;
		if (HasFrame(function)) return text.Replace(FrameOnly, "", StringComparison.Ordinal);

		var kept = new StringBuilder(text.Length);
		int start = 0;
		while (start < text.Length)
		{
			int end = text.IndexOf('\n', start);
			end = end < 0 ? text.Length : end + 1;
			if (string.CompareOrdinal(text, start, FrameOnly, 0, FrameOnly.Length) != 0) kept.Append(text, start, end - start);
			start = end;
		}
		return kept.ToString();
	}

	private void FrameOnlyLine(string text) => code.Append(FrameOnly).Append("  ").Append(text).Append('\n');

	// ---- values in flight ----

	/// <summary>
	/// The value of an expression. With precise roots, the values its operands left in flight are used up by
	/// it, and its own value is in flight until the expression or statement it belongs to is done.
	/// </summary>
	private Value Expr(IRExpression expression)
	{
		if (!precise) return Evaluate(expression);

		int operands = inFlight.Count;
		var value = Evaluate(expression);
		if (inFlight.Count > operands) inFlight.RemoveRange(operands, inFlight.Count - operands);

		// what was read from a variable is still in it: only a call that has its address can change it meanwhile
		if (expression is IRVariableRef { Variable.IsAddressTaken: false }) return value;
		if (KeepsAlive(expression.Type, value)) inFlight.Add(new InFlight(value.Text));
		return value;
	}

	/// <summary>
	/// The value is one the collector has to know while it is in flight: a reference, a managed address, or
	/// the place of a struct that is used where it lies, which can be inside an object. Memory of the method
	/// itself and what the program holds for good are not.
	/// </summary>
	private bool KeepsAlive(ResolvedType type, Value value)
	{
		if (value.Fresh) return false;
		if (!LlvmEmitState.IsInMemory(value.Type) && !(value.Type == "ptr" && IsRootValue(type))) return false;
		string text = value.Text;
		return text.Length > 1 && text[0] == '%' && !ownMemory.Contains(text);
	}

	/// <summary>
	/// Before a call: a call a collection can start in gives the function a frame, and the values in flight
	/// go into slots of it. A call that does not return has nobody to keep them for.
	/// </summary>
	private void BeforeCall(string text)
	{
		if (text.EndsWith(" #1", StringComparison.Ordinal)) return;
		if (CalledFunction(text) is { } name && NeverCollects(name)) return;

		part.NeedsFrame = true;
		retainsPossible = true;

		int end = consumedFrom >= 0 ? Math.Min(consumedFrom, inFlight.Count) : inFlight.Count;
		for (int i = 0; i != end; ++i)
		{
			var value = inFlight[i];
			if (value.Kept) continue;
			value.Kept = true;
			string slot = OwnSlot("%gcs" + Number(scratchUsed++));
			code.Append("  store ptr ").Append(value.Text).Append(", ptr ").Append(slot).Append(", align 8\n");
		}
	}

	/// <summary>The name of the function a call names, or null for a call through a pointer.</summary>
	private static string? CalledFunction(string text)
	{
		int position = text.StartsWith("call ", StringComparison.Ordinal) ? 5 : text.IndexOf(" = call ", StringComparison.Ordinal) + 8;

		// the type of the result comes first; none of its words starts with '@' or '%'
		while (position < text.Length)
		{
			char first = text[position];
			if (first == '%') return null;
			if (first == '@')
			{
				int end = text.IndexOf('(', position);
				return end < 0 ? null : text.Substring(position + 1, end - position - 1);
			}
			int next = text.IndexOf(' ', position);
			if (next < 0) return null;
			position = next + 1;
		}
		return null;
	}

	/// <summary>
	/// Functions that never return from a collection: what LLVM provides itself (copies, the address of a
	/// variable of the thread), and functions of the runtime that compute, compare types or throw. (One that
	/// throws does not come back to the values in flight, and what a handler reads is in variables.) The
	/// functions that look at interfaces are not among them: an object that answers for its interfaces at
	/// run time (IDynamicInterfaceCastable) runs code of the program there.
	/// </summary>
	private static bool NeverCollects(string function)
	{
		return function.StartsWith("llvm.", StringComparison.Ordinal)
			|| function.StartsWith("il2x_div_", StringComparison.Ordinal) || function.StartsWith("il2x_rem_", StringComparison.Ordinal)
			|| function.StartsWith("il2x_conv_ovf_", StringComparison.Ordinal)
			|| function is "il2x_unbox" or "il2x_cast_class" or "il2x_cast_exact" or "il2x_cast_array"
				or "il2x_is_instance_of_class" or "il2x_is_instance_of_exact" or "il2x_is_instance_of_array";
	}

	/// <summary>Whether the callee of a call by name keeps its arguments alive itself: a method the emitter writes, with a frame of its own.</summary>
	private bool KeepsItsArguments(ResolvedMethod target)
	{
		return precise && target.Body != null && target.GetNativeExtern(NativeTarget.C) == null && target.IntrinsicName != RuntimeIntrinsics.StringAllocate;
	}

	// ---- the end of a statement ----

	/// <summary>
	/// Behind a statement, or before the jump that ends a block: nothing is in flight any more, the variables
	/// that were read for the last time are emptied, and the list of retained objects is cut back.
	/// </summary>
	private void EndStatement(IReadOnlyList<IRVariable>? dead)
	{
		if (!precise) return;

		for (int i = 0; i != scratchUsed; ++i) code.Append("  store ptr null, ptr %gcs").Append(Number(i)).Append(", align 8\n");
		foreach (var (memory, size) in statementTemporaries)
		{
			code.Append("  call void ").Append(state.Runtime.Function(module, "llvm.memset.p0.i64")).Append("(ptr ").Append(memory).Append(", i8 0, i64 ").Append(Number(size)).Append(", i1 false)\n");
		}
		ForgetInFlight();

		if (dead != null) Empty(dead);
		if (retainsPossible) CutRetained();
	}

	private void ForgetInFlight()
	{
		inFlight.Clear();
		scratchUsed = 0;
		statementTemporaries.Clear();
	}

	/// <summary>Takes variables nothing reads any more out of the frame.</summary>
	private void Empty(IReadOnlyList<IRVariable> dead)
	{
		foreach (var variable in dead)
		{
			// a variable no code was written for has no memory
			if (!slots.ContainsKey(variable)) continue;
			string slot = Slot(variable);
			if (IsRootValue(variable.Type))
			{
				FrameOnlyLine("store ptr null, ptr " + slot + ", align 8");
			}
			else
			{
				FrameOnlyLine("call void " + state.Runtime.Function(module, "llvm.memset.p0.i64") + "(ptr " + slot + ", i8 0, i64 " + Number(state.Layout.SizeOf(variable.Type)) + ", i1 false)");
			}
		}
	}

	/// <summary>Cuts the list of the objects the runtime retains for this thread back to where it was when the function began.</summary>
	private void CutRetained()
	{
		retainsPossible = false;
		string count = NewValue(), start = NewValue(), more = NewValue(), cut = NewLabel(), next = NewLabel();
		string counter = ThreadVariable("il2x_gc_tls_retain_count");
		code.Append("  ").Append(count).Append(" = load i32, ptr ").Append(counter).Append(", align 4\n");
		code.Append("  ").Append(start).Append(" = load i32, ptr ").Append(Frame).Append(".base, align 4\n");
		code.Append("  ").Append(more).Append(" = icmp ugt i32 ").Append(count).Append(", ").Append(start).Append('\n');
		code.Append("  br i1 ").Append(more).Append(", label %").Append(cut).Append(", label %").Append(next).Append('\n');
		StartBlock(cut);
		code.Append("  call void ").Append(state.Runtime.Function(module, "il2x_gc_retain_reset")).Append("(ptr ").Append(Frame).Append(")\n");
		code.Append("  br label %").Append(next).Append('\n');
		StartBlock(next);
	}

	/// <summary>Before a function returns: its frame leaves the list of the thread.</summary>
	private void BeforeReturn()
	{
		EndStatement(null);
		FrameOnlyLine("call void " + state.Runtime.Function(module, "il2x_gc_frame_pop") + "(ptr " + Frame + ")");
	}

	/// <summary>Names the exception that is on its way as a root of the thread, or takes that root away (null).</summary>
	private void SetThrown(string exception)
	{
		code.Append("  call void ").Append(state.Runtime.Function(module, "il2x_gc_set_thrown")).Append("(ptr ").Append(exception).Append(")\n");
	}
}
