using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_member.h: the table of the types the program was published with as reflectable
	/// (--reflect), which reading and writing fields by reflection and asking a type for its methods and properties is built on. Only a program that calls
	/// <see cref="Find"/> carries the table (the compiler looks for calls of that method); types are named by
	/// their row in it.
	/// </summary>
	internal static unsafe class MemberNative
	{
		/// <summary>Whether the program was published with anything as reflectable: a constant of the compiler.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ReflectableAny)]
		internal static extern bool AnyReflectable();

		/// <summary>The row of a type, or -1 when the type is not reflectable.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_find", Header = "il2x_member.h")]
		internal static extern int Find(void* type);

		/// <summary>The number of rows of the table: the reflectable types of the program.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_type_count", Header = "il2x_member.h")]
		internal static extern int TypeCount();

		/// <summary>The type of a row.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_type", Header = "il2x_member.h")]
		internal static extern void* TypeOf(int row);

		/// <summary>The generated function that reads a field of the field table of the type; null when the type has none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_field_getter", Header = "il2x_member.h")]
		internal static extern delegate*<object?, int, object?> FieldGetter(int row);

		/// <summary>The generated function that writes a field of the field table of the type; null when the type has none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_field_setter", Header = "il2x_member.h")]
		internal static extern delegate*<object?, int, object?, void> FieldSetter(int row);

		/// <summary>The first of the methods and constructors the type declares: an index of the table of <see cref="MethodNative"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_first_method", Header = "il2x_member.h")]
		internal static extern int FirstMethod(int row);

		/// <summary>
		/// The number of methods and constructors the type declares. Only a program that calls this keeps the
		/// methods and constructors of its reflectable types (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_member_method_count", Header = "il2x_member.h")]
		internal static extern int MethodCount(int row);

		/// <summary>
		/// The number of properties the type declares. Only a program that calls this keeps the properties of
		/// its reflectable types, and with them their methods (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_member_property_count", Header = "il2x_member.h")]
		internal static extern int PropertyCount(int row);

		/// <summary>The name as UTF-8; null when names are stripped.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_property_name", Header = "il2x_member.h")]
		internal static extern byte* PropertyName(int row, int property);

		/// <summary>The method that reads the property: an index of the table of <see cref="MethodNative"/>, or -1.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_property_getter", Header = "il2x_member.h")]
		internal static extern int PropertyGetter(int row, int property);

		/// <summary>The method that writes the property: an index of the table of <see cref="MethodNative"/>, or -1.</summary>
		[NativeExtern(NativeTarget.C, "il2x_member_property_setter", Header = "il2x_member.h")]
		internal static extern int PropertySetter(int row, int property);

		internal const int AttributesOfType = 0;
		internal const int AttributesOfField = 1;
		internal const int AttributesOfProperty = 2;
		internal const int AttributesInherited = 3;
		internal const int AttributesOfEvent = 4;

		/// <summary>
		/// The generated function that creates the custom attributes of the type, of one of its fields (by its
		/// index in the field table), properties or events, or the attributes of the type that derived types inherit;
		/// it returns null for what has none. Null when nothing of the type has attributes. Only a program
		/// that calls this keeps the attributes of its reflectable types (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_member_attributes", Header = "il2x_member.h")]
		internal static extern delegate*<int, int, object?[]?> Attributes(int row);
	}
}
