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
internal sealed class LlvmMethodEmitter
{
	/// <summary>An operand: a constant or the name of a value ('%v12', '@symbol'), and its LLVM type.</summary>
	private readonly record struct Value(string Text, string Type);

	private const string ThrowNullLabel = "throw.null";
	private const string ThrowIndexLabel = "throw.index";

	private readonly LlvmEmitState state;
	private readonly LlvmModule module;
	private readonly ResolvedMethod method;
	private readonly IRMethod body;
	private readonly TypeSystemContext types;
	private readonly bool zeroLocals;

	/// <summary>The entry block: the slots of the variables and what they start with.</summary>
	private readonly StringBuilder entry = new();
	private readonly StringBuilder code = new();
	private readonly Dictionary<IRVariable, string> slots = [];

	// Where each block stands in the method. A loop has a jump to a block that stands at or before the one
	// it comes from, whatever the order is; the ids of the blocks do not give that order.
	private readonly Dictionary<IRBlock, int> blockPositions = [];

	private int nextValue;
	private int nextLabel;
	private bool throwsNull;
	private bool throwsIndex;

	private LlvmMethodEmitter(LlvmEmitState state, LlvmModule module, ResolvedMethod method)
	{
		this.state = state;
		this.module = module;
		this.method = method;
		body = method.Body!;
		types = state.Types;
		zeroLocals = body.InitLocals && !state.Program.Optimization.DisableStackNulling;
	}

	/// <summary>Appends the function of the method to the module.</summary>
	public static void Emit(LlvmEmitState state, LlvmModule module, ResolvedMethod method)
	{
		string function = new LlvmMethodEmitter(state, module, method).Emit();
		module.Define(state.Names.Method(method));
		module.Functions.Append(function);
	}

	private string Emit()
	{
		if (body.Regions.Count != 0) throw LlvmEmitState.NotSupported("Exception handling (try, catch and finally) is");

		string name = state.Names.Method(method);
		string signature = state.Signature(method, name, named: true);

		for (int i = 0; i != body.Blocks.Count; ++i) blockPositions.Add(body.Blocks[i], i);
		foreach (var block in body.Blocks)
		{
			StartBlock(BlockLabel(block));
			foreach (var statement in block.Statements) EmitStatement(statement);
			EmitTerminator(block);
		}

		// what the checks of the method jump to: one call for all of them, away from the code that runs
		if (throwsNull) EmitThrowBlock(ThrowNullLabel, "il2x_throw_null_reference");
		if (throwsIndex) EmitThrowBlock(ThrowIndexLabel, "il2x_throw_index_out_of_range");

		var output = new StringBuilder();
		output.Append("\n; ").Append(method.FullName.ReplaceLineEndings(" ")).Append('\n');
		output.Append("define ").Append(signature).Append(" #0 {\n");
		output.Append("entry:\n").Append(entry);
		output.Append("  br label %").Append(BlockLabel(body.Blocks[0])).Append('\n');
		output.Append(code);
		output.Append("}\n");
		return output.ToString();
	}

	// ---- text ----

	private void Line(string text) => code.Append("  ").Append(text).Append('\n');

	private void StartBlock(string label) => code.Append(label).Append(":\n");

	private string NewValue() => "%v" + Number(nextValue++);

	private string NewLabel() => "n" + Number(nextLabel++);

	private static string BlockLabel(IRBlock block) => "B" + Number(block.Id);

	private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

	private void EmitThrowBlock(string label, string helper)
	{
		StartBlock(label);
		Line("call void " + state.Runtime.Function(module, helper) + "() #1");
		Line("unreachable");
	}

	// ---- variables ----

	/// <summary>The stack slot of a variable, created in the entry block when the variable is first met.</summary>
	private string Slot(IRVariable variable)
	{
		if (slots.TryGetValue(variable, out string? slot)) return slot;

		string type = state.ValueType(variable.Type);
		string alignment = Number(state.Layout.AlignOf(variable.Type));
		slot = variable.Kind switch
		{
			IRVariableKind.Parameter => "%arg",
			IRVariableKind.Local => "%loc",
			IRVariableKind.Temp => "%tmp",
			_ => "%slot"
		} + Number(variable.Index);
		entry.Append("  ").Append(slot).Append(" = alloca ").Append(type).Append(", align ").Append(alignment).Append('\n');

		if (variable.Kind == IRVariableKind.Parameter)
		{
			entry.Append("  store ").Append(type).Append(" %p").Append(Number(variable.Index)).Append(", ptr ").Append(slot)
				.Append(", align ").Append(alignment).Append('\n');
		}
		else if (zeroLocals && variable.Kind == IRVariableKind.Local)
		{
			// Locals follow InitLocals. Temporaries and stack slots are always written before they are read.
			entry.Append("  store ").Append(type).Append(' ').Append(LlvmEmitState.Zero(type)).Append(", ptr ").Append(slot)
				.Append(", align ").Append(alignment).Append('\n');
		}

		slots.Add(variable, slot);
		return slot;
	}

