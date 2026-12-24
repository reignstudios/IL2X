using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// The types the program was published with as reflectable (--reflect), which reading and writing fields
	/// by reflection and asking a type for its methods, properties and attributes is built on. Only a program
	/// that calls <see cref="Find"/> knows them (the compiler looks for calls of that method). The row of a
	/// reflectable type is its number, and what it has is in its line of the type table.
	/// </summary>
	internal static class MemberNative
	{
		/// <summary>Whether the program was published with anything as reflectable: a constant of the compiler.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ReflectableAny)]
		internal static extern bool AnyReflectable();

		/// <summary>The row of a type, or -1 when the type is not reflectable.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(int type)
		{
			return type >= 0 && (RuntimeType.FromHandle(type).Flags & RuntimeType.FlagMembers) != 0 ? type : -1;
		}

		/// <summary>The number of rows there can be: a row is the number of a type, and not every row is one of a reflectable type (<see cref="TypeOf"/>).</summary>
		internal static int TypeCount() => RuntimeType.TypeCount;

		/// <summary>The type of a row; -1 for a row that is not one of a reflectable type.</summary>
		internal static int TypeOf(int row) => Find(row);

		/// <summary>The jar has code that reads the fields of the type (<see cref="GetField"/>).</summary>
		internal static bool FieldGetter(int row) => (RuntimeType.FromHandle(row).Flags & RuntimeType.FlagFieldGetter) != 0;

		/// <summary>The jar has code that writes the fields of the type (<see cref="SetField"/>).</summary>
		internal static bool FieldSetter(int row) => (RuntimeType.FromHandle(row).Flags & RuntimeType.FlagFieldSetter) != 0;

		/// <summary>Reads a field of the type, named by its index among the fields of the type: the code the compiler generated for the type.</summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.getField(ILjava/lang/Object;I)Ljava/lang/Object;")]
		internal static extern object? GetField(int row, object? target, int field);

		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.setField(ILjava/lang/Object;ILjava/lang/Object;)V")]
		internal static extern void SetField(int row, object? target, int field, object? value);

		/// <summary>The first of the methods and constructors the type declares: an index of the table of <see cref="MethodNative"/>.</summary>
		internal static int FirstMethod(int row)
		{
			int[] methods = RuntimeType.FromHandle(row).Pair(RuntimeType.MethodsField);
			return methods.Length != 0 ? methods[0] : 0;
		}

		/// <summary>
		/// The number of methods and constructors the type declares. Only a program that calls this keeps the
		/// methods and constructors of its reflectable types (the compiler looks for calls of this method).
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int MethodCount(int row)
		{
			int[] methods = RuntimeType.FromHandle(row).Pair(RuntimeType.MethodsField);
			return methods.Length != 0 ? methods[1] : 0;
		}

		/// <summary>
		/// The number of properties the type declares. Only a program that calls this keeps the properties of
		/// its reflectable types, and with them their methods (the compiler looks for calls of this method).
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int PropertyCount(int row) => RuntimeType.FromHandle(row).Rows(RuntimeType.PropertiesField).Length;

		internal static string PropertyName(int row, int property) => RuntimeType.FromHandle(row).Rows(RuntimeType.PropertiesField)[property][0];

		/// <summary>The method that reads the property: an index of the table of <see cref="MethodNative"/>, or -1.</summary>
		internal static int PropertyGetter(int row, int property) => TableText.Int(RuntimeType.FromHandle(row).Rows(RuntimeType.PropertiesField)[property][1]);

		/// <summary>The method that writes the property: an index of the table of <see cref="MethodNative"/>, or -1.</summary>
		internal static int PropertySetter(int row, int property) => TableText.Int(RuntimeType.FromHandle(row).Rows(RuntimeType.PropertiesField)[property][2]);

		internal const int AttributesOfType = 0;
		internal const int AttributesOfField = 1;
		internal const int AttributesOfProperty = 2;
		internal const int AttributesInherited = 3;
		internal const int AttributesOfEvent = 4;

		/// <summary>
		/// The jar has code that creates the custom attributes of the type and of its members
		/// (<see cref="CreateAttributes"/>); false when nothing of the type has attributes. Only a program that
		/// calls this keeps the attributes of its reflectable types (the compiler looks for calls of this method).
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static bool Attributes(int row) => (RuntimeType.FromHandle(row).Flags & RuntimeType.FlagAttributes) != 0;

		/// <summary>
		/// The custom attributes of the type, of one of its fields (by its index among the fields of the
		/// type), properties or events, or the attributes of the type that derived types inherit; null for
		/// what has none.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.attributes(III)[Ljava/lang/Object;")]
		internal static extern object?[]? CreateAttributes(int row, int kind, int index);
	}
}
