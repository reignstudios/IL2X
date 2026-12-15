using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// An exception does not pass through native code. A method that native code calls can throw and catch as
// any other, but an exception that leaves it is an exception nobody catches: the program ends there, as on
// .NET, and neither a handler nor a finally block of the code that made the native call runs.
internal static unsafe class Program
{
	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int Guarded(int value)
	{
		try
		{
			if (value > 0) throw new InvalidOperationException("thrown for " + value);
			return 0;
		}
		catch (InvalidOperationException e)
		{
			Console.WriteLine("caught in the callback: " + e.Message);
			return value * 2;
		}
	}

	[UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
	private static int Throws(int value)
	{
		Console.WriteLine("the callback throws");
		throw new InvalidOperationException("nobody catches this, " + value);
	}

	private static int Main()
	{
		delegate* unmanaged[Cdecl]<int, int> guarded = &Guarded;
		Console.WriteLine("returned " + guarded(21));

		// the handlers of the caller are as they were after a call that called back
		try
		{
			throw new ArgumentException("thrown after the call");
		}
		catch (ArgumentException e)
		{
			Console.WriteLine("caught by the caller: " + e.Message);
		}

		delegate* unmanaged[Cdecl]<int, int> throws = &Throws;
		try
		{
			Console.WriteLine("returned " + throws(1));
		}
		catch (Exception e)
		{
			Console.WriteLine("not reached: caught " + e.Message);
		}
		finally
		{
			Console.WriteLine("not reached: finally");
		}
		Console.WriteLine("not reached: end");
		return 0;
	}
}