	// ---- memory ----

	private Value Load(string address, ResolvedType type, int alignment)
	{
		string valueType = state.ValueType(type);
		string result = NewValue();
		Line(result + " = load " + valueType + ", ptr " + address + ", align " + Number(alignment));
		return new Value(result, valueType);
	}

	private void Store(Value value, string address, int alignment)
	{
		Line("store " + value.Type + " " + value.Text + ", ptr " + address + ", align " + Number(alignment));
	}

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
		Line("br i1 " + isNull + ", label %" + ThrowNullLabel + ", label %" + next);
		StartBlock(next);
		throwsNull = true;
	}

	/// <summary>The address of an instance field of an object or of a value behind an address.</summary>
	private string FieldAddress(IRExpression target, ResolvedField field, bool nullCheck)
	{
		var declaringType = field.DeclaringType;

		// a field of a struct held in a variable
		if (target is IRVariableAddress address && address.Variable.Type == declaringType)
		{
			return Offset(Slot(address.Variable), state.Layout.FieldOffset(field));
		}
		if (target.Type == declaringType && declaringType.IsValueType)
		{
			throw LlvmEmitState.NotSupported($"Values of struct types ({declaringType.FullName}) are");
		}

		string pointer = Pointer(target);
		if (nullCheck) NullCheck(pointer);
		return Offset(pointer, state.Layout.FieldOffset(field));
	}

	/// <summary>The address of an element of an array, behind the checks .NET makes in their order: the array for null, then the index.</summary>
	private string ElementAddress(IRExpression array, IRExpression index, ResolvedType elementType, bool nullCheck, bool boundsCheck)
	{
		if (!array.Type.IsSZArray && array.Type.IsArray) throw LlvmEmitState.NotSupported("Multi-dimensional arrays are");

		string reference = Pointer(array);
		var position = CastTo(Stack(index), sourceUnsigned: false, "i64");
		if (nullCheck) NullCheck(reference);

		if (boundsCheck)
		{
			// (native uint)index < (native uint)length: one comparison that also catches a negative index
			string length = NewValue(), wide = NewValue(), inRange = NewValue(), next = NewLabel();
			Line(length + " = load i32, ptr " + Offset(reference, LlvmLayout.ArrayLengthOffset) + ", align 4");
			Line(wide + " = sext i32 " + length + " to i64");
			Line(inRange + " = icmp ult i64 " + position.Text + ", " + wide);
			Line("br i1 " + inRange + ", label %" + next + ", label %" + ThrowIndexLabel);
			StartBlock(next);
			throwsIndex = true;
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

	/// <summary>
	/// What a cast of C does to a value: integers are cut off or widened, with zeros when the type they have
	/// is unsigned and with their sign otherwise; addresses and integers turn into each other.
	/// </summary>
	private Value CastTo(Value value, bool sourceUnsigned, string target)
	{
		if (value.Type == target) return value;
		if (value.Type is "float" or "double" || target is "float" or "double")
		{
			throw LlvmEmitState.NotSupported("Floating point numbers are");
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

		return CastTo(Expr(value), LlvmEmitState.IsUnsigned(value.Type), targetType);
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

	private Value Expr(IRExpression expression)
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
				if (type is "float" or "double") throw LlvmEmitState.NotSupported("Floating point numbers are");
				return new Value(Number(Wrap(constant.Value, Bits(type))), type);
			}

			case IRConstFloat:
				throw LlvmEmitState.NotSupported("Floating point numbers are");

			case IRConstNull:
				return new Value("null", "ptr");

			case IRConstString constant:
				return new Value(state.Strings.Reference(module, constant.Value), "ptr");

			case IRVariableRef reference:
				return Load(Slot(reference.Variable), reference.Variable.Type, state.Layout.AlignOf(reference.Variable.Type));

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
				return Load(FieldAddress(load.Target, load.Field, load.NullCheck), load.Field.FieldType, state.Layout.AlignOf(load.Field.FieldType));

			case IRFieldAddress address:
				return new Value(FieldAddress(address.Target, address.Field, address.NullCheck), "ptr");

			case IRLoadStaticField load:
				return Load(state.StaticField(module, load.Field), load.Field.FieldType, state.Layout.AlignOf(load.Field.FieldType));

			case IRStaticFieldAddress address:
				return new Value(state.StaticField(module, address.Field), "ptr");

			case IRLoadElement load:
				return Load(ElementAddress(load.Array, load.Index, load.Type, load.NullCheck, load.BoundsCheck), load.Type, state.Layout.AlignOf(load.Type));

			case IRElementAddress address:
				return new Value(ElementAddress(address.Array, address.Index, address.ElementType, address.NullCheck, address.BoundsCheck), "ptr");

			case IRArrayLength length:
			{
				string array = Pointer(length.Array);
				if (length.NullCheck) NullCheck(array);
				string result = NewValue();
				Line(result + " = load i32, ptr " + Offset(array, LlvmLayout.ArrayLengthOffset) + ", align 4");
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
			{
				string result = NewValue();
				Line(result + " = call ptr " + state.Runtime.Function(module, "il2x_new_object") + "(ptr " + state.TypeInfo(module, allocation.Type) + ")");
				return new Value(result, "ptr");
			}

			case IRLoadToken token:
				throw new CompilationException($"Metadata tokens are not supported (typeof and reflection): {token.Description}");

			default:
				throw LlvmEmitState.NotSupported($"'{expression.GetType().Name}' expressions are");
		}
	}

	private Value Unary(IRUnary unary)
	{
		var type = unary.Type;
		if (type.IsFloatingPoint) throw LlvmEmitState.NotSupported("Floating point numbers are");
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

		if (type.IsFloatingPoint) throw LlvmEmitState.NotSupported("Floating point numbers are");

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

			// checked arithmetic goes through the runtime, which throws OverflowException
			case IRBinaryOp.AddChecked: return Runtime("il2x_add_ovf_" + Suffix(signed: true));
			case IRBinaryOp.AddCheckedUnsigned: return Runtime("il2x_add_ovf_" + Suffix(signed: false));
			case IRBinaryOp.SubtractChecked: return Runtime("il2x_sub_ovf_" + Suffix(signed: true));
			case IRBinaryOp.SubtractCheckedUnsigned: return Runtime("il2x_sub_ovf_" + Suffix(signed: false));
			case IRBinaryOp.MultiplyChecked: return Runtime("il2x_mul_ovf_" + Suffix(signed: true));
			case IRBinaryOp.MultiplyCheckedUnsigned: return Runtime("il2x_mul_ovf_" + Suffix(signed: false));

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

		Value Shift(string instruction)
		{
			string count = ShiftCount(binary.Right, valueType);
			string result = NewValue();
			Line(result + " = " + instruction + " " + valueType + " " + left.Text + ", " + count);
			return new Value(result, valueType);
		}

		// native int uses the 64 bit helpers of the division, which are as wide
		string Width(bool signed) => (signed ? "i" : "u") + (type.Kind == ResolvedTypeKind.Int32 ? "32" : "64");

		string Suffix(bool signed) => type.Kind switch
		{
			ResolvedTypeKind.Int32 => signed ? "i32" : "u32",
			ResolvedTypeKind.Int64 => signed ? "i64" : "u64",
			_ => signed ? "native_int" : "native_uint"
		};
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

		if (leftType.IsFloatingPoint || rightType.IsFloatingPoint) throw LlvmEmitState.NotSupported("Floating point numbers are");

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
		if (value.Type is "float" or "double") throw LlvmEmitState.NotSupported("Floating point numbers are");
		string result = NewValue();
		Line(result + " = icmp ne " + value.Type + " " + value.Text + ", " + LlvmEmitState.Zero(value.Type));
		return result;
	}

	private Value Convert(IRConvert convert)
	{
		var target = convert.Type;
		var source = convert.Operand;
		string targetType = state.ValueType(target);

		// addresses convert through native int
		var sourceType = IsReferenceOrAddress(source.Type) ? types.IntPtr : source.Type.StackType;
		if (sourceType.IsFloatingPoint || target.IsFloatingPoint) throw LlvmEmitState.NotSupported("Floating point numbers are");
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
			var wide = CastTo(value, convert.SourceUnsigned, "i64");
			string function = convert.SourceUnsigned ? "il2x_conv_ovf_u64" : "il2x_conv_ovf_i64";
			string result = NewValue();
			Line(result + " = call i64 " + state.Runtime.Function(module, function) + "(i64 " + wide.Text + ", i32 " + Number(range) + ")");
			return CastTo(new Value(result, "i64"), sourceUnsigned: false, targetType);
		}

		// converting to an unsigned type zero extends: the value on the stack is taken as unsigned first
		return CastTo(value, LlvmEmitState.IsUnsigned(target), targetType);
	}

	// ---- calls ----

	private Value Call(IRCall call)
	{
		var target = call.Method;
		if (call.Kind != IRCallKind.Direct) throw LlvmEmitState.NotSupported("Calls of virtual and interface methods are");

		var arguments = call.Operands;
		var builder = new StringBuilder();
		int first = 0;

		string function;
		if (target.GetNativeExtern(NativeTarget.C) != null)
		{
			function = state.Bridge.Function(module, target);
		}
		else if (target.IntrinsicName == RuntimeIntrinsics.StringAllocate)
		{
			function = state.Strings.AllocateFunction(module);
		}
		else if (LlvmEmitState.HasFunction(target))
		{
			function = state.Function(module, target);
		}
		else
		{
			throw new CompilationException($"'{target.FullName}' has no body and is not mapped to a native function with [NativeExtern]");
		}

		if (!target.IsStatic)
		{
			first = 1;
			string receiver = Pointer(arguments[0]);
			if (call.NullCheck) NullCheck(receiver);
			builder.Append("ptr ").Append(receiver);
		}

		for (int i = first; i != arguments.Length; ++i)
		{
			var argument = As(arguments[i], target.ParameterTypes[i - first]);
			if (i != 0) builder.Append(", ");
			builder.Append(argument.Type).Append(' ').Append(argument.Text);
		}

		string returnType = state.ValueType(target.ReturnType);
		if (returnType == "void")
		{
			Line("call void " + function + "(" + builder + ")");
			return new Value("", "void");
		}

		string result = NewValue();
		Line(result + " = call " + returnType + " " + function + "(" + builder + ")");
		return new Value(result, returnType);
	}

	// ---- statements ----

	private void EmitStatement(IRStatement statement)
	{
		switch (statement)
		{
			case IRAssign assign:
			{
				var value = As(assign.Value, assign.Target.Type);
				Store(value, Slot(assign.Target), state.Layout.AlignOf(assign.Target.Type));
				break;
			}

			case IRStoreField store:
			{
				string address = FieldAddress(store.Target, store.Field, store.NullCheck);
				Store(As(store.Value, store.Field.FieldType), address, state.Layout.AlignOf(store.Field.FieldType));
				break;
			}

			case IRStoreStaticField store:
			{
				var value = As(store.Value, store.Field.FieldType);
				Store(value, state.StaticField(module, store.Field), state.Layout.AlignOf(store.Field.FieldType));
				break;
			}

			case IRStoreElement store:
			{
				string address = ElementAddress(store.Array, store.Index, store.ElementType, store.NullCheck, store.BoundsCheck);
				Store(As(store.Value, store.ElementType), address, state.Layout.AlignOf(store.ElementType));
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
				if (!init.Array.Type.IsSZArray) throw LlvmEmitState.NotSupported("Multi-dimensional arrays are");

				// the bytes are the memory of the elements on a little endian machine, which every target so far is
				byte[] data = init.DataField.InitialValue!;
				string constant = module.NewPrivateName("data");
				module.Globals.Append(constant).Append(" = private unnamed_addr constant ").Append(ByteArray(data)).Append(", align 8\n");
				string elements = Offset(Pointer(init.Array), LlvmLayout.ArrayHeaderSize);
				Line("call void " + state.Runtime.Function(module, "llvm.memcpy.p0.p0.i64") + "(ptr " + elements + ", ptr " + constant + ", i64 "
					+ Number(data.Length) + ", i1 false)");
				break;
			}

			case IREnsureStaticInit init:
			{
				// what the constructor wrote has to be visible to a thread that sees the flag set
				string flag = NewValue(), ran = NewValue(), run = NewLabel(), done = NewLabel();
				string address = state.StaticInitFlag(module, init.Type);
				Line(flag + (state.Threads ? " = load atomic i8, ptr " + address + " acquire, align 1" : " = load i8, ptr " + address + ", align 1"));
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
				EmitSafepointIfBackEdge(block, jump.Target);
				Line("br label %" + BlockLabel(jump.Target));
				break;

			case IRBranch branch:
			{
				EmitSafepointIfBackEdge(block, branch.IfTrue);
				EmitSafepointIfBackEdge(block, branch.IfFalse);
				string condition = Condition(branch.Condition);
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
					Line("ret " + value.Type + " " + value.Text);
				}
				break;

			case IRThrow thrown:
			{
				var exception = As(thrown.Exception, types.Object);
				Line("call void " + state.Runtime.Function(module, "il2x_throw") + "(ptr " + exception.Text + ") #1");
				Line("unreachable");
				break;
			}

			default:
				throw LlvmEmitState.NotSupported($"'{block.Terminator?.GetType().Name}' (exception handling) is");
		}
	}

	/// <summary>
	/// A loop that never allocates still has to stop when another thread collects: on the way back to a block
	/// that stands at or before this one, the method asks whether a collection waits for it.
	/// </summary>
	private void EmitSafepointIfBackEdge(IRBlock from, IRBlock to)
	{
		if (!state.PortableGc || blockPositions[to] > blockPositions[from]) return;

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
