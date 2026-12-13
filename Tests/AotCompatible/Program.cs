using System;
using Libraries;

// Libraries of three kinds, see the project file: the test is what the compiler says about them. The program
// only has to use them, and to leave the one alone that is referenced without being used.
internal static class Program
{
	private static int Main()
	{
		Console.WriteLine("marked: " + Marked.Double(21));
		Console.WriteLine("plain: " + Plain.Square(7));
		Console.WriteLine("trimmable: " + Trimmable.Negate(5));
		return 0;
	}
}