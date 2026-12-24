using IL2X.Core.IR;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

// Expressions: what a value is on the operand stack.
//
// An integer of up to 32 bits is an int of the JVM, and a value of a type smaller than that is always in
// the range of its type (a byte is 0 to 255, a char 0 to 65535, a bool 0 or 1): whatever brings a value
// into a variable, a parameter or a result of such a type cuts it to the type, as a store does in IL, so
// whatever reads it has nothing to do. An unsigned integer is the signed one with the same bits; the
// operations that differ for it (division, comparison, shifting right, widening) are operations of their own.
// A native integer is a long.
//
// A reference on the stack is, to the verifier of the JVM, of the class of the type the expression has,
// or of a class derived from it. Where the IR says more than the instruction that brought the value does,
// the value is cast (checkcast).
internal sealed partial class JavaMethodEmitter
{
	// ------------------------------------------------------------------ values as a type

	/// <summary>
	/// Pushes the value of the expression as a value of <paramref name="type"/>: what a variable, a
	/// parameter, a field or a result of that type takes. With <paramref name="narrow"/> false a value for a
	/// type below 32 bits is not cut to it, for a store that cuts by itself (a field, an element).
	/// </summary>
	private void EmitAs(IRExpression expression, ResolvedType type, bool narrow = true)
	{
		if (expression is IRStaticFieldAddress { Field: { InitialValue: not null } dataField } && type.IsSZArray)
		{
			// constant data where the core library takes an array (RuntimeHelpers.CreateSpanOfData)
			EmitDataArray(dataField, type);
			return;
		}
		Emit(expression);
		Fit(expression.Type, type, expression, narrow);
	}

	/// <summary>Converts the value on the stack, which is one of <paramref name="from"/>, into what <paramref name="to"/> takes.</summary>
	private void Fit(ResolvedType from, ResolvedType to, IRExpression? expression, bool narrow)
	{
		if (!code.IsReachable) return;
		if (expression is IRVariableRef { Variable: var read } && merged.TryGetValue(read, out var wider)) from = wider;
		var target = Kind(to);
		var source = Kind(from);

		switch (target)
		{
			case JavaKind.Void:
				return;

			case JavaKind.Reference:
				if (source != JavaKind.Reference) throw JavaNotSupportedException.Unsafe("a number that is used as a reference");
				if (NeedsCast(from, to, expression)) code.CheckCast(ClassForCast(to));
				else if (from.IsArray && JavaNames.Referent(to).IsInterface && expression is not IRConstNull)
				{
					// an array where an interface is declared (a T[] as an IEnumerable<T>): to the verifier an array is
					// of no interface but the two Java gives it, so it is told to forget what the reference is
					code.CheckCast("java/lang/Object");
				}
				return;

			case JavaKind.Int:
				if (source == JavaKind.Long) code.Op(Opcode.L2i);
				else if (source != JavaKind.Int) throw Mismatch(from, to);
				if (narrow && !IsWithin(source == JavaKind.Int ? from : types.Int32, to, expression)) Narrow(to);
				return;

			case JavaKind.Long:
				if (source == JavaKind.Int) code.Op(Opcode.I2l);
				else if (source != JavaKind.Long) throw Mismatch(from, to);
				return;

			case JavaKind.Float:
				if (source == JavaKind.Double) code.Op(Opcode.D2f);
				else if (source != JavaKind.Float) throw Mismatch(from, to);
				return;

			case JavaKind.Double:
				if (source == JavaKind.Float) code.Op(Opcode.F2d);
				else if (source != JavaKind.Double) throw Mismatch(from, to);
				return;
		}
	}

	private Exception Mismatch(ResolvedType from, ResolvedType to)
	{
		return Kind(from) == JavaKind.Reference
			? JavaNotSupportedException.Unsafe("a reference that is used as a number")
			: new InvalidOperationException($"a value of {from.FullName} is used where one of {to.FullName} is expected");
	}

	/// <summary>Pushes the value of the expression for an instruction that computes with <paramref name="kind"/>.</summary>
	private void EmitOperand(IRExpression expression, JavaKind kind)
	{
		Emit(expression);
		if (!code.IsReachable) return;
		var have = Kind(expression.Type);
		if (have == kind) return;
		switch (have, kind)
		{
			case (JavaKind.Int, JavaKind.Long): code.Op(Opcode.I2l); break;
			case (JavaKind.Long, JavaKind.Int): code.Op(Opcode.L2i); break;
			case (JavaKind.Float, JavaKind.Double): code.Op(Opcode.F2d); break;
			case (JavaKind.Double, JavaKind.Float): code.Op(Opcode.D2f); break;
			default: throw Mismatch(expression.Type, expression.Type);
		}
	}

	/// <summary>Cuts the int on the stack to a type below 32 bits.</summary>
	private void Narrow(ResolvedType type)
	{
		switch (JavaNames.Underlying(type).Kind)
		{
			case ResolvedTypeKind.SByte:
				code.Op(Opcode.I2b);
				break;
			case ResolvedTypeKind.Byte:
				code.PushInt(255);
				code.Op(Opcode.Iand);
				break;
			case ResolvedTypeKind.Int16:
				code.Op(Opcode.I2s);
				break;
			case ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char:
				code.Op(Opcode.I2c);
				break;
		}
	}

