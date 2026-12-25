using IL2X.Core.IR;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

// Structs, and the boxes of numbers.
//
// A struct is a class of the JVM, and a value of it is an object that some place owns: every variable,
// every field and every element of an array of a struct type holds an object of its own from the moment
// it exists to its end, never null and never the object of another place. Giving a place a value copies
// the fields into its object ($set), and a place is made the default value by clearing its object ($clear).
// So the address of a place of a struct type is simply its object: a 'ref S', the 'this' of a method of
// the struct and the place itself are the same reference, and writing through one is seen through all.
//
// A value on the operand stack is a reference to the object of the place it was read from. Nothing keeps
// such a reference: whatever takes the value copies it, or reads it and lets it go, before the statement
// ends. Two things take a value without copying it:
//   * A method takes a struct parameter as the reference it is given. It makes a copy of its own when it
//     starts if it changes the parameter. The caller passes the object of one of its own variables when
//     nothing else can reach that variable while the call runs, and a new copy of anything else.
//   * A method returns the reference it has, and its caller copies it in the statement of the call.
//
// A boxed struct is one more object of the class of the struct, owned by nobody else. A boxed number or
// enum is an object of the class of its type, which has the number as its one field.
internal sealed partial class JavaMethodEmitter
{
	/// <summary>The variables of a struct type the method changes: it assigns to them, or writes through their address.</summary>
	private readonly HashSet<IRVariable> changed = [];

	/// <summary>The variables of a struct type whose address is handed on, so that something else can reach them while a call runs.</summary>
	private readonly HashSet<IRVariable> shared = [];

	/// <summary>
	/// The variables of any other type whose address is handed on. Such a variable is an object with its
	/// value as a field for the whole method (<see cref="JavaRefs"/>), and that object is its address.
	/// </summary>
	private readonly HashSet<IRVariable> cells = [];

	/// <summary>
	/// The variables of the evaluation stack that are given references of classes their own type is no base
	/// of, with the nearest class all of them derive from. The compiler gives such a variable the type of the
	/// first value it sees (<c>a ? new A() : new B()</c> where both are an <c>I</c>: the variable is an
	/// <c>A</c>), which is all the same to a target where every reference is an address. To the verifier of
	/// the JVM the variable is of the class it is declared with.
	/// </summary>
	private readonly Dictionary<IRVariable, ResolvedType> merged = [];

	/// <summary>
	/// The variables that hold the address of memory a span is made over: what <c>stackalloc</c> gave, or the
	/// constant data of a field. The value is what the variable was given, null when the variable is given
	/// something a second time. Such a variable is no variable of the JVM: where the span is made, an array
	/// is made in place of the memory (<see cref="EmitSpanOverMemory"/>), and any other use of the variable
	/// is unsafe code.
	/// </summary>
	private readonly Dictionary<IRVariable, IRExpression?> memory = [];

	private void NoteMemory(IRAssign assign)
	{
		bool first = !memory.ContainsKey(assign.Target);
		memory[assign.Target] = first && assign.Value is IRLocalAlloc or IRStaticFieldAddress { Field.InitialValue: not null } ? assign.Value : null;
	}

	/// <summary>The constructor of Span or ReadOnlySpan that takes a pointer and a length.</summary>
	private static bool IsSpanOverMemory(ResolvedMethod called)
	{
		return called.Name == ".ctor" && called.ParameterTypes.Count == 2 && called.ParameterTypes[0].Kind == ResolvedTypeKind.Pointer
			&& called.DeclaringType.Definition is { Namespace: "System", Name: "Span`1" or "ReadOnlySpan`1" } && called.DeclaringType.GenericArguments.Count == 1;
	}

