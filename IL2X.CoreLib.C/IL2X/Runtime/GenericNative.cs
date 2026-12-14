using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_generic.h: the table of the instantiations of generic types, which asking a type what
	/// generic type it was made of and with which type arguments is built on. Only a program that calls
	/// <see cref="Find"/> carries the table (the compiler looks for calls of that method); instantiations are
	/// named by their row in it.
	/// </summary>
	internal static unsafe class GenericNative
	{
		/// <summary>The row of an instantiation of a generic type, or -1 for every other type.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_find", Header = "il2x_generic.h")]
		internal static extern int Find(void* type);

		/// <summary>The generic type the instantiation was made of.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_definition", Header = "il2x_generic.h")]
		internal static extern void* Definition(int row);

		/// <summary>A type argument of the instantiation; null for one without a runtime description (a pointer).</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_argument", Header = "il2x_generic.h")]
		internal static extern void* Argument(int row, int index);

		/// <summary>The number of type parameters of a generic type without type arguments.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_parameter_count", Header = "il2x_generic.h")]
		internal static extern int ParameterCount(void* definition);

		/// <summary>The instantiation of a generic type with as many type arguments as it has parameters; null when the program does not contain it.</summary>
		[NativeExtern(NativeTarget.C, "il2x_generic_make", Header = "il2x_generic.h")]
		internal static extern void* Make(void* definition, void** arguments);
	}
}
