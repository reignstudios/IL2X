using System;
using System.Runtime.InteropServices;

// Marshal.GetExceptionForHR, ThrowExceptionForHR and GetHRForException: failure codes of native code as exceptions.
internal static class Program
{
	private static void Main()
	{
		uint[] codes =
		{
			0, 1, 0x8007000E, 0x80070057, 0x80004001, 0x80004002, 0x80004003, 0x80004005, 0x80070005, 0x80070002, 0x80070003, 0x80020012,
			0x80131502, 0x80131505, 0x80131508, 0x80131509, 0x80131515, 0x80131516, 0x80131537, 0x80131539, 0x8013153B, 0x80131577, 0x80131620,
			0x80131622, 0x8000FFFF, 0x887A0005
		};
		foreach (uint code in codes)
		{
			// (-1: without the error information of COM the thread may have, which .NET would use on Windows)
			Exception? exception = Marshal.GetExceptionForHR((int)code, (IntPtr)(-1));
			Console.WriteLine(code.ToString("X8") + ": " + (exception == null ? "none" : exception.GetType().Name + " " + exception.HResult.ToString("X8")
				+ " " + Marshal.GetHRForException(exception).ToString("X8")));
		}

		Marshal.ThrowExceptionForHR(0);
		Marshal.ThrowExceptionForHR(1);
		try
		{
			Marshal.ThrowExceptionForHR(unchecked((int)0x80004005), (IntPtr)(-1));
			Console.WriteLine("no exception");
		}
		catch (COMException e)
		{
			Console.WriteLine("thrown: " + e.GetType().Name + " " + e.ErrorCode.ToString("X8"));
		}

		try
		{
			Marshal.ThrowExceptionForHR(unchecked((int)0x80070057), (IntPtr)(-1));
			Console.WriteLine("no exception");
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("thrown: " + e.GetType().Name + " " + e.HResult.ToString("X8"));
		}

		Console.WriteLine("of none: " + Marshal.GetHRForException(null));
		Console.WriteLine("of an exception with a code: " + Marshal.GetHRForException(new COMException("failed", unchecked((int)0x80040111))).ToString("X8"));
	}
}
