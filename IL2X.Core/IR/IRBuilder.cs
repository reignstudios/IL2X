using IL2X.Core.TypeSystem;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace IL2X.Core.IR;

/// <summary>
/// Lowers the stack based IL of one method into <see cref="IRMethod"/>.
///
/// Every value pushed on the evaluation stack is stored in a temp, so the result is a correct but verbose
/// sequence of simple statements. Folding temps back into expressions is the job of the IL optimizer.
/// </summary>
public sealed class IRBuilder
{
	private readonly TypeSystemContext types;
	private readonly ResolvedMethod method;
	private readonly MethodBody body;
	private readonly GenericContext context;
	private readonly IRMethod ir;

	private readonly SortedDictionary<int, IRBlock> blocksByOffset = [];
	private readonly Dictionary<IRBlock, IRExpression[]> entryStacks = [];
	private readonly SortedSet<int> pending = [];
	private readonly HashSet<IRBlock> processed = [];

	private List<IRExpression> stack = [];
	private IRVariable?[] locals = [];
	private IRBlock current = null!;
	private ResolvedType? constrainedType;

	// set by an instruction that also covers the instructions following it: how many to skip and what they leave on the stack
	private int skipInstructions;
	private IRExpression? pendingReplacement;

	private IRBuilder(ResolvedMethod method)
	{
		this.method = method;
		types = method.DeclaringType.Context;
		body = method.Definition.Body;
		context = method.GenericContext;
		ir = new IRMethod(method);
	}

	/// <summary>Lowers the IL body of a method. Throws <see cref="CompilationException"/> for unsupported IL.</summary>
	public static IRMethod Build(ResolvedMethod method)
	{
		if (!method.HasILBody) throw new ArgumentException($"{method.FullName} has no IL body");
		return new IRBuilder(method).Build();
	}

	private IRMethod Build()
	{
		ir.InitLocals = body.InitLocals;
		CreateVariables();
		CreateBlocks();
		CreateRegions();

		// simulate the evaluation stack block by block, following control flow from the entry
		Schedule(blocksByOffset[0], []);
		while (pending.Count != 0)
		{
			int offset = pending.Min;
			pending.Remove(offset);
			ProcessBlock(blocksByOffset[offset]);
		}

		foreach (var block in blocksByOffset.Values)
		{
			if (processed.Contains(block)) ir.Blocks.Add(block);
		}
		ir.Regions.RemoveAll(region => !processed.Contains(region.TryEntry));

		foreach (var node in ir.AllNodes())
		{
			if (node is IRLoadToken token) throw new CompilationException($"Metadata tokens are not supported (typeof and reflection): {token.Description}");
		}
		return ir;
	}

	// ---- setup ----

	private void CreateVariables()
	{
		int index = 0;
		if (!method.IsStatic) ir.Parameters.Add(new IRVariable(IRVariableKind.Parameter, index++, method.ThisType!, "this"));
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
		{
			ir.Parameters.Add(new IRVariable(IRVariableKind.Parameter, index++, method.ParameterTypes[i], method.Definition.Parameters[i].Name));
		}

		// Locals no instruction uses are left out, so their types do not have to exist. The C# compiler keeps
		// the locals of code it removed as unreachable, which can name types the core library does not have.
		locals = new IRVariable?[body.Variables.Count];
		var used = new bool[locals.Length];
		foreach (var instruction in body.Instructions)
		{
			int local = LocalIndex(instruction);
			if (local >= 0 && local < used.Length) used[local] = true;
		}

		foreach (var variable in body.Variables)
		{
			if (!used[variable.Index]) continue;
			string? name = method.Definition.DebugInformation.TryGetName(variable, out string debugName) ? debugName : null;
			var local = new IRVariable(IRVariableKind.Local, variable.Index, types.ResolveType(variable.VariableType, context), name);
			locals[variable.Index] = local;
			ir.Locals.Add(local);
		}
	}

	/// <summary>Index of the local an instruction reads, writes or takes the address of; -1 for other instructions.</summary>
	private static int LocalIndex(Instruction instruction)
	{
		switch (instruction.OpCode.Code)
		{
			case Code.Ldloc_0:
			case Code.Stloc_0:
				return 0;
			case Code.Ldloc_1:
			case Code.Stloc_1:
				return 1;
			case Code.Ldloc_2:
			case Code.Stloc_2:
				return 2;
			case Code.Ldloc_3:
			case Code.Stloc_3:
				return 3;
			case Code.Ldloc:
			case Code.Ldloc_S:
			case Code.Ldloca:
			case Code.Ldloca_S:
			case Code.Stloc:
			case Code.Stloc_S:
				return ((VariableDefinition)instruction.Operand).Index;
			default:
				return -1;
		}
	}

	private void CreateBlocks()
	{
		var leaders = new SortedSet<int> { 0 };

		foreach (var instruction in body.Instructions)
		{
			switch (instruction.Operand)
			{
				case Instruction target:
					leaders.Add(target.Offset);
					break;
				case Instruction[] targets:
					foreach (var target in targets) leaders.Add(target.Offset);
					break;
			}

			bool endsBlock = instruction.OpCode.FlowControl is FlowControl.Branch or FlowControl.Cond_Branch or FlowControl.Return or FlowControl.Throw;
			if (endsBlock && instruction.Next != null) leaders.Add(instruction.Next.Offset);
		}

		foreach (var handler in body.ExceptionHandlers)
		{
			leaders.Add(handler.TryStart.Offset);
			if (handler.TryEnd != null) leaders.Add(handler.TryEnd.Offset);
			leaders.Add(handler.HandlerStart.Offset);
			if (handler.HandlerEnd != null) leaders.Add(handler.HandlerEnd.Offset);
			if (handler.FilterStart != null) leaders.Add(handler.FilterStart.Offset);
		}

		int id = 0;
		foreach (int offset in leaders) blocksByOffset.Add(offset, new IRBlock(id++, offset));
	}