	/// <summary>
	/// A span over memory of the stack (<c>Span&lt;T&gt; s = stackalloc T[n]</c>) or over constant data
	/// (<c>ReadOnlySpan&lt;byte&gt; s = [1, 2, 3]</c>): a span over a new array of that length, which the JVM
	/// clears as .NET clears the memory, or over the array with the data (<see cref="EmitDataArray"/>).
	/// </summary>
	private void EmitSpanOverMemory(IRCall call)
	{
		var owner = call.Method.DeclaringType;
		var elementType = owner.GenericArguments[0];
		var arrayType = types.GetArrayType(elementType);
		var source = call.Operands[1];
		if (source is IRVariableRef { Variable: var variable }) source = memory.GetValueOrDefault(variable);

		ResolvedField Field(string name) => owner.InstanceFields.FirstOrDefault(field => field.Name == name)
			?? throw new CompilationException($"{owner.FullName} of the core library has no field {name}");
		var array = Field("_array");
		var start = Field("_start");
		var length = Field("_length");
		string home = names.ClassName(owner);
		void Put(ResolvedField field) => code.PutField(home, names.FieldName(field), names.FieldDescriptor(field.FieldType));

		switch (source)
		{
			case IRLocalAlloc:
				Kind(elementType);
				EmitAs(call.Operands[0], owner);
				code.Op(Opcode.Dup);
				code.Op(Opcode.Dup);
				EmitOperand(call.Operands[2], JavaKind.Int);
				if (IsStruct(elementType)) code.InvokeStatic(names.HomeClass(elementType), JavaTypeEmitter.ArrayMethod, "(I)" + names.FieldDescriptor(arrayType));
				else code.NewArray(names.FieldDescriptor(arrayType).Substring(1));
				Put(array);
				code.PushInt(0);
				Put(start);
				code.Op(Opcode.Dup);
				code.GetField(home, names.FieldName(array), names.FieldDescriptor(array.FieldType));
				code.Op(Opcode.Arraylength);
				Put(length);
				break;

			case IRStaticFieldAddress data:
				EmitAs(call.Operands[0], owner);
				code.Op(Opcode.Dup);
				code.Op(Opcode.Dup);
				EmitDataArray(data.Field, arrayType);
				Put(array);
				code.PushInt(0);
				Put(start);
				EmitOperand(call.Operands[2], JavaKind.Int);
				Put(length);
				break;

			default:
				throw JavaNotSupportedException.Unsafe("pointers");
		}
	}

	/// <summary>The type a variable has to the JVM.</summary>
	private ResolvedType TypeOf(IRVariable variable) => merged.GetValueOrDefault(variable, variable.Type);

	private void Merge(IRVariable variable, IRExpression value)
	{
		if (variable.Kind != IRVariableKind.StackSlot || value is IRConstNull) return;
		var declared = TypeOf(variable);
		var given = value is IRVariableRef { Variable: var from } ? TypeOf(from) : value.Type;
		if (declared.IsValueType || declared.IsInterface || declared.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer or ResolvedTypeKind.FunctionPointer) return;
		if (given.IsValueType || given.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer or ResolvedTypeKind.FunctionPointer) return;
		if (declared == given || given.IsAssignableTo(declared)) return;

		var common = declared.IsArray || given.IsArray || given.IsInterface ? null : declared.BaseType;
		while (common != null && !given.IsAssignableTo(common)) common = common.BaseType;
		merged[variable] = common ?? state.Types.Object;
	}

	/// <summary>A reference to a place that is no struct: an object of one of the classes of <see cref="JavaRefs"/>.</summary>
	private static bool IsPlaceRef(ResolvedType type) => type.Kind == ResolvedTypeKind.ByRef && !IsStruct(type.ElementType!);

	private enum AddressUse
	{
		/// <summary>The address is read through where it is taken.</summary>
		Read,

		/// <summary>The address is written through where it is taken.</summary>
		Written,

		/// <summary>The address goes somewhere else: an argument, a variable, a result.</summary>
		HandedOn
	}

	private static bool IsStruct(ResolvedType type) => type.Kind == ResolvedTypeKind.Struct;

