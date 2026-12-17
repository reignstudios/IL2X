using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Replaces direct calls by a copy of the body of the called method.
///
/// Doing this on the IL level makes [MethodImpl(MethodImplOptions.AggressiveInlining)] work for every target and
/// every C compiler, also across the files of the per type layout and with compilers that do not inline at all.
///
/// What is inlined:
///  - methods marked AggressiveInlining, up to <see cref="MaxInlinedMethodSize"/>
///  - small methods (property accessors, simple constructors and the like), up to <see cref="SmallMethodSize"/>
/// What is not: methods marked NoInlining, methods with exception handlers, static constructors and recursion,
/// and where size comes first (<see cref="InliningPreference.Size"/>) methods marked [InlineForSpeed].
/// Nothing is inlined into a function that native code calls.
///
/// The pass runs on a freshly lowered body, where every call is a statement of its own. A called method is
/// optimized completely before it is copied, so what is copied is already as small as it gets and has had its
/// own calls inlined. The call site becomes
///
///     arguments -> stack slots;  jump to the copy;  ...copy, 'return x' is 'result slot = x; jump on'...;  rest of the block
///
/// which the passes that follow turn back into straight line code and plain expressions where possible.
/// </summary>
public sealed class InliningPass
{
	/// <summary>Methods with more IL than this are only inlined on request (the limit the .NET JIT uses as well).</summary>
	private const int SmallMethodILSize = 100;

	// sizes are counted in nodes of the optimized body: 'return this.field' is 3 nodes
	private const int SmallMethodSize = 40;
	private const int MaxInlinedMethodSize = 2000;
	private const int MaxMethodSize = 100000;

	/// <summary>
	/// What each throw of a method adds to its size when size comes first (<see cref="InliningPreference.Size"/>).
	/// A throw is one node, and the C code for it is a call with the place it happens at and the way out of the
	/// method: copied into every caller that is far more code than the call of the method.
	/// </summary>
	private const int ThrowCharge = 5;

	private readonly OptimizationContext context;
	private readonly Func<IRMethod, bool> optimize;
	private readonly Dictionary<IRMethod, int> optimizedSizes = [];

	/// <param name="optimize">
	/// Optimizes a method completely unless that happened already.
	/// Returns false when the method is still being optimized, which means it calls itself through the current method.
	/// </param>
	public InliningPass(OptimizationContext context, Func<IRMethod, bool> optimize)
	{
		this.context = context;
		this.optimize = optimize;
	}

	public void Run(IRMethod method)
	{
		// A function that native code calls stays as it was generated: the method that does the work is called
		// between the two calls that tell the collector about the thread, and nothing of that method may run,
		// or have its object references registered, before the first of them (InteropStubGenerator.EmitCallFromNative).
		if (method.Method.IsNativeEntry) return;

		int size = Size(method);
		var blocks = method.Blocks;

		for (int blockIndex = 0; blockIndex < blocks.Count; ++blockIndex)
		{
			var statements = blocks[blockIndex].Statements;
			for (int i = 0; i < statements.Count; ++i)
			{
				if (!IsCallSite(statements[i], out var call, out var resultTarget)) continue;

				var inlinee = FindInlinee(method, call);
				if (inlinee == null) continue;

				int inlineeSize = optimizedSizes[inlinee];
				if (size + inlineeSize > MaxMethodSize) continue;
				size += inlineeSize;

				// Continue with the rest of the block, which now follows the copy. The copy itself is skipped:
				// calls that were not inlined into the called method are not inlined here either.
				blockIndex += Inline(method, blockIndex, i, call, resultTarget, inlinee);
				break;
			}
		}
	}

	private static int Size(IRMethod method)
	{
		int size = method.Blocks.Count;
		foreach (var _ in method.AllNodes()) ++size;
		return size;
	}

	/// <summary>Lowering leaves calls in two places: 'variable = call' and a call evaluated for its effects.</summary>
	private static bool IsCallSite(IRStatement statement, out IRCall call, out IRVariable? resultTarget)
	{
		switch (statement)
		{
			case IRAssign { Value: IRCall value } assign:
				call = value;
				resultTarget = assign.Target;
				return true;
			case IREvaluate { Expression: IRCall expression }:
				call = expression;
				resultTarget = null;
				return true;
			default:
				call = null!;
				resultTarget = null;
				return false;
		}
	}

