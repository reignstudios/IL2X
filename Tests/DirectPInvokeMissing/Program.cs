using System;
using System.Runtime.InteropServices;

// Direct P/Invoke methods whose functions nothing defines: the program cannot be linked. A linker names a
// function and an object file, so the compiler adds which P/Invoke method that is and what can be done.
//
// This program is never built: the test passes when the compiler refuses it with the errors the project
// file lists (IL2XExpectedErrors), one for each function that is missing and none for the one that is there.

internal static class Absent
{
	private const string Library = "AbsentLibrary";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int il2x_test_absent_function(int value);

	// two methods that import one function are one error
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2x_test_absent_shared")]
	internal static extern int First(int value);

	[DllImport(Library + ".dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "il2x_test_absent_shared")]
	internal static extern int Second(double value);

	// the C library defines this one
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int abs(int value);

	// nothing calls this method, so its function is not needed
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int il2x_test_absent_unused(int value);
}

internal static class Program
{
	private static int Main()
	{
		Console.WriteLine(Absent.abs(-3) + Absent.il2x_test_absent_function(1) + Absent.First(2) + Absent.Second(3.0));
		return 0;
	}
}
