using System;

// Environment.GetCommandLineArgs: the program, then the arguments Main gets. ExpectedOutput.txt is what .NET
// prints for 'dotnet GetCommandLineArgs.dll' with the arguments of the project file.
internal static class Program
{
	private static int Main(string[] args)
	{
		string[] all = Environment.GetCommandLineArgs();
		Console.WriteLine(all.Length + " " + args.Length);

		// Element 0 is the program: its file differs (.dll for .NET, .exe, .js, .nexe), its name does not.
		// sel_ldr of Native Client names every program NaClMain (ExpectedOutput.nacl.txt, .pnacl.txt).
		Console.WriteLine(Name(all[0]));
		for (int i = 1; i < all.Length; ++i) Console.WriteLine("[" + all[i] + "]");

		bool same = all.Length == args.Length + 1;
		for (int i = 0; same && i != args.Length; ++i) same = all[i + 1] == args[i];
		Console.WriteLine(same);

		// a new array every time
		all[1] = "changed";
		string[] again = Environment.GetCommandLineArgs();
		Console.WriteLine(ReferenceEquals(all, again) + " " + again[1] + " " + args[0] + " " + (again[0] == all[0]));
		return again.Length;
	}

	private static string Name(string path)
	{
		int start = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\')) + 1;
		int end = path.LastIndexOf('.');
		return end > start ? path.Substring(start, end - start) : path.Substring(start);
	}
}
