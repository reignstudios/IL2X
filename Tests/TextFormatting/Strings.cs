using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

internal static partial class Program
{
	/// <summary>How many of the characters up to U+00FF a test accepts, and the sum of their codes.</summary>
	private static string Count(Func<char, bool> test)
	{
		int count = 0;
		int sum = 0;
		for (int c = 0; c < 256; ++c)
		{
			if (test((char)c))
			{
				++count;
				sum += c;
			}
		}
		return count.ToString() + "/" + sum.ToString();
	}

	private static void Characters()
	{
		Section("characters");

		P("IsLetter", Count(char.IsLetter));
		P("IsDigit", Count(char.IsDigit));
		P("IsLetterOrDigit", Count(char.IsLetterOrDigit));
		P("IsUpper", Count(char.IsUpper));
		P("IsLower", Count(char.IsLower));
		P("IsWhiteSpace", Count(char.IsWhiteSpace));
		P("IsPunctuation", Count(char.IsPunctuation));
		P("IsSymbol", Count(char.IsSymbol));
		P("IsControl", Count(char.IsControl));
		P("IsSeparator", Count(char.IsSeparator));
		P("IsNumber", Count(char.IsNumber));
		P("IsAscii", Count(char.IsAscii));
		P("IsAsciiLetter", Count(char.IsAsciiLetter));
		P("IsAsciiLetterLower", Count(char.IsAsciiLetterLower));
		P("IsAsciiLetterUpper", Count(char.IsAsciiLetterUpper));
		P("IsAsciiDigit", Count(char.IsAsciiDigit));
		P("IsAsciiLetterOrDigit", Count(char.IsAsciiLetterOrDigit));
		P("IsAsciiHexDigit", Count(char.IsAsciiHexDigit));
		P("IsAsciiHexDigitLower", Count(char.IsAsciiHexDigitLower));
		P("IsAsciiHexDigitUpper", Count(char.IsAsciiHexDigitUpper));
		P("IsSurrogate", Count(char.IsSurrogate));

		int upper = 0;
		int lower = 0;
		int upperInvariant = 0;
		int lowerInvariant = 0;
		int categories = 0;
		double numeric = 0.0;
		for (int c = 0; c < 256; ++c)
		{
			upper += char.ToUpper((char)c);
			lower += char.ToLower((char)c);
			upperInvariant += char.ToUpperInvariant((char)c) * (c + 1);
			lowerInvariant += char.ToLowerInvariant((char)c) * (c + 1);
			categories += (int)char.GetUnicodeCategory((char)c) * (c + 1);
			numeric += char.GetNumericValue((char)c) * (c + 1);
		}
		P("case sums", upper.ToString() + " " + lower.ToString() + " " + upperInvariant.ToString() + " " + lowerInvariant.ToString());
		P("category sum", categories);
		P("numeric sum", numeric.ToString());

		P("ToUpper", ((int)char.ToUpper('a')).ToString() + " " + ((int)char.ToUpper('Z')).ToString() + " " + ((int)char.ToUpper('\u00E4')).ToString() + " " + ((int)char.ToUpper('\u00FF')).ToString() + " " + ((int)char.ToUpper('\u00B5')).ToString() + " " + ((int)char.ToUpper('\u00DF')).ToString() + " " + ((int)char.ToUpper('1')).ToString() + " " + ((int)char.ToUpper('a', CultureInfo.InvariantCulture)).ToString());
		P("ToLower", ((int)char.ToLower('A')).ToString() + " " + ((int)char.ToLower('z')).ToString() + " " + ((int)char.ToLower('\u00C4')).ToString() + " " + ((int)char.ToLower('\u0178')).ToString() + " " + ((int)char.ToLower('\u00D7')).ToString() + " " + ((int)char.ToLower('A', CultureInfo.InvariantCulture)).ToString());
		P("white space", char.IsWhiteSpace('\u2003').ToString() + " " + char.IsWhiteSpace('\u200B').ToString() + " " + char.IsWhiteSpace('\u00A0').ToString() + " " + char.IsWhiteSpace('\u0085').ToString() + " " + char.IsWhiteSpace('\u3000').ToString() + " " + char.IsWhiteSpace('\u2028').ToString() + " " + char.IsWhiteSpace('x').ToString());
		P("surrogates", char.IsSurrogate('\uD800').ToString() + " " + char.IsHighSurrogate('\uD800').ToString() + " " + char.IsLowSurrogate('\uD800').ToString() + " " + char.IsLowSurrogate('\uDC00').ToString() + " " + char.IsSurrogatePair('\uD83D', '\uDE00').ToString() + " " + char.IsSurrogatePair('\uDE00', '\uD83D').ToString() + " " + char.IsSurrogate("a\uD83D\uDE00", 1).ToString() + " " + char.IsSurrogatePair("a\uD83D\uDE00", 1).ToString() + " " + char.IsHighSurrogate("a\uD83D\uDE00", 2).ToString() + " " + char.IsLowSurrogate("a\uD83D\uDE00", 2).ToString());
		P("UTF-32", char.ConvertToUtf32('\uD83D', '\uDE00').ToString() + " " + char.ConvertToUtf32("a\uD83D\uDE00", 1).ToString() + " " + char.ConvertToUtf32("a\uD83D\uDE00", 0).ToString() + " " + Codes(char.ConvertFromUtf32(128512)) + " " + Codes(char.ConvertFromUtf32(65)) + " " + Codes(char.ConvertFromUtf32(0x10FFFF)) + " " + Try(() => char.ConvertFromUtf32(0xD800)) + " " + Try(() => char.ConvertFromUtf32(0x110000)) + " " + Try(() => char.ConvertToUtf32('a', 'b').ToString()) + " " + Try(() => char.ConvertToUtf32("\uD83D", 0).ToString()));
		P("text", 'x'.ToString() + " " + char.ToString('y') + " " + 'z'.ToString(CultureInfo.InvariantCulture) + " " + ((int)char.MaxValue).ToString() + " " + ((int)char.MinValue).ToString());
		P("compare", 'a'.CompareTo('c').ToString() + " " + 'c'.CompareTo('a').ToString() + " " + 'a'.Equals('a').ToString() + " " + 'a'.Equals((object)'b').ToString() + " " + 'a'.Equals((object)97).ToString() + " " + 'a'.CompareTo((object)'a').ToString() + " " + 'a'.GetHashCode().ToString());
		P("between", char.IsBetween('m', 'a', 'z').ToString() + " " + char.IsBetween('M', 'a', 'z').ToString() + " " + char.IsBetween('a', 'a', 'a').ToString());
		P("numeric value", char.GetNumericValue('7').ToString() + " " + char.GetNumericValue('x').ToString() + " " + char.GetNumericValue('\u00BD').ToString() + " " + char.GetNumericValue("a5", 1).ToString());
		P("with index", char.IsDigit("a1", 1).ToString() + " " + char.IsLetter("a1", 0).ToString() + " " + char.IsWhiteSpace("a ", 1).ToString() + " " + char.IsUpper("aB", 1).ToString() + " " + char.IsLower("aB", 1).ToString() + " " + char.IsPunctuation("a!", 1).ToString() + " " + char.IsLetterOrDigit("a!", 1).ToString() + " " + char.IsControl("a\n", 1).ToString() + " " + char.IsNumber("a\u00B2", 1).ToString() + " " + char.IsSymbol("a+", 1).ToString() + " " + char.IsSeparator("a ", 1).ToString() + " " + Try(() => char.IsDigit("a", 1).ToString()) + " " + Try(() => char.IsDigit(null!, 0).ToString()));
		P("categories", ((int)char.GetUnicodeCategory('A')).ToString() + " " + ((int)char.GetUnicodeCategory('a')).ToString() + " " + ((int)char.GetUnicodeCategory('1')).ToString() + " " + ((int)char.GetUnicodeCategory(' ')).ToString() + " " + ((int)char.GetUnicodeCategory('\n')).ToString() + " " + ((int)char.GetUnicodeCategory('$')).ToString() + " " + ((int)char.GetUnicodeCategory('_')).ToString() + " " + ((int)char.GetUnicodeCategory('\u00AB')).ToString() + " " + ((int)char.GetUnicodeCategory("a-", 1)).ToString());
	}

