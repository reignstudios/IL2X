using IL2X.Core.TypeSystem;

namespace IL2X.Core.IR;

/// <summary>What evaluating a node can observe or change, used to decide whether evaluation order may be changed.</summary>
[Flags]
public enum IREffects
{
	None = 0,
	ReadsMemory = 1,
	WritesMemory = 2,
	MayThrow = 4,
	All = ReadsMemory | WritesMemory | MayThrow
}

/// <summary>Base of everything in a method body: expressions, statements and terminators.</summary>
public abstract class IRNode
{
	private static readonly IRExpression[] noOperands = [];

	/// <summary>Sub expressions in the order IL evaluates them.</summary>
	public IRExpression[] Operands = noOperands;

	/// <summary>Effects of the node itself once its operands have been evaluated.</summary>
	public virtual IREffects Effects => IREffects.None;

	/// <summary>
	/// Effects of checks the node performs on its operands (null checks, table lookups).
	/// IL performs them after all operands are evaluated; emitted code may interleave them with operand
	/// evaluation, so operands that conflict with these effects must stay in their own statement.
	/// </summary>
	public virtual IREffects OperandCheckEffects => IREffects.None;

	/// <summary>
	/// The operand is evaluated more than once by emitted code (checks are macros in C),
	/// so only variables and constants may appear in that position.
	/// </summary>
	public virtual bool RequiresSimpleOperand(int index) => false;

	public IEnumerable<IRNode> SelfAndDescendants()
	{
		yield return this;
		foreach (var operand in Operands)
		{
			foreach (var node in operand.SelfAndDescendants()) yield return node;
		}
	}

	/// <summary>Deep copy of the node in which variables and blocks are replaced through the map.</summary>
	public IRNode Clone(IRCloneMap map)
	{
		var copy = (IRNode)MemberwiseClone();
		if (Operands.Length != 0)
		{
			var operands = new IRExpression[Operands.Length];
			for (int i = 0; i != operands.Length; ++i) operands[i] = (IRExpression)Operands[i].Clone(map);
			copy.Operands = operands;
		}
		copy.Remap(map);
		return copy;
	}

	/// <summary>Replaces variables and blocks through the map, in this node and in everything below it.</summary>
	public void Rewrite(IRCloneMap map)
	{
		foreach (var operand in Operands) operand.Rewrite(map);
		Remap(map);
	}

	/// <summary>Replaces the variables and blocks the node itself refers to. Arrays shared with the original are copied.</summary>
	protected virtual void Remap(IRCloneMap map)
	{
	}
}

/// <summary>Which variables and blocks stand in for others when code is copied (inlining) or rewritten.</summary>
public sealed class IRCloneMap
{
	public Dictionary<IRVariable, IRVariable> Variables { get; } = [];
	public Dictionary<IRBlock, IRBlock> Blocks { get; } = [];

	public IRVariable Map(IRVariable variable) => Variables.TryGetValue(variable, out var replacement) ? replacement : variable;
	public IRBlock Map(IRBlock block) => Blocks.TryGetValue(block, out var replacement) ? replacement : block;
}

public abstract class IRExpression : IRNode
{
	protected IRExpression(ResolvedType type)
	{
		Type = type;
	}

	/// <summary>Type of the value the expression produces.</summary>
	public ResolvedType Type { get; set; }

	/// <summary>A variable or constant: free of side effects and safe to evaluate any number of times.</summary>
	public virtual bool IsSimple => false;
}

// ---- constants ----

public sealed class IRConstInt : IRExpression
{
	public IRConstInt(long value, ResolvedType type) : base(type)
	{
		Value = value;
	}

	public long Value { get; }
	public override bool IsSimple => true;
}

public sealed class IRConstFloat : IRExpression
{
	public IRConstFloat(double value, ResolvedType type) : base(type)
	{
		Value = value;
	}

	public double Value { get; }
	public override bool IsSimple => true;
}

public sealed class IRConstNull : IRExpression
{
	public IRConstNull(ResolvedType type) : base(type) { }
	public override bool IsSimple => true;
}

public sealed class IRConstString : IRExpression
{
	public IRConstString(string value, ResolvedType type) : base(type)
	{
		Value = value;
	}

	public string Value { get; }
	public override bool IsSimple => true;
}

