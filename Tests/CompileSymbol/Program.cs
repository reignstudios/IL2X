using System;

// A C# build that IL2X starts defines the symbol IL2X ('il2x publish <project>.csproj', and the build of
// these tests), so that a file can have code for IL2X and code for .NET side by side.
internal static class Program
{
	private static int Main()
	{
#if IL2X
		Console.WriteLine("IL2X is defined");
#else
		Console.WriteLine("IL2X is not defined");
#endif
#if !IL2X
		Console.WriteLine("built for .NET");
#elif DEBUG
		Console.WriteLine("built for IL2X, debug");
#else
		Console.WriteLine("built for IL2X");
#endif
		return 0;
	}
}
