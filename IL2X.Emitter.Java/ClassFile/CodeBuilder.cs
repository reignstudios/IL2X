namespace IL2X.Emitter.Java.ClassFile;

/// <summary>A place in the code of a method that jumps and exception handlers name. Made by a <see cref="CodeBuilder"/>.</summary>
public sealed class Label
{
	/// <summary>The number of the instruction the label stands in front of, -1 until it is set.</summary>
	internal int Index = -1;

	/// <summary>What the operand stack holds where the label stands, null until the first way there is known.</summary>
	internal VerificationType[]? Stack;

	/// <summary>A jump, a switch or an exception handler leads here.</summary>
	internal bool Targeted;

	/// <summary>The label was set behind an instruction that never goes on, so the code behind it is only reached through the label.</summary>
	internal bool StartsCode;

	/// <summary>The label of a block: jumps from further down may lead here, with an empty operand stack.</summary>
	internal bool ForBlock;

	/// <summary>The label was set where no code is reached, before anything led to it. A jump to it is an error.</summary>
	internal bool Dead;

	/// <summary>The emitter said what the operand stack holds here, and the ways that lead here are not compared with each other.</summary>
	internal bool Declared;
}

/// <summary>
/// Writes the code of one method: the instructions, the exception table and the stack map frames.
///
/// It follows the operand stack while the code is written. That gives the size of the stack, and it is what
/// the frames are made of: the JVM does not find out the types at a jump target itself (since Java 6), the
/// class file has to say them, and the verifier only checks. An instruction that does not fit the stack is
/// an error here (InvalidOperationException), where the method that wrote it is known, and not a
/// VerifyError when the class is loaded.
///
/// What keeps the frames simple, and what the emitter has to keep to:
///   * A local variable has one type for the whole method. Every variable that is no parameter is set to
///     zero or null before the first instruction of the method, by code this class adds, so every frame
///     names the same variables. A value stored in a variable of a class type has to be of that class to
///     the verifier: the emitter casts where it does not know.
///   * At the label of a block (<see cref="NewBlockLabel"/>) the operand stack is empty.
///   * Code behind an instruction that never goes on (a jump, a return, a throw) is dropped until a label
///     is set that something leads to. The verifier accepts no code it cannot reach without a frame.
///
/// Nothing here needs a JVM newer than Java 1.0 but the frames, which <c>frames</c> turns off.
/// </summary>
public sealed class CodeBuilder
{
	private enum Form : byte
	{
		Plain,
		U1,
		U2,
		Local,
		Increment,
		InvokeInterface,
		MultiNewArray,
		Branch,
		TableSwitch,
		LookupSwitch
	}

	private struct Instruction
	{
		public byte Opcode;
		public Form Form;

		/// <summary>A branch that does not reach its target with 16 bits (see <see cref="Size"/>).</summary>
		public bool Long;
		public int A;
		public int B;

		/// <summary>The <see cref="Label"/> of a branch, the <see cref="SwitchTable"/> of a switch.</summary>
		public object? Extra;
	}

	private sealed class SwitchTable
	{
		public int Low;
		public int[]? Keys;
		public required Label[] Targets;
		public required Label Default;
	}

	private readonly record struct Handler(Label Start, Label End, Label Target, string? CatchType);

	/// <summary>The most bytes the code of one method can have.</summary>
	public const int MostCodeBytes = 65535;

	private static readonly string?[] effects = CreateEffects();

	private readonly ConstantPool constants;
	private readonly string className;
	private readonly string methodName;
	private readonly string descriptor;
	private readonly MethodSignature signature;
	private readonly bool isStatic;
	private readonly bool frames;

	/// <summary>The type of each local variable; the second half of a long or a double is <see cref="VerificationType.Top"/>.</summary>
	private readonly List<VerificationType> slots = [];
	private readonly int[] parameterSlots;
	private readonly int firstLocalSlot;

	/// <summary>The local variables that begin with an object of their own (<see cref="DeclareInstance"/>), and its class.</summary>
	private Dictionary<int, string>? instances;

	private readonly List<Instruction> instructions = [];
	private readonly List<Label> labels = [];
	private readonly List<Handler> handlers = [];

	private readonly List<VerificationType> stack = [];
	private int depth;
	private int maxDepth;
	private bool thisUninitialized;

	public CodeBuilder(ConstantPool constants, string className, bool isStatic, string name, string descriptor, bool frames = true)
	{
		this.constants = constants;
		this.className = className;
		this.isStatic = isStatic;
		this.descriptor = descriptor;
		this.frames = frames;
		methodName = name;
		signature = Descriptors.Method(descriptor);

		if (!isStatic)
		{
			thisUninitialized = name == "<init>";
			slots.Add(thisUninitialized ? VerificationType.UninitializedThis : VerificationType.Object(className));
		}
		parameterSlots = new int[signature.Parameters.Count];
		for (int i = 0; i < parameterSlots.Length; ++i)
		{
			parameterSlots[i] = slots.Count;
			AddSlots(signature.Parameters[i]);
		}
		firstLocalSlot = slots.Count;
	}

	/// <summary>Code written now is reached. False behind a jump, a return or a throw until a label is set that something leads to.</summary>
	public bool IsReachable { get; private set; } = true;

	/// <summary>The number of values on the operand stack (a long or a double is one value).</summary>
	public int StackCount => stack.Count;

	/// <summary>The value on top of the operand stack.</summary>
	public VerificationType Peek() => stack.Count == 0 ? throw Bug("the operand stack is empty") : stack[^1];

	/// <summary>The local variable of the object of an instance method.</summary>
	public int This => isStatic ? throw Bug("a static method has no object") : 0;

	/// <summary>The local variable of a parameter, counted from 0 without the object of an instance method.</summary>
	public int Parameter(int index) => parameterSlots[index];

	/// <summary>A new local variable of this type. It is zero or null when the method begins.</summary>
	public int DeclareLocal(VerificationType type)
	{
		if (type.Kind is VerificationKind.Top or VerificationKind.Null or VerificationKind.Uninitialized or VerificationKind.UninitializedThis)
			throw Bug($"a local variable cannot be declared as {type}");
		int slot = slots.Count;
		AddSlots(type);
		return slot;
	}