	/// <summary>The body to copy in place of a call, or null when the call stays.</summary>
	private IRMethod? FindInlinee(IRMethod caller, IRCall call)
	{
		if (call.Kind != IRCallKind.Direct) return null;

		var target = call.Method;
		var body = target.Body;
		if (body == null || body == caller || body.Blocks.Count == 0) return null;

		var definition = target.Definition;
		if (definition.NoInlining || target.IsStaticConstructor) return null;
		if (target.IsInlinedForSpeedOnly && context.Options.InliningPreference == InliningPreference.Size) return null;
		if (body.Regions.Count != 0 || call.Operands.Length != body.Parameters.Count) return null;

		// memory from localloc lives until the method returns; in a caller it would pile up with every iteration of a loop
		if (body.HasLocalAlloc) return null;

		bool requested = definition.AggressiveInlining;
		if (!requested && definition.Body.CodeSize > SmallMethodILSize) return null;

		if (!optimize(body)) return null;

		if (!optimizedSizes.TryGetValue(body, out int size))
		{
			size = Size(body);
			if (context.Options.InliningPreference == InliningPreference.Size) size += ThrowCharge * body.Blocks.Count(block => block.Terminator is IRThrow);
			optimizedSizes.Add(body, size);
		}
		return size <= (requested ? MaxInlinedMethodSize : SmallMethodSize) ? body : null;
	}

	/// <summary>Replaces the call statement by a copy of the body. Returns the number of blocks the copy consists of.</summary>
	private int Inline(IRMethod caller, int blockIndex, int statementIndex, IRCall call, IRVariable? resultTarget, IRMethod inlinee)
	{
		var types = context.Types;
		var block = caller.Blocks[blockIndex];
		var statements = block.Statements;

		// ---- split the block: what follows the call continues in a block of its own ----
		var continuation = caller.NewBlock(block);
		continuation.Statements.AddRange(statements.GetRange(statementIndex + 1, statements.Count - statementIndex - 1));
		continuation.Terminator = block.Terminator;
		statements.RemoveRange(statementIndex, statements.Count - statementIndex);
		MoveSharedTemps(caller, block, call, continuation);

		// ---- variables of the copy ----
		// Everything the copy works with lives in stack slots and temps of the caller. The values never reach an
		// exception handler of the caller, so unlike its locals they do not have to survive a longjmp.
		var map = new IRCloneMap();

		// arguments are values that were already evaluated; parameters are variables the body may change
		for (int i = 0; i != inlinee.Parameters.Count; ++i)
		{
			var parameter = Copy(inlinee.Parameters[i], caller.NewStackSlot(inlinee.Parameters[i].Type), map);
			statements.Add(new IRAssign(parameter, call.Operands[i]));
		}
		if (call.NullCheck) statements.Add(new IRNullCheck(new IRVariableRef(map.Map(inlinee.Parameters[0]))));

		bool zeroLocals = inlinee.InitLocals && !context.Options.DisableStackNulling;
		foreach (var local in inlinee.Locals)
		{
			var copy = Copy(local, caller.NewStackSlot(local.Type), map);

			// a call starts with zeroed locals every time it happens, not only the first time
			if (zeroLocals && !IsAssignedFirst(inlinee, local))
			{
				statements.Add(new IRInitObject(new IRVariableAddress(copy, types.GetByRefType(copy.Type)), copy.Type));
			}
		}
		foreach (var temp in inlinee.Temps) Copy(temp, caller.NewTemp(temp.Type), map);
		foreach (var slot in inlinee.StackSlots) Copy(slot, caller.NewStackSlot(slot.Type), map);

		IRVariable? result = null;
		if (resultTarget != null)
		{
			result = caller.NewStackSlot(inlinee.Method.ReturnType);
			continuation.Statements.Insert(0, new IRAssign(resultTarget, new IRVariableRef(result)));
		}

		// ---- blocks of the copy: they are part of whatever protected region the call was in ----
		var copies = new List<IRBlock>(inlinee.Blocks.Count);
		foreach (var source in inlinee.Blocks)
		{
			var copy = caller.NewBlock(block);
			map.Blocks.Add(source, copy);
			copies.Add(copy);
		}

		for (int i = 0; i != copies.Count; ++i)
		{
			var source = inlinee.Blocks[i];
			var copy = copies[i];
			foreach (var statement in source.Statements) copy.Statements.Add((IRStatement)statement.Clone(map));

			if (source.Terminator is IRReturn returned)
			{
				if (returned.Value != null)
				{
					var value = (IRExpression)returned.Value.Clone(map);
					if (result != null) copy.Statements.Add(new IRAssign(result, value));
					else copy.Statements.Add(new IREvaluate(value));
				}
				copy.Terminator = new IRJump(continuation);
			}
			else
			{
				copy.Terminator = (IRTerminator)source.Terminator.Clone(map);
			}
		}

		block.Terminator = new IRJump(copies[0]);
		caller.Blocks.InsertRange(blockIndex + 1, copies);
		caller.Blocks.Insert(blockIndex + 1 + copies.Count, continuation);
		return copies.Count;
	}

