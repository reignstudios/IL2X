using IL2X.Core.IR;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

// Calls.
//
// A method of the program is called by name as the static method that holds its code. A virtual method
// and a method of an interface are called on the object, through the method of its class that stands
// for the slot (JavaTypeEmitter). A member of a class of Java ([NativeExtern(NativeTarget.Java, ...)]) is
// the instruction of the JVM its binding names.
internal sealed partial class JavaMethodEmitter
{
	private void EmitCall(IRCall call)
	{
		var called = call.Method;
		if (IsDelegateConstructor(called))
		{
			EmitDelegateConstructor(call);
			return;
		}

		if (IsSpanOverMemory(called))
		{
			EmitSpanOverMemory(call);
			return;
		}

		if (IsVolatileRead(call))
		{
			// the field is a volatile field of the JVM: reading it is the volatile read
			EmitValueAt(call.Operands[0], called.ReturnType);
			return;
		}

		if (state.BindingOf(called) is { } binding)
		{
			EmitBoundCall(call, binding);
			return;
		}

		if (!called.HasILBody && !called.IsAbstract && !IsDelegateInvoke(called))
		{
			if (called.DeclaringType.IsDelegate) throw NotYet("Asynchronous calls of delegates (BeginInvoke, EndInvoke)");

			// a member the core library declares for pointers and has no code for (IntPtr.ToPointer)
			static bool IsPointer(ResolvedType type) => type.Kind is ResolvedTypeKind.Pointer or ResolvedTypeKind.FunctionPointer;
			if (IsPointer(called.ReturnType) || called.ParameterTypes.Any(IsPointer)) throw JavaNotSupportedException.Unsafe("pointers");
			throw NotYet($"A method without code that is no member of a class of Java ({called.FullName})");
		}

		var owner = called.DeclaringType;
		int first = 0;
		if (!called.IsStatic)
		{
			if (call.Kind == IRCallKind.Direct && JavaNames.PassesThisByValue(owner))
			{
				EmitValueAt(call.Operands[0], owner);
			}
			else if (IsStruct(owner))
			{
				// the object of the place the method is called on, which is never null
				EmitAs(call.Operands[0], owner);
			}
			else
			{
				EmitAs(call.Operands[0], owner);
				if (call.Kind == IRCallKind.Direct && call.NullCheck && call.Operands[0] is not IRAllocateObject) EmitNullCheckOfTop(keep: true);
			}
			first = 1;
		}
		for (int i = 0; i < called.ParameterTypes.Count; ++i)
		{
			if (IsStruct(called.ParameterTypes[i])) EmitStructArgument(call, first + i, called.ParameterTypes[i]);
			else EmitAs(call.Operands[first + i], called.ParameterTypes[i]);
		}

		switch (call.Kind)
		{
			case IRCallKind.Virtual when called.IsVirtual && !owner.IsInterface:
			{
				if (names.IsJavaClass(owner)) throw new CompilationException($"{called.FullName}: a type that is a class of Java cannot declare or override a virtual method with code");
				var declaration = owner.VTable[called.VTableSlot].Declaration;
				code.InvokeVirtual(names.ClassName(owner), names.SlotName(declaration), names.SlotDescriptor(declaration));
				Fit(declaration.ReturnType, called.ReturnType, null, narrow: false);
				break;
			}

			case IRCallKind.Interface or IRCallKind.Virtual when owner.IsInterface && !called.IsStatic:
				InvokeInterface(state, code, called);
				break;

			case IRCallKind.GenericVirtual:
				InvokeGenericVirtual(state, code, called);
				break;

			default:
				code.InvokeStatic(names.HomeClass(owner), names.MethodName(called), names.MethodDescriptor(called), owner.IsInterface);
				break;
		}
	}

	/// <summary>
	/// A call of Volatile.Read with the address of a field that is declared volatile, which is what the
	/// compiler makes of every read of such a field. (A write stays a call: Interlocked works under a lock on
	/// this target, and a write beside it could be lost.)
	/// </summary>
	private static bool IsVolatileRead(IRCall call)
	{
		var called = call.Method;
		if (!called.IsStatic || call.Operands.Length != 1 || called.Name is not ("Read" or "ReadObject")) return false;
		if (called.DeclaringType.FullName != "System.Threading.Volatile") return false;
		return call.Operands[0] switch
		{
			IRFieldAddress address => JavaNames.IsVolatile(address.Field),
			IRStaticFieldAddress address => JavaNames.IsVolatile(address.Field) && !address.Field.IsThreadStatic,
			_ => false
		};
	}

