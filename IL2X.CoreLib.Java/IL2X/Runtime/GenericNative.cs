using System;
using System.Runtime.CompilerServices;
using IL2X.Java.Util;

namespace IL2X.Runtime
{
	/// <summary>
	/// The instantiations of generic types, which asking a type what generic type it was made of and with
	/// which type arguments is built on. Only a program that calls <see cref="Find"/> or <see cref="Make"/>
	/// has the generic parts of its types in the type table (the compiler looks for calls of these methods).
	/// The row of an instantiation is the number of its type.
	/// </summary>
	internal static class GenericNative
	{
		private static HashMap? s_instantiations;

		/// <summary>The row of an instantiation of a generic type, or -1 for every other type.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(int type)
		{
			if (type < 0) return -1;
			string parts = RuntimeType.FromHandle(type).Cell(RuntimeType.GenericField);
			return parts.Length != 0 && parts[0] != '#' ? type : -1;
		}

		/// <summary>The generic type the instantiation was made of.</summary>
		internal static int Definition(int row) => RuntimeType.FromHandle(row).Numbers(RuntimeType.GenericField)[0];

		/// <summary>A type argument of the instantiation; -1 for one without a description.</summary>
		internal static int Argument(int row, int index) => RuntimeType.FromHandle(row).Numbers(RuntimeType.GenericField)[index + 1];

		/// <summary>The number of type parameters of a generic type without type arguments.</summary>
		internal static int ParameterCount(int definition)
		{
			if (definition < 0) return 0;
			string parts = RuntimeType.FromHandle(definition).Cell(RuntimeType.GenericField);
			return parts.Length != 0 && parts[0] == '#' ? TableText.Int(parts.Substring(1)) : 0;
		}

		/// <summary>The instantiation of a generic type with as many type arguments as it has parameters; -1 when the program does not contain it.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Make(int definition, int[] arguments)
		{
			HashMap? instantiations = s_instantiations;
			if (instantiations == null)
			{
				// by what the table says of an instantiation: the generic type and the type arguments
				instantiations = new HashMap();
				int count = RuntimeType.TypeCount;
				for (int i = 0; i != count; ++i)
				{
					string parts = RuntimeType.FromHandle(i).Cell(RuntimeType.GenericField);
					if (parts.Length != 0 && parts[0] != '#') instantiations.Put(parts, i);
				}
				s_instantiations = instantiations;
			}

			string key = definition.ToString();
			for (int i = 0; i != arguments.Length; ++i) key += "," + arguments[i].ToString();
			object? made = instantiations.Get(key);
			return made != null ? (int)made : -1;
		}
	}
}
