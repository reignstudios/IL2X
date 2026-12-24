using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// The delegate types of the program with what their Invoke method returns and takes, which
	/// System.Reflection.MethodInfo.CreateDelegate is built on. A program that calls <see cref="Find"/> has
	/// a row for every delegate type it has a description of, and every such type counts as one it creates
	/// objects of (the compiler looks for calls of that method). The row of a type is its number.
	/// </summary>
	internal static class DelegateNative
	{
		/// <summary>The row of a delegate type, or -1 for every other type and for a delegate type the program does not describe.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(int type) => ReflectionTable.DelegateType(type) != null ? type : -1;

		/// <summary>What Invoke returns; -1 for a type without a description (by reference).</summary>
		internal static int ReturnType(int row) => ReflectionTable.DelegateType(row)![0];

		internal static int ParameterCount(int row) => ReflectionTable.DelegateType(row)!.Length - 1;

		/// <summary>The type of a parameter of Invoke; -1 for a type without a description (by reference).</summary>
		internal static int ParameterType(int row, int index) => ReflectionTable.DelegateType(row)![index + 1];

		/// <summary>A new delegate of the type with no target and no function.</summary>
		internal static object New(int row)
		{
			return RuntimeType.FromHandle(row).NewObject() ?? throw new NotSupportedException("The program has no class for delegates of the type '" + RuntimeType.FromHandle(row).FullName + "'.");
		}
	}
}