	// ------------------------------------------------------------------ members of classes of Java

	private void EmitBoundCall(IRCall call, JavaBinding binding)
	{
		var called = call.Method;
		var owner = called.DeclaringType;
		int count = called.ParameterTypes.Count + (called.IsStatic ? 0 : 1);
		if (call.Operands.Length != count) throw new InvalidOperationException($"a call of {called.FullName} has {call.Operands.Length} arguments");
		if (binding.Kind == JavaBindingKind.Unsafe) throw JavaNotSupportedException.Unsafe($"a call of {called.DeclaringType.FullName}.{called.Name}");
		if (binding.Kind == JavaBindingKind.Unbox)
		{
			// what the instruction of IL is: the object of a struct, a reference to the number of any other box
			Emit(new IRUnbox(call.Operands[0], called.GenericArguments[0], call.Type));
			return;
		}
		if (binding.Kind is JavaBindingKind.RefArray or JavaBindingKind.RefIndex)
		{
			// what the object of a reference says about its place (a reference to a struct is the struct, and says nothing)
			bool array = binding.Kind == JavaBindingKind.RefArray;
			var place = called.ParameterTypes[0].ElementType!;
			if (IsStruct(place))
			{
				if (array) code.PushNull();
				else code.PushInt(0);
				return;
			}
			Emit(call.Operands[0]);
			if (!code.IsReachable) return;
			code.InvokeVirtual(JavaRefs.Require(state, Kind(place)), array ? JavaRefs.ArrayMethod : JavaRefs.IndexMethod, array ? "()Ljava/lang/Object;" : "()I");
			return;
		}
		if (binding.Kind is JavaBindingKind.Virtual or JavaBindingKind.Interface && IsCallOfBase(call)) throw NotYet("Calls of a method of a base class that is a class of Java (base.ToString())");

		if (binding.Kind is JavaBindingKind.MonitorEnter or JavaBindingKind.MonitorExit)
		{
			// the instruction stands where the call stands: a monitor belongs to the method that took it
			// (the object is the one the instruction gets, not a result of the check: the JVM compiles a
			// method with monitors only when it can see that each is given back, and it follows the object)
			EmitAs(call.Operands[0], types.Object);
			code.Op(Opcode.Dup);
			CallExport("monitor.object");
			code.Op(binding.Kind == JavaBindingKind.MonitorEnter ? Opcode.Monitorenter : Opcode.Monitorexit);
			if (call.Operands.Length == 2) EmitStoreAt(call.Operands[1], new IRConstInt(1, types.Boolean), types.Boolean);
			return;
		}

		EmitBound(called, binding, (index, type) =>
		{
			if (index == 0 && !called.IsStatic && JavaNames.PassesThisByValue(owner)) EmitValueAt(call.Operands[0], owner);
			else EmitAs(call.Operands[index], type);
		});
	}

	/// <summary>
	/// Adds a static method with the name and the descriptor a method with code would have, for a method
	/// that is a member of Java: what a slot of a box calls (the <c>ToString</c> of a boxed int).
	/// </summary>
	// ------------------------------------------------------------------ generic virtual methods