/// <summary>
/// A metadata token (ldtoken). Only field tokens consumed by array initialization are supported;
/// any token that survives lowering is reported as an error.
/// </summary>
public sealed class IRLoadToken : IRExpression
{
	public IRLoadToken(ResolvedType type, string description) : base(type)
	{
		Description = description;
	}

	public ResolvedField? Field { get; init; }

	/// <summary>
	/// The type a type token names, when it could be resolved. Tokens of types only exist while a method is
	/// lowered: 'typeof(A) == typeof(B)' is folded there, every other use is reported as unsupported.
	/// </summary>
	public ResolvedType? TokenType { get; init; }

	public string Description { get; }
	public override bool IsSimple => true;
}

// ---- variables ----

public sealed class IRVariableRef : IRExpression
{
	public IRVariableRef(IRVariable variable) : base(variable.Type)
	{
		Variable = variable;
	}

	public IRVariable Variable { get; private set; }
	public override bool IsSimple => true;
	public override IREffects Effects => Variable.IsAddressTaken ? IREffects.ReadsMemory : IREffects.None;
	protected override void Remap(IRCloneMap map) => Variable = map.Map(Variable);
}

public sealed class IRVariableAddress : IRExpression
{
	public IRVariableAddress(IRVariable variable, ResolvedType type) : base(type)
	{
		Variable = variable;
	}

	public IRVariable Variable { get; private set; }
	public override bool IsSimple => true;
	protected override void Remap(IRCloneMap map) => Variable = map.Map(Variable);
}

// ---- operators ----

public enum IRUnaryOp
{
	Negate,
	Not
}

public sealed class IRUnary : IRExpression
{
	public IRUnary(IRUnaryOp op, IRExpression operand) : base(operand.Type.StackType)
	{
		Op = op;
		Operands = [operand];
	}

	public IRUnaryOp Op { get; }
	public IRExpression Operand => Operands[0];
}

public enum IRBinaryOp
{
	Add,
	Subtract,
	Multiply,
	Divide,
	DivideUnsigned,
	Remainder,
	RemainderUnsigned,
	And,
	Or,
	Xor,
	ShiftLeft,
	ShiftRight,
	ShiftRightUnsigned,

	// throw OverflowException when the result does not fit the type (add.ovf, ...)
	AddChecked,
	AddCheckedUnsigned,
	SubtractChecked,
	SubtractCheckedUnsigned,
	MultiplyChecked,
	MultiplyCheckedUnsigned
}

public sealed class IRBinary : IRExpression
{
	public IRBinary(IRBinaryOp op, IRExpression left, IRExpression right, ResolvedType type) : base(type)
	{
		Op = op;
		Operands = [left, right];
	}

	public IRBinaryOp Op { get; }
	public IRExpression Left => Operands[0];
	public IRExpression Right => Operands[1];

	public bool IsDivision => Op is IRBinaryOp.Divide or IRBinaryOp.DivideUnsigned or IRBinaryOp.Remainder or IRBinaryOp.RemainderUnsigned;
	public bool IsChecked => Op >= IRBinaryOp.AddChecked;

	// integer division throws on a zero divisor and on overflow
	public override IREffects Effects => IsChecked || (IsDivision && !Type.IsFloatingPoint) ? IREffects.MayThrow : IREffects.None;
}

public enum IRCompareOp
{
	Equal,
	NotEqual,
	Less,
	LessOrEqual,
	Greater,
	GreaterOrEqual
}

/// <summary>Comparison producing 1 or 0.</summary>
public sealed class IRCompare : IRExpression
{
	public IRCompare(IRCompareOp op, IRExpression left, IRExpression right, bool unsigned, ResolvedType int32) : base(int32)
	{
		Op = op;
		Unsigned = unsigned;
		Operands = [left, right];
	}

	public IRCompareOp Op { get; }

	/// <summary>Integers compare as unsigned; floating point comparisons are also true when an operand is NaN.</summary>
	public bool Unsigned { get; }

	public IRExpression Left => Operands[0];
	public IRExpression Right => Operands[1];
}

/// <summary>Numeric conversion to a primitive type (conv.*).</summary>
public sealed class IRConvert : IRExpression
{
	public IRConvert(IRExpression operand, ResolvedType targetType, bool sourceUnsigned) : base(targetType)
	{
		SourceUnsigned = sourceUnsigned;
		Operands = [operand];
	}

