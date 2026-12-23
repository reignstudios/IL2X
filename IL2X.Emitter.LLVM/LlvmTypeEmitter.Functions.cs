using System.Globalization;
using System.Text;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

// The functions of a type that no method body stands behind: what tables and delegates call methods of
// value types through, what generic virtual methods are called through, and the methods of delegates.
internal sealed partial class LlvmTypeEmitter
{
	private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

	/// <summary>
	/// The call of a function with parameters of the function that is being written, and the return of what
	/// it returns: the end of a function that hands its call on.
	/// </summary>
	/// <param name="receiver">What the function is called with first, or null.</param>
	/// <param name="parameterTypes">The parameters that are handed on; the first one is '%p' + <paramref name="firstName"/>.</param>
	/// <param name="result">A name for the result that no other value of the function has.</param>
	/// <param name="incoming">How the function being written was passed those parameters, when the function it calls may be passed them another way (it takes no receiver, or one more).</param>
	private void AppendForward(StringBuilder code, string function, ResolvedType returnType, string? receiver, IReadOnlyList<ResolvedType> parameterTypes, int firstName, string result,
		IReadOnlyList<LlvmPassed>? incoming = null)
	{
		string arguments = Arguments(returnType, receiver, parameterTypes, firstName, null, incoming, code, result);
		if (returnType.Kind == ResolvedTypeKind.Void || state.ReturnsIntoMemory(returnType))
		{
			code.Append("  call void ").Append(function).Append('(').Append(arguments).Append(")\n");
			code.Append("  ret void\n");
			return;
		}

		string type = state.ReturnedType(returnType);
		code.Append("  %").Append(result).Append(" = call ").Append(type).Append(' ').Append(function).Append('(').Append(arguments).Append(")\n");
		code.Append("  ret ").Append(type).Append(" %").Append(result).Append('\n');
	}

	/// <summary>
	/// The arguments of a call that hands parameters of the function on. A struct the caller passed as the
	/// address of a copy is handed on as that address, or as the address of <paramref name="copies"/>'s
	/// memory for the parameter when the function goes on to use the parameter after the call.
	/// </summary>
	/// <param name="incoming">
	/// How the function being written was passed the parameters, or null when the callee is passed them the
	/// same way. Where the rules of the platform make it differ (a struct that travels in registers only
	/// while enough of them are left), the struct is read from the memory it arrived in, or written into
	/// memory for the callee, by code appended to <paramref name="code"/> under names that start with
	/// <paramref name="unique"/>.
	/// </param>
	private string Arguments(ResolvedType returnType, string? receiver, IReadOnlyList<ResolvedType> parameterTypes, int firstName, Dictionary<int, string>? copies,
		IReadOnlyList<LlvmPassed>? incoming = null, StringBuilder? code = null, string unique = "")
	{
		var arguments = new List<string>();
		var passing = state.NewPassing(returnType);
		if (state.ReturnsIntoMemory(returnType)) arguments.Add(state.ReturnBuffer(returnType) + " %sret");
		if (receiver != null)
		{
			passing.NextPointer();
			arguments.Add("ptr " + receiver);
		}
		for (int i = 0; i != parameterTypes.Count; ++i)
		{
			string value = copies != null && copies.TryGetValue(i, out string? copy) ? copy : "%p" + Number(firstName + i);

			// a small integer is handed on widened: the callee may rely on it
			var passed = passing.Next(parameterTypes[i]);
			if (incoming != null && code != null && incoming[i] != passed)
			{
				string name = "%" + unique + ".p" + Number(i);
				if (incoming[i].Parts != null || passed.Parts != null || (!incoming[i].ByAddress && !passed.ByAddress))
				{
					// It arrived in registers of one kind and goes on in registers of another kind, or one of
					// the two is memory (RISC-V, where the registers that are left decide): through memory.
					string memory = value;
					int names = 0;
					string NewName() => name + "." + Number(names++);
					void Add(string line) => code.Append("  ").Append(line).Append('\n');
					if (!incoming[i].ByAddress)
					{
						memory = name + ".m";
						Add(memory + " = alloca " + state.ValueType(parameterTypes[i]) + ", align " + Number(state.Layout.AlignOf(parameterTypes[i])));
						if (incoming[i].Parts != null) LlvmCallRules.Store(incoming[i], value, memory, NewName, Add);
						else Add("store " + incoming[i].Type + " " + value + ", ptr " + memory + ", align 1");
					}
					if (passed.ByAddress) value = memory;
					else if (passed.Parts != null) value = LlvmCallRules.Load(passed, memory, NewName, Add);
					else
					{
						Add(name + " = load " + passed.Type + ", ptr " + memory + ", align 1");
						value = name;
					}
				}
				else if (!passed.ByAddress)
				{
					// it arrived in memory and goes on in registers
					if (LlvmCallRules.PairOf(passed.Type) is { } pair)
					{
						code.Append("  ").Append(name).Append(".0 = load ").Append(pair[0]).Append(", ptr ").Append(value).Append(", align 1\n");
						code.Append("  ").Append(name).Append(".at = getelementptr i8, ptr ").Append(value).Append(", i64 8\n");
						code.Append("  ").Append(name).Append(".1 = load ").Append(pair[1]).Append(", ptr ").Append(name).Append(".at, align 1\n");
						code.Append("  ").Append(name).Append(".half = insertvalue ").Append(passed.Type).Append(" poison, ").Append(pair[0]).Append(' ').Append(name).Append(".0, 0\n");
						code.Append("  ").Append(name).Append(" = insertvalue ").Append(passed.Type).Append(' ').Append(name).Append(".half, ").Append(pair[1]).Append(' ').Append(name).Append(".1, 1\n");
					}
					else
					{
						code.Append("  ").Append(name).Append(" = load ").Append(passed.Type).Append(", ptr ").Append(value).Append(", align 1\n");
					}
					value = name;
				}
				else
				{
					// it arrived in registers and goes on in memory
					code.Append("  ").Append(name).Append(" = alloca ").Append(state.ValueType(parameterTypes[i])).Append(", align ").Append(Number(state.Layout.AlignOf(parameterTypes[i]))).Append('\n');
					if (LlvmCallRules.PairOf(incoming[i].Type) is { } pair)
					{
						code.Append("  ").Append(name).Append(".0 = extractvalue ").Append(incoming[i].Type).Append(' ').Append(value).Append(", 0\n");
						code.Append("  store ").Append(pair[0]).Append(' ').Append(name).Append(".0, ptr ").Append(name).Append(", align 1\n");
						code.Append("  ").Append(name).Append(".1 = extractvalue ").Append(incoming[i].Type).Append(' ').Append(value).Append(", 1\n");
						code.Append("  ").Append(name).Append(".at = getelementptr i8, ptr ").Append(name).Append(", i64 8\n");
						code.Append("  store ").Append(pair[1]).Append(' ').Append(name).Append(".1, ptr ").Append(name).Append(".at, align 1\n");
					}
					else
					{
						code.Append("  store ").Append(incoming[i].Type).Append(' ').Append(value).Append(", ptr ").Append(name).Append(", align 1\n");
					}
					value = name;
				}
			}
			arguments.Add(passed.Text + (parameterTypes[i].Kind == ResolvedTypeKind.Struct ? "" : state.Calls.Extension(parameterTypes[i])) + " " + value);
		}
		return string.Join(", ", arguments);
	}