	// Several methods and not one: a method of that length becomes one C function, and the compiler of Firefox
	// for asm.js takes more memory the larger a function is (DOCS.md, "asm.js").
	private static void Strings()
	{
		Section("strings");

		string text = "Hello, World";
		string? nothing = null;

		StringConstructors();
		StringBasics(text, nothing);
		StringCompare(nothing);
		StringSearching(text);
		StringParts(text);
		StringCopies(text);
		StringSpans(text, nothing);
		StringEnumeration();
		StringSplit();
		StringJoin(nothing);
	}

	private static unsafe void StringConstructors()
	{
		// constructors
		char[] letters = { 'a', 'b', 'c', 'd', 'e' };
		P("ctor", new string('x', 3) + " " + new string(letters) + " " + new string(letters, 1, 3) + " " + new string(letters.AsSpan(2)) + " [" + new string('x', 0) + "] [" + new string((char[]?)null) + "] " + Try(() => new string('x', -1)) + " " + Try(() => new string(letters, 3, 5)));
		fixed (char* pointer = letters)
		{
			P("ctor pointer", new string(pointer, 1, 2) + " " + new string(pointer, 0, 0).Length.ToString());
		}
		char[] terminated = { 'h', 'i', '\0', 'x' };
		byte[] bytes = { (byte)'o', (byte)'k', (byte)'!', 0, (byte)'x' };
		fixed (char* pointer = terminated)
		fixed (byte* bytePointer = bytes)
		{
			P("ctor terminated", new string(pointer) + " " + new string((sbyte*)bytePointer) + " " + new string((sbyte*)bytePointer, 1, 2));
		}
	}

