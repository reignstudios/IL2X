using System.Text;
using IL2X.Core.IR;

namespace IL2X.Core.Emitters.C;

// Multi-dimensional arrays (T[,], T[,,], ...): see il2x_mdarray.h for how they are laid out.
internal sealed partial class CMethodEmitter
{
	/// <summary>
	/// The address of an element: one C expression of the form
	/// <c>(&amp;IL2X_MDARRAY_DATA(T, a, 2)[(checks, i * length1 + j)])</c>.
	///
	/// The checks come first and are separated by comma operators, which makes them happen in the order .NET
	/// performs them (null, then every index against its dimension) and before a length of the array is read.
	/// The array and the indices appear several times; the IR node only allows variables and constants there.
	/// </summary>
	private string MultiDimElementAddress(IRMultiDimElementAddress address)
	{
		state.UseNativeHeader(CRuntimeFiles.MultiDimArrayHeader);

		int rank = address.Rank;
		string array = ArrayReference(address.Array);
		var indices = new string[rank];
		for (int dimension = 0; dimension != rank; ++dimension) indices[dimension] = Stack(address.Index(dimension));

		var builder = new StringBuilder();
		builder.Append("(&IL2X_MDARRAY_DATA(").Append(names.CType(address.ElementType)).Append(", ").Append(array).Append(", ").Append(Number(rank)).Append(")[(");

		if (address.NullCheck) builder.Append("IL2X_MDARRAY_NULL_CHECK(").Append(array).Append("), ");
		if (address.BoundsCheck)
		{
			for (int dimension = 0; dimension != rank; ++dimension)
			{
				builder.Append("IL2X_MDARRAY_INDEX_CHECK(").Append(array).Append(", ").Append(Number(dimension)).Append(", ").Append(Strip(indices[dimension])).Append("), ");
			}
		}

		// row major order: ((i0 * length1 + i1) * length2 + i2) ...
		string position = "(il2x_native_int)" + indices[0];
		for (int dimension = 1; dimension != rank; ++dimension)
		{
			position = "(" + position + " * IL2X_MDARRAY_LENGTH(" + array + ", " + Number(dimension) + ") + (il2x_native_int)" + indices[dimension] + ")";
		}
		return builder.Append(position).Append(")])").ToString();
	}

	/// <summary>
	/// Creates a multi-dimensional array. The lengths of the dimensions are handed to the runtime in an array that
	/// is local to the function, filled by the same expression: C89 has no array literals, and a function with
	/// a variable number of arguments cannot take il2x_i32 portably.
	/// </summary>
	private string NewMultiDimArray(IRNewMultiDimArray array)
	{
		state.UseNativeHeader(CRuntimeFiles.MultiDimArrayHeader);

		// one array per number of dimensions, declared with the other variables the emitter adds to a function
		int rank = array.Rank;
		string lengths = "mdlengths" + Number(rank);
		ExceptionVariable("il2x_i32", lengths + "[" + Number(rank) + "]");

		var builder = new StringBuilder();
		builder.Append("il2x_new_mdarray(&").Append(names.TypeInfo(array.Type)).Append(", (");
		for (int dimension = 0; dimension != rank; ++dimension)
		{
			builder.Append(lengths).Append('[').Append(Number(dimension)).Append("] = ").Append(Strip(As(array.Length(dimension), types.Int32))).Append(", ");
		}
		return builder.Append(lengths).Append("))").ToString();
	}

	/// <summary>The first element of an array as il2x_u8*, for copying the data of an array initializer into it.</summary>
	private string ArrayElementBytes(IRExpression array)
	{
		string reference = ArrayReference(array);
		if (array.Type.IsSZArray) return "IL2X_ARRAY_DATA(il2x_u8, " + reference + ")";

		if (array.Type.IsMultiDimArray)
		{
			state.UseNativeHeader(CRuntimeFiles.MultiDimArrayHeader);
			return "IL2X_MDARRAY_DATA(il2x_u8, " + reference + ", " + Number(array.Type.ArrayRank) + ")";
		}

		// the type of the expression does not say what kind of array it is (System.Array): the array itself knows
		return "IL2X_ARRAY_ELEMENTS(" + reference + ")";
	}
}