	/// <summary>
	/// Calls a generic virtual method, with the object and the arguments on the stack: through a static
	/// method of the type that declares it, <c>&lt;method&gt;$d</c>, which compares the class of the object
	/// with the class of every type of the program the object can be of and calls what that type implements
	/// the method with. (A class cannot have a method for every instantiation of a generic method in
	/// advance, but the whole program is known, so the set of types is closed.) An object of no listed
	/// class is not reached; the method throws InvalidCastException for one, as the other targets do.
	/// </summary>
	public static void InvokeGenericVirtual(JavaEmitState state, CodeBuilder code, ResolvedMethod declaration)
	{
		var names = state.Names;
		var owner = declaration.DeclaringType;
		string home = names.HomeClass(owner), name = names.MethodName(declaration) + "$d", descriptor = names.MethodDescriptor(declaration);

		if (state.ArrayDispatchers.Add(("generic", declaration)))
		{
			var writer = state.ClassOf(owner) ?? throw new CompilationException($"{declaration.FullName}: the type of a generic virtual method has no class");
			var made = writer.AddMethod(Access.Public | Access.Static, name, descriptor);
			int classOf = made.DeclareLocal("Ljava/lang/Class;");
			made.Load(made.Parameter(0));
			made.InvokeVirtual("java/lang/Object", "getClass", "()Ljava/lang/Class;");
			made.Store(classOf);

			foreach (var candidate in state.Program.UsedTypes)
			{
				if (!(candidate.IsConstructed || candidate.IsBoxed) || candidate.IsArray || !candidate.IsAssignableTo(owner)) continue;
				var implementation = candidate.FindGenericVirtualImplementation(declaration);
				if (implementation == null || !JavaTypeEmitter.IsCallable(state, implementation)) continue;

				bool value = candidate.IsValueType;
				if (value && !JavaTypeEmitter.IsValueClass(state, candidate)) continue;
				string candidateClass = value ? names.HomeClass(candidate) : names.ClassName(candidate);

				var next = made.NewLabel();
				made.Load(classOf);
				made.PushClass(candidateClass);
				made.Branch(Opcode.IfAcmpne, next);

				made.Load(made.Parameter(0));
				made.CheckCast(candidateClass);
				if (value && implementation.DeclaringType == candidate && JavaNames.PassesThisByValue(candidate))
				{
					made.GetField(candidateClass, JavaTypeEmitter.ValueField, names.FieldDescriptor(candidate));
					if (JavaNames.Underlying(candidate).Kind == ResolvedTypeKind.Byte)
					{
						made.PushInt(255);
						made.Op(Opcode.Iand);
					}
				}
				for (int i = 0; i < declaration.ParameterTypes.Count; ++i) made.Load(made.Parameter(i + 1));
				made.InvokeStatic(names.HomeClass(implementation.DeclaringType), names.MethodName(implementation), names.MethodDescriptor(implementation), implementation.DeclaringType.IsInterface);
				made.Return();
				made.Mark(next);
			}

			made.New("java/lang/ClassCastException");
			made.Op(Opcode.Dup);
			made.InvokeSpecial("java/lang/ClassCastException", "<init>", "()V");
			made.Throw();
		}
		code.InvokeStatic(home, name, descriptor, owner.IsInterface);
	}

	// ------------------------------------------------------------------ arrays behind interfaces

	public const string IsMethod = "$is", ArrayCallSuffix = "$a";