	/// <summary>Treat an integer operand as unsigned (conv.r.un, conv.ovf.*.un).</summary>
	public bool SourceUnsigned { get; }

	/// <summary>Throw OverflowException when the value does not fit the target type (conv.ovf.*).</summary>
	public bool Checked { get; init; }

	public IRExpression Operand => Operands[0];
	public override IREffects Effects => Checked ? IREffects.MayThrow : IREffects.None;
}

// ---- fields ----

public sealed class IRLoadField : IRExpression
{
	public IRLoadField(IRExpression target, ResolvedField field) : base(field.FieldType)
	{
		Field = field;
		Operands = [target];
		NullCheck = target.Type.IsObjectReference;
	}

	public ResolvedField Field { get; }

	/// <summary>Object reference, address of a value, or a value type value.</summary>
	public IRExpression Target => Operands[0];

	public bool NullCheck { get; set; }

	public override IREffects Effects => IREffects.ReadsMemory | (NullCheck ? IREffects.MayThrow : IREffects.None);
	public override bool RequiresSimpleOperand(int index) => NullCheck;
}

public sealed class IRFieldAddress : IRExpression
{
	public IRFieldAddress(IRExpression target, ResolvedField field, ResolvedType type) : base(type)
	{
		Field = field;
		Operands = [target];
		NullCheck = target.Type.IsObjectReference;
	}

	public ResolvedField Field { get; }
	public IRExpression Target => Operands[0];
	public bool NullCheck { get; set; }

	public override IREffects Effects => NullCheck ? IREffects.MayThrow : IREffects.None;
	public override bool RequiresSimpleOperand(int index) => NullCheck;
}

public sealed class IRLoadStaticField : IRExpression
{
	public IRLoadStaticField(ResolvedField field) : base(field.FieldType)
	{
		Field = field;
	}

	public ResolvedField Field { get; }
	public override IREffects Effects => IREffects.ReadsMemory;
}

public sealed class IRStaticFieldAddress : IRExpression
{
	public IRStaticFieldAddress(ResolvedField field, ResolvedType type) : base(type)
	{
		Field = field;
	}

	public ResolvedField Field { get; }
	public override bool IsSimple => true;
}

// ---- arrays ----

public sealed class IRLoadElement : IRExpression
{
	public IRLoadElement(IRExpression array, IRExpression index, ResolvedType elementType) : base(elementType)
	{
		Operands = [array, index];
	}

	public IRExpression Array => Operands[0];
	public IRExpression Index => Operands[1];
	public bool NullCheck { get; set; } = true;
	public bool BoundsCheck { get; set; } = true;

	public override IREffects Effects => IREffects.ReadsMemory | (NullCheck || BoundsCheck ? IREffects.MayThrow : IREffects.None);
	public override bool RequiresSimpleOperand(int index) => true;
}

public sealed class IRElementAddress : IRExpression
{
	public IRElementAddress(IRExpression array, IRExpression index, ResolvedType elementType, ResolvedType type) : base(type)
	{
		ElementType = elementType;
		Operands = [array, index];
	}

	public ResolvedType ElementType { get; }
	public IRExpression Array => Operands[0];
	public IRExpression Index => Operands[1];
	public bool NullCheck { get; set; } = true;
	public bool BoundsCheck { get; set; } = true;

	public override IREffects Effects => NullCheck || BoundsCheck ? IREffects.MayThrow : IREffects.None;
	public override bool RequiresSimpleOperand(int index) => true;
}

public sealed class IRArrayLength : IRExpression
{
	public IRArrayLength(IRExpression array, ResolvedType int32) : base(int32)
	{
		Operands = [array];
	}

	public IRExpression Array => Operands[0];
	public bool NullCheck { get; set; } = true;

	// the length of an array never changes, so this does not count as a memory read
	public override IREffects Effects => NullCheck ? IREffects.MayThrow : IREffects.None;
	public override bool RequiresSimpleOperand(int index) => NullCheck;
}

public sealed class IRNewArray : IRExpression
{
	public IRNewArray(ResolvedType arrayType, IRExpression length) : base(arrayType)
	{
		Operands = [length];
	}

	public IRExpression Length => Operands[0];
	public override IREffects Effects => IREffects.WritesMemory | IREffects.MayThrow;
}

