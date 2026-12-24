using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

// Delegates.
//
// A method is no value to the JVM of the class files this target writes (no method handles, no
// invokedynamic). The address of a method (ldftn, ldvirtftn), which is what a delegate holds beside its
// target, is an object of a class of the jar that is derived from IL2X/Function: one class for each
// method an address is taken of, with one object (its static field 'instance') and a method 'invoke',
// which calls the method.
//
// 'invoke' takes the target of the delegate and then what the Invoke method of the delegate type takes,
// with every reference declared as an object: (Ljava/lang/Object;<parameters>)<result>. So delegate types
// whose parameters differ only in the classes they name share a method of IL2X/Function, and a delegate
// that takes more general or returns more special types than its method (variance) needs nothing more.
// IL2X/Function has one such method, which throws, for each of these descriptors the program uses.
//
// The constructor of a delegate type has no code: the call of it stores the target and the function.
// Its Invoke method is written here: a delegate with a list calls the delegates of the list in order, any
// other calls its function.
internal sealed partial class JavaMethodEmitter
{
	public const string FunctionClass = "IL2X/Function", FunctionInvoke = "invoke", FunctionInstance = "instance";

	/// <summary>A new delegate of the class of the one it is called on, with nothing set: what Delegate.Combine fills.</summary>
	public const string NewDelegateMethod = "$new";

	public static bool IsDelegateConstructor(ResolvedMethod method)
	{
		return method.IsRuntimeImplemented && method.IsConstructor && method.DeclaringType.IsDelegate && method.ParameterTypes.Count == 2;
	}

	public static bool IsDelegateInvoke(ResolvedMethod method)
	{
		return method.IsRuntimeImplemented && !method.IsStatic && method.DeclaringType.IsDelegate && method.Name == "Invoke";
	}

	private static ResolvedField DelegateField(JavaEmitState state, string name)
	{
		return state.Types.Delegate.FindField(name) ?? throw new CompilationException($"System.Delegate must declare the field {name}");
	}

	private static string Erased(string descriptor) => descriptor[0] is 'L' or '[' ? "Ljava/lang/Object;" : descriptor;

	/// <summary>
	/// The descriptor of the method of IL2X/Function that is called with a target and these arguments: what a
	/// delegate type with such an Invoke method calls, and what the class of a method that takes them has.
	/// </summary>
	private string FunctionDescriptor(IEnumerable<ResolvedType> parameters, ResolvedType result)
	{
		var text = new StringBuilder("(Ljava/lang/Object;");
		foreach (var parameter in parameters)
		{
			Kind(parameter);
			text.Append(Erased(names.Descriptor(parameter)));
		}
		Kind(result);
		string descriptor = text.Append(')').Append(Erased(names.Descriptor(result))).ToString();
		state.FunctionShapes.Add(descriptor);
		return descriptor;
	}

	/// <summary>The call of the constructor of a delegate type: the delegate takes its target and the object that stands for the method.</summary>
	private void EmitDelegateConstructor(IRCall call)
	{
		var target = DelegateField(state, "_target");
		var held = DelegateField(state, "_function");
		string owner = names.ClassName(types.Delegate);

		Emit(call.Operands[0]);
		code.Op(Opcode.Dup);
		EmitAs(call.Operands[1], target.FieldType);
		code.PutField(owner, names.FieldName(target), names.FieldDescriptor(target.FieldType));
		EmitAs(call.Operands[2], held.FieldType);
		code.PutField(owner, names.FieldName(held), names.FieldDescriptor(held.FieldType));
	}

	/// <summary>Pushes the object that stands for a method (ldftn).</summary>
	private void EmitFunction(IRFunctionPointer pointer)
	{
		string function = RequireFunction(pointer.Method, dispatched: false);
		code.GetStatic(function, FunctionInstance, "L" + function + ";");
	}

	/// <summary>Pushes the object that stands for the method an object answers a virtual call with (ldvirtftn): found when it is called.</summary>
	private void EmitFunction(IRVirtualFunctionPointer pointer)
	{
		string function = RequireFunction(pointer.Method, dispatched: true);
		Emit(pointer.Target);
		EmitNullCheckOfTop(keep: false);
		code.GetStatic(function, FunctionInstance, "L" + function + ";");
	}

	/// <summary>
	/// The class whose object stands for a method no code of the program takes the address of: a delegate of
	/// it is made at run time (<see cref="JavaReflection"/>). Null for a method that cannot be called that way.
	/// </summary>
	public static string? FunctionOf(JavaEmitState state, ResolvedMethod target)
	{
		try
		{
			return new JavaMethodEmitter(state, target, null!).RequireFunction(target, dispatched: false);
		}
		catch (JavaNotSupportedException)
		{
			return null;
		}
	}