	/// <summary>
	/// Calls a method of an interface, with the object and the arguments on the stack. An interface arrays
	/// implement in .NET (<see cref="JavaNames.IsArrayInterface"/>) is called through a static method of
	/// the interface, <c>&lt;method&gt;$a</c>: it calls the method of the interface when the object is of
	/// a class that implements it, and for an array the method of the core library that implements the
	/// interface for arrays (IL2X.Runtime.SZArrayHelper&lt;T&gt;, whose methods run with the array as their
	/// object). An interface no array type of the program implements is called directly.
	/// </summary>
	public static void InvokeInterface(JavaEmitState state, CodeBuilder code, ResolvedMethod method)
	{
		var names = state.Names;
		var owner = method.DeclaringType;
		string home = names.HomeClass(owner), name = names.SlotName(method), descriptor = names.SlotDescriptor(method);
		var arrays = state.ArraysOf(owner);
		if (arrays.Count == 0)
		{
			code.InvokeInterface(home, name, descriptor);
			return;
		}

		string taken = "(Ljava/lang/Object;" + descriptor.Substring(1);
		if (state.ArrayDispatchers.Add(method))
		{
			var made = state.ClassOf(owner)!.AddMethod(Access.Public | Access.Static, name + ArrayCallSuffix, taken);
			var direct = made.NewLabel();
			made.Load(made.Parameter(0));
			made.InstanceOf(home);
			made.Branch(Opcode.Ifne, direct);

			var seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (var array in arrays)
			{
				string arrayClass = names.ObjectClass(array);
				var implementation = array.FindInterfaceImplementation(method);
				if (implementation == null || !JavaTypeEmitter.IsCallable(state, implementation) || !seen.Add(arrayClass)) continue;

				var next = made.NewLabel();
				made.Load(made.Parameter(0));
				made.InstanceOf(arrayClass);
				made.Branch(Opcode.Ifeq, next);
				made.Load(made.Parameter(0));

				// the methods for arrays take any object, the methods of System.String a string
				if (!array.IsArray) made.CheckCast(arrayClass);
				for (int i = 0; i < method.ParameterTypes.Count; ++i) made.Load(made.Parameter(i + 1));
				made.InvokeStatic(names.HomeClass(implementation.DeclaringType), names.MethodName(implementation), names.MethodDescriptor(implementation));
				made.Return();
				made.Mark(next);
			}

			// an object of a class, null (the JVM throws as for every call) or an object that is neither (the cast throws)
			made.Mark(direct);
			made.Load(made.Parameter(0));
			made.CheckCast(home);
			for (int i = 0; i < method.ParameterTypes.Count; ++i) made.Load(made.Parameter(i + 1));
			made.InvokeInterface(home, name, descriptor);
			made.Return();
		}
		code.InvokeStatic(home, name + ArrayCallSuffix, taken, true);
	}

	/// <summary>
	/// With a reference on the stack: 1 when it is an object of the type, else 0. For an interface arrays
	/// implement that is the static method <c>$is</c> of the interface, which knows the array types of the
	/// program that do.
	/// </summary>
	public static void EmitTypeTest(JavaEmitState state, CodeBuilder code, ResolvedType target, string targetClass)
	{
		if (target == state.Types.Array)
		{
			// System.Array is java.lang.Object to the JVM, which every object is
			var asked = state.Export("array.is");
			code.InvokeStatic(state.Names.HomeClass(asked.DeclaringType), state.Names.MethodName(asked), state.Names.MethodDescriptor(asked));
			return;
		}
		if (target is { IsArray: true, IsSZArray: false })
		{
			// an array of several dimensions: of that many, and with elements of the type
			var data = state.Export("multiarray.data");
			code.PushInt(target.ArrayRank);
			code.InvokeStatic(state.Names.HomeClass(data.DeclaringType), state.Names.MethodName(data), state.Names.MethodDescriptor(data));
			code.InstanceOf(state.Names.DataDescriptor(target));
			return;
		}

		var arrays = target.IsInterface ? state.ArraysOf(target) : [];
		if (arrays.Count == 0)
		{
			code.InstanceOf(targetClass);
			return;
		}

		var names = state.Names;
		string home = names.HomeClass(target);
		if (state.ArrayDispatchers.Add(target))
		{
			var made = state.ClassOf(target)!.AddMethod(Access.Public | Access.Static, IsMethod, "(Ljava/lang/Object;)Z");
			var classes = new List<string> { home };
			foreach (var array in arrays)
			{
				string arrayClass = names.ObjectClass(array);
				if (!classes.Contains(arrayClass)) classes.Add(arrayClass);
			}
			foreach (string tested in classes)
			{
				var next = made.NewLabel();
				made.Load(made.Parameter(0));
				made.InstanceOf(tested);
				made.Branch(Opcode.Ifeq, next);
				made.PushInt(1);
				made.Return();
				made.Mark(next);
			}
			made.PushInt(0);
			made.Return();
		}
		code.InvokeStatic(home, IsMethod, "(Ljava/lang/Object;)Z", true);
	}

	/// <summary>The interface is one a value of which can be an array of the program.</summary>
	private bool CanBeArray(ResolvedType target) => target.IsInterface && state.ArraysOf(target).Count != 0;

	public static void EmitBoundWrapper(JavaEmitState state, ClassWriter writer, ResolvedMethod method, JavaBinding binding)
	{
		var code = writer.AddMethod(Access.Public | Access.Static, state.Names.MethodName(method), state.Names.MethodDescriptor(method));
		var emitter = new JavaMethodEmitter(state, method, code);
		emitter.EmitBound(method, binding, (index, _) => code.Load(code.Parameter(index)));
		code.Return();
	}