	private void CreateRegions()
	{
		if (!body.HasExceptionHandlers) return;

		foreach (var handler in body.ExceptionHandlers)
		{
			int tryStart = handler.TryStart.Offset;
			int tryEnd = handler.TryEnd?.Offset ?? body.CodeSize;
			int handlerStart = handler.HandlerStart.Offset;
			int handlerEnd = handler.HandlerEnd?.Offset ?? body.CodeSize;

			IRProtectedRegion region;
			ResolvedType? catchType = null;
			switch (handler.HandlerType)
			{
				case ExceptionHandlerType.Catch:
					// consecutive catch clauses of one try share a region
					catchType = types.ResolveType(handler.CatchType, context);
					region = ir.Regions.FirstOrDefault(candidate => candidate.Kind == IRRegionKind.Catch && candidate.TryStart == tryStart && candidate.TryEnd == tryEnd)
						?? AddRegion(IRRegionKind.Catch, tryStart, tryEnd);
					break;
				case ExceptionHandlerType.Finally:
					region = AddRegion(IRRegionKind.Finally, tryStart, tryEnd);
					break;
				case ExceptionHandlerType.Fault:
					region = AddRegion(IRRegionKind.Fault, tryStart, tryEnd);
					break;
				default:
					throw new CompilationException("Exception filters (catch ... when) are not supported");
			}

			region.Handlers.Add(new IRHandler(region, catchType, handlerStart, handlerEnd) { Entry = blocksByOffset[handlerStart] });
		}

		// nesting: the parent of a region is the smallest range of another region that contains all of it
		foreach (var region in ir.Regions)
		{
			int start = region.TryStart;
			int end = Math.Max(region.TryEnd, region.Handlers.Max(handler => handler.End));
			int bestSize = int.MaxValue;

			foreach (var candidate in ir.Regions)
			{
				if (candidate == region) continue;

				if (candidate.TryStart <= start && end <= candidate.TryEnd && candidate.TryEnd - candidate.TryStart < bestSize)
				{
					bestSize = candidate.TryEnd - candidate.TryStart;
					region.Parent = candidate;
					region.ParentHandler = null;
				}

				foreach (var handler in candidate.Handlers)
				{
					if (handler.Start <= start && end <= handler.End && handler.End - handler.Start < bestSize)
					{
						bestSize = handler.End - handler.Start;
						region.Parent = candidate;
						region.ParentHandler = handler;
					}
				}
			}
		}

		// the innermost range containing a block decides which region (and which part of it) the block is in
		foreach (var block in blocksByOffset.Values)
		{
			int bestSize = int.MaxValue;
			foreach (var region in ir.Regions)
			{
				if (region.ContainsInTry(block.ILOffset) && region.TryEnd - region.TryStart < bestSize)
				{
					bestSize = region.TryEnd - region.TryStart;
					block.Region = region;
					block.Handler = null;
				}

				foreach (var handler in region.Handlers)
				{
					if (handler.Contains(block.ILOffset) && handler.End - handler.Start < bestSize)
					{
						bestSize = handler.End - handler.Start;
						block.Region = region;
						block.Handler = handler;
					}
				}
			}
		}
	}

	private IRProtectedRegion AddRegion(IRRegionKind kind, int tryStart, int tryEnd)
	{
		var region = new IRProtectedRegion(ir.Regions.Count, kind, tryStart, tryEnd) { TryEntry = blocksByOffset[tryStart] };
		ir.Regions.Add(region);
		return region;
	}

	// ---- block processing ----

	/// <summary>Records the stack a block starts with and queues the block.</summary>
	private void Schedule(IRBlock block, IRExpression[] entryStack)
	{
		if (entryStacks.ContainsKey(block)) return;
		entryStacks.Add(block, entryStack);
		pending.Add(block.ILOffset);
	}

	private void ProcessBlock(IRBlock block)
	{
		if (!processed.Add(block)) return;
		current = block;
		constrainedType = null;

		// Values that arrive on the stack are copied into temps first, so storing into the
		// stack slots of a successor can never overwrite a value that is still needed.
		stack = [];
		foreach (var entry in entryStacks[block]) stack.Add(Spill(entry));

		// handlers become reachable once their protected part is
		foreach (var region in ir.Regions)
		{
			if (region.TryEntry != block) continue;
			foreach (var handler in region.Handlers)
			{
				IRExpression[] handlerStack = handler.CatchType != null ? [new IRCaughtException(handler, handler.CatchType)] : [];
				Schedule(handler.Entry, handlerStack);
			}
		}

		var instruction = FindInstruction(block.ILOffset);
		while (instruction != null)
		{
			ProcessInstruction(instruction);
			if (block.Terminator != null) return;

			// instructions folded into the one just processed
			for (; skipInstructions > 0; --skipInstructions) instruction = instruction!.Next;
			if (pendingReplacement != null)
			{
				stack.Add(pendingReplacement);
				pendingReplacement = null;
			}

			instruction = instruction!.Next;
			if (instruction != null && blocksByOffset.TryGetValue(instruction.Offset, out var next))
			{
				// fall through into the next block
				FlowTo(next);
				block.Terminator = new IRJump(next);
				return;
			}
		}

		throw new CompilationException("Control flows off the end of the method");
	}

	private Instruction? FindInstruction(int offset)
	{
		// instructions are sorted by offset
		var instructions = body.Instructions;
		int low = 0, high = instructions.Count - 1;
		while (low <= high)
		{
			int middle = (low + high) / 2;
			int current = instructions[middle].Offset;
			if (current == offset) return instructions[middle];
			if (current < offset) low = middle + 1;
			else high = middle - 1;
		}
		return null;
	}

	/// <summary>Hands the current stack over to a successor block through its stack slots.</summary>
	private void FlowTo(IRBlock target)
	{
		if (!entryStacks.TryGetValue(target, out var entryStack))
		{
			entryStack = new IRExpression[stack.Count];
			for (int i = 0; i != stack.Count; ++i) entryStack[i] = new IRVariableRef(ir.NewStackSlot(stack[i].Type.StackType));
			Schedule(target, entryStack);
		}

		if (entryStack.Length != stack.Count) throw new CompilationException($"Evaluation stack depth differs between the paths into IL_{target.ILOffset:x4}");
		for (int i = 0; i != stack.Count; ++i)
		{
			if (entryStack[i] is IRVariableRef slot) Emit(new IRAssign(slot.Variable, stack[i]));
		}
	}

	private IRBlock BlockAt(object operand) => blocksByOffset[((Instruction)operand).Offset];

	private IRBlock NextBlock(Instruction instruction)
	{
		if (instruction.Next == null) throw new CompilationException("Control flows off the end of the method");
		return blocksByOffset[instruction.Next.Offset];
	}

	// ---- stack helpers ----

	private void Emit(IRStatement statement) => current.Statements.Add(statement);

	/// <summary>Stores a value in a new temp and returns a reference to the temp.</summary>
	private IRExpression Spill(IRExpression value)
	{
		var temp = ir.NewTemp(value.Type.StackType);
		Emit(new IRAssign(temp, value));
		return new IRVariableRef(temp);
	}

	private void Push(IRExpression value)
	{
		// constants and temps can stay on the stack as they are: their value cannot change before they are used
		bool stable = value.IsSimple && (value is not IRVariableRef reference || reference.Variable.Kind == IRVariableKind.Temp);
		stack.Add(stable ? value : Spill(value));
	}

	private IRExpression Pop()
	{
		if (stack.Count == 0) throw new CompilationException("Evaluation stack underflow");
		var value = stack[^1];
		stack.RemoveAt(stack.Count - 1);
		return value;
	}

	private IRExpression[] PopArguments(int count)
	{
		var arguments = new IRExpression[count];
		for (int i = count - 1; i >= 0; --i) arguments[i] = Pop();
		return arguments;
	}

