using System;
using System.Runtime.CompilerServices;
using Libraries;

// Module initializers: the methods marked [ModuleInitializer] run before any other code of their assembly, in
// the order they are declared in. .NET runs the initializers of a library when the library is first used,
// IL2X runs them before Main, a library before the ones that refer to it. The program gives the same output
// either way: its first initializer uses the journal library before it prints, and what the other libraries
// did is asked for in Main instead of printed by them.
internal static class Counter
{
	internal static int Value;
}

internal static class Setup
{
	internal static readonly int Created;

	static Setup()
	{
		Created = ++Counter.Value;
	}

	[ModuleInitializer]
	internal static void First()
	{
		Journal.Add("program first");
		Console.WriteLine("program: first initializer, after the static constructor of its class: " + (Created == 1));
		++Counter.Value;
	}
}

internal static class Late
{
	[ModuleInitializer]
	internal static void Second()
	{
		Journal.Add("program second");
		Console.WriteLine("program: second initializer, counter " + Counter.Value);
	}
}

internal static class Program
{
	private static readonly int s_counterAtStart = Counter.Value;

	private static int Main()
	{
		int twice = Small.Twice(4);
		Console.WriteLine("main: counter " + s_counterAtStart);
		Console.WriteLine("journal library before the program: " + (Journal.IndexOf("journal") == 0 && Journal.IndexOf("program first") > 0));
		Console.WriteLine("initializers of the program in their order: " + (Journal.IndexOf("program first") < Journal.IndexOf("program second")));
		Console.WriteLine("library of one small method: " + twice + ", initialized: " + Journal.Has("small"));
		Console.WriteLine("field a library sets in its initializer: " + Values.Answer);

		// an initializer is a method like any other
		Late.Second();
		Console.WriteLine("entries of the second initializer: " + (Journal.IndexOf("program second") >= 0));
		return 0;
	}
}