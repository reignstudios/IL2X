using System.Globalization;
using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Translates the IR of one method into an LLVM function.
///
/// Every parameter, local and temporary of the method is a slot on the stack of the function (alloca) that
/// is read and written where the IR reads and writes the variable; the blocks of the IR become the blocks of
/// the function. LLVM turns the slots into values of its own when it optimizes (mem2reg), so nothing is
/// gained by working out here which value reaches which use.
///
/// The meaning of every operation is the one of the C emitter (CMethodEmitter), which is the reference: the
/// same operands are widened the same way, the same checks are made in the same order and the same functions
/// of the runtime are called. Where C says it with the type of an expression (signed or unsigned, how wide),
/// LLVM says it with the instruction.
/// </summary>
internal sealed partial class LlvmMethodEmitter
{
	/// <summary>
	/// An operand: a constant or the name of a value ('%v12', '@symbol'), and its LLVM type.
	///
	/// A struct is not a value of LLVM (see <see cref="LlvmEmitState.ValueType"/>): its operand is the address of
	/// memory that holds the value, to be read before the statement it is part of changes anything. That is the
	/// variable, field or element the value was read from, or memory of the function that was made for this
	/// value alone (<paramref name="Fresh"/>: the result of a call), which the one who takes the value may
	/// keep instead of copying it.
	/// </summary>
	private readonly record struct Value(string Text, string Type, bool Fresh = false);


	private readonly LlvmEmitState state;
	private readonly LlvmModule module;
	private readonly ResolvedMethod method;
	private readonly IRMethod body;
	private readonly TypeSystemContext types;
	private readonly bool zeroLocals;

	private readonly Dictionary<IRVariable, string> slots = [];

	// Where each block stands in the method. A loop has a jump to a block that stands at or before the one
	// it comes from, whatever the order is; the ids of the blocks do not give that order.
	private readonly Dictionary<IRBlock, int> blockPositions = [];

	private int nextValue;
	private int nextLabel;
	private int nextTemporary;

	private LlvmMethodEmitter(LlvmEmitState state, LlvmModule module, ResolvedMethod method)
	{
		this.state = state;
		this.module = module;
		this.method = method;
		body = method.Body!;
		types = state.Types;
		zeroLocals = body.InitLocals && !state.Program.Optimization.DisableStackNulling;
		part = root = new Part(null, null, null, "@" + state.Names.Method(method));
		precise = state.PreciseRoots;
		if (precise)
		{
			liveness = LlvmRootLiveness.Analyze(body, IsTracked);
			selective = true;
			hasRegions = body.Regions.Count != 0;
			Summarize();
		}
	}

	/// <summary>Appends the function of the method to the module.</summary>
	public static void Emit(LlvmEmitState state, LlvmModule module, ResolvedMethod method)
	{
		var emitter = new LlvmMethodEmitter(state, module, method);
		emitter.Write();
		module.Define(state.Names.Method(method));

		// with precise roots, what the frame of a method names depends on the methods it calls
		if (emitter.selective)
		{
			module.HasDeferred = true;
			state.DeferredFunctions.Add(() => module.Functions.Append(emitter.Function()));
		}
		else
		{
			module.Functions.Append(emitter.Function());
		}
	}

	private void Write()
	{
		FindHandlers();
		for (int i = 0; i != body.Blocks.Count; ++i) blockPositions.Add(body.Blocks[i], i);
		Line("br label %" + BlockLabel(body.Blocks[0]));
		if (precise) entryCalls = TakeCalls();
		EmitBlocks(body.Blocks);
		FinishPart();
		if (precise) FinishSummary();
	}

	private string Function()
	{
		string name = state.Names.Method(method);
		string signature = state.Signature(method, name, named: true);

		var output = new StringBuilder();
		output.Append("\n; ").Append(method.FullName.ReplaceLineEndings(" ")).Append('\n');
		// a function whose frame its filter functions read is never inlined: LLVM does not allow it
		output.Append("define ").Append(signature).Append(method.Definition.NoInlining || root.Escaped.Count != 0 ? " #2" : " #0");
		if (root.Pads.Count != 0) output.Append(Personality());
		if (precise) ChooseRoots();
		output.Append(" {\nentry:\n").Append(EntryOf(root)).Append(CodeOf(root)).Append("}\n");
		output.Append(handlerFunctions);
		return output.ToString();
	}

	// ---- text ----

	/// <summary>
	/// A line of the block being written. A call that can throw inside a try block says where its exception
	/// goes (see the part of the class about protected regions).
	/// </summary>
	private void Line(string text)
	{
		if (precise && IsCall(text)) BeforeCall(text);
		if (IsCall(text) && Unwind() is { } pad) Invoke(text, pad);
		else Raw(text);
	}

	private void StartBlock(string label) => code.Append(label).Append(":\n");

	/// <summary>
	/// The address of a static field: its variable, or for a thread static field its place in the block of
	/// the running thread.
	/// </summary>
	private string StaticFieldAddress(ResolvedField field, out int alignment)
	{
		if (!field.IsThreadStatic)
		{
			alignment = state.Layout.AlignOf(field.FieldType);
			return state.StaticField(module, field);
		}

		alignment = state.ThreadStaticAlignment(field);
		string offset = NewValue(), address = NewValue();
		Line(offset + " = load i64, ptr " + state.ThreadStaticOffset(module, field) + ", align 8");
		Line(address + " = call ptr " + state.ThreadStaticAddressFunction(module) + "(i64 " + offset + ")");
		return address;
	}

	/// <summary>The kind of memory a static field lies in (<see cref="LlvmAlias"/>) when it is read or written by its name.</summary>
	private static string StaticAlias(ResolvedField field) => field.IsThreadStatic ? "" : LlvmAlias.StaticField;

	private string NewValue() => "%v" + Number(nextValue++);

	private string NewLabel() => "n" + Number(nextLabel++);

	private static string BlockLabel(IRBlock block) => "B" + Number(block.Id);

