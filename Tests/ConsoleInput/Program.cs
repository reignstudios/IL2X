using System;

// Console input: Read and ReadLine on the standard input, which the test runner fills from Input.txt.
// The input is UTF-8 and ends its lines in every way there is: LF, CR LF, a single CR, and nothing at the end.
internal static class Program
{
	private static int Main()
	{
		// single characters, then the rest of their line
		Console.WriteLine(Console.Read());
		Console.WriteLine((char)Console.Read());
		string? rest = Console.ReadLine();
		Console.WriteLine("[" + rest + "]");

		int count = 0;
		string? line;
		while ((line = Console.ReadLine()) != null)
		{
			++count;
			Console.WriteLine(count + ": " + line.Length + " [" + line + "]");
		}

		// the end of the input stays the end
		Console.WriteLine(Console.ReadLine() == null);
		Console.WriteLine(Console.Read());
		return count;
	}
}