	/// <summary>Finds out how the method uses the addresses of its struct variables.</summary>
	private void FindStructUses()
	{
		foreach (var block in body.Blocks)
		{
			foreach (var statement in block.Statements)
			{
				switch (statement)
				{
					case IRAssign assign:
						if (IsStruct(assign.Target.Type)) changed.Add(assign.Target);
						Merge(assign.Target, assign.Value);
						if (assign.Target.Type.Kind == ResolvedTypeKind.Pointer) NoteMemory(assign);
						Look(assign.Value, AddressUse.HandedOn);
						break;
					case IRStoreField store:
						Look(store.Target, AddressUse.Written);
						Look(store.Value, AddressUse.HandedOn);
						break;
					case IRStoreIndirect store:
						Look(store.Address, AddressUse.Written);
						Look(store.Value, AddressUse.HandedOn);
						break;
					case IRInitObject init:
						Look(init.Address, AddressUse.Written);
						break;
					default:
						foreach (var operand in statement.Operands) Look(operand, AddressUse.HandedOn);
						break;
				}
			}
			foreach (var operand in block.Terminator.Operands) Look(operand, AddressUse.HandedOn);
		}
	}

	/// <param name="use">What happens to the value of the expression when it is an address.</param>
	private void Look(IRExpression expression, AddressUse use)
	{
		switch (expression)
		{
			case IRVariableAddress address:
				if (!IsStruct(address.Variable.Type))
				{
					if (use == AddressUse.HandedOn) cells.Add(address.Variable);
					return;
				}
				if (use != AddressUse.Read) changed.Add(address.Variable);
				if (use == AddressUse.HandedOn) shared.Add(address.Variable);
				return;

			case IRFieldAddress field:
				// the address of a field of the variable is used as the address of the variable would be
				Look(field.Target, use);
				return;

			case IRLoadField load:
				Look(load.Target, AddressUse.Read);
				return;

			case IRLoadIndirect load:
				Look(load.Address, AddressUse.Read);
				return;

			case IRCall call:
				for (int i = 0; i < call.Operands.Length; ++i)
				{
					// a method of a value type cannot keep the address it is called on
					if (i == 0 && !call.Method.IsStatic && call.Method.DeclaringType.IsValueType)
						Look(call.Operands[0], IsReadOnly(call.Method) || call.Method.DeclaringType.Kind != ResolvedTypeKind.Struct ? AddressUse.Read : AddressUse.Written);
					else if (i == 0 && IsVolatileRead(call))
						Look(call.Operands[0], AddressUse.Read);
					else if (i == 1 && state.BindingOf(call.Method) is { Kind: JavaBindingKind.MonitorEnter })
						Look(call.Operands[1], AddressUse.Written);   // the flag of Monitor.Enter(object, ref bool), set where the call stands
					else Look(call.Operands[i], AddressUse.HandedOn);
				}
				return;

			default:
				foreach (var operand in expression.Operands) Look(operand, AddressUse.HandedOn);
				return;
		}
	}

	/// <summary>The method does not change the struct it is called on (<c>readonly</c> on the method or on the struct).</summary>
	private static bool IsReadOnly(ResolvedMethod called)
	{
		const string attributeName = "System.Runtime.CompilerServices.IsReadOnlyAttribute";
		static bool Has(Mono.Cecil.ICustomAttributeProvider? provider)
		{
			if (provider is not { HasCustomAttributes: true }) return false;
			foreach (var attribute in provider.CustomAttributes)
			{
				if (attribute.AttributeType.FullName == attributeName) return true;
			}
			return false;
		}
		return !called.IsConstructor && (Has(called.Definition) || Has(called.DeclaringType.Definition));
	}

	/// <summary>The expression names the address of the variable somewhere inside it.</summary>
	private static bool Addresses(IRExpression expression, IRVariable variable)
	{
		if (expression is IRVariableAddress address && address.Variable == variable) return true;
		foreach (var operand in expression.Operands)
		{
			if (Addresses(operand, variable)) return true;
		}
		return false;
	}

