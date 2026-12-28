using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.C;

/// <summary>
/// Translates the IR of one method into a C89 function.
///
/// Rules the generated code follows:
///  - the C expression written for an IR expression has the C type of the IR expression's type; values are cast
///    explicitly wherever they are stored or passed as another type
///  - integer arithmetic is done on unsigned types so overflow wraps instead of being undefined
///  - blocks become labels and terminators become gotos (jump points)
///  - protected regions use setjmp/longjmp frames; scalar and reference locals that are written inside one are
///    declared volatile so they keep their value when an exception unwinds to a handler. All struct locals and
///    parameters of such a method, and all whose address is taken, live in one per-method struct (il2x_tl)
///    instead, whose address every exception frame of the method holds: escaped memory stays current across
///    calls and setjmp without volatile struct copies, which PNaCl and Emscripten reject, and without the
///    qualifier, which a variable loses when it is passed by ref.
///  - under ThreadEmulation, exception frames and try bookkeeping live in the resumable heap frame;
///    the frames are re-armed on every C entry before resumable code, and longjmp is only valid within that
///    C invocation (after a park/return the next entry re-arms). On asm.js there is one setjmp per C entry,
///    and every frame the entry arms gets its context (CTargetDescription.SetjmpPerCall).
/// </summary>
internal sealed partial class CMethodEmitter
{
	private readonly CEmitState state;
	private readonly CNames names;
	private readonly TypeSystemContext types;
	private readonly ResolvedMethod method;
	private readonly IRMethod body;

	private readonly Dictionary<IRVariable, string> variableNames = [];
	private readonly HashSet<IRVariable> usedVariables = [];
	private readonly HashSet<IRVariable> volatileVariables = [];

	/// <summary>The addresses of the method that need not be aligned; null when it has none or the target reads any address.</summary>
	private IRUnalignedAddresses? unalignedAddresses;
	/// <summary>All struct parameters and locals of a method with protected regions; they are members of <see cref="TryLocals"/>.</summary>
	private readonly List<IRVariable> tryLocals = [];
	private const string TryLocals = "il2x_tl";
	private readonly HashSet<IRHandler> handlersUsingException = [];
	private readonly HashSet<IRBlock> referencedBlocks = [];
	private readonly List<string> exceptionVariables = [];
	private readonly HashSet<string> declaredExceptionVariables = [];
	/// <summary>Exception frame / bookkeeping fields stored in the resumable heap frame (type, member name).</summary>
	private readonly List<(string Type, string Name)> frameExceptionFields = [];
	private readonly HashSet<string> declaredFrameExceptionFields = [];
	private readonly Dictionary<IRProtectedRegion, List<StringBuilder>> continuations = [];
	private readonly Dictionary<IRLeave, LeavePlan> leavePlans = [];
	private readonly HashSet<IRProtectedRegion> requestedStubs = [];
	/// <summary>The handlers with a filter whose frame a resumable method arms again on every entry, see <see cref="FilterActiveAccess"/>.</summary>
	private readonly List<IRHandler> resumableFilters = [];
	private readonly Queue<IRProtectedRegion> pendingStubs = new();
	private readonly StringBuilder prelude = new();
	private readonly List<IRVariable> gcRootVariables = [];
	private readonly Dictionary<IRVariable, int> gcRootSlots = [];
	/// <summary>Flattened managed-ref leaf slots for struct locals/params/temps (variable → slot indices).</summary>
	private readonly Dictionary<IRVariable, List<GcStructLeaf>> gcStructLeaves = [];
	/// <summary>Address-taken object/byref variables whose storage is their own shadow slot cell.</summary>
	private readonly HashSet<IRVariable> gcFrameBacked = [];
	/// <summary>Address-taken structs with refs, stored in frame-registered typed roots (variable → storage name).</summary>
	private readonly Dictionary<IRVariable, string> gcStructStorageNames = [];
	private readonly List<GcTypedStructRoot> gcTypedStructRoots = [];
	private IRGcLiveness? gcLiveness;
	private HashSet<IRVariable>? gcLiveSlots;
	private bool portableGc;
	private bool portableGcShadow;
	private bool portableGcBaseline;
	private readonly bool resumable;

	/// <summary>
	/// The method runs setjmp once per call of its C function and arms its exception frames from that context
	/// (<see cref="CTargetDescription.SetjmpPerCall"/>).
	/// </summary>
	private readonly bool setjmpPerCall;
	/// <summary>
	/// The context of the one setjmp of a call. A method that is not resumable keeps it in one struct with its
	/// exception frames (<see cref="CallBlock"/>).
	/// </summary>
	private string CallContext => resumable ? "il2x_call_context" : CallBlock + ".context";
	/// <summary>
	/// With <see cref="setjmpPerCall"/> in a method that is not resumable: the struct of the setjmp context and
	/// the exception frames of the method. setjmp gets its address, so the C compiler has to take what is in
	/// it from memory after an exception arrived; a frame that is a variable of its own, first written after
	/// the setjmp, is one the compiler may take for never written on the way from the setjmp to a handler.
	/// </summary>
	private const string CallBlock = "il2x_call";
	private readonly List<string> callBlockFrames = [];
	/// <summary>
	/// With <see cref="setjmpPerCall"/>: every exception frame the method arms, and the label at which an
	/// exception that unwound to the frame goes on.
	/// </summary>
	private readonly List<(string Frame, string Label)> frameLandings = [];

	private readonly record struct GcStructLeaf(int Slot, string AccessSuffix);
	private sealed record GcTypedStructRoot(IRVariable Variable, string StorageName, List<string> OffsetExpressions);

	private CMethodEmitter(CEmitState state, ResolvedMethod method)
	{
		this.state = state;
		this.method = method;
		names = state.Names;
		types = state.Types;
		body = method.Body!;
		portableGc = state.Target.GarbageCollector == CGarbageCollector.Portable;
		portableGcShadow = portableGc && state.Target.PortableGcRooting != PortableGcRootingMode.Conservative;
		portableGcBaseline = portableGcShadow && state.Target.PortableGcRooting == PortableGcRootingMode.Baseline;
		resumable = state.UsesResumableAbi(method);
		setjmpPerCall = state.Target.SetjmpPerCall;
	}

	/// <summary>Appends the definition of the function for a method that has a body.</summary>
	public static void Emit(CEmitState state, ResolvedMethod method, StringBuilder output)
	{
		new CMethodEmitter(state, method).Emit(output);
	}

	/// <summary>Where a jump goes: straight to a block, or first through the code that enters protected regions.</summary>
	private readonly record struct JumpTarget(IRBlock Block, IRProtectedRegion? Stub);

	/// <summary>A leave is either a plain jump or code that pops frames and runs finally handlers on the way.</summary>
	private sealed record LeavePlan(JumpTarget? Jump, string? Code);

	private void Emit(StringBuilder output)
	{
		if (portableGcBaseline) IRGcRootFlatten.Apply(body);
		AssignVariableNames();
		if (resumable)
		{
			FlattenManagedCalls();
			state.UseNativeHeader(CRuntimeFiles.ResumableHeader);
		}
		FindVolatileVariables();
		if (state.Target.NeedsAlignedAddresses) unalignedAddresses = IRUnalignedAddresses.Find(body);
		PlanLeaves();
		if (portableGcShadow)
		{
			CollectGcRoots();
			if (!portableGcBaseline) gcLiveness = IRGcLiveness.Analyze(body, gcRootVariables);
			if (state.Target.VerifyGcRooting)
			{
				var typedLeafCounts = new List<(IRVariable, int)>(gcTypedStructRoots.Count);
				foreach (var root in gcTypedStructRoots) typedLeafCounts.Add((root.Variable, root.OffsetExpressions.Count));
				IRGcRootVerifier.Verify(method, body, gcFrameBacked, gcStructStorageNames, typedLeafCounts, gcLiveness, gcRootVariables, portableGcBaseline);
			}
		}

		var blocks = body.Blocks;
		var blockCode = new List<StringBuilder>(blocks.Count);
		for (int i = 0; i != blocks.Count; ++i) blockPositions.Add(blocks[i], i);
		for (int i = 0; i != blocks.Count; ++i)
		{
			var code = new StringBuilder();
			if (gcLiveness != null)
			{
				gcLiveSlots = new HashSet<IRVariable>(gcLiveness.LiveIn(blocks[i]));
				// Parameters are defined on entry (not live-in). Seed them so unused ones clear after the first stmt.
				if (i == 0)
				{
					foreach (var parameter in body.Parameters)
					{
						if (gcRootSlots.ContainsKey(parameter) || gcStructLeaves.ContainsKey(parameter))
							gcLiveSlots.Add(parameter);
					}
				}
			}
			else gcLiveSlots = null;
			foreach (var statement in blocks[i].Statements) EmitStatement(code, statement);
			EmitTerminator(code, blocks[i], i + 1 != blocks.Count ? blocks[i + 1] : null);
			blockCode.Add(code);
		}

		// the method may start inside a protected region
		string? entryJump = null;
		var entry = FindTarget(null, blocks[0]);
		if (entry.Stub != null) entryJump = Label(entry);

		var stubs = new StringBuilder();
		while (pendingStubs.Count != 0) EmitRegionEntry(stubs, pendingStubs.Dequeue());

		// ---- assemble ----
		output.Append(prelude);
		if (resumable)
		{
			EmitFrameTypedef(output);
			output.Append("const size_t ").Append(state.FrameBytesName(method)).Append(" = sizeof(")
				.Append(state.FrameTypeName(method)).Append(");\n\n");
		}
		output.Append("/* ").Append(method.FullName.Replace("*/", "* /")).Append(" */\n");
		output.Append(resumable ? ResumableDefinitionSignature() : DefinitionSignature()).Append("\n{\n");

		int declarationStart = output.Length;
		var zeroing = new StringBuilder();
		var gcZeroing = new StringBuilder();
		if (resumable) EmitResumableDeclarations(output, zeroing);
		else EmitDeclarations(output, zeroing);
		EmitGcFrameDeclarations(output, resumable ? gcZeroing : zeroing);
		if (output.Length != declarationStart) output.Append('\n');
		if (resumable)
		{
			/*
			 * Heap GC frame: init + push once on first entry. Resume keeps the same frame on the
			 * logical thread's shadow chain (slots address into the resumable heap frame).
			 */
			if (HasGcFrame)
			{
				output.Append("\tif (").Append(FramePointer).Append("->base.pc == 0)\n\t{\n");
				string gz = gcZeroing.ToString();
				if (gz.Length != 0)
					output.Append('\t').Append(gz.Replace("\n\t", "\n\t\t", StringComparison.Ordinal));
				output.Append("\t\til2x_gc_frame_push(&").Append(GcFrameExpr).Append(");\n");
				output.Append("\t}\n");
			}
			// Re-arm active try setjmps before any resumable code (including pc dispatch). longjmp is only
			// valid within this C invocation; a park/return leaves the jmp_buf and the next entry re-arms.
			EmitResumableExceptionRearm(output);
			EmitResumableDispatch(output);
			// Locals/params zeroing and param root publish only on first entry (pc == 0); resume gotos skip this.
			output.Append(zeroing);
			EmitGcParameterRoots(output);
		}
		else
		{
			// The zeroing covers the GC frame: push after it, or the link to the caller's frame is wiped.
			output.Append(zeroing);
			EmitGcFramePush(output);
			EmitGcParameterRoots(output);
			// After the GC frame is pushed: the collector then has the address of the slots and typed roots,
			// which keeps what handlers read of them current like the struct setjmp gets.
			if (setjmpPerCall) EmitCallSetjmp(output);
		}

		if (entryJump != null) output.Append("\tgoto ").Append(entryJump).Append(";\n");
		for (int i = 0; i != blocks.Count; ++i)
		{
			if (referencedBlocks.Contains(blocks[i])) output.Append(BlockLabel(blocks[i])).Append(":\n");
			output.Append(blockCode[i]);
		}
		output.Append(stubs);
		output.Append("}\n");
	}

	private void CollectGcRoots()
	{
		int nextSlot = 0;
		int nextTypedRoot = 0;
		foreach (var variable in body.Parameters.Concat(body.Locals).Concat(body.Temps).Concat(body.StackSlots))
		{
			// Object refs, and any byref: a byref may be a heap interior (char&/byte& into a string
			// or array from fixed / ref-return). PortableGC's mark_pointer resolves interiors to the
			// containing object via il2x_gc_find_object. Stack-only byrefs mark as no-ops.
			if (variable.Type.IsObjectReference || variable.Type.Kind == ResolvedTypeKind.ByRef)
			{
				gcRootSlots[variable] = nextSlot++;
				gcRootVariables.Add(variable);
				// Writes through a byref to an address-taken local bypass any shadow copy, so the slot
				// cell itself is the variable's storage.
				if (variable.IsAddressTaken) gcFrameBacked.Add(variable);
				continue;
			}
			if (variable.Type.Kind != ResolvedTypeKind.Struct || !variable.Type.ContainsReferences) continue;

			if (variable.IsAddressTaken)
			{
				// Byref writes (including InlineArray elements past f_t) land in the struct storage directly;
				// the marker scans that storage through the typed root's offsets on every collection.
				string storage = "il2x_gc_st_" + Number(nextTypedRoot++);
				var offsets = new List<string>();
				IRGcStructRefLayout.AppendOffsetExpressions(variable.Type, names.CType(variable.Type), names, offsets);
				gcStructStorageNames[variable] = storage;
				gcTypedStructRoots.Add(new GcTypedStructRoot(variable, storage, offsets));
				gcRootVariables.Add(variable);
				continue;
			}

			var accesses = new List<string>();
			IRGcStructRefLayout.AppendFieldAccesses(variable.Type, "", names, accesses);
			if (accesses.Count == 0) continue;
			var leaves = new List<GcStructLeaf>(accesses.Count);
			foreach (string access in accesses) leaves.Add(new GcStructLeaf(nextSlot++, access));
			gcStructLeaves[variable] = leaves;
			gcRootVariables.Add(variable);
		}
	}

	private static bool IsGcTrackedField(ResolvedType fieldType) => IRGcStructRefLayout.IsGcTrackedField(fieldType);

	private int GcSlotCount
	{
		get
		{
			int count = gcRootSlots.Count;
			foreach (var leaves in gcStructLeaves.Values) count += leaves.Count;
			return count;
		}
	}