	/// <summary>Every value of <paramref name="from"/> is one of <paramref name="to"/>, so nothing has to be cut.</summary>
	private static bool IsWithin(ResolvedType from, ResolvedType to, IRExpression? expression)
	{
		var target = JavaNames.Underlying(to).Kind;
		long low, high;
		switch (target)
		{
			case ResolvedTypeKind.SByte: (low, high) = (sbyte.MinValue, sbyte.MaxValue); break;
			case ResolvedTypeKind.Byte: (low, high) = (byte.MinValue, byte.MaxValue); break;
			case ResolvedTypeKind.Int16: (low, high) = (short.MinValue, short.MaxValue); break;
			case ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char: (low, high) = (ushort.MinValue, ushort.MaxValue); break;

			// an int, and a bool, which the compilers of .NET only ever write as 0 or 1
			default: return true;
		}

		if (expression is IRConstInt constant) return (int)constant.Value >= low && (int)constant.Value <= high;
		return JavaNames.Underlying(from).Kind switch
		{
			ResolvedTypeKind.Boolean => true,
			ResolvedTypeKind.SByte => low <= sbyte.MinValue,
			ResolvedTypeKind.Byte => high >= byte.MaxValue,
			ResolvedTypeKind.Int16 => low <= short.MinValue && high >= short.MaxValue,
			ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char => high >= ushort.MaxValue,
			_ => false
		};
	}

	/// <summary>
	/// A reference of <paramref name="from"/> is not of the class of <paramref name="to"/> to the verifier.
	/// The verifier takes any reference where an interface or java.lang.Object is declared.
	/// </summary>
	private bool NeedsCast(ResolvedType from, ResolvedType to, IRExpression? expression)
	{
		if (expression is IRConstNull) return false;
		from = JavaNames.Referent(from);
		to = JavaNames.Referent(to);
		if (from.Kind == ResolvedTypeKind.ByRef || to.Kind == ResolvedTypeKind.ByRef) return ClassForCast(from) != ClassForCast(to);
		if (to.IsInterface) return false;
		string target = ClassForCast(to);
		if (target == "java/lang/Object") return false;

		// a value that is declared as an interface or as an object can be of any class
		if (from.IsInterface) return true;
		string source = ClassForCast(from);
		if (source == target) return false;
		if (source == "java/lang/Object") return true;
		return !from.IsAssignableTo(to);
	}

	/// <summary>The class or the array type a reference of the type is cast to.</summary>
	private string ClassForCast(ResolvedType type)
	{
		if (type.Kind == ResolvedTypeKind.Array) return names.ObjectClass(type);
		if (type.Kind == ResolvedTypeKind.FunctionPointer) return FunctionClass;
		type = JavaNames.Referent(type);
		if (type.Kind == ResolvedTypeKind.ByRef) return JavaRefs.ClassOf(JavaNames.KindOf(type.ElementType!));

		// a number is an object only in its box, which is of the class of its type
		if (!type.IsValueType || !JavaTypeEmitter.IsValueClass(state, type)) return names.ClassName(type);
		if (type.Kind != ResolvedTypeKind.Struct) state.Boxes.Add(type);
		return names.HomeClass(type);
	}

	// ------------------------------------------------------------------ expressions

