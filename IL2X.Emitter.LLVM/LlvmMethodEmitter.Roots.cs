using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Precise roots (<c>--gc-roots precise</c>): the function of a method tells the collector which references it
/// holds, and the collector does not read its stack. Without the option nothing of this file writes a line.
///
/// A function that holds a reference while a collection can start has a frame (il2x_gc_frame of the
/// runtime), linked into the list of the thread while the function runs. The frame names
///  * slots: one for every variable with a reference or a managed address that is in use while something is
///    called a collection can start in. The slot is the variable: its name is an address in the array of
///    slots in place of an alloca, and every read and write of the variable is one of the slot.
///  * typed roots: the variables and temporaries of struct types with references that are in use at such a
///    call, where they lie, with the offsets of their references.
/// Every other variable is plain memory (an alloca), which LLVM keeps in registers: nothing can collect
/// while it is in use. <see cref="ChooseRoots"/> has the rules.
///
/// A collection can start in everything that is called and is not on the list of <see cref="NeverCollects"/>,
/// except in a method of the program no collection can start in (<see cref="LlvmEmitState.NeverCollect"/>):
/// one that calls only such methods by name. That is known when every method is written, so the functions
/// are put together at the end (<see cref="LlvmEmitState.DeferredFunctions"/>), and what belongs to the frame
/// alone is written behind a marker and kept or dropped then (<see cref="CodeOf"/>). A function with nothing
/// to name has no frame; the function of a method with handlers always has one, since a catch sets the list
/// of frames back to it.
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
/// began: behind a statement that called something that is no method of the program, before a method of
/// the program is called by name, and before they return. Every function written here leaves the list as it
/// found it, so a call of one by name needs no cut behind it; a function without a frame remembers where
/// the list was in a variable. On the way to a throw that leaves the method nothing is cut: the function
/// that catches the exception does it.
///
/// Threads: a thread stops for a collection of another thread only where its frames are complete. In a
/// program with threads the question of a loop whether a collection waits is a call a collection can start
/// in, so a method with a loop keeps what it uses across the question in its frame. The call that takes a
/// frame out of the list stops too, with the frame still in the list: the value the function returns is
/// written into a slot of that frame first (<see cref="KeepReturned"/>). A thread in native code counts as
/// stopped, and its frames are read meanwhile: nothing is written into a frame between the two calls that
/// bracket native code. A function native code calls has no frame (see <see cref="ChooseRoots"/>).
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

	/// <summary>
	/// Precise roots: what the frame of the function of the method names is decided when the whole program
	/// has been written (<see cref="ChooseRoots"/>): only then is it known which of the methods it calls can
	/// reach a collection.
	/// </summary>
	private bool selective;

	/// <summary>
	/// The method has handlers. Its function always has a frame (a catch sets the list of frames back to it),
	/// and the functions of its handlers and filters have frames of their own.
	/// </summary>
	private bool hasRegions;

	/// <summary>What one statement calls that a collection could start in.</summary>
	private sealed class CallRecord
	{
		/// <summary>Something that is no method of the program called by name: the runtime, native code, a call through a table or a pointer.</summary>
		public bool Collects;

		/// <summary>The methods of the program it calls by name: whether a collection can start in one is known at the end.</summary>
		public List<string>? Methods;

		public bool Any => Collects || Methods != null;
	}

	private CallRecord calls = new();

	/// <summary>What is called before the first statement, if anything is.</summary>
	private CallRecord? entryCalls;
	private readonly Dictionary<IRStatement, CallRecord> statementCalls = [];
	private readonly Dictionary<IRBlock, CallRecord> terminatorCalls = [];

	/// <summary>The variables of the method that would be slots of its frame, with the names its code uses for them.</summary>
	private readonly List<(string Name, IRVariable Variable)> slotCandidates = [];

	/// <summary>The memory of the method that holds structs with references: of a variable, or a temporary of a statement.</summary>
	private readonly List<(string Memory, ResolvedType Type, IRVariable? Variable)> typedCandidates = [];
	private readonly Dictionary<string, CallRecord> temporaryCalls = new(StringComparer.Ordinal);

	/// <summary>The slots statements share, and the statements that wrote a value in flight into one.</summary>
	private readonly List<string> scratchSlots = [];
	private readonly List<CallRecord> scratchCalls = [];

	/// <summary>The slots of the function of the method that its frame does not name: plain memory.</summary>
	private readonly List<string> plainSlots = [];

	/// <summary>The method of the program the call being written names, when it is one the emitter writes.</summary>
	private ResolvedMethod? namedCallee;

	/// <summary>
	/// The block being written ends in a throw, in a method without handlers: once it is entered, nothing of
	/// the method runs but the rest of the block, and the exception leaves the method.
	/// </summary>
	private IRBlock? leavingBlock;
	private bool leavingNoted;

	/// <summary>The method calls something, whatever it is, that is not on the list of <see cref="NeverCollects"/>.</summary>
	private bool callsAnything;

	private LlvmEmitState.RootSummaryOf summary = null!;

	// What can reach the variables of the method that liveness does not follow (their address was taken, or
	// they are pinned), see FindAddresses.
	private bool hasUntracked, addressesPassed, addressesKept;
	private readonly HashSet<IRVariable> addressHolders = [];
	private readonly HashSet<IRVariable> numberHolders = [];

	/// <summary>
	/// The function has a frame: every function of a method with handlers, and the function of any other
	/// method when the frame has something to name.
	/// </summary>
	private bool HasFrame(Part function) => !selective || function != root || hasRegions || function.RootSlots.Count != 0 || function.TypedRoots.Count != 0;

	private static bool IsUntracked(IRVariable variable) => !IsTracked(variable) && (IsRootValue(variable.Type) || IsRootStruct(variable.Type));

	/// <summary>
	/// Where the addresses of the variables go that liveness does not follow. An address that is only used to
	/// read and write the variable where it is taken, or through a variable of the method that holds nothing
	/// else, stays in the method: no callee can reach the variable. An address that is an argument of a call
	/// is passed on (<see cref="addressesPassed"/>): the callee and what it calls can use the variable. Any
	/// other use (it is stored, converted to a number, returned), and the address of a pinned object that
	/// leaves the method as a number: <see cref="addressesKept"/>, anything the method calls can use it.
	/// </summary>
	private void FindAddresses()
	{
		foreach (var list in new[] { body.Parameters, body.Locals, body.Temps, body.StackSlots })
		{
			foreach (var variable in list)
			{
				if (IsUntracked(variable)) hasUntracked = true;
			}
		}
		if (!hasUntracked) return;

		bool changed;

		// The address of a pinned object as a number: read from the pinned variable, computed with, and held
		// in variables that are numbers. It stays in the method when it is only used to compute, to compare,
		// and to read and write memory, and ends in a variable liveness follows (a managed address again) or
		// in a number of the method. Anything else can keep it: it is an argument, or it is stored.
		bool IsNumber(IRNode node) => node is IRVariableRef reference && ((reference.Variable.IsPinned && IsUntracked(reference.Variable)) || numberHolders.Contains(reference.Variable));

		void Follow(IRNode statement)
		{
			bool any = false, plain = true;
			foreach (var node in statement.SelfAndDescendants())
			{
				if (node == statement) continue;
				if (IsNumber(node)) any = true;
				if (node is IRVariableAddress { Variable: var taken } && numberHolders.Contains(taken)) addressesKept = true;
				if (node is not (IRVariableRef or IRVariableAddress or IRConstInt or IRConstNull or IRConstFloat or IRBinary or IRUnary or IRConvert or IRCompare
					or IRLoadIndirect or IRLoadField or IRFieldAddress or IRSizeOf)) plain = false;
			}
			if (!any) return;

			switch (statement)
			{
				case IRAssign assign when plain:
					if (!IsTheNumber(assign.Value) || IsTracked(assign.Target) || assign.Target.IsPinned) break;
					if (IsRootValue(assign.Target.Type) || IsRootStruct(assign.Target.Type) || assign.Target.IsAddressTaken) addressesKept = true;
					else if (numberHolders.Add(assign.Target)) changed = true;
					break;
				case IRStoreIndirect or IRStoreField when plain && !IsTheNumber(statement.Operands[1]):
				case IRReturn when plain && !statement.Operands.Any(IsTheNumber):
				case IRInitObject or IRNullCheck or IRBranch or IRSwitch or IRThrow when plain:
					break;
				default:
					addressesKept = true;
					break;
			}
		}

		// the value is the address or computed from it; what is read through it or compared with it is not
		bool IsTheNumber(IRExpression value) => value switch
		{
			IRVariableRef => IsNumber(value),
			IRBinary or IRUnary or IRConvert or IRFieldAddress => value.Operands.Any(IsTheNumber),
			_ => false,
		};

		bool IsAddress(IRExpression expression) => expression switch
		{
			IRVariableAddress address => IsUntracked(address.Variable),
			IRVariableRef reference => addressHolders.Contains(reference.Variable),
			IRFieldAddress field => IsAddress(field.Operands[0]),
			_ => false,
		};

		void Visit(IRNode node)
		{
			for (int i = 0; i != node.Operands.Length; ++i)
			{
				var operand = node.Operands[i];
				if (IsAddress(operand))
				{
					switch (node)
					{
						case IRLoadField or IRFieldAddress or IRLoadIndirect or IRInitObject or IRNullCheck or IRStoreField or IRStoreIndirect when i == 0:
							break;
						case IRAssign assign when IsTracked(assign.Target) && assign.Target.Type.Kind == ResolvedTypeKind.ByRef:
							if (addressHolders.Add(assign.Target)) changed = true;
							break;
						case IRCall:
							addressesPassed = true;
							break;
						default:
							addressesKept = true;
							break;
					}
				}
				Visit(operand);
			}
		}

		do
		{
			changed = false;
			foreach (var block in body.Blocks)
			{
				foreach (var statement in block.Statements)
				{
					Visit(statement);
					Follow(statement);
				}
				Visit(block.Terminator);
				Follow(block.Terminator);
			}
		}
		while (changed);
	}

	/// <summary>The statement is in a block that ends in a throw, and nothing from it on uses a variable liveness does not follow.</summary>
	private bool IsLastUse(IRBlock block, int from)
	{
		if (hasRegions || block.Terminator is not IRThrow) return false;
		for (int i = Math.Max(from, 0); i < block.Statements.Count; ++i)
		{
			if (UsesUntracked(block.Statements[i])) return false;
		}
		return !UsesUntracked(block.Terminator);
	}

	/// <summary>The statement uses something an address can be in: the address of a variable, or a variable that is no reference and no plain number.</summary>
	private static bool UsesAnAddress(IRNode node)
	{
		foreach (var descendant in node.SelfAndDescendants())
		{
			if (descendant is IRVariableAddress) return true;
			if (descendant is IRVariableRef { Variable.Type: var type } && !type.IsObjectReference
				&& type.Kind is not (ResolvedTypeKind.Boolean or ResolvedTypeKind.Char or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte or ResolvedTypeKind.Int16
					or ResolvedTypeKind.UInt16 or ResolvedTypeKind.Int32 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.UInt64
					or ResolvedTypeKind.Single or ResolvedTypeKind.Double or ResolvedTypeKind.Enum)) return true;
		}
		return false;
	}

	/// <summary>The statement uses a variable liveness does not follow: by its name, through a variable that holds its address, or through a number that is the address of a pinned object.</summary>
	private bool UsesUntracked(IRNode node)
	{
		foreach (var descendant in node.SelfAndDescendants())
		{
			if (descendant is IRVariableAddress address && IsUntracked(address.Variable)) return true;
			if (descendant is IRVariableRef reference
				&& (addressHolders.Contains(reference.Variable) || numberHolders.Contains(reference.Variable) || IsUntracked(reference.Variable))) return true;
		}
		return false;
	}

	/// <summary>
	/// Decides what the frame of the function of the method names, once it is known which methods can reach
	/// a collection (<see cref="LlvmEmitState.NeverCollect"/>). A statement collects when it calls something
	/// that can.
	///  * A variable liveness follows is in the frame when it is in use at a statement that collects: read
	///    by the statement, or read later without being assigned by it. In a method with handlers, also when
	///    a handler or filter reads it: an exception can leave any statement of a protected block, a
	///    collection can start while the exception is made, and the handler runs afterwards.
	///  * A variable liveness does not follow, in a method with handlers: always when the method has a catch
	///    (it goes on afterwards) or a finally or fault handler uses such a variable; if not, as without handlers.
	///  * A variable whose address stays in the method is in the frame when a statement collects after which
	///    the variable can still be read.
	///  * A variable whose address is passed to callees is in the frame when any statement collects, or the
	///    method calls one that can pass the address on to a method that never returns.
	///  * A variable whose address is kept in other ways, or that is pinned, is in the frame when the method
	///    calls anything.
	///  * A temporary and the slots statements share, when their statement collects.
	/// Everything else is plain memory, which LLVM keeps in registers.
	/// </summary>
	private void ChooseRoots()
	{
		if (!selective) return;

		var never = state.NeverCollect;
		var strict = state.NeverCollectOrPass;
		bool Collects(CallRecord record) => record.Collects || (record.Methods != null && record.Methods.Any(method => !never.Contains(method)));

		// what was called outside every statement is taken as called in all of them
		bool everywhere = Collects(calls) || (entryCalls != null && Collects(entryCalls));
		var statements = new HashSet<IRStatement>();
		var terminators = new HashSet<IRBlock>();
		foreach (var (statement, record) in statementCalls)
		{
			if (Collects(record)) statements.Add(statement);
		}
		foreach (var (block, record) in terminatorCalls)
		{
			if (Collects(record)) terminators.Add(block);
		}
		bool anywhere = everywhere || statements.Count != 0 || terminators.Count != 0;

		// an exception can leave any statement of a protected block, a collection can start while it is made,
		// and the handlers read their variables afterwards
		var crossing = liveness!.InUseAt(statements, terminators, hasRegions);

		// Variables liveness does not follow, in a method with handlers: after a catch the method goes on, with
		// all of them. Finally and fault handlers are all that runs of the method after an exception, so there
		// it is a question of what they use.
		bool always = false;
		if (hasUntracked && hasRegions)
		{
			always = body.Regions.Any(region => region.Kind is not (IRRegionKind.Finally or IRRegionKind.Fault))
				|| body.Blocks.Any(block => block.Handler != null && (block.Statements.Any(UsesUntracked) || UsesUntracked(block.Terminator)));
		}

		bool afterwards = everywhere || (hasRegions && anywhere), passedOn = anywhere;
		if (hasUntracked && !afterwards)
		{
			foreach (var block in body.Blocks)
			{
				if (terminators.Contains(block) && !IsLastUse(block, block.Statements.Count)) afterwards = true;
				for (int i = 0; i != block.Statements.Count && !afterwards; ++i)
				{
					if (statements.Contains(block.Statements[i]) && !IsLastUse(block, i)) afterwards = true;
				}
				if (afterwards) break;
			}
			passedOn = anywhere || summary.Callees.Any(method => !strict.Contains(method));
		}

		bool Needed(IRVariable variable)
		{
			if (everywhere) return true;
			if (IsTracked(variable)) return crossing.Contains(variable);
			if (always) return true;
			if (addressesKept) return callsAnything;
			return addressesPassed ? passedOn : afterwards;
		}

		var chosen = new List<string>();
		foreach (var (name, variable) in slotCandidates)
		{
			if (Needed(variable)) chosen.Add(name);
			else plainSlots.Add(name);
		}
		if (everywhere || scratchCalls.Any(Collects)) chosen.AddRange(scratchSlots);
		else plainSlots.AddRange(scratchSlots);
		root.RootSlots.InsertRange(0, chosen);
		foreach (string name in chosen) root.RootSlotNames.Add(name);

		foreach (var (memory, type, variable) in typedCandidates)
		{
			bool needed = variable != null ? Needed(variable) : temporaryCalls.TryGetValue(memory, out var record) ? everywhere || Collects(record) : anywhere;
			if (needed) root.TypedRoots.Add((memory, type));
		}

		// the value the function returns, while its frame leaves the list (KeepReturned)
		if (keepsReturned && HasFrame(root))
		{
			root.RootSlots.Add(ReturnedSlot);
			root.RootSlotNames.Add(ReturnedSlot);
		}
		if (keepsReturnedSecond && HasFrame(root))
		{
			root.RootSlots.Add(ReturnedSecondSlot);
			root.RootSlotNames.Add(ReturnedSecondSlot);
		}

		// A function native code calls is written to hold no references (EmitCallFromNative of the compiler):
		// a frame would be linked before the thread has said that it runs code of the program again.
		if (calledByNativeCode && HasFrame(root))
		{
			throw new CompilationException($"Internal error: '{method.FullName}' is called by native code and holds references, which --gc-roots precise cannot keep there");
		}
	}

	/// <summary>The calls written since this was last asked, when there were any.</summary>
	private CallRecord? TakeCalls()
	{
		if (!calls.Any) return null;
		var taken = calls;
		calls = new CallRecord();
		return taken;
	}

	/// <summary>
	/// What the rest of the program has to know of the method: whether a collection can start in it or in
	/// something it calls.
	/// </summary>
	private void Summarize()
	{
		summary = state.RootSummary(state.Names.Method(method));

		// the functions of a method with handlers have frames, and an exception that is caught goes on in it
		if (hasRegions) summary.Collects = true;
		FindAddresses();
	}

	/// <summary>The code of the method is written: what its callers have to know is complete.</summary>
	private void FinishSummary()
	{

		// such a variable is in the frame when the method calls anything
		if (addressesKept && callsAnything) summary.Collects = true;
		summary.PassesAddresses = hasUntracked && addressesPassed && !addressesKept;
	}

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
	private void RootMemory(Part function, string memory, ResolvedType type, bool zero, IRVariable? variable = null)
	{
		ownMemory.Add(memory);
		if (!IsRootStruct(type)) return;
		if (selective && function == root) typedCandidates.Add((memory, type, variable));
		else function.TypedRoots.Add((memory, type));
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
		if (function == root)
		{
			foreach (string name in plainSlots) text.Append("  ").Append(name).Append(" = alloca ptr, align 8\n");
		}
		if (!HasFrame(function))
		{
			// no frame, but what the runtime retains is still cut back to where it was when the function began
			if (function.NeedsFrame)
			{
				state.Runtime.UseRootFrames();
				text.Append("  ").Append(Frame).Append(" = alloca [").Append(Number(LlvmRuntime.RootFrameSize)).Append(" x i8], align 8\n");
				text.Append("  ").Append(Frame).Append(".base = getelementptr inbounds i8, ptr ").Append(Frame).Append(", i64 ").Append(Number(LlvmRuntime.RootFrameRetainBase)).Append('\n');
			}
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
		if (!HasFrame(function))
		{
			if (!function.NeedsFrame) return "";
			string counter = state.Runtime.Global(module, "il2x_gc_tls_retain_count"), address = "";
			if (state.Runtime.IsThreadLocal("il2x_gc_tls_retain_count"))
			{
				address = "  " + Frame + ".counter = call ptr " + state.Runtime.Function(module, "llvm.threadlocal.address.p0") + "(ptr " + counter + ")\n";
				counter = Frame + ".counter";
			}
			return address + "  " + Frame + ".start = load i32, ptr " + counter + ", align 4\n"
				+ "  store i32 " + Frame + ".start, ptr " + Frame + ".base, align 4\n";
		}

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
		if (text.Contains(FiltersOnly, StringComparison.Ordinal)) text = Marked(text, FiltersOnly, function.Escaped.Count != 0);
		if (!precise || !text.Contains(FrameOnly, StringComparison.Ordinal)) return text;
		return Marked(text, FrameOnly, HasFrame(function));
	}

	/// <summary>
	/// What is only for a function whose filter functions were given its memory (landing pads, see EntryOf):
	/// written behind this marker, and kept or dropped when the function is put together.
	/// </summary>
	private const string FiltersOnly = ";@eh ";

	/// <summary>The text with the lines behind the marker as they are, or without them.</summary>
	private static string Marked(string text, string marker, bool keep)
	{
		if (keep) return text.Replace(marker, "", StringComparison.Ordinal);

		var kept = new StringBuilder(text.Length);
		int start = 0;
		while (start < text.Length)
		{
			int end = text.IndexOf('\n', start);
			end = end < 0 ? text.Length : end + 1;
			if (string.CompareOrdinal(text, start, marker, 0, marker.Length) != 0) kept.Append(text, start, end - start);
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
		string? name = CalledFunction(text);
		if (name != null && NeverCollects(name)) return;
		if (name == "il2x_gc_safepoint_slow" && state.LoopChecksUncounted) return;

		callsAnything = true;

		// What is called on the way to a throw that leaves the method is nothing the callers have to know as a
		// collection: they do not go on either, or they have handlers and keep what those read. Only a
		// variable of a caller whose address the method has can still be read here.
		bool leaving = leavingBlock != null;
		if (leaving && !leavingNoted)
		{
			leavingNoted = true;
			if (leavingBlock!.Statements.Any(UsesAnAddress) || UsesAnAddress(leavingBlock.Terminator)) summary.ThrowsWithAddresses = true;
		}

		if (namedCallee != null && name == state.Names.Method(namedCallee))
		{
			// a method of the program: whether a collection can start in it is known when all of them are
			// written. It leaves the list of retained objects as it found it, as every function written here does.
			(calls.Methods ??= []).Add(name);
			if (!leaving) summary.Callees.Add(name);
		}
		else
		{
			calls.Collects = true;

			// The question of a loop whether a collection waits: the thread stops there, so the method is one
			// a collection can start in, but nothing runs on the thread and nothing is retained for it.
			if (name == "il2x_gc_safepoint_slow") summary.Collects = true;

			// what the runtime retains is cut back by the function that catches the exception
			else if (!leaving)
			{
				summary.Collects = true;
				part.NeedsFrame = true;
				retainsPossible = true;
			}
		}

		int end = consumedFrom >= 0 ? Math.Min(consumedFrom, inFlight.Count) : inFlight.Count;
		for (int i = 0; i != end; ++i)
		{
			var value = inFlight[i];
			if (value.Kept) continue;
			value.Kept = true;
			string slot = "%gcs" + Number(scratchUsed++);
			if (!selective || part != root) OwnSlot(slot);
			else
			{
				if (!scratchSlots.Contains(slot)) scratchSlots.Add(slot);
				ownMemory.Add(slot);
				if (!scratchCalls.Contains(calls)) scratchCalls.Add(calls);
			}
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
	private bool NeverCollects(string function)
	{
		// without objects that answer for their interfaces at run time, the functions that look at interfaces compare and throw
		if (function is "il2x_is_instance_of_interface" or "il2x_cast_interface" or "il2x_interface_methods") return state.Program.DynamicCastStarter == null;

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
			temporaryCalls[memory] = calls;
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

	/// <summary>The slot of a frame for the value its function returns, see <see cref="KeepReturned"/>.</summary>
	private const string ReturnedSlot = "%gcret";

	/// <summary>The slot for the second half of a struct that is returned in two registers.</summary>
	private const string ReturnedSecondSlot = "%gcret1";

	private bool keepsReturned;
	private bool keepsReturnedSecond;

	/// <summary>
	/// In a program with threads, a function that takes its frame out of the list of the thread stops there
	/// when a collection waits (il2x_gc_frame_pop), with the frame still in the list. The value it returns is
	/// in a register by then, and the caller stores it only afterwards: so it is written into a slot of the
	/// frame that is leaving, which keeps the object for that one collection. Objects do not move, so the
	/// register still holds the value afterwards. A struct that is returned through memory lies in memory of
	/// the caller, which its frame names. A struct that is returned in two registers (the System V rules) has
	/// a slot for each half that can hold a reference: a half of 8 bytes that is an integer. One store of the
	/// pair would write 16 bytes into a slot of 8.
	/// </summary>
	private void KeepReturned(Value value, ResolvedType type)
	{
		if (!precise || !state.Threads || part != root || state.ReturnsUnrooted) return;
		if (!IsRootValue(type) && !IsRootStruct(type)) return;
		string[]? pair = LlvmCallRules.PairOf(value.Type);
		if (pair == null)
		{
			keepsReturned = true;
			FrameOnlyLine("store " + value.Type + " " + value.Text + ", ptr " + ReturnedSlot + ", align 8");
			return;
		}
		for (int half = 0; half < 2; half++)
		{
			if (pair[half] != "i64") continue;
			string name = NewValue();
			FrameOnlyLine(name + " = extractvalue " + value.Type + " " + value.Text + ", " + half);
			FrameOnlyLine("store i64 " + name + ", ptr " + (half == 0 ? ReturnedSlot : ReturnedSecondSlot) + ", align 8");
			if (half == 0) keepsReturned = true;
			else keepsReturnedSecond = true;
		}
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