	/// <summary>A node must not appear in two places of the tree; simple values are cheap to copy instead.</summary>
	private static IRExpression Duplicate(IRExpression value) => value switch
	{
		IRVariableRef reference => new IRVariableRef(reference.Variable),
		IRVariableAddress address => new IRVariableAddress(address.Variable, address.Type),
		_ => value // constants are immutable
	};

	private IRVariable Parameter(int ilIndex) => ir.Parameters[ilIndex];
	private IRVariable Parameter(object operand) => ir.Parameters[((ParameterDefinition)operand).Index + (method.IsStatic ? 0 : 1)];
	private IRVariable Local(object operand) => Local(((VariableDefinition)operand).Index);
	private IRVariable Local(int ilIndex) => locals[ilIndex] ?? throw new CompilationException($"Local {ilIndex} is not declared");

	private void LoadVariable(IRVariable variable) => Push(new IRVariableRef(variable));

	private void LoadVariableAddress(IRVariable variable)
	{
		variable.IsAddressTaken = true;
		Push(new IRVariableAddress(variable, types.GetByRefType(variable.Type)));
	}

	private void StoreVariable(IRVariable variable) => Emit(new IRAssign(variable, Pop()));

	// ---- instructions ----

	private void ProcessInstruction(Instruction instruction)
	{
		object operand = instruction.Operand;
		switch (instruction.OpCode.Code)
		{
			case Code.Nop:
			case Code.Break:
			// prefixes that do not change what the instruction computes
			case Code.Volatile:
			case Code.Unaligned:
			case Code.Readonly:
			case Code.Tail:
				break;

			case Code.Constrained:
				constrainedType = types.ResolveType((TypeReference)operand, context);
				break;

			// ---- arguments and locals ----
			case Code.Ldarg_0: LoadVariable(Parameter(0)); break;
			case Code.Ldarg_1: LoadVariable(Parameter(1)); break;
			case Code.Ldarg_2: LoadVariable(Parameter(2)); break;
			case Code.Ldarg_3: LoadVariable(Parameter(3)); break;
			case Code.Ldarg:
			case Code.Ldarg_S: LoadVariable(Parameter(operand)); break;
			case Code.Ldarga:
			case Code.Ldarga_S: LoadVariableAddress(Parameter(operand)); break;
			case Code.Starg:
			case Code.Starg_S: StoreVariable(Parameter(operand)); break;

			case Code.Ldloc_0: LoadVariable(Local(0)); break;
			case Code.Ldloc_1: LoadVariable(Local(1)); break;
			case Code.Ldloc_2: LoadVariable(Local(2)); break;
			case Code.Ldloc_3: LoadVariable(Local(3)); break;
			case Code.Ldloc:
			case Code.Ldloc_S: LoadVariable(Local(operand)); break;
			case Code.Ldloca:
			case Code.Ldloca_S: LoadVariableAddress(Local(operand)); break;
			case Code.Stloc_0: StoreVariable(Local(0)); break;
			case Code.Stloc_1: StoreVariable(Local(1)); break;
			case Code.Stloc_2: StoreVariable(Local(2)); break;
			case Code.Stloc_3: StoreVariable(Local(3)); break;
			case Code.Stloc:
			case Code.Stloc_S: StoreVariable(Local(operand)); break;

			// ---- constants ----
			case Code.Ldnull: Push(new IRConstNull(types.Object)); break;
			case Code.Ldc_I4_M1: PushInt32(-1); break;
			case Code.Ldc_I4_0: PushInt32(0); break;
			case Code.Ldc_I4_1: PushInt32(1); break;
			case Code.Ldc_I4_2: PushInt32(2); break;
			case Code.Ldc_I4_3: PushInt32(3); break;
			case Code.Ldc_I4_4: PushInt32(4); break;
			case Code.Ldc_I4_5: PushInt32(5); break;
			case Code.Ldc_I4_6: PushInt32(6); break;
			case Code.Ldc_I4_7: PushInt32(7); break;
			case Code.Ldc_I4_8: PushInt32(8); break;
			case Code.Ldc_I4_S: PushInt32((sbyte)operand); break;
			case Code.Ldc_I4: PushInt32((int)operand); break;
			case Code.Ldc_I8: Push(new IRConstInt((long)operand, types.Int64)); break;
			case Code.Ldc_R4: Push(new IRConstFloat((float)operand, types.Single)); break;
			case Code.Ldc_R8: Push(new IRConstFloat((double)operand, types.Double)); break;
			case Code.Ldstr: Push(new IRConstString((string)operand, types.String)); break;

			// ---- stack ----
			case Code.Dup:
			{
				var value = Pop();
				stack.Add(value);
				stack.Add(Duplicate(value));
				break;
			}
			case Code.Pop:
				Pop();
				break;

			// ---- arithmetic ----
			case Code.Add: Binary(IRBinaryOp.Add); break;
			case Code.Sub: Binary(IRBinaryOp.Subtract); break;
			case Code.Mul: Binary(IRBinaryOp.Multiply); break;
			case Code.Div: Binary(IRBinaryOp.Divide); break;
			case Code.Div_Un: Binary(IRBinaryOp.DivideUnsigned); break;
			case Code.Rem: Binary(IRBinaryOp.Remainder); break;
			case Code.Rem_Un: Binary(IRBinaryOp.RemainderUnsigned); break;
			case Code.And: Binary(IRBinaryOp.And); break;
			case Code.Or: Binary(IRBinaryOp.Or); break;
			case Code.Xor: Binary(IRBinaryOp.Xor); break;
			case Code.Shl: Binary(IRBinaryOp.ShiftLeft); break;
			case Code.Shr: Binary(IRBinaryOp.ShiftRight); break;
			case Code.Shr_Un: Binary(IRBinaryOp.ShiftRightUnsigned); break;
			case Code.Neg: Push(new IRUnary(IRUnaryOp.Negate, Pop())); break;
			case Code.Not: Push(new IRUnary(IRUnaryOp.Not, Pop())); break;

			// ---- conversions ----
			case Code.Conv_I1: Convert(types.SByte); break;
			case Code.Conv_I2: Convert(types.Int16); break;
			case Code.Conv_I4: Convert(types.Int32); break;
			case Code.Conv_I8: Convert(types.Int64); break;
			case Code.Conv_U1: Convert(types.Byte); break;
			case Code.Conv_U2: Convert(types.UInt16); break;
			case Code.Conv_U4: Convert(types.UInt32); break;
			case Code.Conv_U8: Convert(types.UInt64); break;
			case Code.Conv_I: Convert(types.IntPtr); break;
			case Code.Conv_U: Convert(types.UIntPtr); break;
			case Code.Conv_R4: Convert(types.Single); break;
			case Code.Conv_R8: Convert(types.Double); break;
			case Code.Conv_R_Un: Push(new IRConvert(Pop(), types.Double, sourceUnsigned: true)); break;

			// ---- comparisons ----
			case Code.Ceq: Compare(IRCompareOp.Equal, false); break;
			case Code.Cgt: Compare(IRCompareOp.Greater, false); break;
			case Code.Cgt_Un: Compare(IRCompareOp.Greater, true); break;
			case Code.Clt: Compare(IRCompareOp.Less, false); break;
			case Code.Clt_Un: Compare(IRCompareOp.Less, true); break;

			// ---- branches ----
			case Code.Br:
			case Code.Br_S:
			{
				var target = BlockAt(operand);
				FlowTo(target);
				current.Terminator = new IRJump(target);
				break;
			}
			case Code.Brtrue:
			case Code.Brtrue_S:
				Branch(Pop(), BlockAt(operand), NextBlock(instruction));
				break;
			case Code.Brfalse:
			case Code.Brfalse_S:
				Branch(Pop(), NextBlock(instruction), BlockAt(operand));
				break;
			case Code.Beq:
			case Code.Beq_S: CompareBranch(IRCompareOp.Equal, false, instruction); break;
			case Code.Bne_Un:
			case Code.Bne_Un_S: CompareBranch(IRCompareOp.NotEqual, true, instruction); break;
			case Code.Bge:
			case Code.Bge_S: CompareBranch(IRCompareOp.GreaterOrEqual, false, instruction); break;
			case Code.Bge_Un:
			case Code.Bge_Un_S: CompareBranch(IRCompareOp.GreaterOrEqual, true, instruction); break;
			case Code.Bgt:
			case Code.Bgt_S: CompareBranch(IRCompareOp.Greater, false, instruction); break;
			case Code.Bgt_Un:
			case Code.Bgt_Un_S: CompareBranch(IRCompareOp.Greater, true, instruction); break;
			case Code.Ble:
			case Code.Ble_S: CompareBranch(IRCompareOp.LessOrEqual, false, instruction); break;
			case Code.Ble_Un:
			case Code.Ble_Un_S: CompareBranch(IRCompareOp.LessOrEqual, true, instruction); break;
			case Code.Blt:
			case Code.Blt_S: CompareBranch(IRCompareOp.Less, false, instruction); break;
			case Code.Blt_Un:
			case Code.Blt_Un_S: CompareBranch(IRCompareOp.Less, true, instruction); break;

			case Code.Switch:
			{
				var value = Pop();
				var targets = ((Instruction[])operand).Select(target => blocksByOffset[target.Offset]).ToArray();
				var defaultTarget = NextBlock(instruction);
				foreach (var target in targets) FlowTo(target);
				FlowTo(defaultTarget);
				current.Terminator = new IRSwitch(value, targets, defaultTarget);
				break;
			}

			case Code.Ret:
				current.Terminator = new IRReturn(method.ReturnType.Kind == ResolvedTypeKind.Void ? null : Pop());
				break;

			// ---- calls ----
			case Code.Call: Call((MethodReference)operand, false); break;
			case Code.Callvirt: Call((MethodReference)operand, true); break;
			case Code.Newobj: NewObject((MethodReference)operand); break;
			case Code.Ldftn: LoadFunction((MethodReference)operand, null); break;
			case Code.Ldvirtftn: LoadFunction((MethodReference)operand, Pop()); break;

			// ---- fields ----
			case Code.Ldfld: LoadField((FieldReference)operand); break;
			case Code.Ldflda: LoadFieldAddress((FieldReference)operand); break;
			case Code.Stfld: StoreField((FieldReference)operand); break;
			case Code.Ldsfld:
			{
				var field = types.ResolveField((FieldReference)operand, context);
				EnsureStaticInitForField(field);
				Push(new IRLoadStaticField(field));
				break;
			}
			case Code.Ldsflda:
			{
				var field = types.ResolveField((FieldReference)operand, context);
				EnsureStaticInitForField(field);
				Push(new IRStaticFieldAddress(field, types.GetByRefType(field.FieldType)));
				break;
			}
			case Code.Stsfld:
			{
				var field = types.ResolveField((FieldReference)operand, context);
				var value = Pop();
				EnsureStaticInitForField(field);
				Emit(new IRStoreStaticField(field, value));
				break;
			}

			// ---- arrays ----
			case Code.Newarr:
			{
				var elementType = types.ResolveType((TypeReference)operand, context);
				Push(new IRNewArray(types.GetArrayType(elementType), Pop()));
				break;
			}
			case Code.Ldlen: Push(new IRArrayLength(Pop(), types.Int32)); break;

			case Code.Ldelem_I1: LoadElement(types.SByte); break;
			case Code.Ldelem_U1: LoadElement(types.Byte); break;
			case Code.Ldelem_I2: LoadElement(types.Int16); break;
			case Code.Ldelem_U2: LoadElement(types.UInt16); break;
			case Code.Ldelem_I4: LoadElement(types.Int32); break;
			case Code.Ldelem_U4: LoadElement(types.UInt32); break;
			case Code.Ldelem_I8: LoadElement(types.Int64); break;
			case Code.Ldelem_I: LoadElement(types.IntPtr); break;
			case Code.Ldelem_R4: LoadElement(types.Single); break;
			case Code.Ldelem_R8: LoadElement(types.Double); break;
			case Code.Ldelem_Ref: LoadElement(null); break;
			case Code.Ldelem_Any: LoadElement(types.ResolveType((TypeReference)operand, context)); break;

			case Code.Stelem_I1: StoreElement(types.SByte); break;
			case Code.Stelem_I2: StoreElement(types.Int16); break;
			case Code.Stelem_I4: StoreElement(types.Int32); break;
			case Code.Stelem_I8: StoreElement(types.Int64); break;
			case Code.Stelem_I: StoreElement(types.IntPtr); break;
			case Code.Stelem_R4: StoreElement(types.Single); break;
			case Code.Stelem_R8: StoreElement(types.Double); break;
			case Code.Stelem_Ref: StoreElement(null); break;
			case Code.Stelem_Any: StoreElement(types.ResolveType((TypeReference)operand, context)); break;

			case Code.Ldelema:
			{
				var elementType = types.ResolveType((TypeReference)operand, context);
				var index = Pop();
				var array = Pop();
				Push(new IRElementAddress(array, index, elementType, types.GetByRefType(elementType)));
				break;
			}

			// ---- indirect access ----
			case Code.Ldind_I1: LoadIndirect(types.SByte); break;
			case Code.Ldind_U1: LoadIndirect(types.Byte); break;
			case Code.Ldind_I2: LoadIndirect(types.Int16); break;
			case Code.Ldind_U2: LoadIndirect(types.UInt16); break;
			case Code.Ldind_I4: LoadIndirect(types.Int32); break;
			case Code.Ldind_U4: LoadIndirect(types.UInt32); break;
			case Code.Ldind_I8: LoadIndirect(types.Int64); break;
			case Code.Ldind_I: LoadIndirect(types.IntPtr); break;
			case Code.Ldind_R4: LoadIndirect(types.Single); break;
			case Code.Ldind_R8: LoadIndirect(types.Double); break;
			case Code.Ldind_Ref: LoadIndirect(null); break;
			case Code.Ldobj: LoadIndirect(types.ResolveType((TypeReference)operand, context)); break;

			case Code.Stind_I1: StoreIndirect(types.SByte); break;
			case Code.Stind_I2: StoreIndirect(types.Int16); break;
			case Code.Stind_I4: StoreIndirect(types.Int32); break;
			case Code.Stind_I8: StoreIndirect(types.Int64); break;
			case Code.Stind_I: StoreIndirect(types.IntPtr); break;
			case Code.Stind_R4: StoreIndirect(types.Single); break;
			case Code.Stind_R8: StoreIndirect(types.Double); break;
			case Code.Stind_Ref: StoreIndirect(null); break;
			case Code.Stobj: StoreIndirect(types.ResolveType((TypeReference)operand, context)); break;

			case Code.Cpobj:
			{
				var type = types.ResolveType((TypeReference)operand, context);
				var source = Pop();
				var destination = Pop();
				Emit(new IRStoreIndirect(destination, new IRLoadIndirect(source, type), type));
				break;
			}
			case Code.Initobj:
				Emit(new IRInitObject(Pop(), types.ResolveType((TypeReference)operand, context)));
				break;
			case Code.Sizeof:
				Push(SizeOf(types.ResolveType((TypeReference)operand, context)));
				break;

			// ---- type checks and boxing ----
			case Code.Castclass:
			{
				var type = types.ResolveType((TypeReference)operand, context);
				Push(new IRCastClass(Pop(), type));
				break;
			}
			case Code.Isinst:
			{
				var type = types.ResolveType((TypeReference)operand, context);
				Push(new IRIsInstance(Pop(), type, type.IsValueType ? types.Object : type));
				break;
			}
			case Code.Box:
			{
				// boxing a reference type (possible through generics) leaves the reference unchanged
				var type = types.ResolveType((TypeReference)operand, context);
				if (!type.IsValueType) break;

				// '(float)(object)value' in generic code whose T is float: the value itself. The conversion is
				// how code specialized with 'typeof(T) == typeof(float)' gets from T to the type it tested for.
				if (instruction.Next is { OpCode.Code: Code.Unbox_Any } unbox && !blocksByOffset.ContainsKey(unbox.Offset)
					&& types.ResolveType((TypeReference)unbox.Operand, context) == type)
				{
					skipInstructions = 1;
					break;
				}

				// Generic code tests values against null by boxing them ('value == null' with an unconstrained T).
				// For a value type the answer is known, so no box is created and the dead branch is never compiled.
				// Nullable<T> is excluded to keep the test and the box (see System.Nullable) consistent.
				if (type.Definition?.FullName != "System.Nullable`1" && FoldBoxedNullTest(instruction))
				{
					Pop();
					break;
				}
				Push(new IRBox(Pop(), type, types.Object));
				break;
			}
			case Code.Unbox:
			{
				var type = types.ResolveType((TypeReference)operand, context);
				Push(new IRUnbox(Pop(), type, types.GetByRefType(type)));
				break;
			}
			case Code.Unbox_Any:
			{
				var type = types.ResolveType((TypeReference)operand, context);
				if (type.IsValueType) Push(new IRLoadIndirect(new IRUnbox(Pop(), type, types.GetByRefType(type)), type));
				else Push(new IRCastClass(Pop(), type));
				break;
			}

			case Code.Ldtoken:
				LoadToken(operand);
				break;

			// ---- exceptions ----
			case Code.Throw:
				current.Terminator = new IRThrow(Pop());
				break;
			case Code.Rethrow:
				current.Terminator = new IRRethrow(FindEnclosingHandler(catchHandler: true));
				break;
			case Code.Leave:
			case Code.Leave_S:
			{
				// leave empties the evaluation stack
				stack.Clear();
				var target = BlockAt(operand);
				FlowTo(target);
				current.Terminator = new IRLeave(target);
				break;
			}
			case Code.Endfinally:
				stack.Clear();
				current.Terminator = new IREndFinally(FindEnclosingHandler(catchHandler: false));
				break;

			default:
				throw new CompilationException($"IL instruction '{instruction.OpCode.Name}' is not supported");
		}
	}

