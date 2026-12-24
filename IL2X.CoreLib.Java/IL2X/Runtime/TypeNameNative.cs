using System;
using System.Runtime.CompilerServices;
using IL2X.Java.Util;

namespace IL2X.Runtime
{
	/// <summary>
	/// The types of the program by their names, which finding a type by a name that is only known when the
	/// program runs is built on (Type.GetType, Assembly.GetType). Only a program that calls
	/// <see cref="Find"/> can do that (the compiler looks for calls of that method); the types that are
	/// found are the ones the compiler counts as described, and none is added.
	/// </summary>
	internal static class TypeNameNative
	{
		private static HashMap? s_names;

		/// <summary>
		/// The type with that full name an assembly defined, or -1 when the program has no description of one.
		/// <paramref name="assembly"/> is the index of the assembly, or -1 for any.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		internal static int Find(string name, int assembly, bool ignoreCase)
		{
			int count = RuntimeType.TypeCount;
			if (!ignoreCase)
			{
				HashMap? names = s_names;
				if (names == null)
				{
					// the first type of a name; another assembly can have a type of the same name
					names = new HashMap();
					for (int i = count - 1; i >= 0; --i)
					{
						RuntimeType type = RuntimeType.FromHandle(i);
						if ((type.Flags & RuntimeType.FlagDescribed) != 0) names.Put(type.FullName, i);
					}
					s_names = names;
				}

				object? found = names.Get(name);
				if (found == null) return -1;
				if (assembly < 0 || AssemblyNative.OfType((int)found) == assembly) return (int)found;
			}

			for (int i = 0; i != count; ++i)
			{
				RuntimeType type = RuntimeType.FromHandle(i);
				if ((type.Flags & RuntimeType.FlagDescribed) == 0) continue;
				if (!string.Equals(type.FullName, name, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) continue;
				if (assembly < 0 || AssemblyNative.OfType(i) == assembly) return i;
			}
			return -1;
		}
	}
}
