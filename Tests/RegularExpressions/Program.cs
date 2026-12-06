using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// Regular expressions: what patterns match, groups, replacements, splits and the errors of patterns.
public static class Program
{
	public static int Main()
	{
		Basics();
		Classes();
		Anchors();
		Quantifiers();
		Groups();
		Looks();
		Options();
		Replace();
		Split();
		Api();
		Errors();
		Large();
		return 0;
	}

	private static string Visible(string text)
	{
		var result = new StringBuilder();
		foreach (char c in text)
		{
			if (c == '\n') result.Append("\\n");
			else if (c == '\r') result.Append("\\r");
			else if (c == '\t') result.Append("\\t");
			else if (c < ' ' || c > '~') result.Append("\\u").Append(((int)c).ToString("X4"));
			else result.Append(c);
		}
		return result.ToString();
	}

	private static string Show(string text) => "\"" + Visible(text) + "\"";

	// all the matches of a pattern: [index:"value"|"group 1"|...]
	private static void M(string pattern, string input, RegexOptions options = RegexOptions.None)
	{
		var text = new StringBuilder();
		text.Append('/').Append(Visible(pattern)).Append('/');
		if (options != RegexOptions.None) text.Append(' ').Append((int)options);
		text.Append(' ').Append(Show(input)).Append(" =>");
		try
		{
			var regex = new Regex(pattern, options);
			MatchCollection matches = regex.Matches(input);
			if (matches.Count == 0) text.Append(" (none)");
			foreach (Match match in matches)
			{
				text.Append(" [").Append(match.Index).Append(':').Append(Show(match.Value));
				for (int i = 1; i < match.Groups.Count; ++i)
				{
					Group group = match.Groups[i];
					text.Append('|').Append(group.Success ? Show(group.Value) : "-");
				}
				text.Append(']');
			}
		}
		catch (ArgumentException e)
		{
			text.Append(" error ").Append(e.GetType().Name);
		}
		Console.WriteLine(text.ToString());
	}

	private static void Basics()
	{
		Console.WriteLine("---- basics ----");
		M("abc", "xabcabcx");
		M("a.c", "abc a\nc a-c");
		M("a|bc|d", "abcd");
		M("", "ab");
		M(@"\.\*\+\?\(\)\[\]\{\}\|\^\$\\", @"x.*+?()[]{}|^$\x");
		M(@"\x41\u0042\103\cJ", "ABC\n");
		M(@"\t\n\r\f\v\a\e\0", "\t\n\r\f\v\a\u001B\0");
		M("a{", "a{ a{1 a{1,");
		M("a{,2}", "a{,2}");
		M("x{2}y", "xxy xy");
		M(@"\/\-\#\ \!", "/-# !");
		M("ä+ö", "xääöx");
	}

	private static void Classes()
	{
		Console.WriteLine("---- classes ----");
		M("[abc]+", "xabcbax");
		M("[^abc]+", "xyzabcpq");
		M("[a-fA-F0-9]+", "xyz 1aF9 beef");
		M(@"[\d\s]+", "ab 12 3c");
		M(@"\d+", "a1 22 333");
		M(@"\D+", "a1 22 333");
		M(@"\w+", "hello_world 42! äöü");
		M(@"\W+", "hello_world 42! äöü");
		M(@"\s+", "a b\t\n c");
		M(@"\S+", "a b\t\n c");
		M(@"[^\x20-\x7E]", "naïve café ☕ ok");
		M(@"[]a]+", "]a]b");
		M(@"[a\-z]+", "a-z b");
		M(@"[a-]+", "a-b");
		M(@"[\]\[]+", "[]x");
		M(@"[a-z-[aeiou]]+", "hello world");
		M(@"[\w-[\d]]+", "abc123def");
		M(@"\p{Lu}\p{Ll}+", "Hello World abc");
		M(@"\P{L}+", "ab12cd!");
		M(@"[\p{N}\p{P}]+", "ab12,3.cd");
		M(@"\p{IsGreek}+", "abc αβγ def");
		M(@"[\b]", "a\bb");
		M(@"[.*+?]+", "a.*+?b");
		M(@"[^\n]+", "one\ntwo");
	}

