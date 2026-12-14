using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_genericmethod.h: the table of the instantiations of the generic methods of the
	/// reflectable types, which System.Reflection.MethodInfo.MakeGenericMethod is built on. A program that
	/// calls <see cref="Find"/> has those generic methods and their instantiations among its described
	/// methods (the compiler looks for calls of that method); methods are named by their index in the table
	/// of <see cref="MethodNative"/>.
	/// </summary>
	internal static unsafe class GenericMethodNative
	{
		/// <summary>The instantiation of a generic method with as many type arguments as it has type parameters; -1 when the program does not contain it.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_method_find", Header = "il2x_genericmethod.h")]
		internal static extern int Find(int definition, void** arguments);

		/// <summary>The row of an instantiation of a generic method in the table of instantiations, or -1 for every other method.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_method_row", Header = "il2x_genericmethod.h")]
		internal static extern int Row(int method);

		/// <summary>The generic method the instantiation was made of.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_method_definition", Header = "il2x_genericmethod.h")]
		internal static extern int Definition(int row);

		[NativeExtern(NativeTarget.C, "il2x_generic_method_argument", Header = "il2x_genericmethod.h")]
		internal static extern void* Argument(int row, int index);
	}
}
