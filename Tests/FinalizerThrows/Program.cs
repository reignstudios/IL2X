using System;
using System.Runtime.CompilerServices;

// An exception that leaves a finalizer ends the program, like in .NET: no handler of the code that was
// running when the finalizer was called sees it.
internal sealed class Failing
{
	~Failing()
	{
		throw new InvalidOperationException("nobody catches this");
	}
}

internal static class Program
{
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void Make()
	{
		for (int i = 0; i < 200; i++) new Failing();
	}

	private static int Main()
	{
		Console.WriteLine("before");
		try
		{
			Make();
			GC.Collect();
			GC.WaitForPendingFinalizers();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("wrong handler");
		}
		Console.WriteLine("not reached");
		return 0;
	}
}