	/// <summary>Pushes the value of the expression. Nothing is pushed for a call of a method without a result.</summary>
	private void Emit(IRExpression expression)
	{
		var kind = Kind(expression.Type);

		switch (expression)
		{
			case IRConstInt constant:
				if (kind == JavaKind.Long) code.PushLong(constant.Value);
				else if (kind == JavaKind.Int) code.PushInt(InRange(constant.Value, expression.Type));
				else throw Mismatch(types.Int32, expression.Type);
				break;

			case IRConstFloat constant:
				if (kind == JavaKind.Float) code.PushFloat((float)constant.Value);
				else code.PushDouble(constant.Value);
				break;

			case IRConstNull:
				code.PushNull();
				break;

			case IRConstString constant:
				code.PushString(constant.Value);
				break;

			case IRVariableRef variable:
				if (IsThisValue(expression)) EmitThisCell();
				else EmitLoadVariable(variable.Variable);
				break;

			case IRUnary unary:
				EmitUnary(unary, kind);
				break;

			case IRBinary binary:
				EmitBinary(binary, kind);
				break;

			case IRCompare:
			{
				// 1 when the comparison holds, else 0
				var holds = code.NewLabel();
				var end = code.NewLabel();
				EmitJump(expression, holds, whenTrue: true);
				code.PushInt(0);
				code.Jump(end);
				code.Mark(holds);
				code.PushInt(1);
				code.Mark(end);
				break;
			}

			case IRConvert convert:
				EmitConvert(convert);
				break;

			case IRLoadField load:
				EmitLoadField(load.Target, load.Field);
				break;

			case IRLoadStaticField load:
				EmitStaticFieldAccess(load.Field, write: false);
				break;

			case IRLoadElement load:
				EmitLoadElement(load.Array, load.Index, load.Type);
				break;

			case IRLoadIndirect load:
				EmitValueAt(load.Address, load.Type);
				break;

			// ---- the address of a place of a struct type is the object the place holds
			case IRVariableAddress address when IsStruct(address.Variable.Type):
				code.Load(SlotOf(address.Variable));
				break;
			case IRFieldAddress address when IsStruct(address.Field.FieldType):
				EmitLoadField(address.Target, address.Field);
				break;
			case IRStaticFieldAddress address when IsStruct(address.Field.FieldType):
				EmitStaticFieldAccess(address.Field, write: false);
				break;
			case IRElementAddress address when IsStruct(address.ElementType):
				EmitLoadElement(address.Array, address.Index, address.ElementType);
				break;
			case IRMultiDimElementAddress address when IsStruct(address.ElementType):
				EmitLoadElement(new MultiData(address, types.GetArrayType(address.ElementType)), new MultiIndex(address, types.Int32), address.ElementType);
				break;
			case IRUnbox unbox when IsStruct(unbox.ValueType):
				EmitUnboxed(unbox);
				break;

			case IRBox box:
				EmitBox(box);
				break;

			case IRArrayLength length:
				// an array whose type is not known here can be one of several dimensions, which the core library asks
				Emit(length.Array);
				if (length.Array.Type.IsSZArray) code.Op(Opcode.Arraylength);
				else CallExport("array.length");
				if (kind == JavaKind.Long) code.Op(Opcode.I2l);
				break;

			case IRNewArray create:
				if (!create.Type.IsSZArray) throw NotYet("Multi-dimensional arrays");
				Kind(create.Type.ElementType!);
				EmitOperand(create.Length, JavaKind.Int);
				if (IsStruct(create.Type.ElementType!))
				{
					// every element holds its object from the start
					code.InvokeStatic(names.HomeClass(create.Type.ElementType!), JavaTypeEmitter.ArrayMethod, "(I)" + names.FieldDescriptor(create.Type));
					break;
				}
				code.NewArray(names.FieldDescriptor(create.Type).Substring(1));
				break;

			case IRNewMultiDimArray create:
			{
				// the lengths, the array of the JVM with all elements, and the object that holds both
				var element = create.Type.ElementType!;
				Kind(element);
				code.PushInt(create.Rank);
				code.NewArray("I");
				for (int dimension = 0; dimension < create.Rank; ++dimension)
				{
					code.Op(Opcode.Dup);
					code.PushInt(dimension);
					EmitOperand(create.Length(dimension), JavaKind.Int);
					code.Op(Opcode.Iastore);
				}
				code.Op(Opcode.Dup);
				CallExport("multiarray.count");
				string data = names.DataDescriptor(create.Type);
				if (IsStruct(element)) code.InvokeStatic(names.HomeClass(element), JavaTypeEmitter.ArrayMethod, "(I)" + data);
				else code.NewArray(data.Substring(1));
				CallExport("multiarray.new");
				break;
			}

			case MultiData data:
				EmitMultiArray(data.Address.Array);
				code.GetField(JavaNames.MultiArrayClass, names.FieldName(MultiArrayField("Data")), "Ljava/lang/Object;");
				code.CheckCast(names.FieldDescriptor(data.Type));
				break;

			case MultiIndex index:
			{
				var address = index.Address;
				EmitMultiArray(address.Array);
				if (address.Rank <= 3)
				{
					for (int dimension = 0; dimension < address.Rank; ++dimension) EmitOperand(address.Index(dimension), JavaKind.Int);
					CallExport("multiarray.index." + address.Rank);
					break;
				}
				code.PushInt(address.Rank);
				code.NewArray("I");
				for (int dimension = 0; dimension < address.Rank; ++dimension)
				{
					code.Op(Opcode.Dup);
					code.PushInt(dimension);
					EmitOperand(address.Index(dimension), JavaKind.Int);
					code.Op(Opcode.Iastore);
				}
				CallExport("multiarray.index.n");
				break;
			}

			case IRAllocateObject:
			{
				// 'new object()' is an object of the class of System.Object, which says what .NET says of it
				string made = expression.Type == types.Object ? names.HomeClass(expression.Type) : names.ClassName(expression.Type);
				code.New(made);
				code.Op(Opcode.Dup);
				code.InvokeSpecial(made, "<init>", "()V");
				break;
			}

			case IRCall call:
				EmitCall(call);
				break;

			case IRCastClass cast:
				Emit(cast.Value);
				if (CanBeArray(cast.TargetType))
				{
					// an array of the program that implements the interface passes; for anything else the cast decides
					var passed = code.NewLabel();
					string interfaceClass = CastTarget(cast.TargetType);
					code.Op(Opcode.Dup);
					EmitTypeTest(state, code, cast.TargetType, interfaceClass);
					code.Branch(Opcode.Ifne, passed);
					code.Op(Opcode.Dup);
					code.CheckCast(interfaceClass);
					code.Op(Opcode.Pop);
					code.Mark(passed);

					// a value the verifier knows as an array is of no interface to it (see Fit)
					if (cast.Value.Type.IsArray) code.CheckCast("java/lang/Object");
				}
				else if (cast.TargetType == types.Array)
				{
					// System.Array is java.lang.Object to the JVM, so the core library looks at the object
					CallExport("array.cast");
				}
				else if (cast.TargetType is { IsArray: true, IsSZArray: false } multi)
				{
					// of that many dimensions, and with elements of the type: the core library looks at the first, the JVM at the second
					code.Op(Opcode.Dup);
					code.PushInt(multi.ArrayRank);
					CallExport("multiarray.cast");
					code.CheckCast(names.DataDescriptor(multi));
					code.Op(Opcode.Pop);
					code.CheckCast(JavaNames.MultiArrayClass);
				}
				else if (ClassForCast(cast.TargetType) != "java/lang/Object" || cast.TargetType.IsInterface) code.CheckCast(CastTarget(cast.TargetType));
				break;

			case IRIsInstance test:
			{
				// the reference when it is of the type, else null
				string target = CastTarget(test.TargetType);
				var done = code.NewLabel();
				Emit(test.Value);
				code.Op(Opcode.Dup);
				EmitTypeTest(state, code, test.TargetType, target);
				code.Branch(Opcode.Ifne, done);
				code.Op(Opcode.Pop);
				code.PushNull();
				code.Mark(done);
				if (!CanBeArray(test.TargetType)) code.CheckCast(target);
				break;
			}

			case IRTypeObject typeObject:
			{
				// the Type with the number of the type (JavaTypeTable)
				var factory = state.Types.TypeObjectFactory;
				code.PushInt(JavaTypeTable.NumberOf(state, typeObject.Described));
				code.InvokeStatic(names.HomeClass(factory.DeclaringType), names.MethodName(factory), names.MethodDescriptor(factory));
				break;
			}
			case IRLoadToken:
				throw NotYet("The handles of types, fields and methods");
			// ---- the address of any other place is an object that reads and writes it
			case IRVariableAddress address:
				if (!cells.Contains(address.Variable)) throw new InvalidOperationException($"the address of the variable {address.Variable.Name ?? address.Variable.Index.ToString()} is handed on, which the emitter did not foresee");
				code.Load(SlotOf(address.Variable));
				break;
			case IRFieldAddress address:
				EmitFieldRef(address.Target, address.Field);
				break;
			case IRStaticFieldAddress address:
				EmitFieldRef(null, address.Field);
				break;
			case IRElementAddress address:
				EmitElementRef(address.Array, address.Index, address.ElementType);
				break;
			case IRMultiDimElementAddress address:
				EmitElementRef(new MultiData(address, types.GetArrayType(address.ElementType)), new MultiIndex(address, types.Int32), address.ElementType);
				break;
			case IRUnbox unbox:
				EmitBoxRef(unbox);
				break;
			case IRFunctionPointer pointer:
				EmitFunction(pointer);
				break;
			case IRVirtualFunctionPointer pointer:
				EmitFunction(pointer);
				break;
			case IRCallIndirect:
				throw JavaNotSupportedException.Unsafe("a call through a function pointer");
			case IRCaughtException caught:
				EmitCaughtException(caught);
				break;
			case IRSizeOf:
				throw JavaNotSupportedException.Unsafe("sizeof");
			case IRLocalAlloc:
				throw JavaNotSupportedException.Unsafe("stackalloc");

			default:
				throw new InvalidOperationException($"the expression {expression.GetType().Name} is not known to the Java emitter");
		}
	}