	private static void Anchors()
	{
		Console.WriteLine("---- anchors ----");
		M("^a", "aa\naa");
		M("^a", "aa\naa", RegexOptions.Multiline);
		M("a$", "aa\naa\n");
		M("a$", "aa\naa\n", RegexOptions.Multiline);
		M(@"\Aa", "aa\naa", RegexOptions.Multiline);
		M(@"a\Z", "aa\naa\n", RegexOptions.Multiline);
		M(@"a\z", "aa\naa\n");
		M(@"a\n\z", "aa\naa\n");
		M(@"\bfoo\b", "foo foobar barfoo foo.");
		M(@"\Boo\B", "foo fooo boot");
		M(@"\b", "ab cd");
		M("^", "a\nb", RegexOptions.Multiline);
		M("$", "a\nb", RegexOptions.Multiline);
		M("^$", "a\n\nb", RegexOptions.Multiline);
		M(@"\G\d", "123a45");
		M("^", "");
	}

	private static void Quantifiers()
	{
		Console.WriteLine("---- quantifiers ----");
		M("a*", "baaa");
		M("a+", "baaa");
		M("a?", "baa");
		M("a{2}", "aaaaa");
		M("a{2,}", "a aa aaaa");
		M("a{2,3}", "a aa aaaa");
		M("a*?", "aa");
		M("a+?", "aaa");
		M("a??b", "ab b");
		M("a{2,3}?", "aaaa");
		M("<.+>", "<a><b>");
		M("<.+?>", "<a><b>");
		M("(ab)+", "ababab ab");
		M("(ab)*c", "ababc c abc");
		M("(a|b)*c", "abbac");
		M("(a*)*", "b");
		M("(a*)+", "aab");
		M("(a|)+", "aa");
		M("(a?)*b", "aab");
		M("(?:a|ab)(?:c|bcd)(?:d*)", "abcd");
		M(@"(\d+)*x", "123x");
		M("x*", "");
		M(".*", "ab\ncd");
		M(".*?b", "aab");
		M("a.*b", "a1b2b3");
		M("a.*?b", "a1b2b3");
		M("(a+)(a+)", "aaaa");
		M("(a+?)(a+)", "aaaa");
		M("(a{1,2}){2}", "aaa");
		M(@"\b*a", "a");
	}

	private static void Groups()
	{
		Console.WriteLine("---- groups ----");
		M("(a)(b)?(c)", "ac abc");
		M("(a(b(c)))", "abc");
		M("(?:a)(b)", "ab");
		M("(?<first>a)(b)(?<third>c)", "abc");
		M("(?'x'a)(?<x>b)", "ab");
		M(@"(\w)\1", "aa bb cd ee");
		M(@"(?<c>\w)\k<c>", "aa bb cd");
		M(@"(a)|b\1", "b a");
		M(@"\b(\w+)\s+\1\b", "the the cat sat sat down");
		M(@"(?i)(a)\1", "aA Aa ab");
		M(@"(a)(b)(c)(d)(e)(f)(g)(h)(i)(j)\10", "abcdefghijj");
		M(@"(a)\11", "a\t");
		M("(a)|(b)", "ab");
		M("((a)|(b))+", "ab");
		M("(?<year>\\d{4})-(?<month>\\d{2})-(?<day>\\d{2})", "born 1984-07-23, died 2051-12-01");
		M("()", "a");
		M("(?:)*a", "a");

		var regex = new Regex(@"(?<key>\w+)=(?<value>[^;]*)(;|$)");
		Console.WriteLine("names: " + string.Join(",", regex.GetGroupNames()) + " numbers: " + string.Join(",", regex.GetGroupNumbers()));
		Console.WriteLine("number of value: " + regex.GroupNumberFromName("value") + ", of none: " + regex.GroupNumberFromName("none") + ", name of 2: " + regex.GroupNameFromNumber(2) + ", of 9: [" + regex.GroupNameFromNumber(9) + "]");
		Match match = regex.Match("a=1;bb=two;c=");
		while (match.Success)
		{
			Console.WriteLine("  " + match.Groups["key"].Value + " -> [" + match.Groups["value"].Value + "] at " + match.Groups["value"].Index + " length " + match.Groups["value"].Length + ", name " + match.Groups[2].Name + ", 1=" + Show(match.Groups[1].Value));
			match = match.NextMatch();
		}
		Console.WriteLine("failed: success=" + match.Success + " value=[" + match.Value + "] index=" + match.Index + " groups=" + match.Groups.Count + " same=" + ReferenceEquals(match, Match.Empty));

		match = regex.Match("x=y");
		Console.WriteLine("unknown group: " + match.Groups["nope"].Success + " [" + match.Groups["nope"].Value + "] " + match.Groups[42].Success + ", captures " + match.Groups["key"].Captures.Count + " " + match.Groups["key"].Captures[0].Value + ", to string " + match.Groups["key"]);
	}