// ---- memory ----

/// <summary>Reads a value of <see cref="IRExpression.Type"/> through an address.</summary>
public sealed class IRLoadIndirect : IRExpression
{
	public IRLoadIndirect(IRExpression address, ResolvedType type) : base(type)
	{
		Operands = [address];
	}

	public IRExpression Address => Operands[0];
	public override IREffects Effects => IREffects.ReadsMemory;
}

public sealed class IRSizeOf : IRExpression
{
	public IRSizeOf(ResolvedType measuredType, ResolvedType int32) : base(int32)
	{
		MeasuredType = measuredType;
	}

	public ResolvedType MeasuredType { get; }
}

// ---- calls ----

public enum IRCallKind
{
	/// <summary>The method is called directly.</summary>
	Direct,

	/// <summary>Dispatched through the virtual table of the receiver.</summary>
	Virtual,

	/// <summary>Dispatched through the interface map of the receiver.</summary>
	Interface,

	/// <summary>
	/// A generic virtual method (of a class or an interface). Tables cannot hold a slot per instantiation, so the
	/// call goes through a dispatcher that compares the type of the receiver with every type that can reach it.
	/// </summary>
	GenericVirtual
}

public sealed class IRCall : IRExpression
{
	public IRCall(ResolvedMethod method, IRExpression[] arguments, IRCallKind kind) : base(method.ReturnType)
	{
		Method = method;
		Kind = kind;
		Operands = arguments;
	}

	public ResolvedMethod Method { get; set; }
	public IRCallKind Kind { get; set; }

	/// <summary>Throw NullReferenceException when the receiver is null (callvirt).</summary>
	public bool NullCheck { get; set; }

	private bool InspectsReceiver => NullCheck || Kind != IRCallKind.Direct;

	public override IREffects Effects => IREffects.All;
	public override IREffects OperandCheckEffects => InspectsReceiver ? IREffects.ReadsMemory | IREffects.MayThrow : IREffects.None;
	public override bool RequiresSimpleOperand(int index) => index == 0 && InspectsReceiver;
}

/// <summary>How the arguments of a call through a function pointer are passed.</summary>
public enum IRCallingConvention
{
	/// <summary>The convention of generated code (the default of the C compiler).</summary>
	Managed,

	/// <summary>The default convention of the platform for native code.</summary>
	Unmanaged,
	Cdecl,
	StdCall,
	ThisCall,
	FastCall
}

/// <summary>Call through a function pointer (calli). The signature comes with the call site.</summary>
public sealed class IRCallIndirect : IRExpression
{
	public IRCallIndirect(IRExpression function, IRExpression[] arguments, ResolvedType returnType, IReadOnlyList<ResolvedType> parameterTypes, IRCallingConvention convention)
		: base(returnType)
	{
		ParameterTypes = parameterTypes;
		Convention = convention;
		Operands = [.. arguments, function];
	}

	public IReadOnlyList<ResolvedType> ParameterTypes { get; }
	public IRCallingConvention Convention { get; }

	/// <summary>
	/// The function is native code, and the thread leaves compiled code for the time of the call as it does
	/// in .NET: a garbage collection does not wait for the function to return (il2x_gc_native_enter and
	/// il2x_gc_native_leave of il2x_gc.h). Set for calls with an unmanaged calling convention that do not
	/// say SuppressGCTransition. Such a call is always the whole value of an assignment to a temp or of an
	/// evaluation, which is where the emitter puts the two calls around it.
	/// </summary>
	public bool GcTransition { get; init; }

	/// <summary>The function pointer: the last operand, as IL evaluates it after the arguments.</summary>
	public IRExpression Function => Operands[^1];

	public override IREffects Effects => IREffects.All;
}

/// <summary>
/// Memory on the stack of the method that lives until the method returns (localloc, 'stackalloc').
/// Only ever the value of an assignment: C compilers do not allow the allocation in the middle of an expression.
/// </summary>
public sealed class IRLocalAlloc : IRExpression
{
	public IRLocalAlloc(IRExpression size, ResolvedType type, bool zeroed) : base(type)
	{
		Zeroed = zeroed;
		Operands = [size];
	}

	public IRExpression Size => Operands[0];

	/// <summary>The method asked for zeroed locals, which includes this memory.</summary>
	public bool Zeroed { get; }

