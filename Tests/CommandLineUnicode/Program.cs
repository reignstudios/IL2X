using System;

// Arguments with characters outside ASCII reach Main and Environment.GetCommandLineArgs as they were given.
// ExpectedOutput.txt is what .NET prints.
internal static class Program
{
	private static int Main(string[] args)
	{
		string[] all = Environment.GetCommandLineArgs();
		Console.WriteLine(all.Length + " " + args.Length);
		foreach (string argument in args) Console.WriteLine(argument.Length + " [" + Numbers(argument) + "]");

		bool same = all.Length == args.Length + 1;
		for (int i = 0; same && i != args.Length; ++i) same = all[i + 1] == args[i];
		Console.WriteLine(same);
		return all.Length;
	}

	// characters outside ASCII as their numbers: how a console shows them is not what is tested
	private static string Numbers(string text)
	{
		string result = "";
		foreach (char c in text) result += c < 0x80 ? c.ToString() : "\\u" + ((int)c).ToString("X4");
		return result;
	}
}