	/// <summary>What a method does before its first statement for the structs it holds.</summary>
	private void EmitStructEntry()
	{
		if (method.IsStaticConstructor) JavaTypeEmitter.EmitStaticInstances(state, method.DeclaringType, code);

		foreach (var parameter in body.Parameters)
		{
			if (cells.Contains(parameter))
			{
				// a parameter whose address goes somewhere lives in an object from here on
				var kind = Kind(parameter.Type);
				int given = slots[parameter];
				slots.Remove(parameter);
				code.Load(SlotOf(parameter));
				code.Load(given);
				code.PutField(JavaRefs.ClassOf(kind), JavaRefs.ValueField, JavaRefs.ValueDescriptor(kind));
				continue;
			}

			// a struct parameter the method changes is a copy of its own from here on
			if (!IsStruct(parameter.Type) || !changed.Contains(parameter)) continue;
			code.Load(slots[parameter]);
			EmitCopy(parameter.Type);
			code.Store(slots[parameter]);
		}
	}

	// ------------------------------------------------------------------ references to places that are no structs

	/// <summary>
	/// Pushes a reference to the number a method of a primitive type or an enum is called on, for the code
	/// that hands it on as a reference: an object with a copy of the number. The method got the number
	/// and not its place, so what is written through the reference stays in the copy; no method of these
	/// types writes its number.
	/// </summary>
	private void EmitThisCell()
	{
		var kind = Kind(JavaNames.Underlying(method.DeclaringType));
		string cell = JavaRefs.Require(state, kind);
		code.New(cell);
		code.Op(Opcode.Dup);
		code.InvokeSpecial(cell, "<init>", "()V");
		code.Op(Opcode.Dup);
		EmitLoadVariable(body.Parameters[0]);
		code.PutField(cell, JavaRefs.ValueField, JavaRefs.ValueDescriptor(kind));
	}

	/// <summary>Pushes a reference to a field: of the object <paramref name="target"/>, or with null a static one.</summary>
	private void EmitFieldRef(IRExpression? target, ResolvedField field)
	{
		var owner = field.DeclaringType;
		if (JavaNames.PassesThisByValue(owner)) throw NotYet("A reference to the number a method of a primitive type is called on");
		if (target != null && owner.InlineArrayLength > 0) throw NotYet("The field of an inline array that is used by its name");
		if (target == null)
		{
			if (field.InitialValue != null) throw NotYet("Constant data that is read where it lies");
			if (owner.IsInterface) throw NotYet("Static fields of interfaces");
		}

		var kind = Kind(field.FieldType);
		if (target == null && field.IsThreadStatic)
		{
			// a reference to the field of the object the calling thread has: it stays a reference to the
			// field of that thread, whoever uses it
			string holder = JavaRefs.RequireThreadStatics(state, owner);
			string reference = JavaRefs.RequireField(state, holder, names.FieldName(field), names.FieldDescriptor(field.FieldType), kind, "L" + holder + ";");
			code.New(reference);
			code.Op(Opcode.Dup);
			code.InvokeStatic(holder, JavaRefs.ThreadStaticsGet, "()L" + holder + ";");
			code.InvokeSpecial(reference, "<init>", "(L" + holder + ";)V");
			return;
		}

		string home = target == null ? names.HomeClass(owner) : names.ClassName(owner);
		string made = JavaRefs.RequireField(state, home, names.FieldName(field), names.FieldDescriptor(field.FieldType), kind, target == null ? null : "L" + home + ";");

		code.New(made);
		code.Op(Opcode.Dup);
		if (target == null)
		{
			code.InvokeSpecial(made, "<init>", "()V");
			return;
		}
		EmitFieldTarget(target, field);
		code.InvokeSpecial(made, "<init>", "(L" + home + ";)V");
	}

	private void EmitElementRef(IRExpression elements, IRExpression index, ResolvedType elementType)
	{
		Kind(elementType);
		char element = names.FieldDescriptor(elementType)[0];
		string made = JavaRefs.RequireElement(state, element);
		string array = element is 'L' or '[' ? "[Ljava/lang/Object;" : "[" + element;

		code.New(made);
		code.Op(Opcode.Dup);
		EmitArray(elements, elementType);
		EmitOperand(index, JavaKind.Int);
		code.InvokeSpecial(made, "<init>", "(" + array + "I)V");
	}

