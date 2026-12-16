using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of il2x_delegate.h: the table of the delegate types of the program with what their Invoke
	/// method returns and takes, which System.Reflection.MethodInfo.CreateDelegate is built on. A program
	/// that calls <see cref="Find"/> has a row for every delegate type it has a runtime description of, and
	/// every such type counts as one it creates objects of (the compiler looks for calls of that method).
	/// </summary>
	internal static unsafe class DelegateNative
	{
		/// <summary>The row of a delegate type, or -1 for every other type and for a delegate type the program does not describe.</summary>
		[NativeExtern(NativeTarget.C, "il2x_delegate_type_find", Header = "il2x_delegate.h")]
		internal static extern int Find(void* type);

		/// <summary>What Invoke returns; null for a type without a description (by reference, pointers).</summary>
		[NativeExtern(NativeTarget.C, "il2x_delegate_type_return", Header = "il2x_delegate.h")]
		internal static extern void* ReturnType(int row);

		[NativeExtern(NativeTarget.C, "il2x_delegate_type_parameter_count", Header = "il2x_delegate.h")]
		internal static extern int ParameterCount(int row);

		/// <summary>The type of a parameter of Invoke; null for a type without a description (by reference, pointers).</summary>
		[NativeExtern(NativeTarget.C, "il2x_delegate_type_parameter", Header = "il2x_delegate.h")]
		internal static extern void* ParameterType(int row, int index);

		/// <summary>A new delegate of the type with no target and no function.</summary>
		[NativeExtern(NativeTarget.C, "il2x_delegate_type_new", Header = "il2x_delegate.h")]
		internal static extern object New(int row);
	}
}
