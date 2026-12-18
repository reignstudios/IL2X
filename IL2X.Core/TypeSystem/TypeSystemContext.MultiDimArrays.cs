using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

// Multi-dimensional array types (T[,], T[,,], ...).
public sealed partial class TypeSystemContext
{
	/// <summary>The largest number of dimensions an array can have, as in .NET.</summary>
	public const int MaxArrayRank = 32;

	private readonly Dictionary<(ResolvedType ElementType, int Rank), ResolvedType> multiDimArrayTypes = [];

	/// <summary>
	/// The multi-dimensional array type of an element type and a number of dimensions (2 or more). It is another
	/// type than the single dimensional array of the same element type (<see cref="GetArrayType"/>): int[],
	/// int[,] and int[,,] are three types. Its base type is System.Array, and unlike T[] it implements only
	/// the interfaces of System.Array (ICloneable and the non generic IList), none of the generic collection
	/// interfaces.
	///
	/// Deviation from .NET: every dimension starts at index 0. Arrays with other lower bounds cannot be created
	/// (see IRBuilder.NewArrayObject), and a single dimensional array that is not zero based (T[*]) is no type.
	/// </summary>
	public ResolvedType GetMultiDimArrayType(ResolvedType elementType, int rank)
	{
		if (rank < 2 || rank > MaxArrayRank) throw new ArgumentOutOfRangeException(nameof(rank));

		if (!multiDimArrayTypes.TryGetValue((elementType, rank), out var type))
		{
			// named like reflection names them: System.Int32[,] and System.Int32[,,]
			string fullName = elementType.FullName + "[" + new string(',', rank - 1) + "]";
			type = Register(new ResolvedType(this, allTypes.Count, ResolvedTypeKind.Array, fullName)
			{
				ElementType = elementType,
				BaseType = Array,
				MultiDimArrayRank = rank
			}, [elementType]);
			multiDimArrayTypes.Add((elementType, rank), type);
		}
		return type;
	}

	/// <summary>The type an array type of metadata that is not a vector (T[]) stands for.</summary>
	private ResolvedType GetMultiDimArrayType(ArrayType array, ResolvedType elementType)
	{
		// The sizes and lower bounds a signature may state for the dimensions ('int32[0...,0...]', 'int32[1...5,0...]')
		// are not part of the identity of the type in .NET either; they are ignored.
		if (array.Rank < 2) throw new CompilationException($"Single dimensional arrays that are not zero based are not supported: {array.FullName}");
		if (array.Rank > MaxArrayRank) throw new CompilationException($"Arrays cannot have more than {MaxArrayRank} dimensions: {array.FullName}");
		return GetMultiDimArrayType(elementType, array.Rank);
	}

	/// <summary>
	/// The class of the core library whose methods implement the collection interfaces for an array type; null when
	/// its arrays implement none but what System.Array implements itself. For T[] that is
	/// IL2X.Runtime.SZArrayHelper&lt;T&gt; (see <see cref="GetArrayInterfaceHelper"/>), for T[,], T[,,], ... it is
	/// IL2X.Runtime.MDArrayHelper&lt;T&gt;, which implements the non generic IList: System.Array declares that
	/// interface, but cannot enumerate elements whose type it does not know.
	/// </summary>
	public ResolvedType? GetInterfaceHelperOfArray(ResolvedType arrayType)
	{
		var elementType = arrayType.ElementType!;
		if (arrayType.IsSZArray) return GetArrayInterfaceHelper(elementType);

		// pointers cannot be type arguments
		if (elementType.IsPointerLike) return null;
		var definition = CoreLibModule.GetType("IL2X.Runtime", "MDArrayHelper`1");
		return definition != null ? GetDefinitionType(definition, [elementType]) : null;
	}
}