	private void PushInt32(int value) => Push(new IRConstInt(value, types.Int32));

	private void Binary(IRBinaryOp op)
	{
		var right = Pop();
		var left = Pop();
		if (FoldBinary(op, left, right) is { } folded)
		{
			stack.Add(folded);
			return;
		}
		Push(new IRBinary(op, left, right, BinaryResultType(op, left.Type.StackType, right.Type.StackType)));
	}

	// ---- constants known while lowering ----
	// Code specialized on a SIMD permutation or on a generic argument tests constants: 'Vector<T>.Count >= 8',
	// 'sizeof(T) == 4', 'Avx2.IsSupported & Bmi2.IsSupported'. Evaluating those here lets the branch on the result
	// drop the path that is not taken before it is lowered, like the importer of the .NET JIT does.

	private static bool IsInt32Constant(IRExpression value, out int constant)
	{
		if (value is IRConstInt { Type.Kind: ResolvedTypeKind.Int32 or ResolvedTypeKind.Boolean } integer)
		{
			constant = (int)integer.Value;
			return true;
		}
		constant = 0;
		return false;
	}

	private IRExpression? FoldBinary(IRBinaryOp op, IRExpression left, IRExpression right)
	{
		if (!IsInt32Constant(left, out int a) || !IsInt32Constant(right, out int b)) return null;

		int? result = op switch
		{
			IRBinaryOp.Add => unchecked(a + b),
			IRBinaryOp.Subtract => unchecked(a - b),
			IRBinaryOp.Multiply => unchecked(a * b),
			IRBinaryOp.And => a & b,
			IRBinaryOp.Or => a | b,
			IRBinaryOp.Xor => a ^ b,
			IRBinaryOp.Divide when b != 0 && !(a == int.MinValue && b == -1) => a / b,
			IRBinaryOp.ShiftLeft when b is >= 0 and < 32 => a << b,
			IRBinaryOp.ShiftRight when b is >= 0 and < 32 => a >> b,
			_ => null
		};
		return result == null ? null : new IRConstInt(result.Value, types.Int32);
	}

