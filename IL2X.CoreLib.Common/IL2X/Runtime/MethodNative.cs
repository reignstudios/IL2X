using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_method.h: the table of the methods delegates are made of, which System.Delegate.Method
	/// and DynamicInvoke are built on, and of the methods and constructors of the reflectable types. A program
	/// that calls <see cref="Find"/> has the methods of delegates in it, one that calls
	/// <see cref="MemberNative.MethodCount"/> those of the reflectable types (the compiler looks for calls
	/// of these methods); methods are named by their index in the table.
	/// </summary>
	internal static unsafe class MethodNative
	{
		// the IL2X_METHOD flags of il2x_method.h
		internal const uint FlagStatic = 0x1;
		internal const uint FlagPublic = 0x2;
		internal const uint FlagConstructor = 0x4;

		/// <summary>A member of a reflectable type: bits 16 to 31 of the flags are its System.Reflection.MethodAttributes.</summary>
		internal const uint FlagMember = 0x8;

		/// <summary>A generic method without type arguments: it has nothing to call. Bits 8 to 15 of the flags are the number of its type parameters.</summary>
		internal const uint FlagGenericDefinition = 0x10;

		/// <summary>An instantiation of a generic method (see <see cref="GenericMethodNative"/>). Bits 8 to 15 of the flags are the number of its type arguments.</summary>
		internal const uint FlagGeneric = 0x20;

		internal static int TypeParameterCount(uint flags) => (int)((flags >> 8) & 0xFF);

		// the IL2X_PARAMETER flags of il2x_method.h
		internal const uint ParameterHasDefault = 0x1;
		internal const uint ParameterOptional = 0x2;
		internal const uint ParameterNullable = 0x4;
		internal const uint ParameterNotNull = 0x8;

		/// <summary>The index of the method a delegate with this function is made of, or -1 when the method is not described.</summary>
		[NativeExtern(NativeTarget.C, "il2x_method_find", Header = "il2x_method.h")]
		internal static extern int Find(delegate*<void> function);

		/// <summary>The name as UTF-8; null when names are stripped.</summary>
		[NativeExtern(NativeTarget.C, "il2x_method_name", Header = "il2x_method.h")]
		internal static extern byte* Name(int index);

		[NativeExtern(NativeTarget.C, "il2x_method_declaring_type", Header = "il2x_method.h")]
		internal static extern void* DeclaringType(int index);

		[NativeExtern(NativeTarget.C, "il2x_method_return_type", Header = "il2x_method.h")]
		internal static extern void* ReturnType(int index);

		[NativeExtern(NativeTarget.C, "il2x_method_flags", Header = "il2x_method.h")]
		internal static extern uint Flags(int index);

		[NativeExtern(NativeTarget.C, "il2x_method_parameter_count", Header = "il2x_method.h")]
		internal static extern int ParameterCount(int index);

		[NativeExtern(NativeTarget.C, "il2x_method_parameter_type", Header = "il2x_method.h")]
		internal static extern void* ParameterType(int index, int parameter);

		/// <summary>The name as UTF-8; null when names are stripped.</summary>
		[NativeExtern(NativeTarget.C, "il2x_method_parameter_name", Header = "il2x_method.h")]
		internal static extern byte* ParameterName(int index, int parameter);

		[NativeExtern(NativeTarget.C, "il2x_method_parameter_flags", Header = "il2x_method.h")]
		internal static extern uint ParameterFlags(int index, int parameter);

		/// <summary>The generated function that calls the method with objects as arguments.</summary>
		[NativeExtern(NativeTarget.C, "il2x_method_invoker", Header = "il2x_method.h")]
		internal static extern delegate*<object?, object?[], object?> Invoker(int index);

		/// <summary>
		/// The function a delegate of the method holds, or null for a method no delegate can be made of. In a
		/// program that makes delegates of methods it only knows at run time (see <see cref="DelegateNative"/>)
		/// the instance methods of its reflectable value types have the entry that takes the boxed value, and
		/// this is that entry.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_method_function", Header = "il2x_method.h")]
		internal static extern delegate*<void> Function(int index);

		/// <summary>
		/// The generated function that creates the attributes of the method, the attributes of each parameter
		/// and the default values of the parameters; null when there are none.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_method_details", Header = "il2x_method.h")]
		internal static extern delegate*<object?[]?[]> Details(int index);
	}
}
