using IL2X.Core.TypeSystem;
using Mono.Cecil;

namespace IL2X.Core.IR;

// Multi-dimensional arrays (T[,], T[,,], ...).
//
// IL has no instructions for them. An array is created with 'newobj instance void T[0...,0...]::.ctor(int32, int32)'
// and its elements are reached with calls of 'T Get(int32, int32)', 'void Set(int32, int32, T)' and
// 'T& Address(int32, int32)' on the array type. These methods have no definition in any assembly, so they are
// recognized here by their declaring type and name and lowered to IRNewMultiDimArray and IRMultiDimElementAddress.
// Everything else a program does with such an array (Length, GetLength, Clone, casts, ...) are ordinary members
// of System.Array and ordinary instructions.
public sealed partial class IRBuilder
{
	/// <summary>A call of one of the accessor methods every array type has: Get, Set and Address.</summary>
	private void CallArrayAccessor(MethodReference reference)
	{
		constrainedType = null;

		var arrayType = types.ResolveType(reference.DeclaringType, context);
		if (!arrayType.IsArray) throw new CompilationException($"'{reference.FullName}' is not a method of an array type");
		var elementType = arrayType.ElementType!;
		int rank = arrayType.ArrayRank;

		bool isSet = reference.Name == "Set";
		if (reference.Name is not ("Get" or "Set" or "Address") || !reference.HasThis || reference.Parameters.Count != rank + (isSet ? 1 : 0))
		{
			throw new CompilationException($"Array types have no such method: {reference.FullName}");
		}

		var value = isSet ? Pop() : null;
		var indices = PopArguments(rank);
		var array = Pop();

		// The methods exist for T[] as well, where they do what ldelem, stelem and ldelema do. C# never calls them.
		if (arrayType.IsSZArray)
		{
			switch (reference.Name)
			{
				case "Get": Push(new IRLoadElement(array, indices[0], elementType)); break;
				case "Set": Emit(new IRStoreElement(array, indices[0], value!, elementType)); break;
				default: Push(new IRElementAddress(array, indices[0], elementType, types.GetByRefType(elementType))); break;
			}
			return;
		}

		// The operands are values of the evaluation stack: constants and temps, which is what the node needs
		// (it uses each of them more than once). The null and bounds checks happen where the node is evaluated,
		// which is here for Get and Address (Push stores the result in a temp) and in the store for Set.
		//
		// Deviations from .NET, the same as for T[]: storing a reference does not verify it against the actual
		// element type of the array, and neither does Address without the readonly. prefix (array covariance),
		// so no ArrayTypeMismatchException is thrown.
		var address = new IRMultiDimElementAddress(array, indices, elementType, types.GetByRefType(elementType));
		switch (reference.Name)
		{
			case "Get": Push(new IRLoadIndirect(address, elementType)); break;
			case "Set": Emit(new IRStoreIndirect(address, value!, elementType)); break;
			default: Push(address); break;
		}
	}

	/// <summary>newobj of the constructor of an array type: creates the array from the lengths on the evaluation stack.</summary>
	private void NewArrayObject(MethodReference constructor)
	{
		var arrayType = types.ResolveType(constructor.DeclaringType, context);
		if (!arrayType.IsArray || constructor.Name != ".ctor") throw new CompilationException($"'{constructor.FullName}' is not a constructor of an array type");
		int rank = arrayType.ArrayRank;

		int count = constructor.Parameters.Count;
		foreach (var parameter in constructor.Parameters)
		{
			if (types.ResolveType(parameter.ParameterType, context) != types.Int32) throw new CompilationException($"Array types have no such constructor: {constructor.FullName}");
		}
		var arguments = PopArguments(count);

		IRExpression[] lengths;
		if (count == rank)
		{
			// one length per dimension: what C# emits for 'new T[a, b]'
			lengths = arguments;
		}
		else if (count == rank * 2 && arrayType.IsMultiDimArray)
		{
			// A lower bound and a length per dimension.
			// Deviation from .NET: every dimension of an array starts at index 0 (there is no place for lower
			// bounds in an array, and element access does not subtract any), so only zero is accepted here.
			lengths = new IRExpression[rank];
			for (int dimension = 0; dimension != rank; ++dimension)
			{
				if (arguments[dimension * 2] is not IRConstInt { Value: 0 })
				{
					throw new CompilationException($"Arrays with lower bounds other than zero are not supported: {constructor.FullName}");
				}
				lengths[dimension] = arguments[dimension * 2 + 1];
			}
		}
		else
		{
			// for example the constructor of T[][] that takes two lengths and creates the inner arrays as well
			throw new CompilationException($"This constructor of an array type is not supported: {constructor.FullName}");
		}

		if (arrayType.IsSZArray) Push(new IRNewArray(arrayType, lengths[0]));
		else Push(new IRNewMultiDimArray(arrayType, lengths));
	}
}
