using System;
using System.Runtime.InteropServices;

// P/Invoke methods with PreserveSig = false: the native function returns an HRESULT, which is an exception
// when it says failure, and what the method returns comes through an address the function is given as its
// last argument.
//
// The library is HResultNative.c of this directory, which the test runner builds with the compiler of the run
// and links into the program (see the project). ExpectedOutput.txt is what the same program prints when it
// runs on .NET with the library as a DLL.
internal static unsafe class Program
{
	private const string Library = "HResultNative";

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_check", PreserveSig = false)]
	private static extern void Check(int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_check")]
	private static extern int CheckResult(int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_divide", PreserveSig = false)]
	private static extern int Divide(int numerator, int denominator);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_half", PreserveSig = false)]
	private static extern double Half(double value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_is_even", PreserveSig = false)]
	private static extern bool IsEven(int value);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_next", PreserveSig = false)]
	private static extern IntPtr Next(ref int counter);

	[DllImport(Library, CallingConvention = CallingConvention.Cdecl, EntryPoint = "hresult_calls")]
	private static extern int Calls();

	private static int Main()
	{
		Check(1);
		Check(0); // S_FALSE is a success
		Console.WriteLine("checked: " + CheckResult(1) + " " + CheckResult(0) + " " + CheckResult(-1).ToString("X8"));
		Try("check -1", () => Check(-1));
		Try("check 101", () => Check(101));

		Console.WriteLine("divide: " + Divide(42, 5) + " " + Divide(-9, 3));
		Try("divide by zero", () => Console.WriteLine(Divide(1, 0)));
		Console.WriteLine("half: " + Half(5));
		Console.WriteLine("even: " + IsEven(4) + " " + IsEven(7));
		Try("even -1", () => Console.WriteLine(IsEven(-1)));

		int counter = 0;
		for (int i = 0; i != 3; ++i)
		{
			IntPtr address = Next(ref counter);
			Console.WriteLine("next: " + counter + " " + (address != IntPtr.Zero));
		}
		Try("next", () => Next(ref counter));
		Console.WriteLine("counter: " + counter);

		Console.WriteLine("calls: " + Calls());
		return Calls();
	}

	private static void Try(string label, Action action)
	{
		try
		{
			action();
			Console.WriteLine(label + ": no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine(label + ": " + e.GetType().Name + " " + e.HResult.ToString("X8"));
		}
	}
}
