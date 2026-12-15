using System;

// A Main that returns nothing ends the program with Environment.ExitCode.
internal static class Program
{
	private static void Main()
	{
		Console.WriteLine("exit code: " + Environment.ExitCode);
		Environment.ExitCode = 3;
		Console.WriteLine("exit code: " + Environment.ExitCode);
		Environment.ExitCode = 7;
		Console.WriteLine("exit code: " + Environment.ExitCode + ", shutting down: " + Environment.HasShutdownStarted);
	}
}