	/// <summary>A new local variable for values with this field descriptor.</summary>
	public int DeclareLocal(string fieldDescriptor) => DeclareLocal(Descriptors.TypeOf(fieldDescriptor));

	/// <summary>
	/// A new local variable that holds an object of its own when the method begins: one of the class, made
	/// with the constructor without parameters. It is what a variable of a value type is.
	/// </summary>
	public int DeclareInstance(string className)
	{
		int slot = DeclareLocal(VerificationType.Object(className));
		(instances ??= []).Add(slot, className);
		return slot;
	}

	public VerificationType TypeOfLocal(int slot) => slots[slot];

	// ------------------------------------------------------------------ labels

	/// <summary>
	/// A label inside the code of one statement. With <paramref name="stack"/> the emitter says what the
	/// operand stack holds there, which it has to where two ways bring references of different classes.
	/// </summary>
	public Label NewLabel(params VerificationType[] stack)
	{
		var label = new Label();
		if (stack.Length != 0)
		{
			label.Stack = stack;
			label.Declared = true;
		}
		labels.Add(label);
		return label;
	}

	/// <summary>The label of a block: the operand stack is empty there, and jumps from further down may lead to it.</summary>
	public Label NewBlockLabel()
	{
		var label = new Label { ForBlock = true, Stack = [] };
		labels.Add(label);
		return label;
	}

	/// <summary>Sets the label in front of the next instruction.</summary>
	public void Mark(Label label)
	{
		if (label.Index >= 0) throw Bug("a label is set twice");
		if (thisUninitialized) throw Bug("a label is set in a constructor before the constructor of the base class was called");
		label.Index = instructions.Count;

		if (IsReachable)
		{
			if (label.Stack == null) label.Stack = [.. stack];
			else Merge(label, fixedTypes: false);
			SetStack(label.Stack);
		}
		else if (label.Targeted || label.ForBlock)
		{
			label.StartsCode = true;
			SetStack(label.Stack!);
			IsReachable = true;
		}
		else
		{
			label.Dead = true;
		}
	}

	/// <summary>
	/// Sets the label of an exception handler in front of the next instruction. The operand stack holds the
	/// exception there and nothing else. <paramref name="exceptionClass"/> is the class the handler catches,
	/// null for one that catches everything.
	/// </summary>
	public void MarkHandler(Label label, string? exceptionClass)
	{
		if (label.Index >= 0) throw Bug("a label is set twice");
		if (thisUninitialized) throw Bug("an exception handler begins in a constructor before the constructor of the base class was called");
		if (IsReachable) throw Bug("code runs into an exception handler from above");
		label.Index = instructions.Count;
		label.Stack = [VerificationType.Object(exceptionClass ?? "java/lang/Throwable")];
		label.Targeted = true;
		label.StartsCode = true;
		SetStack(label.Stack);
		IsReachable = true;
	}

	/// <summary>
	/// An entry of the exception table: an exception of <paramref name="catchType"/> (null: any) thrown from
	/// <paramref name="start"/> up to <paramref name="end"/> goes to <paramref name="handler"/>. The JVM takes
	/// the first entry that fits, so the entries of inner blocks are added first.
	/// </summary>
	public void AddHandler(Label start, Label end, Label handler, string? catchType)
	{
		handlers.Add(new Handler(start, end, handler, catchType));
	}

	// ------------------------------------------------------------------ constants

	public void PushInt(int value)
	{
		if (!IsReachable) return;
		Push(VerificationType.Integer);
		if (value is >= -1 and <= 5) Add((byte)(Opcode.Iconst0 + value), Form.Plain);
		else if (value is >= sbyte.MinValue and <= sbyte.MaxValue) Add(Opcode.Bipush, Form.U1, value & 0xFF);
		else if (value is >= short.MinValue and <= short.MaxValue) Add(Opcode.Sipush, Form.U2, value & 0xFFFF);
		else AddConstant(constants.Integer(value));
	}

	public void PushLong(long value)
	{
		if (!IsReachable) return;
		if (value is 0 or 1)
		{
			Push(VerificationType.Long);
			Add((byte)(Opcode.Lconst0 + (int)value), Form.Plain);
		}
		else if (value is >= short.MinValue and <= short.MaxValue)
		{
			// shorter than a constant of the pool, and it leaves the pool to what needs it
			PushInt((int)value);
			Op(Opcode.I2l);
		}
		else
		{
			Push(VerificationType.Long);
			Add(Opcode.Ldc2W, Form.U2, constants.Long(value));
		}
	}

	public void PushFloat(float value)
	{
		if (!IsReachable) return;
		Push(VerificationType.Float);
		int bits = BitConverter.SingleToInt32Bits(value);
		if (bits == 0) Add(Opcode.Fconst0, Form.Plain);
		else if (bits == BitConverter.SingleToInt32Bits(1f)) Add(Opcode.Fconst1, Form.Plain);
		else if (bits == BitConverter.SingleToInt32Bits(2f)) Add(Opcode.Fconst2, Form.Plain);
		else AddConstant(constants.Float(value));
	}

	public void PushDouble(double value)
	{
		if (!IsReachable) return;
		Push(VerificationType.Double);
		long bits = BitConverter.DoubleToInt64Bits(value);
		if (bits == 0) Add(Opcode.Dconst0, Form.Plain);
		else if (bits == BitConverter.DoubleToInt64Bits(1d)) Add(Opcode.Dconst1, Form.Plain);
		else Add(Opcode.Ldc2W, Form.U2, constants.Double(value));
	}

	/// <summary>A text constant. It has to fit into <see cref="ConstantPool.MostTextBytes"/> bytes of <see cref="ModifiedUtf8"/>.</summary>
	public void PushString(string value)
	{
		if (!IsReachable) return;
		Push(VerificationType.Object("java/lang/String"));
		AddConstant(constants.String(value));
	}

	public void PushNull()
	{
		if (!IsReachable) return;
		Push(VerificationType.Null);
		Add(Opcode.AconstNull, Form.Plain);
	}