	private IRExpression? FoldCompare(IRCompareOp op, bool unsigned, IRExpression left, IRExpression right)
	{
		if (!IsInt32Constant(left, out int a) || !IsInt32Constant(right, out int b)) return null;

		int order = unsigned ? ((uint)a).CompareTo((uint)b) : a.CompareTo(b);
		bool? result = op switch
		{
			IRCompareOp.Equal => order == 0,
			IRCompareOp.NotEqual => order != 0,
			IRCompareOp.Less => order < 0,
			IRCompareOp.LessOrEqual => order <= 0,
			IRCompareOp.Greater => order > 0,
			IRCompareOp.GreaterOrEqual => order >= 0,
			_ => null
		};
		return result == null ? null : new IRConstInt(result.Value ? 1 : 0, types.Int32);
	}

	/// <summary>Size of a type whose size is the same on every target, or 0.</summary>
	private static int FixedSize(ResolvedType type)
	{
		if (type.Kind == ResolvedTypeKind.Enum) type = type.ElementType!;
		return type.Kind switch
		{
			ResolvedTypeKind.Boolean or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte => 1,
			ResolvedTypeKind.Char or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16 => 2,
			ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Single => 4,
			ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.Double => 8,
			_ => type.IsVector ? type.VectorBits / 8 : 0
		};
	}