	/// <summary>The class a cast or a type test names. A type that is an interface of .NET only (an array as IList) is not there yet.</summary>
	private string CastTarget(ResolvedType type)
	{
		Kind(type);
		if (type.IsValueType && !JavaTypeEmitter.IsValueClass(state, type)) throw NotYet($"A test for a boxed {type.FullName}");
		return ClassForCast(type);
	}

	private static int InRange(long value, ResolvedType type) => JavaNames.Underlying(type).Kind switch
	{
		ResolvedTypeKind.SByte => (sbyte)value,
		ResolvedTypeKind.Byte => (byte)value,
		ResolvedTypeKind.Int16 => (short)value,
		ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char => (ushort)value,
		_ => (int)value
	};

	// ------------------------------------------------------------------ arithmetic

	private void EmitUnary(IRUnary unary, JavaKind kind)
	{
		EmitOperand(unary.Operand, kind);
		switch (unary.Op, kind)
		{
			case (IRUnaryOp.Negate, JavaKind.Int): code.Op(Opcode.Ineg); break;
			case (IRUnaryOp.Negate, JavaKind.Long): code.Op(Opcode.Lneg); break;
			case (IRUnaryOp.Negate, JavaKind.Float): code.Op(Opcode.Fneg); break;
			case (IRUnaryOp.Negate, JavaKind.Double): code.Op(Opcode.Dneg); break;
			case (IRUnaryOp.Not, JavaKind.Int):
				code.PushInt(-1);
				code.Op(Opcode.Ixor);
				break;
			case (IRUnaryOp.Not, JavaKind.Long):
				code.PushLong(-1);
				code.Op(Opcode.Lxor);
				break;
			default: throw Mismatch(unary.Operand.Type, unary.Type);
		}
	}

