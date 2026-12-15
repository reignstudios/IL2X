using IL2X.Runtime;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Loads shared libraries and finds what they export.
	///
	/// Deviations from .NET:
	/// - <see cref="Load(string)"/> also tries the name with the prefix and the extension of the platform,
	///   next to the executable first: the same search P/Invoke does (.NET takes the path as it is here).
	/// - The overloads that take an assembly and a search path do not exist, and a resolver is asked for the
	///   libraries of the whole program (see <see cref="SetDllImportResolver"/>): a P/Invoke method does
	///   not know its assembly at run time.
	/// </summary>
	public static class NativeLibrary
	{
		public static IntPtr Load(string libraryPath)
		{
			if (libraryPath == null) throw new ArgumentNullException("libraryPath");

			IntPtr handle = InteropMarshal.OpenLibrary(libraryPath);
			if (handle == 0) throw new DllNotFoundException("Unable to load shared library '" + libraryPath + "' or one of its dependencies.");
			return handle;
		}

		public static bool TryLoad(string libraryPath, out IntPtr handle)
		{
			if (libraryPath == null) throw new ArgumentNullException("libraryPath");

			handle = InteropMarshal.OpenLibrary(libraryPath);
			return handle != 0;
		}

		/// <summary>Releases a handle of <see cref="Load(string)"/>; a null handle is ignored.</summary>
		public static void Free(IntPtr handle)
		{
			if (handle != 0) InteropMarshal.CloseLibrary(handle);
		}

		public static IntPtr GetExport(IntPtr handle, string name)
		{
			if (!TryGetExport(handle, name, out IntPtr address))
			{
				throw new EntryPointNotFoundException("Unable to find an entry point named '" + name + "' in shared library.");
			}
			return address;
		}

		public static bool TryGetExport(IntPtr handle, string name, out IntPtr address)
		{
			if (handle == 0) throw new ArgumentNullException("handle");
			if (name == null) throw new ArgumentNullException("name");

			address = InteropMarshal.FindSymbol(handle, name);
			return address != 0;
		}

		/// <summary>The handle that finds what the program itself exports.</summary>
		public static IntPtr GetMainProgramHandle() => InteropMarshal.OpenLibrary("__Internal");

		// ---- resolvers ----

		// the resolvers in the order they were set, with the assembly each was set for; guarded by its own lock
		private static readonly System.Collections.Generic.List<Resolver> s_resolvers = new System.Collections.Generic.List<Resolver>();

		private sealed class Resolver
		{
			internal readonly System.Reflection.Assembly Assembly;
			internal readonly DllImportResolver Callback;

			internal Resolver(System.Reflection.Assembly assembly, DllImportResolver callback)
			{
				Assembly = assembly;
				Callback = callback;
			}
		}

		/// <summary>
		/// Has the callback asked for the libraries of P/Invoke methods before the usual search: it returns
		/// the handle of the library, or 0 to leave the library to the search. An assembly can only be given
		/// one resolver.
		/// Deviation from .NET: a P/Invoke method does not know which assembly it is from, so the resolver of
		/// an assembly is asked for the libraries of all P/Invoke methods of the program, each library once
		/// (the first handle a resolver returns is kept). It is given its own assembly and no search path.
		/// </summary>
		public static void SetDllImportResolver(System.Reflection.Assembly assembly, DllImportResolver resolver)
		{
			if (assembly == null) throw new ArgumentNullException("assembly");
			if (resolver == null) throw new ArgumentNullException("resolver");

			lock (s_resolvers)
			{
				for (int i = 0; i != s_resolvers.Count; ++i)
				{
					if (ReferenceEquals(s_resolvers[i].Assembly, assembly) || s_resolvers[i].Assembly.Equals(assembly))
					{
						throw new InvalidOperationException("A resolver is already set for the assembly.");
					}
				}
				s_resolvers.Add(new Resolver(assembly, resolver));
				InteropMarshal.s_resolveLibrary ??= Resolve;
			}
		}

		private static IntPtr Resolve(string libraryName)
		{
			Resolver[] resolvers;
			lock (s_resolvers) resolvers = s_resolvers.ToArray();

			for (int i = 0; i != resolvers.Length; ++i)
			{
				IntPtr handle = resolvers[i].Callback(libraryName, resolvers[i].Assembly, null);
				if (handle != 0) return handle;
			}
			return 0;
		}
	}

	/// <summary>Finds the library of a P/Invoke method, see <see cref="NativeLibrary.SetDllImportResolver"/>.</summary>
	public delegate IntPtr DllImportResolver(string libraryName, System.Reflection.Assembly assembly, DllImportSearchPath? searchPath);
}
