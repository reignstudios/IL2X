using IL2X.Core.TypeSystem;

namespace IL2X.Core.IR;

public abstract class IRStatement : IRNode
{
}

/// <summary>Stores a value in a parameter, local, temp or stack slot.</summary>
public sealed class IRAssign : IRStatement
{
	public IRAssign(IRVariable target, IRExpression value)
	{
		Target = target;
		Operands = [value];
	}

	public IRVariable Target { get; private set; }
	public IRExpression Value => Operands[0];
	protected override void Remap(IRCloneMap map) => Target = map.Map(Target);
}

public sealed class IRStoreField : IRStatement
{
	public IRStoreField(IRExpression target, ResolvedField field, IRExpression value)
	{
		Field = field;
		Operands = [target, value];
		NullCheck = target.Type.IsObjectReference;
	}

	public ResolvedField Field { get; }
	public IRExpression Target => Operands[0];
	public IRExpression Value => Operands[1];
	public bool NullCheck { get; set; }

	public override IREffects Effects => IREffects.WritesMemory | (NullCheck ? IREffects.MayThrow : IREffects.None);
	public override IREffects OperandCheckEffects => NullCheck ? IREffects.MayThrow : IREffects.None;
	public override bool RequiresSimpleOperand(int index) => index == 0 && NullCheck;
}

public sealed class IRStoreStaticField : IRStatement
{
	public IRStoreStaticField(ResolvedField field, IRExpression value)
	{
		Field = field;
		Operands = [value];
	}

	public ResolvedField Field { get; }
	public IRExpression Value => Operands[0];
	public override IREffects Effects => IREffects.WritesMemory;
}

public sealed class IRStoreElement : IRStatement
{
	public IRStoreElement(IRExpression array, IRExpression index, IRExpression value, ResolvedType elementType)
	{
		ElementType = elementType;
		Operands = [array, index, value];
	}

	public ResolvedType ElementType { get; }
	public IRExpression Array => Operands[0];
	public IRExpression Index => Operands[1];
	public IRExpression Value => Operands[2];
	public bool NullCheck { get; set; } = true;
	public bool BoundsCheck { get; set; } = true;

	private bool HasChecks => NullCheck || BoundsCheck;

	public override IREffects Effects => IREffects.WritesMemory | (HasChecks ? IREffects.MayThrow : IREffects.None);
	public override IREffects OperandCheckEffects => HasChecks ? IREffects.MayThrow : IREffects.None;
	public override bool RequiresSimpleOperand(int index) => index < 2;
}

/// <summary>Writes a value of <see cref="ValueType"/> through an address.</summary>
public sealed class IRStoreIndirect : IRStatement
{
	public IRStoreIndirect(IRExpression address, IRExpression value, ResolvedType valueType)
	{
		ValueType = valueType;
		Operands = [address, value];
	}

	public ResolvedType ValueType { get; }
	public IRExpression Address => Operands[0];
	public IRExpression Value => Operands[1];
	public override IREffects Effects => IREffects.WritesMemory;
}

/// <summary>Evaluates an expression for its side effects.</summary>
public sealed class IREvaluate : IRStatement
{
	public IREvaluate(IRExpression expression)
	{
		Operands = [expression];
	}

	public IRExpression Expression => Operands[0];
}

/// <summary>
/// Throws NullReferenceException when a reference is null. Calls check their receiver themselves;
/// this is what remains of that check when the call is replaced by the body of the method (inlining).
/// </summary>
public sealed class IRNullCheck : IRStatement
{
	public IRNullCheck(IRExpression reference)
	{
		Operands = [reference];
	}

	public IRExpression Reference => Operands[0];
	public override IREffects Effects => IREffects.MayThrow;
	public override bool RequiresSimpleOperand(int index) => true;
}

/// <summary>Zeroes the value of <see cref="ValueType"/> at an address (initobj).</summary>
public sealed class IRInitObject : IRStatement
{
	public IRInitObject(IRExpression address, ResolvedType valueType)
	{
		ValueType = valueType;
		Operands = [address];
	}

	public ResolvedType ValueType { get; }
	public IRExpression Address => Operands[0];
	public override IREffects Effects => IREffects.WritesMemory;
}

/// <summary>Copies a number of bytes from one address to another (cpblk); the ranges must not overlap.</summary>
public sealed class IRCopyBlock : IRStatement
{
	public IRCopyBlock(IRExpression destination, IRExpression source, IRExpression size)
	{
		Operands = [destination, source, size];
	}

	public IRExpression Destination => Operands[0];
	public IRExpression Source => Operands[1];
	public IRExpression Size => Operands[2];
	public override IREffects Effects => IREffects.ReadsMemory | IREffects.WritesMemory;
}

/// <summary>Sets a number of bytes at an address to a value (initblk).</summary>
public sealed class IRInitBlock : IRStatement
{
	public IRInitBlock(IRExpression address, IRExpression value, IRExpression size)
	{
		Operands = [address, value, size];
	}

	public IRExpression Address => Operands[0];
	public IRExpression Value => Operands[1];
	public IRExpression Size => Operands[2];
	public override IREffects Effects => IREffects.WritesMemory;
}

/// <summary>Fills an array from the constant data of a field (array initializers).</summary>
public sealed class IRInitArray : IRStatement
{
	public IRInitArray(IRExpression array, ResolvedField dataField)
	{
		DataField = dataField;
		Operands = [array];
	}

