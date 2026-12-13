using System;
using System.Text;

// Interpolated strings and the ASCII and UTF-8 encodings. Only ASCII is printed: characters outside of it
// are shown as their numbers, so the output does not depend on the encoding of the console.
internal static class Program
{
	private struct Point
	{
		public int X;
		public int Y;

		public override string ToString() => "(" + X.ToString() + ", " + Y.ToString() + ")";
	}

	private sealed class Named
	{
		public override string ToString() => "named";
	}

	private static void Print(string label, byte[] bytes)
	{
		Console.Write(label);
		Console.Write(" =");
		for (int i = 0; i < bytes.Length; i++)
		{
			Console.Write(" ");
			Console.Write(bytes[i]);
		}
		Console.WriteLine();
	}

	private static void Print(string label, string text)
	{
		Console.Write(label);
		Console.Write(" =");
		for (int i = 0; i < text.Length; i++)
		{
			Console.Write(" ");
			Console.Write((int)text[i]);
		}
		Console.WriteLine();
	}

	private static void Print(string label, long value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Print(string label, bool value)
	{
		Console.Write(label);
		Console.Write(" = ");
		Console.WriteLine(value);
	}

	private static void Interpolation()
	{
		int number = 42;
		string name = "IL2X";
		double ratio = 1.5;
		float single = 0.25f;
		bool flag = true;
		char letter = 'x';
		long big = 1234567890123L;
		object? nothing = null;
		string? noText = null;
		object boxed = 5;
		var point = new Point { X = 3, Y = -4 };
		int? some = 6;
		int? none = null;

		Console.WriteLine($"number {number}");
		Console.WriteLine($"{number} first");
		Console.WriteLine($"{name} compiles {number} methods, ratio {ratio}, {flag}, '{letter}'");
		Console.WriteLine($"[{nothing}] [{noText}] [{none}] [{some}]");
		Console.WriteLine($"{big} {single} {(byte)200} {-number} {(uint)7} {(short)-8} {'a'}{'b'}");
		Console.WriteLine($"{boxed} {point} {new Named()} {number + 1} {(flag ? "yes" : "no")}");
		Console.WriteLine($"[{number,6}] [{number,-6}] [{number,1}] [{name,8}] [{name,-8}] [{name,2}]");
		Console.WriteLine($"[{point,10}] [{boxed,-3}] [{noText,3}] [{ratio,5}]");
		Console.WriteLine($"{{braces}} {number} {{{number}}}");
		Console.WriteLine($"{$"inner {number}"} outer {$"{number}{number}"}");
		Console.WriteLine($"{name} and {name}");

		// longer than what the handler starts with
		string text = "";
		for (int i = 0; i < 40; i++) text = $"{text}{i},";
		Console.WriteLine(text);
		Console.WriteLine($"{text}{text}{number}{text}".Length);

		string frame = $"Frame:{7} rendering";
		Console.WriteLine(frame);
		Console.WriteLine($"Render Time: {Math.Round(4.5549, 2)}s");
	}

	private static void Ascii()
	{
		Encoding ascii = Encoding.ASCII;
		Print("header", ascii.GetBytes("P6\n640 480\n255\n"));
		Print("not ASCII", ascii.GetBytes("caf\u00E9 \u20AC"));
		Print("no text", ascii.GetBytes("").Length);
		Print("count", ascii.GetByteCount("hello"));
		Console.WriteLine("decoded: " + ascii.GetString(new byte[] { 72, 101, 108, 108, 111 }));
		Console.WriteLine("part: " + ascii.GetString(new byte[] { 72, 101, 108, 108, 111 }, 1, 3));
		Print("not ASCII bytes", ascii.GetString(new byte[] { 72, 200, 105, 255 }));

		char[] characters = { 'a', 'b', 'c', 'd' };
		Print("characters", ascii.GetBytes(characters));
		Print("some characters", ascii.GetBytes(characters, 1, 2));

		var buffer = new byte[6];
		Print("written", ascii.GetBytes("xyz", 1, 2, buffer, 3));
		Print("buffer", buffer);
		Print("characters back", new string(ascii.GetChars(new byte[] { 111, 107 })));

		try
		{
			ascii.GetBytes("too long", 0, 8, buffer, 0);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("the buffer is too small");
		}

		try
		{
			ascii.GetBytes((string)null!);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("no string");
		}
	}

	private static void Utf8()
	{
		Encoding utf8 = Encoding.UTF8;
		string text = "h\u00E9llo \u20AC \uD83D\uDE00!";
		byte[] bytes = utf8.GetBytes(text);
		Print("bytes", bytes);
		Print("byte count", utf8.GetByteCount(text));
		Print("character count", utf8.GetCharCount(bytes));
		Print("round trip", utf8.GetString(bytes) == text);
		Print("part", utf8.GetString(bytes, 1, 2));
		Print("ASCII only", utf8.GetBytes("abc"));

		// what is not UTF-16 or UTF-8 becomes U+FFFD
		Print("lone surrogates", utf8.GetBytes("a\uD83Db\uDE00c"));
		Print("stray continuation", utf8.GetString(new byte[] { 65, 0x80, 66 }));
		Print("cut off", utf8.GetString(new byte[] { 65, 0xE2, 0x82 }));
		Print("overlong", utf8.GetString(new byte[] { 0xC0, 0x80, 65 }));
		Print("surrogate", utf8.GetString(new byte[] { 0xED, 0xA0, 0x80, 65 }));
		Print("too large", utf8.GetString(new byte[] { 0xF4, 0x90, 0x80, 0x80, 65 }));
		Print("four bytes", utf8.GetString(new byte[] { 0xF0, 0x9F, 0x98, 0x80 }));

		var buffer = new byte[4];
		Print("written", utf8.GetBytes("\u00E9\u00E9", 0, 2, buffer, 0));
		try
		{
			utf8.GetBytes("\u20AC\u20AC", 0, 2, buffer, 0);
			Console.WriteLine("unreachable");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("the buffer is too small");
		}

		Print("limits", utf8.GetMaxByteCount(10) >= 30 && utf8.GetMaxCharCount(10) >= 10);
	}

	// writers that collect text: a StringBuilder is written without making a string of it first
	private static void Writers()
	{
		var builder = new StringBuilder("built ");
		builder.Append(42);

		var writer = new System.IO.StringWriter(System.Globalization.CultureInfo.InvariantCulture);
		writer.Write(builder);
		writer.Write((StringBuilder?)null);
		writer.WriteLine(builder);
		writer.Write("end");
		Console.WriteLine(writer.ToString().Replace(writer.NewLine, "|"));
		Console.WriteLine(ReferenceEquals(writer.FormatProvider, System.Globalization.CultureInfo.InvariantCulture));

		var target = new StringBuilder("> ");
		var appending = new System.IO.StringWriter(target, System.Globalization.CultureInfo.InvariantCulture);
		appending.Write(builder);
		Console.WriteLine(target.ToString());
		Console.WriteLine(ReferenceEquals(appending.GetStringBuilder(), target));
		Console.WriteLine(new System.IO.StringWriter().FormatProvider != null);
	}

	private static int Main()
	{
		Interpolation();
		Ascii();
		Utf8();
		Writers();
		return 0;
	}
}