	private bool HasGcFrame => portableGcShadow && (GcSlotCount != 0 || gcTypedStructRoots.Count != 0);

	/// <summary>C expression for the method's <c>il2x_gc_frame</c> (heap member under resumable emit).</summary>
	private string GcFrameExpr => resumable ? FramePointer + "->il2x_gc_frame" : "il2x_gc_frame";

	/// <summary>C expression for the method's shadow slot array.</summary>
	private string GcSlotsExpr => resumable ? FramePointer + "->il2x_gc_slots" : "il2x_gc_slots";

	private string GcTypedExpr => resumable ? FramePointer + "->il2x_gc_typed" : "il2x_gc_typed";

	private string GcOffsExpr(string storageName) =>
		resumable ? FramePointer + "->" + storageName + "_offs" : storageName + "_offs";

	private void EmitGcFrameDeclarations(StringBuilder output, StringBuilder zeroing)
	{
		if (!HasGcFrame) return;
		int count = GcSlotCount;
		int typedCount = gcTypedStructRoots.Count;
		/* Resumable: slots/typed/frame live in the heap typedef; only emit C locals for normal methods. */
		if (!resumable)
		{
			if (count != 0) output.Append("\tvoid* il2x_gc_slots[").Append(count).Append("];\n");
			foreach (var root in gcTypedStructRoots)
			{
				if (!tryLocals.Contains(root.Variable))
					output.Append('\t').Append(names.CType(root.Variable.Type)).Append(' ').Append(root.StorageName).Append(";\n");
				// Types with runtime metadata are scanned through their il2x_type map instead.
				if (root.Variable.Type.RequiresRuntimeType || root.OffsetExpressions.Count == 0) continue;
				output.Append("\tconst il2x_u32 ").Append(root.StorageName).Append("_offs[").Append(root.OffsetExpressions.Count).Append("] = { ");
				for (int i = 0; i != root.OffsetExpressions.Count; ++i)
				{
					if (i != 0) output.Append(", ");
					output.Append(root.OffsetExpressions[i]);
				}
				output.Append(" };\n");
			}
			if (typedCount != 0) output.Append("\til2x_gc_typed_root il2x_gc_typed[").Append(typedCount).Append("];\n");
			output.Append("\til2x_gc_frame il2x_gc_frame;\n");
		}

		if (count != 0)
			zeroing.Append("\tmemset(").Append(GcSlotsExpr).Append(", 0, sizeof(").Append(GcSlotsExpr).Append("));\n");
		foreach (var root in gcTypedStructRoots)
		{
			string storage = Variable(root.Variable);
			zeroing.Append("\tmemset((void*)&").Append(storage).Append(", 0, sizeof(").Append(storage).Append("));\n");
			if (resumable && !root.Variable.Type.RequiresRuntimeType && root.OffsetExpressions.Count != 0)
			{
				string offs = GcOffsExpr(root.StorageName);
				for (int i = 0; i != root.OffsetExpressions.Count; ++i)
					zeroing.Append('\t').Append(offs).Append('[').Append(i).Append("] = ").Append(root.OffsetExpressions[i]).Append(";\n");
			}
		}
		for (int i = 0; i != gcTypedStructRoots.Count; ++i)
		{
			var root = gcTypedStructRoots[i];
			zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].address = (void*)&").Append(Variable(root.Variable)).Append(";\n");
			if (root.Variable.Type.RequiresRuntimeType)
			{
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].type = &").Append(names.TypeInfo(root.Variable.Type)).Append(";\n");
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].ref_offsets = 0;\n");
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].ref_count = 0;\n");
				continue;
			}
			zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].type = 0;\n");
			if (root.OffsetExpressions.Count == 0)
			{
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].ref_offsets = 0;\n");
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].ref_count = 0;\n");
			}
			else
			{
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].ref_offsets = ").Append(GcOffsExpr(root.StorageName)).Append(";\n");
				zeroing.Append('\t').Append(GcTypedExpr).Append('[').Append(i).Append("].ref_count = ").Append(root.OffsetExpressions.Count).Append(";\n");
			}
		}
		zeroing.Append('\t').Append(GcFrameExpr).Append(".previous = 0;\n");
		zeroing.Append('\t').Append(GcFrameExpr).Append(".count = ").Append(count).Append(";\n");
		zeroing.Append('\t').Append(GcFrameExpr).Append(".slots = ").Append(count != 0 ? GcSlotsExpr : "0").Append(";\n");
		zeroing.Append('\t').Append(GcFrameExpr).Append(".typed_count = ").Append(typedCount).Append(";\n");
		zeroing.Append('\t').Append(GcFrameExpr).Append(".typed = ").Append(typedCount != 0 ? GcTypedExpr : "0").Append(";\n");
		zeroing.Append('\t').Append(GcFrameExpr).Append(".retain_base = 0;\n");
	}

	private void EmitGcFramePush(StringBuilder output)
	{
		if (!HasGcFrame) return;
		output.Append("\til2x_gc_frame_push(&").Append(GcFrameExpr).Append(");\n");
	}

	private void EmitGcRetainReset(StringBuilder code)
	{
		if (!HasGcFrame) return;
		// Always emit the macro. The C side fast-paths when il2x_gc_tls_retain_count <= retain_base
		// (no out-of-line call), which avoids SIMD spill across empty resets. Force a real call with
		// -DIL2X_GC_FORCE_RETAIN_RESET_CALL to reproduce the Vectors Clamp / pattern-init exposure.
		Line(code, "IL2X_GC_RETAIN_RESET(" + GcFrameExpr + ")");
	}

	private void EmitGcParameterRoots(StringBuilder output)
	{
		if (!portableGcShadow) return;
		foreach (var parameter in body.Parameters)
		{
			string parameterValue = resumable
				? FramePointer + "->" + variableNames[parameter]
				: variableNames[parameter];
			// Frame-backed parameters move into their slot cell / typed root storage on entry.
			if (gcFrameBacked.Contains(parameter) && gcRootSlots.TryGetValue(parameter, out int slot))
				EmitGcSlotWrite(output, slot, parameterValue);
			else if (gcStructStorageNames.ContainsKey(parameter))
				output.Append('\t').Append(Variable(parameter)).Append(" = ").Append(parameterValue).Append(";\n");
			else if (gcRootSlots.ContainsKey(parameter) || gcStructLeaves.ContainsKey(parameter))
				EmitGcPublishVariable(output, parameter);
		}
	}

	private void EmitGcSlotWrite(StringBuilder output, int slot, string pointerExpression)
	{
		output.Append("\tIL2X_GC_SLOT(").Append(GcFrameExpr).Append(", ").Append(slot).Append(", ").Append(pointerExpression).Append(");\n");
	}

	private void EmitGcStore(StringBuilder code, IRVariable variable, int slot, string valueExpression)
	{
		string name = Variable(variable);
		code.Append("\tIL2X_GC_STORE(").Append(name).Append(", ").Append(GcFrameExpr).Append(", ").Append(slot).Append(", ")
			.Append(valueExpression).Append(");\n");
		NoteGcLive(variable);
	}

	private void EmitGcPublishVariable(StringBuilder code, IRVariable variable)
	{
		// Variable() registers the name for EmitDeclarations — resync/publish must not reference undeclared temps.
		string name = Variable(variable);
		if (gcRootSlots.TryGetValue(variable, out int slot))
		{
			EmitGcSlotWrite(code, slot, name);
			NoteGcLive(variable);
			return;
		}
		if (gcStructLeaves.TryGetValue(variable, out var leaves))
		{
			foreach (var leaf in leaves)
				EmitGcSlotWrite(code, leaf.Slot, StructLeafExpression(variable, leaf.AccessSuffix));
			NoteGcLive(variable);
		}
	}

	private void EmitGcClearVariable(StringBuilder code, IRVariable variable)
	{
		if (gcRootSlots.TryGetValue(variable, out int slot))
		{
			EmitGcSlotWrite(code, slot, "0");
			return;
		}
		if (gcStructLeaves.TryGetValue(variable, out var leaves))
		{
			foreach (var leaf in leaves) EmitGcSlotWrite(code, leaf.Slot, "0");
		}
	}

	private string StructLeafExpression(IRVariable variable, string accessSuffix) => Variable(variable) + accessSuffix;

	/// <summary>Bridges a struct's ref leaves across a frame pop (struct return) via the caller-visible retain stack.</summary>
	private void EmitGcRetainStructLeaves(StringBuilder code, ResolvedType structType, string valueExpression)
	{
		foreach (string access in StructRefFieldAccesses(structType, valueExpression))
		{
			Line(code, "il2x_gc_retain((void*)(" + access + "))");
		}
	}

	/// <summary>Struct values are now held by their destination, so release the callee's bridge retains for each leaf.</summary>
	private void EmitGcDropStructLeafRetains(StringBuilder code, ResolvedType structType, string valueExpression)
	{
		foreach (string access in StructRefFieldAccesses(structType, valueExpression))
			Line(code, "il2x_gc_publish(0, 0, (void*)(" + access + "))");
	}

	private List<string> StructRefFieldAccesses(ResolvedType structType, string prefix)
	{
		var accesses = new List<string>();
		IRGcStructRefLayout.AppendFieldAccesses(structType, prefix, names, accesses);
		return accesses;
	}

	private void EmitGcLiveAfter(StringBuilder code, IReadOnlyCollection<IRVariable> liveAfter)
	{
		if (gcLiveSlots == null) return;
		var next = new HashSet<IRVariable>(liveAfter);
		foreach (var variable in gcRootVariables)
		{
			// Address-taken locals may be reached through a byref to stack storage. That byref is not a heap
			// interior, so the local's own shadow slot must keep the object alive until the frame pops.
			// Pinned locals keep their slot until overwritten (null at end of fixed); never clear via
			// use-def alone — IRGcLiveness also treats each pin store as a use of the prior value.
			if (variable.IsAddressTaken || variable.IsPinned)
			{
				next.Add(variable);
				continue;
			}
			bool isLive = next.Contains(variable);
			bool wasLive = gcLiveSlots.Contains(variable);
			if (wasLive && !isLive) EmitGcClearVariable(code, variable);
		}
		gcLiveSlots = next;
	}

	private void NoteGcLive(IRVariable variable) => gcLiveSlots?.Add(variable);

	// Where each block stands in the method. A loop has a jump to a block that stands at or before the one
	// it comes from, whatever the order is. The ids do not give that order: the blocks of an inlined call
	// stand between the two halves of the block that made the call, and their ids are the newest ones.
	private readonly Dictionary<IRBlock, int> blockPositions = [];

	private void EmitSafepointIfBackEdge(StringBuilder code, IRBlock from, IRBlock to)
	{
		if (blockPositions[to] > blockPositions[from]) return;
		// Poll on loop back-edges so non-allocating loops still participate in STW.
		if (portableGc)
			Line(code, "il2x_gc_safepoint()");
		/*
		 * Asm.js emulation: a loop that never parks must still hand off to a due Sleep, a ready
		 * peer or a driver that yielded — see il2x_emulation_spin_tick.
		 */
		if (resumable)
		{
			state.UseNativeHeader(CRuntimeFiles.ResumableHeader);
			Line(code, "il2x_emulation_spin_tick()");
			EmitEmulationCoopPoll(code);
		}
	}

	private void EmitGcFramePop(StringBuilder code)
	{
		if (!HasGcFrame) return;
		Line(code, "il2x_gc_frame_pop(&" + GcFrameExpr + ")");
	}

	private void EmitGcRootUpdate(StringBuilder code, IRVariable variable)
	{
		if (!portableGcShadow) return;
		EmitGcPublishVariable(code, variable);
	}

	// ---- variables ----

	private void AssignVariableNames()
	{
		var taken = new HashSet<string>(StringComparer.Ordinal);

		foreach (var parameter in body.Parameters)
		{
			string name;
			if (resumable)
			{
				// Stable names so callers can fill callee frames without the callee's MakeUnique map.
				name = ResumableParameterField(method, parameter.Index);
				taken.Add(name);
				variableNames.Add(parameter, name);
				continue;
			}
			else if (!method.IsStatic && parameter.Index == 0) name = "self";
			else name = "p_" + (string.IsNullOrEmpty(parameter.Name) ? Number(parameter.Index) : CNames.Sanitize(parameter.Name));
			variableNames.Add(parameter, CNames.MakeUnique(name, taken, int.MaxValue));
		}
		foreach (var local in body.Locals)
		{
			string name = "l_" + (string.IsNullOrEmpty(local.Name) ? Number(local.Index) : CNames.Sanitize(local.Name));
			variableNames.Add(local, CNames.MakeUnique(name, taken, int.MaxValue));
		}
		foreach (var temp in body.Temps) variableNames.Add(temp, "t" + Number(temp.Index));
		foreach (var slot in body.StackSlots) variableNames.Add(slot, "s" + Number(slot.Index));
	}

	/// <summary>
	/// After longjmp, locals changed since the matching setjmp are indeterminate unless they are volatile.
	/// That concerns parameters and locals written inside protected regions or handlers. Those whose address is
	/// taken, and all structs, live in the struct of try-locals instead (<see cref="tryLocals"/>).
	/// Temps and stack slots never carry a value from a protected part into a handler.
	/// With <see cref="setjmpPerCall"/> the setjmp is the one at the start of the call, and every write of the
	/// method comes after it: see <see cref="FindVariablesHandlersRead"/>.
	/// </summary>
	private void FindVolatileVariables()
	{
		if (body.Regions.Count == 0) return;
		// not for a resumable method: its variables are in the heap frame
		if (setjmpPerCall && !resumable) FindVariablesHandlersRead();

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
		// Every struct parameter and local of a method with a protected region, without the written-in-region
		// analysis: one safe form for all compilers. And every parameter and local whose address is taken,
		// whatever its type: a read or write through the address is not volatile, however the variable is
		// declared, and a C compiler that sees which variable the address belongs to gives a handler the value
		// the variable had when setjmp was called. In the struct it is memory the frame was told of before.
		foreach (var variable in body.Parameters.Concat(body.Locals))
		{
			if (variable.Type.Kind != ResolvedTypeKind.Struct)
			{
				if (!variable.IsAddressTaken) continue;
				if (IsGcSlotBacked(variable))
				{
					volatileVariables.Add(variable);
					continue;
				}
			}
			volatileVariables.Remove(variable);
			tryLocals.Add(variable);
		}
	}

	/// <summary>
	/// One setjmp at the start of the call (<see cref="setjmpPerCall"/>): a variable of any kind that the method
	/// writes, and that is still read after an exception arrived at one of its handlers or filters, has to be
	/// taken from memory there. Without it the C compiler gives the handler the value the variable had when
	/// setjmp was called, at the start of the method. A variable that is in use where a handler or a filter
	/// starts is such a one, whether the handler itself reads it or code after the handler; a parameter that
	/// is never written keeps its value. Scalars are declared volatile; structs, and temporaries whose address
	/// is taken, join the try-locals like the parameters and locals of those kinds
	/// (<see cref="FindVolatileVariables"/>).
	/// </summary>
	private void FindVariablesHandlersRead()
	{
		var liveness = IRGcLiveness.Analyze(body, body.Parameters.Concat(body.Locals).Concat(body.Temps).Concat(body.StackSlots));
		if (liveness == null) return;

		// a variable whose address is taken counts as written: the write may go through the address
		var written = new HashSet<IRVariable>();
		foreach (var node in body.AllNodes())
		{
			if (node is IRAssign assign) written.Add(assign.Target);
		}
		foreach (var variable in body.Parameters.Concat(body.Locals).Concat(body.Temps).Concat(body.StackSlots))
		{
			if (variable.IsAddressTaken) written.Add(variable);
		}

		var read = new HashSet<IRVariable>();
		foreach (var region in body.Regions)
		{
			foreach (var handler in region.Handlers)
			{
				read.UnionWith(liveness.LiveIn(handler.Entry));
				if (handler.Filter != null) read.UnionWith(liveness.LiveIn(handler.Filter));
			}
		}

		// in the order of the method, for the same code from the same program
		foreach (var variable in body.Parameters.Concat(body.Locals).Concat(body.Temps).Concat(body.StackSlots))
		{
			if (!read.Contains(variable) || !written.Contains(variable)) continue;
			if (variable.Kind is IRVariableKind.Parameter or IRVariableKind.Local)
			{
				// structs and those whose address is taken: FindVolatileVariables
				if (variable.Type.Kind != ResolvedTypeKind.Struct) volatileVariables.Add(variable);
			}
			else if (variable.Type.Kind == ResolvedTypeKind.Struct || (variable.IsAddressTaken && !IsGcSlotBacked(variable)))
			{
				tryLocals.Add(variable);
			}
			else
			{
				volatileVariables.Add(variable);
			}
		}
	}

	/// <summary>
	/// Whether the variable has no storage but its slot of the GC frame (see CollectGcRoots): a reference
	/// whose address is taken. The collector gets that frame when the method starts, before any setjmp.
	/// </summary>
	private bool IsGcSlotBacked(IRVariable variable) =>
		portableGcShadow && variable.IsAddressTaken && (variable.Type.IsObjectReference || variable.Type.Kind == ResolvedTypeKind.ByRef);

	/// <summary>The member of <see cref="TryLocals"/> that holds a variable.</summary>
	private string TryLocalMember(IRVariable variable) =>
		portableGcShadow && gcStructStorageNames.TryGetValue(variable, out string? storage) ? storage : variableNames[variable];

	private string Variable(IRVariable variable)
	{
		usedVariables.Add(variable);
		if (portableGcShadow && gcFrameBacked.Contains(variable) && gcRootSlots.TryGetValue(variable, out int slot))
		{
			string volatileQualifier = volatileVariables.Contains(variable) ? " volatile" : "";
			return "(*(" + names.CType(variable.Type) + volatileQualifier + "*)&" + GcSlotsExpr + "[" + slot + "])";
		}
		if (resumable)
		{
			if (tryLocals.Contains(variable)) return FramePointer + "->" + TryLocals + "." + TryLocalMember(variable);
			if (portableGcShadow && gcStructStorageNames.TryGetValue(variable, out string? resumableStorage))
				return FramePointer + "->" + resumableStorage;
			return FramePointer + "->" + variableNames[variable];
		}
		if (tryLocals.Contains(variable)) return TryLocals + "." + TryLocalMember(variable);
		if (portableGcShadow && gcStructStorageNames.TryGetValue(variable, out string? storage)) return storage;
		return variableNames[variable];
	}

	private string DefinitionSignature()
	{
		var builder = new StringBuilder();
		builder.Append(CEmitState.NoInlining(method)).Append(names.CType(method.ReturnType)).Append(' ').Append(CEmitState.CallingConvention(method)).Append(names.Method(method)).Append('(');
		for (int i = 0; i != body.Parameters.Count; ++i)
		{
			var parameter = body.Parameters[i];
			if (i != 0) builder.Append(", ");
			builder.Append(names.CType(parameter.Type));
			if (volatileVariables.Contains(parameter)) builder.Append(" volatile");
			builder.Append(' ').Append(variableNames[parameter]);
		}
		if (body.Parameters.Count == 0) builder.Append("void");
		return builder.Append(')').ToString();
	}

	private void EmitDeclarations(StringBuilder output, StringBuilder zeroing)
	{
		bool zeroLocals = body.InitLocals && !state.Program.Optimization.DisableStackNulling;

		if (tryLocals.Count != 0)
		{
			// Zeroed whole: the members that are locals follow InitLocals, and the conservative scan and the
			// typed roots never see stale words. Parameters are copied in, except those that already move into
			// their typed root storage (EmitGcParameterRoots).
			output.Append("\tstruct\n\t{\n");
			foreach (var variable in tryLocals)
				output.Append("\t\t").Append(names.CType(variable.Type)).Append(' ').Append(TryLocalMember(variable)).Append(";\n");
			output.Append("\t} ").Append(TryLocals).Append(";\n");
			zeroing.Append("\tmemset((void*)&").Append(TryLocals).Append(", 0, sizeof(").Append(TryLocals).Append("));\n");
			foreach (var variable in tryLocals)
			{
				if (variable.Kind != IRVariableKind.Parameter || (portableGcShadow && gcStructStorageNames.ContainsKey(variable))) continue;
				zeroing.Append('\t').Append(Variable(variable)).Append(" = ").Append(variableNames[variable]).Append(";\n");
			}
		}

		foreach (var variable in body.Locals.Concat(body.Temps).Concat(body.StackSlots))
		{
			if (!usedVariables.Contains(variable) || gcFrameBacked.Contains(variable) || gcStructStorageNames.ContainsKey(variable) || tryLocals.Contains(variable)) continue;

			output.Append('\t').Append(names.CType(variable.Type));
			if (volatileVariables.Contains(variable)) output.Append(" volatile");
			output.Append(' ').Append(variableNames[variable]);
			// Locals follow InitLocals. Temps and stack slots stay uninitialized: temps are
			// SSA-like; stack-slot zeroing was a Vectors GCC IPA-RA codegen mask (see AGENTS.md /
			// GnuToolchain -fno-ipa-ra), not a root-cause fix, and was removed.
			if (zeroLocals && variable.Kind == IRVariableKind.Local)
			{
				if (names.ContainsUnion(variable.Type))
				{
					// an initializer only reaches the first member of a union
					zeroing.Append("\tmemset((void*)&").Append(variableNames[variable]).Append(", 0, sizeof(").Append(names.CType(variable.Type)).Append("));\n");
				}
				else
				{
					output.Append(variable.Type.Kind == ResolvedTypeKind.Struct ? " = {0}" : " = 0");
				}
			}
			output.Append(";\n");
		}

		foreach (string declaration in exceptionVariables) output.Append('\t').Append(declaration).Append(";\n");
		if (callBlockFrames.Count != 0)
		{
			output.Append("\tstruct\n\t{\n\t\tjmp_buf context;\n");
			foreach (string frame in callBlockFrames) output.Append("\t\til2x_exception_frame ").Append(frame).Append(";\n");
			output.Append("\t} ").Append(CallBlock).Append(";\n");
		}

		// Shadow only: stage returns so retain can reset and a bridge retain installs before the frame pops.
		// Conservative: no frames/retain — values stay in C locals/registers scanned at the next STW.
		if (portableGcShadow && method.ReturnType.IsObjectReference)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_gc_ret;\n");
		if (portableGcShadow && method.ReturnType.Kind == ResolvedTypeKind.Struct && method.ReturnType.ContainsReferences)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_gc_ret_st;\n");
		else if (portableGcShadow && method.ReturnType.Kind != ResolvedTypeKind.Void && !method.ReturnType.IsObjectReference)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_gc_ret_val;\n");
	}

	// ---- statements ----

	/// <summary>The call into native code whose statement is being emitted with the transition calls around it.</summary>
	private IRCallIndirect? transitionCall;

	/// <summary>
	/// A call into native code (<see cref="IRCallIndirect.GcTransition"/>): the thread leaves compiled code
	/// right before the call and comes back right after it. Between the two it must not do anything a
	/// collection could see half done, so the statement is the call and the store of its result only; what a
	/// native function returns is not an object, and nothing is published or rooted here.
	/// </summary>
	private void EmitNativeCallStatement(StringBuilder code, IRCallIndirect call, IRVariable? target)
	{
		Line(code, "il2x_gc_native_enter()");
		transitionCall = call;
		if (target == null) Line(code, call.Type.Kind == ResolvedTypeKind.Void ? Strip(Expr(call)) : "(void)" + Expr(call));
		else Line(code, Variable(target) + " = " + Strip(As(call, target.Type)));
		transitionCall = null;
		Line(code, "il2x_gc_native_leave()");
	}

	private void EmitStatement(StringBuilder code, IRStatement statement)
	{
		switch (statement)
		{
			case IRAssign { Value: IRCallIndirect { GcTransition: true } nativeCall } nativeAssign:
				EmitNativeCallStatement(code, nativeCall, nativeAssign.Target);
				break;

			case IREvaluate { Expression: IRCallIndirect { GcTransition: true } nativeCall }:
				EmitNativeCallStatement(code, nativeCall, null);
				break;

			case IRAssign assign:
				if (resumable && assign.Value is IRCall parkableAssignCall && IsParkableNativeCall(parkableAssignCall))
				{
					EmitParkableNativeCall(code, parkableAssignCall, assign.Target, resultUsed: true);
					break;
				}
				if (resumable && assign.Value is IRCall resumableAssignCall && IsResumableCall(resumableAssignCall))
				{
					EmitResumableCall(code, resumableAssignCall, assign.Target, resultUsed: true);
					break;
				}
				if (portableGcShadow && gcRootSlots.TryGetValue(assign.Target, out int assignSlot))
				{
					EmitGcStore(code, assign.Target, assignSlot, Strip(As(assign.Value, assign.Target.Type)));
				}
				else
				{
					Line(code, Variable(assign.Target) + " = " + Strip(As(assign.Value, assign.Target.Type)));
					if (portableGcShadow && gcStructLeaves.ContainsKey(assign.Target))
						EmitGcPublishVariable(code, assign.Target);
					else if (portableGcShadow && gcStructStorageNames.ContainsKey(assign.Target))
						EmitGcDropStructLeafRetains(code, assign.Target.Type, Variable(assign.Target));
				}
				break;

			case IRStoreField store:
			{
				string field = FieldAccess(store.Target, store.Field, store.NullCheck);
				if (portableGcShadow && store.Field.FieldType.IsObjectReference)
				{
					code.Append("\til2x_gc_publish((void**)&(").Append(field).Append("), 0, (void*)")
						.Append(Strip(As(store.Value, store.Field.FieldType))).Append(");\n");
				}
				else
				{
					Line(code, field + " = " + Strip(As(store.Value, store.Field.FieldType)));
					if (portableGcShadow && store.Field.FieldType.Kind == ResolvedTypeKind.Struct && store.Field.FieldType.ContainsReferences)
						EmitGcDropStructLeafRetains(code, store.Field.FieldType, field);
				}
				if (portableGcShadow) EmitGcStructFieldStore(code, store);
				break;
			}

			case IRStoreStaticField store:
				if (portableGcShadow && store.Field.FieldType.IsObjectReference)
				{
					// Static slots are GC roots; publish under the same helper as locals so a collection
					// cannot observe a half-done store relative to retained/newobj.
					code.Append("\til2x_gc_publish((void**)&").Append(names.StaticFieldAccess(store.Field))
						.Append(", 0, (void*)").Append(Strip(As(store.Value, store.Field.FieldType))).Append(");\n");
				}
				else
				{
					Line(code, names.StaticFieldAccess(store.Field) + " = " + Strip(As(store.Value, store.Field.FieldType)));
					if (portableGcShadow && store.Field.FieldType.Kind == ResolvedTypeKind.Struct && store.Field.FieldType.ContainsReferences)
						EmitGcDropStructLeafRetains(code, store.Field.FieldType, names.StaticFieldAccess(store.Field));
				}
				break;

			case IRStoreElement store:
			{
				string element = ElementAccess(store.Array, store.Index, store.ElementType, store.NullCheck, store.BoundsCheck);
				string value = Strip(As(store.Value, store.ElementType));
				if (portableGcShadow && store.ElementType.IsObjectReference)
				{
					code.Append("\til2x_gc_publish((void**)&(").Append(element).Append("), 0, (void*)").Append(value).Append(");\n");
				}
				else
				{
					Line(code, element + " = " + value);
					if (portableGcShadow && store.ElementType.Kind == ResolvedTypeKind.Struct && store.ElementType.ContainsReferences)
						EmitGcDropStructLeafRetains(code, store.ElementType, element);
				}
				break;
			}

			case IRStoreIndirect store:
			{
				// Stores that must survive longjmp have to go through a volatile lvalue. Taking &volatileLocal
				// and casting to T* (see IRVariableAddress) would otherwise let -O2 drop the store relative to
				// setjmp (C undefined behaviour), so lock { throw; } finally skipped Monitor.Exit.
				string target = VolatileAwareDereference(store.Address, store.ValueType);
				string value = Strip(As(store.Value, store.ValueType));
				if (portableGcShadow && store.ValueType.IsObjectReference)
				{
					code.Append("\til2x_gc_publish((void**)&(").Append(target).Append("), 0, (void*)").Append(value).Append(");\n");
				}
				else
				{
					Line(code, target + " = " + value);
					if (portableGcShadow && store.ValueType.Kind == ResolvedTypeKind.Struct && store.ValueType.ContainsReferences)
						EmitGcDropStructLeafRetains(code, store.ValueType, target);
				}
				if (portableGcShadow && store.Address is IRVariableAddress indirect && gcStructLeaves.ContainsKey(indirect.Variable))
					EmitGcPublishVariable(code, indirect.Variable);
				break;
			}

			case IREvaluate evaluate:
			{
				if (resumable && evaluate.Expression is IRCall parkableEvalCall && IsParkableNativeCall(parkableEvalCall))
				{
					EmitParkableNativeCall(code, parkableEvalCall, resultTarget: null, resultUsed: true);
					break;
				}
				if (resumable && evaluate.Expression is IRCall resumableEvalCall && IsResumableCall(resumableEvalCall))
				{
					EmitResumableCall(code, resumableEvalCall, resultTarget: null, resultUsed: true);
					break;
				}
				// Shadow only: a discarded ref result still holds the callee's bridge retain.
				if (portableGcShadow && evaluate.Expression.Type.IsObjectReference)
				{
					string value = evaluate.Expression is IRCall refCall ? Strip(Call(refCall)) : Strip(Expr(evaluate.Expression));
					Line(code, "il2x_gc_publish(0, 0, (void*)(" + value + "))");
				}
				else if (portableGcShadow && evaluate.Expression.Type.Kind == ResolvedTypeKind.Struct && evaluate.Expression.Type.ContainsReferences)
				{
					string value = evaluate.Expression is IRCall structCall ? Strip(Call(structCall)) : Strip(Expr(evaluate.Expression));
					Line(code, "{ " + names.CType(evaluate.Expression.Type) + " il2x_gc_discard_st = " + value + ";");
					EmitGcDropStructLeafRetains(code, evaluate.Expression.Type, "il2x_gc_discard_st");
					Line(code, "}");
				}
				else if (evaluate.Expression is IRCall call) Line(code, Strip(Call(call, resultUsed: false)));
				else Line(code, "(void)" + Expr(evaluate.Expression));
				break;
			}

			case IRNullCheck check:
				Line(code, "if (" + Expr(check.Reference) + " == 0) il2x_throw_null_reference()");
				break;

			case IRInitObject init:
				if (init.ValueType.Kind == ResolvedTypeKind.Struct)
				{
					string address = init.Address is IRVariableAddress variable ? "&" + Variable(variable.Variable) : Expr(init.Address);
					Line(code, "memset((void*)" + address + ", 0, sizeof(" + names.CType(init.ValueType) + "))");
					if (portableGcShadow && init.Address is IRVariableAddress initVar && gcStructLeaves.ContainsKey(initVar.Variable))
						EmitGcClearVariable(code, initVar.Variable);
				}
				else
				{
					Line(code, Dereference(init.Address, init.ValueType) + " = 0");
					if (portableGcShadow && init.Address is IRVariableAddress scalar && gcRootSlots.ContainsKey(scalar.Variable))
						EmitGcClearVariable(code, scalar.Variable);
				}
				break;

			case IRInitArray init:
			{
				var elementType = init.Array.Type.IsArray ? init.Array.Type.ElementType : null;
				string data = EmitData(init.DataField.InitialValue!, elementType);
				Line(code, "memcpy(" + ArrayElementBytes(init.Array) + ", " + data + ", sizeof(" + data + "))");
				break;
			}

			case IREnsureStaticInit init:
				if (resumable)
				{
					/* Re-enter until the type is done: waiters park inside il2x_static_init. */
					int resumePc = AllocResume();
					string resumeLabel = resumeLabels[resumePc - 1];
					state.UseNativeHeader(CRuntimeFiles.ResumableHeader);
					code.Append(resumeLabel).Append(":\n");
					Line(code, "if (!IL2X_STATIC_INIT_DONE(" + names.StaticInitFlag(init.Type) + ")) " + names.StaticInitFunction(init.Type) + "()");
					code.Append("\tif (il2x_emulation_take_blocked())\n\t{\n");
					code.Append("\t\t").Append(FramePointer).Append("->base.pc = ").Append(Number(resumePc)).Append(";\n");
					EmitResumableExceptionDetach(code, indent: "\t\t");
					EmitGcRetainReset(code);
					code.Append("\t\treturn IL2X_RESUMABLE_BLOCKED;\n\t}\n");
				}
				else
					Line(code, "if (!IL2X_STATIC_INIT_DONE(" + names.StaticInitFlag(init.Type) + ")) " + names.StaticInitFunction(init.Type) + "()");
				break;

			case IRCopyBlock copy:
				Line(code, "memcpy((void*)" + Expr(copy.Destination) + ", (const void*)" + Expr(copy.Source) + ", (size_t)" + Unsigned(copy.Size, types.IntPtr) + ")");
				break;

			case IRInitBlock init:
				Line(code, "memset((void*)" + Expr(init.Address) + ", (int)(il2x_u8)" + Stack(init.Value) + ", (size_t)" + Unsigned(init.Size, types.IntPtr) + ")");
				break;

			default:
				throw new CompilationException($"Statement '{statement.GetType().Name}' cannot be emitted as C");
		}

		if (gcLiveness != null) EmitGcLiveAfter(code, gcLiveness.LiveAfter(statement));
		EmitGcRetainReset(code);
		/*
		 * WaitHandles-style volatile spins never allocate; yield only after Volatile.Read when a
		 * Sleep/Join peer needs the scheduler. Do not poll every back-edge (Monitors livelock).
		 */
		if (resumable && StatementIsVolatileRead(statement))
		{
			state.UseNativeHeader(CRuntimeFiles.ResumableHeader);
			Line(code, "il2x_emulation_spin_tick()");
			EmitEmulationCoopPoll(code);
		}
	}

	private bool StatementIsVolatileRead(IRStatement statement)
	{
		IRCall? call = statement switch
		{
			IRAssign { Value: IRCall c } => c,
			IREvaluate { Expression: IRCall c } => c,
			_ => null
		};
		if (call == null || call.Kind != IRCallKind.Direct) return false;
		var native = call.Method.GetNativeExtern(NativeTarget.C);
		if (native == null) return false;
		return native.Name.StartsWith("IL2X_VOLATILE_READ_", StringComparison.Ordinal)
			|| native.Name.StartsWith("il2x_volatile_read_", StringComparison.Ordinal);
	}

	/// <summary>When a ref field of a tracked struct local is stored, refresh that leaf shadow slot.</summary>
	private void EmitGcStructFieldStore(StringBuilder code, IRStoreField store)
	{
		if (!IsGcTrackedField(store.Field.FieldType)
			&& !(store.Field.FieldType.Kind == ResolvedTypeKind.Struct && store.Field.FieldType.ContainsReferences))
		{
			return;
		}

		if (!TryMatchStructLocal(store.Target, store.Field.DeclaringType, out var variable, out var prefix))
			return;
		if (!gcStructLeaves.TryGetValue(variable, out var leaves)) return;

		string storedMember = names.FieldMember(store.Field);
		string storedPath = "";
		foreach (var field in prefix) storedPath += "." + names.FieldMember(field);
		storedPath += "." + storedMember;

		foreach (var leaf in leaves)
		{
			// Match the stored member and everything under it (nested fields or InlineArray il2x_more[] elements).
			if (!leaf.AccessSuffix.StartsWith(storedPath, StringComparison.Ordinal)) continue;
			if (leaf.AccessSuffix.Length != storedPath.Length
				&& leaf.AccessSuffix[storedPath.Length] != '.'
				&& leaf.AccessSuffix[storedPath.Length] != '[')
			{
				continue;
			}
			EmitGcSlotWrite(code, leaf.Slot, StructLeafExpression(variable, leaf.AccessSuffix));
			NoteGcLive(variable);
		}
	}

	private bool TryMatchStructLocal(IRExpression target, ResolvedType declaringType, out IRVariable variable, out List<ResolvedField> prefix)
	{
		variable = null!;
		prefix = [];
		if (target is IRVariableAddress address && address.Variable.Type == declaringType)
		{
			variable = address.Variable;
			return gcStructLeaves.ContainsKey(variable);
		}
		if (target is IRVariableRef reference && reference.Variable.Type == declaringType)
		{
			variable = reference.Variable;
			return gcStructLeaves.ContainsKey(variable);
		}
		if (target is IRLoadField load && load.Target.Type.IsValueType)
		{
			if (!TryMatchStructLocal(load.Target, load.Field.DeclaringType, out variable, out prefix)) return false;
			prefix.Add(load.Field);
			return true;
		}
		return false;
	}

	private static void Line(StringBuilder code, string text) => code.Append('\t').Append(text).Append(";\n");

	// ---- terminators ----

	private void EmitTerminator(StringBuilder code, IRBlock block, IRBlock? next)
	{
		switch (block.Terminator)
		{
			case IRJump jump:
				EmitSafepointIfBackEdge(code, block, jump.Target);
				EmitJump(code, FindTarget(block, jump.Target), next);
				break;

			case IRBranch branch:
			{
				var ifTrue = FindTarget(block, branch.IfTrue);
				var ifFalse = FindTarget(block, branch.IfFalse);
				EmitSafepointIfBackEdge(code, block, branch.IfTrue);
				EmitSafepointIfBackEdge(code, block, branch.IfFalse);
				if (IsFallThrough(ifTrue, next) && !IsFallThrough(ifFalse, next))
				{
					Line(code, "if (!" + Expr(branch.Condition) + ") goto " + Label(ifFalse));
				}
				else
				{
					Line(code, "if (" + Strip(Expr(branch.Condition)) + ") goto " + Label(ifTrue));
					EmitJump(code, ifFalse, next);
				}
				break;
			}

			case IRSwitch jumpTable:
			{
				code.Append("\tswitch ((il2x_u32)").Append(Stack(jumpTable.Value)).Append(")\n\t{\n");
				for (int i = 0; i != jumpTable.Targets.Length; ++i)
				{
					code.Append("\t\tcase ").Append(i).Append(": goto ").Append(Label(FindTarget(block, jumpTable.Targets[i]))).Append(";\n");
				}
				code.Append("\t\tdefault: goto ").Append(Label(FindTarget(block, jumpTable.Default))).Append(";\n\t}\n");
				break;
			}

			case IRReturn result:
				if (resumable)
				{
					EmitResumableReturn(code, result.Value);
					break;
				}
				if (result.Value == null)
				{
					EmitGcRetainReset(code);
					EmitGcFramePop(code);
					Line(code, "return");
				}
				else if (portableGcShadow && method.ReturnType.IsObjectReference)
				{
					// The caller has not rooted the result yet: bridge it with a retain installed after the reset.
					Line(code, "il2x_gc_ret = " + Strip(As(result.Value, method.ReturnType)));
					EmitGcRetainReset(code);
					Line(code, "il2x_gc_retain((void*)il2x_gc_ret)");
					// Bridge retain is for the caller; this frame is about to pop.
					EmitGcFramePop(code);
					Line(code, "return il2x_gc_ret");
				}
				else if (portableGcShadow && method.ReturnType.Kind == ResolvedTypeKind.Struct && method.ReturnType.ContainsReferences)
				{
					Line(code, "il2x_gc_ret_st = " + Strip(As(result.Value, method.ReturnType)));
					EmitGcRetainReset(code);
					EmitGcRetainStructLeaves(code, method.ReturnType, "il2x_gc_ret_st");
					EmitGcFramePop(code);
					Line(code, "return il2x_gc_ret_st");
				}
				else if (portableGcShadow && method.ReturnType.Kind != ResolvedTypeKind.Void)
				{
					Line(code, "il2x_gc_ret_val = " + Strip(As(result.Value, method.ReturnType)));
					EmitGcRetainReset(code);
					EmitGcFramePop(code);
					Line(code, "return il2x_gc_ret_val");
				}
				else
				{
					EmitGcRetainReset(code);
					EmitGcFramePop(code);
					Line(code, "return " + Strip(As(result.Value, method.ReturnType)));
				}
				break;

			case IRThrow thrown:
				Line(code, "il2x_throw(" + Strip(As(thrown.Exception, types.Object)) + ")");
				break;

			case IRRethrow rethrow:
				Line(code, "il2x_throw(" + CaughtVariable(rethrow.Handler) + ")");
				break;

			case IRLeave leave:
			{
				// a leave can be the only way back to the start of a loop ('continue' inside a try block)
				EmitSafepointIfBackEdge(code, block, leave.Target);
				var plan = leavePlans[leave];
				if (plan.Jump != null) EmitJump(code, plan.Jump.Value, next);
				else code.Append(plan.Code);
				break;
			}

			case IREndFinally endFinally:
				EmitEndFinally(code, endFinally.Handler.Region);
				break;

			case IREndFilter endFilter:
				// the filter ran with a frame of its own, see EmitRegionEntry
				Line(code, "IL2X_EXCEPTION_FRAME_POP(" + FilterFrameVariable(endFilter.Handler) + ")");
				if (resumable) Line(code, FilterActiveAccess(endFilter.Handler) + " = 0");
				Line(code, "if (" + Strip(Expr(endFilter.Value)) + ") goto " + HandlerLabel(endFilter.Handler));
				Line(code, "goto " + FilterEndLabel(endFilter.Handler));
				break;

			default:
				throw new CompilationException($"Terminator '{block.Terminator?.GetType().Name}' cannot be emitted as C");
		}
	}

	private static bool IsFallThrough(JumpTarget target, IRBlock? next) => target.Stub == null && target.Block == next;

	private void EmitJump(StringBuilder code, JumpTarget target, IRBlock? next)
	{
		if (!IsFallThrough(target, next)) Line(code, "goto " + Label(target));
	}

	/// <summary>Blocks are named after their IL offset; blocks the optimizer created (inlined code) after their id.</summary>
	private static string BlockLabel(IRBlock block)
	{
		return block.ILOffset >= 0 ? "IL_" + block.ILOffset.ToString("x4", CultureInfo.InvariantCulture) : "L_" + Number(block.Id);
	}

	private string Label(JumpTarget target)
	{
		if (target.Stub != null)
		{
			if (requestedStubs.Add(target.Stub)) pendingStubs.Enqueue(target.Stub);
			return "try_" + Number(target.Stub.Id);
		}
		referencedBlocks.Add(target.Block);
		return BlockLabel(target.Block);
	}

	// ---- exception handling ----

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
	/// Finds where a jump has to go. Protected regions can only be entered through their first block; when the
	/// jump comes from outside, the outermost region being entered sets up its frame first.
	/// </summary>
	private static JumpTarget FindTarget(IRBlock? from, IRBlock to)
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
		return new JumpTarget(to, outermost);
	}

	private string ExceptionVariable(string type, string name)
	{
		if (declaredExceptionVariables.Add(name)) exceptionVariables.Add(type + " " + name);
		return name;
	}

	/// <summary>Heap-frame member for resumable try state; address stays valid across park/resume.</summary>
	private string ResumableExceptionField(string type, string name)
	{
		if (declaredFrameExceptionFields.Add(name)) frameExceptionFields.Add((type, name));
		return FramePointer + "->" + name;
	}

	/// <summary>An exception frame of a method that is not resumable.</summary>
	private string ExceptionFrame(string name)
	{
		if (!setjmpPerCall) return ExceptionVariable("il2x_exception_frame", name);
		if (declaredExceptionVariables.Add(name)) callBlockFrames.Add(name);
		return CallBlock + "." + name;
	}

	private string FrameVariable(IRProtectedRegion region)
	{
		string name = "frame" + Number(region.Id);
		return resumable ? ResumableExceptionField("il2x_exception_frame", name) : ExceptionFrame(name);
	}

	// The exception bookkeeping of handlers is volatile like the locals: a nested region can longjmp back into
	// code that reads it, and try/catch on C always takes the safe form over the fast one. Under resumable emit
	// the same fields live in the heap frame (escaped) so they survive park/resume without volatile.
	private string PendingVariable(IRProtectedRegion region)
	{
		string name = "pending" + Number(region.Id);
		return resumable
			? ResumableExceptionField("il2x_object*", name)
			: ExceptionVariable("il2x_object* volatile", name);
	}

	private string ContinuationVariable(IRProtectedRegion region)
	{
		string name = "continuation" + Number(region.Id);
		return resumable
			? ResumableExceptionField("int", name)
			: ExceptionVariable("int volatile", name);
	}

	private string CaughtVariable(IRHandler handler)
	{
		string name = "caught" + Number(handler.Region.Id) + "_" + Number(handler.Region.Handlers.IndexOf(handler));
		return resumable
			? ResumableExceptionField("il2x_object*", name)
			: ExceptionVariable("il2x_object* volatile", name);
	}

	/// <summary>Jump to the first block of a handler; the handler runs in the context its region is nested in.</summary>
	private string HandlerLabel(IRHandler handler) => Label(FindTarget(handler.Region.TryEntry, handler.Entry));

	private string HandlerNumber(IRHandler handler) => Number(handler.Region.Id) + "_" + Number(handler.Region.Handlers.IndexOf(handler));

	private string FilterFrameVariable(IRHandler handler)
	{
		string name = "filterframe" + HandlerNumber(handler);
		return resumable ? ResumableExceptionField("il2x_exception_frame", name) : ExceptionFrame(name);
	}

	/// <summary>
	/// Whether the filter of the handler is running, in the frame of a resumable method: the filter has a
	/// frame of its own, which has to be armed again like the frame of a try block when the method is entered
	/// again (a filter that calls a method returns to the scheduler for it). Without this an exception of
	/// that call would pass the filter by and leave the method.
	/// </summary>
	private string FilterActiveAccess(IRHandler handler) => ResumableExceptionField("il2x_u8", "filteractive" + HandlerNumber(handler));

	/// <summary>Where the search for a handler goes on when a filter has turned the exception down.</summary>
	private string FilterEndLabel(IRHandler handler) => "nofilter_" + HandlerNumber(handler);

	private string TryActiveFieldName(IRProtectedRegion region) => "il2x_try_active_" + Number(region.Id);
	private string TryActiveAccess(IRProtectedRegion region) => FramePointer + "->" + TryActiveFieldName(region);
	private string RegionUnwindLabel(IRProtectedRegion region) => "try_" + Number(region.Id) + "_unwind";

	private void PlanLeaves()
	{
		foreach (var block in body.Blocks)
		{
			if (block.Terminator is IRLeave leave) leavePlans.Add(leave, PlanLeave(block, leave.Target));
		}
	}

	/// <summary>
	/// A leave pops the frame of every protected part it exits. When it exits a try/finally, the handler runs
	/// first: the leave stores which continuation to resume and jumps to the handler, and the rest of the leave
	/// becomes that continuation at the end of the handler.
	/// </summary>
	private LeavePlan PlanLeave(IRBlock from, IRBlock to)
	{
		StringBuilder? first = null;
		StringBuilder? current = null;

		var region = from.Region;
		var handler = from.Handler;
		while (region != null && !IsInside(to, region, handler))
		{
			if (handler == null)
			{
				current ??= first = new StringBuilder();
				Line(current, "IL2X_EXCEPTION_FRAME_POP(" + FrameVariable(region) + ")");
				if (resumable) Line(current, TryActiveAccess(region) + " = 0");

				if (region.Kind == IRRegionKind.Finally)
				{
					if (!continuations.TryGetValue(region, out var list)) continuations.Add(region, list = []);
					Line(current, ContinuationVariable(region) + " = " + Number(list.Count));
					Line(current, "goto " + HandlerLabel(region.Handlers[0]));

					current = new StringBuilder();
					list.Add(current);
				}
			}
			else if (handler.CatchType == null)
			{
				throw new CompilationException("A finally handler cannot be left with a jump");
			}

			handler = region.ParentHandler;
			region = region.Parent;
		}

		var target = FindTarget(from, to);
		if (current == null) return new LeavePlan(target, null);

		Line(current, "goto " + Label(target));
		return new LeavePlan(null, first!.ToString());
	}

	private void EmitEndFinally(StringBuilder code, IRProtectedRegion region)
	{
		string rethrow = "il2x_throw(" + PendingVariable(region) + ")";
		if (!continuations.TryGetValue(region, out var list) || list.Count == 0)
		{
			Line(code, rethrow);
			return;
		}

		code.Append("\tswitch (").Append(ContinuationVariable(region)).Append(")\n\t{\n");
		for (int i = 0; i != list.Count; ++i)
		{
			code.Append("\t\tcase ").Append(i).Append(":\n");
			foreach (string line in list[i].ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)) code.Append("\t\t").Append(line).Append('\n');
		}
		code.Append("\t\tdefault:\n\t\t\t").Append(rethrow).Append(";\n\t}\n");
	}

	private void EmitTryLocalsEscape(StringBuilder code, string frame)
	{
		if (tryLocals.Count == 0) return;
		string address = resumable ? "&" + FramePointer + "->" + TryLocals : "&" + TryLocals;
		Line(code, frame + ".locals = (void*)" + address);
	}

	/// <summary>
	/// Marks the point an exception that unwinds to a frame continues at, and jumps to the code the frame
	/// protects. That point is the code that follows, at <paramref name="landing"/>: a setjmp of the frame's
	/// own returns there a second time. With <see cref="setjmpPerCall"/> the frame gets the context of the one
	/// setjmp of the call instead, whose code jumps to the label (<see cref="EmitCallSetjmp"/>).
	/// </summary>
	private void EmitFrameArm(StringBuilder code, string frame, string start, string landing)
	{
		if (!setjmpPerCall)
		{
			Line(code, "if (setjmp(" + frame + ".context) == 0) goto " + start);
			return;
		}

		frameLandings.Add((frame, landing));
		Line(code, "IL2X_EXCEPTION_FRAME_ARM(" + frame + ", " + CallContext + ")");
		Line(code, "goto " + start);
	}

	/// <summary>
	/// The one setjmp of a call (<see cref="setjmpPerCall"/>): it runs before any frame is armed, and every
	/// exception that unwinds to a frame of this call arrives here. il2x_throw has popped that frame and says
	/// which one it was.
	/// </summary>
	private void EmitCallSetjmp(StringBuilder output)
	{
		if (frameLandings.Count == 0) return;

		// The struct locals have to be known to setjmp like the frames (see CallBlock). A frame holds their
		// address anyway once its region is entered; the first one gets it here, before the setjmp.
		if (!resumable) EmitTryLocalsEscape(output, frameLandings[0].Frame);

		output.Append("\tif (setjmp(").Append(CallContext).Append(") != 0)\n\t{\n");
		for (int i = 0; i != frameLandings.Count; ++i)
		{
			var (frame, label) = frameLandings[i];
			output.Append("\t\t");
			// the last one without a test: the exception unwound to one of the frames
			if (i + 1 != frameLandings.Count) output.Append("if (il2x_exception_frame_landed == &").Append(frame).Append(") ");
			output.Append("goto ").Append(label).Append(";\n");
		}
		output.Append("\t}\n");
	}

	/// <summary>
	/// Code that enters a protected region: it pushes the frame and marks the point exceptions unwind to.
	/// When an exception arrives the frame has already been popped; the code after setjmp picks the handler.
	/// Under resumable emit the frame lives in the heap method frame and <c>il2x_try_active_*</c> marks it for
	/// re-arm on the next C entry; longjmp remains valid only until this C invocation returns.
	/// </summary>
	private void EmitRegionEntry(StringBuilder code, IRProtectedRegion region)
	{
		string frame = FrameVariable(region);

		// a region starting at the same block directly inside this one is entered right after
		var inner = body.Regions.FirstOrDefault(candidate =>
			candidate.Parent == region && candidate.ParentHandler == null && candidate.TryEntry == region.TryEntry);
		string start = Label(new JumpTarget(region.TryEntry, inner));

		code.Append("try_").Append(Number(region.Id)).Append(":\n");
		if (resumable) Line(code, TryActiveAccess(region) + " = 1");
		EmitTryLocalsEscape(code, frame);
		Line(code, "IL2X_EXCEPTION_FRAME_PUSH(" + frame + ")");
		EmitFrameArm(code, frame, start, RegionUnwindLabel(region));
		// Shared with EmitResumableExceptionRearm: throw/longjmp lands here (frame already popped by il2x_throw).
		if (resumable)
		{
			code.Append(RegionUnwindLabel(region)).Append(":\n");
			Line(code, TryActiveAccess(region) + " = 0");
			// A throw from a nested resumable callee longjmps here without returning; pop those heap frames
			// so top is this method again before the handler runs (or resumes after a later park).
			code.Append("\twhile (il2x_resumable_current()->top != bf) il2x_resumable_pop();\n");
		}
		else if (setjmpPerCall)
		{
			code.Append(RegionUnwindLabel(region)).Append(":\n");
		}

		if (region.Kind == IRRegionKind.Catch)
		{
			// where the exception is: a filter can throw and catch exceptions of its own, after it the exception
			// is taken from the variable of its handler
			string exception = "il2x_exception_current";
			bool catchesEverything = false;
			foreach (var handler in region.Handlers)
			{
				if (handler.Filter != null)
				{
					// The filter runs with a frame of its own: an exception that leaves a filter means that the
					// handler does not take the exception, like in .NET. The filter ends with IREndFilter.
					// (Filters run when the exception arrives here, not before the unwinding: see IRHandler.Filter.)
					string caught = CaughtVariable(handler);
					string filterFrame = FilterFrameVariable(handler);
					Line(code, caught + " = " + exception);
					if (resumable)
					{
						resumableFilters.Add(handler);
						Line(code, FilterActiveAccess(handler) + " = 1");
					}
					EmitTryLocalsEscape(code, filterFrame);
					Line(code, "IL2X_EXCEPTION_FRAME_PUSH(" + filterFrame + ")");
					EmitFrameArm(code, filterFrame, Label(FindTarget(region.TryEntry, handler.Filter)), FilterEndLabel(handler));
					code.Append(FilterEndLabel(handler)).Append(":\n");
					if (resumable)
					{
						// as at the unwind label of a region: an exception of the filter arrives here
						Line(code, FilterActiveAccess(handler) + " = 0");
						code.Append("\twhile (il2x_resumable_current()->top != bf) il2x_resumable_pop();\n");
					}
					exception = caught;
					continue;
				}

				var catchType = handler.CatchType!;
				// handlers that ignore the exception object ('catch (X)' without a variable) do not need it stored
				string enter = (handlersUsingException.Contains(handler) ? CaughtVariable(handler) + " = " + exception + "; " : "")
					+ "goto " + HandlerLabel(handler) + ";";
				if (catchType == types.Object)
				{
					code.Append('\t').Append(enter).Append('\n');
					catchesEverything = true;
					break;
				}

				string test = catchType.IsInterface ? "il2x_is_instance_of_interface" : "il2x_is_instance_of_class";
				code.Append("\tif (").Append(test).Append("(").Append(exception).Append(", &").Append(names.TypeInfo(catchType)).Append(") != 0) { ")
					.Append(enter).Append(" }\n");
			}

			// no handler matched: keep unwinding
			if (!catchesEverything) Line(code, "il2x_throw(" + exception + ")");
		}
		else
		{
			// finally and fault handlers run, then the exception continues at the end of the handler
			Line(code, PendingVariable(region) + " = il2x_exception_current");
			if (region.Kind == IRRegionKind.Finally) Line(code, ContinuationVariable(region) + " = -1");
			Line(code, "goto " + HandlerLabel(region.Handlers[0]));
		}
	}

	// ---- values ----

	/// <summary>The expression converted for storing into a location or passing as an argument of the given type.</summary>
	private string As(IRExpression value, ResolvedType target)
	{
		if (value is IRConstNull && (target.IsObjectReference || target.IsPointerLike)) return "0";

		if (IsAddress(target))
		{
			string? pointer = AddressThroughInteger(value);
			if (pointer != null) return "((" + names.CType(target) + ")" + pointer + ")";
		}

		string text = Expr(value);
		if (value.Type == target) return text;

		// values of struct types are never converted
		if (target.Kind == ResolvedTypeKind.Struct || value.Type.Kind == ResolvedTypeKind.Struct) return text;

		// small constants convert to any integer type without a cast
		if (value is IRConstInt { Value: >= 0 and <= 127 } && target.IsIntegerLike) return text;

		string targetType = names.CType(target);
		return names.CType(value.Type) == targetType ? text : "((" + targetType + ")" + text + ")";
	}

	/// <summary>The expression as its evaluation stack type: small and unsigned integers become int32, int64 or native int.</summary>
	private string Stack(IRExpression value)
	{
		var stackType = value.Type.StackType;
		string text = Expr(value);
		return value.Type == stackType ? text : "((" + names.CType(stackType) + ")" + text + ")";
	}

	private static bool IsAddress(ResolvedType type) => type.Kind is ResolvedTypeKind.Pointer or ResolvedTypeKind.ByRef;
	private static bool IsReferenceOrAddress(ResolvedType type) => type.IsObjectReference || type.IsPointerLike;

	/// <summary>The expression as the signed integer type <paramref name="integerType"/> (Int32, Int64 or IntPtr).</summary>
	private string Signed(IRExpression value, ResolvedType integerType)
	{
		if (IsReferenceOrAddress(value.Type)) return "((" + names.CType(integerType) + ")" + Expr(value) + ")";
		string text = Stack(value);
		return value.Type.StackType == integerType ? text : "((" + names.CType(integerType) + ")" + text + ")";
	}

	/// <summary>The expression as the unsigned integer type of the same width as <paramref name="integerType"/>.</summary>
	private string Unsigned(IRExpression value, ResolvedType integerType)
	{
		return "((" + CNames.UnsignedCType(integerType) + ")" + Signed(value, integerType) + ")";
	}

	private string Expr(IRExpression expression)
	{
		switch (expression)
		{
			case IRConstInt constant:
				return constant.Type.StackType.Kind == ResolvedTypeKind.Int64
					? CEmitState.Int64Literal(constant.Value)
					: CEmitState.Int32Literal((int)constant.Value);

			case IRConstFloat constant:
				return FloatConstant(constant);

			case IRConstNull:
				return "((il2x_object*)0)";

			case IRConstString constant:
				return state.Strings.Reference(constant.Value);

			case IRVariableRef reference:
				return Variable(reference.Variable);

			case IRVariableAddress address:
				// Keep the volatile qualifier on the pointer when the variable is volatile. Casting it away
				// (to T*) made stores through that pointer undefined for setjmp/longjmp: at -O2 the store to
				// lockTaken after Monitor.Enter could vanish, so a lock-finally skipped Exit after a throw.
				return "(&" + Variable(address.Variable) + ")";

			case IRUnary unary:
				return Unary(unary);

			case IRBinary binary:
				return Binary(binary);

			case IRCompare compare:
				return Compare(compare);

			case IRConvert convert:
				return Convert(convert);

			case IRLoadField load:
				return FieldAccess(load.Target, load.Field, load.NullCheck);

			case IRFieldAddress address:
			{
				// Keep &field as-is (including when the outer local is volatile); stores use VolatileAwareDereference.
				string location = FieldAccess(address.Target, address.Field, address.NullCheck);
				return "(&" + location + ")";
			}

			case IRLoadStaticField load:
				return names.StaticFieldAccess(load.Field);

			case IRStaticFieldAddress address:
				return "(&" + names.StaticFieldAccess(address.Field) + ")";

			case IRLoadElement load:
				return ElementAccess(load.Array, load.Index, load.Type, load.NullCheck, load.BoundsCheck);

			case IRElementAddress address:
				return "(&" + ElementAccess(address.Array, address.Index, address.ElementType, address.NullCheck, address.BoundsCheck) + ")";

			case IRArrayLength length:
			{
				string array = ArrayReference(length.Array);
				return (length.NullCheck ? "IL2X_NULL_CHECK(" + array + ")" : array) + "->length";
			}

			case IRNewArray array:
				return "il2x_new_array(&" + names.TypeInfo(array.Type) + ", " + Signed(array.Length, types.IntPtr) + ")";

			case IRMultiDimElementAddress address:
				return MultiDimElementAddress(address);

			case IRNewMultiDimArray array:
				return NewMultiDimArray(array);

			case IRLoadIndirect load:
				return Dereference(load.Address, load.Type);

			case IRSizeOf size:
				return "((il2x_i32)sizeof(" + names.CType(size.MeasuredType) + "))";

			case IRCall call:
				return Call(call);

			case IRCallIndirect indirect:
				if (indirect.GcTransition && indirect != transitionCall)
				{
					throw new CompilationException($"Internal error: a call into native code in '{method.FullName}' is not a statement of its own, so the collector would not be told about it");
				}
				return CallIndirect(indirect);

			case IRLocalAlloc allocation:
			{
				bool zeroed = allocation.Zeroed && !state.Program.Optimization.DisableStackNulling;
				// a resumable function leaves the C stack for every call it makes: its memory is on the stack of the logical thread
				if (resumable) return "il2x_resumable_stack_alloc(" + Unsigned(allocation.Size, types.IntPtr) + ", " + (zeroed ? "1" : "0") + ")";
				return (zeroed ? "IL2X_STACK_ALLOC_ZEROED(" : "IL2X_STACK_ALLOC(") + Unsigned(allocation.Size, types.IntPtr) + ")";
			}

			case IRTypeObject typeObject:
			{
				// FromHandle is resumable under ThreadEmulation; call the C-ABI __entry stub
				// so typeof stays an expression without going through the frame ABI.
				var factoryMethod = types.TypeObjectFactory;
				string factoryName = factoryMethod.NeedsManagedEntryStub
					? names.ManagedEntryStub(factoryMethod)
					: names.Method(factoryMethod);
				string factory = factoryName + "((void*)&" + names.TypeInfo(typeObject.Described) + ")";
				return factoryMethod.ReturnType == typeObject.Type ? factory : "((" + names.CType(typeObject.Type) + ")" + factory + ")";
			}

			case IRAllocateObject allocation:
				return "((" + names.CType(allocation.Type) + ")il2x_new_object(&" + names.TypeInfo(allocation.Type) + "))";

			case IRFunctionPointer function:
			{
				string target = function.Unboxing ? names.UnboxThunk(function.Method)
					: function.Method.NeedsManagedEntryStub ? names.ManagedEntryStub(function.Method)
					: FunctionName(function.Method);
				return "((il2x_fnptr)" + target + ")";
			}

			case IRVirtualFunctionPointer function:
			{
				string target = Expr(function.Target);
				if (function.Method.DeclaringType.IsInterface)
				{
					return InterfaceMethod(Strip(As(function.Target, types.Object)), function.Method);
				}
				return "IL2X_VTABLE(IL2X_NULL_CHECK(" + target + "))[" + Number(function.Method.VTableSlot) + "]";
			}

			case IRCastClass cast:
				return TypeCheck(cast.Value, cast.TargetType, cast.Type, "il2x_cast");

			case IRIsInstance test:
				return TypeCheck(test.Value, test.TargetType, test.Type, "il2x_is_instance_of");

			case IRBox box:
				return names.BoxFunction(box.ValueType) + "(" + Strip(As(box.Value, box.ValueType)) + ")";

			case IRUnbox unbox:
				return "(&((" + names.Boxed(unbox.ValueType) + "*)il2x_unbox(" + Strip(As(unbox.Value, types.Object)) + ", &"
					+ names.TypeInfo(unbox.ValueType) + "))->value)";

			case IRCaughtException caught:
			{
				string variable = CaughtVariable(caught.Handler);
				string type = names.CType(caught.Type);
				return type == "il2x_object*" ? variable : "((" + type + ")" + variable + ")";
			}

			case IRLoadToken token:
				throw new CompilationException($"Metadata tokens are not supported (typeof and reflection): {token.Description}");

			default:
				throw new CompilationException($"Expression '{expression.GetType().Name}' cannot be emitted as C");
		}
	}

	private static string FloatConstant(IRConstFloat constant)
	{
		bool single = constant.Type.Kind == ResolvedTypeKind.Single;
		string? literal = CEmitState.FloatLiteral(constant.Value, single);
		if (literal != null) return literal;

		// C89 has no literals for these. A NaN has the sign of the constant: double.NaN and float.NaN have it
		// set, and negating a NaN changes nothing but the sign on every processor. The float is not the double
		// converted, which loses the sign on RISC-V.
		if (double.IsNaN(constant.Value))
		{
			string nan = single ? "il2x_f32_nan()" : "il2x_f64_nan()";
			return BitConverter.DoubleToInt64Bits(constant.Value) < 0 ? nan : "(-" + nan + ")";
		}
		string value = constant.Value > 0 ? "il2x_f64_infinity()" : "(-il2x_f64_infinity())";
		return single ? "((il2x_f32)" + value + ")" : value;
	}

	private string Unary(IRUnary unary)
	{
		var type = unary.Type;
		if (type.IsFloatingPoint) return "(-" + Expr(unary.Operand) + ")";
		if (type.Kind is not (ResolvedTypeKind.Int32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr))
		{
			throw new CompilationException($"Unary operator on '{type.FullName}' is not supported");
		}

		if (unary.Op == IRUnaryOp.Not) return "(~" + Signed(unary.Operand, type) + ")";

		// negation as unsigned subtraction: negating the smallest integer is undefined for signed types
		return "((" + names.CType(type) + ")(0 - " + Unsigned(unary.Operand, type) + "))";
	}

	private string Binary(IRBinary binary)
	{
		var type = binary.Type;
		var left = binary.Left;
		var right = binary.Right;

		if (type.IsFloatingPoint)
		{
			string a = As(left, type), b = As(right, type);
			switch (binary.Op)
			{
				case IRBinaryOp.Add: return "(" + a + " + " + b + ")";
				case IRBinaryOp.Subtract: return "(" + a + " - " + b + ")";
				case IRBinaryOp.Multiply: return "(" + a + " * " + b + ")";
				case IRBinaryOp.Divide: return "(" + a + " / " + b + ")";
				case IRBinaryOp.Remainder:
					return type.Kind == ResolvedTypeKind.Single ? "((il2x_f32)il2x_rem_f64(" + a + ", " + b + "))" : "il2x_rem_f64(" + a + ", " + b + ")";
				default: throw new CompilationException($"Operator '{binary.Op}' is not defined for floating point values");
			}
		}

		if (IsAddress(type))
		{
			// address arithmetic counts in bytes
			string pointerType = names.CType(type);
			bool leftIsAddress = IsAddress(left.Type), rightIsAddress = IsAddress(right.Type);
			if (binary.Op == IRBinaryOp.Add && leftIsAddress != rightIsAddress)
			{
				var address = leftIsAddress ? left : right;
				var offset = leftIsAddress ? right : left;
				return "((" + pointerType + ")((il2x_u8*)" + Expr(address) + " + " + Signed(offset, types.IntPtr) + "))";
			}
			if (binary.Op == IRBinaryOp.Subtract && leftIsAddress && !rightIsAddress)
			{
				return "((" + pointerType + ")((il2x_u8*)" + Expr(left) + " - " + Signed(right, types.IntPtr) + "))";
			}
			return "((" + pointerType + ")" + IntegerBinary(binary, types.IntPtr) + ")";
		}

		if (type.Kind is ResolvedTypeKind.Int32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr)
		{
			if (binary.Op == IRBinaryOp.Subtract && IsAddress(left.Type) && IsAddress(right.Type))
			{
				return "((" + names.CType(type) + ")((il2x_u8*)" + Expr(left) + " - (il2x_u8*)" + Expr(right) + "))";
			}
			return IntegerBinary(binary, type);
		}

		throw new CompilationException($"Arithmetic on '{type.FullName}' is not supported");
	}

	private string IntegerBinary(IRBinary binary, ResolvedType type)
	{
		string resultType = names.CType(type);
		var left = binary.Left;
		var right = binary.Right;

		switch (binary.Op)
		{
			// unsigned arithmetic wraps around, which is what IL asks for
			case IRBinaryOp.Add: return "((" + resultType + ")(" + Unsigned(left, type) + " + " + Unsigned(right, type) + "))";
			case IRBinaryOp.Subtract: return "((" + resultType + ")(" + Unsigned(left, type) + " - " + Unsigned(right, type) + "))";
			case IRBinaryOp.Multiply: return "((" + resultType + ")(" + Unsigned(left, type) + " * " + Unsigned(right, type) + "))";

			// division goes through the runtime: it throws on zero and on overflow
			case IRBinaryOp.Divide: return Divide("div", signed: true);
			case IRBinaryOp.Remainder: return Divide("rem", signed: true);
			case IRBinaryOp.DivideUnsigned: return Divide("div", signed: false);
			case IRBinaryOp.RemainderUnsigned: return Divide("rem", signed: false);

			case IRBinaryOp.And: return "(" + Signed(left, type) + " & " + Signed(right, type) + ")";
			case IRBinaryOp.Or: return "(" + Signed(left, type) + " | " + Signed(right, type) + ")";
			case IRBinaryOp.Xor: return "(" + Signed(left, type) + " ^ " + Signed(right, type) + ")";

			case IRBinaryOp.ShiftLeft: return "((" + resultType + ")(" + Unsigned(left, type) + " << " + ShiftCount(right, type) + "))";
			case IRBinaryOp.ShiftRight: return "(" + Signed(left, type) + " >> " + ShiftCount(right, type) + ")";
			case IRBinaryOp.ShiftRightUnsigned: return "((" + resultType + ")(" + Unsigned(left, type) + " >> " + ShiftCount(right, type) + "))";

			// checked arithmetic goes through the runtime, which throws OverflowException
			case IRBinaryOp.AddChecked: return Checked("add", signed: true);
			case IRBinaryOp.AddCheckedUnsigned: return Checked("add", signed: false);
			case IRBinaryOp.SubtractChecked: return Checked("sub", signed: true);
			case IRBinaryOp.SubtractCheckedUnsigned: return Checked("sub", signed: false);
			case IRBinaryOp.MultiplyChecked: return Checked("mul", signed: true);
			case IRBinaryOp.MultiplyCheckedUnsigned: return Checked("mul", signed: false);

			default: throw new CompilationException($"Operator '{binary.Op}' cannot be emitted as C");
		}

		string Checked(string operation, bool signed)
		{
			string suffix = type.Kind switch
			{
				ResolvedTypeKind.Int32 => signed ? "i32" : "u32",
				ResolvedTypeKind.Int64 => signed ? "i64" : "u64",
				_ => signed ? "native_int" : "native_uint"
			};
			string a = signed ? Signed(left, type) : Unsigned(left, type);
			string b = signed ? Signed(right, type) : Unsigned(right, type);
			string call = "il2x_" + operation + "_ovf_" + suffix + "(" + Strip(a) + ", " + Strip(b) + ")";
			return signed ? call : "((" + resultType + ")" + call + ")";
		}

		string Divide(string operation, bool signed)
		{
			// native int uses the 64 bit helpers, which are at least as wide
			string width = type.Kind == ResolvedTypeKind.Int32 ? "32" : "64";
			string a = signed ? Signed(left, type) : Unsigned(left, type);
			string b = signed ? Signed(right, type) : Unsigned(right, type);
			string call = "il2x_" + operation + (signed ? "_i" : "_u") + width + "(" + Strip(a) + ", " + Strip(b) + ")";

			bool exactType = signed && type.Kind != ResolvedTypeKind.IntPtr;
			return exactType ? call : "((" + resultType + ")" + call + ")";
		}
	}

	/// <summary>Shifting by the width of the type or more is undefined in C, so the count is masked unless it is a constant in range.</summary>
	private string ShiftCount(IRExpression count, ResolvedType type)
	{
		int bits = type.Kind switch
		{
			ResolvedTypeKind.Int32 => 32,
			ResolvedTypeKind.Int64 => 64,
			_ => 0 // native int: only known to the C compiler
		};
		int knownBits = bits == 0 ? 32 : bits;

		if (count is IRConstInt constant && constant.Value >= 0 && constant.Value < knownBits) return Number((int)constant.Value);

		// C# compilers already emit 'count & 31'; no need to mask twice
		if (count is IRBinary { Op: IRBinaryOp.And, Right: IRConstInt mask } && mask.Value >= 0 && mask.Value < knownBits)
		{
			return "(int)" + Stack(count);
		}

		string maskText = bits != 0 ? Number(bits - 1) : "(int)(sizeof(il2x_native_int) * 8 - 1)";
		return "((int)" + Stack(count) + " & " + maskText + ")";
	}

	private string Compare(IRCompare compare)
	{
		var left = compare.Left;
		var right = compare.Right;
		var leftType = left.Type.StackType;
		var rightType = right.Type.StackType;

		string op = compare.Op switch
		{
			IRCompareOp.Equal => "==",
			IRCompareOp.NotEqual => "!=",
			IRCompareOp.Less => "<",
			IRCompareOp.LessOrEqual => "<=",
			IRCompareOp.Greater => ">",
			_ => ">="
		};
		bool isEquality = compare.Op is IRCompareOp.Equal or IRCompareOp.NotEqual;

		if (leftType.IsFloatingPoint || rightType.IsFloatingPoint)
		{
			string a = Expr(left), b = Expr(right);
			if (!compare.Unsigned || isEquality) return "(" + a + " " + op + " " + b + ")";

			// unordered comparison: also true when an operand is NaN, which is the negation of the opposite comparison
			string opposite = compare.Op switch
			{
				IRCompareOp.Less => ">=",
				IRCompareOp.LessOrEqual => ">",
				IRCompareOp.Greater => "<=",
				_ => "<"
			};
			return "(!(" + a + " " + opposite + " " + b + "))";
		}

		bool leftIsReference = IsReferenceOrAddress(leftType), rightIsReference = IsReferenceOrAddress(rightType);
		if (leftIsReference || rightIsReference)
		{
			bool hasFunction = leftType.Kind == ResolvedTypeKind.FunctionPointer || rightType.Kind == ResolvedTypeKind.FunctionPointer;
			if (isEquality && hasFunction)
			{
				return "(" + Strip(As(left, types.FunctionPointer)) + " " + op + " " + Strip(As(right, types.FunctionPointer)) + ")";
			}
			if (isEquality && (leftIsReference || left is IRConstNull) && (rightIsReference || right is IRConstNull))
			{
				return "(" + Pointer(left) + " " + op + " " + Pointer(right) + ")";
			}

			// 'x > null' is how IL spells 'x != null'
			if (compare is { Op: IRCompareOp.Greater, Unsigned: true } && right is IRConstNull) return "(" + Expr(left) + " != 0)";

			// anything else compares addresses as unsigned integers
			return "(" + Unsigned(left, types.IntPtr) + " " + op + " " + Unsigned(right, types.IntPtr) + ")";
		}

		var common = leftType.Kind == ResolvedTypeKind.Int64 || rightType.Kind == ResolvedTypeKind.Int64 ? types.Int64
			: leftType.Kind == ResolvedTypeKind.IntPtr || rightType.Kind == ResolvedTypeKind.IntPtr ? types.IntPtr
			: types.Int32;
		return compare.Unsigned
			? "(" + Unsigned(left, common) + " " + op + " " + Unsigned(right, common) + ")"
			: "(" + Signed(left, common) + " " + op + " " + Signed(right, common) + ")";

		string Pointer(IRExpression value) => value is IRConstNull ? "0" : "(void*)" + Expr(value);
	}

	private string Convert(IRConvert convert)
	{
		var target = convert.Type;
		var source = convert.Operand;
		string targetType = names.CType(target);

		// addresses convert through native int
		var sourceType = IsReferenceOrAddress(source.Type) ? types.IntPtr : source.Type.StackType;
		string value = IsReferenceOrAddress(source.Type) ? "((il2x_native_int)" + Expr(source) + ")" : Stack(source);

		if (convert.Checked)
		{
			// the runtime checks the value against the range of the target type and throws OverflowException
			string range = target.Kind switch
			{
				ResolvedTypeKind.SByte => "IL2X_CONV_I1",
				ResolvedTypeKind.Byte or ResolvedTypeKind.Boolean => "IL2X_CONV_U1",
				ResolvedTypeKind.Int16 => "IL2X_CONV_I2",
				ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char => "IL2X_CONV_U2",
				ResolvedTypeKind.Int32 => "IL2X_CONV_I4",
				ResolvedTypeKind.UInt32 => "IL2X_CONV_U4",
				ResolvedTypeKind.Int64 => "IL2X_CONV_I8",
				ResolvedTypeKind.UInt64 => "IL2X_CONV_U8",
				ResolvedTypeKind.IntPtr => "IL2X_CONV_I",
				ResolvedTypeKind.UIntPtr => "IL2X_CONV_U",
				_ => throw new CompilationException($"Checked conversion to '{target.FullName}' is not supported")
			};
			string check = sourceType.IsFloatingPoint ? "il2x_conv_ovf_f64((il2x_f64)" + value
				: convert.SourceUnsigned ? "il2x_conv_ovf_u64((il2x_u64)(" + CNames.UnsignedCType(sourceType) + ")" + value
				: "il2x_conv_ovf_i64((il2x_i64)" + value;
			return "((" + targetType + ")" + check + ", " + range + "))";
		}

		if (target.IsFloatingPoint)
		{
			if (sourceType.IsFloatingPoint) return sourceType == target ? value : "((" + targetType + ")" + value + ")";
			return convert.SourceUnsigned
				? "((" + targetType + ")(" + CNames.UnsignedCType(sourceType) + ")" + value + ")"
				: "((" + targetType + ")" + value + ")";
		}

		if (sourceType.IsFloatingPoint)
		{
			// Deviation from .NET: converting a value that does not fit is undefined in C (.NET saturates).
			bool small = target.Kind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte
				or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16;
			return small ? "((" + targetType + ")(il2x_i32)" + value + ")" : "((" + targetType + ")" + value + ")";
		}

		// converting to an unsigned type zero extends, so the source is made unsigned first
		bool unsignedTarget = target.Kind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.Byte or ResolvedTypeKind.UInt16
			or ResolvedTypeKind.UInt32 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr;
		if (unsignedTarget)
		{
			string unsignedSource = CNames.UnsignedCType(sourceType);
			return unsignedSource == targetType
				? "((" + targetType + ")" + value + ")"
				: "((" + targetType + ")(" + unsignedSource + ")" + value + ")";
		}
		return "((" + targetType + ")" + value + ")";
	}

	// ---- memory ----

	private string FieldAccess(IRExpression target, ResolvedField field, bool nullCheck)
	{
		var declaringType = field.DeclaringType;
		string name = names.Field(field);

		// field of a struct held in a variable or produced as a value
		if (target is IRVariableAddress address && address.Variable.Type == declaringType) return Variable(address.Variable) + "." + name;
		if (target.Type == declaringType && declaringType.IsValueType) return Expr(target) + "." + name;

		if (IsUnalignedAccess(target, declaringType)) return UnalignedAccess(target, declaringType) + "." + name;

		string pointerType = declaringType.IsValueType ? names.CType(declaringType) + "*" : names.CType(declaringType);
		string pointer = Expr(target);
		if (nullCheck) pointer = "IL2X_NULL_CHECK(" + pointer + ")";
		if (names.CType(target.Type) != pointerType) pointer = "((" + pointerType + ")" + pointer + ")";
		return pointer + "->" + name;
	}

	/// <summary>
	/// Whether <see cref="FieldAccess"/> for a field of <paramref name="declaringType"/> names storage inside a
	/// volatile variable (directly, or through fields of nested structs) instead of going through a pointer.
	/// </summary>
	private bool IsInVolatileVariable(IRExpression target, ResolvedType declaringType)
	{
		if (target is IRVariableAddress address) return address.Variable.Type == declaringType && volatileVariables.Contains(address.Variable);
		if (target.Type != declaringType || !declaringType.IsValueType) return false;

		return target switch
		{
			IRVariableRef reference => volatileVariables.Contains(reference.Variable),
			IRLoadField load => IsInVolatileVariable(load.Target, load.Field.DeclaringType),
			_ => false
		};
	}

	/// <summary>The array as il2x_array*.</summary>
	private string ArrayReference(IRExpression array)
	{
		string text = Expr(array);
		return names.CType(array.Type) == "il2x_array*" ? text : "((il2x_array*)" + text + ")";
	}

	private string ElementAccess(IRExpression array, IRExpression index, ResolvedType elementType, bool nullCheck, bool boundsCheck)
	{
		string arrayText = ArrayReference(array);
		string indexText = Stack(index);

		if (boundsCheck)
		{
			indexText = (nullCheck ? "IL2X_ARRAY_NULL_INDEX_CHECK(" : "IL2X_ARRAY_INDEX_CHECK(") + arrayText + ", " + indexText + ")";
		}
		else if (nullCheck)
		{
			arrayText = "IL2X_NULL_CHECK(" + arrayText + ")";
		}
		return "IL2X_ARRAY_DATA(" + names.CType(elementType) + ", " + arrayText + ")[" + Strip(indexText) + "]";
	}

	/// <summary>The location of type <paramref name="type"/> an address points to.</summary>
	private string Dereference(IRExpression address, ResolvedType type)
	{
		while (address is IRConvert { Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } convert && IsAddress(convert.Operand.Type))
		{
			address = convert.Operand;
		}

		if (address is IRVariableAddress variable && variable.Variable.Type == type) return Variable(variable.Variable);
		if (IsUnalignedAccess(address, type)) return UnalignedAccess(address, type);

		string pointerType = names.CType(type) + "*";
		string? throughInteger = AddressThroughInteger(address);
		if (throughInteger != null) return "(*(" + pointerType + ")" + throughInteger + ")";

		string pointer = Expr(address);
		return names.CType(address.Type) == pointerType ? "(*" + pointer + ")" : "(*(" + pointerType + ")" + pointer + ")";
	}

	/// <summary>
	/// Whether a value of the type is read or written through an address that need not be a multiple of the
	/// alignment of the type, on a target where that matters (<see cref="IRUnalignedAddresses"/>).
	/// </summary>
	private bool IsUnalignedAccess(IRExpression address, ResolvedType type) =>
		unalignedAddresses != null && IRUnalignedAddresses.NeedsAlignment(type) && unalignedAddresses.Contains(address);

	/// <summary>The location of type <paramref name="type"/> at such an address: the same as a member of a packed struct, see il2x_unaligned.h.</summary>
	private string UnalignedAccess(IRExpression address, ResolvedType type)
	{
		// the address of a field that is used right here: the field as the member of its struct that it is
		if (address is IRFieldAddress field && field.Field.FieldType == type) return FieldAccess(field.Target, field.Field, field.NullCheck);

		state.UseNativeHeader(CRuntimeFiles.UnalignedHeader);
		return "IL2X_UNALIGNED(" + names.CType(type) + ", " + (AddressThroughInteger(address) ?? Expr(address)) + ")";
	}

	/// <summary>
	/// Like <see cref="Dereference"/>, but when this method has protected regions the access goes through a
	/// <c>volatile</c> pointer so stores stay visible after <c>longjmp</c> even if the address was copied into
	/// a non-volatile temp (e.g. <c>s = &amp;lockTaken; *s = 1</c>).
	/// </summary>
	private string VolatileAwareDereference(IRExpression address, ResolvedType type)
	{
		while (address is IRConvert { Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } convert && IsAddress(convert.Operand.Type))
		{
			address = convert.Operand;
		}

		// Direct &local: write the variable itself (already volatile when FindVolatileVariables marked it).
		if (address is IRVariableAddress variable && variable.Variable.Type == type) return Variable(variable.Variable);

		// Struct locals a handler can observe are try-locals (escaped memory, not volatile); a volatile struct
		// store would only reintroduce the volatile struct copies that PNaCl and Emscripten reject.
		// An unaligned address is that of a field of a struct, which is such memory as well.
		if (body.Regions.Count == 0 || type.Kind == ResolvedTypeKind.Struct || IsUnalignedAccess(address, type)) return Dereference(address, type);

		string pointerType = "volatile " + names.CType(type) + "*";
		string? throughInteger = AddressThroughInteger(address);
		if (throughInteger != null) return "(*(" + pointerType + ")" + throughInteger + ")";

		return "(*(" + pointerType + ")(void*)" + Expr(address) + ")";
	}

	/// <summary>
	/// The C pointer behind an address that IL carries as a native integer, or null when the expression is not
	/// one. C# compiles '(T*)&amp;local' and 'fixed' to conv.u, and indexing such a pointer to additions of native
	/// integers. The address is still the same, and so is the result of counting bytes from it; written as
	/// pointer arithmetic, the variable stays visible to the C compiler. Through an integer it must assume the
	/// pointer leads anywhere, and keeps every struct that is read through a pointer (the elements of a vector,
	/// a Vector128&lt;int&gt; reinterpreted as Vector128&lt;float&gt;) in memory, copy by copy.
	/// </summary>
	private string? AddressThroughInteger(IRExpression expression)
	{
		switch (expression)
		{
			case IRConvert { Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } convert:
				return IsAddress(convert.Operand.Type) ? Expr(convert.Operand) : AddressThroughInteger(convert.Operand);

			case IRBinary { Op: IRBinaryOp.Add, Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } sum:
			{
				string? left = AddressThroughInteger(sum.Left);
				if (left != null) return "((il2x_u8*)" + left + " + " + Signed(sum.Right, types.IntPtr) + ")";
				string? right = AddressThroughInteger(sum.Right);
				return right != null ? "((il2x_u8*)" + right + " + " + Signed(sum.Left, types.IntPtr) + ")" : null;
			}

			case IRBinary { Op: IRBinaryOp.Subtract, Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } difference:
			{
				string? left = AddressThroughInteger(difference.Left);
				return left != null ? "((il2x_u8*)" + left + " - " + Signed(difference.Right, types.IntPtr) + ")" : null;
			}

			default:
				return null;
		}
	}

	// ---- calls ----

	/// <summary>Name of the C function to call for a method.</summary>
	private string FunctionName(ResolvedMethod target)
	{
		var native = target.GetNativeExtern(NativeTarget.C);
		if (native != null)
		{
			state.UseNativeHeader(native.Header);
			return native.Name;
		}
		if (target.IntrinsicName == RuntimeIntrinsics.StringAllocate)
		{
			state.UsesStrings = true;
			return CStringTable.AllocateFunction;
		}
		if (!CEmitState.HasFunction(target))
		{
			throw new CompilationException($"'{target.FullName}' has no body and is not mapped to a C function with [NativeExtern]");
		}
		return names.Method(target);
	}

	private string Call(IRCall call, bool resultUsed = true)
	{
		var target = call.Method;
		if (IsResumableCall(call))
		{
			throw new CompilationException(
				$"Resumable emit: managed call to '{target.FullName}' remains nested in an expression; flatten it to a temp first ({method.FullName})");
		}
		var arguments = call.Operands;
		var native = call.Kind == IRCallKind.Direct ? target.GetNativeExtern(NativeTarget.C) : null;
		if (native != null && !target.IsStatic) throw new CompilationException($"[NativeExtern] methods must be static: {target.FullName}");

		// C needs the complete type of a struct a function returns, also when the caller drops the result
		if (target.ReturnType.Kind == ResolvedTypeKind.Struct) names.Uses?.Add(target.ReturnType);

		var builder = new StringBuilder();
		int first = 0;

		if (!target.IsStatic)
		{
			first = 1;
			var receiver = arguments[0];
			string receiverText = Expr(receiver);

			switch (call.Kind)
			{
				case IRCallKind.Direct:
				{
					builder.Append(FunctionName(target)).Append('(');
					string receiverType = names.CType(target.ThisType!);
					string text = call.NullCheck ? "IL2X_NULL_CHECK(" + receiverText + ")" : receiverText;
					builder.Append(names.CType(receiver.Type) != receiverType ? "(" + receiverType + ")" + text : Strip(text));
					break;
				}

				case IRCallKind.Virtual:
				{
					// every implementation of a slot takes its own class as receiver; all object pointers are passed alike
					string receiverType = names.CType(target.DeclaringType);
					string table = "IL2X_VTABLE(" + (call.NullCheck ? "IL2X_NULL_CHECK(" + receiverText + ")" : receiverText) + ")";
					builder.Append("((").Append(state.FunctionPointerType(target, receiverType)).Append(')').Append(table)
						.Append('[').Append(Number(target.VTableSlot)).Append("])(").Append(Strip(As(receiver, target.DeclaringType)));
					break;
				}

				case IRCallKind.GenericVirtual:
					// the dispatcher checks the receiver for null and calls the implementation of its type
					builder.Append(names.GenericVirtualDispatcher(target)).Append('(').Append(Strip(As(receiver, types.Object)));
					break;

				default:
				{
					// il2x_interface_methods throws NullReferenceException for a null receiver
					string receiverObject = Strip(As(receiver, types.Object));
					builder.Append("((").Append(state.FunctionPointerType(target, "il2x_object*")).Append(')').Append(InterfaceMethod(receiverObject, target))
						.Append(")(").Append(receiverObject);
					break;
				}
			}
		}
		else
		{
			builder.Append(FunctionName(target)).Append('(');
		}

		for (int i = first; i != arguments.Length; ++i)
		{
			if (i != 0) builder.Append(", ");
			var parameterType = target.ParameterTypes[i - first];

			if (native != null && parameterType.IsNativeVector)
			{
				// vector structs are passed to native functions as the vector type of the C compiler
				// the value is the argument of a macro: it keeps its parentheses
				builder.Append(NativeVectorMacro(parameterType, toNative: true, target)).Append(As(arguments[i], parameterType)).Append(')');
			}
			else if (native != null && IsConstantExpected(target, i - first))
			{
				// Deviation from .NET: there is no fallback for an immediate operand that is not a constant;
				// the C intrinsic behind the method only compiles with a literal.
				if (arguments[i] is not IRConstInt immediate)
				{
					throw new CompilationException($"Argument '{target.Definition.Parameters[i - first].Name}' of '{target.FullName}' must be a constant: "
						+ "it is an immediate operand of the instruction");
				}
				builder.Append(immediate.Value.ToString(CultureInfo.InvariantCulture));
			}
			// the declared parameter types of native functions are unknown; void* converts to any object pointer
			else if (native != null && IsAddress(parameterType)) builder.Append("(void*)").Append(Expr(arguments[i]));
			else builder.Append(Strip(As(arguments[i], parameterType)));
		}
		builder.Append(')');

		if (native != null && target.ReturnType.IsNativeVector)
		{
			return NativeVectorMacro(target.ReturnType, toNative: false, target) + builder + ")";
		}

		// native functions may declare another return type than the managed signature (const char*, size_t, ...)
		bool castResult = resultUsed && native != null && target.ReturnType.Kind is not (ResolvedTypeKind.Void or ResolvedTypeKind.Struct);
		return castResult ? "((" + names.CType(target.ReturnType) + ")" + builder + ")" : builder.ToString();
	}

	/// <summary>
	/// Call through a function pointer. The pointer is cast to the signature of the call site; pointers that
	/// IL keeps in integers or data pointers (the tables of native interfaces) are cast the same way.
	/// </summary>
	private string CallIndirect(IRCallIndirect call)
	{
		if (call.Type.Kind == ResolvedTypeKind.Struct) names.Uses?.Add(call.Type);

		string convention = call.Convention switch
		{
			IRCallingConvention.Managed => "",
			IRCallingConvention.Cdecl => "IL2X_CDECL ",
			IRCallingConvention.StdCall => "IL2X_STDCALL ",
			IRCallingConvention.ThisCall => "IL2X_THISCALL ",
			IRCallingConvention.FastCall => "IL2X_FASTCALL ",
			_ => "IL2X_CALL_UNMANAGED "
		};

		var builder = new StringBuilder();
		builder.Append("((").Append(names.CType(call.Type)).Append(" (").Append(convention).Append("*)(");
		if (call.ParameterTypes.Count == 0) builder.Append("void");
		for (int i = 0; i != call.ParameterTypes.Count; ++i)
		{
			if (i != 0) builder.Append(", ");
			builder.Append(names.CType(call.ParameterTypes[i]));
		}
		builder.Append("))").Append(Expr(call.Function)).Append(")(");

		for (int i = 0; i != call.ParameterTypes.Count; ++i)
		{
			if (i != 0) builder.Append(", ");
			builder.Append(Strip(As(call.Operands[i], call.ParameterTypes[i])));
		}
		return builder.Append(')').ToString();
	}

	/// <summary>
	/// The start of the macro of il2x_simd.h that converts a vector struct to the vector type of the C compiler
	/// or back, up to the value it converts: 'IL2X_TO_SIMD(Type, '.
	/// </summary>
	private string NativeVectorMacro(ResolvedType vectorType, bool toNative, ResolvedMethod target)
	{
		if (state.NativeVectorKind(vectorType) == null)
		{
			throw new CompilationException($"'{vectorType.FullName}' has no native vector type in the SIMD level '{state.Simd.BuildLevel}', "
				+ $"so '{target.FullName}' cannot be called");
		}
		names.Uses?.Add(vectorType);
		return (toNative ? "IL2X_TO_SIMD(" : "IL2X_FROM_SIMD(") + names.Type(vectorType) + ", ";
	}

	/// <summary>The parameter is marked [ConstantExpected]: an immediate operand the C intrinsic needs as a literal.</summary>
	private static bool IsConstantExpected(ResolvedMethod method, int parameterIndex)
	{
		var parameter = method.Definition.Parameters[parameterIndex];
		return parameter.HasCustomAttributes
			&& parameter.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Diagnostics.CodeAnalysis.ConstantExpectedAttribute");
	}

	/// <summary>
	/// The function that runs for an object when a method is called through an interface, as il2x_fnptr. The
	/// runtime throws NullReferenceException for a null receiver.
	/// </summary>
	private string InterfaceMethod(string receiverObject, ResolvedMethod method)
	{
		string type = "&" + names.TypeInfo(method.DeclaringType);

		// an object that names what implements the interface for it when the call runs (IDynamicInterfaceCastable)
		// may name something without a body for the method
		if (state.Program.DynamicInterfaces.Contains(method.DeclaringType))
		{
			return "il2x_dynamic_cast_method(" + receiverObject + ", " + type + ", " + Number(method.VTableSlot) + ")";
		}
		return "il2x_interface_methods(" + receiverObject + ", " + type + ")[" + Number(method.VTableSlot) + "]";
	}

	private string TypeCheck(IRExpression value, ResolvedType targetType, ResolvedType resultType, string function)
	{
		string text = Strip(As(value, types.Object));
		string result;

		if (targetType == types.Object)
		{
			result = As(value, types.Object);
		}
		else
		{
			// An array of references is matched by what its elements are (array covariance); arrays of values
			// by their exact type. Deviation from .NET: generic interface variance is not taken into account,
			// except for the collection interfaces of arrays.
			string kind = targetType.IsInterface ? "_interface"
				: targetType.IsArray && targetType.ElementType is { IsValueType: false, IsPointerLike: false } ? "_array"
				: targetType.IsArray || targetType.IsValueType || targetType.IsEffectivelySealed ? "_exact"
				: targetType.Kind == ResolvedTypeKind.Class ? "_class"
				: throw new CompilationException($"Cannot test for type '{targetType.FullName}'");
			result = function + kind + "(" + text + ", &" + names.TypeInfo(targetType) + ")";
		}

		string type = names.CType(resultType);
		return type == "il2x_object*" ? result : "((" + type + ")" + result + ")";
	}

	// ---- constant data ----

	/// <summary>
	/// Writes the data of an array initializer as a typed constant table, so it is correct on big endian targets too.
	/// Returns the name of the table.
	/// </summary>
	private string EmitData(byte[] data, ResolvedType? elementType)
	{
		string name = state.NewDataName();
		var kind = elementType?.Kind ?? ResolvedTypeKind.Byte;
		if (kind == ResolvedTypeKind.Enum) kind = elementType!.ElementType!.Kind;

		int size = kind switch
		{
			ResolvedTypeKind.Boolean or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte => 1,
			ResolvedTypeKind.Char or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16 => 2,
			ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Single => 4,
			ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.Double => 8,
			_ => 0
		};

		var values = new List<string>();
		if (size != 0 && data.Length % size == 0)
		{
			for (int offset = 0; offset < data.Length; offset += size)
			{
				var bytes = data.AsSpan(offset, size);
				string? value = kind switch
				{
					ResolvedTypeKind.Boolean or ResolvedTypeKind.Byte => Number(bytes[0]),
					ResolvedTypeKind.SByte => CEmitState.Int32Literal((sbyte)bytes[0]),
					ResolvedTypeKind.Char or ResolvedTypeKind.UInt16 => Number(BinaryPrimitives.ReadUInt16LittleEndian(bytes)),
					ResolvedTypeKind.Int16 => CEmitState.Int32Literal(BinaryPrimitives.ReadInt16LittleEndian(bytes)),
					ResolvedTypeKind.Int32 => CEmitState.Int32Literal(BinaryPrimitives.ReadInt32LittleEndian(bytes)),
					ResolvedTypeKind.UInt32 => BinaryPrimitives.ReadUInt32LittleEndian(bytes).ToString(CultureInfo.InvariantCulture) + "U",
					ResolvedTypeKind.Int64 => CEmitState.Int64Literal(BinaryPrimitives.ReadInt64LittleEndian(bytes)),
					ResolvedTypeKind.UInt64 => "IL2X_U64_C(" + BinaryPrimitives.ReadUInt64LittleEndian(bytes).ToString(CultureInfo.InvariantCulture) + ")",
					ResolvedTypeKind.Single => CEmitState.FloatLiteral(BinaryPrimitives.ReadSingleLittleEndian(bytes), single: true),
					_ => CEmitState.FloatLiteral(BinaryPrimitives.ReadDoubleLittleEndian(bytes), single: false)
				};
				if (value == null)
				{
					values.Clear();
					break;
				}
				values.Add(value);
			}
		}

		string type;
		if (values.Count != 0)
		{
			type = names.CType(types.GetPrimitiveType(kind));
		}
		else
		{
			// unknown element type, or values without a C literal: raw bytes in the little endian layout of IL
			type = "il2x_u8";
			foreach (byte b in data) values.Add(Number(b));
		}

		prelude.Append("static const ").Append(type).Append(' ').Append(name).Append('[').Append(values.Count).Append("] =\n{");
		for (int i = 0; i != values.Count; ++i)
		{
			prelude.Append(i % 16 == 0 ? "\n\t" : " ").Append(values[i]);
			if (i + 1 != values.Count) prelude.Append(',');
		}
		prelude.Append("\n};\n\n");
		return name;
	}

	// ---- text helpers ----

	private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

	/// <summary>Removes one pair of parentheses that encloses the whole expression.</summary>
	private static string Strip(string text)
	{
		if (text.Length < 2 || text[0] != '(' || text[^1] != ')') return text;

		int depth = 0;
		for (int i = 0; i != text.Length - 1; ++i)
		{
			if (text[i] == '(') ++depth;
			else if (text[i] == ')' && --depth == 0) return text;
		}
		return text[1..^1];
	}
}
