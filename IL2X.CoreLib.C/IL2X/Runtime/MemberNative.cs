using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_member.h: the table of the types the program was published with as reflectable
	/// (--reflect), which reading and writing fields by reflection is built on. Only a program that calls
	/// <see cref="Find"/> carries the table (the compiler looks for calls of that method); types are named by
	/// their row in it.
	/// </summary>
	internal static unsafe class MemberNative
	{
		/// <summary>The row of a type, or -1 when the type is not reflectable.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_find", Header = "il2x_member.h")]
		internal static extern int Find(void* type);

		/// <summary>The generated function that reads a field of the field table of the type; null when the type has none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_field_getter", Header = "il2x_member.h")]
		internal static extern delegate*<object?, int, object?> FieldGetter(int row);

		/// <summary>The generated function that writes a field of the field table of the type; null when the type has none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_field_setter", Header = "il2x_member.h")]
		internal static extern delegate*<object?, int, object?, void> FieldSetter(int row);
	}
}