	private static void StringBasics(string text, string? nothing)
	{
		// basics
		P("length", text.Length.ToString() + " " + string.Empty.Length.ToString() + " " + "".Length.ToString());
		P("indexer", text[0].ToString() + text[text.Length - 1].ToString() + " " + Try(() => text[text.Length].ToString()) + " " + Try(() => text[-1].ToString()));
		P("null or empty", string.IsNullOrEmpty(nothing).ToString() + " " + string.IsNullOrEmpty("").ToString() + " " + string.IsNullOrEmpty(" ").ToString() + " " + string.IsNullOrWhiteSpace(nothing).ToString() + " " + string.IsNullOrWhiteSpace(" \t\r\n\u00A0\u2003").ToString() + " " + string.IsNullOrWhiteSpace(" x ").ToString());
		P("equality", (text == "Hello, " + "World".ToString()).ToString() + " " + (text != "hello, world").ToString() + " " + text.Equals("Hello, World").ToString() + " " + text.Equals((object)"Hello, World").ToString() + " " + text.Equals((object)5).ToString() + " " + text.Equals(nothing).ToString() + " " + string.Equals(nothing, nothing).ToString() + " " + string.Equals(nothing, "").ToString() + " " + string.Equals("a", "a").ToString());
		P("equality comparison", text.Equals("HELLO, WORLD", StringComparison.OrdinalIgnoreCase).ToString() + " " + text.Equals("HELLO, WORLD", StringComparison.Ordinal).ToString() + " " + string.Equals("abc", "ABC", StringComparison.InvariantCultureIgnoreCase).ToString() + " " + string.Equals("abc", "ABC", StringComparison.CurrentCulture).ToString() + " " + string.Equals("\u00E4", "\u00C4", StringComparison.OrdinalIgnoreCase).ToString() + " " + string.Equals(nothing, "a", StringComparison.OrdinalIgnoreCase).ToString() + " " + Try(() => "a".Equals("a", (StringComparison)99).ToString()));
	}

	private static void StringCompare(string? nothing)
	{
		// comparison: only the sign is defined
		P("Compare", Sign(string.Compare("a", "b")).ToString() + " " + Sign(string.Compare("b", "a")).ToString() + " " + Sign(string.Compare("a", "a")).ToString() + " " + Sign(string.Compare("a", "B")).ToString() + " " + Sign(string.Compare("a", "B", true)).ToString() + " " + Sign(string.Compare("a", "B", StringComparison.OrdinalIgnoreCase)).ToString() + " " + Sign(string.Compare("_", "a", StringComparison.OrdinalIgnoreCase)).ToString() + " " + Sign(string.Compare("_", "a", StringComparison.Ordinal)).ToString() + " " + Sign(string.Compare(nothing, "a")).ToString() + " " + Sign(string.Compare("a", nothing)).ToString() + " " + Sign(string.Compare(nothing, nothing)).ToString() + " " + Sign(string.Compare("abc", "ab")).ToString() + " " + Sign(string.Compare("", "a")).ToString());
		P("Compare ranges", Sign(string.Compare("xxabc", 2, "yyabd", 2, 2)).ToString() + " " + Sign(string.Compare("xxabc", 2, "yyabd", 2, 3)).ToString() + " " + Sign(string.Compare("xxABC", 2, "yyabc", 2, 3, true)).ToString() + " " + Sign(string.Compare("xxABC", 2, "yyabc", 2, 3, StringComparison.Ordinal)).ToString() + " " + Sign(string.Compare("abc", 1, "abc", 1, 10)).ToString() + " " + Sign(string.Compare("a", "A", false, CultureInfo.InvariantCulture)).ToString() + " " + Sign(string.Compare("a", "A", true, CultureInfo.InvariantCulture)).ToString());
		P("CompareOrdinal", Sign(string.CompareOrdinal("a", "b")).ToString() + " " + Sign(string.CompareOrdinal("a", "B")).ToString() + " " + Sign(string.CompareOrdinal("abc", "abc")).ToString() + " " + Sign(string.CompareOrdinal(nothing, "a")).ToString() + " " + Sign(string.CompareOrdinal("xab", 1, "yac", 1, 1)).ToString() + " " + Sign(string.CompareOrdinal("xab", 1, "yac", 1, 2)).ToString() + " " + Sign(string.CompareOrdinal("abc", "abcd")).ToString());
		P("CompareTo", Sign("b".CompareTo("a")).ToString() + " " + Sign("a".CompareTo("b")).ToString() + " " + Sign("a".CompareTo("a")).ToString() + " " + Sign("a".CompareTo(nothing)).ToString() + " " + Sign("a".CompareTo((object)"b")).ToString() + " " + Try(() => "a".CompareTo((object)5).ToString()));
		IComparable<string> comparable = "b";
		IEquatable<string> equatable = "b";
		P("interfaces", Sign(comparable.CompareTo("a")).ToString() + " " + equatable.Equals("b").ToString() + " " + ("abc".GetHashCode() == ("ab" + "c".ToString()).GetHashCode()).ToString() + " " + ("abc".GetHashCode(StringComparison.OrdinalIgnoreCase) == "ABC".GetHashCode(StringComparison.OrdinalIgnoreCase)).ToString() + " " + (string.GetHashCode("abc".AsSpan()) == string.GetHashCode("xabc".AsSpan(1))).ToString());
	}

