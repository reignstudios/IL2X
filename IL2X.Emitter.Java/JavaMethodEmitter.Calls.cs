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
		if (call.Kind == IRCallKind.GenericVirtual) throw NotYet("Generic virtual methods");

		if (state.BindingOf(called) is { } binding)
		{
			EmitBoundCall(call, binding);
			return;
		}

		if (!called.HasILBody && !called.IsAbstract)
		{
			if (called.DeclaringType.IsDelegate) throw NotYet("Delegates and function pointers");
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
				code.InvokeInterface(names.HomeClass(owner), names.SlotName(called), names.SlotDescriptor(called));
				break;

			default:
				code.InvokeStatic(names.HomeClass(owner), names.MethodName(called), names.MethodDescriptor(called), owner.IsInterface);
				break;
		}
	}

	// ------------------------------------------------------------------ members of classes of Java

	private void EmitBoundCall(IRCall call, JavaBinding binding)
	{
		var called = call.Method;
		var owner = called.DeclaringType;
		int count = called.ParameterTypes.Count + (called.IsStatic ? 0 : 1);
		if (call.Operands.Length != count) throw new InvalidOperationException($"a call of {called.FullName} has {call.Operands.Length} arguments");
		if (binding.Kind is JavaBindingKind.Virtual or JavaBindingKind.Interface && IsCallOfBase(call)) throw NotYet("Calls of a method of a base class that is a class of Java (base.ToString())");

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
