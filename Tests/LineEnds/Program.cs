using System;
using System.IO;
using System.Text;

// The end of a line follows the system the program runs on, like .NET: "\r\n" on Windows, "\n" everywhere else.
// ExpectedOutput.txt is the output on Windows, ExpectedOutput.hosted.txt the one of the other systems.
internal static class Program
{
	private static string Show(string text)
	{
		var result = new StringBuilder();
		foreach (char c in text)
		{
			if (c == '\r') result.Append("\\r");
			else if (c == '\n') result.Append("\\n");
			else result.Append(c);
		}
		return result.ToString();
	}

	private static int Main()
	{
		string newLine = Environment.NewLine;
		Console.WriteLine("Environment.NewLine: " + Show(newLine) + " (" + newLine.Length + ")");
		Console.WriteLine("the one of Windows: " + (newLine == "\r\n") + ", on Windows: " + OperatingSystem.IsWindows());

		var builder = new StringBuilder();
		builder.AppendLine("one").AppendLine().Append("two");
		Console.WriteLine("StringBuilder.AppendLine: " + Show(builder.ToString()) + " (" + builder.Length + ")");

		var writer = new StringWriter();
		Console.WriteLine("StringWriter.NewLine: " + Show(writer.NewLine));
		writer.WriteLine("a");
		writer.WriteLine();
		writer.WriteLine(12);
		writer.Write("b\n");
		Console.WriteLine("StringWriter: " + Show(writer.ToString()));
		writer.NewLine = "|";
		writer.WriteLine("c");
		writer.NewLine = null;
		writer.WriteLine("d");
		Console.WriteLine("StringWriter, NewLine set: " + Show(writer.ToString()));

		var memory = new MemoryStream();
		using (var stream = new StreamWriter(memory, new UTF8Encoding(false), 64, true))
		{
			stream.WriteLine("first");
			stream.WriteLine("second");
		}
		Console.WriteLine("StreamWriter: " + memory.Length + " bytes, " + Show(Encoding.UTF8.GetString(memory.ToArray())));

		string[] lines = string.Join(Environment.NewLine, "x", "y", "z").Split(new[] { Environment.NewLine }, StringSplitOptions.None);
		Console.WriteLine("Join and Split: " + lines.Length);

		var reader = new StringReader("r1\r\nr2\nr3\rr4");
		int count = 0;
		while (reader.ReadLine() != null) ++count;
		Console.WriteLine("StringReader lines: " + count);

		Console.WriteLine("ObjectDisposedException: " + Show(new ObjectDisposedException("Thing").Message));

		Console.WriteLine("Console.Out.NewLine: " + Show(Console.Out.NewLine));
		Console.Out.WriteLine("line of Console.Out");
		Console.Out.WriteLine();
		Console.Write("written with its own end" + Environment.NewLine);
		Console.Write("carriage return and line feed\r\n");
		Console.Write("line feed\n");
		Console.WriteLine();
		Console.Out.Write("end");
		Console.Out.Write(Environment.NewLine);
		return 0;
	}
}
