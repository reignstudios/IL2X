using IL2X.Core.TypeSystem;

namespace IL2X.Core.IR;

public enum IRVariableKind
{
	/// <summary>Method argument; index 0 is 'this' for instance methods.</summary>
	Parameter,

	/// <summary>Local declared by the method.</summary>
	Local,

	/// <summary>Holds one evaluation stack value. Assigned exactly once and only used inside the block that assigns it.</summary>
	Temp,

	/// <summary>
	/// Carries a value from one block to another: evaluation stack values at block boundaries, and the
	/// parameters, locals and result of inlined calls. Always assigned before it is read on the way from
	/// the method entry or from the entry of an exception handler, so it never has to survive unwinding.
	/// </summary>
	StackSlot
}

public sealed class IRVariable
{
	public IRVariable(IRVariableKind kind, int index, ResolvedType type, string? name = null)
	{
		Kind = kind;
		Index = index;
		Type = type;
		Name = name;
	}

	public IRVariableKind Kind { get; }
	public int Index { get; }
	public ResolvedType Type { get; }

	/// <summary>Source name when debug information is available.</summary>
	public string? Name { get; }

	/// <summary>The address of the variable is taken, so it can change through pointers.</summary>
	public bool IsAddressTaken { get; set; }

	/// <summary>
	/// Cecil <c>pinned</c> local from a C# <c>fixed</c> statement. The object (or byref into an object)
	/// must stay rooted from each store until the next store — typically a null/zero write at the end of
	/// the fixed block — even when the local is never read again. A raw <c>char*</c>/<c>byte*</c> derived
	/// from it is not a managed reference the collector can follow.
	/// </summary>
	public bool IsPinned { get; set; }

	public override string ToString() => Kind switch
	{
		IRVariableKind.Parameter => "arg" + Index,
		IRVariableKind.Local => "loc" + Index,
		IRVariableKind.Temp => "t" + Index,
		_ => "s" + Index
	};
}

/// <summary>
/// A straight line sequence of statements ending in exactly one terminator.
/// Control flow is expressed only through terminators that name their target blocks (jump points),
/// which maps onto goto in C and onto a dispatch loop in targets without goto.
/// </summary>
public sealed class IRBlock
{
	public IRBlock(int id, int ilOffset)
	{
		Id = id;
		ILOffset = ilOffset;
	}

	public int Id { get; }

	/// <summary>IL offset the block starts at; -1 for blocks created by the optimizer.</summary>
	public int ILOffset { get; }

	public List<IRStatement> Statements { get; } = [];
	public IRTerminator Terminator { get; set; } = null!;

	/// <summary>Innermost protected region containing the block, or null.</summary>
	public IRProtectedRegion? Region { get; internal set; }

	/// <summary>The handler of <see cref="Region"/> the block belongs to; null when it is in the protected (try) part.</summary>
	public IRHandler? Handler { get; internal set; }

	public override string ToString() => "B" + Id;
}

public enum IRRegionKind
{
	/// <summary>try with one or more catch handlers.</summary>
	Catch,

	/// <summary>try/finally: the handler runs on every exit.</summary>
	Finally,

	/// <summary>try/fault: the handler runs only when an exception leaves the try part.</summary>
	Fault
}

/// <summary>A try block together with its handlers.</summary>
public sealed class IRProtectedRegion
{
	public IRProtectedRegion(int id, IRRegionKind kind, int tryStart, int tryEnd)
	{
		Id = id;
		Kind = kind;
		TryStart = tryStart;
		TryEnd = tryEnd;
	}

	public int Id { get; }
	public IRRegionKind Kind { get; }

	/// <summary>IL offset range [TryStart, TryEnd) of the protected part.</summary>
	public int TryStart { get; }
	public int TryEnd { get; }

	/// <summary>First block of the protected part; the only block control may enter the region through.</summary>
	public IRBlock TryEntry { get; internal set; } = null!;

	public List<IRHandler> Handlers { get; } = [];

	/// <summary>Enclosing region, or null.</summary>
	public IRProtectedRegion? Parent { get; internal set; }

	/// <summary>The handler of <see cref="Parent"/> this region is nested in; null when nested in its protected part.</summary>
	public IRHandler? ParentHandler { get; internal set; }