	/// <param name="push">Pushes the argument with this number, the object of an instance member first, as a value of the type.</param>
	private void EmitBound(ResolvedMethod called, JavaBinding binding, Action<int, ResolvedType> push)
	{
		var owner = called.DeclaringType;
		if (binding.Kind == JavaBindingKind.Unbox) throw NotYet("A delegate of Unsafe.Unbox");
		if (binding.Kind is JavaBindingKind.RefArray or JavaBindingKind.RefIndex) throw NotYet("A delegate of a method that asks a reference for its array");
		if (binding.Kind == JavaBindingKind.Unsafe)
		{
			// reached through a delegate: the method that made the delegate is still compiled
			code.New("java/lang/UnsupportedOperationException");
			code.Op(Opcode.Dup);
			code.PushString($"{JavaDiagnostics.Unsafe}: a call of {owner.FullName}.{called.Name}");
			code.InvokeSpecial("java/lang/UnsupportedOperationException", "<init>", "(Ljava/lang/String;)V");
			code.Throw();
			return;
		}

		// the types of the arguments, the object of an instance member first
		var argumentTypes = new List<ResolvedType>(called.ParameterTypes.Count + 1);
		if (!called.IsStatic) argumentTypes.Add(owner);
		argumentTypes.AddRange(called.ParameterTypes);

		void Argument(int index, string javaType)
		{
			var type = argumentTypes[index];
			push(index, type);
			ToJava(type, javaType);
		}

		if (binding.Kind is JavaBindingKind.MonitorEnter or JavaBindingKind.MonitorExit)
		{
			throw new CompilationException($"{called.FullName} takes or gives back a monitor of the JVM where it is called, so it cannot be called through a delegate or a box");
		}

		bool field = binding.Kind is JavaBindingKind.GetStatic or JavaBindingKind.PutStatic or JavaBindingKind.GetField or JavaBindingKind.PutField;
		var (parameters, result) = field ? ([], binding.Descriptor) : SplitDescriptor(binding.Descriptor, called);
		int taken = binding.TakesObject ? 1 : 0;
		if (!field && parameters.Count != argumentTypes.Count - taken)
		{
			throw new CompilationException($"[NativeExtern(NativeTarget.Java)] of {called.FullName}: the method of Java takes {parameters.Count} arguments ({binding.Descriptor}), and the method is called with {argumentTypes.Count - taken}");
		}

		switch (binding.Kind)
		{
			case JavaBindingKind.Static:
				for (int i = 0; i < parameters.Count; ++i) Argument(i, parameters[i]);
				code.InvokeStatic(binding.Owner, binding.Name, binding.Descriptor);
				break;

			case JavaBindingKind.Virtual or JavaBindingKind.Interface:
				Argument(0, "L" + binding.Owner + ";");
				for (int i = 0; i < parameters.Count; ++i) Argument(i + 1, parameters[i]);
				if (binding.Kind == JavaBindingKind.Virtual) code.InvokeVirtual(binding.Owner, binding.Name, binding.Descriptor);
				else code.InvokeInterface(binding.Owner, binding.Name, binding.Descriptor);
				break;

			case JavaBindingKind.New:
				code.New(binding.Owner);
				code.Op(Opcode.Dup);
				for (int i = 0; i < parameters.Count; ++i) Argument(i, parameters[i]);
				code.InvokeSpecial(binding.Owner, "<init>", binding.Descriptor);
				result = "L" + binding.Owner + ";";
				break;

			case JavaBindingKind.GetStatic:
				code.GetStatic(binding.Owner, binding.Name, binding.Descriptor);
				break;

			case JavaBindingKind.PutStatic:
				Argument(0, binding.Descriptor);
				code.PutStatic(binding.Owner, binding.Name, binding.Descriptor);
				result = "V";
				break;

			case JavaBindingKind.GetField:
				Argument(0, "L" + binding.Owner + ";");
				code.GetField(binding.Owner, binding.Name, binding.Descriptor);
				break;

			case JavaBindingKind.PutField:
				Argument(0, "L" + binding.Owner + ";");
				Argument(1, binding.Descriptor);
				code.PutField(binding.Owner, binding.Name, binding.Descriptor);
				result = "V";
				break;
		}

		FromJava(result, called.ReturnType, called);
	}