	private void EmitBinary(IRBinary binary, JavaKind kind)
	{
		if (kind is not (JavaKind.Int or JavaKind.Long or JavaKind.Float or JavaKind.Double)) throw JavaNotSupportedException.Unsafe("arithmetic with references");
		bool integer = kind is JavaKind.Int or JavaKind.Long;
		if (binary.IsChecked)
		{
			if (!integer) throw Mismatch(binary.Left.Type, binary.Type);
			EmitOperand(binary.Left, kind);
			EmitOperand(binary.Right, kind);
			CallExport("checked." + binary.Op switch
			{
				IRBinaryOp.AddChecked => "add.i",
				IRBinaryOp.AddCheckedUnsigned => "add.u",
				IRBinaryOp.SubtractChecked => "sub.i",
				IRBinaryOp.SubtractCheckedUnsigned => "sub.u",
				IRBinaryOp.MultiplyChecked => "mul.i",
				_ => "mul.u"
			} + (kind == JavaKind.Int ? "4" : "8"));
			return;
		}

		// int.MinValue / -1 throws in .NET, and the JVM gives int.MinValue: the core library has the check. Not for
		// a divisor that is a constant other than -1, and not in the methods of the core library that are the check.
		if (integer && binary.Op is IRBinaryOp.Divide or IRBinaryOp.Remainder && binary.Right is not IRConstInt { Value: not -1 }
			&& method.GetNativeExport(NativeTarget.Java) is not { } ownName)
		{
			EmitOperand(binary.Left, kind);
			EmitOperand(binary.Right, kind);
			CallExport((binary.Op == IRBinaryOp.Divide ? "divide.i" : "remainder.i") + (kind == JavaKind.Int ? "4" : "8"));
			return;
		}

		// the instructions of an operation lie in the order int, long, float, double
		byte Of(byte forInt) => (byte)(forInt + (kind == JavaKind.Int ? 0 : kind == JavaKind.Long ? 1 : kind == JavaKind.Float ? 2 : 3));

		switch (binary.Op)
		{
			case IRBinaryOp.Add or IRBinaryOp.Subtract or IRBinaryOp.Multiply or IRBinaryOp.Divide or IRBinaryOp.Remainder:
				EmitOperand(binary.Left, kind);
				EmitOperand(binary.Right, kind);
				code.Op(Of(binary.Op switch
				{
					IRBinaryOp.Add => Opcode.Iadd,
					IRBinaryOp.Subtract => Opcode.Isub,
					IRBinaryOp.Multiply => Opcode.Imul,
					IRBinaryOp.Divide => Opcode.Idiv,
					_ => Opcode.Irem
				}));
				break;

			case IRBinaryOp.DivideUnsigned or IRBinaryOp.RemainderUnsigned when integer:
			{
				EmitOperand(binary.Left, kind);
				EmitOperand(binary.Right, kind);
				string name = binary.Op == IRBinaryOp.DivideUnsigned ? "divideUnsigned" : "remainderUnsigned";
				if (kind == JavaKind.Int) code.InvokeStatic("java/lang/Integer", name, "(II)I");
				else code.InvokeStatic("java/lang/Long", name, "(JJ)J");
				break;
			}

			case IRBinaryOp.And or IRBinaryOp.Or or IRBinaryOp.Xor when integer:
				EmitOperand(binary.Left, kind);
				EmitOperand(binary.Right, kind);
				code.Op((byte)((binary.Op == IRBinaryOp.And ? Opcode.Iand : binary.Op == IRBinaryOp.Or ? Opcode.Ior : Opcode.Ixor) + (kind == JavaKind.Long ? 1 : 0)));
				break;

			case IRBinaryOp.ShiftLeft or IRBinaryOp.ShiftRight or IRBinaryOp.ShiftRightUnsigned when integer:
				// the JVM takes the count modulo the width of the value, as .NET does
				EmitOperand(binary.Left, kind);
				EmitOperand(binary.Right, JavaKind.Int);
				code.Op((byte)((binary.Op == IRBinaryOp.ShiftLeft ? Opcode.Ishl : binary.Op == IRBinaryOp.ShiftRight ? Opcode.Ishr : Opcode.Iushr) + (kind == JavaKind.Long ? 1 : 0)));
				break;

			default:
				throw new InvalidOperationException($"the operation {binary.Op} has no form for {binary.Type.FullName}");
		}
	}