	private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);


	// ---- variables ----

	/// <summary>
	/// The stack slot of a variable, created in the entry block of the method when the variable is first met.
	/// The function of a handler is given its address (see <see cref="UnwindHandlerFunction"/>).
	/// </summary>
	private string Slot(IRVariable variable)
	{
		if (!slots.TryGetValue(variable, out string? slot)) slots.Add(variable, slot = CreateSlot(variable));
		if (part != root) CaptureFrom(root, new Capture(slot, null, "", 0));
		return slot;
	}

	private string CreateSlot(IRVariable variable)
	{
		// a struct that is passed as the address of a copy: the copy is the parameter
		if (variable.Kind == IRVariableKind.Parameter && ParameterPassed(variable).ByAddress)
		{
			string parameter = "%p" + Number(variable.Index);
			addressParameters.Add(parameter);
			if (precise) RootMemory(root, parameter, variable.Type, zero: false, variable);
			return parameter;
		}

		var entry = root.Entry;
		string type = state.ValueType(variable.Type);
		string alignment = Number(state.Layout.AlignOf(variable.Type));
		string slot = variable.Kind switch
		{
			IRVariableKind.Parameter => "%arg",
			IRVariableKind.Local => "%loc",
			IRVariableKind.Temp => "%tmp",
			_ => "%slot"
		} + Number(variable.Index);
		// with precise roots, a reference lies in a slot of the frame of the method, under the same name
		bool inFrame = precise && IsRootValue(variable.Type);
		if (inFrame && selective)
		{
			slotCandidates.Add((slot, variable));
			ownMemory.Add(slot);
		}
		else if (inFrame) RootSlot(root, slot);
		else entry.Append("  ").Append(slot).Append(" = alloca ").Append(type).Append(", align ").Append(alignment).Append('\n');
		if (precise && !inFrame) RootMemory(root, slot, variable.Type, zero: variable.Kind != IRVariableKind.Parameter && !(zeroLocals && variable.Kind == IRVariableKind.Local), variable);

		const string store = "  store ";
		if (variable.Kind == IRVariableKind.Parameter)
		{
			// a small struct arrives as an integer of its size, which is its bytes, or as its two halves
			string passedType = ParameterPassed(variable).Type, parameter = "%p" + Number(variable.Index);
			if (ParameterPassed(variable).Parts == null && LlvmCallRules.PairOf(passedType) is { } pair)
			{
				entry.Append("  ").Append(parameter).Append(".0 = extractvalue ").Append(passedType).Append(' ').Append(parameter).Append(", 0\n");
				entry.Append(store).Append(pair[0]).Append(' ').Append(parameter).Append(".0, ptr ").Append(slot).Append(", align ").Append(alignment).Append('\n');
				entry.Append("  ").Append(parameter).Append(".1 = extractvalue ").Append(passedType).Append(' ').Append(parameter).Append(", 1\n");
				entry.Append("  ").Append(parameter).Append(".at = getelementptr i8, ptr ").Append(slot).Append(", i64 8\n");
				entry.Append(store).Append(pair[1]).Append(' ').Append(parameter).Append(".1, ptr ").Append(parameter).Append(".at, align ")
					.Append(Number(Math.Min(8, state.Layout.AlignOf(variable.Type)))).Append('\n');
			}
			else if (ParameterPassed(variable).Parts != null)
			{
				int names = 0;
				LlvmCallRules.Store(ParameterPassed(variable), parameter, slot, () => parameter + "." + Number(names++), line => entry.Append("  ").Append(line).Append('\n'));
			}
			else
			{
				entry.Append(store).Append(passedType).Append(' ').Append(parameter).Append(", ptr ").Append(slot)
					.Append(", align ").Append(alignment).Append('\n');
			}
		}
		else if (zeroLocals && variable.Kind == IRVariableKind.Local)
		{
			// Locals follow InitLocals. Temporaries and stack slots are always written before they are read.
			if (LlvmEmitState.IsInMemory(type))
			{
				entry.Append("  call void ").Append(state.Runtime.Function(module, "llvm.memset.p0.i64")).Append("(ptr ").Append(slot).Append(", i8 0, i64 ")
					.Append(Number(state.Layout.SizeOf(variable.Type))).Append(", i1 false)\n");
			}
			else
			{
				entry.Append(store).Append(type).Append(' ').Append(LlvmEmitState.Zero(type)).Append(", ptr ").Append(slot)
					.Append(", align ").Append(alignment).Append('\n');
			}
		}
		return slot;
	}

	private Value LoadVariable(IRVariable variable) => Load(Slot(variable), variable.Type, state.Layout.AlignOf(variable.Type));

	private void StoreVariable(IRVariable variable, Value value) => Store(value, Slot(variable), state.Layout.AlignOf(variable.Type));

	/// <summary>Memory of the function for one value of a struct type: the result of a call, the copy a callee is given.</summary>
	private string Temporary(ResolvedType type)
	{
		string memory = "%st" + Number(nextTemporary++);
		entry.Append("  ").Append(memory).Append(" = alloca ").Append(state.ValueType(type)).Append(", align ").Append(Number(state.Layout.AlignOf(type))).Append('\n');
		if (precise)
		{
			RootMemory(part, memory, type, zero: true);
			if (IsRootStruct(type)) statementTemporaries.Add((memory, state.Layout.SizeOf(type)));
		}
		return memory;
	}

	// ---- memory ----

	/// <summary>Reads a value. <paramref name="alias"/> is the kind of memory it lies in (<see cref="LlvmAlias"/>), when the way it is reached says so.</summary>
	private Value Load(string address, ResolvedType type, int alignment, string alias = "")
	{
		string valueType = state.ValueType(type);

		// a struct is used where it lies
		if (LlvmEmitState.IsInMemory(valueType)) return new Value(address, valueType);

		string result = NewValue();
		Line(result + " = load " + valueType + ", ptr " + address + ", align " + Number(alignment) + alias);
		return new Value(result, valueType);
	}

	private void Store(Value value, string address, int alignment, string alias = "")
	{
		if (LlvmEmitState.IsInMemory(value.Type))
		{
			// the same place or two that share no byte: what an assignment of structs can be made of
			if (value.Text != address) Copy(address, value.Text, MemorySize(value.Type));
			return;
		}
		Line("store " + value.Type + " " + value.Text + ", ptr " + address + ", align " + Number(alignment) + alias);
	}

	private void Copy(string destination, string source, int size)
	{
		Line("call void " + state.Runtime.Function(module, "llvm.memcpy.p0.p0.i64") + "(ptr " + destination + ", ptr " + source + ", i64 " + Number(size) + ", i1 false)");
	}

	/// <summary>The number of bytes of the LLVM type of a struct ('[16 x i8]').</summary>
	private static int MemorySize(string valueType)
	{
		return int.Parse(valueType.AsSpan(1, valueType.IndexOf(' ') - 1), NumberStyles.None, CultureInfo.InvariantCulture);
	}

	/// <summary>The bytes of a small struct as the integer it is passed and returned as, or as the pair of its two halves.</summary>
	private Value LoadPassed(Value value, LlvmPassed passed)
	{
		string passedType = passed.Type;
		if (passed.Parts != null) return new Value(LlvmCallRules.Load(passed, value.Text, NewValue, Line), passedType);

		string result = NewValue();
		if (LlvmCallRules.PairOf(passedType) is { } pair)
		{
			string first = NewValue(), second = NewValue(), half = NewValue();
			Line(first + " = load " + pair[0] + ", ptr " + value.Text + ", align 1");
			Line(second + " = load " + pair[1] + ", ptr " + Offset(value.Text, 8) + ", align 1");
			Line(half + " = insertvalue " + passedType + " poison, " + pair[0] + " " + first + ", 0");
			Line(result + " = insertvalue " + passedType + " " + half + ", " + pair[1] + " " + second + ", 1");
			return new Value(result, passedType);
		}
		Line(result + " = load " + passedType + ", ptr " + value.Text + ", align 1");
		return new Value(result, passedType);
	}

	/// <summary>Writes a small struct that arrived as an integer or as a pair (<see cref="LoadPassed"/>) into memory of the function.</summary>
	private void StorePassed(string value, LlvmPassed passed, string memory, int alignment)
	{
		string passedType = passed.Type;
		if (passed.Parts != null)
		{
			LlvmCallRules.Store(passed, value, memory, NewValue, Line);
			return;
		}
		if (LlvmCallRules.PairOf(passedType) is { } pair)
		{
			string first = NewValue(), second = NewValue();
			Line(first + " = extractvalue " + passedType + " " + value + ", 0");
			Line("store " + pair[0] + " " + first + ", ptr " + memory + ", align " + Number(alignment));
			Line(second + " = extractvalue " + passedType + " " + value + ", 1");
			Line("store " + pair[1] + " " + second + ", ptr " + Offset(memory, 8) + ", align " + Number(Math.Min(8, alignment)));
			return;
		}
		Line("store " + passedType + " " + value + ", ptr " + memory + ", align " + Number(alignment));
	}

	/// <summary>The arguments of a call that is being written, and what they have taken of the registers arguments travel in.</summary>
	private sealed class Arguments(LlvmPassing passing)
	{
		public StringBuilder Text { get; } = new();
		public LlvmPassing Passing { get; } = passing;

		/// <summary>
		/// The function that is called is written in C (a function of the bridge), so the arguments have the
		/// types Clang gives its parameters: each half of a struct that travels as a pair is an argument of
		/// its own. The registers are the same either way, but LLVM copies a function into its caller only
		/// where the types of the call are those of the function, and an intrinsic behind a bridge function
		/// that stays a call is several times slower than no intrinsic at all (a sum of floats with SSE on
		/// Linux x64: 719 ps for each element as a call, 157 without SSE).
		/// </summary>
		public bool OfC { get; init; }

		/// <summary>The function takes the address of each vector struct, and first that of the memory for a vector it returns (<see cref="LlvmBridge.VectorsAt"/>).</summary>
		public bool VectorsAt { get; init; }

		public void Add(string type, string value)
		{
			if (Text.Length != 0) Text.Append(", ");
			Text.Append(type).Append(' ').Append(value);
		}

		public void AddPointer(string value)
		{
			Passing.NextPointer();
			Add("ptr", value);
		}
	}

	private IReadOnlyList<LlvmPassed>? parametersPassed;

	/// <summary>How the method is passed a parameter.</summary>
	private LlvmPassed ParameterPassed(IRVariable parameter) => (parametersPassed ??= state.ParametersPassed(method))[parameter.Index];

	/// <summary>
	/// What is known about an address a value of a type is read or written through. The address of a variable
	/// of that type is aligned like the type. Any other address is what the program made of it: a pointer
	/// into a buffer of bytes is as good as one to a field, and nothing says it is a multiple of anything.
	/// </summary>
	private int IndirectAlignment(IRExpression address, ResolvedType type)
	{
		return address is IRVariableAddress variable && variable.Variable.Type == type ? state.Layout.AlignOf(type) : 1;
	}

	/// <summary>The address <paramref name="offset"/> bytes behind an address.</summary>
	private string Offset(string address, long offset)
	{
		if (offset == 0) return address;
		string result = NewValue();
		Line(result + " = getelementptr i8, ptr " + address + ", i64 " + Number(offset));
		return result;
	}

	private void NullCheck(string pointer)
	{
		string isNull = NewValue();
		string next = NewLabel();
		Line(isNull + " = icmp eq ptr " + pointer + ", null");
		Line("br i1 " + isNull + ", label %" + ThrowLabel("throw.null", "il2x_throw_null_reference") + ", label %" + next);
		StartBlock(next);
	}

	/// <summary>The block a failed check of an index jumps to.</summary>
	private string ThrowIndexLabel() => ThrowLabel("throw.index", "il2x_throw_index_out_of_range");

	/// <summary>
	/// The address of an instance field of an object, of a struct behind an address or of a struct that is a
	/// value, and what is known of that address: a multiple of <paramref name="alignment"/>, and the kind
	/// of memory a value read or written there lies in (<paramref name="alias"/>, see <see cref="LlvmAlias"/>).
	/// Only a field of an object that is reached through a reference to the object has a kind: that of the
	/// form it is stored in, or, in a class with explicit layout, the one that overlaps with every form.
	/// </summary>
	private string FieldAddress(IRExpression target, ResolvedField field, bool nullCheck, out int alignment, out string alias)
	{
		var declaringType = field.DeclaringType;
		int offset = state.Layout.FieldOffset(field);
		alias = "";

		// a field of a struct held in a variable
		if (target is IRVariableAddress address && address.Variable.Type == declaringType)
		{
			alignment = state.Layout.FieldAlignment(field, state.Layout.AlignOf(declaringType));
			return Offset(Slot(address.Variable), offset);
		}

		// a struct that is behind an address lies wherever the program put it: in a buffer of bytes as well
		alignment = 1;
		if (target.Type == declaringType && declaringType.IsValueType)
		{
			// a field of a struct that is a value: of the memory the value lies in
			if (declaringType.Kind != ResolvedTypeKind.Struct) throw new CompilationException($"Internal error: a field of a value of the type '{declaringType.FullName}' is read ({field.FullName})");
			return Offset(Expr(target).Text, offset);
		}

		string pointer = Pointer(target);
		if (nullCheck) NullCheck(pointer);
		if (!declaringType.IsValueType)
		{
			alignment = state.Layout.FieldAlignment(field, LlvmLayout.PointerSize);
			if (target.Type.IsObjectReference) alias = declaringType.HasExplicitLayout ? LlvmAlias.Field : LlvmAlias.FieldOf(state.ValueType(field.FieldType));
		}
		return Offset(pointer, offset);
	}

	/// <summary>The address of an element of an array, behind the checks .NET makes in their order: the array for null, then the index.</summary>
	private string ElementAddress(IRExpression array, IRExpression index, ResolvedType elementType, bool nullCheck, bool boundsCheck)
	{
		if (array.Type.IsMultiDimArray) throw new CompilationException($"Internal error: an element of an array of {array.Type.ArrayRank} dimensions is reached with one index");

		string reference = Pointer(array);
		var position = CastTo(Stack(index), sourceUnsigned: false, "i64");
		if (nullCheck) NullCheck(reference);

		if (boundsCheck)
		{
			// (native uint)index < (native uint)length: one comparison that also catches a negative index
			string length = NewValue(), wide = NewValue(), inRange = NewValue(), next = NewLabel();
			Line(length + " = load i32, ptr " + Offset(reference, LlvmLayout.ArrayLengthOffset) + ", align 4" + LlvmAlias.Length);
			Line(wide + " = sext i32 " + length + " to i64");
			Line(inRange + " = icmp ult i64 " + position.Text + ", " + wide);
			Line("br i1 " + inRange + ", label %" + next + ", label %" + ThrowIndexLabel());
			StartBlock(next);
		}

		string elements = Offset(reference, LlvmLayout.ArrayHeaderSize);
		string result = NewValue();
		Line(result + " = getelementptr [" + Number(state.Layout.SizeOf(elementType)) + " x i8], ptr " + elements + ", i64 " + position.Text);
		return result;
	}

	/// <summary>
	/// The address a value is read or written through. IL carries addresses as native integers as well
	/// ('(T*)&amp;local' and 'fixed' are conv.u, and indexing such a pointer adds native integers).
	/// </summary>
	private string Pointer(IRExpression address)
	{
		if (AddressThroughInteger(address) is { } pointer) return pointer.Text;
		return CastTo(Expr(address), sourceUnsigned: true, "ptr").Text;
	}

	/// <summary>
	/// The pointer behind an address that IL carries as a native integer, or null when the expression is not
	/// one. The address is the same, and so is the result of counting bytes from it; written as pointer
	/// arithmetic, LLVM still knows which variable the address belongs to. Through an integer it has to
	/// assume the pointer leads anywhere.
	/// </summary>
	private Value? AddressThroughInteger(IRExpression expression)
	{
		switch (expression)
		{
			case IRConvert { Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } convert:
				return IsAddress(convert.Operand.Type) ? Expr(convert.Operand) : AddressThroughInteger(convert.Operand);

			case IRBinary { Op: IRBinaryOp.Add, Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } sum:
			{
				if (AddressThroughInteger(sum.Left) is { } left) return ByteOffset(left.Text, Int(sum.Right, types.IntPtr).Text);
				if (AddressThroughInteger(sum.Right) is { } right) return ByteOffset(right.Text, Int(sum.Left, types.IntPtr).Text);
				return null;
			}

			case IRBinary { Op: IRBinaryOp.Subtract, Type.Kind: ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr } difference:
			{
				if (AddressThroughInteger(difference.Left) is not { } left) return null;
				return ByteOffset(left.Text, Negate(Int(difference.Right, types.IntPtr)).Text);
			}

			default:
				return null;
		}
	}

	/// <summary>The address a number of bytes that is only known when the program runs behind an address.</summary>
	private Value ByteOffset(string address, string offset)
	{
		string result = NewValue();
		Line(result + " = getelementptr i8, ptr " + address + ", i64 " + offset);
		return new Value(result, "ptr");
	}

	private Value Negate(Value value)
	{
		if (long.TryParse(value.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long constant))
		{
			return new Value(Number(Wrap(unchecked(-constant), Bits(value.Type))), value.Type);
		}
		string result = NewValue();
		Line(result + " = sub " + value.Type + " 0, " + value.Text);
		return new Value(result, value.Type);
	}

	// ---- conversions ----

	private static bool IsAddress(ResolvedType type) => type.Kind is ResolvedTypeKind.Pointer or ResolvedTypeKind.ByRef;
	private static bool IsReferenceOrAddress(ResolvedType type) => type.IsObjectReference || type.IsPointerLike;

	private static int Bits(string type) => type switch
	{
		"i1" => 1,
		"i8" => 8,
		"i16" => 16,
		"i32" => 32,
		"i64" => 64,
		_ => throw new CompilationException($"Internal error: '{type}' is not an integer type")
	};

	/// <summary>The number an integer of the width holds when it is given the low bits of a value.</summary>
	private static long Wrap(long value, int bits)
	{
		if (bits >= 64) return value;
		long mask = (1L << bits) - 1;
		long low = value & mask;
		return (low & (1L << (bits - 1))) != 0 ? low - (1L << bits) : low;
	}

	private static bool IsFloat(string type) => type is "float" or "double";

	/// <summary>A floating point constant. LLVM takes the bits of the double; a float is written as the double of the same value.</summary>
	private static string FloatLiteral(double value, string type)
	{
		if (type == "float") value = (float)value;
		return "0x" + BitConverter.DoubleToInt64Bits(value).ToString("X16", CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// A floating point number as an integer of the managed type, the fraction cut off. A small integer type
	/// takes the low bits of the number as an int32, as in IL.
	///
	/// Deviation from the C target: a number the integer type cannot hold becomes the nearest one it can
	/// hold, and NaN becomes 0, which is what .NET does. C leaves the result of such a conversion open, and
	/// so does the plain conversion of LLVM, whose result must not even be used.
	/// </summary>
	private Value FloatToInteger(Value value, string target, bool targetUnsigned)
	{
		bool small = Bits(target) < 32;
		string integer = small ? "i32" : target;
		string function = "llvm." + (targetUnsigned && !small ? "fptoui" : "fptosi") + ".sat." + integer + "." + (value.Type == "float" ? "f32" : "f64");
		string result = NewValue();
		Line(result + " = call " + integer + " " + state.Runtime.Function(module, function) + "(" + value.Type + " " + value.Text + ")");
		return CastTo(new Value(result, integer), sourceUnsigned: false, target);
	}

	/// <summary>
	/// What a cast of C does to a value: integers are cut off or widened, with zeros when the type they have
	/// is unsigned and with their sign otherwise; addresses and integers turn into each other; numbers change
	/// between integer and floating point, and between the two floating point types.
	/// </summary>
	private Value CastTo(Value value, bool sourceUnsigned, string target, bool targetUnsigned = false)
	{
		if (value.Type == target) return value;
		if (LlvmEmitState.IsInMemory(value.Type) || LlvmEmitState.IsInMemory(target))
		{
			throw new CompilationException($"Internal error: a value of the type '{value.Type}' is converted to '{target}'");
		}

		if (IsFloat(value.Type))
		{
			if (!IsFloat(target)) return FloatToInteger(value, target, targetUnsigned);
			string converted = NewValue();
			Line(converted + " = " + (target == "double" ? "fpext" : "fptrunc") + " " + value.Type + " " + value.Text + " to " + target);
			return new Value(converted, target);
		}
		if (IsFloat(target))
		{
			if (long.TryParse(value.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
			{
				if (sourceUnsigned && number < 0 && Bits(value.Type) < 64) number += 1L << Bits(value.Type);
				double floating = sourceUnsigned && number < 0 ? (ulong)number : number;
				return new Value(FloatLiteral(floating, target), target);
			}
			string converted = NewValue();
			Line(converted + " = " + (sourceUnsigned ? "uitofp" : "sitofp") + " " + value.Type + " " + value.Text + " to " + target);
			return new Value(converted, target);
		}

		if (value.Type == "ptr")
		{
			if (value.Text == "null") return new Value("0", target);
			string integer = NewValue();
			Line(integer + " = ptrtoint ptr " + value.Text + " to i64");
			return CastTo(new Value(integer, "i64"), sourceUnsigned: true, target);
		}

		if (target == "ptr")
		{
			var wide = CastTo(value, sourceUnsigned, "i64");
			if (wide.Text == "0") return new Value("null", "ptr");
			string pointer = NewValue();
			Line(pointer + " = inttoptr i64 " + wide.Text + " to ptr");
			return new Value(pointer, "ptr");
		}

		int from = Bits(value.Type), to = Bits(target);
		if (long.TryParse(value.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long constant))
		{
			// constants are written as the numbers they are in the type they get
			if (to > from && sourceUnsigned && constant < 0) constant += 1L << from;
			return new Value(Number(Wrap(constant, to)), target);
		}

		string result = NewValue();
		string instruction = to < from ? "trunc" : sourceUnsigned ? "zext" : "sext";
		Line(result + " = " + instruction + " " + value.Type + " " + value.Text + " to " + target);
		return new Value(result, target);
	}

	/// <summary>The value converted to another managed type the way a cast of C between the two types converts it.</summary>
	private Value As(IRExpression value, ResolvedType target)
	{
		string targetType = state.ValueType(target);
		if (value is IRConstNull && targetType == "ptr") return new Value("null", "ptr");

		if (IsAddress(target) && AddressThroughInteger(value) is { } pointer) return pointer;

		// values of struct types are never converted
		if (target.Kind == ResolvedTypeKind.Struct || value.Type.Kind == ResolvedTypeKind.Struct) return Expr(value);

		return CastTo(Expr(value), LlvmEmitState.IsUnsigned(value.Type), targetType, LlvmEmitState.IsUnsigned(target));
	}

	/// <summary>The expression as its evaluation stack type: small and unsigned integers become int32, int64 or native int.</summary>
	private Value Stack(IRExpression value)
	{
		var stackType = value.Type.StackType;
		var result = Expr(value);
		return value.Type == stackType ? result : CastTo(result, LlvmEmitState.IsUnsigned(value.Type), state.ValueType(stackType));
	}

	/// <summary>
	/// The expression as an integer of the width of <paramref name="integerType"/> (Int32, Int64 or IntPtr).
	/// Evaluation stack values are signed, so a narrower one is widened with its sign, whatever the operation
	/// that uses the result does with it.
	/// </summary>
	private Value Int(IRExpression value, ResolvedType integerType)
	{
		string target = state.ValueType(integerType);
		if (IsReferenceOrAddress(value.Type)) return CastTo(Expr(value), sourceUnsigned: true, target);
		return CastTo(Stack(value), sourceUnsigned: false, target);
	}

	// ---- expressions ----

	private Value Evaluate(IRExpression expression)
	{
		switch (expression)
		{
			case IRConstInt constant:
			{
				string type = state.ValueType(constant.Type);
				if (type == "ptr")
				{
					return constant.Value == 0 ? new Value("null", "ptr") : new Value("inttoptr (i64 " + Number(constant.Value) + " to ptr)", "ptr");
				}
				if (IsFloat(type)) return new Value(FloatLiteral(constant.Value, type), type);
				return new Value(Number(Wrap(constant.Value, Bits(type))), type);
			}

			case IRConstFloat constant:
			{
				string type = state.ValueType(constant.Type);
				return new Value(FloatLiteral(constant.Value, type), type);
			}

			case IRConstNull:
				return new Value("null", "ptr");

			case IRConstString constant:
				return new Value(state.Strings.Reference(module, constant.Value), "ptr");

			case IRVariableRef reference:
				return LoadVariable(reference.Variable);

			case IRVariableAddress address:
				return new Value(Slot(address.Variable), "ptr");

			case IRUnary unary:
				return Unary(unary);

			case IRBinary binary:
				return Binary(binary);

			case IRCompare compare:
			{
				// a comparison is 1 or 0 as a value
				string bit = Compare(compare);
				string result = NewValue();
				Line(result + " = zext i1 " + bit + " to i32");
				return new Value(result, "i32");
			}

			case IRConvert convert:
				return Convert(convert);

			case IRLoadField load:
			{
				string address = FieldAddress(load.Target, load.Field, load.NullCheck, out int alignment, out string alias);
				return Load(address, load.Field.FieldType, alignment, alias);
			}

			case IRFieldAddress address:
				return new Value(FieldAddress(address.Target, address.Field, address.NullCheck, out _, out _), "ptr");

			case IRLoadStaticField load:
				return Load(StaticFieldAddress(load.Field, out int staticAlignment), load.Field.FieldType, staticAlignment, StaticAlias(load.Field));

			case IRStaticFieldAddress address:
				return new Value(StaticFieldAddress(address.Field, out _), "ptr");

			case IRLoadElement load:
				return Load(ElementAddress(load.Array, load.Index, load.Type, load.NullCheck, load.BoundsCheck), load.Type, state.Layout.AlignOf(load.Type), LlvmAlias.Element);

			case IRElementAddress address:
				return new Value(ElementAddress(address.Array, address.Index, address.ElementType, address.NullCheck, address.BoundsCheck), "ptr");

			case IRArrayLength length:
			{
				string array = Pointer(length.Array);
				if (length.NullCheck) NullCheck(array);
				string result = NewValue();
				Line(result + " = load i32, ptr " + Offset(array, LlvmLayout.ArrayLengthOffset) + ", align 4" + LlvmAlias.Length);
				return new Value(result, "i32");
			}

			case IRNewArray array:
			{
				var length = Int(array.Length, types.IntPtr);
				string result = NewValue();
				Line(result + " = call ptr " + state.Runtime.Function(module, "il2x_new_array") + "(ptr " + state.TypeInfo(module, array.Type) + ", i64 " + length.Text + ")");
				return new Value(result, "ptr");
			}

			case IRLoadIndirect load:
				return Load(Pointer(load.Address), load.Type, IndirectAlignment(load.Address, load.Type));

			case IRSizeOf size:
				return new Value(Number(state.Layout.SizeOf(size.MeasuredType)), "i32");

			case IRCall call:
				return Call(call);

			case IRCallIndirect indirect:
				return CallIndirect(indirect);

			case IRFunctionPointer function:
				// a delegate calls an instance method of a value type with the boxed value as receiver
				return new Value(function.Unboxing ? state.UnboxThunk(module, function.Method) : FunctionOf(function.Method), "ptr");

			case IRVirtualFunctionPointer function:
				return VirtualFunctionPointer(function);

			case IRCastClass cast:
				return TypeCheck(cast.Value, cast.TargetType, "il2x_cast");

			case IRIsInstance test:
				return TypeCheck(test.Value, test.TargetType, "il2x_is_instance_of");

			case IRBox box:
				return Box(box);

			case IRUnbox unbox:
				return Unbox(unbox);

			case IRTypeObject typeObject:
				return TypeObject(typeObject);

			case IRMultiDimElementAddress address:
				return MultiDimElementAddress(address);

			case IRNewMultiDimArray array:
				return NewMultiDimArray(array);

			case IRLocalAlloc allocation:
			{
				var size = Int(allocation.Size, types.IntPtr);
				string result = NewValue();
				Line(result + " = alloca i8, i64 " + size.Text + ", align 16");
				if (allocation.Zeroed && !state.Program.Optimization.DisableStackNulling)
				{
					Line("call void " + state.Runtime.Function(module, "llvm.memset.p0.i64") + "(ptr " + result + ", i8 0, i64 " + size.Text + ", i1 false)");
				}
				return new Value(result, "ptr");
			}

			case IRAllocateObject allocation:
				return NewObject(allocation.Type);

			case IRCaughtException caught:
				return LoadCaught(caught.Handler);

			case IRLoadToken token:
				throw new CompilationException($"Metadata tokens are not supported (typeof and reflection): {token.Description}");

			default:
				throw LlvmEmitState.NotSupported($"'{expression.GetType().Name}' expressions are");
		}
	}

	private Value Unary(IRUnary unary)
	{
		var type = unary.Type;
		if (type.IsFloatingPoint)
		{
			var number = As(unary.Operand, type);
			string negated = NewValue();
			Line(negated + " = fneg " + number.Type + " " + number.Text);
			return new Value(negated, number.Type);
		}
		if (type.Kind is not (ResolvedTypeKind.Int32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr))
		{
			throw new CompilationException($"Unary operator on '{type.FullName}' is not supported");
		}

		var operand = Int(unary.Operand, type);
		if (unary.Op != IRUnaryOp.Not) return Negate(operand);

		string result = NewValue();
		Line(result + " = xor " + operand.Type + " " + operand.Text + ", -1");
		return new Value(result, operand.Type);
	}

	private Value Binary(IRBinary binary)
	{
		var type = binary.Type;
		var left = binary.Left;
		var right = binary.Right;

		if (type.IsFloatingPoint) return FloatBinary(binary);

		if (IsAddress(type))
		{
			// address arithmetic counts in bytes
			bool leftIsAddress = IsAddress(left.Type), rightIsAddress = IsAddress(right.Type);
			if (binary.Op == IRBinaryOp.Add && leftIsAddress != rightIsAddress)
			{
				var address = Expr(leftIsAddress ? left : right);
				return ByteOffset(address.Text, Int(leftIsAddress ? right : left, types.IntPtr).Text);
			}
			if (binary.Op == IRBinaryOp.Subtract && leftIsAddress && !rightIsAddress)
			{
				var address = Expr(left);
				return ByteOffset(address.Text, Negate(Int(right, types.IntPtr)).Text);
			}
			return CastTo(IntegerBinary(binary, types.IntPtr), sourceUnsigned: true, "ptr");
		}

		if (type.Kind is ResolvedTypeKind.Int32 or ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr)
		{
			if (binary.Op == IRBinaryOp.Subtract && IsAddress(left.Type) && IsAddress(right.Type))
			{
				// the distance between two addresses in bytes
				var a = Int(left, types.IntPtr);
				var b = Int(right, types.IntPtr);
				string distance = NewValue();
				Line(distance + " = sub i64 " + a.Text + ", " + b.Text);
				return CastTo(new Value(distance, "i64"), sourceUnsigned: false, state.ValueType(type));
			}
			return IntegerBinary(binary, type);
		}

		throw new CompilationException($"Arithmetic on '{type.FullName}' is not supported");
	}

	private Value FloatBinary(IRBinary binary)
	{
		var a = As(binary.Left, binary.Type);
		var b = As(binary.Right, binary.Type);
		string result = NewValue();

		if (binary.Op == IRBinaryOp.Remainder)
		{
			// the remainder of the runtime (fmod), which works on doubles: exact for floats as well
			var wideA = CastTo(a, sourceUnsigned: false, "double");
			var wideB = CastTo(b, sourceUnsigned: false, "double");
			Line(result + " = call double " + state.Runtime.Function(module, "il2x_rem_f64") + "(double " + wideA.Text + ", double " + wideB.Text + ")");
			return CastTo(new Value(result, "double"), sourceUnsigned: false, a.Type);
		}

		string instruction = binary.Op switch
		{
			IRBinaryOp.Add => "fadd",
			IRBinaryOp.Subtract => "fsub",
			IRBinaryOp.Multiply => "fmul",
			IRBinaryOp.Divide => "fdiv",
			_ => throw new CompilationException($"Operator '{binary.Op}' is not defined for floating point values")
		};
		Line(result + " = " + instruction + " " + a.Type + " " + a.Text + ", " + b.Text);
		return new Value(result, a.Type);
	}

	private Value IntegerBinary(IRBinary binary, ResolvedType type)
	{
		string valueType = state.ValueType(type);
		var left = Int(binary.Left, type);

		switch (binary.Op)
		{
			// LLVM integers wrap around, which is what IL asks for
			case IRBinaryOp.Add: return Instruction("add");
			case IRBinaryOp.Subtract: return Instruction("sub");
			case IRBinaryOp.Multiply: return Instruction("mul");
			case IRBinaryOp.And: return Instruction("and");
			case IRBinaryOp.Or: return Instruction("or");
			case IRBinaryOp.Xor: return Instruction("xor");

			// division goes through the runtime: it throws on zero and on overflow
			case IRBinaryOp.Divide: return Runtime("il2x_div_" + Width(signed: true));
			case IRBinaryOp.Remainder: return Runtime("il2x_rem_" + Width(signed: true));
			case IRBinaryOp.DivideUnsigned: return Runtime("il2x_div_" + Width(signed: false));
			case IRBinaryOp.RemainderUnsigned: return Runtime("il2x_rem_" + Width(signed: false));

			case IRBinaryOp.ShiftLeft: return Shift("shl");
			case IRBinaryOp.ShiftRight: return Shift("ashr");
			case IRBinaryOp.ShiftRightUnsigned: return Shift("lshr");

			case IRBinaryOp.AddChecked: return Checked("sadd");
			case IRBinaryOp.AddCheckedUnsigned: return Checked("uadd");
			case IRBinaryOp.SubtractChecked: return Checked("ssub");
			case IRBinaryOp.SubtractCheckedUnsigned: return Checked("usub");
			case IRBinaryOp.MultiplyChecked: return Checked("smul");
			case IRBinaryOp.MultiplyCheckedUnsigned: return Checked("umul");

			default: throw new CompilationException($"Operator '{binary.Op}' cannot be emitted as LLVM IR");
		}

		Value Instruction(string instruction)
		{
			var right = Int(binary.Right, type);
			string result = NewValue();
			Line(result + " = " + instruction + " " + valueType + " " + left.Text + ", " + right.Text);
			return new Value(result, valueType);
		}

		Value Runtime(string function)
		{
			var right = Int(binary.Right, type);
			string result = NewValue();
			Line(result + " = call " + valueType + " " + state.Runtime.Function(module, function) + "(" + valueType + " " + left.Text + ", " + valueType + " " + right.Text + ")");
			return new Value(result, valueType);
		}

		// Checked arithmetic is the operation of LLVM that also says whether the result fits, which is the
		// overflow flag of the processor: one instruction and a branch that is not taken. The runtime has
		// functions for the same (il2x_add_ovf_i32, ...), written in C without that flag; they cost a call
		// in a debug build and two comparisons in a release build, where they are inlined.
		Value Checked(string operation)
		{
			var right = Int(binary.Right, type);
			string pair = "{ " + valueType + ", i1 }";
			string both = NewValue(), result = NewValue(), overflow = NewValue(), next = NewLabel();
			Line(both + " = call " + pair + " " + state.Runtime.Function(module, "llvm." + operation + ".with.overflow." + valueType)
				+ "(" + valueType + " " + left.Text + ", " + valueType + " " + right.Text + ")");
			Line(result + " = extractvalue " + pair + " " + both + ", 0");
			Line(overflow + " = extractvalue " + pair + " " + both + ", 1");
			Line("br i1 " + overflow + ", label %" + ThrowLabel("throw.overflow", "il2x_throw_overflow") + ", label %" + next);
			StartBlock(next);
			return new Value(result, valueType);
		}

		Value Shift(string instruction)
		{
			string count = ShiftCount(binary.Right, valueType);
			string result = NewValue();
			Line(result + " = " + instruction + " " + valueType + " " + left.Text + ", " + count);
			return new Value(result, valueType);
		}

		// native int uses the 64 bit helpers of the division, which are as wide
		string Width(bool signed) => (signed ? "i" : "u") + (type.Kind == ResolvedTypeKind.Int32 ? "32" : "64");
	}

	/// <summary>
	/// How far a value of the LLVM type is shifted. Shifting by the width of the type or more has no defined
	/// result in LLVM, and IL shifts by the low bits of the count, so the count is masked unless it is a
	/// constant in range.
	/// </summary>
	private string ShiftCount(IRExpression count, string valueType)
	{
		int bits = Bits(valueType);
		if (count is IRConstInt constant && constant.Value >= 0 && constant.Value < bits) return Number(constant.Value);

		// the count as an integer of the width of the value: only its low bits count, so cutting it off loses nothing
		var value = CastTo(Stack(count), sourceUnsigned: true, valueType);

		// C# compilers already emit 'count & 31'; no need to mask twice
		if (count is IRBinary { Op: IRBinaryOp.And, Right: IRConstInt mask } && mask.Value >= 0 && mask.Value < bits) return value.Text;

		string masked = NewValue();
		Line(masked + " = and " + valueType + " " + value.Text + ", " + Number(bits - 1));
		return masked;
	}

	/// <summary>The result of a comparison as a value of the type i1.</summary>
	private string Compare(IRCompare compare)
	{
		var left = compare.Left;
		var right = compare.Right;
		var leftType = left.Type.StackType;
		var rightType = right.Type.StackType;
		bool isEquality = compare.Op is IRCompareOp.Equal or IRCompareOp.NotEqual;

		if (leftType.IsFloatingPoint || rightType.IsFloatingPoint)
		{
			// as C compares a float with a double: both as doubles
			var widest = leftType.Kind == ResolvedTypeKind.Single && rightType.Kind == ResolvedTypeKind.Single ? types.Single : types.Double;
			var a = As(left, widest);
			var b = As(right, widest);

			// The unsigned comparisons of IL are the unordered ones of floating point: true as well when an
			// operand is NaN. Equality has one form only, and 'not equal' is true for NaN.
			string predicate = compare.Op switch
			{
				IRCompareOp.Equal => "oeq",
				IRCompareOp.NotEqual => "une",
				IRCompareOp.Less => compare.Unsigned ? "ult" : "olt",
				IRCompareOp.LessOrEqual => compare.Unsigned ? "ule" : "ole",
				IRCompareOp.Greater => compare.Unsigned ? "ugt" : "ogt",
				_ => compare.Unsigned ? "uge" : "oge"
			};
			string result = NewValue();
			Line(result + " = fcmp " + predicate + " " + a.Type + " " + a.Text + ", " + b.Text);
			return result;
		}

		bool leftIsReference = IsReferenceOrAddress(leftType), rightIsReference = IsReferenceOrAddress(rightType);
		if (leftIsReference || rightIsReference)
		{
			if (isEquality && (leftIsReference || left is IRConstNull) && (rightIsReference || right is IRConstNull))
			{
				return Test(Predicate(compare.Op, unsigned: true), "ptr", Expr(left).Text, Expr(right).Text);
			}

			// 'x > null' is how IL spells 'x != null'
			if (compare is { Op: IRCompareOp.Greater, Unsigned: true } && right is IRConstNull)
			{
				return Test("ne", "ptr", CastTo(Expr(left), sourceUnsigned: true, "ptr").Text, "null");
			}

			// anything else compares addresses as unsigned integers
			return Test(Predicate(compare.Op, unsigned: true), "i64", Int(left, types.IntPtr).Text, Int(right, types.IntPtr).Text);
		}

		var common = leftType.Kind == ResolvedTypeKind.Int64 || rightType.Kind == ResolvedTypeKind.Int64 ? types.Int64
			: leftType.Kind == ResolvedTypeKind.IntPtr || rightType.Kind == ResolvedTypeKind.IntPtr ? types.IntPtr
			: types.Int32;
		return Test(Predicate(compare.Op, compare.Unsigned), state.ValueType(common), Int(left, common).Text, Int(right, common).Text);

		string Test(string predicate, string type, string a, string b)
		{
			string result = NewValue();
			Line(result + " = icmp " + predicate + " " + type + " " + a + ", " + b);
			return result;
		}
	}

	private static string Predicate(IRCompareOp op, bool unsigned) => op switch
	{
		IRCompareOp.Equal => "eq",
		IRCompareOp.NotEqual => "ne",
		IRCompareOp.Less => unsigned ? "ult" : "slt",
		IRCompareOp.LessOrEqual => unsigned ? "ule" : "sle",
		IRCompareOp.Greater => unsigned ? "ugt" : "sgt",
		_ => unsigned ? "uge" : "sge"
	};

	/// <summary>Whether a value is not zero, as a value of the type i1: what a branch of IL asks.</summary>
	private string Condition(IRExpression expression)
	{
		if (expression is IRCompare compare) return Compare(compare);

		var value = Expr(expression);
		string result = NewValue();
		// a NaN is not zero
		Line(result + (IsFloat(value.Type) ? " = fcmp une " : " = icmp ne ") + value.Type + " " + value.Text + ", " + LlvmEmitState.Zero(value.Type));
		return result;
	}

	private Value Convert(IRConvert convert)
	{
		var target = convert.Type;
		var source = convert.Operand;
		string targetType = state.ValueType(target);

		// addresses convert through native int
		var sourceType = IsReferenceOrAddress(source.Type) ? types.IntPtr : source.Type.StackType;
		var value = IsReferenceOrAddress(source.Type) ? CastTo(Expr(source), sourceUnsigned: true, "i64") : Stack(source);

		if (convert.Checked)
		{
			// the runtime checks the value against the range of the target type and throws OverflowException
			int range = target.Kind switch
			{
				ResolvedTypeKind.SByte => 0,
				ResolvedTypeKind.Byte or ResolvedTypeKind.Boolean => 1,
				ResolvedTypeKind.Int16 => 2,
				ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char => 3,
				ResolvedTypeKind.Int32 => 4,
				ResolvedTypeKind.UInt32 => 5,
				ResolvedTypeKind.Int64 => 6,
				ResolvedTypeKind.UInt64 => 7,
				ResolvedTypeKind.IntPtr => 8,
				ResolvedTypeKind.UIntPtr => 9,
				_ => throw new CompilationException($"Checked conversion to '{target.FullName}' is not supported")
			};
			string result = NewValue();
			if (sourceType.IsFloatingPoint)
			{
				// the runtime returns the number it was given, which the target type can hold
				var number = CastTo(value, sourceUnsigned: false, "double");
				Line(result + " = call double " + state.Runtime.Function(module, "il2x_conv_ovf_f64") + "(double " + number.Text + ", i32 " + Number(range) + ")");
				return CastTo(new Value(result, "double"), sourceUnsigned: false, targetType, LlvmEmitState.IsUnsigned(target));
			}
			var wide = CastTo(value, convert.SourceUnsigned, "i64");
			string function = convert.SourceUnsigned ? "il2x_conv_ovf_u64" : "il2x_conv_ovf_i64";
			Line(result + " = call i64 " + state.Runtime.Function(module, function) + "(i64 " + wide.Text + ", i32 " + Number(range) + ")");
			return CastTo(new Value(result, "i64"), sourceUnsigned: false, targetType);
		}

		// an integer becomes a floating point number as the signed or the unsigned number the instruction of IL takes it for
		if (target.IsFloatingPoint) return CastTo(value, convert.SourceUnsigned, targetType);
		if (sourceType.IsFloatingPoint) return CastTo(value, sourceUnsigned: false, targetType, LlvmEmitState.IsUnsigned(target));

		// converting to an unsigned type zero extends: the value on the stack is taken as unsigned first
		return CastTo(value, LlvmEmitState.IsUnsigned(target), targetType);
	}

	// ---- calls ----

	/// <summary>The function to call for a method, as the operand of a call or as the value of a function pointer.</summary>
	private string FunctionOf(ResolvedMethod target)
	{
		if (target.GetNativeExtern(NativeTarget.C) != null) return state.Bridge.Function(module, target);
		if (target.IntrinsicName == RuntimeIntrinsics.StringAllocate) return state.Strings.AllocateFunction(module);
		if (!LlvmEmitState.HasFunction(target))
		{
			throw new CompilationException($"'{target.FullName}' has no body and is not mapped to a native function with [NativeExtern]");
		}
		return state.Function(module, target);
	}

	private Value Call(IRCall call)
	{
		var target = call.Method;
		var arguments = call.Operands;
		bool ofC = target.GetNativeExtern(NativeTarget.C) != null;
		var list = new Arguments(state.NewPassing(target.ReturnType)) { OfC = ofC, VectorsAt = ofC && state.Bridge.VectorsAt(target) };
		int first = 0;
		string function;
		string? receiver = null;
		IReadOnlyList<(ResolvedMethod Implementation, IReadOnlyList<ResolvedType> Types)>? fewTargets = null;
		var immediates = Immediates(target, arguments);

		// precise roots: a method of the program that is called by name keeps its arguments alive itself
		int argumentsFrom = inFlight.Count;
		bool keepsArguments = immediates == null && (target.IsStatic || call.Kind == IRCallKind.Direct) && KeepsItsArguments(target);

		if (immediates != null)
		{
			function = state.Bridge.Function(module, target, immediates, list.VectorsAt);
		}
		else if (target.IsStatic)
		{
			function = list.VectorsAt ? state.Bridge.Function(module, target, vectorsAt: true) : FunctionOf(target);
		}
		else
		{
			first = 1;
			receiver = Pointer(arguments[0]);
			if (call.Kind == IRCallKind.Direct)
			{
				function = FunctionOf(target);
				if (call.NullCheck) NullCheck(receiver);
			}
			else if (call.Kind != IRCallKind.GenericVirtual && (fewTargets = state.FewTargets(target, call.Kind == IRCallKind.Interface)) != null)
			{
				// the type of the receiver is read here; a call through an interface leaves the check to the runtime otherwise
				function = "";
				if (call.NullCheck || call.Kind == IRCallKind.Interface) NullCheck(receiver);
			}
			else
			{
				function = DispatchedFunction(call, receiver);
			}
			list.AddPointer(receiver);
		}
		bool takesEntry = target.GetNativeExtern(NativeTarget.C) is { } native && LlvmRuntimeFiles.TakesEntryFunction(native.Name);
		for (int i = first; i != arguments.Length; ++i)
		{
			if (immediates?[i] != null) continue;
			if (takesEntry && target.ParameterTypes[i - first].Kind == ResolvedTypeKind.FunctionPointer)
			{
				// the runtime calls the method with nothing of the program below it: an exception ends there
				if (arguments[i] is not IRFunctionPointer { Unboxing: false } entryFunction)
				{
					throw new CompilationException($"Internal error: '{target.FullName}' is not given a method by name, so an exception that leaves the method cannot be stopped there");
				}
				list.AddPointer(state.EntryGuard(module, entryFunction.Method));
				continue;
			}
			Argument(list, arguments[i], target.ParameterTypes[i - first], keepsArguments);
		}

		if (keepsArguments)
		{
			// what the runtime retains of the arguments would keep them alive for the whole call
			if (retainsPossible) CutRetained();
			consumedFrom = argumentsFrom;

			// whether a collection can start in the callee is known when the whole program is written
			namedCallee = target;
		}
		var result = fewTargets != null ? CallOneOf(call, receiver!, fewTargets, list) : CallWith(function, list, target.ReturnType);
		consumedFrom = -1;
		namedCallee = null;
		return result;
	}

	/// <summary>
	/// A virtual or an interface call whose receiver is one of a few types (<see cref="LlvmEmitState.FewTargets"/>):
	/// the type of the receiver is compared with each of them, and the implementation of the type that matches
	/// is called by name. The receiver is not null.
	///
	/// A receiver of another type is not reached: the program has no object of one, and such a type has no
	/// tables a call could go through either (only types with instances have them). The last case says so
	/// with InvalidCastException, as the dispatcher of a generic virtual method does; keeping the call through
	/// the table there was measured as half of what these calls add to the size of a program.
	/// </summary>
	private Value CallOneOf(IRCall call, string receiver, IReadOnlyList<(ResolvedMethod Implementation, IReadOnlyList<ResolvedType> Types)> targets, Arguments arguments)
	{
		var returnType = call.Method.ReturnType;

		// a struct comes back into the same memory whichever function is called; any other result is merged
		string? memory = returnType.Kind == ResolvedTypeKind.Struct ? Temporary(returnType) : null;
		string join = NewLabel();
		var results = new List<string>();
		Value result = default;

		void CallAndJoin(ResolvedMethod implementation)
		{
			namedCallee = KeepsItsArguments(implementation) ? implementation : null;
			result = CallWith(state.Function(module, implementation), arguments, returnType, memory);
			namedCallee = null;

			// the call may have ended its block (a call in a try block does): the result is merged from a block of its own
			string done = NewLabel();
			Line("br label %" + done);
			StartBlock(done);
			Line("br label %" + join);
			results.Add("[ " + result.Text + ", %" + done + " ]");
		}

		string type = NewValue();
		Line(type + " = load ptr, ptr " + receiver + ", align 8" + LlvmAlias.TypePointer);
		foreach (var (implementation, implementingTypes) in targets)
		{
			string matches = "";
			foreach (var implementingType in implementingTypes)
			{
				string match = NewValue();
				Line(match + " = icmp eq ptr " + type + ", " + state.TypeInfo(module, implementingType));
				if (matches.Length != 0)
				{
					string any = NewValue();
					Line(any + " = or i1 " + matches + ", " + match);
					match = any;
				}
				matches = match;
			}

			string direct = NewLabel(), next = NewLabel();
			Line("br i1 " + matches + ", label %" + direct + ", label %" + next);
			StartBlock(direct);
			CallAndJoin(implementation);
			StartBlock(next);
		}
		Line("br label %" + ThrowLabel("throw.cast", "il2x_throw_invalid_cast"));

		StartBlock(join);
		if (memory != null || returnType.Kind == ResolvedTypeKind.Void) return result;

		string merged = NewValue();
		Line(merged + " = phi " + result.Type + " " + string.Join(", ", results));
		return new Value(merged, result.Type);
	}

	/// <summary>
	/// The constants a call gives a native function for its immediate operands ([ConstantExpected]), with null
	/// for every other parameter; null when the method has no such operand. The bridge has a function for the
	/// method with these constants, which takes the other arguments only (see <see cref="LlvmBridge"/>).
	/// </summary>
	private static long?[]? Immediates(ResolvedMethod target, IReadOnlyList<IRExpression> arguments)
	{
		if (!target.IsStatic || target.GetNativeExtern(NativeTarget.C) == null) return null;

		long?[]? immediates = null;
		for (int i = 0; i != target.ParameterTypes.Count; ++i)
		{
			if (target.ParameterTypes[i].IsNativeVector || !LlvmBridge.IsConstantExpected(target, i)) continue;

			// Deviation from .NET: there is no fallback for an immediate operand that is not a constant;
			// the C intrinsic behind the method only compiles with a literal.
			if (arguments[i] is not IRConstInt immediate)
			{
				throw new CompilationException($"Argument '{target.Definition.Parameters[i].Name}' of '{target.FullName}' must be a constant: "
					+ "it is an immediate operand of the instruction");
			}
			(immediates ??= new long?[target.ParameterTypes.Count])[i] = immediate.Value;
		}
		return immediates;
	}

	/// <summary>
	/// A call through a function pointer. The signature is the one of the call site; a pointer that IL keeps
	/// in an integer or in a data pointer (the tables of native interfaces) is called the same way. The
	/// calling conventions of IL are one convention on the x64 platforms, the only ones so far.
	/// </summary>
	private Value CallIndirect(IRCallIndirect call)
	{
		var list = new Arguments(state.NewPassing(call.Type));
		for (int i = 0; i != call.ParameterTypes.Count; ++i) Argument(list, call.Operands[i], call.ParameterTypes[i]);
		string function = Pointer(call.Function);

		// The function is native code: a collection does not wait for it to return. Only a program with
		// threads has anyone to collect meanwhile, and only then the runtime has the two functions.
		bool transition = call.GcTransition && state.Threads && state.PortableGc;
		if (transition && state.NativeCapture)
		{
			// il2x_gc_native_enter of il2x_gc.h, which is a macro there: the function that saves the
			// registers has no frame and has to be called by this function itself
			string left = NewValue();
			Line(left + " = call ptr " + state.Runtime.Function(module, "il2x_gc_native_begin") + "()");
			Line("call void " + state.Runtime.Function(module, "il2x_gc_native_capture") + "(ptr " + left + ")");
		}
		else if (transition) Line("call void " + state.Runtime.Function(module, "il2x_gc_native_enter") + "()");
		var result = CallWith(function, list, call.Type);
		if (transition) Line("call void " + state.Runtime.Function(module, "il2x_gc_native_leave") + "()");
		return result;
	}

	/// <summary>Appends an argument to the list of a call, as the callee takes a value of the type of its parameter (see <see cref="LlvmEmitState.PassedType"/>).</summary>
	private void Argument(Arguments list, IRExpression argument, ResolvedType parameterType, bool calleeKeeps = false)
	{
		var value = As(argument, parameterType);
		var passed = list.Passing.Next(parameterType);

		// a small integer is widened for a callee that relies on it, as native code may
		string attributes = state.Calls.Extension(parameterType);
		if (parameterType.Kind == ResolvedTypeKind.Struct)
		{
			string passedType = passed.Type;
			attributes = passed.Attributes;
			if (list.VectorsAt && parameterType.IsNativeVector)
			{
				// the bridge function only reads the vector: it gets the address of the value itself
				list.Add("ptr", value.Text);
				return;
			}
			if (!passed.ByAddress)
			{
				string memory = value.Text;
				bool handedOver = calleeKeeps && value.Fresh && IsRootStruct(parameterType);
				if (list.OfC && passed.Parts == null && LlvmCallRules.PairOf(passedType) is { } pair)
				{
					// the two halves as Clang names them in the function: two arguments
					string firstHalf = NewValue(), secondHalf = NewValue();
					Line(firstHalf + " = load " + pair[0] + ", ptr " + memory + ", align 1");
					Line(secondHalf + " = load " + pair[1] + ", ptr " + Offset(memory, 8) + ", align 1");
					list.Add(pair[0], firstHalf);
					list.Add(pair[1], secondHalf);
					return;
				}
				value = LoadPassed(value, passed);

				// precise roots: the callee has the value now, and the memory it came back into would keep it alive beyond that
				if (handedOver) Line("call void " + state.Runtime.Function(module, "llvm.memset.p0.i64") + "(ptr " + memory + ", i8 0, i64 " + Number(state.Layout.SizeOf(parameterType)) + ", i1 false)");
			}
			else if (value.Fresh)
			{
				value = new Value(value.Text, "ptr");
			}
			else
			{
				// the parameter is a variable of the callee, which may change it: it gets a copy
				string copy = Temporary(parameterType);
				Copy(copy, value.Text, state.Layout.SizeOf(parameterType));
				value = new Value(copy, "ptr");
			}
		}
		list.Add(value.Type + attributes, value.Text);
	}

	/// <summary>
	/// The call of a function with a list of arguments, and its result as a value of the managed type. A
	/// struct comes back into <paramref name="memory"/> when the caller names memory of the function for it.
	/// </summary>
	private Value CallWith(string function, Arguments list, ResolvedType returnType, string? memory = null)
	{
		var arguments = list.Text;
		if (returnType.Kind == ResolvedTypeKind.Void)
		{
			Line("call void " + function + "(" + arguments + ")");
			return new Value("", "void");
		}

		var returned = state.Calls.Returned(returnType);
		string passedType = returned.Type;
		if (returnType.Kind != ResolvedTypeKind.Struct)
		{
			string value = NewValue();
			Line(value + " = call " + passedType + " " + function + "(" + arguments + ")");
			return new Value(value, passedType);
		}

		// a struct comes back into memory of this function: written by the callee, or as the integer its bytes are
		memory ??= Temporary(returnType);
		if (list.VectorsAt && returnType.IsNativeVector)
		{
			Line("call void " + function + "(ptr " + memory + (arguments.Length != 0 ? ", " : "") + arguments + ")");
		}
		else if (returned.ByAddress)
		{
			Line("call void " + function + "(" + state.ReturnBuffer(returnType) + " " + memory + (arguments.Length != 0 ? ", " : "") + arguments + ")");
		}
		else
		{
			string bytes = NewValue();
			Line(bytes + " = call " + passedType + " " + function + "(" + arguments + ")");
			StorePassed(bytes, returned, memory, state.Layout.AlignOf(returnType));
		}
		return new Value(memory, state.ValueType(returnType), Fresh: true);
	}

	// ---- statements ----

	private void EmitStatement(IRStatement statement)
	{
		switch (statement)
		{
			case IRAssign assign:
			{
				StoreVariable(assign.Target, As(assign.Value, assign.Target.Type));
				break;
			}

			case IRStoreField store:
			{
				string address = FieldAddress(store.Target, store.Field, store.NullCheck, out int alignment, out string alias);
				Store(As(store.Value, store.Field.FieldType), address, alignment, alias);
				break;
			}

			case IRStoreStaticField store:
			{
				var value = As(store.Value, store.Field.FieldType);
				string address = StaticFieldAddress(store.Field, out int alignment);
				Store(value, address, alignment, StaticAlias(store.Field));
				break;
			}

			case IRStoreElement store:
			{
				string address = ElementAddress(store.Array, store.Index, store.ElementType, store.NullCheck, store.BoundsCheck);
				Store(As(store.Value, store.ElementType), address, state.Layout.AlignOf(store.ElementType), LlvmAlias.Element);
				break;
			}

			case IRStoreIndirect store:
			{
				string address = Pointer(store.Address);
				Store(As(store.Value, store.ValueType), address, IndirectAlignment(store.Address, store.ValueType));
				break;
			}

			case IREvaluate evaluate:
				Expr(evaluate.Expression);
				break;

			case IRNullCheck check:
				NullCheck(Pointer(check.Reference));
				break;

			case IRInitObject init:
			{
				string address = Pointer(init.Address);
				if (init.ValueType.Kind == ResolvedTypeKind.Struct)
				{
					Line("call void " + state.Runtime.Function(module, "llvm.memset.p0.i64") + "(ptr " + address + ", i8 0, i64 "
						+ Number(state.Layout.SizeOf(init.ValueType)) + ", i1 false)");
				}
				else
				{
					string type = state.ValueType(init.ValueType);
					Store(new Value(LlvmEmitState.Zero(type), type), address, IndirectAlignment(init.Address, init.ValueType));
				}
				break;
			}

			case IRInitArray init:
			{
				// the bytes are the memory of the elements on a little endian machine, which every target so far is
				byte[] data = init.DataField.InitialValue!;
				string constant = module.NewPrivateName("data");
				module.Globals.Append(constant).Append(" = private unnamed_addr constant ").Append(ByteArray(data)).Append(", align 8\n");
				string elements = ArrayElements(init.Array);
				Line("call void " + state.Runtime.Function(module, "llvm.memcpy.p0.p0.i64") + "(ptr " + elements + ", ptr " + constant + ", i64 "
					+ Number(data.Length) + ", i1 false)");
				break;
			}

			case IREnsureStaticInit init:
			{
				// what the constructor wrote has to be visible to a thread that sees the flag set
				string flag = NewValue(), ran = NewValue(), run = NewLabel(), done = NewLabel();
				string address = state.StaticInitFlag(module, init.Type);
				Line(flag + (state.Threads ? " = load atomic i8, ptr " + address + " acquire, align 1" : " = load i8, ptr " + address + ", align 1") + LlvmAlias.StaticInitFlag);
				Line(ran + " = icmp ne i8 " + flag + ", 0");
				Line("br i1 " + ran + ", label %" + done + ", label %" + run);
				StartBlock(run);
				Line("call void " + state.StaticInitFunction(module, init.Type) + "()");
				Line("br label %" + done);
				StartBlock(done);
				break;
			}

			case IRCopyBlock copy:
			{
				string destination = Pointer(copy.Destination), source = Pointer(copy.Source);
				var size = Int(copy.Size, types.IntPtr);
				Line("call void " + state.Runtime.Function(module, "llvm.memcpy.p0.p0.i64") + "(ptr " + destination + ", ptr " + source + ", i64 " + size.Text + ", i1 false)");
				break;
			}

			case IRInitBlock init:
			{
				string address = Pointer(init.Address);
				var value = CastTo(Stack(init.Value), sourceUnsigned: false, "i8");
				var size = Int(init.Size, types.IntPtr);
				Line("call void " + state.Runtime.Function(module, "llvm.memset.p0.i64") + "(ptr " + address + ", i8 " + value.Text + ", i64 " + size.Text + ", i1 false)");
				break;
			}

			default:
				throw LlvmEmitState.NotSupported($"'{statement.GetType().Name}' statements are");
		}
	}

	/// <summary>Constant bytes as an array of LLVM: its type and its value.</summary>
	internal static string ByteArray(byte[] data)
	{
		var builder = new StringBuilder();
		builder.Append('[').Append(Number(data.Length)).Append(" x i8] c\"");
		foreach (byte b in data)
		{
			// a letter, a digit or a space as itself; everything else as its two hexadecimal digits
			if (char.IsAsciiLetterOrDigit((char)b) || b == ' ') builder.Append((char)b);
			else builder.Append('\\').Append(b.ToString("X2", CultureInfo.InvariantCulture));
		}
		return builder.Append('"').ToString();
	}

	// ---- terminators ----

	private void EmitTerminator(IRBlock block)
	{
		switch (block.Terminator)
		{
			case IRJump jump:
				EndStatement(liveness?.DeadAfterTerminator(block));
				EmitSafepointIfBackEdge(block, jump.Target);
				Line("br label %" + BlockLabel(jump.Target));
				break;

			case IRBranch branch:
			{
				EmitSafepointIfBackEdge(block, branch.IfTrue);
				EmitSafepointIfBackEdge(block, branch.IfFalse);
				string condition = Condition(branch.Condition);
				EndStatement(liveness?.DeadAfterTerminator(block));
				Line("br i1 " + condition + ", label %" + BlockLabel(branch.IfTrue) + ", label %" + BlockLabel(branch.IfFalse));
				break;
			}

			case IRSwitch jumpTable:
			{
				var value = CastTo(Stack(jumpTable.Value), sourceUnsigned: false, "i32");
				var cases = new StringBuilder();
				for (int i = 0; i != jumpTable.Targets.Length; ++i)
				{
					cases.Append(" i32 ").Append(Number(i)).Append(", label %").Append(BlockLabel(jumpTable.Targets[i]));
				}
				EndStatement(liveness?.DeadAfterTerminator(block));
				Line("switch i32 " + value.Text + ", label %" + BlockLabel(jumpTable.Default) + " [" + cases + " ]");
				break;
			}

			case IRReturn result:
				if (result.Value == null)
				{
					Line("ret void");
				}
				else
				{
					var value = As(result.Value, method.ReturnType);
					if (method.ReturnType.Kind == ResolvedTypeKind.Struct)
					{
						var returned = state.Calls.Returned(method.ReturnType);
						string passedType = returned.Type;
						if (returned.ByAddress)
						{
							Copy("%sret", value.Text, state.Layout.SizeOf(method.ReturnType));
							Line("ret void");
							break;
						}
						value = LoadPassed(value, returned);
					}
					KeepReturned(value, method.ReturnType);
					Line("ret " + value.Type + " " + value.Text);
				}
				break;

			case IRThrow thrown:
				EmitThrow(As(thrown.Exception, types.Object).Text);
				break;

			case IRRethrow rethrow:
				EmitThrow(LoadCaught(rethrow.Handler).Text);
				break;

			case IRLeave leave:
				EndStatement(liveness?.DeadAfterTerminator(block));
				EmitLeave(block, leave.Target);
				break;

			case IREndFinally endFinally:
				EndStatement(liveness?.DeadAfterTerminator(block));
				EmitEndFinally(endFinally.Handler.Region);
				break;

			case IREndFilter endFilter:
				EmitEndFilter(endFilter);
				break;

			default:
				throw new CompilationException($"Internal error: the LLVM emitter does not know the terminator '{block.Terminator?.GetType().Name}'");
		}
	}

	/// <summary>
	/// A loop that never allocates still has to stop when another thread collects: on the way back to a block
	/// that stands at or before this one, the method asks whether a collection waits for it.
	///
	/// A program that cannot start threads has no such question. The runtime sets the flag only when it is
	/// built for threads, but the read is volatile, so LLVM keeps it even where the whole program shows that
	/// nothing writes the flag, and a loop with a volatile read in it is not vectorized.
	/// </summary>
	private void EmitSafepointIfBackEdge(IRBlock from, IRBlock to)
	{
		if (!state.PortableGc || !state.Threads || blockPositions[to] > blockPositions[from]) return;

		string requested = NewValue(), stop = NewValue(), slow = NewLabel(), next = NewLabel();
		Line(requested + " = load volatile i32, ptr " + state.Runtime.Global(module, "il2x_gc_stop_requested") + ", align 4");
		Line(stop + " = icmp ne i32 " + requested + ", 0");
		Line("br i1 " + stop + ", label %" + slow + ", label %" + next);
		StartBlock(slow);
		Line("call void " + state.Runtime.Function(module, "il2x_gc_safepoint_slow") + "()");
		Line("br label %" + next);
		StartBlock(next);
	}
}