	private static void StringSearching(string text)
	{
		// searching
		P("Contains", text.Contains("World").ToString() + " " + text.Contains("world").ToString() + " " + text.Contains("world", StringComparison.OrdinalIgnoreCase).ToString() + " " + text.Contains('W').ToString() + " " + text.Contains('w').ToString() + " " + text.Contains('w', StringComparison.OrdinalIgnoreCase).ToString() + " " + text.Contains("").ToString() + " " + Try(() => text.Contains((string)null!).ToString()));
		P("StartsWith", text.StartsWith("Hello").ToString() + " " + text.StartsWith("hello").ToString() + " " + text.StartsWith("hello", StringComparison.OrdinalIgnoreCase).ToString() + " " + text.StartsWith("hello", true, CultureInfo.InvariantCulture).ToString() + " " + text.StartsWith('H').ToString() + " " + text.StartsWith('h').ToString() + " " + text.StartsWith("").ToString() + " " + "".StartsWith('a').ToString() + " " + text.StartsWith(text + "!").ToString() + " " + Try(() => text.StartsWith((string)null!).ToString()));
		P("EndsWith", text.EndsWith("World").ToString() + " " + text.EndsWith("world").ToString() + " " + text.EndsWith("WORLD", StringComparison.OrdinalIgnoreCase).ToString() + " " + text.EndsWith("WORLD", true, null).ToString() + " " + text.EndsWith('d').ToString() + " " + text.EndsWith('D').ToString() + " " + text.EndsWith("").ToString() + " " + "".EndsWith('a').ToString() + " " + text.EndsWith("!" + text).ToString());
		P("IndexOf char", text.IndexOf('o').ToString() + " " + text.IndexOf('o', 5).ToString() + " " + text.IndexOf('o', 5, 3).ToString() + " " + text.IndexOf('o', 5, 4).ToString() + " " + text.IndexOf('z').ToString() + " " + text.IndexOf('O', StringComparison.OrdinalIgnoreCase).ToString() + " " + text.IndexOf('o', text.Length).ToString() + " " + Try(() => text.IndexOf('o', text.Length + 1).ToString()) + " " + Try(() => text.IndexOf('o', -1).ToString()));
		P("IndexOf string", text.IndexOf("lo").ToString() + " " + text.IndexOf("l", 4).ToString() + " " + text.IndexOf("l", 4, 6).ToString() + " " + text.IndexOf("l", 4, 7).ToString() + " " + text.IndexOf("WORLD").ToString() + " " + text.IndexOf("WORLD", StringComparison.OrdinalIgnoreCase).ToString() + " " + text.IndexOf("o", 5, StringComparison.Ordinal).ToString() + " " + text.IndexOf("O", 5, 5, StringComparison.OrdinalIgnoreCase).ToString() + " " + text.IndexOf("").ToString() + " " + text.IndexOf("", 5).ToString() + " " + text.IndexOf("", text.Length).ToString() + " " + "".IndexOf("").ToString() + " " + "".IndexOf("a").ToString() + " " + Try(() => text.IndexOf((string)null!).ToString()) + " " + Try(() => text.IndexOf("a", 99).ToString()));
		P("LastIndexOf char", text.LastIndexOf('o').ToString() + " " + text.LastIndexOf('o', 7).ToString() + " " + text.LastIndexOf('o', 7, 3).ToString() + " " + text.LastIndexOf('o', 7, 4).ToString() + " " + text.LastIndexOf('z').ToString() + " " + "".LastIndexOf('a').ToString() + " " + text.LastIndexOf('H', 0).ToString());
		P("LastIndexOf string", text.LastIndexOf("o").ToString() + " " + text.LastIndexOf("l", 8).ToString() + " " + text.LastIndexOf("l", 8, 5).ToString() + " " + text.LastIndexOf("l", 8, 6).ToString() + " " + text.LastIndexOf("WORLD").ToString() + " " + text.LastIndexOf("WORLD", StringComparison.OrdinalIgnoreCase).ToString() + " " + text.LastIndexOf("L", 8, StringComparison.OrdinalIgnoreCase).ToString() + " " + text.LastIndexOf("L", 8, 6, StringComparison.OrdinalIgnoreCase).ToString() + " " + text.LastIndexOf("").ToString() + " " + text.LastIndexOf("", 3).ToString() + " " + "".LastIndexOf("").ToString() + " " + "".LastIndexOf("a").ToString() + " " + "abcabc".LastIndexOf("abc").ToString() + " " + "abcabc".LastIndexOf("abc", 4).ToString() + " " + "abcabc".LastIndexOf("abc", 5).ToString() + " " + "abcabc".LastIndexOf("abc", 2).ToString() + " " + "abcabc".LastIndexOf("abc", 1).ToString());
		P("IndexOfAny", text.IndexOfAny(new char[] { 'x', 'o', 'W' }).ToString() + " " + text.IndexOfAny(new char[] { 'x', 'o', 'W' }, 5).ToString() + " " + text.IndexOfAny(new char[] { 'x', 'o', 'W' }, 5, 2).ToString() + " " + text.IndexOfAny(new char[] { 'x', 'y' }).ToString() + " " + text.IndexOfAny(new char[0]).ToString() + " " + text.LastIndexOfAny(new char[] { 'x', 'o', 'W' }).ToString() + " " + text.LastIndexOfAny(new char[] { 'x', 'o', 'W' }, 7).ToString() + " " + text.LastIndexOfAny(new char[] { 'x', 'o', 'W' }, 7, 3).ToString() + " " + text.LastIndexOfAny(new char[] { 'x', 'y' }).ToString() + " " + Try(() => text.IndexOfAny(null!).ToString()));
	}