	/// <summary>The class whose object stands for the method.</summary>
	private string RequireFunction(ResolvedMethod target, bool dispatched)
	{
		var key = (target, dispatched);
		if (state.Functions.TryGetValue(key, out string? name)) return name;

		name = names.HelperClass(names.HomeClass(target.DeclaringType) + (dispatched ? "$vfn$" : "$fn$") + names.MethodName(target).TrimStart('$'));
		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, name, FunctionClass);
		writer.AddField(Access.Public | Access.Static | Access.Final, FunctionInstance, "L" + name + ";");

		var init = writer.AddMethod(Access.Private, "<init>", "()V");
		init.Load(init.This);
		init.InvokeSpecial(FunctionClass, "<init>", "()V");
		init.Return();

		var first = writer.AddMethod(Access.Static, "<clinit>", "()V");
		first.New(name);
		first.Op(Opcode.Dup);
		first.InvokeSpecial(name, "<init>", "()V");
		first.PutStatic(name, FunctionInstance, "L" + name + ";");
		first.Return();

		// A delegate calls its function with its target and its own arguments. For an instance method the
		// target is the object. A static method is called with the arguments alone, or, by a delegate with one
		// parameter less than the method has, with the target as the first of them (an extension method that
		// was named on a value).
		var parameters = target.ParameterTypes;
		if (!target.IsStatic)
		{
			var body = writer.AddMethod(Access.Public, FunctionInvoke, FunctionDescriptor(parameters, target.ReturnType));
			new JavaMethodEmitter(state, target, body).EmitFunctionBody(bound: true, dispatched);

			// A delegate that is made at run time (MethodInfo.CreateDelegate) can have no target and take the
			// object as its first argument, which no delegate the C# compiler writes does.
			if (state.BindsDelegates && !dispatched && !target.DeclaringType.IsValueType && !target.DeclaringType.IsInterface)
			{
				body = writer.AddMethod(Access.Public, FunctionInvoke, FunctionDescriptor(parameters.Prepend(target.DeclaringType), target.ReturnType));
				new JavaMethodEmitter(state, target, body).EmitFunctionBody(bound: false, dispatched);
			}
		}
		else
		{
			var body = writer.AddMethod(Access.Public, FunctionInvoke, FunctionDescriptor(parameters, target.ReturnType));
			new JavaMethodEmitter(state, target, body).EmitFunctionBody(bound: false, dispatched);
			if (parameters.Count != 0 && Kind(parameters[0]) == JavaKind.Reference && parameters[0].Kind != ResolvedTypeKind.ByRef)
			{
				body = writer.AddMethod(Access.Public, FunctionInvoke, FunctionDescriptor(parameters.Skip(1), target.ReturnType));
				new JavaMethodEmitter(state, target, body).EmitFunctionBody(bound: true, dispatched);
			}
		}

