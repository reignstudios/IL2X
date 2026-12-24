using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// Where the core library makes an object of a value on its own, without a box instruction the compiler
	/// could see. The compiler looks for these two methods by their names, as it does in the core libraries
	/// of the other targets: a program that calls one keeps what such an object needs (its class in the jar,
	/// the methods of Object the type overrides).
	/// </summary>
	internal static class ReflectionNative
	{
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