	private void EmitConvert(IRConvert convert)
	{
		var target = JavaNames.Underlying(convert.Type);
		var from = Kind(convert.Operand.Type);
		var to = Kind(target);
		if (from == JavaKind.Reference || to == JavaKind.Reference || target.IsPointerLike) throw JavaNotSupportedException.Unsafe("a reference that is converted to a number");
		if (convert.Checked && to is JavaKind.Int or JavaKind.Long)
		{
			EmitCheckedConvert(convert, target, from);
			return;
		}

		Emit(convert.Operand);
		bool unsignedTarget = target.Kind is ResolvedTypeKind.UInt32 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr;

		if (to is JavaKind.Float or JavaKind.Double)
		{
			switch (from)
			{
				case JavaKind.Int when convert.SourceUnsigned:
					ZeroExtend();
					code.Op(to == JavaKind.Float ? Opcode.L2f : Opcode.L2d);
					break;
				case JavaKind.Int:
					code.Op(to == JavaKind.Float ? Opcode.I2f : Opcode.I2d);
					break;
				case JavaKind.Long when convert.SourceUnsigned:
					CallExport("convert.u8.r8");
					if (to == JavaKind.Float) code.Op(Opcode.D2f);
					break;
				case JavaKind.Long:
					code.Op(to == JavaKind.Float ? Opcode.L2f : Opcode.L2d);
					break;
				case JavaKind.Float:
					if (to == JavaKind.Double) code.Op(Opcode.F2d);
					break;
				default:
					if (to == JavaKind.Float) code.Op(Opcode.D2f);
					break;
			}
			return;
		}

		if (from is JavaKind.Float or JavaKind.Double)
		{
			// the JVM gives the nearest number of the type for a value that does not fit and 0 for a NaN, as .NET does
			if (target.Kind is ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr)
			{
				if (from == JavaKind.Float) code.Op(Opcode.F2d);
				CallExport("convert.r8.u8");
			}
			else if (target.Kind == ResolvedTypeKind.UInt32)
			{
				code.Op(from == JavaKind.Float ? Opcode.F2l : Opcode.D2l);
				code.PushLong(uint.MaxValue);
				code.InvokeStatic("java/lang/Math", "min", "(JJ)J");
				code.PushLong(0);
				code.InvokeStatic("java/lang/Math", "max", "(JJ)J");
				code.Op(Opcode.L2i);
			}
			else if (to == JavaKind.Long)
			{
				code.Op(from == JavaKind.Float ? Opcode.F2l : Opcode.D2l);
			}
			else
			{
				code.Op(from == JavaKind.Float ? Opcode.F2i : Opcode.D2i);
				Narrow(target);
			}
			return;
		}

		if (to == JavaKind.Long)
		{
			// to an unsigned integer of 64 bits the 32 bits are taken as they are, to a signed one with their sign
			if (from == JavaKind.Int)
			{
				if (unsignedTarget) ZeroExtend();
				else code.Op(Opcode.I2l);
			}
			return;
		}

		if (from == JavaKind.Long) code.Op(Opcode.L2i);
		if (!IsWithin(from == JavaKind.Int ? convert.Operand.Type : types.Int32, target, convert.Operand)) Narrow(target);
	}

	/// <summary>A conversion that throws OverflowException when the type has no such value: a method of the core library.</summary>
	private void EmitCheckedConvert(IRConvert convert, ResolvedType target, JavaKind from)
	{
		Emit(convert.Operand);
		string source;
		switch (from)
		{
			case JavaKind.Int:
				// an unsigned integer of 32 bits is itself as a long
				if (convert.SourceUnsigned) ZeroExtend();
				else code.Op(Opcode.I2l);
				source = "i8";
				break;
			case JavaKind.Long:
				source = convert.SourceUnsigned ? "u8" : "i8";
				break;
			case JavaKind.Float:
				code.Op(Opcode.F2d);
				source = "r8";
				break;
			default:
				source = "r8";
				break;
		}

		string to = target.Kind switch
		{
			ResolvedTypeKind.SByte => "i1",
			ResolvedTypeKind.Byte => "u1",
			ResolvedTypeKind.Int16 => "i2",
			ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char => "u2",
			ResolvedTypeKind.Int32 => "i4",
			ResolvedTypeKind.UInt32 => "u4",
			ResolvedTypeKind.Int64 or ResolvedTypeKind.IntPtr => "i8",
			ResolvedTypeKind.UInt64 or ResolvedTypeKind.UIntPtr => "u8",
			_ => throw Mismatch(convert.Operand.Type, target)
		};
		if (source == to) return;
		CallExport("checked." + source + "." + to);
	}

	/// <summary>The int on the stack as a long with its 32 bits and nothing above them.</summary>
	private void ZeroExtend()
	{
		code.Op(Opcode.I2l);
		code.PushLong(uint.MaxValue);
		code.Op(Opcode.Land);
	}

