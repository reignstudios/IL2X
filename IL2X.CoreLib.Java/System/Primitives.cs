using IL2X;

namespace System
{
	// The primitive types. A value of one is the value itself for the JVM (an int is an int); what is here
	// are the members the type has in .NET. The numbers are in Int32.cs, Int64.cs and Double.cs and
	// Boolean in Boolean.cs, with the formatting and parsing of Number.cs.

	public readonly partial struct Char : IComparable, IComparable<char>, IEquatable<char>
	{
		public int CompareTo(char value) => m_value - value;

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is char other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Char.");
		}

		public override bool Equals(object? obj) => obj is char other && Equals(other);

		private readonly char m_value;

		public const char MaxValue = (char)0xFFFF;
		public const char MinValue = (char)0;

		[NativeExtern(NativeTarget.Java, "java/lang/String.valueOf(C)Ljava/lang/String;")]
		public extern override string ToString();

		public override int GetHashCode() => m_value | (m_value << 16);
		public bool Equals(char obj) => m_value == obj;
	}
}