	/// <summary>The <c>java.lang.Class</c> object of a class or an array type.</summary>
	public void PushClass(string className)
	{
		if (!IsReachable) return;
		Push(VerificationType.Object("java/lang/Class"));
		AddConstant(constants.Class(className));
	}

	// ------------------------------------------------------------------ local variables

	public void Load(int slot)
	{
		if (!IsReachable) return;
		var type = slots[slot];
		if (type.Kind == VerificationKind.Top) throw Bug($"local variable {slot} is the second half of a long or a double");
		Push(type);
		AddLocal(Opcode.Iload, Opcode.Iload0, type, slot);
	}

	public void Store(int slot)
	{
		if (!IsReachable) return;
		var type = slots[slot];
		if (type.Kind is VerificationKind.Top or VerificationKind.UninitializedThis) throw Bug($"local variable {slot} cannot be stored to");
		PopLike(type);
		AddLocal(Opcode.Istore, Opcode.Istore0, type, slot);
	}

	/// <summary>Adds a constant to an int variable in place.</summary>
	public void Increment(int slot, int amount)
	{
		if (!IsReachable) return;
		if (slots[slot].Kind != VerificationKind.Integer) throw Bug($"local variable {slot} is no int");
		if (amount is < short.MinValue or > short.MaxValue) throw new ArgumentOutOfRangeException(nameof(amount));
		Add(Opcode.Iinc, Form.Increment, slot, amount);
	}

	// ------------------------------------------------------------------ instructions without operands

	/// <summary>
	/// An instruction that has no operand in the code: arithmetic, conversions, comparisons, array elements,
	/// the stack instructions, <c>arraylength</c>, <c>monitorenter</c> and <c>monitorexit</c>.
	/// </summary>
	public void Op(byte opcode)
	{
		if (!IsReachable) return;
		switch (opcode)
		{
			case Opcode.Aaload:
			{
				Pop('I');
				var array = Pop('A');
				if (array.Kind == VerificationKind.Null) Push(VerificationType.Null);
				else if (array.Kind == VerificationKind.Object && array.ClassName!.Length > 1 && array.ClassName[0] == '[' && array.ClassName[1] is 'L' or '[')
					Push(Descriptors.TypeOf(array.ClassName[1..]));
				else throw Bug($"aaload on {array}, which is no array of references");
				break;
			}
			case Opcode.Pop: TakeSlots(1); break;
			case Opcode.Pop2: TakeSlots(2); break;
			case Opcode.Dup: Duplicate(1, 0); break;
			case Opcode.DupX1: Duplicate(1, 1); break;
			case Opcode.DupX2: Duplicate(1, 2); break;
			case Opcode.Dup2: Duplicate(2, 0); break;
			case Opcode.Dup2X1: Duplicate(2, 1); break;
			case Opcode.Dup2X2: Duplicate(2, 2); break;
			case Opcode.Swap:
			{
				var top = TakeSlots(1);
				var below = TakeSlots(1);
				Push(top[0]);
				Push(below[0]);
				break;
			}
			default:
			{
				string effect = effects[opcode] ?? throw Bug($"instruction 0x{opcode:X2} is not written with Op");
				int arrow = effect.IndexOf('>');
				for (int i = arrow - 1; i >= 0; --i) Pop(effect[i]);
				for (int i = arrow + 1; i < effect.Length; ++i) Push(TypeOfLetter(effect[i]));
				break;
			}
		}
		Add(opcode, Form.Plain);
	}

	/// <summary>Takes the value on top of the stack away, whatever it is.</summary>
	public void PopValue() => Op(Peek().IsWide ? Opcode.Pop2 : Opcode.Pop);

	/// <summary>Puts a second copy of the value on top of the stack there, whatever it is.</summary>
	public void DupValue() => Op(Peek().IsWide ? Opcode.Dup2 : Opcode.Dup);

	// ------------------------------------------------------------------ fields and calls

	public void GetField(string owner, string name, string fieldDescriptor)
	{
		if (!IsReachable) return;
		Pop('A');
		Push(Descriptors.TypeOf(fieldDescriptor));
		Add(Opcode.Getfield, Form.U2, constants.Field(owner, name, fieldDescriptor));
	}

	public void PutField(string owner, string name, string fieldDescriptor)
	{
		if (!IsReachable) return;
		PopLike(Descriptors.TypeOf(fieldDescriptor));
		Pop('A');
		Add(Opcode.Putfield, Form.U2, constants.Field(owner, name, fieldDescriptor));
	}

	public void GetStatic(string owner, string name, string fieldDescriptor)
	{
		if (!IsReachable) return;
		Push(Descriptors.TypeOf(fieldDescriptor));
		Add(Opcode.Getstatic, Form.U2, constants.Field(owner, name, fieldDescriptor));
	}

	public void PutStatic(string owner, string name, string fieldDescriptor)
	{
		if (!IsReachable) return;
		PopLike(Descriptors.TypeOf(fieldDescriptor));
		Add(Opcode.Putstatic, Form.U2, constants.Field(owner, name, fieldDescriptor));
	}

	/// <summary>Calls a static method. <paramref name="ownerIsInterface"/>: the method is one of an interface (Java 8 and newer).</summary>
	public void InvokeStatic(string owner, string name, string methodDescriptor, bool ownerIsInterface = false) =>
		Invoke(Opcode.Invokestatic, owner, name, methodDescriptor, ownerIsInterface);

	/// <summary>Calls a method of a class through the method table of the object.</summary>
	public void InvokeVirtual(string owner, string name, string methodDescriptor) =>
		Invoke(Opcode.Invokevirtual, owner, name, methodDescriptor, false);

	/// <summary>Calls exactly the named method: a constructor, a private method, or the method of a base class.</summary>
	public void InvokeSpecial(string owner, string name, string methodDescriptor, bool ownerIsInterface = false) =>
		Invoke(Opcode.Invokespecial, owner, name, methodDescriptor, ownerIsInterface);