	// An element of an array of several dimensions is an element of the array of the JVM that holds all of
	// them (IL2X.Runtime.MultiArray). These two stand for that array and for the position in it, so that an
	// access is written by the code that writes the access of an element of T[].
	private sealed class MultiData(IRMultiDimElementAddress address, ResolvedType type) : IRExpression(type)
	{
		public IRMultiDimElementAddress Address => address;
	}

	private sealed class MultiIndex(IRMultiDimElementAddress address, ResolvedType type) : IRExpression(type)
	{
		public IRMultiDimElementAddress Address => address;
	}

	private ResolvedField MultiArrayField(string name)
	{
		return types.GetCoreType("IL2X.Runtime", "MultiArray").FindField(name)
			?? throw new CompilationException($"The core library does not define IL2X.Runtime.MultiArray.{name}");
	}

	/// <summary>Pushes an array of several dimensions as the object of the class it is.</summary>
	private void EmitMultiArray(IRExpression array)
	{
		Emit(array);
		if (code.IsReachable && ClassForCast(array.Type) != JavaNames.MultiArrayClass) code.CheckCast(JavaNames.MultiArrayClass);
	}

	/// <summary>Calls a method of the core library the emitter needs for an operation the JVM has no instruction for.</summary>
	private void CallExport(string name)
	{
		var helper = state.Export(name);
		code.InvokeStatic(names.HomeClass(helper.DeclaringType), names.MethodName(helper), names.MethodDescriptor(helper));
	}

	// ------------------------------------------------------------------ conditions

	/// <summary>Jumps to the label when the condition is true (or, with <paramref name="whenTrue"/> false, when it is not) and goes on otherwise.</summary>
	private void EmitJump(IRExpression condition, Label target, bool whenTrue)
	{
		if (condition is IRCompare compare)
		{
			EmitCompareJump(compare, target, whenTrue);
			return;
		}

		if (condition is IRIsInstance test)
		{
			Emit(test.Value);
			EmitTypeTest(state, code, test.TargetType, CastTarget(test.TargetType));
			code.Branch(whenTrue ? Opcode.Ifne : Opcode.Ifeq, target);
			return;
		}

		var kind = Kind(condition.Type);
		Emit(condition);
		switch (kind)
		{
			case JavaKind.Int:
				code.Branch(whenTrue ? Opcode.Ifne : Opcode.Ifeq, target);
				break;
			case JavaKind.Long:
				code.PushLong(0);
				code.Op(Opcode.Lcmp);
				code.Branch(whenTrue ? Opcode.Ifne : Opcode.Ifeq, target);
				break;
			case JavaKind.Reference:
				code.Branch(whenTrue ? Opcode.Ifnonnull : Opcode.Ifnull, target);
				break;
			default:
				throw new InvalidOperationException($"a value of {condition.Type.FullName} is used as a condition");
		}
	}

	private static bool IsZero(IRExpression expression) => expression is IRConstInt { Value: 0 };

	/// <summary>The value is never negative as an int, so an unsigned comparison of it is the signed one.</summary>
	private static bool IsNeverNegative(IRExpression expression)
	{
		if (expression is IRConstInt constant) return constant.Value is >= 0 and <= int.MaxValue;
		if (expression is IRArrayLength) return true;
		return JavaNames.Underlying(expression.Type).Kind is ResolvedTypeKind.Boolean or ResolvedTypeKind.Byte or ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char;
	}

