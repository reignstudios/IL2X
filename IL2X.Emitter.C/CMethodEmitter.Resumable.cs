using System.Globalization;
using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.C;

/// <summary>
/// Resumable method ABI under <see cref="CTargetDescription.ThreadEmulation"/>:
/// locals live in a heap frame; managed calls use push/call/pop with a resume pc.
/// Intra-method control flow keeps C gotos (valid within one C invocation).
/// Try/catch state also lives in the heap frame and is re-armed on every C entry (asm.js: from the one setjmp
/// of the entry); longjmp is only valid within that same C invocation (see <see cref="EmitResumableExceptionRearm"/>).
/// </summary>
internal sealed partial class CMethodEmitter
{
	private const string FramePointer = "f";
	private const string ResumableReturnSlot = "il2x_ret";
	private const string ResumableStatusLocal = "il2x_r";

	/// <summary>Resume-point labels; their 1-based index is stored in <c>f-&gt;base.pc</c> (0 = first entry).</summary>
	private readonly List<string> resumeLabels = [];

	/// <summary>
	/// Whether this call site must use push/call/pop with a resume pc.
	/// Direct callees follow <see cref="CEmitState.UsesResumableAbi"/> (needs a generated body).
	/// Virtual, interface, and generic-virtual sites always do under ResumableEmit: the slot method is
	/// often abstract (<c>HasFunction</c> false) while every reachable implementation was emitted with
	/// the frame ABI — calling through <c>il2x_interface_methods</c> / vtables as an ordinary C function
	/// is the Json abort(6) failure mode.
	/// </summary>
	private bool IsResumableCall(IRCall call)
	{
		if (!state.ResumableEmit) return false;
		if (call.Method.GetNativeExport(NativeTarget.C) != null) return false;
		if (call.Kind == IRCallKind.Direct) return state.UsesResumableAbi(call.Method);
		// Virtual / Interface / GenericVirtual: runtime target (or dispatcher) uses the frame ABI.
		return call.Method.GetNativeExtern(NativeTarget.C) == null;
	}

	private bool IsResumableCall(IRExpression expression) =>
		expression is IRCall call && IsResumableCall(call);

	/// <summary>
	/// Natives that may park the logical thread under emulation. Emit as a resume point so
	/// BLOCKED can return to the scheduler; on resume the call is re-entered.
	/// </summary>
	private bool IsParkableNativeCall(IRCall call)
	{
		if (!state.ResumableEmit) return false;
		if (call.Kind != IRCallKind.Direct) return false;
		var native = call.Method.GetNativeExtern(NativeTarget.C);
		if (native == null) return false;
		return native.Name is "il2x_thread_join" or "il2x_time_yield" or "il2x_time_sleep"
			or "il2x_monitor_enter" or "il2x_monitor_wait"
			or "il2x_sync_count_wait" or "il2x_sync_any_wait";
	}

	private bool IsParkableNativeCall(IRExpression expression) =>
		expression is IRCall call && IsParkableNativeCall(call);

	private bool NeedsResumePoint(IRExpression expression) =>
		IsResumableCall(expression) || IsParkableNativeCall(expression);

