using IL2X;
using IL2X.Java.Lang;
using System.Runtime.CompilerServices;

namespace System
{
	/// <summary>
	/// System.String is <c>java.lang.String</c>: the same UTF-16 text, also immutable, and a string constant
	/// of a program is a string constant of its class file. What Java's class does as .NET's does is a method
	/// of Java here; everything else is written with those.
	/// </summary>
	[JavaClass("java/lang/String")]
	public sealed partial class String : IComparable, IComparable<string?>, IEquatable<string?>, System.Collections.Generic.IEnumerable<char>, ICloneable
	{
		public static readonly string Empty = "";

		// String constructors are never called: 'newobj' on them is redirected to the matching Ctor method.
		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char[]? value);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char[] value, int startIndex, int length);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char c, int count);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(ReadOnlySpan<char> value);

		/// <summary>What a fixed statement asks a string for. A string of Java has no address: unsafe code.</summary>
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public extern ref readonly char GetPinnableReference();

		// The constructors that take pointers are declared so that a program that uses them is told it has
		// unsafe code, which the Java target does not compile.
		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern unsafe String(char* value);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern unsafe String(char* value, int startIndex, int length);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern unsafe String(sbyte* value);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern unsafe String(sbyte* value, int startIndex, int length);

		private static unsafe string Ctor(sbyte* value) => throw new NotSupportedException();

		private static unsafe string Ctor(sbyte* value, int startIndex, int length) => throw new NotSupportedException();

		private static unsafe string Ctor(char* value) => throw new NotSupportedException();

		private static unsafe string Ctor(char* value, int startIndex, int length) => throw new NotSupportedException();

		private static string Ctor(char[]? value) => value is null || value.Length == 0 ? Empty : FromChars(value);

		private static string Ctor(ReadOnlySpan<char> value) => value.Length == 0 ? Empty : FromChars(value._array!, value._start, value.Length);

		private static string Ctor(char[] value, int startIndex, int length)
		{
			if (value is null) throw new ArgumentNullException(nameof(value));
			if (startIndex < 0) throw new ArgumentOutOfRangeException(nameof(startIndex));
			if (length < 0 || startIndex > value.Length - length) throw new ArgumentOutOfRangeException(nameof(length));
			return length == 0 ? Empty : FromChars(value, startIndex, length);
		}

		private static string Ctor(char c, int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
			if (count == 0) return Empty;
			char[] chars = new char[count];
			for (int i = 0; i < chars.Length; i++) chars[i] = c;
			return FromChars(chars);
		}

		[NativeExtern(NativeTarget.Java, "new java/lang/String")]
		private static extern string FromChars(char[] value);

		[NativeExtern(NativeTarget.Java, "new java/lang/String")]
		private static extern string FromChars(char[] value, int offset, int count);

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

		[NativeExtern(NativeTarget.Java, "toCharArray")]
		public extern char[] ToCharArray();

		public char[] ToCharArray(int startIndex, int length)
		{
			if ((uint)startIndex > (uint)Length || (uint)length > (uint)(Length - startIndex)) throw new ArgumentOutOfRangeException(nameof(startIndex));
			char[] chars = new char[length];
			if (length != 0) GetChars(startIndex, startIndex + length, chars, 0);
			return chars;
		}

		[NativeExtern(NativeTarget.Java, "getChars")]
		private extern void GetChars(int sourceBegin, int sourceEnd, char[] destination, int destinationBegin);

		/// <summary>The characters of the string as a span: a copy of them, since a string of Java is no array.</summary>
		public static implicit operator ReadOnlySpan<char>(string? value) => value == null ? default : new ReadOnlySpan<char>(value.ToCharArray());

		public void CopyTo(Span<char> destination)
		{
			if (Length > destination.Length) throw new ArgumentException("Destination is too short.", nameof(destination));
			if (Length != 0) GetChars(0, Length, destination._array!, destination._start);
		}

		public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1)
		{
			return JavaStringBuilder.Create().Append(str0).Append(str1).ToString();
		}

		public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1, ReadOnlySpan<char> str2)
		{
			return JavaStringBuilder.Create().Append(str0).Append(str1).Append(str2).ToString();
		}

		public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1, ReadOnlySpan<char> str2, ReadOnlySpan<char> str3)
		{
			return JavaStringBuilder.Create().Append(str0).Append(str1).Append(str2).Append(str3).ToString();
		}

		/// <summary>The difference of the first two units that differ, or of the lengths: what .NET returns too.</summary>
		[NativeExtern(NativeTarget.Java, "compareTo")]
		private extern int CompareToOrdinal(string other);

		public static int CompareOrdinal(string? strA, string? strB)
		{
			if ((object?)strA == (object?)strB) return 0;
			if (strA is null) return -1;
			if (strB is null) return 1;
			return strA.CompareToOrdinal(strB);
		}

		public bool Equals(string? value) => Equals((object?)value);

		/// <summary>
		/// The order of two strings. Deviation from .NET: the order is the one of the UTF-16 units (ordinal),
		/// on every target of IL2X; .NET orders by the rules of the current culture here.
		/// </summary>
		public int CompareTo(string? strB) => strB is null ? 1 : Sign(CompareToOrdinal(strB));

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is string other) return CompareTo(other);
			throw new ArgumentException("Object must be of type String.");
		}

		public static int Compare(string? strA, string? strB)
		{
			if ((object?)strA == strB) return 0;
			if (strA is null) return -1;
			return strA.CompareTo(strB);
		}

		private static int Sign(int value) => value < 0 ? -1 : value > 0 ? 1 : 0;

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

		public static string Concat(params string?[] values)
		{
			if (values is null) throw new ArgumentNullException(nameof(values));
			var builder = JavaStringBuilder.Create();
			for (int i = 0; i < values.Length; i++)
			{
				string? value = values[i];
				if (value is not null) builder.Append(value);
			}
			return builder.ToString();
		}
	}
}
