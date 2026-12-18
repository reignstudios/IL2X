using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_reflection.h: what System.Type, System.Enum and Object.GetType are built on.
	/// A program that calls none of them carries no reflection data. Types are passed as pointers to their
	/// runtime description (il2x_type).
	/// </summary>
	internal static unsafe class ReflectionNative
	{
		// the IL2X_TYPE flags of il2x_runtime.h
		internal const uint FlagValueType = 0x2;
		internal const uint FlagInterface = 0x4;
		internal const uint FlagArray = 0x8;
		internal const uint FlagEnum = 0x10;
		internal const uint FlagAbstract = 0x20;
		internal const uint FlagGeneric = 0x40;
		internal const uint FlagPrimitive = 0x80;
		internal const uint FlagNullable = 0x100;
		internal const uint FlagGenericDefinition = 0x800;

		// the IL2X_ENUM flags of il2x_runtime.h
		internal const uint EnumFlags = 0x1;
		internal const uint EnumUnsigned = 0x2;

		[NativeExtern(NativeTarget.C, "il2x_type_object_get", Header = "il2x_reflection.h")]
		internal static extern object? TypeObjectGet(void* type);

		/// <summary>Stores the Type object of a type and returns the one every caller has to use from then on.</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_object_add", Header = "il2x_reflection.h")]
		internal static extern object TypeObjectAdd(void* type, object typeObject);

		[NativeExtern(NativeTarget.C, "il2x_type_name", Header = "il2x_reflection.h")]
		internal static extern byte* TypeName(void* type);

		[NativeExtern(NativeTarget.C, "il2x_type_flags", Header = "il2x_reflection.h")]
		internal static extern uint TypeFlags(void* type);

		[NativeExtern(NativeTarget.C, "il2x_type_base", Header = "il2x_reflection.h")]
		internal static extern void* TypeBase(void* type);

		[NativeExtern(NativeTarget.C, "il2x_type_element", Header = "il2x_reflection.h")]
		internal static extern void* TypeElement(void* type);

		/// <summary>The size of a value of a value type; 0 for reference types.</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_value_size", Header = "il2x_reflection.h")]
		internal static extern int TypeValueSize(void* type);

		/// <summary>
		/// The generated function 'static D (IntPtr function)' that makes a delegate of this type from the
		/// address of a native function, or null. A program that calls this gets such a function for every
		/// delegate type it creates a System.Type object of (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_delegate_factory", Header = "il2x_reflection.h")]
		internal static extern void* DelegateFactory(void* type);

		/// <summary>
		/// The generated function that runs the static constructor of the type if it has not run yet, or null.
		/// A program that calls this keeps the static constructors of the types it lists (Assembly.GetTypes),
		/// and those are the types that have such a function (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_initializer", Header = "il2x_reflection.h")]
		internal static extern delegate*<void> TypeInitializer(void* type);

		/// <summary>
		/// The generated function that creates an object of the type with the constructor that takes the
		/// arguments, also one that is not public when that is asked for; or null. Only types the program was
		/// published with as reflectable (--reflect) have one, and a program that calls this keeps every
		/// constructor of those types (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_activator", Header = "il2x_reflection.h")]
		internal static extern delegate*<object?[]?, bool, object?> TypeActivator(void* type);

		/// <summary>
		/// A new object of the type with every field zeroed, a box when it is a value type; null for a type the
		/// program has no objects of. A program that calls this says in the descriptions of its types which
		/// of them it creates objects of, and its reflectable types (--reflect) count as created (the compiler
		/// looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_new_uninitialized", Header = "il2x_reflection.h")]
		internal static extern object? NewUninitialized(void* type);

		// ---- fields ----
		internal const uint FieldPublic = 0x1;
		internal const uint FieldPrivate = 0x2;
		internal const uint FieldInitOnly = 0x4;
		internal const uint FieldStatic = 0x8;
		internal const uint FieldLiteral = 0x10;

		/// <summary>
		/// The number of fields the type declares. A program that calls this has the names and types of the
		/// fields of every type it has a runtime description of (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_field_count", Header = "il2x_reflection.h")]
		internal static extern int FieldCount(void* type);

		/// <summary>The name of a field as UTF-8; null when names are stripped.</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_field_name", Header = "il2x_reflection.h")]
		internal static extern byte* FieldName(void* type, int index);

		/// <summary>The type of a field; null for a type without a runtime description (pointers).</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_field_type", Header = "il2x_reflection.h")]
		internal static extern void* FieldType(void* type, int index);

		[NativeExtern(NativeTarget.C, "il2x_type_field_flags", Header = "il2x_reflection.h")]
		internal static extern uint FieldFlags(void* type, int index);

		/// <summary>The text of the GuidAttribute of the type as UTF-8, or null.</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_guid", Header = "il2x_reflection.h")]
		internal static extern byte* TypeGuid(void* type);

		internal const uint FlagSealed = 0x400;

		/// <summary>
		/// The flags of a type with <see cref="FlagSealed"/> among them. A program that calls this has that
		/// flag in the descriptions of its types (the compiler looks for calls of this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_flags_with_sealed", Header = "il2x_reflection.h")]
		internal static extern uint TypeFlagsWithSealed(void* type);

		/// <summary>
		/// The number of interfaces the type implements, inherited ones included. A program that calls this
		/// has all of them for every type it has a runtime description of (the compiler looks for calls of
		/// this method).
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_type_interface_count", Header = "il2x_reflection.h")]
		internal static extern int InterfaceCount(void* type);

		[NativeExtern(NativeTarget.C, "il2x_type_interface", Header = "il2x_reflection.h")]
		internal static extern void* Interface(void* type, int index);

		[NativeExtern(NativeTarget.C, "il2x_type_is_assignable", Header = "il2x_reflection.h")]
		internal static extern bool TypeIsAssignable(void* target, void* type);

		[NativeExtern(NativeTarget.C, "il2x_type_is_instance", Header = "il2x_reflection.h")]
		internal static extern bool TypeIsInstance(void* target, object instance);

		/// <summary>The number of named members of an enum; 0 when member names are stripped from the build.</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_enum_count", Header = "il2x_reflection.h")]
		internal static extern int EnumCount(void* type);

		[NativeExtern(NativeTarget.C, "il2x_type_enum_name", Header = "il2x_reflection.h")]
		internal static extern byte* EnumName(void* type, int index);

		/// <summary>The value of a member: sign extended, or zero extended when the underlying type is unsigned.</summary>
		[NativeExtern(NativeTarget.C, "il2x_type_enum_value", Header = "il2x_reflection.h")]
		internal static extern long EnumValue(void* type, int index);

		[NativeExtern(NativeTarget.C, "il2x_type_enum_flags", Header = "il2x_reflection.h")]
		internal static extern uint EnumTypeFlags(void* type);

		[NativeExtern(NativeTarget.C, "il2x_boxed_integer_value", Header = "il2x_reflection.h")]
		internal static extern long BoxedIntegerValue(object boxed, bool isSigned);

		/// <summary>
		/// A new boxed value of the type with the given bytes. The compiler keeps what objects of value types
		/// need (their virtual methods) for the types a program can box here, which is every value type it has
		/// a description of once this method is part of it; NotSupportedException for a type it missed.
		/// </summary>
		internal static object BoxBytes(void* type, void* value, int size)
		{
			object? box = BoxBytesOrNull(type, value, size);
			if (box == null) throw new NotSupportedException("Values of the type '" + String.CreateFromUtf8(TypeName(type)) + "' cannot be boxed at run time: the program has no code for objects of that type.");
			return box;
		}

		/// <summary>Null for a type the program has no code for objects of. The compiler looks for this method by name (ProgramAnalyzer).</summary>
		[NativeExtern(NativeTarget.C, "il2x_box_bytes", Header = "il2x_reflection.h")]
		private static extern object? BoxBytesOrNull(void* type, void* value, int size);

		/// <summary>The address of the value in a box; null when the object is not a boxed value.</summary>
		[NativeExtern(NativeTarget.C, "il2x_boxed_value", Header = "il2x_reflection.h")]
		internal static extern void* BoxedValue(object boxed);

		/// <summary>Whether the elements of the array can be read and written as objects: not those of an array of pointers.</summary>
		[NativeExtern(NativeTarget.C, "il2x_array_has_values", Header = "il2x_reflection.h")]
		internal static extern bool ArrayHasValues(Array array);

		/// <summary>
		/// The element at a position among all elements of an array, in a box when it is a value. The position is not checked.
		/// The compiler looks for this method by name: in a program that has it, the value types that are
		/// elements of its arrays keep what objects of them need (ProgramAnalyzer). For an element type it
		/// missed, 'unboxable' is set to 1 and the result is null.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_array_get_value", Header = "il2x_reflection.h")]
		internal static extern object? ArrayGetValue(Array array, int position, int* unboxable);

		/// <summary>Stores an object or the value in a box, null as the default value; false when it is not of the element type. The position is not checked.</summary>
		[NativeExtern(NativeTarget.C, "il2x_array_set_value", Header = "il2x_reflection.h")]
		internal static extern bool ArraySetValue(Array array, int position, object? value);
	}
}