	private static void StringParts(string text)
	{
		// parts
		P("Substring", text.Substring(7) + " " + text.Substring(0, 5) + " [" + text.Substring(text.Length) + "] [" + text.Substring(3, 0) + "] " + Try(() => text.Substring(13)) + " " + Try(() => text.Substring(-1)) + " " + Try(() => text.Substring(10, 5)) + " " + Try(() => text.Substring(0, -1)) + " " + object.ReferenceEquals(text.Substring(0), text).ToString());
		P("Remove", text.Remove(5) + " " + text.Remove(5, 2) + " [" + text.Remove(0) + "] " + text.Remove(0, 0) + " " + Try(() => text.Remove(13)) + " " + Try(() => text.Remove(10, 5)) + " " + Try(() => text.Remove(-1)));
		P("Insert", text.Insert(5, "!!") + " " + text.Insert(0, "> ") + " " + text.Insert(text.Length, " <") + " " + text.Insert(3, "") + " " + Try(() => text.Insert(13, "x")) + " " + Try(() => text.Insert(0, null!)));
		P("Replace char", text.Replace('l', 'L') + " " + text.Replace('z', 'Z') + " " + "".Replace('a', 'b').Length.ToString());
		P("Replace string", text.Replace("l", "LL") + " " + text.Replace("Hello", "Bye") + " " + text.Replace("l", "") + " " + text.Replace("l", null) + " " + text.Replace("xyz", "!") + " " + "aaaa".Replace("aa", "a") + " " + "aaa".Replace("a", "aa") + " " + text.Replace("WORLD", "there", StringComparison.OrdinalIgnoreCase) + " " + text.Replace("WORLD", "there", StringComparison.Ordinal) + " " + text.Replace("O", "0", true, CultureInfo.InvariantCulture) + " " + Try(() => text.Replace("", "x")) + " " + Try(() => text.Replace(null!, "x")));
		P("Pad", "[" + "ab".PadLeft(5) + "] [" + "ab".PadRight(5) + "] [" + "ab".PadLeft(5, '*') + "] [" + "ab".PadRight(5, '*') + "] [" + "abcdef".PadLeft(3) + "] [" + "abcdef".PadRight(3) + "] [" + "".PadLeft(2, '0') + "] " + Try(() => "a".PadLeft(-1)));
		P("Trim", "[" + "  x y  ".Trim() + "] [" + "  x y  ".TrimStart() + "] [" + "  x y  ".TrimEnd() + "] [" + "\t\r\n x \u00A0\u2003".Trim() + "] [" + "   ".Trim() + "] [" + "".Trim() + "] [" + "xxhixx".Trim('x') + "] [" + "xxhixx".TrimStart('x') + "] [" + "xxhixx".TrimEnd('x') + "] [" + "abhiba".Trim('a', 'b') + "] [" + "abhiba".TrimStart('a', 'b') + "] [" + "abhiba".TrimEnd(new char[] { 'a', 'b' }) + "] [" + " hi ".Trim((char[]?)null) + "] [" + " hi ".Trim(new char[0]) + "] [" + "xxx".Trim('x') + "]");
		P("case", text.ToUpper() + " " + text.ToLower() + " " + text.ToUpperInvariant() + " " + text.ToLowerInvariant() + " " + text.ToUpper(CultureInfo.InvariantCulture) + " " + text.ToLower(CultureInfo.InvariantCulture) + " " + Codes("stra\u00DFe \u00FF\u00B5\u00E9".ToUpperInvariant()) + " " + Codes("\u00C9\u00D7\u0178 I".ToLowerInvariant()) + " " + object.ReferenceEquals("abc".ToLower(), "abc".ToLower()).ToString());
		P("chars", new string(text.ToCharArray()) + " " + new string(text.ToCharArray(7, 5)) + " " + text.ToCharArray(3, 0).Length.ToString() + " " + Try(() => new string(text.ToCharArray(10, 5))));
	}

