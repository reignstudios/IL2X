using System.Text;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

// What code does with objects beyond their fields: calls that are dispatched on the type of the receiver,
// type tests, boxing, and arrays of more than one dimension.
internal sealed partial class LlvmMethodEmitter
{
	// ---- dispatch ----

	/// <summary>
	/// The function in a slot of the virtual table of an object that is not null. Every implementation of a
	/// slot takes its own class as receiver; all references are passed alike.
	/// </summary>
	private string VirtualFunction(string receiver, int slot)
	{
		string type = NewValue(), table = NewValue(), function = NewValue();
		Line(type + " = load ptr, ptr " + receiver + ", align 8" + LlvmAlias.TypePointer);
		Line(table + " = load ptr, ptr " + Offset(type, LlvmLayout.TypeVTableOffset) + ", align 8");
		Line(function + " = load ptr, ptr " + Offset(table, (long)slot * LlvmLayout.PointerSize) + ", align 8");
		return function;
	}

	/// <summary>
	/// The function that runs for an object when a method is called through an interface. The runtime finds
	/// the methods the type of the object has for the interface, and throws NullReferenceException for a
	/// null receiver.
	/// </summary>
	private string InterfaceFunction(string receiver, ResolvedMethod target)
	{
		// an object that names what implements the interface for it when the call runs (IDynamicInterfaceCastable)
		// may name something without a body for the method
		if (state.Program.DynamicInterfaces.Contains(target.DeclaringType))
		{
			string found = NewValue();
			Line(found + " = call ptr " + state.Runtime.Function(module, "il2x_dynamic_cast_method") + "(ptr " + receiver + ", ptr " + state.TypeInfo(module, target.DeclaringType)
				+ ", i32 " + target.VTableSlot.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
			return found;
		}

		string methods = NewValue(), function = NewValue();
		Line(methods + " = call ptr " + state.Runtime.Function(module, "il2x_interface_methods") + "(ptr " + receiver + ", ptr " + state.TypeInfo(module, target.DeclaringType) + ")");
		Line(function + " = load ptr, ptr " + Offset(methods, (long)target.VTableSlot * LlvmLayout.PointerSize) + ", align 8");
		return function;
	}

	/// <summary>
	/// The function a call runs that is dispatched on the type of its receiver, after the check of the
	/// receiver the call asks for.
	/// </summary>
	private string DispatchedFunction(IRCall call, string receiver)
	{
		var target = call.Method;
		switch (call.Kind)
		{
			case IRCallKind.Virtual:
				if (call.NullCheck) NullCheck(receiver);
				return VirtualFunction(receiver, target.VTableSlot);

			case IRCallKind.GenericVirtual:
				// the dispatcher checks the receiver for null and calls the implementation of its type
				return state.GenericVirtualDispatcher(module, target);

			default:
				return InterfaceFunction(receiver, target);
		}
	}

	private Value VirtualFunctionPointer(IRVirtualFunctionPointer function)
	{
		string target = As(function.Target, types.Object).Text;
		if (function.Method.DeclaringType.IsInterface) return new Value(InterfaceFunction(target, function.Method), "ptr");

		NullCheck(target);
		return new Value(VirtualFunction(target, function.Method.VTableSlot), "ptr");
	}

	// ---- type tests and boxing ----

	/// <summary>
	/// The object when it is of the type; otherwise null (<paramref name="function"/> 'il2x_is_instance_of')
	/// or an InvalidCastException ('il2x_cast').
	/// </summary>
	private Value TypeCheck(IRExpression value, ResolvedType targetType, string function)
	{
		var reference = As(value, types.Object);
		if (targetType == types.Object) return reference;

		// An array of references is matched by what its elements are (array covariance); arrays of values
		// by their exact type. Deviation from .NET: generic interface variance is not taken into account,
		// except for the collection interfaces of arrays.
		string kind = targetType.IsInterface ? "_interface"
			: targetType.IsArray && targetType.ElementType is { IsValueType: false, IsPointerLike: false } ? "_array"
			: targetType.IsArray || targetType.IsValueType || targetType.IsEffectivelySealed ? "_exact"
			: targetType.Kind == ResolvedTypeKind.Class ? "_class"
			: throw new CompilationException($"Cannot test for type '{targetType.FullName}'");

		string result = NewValue();
		Line(result + " = call ptr " + state.Runtime.Function(module, function + kind) + "(ptr " + reference.Text + ", ptr " + state.TypeInfo(module, targetType) + ")");
		return new Value(result, "ptr");
	}

	/// <summary>
	/// A value as an object on the heap: the header every object has, and the value behind it.
	///
	/// The value is written into the object after it was created. The collector can run while the object
	/// is created; what the value refers to stays alive without a call that says so, because the value is
	/// then in the registers or the stack of this function, or in a field or an element, and the collector
	/// reads all of them (the conservative scan).
	/// </summary>
	private Value Box(IRBox box)
	{
		var valueType = box.ValueType;
		var value = As(box.Value, valueType);
		var result = NewObject(valueType);
		Store(value, Offset(result.Text, state.Layout.BoxedValueOffset(valueType)), state.Layout.AlignOf(valueType));
		return result;
	}

	/// <summary>
	/// A new object of a class, or the box of a value: memory with the header of the type, everything else zero.
	///
	/// The call says that it only fetches memory (<see cref="LlvmModule.AllocationAttributes"/>), so LLVM
	/// drops it when nothing but stores into the object is left of its uses: an object the method never
	/// lets go of and never reads, which is what inlining a constructor and its callers often leaves. It
	/// says nothing about what the memory holds, so what the runtime wrote there (the type, and zero) is
	/// read from the object like anything else. An object of a class with a finalizer is created with an
	/// ordinary call: creating it is what makes the finalizer run, whoever uses the object.
	/// </summary>
	private Value NewObject(ResolvedType type)
	{
		string result = NewValue();
		Line(result + " = call ptr " + state.Runtime.Function(module, "il2x_new_object") + "(ptr " + state.TypeInfo(module, type) + ")"
			+ (type.HasFinalizer ? "" : " " + LlvmModule.AllocationAttributes));
		return new Value(result, "ptr");
	}

	/// <summary>The address of the value in a box. The runtime throws when the object is null or not a value of exactly the type.</summary>
	private Value Unbox(IRUnbox unbox)
	{
		var reference = As(unbox.Value, types.Object);
		string result = NewValue();
		Line(result + " = call ptr " + state.Runtime.Function(module, "il2x_unbox") + "(ptr " + reference.Text + ", ptr " + state.TypeInfo(module, unbox.ValueType) + ")");
		return new Value(Offset(result, state.Layout.BoxedValueOffset(unbox.ValueType)), "ptr");
	}

	/// <summary>The System.Type object of a type (typeof): made by the core library from the runtime description of the type.</summary>
	private Value TypeObject(IRTypeObject typeObject)
	{
		var factory = types.TypeObjectFactory;
		var arguments = new Arguments(state.NewPassing(factory.ReturnType));
		var handle = CastTo(new Value(state.TypeInfo(module, typeObject.Described), "ptr"), sourceUnsigned: true, arguments.Passing.Next(factory.ParameterTypes[0]).Type);
		arguments.Add(handle.Type, handle.Text);
		return CallWith(state.Function(module, factory), arguments, factory.ReturnType);
	}

	// ---- arrays of more than one dimension (T[,], T[,,], ...): see il2x_mdarray.h for how they are laid out ----

	/// <summary>
	/// The address of an element. The checks are the ones .NET makes, in its order: the array for null, then
	/// every index against the length of its dimension, each before a length of the array is read. The
	/// elements lie in row major order: the last index varies fastest.
	/// </summary>
	private Value MultiDimElementAddress(IRMultiDimElementAddress address)
	{
		int rank = address.Rank;
		state.Runtime.UseMultiDimRank(rank);

		string array = Pointer(address.Array);
		var indices = new string[rank];
		for (int dimension = 0; dimension != rank; ++dimension)
		{
			indices[dimension] = CastTo(Stack(address.Index(dimension)), sourceUnsigned: false, "i64").Text;
		}
		if (address.NullCheck) NullCheck(array);

		// the lengths of the dimensions lie behind the header, an int32 each
		var lengths = new string[rank];
		string Length(int dimension)
		{
			if (lengths[dimension] is { } known) return known;
			string length = NewValue(), wide = NewValue();
			Line(length + " = load i32, ptr " + Offset(array, LlvmLayout.ArrayHeaderSize + 4L * dimension) + ", align 4" + LlvmAlias.Length);
			Line(wide + " = sext i32 " + length + " to i64");
			return lengths[dimension] = wide;
		}

		if (address.BoundsCheck)
		{
			for (int dimension = 0; dimension != rank; ++dimension)
			{
				// (native uint)index < (native uint)length: one comparison that also catches a negative index
				string inRange = NewValue(), next = NewLabel();
				Line(inRange + " = icmp ult i64 " + indices[dimension] + ", " + Length(dimension));
				Line("br i1 " + inRange + ", label %" + next + ", label %" + ThrowIndexLabel());
				StartBlock(next);
			}
		}

		// ((i0 * length1 + i1) * length2 + i2) ...
		string position = indices[0];
		for (int dimension = 1; dimension != rank; ++dimension)
		{
			string scaled = NewValue(), sum = NewValue();
			Line(scaled + " = mul i64 " + position + ", " + Length(dimension));
			Line(sum + " = add i64 " + scaled + ", " + indices[dimension]);
			position = sum;
		}

		string elements = Offset(array, LlvmLayout.MultiDimDataOffset(rank));
		string result = NewValue();
		Line(result + " = getelementptr [" + Number(state.Layout.SizeOf(address.ElementType)) + " x i8], ptr " + elements + ", i64 " + position);
		return new Value(result, "ptr");
	}

	/// <summary>
	/// Creates an array of more than one dimension. The runtime takes the lengths of the dimensions as an
	/// array, which is memory of the function: one array for each number of dimensions the method creates
	/// arrays of.
	/// </summary>
	private Value NewMultiDimArray(IRNewMultiDimArray array)
	{
		int rank = array.Rank;
		state.Runtime.UseMultiDimRank(rank);

		if (!part.LengthArrays.TryGetValue(rank, out string? lengths))
		{
			lengths = "%mdlengths" + Number(rank);
			entry.Append("  ").Append(lengths).Append(" = alloca [").Append(Number(rank)).Append(" x i32], align 4\n");
			part.LengthArrays.Add(rank, lengths);
		}

		for (int dimension = 0; dimension != rank; ++dimension)
		{
			var length = As(array.Length(dimension), types.Int32);
			Line("store i32 " + length.Text + ", ptr " + Offset(lengths, 4L * dimension) + ", align 4");
		}
		string result = NewValue();
		Line(result + " = call ptr " + state.Runtime.Function(module, "il2x_new_mdarray") + "(ptr " + state.TypeInfo(module, array.Type) + ", ptr " + lengths + ")");
		return new Value(result, "ptr");
	}

	/// <summary>The address of the first element of an array that is not null, for copying the data of an array initializer into it.</summary>
	private string ArrayElements(IRExpression array)
	{
		string reference = Pointer(array);
		if (array.Type.IsSZArray) return Offset(reference, LlvmLayout.ArrayHeaderSize);
		if (array.Type.IsMultiDimArray)
		{
			state.Runtime.UseMultiDimRank(array.Type.ArrayRank);
			return Offset(reference, LlvmLayout.MultiDimDataOffset(array.Type.ArrayRank));
		}

		// the type of the expression does not say what kind of array it is (System.Array): the array itself
		// knows, the size its type states is where its elements start
		string type = NewValue(), size = NewValue(), wide = NewValue(), elements = NewValue();
		Line(type + " = load ptr, ptr " + reference + ", align 8" + LlvmAlias.TypePointer);
		Line(size + " = load i32, ptr " + Offset(type, LlvmLayout.TypeSizeOffset) + ", align 4");
		Line(wide + " = zext i32 " + size + " to i64");
		Line(elements + " = getelementptr i8, ptr " + reference + ", i64 " + wide);
		return elements;
	}
}