	public bool ContainsInTry(int ilOffset) => ilOffset >= TryStart && ilOffset < TryEnd;
}

public sealed class IRHandler
{
	public IRHandler(IRProtectedRegion region, ResolvedType? catchType, int start, int end)
	{
		Region = region;
		CatchType = catchType;
		Start = start;
		End = end;
	}

	public IRProtectedRegion Region { get; }

	/// <summary>Exception type handled; null for finally and fault handlers.</summary>
	public ResolvedType? CatchType { get; }

	/// <summary>IL offset range [Start, End) of the handler.</summary>
	public int Start { get; }
	public int End { get; }

	public IRBlock Entry { get; internal set; } = null!;

	/// <summary>
	/// First block of the filter of a handler with one (catch ... when): the code that decides, with the
	/// exception at hand, whether the handler takes it. It ends with <see cref="IREndFilter"/>. The filter is
	/// part of the handler: its blocks come before <see cref="Entry"/> in the range of the handler, and the
	/// catch type of such a handler is System.Object.
	///
	/// When a filter runs is up to the target. In .NET the filters of all handlers on the stack run before
	/// anything is unwound, so a filter runs before the finally blocks between the throw and the handler, and
	/// the LLVM target does the same. The C target unwinds the stack handler by handler, and a filter runs
	/// when the exception arrives at its try block: after those finally blocks (a deviation, see SPEC.md).
	/// </summary>
	public IRBlock? Filter { get; internal set; }

	public bool Contains(int ilOffset) => ilOffset >= Start && ilOffset < End;
}

/// <summary>
/// The body of a method lowered from stack based IL into typed statements over variables.
/// This is what the IL optimizer transforms and what emitters translate.
/// </summary>
public sealed class IRMethod
{
	public IRMethod(ResolvedMethod method)
	{
		Method = method;
	}

	public ResolvedMethod Method { get; }

	/// <summary>Arguments including 'this'.</summary>
	public List<IRVariable> Parameters { get; } = [];

	public List<IRVariable> Locals { get; } = [];
	public List<IRVariable> Temps { get; } = [];
	public List<IRVariable> StackSlots { get; } = [];

	/// <summary>Blocks in layout order; the first one is the entry.</summary>
	public List<IRBlock> Blocks { get; } = [];

	public List<IRProtectedRegion> Regions { get; } = [];

	/// <summary>The method asked for its locals to be zeroed (.locals init).</summary>
	public bool InitLocals { get; set; }

	/// <summary>The method allocates memory on its stack (localloc) that lives until it returns, so it cannot be inlined.</summary>
	public bool HasLocalAlloc { get; set; }

	public IRVariable NewTemp(ResolvedType type)
	{
		var temp = new IRVariable(IRVariableKind.Temp, Temps.Count, type);
		Temps.Add(temp);
		return temp;
	}

	public IRVariable NewStackSlot(ResolvedType type)
	{
		var slot = new IRVariable(IRVariableKind.StackSlot, StackSlots.Count, type);
		StackSlots.Add(slot);
		return slot;
	}

	/// <summary>
	/// Creates a block that belongs to the same part of the same protected region as <paramref name="sibling"/>.
	/// The caller inserts it into <see cref="Blocks"/>.
	/// </summary>
	public IRBlock NewBlock(IRBlock sibling)
	{
		if (nextBlockId < 0)
		{
			nextBlockId = 0;
			foreach (var existing in Blocks) nextBlockId = Math.Max(nextBlockId, existing.Id + 1);
		}
		return new IRBlock(nextBlockId++, -1) { Region = sibling.Region, Handler = sibling.Handler };
	}

	// ids of the blocks created by lowering are known once the first block is added afterwards
	private int nextBlockId = -1;

	/// <summary>Every node of the method: statements, terminators and all nested expressions.</summary>
	public IEnumerable<IRNode> AllNodes()
	{
		foreach (var block in Blocks)
		{
			foreach (var statement in block.Statements)
			{
				foreach (var node in statement.SelfAndDescendants()) yield return node;
			}
			foreach (var node in block.Terminator.SelfAndDescendants()) yield return node;
		}
	}
}
