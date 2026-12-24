using System;
using System.Runtime.CompilerServices;

namespace IL2X.Runtime
{
	/// <summary>
	/// The table of the instantiations of the generic methods of the reflectable types, which
	/// System.Reflection.MethodInfo.MakeGenericMethod is built on. A program that calls <see cref="Find"/>
	/// has those generic methods and their instantiations among its described methods (the compiler looks
	/// for calls of that method); methods are named by their index in the table of <see cref="MethodNative"/>.
	/// </summary>
	internal static class GenericMethodNative
	{
		/// <summary>The instantiation of a generic method with as many type arguments as it has type parameters; -1 when the program does not contain it.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(int definition, int[] arguments)
		{
			int[][] rows = ReflectionTable.GenericMethods;
			for (int i = 0; i != rows.Length; ++i)
			{
				int[] row = rows[i];
				if (row[0] != definition || row.Length != arguments.Length + 2) continue;
				bool same = true;
				for (int a = 0; a != arguments.Length && same; ++a) same = row[a + 2] == arguments[a];
				if (same) return row[1];
			}
			return -1;
		}

		/// <summary>The row of an instantiation of a generic method in the table of instantiations, or -1 for every other method.</summary>
		internal static int Row(int method)
		{
			int[][] rows = ReflectionTable.GenericMethods;
			for (int i = 0; i != rows.Length; ++i)
			{
				if (rows[i][1] == method) return i;
			}
			return -1;
		}

		/// <summary>The generic method the instantiation was made of.</summary>
		internal static int Definition(int row) => ReflectionTable.GenericMethods[row][0];

		internal static int Argument(int row, int index) => ReflectionTable.GenericMethods[row][index + 2];
	}
}