	/// <summary>sizeof: a constant where the size does not depend on the target, otherwise left to the emitter.</summary>
	private IRExpression SizeOf(ResolvedType type)
	{
		int size = FixedSize(type);
		return size != 0 ? new IRConstInt(size, types.Int32) : new IRSizeOf(type, types.Int32);
	}

	private ResolvedType BinaryResultType(IRBinaryOp op, ResolvedType left, ResolvedType right)
	{
		if (op is IRBinaryOp.ShiftLeft or IRBinaryOp.ShiftRight or IRBinaryOp.ShiftRightUnsigned) return left;

		if (left.IsFloatingPoint || right.IsFloatingPoint)
		{
			return left.Kind == ResolvedTypeKind.Double || right.Kind == ResolvedTypeKind.Double ? types.Double : types.Single;
		}

		// address arithmetic: pointer - pointer is an integer, pointer +- integer stays a pointer
		if (left.IsPointerLike && right.IsPointerLike) return types.IntPtr;
		if (left.IsPointerLike) return left;
		if (right.IsPointerLike) return right;

		if (left.Kind == ResolvedTypeKind.Int64 || right.Kind == ResolvedTypeKind.Int64) return types.Int64;
		if (left.Kind == ResolvedTypeKind.IntPtr || right.Kind == ResolvedTypeKind.IntPtr) return types.IntPtr;
		return types.Int32;
	}

	private void Convert(ResolvedType targetType)
	{
		var value = Pop();

		// converting a full width integer to its own width only reinterprets the sign, which the stack does not track
		bool fullWidth = targetType.Kind is ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Int64
			or ResolvedTypeKind.UInt64 or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr;
		if (fullWidth && value.Type.StackType == targetType.StackType)
		{
			stack.Add(value);
			return;
		}

		Push(new IRConvert(value, targetType, sourceUnsigned: false));
	}

	private void Compare(IRCompareOp op, bool unsigned)
	{
		var right = Pop();
		var left = Pop();
		if (FoldCompare(op, unsigned, left, right) is { } folded)
		{
			stack.Add(folded);
			return;
		}
		Push(new IRCompare(op, left, right, unsigned, types.Int32));
	}

	/// <summary>
	/// Recognizes a 'box' of a value type whose result is only tested against null:
	/// 'box; brtrue/brfalse' and 'box; ldnull; ceq/cgt.un'. The known result replaces the box on the stack
	/// and the instructions that would compute it are skipped. Returns false when the box is needed.
	/// </summary>
	private bool FoldBoxedNullTest(Instruction box)
	{
		var next = box.Next;
		if (next == null || blocksByOffset.ContainsKey(next.Offset)) return false;

		switch (next.OpCode.Code)
		{
			case Code.Brtrue:
			case Code.Brtrue_S:
			case Code.Brfalse:
			case Code.Brfalse_S:
				// the branch itself is processed as usual and sees a constant condition
				pendingReplacement = new IRConstInt(1, types.Int32);
				return true;

			case Code.Ldnull:
			{
				var compare = next.Next;
				if (compare == null || blocksByOffset.ContainsKey(compare.Offset)) return false;
				if (compare.OpCode.Code is not (Code.Ceq or Code.Cgt_Un)) return false;

				// 'box == null' is false, 'box > null' (not null) is true
				pendingReplacement = new IRConstInt(compare.OpCode.Code == Code.Ceq ? 0 : 1, types.Int32);
				skipInstructions = 2;
				return true;
			}

			default:
				return false;
		}
	}

	private void Branch(IRExpression condition, IRBlock ifTrue, IRBlock ifFalse)
	{
		// a condition known while lowering (a constant of the SIMD permutation or of the generic instantiation,
		// see also FoldBoxedNullTest) leaves the other path unvisited: its code is never compiled
		if (condition is IRConstInt constant)
		{
			var taken = constant.Value != 0 ? ifTrue : ifFalse;
			FlowTo(taken);
			current.Terminator = new IRJump(taken);
			return;
		}

		FlowTo(ifTrue);
		FlowTo(ifFalse);
		current.Terminator = new IRBranch(condition, ifTrue, ifFalse);
	}

	private void CompareBranch(IRCompareOp op, bool unsigned, Instruction instruction)
	{
		var right = Pop();
		var left = Pop();
		var condition = FoldCompare(op, unsigned, left, right) ?? Spill(new IRCompare(op, left, right, unsigned, types.Int32));
		Branch(condition, BlockAt(instruction.Operand), NextBlock(instruction));
	}

	// ---- static constructors ----

	/// <summary>
	/// Code of a type with a precise static constructor only runs after the constructor was triggered
	/// (by the call into the type or the allocation of the instance), so it does not need its own checks.
	/// </summary>
	private bool RunsAfterStaticConstructorOf(ResolvedType type)
	{
		if (method.DeclaringType != type) return false;
		if (method.IsStaticConstructor) return true;
		if (type.IsBeforeFieldInit) return false;
		return method.IsStatic || method.IsConstructor || !type.IsValueType;
	}

	private void EnsureStaticInitForField(ResolvedField field)
	{
		var type = field.DeclaringType;
		if (type.StaticConstructor != null && !RunsAfterStaticConstructorOf(type)) Emit(new IREnsureStaticInit(type));
	}

	/// <summary>Static method calls and instance creation trigger static constructors that must run at a precise time.</summary>
	private void EnsureStaticInitForMember(ResolvedType type)
	{
		if (type.StaticConstructor != null && !type.IsBeforeFieldInit && !RunsAfterStaticConstructorOf(type)) Emit(new IREnsureStaticInit(type));
	}

	// ---- calls ----

