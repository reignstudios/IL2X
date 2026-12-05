using System;

// The entry point receives the program arguments (without the program name) and returns the exit code.
internal static class Program
{
	private static int Main(string[] args)
	{
		Console.WriteLine(args.Length);
		int length = 0;
		foreach (string argument in args)
		{
			Console.WriteLine("[" + argument + "]");
			length += argument.Length;
		}
		return args.Length * 10 + length;
	}
}