	private static IRVariable Copy(IRVariable original, IRVariable copy, IRCloneMap map)
	{
		copy.IsAddressTaken = original.IsAddressTaken;
		copy.IsPinned = original.IsPinned;
		map.Variables.Add(original, copy);
		return copy;
	}

	/// <summary>
	/// Temps are only valid inside the block that assigns them. Those used on both sides of the split
	/// (operands waiting on the evaluation stack while the call runs) become stack slots.
	/// </summary>
	private static void MoveSharedTemps(IRMethod caller, IRBlock block, IRCall call, IRBlock continuation)
	{
		var before = new HashSet<IRVariable>();
		foreach (var statement in block.Statements) CollectTemps(statement, before);
		CollectTemps(call, before);
		if (before.Count == 0) return;

		var after = new HashSet<IRVariable>();
		foreach (var statement in continuation.Statements) CollectTemps(statement, after);
		CollectTemps(continuation.Terminator, after);

		var map = new IRCloneMap();
		foreach (var temp in after)
		{
			if (before.Contains(temp)) Copy(temp, caller.NewStackSlot(temp.Type), map);
		}
		if (map.Variables.Count == 0) return;

		foreach (var statement in block.Statements) statement.Rewrite(map);
		call.Rewrite(map);
		foreach (var statement in continuation.Statements) statement.Rewrite(map);
		continuation.Terminator.Rewrite(map);
	}

	private static void CollectTemps(IRNode node, HashSet<IRVariable> temps)
	{
		switch (node)
		{
			case IRAssign { Target.Kind: IRVariableKind.Temp } assign: temps.Add(assign.Target); break;
			case IRVariableRef { Variable.Kind: IRVariableKind.Temp } reference: temps.Add(reference.Variable); break;
			case IRVariableAddress { Variable.Kind: IRVariableKind.Temp } address: temps.Add(address.Variable); break;
		}
		foreach (var operand in node.Operands) CollectTemps(operand, temps);
	}

	/// <summary>
	/// The first thing the method does with the local is to assign it, so it does not need to be zeroed.
	/// Only the entry block is looked at: it runs before everything else.
	/// </summary>
	private static bool IsAssignedFirst(IRMethod method, IRVariable local)
	{
		if (local.IsAddressTaken || local.IsPinned) return false;

		foreach (var statement in method.Blocks[0].Statements)
		{
			foreach (var operand in statement.Operands)
			{
				if (Uses(operand, local)) return false;
			}
			if (statement is IRAssign assign && assign.Target == local) return true;
		}
		return false;
	}

	private static bool Uses(IRNode node, IRVariable variable)
	{
		if (node is IRVariableRef reference && reference.Variable == variable) return true;
		if (node is IRVariableAddress address && address.Variable == variable) return true;
		foreach (var operand in node.Operands)
		{
			if (Uses(operand, variable)) return true;
		}
		return false;
	}
}
