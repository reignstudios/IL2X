using System;

// The program is compiled from its executable, see the project file: what runs is the same as from the assembly.
internal static class Program
{
	private static int Main(string[] args)
	{
		Console.WriteLine("compiled from the launcher");
		Console.WriteLine(args.Length);
		foreach (string argument in args) Console.WriteLine(argument);
		return 7;
	}
}
