using System.Diagnostics.CodeAnalysis;

namespace System
{
	public readonly partial struct Boolean : IEquatable<bool>, IComparable, IComparable<bool>
	{
		private readonly bool m_value;

		public static readonly string TrueString = "True";
		public static readonly string FalseString = "False";

		public override string ToString() => m_value ? "True" : "False";
		public string ToString(IFormatProvider? provider) => m_value ? "True" : "False";

		public bool TryFormat(Span<char> destination, out int charsWritten)
		{
			return Number.TryCopyTo(m_value ? "True" : "False", destination, out charsWritten);
		}

		public override int GetHashCode() => m_value ? 1 : 0;
		public override bool Equals(object? obj) => obj is bool other && other == m_value;
		public bool Equals(bool obj) => m_value == obj;

		public int CompareTo(bool value)
		{
			if (m_value == value) return 0;
			return m_value ? 1 : -1;
		}

		public int CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (obj is bool other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Boolean.");
		}

		// ---- parsing: "True" or "False" in any case, surrounded by white space or null characters ----

		public static bool Parse(string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return Parse(value.AsSpan());
		}

		public static bool Parse(ReadOnlySpan<char> value)
		{
			if (!TryParse(value, out bool result))
			{
				throw new FormatException("String '" + new string(value) + "' was not recognized as a valid Boolean.");
			}
			return result;
		}

		public static bool TryParse([NotNullWhen(true)] string? value, out bool result)
		{
			if (value == null)
			{
				result = false;
				return false;
			}

			return TryParse(value.AsSpan(), out result);
		}

		public static bool TryParse(ReadOnlySpan<char> value, out bool result)
		{
			int start = 0;
			int end = value.Length;
			while (start < end && (char.IsWhiteSpace(value[start]) || value[start] == '\0')) ++start;
			while (end > start && (char.IsWhiteSpace(value[end - 1]) || value[end - 1] == '\0')) --end;

			if (Matches(value, start, end, "true"))
			{
				result = true;
				return true;
			}

			result = false;
			return Matches(value, start, end, "false");
		}

		private static bool Matches(ReadOnlySpan<char> value, int start, int end, string lowerCaseText)
		{
			if (end - start != lowerCaseText.Length) return false;
			for (int i = 0; i != lowerCaseText.Length; ++i)
			{
				if ((value[start + i] | 0x20) != lowerCaseText[i]) return false;
			}
			return true;
		}
	}
}
