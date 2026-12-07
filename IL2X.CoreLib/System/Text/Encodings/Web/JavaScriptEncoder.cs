namespace System.Text.Encodings.Web
{
	/// <summary>Replaces characters that must not appear in a piece of text as they are.</summary>
	public abstract class TextEncoder
	{
		internal TextEncoder() { }

		/// <summary>The text with the characters escaped that this encoder does not let through.</summary>
		public abstract string Encode(string value);
	}

	/// <summary>
	/// Decides which characters of a JSON string are written as they are and which as an escape sequence.
	///
	/// <see cref="Default"/> lets through the printable characters of ASCII except the ones HTML gives a
	/// meaning to (&lt; &gt; &amp; ' " + `); everything else becomes \uXXXX, like in .NET.
	/// <see cref="UnsafeRelaxedJsonEscaping"/> only escapes what JSON requires and characters that cannot be
	/// seen, and writes a quote as \".
	///
	/// Deviations from .NET: there are only these two encoders (no Create with ranges of Unicode), and the
	/// relaxed one knows the invisible characters by a short list of ranges instead of the tables of
	/// Unicode: it lets through code points Unicode has not assigned, which .NET escapes.
	/// </summary>
	public abstract class JavaScriptEncoder : TextEncoder
	{
		private static readonly JavaScriptEncoder s_default = new DefaultEncoder();
		private static readonly JavaScriptEncoder s_relaxed = new RelaxedEncoder();

		internal JavaScriptEncoder() { }

		public static JavaScriptEncoder Default => s_default;
		public static JavaScriptEncoder UnsafeRelaxedJsonEscaping => s_relaxed;

		/// <summary>Whether a character of the basic plane is written as an escape sequence.</summary>
		internal abstract bool MustEscape(char c);

		/// <summary>Whether a quote is written as \" instead of \u0022.</summary>
		internal abstract bool ShortQuote { get; }

		/// <summary>
		/// How a character that must be escaped is written: the letter of its short form (\n, \t, ...), or 0 for \uXXXX.
		/// </summary>
		internal int ShortForm(char c)
		{
			switch (c)
			{
				case '\b': return 'b';
				case '\t': return 't';
				case '\n': return 'n';
				case '\f': return 'f';
				case '\r': return 'r';
				case '\\': return '\\';
				case '"': return ShortQuote ? '"' : 0;
				default: return 0;
			}
		}

		public override string Encode(string value)
		{
			if (value == null) throw new ArgumentNullException("value");

			var result = new StringBuilder(value.Length + 8);
			for (int i = 0; i != value.Length; ++i)
			{
				char c = value[i];
				if (c >= 0xD800 && c <= 0xDFFF)
				{
					// a pair is written as two escapes, like .NET does; half a pair is not a character
					if (c <= 0xDBFF && i + 1 < value.Length && value[i + 1] >= 0xDC00 && value[i + 1] <= 0xDFFF)
					{
						AppendUnicodeEscape(result, c);
						AppendUnicodeEscape(result, value[++i]);
					}
					else
					{
						AppendUnicodeEscape(result, (char)0xFFFD);
					}
				}
				else if (!MustEscape(c))
				{
					result.Append(c);
				}
				else
				{
					int shortForm = ShortForm(c);
					if (shortForm != 0) result.Append('\\').Append((char)shortForm);
					else AppendUnicodeEscape(result, c);
				}
			}
			return result.ToString();
		}

		private static void AppendUnicodeEscape(StringBuilder result, char c)
		{
			const string digits = "0123456789ABCDEF";
			result.Append('\\').Append('u').Append(digits[c >> 12]).Append(digits[(c >> 8) & 15]).Append(digits[(c >> 4) & 15]).Append(digits[c & 15]);
		}

		private sealed class DefaultEncoder : JavaScriptEncoder
		{
			internal override bool ShortQuote => false;

			internal override bool MustEscape(char c)
			{
				if (c < 0x20 || c > 0x7E) return true;
				return c == '"' || c == '\\' || c == '&' || c == '\'' || c == '+' || c == '<' || c == '>' || c == '`';
			}
		}

		private sealed class RelaxedEncoder : JavaScriptEncoder
		{
			internal override bool ShortQuote => true;

			internal override bool MustEscape(char c)
			{
				if (c < 0x20 || c == '"' || c == '\\') return true;
				if (c < 0x7F) return false;

				// controls, separators other than the space, formatting characters, surrogates and private use
				return c <= 0xA0 || c == 0xAD || c == 0x1680 || (c >= 0x2000 && c <= 0x200F) || (c >= 0x2028 && c <= 0x202F) || (c >= 0x205F && c <= 0x206F)
					|| c == 0x3000 || (c >= 0xD800 && c <= 0xF8FF) || c == 0xFEFF || c >= 0xFFF9;
			}
		}
	}
}