	private void Call(MethodReference reference, bool callvirt)
	{
		var target = types.ResolveMethod(reference, context);
		var constrained = constrainedType;
		constrainedType = null;

		var arguments = PopArguments(target.ParameterTypes.Count + (target.IsStatic ? 0 : 1));

		switch (target.IntrinsicName)
		{
			case RuntimeIntrinsics.ArrayLength:
				Push(new IRArrayLength(arguments[0], types.Int32));
				return;

			case RuntimeIntrinsics.InitializeArray:
				if (arguments[1] is not IRLoadToken { Field.InitialValue: not null } token) throw new CompilationException("RuntimeHelpers.InitializeArray needs the token of a field with constant data");
				Emit(new IRInitArray(arguments[0], token.Field));
				return;

			// ---- constants of the SIMD permutation ----
			case RuntimeIntrinsics.InstructionSetIsSupported:
				PushInt32(target.DeclaringType.IsInstructionSetSupported ? 1 : 0);
				return;
			case RuntimeIntrinsics.Vector128IsHardwareAccelerated:
			case RuntimeIntrinsics.VectorIsHardwareAccelerated:
				PushInt32(types.Simd.IsVector128Accelerated ? 1 : 0);
				return;
			case RuntimeIntrinsics.Vector256IsHardwareAccelerated:
				PushInt32(types.Simd.IsVector256Accelerated ? 1 : 0);
				return;
			case RuntimeIntrinsics.Vector512IsHardwareAccelerated:
				PushInt32(types.Simd.IsVector512Accelerated ? 1 : 0);
				return;
			case RuntimeIntrinsics.VectorIsSupported:
				PushInt32(VectorElementType(target) != null ? 1 : 0);
				return;
			case RuntimeIntrinsics.VectorCount:
			{
				var vectorType = target.DeclaringType;
				var elementType = VectorElementType(target);
				if (elementType == null)
				{
					// as in .NET, vectors only exist for the primitive numeric types
					EmitThrow("ThrowNotSupported");
					PushInt32(0);
					return;
				}

				PushInt32(vectorType.VectorBits / 8 / FixedSize(elementType));
				return;
			}

			// ---- typeof(A) == typeof(B) ----
			case RuntimeIntrinsics.TypeFromHandle:
				if (arguments[0] is not IRLoadToken { TokenType: not null } typeToken) throw new CompilationException(TypeObjectsMessage);
				stack.Add(new IRLoadToken(target.ReturnType, typeToken.Description) { TokenType = typeToken.TokenType });
				return;
			case RuntimeIntrinsics.TypeEquals:
			case RuntimeIntrinsics.TypeNotEquals:
			{
				if (arguments[0] is not IRLoadToken { TokenType: { } leftType } || arguments[1] is not IRLoadToken { TokenType: { } rightType })
				{
					throw new CompilationException(TypeObjectsMessage);
				}
				bool equal = leftType == rightType;
				PushInt32(equal == (target.IntrinsicName == RuntimeIntrinsics.TypeEquals) ? 1 : 0);
				return;
			}
		}

		// A hardware intrinsic of an instruction set the SIMD permutation does not have. Code that tests
		// IsSupported first never gets here, because the branch on that constant is dropped; what is left are
		// unguarded calls, which throw like they do in .NET on a CPU without the instruction set.
		if (target.DeclaringType.IsInstructionSetClass && !target.DeclaringType.IsInstructionSetSupported)
		{
			EmitThrow("ThrowPlatformNotSupported");
			if (target.ReturnType.Kind != ResolvedTypeKind.Void) stack.Add(DefaultValue(target.ReturnType));
			return;
		}

		var kind = IRCallKind.Direct;
		bool nullCheck = false;

		if (constrained != null && target.IsStatic)
		{
			throw new CompilationException($"Static abstract interface members are not supported yet: {target.FullName}");
		}

		if (constrained != null)
		{
			if (constrained.IsValueType)
			{
				// the receiver is the address of a value: bind the call at compile time
				ResolvedMethod? implementation;
				if (target.DeclaringType.IsInterface) implementation = constrained.FindInterfaceImplementation(target);
				else if (target.IsVirtual && target.VTableSlot >= 0) implementation = constrained.VTable[target.VTableSlot].Implementation;
				else implementation = target;

				if (implementation == null) throw new CompilationException($"'{constrained.FullName}' does not implement '{target.FullName}'");

				if (implementation.DeclaringType != constrained)
				{
					// implemented by a base class (Object, ValueType, Enum) or by the interface itself: those take a boxed receiver
					arguments[0] = Spill(new IRBox(new IRLoadIndirect(arguments[0], constrained), constrained, types.Object));
				}
				target = implementation;
				callvirt = false;
			}
			else
			{
				// the receiver is the address of a reference: load the reference and dispatch as usual
				arguments[0] = Spill(new IRLoadIndirect(arguments[0], constrained));
			}
		}

		if (callvirt && !target.IsStatic)
		{
			nullCheck = arguments[0].Type.IsObjectReference;
			if (target.DeclaringType.IsInterface) kind = IRCallKind.Interface;
			else if (target.IsVirtual && !target.IsFinal && !target.DeclaringType.IsSealed && !target.IsRuntimeImplemented) kind = IRCallKind.Virtual;
		}

		if (kind != IRCallKind.Direct && target.VTableSlot < 0)
		{
			throw new CompilationException($"Generic virtual methods cannot be compiled ahead of time yet: {target.FullName}");
		}

		// besides static methods, constructors (base constructor calls) and instance methods of value types
		// (which can be called on a default value) are the first use of a type
		if (target.IsStatic || target.IsConstructor || target.DeclaringType.IsValueType) EnsureStaticInitForMember(target.DeclaringType);

		var call = new IRCall(target, arguments, kind) { NullCheck = nullCheck };
		if (target.ReturnType.Kind == ResolvedTypeKind.Void) Emit(new IREvaluate(call));
		else Push(call);
	}

	private const string TypeObjectsMessage = "System.Type objects are not supported (there is no reflection); "
		+ "only comparisons of the form typeof(A) == typeof(B) are, which are evaluated at compile time";

	/// <summary>
	/// The T of a vector type, when it is one of the primitive numeric types vectors exist for; otherwise null.
	///
	/// Deviation from .NET: nint and nuint are not among them. Their size is not known before the C compiler
	/// runs, so the number of elements would not be a constant of the compiled program.
	/// </summary>
	private static ResolvedType? VectorElementType(ResolvedMethod member)
	{
		var arguments = member.DeclaringType.GenericArguments;
		if (arguments.Count != 1) throw new CompilationException($"'{member.FullName}' must be a member of a vector type with one generic parameter");

		var element = arguments[0];
		bool supported = element.Kind is ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16
			or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64
			or ResolvedTypeKind.Single or ResolvedTypeKind.Double;
		return supported ? element : null;
	}

	/// <summary>Calls a parameterless method of IL2X.Runtime.ThrowHelper, which never returns.</summary>
	private void EmitThrow(string helperName)
	{
		var helper = types.GetCoreType("IL2X.Runtime", "ThrowHelper").FindMethod(helperName, [])
			?? throw new CompilationException($"IL2X.CoreLib does not define IL2X.Runtime.ThrowHelper.{helperName}");
		Emit(new IREvaluate(new IRCall(helper, [], IRCallKind.Direct)));
	}

	/// <summary>A zeroed value, for the result of code that cannot be reached.</summary>
	private IRExpression DefaultValue(ResolvedType type)
	{
		var temp = ir.NewTemp(type.StackType);
		temp.IsAddressTaken = true;
		Emit(new IRInitObject(new IRVariableAddress(temp, types.GetByRefType(temp.Type)), temp.Type));
		return new IRVariableRef(temp);
	}