	// ---- methods of value types, called with the boxed value ----

	/// <summary>
	/// Methods of value types take the address of the value. Tables are called with the boxed object, and so
	/// is a delegate of such a method: both call this function, which passes the address of the value inside
	/// the box.
	/// </summary>
	private void EmitUnboxThunk(LlvmModule module, ResolvedMethod method)
	{
		string name = names.UnboxThunk(method);
		module.Define(name);

		// one that only the tables of the type refer to stays private to the module
		var code = module.Functions;
		code.Append("\n; ").Append(Comment(method.FullName)).Append(", called with the boxed value\n");
		code.Append("define ").Append(method.NeedsUnboxingEntry ? "" : "internal ").Append(state.ObjectReceiverSignature(method, name, named: true)).Append(" #0 {\n");
		code.Append("entry:\n");
		code.Append("  %value = getelementptr i8, ptr %p0, i64 ").Append(Number(state.Layout.BoxedValueOffset(method.DeclaringType))).Append('\n');
		AppendForward(code, state.Function(module, method), method.ReturnType, "%value", method.ParameterTypes, 1, "result");
		code.Append("}\n");
	}

	// ---- generic virtual methods ----

	/// <summary>
	/// The function a generic virtual method is called through: compares the type of the receiver with every
	/// instantiated type the receiver can be and calls the implementation of that type. (Tables cannot have a
	/// slot per instantiation of a generic method; the whole program is known, so the set of types is closed.)
	/// </summary>
	private void EmitGenericVirtualDispatcher(LlvmModule module, ResolvedMethod declaration)
	{
		// implementation -> the types that run it
		var targets = new List<(ResolvedMethod Implementation, List<ResolvedType> Types)>();
		foreach (var candidate in state.Program.UsedTypes)
		{
			if (!candidate.IsConstructed || !candidate.IsAssignableTo(declaration.DeclaringType)) continue;
			var implementation = candidate.FindGenericVirtualImplementation(declaration);
			if (implementation == null || !implementation.IsReachable || !LlvmEmitState.HasFunction(implementation)) continue;

			var entry = targets.FirstOrDefault(target => target.Implementation == implementation);
			if (entry.Implementation == null) targets.Add(entry = (implementation, []));
			entry.Types.Add(candidate);
		}

		string name = names.GenericVirtualDispatcher(declaration);
		module.Define(name);

		var code = module.Functions;
		code.Append("\n; ").Append(Comment(declaration.FullName)).Append(": dispatch on the type of the receiver\n");
		code.Append("define ").Append(state.ObjectReceiverSignature(declaration, name, named: true)).Append(" #0 {\n");
		code.Append("entry:\n");
		code.Append("  %isNull = icmp eq ptr %p0, null\n");
		code.Append("  br i1 %isNull, label %null, label %dispatch\n");
		code.Append("null:\n");
		code.Append("  call void ").Append(state.Runtime.Function(module, "il2x_throw_null_reference")).Append("() #1\n");
		code.Append("  unreachable\n");
		code.Append("dispatch:\n");
		code.Append("  %type = load ptr, ptr %p0, align 8\n");
		code.Append("  br label %test0\n");

		for (int i = 0; i != targets.Count; ++i)
		{
			var (implementation, implementingTypes) = targets[i];
			string id = Number(i);

			code.Append("test").Append(id).Append(":\n");
			string matches = "";
			for (int candidate = 0; candidate != implementingTypes.Count; ++candidate)
			{
				string match = "%is" + id + "." + Number(candidate);
				code.Append("  ").Append(match).Append(" = icmp eq ptr %type, ").Append(state.TypeInfo(module, implementingTypes[candidate])).Append('\n');
				if (candidate != 0)
				{
					string any = "%any" + id + "." + Number(candidate);
					code.Append("  ").Append(any).Append(" = or i1 ").Append(matches).Append(", ").Append(match).Append('\n');
					match = any;
				}
				matches = match;
			}
			code.Append("  br i1 ").Append(matches).Append(", label %call").Append(id).Append(", label %test").Append(Number(i + 1)).Append('\n');

			code.Append("call").Append(id).Append(":\n");
			string receiver = "%p0";
			if (implementation.DeclaringType.IsValueType)
			{
				receiver = "%value" + id;
				code.Append("  ").Append(receiver).Append(" = getelementptr i8, ptr %p0, i64 ").Append(Number(state.Layout.BoxedValueOffset(implementation.DeclaringType))).Append('\n');
			}
			AppendForward(code, state.Function(module, implementation), declaration.ReturnType, receiver, declaration.ParameterTypes, 1, "result" + id);
		}

		// not reached: every type the receiver can be is listed above
		code.Append("test").Append(Number(targets.Count)).Append(":\n");
		code.Append("  call void ").Append(state.Runtime.Function(module, "il2x_throw_invalid_cast")).Append("() #1\n");
		code.Append("  unreachable\n");
		code.Append("}\n");
	}