	/// <summary>
	/// <c>base.Method()</c> where the method of the base class is one of Java: calling it on the object
	/// would call the method the object's own class has. A call of that kind needs an instruction only a
	/// method of the object's class may use, which is not written yet.
	/// </summary>
	private bool IsCallOfBase(IRCall call)
	{
		if (call.Kind != IRCallKind.Direct || !call.Method.IsVirtual || method.IsStatic) return false;
		if (call.Operands[0] is not IRVariableRef { Variable: var receiver } || receiver != body.Parameters[0]) return false;
		var own = method.DeclaringType;
		if (own == call.Method.DeclaringType || own.IsValueType || names.IsJavaClass(own)) return false;
		int slot = call.Method.VTableSlot;
		return slot >= 0 && slot < own.VTable.Count && own.VTable[slot].Implementation != call.Method;
	}

	/// <summary>Makes the value on the stack, which is one of <paramref name="type"/>, what a parameter of Java with this descriptor takes.</summary>
	private void ToJava(ResolvedType type, string javaType)
	{
		if (!code.IsReachable) return;
		if (javaType == "B" && JavaNames.Underlying(type).Kind == ResolvedTypeKind.Byte)
		{
			// 0 to 255 as the signed byte with the same bits
			code.Op(Opcode.I2b);
			return;
		}
		if (javaType[0] is not ('L' or '[')) return;

		string wanted = Descriptors.ClassNameOf(javaType);
		if (wanted == "java/lang/Object" || Kind(type) != JavaKind.Reference) return;
		if (wanted != ClassForCast(type) && code.Peek().Kind != VerificationKind.Null) code.CheckCast(wanted);
	}

	/// <summary>Makes what a member of Java returned a value of <paramref name="type"/>.</summary>
	private void FromJava(string javaType, ResolvedType type, ResolvedMethod called)
	{
		if (!code.IsReachable) return;
		var kind = Kind(type);
		if (javaType == "V" != (kind == JavaKind.Void))
		{
			throw new CompilationException($"[NativeExtern(NativeTarget.Java)] of {called.FullName}: the method returns {type.FullName}, and the member of Java has the type {javaType}");
		}
		if (javaType == "B" && JavaNames.Underlying(type).Kind == ResolvedTypeKind.Byte)
		{
			code.PushInt(255);
			code.Op(Opcode.Iand);
			return;
		}
		if (kind != JavaKind.Reference || javaType[0] is not ('L' or '[')) return;

		string have = Descriptors.ClassNameOf(javaType);
		string wanted = ClassForCast(type);
		if (have != wanted && wanted != "java/lang/Object" && !type.IsInterface) code.CheckCast(wanted);
	}

	/// <summary>The descriptors of the parameters of a method descriptor, and the one of its result.</summary>
	private static (List<string> Parameters, string Result) SplitDescriptor(string descriptor, ResolvedMethod called)
	{
		Exception Wrong() => new CompilationException($"[NativeExtern(NativeTarget.Java)] of {called.FullName}: '{descriptor}' is no method descriptor");

		var parameters = new List<string>();
		if (descriptor.Length < 3 || descriptor[0] != '(') throw Wrong();
		int at = 1;
		while (at < descriptor.Length && descriptor[at] != ')')
		{
			int start = at;
			while (at < descriptor.Length && descriptor[at] == '[') ++at;
			if (at >= descriptor.Length) throw Wrong();
			if (descriptor[at] == 'L')
			{
				at = descriptor.IndexOf(';', at);
				if (at < 0) throw Wrong();
			}
			else if ("ZBCSIJFD".IndexOf(descriptor[at]) < 0)
			{
				throw Wrong();
			}
			++at;
			parameters.Add(descriptor[start..at]);
		}
		if (at + 1 >= descriptor.Length) throw Wrong();
		return (parameters, descriptor[(at + 1)..]);
	}
}