	private static void Looks()
	{
		Console.WriteLine("---- looks ----");
		M(@"\w+(?=,)", "one, two, three");
		M(@"\b\w+\b(?!,)", "one, two, three");
		M(@"(?<=\$)\d+", "$10 20 $30");
		M(@"(?<!\$)\b\d+", "$10 20 $30");
		M(@"(?<=a)b(?=c)", "abc abd xbc");
		M(@"\d(?=(\d{3})+$)", "1234567");
		M(@"(?=(\w+))\w", "abc");
		M(@"(?>a+)b", "aaab aaa");
		M(@"(?>a+)ab", "aaab");
		M(@"a+ab", "aaab");
		M(@"^(?=.*\d)(?=.*[a-z])(?=.*[A-Z]).{6,}$", "Passw0rd");
		M(@"^(?=.*\d)(?=.*[a-z])(?=.*[A-Z]).{6,}$", "password");
		M(@"(?!^)\b", "ab cd");
		M(@"q(?!u)", "qu qa q");
	}

	private static void Options()
	{
		Console.WriteLine("---- options ----");
		M("hello", "Hello HELLO hello", RegexOptions.IgnoreCase);
		M("[a-c]+", "ABCabcD", RegexOptions.IgnoreCase);
		M("[^a-c]+", "ABCxyzD", RegexOptions.IgnoreCase);
		M("É+", "éÉe", RegexOptions.IgnoreCase);
		M("a.b", "a\nb", RegexOptions.Singleline);
		M("(?s)a.b", "a\nb");
		M("(?i)abc", "ABC");
		M("a(?i)b", "aB AB");
		M("a(?i:b)c", "aBc aBC");
		M("(?i)a(?-i)b", "Ab AB");
		M("((?i)a)b", "Ab AB");
		M("(a)(?<n>b)(c)", "abc", RegexOptions.ExplicitCapture);
		M("(?n)(a)(?<n>b)", "ab");
		M(" a b # comment\n\t c ", "abc", RegexOptions.IgnorePatternWhitespace);
		M(@"a\ b[ ]c (?# inline )d", "a b cd", RegexOptions.IgnorePatternWhitespace);
		M("\\d+ # digits\n\t\\s* (?<unit> kg | g )", "12 kg, 7g", RegexOptions.IgnorePatternWhitespace);
		M("a(?#comment)b", "ab");
		M(@"\w+", "aé_1 ٣", RegexOptions.ECMAScript);
		M(@"\d+", "12٣", RegexOptions.ECMAScript);
		M("^a.c$", "A\nC\nabc", RegexOptions.IgnoreCase | RegexOptions.Multiline);
		M("abc", "abc", RegexOptions.Compiled | RegexOptions.CultureInvariant);
	}

	private static void Replace()
	{
		Console.WriteLine("---- replace ----");
		Console.WriteLine(Regex.Replace("naïve café ☕.mp4", @"[^\x20-\x7E]", "_"));
		Console.WriteLine(Regex.Replace("John Smith", @"(\w+) (\w+)", "$2, $1"));
		Console.WriteLine(Regex.Replace("2024-05-17", @"(?<y>\d+)-(?<m>\d+)-(?<d>\d+)", "${d}.${m}.${y}"));
		Console.WriteLine(Regex.Replace("abc", "b", "[$&]"));
		Console.WriteLine(Regex.Replace("abc", "b", "[$`|$']"));
		Console.WriteLine(Regex.Replace("abc", "(a)(b)", "<$+>"));
		Console.WriteLine(Regex.Replace("abc", "b", "<$_>"));
		Console.WriteLine(Regex.Replace("abc", "b", "$$1 $ $x $1 ${1} ${no} $"));
		Console.WriteLine(Regex.Replace("abc", "(b)", "$10 $1x ${1}0"));
		Console.WriteLine(Regex.Replace("abc", "(b)|(c)", "[$1|$2]"));
		Console.WriteLine(Regex.Replace("aaa", "a*", "x"));
		Console.WriteLine(Regex.Replace("abc", "", "-"));
		Console.WriteLine(Regex.Replace("Hello World", "o", "0", RegexOptions.IgnoreCase));
		Console.WriteLine(Regex.Replace("a1b22c333", @"\d+", m => "<" + (int.Parse(m.Value) * 2) + ">"));
		Console.WriteLine(Regex.Replace("hello world", @"\b\w", m => m.Value.ToUpper()));
		Console.WriteLine(Regex.Replace("  trim   me  ", @"^\s+|\s+$", ""));
		Console.WriteLine(Regex.Replace("a  b \t c", @"\s+", " "));
		Console.WriteLine(Regex.Replace("1234567.89", @"(?<=\d)(?=(\d{3})+(?!\d))", ","));
		Console.WriteLine(Regex.Replace("no match", "x", "y"));

		var regex = new Regex("a");
		Console.WriteLine(regex.Replace("aaaa", "b", 2));
		Console.WriteLine(regex.Replace("aaaa", "b", 2, 1));
		Console.WriteLine(regex.Replace("aaaa", "b", -1, 3));
		Console.WriteLine(regex.Replace("aaaa", m => m.Index.ToString(), 3));
		Console.WriteLine(regex.Replace("aaaa", "b", 0));
		Console.WriteLine(new Regex(@"(\w)(\d)").Match("x a1 y").Result("$2$1 [$`] [$'] $$"));
	}