	private static void StringCopies(string text)
	{
		char[] target = new char[8];
		for (int i = 0; i < target.Length; ++i) target[i] = '.';
		text.CopyTo(7, target, 2, 5);
		P("CopyTo", new string(target) + " " + Try(() => { text.CopyTo(0, target, 5, 5); return "copied"; }) + " " + Try(() => { text.CopyTo(0, null!, 0, 1); return "copied"; }));
		Span<char> destination = new char[12];
		text.CopyTo(destination);
		bool copied = text.TryCopyTo(destination.Slice(0, 5));
		P("CopyTo span", new string(destination) + " " + copied.ToString() + " " + text.TryCopyTo(destination).ToString());
	}

	private static void StringSpans(string text, string? nothing)
	{
		// spans
		ReadOnlySpan<char> span = text.AsSpan(7, 5);
		ReadOnlySpan<char> implicitSpan = text;
		P("AsSpan", new string(span) + " " + span.Length.ToString() + " " + text.AsSpan().Length.ToString() + " " + new string(text.AsSpan(7)) + " " + implicitSpan.Length.ToString() + " " + nothing.AsSpan().Length.ToString() + " " + implicitSpan[4].ToString());
	}

	private static void StringEnumeration()
	{
		// enumeration
		StringBuilder builder = new StringBuilder();
		foreach (char c in "abc") builder.Append(c).Append('.');
		IEnumerable<char> enumerable = "xyz";
		foreach (char c in enumerable) builder.Append(c).Append(',');
		CharEnumerator enumerator = "pq".GetEnumerator();
		while (enumerator.MoveNext()) builder.Append(enumerator.Current).Append(';');
		enumerator.Reset();
		builder.Append(enumerator.MoveNext() ? enumerator.Current : '?');
		P("enumeration", builder.ToString());
	}