	/// <summary>Calls a method of an interface on an object.</summary>
	public void InvokeInterface(string owner, string name, string methodDescriptor) =>
		Invoke(Opcode.Invokeinterface, owner, name, methodDescriptor, true);

	private void Invoke(byte opcode, string owner, string name, string methodDescriptor, bool ownerIsInterface)
	{
		if (!IsReachable) return;
		var called = Descriptors.Method(methodDescriptor);
		for (int i = called.Parameters.Count - 1; i >= 0; --i) PopLike(called.Parameters[i]);

		if (opcode != Opcode.Invokestatic)
		{
			var receiver = Pop('A');
			bool constructor = name == "<init>";
			if (constructor != receiver.Kind is VerificationKind.Uninitialized or VerificationKind.UninitializedThis)
				throw Bug(constructor ? $"the constructor of {owner} is called on {receiver}, which is an object already" : $"{owner}.{name} is called on {receiver}, whose constructor was not called yet");
			if (constructor)
			{
				// every copy of the reference is an object from here on
				var made = VerificationType.Object(receiver.Kind == VerificationKind.UninitializedThis ? className : owner);
				for (int i = 0; i < stack.Count; ++i)
				{
					if (stack[i] == receiver) stack[i] = made;
				}
				if (receiver.Kind == VerificationKind.UninitializedThis)
				{
					thisUninitialized = false;
					slots[0] = made;
				}
			}
		}
		if (called.Result is { } result) Push(result);

		int index = ownerIsInterface ? constants.InterfaceMethod(owner, name, methodDescriptor) : constants.Method(owner, name, methodDescriptor);
		if (opcode == Opcode.Invokeinterface) Add(opcode, Form.InvokeInterface, index, called.ParameterSlots + 1);
		else Add(opcode, Form.U2, index);
	}

	// ------------------------------------------------------------------ objects and arrays

	/// <summary>Makes an object without calling a constructor. The constructor has to be called before anything else is done with it.</summary>
	public void New(string className)
	{
		if (!IsReachable) return;
		Push(VerificationType.Uninitialized(instructions.Count));
		Add(Opcode.New, Form.U2, constants.Class(className));
	}

	/// <summary>Throws ClassCastException when the reference on the stack is not null and not of this class or array type.</summary>
	public void CheckCast(string className)
	{
		if (!IsReachable) return;
		Pop('A');
		Push(VerificationType.Object(className));
		Add(Opcode.Checkcast, Form.U2, constants.Class(className));
	}

	public void InstanceOf(string className)
	{
		if (!IsReachable) return;
		Pop('A');
		Push(VerificationType.Integer);
		Add(Opcode.Instanceof, Form.U2, constants.Class(className));
	}

	/// <summary>Makes an array with the length on the stack. <paramref name="elementDescriptor"/> is the field descriptor of an element.</summary>
	public void NewArray(string elementDescriptor)
	{
		if (!IsReachable) return;
		Pop('I');
		Push(VerificationType.Object("[" + elementDescriptor));
		int primitive = elementDescriptor[0] switch
		{
			'Z' => 4,
			'C' => 5,
			'F' => 6,
			'D' => 7,
			'B' => 8,
			'S' => 9,
			'I' => 10,
			'J' => 11,
			_ => 0
		};
		if (primitive != 0) Add(Opcode.Newarray, Form.U1, primitive);
		else Add(Opcode.Anewarray, Form.U2, constants.Class(Descriptors.ClassNameOf(elementDescriptor)));
	}

	/// <summary>Makes an array of arrays with the lengths of the first <paramref name="dimensions"/> dimensions on the stack.</summary>
	public void NewMultiArray(string arrayDescriptor, int dimensions)
	{
		if (!IsReachable) return;
		if (dimensions is < 1 or > 255) throw new ArgumentOutOfRangeException(nameof(dimensions));
		for (int i = 0; i < dimensions; ++i) Pop('I');
		Push(VerificationType.Object(arrayDescriptor));
		Add(Opcode.Multianewarray, Form.MultiNewArray, constants.Class(arrayDescriptor), dimensions);
	}

	// ------------------------------------------------------------------ jumps

	public void Jump(Label target)
	{
		if (!IsReachable) return;
		Reach(target);
		Add(Opcode.Goto, Form.Branch, extra: target);
		End();
	}

	/// <summary>A conditional jump: one of the <c>if</c> instructions of <see cref="Opcode"/>.</summary>
	public void Branch(byte opcode, Label target)
	{
		if (!IsReachable) return;
		switch (opcode)
		{
			case >= Opcode.Ifeq and <= Opcode.Ifle:
				Pop('I');
				break;
			case >= Opcode.IfIcmpeq and <= Opcode.IfIcmple:
				Pop('I');
				Pop('I');
				break;
			case Opcode.IfAcmpeq or Opcode.IfAcmpne:
				Pop('A');
				Pop('A');
				break;
			case Opcode.Ifnull or Opcode.Ifnonnull:
				Pop('A');
				break;
			default: throw Bug($"instruction 0x{opcode:X2} is no conditional jump");
		}
		Reach(target);
		Add(opcode, Form.Branch, extra: target);
	}

	/// <summary>
	/// Jumps to the label of the case the int on the stack is equal to, or to <paramref name="otherwise"/>.
	/// The keys have to differ from each other. Written as a table or as a sorted list, whichever is shorter.
	/// </summary>
	public void Switch(IReadOnlyList<KeyValuePair<int, Label>> cases, Label otherwise)
	{
		if (!IsReachable) return;
		Pop('I');
		if (cases.Count == 0)
		{
			Reach(otherwise);
			Add(Opcode.Goto, Form.Branch, extra: otherwise);
			End();
			return;
		}

		var sorted = cases.OrderBy(pair => pair.Key).ToArray();
		for (int i = 1; i < sorted.Length; ++i)
		{
			if (sorted[i].Key == sorted[i - 1].Key) throw Bug($"a switch has the case {sorted[i].Key} twice");
		}
		foreach (var pair in sorted) Reach(pair.Value);
		Reach(otherwise);

		// the rule of javac: a table when it is not larger than the list, a jump through a table counted as cheaper
		long low = sorted[0].Key, high = sorted[^1].Key;
		long tableCost = 4 + (high - low + 1) + 3 * 3;
		long listCost = 3 + 2L * sorted.Length + 3L * sorted.Length;
		if (tableCost <= listCost)
		{
			var targets = new Label[high - low + 1];
			Array.Fill(targets, otherwise);
			foreach (var pair in sorted) targets[pair.Key - low] = pair.Value;
			Add(Opcode.Tableswitch, Form.TableSwitch, extra: new SwitchTable { Low = (int)low, Targets = targets, Default = otherwise });
		}
		else
		{
			Add(Opcode.Lookupswitch, Form.LookupSwitch, extra: new SwitchTable
			{
				Keys = [.. sorted.Select(pair => pair.Key)],
				Targets = [.. sorted.Select(pair => pair.Value)],
				Default = otherwise
			});
		}
		End();
	}

