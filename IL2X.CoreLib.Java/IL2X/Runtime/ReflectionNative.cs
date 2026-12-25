using System;
using System.Runtime.CompilerServices;
using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// What System.Type and the classes of System.Reflection ask about a type. A type is named by its number,
	/// the number of its line in the type table of the jar (<see cref="RuntimeType"/>); -1 is no type.
	///
	/// The compiler looks for several of these methods by their names, as it does in the core libraries of
	/// the other targets: a program whose code reaches one keeps what the method needs (the fields of types,
	/// the code that creates objects of reflectable types, the classes of boxes). Those methods are never
	/// inlined, so that the compiler finds them in the program.
	/// </summary>
	internal static class ReflectionNative
	{
		// the flags of a type, as the compiler writes them (JavaTypeTable)
		internal const uint FlagValueType = 0x2;
		internal const uint FlagInterface = 0x4;
		internal const uint FlagArray = 0x8;
		internal const uint FlagEnum = 0x10;
		internal const uint FlagAbstract = 0x20;
		internal const uint FlagGeneric = 0x40;
		internal const uint FlagPrimitive = 0x80;
		internal const uint FlagNullable = 0x100;
		internal const uint FlagSealed = 0x400;
		internal const uint FlagGenericDefinition = 0x800;

		internal static string TypeName(int type) => RuntimeType.FromHandle(type).FullName;
		internal static uint TypeFlags(int type) => type < 0 ? 0 : (uint)RuntimeType.FromHandle(type).Flags;

		/// <summary>The class a type derives from; -1 for System.Object, for an interface and for no type.</summary>
		internal static int TypeBase(int type) => type < 0 ? -1 : TableText.Int(RuntimeType.FromHandle(type).Cell(RuntimeType.BaseField));

		/// <summary>
		/// Whether the static constructor of the type can be run by its Type (System.Type.TypeInitializer).
		/// In a program that calls this, the types it lists (Assembly.GetTypes) say so.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static bool TypeInitializer(int type) => type >= 0 && (RuntimeType.FromHandle(type).Flags & RuntimeType.FlagInitializer) != 0;

		/// <summary>
		/// Runs the static constructor of a type if it has not run yet. It is the initializer of a class of
		/// the jar, which the JVM runs when the class is first used: the class is asked for by its name. A
		/// type without a static constructor has no such name.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static void RunTypeInitializer(int type)
		{
			if (type < 0) return;
			string home = RuntimeType.FromHandle(type).Cell(RuntimeType.HomeField);
			if (home.Length != 0) Class.ForName(home);
		}

		/// <summary>
		/// Whether the jar has code that creates objects of the type with any of its constructors
		/// (<see cref="Activate"/>). In a program that calls this, the reflectable types have it.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static bool TypeActivator(int type) => type >= 0 && (RuntimeType.FromHandle(type).Flags & RuntimeType.FlagActivator) != 0;

		/// <summary>Creates an object of the type with the constructor that takes these arguments: the code the compiler generated for the type.</summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.activate(I[Ljava/lang/Object;Z)Ljava/lang/Object;")]
		internal static extern object? Activate(int type, object?[]? arguments, bool nonPublic);

		/// <summary>
		/// A new object of the type with every field zero and no constructor run; null when the jar has no
		/// class for the objects of the type. In a program that calls this, the reflectable types count as
		/// types with objects.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static object? NewUninitialized(int type) => type < 0 ? null : RuntimeType.FromHandle(type).NewObject();

		// the flags of a field
		internal const uint FieldPublic = 0x1;
		internal const uint FieldPrivate = 0x2;
		internal const uint FieldInitOnly = 0x4;
		internal const uint FieldStatic = 0x8;
		internal const uint FieldLiteral = 0x10;

		/// <summary>
		/// The number of fields the type declares. Only a program that calls this has the fields of its
		/// types in the type table (the compiler looks for calls of this method).
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int FieldCount(int type) => type < 0 ? 0 : RuntimeType.FromHandle(type).Rows(RuntimeType.FieldsField).Length;

		internal static string FieldName(int type, int index) => RuntimeType.FromHandle(type).Rows(RuntimeType.FieldsField)[index][0];

		/// <summary>-1 for a type without a description.</summary>
		internal static int FieldType(int type, int index) => TableText.Int(RuntimeType.FromHandle(type).Rows(RuntimeType.FieldsField)[index][1]);

		internal static uint FieldFlags(int type, int index) => (uint)TableText.Int(RuntimeType.FromHandle(type).Rows(RuntimeType.FieldsField)[index][2]);

		/// <summary>The text of the GuidAttribute of the type; null for a type without one.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static string? TypeGuid(int type)
		{
			if (type < 0) return null;
			string guid = RuntimeType.FromHandle(type).Cell(RuntimeType.GuidField);
			return guid.Length != 0 ? guid : null;
		}

		/// <summary>The number in a box of an integer type, of a char, of a bool or of an enum, as 64 bits.</summary>
		internal static long BoxedIntegerValue(object boxed, bool isSigned)
		{
			switch (boxed)
			{
				case int value: return value;
				case long value: return value;
				case byte value: return value;
				case short value: return value;
				case char value: return value;
				case bool value: return value ? 1 : 0;
				case sbyte value: return value;
				case ushort value: return value;
				case uint value: return value;
				case ulong value: return (long)value;
				case nint value: return value;
				case nuint value: return (long)(ulong)value;
				case Enum value: return Enum.Bits(value);
			}
			throw new ArgumentException("The object is no box of an integer.");
		}

		/// <summary>
		/// An element of an array of structs as an object of its own (Array.GetValue). In a program that
		/// calls this, the element type of every array the program creates counts as a type with objects.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static object ArrayGetValue(ValueType element) => ValueType.CopyValue(element);

		/// <summary>
		/// A new box of a value type that is only known as a Type, all zero (Enum.ToObject); null when the
		/// jar has no class for it. In a program that calls this, every value type the program has a Type
		/// for counts as a type with objects.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static object? BoxBytesOrNull(RuntimeType type) => type.NewObject();
	}
}
