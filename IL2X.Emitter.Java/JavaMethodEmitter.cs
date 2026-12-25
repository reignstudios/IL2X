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

		// [MethodImpl(MethodImplOptions.Synchronized)] on a static method: the lock is the one of the class,
		// which is the lock a synchronized static method of Java takes
		bool synchronized = method.Definition.IsSynchronized;
		if (synchronized && method.IsStatic) access |= Access.Synchronized;
		var code = writer.AddMethod(access, name, descriptor);
		if (IsSpanOverMemory(method))
		{
			// every call of it is written by EmitSpanOverMemory, or is unsafe code where it stands
			code.New("java/lang/UnsupportedOperationException");
			code.Op(Opcode.Dup);
			code.InvokeSpecial("java/lang/UnsupportedOperationException", "<init>", "()V");
			code.Throw();
			return;
		}

		try
		{
			var emitter = new JavaMethodEmitter(state, method, code);
			if (synchronized && !method.IsStatic) throw NotYet("Instance methods marked MethodImplOptions.Synchronized");
			if (method.Body == null) emitter.EmitDelegateInvoke();
			else emitter.EmitBody();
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
		for (int i = 0; i < body.Parameters.Count; ++i) slots.Add(body.Parameters[i], code.Parameter(i));
		foreach (var block in body.Blocks) labels.Add(block, code.NewBlockLabel());

		Label? guarded = null;
		if (method.IsStaticConstructor)
		{
			guarded = code.NewLabel();
			code.Mark(guarded);
		}

		FindStructUses();
		EmitStructEntry();
		if (HasHandlers) PrepareRegions();

		// (the handler of a lock statement is not written: FindLocks)
		var written = lockHandlerBlocks.Count == 0 ? body.Blocks : body.Blocks.Where(block => !lockHandlerBlocks.Contains(block)).ToList();
		for (int i = 0; i < written.Count; ++i)
		{
			var block = written[i];
			var entered = lockEntries.GetValueOrDefault(block);
			if (entered != null)
			{
				// what stands in front of the instruction that takes the monitor is not yet in the lock
				BeginItem(entered.Parent, entered.ParentHandler);
			}
			else if (HasHandlers)
			{
				BeginItem(block.Region, block.Handler, block);
			}
			code.Mark(labels[block]);

			foreach (var temp in tempsOfBlock) slots.Remove(temp);
			tempsOfBlock.Clear();
			tempsInUse.Clear();

			foreach (var statement in block.Statements)
			{
				if (entered != null && statement == lockCode[entered].Enter) EmitLockEnter(entered, block);
				else EmitStatement(statement);
			}
			EmitTerminator(block, i + 1 < written.Count ? written[i + 1] : null);
		}
		if (HasHandlers) EmitPads();
		if (guarded != null) EmitStaticConstructorGuard(guarded);
	}

	/// <summary>
	/// What a static constructor does with an exception that leaves it: it throws the
	/// TypeInitializationException of its type, which the core library makes and keeps
	/// (<c>exception.cctor</c>). The entry is the last of the table: every handler of the constructor itself
	/// comes first.
	/// </summary>
	private void EmitStaticConstructorGuard(Label start)
	{
		var end = code.NewLabel();
		code.Mark(end);
		var handler = code.NewLabel();
		code.MarkHandler(handler, null);
		code.PushString(method.DeclaringType.FullName);
		code.PushString(names.HomeClass(method.DeclaringType).Replace('/', '.'));
		CallExport("exception.cctor");
		code.CheckCast("java/lang/Throwable");
		code.Throw();
		code.AddHandler(start, end, handler, null);
	}

	// ------------------------------------------------------------------ types and variables

	/// <summary>How the JVM computes with a value of the type. Refuses the types this target has no values of.</summary>
	private static JavaKind Kind(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.ByRef when type.ElementType is { IsPointerLike: false }: return JavaKind.Reference;
			case ResolvedTypeKind.ByRef: throw JavaNotSupportedException.Unsafe("a reference to a reference or to a pointer");
			case ResolvedTypeKind.Pointer: throw JavaNotSupportedException.Unsafe("pointers");
		}
		return JavaNames.KindOf(type);
	}

	private int SlotOf(IRVariable variable)
	{
		if (slots.TryGetValue(variable, out int slot)) return slot;

		Kind(variable.Type);
		string descriptor = names.Descriptor(TypeOf(variable));

		// a variable of a struct type holds an object of its own; one that is a reference to a struct holds what it is
		// given; one whose address goes somewhere is the object such a reference is (JavaRefs)
		bool owns = IsStruct(variable.Type);
		bool cell = cells.Contains(variable);
		int Declare() => owns ? code.DeclareInstance(names.HomeClass(variable.Type))
			: cell ? code.DeclareInstance(JavaRefs.Require(state, Kind(variable.Type)))
			: code.DeclareLocal(descriptor);

		if (variable.Kind == IRVariableKind.Temp)
		{
			string key = owns ? "own " + descriptor : cell ? "cell " + Kind(variable.Type) : descriptor;
			if (!tempPool.TryGetValue(key, out var pool)) tempPool.Add(key, pool = []);
			int used = tempsInUse.GetValueOrDefault(key);
			if (used == pool.Count) pool.Add(Declare());
			slot = pool[used];
			tempsInUse[key] = used + 1;
			tempsOfBlock.Add(variable);
		}
		else
		{
			slot = Declare();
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
				if (memory.GetValueOrDefault(assign.Target) != null) break;
				if (cells.Contains(assign.Target))
				{
					EmitStoreVariable(assign.Target, assign.Value);
					break;
				}
				if (IsIncrement(assign, out int amount))
				{
					code.Increment(SlotOf(assign.Target), amount);
					break;
				}
				if (IsStruct(assign.Target.Type))
				{
					code.Load(SlotOf(assign.Target));
					EmitAs(assign.Value, assign.Target.Type);
					EmitSet(assign.Target.Type);
					break;
				}
				EmitAs(assign.Value, TypeOf(assign.Target));
				code.Store(SlotOf(assign.Target));
				break;

			case IRStoreStaticField store:
				if (IsStruct(store.Field.FieldType))
				{
					EmitStaticFieldAccess(store.Field, write: false);
					EmitAs(store.Value, store.Field.FieldType);
					EmitSet(store.Field.FieldType);
					break;
				}
				EmitAs(store.Value, store.Field.FieldType, narrow: false);
				EmitStaticFieldAccess(store.Field, write: true);
				break;

			case IRStoreField store:
				EmitStoreField(store.Target, store.Field, store.Value);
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
				if (IsStruct(init.ValueType))
				{
					Emit(init.Address);
					if (code.IsReachable) code.InvokeVirtual(names.HomeClass(init.ValueType), JavaTypeEmitter.ClearMethod, "()V");
					break;
				}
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
		if (init.Array.Type is not { IsArray: true } arrayType) throw NotYet("An array initializer for a value that is not declared as an array");
		Kind(arrayType.ElementType!);
		byte[] data = init.DataField.InitialValue ?? throw new CompilationException($"The field {init.DataField.FullName} has no constant data");
		var filler = state.Export("array.fill." + names.FieldDescriptor(arrayType.ElementType!)[0]);
		if (arrayType.IsSZArray)
		{
			EmitFill(state, code, arrayType.ElementType!, data, () => EmitAs(init.Array, filler.ParameterTypes[0]));
			return;
		}

		// several dimensions: the constant data is in the order of the array that holds all elements
		EmitFill(state, code, arrayType.ElementType!, data, () =>
		{
			EmitMultiArray(init.Array);
			code.GetField(JavaNames.MultiArrayClass, names.FieldName(MultiArrayField("Data")), "Ljava/lang/Object;");
			code.CheckCast(names.FieldDescriptor(filler.ParameterTypes[0]));
		});
	}

	/// <summary>The bytes one element of an array takes in the constant data of the program.</summary>
	private static int DataSize(JavaEmitState state, ResolvedType elementType)
	{
		return state.Names.FieldDescriptor(elementType)[0] switch
		{
			'Z' or 'B' => 1,
			'C' or 'S' => 2,
			'I' or 'F' => 4,
			'J' or 'D' => 8,
			_ => throw new CompilationException($"An array of {elementType.FullName} cannot be filled from constant data")
		};
	}

	/// <summary>
	/// Writes the code that fills an array from constant data: the data is text constants of the class, as
	/// many elements in each as a text of a class file holds, and a method of the core library reads them.
	/// </summary>
	private static void EmitFill(JavaEmitState state, CodeBuilder code, ResolvedType elementType, byte[] data, Action pushArray)
	{
		var names = state.Names;
		char element = names.FieldDescriptor(elementType)[0];
		int size = DataSize(state, elementType);
		var filler = state.Export("array.fill." + element);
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

			pushArray();
			code.PushString(new string(text));
			code.PushInt(start / size);
			code.InvokeStatic(names.HomeClass(filler.DeclaringType), names.MethodName(filler), names.MethodDescriptor(filler));
			start = end;
		}
	}

	/// <summary>
	/// Pushes an array with the constant data of a field, for a span over data of the program
	/// (RuntimeHelpers.CreateSpan, which is what the C# compiler writes for a ReadOnlySpan of constants).
	/// The data is no memory to this target: the class of the method gets a static method that makes the
	/// array at its first call and keeps it. A span over it cannot be written to, so every call may share it.
	/// </summary>
	private void EmitDataArray(ResolvedField dataField, ResolvedType arrayType)
	{
		var elementType = arrayType.ElementType!;
		Kind(elementType);
		string descriptor = names.FieldDescriptor(arrayType);
		string home = names.HomeClass(method.DeclaringType);
		if (!state.DataArrays.TryGetValue((home, dataField, descriptor), out string? name))
		{
			var writer = state.ClassOf(method.DeclaringType) ?? throw new CompilationException($"{method.FullName}: the type of the method has no class");
			name = "$data$" + state.DataArrays.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
			state.DataArrays.Add((home, dataField, descriptor), name);

			byte[] data = dataField.InitialValue!;
			writer.AddField(Access.Private | Access.Static, name, descriptor);
			var made = writer.AddMethod(Access.Private | Access.Static, name, "()" + descriptor);
			int array = made.DeclareLocal(descriptor);
			var make = made.NewBlockLabel();
			made.GetStatic(home, name, descriptor);
			made.Store(array);
			made.Load(array);
			made.Branch(Opcode.Ifnull, make);
			made.Load(array);
			made.Return();
			made.Mark(make);
			made.PushInt(data.Length / DataSize(state, elementType));
			made.NewArray(descriptor.Substring(1));
			made.Store(array);
			EmitFill(state, made, elementType, data, () => made.Load(array));
			made.Load(array);
			made.PutStatic(home, name, descriptor);
			made.Load(array);
			made.Return();
		}
		code.InvokeStatic(home, name, "()" + descriptor, method.DeclaringType.IsInterface);
	}

	// ------------------------------------------------------------------ terminators

	private void EmitTerminator(IRBlock block, IRBlock? next)
	{
		var terminator = block.Terminator;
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

			case IRRethrow rethrow:
				code.Load(regionCode[rethrow.Handler.Region].Exception);
				code.Throw();
				break;

			case IRLeave leave:
				EmitLeave(block, leave, next);
				break;

			case IREndFinally end:
				EmitEndFinally(end);
				break;

			case IREndFilter end:
				EmitEndFilter(end);
				break;

			default:
				throw new InvalidOperationException($"the terminator {terminator.GetType().Name} is not known to the Java emitter");
		}
	}

	// ------------------------------------------------------------------ fields, elements and what addresses name

	private void EmitStaticFieldAccess(ResolvedField field, bool write)
	{
		if (field.InitialValue != null) throw NotYet("Constant data that is read where it lies");
		var owner = field.DeclaringType;
		if (owner.IsInterface) throw NotYet("Static fields of interfaces");

		string descriptor = names.FieldDescriptor(field.FieldType);
		if (field.IsThreadStatic)
		{
			// a field of the object the calling thread has for the thread static fields of the type
			string holder = JavaRefs.RequireThreadStatics(state, owner);
			code.InvokeStatic(holder, JavaRefs.ThreadStaticsGet, "()L" + holder + ";");
			if (write)
			{
				// the value is on the stack already, and the object belongs under it
				if (descriptor is "J" or "D")
				{
					code.Op(Opcode.DupX2);
					code.Op(Opcode.Pop);
				}
				else
				{
					code.Op(Opcode.Swap);
				}
				code.PutField(holder, names.FieldName(field), descriptor);
			}
			else
			{
				Kind(field.FieldType);
				code.GetField(holder, names.FieldName(field), descriptor);
				MaskLoaded(field.FieldType);
			}
			return;
		}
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
		if (names.IsJavaClass(owner)) throw new CompilationException($"{field.FullName}: a type that is a class of Java cannot have instance fields");
		if (owner.InlineArrayLength > 0) throw NotYet("The field of an inline array that is used by its name");
		if (IsStruct(owner))
		{
			// the struct itself or a reference to it: both are the object
			if (JavaNames.Referent(target.Type) != owner) throw JavaNotSupportedException.Unsafe("a field that is reached through a pointer");
			Emit(target);
			return;
		}
		if (owner.IsValueType) throw new InvalidOperationException($"the field {field.FullName} of a number is reached like one of an object");
		EmitAs(target, owner);
	}

	private void EmitStoreField(IRExpression target, ResolvedField field, IRExpression value)
	{
		if (JavaNames.PassesThisByValue(field.DeclaringType))
		{
			// the one field of a number is the number
			EmitStoreAt(target, value, field.DeclaringType);
			return;
		}

		EmitFieldTarget(target, field);
		string owner = names.ClassName(field.DeclaringType);
		if (IsStruct(field.FieldType))
		{
			if (code.IsReachable) code.GetField(owner, names.FieldName(field), names.FieldDescriptor(field.FieldType));
			EmitAs(value, field.FieldType);
			EmitSet(field.FieldType);
			return;
		}
		EmitAs(value, field.FieldType, narrow: false);
		code.PutField(owner, names.FieldName(field), names.FieldDescriptor(field.FieldType));
	}

	private void EmitLoadField(IRExpression target, ResolvedField field)
	{
		if (JavaNames.PassesThisByValue(field.DeclaringType))
		{
			// the one field of a number is the number
			EmitValueAt(target, field.DeclaringType);
			return;
		}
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
		string descriptor = JavaNames.IsArrayInterface(elementType) ? "[Ljava/lang/Object;" : "[" + names.FieldDescriptor(elementType);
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
		if (IsStruct(elementType))
		{
			// the element keeps its object and takes the value
			code.Op(Opcode.Aaload);
			EmitAs(value, elementType);
			EmitSet(elementType);
			return;
		}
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
		if (IsStruct(valueType))
		{
			// the address of a struct is its object, and so is its value
			EmitAs(address, valueType);
			return;
		}

		switch (address)
		{
			case IRUnbox unbox:
				EmitNumberIn(unbox);
				Fit(unbox.ValueType, valueType, null, narrow: true);
				break;
			case IRVariableAddress variable:
				Kind(variable.Variable.Type);
				EmitLoadVariable(variable.Variable);
				Fit(variable.Variable.Type, valueType, null, narrow: true);
				break;
			case IRVariableRef when IsThisValue(address):
				EmitLoadVariable(body.Parameters[0]);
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
			case IRMultiDimElementAddress element:
				EmitLoadElement(new MultiData(element, types.GetArrayType(element.ElementType)), new MultiIndex(element, types.Int32), element.ElementType);
				break;
			default:
				if (!address.Type.IsPointerLike)
				{
					// a value where an address is expected: the value itself
					EmitAs(address, valueType);
					break;
				}

				// a reference that came from somewhere else: an object that reads the place
				var kind = Kind(valueType);
				Emit(address);
				if (!code.IsReachable) break;
				code.InvokeVirtual(JavaRefs.Require(state, kind), JavaRefs.Get, JavaRefs.GetDescriptor(kind));
				if (kind == JavaKind.Reference) CastFromObject(valueType);
				else MaskLoaded(valueType);
				break;
		}
	}

	/// <summary>The reference on the stack is declared as an object and is one of the type: says so to the JVM.</summary>
	private void CastFromObject(ResolvedType type)
	{
		if (!code.IsReachable || type.IsInterface) return;
		string wanted = ClassForCast(type);
		if (wanted != "java/lang/Object") code.CheckCast(wanted);
	}

	/// <summary>Pushes the value of a variable.</summary>
	private void EmitLoadVariable(IRVariable variable)
	{
		code.Load(SlotOf(variable));
		if (!cells.Contains(variable)) return;

		var kind = Kind(variable.Type);
		code.GetField(JavaRefs.ClassOf(kind), JavaRefs.ValueField, JavaRefs.ValueDescriptor(kind));
		if (kind == JavaKind.Reference) CastFromObject(TypeOf(variable));
	}

	/// <summary>Gives a variable that is no struct a value.</summary>
	private void EmitStoreVariable(IRVariable variable, IRExpression value)
	{
		if (!cells.Contains(variable))
		{
			EmitAs(value, TypeOf(variable));
			code.Store(SlotOf(variable));
			return;
		}

		var kind = Kind(variable.Type);
		code.Load(SlotOf(variable));
		EmitAs(value, TypeOf(variable));
		code.PutField(JavaRefs.ClassOf(kind), JavaRefs.ValueField, JavaRefs.ValueDescriptor(kind));
	}

	/// <summary>The bytes of an integer type below 32 bits; 0 for any other type.</summary>
	private static int SizeBelowInt(ResolvedType type)
	{
		return JavaNames.Underlying(type).Kind switch
		{
			ResolvedTypeKind.Boolean or ResolvedTypeKind.SByte or ResolvedTypeKind.Byte => 1,
			ResolvedTypeKind.Int16 or ResolvedTypeKind.UInt16 or ResolvedTypeKind.Char => 2,
			_ => 0
		};
	}

	private void EmitStoreAt(IRExpression address, IRExpression value, ResolvedType valueType)
	{
		if (IsStruct(valueType))
		{
			EmitAs(address, valueType);
			EmitAs(value, valueType);
			EmitSet(valueType);
			return;
		}

		switch (address)
		{
			case IRUnbox unbox:
			{
				// the number in a box is written where it lies
				EmitUnboxed(unbox);
				EmitAs(value, unbox.ValueType, narrow: false);
				code.PutField(names.HomeClass(unbox.ValueType), JavaTypeEmitter.ValueField, names.FieldDescriptor(unbox.ValueType));
				break;
			}
			case IRVariableAddress variable:
				EmitStoreVariable(variable.Variable, value);
				break;
			case IRVariableRef when IsThisValue(address):
				throw new CompilationException($"{method.FullName} assigns to the value it was called on, which a method of a primitive type cannot do on the Java target");
			case IRStaticFieldAddress field:
				EmitAs(value, field.Field.FieldType, narrow: false);
				EmitStaticFieldAccess(field.Field, write: true);
				break;
			case IRFieldAddress field:
				EmitStoreField(field.Target, field.Field, value);
				break;
			case IRElementAddress element:
				EmitStoreElement(element.Array, element.Index, value, element.ElementType);
				break;
			case IRMultiDimElementAddress element:
				EmitStoreElement(new MultiData(element, types.GetArrayType(element.ElementType)), new MultiIndex(element, types.Int32), value, element.ElementType);
				break;
			default:
			{
				// a reference that came from somewhere else: an object that writes the place. IL has one store
				// for both integer types of a size (stind.i2 for short and ushort), and the place can be a
				// variable, which keeps all 32 bits: the number is cut to the type of the place
				var kind = Kind(valueType);
				if (address.Type is { Kind: ResolvedTypeKind.ByRef, ElementType: { } place } && SizeBelowInt(place) is int size && size != 0 && size == SizeBelowInt(valueType))
				{
					valueType = place;
				}
				Emit(address);
				EmitAs(value, valueType);
				if (code.IsReachable) code.InvokeVirtual(JavaRefs.Require(state, kind), JavaRefs.Set, JavaRefs.SetDescriptor(kind));
				break;
			}
		}
	}
}