	public ResolvedField DataField { get; }
	public IRExpression Array => Operands[0];
	public override IREffects Effects => IREffects.WritesMemory;
	public override bool RequiresSimpleOperand(int index) => true;
}

/// <summary>Runs the static constructor of a type unless it has already run.</summary>
public sealed class IREnsureStaticInit : IRStatement
{
	public IREnsureStaticInit(ResolvedType type)
	{
		Type = type;
	}

	public ResolvedType Type { get; }
	public override IREffects Effects => IREffects.All;
}

// ---- terminators ----

/// <summary>Ends a block and says where control goes next.</summary>
public abstract class IRTerminator : IRNode
{
	public virtual IEnumerable<IRBlock> Successors => [];

	public virtual void ReplaceSuccessor(IRBlock oldTarget, IRBlock newTarget)
	{
	}
}

public sealed class IRJump : IRTerminator
{
	public IRJump(IRBlock target)
	{
		Target = target;
	}

	public IRBlock Target { get; private set; }
	public override IEnumerable<IRBlock> Successors => [Target];

	public override void ReplaceSuccessor(IRBlock oldTarget, IRBlock newTarget)
	{
		if (Target == oldTarget) Target = newTarget;
	}

	protected override void Remap(IRCloneMap map) => Target = map.Map(Target);
}

/// <summary>Goes to <see cref="IfTrue"/> when the condition is non zero / non null, to <see cref="IfFalse"/> otherwise.</summary>
public sealed class IRBranch : IRTerminator
{
	public IRBranch(IRExpression condition, IRBlock ifTrue, IRBlock ifFalse)
	{
		Operands = [condition];
		IfTrue = ifTrue;
		IfFalse = ifFalse;
	}

	public IRExpression Condition => Operands[0];
	public IRBlock IfTrue { get; private set; }
	public IRBlock IfFalse { get; private set; }
	public override IEnumerable<IRBlock> Successors => [IfTrue, IfFalse];

	public override void ReplaceSuccessor(IRBlock oldTarget, IRBlock newTarget)
	{
		if (IfTrue == oldTarget) IfTrue = newTarget;
		if (IfFalse == oldTarget) IfFalse = newTarget;
	}

	protected override void Remap(IRCloneMap map)
	{
		IfTrue = map.Map(IfTrue);
		IfFalse = map.Map(IfFalse);
	}
}

/// <summary>Jump table: goes to Targets[value], or to <see cref="Default"/> when the value is out of range.</summary>
public sealed class IRSwitch : IRTerminator
{
	public IRSwitch(IRExpression value, IRBlock[] targets, IRBlock defaultTarget)
	{
		Operands = [value];
		Targets = targets;
		Default = defaultTarget;
	}

	public IRExpression Value => Operands[0];
	public IRBlock[] Targets { get; private set; }
	public IRBlock Default { get; private set; }
	public override IEnumerable<IRBlock> Successors => Targets.Append(Default);

	public override void ReplaceSuccessor(IRBlock oldTarget, IRBlock newTarget)
	{
		for (int i = 0; i != Targets.Length; ++i)
		{
			if (Targets[i] == oldTarget) Targets[i] = newTarget;
		}
		if (Default == oldTarget) Default = newTarget;
	}

	protected override void Remap(IRCloneMap map)
	{
		Targets = Array.ConvertAll(Targets, map.Map);
		Default = map.Map(Default);
	}
}

public sealed class IRReturn : IRTerminator
{
	public IRReturn(IRExpression? value)
	{
		if (value != null) Operands = [value];
	}

	public IRExpression? Value => Operands.Length != 0 ? Operands[0] : null;
}

public sealed class IRThrow : IRTerminator
{
	public IRThrow(IRExpression exception)
	{
		Operands = [exception];
	}

	public IRExpression Exception => Operands[0];
}

/// <summary>Throws the exception the enclosing catch handler caught again.</summary>
public sealed class IRRethrow : IRTerminator
{
	public IRRethrow(IRHandler handler)
	{
		Handler = handler;
	}

	public IRHandler Handler { get; }
}

/// <summary>
/// Leaves protected regions: finally handlers of every region exited on the way to the target run first.
/// </summary>
public sealed class IRLeave : IRTerminator
{
	public IRLeave(IRBlock target)
	{
		Target = target;
	}

	public IRBlock Target { get; private set; }
	public override IEnumerable<IRBlock> Successors => [Target];

	public override void ReplaceSuccessor(IRBlock oldTarget, IRBlock newTarget)
	{
		if (Target == oldTarget) Target = newTarget;
	}

	protected override void Remap(IRCloneMap map) => Target = map.Map(Target);
}

/// <summary>Ends a finally or fault handler: continues where the handler was entered from, or keeps unwinding.</summary>
public sealed class IREndFinally : IRTerminator
{
	public IREndFinally(IRHandler handler)
	{
		Handler = handler;
	}

	public IRHandler Handler { get; }
}

/// <summary>
/// Ends the filter of a catch handler: the handler takes the exception when the value is not zero, otherwise
/// the exception goes on to the handlers after this one.
/// </summary>
public sealed class IREndFilter : IRTerminator
{
	public IREndFilter(IRHandler handler, IRExpression value)
	{
		Handler = handler;
		Operands = [value];
	}

	public IRHandler Handler { get; }
	public IRExpression Value => Operands[0];
	public override IEnumerable<IRBlock> Successors => [Handler.Entry];
}
