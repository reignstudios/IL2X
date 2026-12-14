using System;

// Strings: literals, concatenation, comparison, slicing, characters and number formatting.
internal static class Program
{
	private static string Reverse(string text)
	{
		char[] chars = text.ToCharArray();
		for (int i = 0, j = chars.Length - 1; i < j; ++i, --j)
		{
			char temp = chars[i];
			chars[i] = chars[j];
			chars[j] = temp;
		}
		return new string(chars);
	}

	private static string Repeat(string text, int count)
	{
		string result = "";
		for (int i = 0; i < count; ++i) result += text;
		return result;
	}

	private static int CountWords(string text)
	{
		int count = 0;
		bool inWord = false;
		foreach (char c in text)
		{
			bool letter = char.IsLetterOrDigit(c);
			if (letter && !inWord) ++count;
			inWord = letter;
		}
		return count;
	}

	private static string ToUpper(string text)
	{
		char[] chars = new char[text.Length];
		for (int i = 0; i < text.Length; ++i) chars[i] = char.ToUpper(text[i]);
		return new string(chars);
	}

	private static int Parse(string text)
	{
		int value = 0;
		bool negative = false;
		for (int i = 0; i < text.Length; ++i)
		{
			char c = text[i];
			if (c == '-') negative = true;
			else if (char.IsDigit(c)) value = value * 10 + (c - '0');
		}
		return negative ? -value : value;
	}

	private static int Main()
	{
		string hello = "Hello";
		string world = "World";
		string greeting = hello + ", " + world + "!";
		Console.WriteLine(greeting);
		Console.WriteLine(greeting.Length);
		Console.WriteLine(greeting[4]);
		Console.WriteLine((int)greeting[5]);

		// equality compares contents, not references
		string built = Reverse(Reverse(hello));
		Console.WriteLine(built == hello);
		Console.WriteLine((object)built == (object)hello);
		Console.WriteLine(built.Equals(hello));
		Console.WriteLine(built != world);
		Console.WriteLine(built.GetHashCode() == hello.GetHashCode());
		Console.WriteLine(string.Equals(null, null));
		Console.WriteLine(hello == null);
		Console.WriteLine(string.IsNullOrEmpty(""));
		Console.WriteLine(string.IsNullOrEmpty(null));
		Console.WriteLine(string.IsNullOrEmpty(hello));
		Console.WriteLine("" == string.Empty);

		// ordering
		Console.WriteLine(string.CompareOrdinal("apple", "banana") < 0);
		Console.WriteLine(string.CompareOrdinal("apple", "app") > 0);
		Console.WriteLine(string.CompareOrdinal("same", "same"));
		Console.WriteLine("b".CompareTo("a") > 0);

		// slicing and searching
		Console.WriteLine(greeting.Substring(7));
		Console.WriteLine(greeting.Substring(7, 5));
		Console.WriteLine(greeting.Substring(0, 0).Length);
		Console.WriteLine(greeting.IndexOf('W'));
		Console.WriteLine(greeting.IndexOf('?'));
		Console.WriteLine(Reverse(greeting));
		Console.WriteLine(ToUpper(greeting));
		Console.WriteLine(Repeat("ab", 5));
		Console.WriteLine(Repeat("x", 0).Length);
		Console.WriteLine(new string('-', 12));
		Console.WriteLine(new string(new[] { 'a', 'b', 'c', 'd' }, 1, 2));
		Console.WriteLine(CountWords("the quick  brown fox, 42 times"));

		// concatenation with other types
		int number = 42;
		long big = -9000000000L;
		char letter = 'Z';
		bool flag = true;
		object? nothing = null;
		Console.WriteLine("int " + number);
		Console.WriteLine("long " + big);
		Console.WriteLine("char " + letter);
		Console.WriteLine("bool " + flag);
		Console.WriteLine("null " + nothing + "!");
		Console.WriteLine(number + " and " + big + " and " + letter + " and " + flag);
		Console.WriteLine(string.Concat("a", "b", "c", "d") + string.Concat("e", null));
		Console.WriteLine(string.Concat(new[] { "1", null, "2", "", "3", "4", "5" }));

		// number formatting
		Console.WriteLine(0);
		Console.WriteLine(-1);
		Console.WriteLine(int.MaxValue);
		Console.WriteLine(int.MinValue);
		Console.WriteLine(uint.MaxValue);
		Console.WriteLine(long.MaxValue);
		Console.WriteLine(long.MinValue);
		Console.WriteLine(ulong.MaxValue);
		Console.WriteLine(((short)-123).ToString() + ((byte)200).ToString() + ((sbyte)-5).ToString() + ((ushort)65535).ToString());
		Console.WriteLine(Parse("-12345") + Parse("678"));
		Console.WriteLine(Parse(int.MaxValue.ToString()) == int.MaxValue);

		// characters
		Console.WriteLine(char.IsDigit('7') && !char.IsDigit('x'));
		Console.WriteLine(char.IsLetter('q') && !char.IsLetter('1'));
		Console.WriteLine(char.IsWhiteSpace('\t') && !char.IsWhiteSpace('_'));
		Console.WriteLine(char.ToLower('Q'));
		Console.WriteLine('a'.ToString() + 'b'.ToString());
		Console.WriteLine((char)('a' + 25));

		// escapes and text outside of ASCII
		Console.WriteLine("tab\there \"quoted\" back\\slash");
		Console.WriteLine("line one\nline two");
		Console.WriteLine("caf\u00e9 \u03c0\u2248\u0033.14 \u65e5\u672c\u8a9e");
		string emoji = "\U0001F600";
		Console.WriteLine(emoji.Length);
		Console.WriteLine(emoji + " ok");
		Console.WriteLine("??= trigraph ??/ safe");

		string longText = Repeat("0123456789", 100);
		Console.WriteLine(longText.Length);
		Console.WriteLine(longText.Substring(995));

		// a string whose characters are written where it is created
		string created = string.Create(5, 'a', (span, first) =>
		{
			for (int i = 0; i < span.Length; ++i) span[i] = (char)(first + i);
		});
		Console.WriteLine(created);
		Console.WriteLine(string.Create(0, 0, (span, state) => { }).Length);
		Console.WriteLine(string.Create(3, "xyz", (span, source) => source.AsSpan().CopyTo(span)));

		return greeting.Length;
	}
}
