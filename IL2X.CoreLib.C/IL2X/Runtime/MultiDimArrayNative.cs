using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_mdarray.h that System.Array is built on. They work on arrays of both kinds: the single
	/// dimensional T[] and the multi-dimensional T[,], T[,,], ...
	///
	/// Creating a multi-dimensional array and accessing its elements needs none of this: the compiler turns the
	/// constructor and the methods Get, Set and Address of the array type into code of their own.
	/// </summary>
	internal static unsafe class MultiDimArrayNative
	{
		/// <summary>A new array of the multi-dimensional array type with all elements zeroed; lengths has one length per dimension of the type.</summary>
		[NativeExtern(NativeTarget.C, "il2x_new_mdarray", Header = "il2x_mdarray.h")]
		internal static extern Array New(void* arrayType, int* lengths);

		/// <summary>The number of dimensions of an array.</summary>
		[NativeExtern(NativeTarget.C, "il2x_array_rank", Header = "il2x_mdarray.h")]
		internal static extern int Rank(Array array);

		/// <summary>The length of a dimension of an array, or -1 when it has no such dimension.</summary>
		[NativeExtern(NativeTarget.C, "il2x_array_dimension_length", Header = "il2x_mdarray.h")]
		internal static extern int DimensionLength(Array array, int dimension);
	}
}