	public override IREffects Effects => IREffects.All;
	public override bool RequiresSimpleOperand(int index) => true;
}

/// <summary>The System.Type object of a type (typeof).</summary>
public sealed class IRTypeObject : IRExpression
{
	public IRTypeObject(ResolvedType described, ResolvedType type) : base(type)
	{
		Described = described;
	}

	public ResolvedType Described { get; }
	/* May allocate (first use) — WritesMemory so ExpressionFolding will not nest it beside other effectful operands. */
	public override IREffects Effects => IREffects.WritesMemory | IREffects.MayThrow;
}

/// <summary>Allocates a zeroed instance of a class; the constructor is called separately.</summary>
public sealed class IRAllocateObject : IRExpression
{
	public IRAllocateObject(ResolvedType type) : base(type) { }
	/* WritesMemory: must not fold into a multi-operand C expression beside another allocating operand. */
	public override IREffects Effects => IREffects.WritesMemory | IREffects.MayThrow;
}

/// <summary>Address of a method (ldftn).</summary>
public sealed class IRFunctionPointer : IRExpression
{
	public IRFunctionPointer(ResolvedMethod method, ResolvedType type) : base(type)
	{
		Method = method;
	}

	public ResolvedMethod Method { get; }

	/// <summary>
	/// The method is an instance method of a value type and the pointer is for a delegate, which calls it with the
	/// boxed value as receiver: the pointer is that of a thunk that passes the address of the value in the box.
	/// </summary>
	public bool Unboxing { get; init; }

	public override bool IsSimple => true;
}

/// <summary>Address of the method a virtual call on the object would run (ldvirtftn).</summary>
public sealed class IRVirtualFunctionPointer : IRExpression
{
	public IRVirtualFunctionPointer(IRExpression target, ResolvedMethod method, ResolvedType type) : base(type)
	{
		Method = method;
		Operands = [target];
	}

	public ResolvedMethod Method { get; }
	public IRExpression Target => Operands[0];

	public override IREffects Effects => IREffects.ReadsMemory | IREffects.MayThrow;
	public override bool RequiresSimpleOperand(int index) => true;
}

// ---- type checks and boxing ----

/// <summary>Checked reference conversion: throws InvalidCastException when the object is not of the type; null passes.</summary>
public sealed class IRCastClass : IRExpression
{
	public IRCastClass(IRExpression value, ResolvedType targetType) : base(targetType)
	{
		TargetType = targetType;
		Operands = [value];
	}

	public ResolvedType TargetType { get; }
	public IRExpression Value => Operands[0];
	public override IREffects Effects => IREffects.MayThrow;
}

/// <summary>Type test: produces the object when it is of the type, null otherwise.</summary>
public sealed class IRIsInstance : IRExpression
{
	public IRIsInstance(IRExpression value, ResolvedType targetType, ResolvedType resultType) : base(resultType)
	{
		TargetType = targetType;
		Operands = [value];
	}

	/// <summary>Type tested for; a value type tests for its boxed form.</summary>
	public ResolvedType TargetType { get; }

	public IRExpression Value => Operands[0];
}

public sealed class IRBox : IRExpression
{
	public IRBox(IRExpression value, ResolvedType valueType, ResolvedType objectType) : base(objectType)
	{
		ValueType = valueType;
		Operands = [value];
	}

	public ResolvedType ValueType { get; }
	public IRExpression Value => Operands[0];
	public override IREffects Effects => IREffects.MayThrow;
}

/// <summary>Address of the value inside a boxed object; throws when the object is null or of another type.</summary>
public sealed class IRUnbox : IRExpression
{
	public IRUnbox(IRExpression value, ResolvedType valueType, ResolvedType type) : base(type)
	{
		ValueType = valueType;
		Operands = [value];
	}

	public ResolvedType ValueType { get; }
	public IRExpression Value => Operands[0];
	public override IREffects Effects => IREffects.MayThrow;
}

// ---- exceptions ----

/// <summary>The exception object a catch handler was entered with.</summary>
public sealed class IRCaughtException : IRExpression
{
	public IRCaughtException(IRHandler handler, ResolvedType type) : base(type)
	{
		Handler = handler;
	}

	public IRHandler Handler { get; }
	public override IREffects Effects => IREffects.ReadsMemory;
}
