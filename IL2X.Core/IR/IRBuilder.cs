using IL2X.Core.Interop;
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
public sealed partial class IRBuilder
{
	private readonly TypeSystemContext types;
	private readonly ResolvedMethod method;
	private readonly MethodBody body;
	private readonly GenericContext context;
	private readonly IRMethod ir;
	private readonly Action<string>? reportUnsupported;

	private readonly SortedDictionary<int, IRBlock> blocksByOffset = [];
	private readonly Dictionary<IRBlock, IRExpression[]> entryStacks = [];
	private readonly SortedSet<int> pending = [];
	private readonly HashSet<IRBlock> processed = [];

	/// <summary>The temps that hold the box of a Nullable&lt;T&gt;, which is null when there is no value.</summary>
	private readonly HashSet<IRVariable> nullableBoxes = [];

	private List<IRExpression> stack = [];
	private IRVariable?[] locals = [];
	private IRBlock current = null!;
	private ResolvedType? constrainedType;

	// the volatile. prefix was seen / applies to the instruction being processed, see VolatileAccessor
	private bool volatilePrefix;
	private bool volatileAccess;

	// set by an instruction that also covers the instructions following it: how many to skip and what they leave on the stack
	private int skipInstructions;
	private IRExpression? pendingReplacement;

	private IRBuilder(ResolvedMethod method, Action<string>? reportUnsupported)
	{
		this.method = method;
		this.reportUnsupported = reportUnsupported;
		types = method.DeclaringType.Context;
		body = method.Definition.Body;
		context = method.GenericContext;
		ir = new IRMethod(method);
	}

	/// <summary>
	/// Lowers the IL body of a method.
	///
	/// Code that cannot be compiled (an unsupported instruction, a member that does not exist) is handled the way
	/// .NET Native AOT handles it when <paramref name="reportUnsupported"/> is given: the place is reported and
	/// replaced by code that throws NotSupportedException when it is reached, and everything else is compiled.
	/// Without it, and for problems that concern the method as a whole, <see cref="CompilationException"/> is thrown.
	/// </summary>
	public static IRMethod Build(ResolvedMethod method, Action<string>? reportUnsupported = null)
	{
		if (!method.HasILBody) throw new ArgumentException($"{method.FullName} has no IL body");
		return new IRBuilder(method, reportUnsupported).Build();
	}

	/// <summary>A body that only throws NotSupportedException with the given message: stands in for a method that cannot be compiled.</summary>
	public static IRMethod BuildStub(ResolvedMethod method, string message)
	{
		var types = method.DeclaringType.Context;
		var ir = new IRMethod(method);
		CreateParameters(ir, method);

		var block = new IRBlock(0, 0);
		var exception = ir.NewTemp(types.Exception);
		block.Statements.Add(new IRAssign(exception, NotCompiledException(types, message)));
		block.Terminator = new IRThrow(new IRVariableRef(exception));
		ir.Blocks.Add(block);
		return ir;
	}

	private static IRExpression NotCompiledException(TypeSystemContext types, string message)
	{
		var helper = types.GetCoreType("IL2X.Runtime", "ThrowHelper").FindMethod("CreateNotCompiled", [types.String])
			?? throw new CompilationException("The core library does not define IL2X.Runtime.ThrowHelper.CreateNotCompiled");
		return new IRCall(helper, [new IRConstString(message, types.String)], IRCallKind.Direct);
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

		ZeroSkippedLocals();
		MaterializeTypeObjects();
		return ir;
	}

	/// <summary>Locals passed to Unsafe.SkipInit, in the order they were found.</summary>
	private readonly List<IRVariable> skippedLocals = [];

	/// <summary>
	/// Unsafe.SkipInit(out local) is how a method says that it does not care what is in a local, and such a
	/// method usually has no zeroed locals either ([SkipLocalsInit]). In C the read of a variable that was
	/// never written is not merely an unknown value, so these locals start zeroed like the locals of any other
	/// method do. A store that is always overwritten is removed again by the optimizer.
	/// </summary>
	private void ZeroSkippedLocals()
	{
		if (ir.InitLocals || skippedLocals.Count == 0) return;
		var entry = blocksByOffset[0];
		for (int i = 0; i != skippedLocals.Count; ++i)
		{
			var local = skippedLocals[i];
			entry.Statements.Insert(i, new IRInitObject(new IRVariableAddress(local, types.GetByRefType(local.Type)), local.Type));
		}
	}

	/// <summary>
	/// typeof(X) stays a token while a method is lowered, so comparisons of two of them fold (see Call).
	/// Tokens that are still there at the end are the uses of types as objects: those get their System.Type here.
	/// </summary>
	private void MaterializeTypeObjects()
	{
		foreach (var block in ir.Blocks)
		{
			var statements = block.Statements;
			for (int i = 0; i <= statements.Count; ++i)
			{
				IRNode node = i < statements.Count ? statements[i] : block.Terminator;
				i += MaterializeTypeObjects(node, statements, i);
			}
		}
	}

	private int MaterializeTypeObjects(IRNode node, List<IRStatement> statements, int index)
	{
		int inserted = 0;
		for (int i = 0; i != node.Operands.Length; ++i)
		{
			var operand = node.Operands[i];
			if (operand is not IRLoadToken token)
			{
				inserted += MaterializeTypeObjects(operand, statements, index + inserted);
				continue;
			}

			// (typed as System.Type, or as TypeInfo after GetTypeInfo())
			if (token.TokenType == null || (token.Type != types.TypeClass && token.Type.BaseType != types.TypeClass))
			{
				throw new CompilationException($"Metadata tokens can only be used for typeof and array initializers: {token.Description}");
			}

			// in a statement of its own: the object is created on first use, which is a call
			var temp = ir.NewTemp(token.Type);
			statements.Insert(index + inserted++, new IRAssign(temp, new IRTypeObject(token.TokenType, token.Type)));
			node.Operands[i] = new IRVariableRef(temp);
		}
		return inserted;
	}

	// ---- setup ----

	private static void CreateParameters(IRMethod ir, ResolvedMethod method)
	{
		int index = 0;
		if (!method.IsStatic) ir.Parameters.Add(new IRVariable(IRVariableKind.Parameter, index++, method.ThisType!, "this"));
		for (int i = 0; i != method.ParameterTypes.Count; ++i)
		{
			ir.Parameters.Add(new IRVariable(IRVariableKind.Parameter, index++, method.ParameterTypes[i], method.Definition.Parameters[i].Name));
		}
	}