	private static void StringSplit()
	{
		// Split
		P("Split char", Show("a,b,,c".Split(',')) + " " + Show("a,b,,c".Split(',', StringSplitOptions.RemoveEmptyEntries)) + " " + Show("a,b,,c".Split(',', 2)) + " " + Show("a,b,,c".Split(',', 3, StringSplitOptions.RemoveEmptyEntries)) + " " + Show("".Split(',')) + " " + Show("".Split(',', StringSplitOptions.RemoveEmptyEntries)) + " " + Show(",".Split(',')) + " " + Show("abc".Split(',')));
		P("Split chars", Show("a,b;c d".Split(',', ';')) + " " + Show("a,b;c d".Split(new char[] { ',', ';', ' ' }, 3)) + " " + Show("a,,b;;c".Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)) + " " + Show("a,,b;;c".Split(new char[] { ',', ';' }, 2, StringSplitOptions.RemoveEmptyEntries)) + " " + Show(" a  b\tc\nd ".Split((char[]?)null)) + " " + Show(" a  b\tc\nd ".Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) + " " + Show(" a  b ".Split(new char[0])) + " " + Show("a b".Split()));
		P("Split string", Show("a, b, c".Split(", ")) + " " + Show("a, b, c".Split(", ", 2)) + " " + Show("a--b----c".Split("--", StringSplitOptions.RemoveEmptyEntries)) + " " + Show("abc".Split("")) + " " + Show("abc".Split((string?)null)) + " " + Show("aXXbXc".Split(new string[] { "XX", "X" }, StringSplitOptions.None)) + " " + Show("aXXbXc".Split(new string[] { "X", "XX" }, StringSplitOptions.None)) + " " + Show("a1b22c".Split(new string[] { "1", "22", "" }, 2, StringSplitOptions.None)) + " " + Show(" a b ".Split((string[]?)null, StringSplitOptions.RemoveEmptyEntries)) + " " + Show("aaa".Split("a")) + " " + Show("abab".Split("ab", 10, StringSplitOptions.None)));
		P("Split options", Show(" a , b ,, c ".Split(',', StringSplitOptions.TrimEntries)) + " " + Show(" a , b , , c ".Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) + " " + Show(" a , b , , c ".Split(',', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) + " " + Show(" a , b , , c ".Split(',', 3, StringSplitOptions.TrimEntries)) + " " + Show("  ".Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) + " " + Show(" x ".Split(',', 1, StringSplitOptions.TrimEntries)) + " " + Show("a,b".Split(',', 0)) + " " + Show("a,b".Split(',', 1)) + " " + Try(() => Show("a,b".Split(',', -1))) + " " + Show("a,,b,,c".Split(',', 2, StringSplitOptions.RemoveEmptyEntries)) + " " + Show(",,a,,".Split(',', 2, StringSplitOptions.RemoveEmptyEntries)));
	}

	private static void StringJoin(string? nothing)
	{
		// Join and Concat
		List<string> names = new List<string>();
		names.Add("x");
		names.Add("y");
		names.Add("z");
		List<int> numbers = new List<int>();
		numbers.Add(1);
		numbers.Add(22);
		numbers.Add(333);
		P("Join", string.Join(", ", new string[] { "a", "b", "c" }) + " | " + string.Join(',', new string[] { "a", "b" }) + " | " + string.Join(", ", "a", null, "c") + " | " + string.Join("-", new string[] { "a", "b", "c", "d" }, 1, 2) + " | " + string.Join('-', new string[] { "a", "b", "c", "d" }, 2, 2) + " | " + string.Join(", ", new object[] { 1, "x", 2.5, 'c', true }) + " | " + string.Join(';', new object[] { 1, 2L }) + " | " + string.Join("+", names) + " | " + string.Join('+', names) + " | " + string.Join(", ", numbers) + " | " + string.Join('/', numbers) + " | [" + string.Join(", ", new string[0]) + "] | " + string.Join(null, new string[] { "a", "b" }) + " | " + string.Join(", ", new string[] { "only" }) + " | " + Try(() => string.Join(", ", (string[])null!)) + " | " + Try(() => string.Join(", ", new string[] { "a" }, 0, 2)));
		P("Concat", string.Concat("a", "b") + " " + string.Concat("a", "b", "c") + " " + string.Concat("a", "b", "c", "d") + " " + string.Concat("a", "b", "c", "d", "e") + " " + string.Concat(new string[] { "x", null!, "z" }) + " " + string.Concat(nothing, "b") + " [" + string.Concat(nothing, nothing) + "] " + string.Concat((object)1) + " " + string.Concat((object)1, "x") + " " + string.Concat(1, "x", 2.5) + " " + string.Concat(new object[] { 1, 'c', "s", true, 2L }) + " " + string.Concat(names) + " " + string.Concat(numbers) + " " + string.Concat("ab".AsSpan(), "cd".AsSpan()) + " " + string.Concat("ab".AsSpan(), "cd".AsSpan(1), "ef".AsSpan(0, 1)) + " " + string.Concat("a".AsSpan(), "b".AsSpan(), "c".AsSpan(), "d".AsSpan()) + " " + ("a" + 1 + 'c' + 2.5 + true + nothing + 7L));

		int count = 3;
		string joined = "n=" + count + ", half=" + count / 2.0 + ", char=" + (char)('a' + count) + ", flag=" + (count > 2);
		P("operator +", joined);
		P("misc", "abc".ToString() + " " + "abc".ToString(CultureInfo.InvariantCulture) + " " + ((string)"abc".Clone()) + " " + object.ReferenceEquals(string.Empty, "").ToString());
	}

