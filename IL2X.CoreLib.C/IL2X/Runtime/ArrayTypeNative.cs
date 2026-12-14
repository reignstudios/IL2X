using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_arraytype.h: the table of the array types of the program, which finding the array type
	/// of an element type at run time is built on (Array.CreateInstance, Type.MakeArrayType). Only a program
	/// that calls <see cref="Find"/> carries the table (the compiler looks for calls of that method), and in
	/// such a program every array type with a runtime description can be created.
	/// </summary>
	internal static unsafe class ArrayTypeNative
	{
		/// <summary>The type of the arrays with that element type and number of dimensions (1 for T[]); null when the program does not contain it.</summary>
		[NativeExtern(NativeTarget.C, "il2x_array_type_find", Header = "il2x_arraytype.h")]
		internal static extern void* Find(void* elementType, int rank);
	}
}