	/// <summary>Pushes a reference to the number in a box.</summary>
	private void EmitBoxRef(IRUnbox unbox)
	{
		var type = unbox.ValueType;
		var kind = Kind(type);
		string home = names.HomeClass(type);
		string made = JavaRefs.RequireField(state, home, JavaTypeEmitter.ValueField, names.FieldDescriptor(type), kind, "L" + home + ";");

		code.New(made);
		code.Op(Opcode.Dup);
		EmitUnboxed(unbox);
		code.InvokeSpecial(made, "<init>", "(L" + home + ";)V");
	}

	private string StructDescriptor(ResolvedType type) => "L" + names.HomeClass(type) + ";";

	/// <summary>Replaces the struct on the stack by a new object with the same fields.</summary>
	private void EmitCopy(ResolvedType type)
	{
		if (!code.IsReachable) return;
		code.InvokeVirtual(names.HomeClass(type), JavaTypeEmitter.CopyMethod, "()" + StructDescriptor(type));
	}

	/// <summary>With the object of a place and a value on the stack: the place takes the value.</summary>
	private void EmitSet(ResolvedType type)
	{
		if (!code.IsReachable) return;
		code.InvokeVirtual(names.HomeClass(type), JavaTypeEmitter.SetMethod, "(" + StructDescriptor(type) + ")V");
	}

	/// <summary>
	/// Pushes a struct argument of a call: the object of a variable of this method that nothing else reaches
	/// while the call runs, or a copy.
	/// </summary>
	private void EmitStructArgument(IRCall call, int index, ResolvedType type)
	{
		var operand = call.Operands[index];
		EmitAs(operand, type);

		if (operand is IRVariableRef { Variable: var variable } && !shared.Contains(variable))
		{
			bool addressed = false;
			for (int i = 0; i < call.Operands.Length && !addressed; ++i) addressed = i != index && Addresses(call.Operands[i], variable);
			if (!addressed) return;
		}
		EmitCopy(type);
	}

	// ------------------------------------------------------------------ boxes

	private void EmitBox(IRBox box)
	{
		var type = box.ValueType;
		Kind(type);
		if (IsStruct(type))
		{
			EmitAs(box.Value, type);
			EmitCopy(type);
			return;
		}
		if (!JavaTypeEmitter.IsValueClass(state, type)) throw NotYet($"Boxing a value of {type.FullName}");

		EmitAs(box.Value, type);
		string home = names.HomeClass(type);
		code.InvokeStatic(home, JavaTypeEmitter.BoxMethod, "(" + names.Descriptor(type) + ")L" + home + ";");
	}

	/// <summary>Pushes the box as an object of the class of its value type; the JVM throws when it is one of another class.</summary>
	private void EmitUnboxed(IRUnbox unbox)
	{
		Kind(unbox.ValueType);
		Emit(unbox.Value);
		if (unbox.ValueType.Kind != ResolvedTypeKind.Struct) state.Boxes.Add(unbox.ValueType);
		code.CheckCast(names.HomeClass(unbox.ValueType));
	}

	/// <summary>Pushes the number in the box of a primitive type or an enum.</summary>
	private void EmitNumberIn(IRUnbox unbox)
	{
		var type = unbox.ValueType;
		if (JavaTypeEmitter.UnboxesLoosely(type) && JavaTypeEmitter.IsValueClass(state, type))
		{
			// the box can be one of an enum for its integer type and the other way round
			Kind(type);
			Emit(unbox.Value);
			state.Boxes.Add(type);
			code.InvokeStatic(names.HomeClass(type), JavaTypeEmitter.UnboxMethod, "(Ljava/lang/Object;)" + names.Descriptor(type));
			return;
		}
		EmitUnboxed(unbox);
		code.GetField(names.HomeClass(type), JavaTypeEmitter.ValueField, names.FieldDescriptor(type));
		MaskLoaded(type);
	}
}
