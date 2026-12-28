using System;
using System.Globalization;
using System.Text;

// A program that is built as a library and prints the arguments its host gave the entry point: for each one
// the number of its UTF-16 units and its characters as code points. Numbers only, so that what is printed is
// the same whatever the console of the machine can show. Host.c of this directory passes the arguments as
// UTF-8 to IL2X_Main; the host of LibraryArgumentsWide passes the same texts as UTF-16 to IL2X_MainW.

internal static class Program
{
	private static int Main(string[] arguments)
	{
		Console.WriteLine($"program: {arguments.Length} arguments");
		for (int index = 0; index != arguments.Length; ++index)
		{
			string argument = arguments[index];
			var line = new StringBuilder();
			line.Append("program: argument ").Append(index.ToString(CultureInfo.InvariantCulture));
			line.Append(" has ").Append(argument.Length.ToString(CultureInfo.InvariantCulture)).Append(" units:");
			for (int at = 0; at != argument.Length; ++at)
			{
				int point = argument[at];
				// two units that are one character
				if (point >= 0xD800 && point <= 0xDBFF && at + 1 != argument.Length && argument[at + 1] >= 0xDC00 && argument[at + 1] <= 0xDFFF)
				{
					point = 0x10000 + ((point - 0xD800) << 10) + (argument[at + 1] - 0xDC00);
					++at;
				}
				line.Append(" U+").Append(point.ToString("X4", CultureInfo.InvariantCulture));
			}
			Console.WriteLine(line.ToString());
		}
		return 53;
	}
}
