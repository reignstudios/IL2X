// Type.MakeGenericType in a program that asks no type what generic type it was made of: the instantiations
// the program uses are found, whatever else it does with generic types.
using System;
using System.Collections.Generic;

internal static class Program
{
	private static int Main()
	{
		var counts = new Dictionary<string, int> { ["one"] = 1 };
		var names = new List<string> { "one" };

		Type dictionary = typeof(Dictionary<,>).MakeGenericType(typeof(string), typeof(int));
		Type list = typeof(List<>).MakeGenericType(typeof(string));
		Console.WriteLine("Dictionary<string, int>: " + (dictionary == counts.GetType()) + " " + dictionary);
		Console.WriteLine("List<string>: " + (list == names.GetType()) + " " + list);

		try
		{
			typeof(List<>).MakeGenericType(typeof(string), typeof(int));
			Console.WriteLine("no exception");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("ArgumentException: the number of type arguments");
		}
		return 0;
	}
}