	/// <summary>Returns from the method, with the value on the stack when the method has a result.</summary>
	public void Return()
	{
		if (!IsReachable) return;
		if (thisUninitialized) throw Bug("a constructor returns before the constructor of the base class was called");
		if (signature.Result is { } result)
		{
			PopLike(result);
			Add(result.Kind switch
			{
				VerificationKind.Integer => Opcode.Ireturn,
				VerificationKind.Long => Opcode.Lreturn,
				VerificationKind.Float => Opcode.Freturn,
				VerificationKind.Double => Opcode.Dreturn,
				_ => Opcode.Areturn
			}, Form.Plain);
		}
		else
		{
			Add(Opcode.Return, Form.Plain);
		}
		End();
	}

	/// <summary>Throws the exception on the stack.</summary>
	public void Throw()
	{
		if (!IsReachable) return;
		Pop('A');
		Add(Opcode.Athrow, Form.Plain);
		End();
	}

	// ------------------------------------------------------------------ the operand stack as the verifier sees it

	private void Push(VerificationType type)
	{
		stack.Add(type);
		depth += type.Slots;
		if (depth > maxDepth) maxDepth = depth;
	}

	private VerificationType Pop()
	{
		if (stack.Count == 0) throw Bug("the operand stack is empty");
		var type = stack[^1];
		stack.RemoveAt(stack.Count - 1);
		depth -= type.Slots;
		return type;
	}

	/// <summary>Takes a value of one kind from the stack: I (int), J (long), F (float), D (double) or A (a reference).</summary>
	private VerificationType Pop(char letter)
	{
		var type = Pop();
		bool fits = letter switch
		{
			'I' => type.Kind == VerificationKind.Integer,
			'J' => type.Kind == VerificationKind.Long,
			'F' => type.Kind == VerificationKind.Float,
			'D' => type.Kind == VerificationKind.Double,
			_ => type.IsReference
		};
		if (!fits) throw Bug($"the operand stack holds {type} where the instruction takes {NameOfLetter(letter)}");
		return type;
	}

	/// <summary>Takes a value from the stack that can be stored where values of <paramref name="type"/> are kept.</summary>
	private void PopLike(VerificationType type)
	{
		var value = Pop(type.Kind switch
		{
			VerificationKind.Integer => 'I',
			VerificationKind.Long => 'J',
			VerificationKind.Float => 'F',
			VerificationKind.Double => 'D',
			_ => 'A'
		});
		if (value.Kind is VerificationKind.Uninitialized or VerificationKind.UninitializedThis)
			throw Bug("an object is used before its constructor was called");
	}

	/// <summary>Takes the values from the stack that fill exactly this many entries of it, the lowest first.</summary>
	private VerificationType[] TakeSlots(int count)
	{
		var taken = new List<VerificationType>(2);
		int left = count;
		while (left > 0)
		{
			var type = Pop();
			left -= type.Slots;
			taken.Insert(0, type);
		}
		if (left < 0) throw Bug("a stack instruction would split a long or a double");
		return [.. taken];
	}

	/// <summary>The dup instructions: a copy of the top <paramref name="count"/> entries goes below the <paramref name="below"/> entries under them.</summary>
	private void Duplicate(int count, int below)
	{
		var top = TakeSlots(count);
		var under = below == 0 ? [] : TakeSlots(below);
		foreach (var type in top) Push(type);
		foreach (var type in under) Push(type);
		foreach (var type in top) Push(type);
	}

	private void SetStack(VerificationType[] types)
	{
		stack.Clear();
		depth = 0;
		foreach (var type in types) Push(type);
	}

	/// <summary>The instruction just written never goes on to the next one.</summary>
	private void End()
	{
		IsReachable = false;
		stack.Clear();
		depth = 0;
	}

	/// <summary>A jump leads to the label with the operand stack as it is now.</summary>
	private void Reach(Label label)
	{
		if (label.Dead) throw Bug("a jump leads to a label that was set where no code is reached");
		if (label.Stack == null) label.Stack = [.. stack];
		else Merge(label, fixedTypes: label.Index >= 0);
		label.Targeted = true;
	}

	/// <summary>
	/// Compares the operand stack with what another way to the label brought. null fits every class; where
	/// the code behind the label was written already (<paramref name="fixedTypes"/>), the label cannot
	/// take anything new.
	/// </summary>
	private void Merge(Label label, bool fixedTypes)
	{
		var known = label.Stack!;
		if (known.Length != stack.Count) throw Bug($"the operand stack holds {stack.Count} values on one way to a label and {known.Length} on another");
		for (int i = 0; i < known.Length; ++i)
		{
			var have = stack[i];
			var want = known[i];
			if (have == want) continue;
			bool references = have.Kind is VerificationKind.Null or VerificationKind.Object && want.Kind is VerificationKind.Null or VerificationKind.Object;
			if (references && have.Kind == VerificationKind.Null) continue;
			if (references && label.Declared && want.Kind == VerificationKind.Object) continue;
			if (references && want.Kind == VerificationKind.Null && !fixedTypes)
			{
				known[i] = have;
				continue;
			}
			throw Bug($"the operand stack holds {have} on one way to a label and {want} on another");
		}
	}

