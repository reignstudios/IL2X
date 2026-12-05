namespace System
{
	/// <summary>
	/// UTF-16 code unit.
	/// Deviation from .NET: classification and case mapping only cover ASCII; no Unicode tables are linked in.
	/// </summary>
	public readonly struct Char : IEquatable<char>, IComparable<char>
	{
		private readonly char m_value;

		public const char MaxValue = (char)0xFFFF;
		public const char MinValue = (char)0;

		public override string ToString() => new string(m_value, 1);
		public override int GetHashCode() => m_value | (m_value << 16);
		public override bool Equals(object? obj) => obj is char other && other == m_value;
		public bool Equals(char other) => m_value == other;
		public int CompareTo(char other) => m_value - other;

		public static bool IsDigit(char c) => c >= '0' && c <= '9';
		public static bool IsLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
		public static bool IsLetterOrDigit(char c) => IsLetter(c) || IsDigit(c);
		public static bool IsUpper(char c) => c >= 'A' && c <= 'Z';
		public static bool IsLower(char c) => c >= 'a' && c <= 'z';
		public static bool IsWhiteSpace(char c) => c == ' ' || (c >= '\t' && c <= '\r') || c == '\u00A0' || c == '\u0085';

		public static char ToUpper(char c) => IsLower(c) ? (char)(c - 'a' + 'A') : c;
		public static char ToLower(char c) => IsUpper(c) ? (char)(c - 'A' + 'a') : c;
	}
}
