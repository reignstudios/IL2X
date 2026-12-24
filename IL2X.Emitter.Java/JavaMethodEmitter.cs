using IL2X.Core.IR;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>
/// Writes the code of one method: the IR of the compiler as instructions of the JVM.
///
/// Every method with code is a static method of the class of its type; an instance method takes its
/// object as the first parameter. So a call of a method by name is the same instruction for every kind of
/// method, a method that is not virtual is never overridden by one of the same name in a derived class,
/// and a method of a type that is a class of Java (System.String) has a place. A call through an object
/// (a virtual method, a method of an interface) goes to a method of the object's class that calls the
/// static one (see <see cref="JavaTypeEmitter"/>).
///
/// An IR variable is one local variable of the JVM with one type. The values of a statement are on the
/// operand stack while it runs, and the stack is empty between two statements, which is what lets every
/// block begin with an empty stack.
/// </summary>
internal sealed partial class JavaMethodEmitter
{
	private readonly JavaEmitState state;
	private readonly JavaNames names;
	private readonly TypeSystemContext types;
	private readonly ResolvedMethod method;
	private readonly IRMethod body;
	private readonly CodeBuilder code;

	private readonly Dictionary<IRVariable, int> slots = [];
	private readonly Dictionary<IRBlock, Label> labels = [];

	// A temp is assigned once and used only in the block that assigns it, so the temps of one block can
	// have the local variables the temps of the block before had: a list of variables for each type.
	private readonly Dictionary<string, List<int>> tempPool = new(StringComparer.Ordinal);
	private readonly Dictionary<string, int> tempsInUse = new(StringComparer.Ordinal);
	private readonly List<IRVariable> tempsOfBlock = [];

	/// <summary>The method is an instance method of a primitive type or an enum: its first parameter is the value, not a reference to it.</summary>
	private readonly bool thisByValue;

	private JavaMethodEmitter(JavaEmitState state, ResolvedMethod method, CodeBuilder code)
	{
		this.state = state;
		this.method = method;
		this.code = code;
		names = state.Names;
		types = state.Types;
		body = method.Body!;
		thisByValue = !method.IsStatic && JavaNames.PassesThisByValue(method.DeclaringType);
	}

	/// <summary>Adds the static method that holds the code of <paramref name="method"/> to the class.</summary>
	public static void Emit(JavaEmitState state, ClassWriter writer, ResolvedMethod method)
	{
		string name = state.Names.MethodName(method);
		string descriptor = state.Names.MethodDescriptor(method);
		int access = method.IsStaticConstructor ? Access.Static : Access.Public | Access.Static;
		var code = writer.AddMethod(access, name, descriptor);

		try
		{
			new JavaMethodEmitter(state, method, code).EmitBody();
		}
		catch (JavaNotSupportedException exception)
		{
			if (state.Strict)
			{
				state.Diagnostics.Error(exception.Message, method.FullName);
				return;
			}

			// as the compiler does for IL it cannot compile: the method throws when it is called
			state.Diagnostics.Warning(exception.Message + " (throws NotSupportedException when reached)", method.FullName);
			++state.NotCompiled;
			code = writer.RestartMethod(code, name, descriptor);
			code.New("java/lang/UnsupportedOperationException");
			code.Op(Opcode.Dup);
			code.PushString(exception.Message + ": " + method.FullName);
			code.InvokeSpecial("java/lang/UnsupportedOperationException", "<init>", "(Ljava/lang/String;)V");
			code.Throw();
		}
		catch (ClassFileLimitException exception)
		{
			state.Diagnostics.Error("A class file of the JVM has no room for this method: " + exception.Message, method.FullName);
		}
		catch (CompilationException exception)
		{
			state.Diagnostics.Error(exception.Message, method.FullName);
		}
		catch (InvalidOperationException exception)
		{
			state.Diagnostics.Error("Internal error of the Java emitter: " + exception.Message, method.FullName);
		}
	}

	private static JavaNotSupportedException NotYet(string what) => new(what);