	/// <summary>Stable frame field for parameter <paramref name="index"/> including 'this' at 0 for instance methods.</summary>
	internal static string ResumableParameterField(ResolvedMethod target, int index)
	{
		if (!target.IsStatic && index == 0) return "self";
		int paramIndex = target.IsStatic ? index : index - 1;
		return "p" + paramIndex.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// Lift every nested managed call that uses the resumable ABI to a statement-level resume point
	/// (temps + later EmitResumableCall). Statement-level <see cref="IRAssign"/>/<see cref="IREvaluate"/>
	/// whose value is itself the call stay put — those are the resume points. Nested sites include
	/// field/element/indirect stores, binary/unary ops, call arguments, terminators, and any other
	/// operand tree. <see cref="IRCallIndirect"/> is not lifted here (managed calli is rare; cover later if needed).
	/// </summary>
	private void FlattenManagedCalls()
	{
		foreach (var block in body.Blocks)
		{
			var rewritten = new List<IRStatement>(block.Statements.Count * 2);
			foreach (var statement in block.Statements)
			{
				FlattenManagedCallsInNode(statement, rewritten, StatementLevelCall(statement));
				rewritten.Add(statement);
			}
			block.Statements.Clear();
			block.Statements.AddRange(rewritten);

			if (block.Terminator != null)
			{
				var beforeTerminator = new List<IRStatement>();
				FlattenManagedCallsInNode(block.Terminator, beforeTerminator, statementCall: null);
				if (beforeTerminator.Count != 0)
					block.Statements.AddRange(beforeTerminator);
			}
		}
	}

	/// <summary>
	/// The single call that may remain embedded in a statement because EmitStatement turns it into a
	/// resume point. Any other resumable call in the tree must become its own assign/evaluate first.
	/// </summary>
	private static IRExpression? StatementLevelCall(IRStatement statement) => statement switch
	{
		IRAssign assign when assign.Value is IRCall call => call,
		IREvaluate evaluate when evaluate.Expression is IRCall call => call,
		_ => null
	};

	/// <summary>
	/// Depth-first, left-to-right: spill each resumable <see cref="IRCall"/> operand that is not
	/// <paramref name="statementCall"/> into <paramref name="before"/> in evaluation order.
	/// </summary>
	private void FlattenManagedCallsInNode(IRNode node, List<IRStatement> before, IRExpression? statementCall)
	{
		for (int i = 0; i != node.Operands.Length; ++i)
		{
			var operand = node.Operands[i];
			FlattenManagedCallsInNode(operand, before, statementCall: null);

			if (!NeedsResumePoint(operand) || ReferenceEquals(operand, statementCall)) continue;

			var call = (IRCall)operand;
			if (call.Type.Kind == ResolvedTypeKind.Void)
			{
				before.Add(new IREvaluate(call));
				state.Diagnostics.Error(
					"Resumable emit: void managed/parkable call nested in an expression; lift it to a statement",
					method.FullName);
				node.Operands[i] = new IRConstNull(types.Object);
				continue;
			}

			var temp = body.NewTemp(call.Type);
			// Name the temp now so AssignVariableNames (already run) is extended.
			variableNames[temp] = "t" + Number(temp.Index);
			before.Add(new IRAssign(temp, call));
			node.Operands[i] = new IRVariableRef(temp);
		}
	}

	private void EmitFrameTypedef(StringBuilder output)
	{
		string frameType = state.FrameTypeName(method);
		output.Append("typedef struct ").Append(frameType).Append("\n{\n");
		output.Append("\til2x_resumable_frame base;\n");
		if (method.ReturnType.Kind != ResolvedTypeKind.Void)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(' ').Append(ResumableReturnSlot).Append(";\n");

		foreach (var parameter in body.Parameters)
			output.Append('\t').Append(names.CType(parameter.Type)).Append(' ').Append(variableNames[parameter]).Append(";\n");

		if (tryLocals.Count != 0)
		{
			output.Append("\tstruct\n\t{\n");
			foreach (var variable in tryLocals)
				output.Append("\t\t").Append(names.CType(variable.Type)).Append(' ').Append(TryLocalMember(variable)).Append(";\n");
			output.Append("\t} ").Append(TryLocals).Append(";\n");
		}

		foreach (var variable in body.Locals.Concat(body.Temps).Concat(body.StackSlots))
		{
			if (tryLocals.Contains(variable)) continue;
			if (portableGcShadow && gcFrameBacked.Contains(variable)) continue;
			if (portableGcShadow && gcStructStorageNames.ContainsKey(variable)) continue;
			output.Append('\t').Append(names.CType(variable.Type)).Append(' ').Append(variableNames[variable]).Append(";\n");
		}

		foreach (var root in gcTypedStructRoots)
		{
			if (tryLocals.Contains(root.Variable)) continue;
			output.Append('\t').Append(names.CType(root.Variable.Type)).Append(' ').Append(root.StorageName).Append(";\n");
		}

		/* Shadow GC metadata in the heap frame so slots stay valid across park/return. */
		if (HasGcFrame)
		{
			int count = GcSlotCount;
			int typedCount = gcTypedStructRoots.Count;
			if (count != 0) output.Append("\tvoid* il2x_gc_slots[").Append(count).Append("];\n");
			foreach (var root in gcTypedStructRoots)
			{
				if (root.Variable.Type.RequiresRuntimeType || root.OffsetExpressions.Count == 0) continue;
				output.Append("\til2x_u32 ").Append(root.StorageName).Append("_offs[").Append(root.OffsetExpressions.Count).Append("];\n");
			}
			if (typedCount != 0) output.Append("\til2x_gc_typed_root il2x_gc_typed[").Append(typedCount).Append("];\n");
			output.Append("\til2x_gc_frame il2x_gc_frame;\n");
		}

		// Exception frames + try bookkeeping: must outlive a park/return so the next C entry can re-arm setjmp.
		foreach (var region in requestedStubs)
			output.Append("\til2x_u8 ").Append(TryActiveFieldName(region)).Append(";\n");
		foreach (var (type, name) in frameExceptionFields)
			output.Append('\t').Append(type).Append(' ').Append(name).Append(";\n");

		output.Append("} ").Append(frameType).Append(";\n\n");
	}

	private string ResumableDefinitionSignature() =>
		CEmitState.NoInlining(method) + "int " + CEmitState.CallingConvention(method) + names.Method(method) + "(il2x_resumable_frame* bf)";

	private void EmitResumableDeclarations(StringBuilder output, StringBuilder zeroing)
	{
		output.Append('\t').Append(state.FrameTypeName(method)).Append("* ").Append(FramePointer)
			.Append(" = (").Append(state.FrameTypeName(method)).Append("*)bf;\n");
		output.Append("\tint ").Append(ResumableStatusLocal).Append(";\n");
		if (frameLandings.Count != 0) output.Append("\tjmp_buf ").Append(CallContext).Append(";\n");

		bool zeroLocals = body.InitLocals && !state.Program.Optimization.DisableStackNulling;
		if (tryLocals.Count != 0)
		{
			foreach (var variable in tryLocals)
			{
				if (variable.Kind != IRVariableKind.Parameter || (portableGcShadow && gcStructStorageNames.ContainsKey(variable))) continue;
				zeroing.Append('\t').Append(Variable(variable)).Append(" = ").Append(FramePointer).Append("->")
					.Append(variableNames[variable]).Append(";\n");
			}
		}

		if (zeroLocals)
		{
			foreach (var variable in body.Locals)
			{
				if (gcFrameBacked.Contains(variable)) continue;
				string access = Variable(variable);
				if (names.ContainsUnion(variable.Type) || variable.Type.Kind == ResolvedTypeKind.Struct)
					zeroing.Append("\tmemset((void*)&").Append(access).Append(", 0, sizeof(").Append(names.CType(variable.Type)).Append("));\n");
				else
					zeroing.Append('\t').Append(access).Append(" = 0;\n");
			}
		}

		foreach (string declaration in exceptionVariables) output.Append('\t').Append(declaration).Append(";\n");

		if (portableGcShadow && method.ReturnType.IsObjectReference)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_gc_ret;\n");
		if (portableGcShadow && method.ReturnType.Kind == ResolvedTypeKind.Struct && method.ReturnType.ContainsReferences)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_gc_ret_st;\n");
		else if (portableGcShadow && method.ReturnType.Kind != ResolvedTypeKind.Void && !method.ReturnType.IsObjectReference)
			output.Append('\t').Append(names.CType(method.ReturnType)).Append(" il2x_gc_ret_val;\n");
	}

	private void EmitResumableDispatch(StringBuilder output)
	{
		output.Append("\tswitch (").Append(FramePointer).Append("->base.pc)\n\t{\n");
		output.Append("\tcase 0: break;\n");
		for (int i = 0; i != resumeLabels.Count; ++i)
		{
			output.Append("\tcase ").Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append(": goto ")
				.Append(resumeLabels[i]).Append(";\n");
		}
		output.Append("\tdefault:\n");
		EmitResumableExceptionDetach(output, indent: "\t\t");
		output.Append("\t\treturn IL2X_RESUMABLE_EXCEPTION;\n\t}\n");
	}

	/// <summary>
	/// Re-arm every active try frame before pc dispatch, and the frame of a filter that is running. Outer
	/// regions first so the TLS chain is outermost→innermost; a filter runs inside the regions around the
	/// region of its handler. A longjmp from <c>il2x_throw</c> is only valid until this C function returns;
	/// when a managed call parks we detach the chain and re-arm on the next entry (same shape as
	/// <c>Tests_Hosted/_fiber_exp/resumable_try.c</c>).
	/// With <see cref="setjmpPerCall"/> the one setjmp of the entry comes first (<see cref="EmitCallSetjmp"/>),
	/// and the active frames get its context, like the frames this entry arms later.
	/// </summary>
	private void EmitResumableExceptionRearm(StringBuilder output)
	{
		if (setjmpPerCall) EmitCallSetjmp(output);

		// Only regions that received a try_N stub (and thus an unwind label).
		if (requestedStubs.Count == 0) return;

		var frames = requestedStubs
			.Select(region => (Depth: RegionDepth(region) * 2, Active: TryActiveAccess(region), Frame: FrameVariable(region), Landing: RegionUnwindLabel(region)))
			.Concat(resumableFilters.Select(handler =>
				(Depth: RegionDepth(handler.Region) * 2 + 1, Active: FilterActiveAccess(handler), Frame: FilterFrameVariable(handler), Landing: FilterEndLabel(handler))))
			.OrderBy(entry => entry.Depth).ToList();
		output.Append("\t/* Re-arm active try frames; longjmp only valid within this C invocation. */\n");
		foreach (var (_, active, frame, landing) in frames)
		{
			output.Append("\tif (").Append(active).Append(")\n\t{\n");
			if (tryLocals.Count != 0)
			{
				output.Append("\t\t").Append(frame).Append(".locals = (void*)&").Append(FramePointer)
					.Append("->").Append(TryLocals).Append(";\n");
			}
			output.Append("\t\tIL2X_EXCEPTION_FRAME_PUSH(").Append(frame).Append(");\n");
			if (setjmpPerCall)
			{
				output.Append("\t\tIL2X_EXCEPTION_FRAME_ARM(").Append(frame).Append(", ").Append(CallContext).Append(");\n");
			}
			else
			{
				output.Append("\t\tif (setjmp(").Append(frame).Append(".context) != 0) goto ")
					.Append(landing).Append(";\n");
			}
			output.Append("\t}\n");
		}
	}

	/// <summary>
	/// Unlink this method's exception frames from the TLS chain before leaving this C invocation.
	/// Active flags stay set so the next entry re-arms; longjmp into a returned frame is undefined.
	/// </summary>
	private void EmitResumableExceptionDetach(StringBuilder code, string indent = "\t")
	{
		var frames = frameExceptionFields.Where(field => field.Type == "il2x_exception_frame").Select(field => field.Name).ToList();
		if (frames.Count == 0) return;

		code.Append(indent).Append("{\n");
		code.Append(indent).Append("\til2x_exception_frame* il2x_ex_top = il2x_exception_frame_top;\n");
		code.Append(indent).Append("\twhile (il2x_ex_top != 0 && (");
		for (int i = 0; i != frames.Count; ++i)
		{
			if (i != 0) code.Append(" || ");
			code.Append("il2x_ex_top == &").Append(FramePointer).Append("->").Append(frames[i]);
		}
		code.Append("))\n");
		code.Append(indent).Append("\t{\n");
		code.Append(indent).Append("\t\til2x_exception_frame_top = il2x_ex_top->previous;\n");
		code.Append(indent).Append("\t\til2x_ex_top = il2x_exception_frame_top;\n");
		code.Append(indent).Append("\t}\n");
		code.Append(indent).Append("}\n");
	}

	private static int RegionDepth(IRProtectedRegion region)
	{
		int depth = 0;
		for (var current = region.Parent; current != null; current = current.Parent) depth++;
		return depth;
	}

	private int AllocResume()
	{
		string label = "il2x_resume_" + Number(resumeLabels.Count);
		resumeLabels.Add(label);
		return resumeLabels.Count; // 1-based pc
	}

	/// <summary>
	/// After a statement that may have run <c>il2x_emulation_spin_tick</c>, return BLOCKED when
	/// sticky is set so the scheduler can run other logical threads.
	/// </summary>
	private void EmitEmulationCoopPoll(StringBuilder code)
	{
		int resumePc = AllocResume();
		string resumeLabel = resumeLabels[resumePc - 1];
		state.UseNativeHeader(CRuntimeFiles.ResumableHeader);
		code.Append("\tif (il2x_emulation_blocked_pending())\n\t{\n");
		code.Append("\t\t").Append(FramePointer).Append("->base.pc = ").Append(Number(resumePc)).Append(";\n");
		code.Append("\t\t(void)il2x_emulation_take_blocked();\n");
		EmitResumableExceptionDetach(code, indent: "\t\t");
		EmitGcRetainReset(code);
		code.Append("\t\treturn IL2X_RESUMABLE_BLOCKED;\n\t}\n");
		code.Append(resumeLabel).Append(":\n");
	}

	/// <summary>
	/// Emit a parkable native as a resume point: call, then return BLOCKED when
	/// <c>il2x_emulation_take_blocked</c> is set so the scheduler can run other logical threads.
	/// Join/Sleep re-enter the call on resume (condition may still be pending). Yield resumes
	/// after the call — re-yielding would immediately re-park and starve the loop counter.
	/// </summary>
	private void EmitParkableNativeCall(StringBuilder code, IRCall call, IRVariable? resultTarget, bool resultUsed)
	{
		int resumePc = AllocResume();
		string resumeLabel = resumeLabels[resumePc - 1];
		state.UseNativeHeader(CRuntimeFiles.ResumableHeader);
		var native = call.Method.GetNativeExtern(NativeTarget.C);
		/* Yield/Sleep: one park then continue. Join: re-enter until finished. */
		bool resumeAfter = native?.Name is "il2x_time_yield" or "il2x_time_sleep";

		code.Append('\t').Append(FramePointer).Append("->base.pc = ").Append(Number(resumePc)).Append(";\n");
		if (!resumeAfter)
			code.Append(resumeLabel).Append(":\n");

		string callText = Call(call);
		if (call.Method.ReturnType.Kind == ResolvedTypeKind.Void)
			Line(code, Strip(callText));
		else if (resultUsed && resultTarget != null)
			Line(code, Variable(resultTarget) + " = " + Strip(callText));
		else
			Line(code, "(void)(" + Strip(callText) + ")");

		code.Append("\tif (il2x_emulation_take_blocked())\n\t{\n");
		EmitResumableExceptionDetach(code, indent: "\t\t");
		EmitGcRetainReset(code);
		/* Heap GC frame stays linked for STW while this logical thread is parked. */
		code.Append("\t\treturn IL2X_RESUMABLE_BLOCKED;\n\t}\n");
		if (resumeAfter)
			code.Append(resumeLabel).Append(":\n");
	}

	/// <summary>Emit push / call / pop for a managed resumable call.</summary>
	private void EmitResumableCall(StringBuilder code, IRCall call, IRVariable? resultTarget, bool resultUsed)
	{
		var target = call.Method;
		int resumePc = AllocResume();
		string resumeLabel = resumeLabels[resumePc - 1];
		string fnExpr;
		string? bytesExpr;
		bool direct = call.Kind == IRCallKind.Direct;
		bool genericVirtual = call.Kind == IRCallKind.GenericVirtual;
		string? namedCallFrame = null;

		if (genericVirtual)
		{
			string dispatcher = names.GenericVirtualDispatcher(target);
			namedCallFrame = dispatcher + "_callframe";
			fnExpr = dispatcher;
			bytesExpr = dispatcher + "_frame_bytes";
		}
		else if (direct)
		{
			namedCallFrame = state.CallFrameTypeName(target);
			fnExpr = names.Method(target);
			bytesExpr = state.FrameBytesName(target);
		}
		else
		{
			// Virtual / interface: class overrides are in frame_bytes meta; value-type slots may be
			// file-private unbox thunks (lookup returns sizeof(base) only). Take the max of that and
			// the inline callframe so both the full method frame and the unbox entry fit.
			fnExpr = ResumableCalleeFunction(call);
			bytesExpr = null;
		}

		code.Append('\t').Append(FramePointer).Append("->base.pc = ").Append(Number(resumePc)).Append(";\n");
		code.Append("\t{\n");
		if (namedCallFrame != null)
		{
			code.Append("\t\t").Append(namedCallFrame).Append("* il2x_cal = (").Append(namedCallFrame)
				.Append("*)il2x_resumable_push((il2x_resumable_fn)(").Append(fnExpr).Append("), ").Append(bytesExpr).Append(");\n");
		}
		else
		{
			AppendInlineCallFrameStruct(code, call, "il2x_cal_frame");
			code.Append("\t\tsize_t il2x_cal_bytes = il2x_resumable_frame_bytes((il2x_resumable_fn)(").Append(fnExpr).Append("));\n");
			code.Append("\t\tif (il2x_cal_bytes < sizeof(il2x_cal_frame)) il2x_cal_bytes = sizeof(il2x_cal_frame);\n");
			code.Append("\t\til2x_cal_frame* il2x_cal = (il2x_cal_frame*)il2x_resumable_push((il2x_resumable_fn)(")
				.Append(fnExpr).Append("), il2x_cal_bytes);\n");
		}
		EmitResumableCallArgs(code, call, "il2x_cal");
		code.Append("\t}\n");
		code.Append(resumeLabel).Append(":\n");
		/*
		 * Trampoline: never nest top->fn here (asm.js JS stack blows at a few hundred frames).
		 * CONTINUE lets il2x_emulation_drive run the callee at constant C depth. When the driver
		 * marks the callee IL2X_RESUMABLE_PC_DONE, we read il2x_ret and pop.
		 * PC_EXCEPTION: callee threw after we detached; rethrow into this entry's re-armed tries.
		 */
		code.Append("\tif (il2x_resumable_current()->top != bf)\n\t{\n");
		code.Append("\t\tif (il2x_resumable_current()->top->pc == IL2X_RESUMABLE_PC_EXCEPTION)\n\t\t{\n");
		code.Append("\t\t\til2x_resumable_pop();\n");
		code.Append("\t\t\til2x_throw(il2x_exception_current);\n");
		code.Append("\t\t}\n");
		code.Append("\t\tif (il2x_resumable_current()->top->pc != IL2X_RESUMABLE_PC_DONE)\n\t\t{\n");
		EmitResumableExceptionDetach(code, indent: "\t\t\t");
		EmitGcRetainReset(code);
		code.Append("\t\t\treturn IL2X_RESUMABLE_CONTINUE;\n\t\t}\n");

		if (target.ReturnType.Kind != ResolvedTypeKind.Void && resultUsed)
		{
			// Do not use sizeof(il2x_resumable_frame) as the ret offset: C may pad before
			// an 8-byte ret (asm.js i64). Named callframe or a {base; ret} view is safe.
			string retAccess = namedCallFrame != null
				? "((" + namedCallFrame + "*)il2x_resumable_current()->top)->" + ResumableReturnSlot
				: "((struct { il2x_resumable_frame base; " + names.CType(target.ReturnType) + " " + ResumableReturnSlot
					+ "; } *)il2x_resumable_current()->top)->" + ResumableReturnSlot;
			string castRet = CastFrameReturn(retAccess, target.ReturnType, resultTarget?.Type ?? target.ReturnType);
			if (resultTarget != null)
			{
				if (portableGcShadow && gcRootSlots.TryGetValue(resultTarget, out int slot))
					EmitGcStore(code, resultTarget, slot, Strip(castRet));
				else
				{
					code.Append("\t\t").Append(Variable(resultTarget) + " = " + Strip(castRet)).Append(";\n");
					if (portableGcShadow && gcStructLeaves.ContainsKey(resultTarget))
						EmitGcPublishVariable(code, resultTarget);
				}
			}
			else if (portableGcShadow && target.ReturnType.IsObjectReference)
				code.Append("\t\til2x_gc_publish(0, 0, (void*)(").Append(Strip(castRet)).Append("));\n");
			else
				code.Append("\t\t(void)(").Append(Strip(castRet)).Append(");\n");
		}

		code.Append("\t\til2x_resumable_pop();\n");
		code.Append("\t}\n");
	}

	private void AppendInlineCallFrameStruct(StringBuilder code, IRCall call, string structName)
	{
		var target = call.Method;
		code.Append("\t\ttypedef struct ").Append(structName).Append(" {\n\t\t\til2x_resumable_frame base;\n");
		if (target.ReturnType.Kind != ResolvedTypeKind.Void)
			code.Append("\t\t\t").Append(names.CType(target.ReturnType)).Append(' ').Append(ResumableReturnSlot).Append(";\n");
		if (!target.IsStatic)
		{
			string receiverType = call.Kind == IRCallKind.Virtual
				? names.CType(target.DeclaringType)
				: "il2x_object*";
			code.Append("\t\t\t").Append(receiverType).Append(" self;\n");
		}
		for (int i = 0; i != target.ParameterTypes.Count; ++i)
			code.Append("\t\t\t").Append(names.CType(target.ParameterTypes[i])).Append(" p").Append(Number(i)).Append(";\n");
		code.Append("\t\t} ").Append(structName).Append(";\n");
	}

	private string CastFrameReturn(string text, ResolvedType from, ResolvedType to)
	{
		if (from == to) return text;
		if (to.Kind == ResolvedTypeKind.Struct || from.Kind == ResolvedTypeKind.Struct) return text;
		string targetType = names.CType(to);
		return names.CType(from) == targetType ? text : "((" + targetType + ")" + text + ")";
	}

	private void EmitResumableCallArgs(StringBuilder code, IRCall call, string calleeFrame)
	{
		var target = call.Method;
		var arguments = call.Operands;
		int first = 0;

		if (call.Kind == IRCallKind.GenericVirtual)
		{
			// Dispatcher frame: self (object*), then p0..pn matching DispatcherPrototype layout before resumable.
			code.Append("\t\t").Append(calleeFrame).Append("->self = ").Append(Strip(As(arguments[0], types.Object))).Append(";\n");
			for (int i = 0; i != target.ParameterTypes.Count; ++i)
			{
				code.Append("\t\t").Append(calleeFrame).Append("->p").Append(Number(i)).Append(" = ")
					.Append(Strip(As(arguments[i + 1], target.ParameterTypes[i]))).Append(";\n");
			}
			return;
		}

		if (!target.IsStatic)
		{
			first = 1;
			var receiver = arguments[0];
			string receiverType = call.Kind == IRCallKind.Direct
				? names.CType(target.ThisType!)
				: call.Kind == IRCallKind.Virtual
					? names.CType(target.DeclaringType)
					: "il2x_object*";
			string receiverText = Expr(receiver);
			if (call.NullCheck && call.Kind == IRCallKind.Direct)
				receiverText = "IL2X_NULL_CHECK(" + receiverText + ")";
			if (names.CType(receiver.Type) != receiverType)
				receiverText = "(" + receiverType + ")" + Strip(receiverText);
			else
				receiverText = Strip(receiverText);
			code.Append("\t\t").Append(calleeFrame).Append("->").Append(ResumableParameterField(target, 0))
				.Append(" = ").Append(receiverText).Append(";\n");
		}

		for (int i = first; i != arguments.Length; ++i)
		{
			var parameterType = target.ParameterTypes[i - first];
			code.Append("\t\t").Append(calleeFrame).Append("->").Append(ResumableParameterField(target, i))
				.Append(" = ").Append(Strip(As(arguments[i], parameterType))).Append(";\n");
		}
	}

	private string ResumableCalleeFunction(IRCall call)
	{
		var target = call.Method;
		var receiver = call.Operands[0];
		string receiverText = Expr(receiver);
		return call.Kind switch
		{
			IRCallKind.Virtual =>
				"IL2X_VTABLE(" + (call.NullCheck ? "IL2X_NULL_CHECK(" + receiverText + ")" : receiverText)
				+ ")[" + Number(target.VTableSlot) + "]",
			IRCallKind.GenericVirtual => names.GenericVirtualDispatcher(target),
			_ => InterfaceMethod(Strip(As(receiver, types.Object)), target)
		};
	}

	private void EmitResumableReturn(StringBuilder code, IRExpression? value)
	{
		if (value == null)
		{
			EmitResumableExceptionDetach(code);
			EmitGcRetainReset(code);
			EmitGcFramePop(code);
			Line(code, "return IL2X_RESUMABLE_OK");
			return;
		}

		string dest = FramePointer + "->" + ResumableReturnSlot;
		if (portableGcShadow && method.ReturnType.IsObjectReference)
		{
			Line(code, "il2x_gc_ret = " + Strip(As(value, method.ReturnType)));
			EmitResumableExceptionDetach(code);
			EmitGcRetainReset(code);
			Line(code, "il2x_gc_retain((void*)il2x_gc_ret)");
			EmitGcFramePop(code);
			Line(code, dest + " = il2x_gc_ret");
			Line(code, "return IL2X_RESUMABLE_OK");
		}
		else if (portableGcShadow && method.ReturnType.Kind == ResolvedTypeKind.Struct && method.ReturnType.ContainsReferences)
		{
			Line(code, "il2x_gc_ret_st = " + Strip(As(value, method.ReturnType)));
			EmitResumableExceptionDetach(code);
			EmitGcRetainReset(code);
			EmitGcRetainStructLeaves(code, method.ReturnType, "il2x_gc_ret_st");
			EmitGcFramePop(code);
			Line(code, dest + " = il2x_gc_ret_st");
			Line(code, "return IL2X_RESUMABLE_OK");
		}
		else if (portableGcShadow && method.ReturnType.Kind != ResolvedTypeKind.Void)
		{
			Line(code, "il2x_gc_ret_val = " + Strip(As(value, method.ReturnType)));
			EmitResumableExceptionDetach(code);
			EmitGcRetainReset(code);
			EmitGcFramePop(code);
			Line(code, dest + " = il2x_gc_ret_val");
			Line(code, "return IL2X_RESUMABLE_OK");
		}
		else
		{
			EmitResumableExceptionDetach(code);
			EmitGcRetainReset(code);
			EmitGcFramePop(code);
			Line(code, dest + " = " + Strip(As(value, method.ReturnType)));
			Line(code, "return IL2X_RESUMABLE_OK");
		}
	}
}