	private void AddSlots(VerificationType type)
	{
		slots.Add(type);
		if (type.IsWide) slots.Add(VerificationType.Top);
		if (slots.Count > 65535) throw new ClassFileLimitException("the method needs more than 65535 local variables, which is all a method of the JVM has");
	}

	private void Add(byte opcode, Form form, int a = 0, int b = 0, object? extra = null)
	{
		instructions.Add(new Instruction { Opcode = opcode, Form = form, A = a, B = b, Extra = extra });
	}

	/// <summary>ldc for a constant with one of the first 255 numbers of the pool, ldc_w for any other.</summary>
	private void AddConstant(int index)
	{
		if (index <= 255) Add(Opcode.Ldc, Form.U1, index);
		else Add(Opcode.LdcW, Form.U2, index);
	}

	/// <summary>A load or a store: the one byte forms for the first four variables, else the form with the number.</summary>
	private void AddLocal(byte general, byte first, VerificationType type, int slot)
	{
		int kind = KindOffset(type);
		if (slot <= 3) Add((byte)(first + kind * 4 + slot), Form.Plain);
		else Add((byte)(general + kind), Form.Local, slot);
	}

	/// <summary>The place of a type in the groups of instructions that come as int, long, float, double, reference.</summary>
	private static int KindOffset(VerificationType type) => type.Kind switch
	{
		VerificationKind.Integer => 0,
		VerificationKind.Long => 1,
		VerificationKind.Float => 2,
		VerificationKind.Double => 3,
		_ => 4
	};

	private static VerificationType TypeOfLetter(char letter) => letter switch
	{
		'I' => VerificationType.Integer,
		'J' => VerificationType.Long,
		'F' => VerificationType.Float,
		'D' => VerificationType.Double,
		_ => throw new ArgumentException($"no type for '{letter}'")
	};

	private static string NameOfLetter(char letter) => letter switch
	{
		'I' => "an int",
		'J' => "a long",
		'F' => "a float",
		'D' => "a double",
		_ => "a reference"
	};

	/// <summary>An error of the emitter: code that the verifier of the JVM would refuse.</summary>
	private InvalidOperationException Bug(string message) =>
		new($"Java code of {className}.{methodName}{descriptor}, instruction {instructions.Count}: {message}");

	/// <summary>
	/// What each instruction without operands takes from the stack and puts there: the letters of
	/// <see cref="Pop(char)"/> before and after '>'.
	/// </summary>
	private static string?[] CreateEffects()
	{
		var table = new string?[256];
		table[Opcode.Nop] = ">";
		table[Opcode.Iaload] = table[Opcode.Baload] = table[Opcode.Caload] = table[Opcode.Saload] = "AI>I";
		table[Opcode.Laload] = "AI>J";
		table[Opcode.Faload] = "AI>F";
		table[Opcode.Daload] = "AI>D";
		table[Opcode.Iastore] = table[Opcode.Bastore] = table[Opcode.Castore] = table[Opcode.Sastore] = "AII>";
		table[Opcode.Lastore] = "AIJ>";
		table[Opcode.Fastore] = "AIF>";
		table[Opcode.Dastore] = "AID>";
		table[Opcode.Aastore] = "AIA>";

		foreach (byte first in new[] { Opcode.Iadd, Opcode.Isub, Opcode.Imul, Opcode.Idiv, Opcode.Irem })
		{
			table[first] = "II>I";
			table[first + 1] = "JJ>J";
			table[first + 2] = "FF>F";
			table[first + 3] = "DD>D";
		}
		table[Opcode.Ineg] = "I>I";
		table[Opcode.Lneg] = "J>J";
		table[Opcode.Fneg] = "F>F";
		table[Opcode.Dneg] = "D>D";
		table[Opcode.Ishl] = table[Opcode.Ishr] = table[Opcode.Iushr] = "II>I";
		table[Opcode.Lshl] = table[Opcode.Lshr] = table[Opcode.Lushr] = "JI>J";
		table[Opcode.Iand] = table[Opcode.Ior] = table[Opcode.Ixor] = "II>I";
		table[Opcode.Land] = table[Opcode.Lor] = table[Opcode.Lxor] = "JJ>J";

		table[Opcode.I2l] = "I>J";
		table[Opcode.I2f] = "I>F";
		table[Opcode.I2d] = "I>D";
		table[Opcode.L2i] = "J>I";
		table[Opcode.L2f] = "J>F";
		table[Opcode.L2d] = "J>D";
		table[Opcode.F2i] = "F>I";
		table[Opcode.F2l] = "F>J";
		table[Opcode.F2d] = "F>D";
		table[Opcode.D2i] = "D>I";
		table[Opcode.D2l] = "D>J";
		table[Opcode.D2f] = "D>F";
		table[Opcode.I2b] = table[Opcode.I2c] = table[Opcode.I2s] = "I>I";

		table[Opcode.Lcmp] = "JJ>I";
		table[Opcode.Fcmpl] = table[Opcode.Fcmpg] = "FF>I";
		table[Opcode.Dcmpl] = table[Opcode.Dcmpg] = "DD>I";
		table[Opcode.Arraylength] = "A>I";
		table[Opcode.Monitorenter] = table[Opcode.Monitorexit] = "A>";
		return table;
	}

	// ------------------------------------------------------------------ the Code attribute

	/// <summary>
	/// The bytes one instruction takes at an offset of the code. Two things depend on where it stands: a
	/// switch is padded so that its table begins at a multiple of four, and a branch has 16 bits for the
	/// distance to its target. A branch that needs more is written as <c>goto_w</c>, and a conditional one
	/// as the opposite branch over a <c>goto_w</c>.
	/// </summary>
	private static int Size(in Instruction instruction, int offset) => instruction.Form switch
	{
		Form.Plain => 1,
		Form.U1 => 2,
		Form.U2 => 3,
		Form.Local => instruction.A <= 255 ? 2 : 4,
		Form.Increment => IsShortIncrement(instruction) ? 3 : 6,
		Form.InvokeInterface => 5,
		Form.MultiNewArray => 4,
		Form.Branch => !instruction.Long ? 3 : instruction.Opcode == Opcode.Goto ? 5 : 8,
		Form.TableSwitch => 1 + Padding(offset) + 12 + 4 * ((SwitchTable)instruction.Extra!).Targets.Length,
		_ => 1 + Padding(offset) + 8 + 8 * ((SwitchTable)instruction.Extra!).Targets.Length
	};