		// only now: a method that cannot be called this way leaves no class behind
		state.AddHelper(writer);
		state.Functions.Add(key, name);
		return name;
	}

	/// <summary>
	/// The code of 'invoke' of the class that stands for <see cref="method"/>: the first parameter is the
	/// target of the delegate, the others are what the delegate was called with. With <paramref name="bound"/>
	/// the target is the first of what the method takes.
	/// </summary>
	private void EmitFunctionBody(bool bound, bool dispatched)
	{
		var owner = method.DeclaringType;
		var taken = new List<ResolvedType>(method.ParameterTypes.Count + 1);
		if (!method.IsStatic) taken.Add(owner);
		taken.AddRange(method.ParameterTypes);

		void Push(int index, ResolvedType type)
		{
			code.Load(code.Parameter(bound ? index : index + 1));
			if (index == 0 && !method.IsStatic && JavaNames.PassesThisByValue(owner))
			{
				// a method of a number is called on the number, and the target is its box
				string box = ClassForCast(owner);
				code.CheckCast(box);
				code.GetField(box, JavaTypeEmitter.ValueField, names.FieldDescriptor(owner));
				MaskLoaded(owner);
				return;
			}
			if (Kind(type) != JavaKind.Reference) return;
			if (index == 0 && !method.IsStatic)
			{
				string wanted = ClassForCast(owner);
				if (wanted != "java/lang/Object") code.CheckCast(wanted);
				return;
			}
			CastFromObject(type);
		}

		if (state.BindingOf(method) is { } binding)
		{
			EmitBound(method, binding, Push);
		}
		else
		{
			for (int i = 0; i < taken.Count; ++i) Push(i, taken[i]);
			if (dispatched && owner.IsInterface)
			{
				InvokeInterface(state, code, method);
			}
			else if (dispatched)
			{
				if (names.IsJavaClass(owner)) throw new CompilationException($"{method.FullName}: a type that is a class of Java cannot declare or override a virtual method with code");
				var declaration = owner.VTable[method.VTableSlot].Declaration;
				code.InvokeVirtual(names.ClassName(owner), names.SlotName(declaration), names.SlotDescriptor(declaration));
			}
			else
			{
				if (method.Body == null && !IsDelegateInvoke(method)) throw NotYet($"A delegate of a method without code that is no member of a class of Java ({method.FullName})");
				code.InvokeStatic(names.HomeClass(owner), names.MethodName(method), names.MethodDescriptor(method), owner.IsInterface);
			}
		}
		code.Return();
	}

	/// <summary>The code of the Invoke method of a delegate type, which is <see cref="method"/>.</summary>
	private void EmitDelegateInvoke()
	{
		var delegateType = method.DeclaringType;
		string self = names.HomeClass(delegateType);
		string name = names.MethodName(method);
		string descriptor = names.MethodDescriptor(method);
		string shape = FunctionDescriptor(method.ParameterTypes, method.ReturnType);
		bool returns = Kind(method.ReturnType) != JavaKind.Void;

		string owner = names.ClassName(types.Delegate);
		var target = DelegateField(state, "_target");
		var held = DelegateField(state, "_function");
		var list = DelegateField(state, "_invocationList");
		string listDescriptor = names.FieldDescriptor(list.FieldType);

		int items = code.DeclareLocal(listDescriptor);
		int index = code.DeclareLocal("I");
		int last = code.DeclareLocal("I");
		var single = code.NewBlockLabel();
		var next = code.NewBlockLabel();
		var final = code.NewBlockLabel();

		void Item(int at)
		{
			code.Load(items);
			code.Load(at);
			code.Op(Opcode.Aaload);
			code.CheckCast(self);
			for (int i = 0; i < method.ParameterTypes.Count; ++i) code.Load(code.Parameter(i + 1));
			code.InvokeStatic(self, name, descriptor);
		}

		// a delegate with a list calls the delegates of the list in order; the result is the one of the last.
		// A struct that is passed by value needs no copy for each: a method that changes its parameter copies it.
		code.Load(code.Parameter(0));
		code.GetField(owner, names.FieldName(list), listDescriptor);
		code.Store(items);
		code.Load(items);
		code.Branch(Opcode.Ifnull, single);
		code.Load(items);
		code.Op(Opcode.Arraylength);
		code.PushInt(1);
		code.Op(Opcode.Isub);
		code.Store(last);

		code.Mark(next);
		code.Load(index);
		code.Load(last);
		code.Branch(Opcode.IfIcmpge, final);
		Item(index);
		if (returns) code.PopValue();
		code.Increment(index, 1);
		code.Jump(next);

		code.Mark(final);
		Item(last);
		code.Return();

		code.Mark(single);
		code.Load(code.Parameter(0));
		code.GetField(owner, names.FieldName(held), names.FieldDescriptor(held.FieldType));
		code.Load(code.Parameter(0));
		code.GetField(owner, names.FieldName(target), names.FieldDescriptor(target.FieldType));
		for (int i = 0; i < method.ParameterTypes.Count; ++i) code.Load(code.Parameter(i + 1));
		code.InvokeVirtual(FunctionClass, FunctionInvoke, shape);
		if (Kind(method.ReturnType) == JavaKind.Reference) CastFromObject(method.ReturnType);
		code.Return();
	}

	/// <summary>The class IL2X/Function: one method for each form of call the delegates of the program have.</summary>
	public static ClassWriter EmitFunctionClass(JavaEmitState state)
	{
		var writer = new ClassWriter(state.Version, Access.Public | Access.Abstract | Access.Super, FunctionClass, "java/lang/Object");
		var init = writer.AddMethod(Access.Public, "<init>", "()V");
		init.Load(init.This);
		init.InvokeSpecial("java/lang/Object", "<init>", "()V");
		init.Return();

		foreach (string shape in state.FunctionShapes.Order(StringComparer.Ordinal))
		{
			// reached only by a delegate whose method does not fit its type, which no compiler writes
			var code = writer.AddMethod(Access.Public, FunctionInvoke, shape);
			code.New("java/lang/UnsupportedOperationException");
			code.Op(Opcode.Dup);
			code.PushString("The method of the delegate cannot be called this way: " + shape);
			code.InvokeSpecial("java/lang/UnsupportedOperationException", "<init>", "(Ljava/lang/String;)V");
			code.Throw();
		}
		return writer;
	}
}
