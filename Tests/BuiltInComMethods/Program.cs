using System;
using System.Runtime.InteropServices;

// The methods of Marshal for the COM support inside the .NET runtime ("built-in COM"), which IL2X does not have.
// They are there, so that a program that names them compiles, and behave as in .NET on a system without built-in
// COM: no object is a COM object of that kind, and what needs one throws.
//
// The program prints only what is the same in .NET on Windows, where built-in COM exists: what is said of an
// object that is no COM object, and the arguments that are refused before anything else is looked at.
// ExpectedOutput.txt is what the program prints when it runs on .NET.

internal static class Program
{
	private static string Try(Action action)
	{
		try
		{
			action();
			return "no exception";
		}
		catch (ArgumentNullException exception)
		{
			return "ArgumentNullException " + exception.ParamName;
		}
		catch (Exception)
		{
			return "refused";
		}
	}

	private static void Main()
	{
		var plain = new object();

		Console.WriteLine("-- no object is a COM object");
		Console.WriteLine("IsComObject: " + Marshal.IsComObject(plain) + ", " + Marshal.IsComObject("text") + ", " + Marshal.IsComObject(new int[1]));
		Console.WriteLine("AreComObjectsAvailableForCleanup: " + Marshal.AreComObjectsAvailableForCleanup());
		Marshal.CleanupUnusedObjectsInCurrentContext();
		Console.WriteLine("CleanupUnusedObjectsInCurrentContext: done");

		Console.WriteLine("-- an object that is no COM object");
		Console.WriteLine("ReleaseComObject: " + Try(() => Marshal.ReleaseComObject(plain)));
		Console.WriteLine("FinalReleaseComObject: " + Try(() => Marshal.FinalReleaseComObject(plain)));
		Console.WriteLine("GetComObjectData: " + Try(() => Marshal.GetComObjectData(plain, "key")));
		Console.WriteLine("SetComObjectData: " + Try(() => Marshal.SetComObjectData(plain, "key", "data")));

		Console.WriteLine("-- arguments that are refused");
		Console.WriteLine("IsComObject: " + Try(() => Marshal.IsComObject(null!)));
		Console.WriteLine("ReleaseComObject: " + Try(() => Marshal.ReleaseComObject(null!)));
		Console.WriteLine("FinalReleaseComObject: " + Try(() => Marshal.FinalReleaseComObject(null!)));
		Console.WriteLine("GetComObjectData: " + Try(() => Marshal.GetComObjectData(null!, "key")) + ", " + Try(() => Marshal.GetComObjectData(plain, null!)));
		Console.WriteLine("SetComObjectData: " + Try(() => Marshal.SetComObjectData(null!, "key", null)) + ", " + Try(() => Marshal.SetComObjectData(plain, null!, null)));
		Console.WriteLine("GetIUnknownForObject: " + Try(() => Marshal.GetIUnknownForObject(null!)));
		Console.WriteLine("GetIDispatchForObject: " + Try(() => Marshal.GetIDispatchForObject(null!)));
		Console.WriteLine("GetComInterfaceForObject: " + Try(() => Marshal.GetComInterfaceForObject(null!, typeof(IDisposable))) + ", " + Try(() => Marshal.GetComInterfaceForObject(plain, null!)));
		Console.WriteLine("GetObjectForIUnknown: " + Try(() => Marshal.GetObjectForIUnknown(IntPtr.Zero)));
		Console.WriteLine("IsTypeVisibleFromCom: " + Try(() => Marshal.IsTypeVisibleFromCom(null!)));
		Console.WriteLine("GetNativeVariantForObject: " + Try(() => Marshal.GetNativeVariantForObject(plain, IntPtr.Zero)) + ", " + Try(() => Marshal.GetNativeVariantForObject<int>(1, IntPtr.Zero)));
		Console.WriteLine("GetObjectForNativeVariant: " + Try(() => Marshal.GetObjectForNativeVariant(IntPtr.Zero)) + ", " + Try(() => Marshal.GetObjectForNativeVariant<int>(IntPtr.Zero)));
		Console.WriteLine("GetObjectsForNativeVariants: " + Try(() => Marshal.GetObjectsForNativeVariants(IntPtr.Zero, 1)) + ", " + Try(() => Marshal.GetObjectsForNativeVariants<int>(IntPtr.Zero, 1)));
	}
}