	private void CreateVariables()
	{
		CreateParameters(ir, method);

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
			// PinnedType is stripped by ResolveType; VariableDefinition.IsPinned is the durable signal.
			local.IsPinned = variable.IsPinned;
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
			int rangeStart = handlerStart;
			IRBlock? filter = null;

			IRProtectedRegion region;
			ResolvedType? catchType = null;
			switch (handler.HandlerType)
			{
				case ExceptionHandlerType.Catch:
				case ExceptionHandlerType.Filter:
					// consecutive catch clauses of one try share a region
					if (handler.HandlerType == ExceptionHandlerType.Filter)
					{
						// the filter decides: the handler is one for every exception, and the filter comes first in it
						catchType = types.Object;
						rangeStart = handler.FilterStart.Offset;
						filter = blocksByOffset[rangeStart];
					}
					else
					{
						catchType = types.ResolveType(handler.CatchType, context);
					}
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
					throw new CompilationException($"Exception handlers of the kind '{handler.HandlerType}' are not supported");
			}

			region.Handlers.Add(new IRHandler(region, catchType, rangeStart, handlerEnd) { Entry = blocksByOffset[handlerStart], Filter = filter });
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
		volatilePrefix = false;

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

				// a filter starts with the exception too
				if (handler.Filter != null) Schedule(handler.Filter, [new IRCaughtException(handler, handler.CatchType!)]);
			}
		}

		var instruction = FindInstruction(block.ILOffset);
		while (instruction != null)
		{
			try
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
			catch (CompilationException exception) when (reportUnsupported != null)
			{
				// This place cannot be compiled: it throws when it is reached. Nothing after it in the block
				// can run, and code only reachable through it is not compiled at all.
				reportUnsupported(exception.Message);
				stack.Clear();
				skipInstructions = 0;
				pendingReplacement = null;
				constrainedType = null;
				block.Terminator = new IRThrow(Spill(NotCompiledException(types, exception.Message)));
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

	private void LoadVariable(IRVariable variable)
	{
		Push(new IRVariableRef(variable));

		// the copy of a local that holds a known assembly
		if (knownAssemblies != null && knownAssemblies.TryGetValue(variable, out var assembly) && stack[^1] is IRVariableRef { Variable: { } copy })
		{
			knownAssemblies[copy] = assembly;
		}
	}

	private void LoadVariableAddress(IRVariable variable)
	{
		variable.IsAddressTaken = true;
		Push(new IRVariableAddress(variable, types.GetByRefType(variable.Type)));
	}

	private void StoreVariable(IRVariable variable)
	{
		var value = Pop();
		Emit(new IRAssign(variable, value));

		if (knownAssemblies != null && value is IRVariableRef { Variable: { } source } && knownAssemblies.TryGetValue(source, out var assembly)
			&& variable.Kind == IRVariableKind.Local && IsSetOnce(variable.Index))
		{
			knownAssemblies[variable] = assembly;
		}
	}

	// ---- assemblies and type handles known while lowering ----
	// 'Assembly.GetExecutingAssembly().GetTypes()' and 'typeof(X).Assembly.GetTypes()' list the types of one
	// assembly, and only that assembly has to be kept whole for it. The assembly object is an ordinary value;
	// what is remembered here is which temps and locals hold the object of an assembly that is known.

	private Dictionary<IRVariable, AssemblyDefinition>? knownAssemblies;
	private Dictionary<IRVariable, ResolvedType>? knownTypeHandles;
	private bool[]? localsSetOnce;

	/// <summary>The value that was just pushed is the object of the assembly that defined the type.</summary>
	private void RememberAssembly(ResolvedType definedType)
	{
		// arrays and the like are not defined by an assembly; generated types are in none
		var assembly = definedType.Definition?.Module?.Assembly;
		if (assembly != null && stack[^1] is IRVariableRef { Variable: { } variable }) (knownAssemblies ??= [])[variable] = assembly;
	}

	/// <summary>Whether one instruction of the method stores to the local and none takes its address: it holds one value.</summary>
	private bool IsSetOnce(int local)
	{
		if (localsSetOnce == null)
		{
			var stores = new int[locals.Length];
			foreach (var instruction in body.Instructions)
			{
				int index = LocalIndex(instruction);
				if (index < 0 || index >= stores.Length) continue;
				switch (instruction.OpCode.Code)
				{
					case Code.Stloc_0:
					case Code.Stloc_1:
					case Code.Stloc_2:
					case Code.Stloc_3:
					case Code.Stloc:
					case Code.Stloc_S:
						++stores[index];
						break;
					case Code.Ldloca:
					case Code.Ldloca_S:
						stores[index] += 2;
						break;
				}
			}
			localsSetOnce = new bool[stores.Length];
			for (int i = 0; i != stores.Length; ++i) localsSetOnce[i] = stores[i] == 1;
		}
		return local < localsSetOnce.Length && localsSetOnce[local];
	}

	// ---- instructions ----

	private void ProcessInstruction(Instruction instruction)
	{
		object operand = instruction.Operand;

		// volatile. marks the access of the next instruction that is not a prefix itself
		if (instruction.OpCode.OpCodeType != OpCodeType.Prefix)
		{
			volatileAccess = volatilePrefix;
			volatilePrefix = false;
		}

		switch (instruction.OpCode.Code)
		{
			case Code.Volatile:
				volatilePrefix = true;
				break;

			case Code.Nop:
			case Code.Break:
			// prefixes that do not change what the instruction computes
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
			case Code.Add_Ovf: Binary(IRBinaryOp.AddChecked); break;
			case Code.Add_Ovf_Un: Binary(IRBinaryOp.AddCheckedUnsigned); break;
			case Code.Sub_Ovf: Binary(IRBinaryOp.SubtractChecked); break;
			case Code.Sub_Ovf_Un: Binary(IRBinaryOp.SubtractCheckedUnsigned); break;
			case Code.Mul_Ovf: Binary(IRBinaryOp.MultiplyChecked); break;
			case Code.Mul_Ovf_Un: Binary(IRBinaryOp.MultiplyCheckedUnsigned); break;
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

			case Code.Conv_Ovf_I1: ConvertChecked(types.SByte, false); break;
			case Code.Conv_Ovf_I2: ConvertChecked(types.Int16, false); break;
			case Code.Conv_Ovf_I4: ConvertChecked(types.Int32, false); break;
			case Code.Conv_Ovf_I8: ConvertChecked(types.Int64, false); break;
			case Code.Conv_Ovf_U1: ConvertChecked(types.Byte, false); break;
			case Code.Conv_Ovf_U2: ConvertChecked(types.UInt16, false); break;
			case Code.Conv_Ovf_U4: ConvertChecked(types.UInt32, false); break;
			case Code.Conv_Ovf_U8: ConvertChecked(types.UInt64, false); break;
			case Code.Conv_Ovf_I: ConvertChecked(types.IntPtr, false); break;
			case Code.Conv_Ovf_U: ConvertChecked(types.UIntPtr, false); break;
			case Code.Conv_Ovf_I1_Un: ConvertChecked(types.SByte, true); break;
			case Code.Conv_Ovf_I2_Un: ConvertChecked(types.Int16, true); break;
			case Code.Conv_Ovf_I4_Un: ConvertChecked(types.Int32, true); break;
			case Code.Conv_Ovf_I8_Un: ConvertChecked(types.Int64, true); break;
			case Code.Conv_Ovf_U1_Un: ConvertChecked(types.Byte, true); break;
			case Code.Conv_Ovf_U2_Un: ConvertChecked(types.UInt16, true); break;
			case Code.Conv_Ovf_U4_Un: ConvertChecked(types.UInt32, true); break;
			case Code.Conv_Ovf_U8_Un: ConvertChecked(types.UInt64, true); break;
			case Code.Conv_Ovf_I_Un: ConvertChecked(types.IntPtr, true); break;
			case Code.Conv_Ovf_U_Un: ConvertChecked(types.UIntPtr, true); break;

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
			case Code.Calli: CallIndirect((CallSite)operand); break;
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
				if (volatileAccess && VolatileAccessor(field.FieldType, false) is { } read)
				{
					PushVolatileRead(read, new IRStaticFieldAddress(field, types.GetByRefType(field.FieldType)), field.FieldType);
				}
				else
				{
					Push(new IRLoadStaticField(field));
				}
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
				if (volatileAccess && VolatileAccessor(field.FieldType, true) is { } write)
				{
					EmitVolatileWrite(write, new IRStaticFieldAddress(field, types.GetByRefType(field.FieldType)), value);
				}
				else
				{
					Emit(new IRStoreStaticField(field, value));
				}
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
			case Code.Localloc:
			{
				// The memory lives until the method returns, so the method is never copied into a caller.
				// Deviation from .NET: there is no check against exhausting the stack.
				ir.HasLocalAlloc = true;
				Push(new IRLocalAlloc(Pop(), types.GetPointerType(types.Void), body.InitLocals));
				break;
			}
			case Code.Cpblk:
			{
				var size = Pop();
				var source = Pop();
				var destination = Pop();
				Emit(new IRCopyBlock(destination, source, size));
				break;
			}
			case Code.Initblk:
			{
				var size = Pop();
				var value = Pop();
				var address = Pop();
				Emit(new IRInitBlock(address, value, size));
				break;
			}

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

				// like .NET: what is in a box is never a Nullable<T>, but its value
				if (TypeSystemContext.IsNullable(type)) type = type.GenericArguments[0];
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
				// The box of a Nullable<T> can be null.
				if (!TypeSystemContext.IsNullable(type) && FoldBoxedNullTest(instruction))
				{
					Pop();
					break;
				}
				Push(Box(Pop(), type));

				// the box of a Nullable<T> can be null, unlike every other box: a 'call' on it has to look
				if (TypeSystemContext.IsNullable(type) && stack[^1] is IRVariableRef { Variable: var boxTemp }) nullableBoxes.Add(boxTemp);
				break;
			}
			case Code.Unbox:
			{
				var type = types.ResolveType((TypeReference)operand, context);
				if (TypeSystemContext.IsNullable(type) && type.FindMethod("Unbox") is { } unboxNullable)
				{
					// the address of a Nullable<T> made of the box of a T, or of null
					var unboxed = ir.NewTemp(type);
					Emit(new IRAssign(unboxed, new IRCall(unboxNullable, [Pop()], IRCallKind.Direct)));
					unboxed.IsAddressTaken = true;
					Push(new IRVariableAddress(unboxed, types.GetByRefType(type)));
					break;
				}
				Push(new IRUnbox(Pop(), type, types.GetByRefType(type)));
				break;
			}
			case Code.Unbox_Any:
			{
				var type = types.ResolveType((TypeReference)operand, context);

				// like .NET: a Nullable<T> comes out of the box of a T, and an empty one out of null
				if (TypeSystemContext.IsNullable(type) && type.FindMethod("Unbox") is { } unboxNullable) Push(new IRCall(unboxNullable, [Pop()], IRCallKind.Direct));
				else if (type.IsValueType) Push(new IRLoadIndirect(new IRUnbox(Pop(), type, types.GetByRefType(type)), type));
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
			case Code.Endfilter:
			{
				var decision = Pop();
				stack.Clear();
				current.Terminator = new IREndFilter(FindEnclosingFilter(), decision);
				break;
			}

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
	// Code specialized on a SIMD level or on a generic argument tests constants: 'Vector<T>.Count >= 8',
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

	private void ConvertChecked(ResolvedType targetType, bool sourceUnsigned)
	{
		Push(new IRConvert(Pop(), targetType, sourceUnsigned) { Checked = true });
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
	/// <summary>
	/// The value as an object. Like .NET, the box of a Nullable&lt;T&gt; is the box of its value, or null when
	/// it has none: System.Nullable&lt;T&gt;.Box of the core library does that.
	/// </summary>
	private IRExpression Box(IRExpression value, ResolvedType type)
	{
		if (TypeSystemContext.IsNullable(type) && type.FindMethod("Box") is { } boxNullable) return new IRCall(boxNullable, [value], IRCallKind.Direct);
		return new IRBox(value, type, types.Object);
	}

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
		// a condition known while lowering (a constant of the SIMD level or of the generic instantiation,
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
		if (reference.DeclaringType is ArrayType)
		{
			CallArrayAccessor(reference);
			return;
		}

		var target = types.ResolveMethod(reference, context);
		var constrained = constrainedType;
		constrainedType = null;

		if (constrained != null && target.IsStatic)
		{
			// a static member of an interface called on a type argument (static abstract): the type is known here
			target = constrained.FindInterfaceImplementation(target)
				?? throw new CompilationException($"'{constrained.FullName}' does not implement '{target.FullName}'");
			constrained = null;
		}

		var arguments = PopArguments(target.ParameterTypes.Count + (target.IsStatic ? 0 : 1));

		switch (target.IntrinsicName)
		{
			case RuntimeIntrinsics.ActivatorCreateInstance:
				CreateDefaultInstance(target.GenericArguments[0]);
				return;

			case RuntimeIntrinsics.IsReferenceOrContainsReferences:
				PushInt32(target.GenericArguments[0].ContainsReferences ? 1 : 0);
				return;

			case RuntimeIntrinsics.NullableComparer:
				if (TypeSystemContext.IsNullable(target.GenericArguments[0])) CreateDefaultInstance(types.GetNullableComparer(target.GenericArguments[0].GenericArguments[0]));
				else Push(new IRConstNull(types.Object));
				return;

			case RuntimeIntrinsics.ArrayLength:
				Push(new IRArrayLength(arguments[0], types.Int32));
				return;

			case RuntimeIntrinsics.ObjectFinalize:
				// C# has no way to write this call
				Emit(new IREvaluate(new IRCall(types.ObjectFinalize, [arguments[0]], IRCallKind.Virtual)));
				return;

			case RuntimeIntrinsics.UnsafeSkipInit:
				// A local of this method may be read without ever having been written, which C does not
				// define: see ZeroSkippedLocals. Memory reached through any other reference has a value already.
				if (arguments[0] is IRVariableAddress { Variable: { Kind: IRVariableKind.Local } local } && !skippedLocals.Contains(local))
				{
					skippedLocals.Add(local);
				}
				return;

			case RuntimeIntrinsics.InitializeArray:
				if (arguments[1] is not IRLoadToken { Field.InitialValue: not null } token) throw new CompilationException("RuntimeHelpers.InitializeArray needs the token of a field with constant data");
				Emit(new IRInitArray(arguments[0], token.Field));
				return;

			case RuntimeIntrinsics.CreateSpan:
			{
				// The span is the data of the field where it is in the program: the field is defined with its bytes
				// and aligned like the elements (see CNames.IsDataBlock of the C emitter), or a primitive that is filled at the start.
				if (arguments[0] is not IRLoadToken { Field: { InitialValue: { } data } dataField }) throw new CompilationException("RuntimeHelpers.CreateSpan needs the token of a field with constant data");
				var elementType = target.GenericArguments[0];
				int elementSize = elementType.IsVector ? 0 : FixedSize(elementType);
				if (elementSize == 0) throw new CompilationException($"RuntimeHelpers.CreateSpan<{elementType.FullName}>: the elements have to be of a primitive type or an enum");

				var helper = target.DeclaringType.Definition!.Methods.FirstOrDefault(candidate => candidate.Name == "CreateSpanOfData")
					?? throw new CompilationException("The core library does not define RuntimeHelpers.CreateSpanOfData");
				var instance = new GenericInstanceMethod(helper);
				instance.GenericArguments.Add(((GenericInstanceMethod)reference).GenericArguments[0]);
				Push(new IRCall(types.ResolveMethod(instance, context),
					[new IRStaticFieldAddress(dataField, types.GetByRefType(dataField.FieldType)), new IRConstInt(data.Length / elementSize, types.Int32)], IRCallKind.Direct));
				return;
			}

			// ---- constants of the SIMD level ----
			case RuntimeIntrinsics.InstructionSetIsSupported:
				// in the code of Vector128, Vector256 and Vector512 only the sets that vector type runs on
				PushInt32(target.DeclaringType.IsInstructionSetSupportedIn(method.DeclaringType) ? 1 : 0);
				return;
			case RuntimeIntrinsics.Vector64IsHardwareAccelerated:
				// no level has instructions for vectors of 64 bits: they are plain code everywhere
				PushInt32(0);
				return;
			case RuntimeIntrinsics.Vector128IsHardwareAccelerated:
				PushInt32(types.Simd.IsVector128Accelerated ? 1 : 0);
				return;
			case RuntimeIntrinsics.VectorIsHardwareAccelerated:
				PushInt32(types.Simd.IsVectorAccelerated ? 1 : 0);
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

			// ---- typeof ----
			// typeof(X) stays a token as long as it is on the evaluation stack, so 'typeof(A) == typeof(B)' is a
			// constant in every instantiation of generic code and the branch not taken is never compiled.
			// A token that is used in any other way becomes the System.Type object (see MaterializeTypeObjects).
			case RuntimeIntrinsics.TypeFromHandle:
			{
				// a handle that is not a token of this method: the method has a body for that
				if (arguments[0] is not IRLoadToken { TokenType: { } tokenType } typeToken) break;
				if (tokenType.IsPointerLike)
				{
					throw new CompilationException($"typeof({tokenType.FullName}): pointer types have no System.Type object");
				}
				stack.Add(new IRLoadToken(target.ReturnType, typeToken.Description) { TokenType = tokenType });
				return;
			}
			case RuntimeIntrinsics.TypeEquals:
			case RuntimeIntrinsics.TypeNotEquals:
			{
				// anything else compares the objects: the method has a body for that
				if (arguments[0] is not IRLoadToken { TokenType: { } leftType } || arguments[1] is not IRLoadToken { TokenType: { } rightType }) break;
				bool equal = leftType == rightType;
				PushInt32(equal == (target.IntrinsicName == RuntimeIntrinsics.TypeEquals) ? 1 : 0);
				return;
			}
			case RuntimeIntrinsics.TypeIsValueType:
				if (arguments[0] is not IRLoadToken { TokenType: { IsGenericDefinition: false } valueTypeToken }) break;
				PushInt32(valueTypeToken.IsValueType ? 1 : 0);
				return;
			case RuntimeIntrinsics.TypeGetTypeInfo:
				// typeof(X).GetTypeInfo() is the same object: it stays a token
				if (arguments[0] is not IRLoadToken { TokenType: { } infoType } infoToken) break;
				stack.Add(new IRLoadToken(target.ReturnType, infoToken.Description) { TokenType = infoType });
				return;
			case RuntimeIntrinsics.TypeGetType:
			{
				// A constant name is looked up here, which makes the result the same as typeof(X) (or null, like
				// in .NET, when there is no such type and no exception is asked for).
				bool caseMatters = arguments.Length < 3 || arguments[2] is IRConstInt { Value: 0 };
				if (arguments[0] is IRConstString typeName && caseMatters && typeName.Value.IndexOfAny(['[', '`', '*', '&']) < 0)
				{
					var named = types.FindTypeByName(typeName.Value, method.Definition.Module?.Assembly ?? types.Loader.CoreLib);
					if (named != null && !named.IsPointerLike && named.Kind != ResolvedTypeKind.Void)
					{
						stack.Add(new IRLoadToken(target.ReturnType, named.FullName) { TokenType = named });
						return;
					}
					if (arguments.Length < 2 || arguments[1] is IRConstInt { Value: 0 })
					{
						stack.Add(new IRConstNull(target.ReturnType));
						return;
					}
				}

				// Any other name is looked up when the program runs. Like in .NET, a name without an assembly is
				// one of the assembly that makes the call or of the core library: the assembly goes along.
				var finder = types.TypeClass.FindMethod("GetTypeFrom");
				var assemblyOfCaller = types.TypeClass.FindMethod("get_Assembly", []);
				if (finder == null || assemblyOfCaller == null) break;
				var callerType = new IRLoadToken(types.TypeClass, method.DeclaringType.FullName) { TokenType = method.DeclaringType };
				Push(new IRCall(assemblyOfCaller, [callerType], IRCallKind.Direct));
				var callerAssembly = Pop();
				Push(new IRCall(finder,
				[
					arguments[0],
					arguments.Length > 1 ? arguments[1] : new IRConstInt(0, types.Boolean),
					arguments.Length > 2 ? arguments[2] : new IRConstInt(0, types.Boolean),
					callerAssembly
				], IRCallKind.Direct));
				return;
			}
			case RuntimeIntrinsics.AssemblyGetExecutingAssembly:
			{
				// the assembly of the code that is being compiled: the one that defined the type of this method
				var assemblyOfType = types.TypeClass.FindMethod("get_Assembly", [])
					?? throw new CompilationException("The core library does not define System.Type.Assembly");
				var self = new IRLoadToken(types.TypeClass, method.DeclaringType.FullName) { TokenType = method.DeclaringType };
				Push(new IRCall(assemblyOfType, [self], IRCallKind.Direct));
				RememberAssembly(method.DeclaringType);
				return;
			}
			case RuntimeIntrinsics.TypeGetAssembly:
			{
				// typeof(X).Assembly: the call stays as it is, and which assembly it gives is known from here on
				if (arguments[0] is not IRLoadToken { TokenType: { } assemblyOwner }) break;
				Push(new IRCall(target, arguments, IRCallKind.Direct));
				RememberAssembly(assemblyOwner);
				return;
			}
			case RuntimeIntrinsics.AssemblyGetTypes:
			{
				// A known assembly: the generated method that lists its types, which keeps only those in the
				// program. Any other assembly object: the method of the object, which keeps the types of all.
				if (arguments[0] is not IRVariableRef { Variable: { } assemblyVariable } || knownAssemblies == null
					|| !knownAssemblies.TryGetValue(assemblyVariable, out var listedAssembly)) break;
				Push(new IRCall(types.TypeListing.GetLister(listedAssembly), [arguments[0]], IRCallKind.Direct));
				return;
			}
			case RuntimeIntrinsics.TypeGetTypeHandle:
			{
				// typeof(X).TypeHandle: the call stays as it is, and which type the handle is of is known from here on
				if (arguments[0] is not IRLoadToken { TokenType: { } handleOwner }) break;
				Push(new IRCall(target, arguments, IRCallKind.Direct));
				if (stack[^1] is IRVariableRef { Variable: { } handleVariable }) (knownTypeHandles ??= [])[handleVariable] = handleOwner;
				return;
			}
			case RuntimeIntrinsics.RunClassConstructor:
			{
				// The handle of a typeof: the static constructor is triggered like a use of the type triggers it.
				// Any other handle: the method has a body that looks the type up.
				ResolvedType? initialized = null;
				if (arguments[0] is IRLoadToken { TokenType: { } initializedToken }) initialized = initializedToken;
				else if (arguments[0] is IRVariableRef { Variable: { } initializedVariable } && knownTypeHandles != null) knownTypeHandles.TryGetValue(initializedVariable, out initialized);
				if (initialized == null) break;
				if (initialized.StaticConstructor != null && !(method.IsStaticConstructor && method.DeclaringType == initialized)) Emit(new IREnsureStaticInit(initialized));
				return;
			}
			case RuntimeIntrinsics.CustomAttributesOfType:
			case RuntimeIntrinsics.CustomAttributesOfMember:
			{
				// Custom attributes are not part of a compiled program. The question still has an answer when no
				// attribute of the type that is asked for exists anywhere in the program: none.
				ResolvedType? attributeType = null;
				if (target.GenericArguments.Count == 1) attributeType = target.GenericArguments[0];
				else
				{
					foreach (var argument in arguments)
					{
						if (argument is IRLoadToken { TokenType: { } attributeToken }) attributeType = attributeToken;
					}
				}
				// a question with a body is answered at run time when it cannot be answered here (the attributes of
				// reflectable assemblies, and those of reflectable types and their members in a program that has any)
				bool hasRunTimeAnswer = target.HasILBody && (target.IntrinsicName != RuntimeIntrinsics.CustomAttributesOfMember || !types.Reflectable.IsEmpty);
				if (hasRunTimeAnswer && (attributeType == null || types.CustomAttributes.WhyNotEmpty(attributeType) != null)) break;
				if (attributeType == null)
				{
					throw new CompilationException("Custom attributes are not part of a compiled program; a question about them is only supported with an attribute type that is known when the program is compiled (typeof(X))");
				}

				string? reason = types.CustomAttributes.WhyNotEmpty(attributeType);
				if (reason != null) throw new CompilationException("Custom attributes are not part of a compiled program: " + reason);

				var answer = target.ReturnType;
				if (answer.Kind == ResolvedTypeKind.Boolean) PushInt32(0);
				else if (answer.IsArray || answer.IsInterface) Push(new IRNewArray(types.GetArrayType(attributeType), new IRConstInt(0, types.Int32)));
				else Push(new IRConstNull(answer));
				return;
			}
			case RuntimeIntrinsics.ReflectableAssemblyAttributes:
				Push(new IRCall(types.MethodDescriptions.GetAssemblyAttributes(), arguments, IRCallKind.Direct));
				return;
			case RuntimeIntrinsics.ReflectableAny:
				PushInt32(types.Reflectable.IsEmpty ? 0 : 1);
				return;
			case RuntimeIntrinsics.ProgramIsLibrary:
				PushInt32(types.IsLibrary ? 1 : 0);
				return;
			case RuntimeIntrinsics.EnumGetValues:
			{
				// typeof(E): the array of E is made by the generic method. Any other type: the method has a body that throws.
				if (arguments[0] is not IRLoadToken { TokenType: { Kind: ResolvedTypeKind.Enum, Definition: { } enumDefinition, GenericArguments.Count: 0 } }) break;
				var generic = target.DeclaringType.Definition!.Methods.FirstOrDefault(candidate => candidate.Name == target.Name && candidate.HasGenericParameters && !candidate.HasParameters);
				if (generic == null) break;

				var instance = new GenericInstanceMethod(generic);
				instance.GenericArguments.Add(enumDefinition);
				Push(new IRCall(types.ResolveMethod(instance, GenericContext.Empty), [], IRCallKind.Direct));
				return;
			}
			case RuntimeIntrinsics.ActivatorCreateInstanceOfType:
			{
				// typeof(X): the code that picks the constructor is generated for X. Any other type: the method has a body that throws.
				if (arguments[0] is not IRLoadToken { TokenType: { } createdType }) break;
				if (target.ParameterTypes.Count == 2 && target.ParameterTypes[1].Kind == ResolvedTypeKind.Boolean)
				{
					// the overload that says whether constructors that are not public count
					var anyConstructor = types.Activation.GetFactoryOfAllConstructors(createdType);
					Push(new IRCall(anyConstructor, [new IRConstNull(anyConstructor.ParameterTypes[0]), arguments[1]], IRCallKind.Direct));
					return;
				}
				var factory = types.Activation.GetFactory(createdType);
				Push(new IRCall(factory, [arguments.Length > 1 ? arguments[1] : new IRConstNull(factory.ParameterTypes[0])], IRCallKind.Direct));
				return;
			}
			case RuntimeIntrinsics.GetUninitializedObject:
			{
				// typeof(X) of a type objects can be made of: the object is made here. Any other type: the method has a body that asks the runtime.
				if (arguments[0] is not IRLoadToken { TokenType: { IsGenericDefinition: false } allocated }) break;
				if (TypeSystemContext.IsNullable(allocated)) allocated = allocated.GenericArguments[0];
				if (allocated.IsValueType)
				{
					// a ref struct cannot be boxed
					if (allocated.Definition is { HasCustomAttributes: true } definition
						&& definition.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsByRefLikeAttribute")) break;
					Push(new IRBox(DefaultValue(allocated), allocated, types.Object));
					return;
				}
				if (allocated.Kind != ResolvedTypeKind.Class || allocated.IsAbstract || allocated == types.String) break;
				EnsureStaticInitForMember(allocated);
				Push(new IRAllocateObject(allocated));
				return;
			}
			case RuntimeIntrinsics.ServiceActivatorCreate:
			{
				// typeof(X): the code that picks the constructor and asks for its arguments is generated for X
				if (arguments[0] is not IRLoadToken { TokenType: { } serviceType }) break;
				Push(new IRCall(types.Activation.GetServiceFactory(serviceType), [arguments[1]], IRCallKind.Direct));
				return;
			}

			// ---- structures in native memory ----
			// A type with another layout in native code (bool, text and delegate fields, classes with a layout)
			// is converted by code that is generated for it, so the type has to be known here: as the type
			// argument, as typeof(X), or as the type of the value that is boxed for the call. For every other
			// type, and when the type is not known, the bodies of the methods copy the bytes as they are.
			// An enum is refused like in .NET (ArgumentException). Where the type is known here, that is decided
			// here: the call of a method that throws for an enum, and for any other type the method that does
			// the work without a test. Only the methods that are given a Type or an object nothing is known
			// about test for an enum when the program runs.
			// The generic members that take a value, SizeOf<T>(T) and StructureToPtr<T>, work on the type of the
			// object like in .NET when T is not the type of a value (System.Enum, System.ValueType, an
			// interface, object): such a call is the call of the member that takes an object.
			case RuntimeIntrinsics.MarshalSizeOf:
			{
				var measured = MarshalledType(target, arguments.Length == 1 ? arguments[0] : null, out var measuredValue);
				if (measured is { Kind: ResolvedTypeKind.Enum })
				{
					Push(new IRCall(MarshalMethod(target, "EnumSizeOf", measured), [], IRCallKind.Direct));
					return;
				}

				var sizeOf = measured != null ? types.Interop.GetStructureMethod(measured, StructureOperation.SizeOf) : null;
				if (sizeOf == null)
				{
					if (IsTypeOf(target, arguments, 0)) sizeOf = MarshalMethod(target, "SizeOfType", null);
					else if (measuredValue != null) sizeOf = MarshalMethod(target, "SizeOfObject", null);
					else if (TakesObjectAsTypeArgument(target, arguments)) sizeOf = MarshalObjectOverload(target);
					else break;
					Push(new IRCall(sizeOf, [arguments[0]], IRCallKind.Direct));
					return;
				}
				Push(new IRCall(sizeOf, [], IRCallKind.Direct));
				return;
			}
			case RuntimeIntrinsics.MarshalPtrToStructure:
			{
				// the overload that takes the type as an object returns the structure as an object
				var structureType = MarshalledType(target, arguments.Length == 2 ? arguments[1] : null, out _);

				if (structureType is { Kind: ResolvedTypeKind.Enum })
				{
					var refusal = target.GenericArguments.Count == 1
						? MarshalMethod(target, "EnumPtrToStructure", structureType)
						: MarshalMethod(target, "EnumPtrToStructureBoxed", null);
					Push(new IRCall(refusal, [arguments[0]], IRCallKind.Direct));
					return;
				}

				var read = structureType != null
					? types.Interop.GetStructureMethod(structureType, target.GenericArguments.Count == 0 ? StructureOperation.ReadObject : StructureOperation.Read)
					: null;
				if (read != null)
				{
					Push(new IRCall(read, [arguments[0]], IRCallKind.Direct));
					return;
				}

				// PtrToStructure(ptr, typeof(X)) for a structure that is copied as it is: the value is boxed by
				// code of the program, like any other value of X. The body of the method makes the object from
				// the description of the type, which is only complete for types the program boxes somewhere.
				if (target.GenericArguments.Count == 0 && arguments.Length == 2 && arguments[1] is IRLoadToken
					&& structureType is { GenericArguments.Count: 0, Definition.HasGenericParameters: false }
					&& (structureType.Kind == ResolvedTypeKind.Struct || structureType.IsPrimitive) && !types.IsMissingType(structureType))
				{
					Push(new IRCall(MarshalMethod(target, "PtrToStructureBoxed", structureType), [arguments[0]], IRCallKind.Direct));
					return;
				}
				if (IsTypeOf(target, arguments, 1))
				{
					Push(new IRCall(MarshalMethod(target, "PtrToStructureOfType", null), [arguments[0], arguments[1]], IRCallKind.Direct));
					return;
				}
				break;
			}
			case RuntimeIntrinsics.MarshalStructureToPtr:
			{
				var structureType = MarshalledType(target, arguments[0], out var unboxed);
				if (structureType is { Kind: ResolvedTypeKind.Enum })
				{
					Emit(new IREvaluate(new IRCall(MarshalMethod(target, "EnumStructureToPtr", null), [arguments[1]], IRCallKind.Direct)));
					return;
				}

				var write = structureType != null ? types.Interop.GetStructureMethod(structureType, StructureOperation.Write) : null;
				if (write == null)
				{
					ResolvedMethod writeObject;
					if (unboxed != null) writeObject = MarshalMethod(target, "StructureToPtrOfObject", null);
					else if (TakesObjectAsTypeArgument(target, arguments)) writeObject = MarshalObjectOverload(target);
					else break;
					Emit(new IREvaluate(new IRCall(writeObject, [arguments[0], arguments[1], arguments[2]], IRCallKind.Direct)));
					return;
				}
				Emit(new IREvaluate(new IRCall(write, [unboxed ?? arguments[0], arguments[1]], IRCallKind.Direct)));
				return;
			}
			case RuntimeIntrinsics.MarshalDestroyStructure:
			{
				var structureType = MarshalledType(target, arguments.Length == 2 ? arguments[1] : null, out _);
				if (structureType is { Kind: ResolvedTypeKind.Enum })
				{
					Emit(new IREvaluate(new IRCall(MarshalMethod(target, "EnumDestroyStructure", null), [arguments[0]], IRCallKind.Direct)));
					return;
				}

				var destroy = structureType != null ? types.Interop.GetStructureMethod(structureType, StructureOperation.Destroy) : null;
				if (destroy == null)
				{
					if (!IsTypeOf(target, arguments, 1)) break;
					Emit(new IREvaluate(new IRCall(MarshalMethod(target, "DestroyStructureOfType", null), [arguments[0], arguments[1]], IRCallKind.Direct)));
					return;
				}
				Emit(new IREvaluate(new IRCall(destroy, [arguments[0]], IRCallKind.Direct)));
				return;
			}

			// ---- delegates as native function pointers ----
			// The code that converts the arguments is generated per delegate type, so the type has to be known
			// here: as the type argument, or as the type of the argument of the overloads without one.
			case RuntimeIntrinsics.MarshalGetFunctionPointerForDelegate:
			{
				var delegateType = target.GenericArguments.Count == 1 ? target.GenericArguments[0] : arguments[0].Type;
				var factory = types.Interop.GetFunctionPointerFactory(delegateType, true);
				Push(new IRCall(factory, [arguments[0]], IRCallKind.Direct));
				return;
			}
			case RuntimeIntrinsics.MarshalGetDelegateForFunctionPointer:
			{
				ResolvedType delegateType;
				if (target.GenericArguments.Count == 1) delegateType = target.GenericArguments[0];
				else if (arguments[1] is IRLoadToken { TokenType: { } delegateToken }) delegateType = delegateToken;
				else break; // a type only known at run time: the core library finds the generated code through the type object

				var factory = types.Interop.GetDelegateFactory(delegateType);
				Push(new IRCall(factory, [arguments[0]], IRCallKind.Direct));
				return;
			}
		}

		// an extern method nothing implements
		if (!target.IsAbstract && !target.HasILBody && !target.IsRuntimeImplemented && target.IntrinsicName == null && !target.HasNativeExterns)
		{
			if (!target.Definition.IsPInvokeImpl) throw new CompilationException($"'{target.FullName}' is extern and has no implementation");

			// P/Invoke: the call goes to a generated method with the same signature that calls the native function
			target = types.Interop.GetPInvokeStub(target);
		}

		// A hardware intrinsic of an instruction set the SIMD level does not have. Code that tests
		// IsSupported first never gets here, because the branch on that constant is dropped; what is left are
		// unguarded calls, which throw like they do in .NET on a CPU without the instruction set.
		if (target.DeclaringType.IsInstructionSetClass && !target.DeclaringType.IsInstructionSetSupportedIn(method.DeclaringType))
		{
			EmitThrow("ThrowPlatformNotSupported");
			if (target.ReturnType.Kind != ResolvedTypeKind.Void) stack.Add(DefaultValue(target.ReturnType));
			return;
		}

		var kind = IRCallKind.Direct;
		bool nullCheck = false;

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
					arguments[0] = Spill(Box(new IRLoadIndirect(arguments[0], constrained), constrained));
				}
				target = implementation;

				// the box of a Nullable<T> without a value is null: the call checks its receiver like any other
				callvirt = implementation.DeclaringType != constrained && TypeSystemContext.IsNullable(constrained) && !implementation.IsStatic;
			}
			else
			{
				// the receiver is the address of a reference: load the reference and dispatch as usual
				arguments[0] = Spill(new IRLoadIndirect(arguments[0], constrained));
			}
		}

		if (!callvirt && !target.IsStatic && arguments.Length != 0 && arguments[0] is IRVariableRef { Variable: var receiver } && nullableBoxes.Contains(receiver))
		{
			// 'box Nullable<T>; call Object::GetType()': compilers call directly because a box is never null, but this one can be
			nullCheck = true;
		}

		if (callvirt && !target.IsStatic)
		{
			nullCheck = arguments[0].Type.IsObjectReference;
			bool dispatched = target.DeclaringType.IsInterface
				|| (target.IsVirtual && !target.IsFinal && !target.DeclaringType.IsSealed && !target.IsRuntimeImplemented);
			if (dispatched)
			{
				// tables have no slots for the instantiations of generic methods; those calls go through a dispatcher
				kind = target.GenericArguments.Count != 0 ? IRCallKind.GenericVirtual
					: target.DeclaringType.IsInterface ? IRCallKind.Interface : IRCallKind.Virtual;
			}
		}

		if (kind is IRCallKind.Virtual or IRCallKind.Interface && target.VTableSlot < 0)
		{
			throw new CompilationException($"'{target.FullName}' is called virtually but has no slot in a method table");
		}

		// besides static methods, constructors (base constructor calls) and instance methods of value types
		// (which can be called on a default value) are the first use of a type
		if (target.IsStatic || target.IsConstructor || target.DeclaringType.IsValueType) EnsureStaticInitForMember(target.DeclaringType);

		var call = new IRCall(target, arguments, kind) { NullCheck = nullCheck };
		if (target.ReturnType.Kind == ResolvedTypeKind.Void) Emit(new IREvaluate(call));
		else Push(call);
	}

	/// <summary>Whether a member of Marshal that takes the type as a System.Type is called with typeof(X) for it.</summary>
	private bool IsTypeOf(ResolvedMethod target, IRExpression[] arguments, int position)
	{
		return target.GenericArguments.Count == 0 && position < arguments.Length
			&& target.ParameterTypes[position] == types.TypeClass && arguments[position] is IRLoadToken { TokenType: not null };
	}

	/// <summary>
	/// Whether 'target' is a generic member of Marshal that takes a value, SizeOf&lt;T&gt;(T) or
	/// StructureToPtr&lt;T&gt;(T, IntPtr, bool), with a T that is not the type of a value: the value is an object
	/// then, and what is measured or written is the structure in it, of a type T does not name.
	/// </summary>
	private static bool TakesObjectAsTypeArgument(ResolvedMethod target, IRExpression[] arguments)
	{
		return target.GenericArguments.Count == 1 && target.GenericArguments[0].IsObjectReference
			&& arguments.Length != 0 && target.ParameterTypes[0] == target.GenericArguments[0];
	}

	/// <summary>The member of Marshal with the name and the parameters of the generic member 'target' that takes the value as an object.</summary>
	private ResolvedMethod MarshalObjectOverload(ResolvedMethod target)
	{
		var method = target.DeclaringType.Definition!.Methods.FirstOrDefault(candidate => candidate.Name == target.Name && !candidate.HasGenericParameters
				&& candidate.Parameters.Count == target.ParameterTypes.Count && candidate.Parameters[0].ParameterType.FullName == "System.Object")
			?? throw new CompilationException($"The core library does not define Marshal.{target.Name}(object)");
		return types.ResolveMethod(method, context);
	}

	/// <summary>A method of the core library's Marshal class the compiler calls in place of 'target': by name, with a type argument when it is generic.</summary>
	private ResolvedMethod MarshalMethod(ResolvedMethod target, string name, ResolvedType? typeArgument)
	{
		var method = target.DeclaringType.Definition!.Methods.FirstOrDefault(candidate => candidate.Name == name)
			?? throw new CompilationException($"The core library does not define Marshal.{name}");
		if (typeArgument == null) return types.ResolveMethod(method, context);

		var instance = new GenericInstanceMethod(method);
		instance.GenericArguments.Add(SyntheticCode.Reference(typeArgument));
		return types.ResolveMethod(instance, context);
	}

	/// <summary>
	/// The type a member of Marshal that works on structures is called for, when it is known here: the type
	/// argument of the generic overloads; otherwise typeof(X), the type of a value that was boxed to be passed
	/// as an object (<paramref name="unboxed"/> is that value then), or the class of an object. A generic
	/// overload that is given an object as its value (see <see cref="TakesObjectAsTypeArgument"/>) is like
	/// the one that takes an object: the type argument is not the type that is meant.
	/// </summary>
	private ResolvedType? MarshalledType(ResolvedMethod target, IRExpression? typeOrValue, out IRExpression? unboxed)
	{
		unboxed = null;
		if (target.GenericArguments.Count == 1 && (typeOrValue == null || !TakesObjectAsTypeArgument(target, [typeOrValue]))) return target.GenericArguments[0];
		if (typeOrValue == null) return null;
		if (typeOrValue is IRLoadToken { TokenType: { } tokenType }) return tokenType;

		// a boxed value is in a temp by now: the statement that boxed it is in this block
		if (typeOrValue is IRVariableRef { Variable: { Kind: IRVariableKind.Temp } temp })
		{
			for (int i = current.Statements.Count - 1; i >= 0; --i)
			{
				if (current.Statements[i] is not IRAssign assign || assign.Target != temp) continue;
				if (assign.Value is not IRBox box || !box.Value.IsSimple) break;
				unboxed = Duplicate(box.Value);
				return box.ValueType;
			}
		}

		var type = typeOrValue.Type;
		return type.Kind == ResolvedTypeKind.Class && type != types.Object && type != types.TypeClass ? type : null;
	}

	/// <summary>calli: the signature of the call site says what the function pointer on top of the stack takes.</summary>
	private void CallIndirect(CallSite site)
	{
		if (site.HasThis && !site.ExplicitThis) throw new CompilationException("calli with an implicit 'this' is not supported");

		var convention = site.CallingConvention switch
		{
			MethodCallingConvention.Default => IRCallingConvention.Managed,
			MethodCallingConvention.C => IRCallingConvention.Cdecl,
			MethodCallingConvention.StdCall => IRCallingConvention.StdCall,
			MethodCallingConvention.ThisCall => IRCallingConvention.ThisCall,
			MethodCallingConvention.FastCall => IRCallingConvention.FastCall,
			MethodCallingConvention.Unmanaged => IRCallingConvention.Unmanaged,
			_ => throw new CompilationException($"calli with the calling convention '{site.CallingConvention}' is not supported")
		};

		var parameterTypes = new ResolvedType[site.Parameters.Count];
		for (int i = 0; i != parameterTypes.Length; ++i) parameterTypes[i] = types.ResolveType(site.Parameters[i].ParameterType, context);
		var returnType = types.ResolveType(site.ReturnType, context);

		var function = Pop();
		var arguments = PopArguments(parameterTypes.Length);

		// What is on the stack is a constant or a temp, so nothing but the call itself runs between the two
		// transition calls, and Push stores the result in a temp.
		bool transition = convention != IRCallingConvention.Managed && !SuppressesGcTransition(site.ReturnType);
		if (transition && (returnType.IsObjectReference || (returnType.Kind == ResolvedTypeKind.Struct && returnType.ContainsReferences)))
		{
			// the thread is outside compiled code until the result is stored, where the collector does not look for references
			throw new CompilationException($"A native function cannot return '{returnType.FullName}', which is or contains an object reference");
		}
		var call = new IRCallIndirect(function, arguments, returnType, parameterTypes, convention) { GcTransition = transition };
		if (returnType.Kind == ResolvedTypeKind.Void) Emit(new IREvaluate(call));
		else Push(call);
	}

	/// <summary>
	/// 'delegate* unmanaged[SuppressGCTransition]': compilers write the calling conventions that have no value
	/// of their own as modifiers of the return type. The stub of a [SuppressGCTransition] P/Invoke method
	/// says it the same way (InteropStubGenerator).
	/// </summary>
	private static bool SuppressesGcTransition(TypeReference returnType)
	{
		while (returnType is IModifierType modified)
		{
			if (modified.ModifierType.FullName == "System.Runtime.CompilerServices.CallConvSuppressGCTransition") return true;
			returnType = modified.ElementType;
		}
		return false;
	}

	/// <summary>
	/// Activator.CreateInstance&lt;T&gt;(), which is what 'new T()' compiles to. T is known here, so this is
	/// the same as 'new X()'; no reflection is involved.
	/// </summary>
	private void CreateDefaultInstance(ResolvedType type)
	{
		var constructor = type.Definition?.Methods.FirstOrDefault(candidate => candidate.IsConstructor && !candidate.IsStatic && !candidate.HasParameters);
		if (type.IsValueType && constructor == null)
		{
			stack.Add(DefaultValue(type));
			return;
		}
		if (constructor == null) throw new CompilationException($"'{type.FullName}' has no parameterless constructor (Activator.CreateInstance)");
		NewObject(type.GetMethod(constructor), []);
	}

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
			?? throw new CompilationException($"The core library does not define IL2X.Runtime.ThrowHelper.{helperName}");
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
		if (reference.DeclaringType is ArrayType)
		{
			NewArrayObject(reference);
			return;
		}

		var constructor = types.ResolveMethod(reference, context);
		NewObject(constructor, PopArguments(constructor.ParameterTypes.Count));
	}

	private void NewObject(ResolvedMethod constructor, IRExpression[] arguments)
	{
		var type = constructor.DeclaringType;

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
		var constrained = constrainedType;
		constrainedType = null;

		if (constrained != null && target.IsStatic)
		{
			target = constrained.FindInterfaceImplementation(target)
				?? throw new CompilationException($"'{constrained.FullName}' does not implement '{target.FullName}'");
		}

		if (!target.IsAbstract && !target.HasILBody && !target.IsRuntimeImplemented && !target.HasNativeExterns)
		{
			if (!target.Definition.IsPInvokeImpl) throw new CompilationException($"'{target.FullName}' has no implementation its address could be taken of");
			target = types.Interop.GetPInvokeStub(target);
		}
		else if (InteropStubGenerator.IsUnmanagedCallersOnly(target.Definition))
		{
			// only native code calls such a method: the address is the one of the function that receives the call
			target = types.Interop.GetUnmanagedCallersOnlyEntry(target);
		}
		else if (target.HasNativeExterns && target.IsStatic && !types.NativeMethodsHaveAddresses
			&& !target.Definition.HasGenericParameters && !target.Definition.DeclaringType.HasGenericParameters)
		{
			// a function of the target's own language may have no address (a macro of C): the address is the one
			// of a method that calls it
			target = types.Interop.GetNativeMethodEntry(target);
		}

		// a delegate may call into the type without passing a call site that triggers its static constructor
		if (target.IsStatic || target.DeclaringType.IsValueType) EnsureStaticInitForMember(target.DeclaringType);

		bool dispatched = virtualTarget != null && target.IsVirtual && !target.IsFinal && !target.DeclaringType.IsSealed;
		if (!dispatched)
		{
			// The only use of the address of a value type's instance method is a delegate, whose target is the
			// boxed value: the function gets the box and has to pass the address of the value inside it.
			bool unboxing = !target.IsStatic && target.DeclaringType.IsValueType;
			Push(new IRFunctionPointer(target, types.FunctionPointer) { Unboxing = unboxing });
			return;
		}

		if (target.VTableSlot < 0) throw new CompilationException($"Delegates to generic virtual methods are not supported: {target.FullName}");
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
		else if (volatileAccess && !target.Type.IsValueType && VolatileAccessor(field.FieldType, false) is { } read)
		{
			// (a struct that is a value on the stack is a copy no other thread can see)
			PushVolatileRead(read, new IRFieldAddress(target, field, types.GetByRefType(field.FieldType)), field.FieldType);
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
		else if (volatileAccess && VolatileAccessor(field.FieldType, true) is { } write)
		{
			EmitVolatileWrite(write, new IRFieldAddress(target, field, types.GetByRefType(field.FieldType)), value);
		}
		else
		{
			Emit(new IRStoreField(target, field, value));
		}
	}

	// ---- volatile accesses ----

	/// <summary>
	/// The method of System.Threading.Volatile that reads or writes a variable of the type. An access with the
	/// volatile. prefix (a field declared volatile in C#) becomes a call of it, which the emitters map to what
	/// their target has for such accesses; nothing else in the compiler has to know about them.
	///
	/// Null for variables that are accessed like any other, also with the prefix: structs (which C# does not
	/// allow to be volatile), function pointers, and everything when the core library has no Volatile class
	/// (a runtime subset without threads).
	/// </summary>
	private ResolvedMethod? VolatileAccessor(ResolvedType type, bool write)
	{
		if (type.Kind == ResolvedTypeKind.Enum) type = type.ElementType!;

		string name = write ? "Write" : "Read";
		if (type.IsObjectReference)
		{
			name += "Object";
			type = types.Object;
		}
		else if (type.Kind == ResolvedTypeKind.Char)
		{
			type = types.UInt16;
		}
		else if (type.Kind == ResolvedTypeKind.Pointer)
		{
			type = types.IntPtr;
		}
		else if (!type.IsPrimitive)
		{
			return null;
		}

		if (types.CoreLibModule.GetType("System.Threading", "Volatile") == null) return null;

		var byRefType = types.GetByRefType(type);
		return types.GetCoreType("System.Threading", "Volatile").FindMethod(name, write ? [byRefType, type] : [byRefType])
			?? throw new CompilationException($"The core library does not define System.Threading.Volatile.{name} for {type.FullName}");
	}

	private void PushVolatileRead(ResolvedMethod read, IRExpression address, ResolvedType type)
	{
		// the temp has the type of the variable: references are read as object and pointers as nint
		var temp = ir.NewTemp(type.StackType);
		Emit(new IRAssign(temp, new IRCall(read, [address], IRCallKind.Direct)));
		stack.Add(new IRVariableRef(temp));
	}

	private void EmitVolatileWrite(ResolvedMethod write, IRExpression address, IRExpression value)
	{
		Emit(new IREvaluate(new IRCall(write, [address, value], IRCallKind.Direct)));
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
		if (volatileAccess && VolatileAccessor(type, false) is { } read) PushVolatileRead(read, address, type);
		else Push(new IRLoadIndirect(address, type));
	}

	private void StoreIndirect(ResolvedType? type)
	{
		var value = Pop();
		var address = Pop();
		type ??= address.Type.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer ? address.Type.ElementType! : types.Object;
		if (volatileAccess && VolatileAccessor(type, true) is { } write) EmitVolatileWrite(write, address, value);
		else Emit(new IRStoreIndirect(address, value, type));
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
				// a generic type without type arguments (typeof(List<>)) is a stand-in: a name, nothing that can be compiled
				var tokenType = types.FindGenericDefinitionType(typeReference) ?? types.ResolveType(typeReference, context);
				stack.Add(new IRLoadToken(types.GetCoreType("System", "RuntimeTypeHandle"), typeReference.FullName) { TokenType = tokenType });
				break;
			}
			default:
				throw new CompilationException($"Method tokens are not supported (reflection): {((MemberReference)operand).FullName}");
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

	/// <summary>The handler whose filter the current block is in.</summary>
	private IRHandler FindEnclosingFilter()
	{
		var region = current.Region;
		var handler = current.Handler;
		while (region != null)
		{
			if (handler != null && handler.Filter != null && current.ILOffset < handler.Entry.ILOffset) return handler;
			handler = region.ParentHandler;
			region = region.Parent;
		}
		throw new CompilationException("endfilter outside of a filter");
	}
}