	private static void ShowParts(string title, string[] parts)
	{
		var text = new StringBuilder(title + ": " + parts.Length);
		foreach (string part in parts) text.Append(' ').Append(Show(part));
		Console.WriteLine(text.ToString());
	}

	private static void Split()
	{
		Console.WriteLine("---- split ----");
		ShowParts("commas", Regex.Split("a, b,c ,  d", @"\s*,\s*"));
		ShowParts("none", Regex.Split("abc", "x"));
		ShowParts("captures", Regex.Split("1-2+3", @"([-+])"));
		ShowParts("optional", Regex.Split("a1b22c", @"(\d)(\d)?"));
		ShowParts("edges", Regex.Split(",a,,b,", ","));
		ShowParts("empty", Regex.Split("abc", ""));
		ShowParts("lines", Regex.Split("one\r\ntwo\nthree", "\r?\n"));
		ShowParts("case", Regex.Split("aXbxc", "x", RegexOptions.IgnoreCase));

		var regex = new Regex(",");
		ShowParts("count 2", regex.Split("a,b,c,d", 2));
		ShowParts("count 1", regex.Split("a,b,c,d", 1));
		ShowParts("count 0", regex.Split("a,b,c,d", 0));
		ShowParts("startat", regex.Split("a,b,c,d", 3, 2));
		ShowParts("words", new Regex(@"\W+").Split("The quick, brown fox."));
	}

	private static void Api()
	{
		Console.WriteLine("---- api ----");
		Console.WriteLine("IsMatch: " + Regex.IsMatch("abc123", @"^\w+$") + " " + Regex.IsMatch("abc 123", @"^\w+$") + " " + Regex.IsMatch("ABC", "abc", RegexOptions.IgnoreCase) + " " + new Regex("b").IsMatch("abc", 2) + " " + new Regex("^b").IsMatch("abc", 1));
		Console.WriteLine("email: " + Regex.IsMatch("someone@example.com", @"^[^@\s]+@[^@\s]+\.[^@\s]+$") + " " + Regex.IsMatch("someone@example", @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));
		Console.WriteLine("ip: " + Regex.IsMatch("192.168.1.254", @"^((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)\.){3}(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)$") + " " + Regex.IsMatch("192.168.1.256", @"^((25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)\.){3}(25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)$"));

		var regex = new Regex(@"\d+", RegexOptions.Multiline);
		Console.WriteLine("pattern: " + regex + " options: " + regex.Options + " right to left: " + regex.RightToLeft + " timeout: " + (regex.MatchTimeout == Regex.InfiniteMatchTimeout));

		Match match = regex.Match("a12b345", 3);
		Console.WriteLine("startat: " + match.Index + " " + match.Value + " length " + match.Length);
		match = new Regex("^b.$").Match("abcd", 1, 2);
		Console.WriteLine("part: " + match.Success + " " + match.Index + " " + match.Value);
		match = new Regex(@"\bcd").Match("abcd", 2, 2);
		Console.WriteLine("part boundary: " + match.Success);
		match = new Regex("^b").Match("abcd", 1);
		Console.WriteLine("startat anchor: " + match.Success);
		match = new Regex("(?<=a)b").Match("abcd", 1);
		Console.WriteLine("startat look behind: " + match.Success);

		MatchCollection matches = regex.Matches("1 22 333");
		Console.WriteLine("matches: " + matches.Count + " first " + matches[0].Value + " last " + matches[matches.Count - 1].Value);
		var copy = new Match[matches.Count];
		matches.CopyTo(copy, 0);
		Console.WriteLine("copied: " + copy[1].Value);
		int sum = 0;
		foreach (Match one in regex.Matches("10 20 30", 2)) sum += int.Parse(one.Value);
		Console.WriteLine("sum: " + sum);
		Console.WriteLine("count: " + regex.Count("1 22 333 4444") + " " + Regex.Count("banana", "a") + " " + Regex.Count("aaa", "a*"));

		var values = new List<string>();
		foreach (Group group in new Regex("(a)(b)?(c)").Match("ac").Groups) values.Add(group.Success ? group.Value : "-");
		Console.WriteLine("groups: " + string.Join(",", values));

		Console.WriteLine("escape: " + Regex.Escape(@"1+1=2? [yes] (no) {x} a.b*c ^$ | # \ tab	end") + " / " + Regex.Escape("plain"));
		Console.WriteLine("unescape: " + Show(Regex.Unescape(@"a\.b\*\t\n\x41\u0042\\ \-")));
		Console.WriteLine("round trip: " + Regex.IsMatch("a.b*c", "^" + Regex.Escape("a.b*c") + "$") + " " + Regex.IsMatch("axbbc", "^" + Regex.Escape("a.b*c") + "$"));

		match = Regex.Match("key: value", @"(\w+):\s*(\w+)");
		Console.WriteLine("static: " + match.Groups[1].Value + "/" + match.Groups[2].Value + " " + match.Groups.Count + " " + match.Groups[0].Value + " " + match.Name);
		Console.WriteLine("empty matches: " + Regex.Matches("abc", "").Count + " " + Regex.Matches("abc", "x*").Count + " " + Regex.Matches("", "x*").Count);
	}

