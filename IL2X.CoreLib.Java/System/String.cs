using IL2X;
using System.Runtime.CompilerServices;

namespace System
{
	/// <summary>
	/// System.String is <c>java.lang.String</c>: the same UTF-16 text, also immutable, and a string constant
	/// of a program is a string constant of its class file. What Java's class does as .NET's does is a method
	/// of Java here; everything else is written with those.
	/// </summary>
	[JavaClass("java/lang/String")]
	public sealed class String
	{
		public static readonly string Empty = "";

		private String() { }

		public extern int Length
		{
			[NativeExtern(NativeTarget.Java, "length")]
			get;
		}

		[IndexerName("Chars")]
		public extern char this[int index]
		{
			[NativeExtern(NativeTarget.Java, "charAt")]
			get;
		}

		[NativeExtern(NativeTarget.Java, "equals")]
		public extern override bool Equals(object? obj);

		[NativeExtern(NativeTarget.Java, "hashCode")]
		public extern override int GetHashCode();

		[NativeExtern(NativeTarget.Java, "toString")]
		public extern override string ToString();

		[NativeExtern(NativeTarget.Java, "concat")]
		private extern string Append(string other);

		public bool Equals(string? value) => Equals((object?)value);

		public static bool Equals(string? a, string? b)
		{
			if ((object?)a == (object?)b) return true;
			if (a is null || b is null) return false;
			return a.Equals((object)b);
		}

		public static bool operator ==(string? a, string? b) => Equals(a, b);
		public static bool operator !=(string? a, string? b) => !Equals(a, b);

		public static bool IsNullOrEmpty(string? value) => value is null || value.Length == 0;

		public static string Concat(string? str0, string? str1)
		{
			if (str0 is null) return str1 ?? Empty;
			if (str1 is null) return str0;
			return str0.Append(str1);
		}

		public static string Concat(string? str0, string? str1, string? str2) => Concat(Concat(str0, str1), str2);

		public static string Concat(string? str0, string? str1, string? str2, string? str3) => Concat(Concat(Concat(str0, str1), str2), str3);
	}
}