	private static bool IsShortIncrement(in Instruction instruction) =>
		instruction.A <= 255 && instruction.B is >= sbyte.MinValue and <= sbyte.MaxValue;

	/// <summary>The bytes between the opcode of a switch at this offset and its table.</summary>
	private static int Padding(int offset) => (4 - (offset + 1) % 4) % 4;

	/// <summary>Writes the Code attribute of the method. The builder is not used afterwards.</summary>
	internal void WriteTo(ByteWriter output)
	{
		if (IsReachable) throw Bug("the code runs past the end of the method");
		if (instructions.Count == 0) throw Bug("the method has no code");

		// every variable that is no parameter gets a value first, so that each frame can name all of them
		var code = new ByteWriter(instructions.Count * 2 + 16);
		int prologueDepth = 0;
		for (int slot = firstLocalSlot; slot < slots.Count; ++slot)
		{
			var type = slots[slot];
			if (type.Kind == VerificationKind.Top) continue;
			if (instances != null && instances.TryGetValue(slot, out string? made))
			{
				// new, dup, the constructor: the object, and under it the uninitialized one the constructor takes
				code.U1(Opcode.New);
				code.U2(constants.Class(made));
				code.U1(Opcode.Dup);
				code.U1(Opcode.Invokespecial);
				code.U2(constants.Method(made, "<init>", "()V"));
				prologueDepth = Math.Max(prologueDepth, 2);
			}
			else code.U1(type.Kind switch
			{
				VerificationKind.Integer => Opcode.Iconst0,
				VerificationKind.Long => Opcode.Lconst0,
				VerificationKind.Float => Opcode.Fconst0,
				VerificationKind.Double => Opcode.Dconst0,
				_ => Opcode.AconstNull
			});
			int kind = KindOffset(type);
			if (slot <= 3)
			{
				code.U1(Opcode.Istore0 + kind * 4 + slot);
			}
			else if (slot <= 255)
			{
				code.U1(Opcode.Istore + kind);
				code.U1(slot);
			}
			else
			{
				code.U1(Opcode.Wide);
				code.U1(Opcode.Istore + kind);
				code.U2(slot);
			}
			prologueDepth = Math.Max(prologueDepth, type.Slots);
		}

		// where each instruction is; a branch that turns out to be too far makes the code longer, so again
		int count = instructions.Count;
		var offsets = new int[count + 1];
		var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(instructions);
		bool changed;
		do
		{
			changed = false;
			int offset = code.Length;
			for (int i = 0; i < count; ++i)
			{
				offsets[i] = offset;
				offset += Size(all[i], offset);
			}
			offsets[count] = offset;

			for (int i = 0; i < count; ++i)
			{
				ref var instruction = ref all[i];
				if (instruction.Form != Form.Branch || instruction.Long) continue;
				int distance = offsets[IndexOf((Label)instruction.Extra!)] - offsets[i];
				if (distance is >= short.MinValue and <= short.MaxValue) continue;
				instruction.Long = true;
				changed = true;
			}
		}
		while (changed);

		if (offsets[count] > MostCodeBytes)
			throw new ClassFileLimitException($"the method {className}.{methodName} needs {offsets[count]} bytes of code, and a method of the JVM has room for {MostCodeBytes}");

		// a conditional branch that became two instructions has a jump target of its own: the instruction behind them
		var behindLongBranches = new List<KeyValuePair<int, VerificationType[]>>();
		for (int i = 0; i < count; ++i)
		{
			ref var instruction = ref all[i];
			int offset = offsets[i];
			if (code.Length != offset) throw Bug("the code is not where it was counted to be");
			switch (instruction.Form)
			{
				case Form.Plain:
					code.U1(instruction.Opcode);
					break;
				case Form.U1:
					code.U1(instruction.Opcode);
					code.U1(instruction.A);
					break;
				case Form.U2:
					code.U1(instruction.Opcode);
					code.U2(instruction.A);
					break;
				case Form.Local:
					if (instruction.A > 255) code.U1(Opcode.Wide);
					code.U1(instruction.Opcode);
					if (instruction.A > 255) code.U2(instruction.A);
					else code.U1(instruction.A);
					break;
				case Form.Increment:
					if (IsShortIncrement(instruction))
					{
						code.U1(instruction.Opcode);
						code.U1(instruction.A);
						code.U1(instruction.B);
					}
					else
					{
						code.U1(Opcode.Wide);
						code.U1(instruction.Opcode);
						code.U2(instruction.A);
						code.U2(instruction.B);
					}
					break;
				case Form.InvokeInterface:
					code.U1(instruction.Opcode);
					code.U2(instruction.A);
					code.U1(instruction.B);
					code.U1(0);
					break;
				case Form.MultiNewArray:
					code.U1(instruction.Opcode);
					code.U2(instruction.A);
					code.U1(instruction.B);
					break;
				case Form.Branch:
				{
					var target = (Label)instruction.Extra!;
					int destination = offsets[IndexOf(target)];
					if (!instruction.Long)
					{
						code.U1(instruction.Opcode);
						code.U2(destination - offset);
					}
					else if (instruction.Opcode == Opcode.Goto)
					{
						code.U1(Opcode.GotoW);
						code.U4(destination - offset);
					}
					else
					{
						code.U1(Opcode.Opposite(instruction.Opcode));
						code.U2(8);
						code.U1(Opcode.GotoW);
						code.U4(destination - (offset + 3));
						// the stack is the same on both ways out of a conditional branch
						behindLongBranches.Add(new(offset + 8, target.Stack!));
					}
					break;
				}
				default:
				{
					var table = (SwitchTable)instruction.Extra!;
					code.U1(instruction.Opcode);
					for (int pad = Padding(offset); pad > 0; --pad) code.U1(0);
					code.U4(offsets[IndexOf(table.Default)] - offset);
					if (instruction.Form == Form.TableSwitch)
					{
						code.U4(table.Low);
						code.U4(table.Low + table.Targets.Length - 1);
						foreach (var target in table.Targets) code.U4(offsets[IndexOf(target)] - offset);
					}
					else
					{
						code.U4(table.Targets.Length);
						for (int n = 0; n < table.Targets.Length; ++n)
						{
							code.U4(table.Keys![n]);
							code.U4(offsets[IndexOf(table.Targets[n])] - offset);
						}
					}
					break;
				}
			}
		}

		var handlerTable = new ByteWriter(handlers.Count * 8 + 2);
		int handlerCount = 0;
		foreach (var handler in handlers)
		{
			if (handler.Start.Index < 0 || handler.End.Index < 0) throw Bug("an exception handler covers code between labels that were never set");
			int start = offsets[handler.Start.Index];
			int end = offsets[handler.End.Index];
			// all of the code it covered was dropped as unreachable
			if (start >= end) continue;
			handlerTable.U2(start);
			handlerTable.U2(end);
			handlerTable.U2(offsets[IndexOf(handler.Target)]);
			handlerTable.U2(handler.CatchType == null ? 0 : constants.Class(handler.CatchType));
			++handlerCount;
		}
		if (handlerCount > 65535) throw new ClassFileLimitException($"the method {className}.{methodName} needs more than 65535 entries in its exception table");

		var frameAt = new SortedDictionary<int, VerificationType[]>();
		foreach (var label in labels)
		{
			if (label.Index < 0 || label.Dead || !(label.Targeted || label.StartsCode)) continue;
			if (label.Index >= count) continue; // nothing jumps there: IndexOf has checked every target
			if (!frameAt.TryAdd(offsets[label.Index], label.Stack!) && !frameAt[offsets[label.Index]].AsSpan().SequenceEqual(label.Stack))
				throw Bug("two labels in front of the same instruction do not agree on the operand stack");
		}
		// a label there knows the stack better: it has seen every way that leads to it
		foreach (var frame in behindLongBranches) frameAt.TryAdd(frame.Key, frame.Value);
		ByteWriter? frameBytes = frames && frameAt.Count != 0 ? WriteFrames(frameAt, offsets) : null;

		var body = new ByteWriter(code.Length + handlerTable.Length + (frameBytes?.Length ?? 0) + 32);
		body.U2(Math.Max(maxDepth, prologueDepth));
		body.U2(slots.Count);
		body.U4(code.Length);
		body.Bytes(code);
		body.U2(handlerCount);
		body.Bytes(handlerTable);
		if (frameBytes == null)
		{
			body.U2(0);
		}
		else
		{
			body.U2(1);
			body.U2(constants.Utf8("StackMapTable"));
			body.U4(frameBytes.Length);
			body.Bytes(frameBytes);
		}

		output.U2(constants.Utf8("Code"));
		output.U4(body.Length);
		output.Bytes(body);
	}

