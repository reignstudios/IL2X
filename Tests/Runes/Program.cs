using System;
using System.Buffers;
using System.Globalization;
using System.Text;

// System.Text.Rune: a Unicode scalar value, which is one or two chars of a string and one to four bytes of
// UTF-8. Creating one, reading it from a string, from UTF-16 and from UTF-8 (also from text that is not valid),
// writing it, comparing, and walking the Runes of a string and of a span.
//
// Classification and case mapping are checked for ASCII and Latin-1 only: IL2X has no Unicode tables.
// Everything is printed as numbers, so the output does not depend on the encoding of the console.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal static class Program
{
	private static string Hex(Rune rune) => "U+" + rune.Value.ToString("X4");

	private static string Chars(string text)
	{
		var builder = new StringBuilder();
		for (int i = 0; i < text.Length; i++)
		{
			if (i > 0) builder.Append(' ');
			builder.Append(((int)text[i]).ToString("X4"));
		}
		return builder.ToString();
	}

	private static string Bytes(ReadOnlySpan<byte> bytes)
	{
		var builder = new StringBuilder();
		for (int i = 0; i < bytes.Length; i++)
		{
			if (i > 0) builder.Append(' ');
			builder.Append(bytes[i].ToString("X2"));
		}
		return builder.ToString();
	}

	private static void Creating()
	{
		Console.WriteLine("-- creating");

		var letter = new Rune('a');
		var euro = new Rune(0x20AC);
		var face = new Rune('\uD83D', '\uDE00');
		var last = new Rune(0x10FFFFu);
		Console.WriteLine(Hex(letter) + " " + Hex(euro) + " " + Hex(face) + " " + Hex(last) + " " + Hex(default(Rune)) + " " + Hex(Rune.ReplacementChar));
		Console.WriteLine(Hex((Rune)'z') + " " + Hex((Rune)0x1F600) + " " + Hex((Rune)0xE9u));

		foreach (Rune rune in new[] { letter, new Rune(0xE9), euro, face, last })
		{
			Console.WriteLine(Hex(rune) + ": ascii " + rune.IsAscii + ", bmp " + rune.IsBmp + ", plane " + rune.Plane +
				", chars " + rune.Utf16SequenceLength + ", bytes " + rune.Utf8SequenceLength + ", text " + Chars(rune.ToString()));
		}

		Console.WriteLine(Rune.IsValid(0x41) + " " + Rune.IsValid(0xD7FF) + " " + Rune.IsValid(0xD800) + " " + Rune.IsValid(0xDFFF) + " " +
			Rune.IsValid(0xE000) + " " + Rune.IsValid(0x10FFFF) + " " + Rune.IsValid(0x110000) + " " + Rune.IsValid(-1) + " " + Rune.IsValid(0xFFFFFFFFu));

		Console.WriteLine(Rune.TryCreate('x', out Rune created) + " " + Hex(created));
		Console.WriteLine(Rune.TryCreate('\uD83D', out created) + " " + Hex(created));
		Console.WriteLine(Rune.TryCreate('\uD83D', '\uDE01', out created) + " " + Hex(created));
		Console.WriteLine(Rune.TryCreate('\uDE01', '\uD83D', out created) + " " + Hex(created));
		Console.WriteLine(Rune.TryCreate(0x1F4A9, out created) + " " + Hex(created));
		Console.WriteLine(Rune.TryCreate(0xDC00, out created) + " " + Hex(created));
		Console.WriteLine(Rune.TryCreate(0x110000u, out created) + " " + Hex(created));

		Refused("surrogate char", () => new Rune('\uDC00'));
		Refused("low before high", () => new Rune('\uDC00', '\uD800'));
		Refused("high without low", () => new Rune('\uD800', 'a'));
		Refused("surrogate value", () => new Rune(0xD800));
		Refused("too large", () => new Rune(0x110000));
		Refused("negative", () => new Rune(-1));
	}

	private static void Refused(string what, Func<Rune> create)
	{
		try
		{
			Console.WriteLine(what + ": " + Hex(create()));
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine(what + ": ArgumentOutOfRangeException");
		}
	}

	private static void FromStrings()
	{
		Console.WriteLine("-- from a string");

		// a, e with acute, the euro sign, a face (two chars), a high surrogate alone, b, a low surrogate alone
		string text = "a\u00E9\u20AC\uD83D\uDE00\uD83Db\uDE00";

		for (int i = 0; i < text.Length; i++)
		{
			bool found = Rune.TryGetRuneAt(text, i, out Rune rune);
			Console.WriteLine(i + ": " + found + " " + Hex(rune));
		}

		Console.WriteLine(Hex(Rune.GetRuneAt(text, 0)) + " " + Hex(Rune.GetRuneAt(text, 3)));

		try
		{
			Rune.GetRuneAt(text, 4);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("second half: " + exception.GetType().Name + " " + exception.ParamName);
		}

		try
		{
			Rune.GetRuneAt(text, text.Length);
		}
		catch (ArgumentOutOfRangeException exception)
		{
			Console.WriteLine("past the end: " + exception.GetType().Name + " " + exception.ParamName);
		}

		try
		{
			Rune.TryGetRuneAt(null!, 0, out _);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("no string: " + exception.GetType().Name + " " + exception.ParamName);
		}

		var builder = new StringBuilder();
		int count = 0;
		foreach (Rune rune in text.EnumerateRunes())
		{
			builder.Append(' ').Append(Hex(rune));
			count++;
		}
		Console.WriteLine("string, " + count + ":" + builder);

		builder.Clear();
		count = 0;
		foreach (Rune rune in text.AsSpan(1, 5).EnumerateRunes())
		{
			builder.Append(' ').Append(Hex(rune));
			count++;
		}
		Console.WriteLine("span, " + count + ":" + builder);

		// through the interface, as LINQ would use it
		System.Collections.Generic.IEnumerable<Rune> runes = "x\uD83D\uDE00".EnumerateRunes();
		builder.Clear();
		foreach (Rune rune in runes) builder.Append(' ').Append(Hex(rune));
		Console.WriteLine("interface:" + builder);

		count = 0;
		foreach (Rune rune in "".EnumerateRunes()) count++;
		Console.WriteLine("empty: " + count);
	}

	private static void Utf16()
	{
		Console.WriteLine("-- UTF-16");

		string[] inputs = { "", "a", "\u20ACx", "\uD83D\uDE00x", "\uD83D", "\uD83Dx", "\uDE00", "\uDE00\uD83D", "x\uD83D\uDE00", "x\uD83D", "\uD83D\uD83D\uDE00" };
		foreach (string input in inputs)
		{
			OperationStatus first = Rune.DecodeFromUtf16(input, out Rune firstRune, out int firstConsumed);
			OperationStatus last = Rune.DecodeLastFromUtf16(input, out Rune lastRune, out int lastConsumed);
			Console.WriteLine("[" + Chars(input) + "] first " + first + " " + Hex(firstRune) + " " + firstConsumed +
				", last " + last + " " + Hex(lastRune) + " " + lastConsumed);
		}

		Span<char> two = stackalloc char[2];
		Span<char> one = stackalloc char[1];
		var face = new Rune(0x1F600);
		var euro = new Rune(0x20AC);

		int written = face.EncodeToUtf16(two);
		Console.WriteLine(written + ": " + Chars(new string(two.Slice(0, written))));
		written = euro.EncodeToUtf16(two);
		Console.WriteLine(written + ": " + Chars(new string(two.Slice(0, written))));
		Console.WriteLine(euro.TryEncodeToUtf16(one, out written) + " " + written + " " + ((int)one[0]).ToString("X4"));
		Console.WriteLine(face.TryEncodeToUtf16(one, out written) + " " + written);
		Console.WriteLine(euro.TryEncodeToUtf16(Span<char>.Empty, out written) + " " + written);

		try
		{
			face.EncodeToUtf16(one);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("too short: " + exception.GetType().Name + " " + exception.ParamName);
		}

		ISpanFormattable formattable = face;
		Console.WriteLine(formattable.TryFormat(two, out written, default, null) + " " + written + " " + Chars(formattable.ToString(null, null)));
	}

	private static void Utf8()
	{
		Console.WriteLine("-- UTF-8");

		Span<byte> buffer = stackalloc byte[4];
		foreach (int value in new[] { 0x24, 0x7F, 0x80, 0xE9, 0x7FF, 0x800, 0x20AC, 0xD7FF, 0xE000, 0xFFFF, 0x10000, 0x1F600, 0x10FFFF })
		{
			var rune = new Rune(value);
			int written = rune.EncodeToUtf8(buffer);
			OperationStatus status = Rune.DecodeFromUtf8(buffer.Slice(0, written), out Rune back, out int consumed);
			OperationStatus lastStatus = Rune.DecodeLastFromUtf8(buffer.Slice(0, written), out Rune lastBack, out int lastConsumed);
			Console.WriteLine(Hex(rune) + ": " + Bytes(buffer.Slice(0, written)) + " -> " + status + " " + Hex(back) + " " + consumed +
				", " + lastStatus + " " + Hex(lastBack) + " " + lastConsumed);
		}

		Console.WriteLine(new Rune(0x20AC).TryEncodeToUtf8(buffer.Slice(0, 2), out int none) + " " + none);
		try
		{
			new Rune(0x1F600).EncodeToUtf8(buffer.Slice(0, 3));
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("too short: " + exception.GetType().Name + " " + exception.ParamName);
		}

		// text that is not valid or ends too early
		byte[][] inputs =
		{
			new byte[0],
			new byte[] { 0x80 },                    // a continuation byte alone
			new byte[] { 0xC0, 0x80 },              // an overlong form
			new byte[] { 0xC1, 0xBF },
			new byte[] { 0xC3 },                    // the first of two
			new byte[] { 0xC3, 0x41 },
			new byte[] { 0xE2, 0x82 },              // two of three
			new byte[] { 0xE2, 0x82, 0x41 },
			new byte[] { 0xE0, 0x80, 0x80 },        // an overlong form
			new byte[] { 0xED, 0xA0, 0x80 },        // a surrogate
			new byte[] { 0xED, 0x9F, 0xBF },
			new byte[] { 0xF0, 0x9F, 0x98 },        // three of four
			new byte[] { 0xF0, 0x9F, 0x98, 0x41 },
			new byte[] { 0xF0, 0x80, 0x80, 0x80 },  // an overlong form
			new byte[] { 0xF4, 0x90, 0x80, 0x80 },  // more than U+10FFFF
			new byte[] { 0xF5, 0x80, 0x80, 0x80 },
			new byte[] { 0xFF },
			new byte[] { 0x41, 0xE2, 0x82, 0xAC },  // a letter and the euro sign
			new byte[] { 0xE2, 0x82, 0xAC, 0x41 },
			new byte[] { 0x80, 0x80, 0x80, 0x80, 0x80 },
			new byte[] { 0x41, 0x80 },
			new byte[] { 0xE2, 0x82, 0xAC, 0x80 },
			new byte[] { 0xF0, 0x9F, 0x98, 0x80, 0xF0, 0x9F },
		};

		foreach (byte[] input in inputs)
		{
			OperationStatus first = Rune.DecodeFromUtf8(input, out Rune firstRune, out int firstConsumed);
			OperationStatus last = Rune.DecodeLastFromUtf8(input, out Rune lastRune, out int lastConsumed);
			Console.WriteLine("[" + Bytes(input) + "] first " + first + " " + Hex(firstRune) + " " + firstConsumed +
				", last " + last + " " + Hex(lastRune) + " " + lastConsumed);
		}

		// a whole text, forwards: what cannot be read is one replacement each
		byte[] mixed = { 0x48, 0xC3, 0xA9, 0xE2, 0x82, 0xF0, 0x9F, 0x98, 0x80, 0xFF, 0x21 };
		ReadOnlySpan<byte> rest = mixed;
		var builder = new StringBuilder();
		while (!rest.IsEmpty)
		{
			Rune.DecodeFromUtf8(rest, out Rune rune, out int consumed);
			builder.Append(' ').Append(Hex(rune));
			rest = rest.Slice(consumed);
		}
		Console.WriteLine("forwards:" + builder);

		rest = mixed;
		builder.Clear();
		while (!rest.IsEmpty)
		{
			Rune.DecodeLastFromUtf8(rest, out Rune rune, out int consumed);
			builder.Append(' ').Append(Hex(rune));
			rest = rest.Slice(0, rest.Length - consumed);
		}
		Console.WriteLine("backwards:" + builder);
	}

	private static void Comparing()
	{
		Console.WriteLine("-- comparing");

		var a = new Rune('a');
		var b = new Rune('b');
		var face = new Rune(0x1F600);
		var same = new Rune('\uD83D', '\uDE00');

		Console.WriteLine((a == b) + " " + (a != b) + " " + (a < b) + " " + (a <= b) + " " + (a > b) + " " + (a >= b));
		Console.WriteLine((face == same) + " " + face.Equals(same) + " " + face.Equals((object)same) + " " + face.Equals((object)0x1F600) + " " + face.Equals(null));
		Console.WriteLine(a.CompareTo(b) + " " + b.CompareTo(a) + " " + face.CompareTo(same) + " " + Math.Sign(face.CompareTo(a)));
		Console.WriteLine(((IComparable)a).CompareTo(null) + " " + Math.Sign(((IComparable)a).CompareTo(face)));
		Console.WriteLine(a.GetHashCode() + " " + face.GetHashCode() + " " + (face.GetHashCode() == same.GetHashCode()));

		try
		{
			((IComparable)a).CompareTo("a");
		}
		catch (ArgumentException)
		{
			Console.WriteLine("not a Rune: ArgumentException");
		}

		var runes = new[] { face, b, new Rune(0x20AC), a, new Rune(0xE9) };
		Array.Sort(runes);
		var builder = new StringBuilder();
		foreach (Rune rune in runes) builder.Append(' ').Append(Hex(rune));
		Console.WriteLine("sorted:" + builder);

		var seen = new System.Collections.Generic.HashSet<Rune> { a, face, same, b, new Rune('a') };
		Console.WriteLine("distinct: " + seen.Count);
	}

	private static void Classifying()
	{
		Console.WriteLine("-- classifying (ASCII and Latin-1)");

		foreach (int value in new[] { 0x09, 0x20, 0x24, 0x2C, 0x35, 0x41, 0x61, 0x7F, 0x85, 0xA0, 0xA9, 0xB2, 0xBD, 0xC9, 0xE9, 0xF7 })
		{
			var rune = new Rune(value);
			Console.WriteLine(Hex(rune) + ": " + Rune.GetUnicodeCategory(rune) +
				(Rune.IsControl(rune) ? " control" : "") +
				(Rune.IsDigit(rune) ? " digit" : "") +
				(Rune.IsLetter(rune) ? " letter" : "") +
				(Rune.IsLetterOrDigit(rune) ? " letterOrDigit" : "") +
				(Rune.IsLower(rune) ? " lower" : "") +
				(Rune.IsUpper(rune) ? " upper" : "") +
				(Rune.IsNumber(rune) ? " number" : "") +
				(Rune.IsPunctuation(rune) ? " punctuation" : "") +
				(Rune.IsSeparator(rune) ? " separator" : "") +
				(Rune.IsSymbol(rune) ? " symbol" : "") +
				(Rune.IsWhiteSpace(rune) ? " whiteSpace" : "") +
				", value " + Rune.GetNumericValue(rune).ToString(CultureInfo.InvariantCulture) +
				", lower " + Hex(Rune.ToLowerInvariant(rune)) + ", upper " + Hex(Rune.ToUpperInvariant(rune)));
		}

		Console.WriteLine(Hex(Rune.ToUpper(new Rune('q'), CultureInfo.InvariantCulture)) + " " + Hex(Rune.ToLower(new Rune('Q'), CultureInfo.InvariantCulture)));

		// white space outside Latin-1, and a private use character above the Basic Multilingual Plane
		Console.WriteLine(Rune.IsWhiteSpace(new Rune(0x2003)) + " " + Rune.IsWhiteSpace(new Rune(0x3000)) + " " + Rune.IsWhiteSpace(new Rune(0x200B)));
		Console.WriteLine(Rune.GetUnicodeCategory(new Rune(0xF0000)) + " " + Rune.GetUnicodeCategory(new Rune(0x10FFFD)) + " " + Rune.GetUnicodeCategory(new Rune(0x10FFFF)));
	}

	// what Avalonia does with a text like "_Open": the character after the underscore is the access key
	private static void AccessKey()
	{
		Console.WriteLine("-- an access key");

		foreach (string text in new[] { "_Open", "E_xit", "Save _\u00E4s", "_\uD83D\uDE00 smile", "no key", "100__percent", "end_" })
		{
			int position = text.IndexOf('_');
			if (position < 0 || position == text.Length - 1)
			{
				Console.WriteLine("[" + Chars(text) + "] none");
				continue;
			}

			Rune key = Rune.GetRuneAt(text, position + 1);
			string shown = text.Remove(position, 1);
			Console.WriteLine("[" + Chars(shown) + "] key " + Hex(Rune.ToUpperInvariant(key)) + " of " + key.Utf16SequenceLength + " at " + position);
		}
	}

	private static void Main()
	{
		Creating();
		FromStrings();
		Utf16();
		Utf8();
		Comparing();
		Classifying();
		AccessKey();
	}
}