	private static void Comparers()
	{
		Section("StringComparer");

		P("Ordinal", Sign(StringComparer.Ordinal.Compare("a", "B")).ToString() + " " + Sign(StringComparer.Ordinal.Compare("a", "a")).ToString() + " " + Sign(StringComparer.Ordinal.Compare(null, "a")).ToString() + " " + Sign(StringComparer.Ordinal.Compare("a", null)).ToString() + " " + StringComparer.Ordinal.Equals("a", "A").ToString() + " " + StringComparer.Ordinal.Equals("a", "a").ToString() + " " + StringComparer.Ordinal.Equals(null, null).ToString() + " " + StringComparer.Ordinal.Equals("a", null).ToString());
		P("OrdinalIgnoreCase", Sign(StringComparer.OrdinalIgnoreCase.Compare("a", "B")).ToString() + " " + Sign(StringComparer.OrdinalIgnoreCase.Compare("A", "a")).ToString() + " " + StringComparer.OrdinalIgnoreCase.Equals("abc", "ABC").ToString() + " " + StringComparer.OrdinalIgnoreCase.Equals("abc", "abd").ToString() + " " + (StringComparer.OrdinalIgnoreCase.GetHashCode("abc") == StringComparer.OrdinalIgnoreCase.GetHashCode("ABC")).ToString() + " " + (StringComparer.Ordinal.GetHashCode("abc") == StringComparer.Ordinal.GetHashCode("ab" + "c".ToString())).ToString() + " " + Try(() => StringComparer.Ordinal.GetHashCode((string)null!).ToString()));
		P("culture", Sign(StringComparer.InvariantCulture.Compare("a", "b")).ToString() + " " + StringComparer.InvariantCultureIgnoreCase.Equals("abc", "ABC").ToString() + " " + StringComparer.CurrentCulture.Equals("abc", "ABC").ToString() + " " + StringComparer.CurrentCultureIgnoreCase.Equals("abc", "ABC").ToString() + " " + StringComparer.Create(CultureInfo.InvariantCulture, true).Equals("x", "X").ToString() + " " + StringComparer.Create(CultureInfo.InvariantCulture, false).Equals("x", "X").ToString());
		P("FromComparison", StringComparer.FromComparison(StringComparison.OrdinalIgnoreCase).Equals("q", "Q").ToString() + " " + StringComparer.FromComparison(StringComparison.Ordinal).Equals("q", "Q").ToString() + " " + object.ReferenceEquals(StringComparer.FromComparison(StringComparison.Ordinal), StringComparer.Ordinal).ToString() + " " + object.ReferenceEquals(StringComparer.Ordinal, StringComparer.Ordinal).ToString() + " " + Try(() => StringComparer.FromComparison((StringComparison)42).ToString()));
		P("objects", Sign(StringComparer.Ordinal.Compare((object)"a", (object)"b")).ToString() + " " + StringComparer.Ordinal.Equals((object)"a", (object)"a").ToString() + " " + StringComparer.OrdinalIgnoreCase.Equals((object)"a", (object)"A").ToString() + " " + StringComparer.Ordinal.Equals((object)1, (object)1).ToString() + " " + (StringComparer.OrdinalIgnoreCase.GetHashCode((object)"a") == StringComparer.OrdinalIgnoreCase.GetHashCode((object)"A")).ToString());

		// through the interfaces, the way collections use them
		IComparer<string> comparer = StringComparer.OrdinalIgnoreCase;
		IEqualityComparer<string> equality = StringComparer.OrdinalIgnoreCase;
		string[] words = { "pear", "Apple", "fig", "apple", "Banana", "cherry", "FIG" };
		for (int i = 1; i < words.Length; ++i)
		{
			string word = words[i];
			int j = i - 1;
			while (j >= 0 && comparer.Compare(words[j], word) > 0)
			{
				words[j + 1] = words[j];
				--j;
			}
			words[j + 1] = word;
		}

		int distinct = 0;
		for (int i = 0; i < words.Length; ++i)
		{
			bool seen = false;
			for (int j = 0; j < i; ++j)
			{
				if (equality.Equals(words[i], words[j]) && equality.GetHashCode(words[i]) == equality.GetHashCode(words[j])) seen = true;
			}
			if (!seen) ++distinct;
		}
		P("sorted", string.Join(" ", words) + " " + distinct.ToString());

		comparer = StringComparer.Ordinal;
		for (int i = 1; i < words.Length; ++i)
		{
			string word = words[i];
			int j = i - 1;
			while (j >= 0 && comparer.Compare(words[j], word) > 0)
			{
				words[j + 1] = words[j];
				--j;
			}
			words[j + 1] = word;
		}
		P("sorted ordinal", string.Join(" ", words));
	}
}