	/// <summary>The instruction a jump or a handler leads to.</summary>
	private int IndexOf(Label label)
	{
		if (label.Index < 0) throw Bug("a jump leads to a label that was never set");
		if (label.Index >= instructions.Count) throw Bug("a jump leads behind the last instruction of the method");
		return label.Index;
	}

	/// <summary>
	/// The StackMapTable: for every place a jump or an exception leads to, what the local variables and the
	/// operand stack hold there. Each frame is written as its difference from the frame before it. The
	/// variables are the same in all of them, so behind the first one a frame is one byte where the stack
	/// is empty.
	/// </summary>
	private ByteWriter WriteFrames(SortedDictionary<int, VerificationType[]> frameAt, int[] offsets)
	{
		var locals = new List<VerificationType>();
		for (int slot = 0; slot < slots.Count; slot += slots[slot].Slots) locals.Add(slots[slot]);

		// what the JVM assumes at the first instruction: the parameters, and nothing in the other variables
		var before = new List<VerificationType>();
		for (int slot = 0; slot < firstLocalSlot; slot += slots[slot].Slots)
			before.Add(slot == 0 && !isStatic && methodName == "<init>" ? VerificationType.UninitializedThis : slots[slot]);

		var output = new ByteWriter(frameAt.Count * 2 + 16);
		output.U2(frameAt.Count);
		int previous = -1;
		foreach (var frame in frameAt)
		{
			var types = frame.Value;
			int delta = previous < 0 ? frame.Key : frame.Key - previous - 1;
			bool sameLocals = before.Count == locals.Count && before.SequenceEqual(locals);
			int added = locals.Count - before.Count;

			if (sameLocals && types.Length == 0)
			{
				if (delta < 64)
				{
					output.U1(delta);
				}
				else
				{
					output.U1(251);
					output.U2(delta);
				}
			}
			else if (sameLocals && types.Length == 1)
			{
				if (delta < 64)
				{
					output.U1(64 + delta);
				}
				else
				{
					output.U1(247);
					output.U2(delta);
				}
				WriteType(output, types[0], offsets);
			}
			else if (types.Length == 0 && added is >= 1 and <= 3 && before.SequenceEqual(locals.Take(before.Count)))
			{
				output.U1(251 + added);
				output.U2(delta);
				for (int i = before.Count; i < locals.Count; ++i) WriteType(output, locals[i], offsets);
			}
			else
			{
				output.U1(255);
				output.U2(delta);
				output.U2(locals.Count);
				foreach (var type in locals) WriteType(output, type, offsets);
				output.U2(types.Length);
				foreach (var type in types) WriteType(output, type, offsets);
			}

			before = locals;
			previous = frame.Key;
		}
		return output;
	}

	private void WriteType(ByteWriter output, VerificationType type, int[] offsets)
	{
		output.U1((int)type.Kind);
		if (type.Kind == VerificationKind.Object) output.U2(constants.Class(type.ClassName!));
		else if (type.Kind == VerificationKind.Uninitialized) output.U2(offsets[type.NewSite]);
	}
}