	// ---- delegates ----

	/// <summary>The constructor and Invoke method of a delegate type have no IL; the runtime (this emitter) provides them.</summary>
	private void EmitDelegateMethod(LlvmModule module, ResolvedMethod method)
	{
		var delegateType = method.DeclaringType;
		if (!delegateType.IsDelegate) throw new CompilationException("Only delegate types can have methods implemented by the runtime");

		var types = state.Types;
		var targetField = types.Delegate.FindField("_target") ?? throw new CompilationException("System.Delegate must declare the field _target");
		var functionField = types.Delegate.FindField("_functionPointer") ?? throw new CompilationException("System.Delegate must declare the field _functionPointer");
		if (state.ValueType(targetField.FieldType) != "ptr" || state.ValueType(functionField.FieldType) != "ptr")
		{
			throw new CompilationException("The fields _target and _functionPointer of System.Delegate must be a reference and a function pointer");
		}

		string name = names.Method(method);
		var code = new StringBuilder();
		code.Append("\n; ").Append(Comment(method.FullName)).Append('\n');
		code.Append("define ").Append(state.Signature(method, name, named: true)).Append(" #0 {\n");
		code.Append("entry:\n");

		// the delegate is %p0, the parameters of the method follow
		void FieldAddress(string value, string instance, ResolvedField field)
		{
			code.Append("  ").Append(value).Append(" = getelementptr i8, ptr ").Append(instance).Append(", i64 ").Append(Number(state.Layout.FieldOffset(field))).Append('\n');
		}

		if (method.IsConstructor && method.ParameterTypes.Count == 2)
		{
			FieldAddress("%target.address", "%p0", targetField);
			code.Append("  store ptr %p1, ptr %target.address, align 8\n");
			FieldAddress("%function.address", "%p0", functionField);
			code.Append("  store ptr %p2, ptr %function.address, align 8\n");
			code.Append("  ret void\n");
		}
		else if (method.Name == "Invoke")
		{
			var returnType = method.ReturnType;
			var parameterTypes = method.ParameterTypes;
			string self = "@" + name;

			// a combined delegate calls the delegates of its list in order; the result is that of the last one
			if (types.Delegate.FindField("_invocationList") is { } listField)
			{
				// Every delegate but the last gets its own copy of a struct that is passed as an address: the
				// parameter is a variable of the function it reaches, which may change it.
				var copies = new Dictionary<int, string>();
				var passedByAddress = state.ParametersPassed(method).Skip(1).Select(passed => passed.ByAddress).ToList();
				for (int i = 0; i != parameterTypes.Count; ++i)
				{
					if (!passedByAddress[i]) continue;
					string copy = "%copy" + Number(i);
					code.Append("  ").Append(copy).Append(" = alloca ").Append(state.ValueType(parameterTypes[i])).Append(", align ")
						.Append(Number(state.Layout.AlignOf(parameterTypes[i]))).Append('\n');
					copies.Add(i, copy);
				}

				FieldAddress("%list.address", "%p0", listField);
				code.Append("  %list = load ptr, ptr %list.address, align 8\n");
				code.Append("  %combined = icmp ne ptr %list, null\n");
				code.Append("  br i1 %combined, label %each, label %single\n");

				code.Append("each:\n");
				code.Append("  %length.address = getelementptr i8, ptr %list, i64 ").Append(Number(LlvmLayout.ArrayLengthOffset)).Append('\n');
				code.Append("  %length = load i32, ptr %length.address, align 4\n");
				code.Append("  %last = sub i32 %length, 1\n");
				code.Append("  %items = getelementptr i8, ptr %list, i64 ").Append(Number(LlvmLayout.ArrayHeaderSize)).Append('\n');
				code.Append("  br label %next\n");

				code.Append("next:\n");
				code.Append("  %i = phi i32 [ 0, %each ], [ %i.next, %call ]\n");
				code.Append("  %more = icmp slt i32 %i, %last\n");
				code.Append("  br i1 %more, label %call, label %final\n");

				code.Append("call:\n");
				code.Append("  %i.wide = sext i32 %i to i64\n");
				code.Append("  %item.address = getelementptr ptr, ptr %items, i64 %i.wide\n");
				code.Append("  %item = load ptr, ptr %item.address, align 8\n");
				foreach (var (index, copy) in copies)
				{
					code.Append("  call void ").Append(state.Runtime.Function(module, "llvm.memcpy.p0.p0.i64")).Append("(ptr ").Append(copy).Append(", ptr %p").Append(Number(index + 1))
						.Append(", i64 ").Append(Number(state.Layout.SizeOf(parameterTypes[index]))).Append(", i1 false)\n");
				}
				bool hasValue = returnType.Kind != ResolvedTypeKind.Void && !state.ReturnsIntoMemory(returnType);
				code.Append("  ").Append(hasValue ? "%dropped = call " + state.ReturnedType(returnType) : "call void").Append(' ').Append(self).Append('(')
					.Append(Arguments(returnType, "%item", parameterTypes, 1, copies)).Append(")\n");
				code.Append("  %i.next = add i32 %i, 1\n");
				code.Append("  br label %next\n");

				code.Append("final:\n");
				code.Append("  %last.wide = sext i32 %last to i64\n");
				code.Append("  %last.address = getelementptr ptr, ptr %items, i64 %last.wide\n");
				code.Append("  %last.item = load ptr, ptr %last.address, align 8\n");
				AppendForward(code, self, returnType, "%last.item", parameterTypes, 1, "result.last");

				code.Append("single:\n");
			}

			// with a target the function is an instance method (or a closure) and takes the target first
			FieldAddress("%target.address", "%p0", targetField);
			code.Append("  %target = load ptr, ptr %target.address, align 8\n");
			FieldAddress("%function.address", "%p0", functionField);
			code.Append("  %function = load ptr, ptr %function.address, align 8\n");
			code.Append("  %bound = icmp ne ptr %target, null\n");
			code.Append("  br i1 %bound, label %instance, label %static\n");
			code.Append("instance:\n");
			AppendForward(code, "%function", returnType, "%target", parameterTypes, 1, "result.instance");
			code.Append("static:\n");
			AppendForward(code, "%function", returnType, null, parameterTypes, 1, "result.static", [.. state.ParametersPassed(method).Skip(1)]);
		}
		else
		{
			throw new CompilationException("Asynchronous delegate invocation (BeginInvoke/EndInvoke) is not supported");
		}
		code.Append("}\n");

		module.Define(name);
		module.Functions.Append(code);
	}
}
