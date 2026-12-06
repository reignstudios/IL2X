using IL2X.Runtime;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Loads shared libraries and finds what they export.
	///
	/// Deviations from .NET:
	/// - <see cref="Load(string)"/> also tries the name with the prefix and the extension of the platform,
	///   next to the executable first: the same search P/Invoke does (.NET takes the path as it is here).
	/// - The overloads that take an assembly and a search path, and SetDllImportResolver, do not exist:
	///   there are no assemblies at run time.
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
	}
}
