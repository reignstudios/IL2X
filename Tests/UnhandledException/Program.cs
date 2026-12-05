using System;

// An exception nobody catches ends the program: output written before is kept, handlers for other
// exception types are skipped and the process exits with the failure code of the runtime.
internal static class Program
{
	private static void Fail(int depth)
	{
		if (depth == 0) throw new InvalidOperationException("nobody catches this");
		Fail(depth - 1);
	}

	private static int Main()
	{
		Console.WriteLine("before");
		try
		{
			Fail(3);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("wrong handler");
		}
		Console.WriteLine("not reached");
		return 0;
	}
}
