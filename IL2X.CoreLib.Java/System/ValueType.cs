using IL2X;

namespace System
{
	/// <summary>
	/// The base of the value types. On the Java target a struct is a class derived from the class of this
	/// type, and so are the classes of the boxes of numbers and enums.
	/// </summary>
	public abstract class ValueType
	{
		// What the class of this type has for code that handles the elements of an array without knowing their
		// type. The compiler writes these methods (JavaTypeEmitter.EmitValueTypeMethods).

		/// <summary>The object is an array of structs: each element holds an object of its own, which copying must not share.</summary>
		[NativeExtern(NativeTarget.Java, "System/ValueType.$isArray(Ljava/lang/Object;)Z")]
		internal static extern bool IsArray(object array);

		[NativeExtern(NativeTarget.Java, "System/ValueType.$values(Ljava/lang/Object;)[LSystem/ValueType;")]
		internal static extern ValueType[] Values(object array);

		/// <summary>The value as an object nothing else holds: a box of it.</summary>
		[NativeExtern(NativeTarget.Java, "virtual System/ValueType.$copyValue()LSystem/ValueType;")]
		internal static extern ValueType CopyValue(ValueType value);

		/// <summary>The element of the array takes the value.</summary>
		[NativeExtern(NativeTarget.Java, "virtual System/ValueType.$put([LSystem/ValueType;I)V")]
		internal static extern void Put(ValueType value, ValueType[] array, int index);

		/// <summary>The element of the array, which holds <paramref name="value"/>, becomes the default value of its type.</summary>
		[NativeExtern(NativeTarget.Java, "virtual System/ValueType.$reset([LSystem/ValueType;I)V")]
		internal static extern void Reset(ValueType value, ValueType[] array, int index);
	}

	public abstract class Enum : ValueType
	{
	}

	public struct Void
	{
	}
}
