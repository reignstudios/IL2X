using System;
using System.Runtime.CompilerServices;
using IL2X.Java.Util;

namespace IL2X.Runtime
{
	/// <summary>
	/// The array types of the program, which finding the array type of an element type at run time is built
	/// on (Array.CreateInstance, Type.MakeArrayType). Only a program that calls <see cref="Find"/> can do
	/// that (the compiler looks for calls of that method), and in such a program an array of every array
	/// type with a description can be created.
	/// </summary>
	internal static class ArrayTypeNative
	{
		private static HashMap? s_arrayTypes;

		/// <summary>The type of the arrays with that element type and number of dimensions (1 for T[]); -1 when the program does not contain it.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(int elementType, int rank)
		{
			if (elementType < 0) return -1;
			HashMap? arrayTypes = s_arrayTypes;
			if (arrayTypes == null)
			{
				arrayTypes = new HashMap();
				int count = RuntimeType.TypeCount;
				for (int i = 0; i != count; ++i)
				{
					RuntimeType type = RuntimeType.FromHandle(i);
					if ((type.Flags & RuntimeType.FlagCreated) == 0) continue;
					arrayTypes.Put(type.Cell(RuntimeType.ElementField) + "," + type.GetArrayRank().ToString(), i);
				}
				s_arrayTypes = arrayTypes;
			}

			object? found = arrayTypes.Get(elementType.ToString() + "," + rank.ToString());
			return found != null ? (int)found : -1;
		}

		/// <summary>
		/// A new array of the JVM for an array type <see cref="Find"/> gave, with that many elements: the
		/// array itself for T[], the array with all elements for an array of several dimensions.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.newArray(II)Ljava/lang/Object;")]
		internal static extern object NewData(int arrayType, int count);
	}
}