	private void NewObject(MethodReference reference)
	{
		var constructor = types.ResolveMethod(reference, context);
		var type = constructor.DeclaringType;
		var arguments = PopArguments(constructor.ParameterTypes.Count);

		if (type == types.String)
		{
			// strings are variable sized, so their constructors are static factory methods named Ctor
			var factory = type.FindMethod("Ctor", [.. constructor.ParameterTypes])
				?? throw new CompilationException($"System.String has no Ctor method matching {constructor.FullName}");
			Push(new IRCall(factory, arguments, IRCallKind.Direct));
			return;
		}

		if (type.IsAbstract) throw new CompilationException($"Cannot create an instance of abstract type '{type.FullName}'");
		EnsureStaticInitForMember(type);

		if (type.IsValueType)
		{
			// value types are constructed in place in a zeroed temp
			var temp = ir.NewTemp(type);
			temp.IsAddressTaken = true;
			var byRefType = types.GetByRefType(type);
			Emit(new IRInitObject(new IRVariableAddress(temp, byRefType), type));
			Emit(new IREvaluate(new IRCall(constructor, [new IRVariableAddress(temp, byRefType), .. arguments], IRCallKind.Direct)));
			stack.Add(new IRVariableRef(temp));
		}
		else
		{
			var instance = Spill(new IRAllocateObject(type));
			Emit(new IREvaluate(new IRCall(constructor, [instance, .. arguments], IRCallKind.Direct)));
			stack.Add(Duplicate(instance));
		}
	}

	private void LoadFunction(MethodReference reference, IRExpression? virtualTarget)
	{
		var target = types.ResolveMethod(reference, context);

		if (!target.IsStatic && target.DeclaringType.IsValueType)
		{
			throw new CompilationException($"Delegates to instance methods of value types are not supported yet: {target.FullName}");
		}

		// a delegate may call into the type without passing a call site that triggers its static constructor
		if (target.IsStatic) EnsureStaticInitForMember(target.DeclaringType);

		bool dispatched = virtualTarget != null && target.IsVirtual && !target.IsFinal && !target.DeclaringType.IsSealed;
		if (!dispatched)
		{
			Push(new IRFunctionPointer(target, types.FunctionPointer));
			return;
		}

		if (target.VTableSlot < 0) throw new CompilationException($"Generic virtual methods cannot be compiled ahead of time yet: {target.FullName}");
		Push(new IRVirtualFunctionPointer(virtualTarget!, target, types.FunctionPointer));
	}

	// ---- fields ----

	/// <summary>The single instance field of a primitive or enum is the value itself (m_value, value__).</summary>
	private static bool IsValueOfItsType(ResolvedField field)
	{
		return !field.IsStatic && (field.DeclaringType.IsPrimitive || field.DeclaringType.Kind == ResolvedTypeKind.Enum);
	}

	private void LoadField(FieldReference reference)
	{
		var field = types.ResolveField(reference, context);
		var target = Pop();

		if (field.IsStatic)
		{
			EnsureStaticInitForField(field);
			Push(new IRLoadStaticField(field));
		}
		else if (IsValueOfItsType(field))
		{
			Push(target.Type.IsValueType ? target : new IRLoadIndirect(target, field.DeclaringType));
		}
		else
		{
			Push(new IRLoadField(target, field));
		}
	}

	private void LoadFieldAddress(FieldReference reference)
	{
		var field = types.ResolveField(reference, context);
		var target = Pop();

		if (field.IsStatic)
		{
			EnsureStaticInitForField(field);
			Push(new IRStaticFieldAddress(field, types.GetByRefType(field.FieldType)));
		}
		else if (IsValueOfItsType(field))
		{
			stack.Add(target);
		}
		else
		{
			Push(new IRFieldAddress(target, field, types.GetByRefType(field.FieldType)));
		}
	}

	private void StoreField(FieldReference reference)
	{
		var field = types.ResolveField(reference, context);
		var value = Pop();
		var target = Pop();

		if (field.IsStatic)
		{
			EnsureStaticInitForField(field);
			Emit(new IRStoreStaticField(field, value));
		}
		else if (IsValueOfItsType(field))
		{
			Emit(new IRStoreIndirect(target, value, field.DeclaringType));
		}
		else
		{
			Emit(new IRStoreField(target, field, value));
		}
	}

	// ---- arrays and indirect access ----

	private void LoadElement(ResolvedType? elementType)
	{
		var index = Pop();
		var array = Pop();
		elementType ??= array.Type.IsArray ? array.Type.ElementType! : types.Object;
		Push(new IRLoadElement(array, index, elementType));
	}

	private void StoreElement(ResolvedType? elementType)
	{
		var value = Pop();
		var index = Pop();
		var array = Pop();

		// Deviation from .NET: storing a reference does not verify it against the actual element type of the
		// array (array covariance), so no ArrayTypeMismatchException is thrown.
		elementType ??= array.Type.IsArray ? array.Type.ElementType! : types.Object;
		Emit(new IRStoreElement(array, index, value, elementType));
	}

	private void LoadIndirect(ResolvedType? type)
	{
		var address = Pop();
		type ??= address.Type.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer ? address.Type.ElementType! : types.Object;
		Push(new IRLoadIndirect(address, type));
	}

	private void StoreIndirect(ResolvedType? type)
	{
		var value = Pop();
		var address = Pop();
		type ??= address.Type.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer ? address.Type.ElementType! : types.Object;
		Emit(new IRStoreIndirect(address, value, type));
	}

	private void LoadToken(object operand)
	{
		switch (operand)
		{
			case FieldReference fieldReference:
			{
				var field = types.ResolveField(fieldReference, context);
				stack.Add(new IRLoadToken(types.GetCoreType("System", "RuntimeFieldHandle"), field.FullName) { Field = field });
				break;
			}
			case TypeReference typeReference:
			{
				// open generic types (typeof(List<>)) cannot be resolved; they are reported when the token is used
				ResolvedType? tokenType = null;
				try
				{
					tokenType = types.ResolveType(typeReference, context);
				}
				catch (CompilationException)
				{
				}
				stack.Add(new IRLoadToken(types.GetCoreType("System", "RuntimeTypeHandle"), typeReference.FullName) { TokenType = tokenType });
				break;
			}
			default:
				stack.Add(new IRLoadToken(types.GetCoreType("System", "RuntimeMethodHandle"), ((MemberReference)operand).FullName));
				break;
		}
	}

	// ---- exceptions ----

	private IRHandler FindEnclosingHandler(bool catchHandler)
	{
		var region = current.Region;
		var handler = current.Handler;
		while (region != null)
		{
			if (handler != null && (handler.CatchType != null) == catchHandler) return handler;
			handler = region.ParentHandler;
			region = region.Parent;
		}
		throw new CompilationException(catchHandler ? "rethrow outside of a catch handler" : "endfinally outside of a finally handler");
	}
}