	private void EmitBody()
	{
		if (body.Regions.Count != 0) throw NotYet("Exception handlers (try, catch, finally)");

		for (int i = 0; i < body.Parameters.Count; ++i) slots.Add(body.Parameters[i], code.Parameter(i));
		foreach (var block in body.Blocks) labels.Add(block, code.NewBlockLabel());

		for (int i = 0; i < body.Blocks.Count; ++i)
		{
			var block = body.Blocks[i];
			code.Mark(labels[block]);

			foreach (var temp in tempsOfBlock) slots.Remove(temp);
			tempsOfBlock.Clear();
			tempsInUse.Clear();

			foreach (var statement in block.Statements) EmitStatement(statement);
			EmitTerminator(block.Terminator, i + 1 < body.Blocks.Count ? body.Blocks[i + 1] : null);
		}
	}

	// ------------------------------------------------------------------ types and variables

	/// <summary>How the JVM computes with a value of the type. Refuses the types this target has no values of.</summary>
	private static JavaKind Kind(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Struct: throw NotYet("Structs");
			case ResolvedTypeKind.ByRef: throw NotYet("References to variables (ref, out, in)");
			case ResolvedTypeKind.FunctionPointer: throw NotYet("Delegates and function pointers");
			case ResolvedTypeKind.Pointer: throw JavaNotSupportedException.Unsafe("pointers");
			case ResolvedTypeKind.Array when !type.IsSZArray: throw NotYet("Multi-dimensional arrays");
		}
		return JavaNames.KindOf(type);
	}

	private int SlotOf(IRVariable variable)
	{
		if (slots.TryGetValue(variable, out int slot)) return slot;

		Kind(variable.Type);
		string descriptor = names.Descriptor(variable.Type);
		if (variable.Kind == IRVariableKind.Temp)
		{
			if (!tempPool.TryGetValue(descriptor, out var pool)) tempPool.Add(descriptor, pool = []);
			int used = tempsInUse.GetValueOrDefault(descriptor);
			if (used == pool.Count) pool.Add(code.DeclareLocal(descriptor));
			slot = pool[used];
			tempsInUse[descriptor] = used + 1;
			tempsOfBlock.Add(variable);
		}
		else
		{
			slot = code.DeclareLocal(descriptor);
		}
		slots.Add(variable, slot);
		return slot;
	}

	private bool IsThisValue(IRExpression expression)
	{
		return thisByValue && expression is IRVariableRef { Variable: var variable } && variable == body.Parameters[0];
	}

	// ------------------------------------------------------------------ statements

	private void EmitStatement(IRStatement statement)
	{
		switch (statement)
		{
			case IRAssign assign:
				if (IsIncrement(assign, out int amount))
				{
					code.Increment(SlotOf(assign.Target), amount);
					break;
				}
				EmitAs(assign.Value, assign.Target.Type);
				code.Store(SlotOf(assign.Target));
				break;

			case IRStoreStaticField store:
				EmitAs(store.Value, store.Field.FieldType, narrow: false);
				EmitStaticFieldAccess(store.Field, write: true);
				break;

			case IRStoreField store:
				EmitFieldTarget(store.Target, store.Field);
				EmitAs(store.Value, store.Field.FieldType, narrow: false);
				code.PutField(names.ClassName(store.Field.DeclaringType), names.FieldName(store.Field), names.FieldDescriptor(store.Field.FieldType));
				break;

			case IRStoreElement store:
				EmitStoreElement(store.Array, store.Index, store.Value, store.ElementType);
				break;

			case IRStoreIndirect store:
				EmitStoreAt(store.Address, store.Value, store.ValueType);
				break;

			case IREvaluate evaluate:
				Emit(evaluate.Expression);
				if (code.IsReachable && Kind(evaluate.Expression.Type) != JavaKind.Void) code.PopValue();
				break;

			case IRNullCheck check:
				Emit(check.Reference);
				EmitNullCheckOfTop(keep: false);
				break;

			case IRInitObject init:
				EmitStoreAt(init.Address, Zero(init.ValueType), init.ValueType);
				break;

			case IRInitArray init:
				EmitInitArray(init);
				break;

			case IREnsureStaticInit:
				// Nothing: the JVM runs the static constructor of a class (<clinit>) before the first
				// instruction that reads or writes a static field of it, calls a static method of it or
				// creates an object of it, and every member of a type is a static member of its class here.
				break;

			case IRCopyBlock or IRInitBlock:
				throw JavaNotSupportedException.Unsafe("memory that is copied or filled through pointers");

			default:
				throw new InvalidOperationException($"the statement {statement.GetType().Name} is not known to the Java emitter");
		}
	}

	/// <summary><c>x = x + constant</c> on an int variable, which the JVM has an instruction for.</summary>
	private bool IsIncrement(IRAssign assign, out int amount)
	{
		amount = 0;
		if (assign.Target.Type.Kind != ResolvedTypeKind.Int32 || assign.Value is not IRBinary { Op: IRBinaryOp.Add or IRBinaryOp.Subtract } binary) return false;
		if (binary.Left is not IRVariableRef { Variable: var read } || read != assign.Target || binary.Right is not IRConstInt constant) return false;
		long value = binary.Op == IRBinaryOp.Add ? constant.Value : -constant.Value;
		if (value is < short.MinValue or > short.MaxValue || Kind(constant.Type) != JavaKind.Int) return false;
		amount = (int)value;
		return true;
	}

	private IRExpression Zero(ResolvedType type)
	{
		return Kind(type) switch
		{
			JavaKind.Reference => new IRConstNull(type),
			JavaKind.Float or JavaKind.Double => new IRConstFloat(0, type),
			_ => new IRConstInt(0, type)
		};
	}

	/// <summary>Takes the reference on top of the stack and throws when it is null; with <paramref name="keep"/> the reference stays.</summary>
	private void EmitNullCheckOfTop(bool keep)
	{
		if (keep) code.Op(Opcode.Dup);
		code.InvokeVirtual("java/lang/Object", "getClass", "()Ljava/lang/Class;");
		code.Op(Opcode.Pop);
	}

	/// <summary>
	/// The constant data of an array initializer. A class file has no place for bytes: the data is text,
	/// one character for each byte, in pieces a class file can hold, and a method of the core library puts
	/// the elements together (IL2X.Runtime.ArrayData).
	/// </summary>
	private void EmitInitArray(IRInitArray init)
	{
		if (init.Array.Type is not { IsSZArray: true } arrayType) throw NotYet("Initializers of multi-dimensional arrays");
		Kind(arrayType.ElementType!);
		char element = names.FieldDescriptor(arrayType.ElementType!)[0];
		int size = element switch
		{
			'Z' or 'B' => 1,
			'C' or 'S' => 2,
			'I' or 'F' => 4,
			'J' or 'D' => 8,
			_ => throw new CompilationException($"An array of {arrayType.ElementType!.FullName} cannot be filled from constant data")
		};

		var filler = state.Export("array.fill." + element);
		byte[] data = init.DataField.InitialValue ?? throw new CompilationException($"The field {init.DataField.FullName} has no constant data");
		int length = data.Length - data.Length % size;

		int start = 0;
		while (start < length)
		{
			// as many elements as a text of a class file holds: a byte takes one or two bytes there
			int end = start, encoded = 0;
			while (end < length)
			{
				int next = 0;
				for (int i = 0; i < size; ++i) next += data[end + i] is 0 or >= 0x80 ? 2 : 1;
				if (encoded + next > ConstantPool.MostTextBytes) break;
				encoded += next;
				end += size;
			}

			var text = new char[end - start];
			for (int i = 0; i < text.Length; ++i) text[i] = (char)data[start + i];

			EmitAs(init.Array, filler.ParameterTypes[0]);
			code.PushString(new string(text));
			code.PushInt(start / size);
			code.InvokeStatic(names.HomeClass(filler.DeclaringType), names.MethodName(filler), names.MethodDescriptor(filler));
			start = end;
		}
	}

	// ------------------------------------------------------------------ terminators

	private void EmitTerminator(IRTerminator terminator, IRBlock? next)
	{
		switch (terminator)
		{
			case IRJump jump:
				if (jump.Target != next) code.Jump(labels[jump.Target]);
				break;

			case IRBranch branch:
				if (branch.IfTrue == branch.IfFalse)
				{
					Emit(branch.Condition);
					if (code.IsReachable) code.PopValue();
					if (branch.IfTrue != next) code.Jump(labels[branch.IfTrue]);
				}
				else if (branch.IfTrue == next)
				{
					EmitJump(branch.Condition, labels[branch.IfFalse], whenTrue: false);
				}
				else
				{
					EmitJump(branch.Condition, labels[branch.IfTrue], whenTrue: true);
					if (branch.IfFalse != next) code.Jump(labels[branch.IfFalse]);
				}
				break;

			case IRSwitch @switch:
			{
				EmitOperand(@switch.Value, JavaKind.Int);
				var cases = new List<KeyValuePair<int, Label>>(@switch.Targets.Length);
				for (int i = 0; i < @switch.Targets.Length; ++i) cases.Add(new KeyValuePair<int, Label>(i, labels[@switch.Targets[i]]));
				code.Switch(cases, labels[@switch.Default]);
				break;
			}

			case IRReturn @return:
				if (@return.Value != null) EmitAs(@return.Value, method.ReturnType);
				code.Return();
				break;

			case IRThrow @throw:
				Emit(@throw.Exception);
				if (!@throw.Exception.Type.IsAssignableTo(types.Exception)) code.CheckCast("java/lang/Throwable");
				code.Throw();
				break;

			case IRRethrow or IRLeave or IREndFinally or IREndFilter:
				throw NotYet("Exception handlers (try, catch, finally)");

			default:
				throw new InvalidOperationException($"the terminator {terminator.GetType().Name} is not known to the Java emitter");
		}
	}

	// ------------------------------------------------------------------ fields, elements and what addresses name

	private void EmitStaticFieldAccess(ResolvedField field, bool write)
	{
		if (field.IsThreadStatic) throw NotYet("Thread static fields");
		if (field.InitialValue != null) throw NotYet("Constant data that is read where it lies");
		var owner = field.DeclaringType;
		if (owner.IsInterface) throw NotYet("Static fields of interfaces");

		string descriptor = names.FieldDescriptor(field.FieldType);
		if (write)
		{
			code.PutStatic(names.HomeClass(owner), names.FieldName(field), descriptor);
		}
		else
		{
			Kind(field.FieldType);
			code.GetStatic(names.HomeClass(owner), names.FieldName(field), descriptor);
			MaskLoaded(field.FieldType);
		}
	}

	/// <summary>Pushes the object a field is read from or written to.</summary>
	private void EmitFieldTarget(IRExpression target, ResolvedField field)
	{
		var owner = field.DeclaringType;
		if (owner.IsValueType) throw NotYet("Structs");
		if (names.IsJavaClass(owner)) throw new CompilationException($"{field.FullName}: a type that is a class of Java cannot have instance fields");
		EmitAs(target, owner);
	}

	private void EmitLoadField(IRExpression target, ResolvedField field)
	{
		EmitFieldTarget(target, field);
		Kind(field.FieldType);
		code.GetField(names.ClassName(field.DeclaringType), names.FieldName(field), names.FieldDescriptor(field.FieldType));
		MaskLoaded(field.FieldType);
	}

	/// <summary>A byte is a signed byte to the JVM: what is read from a field or an array is made 0 to 255 again.</summary>
	private void MaskLoaded(ResolvedType type)
	{
		if (JavaNames.Underlying(type).Kind != ResolvedTypeKind.Byte) return;
		code.PushInt(255);
		code.Op(Opcode.Iand);
	}

	/// <summary>Pushes an array, as the array type the JVM needs to see for the element instructions.</summary>
	private char EmitArray(IRExpression array, ResolvedType elementType)
	{
		Emit(array);
		if (array.Type.IsSZArray)
		{
			Kind(array.Type.ElementType!);
			return names.FieldDescriptor(array.Type.ElementType!)[0];
		}

		// typed as System.Array or as an object: the instruction says what the elements are
		Kind(elementType);
		string descriptor = "[" + names.FieldDescriptor(elementType);
		code.CheckCast(descriptor);
		return descriptor[1];
	}

	private void EmitLoadElement(IRExpression array, IRExpression index, ResolvedType elementType)
	{
		char element = EmitArray(array, elementType);
		EmitOperand(index, JavaKind.Int);
		code.Op(element switch
		{
			'Z' or 'B' => Opcode.Baload,
			'C' => Opcode.Caload,
			'S' => Opcode.Saload,
			'I' => Opcode.Iaload,
			'J' => Opcode.Laload,
			'F' => Opcode.Faload,
			'D' => Opcode.Daload,
			_ => Opcode.Aaload
		});

		if (element == 'B') MaskLoaded(elementType);
		else if (element is 'L' or '[' && code.IsReachable && NeedsCast(array.Type.IsSZArray ? array.Type.ElementType! : elementType, elementType, null))
			code.CheckCast(ClassForCast(elementType));
	}

	private void EmitStoreElement(IRExpression array, IRExpression index, IRExpression value, ResolvedType elementType)
	{
		char element = EmitArray(array, elementType);
		EmitOperand(index, JavaKind.Int);
		EmitAs(value, array.Type.IsSZArray ? array.Type.ElementType! : elementType, narrow: false);
		code.Op(element switch
		{
			'Z' or 'B' => Opcode.Bastore,
			'C' => Opcode.Castore,
			'S' => Opcode.Sastore,
			'I' => Opcode.Iastore,
			'J' => Opcode.Lastore,
			'F' => Opcode.Fastore,
			'D' => Opcode.Dastore,
			_ => Opcode.Aastore
		});
	}

	/// <summary>
	/// Pushes the value an address names. The JVM has no addresses: this covers the addresses that are used
	/// where they are made (a variable, a field, an element, the value an instance method of a primitive
	/// type was called on).
	/// </summary>
	private void EmitValueAt(IRExpression address, ResolvedType valueType)
	{
		switch (address)
		{
			case IRVariableAddress variable:
				Kind(variable.Variable.Type);
				code.Load(SlotOf(variable.Variable));
				Fit(variable.Variable.Type, valueType, null, narrow: true);
				break;
			case IRVariableRef when IsThisValue(address):
				code.Load(slots[body.Parameters[0]]);
				break;
			case IRStaticFieldAddress field:
				EmitStaticFieldAccess(field.Field, write: false);
				break;
			case IRFieldAddress field:
				EmitLoadField(field.Target, field.Field);
				break;
			case IRElementAddress element:
				EmitLoadElement(element.Array, element.Index, element.ElementType);
				break;
			default:
				if (!address.Type.IsPointerLike)
				{
					// a value where an address is expected: the value itself
					EmitAs(address, valueType);
					break;
				}
				throw NotYet("References to variables (ref, out, in)");
		}
	}

	private void EmitStoreAt(IRExpression address, IRExpression value, ResolvedType valueType)
	{
		switch (address)
		{
			case IRVariableAddress variable:
				EmitAs(value, variable.Variable.Type);
				code.Store(SlotOf(variable.Variable));
				break;
			case IRVariableRef when IsThisValue(address):
				throw new CompilationException($"{method.FullName} assigns to the value it was called on, which a method of a primitive type cannot do on the Java target");
			case IRStaticFieldAddress field:
				EmitAs(value, field.Field.FieldType, narrow: false);
				EmitStaticFieldAccess(field.Field, write: true);
				break;
			case IRFieldAddress field:
				EmitFieldTarget(field.Target, field.Field);
				EmitAs(value, field.Field.FieldType, narrow: false);
				code.PutField(names.ClassName(field.Field.DeclaringType), names.FieldName(field.Field), names.FieldDescriptor(field.Field.FieldType));
				break;
			case IRElementAddress element:
				EmitStoreElement(element.Array, element.Index, value, element.ElementType);
				break;
			default:
				throw NotYet("References to variables (ref, out, in)");
		}
	}
}
