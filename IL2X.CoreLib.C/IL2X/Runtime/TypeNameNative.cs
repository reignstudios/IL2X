using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_typename.h: the table of the types of the program, which finding a type by a name that
	/// is only known when the program runs is built on (Type.GetType, Assembly.GetType). Only a program that
	/// calls <see cref="Find"/> carries the table (the compiler looks for calls of that method); it lists the
	/// types that have a runtime description and adds none.
	/// </summary>
	internal static unsafe class TypeNameNative
	{
		/// <summary>
		/// The type with that full name (UTF-8, ends with a zero) an assembly defined, or null when the program
		/// has no description of one. <paramref name="assembly"/> is the index of the assembly, or -1 for any.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_name_find", Header = "il2x_typename.h")]
		internal static extern void* Find(byte* name, int assembly, bool ignoreCase);
	}
}
