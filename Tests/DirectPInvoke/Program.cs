using System;
using System.Runtime.InteropServices;

// P/Invoke methods the linker binds (DirectPInvoke of .NET Native AOT): the project names them, and their
// functions are found when the program is linked instead of when they are called for the first time.
//
// The functions are those of the C library, which is part of every program IL2X builds, imported from
// libraries that do not exist as files. So a call that works was bound by the linker, and a method the
// project does not name still looks for its library when it is called, which fails.

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal unsafe delegate int CompareInts(int* left, int* right);

[StructLayout(LayoutKind.Sequential)]
internal struct DivResult
{
	public int Quotient;
	public int Remainder;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Point
{
	public int X;
	public int Y;
}

// every function of the library: <DirectPInvoke Include="il2x_crt" />
internal static unsafe class Crt
{
	private const string Library = "il2x_crt";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int abs(int value);

	// the same function with another signature
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "abs")]
	internal static extern int abs_bool(bool value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern nuint strlen([MarshalAs(UnmanagedType.LPUTF8Str)] string text);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int atoi(string text);

	// a struct by value as the result
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern DivResult div(int numerator, int denominator);

	// native code calls back
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern void qsort(int[] values, nuint count, nuint size, CompareInts compare);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(out Point destination, in Point source, nuint count);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr memcpy(byte[] destination, ref Point source, nuint count);

	// nothing defines this function and nothing calls the method: only what is used is bound
	[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
	internal static extern int il2x_function_nothing_defines();
}

// the same library under the names its files would have: case and extension do not matter, nor does "lib"
internal static class CrtFiles
{
	[DllImport("IL2X_CRT.dll", CallingConvention = CallingConvention.Cdecl, EntryPoint = "abs")]
	internal static extern int AbsOfDll(int value);

	[DllImport("libil2x_crt.so", CallingConvention = CallingConvention.Cdecl, EntryPoint = "abs")]
	internal static extern int AbsOfSharedObject(int value);
}

// one function of a library: <DirectPInvoke Include="il2x_partial!strcmp" />
internal static class Partial
{
	[DllImport("il2x_partial", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int strcmp(string left, string right);

	[DllImport("il2x_partial", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int strncmp(string left, string right, nuint count);
}

// named by the file DirectPInvokes.txt: <DirectPInvokeList Include="DirectPInvokes.txt" />
internal static class Listed
{
	[DllImport("il2x_listed", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int toupper(int character);

	[DllImport("il2x_listed", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int tolower(int character);

	[DllImport("il2x_listed_all", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int isdigit(int character);
}

// the library "*" needs no naming
internal static class Always
{
	[DllImport("*", CallingConvention = CallingConvention.Cdecl)]
	internal static extern int isalpha(int character);
}

internal static unsafe class Program
{
	private static int s_comparisons;

	private static int Descending(int* left, int* right)
	{
		++s_comparisons;
		return *right - *left;
	}

	private static string Lazy(Func<int> call)
	{
		try
		{
			return "found: " + call();
		}
		catch (DllNotFoundException)
		{
			return "DllNotFoundException";
		}
	}

	private static int Main()
	{
		Console.WriteLine("abs: " + Crt.abs(-42) + " " + Crt.abs_bool(true));
		Console.WriteLine("strlen: " + Crt.strlen("direct") + " " + Crt.strlen("h\u00E9llo"));
		Console.WriteLine("atoi: " + Crt.atoi("1234"));

		DivResult result = Crt.div(47, 5);
		Console.WriteLine("div: " + result.Quotient + " " + result.Remainder);

		int[] values = { 3, 9, 1, 7, 5 };
		Crt.qsort(values, (nuint)values.Length, sizeof(int), Descending);
		string sorted = "";
		foreach (int value in values) sorted += value + " ";
		Console.WriteLine("qsort: " + sorted + (s_comparisons > 0));

		var source = new Point { X = 11, Y = -3 };
		Crt.memcpy(out Point copy, in source, (nuint)sizeof(Point));
		byte[] bytes = new byte[sizeof(Point)];
		Crt.memcpy(bytes, ref copy, (nuint)bytes.Length);
		Console.WriteLine("memcpy: " + copy.X + " " + copy.Y + " " + bytes[0] + " " + bytes[4]);

		Console.WriteLine("file names: " + CrtFiles.AbsOfDll(-5) + " " + CrtFiles.AbsOfSharedObject(-6));

		Console.WriteLine("one function: " + (Partial.strcmp("alpha", "beta") < 0) + " " + (Partial.strcmp("same", "same") == 0));
		Console.WriteLine("not named: " + Lazy(() => Partial.strncmp("alpha", "alps", 2)));

		Console.WriteLine("list file: " + (char)Listed.toupper('q') + " " + (Listed.isdigit('7') != 0) + " " + (Listed.isdigit('x') != 0));
		Console.WriteLine("not listed: " + Lazy(() => Listed.tolower('Q')));

		Console.WriteLine("always: " + (Always.isalpha('a') != 0) + " " + (Always.isalpha('1') != 0));
		return 7;
	}
}