	private void EmitCompareJump(IRCompare compare, Label target, bool whenTrue)
	{
		var left = compare.Left;
		var right = compare.Right;
		var op = compare.Op;
		bool unsigned = compare.Unsigned;
		var leftKind = Kind(left.Type);
		var rightKind = Kind(right.Type);

		// ---- references: equal or not; "above null" is how IL writes "not null"
		if (leftKind == JavaKind.Reference || rightKind == JavaKind.Reference)
		{
			// two references to one place are two objects here
			if (IsPlaceRef(left.Type) || IsPlaceRef(right.Type)) throw NotYet("References to places (ref) that are compared");
			if (leftKind != rightKind) throw JavaNotSupportedException.Unsafe("a reference that is compared with a number");
			bool equal;
			if (op == IRCompareOp.Equal) equal = true;
			else if (op == IRCompareOp.NotEqual) equal = false;
			else if (unsigned && op == IRCompareOp.Greater && right is IRConstNull) equal = false;
			else if (unsigned && op == IRCompareOp.Less && left is IRConstNull) equal = false;
			else if (unsigned && op == IRCompareOp.LessOrEqual && right is IRConstNull) equal = true;
			else if (unsigned && op == IRCompareOp.GreaterOrEqual && left is IRConstNull) equal = true;
			else throw JavaNotSupportedException.Unsafe("references that are compared by their addresses");
			bool jumpWhenEqual = equal == whenTrue;

			if (right is IRConstNull || left is IRConstNull)
			{
				var value = right is IRConstNull ? left : right;
				if (value is IRIsInstance test)
				{
					Emit(test.Value);
					EmitTypeTest(state, code, test.TargetType, CastTarget(test.TargetType));
					code.Branch(jumpWhenEqual ? Opcode.Ifeq : Opcode.Ifne, target);
					return;
				}
				Emit(value);
				code.Branch(jumpWhenEqual ? Opcode.Ifnull : Opcode.Ifnonnull, target);
				return;
			}
			Emit(left);
			Emit(right);
			code.Branch(jumpWhenEqual ? Opcode.IfAcmpeq : Opcode.IfAcmpne, target);
			return;
		}

		// ---- floating point: the comparison instruction is the one that gives a NaN the answer IL asks for
		if (leftKind is JavaKind.Float or JavaKind.Double || rightKind is JavaKind.Float or JavaKind.Double)
		{
			var kind = leftKind == JavaKind.Double || rightKind == JavaKind.Double ? JavaKind.Double : JavaKind.Float;
			EmitOperand(left, kind);
			EmitOperand(right, kind);

			// "unsigned" means: true when one of the two is a NaN. The instruction ending in g gives 1 for a NaN, the one in l gives -1.
			bool nanIsAbove = op switch
			{
				IRCompareOp.Less or IRCompareOp.LessOrEqual => !unsigned,
				IRCompareOp.Greater or IRCompareOp.GreaterOrEqual => unsigned,
				_ => true
			};
			code.Op(kind == JavaKind.Double ? (nanIsAbove ? Opcode.Dcmpg : Opcode.Dcmpl) : (nanIsAbove ? Opcode.Fcmpg : Opcode.Fcmpl));
			code.Branch(AgainstZero(op, whenTrue), target);
			return;
		}

		// ---- a comparison of a comparison with 0 is that comparison, or its opposite
		if (leftKind == JavaKind.Int && op is IRCompareOp.Equal or IRCompareOp.NotEqual && IsZero(right) && left is IRCompare or IRIsInstance)
		{
			EmitJump(left, target, whenTrue == (op == IRCompareOp.NotEqual));
			return;
		}

		// ---- integers
		if (op is IRCompareOp.Equal or IRCompareOp.NotEqual) unsigned = false;
		if (unsigned && IsZero(right) && op is IRCompareOp.Greater or IRCompareOp.LessOrEqual)
		{
			// above 0 is "not 0" for an unsigned number
			op = op == IRCompareOp.Greater ? IRCompareOp.NotEqual : IRCompareOp.Equal;
			unsigned = false;
		}

		if (leftKind == JavaKind.Long || rightKind == JavaKind.Long)
		{
			EmitOperand(left, JavaKind.Long);
			if (unsigned) FlipSign(JavaKind.Long);
			EmitOperand(right, JavaKind.Long);
			if (unsigned) FlipSign(JavaKind.Long);
			code.Op(Opcode.Lcmp);
			code.Branch(AgainstZero(op, whenTrue), target);
			return;
		}

		if (unsigned && IsNeverNegative(left) && IsNeverNegative(right)) unsigned = false;
		if (!unsigned && IsZero(right))
		{
			Emit(left);
			code.Branch(AgainstZero(op, whenTrue), target);
			return;
		}

		EmitIntForCompare(left, unsigned);
		EmitIntForCompare(right, unsigned);
		byte branch = op switch
		{
			IRCompareOp.Equal => Opcode.IfIcmpeq,
			IRCompareOp.NotEqual => Opcode.IfIcmpne,
			IRCompareOp.Less => Opcode.IfIcmplt,
			IRCompareOp.LessOrEqual => Opcode.IfIcmple,
			IRCompareOp.Greater => Opcode.IfIcmpgt,
			_ => Opcode.IfIcmpge
		};
		code.Branch(whenTrue ? branch : Opcode.Opposite(branch), target);
	}

	/// <summary>
	/// An int for a comparison. Two unsigned numbers are in the order of the signed numbers they become
	/// when the highest bit of each is turned around.
	/// </summary>
	private void EmitIntForCompare(IRExpression expression, bool unsigned)
	{
		if (unsigned && expression is IRConstInt constant)
		{
			code.PushInt((int)constant.Value ^ int.MinValue);
			return;
		}
		Emit(expression);
		if (unsigned) FlipSign(JavaKind.Int);
	}

	private void FlipSign(JavaKind kind)
	{
		if (kind == JavaKind.Long)
		{
			code.PushLong(long.MinValue);
			code.Op(Opcode.Lxor);
		}
		else
		{
			code.PushInt(int.MinValue);
			code.Op(Opcode.Ixor);
		}
	}

	/// <summary>The jump that compares the int on the stack with 0.</summary>
	private static byte AgainstZero(IRCompareOp op, bool whenTrue)
	{
		byte branch = op switch
		{
			IRCompareOp.Equal => Opcode.Ifeq,
			IRCompareOp.NotEqual => Opcode.Ifne,
			IRCompareOp.Less => Opcode.Iflt,
			IRCompareOp.LessOrEqual => Opcode.Ifle,
			IRCompareOp.Greater => Opcode.Ifgt,
			_ => Opcode.Ifge
		};
		return whenTrue ? branch : Opcode.Opposite(branch);
	}
}
