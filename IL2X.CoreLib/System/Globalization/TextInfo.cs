namespace System.Globalization
{
	/// <summary>
	/// Casing and other properties of a writing system.
	///
	/// Deviation from .NET: only the invariant culture exists, and case mapping covers ASCII and Latin-1
	/// (see <see cref="char.ToUpperInvariant(char)"/>).
	/// </summary>
	public sealed class TextInfo
	{
		private static TextInfo? s_invariant;

		private TextInfo()
		{
		}

		internal static TextInfo Invariant => s_invariant ??= new TextInfo();

		public string CultureName => "";
		public bool IsReadOnly => true;
		public bool IsRightToLeft => false;
		public string ListSeparator => ",";

		public int ANSICodePage => 1252;
		public int OEMCodePage => 437;
		public int LCID => 127;

		public char ToLower(char c) => char.ToLowerInvariant(c);
		public char ToUpper(char c) => char.ToUpperInvariant(c);

		public string ToLower(string str)
		{
			if (str == null) throw new ArgumentNullException("str");
			return str.ToLowerInvariant();
		}

		public string ToUpper(string str)
		{
			if (str == null) throw new ArgumentNullException("str");
			return str.ToUpperInvariant();
		}

		/// <summary>
		/// The first letter of every word in upper case and the rest in lower case; words that are entirely
		/// upper case are taken for acronyms and left alone, like in .NET.
		/// </summary>
		public string ToTitleCase(string str)
		{
			if (str == null) throw new ArgumentNullException("str");
			if (str.Length == 0) return str;

			char[] result = str.ToCharArray();
			int index = 0;
			while (index < result.Length)
			{
				if (!char.IsLetter(result[index]))
				{
					++index;
					continue;
				}

				// a word: letters, digits and the apostrophes inside it
				int start = index;
				bool hasLower = false;
				while (index < result.Length && (char.IsLetterOrDigit(result[index]) || (result[index] == '\'' && index + 1 < result.Length && char.IsLetter(result[index + 1]))))
				{
					if (char.IsLower(result[index])) hasLower = true;
					++index;
				}

				if (!hasLower && index - start > 1) continue;

				result[start] = char.ToUpperInvariant(result[start]);
				for (int i = start + 1; i < index; ++i) result[i] = char.ToLowerInvariant(result[i]);
			}
			return new string(result);
		}

		public override string ToString() => "TextInfo - ";
	}
}
