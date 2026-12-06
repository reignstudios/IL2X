using IL2X.Core.TypeSystem;

namespace IL2X.Core.IR;

// Multi-dimensional arrays (T[,], T[,,], ...). IL has no instructions for them: they are created with newobj and
// their elements are reached through the methods Get, Set and Address of the array type, which have no definition.
// IRBuilder turns those into the two nodes below (see IRBuilder.MultiDimArrays.cs). An element is read and written
// through its address with the nodes every emitter has for addresses (IRLoadIndirect, IRStoreIndirect), so there
// is one node for the access instead of three.

/// <summary>
/// Address of an element of a multi-dimensional array: one index per dimension. Throws NullReferenceException when
/// the array is null and IndexOutOfRangeException when an index is outside of its dimension, in that order and
/// after all operands were evaluated. Elements are stored in row major order (the last index varies fastest).
/// </summary>
public sealed class IRMultiDimElementAddress : IRExpression
{
	public IRMultiDimElementAddress(IRExpression array, IRExpression[] indices, ResolvedType elementType, ResolvedType type) : base(type)
	{
		ElementType = elementType;
		Operands = [array, .. indices];
	}

	public ResolvedType ElementType { get; }
	public IRExpression Array => Operands[0];

	/// <summary>The number of dimensions of the array, which is the number of indices.</summary>
	public int Rank => Operands.Length - 1;

	/// <summary>The index into a dimension (0 is the first one).</summary>
	public IRExpression Index(int dimension) => Operands[dimension + 1];

	public bool NullCheck { get; set; } = true;

	/// <summary>Every index is checked against the length of its dimension.</summary>
	public bool BoundsCheck { get; set; } = true;

	// the lengths of the dimensions never change, so reading them does not count as a memory read (like IRArrayLength)
	public override IREffects Effects => NullCheck || BoundsCheck ? IREffects.MayThrow : IREffects.None;

	// the array and the indices are used several times: for the checks and to compute the position of the element
	public override bool RequiresSimpleOperand(int index) => true;
}

/// <summary>
/// Creates a multi-dimensional array with zeroed elements from one length per dimension. Throws OverflowException
/// when a length is negative and OutOfMemoryException when the array would be too large.
/// </summary>
public sealed class IRNewMultiDimArray : IRExpression
{
	public IRNewMultiDimArray(ResolvedType arrayType, IRExpression[] lengths) : base(arrayType)
	{
		Operands = lengths;
	}

	/// <summary>The number of dimensions.</summary>
	public int Rank => Operands.Length;

	public IRExpression Length(int dimension) => Operands[dimension];

	public override IREffects Effects => IREffects.MayThrow;

	// emitters hand the lengths over one by one (C: through a local array), so none may be an expression with effects
	public override bool RequiresSimpleOperand(int index) => true;
}