	private static void Errors()
	{
		Console.WriteLine("---- errors ----");
		M("(", "a");
		M(")", "a");
		M("a)", "a");
		M("(a", "a");
		M("[a", "a");
		M("[z-a]", "a");
		M("*a", "a");
		M("a**", "a");
		M("a+*", "a");
		M("a{2,1}", "a");
		M(@"\", "a");
		M(@"\q", "a");
		M(@"\1", "a");
		M(@"(a)\2", "a");
		M(@"\k<x>", "a");
		M(@"\p{Xx}", "a");
		M(@"\x4", "a");
		M(@"\u12", "a");
		M("(?", "a");
		M("(?<>a)", "a");
		M("(?<1a>a)", "a1a");
		M(@"[a-\d]", "a");
		M("a{2}{3}", "aaaaaa");
		M("(?z)", "a");

		try
		{
			new Regex(null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null pattern: ArgumentNullException");
		}
		try
		{
			new Regex("a").Match(null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null input: ArgumentNullException");
		}
		try
		{
			new Regex("a").Match("abc", 4);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("startat: ArgumentOutOfRangeException");
		}
		try
		{
			new Regex("a", (RegexOptions)0x4000);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("options: ArgumentOutOfRangeException");
		}
	}

	private static void Large()
	{
		Console.WriteLine("---- large ----");

		// long texts: the matcher has to go back a lot without using up the stack of the thread
		var text = new StringBuilder();
		for (int i = 0; i != 50000; ++i) text.Append(i % 7 == 0 ? "ab" : "ba");
		string input = text.ToString();

		Match match = Regex.Match(input + "c", "^(a|b)*c$");
		Console.WriteLine("alternation loop: " + match.Success + " " + match.Length + " last " + match.Groups[1].Value);
		match = Regex.Match(input, "^(?:ab|ba)*$");
		Console.WriteLine("pairs: " + match.Success + " " + match.Length);
		match = Regex.Match(input, "^.*x");
		Console.WriteLine("no x: " + match.Success);
		match = Regex.Match(input + "x" + input, ".*x");
		Console.WriteLine("to x: " + match.Length);
		match = Regex.Match(input, @"(\w+?)+$");
		Console.WriteLine("lazy words: " + match.Success + " " + match.Length);
		Console.WriteLine("count: " + Regex.Count(input, "ab") + " " + Regex.Matches(input, "(?<=b)aa").Count + " " + Regex.Split(input, "abab").Length);
		Console.WriteLine("replace: " + Regex.Replace(input, "b+", "").Length + " " + Regex.Replace(input, "(a)(b)", "$2$1").Substring(0, 12));

		// many lines
		text.Clear();
		for (int i = 0; i != 2000; ++i) text.Append("line ").Append(i).Append(": value=").Append(i * 3).Append('\n');
		MatchCollection lines = Regex.Matches(text.ToString(), @"^line (\d+): value=(\d+)$", RegexOptions.Multiline);
		long sum = 0;
		foreach (Match line in lines) sum += long.Parse(line.Groups[2].Value) - long.Parse(line.Groups[1].Value);
		Console.WriteLine("lines: " + lines.Count + " sum " + sum);
	}
}
