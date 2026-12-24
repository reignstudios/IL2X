using System.Collections.Generic;
using System.Globalization;
using System.Text;
using IL2X;

namespace System
{
	// Searching, cutting, joining and formatting. Where java.lang.String does what .NET does for the units of
	// a string (the ordinal rules), its method is called; the rest is written with those.
	//
	// Deviation from .NET: a comparison that asks for the rules of a culture uses the ordinal rules, as on
	// every target of IL2X. Ignoring case compares the upper case forms of the units.
	public sealed partial class String
	{
		[NativeExtern(NativeTarget.Java, "substring")]
		private extern string Range(int beginIndex, int endIndex);

		[NativeExtern(NativeTarget.Java, "indexOf")]
		private extern int IndexOfUnit(int unit, int fromIndex);

		[NativeExtern(NativeTarget.Java, "indexOf")]
		private extern int IndexOfText(string value, int fromIndex);

		[NativeExtern(NativeTarget.Java, "lastIndexOf")]
		private extern int LastIndexOfUnit(int unit, int fromIndex);

		[NativeExtern(NativeTarget.Java, "startsWith")]
		private extern bool StartsWithAt(string prefix, int offset);

		[NativeExtern(NativeTarget.Java, "replace(Ljava/lang/CharSequence;Ljava/lang/CharSequence;)Ljava/lang/String;")]
		private extern string ReplaceText(object oldValue, object newValue);

		// ---- comparison ----

		/// <summary>Checks the value, and tells whether the comparison ignores case (the culture is ignored, see above).</summary>
		private static bool IgnoresCase(StringComparison comparisonType)
		{
			if ((uint)comparisonType > (uint)StringComparison.OrdinalIgnoreCase)
			{
				throw new ArgumentException("The string comparison type passed in is currently not supported.", "comparisonType");
			}
			return ((int)comparisonType & 1) != 0;
		}

		/// <summary>The units of this string from an index on are those of the other one from its index on, for a length both have.</summary>
		private bool Matches(int index, string other, int otherIndex, int length, bool ignoreCase)
		{
			for (int i = 0; i != length; ++i)
			{
				char a = this[index + i], b = other[otherIndex + i];
				if (a != b && (!ignoreCase || char.ToUpperInvariant(a) != char.ToUpperInvariant(b))) return false;
			}
			return true;
		}

		private static int CompareRanges(string a, int indexA, int lengthA, string b, int indexB, int lengthB, bool ignoreCase)
		{
			int count = lengthA < lengthB ? lengthA : lengthB;
			for (int i = 0; i != count; ++i)
			{
				char charA = a[indexA + i], charB = b[indexB + i];
				if (charA == charB) continue;
				int difference = ignoreCase ? char.ToUpperInvariant(charA) - char.ToUpperInvariant(charB) : charA - charB;
				if (difference != 0) return difference;
			}
			return lengthA - lengthB;
		}

		public bool Equals(string? value, StringComparison comparisonType) => Equals(this, value, comparisonType);

		public static bool Equals(string? a, string? b, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if ((object?)a == (object?)b) return true;
			if (a is null || b is null || a.Length != b.Length) return false;
			return ignoreCase ? a.Matches(0, b, 0, a.Length, true) : a.Equals((object)b);
		}

		public static int Compare(string? strA, string? strB, bool ignoreCase) => Compare(strA, strB, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
		public static int Compare(string? strA, string? strB, bool ignoreCase, CultureInfo? culture) => Compare(strA, strB, ignoreCase);

		public static int Compare(string? strA, string? strB, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if ((object?)strA == (object?)strB) return 0;
			if (strA is null) return -1;
			if (strB is null) return 1;
			return Sign(CompareRanges(strA, 0, strA.Length, strB, 0, strB.Length, ignoreCase));
		}

		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length) => Compare(strA, indexA, strB, indexB, length, StringComparison.Ordinal);
		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, bool ignoreCase) => Compare(strA, indexA, strB, indexB, length, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (strA is null || strB is null)
			{
				if (indexA != 0 || indexB != 0 || length != 0) throw new ArgumentOutOfRangeException("length");
				return (object?)strA == strB ? 0 : strA is null ? -1 : 1;
			}
			if ((uint)indexA > (uint)strA.Length) throw new ArgumentOutOfRangeException("indexA");
			if ((uint)indexB > (uint)strB.Length) throw new ArgumentOutOfRangeException("indexB");

			int lengthA = strA.Length - indexA < length ? strA.Length - indexA : length;
			int lengthB = strB.Length - indexB < length ? strB.Length - indexB : length;
			return Sign(CompareRanges(strA, indexA, lengthA, strB, indexB, lengthB, ignoreCase));
		}

		public static int CompareOrdinal(string? strA, int indexA, string? strB, int indexB, int length)
		{
			if (strA is null || strB is null) return Compare(strA, indexA, strB, indexB, length, StringComparison.Ordinal);
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if ((uint)indexA > (uint)strA.Length) throw new ArgumentOutOfRangeException("indexA");
			if ((uint)indexB > (uint)strB.Length) throw new ArgumentOutOfRangeException("indexB");

			int lengthA = strA.Length - indexA < length ? strA.Length - indexA : length;
			int lengthB = strB.Length - indexB < length ? strB.Length - indexB : length;
			return CompareRanges(strA, indexA, lengthA, strB, indexB, lengthB, false);
		}

		/// <summary>The hash code of the text as a comparison sees it: texts that are equal to it have the same one.</summary>
		public int GetHashCode(StringComparison comparisonType)
		{
			if (!IgnoresCase(comparisonType)) return GetHashCode();
			int hash = 0;
			for (int i = 0; i != Length; ++i) hash = hash * 31 + char.ToUpperInvariant(this[i]);
			return hash;
		}

		public static bool IsNullOrWhiteSpace(string? value)
		{
			if (value is null) return true;
			for (int i = 0; i != value.Length; ++i)
			{
				if (!char.IsWhiteSpace(value[i])) return false;
			}
			return true;
		}

		public object Clone() => this;

		public CharEnumerator GetEnumerator() => new CharEnumerator(this);

		System.Collections.Generic.IEnumerator<char> System.Collections.Generic.IEnumerable<char>.GetEnumerator() => new CharEnumerator(this);

		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => new CharEnumerator(this);

		/// <summary>The Unicode scalar values of the string, one after the other; a char is one or half of one.</summary>
		public System.Text.StringRuneEnumerator EnumerateRunes() => new System.Text.StringRuneEnumerator(this);

		/// <summary>The hash code a string with these characters has: the one of java.lang.String.</summary>
		public static int GetHashCode(ReadOnlySpan<char> value)
		{
			int hash = 0;
			for (int i = 0; i != value.Length; ++i) hash = unchecked(31 * hash + value[i]);
			return hash;
		}

		public static string Create(IFormatProvider? provider, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("provider")] ref System.Runtime.CompilerServices.DefaultInterpolatedStringHandler handler)
		{
			return handler.ToStringAndClear();
		}

		public static string Create(IFormatProvider? provider, Span<char> initialBuffer, [System.Runtime.CompilerServices.InterpolatedStringHandlerArgument("provider", "initialBuffer")] ref System.Runtime.CompilerServices.DefaultInterpolatedStringHandler handler)
		{
			return handler.ToStringAndClear();
		}

		/// <summary>A new string of the given length; the action writes its characters before anything else sees it.</summary>
		public static string Create<TState>(int length, TState state, System.Buffers.SpanAction<char, TState> action)
		{
			if (action is null) throw new ArgumentNullException("action");
			if (length <= 0)
			{
				if (length == 0) return Empty;
				throw new ArgumentOutOfRangeException("length");
			}

			char[] chars = new char[length];
			action(new Span<char>(chars), state);
			return new string(chars);
		}
		public static string Copy(string str) => str is null ? throw new ArgumentNullException("str") : new string(str.ToCharArray());
		public string ToString(IFormatProvider? provider) => this;

		// ---- searching ----

		public bool Contains(char value) => IndexOfUnit(value, 0) >= 0;
		public bool Contains(char value, StringComparison comparisonType) => IndexOf(value, comparisonType) >= 0;
		public bool Contains(string value) => IndexOf(value, 0, Length, StringComparison.Ordinal) >= 0;
		public bool Contains(string value, StringComparison comparisonType) => IndexOf(value, 0, Length, comparisonType) >= 0;

		public bool StartsWith(char value) => Length != 0 && this[0] == value;
		public bool StartsWith(string value) => StartsWith(value, StringComparison.Ordinal);
		public bool StartsWith(string value, bool ignoreCase, CultureInfo? culture) => StartsWith(value, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

		public bool StartsWith(string value, StringComparison comparisonType)
		{
			if (value is null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);
			if (value.Length > Length) return false;
			return ignoreCase ? Matches(0, value, 0, value.Length, true) : StartsWithAt(value, 0);
		}

		public bool EndsWith(char value) => Length != 0 && this[Length - 1] == value;
		public bool EndsWith(string value) => EndsWith(value, StringComparison.Ordinal);
		public bool EndsWith(string value, bool ignoreCase, CultureInfo? culture) => EndsWith(value, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

		public bool EndsWith(string value, StringComparison comparisonType)
		{
			if (value is null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);
			if (value.Length > Length) return false;
			return ignoreCase ? Matches(Length - value.Length, value, 0, value.Length, true) : StartsWithAt(value, Length - value.Length);
		}

		public int IndexOf(char value) => IndexOfUnit(value, 0);
		public int IndexOf(char value, int startIndex) => IndexOf(value, startIndex, Length - startIndex);

		public int IndexOf(char value, int startIndex, int count)
		{
			if ((uint)startIndex > (uint)Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(Length - startIndex)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			int index = IndexOfUnit(value, startIndex);
			return index >= startIndex + count ? -1 : index;
		}

		public int IndexOf(char value, StringComparison comparisonType)
		{
			if (!IgnoresCase(comparisonType)) return IndexOfUnit(value, 0);
			char upper = char.ToUpperInvariant(value);
			for (int i = 0; i != Length; ++i)
			{
				if (char.ToUpperInvariant(this[i]) == upper) return i;
			}
			return -1;
		}

		public int IndexOf(string value) => IndexOf(value, 0, Length, StringComparison.Ordinal);
		public int IndexOf(string value, int startIndex) => IndexOf(value, startIndex, Length - startIndex, StringComparison.Ordinal);
		public int IndexOf(string value, int startIndex, int count) => IndexOf(value, startIndex, count, StringComparison.Ordinal);
		public int IndexOf(string value, StringComparison comparisonType) => IndexOf(value, 0, Length, comparisonType);
		public int IndexOf(string value, int startIndex, StringComparison comparisonType) => IndexOf(value, startIndex, Length - startIndex, comparisonType);

		public int IndexOf(string value, int startIndex, int count, StringComparison comparisonType)
		{
			if (value is null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);
			if ((uint)startIndex > (uint)Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(Length - startIndex)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			if (value.Length == 0) return startIndex;

			int last = startIndex + count - value.Length;
			if (!ignoreCase)
			{
				int index = IndexOfText(value, startIndex);
				return index > last ? -1 : index;
			}
			for (int i = startIndex; i <= last; ++i)
			{
				if (Matches(i, value, 0, value.Length, true)) return i;
			}
			return -1;
		}

		public int IndexOfAny(char[] anyOf) => IndexOfAny(anyOf, 0, Length);
		public int IndexOfAny(char[] anyOf, int startIndex) => IndexOfAny(anyOf, startIndex, Length - startIndex);

		public int IndexOfAny(char[] anyOf, int startIndex, int count)
		{
			if (anyOf is null) throw new ArgumentNullException("anyOf");
			if ((uint)startIndex > (uint)Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(Length - startIndex)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			for (int i = startIndex; i != startIndex + count; ++i)
			{
				if (IsOneOf(this[i], anyOf)) return i;
			}
			return -1;
		}

		public int LastIndexOf(char value) => LastIndexOfUnit(value, Length - 1);
		public int LastIndexOf(char value, int startIndex) => LastIndexOf(value, startIndex, startIndex + 1);

		public int LastIndexOf(char value, int startIndex, int count)
		{
			if (Length == 0) return -1;
			if ((uint)startIndex >= (uint)Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(startIndex + 1)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			int index = LastIndexOfUnit(value, startIndex);
			return index <= startIndex - count ? -1 : index;
		}

		public int LastIndexOf(string value) => LastIndexOf(value, Length - 1, Length, StringComparison.Ordinal);
		public int LastIndexOf(string value, int startIndex) => LastIndexOf(value, startIndex, startIndex + 1, StringComparison.Ordinal);
		public int LastIndexOf(string value, int startIndex, int count) => LastIndexOf(value, startIndex, count, StringComparison.Ordinal);
		public int LastIndexOf(string value, StringComparison comparisonType) => LastIndexOf(value, Length - 1, Length, comparisonType);
		public int LastIndexOf(string value, int startIndex, StringComparison comparisonType) => LastIndexOf(value, startIndex, startIndex + 1, comparisonType);

		/// <summary>
		/// Searches backwards from startIndex over count characters. Like in .NET (5 and later) an empty value is
		/// found after the last character that is searched.
		/// </summary>
		public int LastIndexOf(string value, int startIndex, int count, StringComparison comparisonType)
		{
			if (value is null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);

			if ((uint)startIndex >= (uint)Length)
			{
				if (startIndex == -1 && Length == 0)
				{
					count = 0;
				}
				else if (startIndex == Length)
				{
					// one past the end is accepted, like in .NET
					--startIndex;
					if (count > 0) --count;
				}
				else
				{
					throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
				}
			}

			// where the search space starts
			startIndex = startIndex - count + 1;
			if (count < 0 || startIndex < 0 || startIndex > Length - count)
			{
				throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			}

			if (value.Length == 0) return startIndex + count;
			for (int i = startIndex + count - value.Length; i >= startIndex; --i)
			{
				if (Matches(i, value, 0, value.Length, ignoreCase)) return i;
			}
			return -1;
		}

		public int LastIndexOfAny(char[] anyOf) => LastIndexOfAny(anyOf, Length - 1, Length);
		public int LastIndexOfAny(char[] anyOf, int startIndex) => LastIndexOfAny(anyOf, startIndex, startIndex + 1);

		public int LastIndexOfAny(char[] anyOf, int startIndex, int count)
		{
			if (anyOf is null) throw new ArgumentNullException("anyOf");
			if (Length == 0) return -1;
			if ((uint)startIndex >= (uint)Length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(startIndex + 1)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			for (int i = startIndex; i > startIndex - count; --i)
			{
				if (IsOneOf(this[i], anyOf)) return i;
			}
			return -1;
		}

		private static bool IsOneOf(char c, char[] characters)
		{
			for (int i = 0; i != characters.Length; ++i)
			{
				if (characters[i] == c) return true;
			}
			return false;
		}

		// ---- parts ----

		public string Substring(int startIndex) => Substring(startIndex, Length - startIndex);

		public string Substring(int startIndex, int length)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (startIndex > Length) throw new ArgumentOutOfRangeException("startIndex", "startIndex cannot be larger than length of string.");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Length cannot be less than zero.");
			if (startIndex > Length - length) throw new ArgumentOutOfRangeException("length", "Index and length must refer to a location within the string.");
			if (length == 0) return Empty;
			return length == Length ? this : Range(startIndex, startIndex + length);
		}

		public void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count)
		{
			if (destination is null) throw new ArgumentNullException("destination");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (sourceIndex < 0) throw new ArgumentOutOfRangeException("sourceIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count > Length - sourceIndex) throw new ArgumentOutOfRangeException("sourceIndex", "Index and count must refer to a location within the string.");
			if (destinationIndex > destination.Length - count || destinationIndex < 0) throw new ArgumentOutOfRangeException("destinationIndex", "Index and count must refer to a location within the string.");
			if (count != 0) GetChars(sourceIndex, sourceIndex + count, destination, destinationIndex);
		}

		public bool TryCopyTo(Span<char> destination)
		{
			if (Length > destination.Length) return false;
			if (Length != 0) GetChars(0, Length, destination._array!, destination._start);
			return true;
		}

		public string Insert(int startIndex, string value)
		{
			if (value is null) throw new ArgumentNullException("value");
			if ((uint)startIndex > (uint)Length) throw new ArgumentOutOfRangeException("startIndex");
			if (value.Length == 0) return this;
			return Concat(Range(0, startIndex), value, Range(startIndex, Length));
		}

		public string Remove(int startIndex)
		{
			if ((uint)startIndex > (uint)Length) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			return Substring(0, startIndex);
		}

		public string Remove(int startIndex, int count)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (count > Length - startIndex) throw new ArgumentOutOfRangeException("count", "Index and count must refer to a location within the string.");
			if (count == 0) return this;
			return Concat(Range(0, startIndex), Range(startIndex + count, Length));
		}

		[NativeExtern(NativeTarget.Java, "replace")]
		public extern string Replace(char oldChar, char newChar);

		public string Replace(string oldValue, string? newValue)
		{
			if (oldValue is null) throw new ArgumentNullException("oldValue");
			if (oldValue.Length == 0) throw new ArgumentException("String cannot be of zero length.", "oldValue");
			return ReplaceText(oldValue, newValue ?? Empty);
		}

		public string Replace(string oldValue, string? newValue, bool ignoreCase, CultureInfo? culture) => Replace(oldValue, newValue, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

		public string Replace(string oldValue, string? newValue, StringComparison comparisonType)
		{
			if (!IgnoresCase(comparisonType)) return Replace(oldValue, newValue);
			if (oldValue is null) throw new ArgumentNullException("oldValue");
			if (oldValue.Length == 0) throw new ArgumentException("String cannot be of zero length.", "oldValue");

			StringBuilder? result = null;
			int copied = 0;
			for (int i = 0; i <= Length - oldValue.Length; ++i)
			{
				if (!Matches(i, oldValue, 0, oldValue.Length, true)) continue;
				result ??= new StringBuilder();
				result.Append(this, copied, i - copied).Append(newValue);
				i += oldValue.Length - 1;
				copied = i + 1;
			}
			return result == null ? this : result.Append(this, copied, Length - copied).ToString();
		}

		public string PadLeft(int totalWidth) => PadLeft(totalWidth, ' ');

		public string PadLeft(int totalWidth, char paddingChar)
		{
			if (totalWidth < 0) throw new ArgumentOutOfRangeException("totalWidth", "Non-negative number required.");
			return totalWidth <= Length ? this : Concat(new string(paddingChar, totalWidth - Length), this);
		}

		public string PadRight(int totalWidth) => PadRight(totalWidth, ' ');

		public string PadRight(int totalWidth, char paddingChar)
		{
			if (totalWidth < 0) throw new ArgumentOutOfRangeException("totalWidth", "Non-negative number required.");
			return totalWidth <= Length ? this : Concat(this, new string(paddingChar, totalWidth - Length));
		}

		public string ToLower() => ChangeCase(false);
		public string ToLower(CultureInfo? culture) => ChangeCase(false);
		public string ToLowerInvariant() => ChangeCase(false);
		public string ToUpper() => ChangeCase(true);
		public string ToUpper(CultureInfo? culture) => ChangeCase(true);
		public string ToUpperInvariant() => ChangeCase(true);

		/// <summary>Each unit by itself, as .NET does without a culture: the length stays what it is.</summary>
		private string ChangeCase(bool upper)
		{
			char[]? changed = null;
			for (int i = 0; i != Length; ++i)
			{
				char c = this[i];
				char mapped = upper ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);
				if (mapped == c) continue;
				changed ??= ToCharArray();
				changed[i] = mapped;
			}
			return changed == null ? this : new string(changed);
		}

		public string Trim() => TrimCore(null, true, true);
		public string Trim(char trimChar) => TrimCore(new char[] { trimChar }, true, true);
		public string TrimStart() => TrimCore(null, true, false);
		public string TrimStart(char trimChar) => TrimCore(new char[] { trimChar }, true, false);
		public string TrimEnd() => TrimCore(null, false, true);
		public string TrimEnd(char trimChar) => TrimCore(new char[] { trimChar }, false, true);
		public string Trim(params char[]? trimChars) => TrimCore(trimChars, true, true);
		public string TrimStart(params char[]? trimChars) => TrimCore(trimChars, true, false);
		public string TrimEnd(params char[]? trimChars) => TrimCore(trimChars, false, true);

		private string TrimCore(char[]? trimChars, bool start, bool end)
		{
			int first = 0, length = Length;
			TrimRange(ref first, ref length, trimChars, start, end);
			if (length == Length) return this;
			return length == 0 ? Empty : Range(first, first + length);
		}

		/// <summary>Shrinks a range of the string by the characters to trim (white space when there are none) at its ends.</summary>
		private void TrimRange(ref int first, ref int length, char[]? trimChars, bool start, bool end)
		{
			int last = first + length - 1;
			if (start)
			{
				while (first <= last && IsTrimmed(this[first], trimChars)) ++first;
			}
			if (end)
			{
				while (last >= first && IsTrimmed(this[last], trimChars)) --last;
			}
			length = last - first + 1;
		}

		private static bool IsTrimmed(char c, char[]? trimChars)
		{
			return trimChars == null || trimChars.Length == 0 ? char.IsWhiteSpace(c) : IsOneOf(c, trimChars);
		}

		// ---- splitting: the behavior of .NET, including how count and the options interact ----

		public string[] Split(char separator, StringSplitOptions options = StringSplitOptions.None) => SplitCore(new char[] { separator }, int.MaxValue, options);
		public string[] Split(char separator, int count, StringSplitOptions options = StringSplitOptions.None) => SplitCore(new char[] { separator }, count, options);
		public string[] Split(params char[]? separator) => SplitCore(separator, int.MaxValue, StringSplitOptions.None);
		public string[] Split(char[]? separator, int count) => SplitCore(separator, count, StringSplitOptions.None);
		public string[] Split(char[]? separator, StringSplitOptions options) => SplitCore(separator, int.MaxValue, options);
		public string[] Split(char[]? separator, int count, StringSplitOptions options) => SplitCore(separator, count, options);
		public string[] Split(string? separator, StringSplitOptions options = StringSplitOptions.None) => SplitCore(separator ?? Empty, null, int.MaxValue, options);
		public string[] Split(string? separator, int count, StringSplitOptions options = StringSplitOptions.None) => SplitCore(separator ?? Empty, null, count, options);
		public string[] Split(string[]? separator, StringSplitOptions options) => SplitCore(null, separator, int.MaxValue, options);
		public string[] Split(string[]? separator, int count, StringSplitOptions options) => SplitCore(null, separator, count, options);

		private static void CheckSplitArguments(int count, StringSplitOptions options)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (((int)options & ~3) != 0) throw new ArgumentException("Illegal enum value: " + ((int)options).ToString() + ".", "options");
		}

		/// <summary>The result when the string is not split: itself, as far as count and the options allow it.</summary>
		private string[] SplitToSelf(int count, StringSplitOptions options)
		{
			string candidate = this;
			if ((options & StringSplitOptions.TrimEntries) != 0 && count > 0) candidate = candidate.Trim();
			if ((options & StringSplitOptions.RemoveEmptyEntries) != 0 && candidate.Length == 0) count = 0;
			if (count == 0) return Array.Empty<string>();

			string[] result = new string[1];
			result[0] = candidate;
			return result;
		}

		private static void AddPosition(ref int[] positions, ref int count, int position)
		{
			if (count == positions.Length) Array.Resize(ref positions, count * 2);
			positions[count++] = position;
		}

		private string[] SplitCore(char[]? separators, int count, StringSplitOptions options)
		{
			CheckSplitArguments(count, options);
			if (count <= 1 || Length == 0) return SplitToSelf(count, options);

			// splitting at white space trims the entries already, when all of the string is looked at
			if ((separators == null || separators.Length == 0) && count > Length) options &= ~StringSplitOptions.TrimEntries;

			int[] positions = new int[16];
			int found = 0;
			for (int i = 0; i != Length; ++i)
			{
				if (IsTrimmed(this[i], separators)) AddPosition(ref positions, ref found, i);
			}

			if (found == 0) return SplitToSelf(1, options);
			return options != StringSplitOptions.None
				? SplitWithPostProcessing(positions, null, found, 1, count, options)
				: SplitWithoutPostProcessing(positions, null, found, 1, count);
		}

		private string[] SplitCore(string? separator, string?[]? separators, int count, StringSplitOptions options)
		{
			CheckSplitArguments(count, options);

			// no separators at all: white space
			if (separator == null && (separators == null || separators.Length == 0)) return SplitCore((char[]?)null, count, options);

			if (count <= 1 || Length == 0) return SplitToSelf(count, options);

			int[] positions = new int[16];
			int[]? lengths = null;
			int found = 0;
			int defaultLength = 0;

			if (separator != null)
			{
				if (separator.Length == 0) return SplitToSelf(1, options);

				defaultLength = separator.Length;
				int position = 0;
				while (position <= Length - defaultLength)
				{
					int index = IndexOfText(separator, position);
					if (index < 0) break;
					AddPosition(ref positions, ref found, index);
					position = index + defaultLength;
				}

				if (found == 0)
				{
					// the string itself, even when count is larger than one
					string candidate = this;
					if ((options & StringSplitOptions.TrimEntries) != 0) candidate = candidate.Trim();
					if (candidate.Length == 0 && (options & StringSplitOptions.RemoveEmptyEntries) != 0) return Array.Empty<string>();

					string[] sole = new string[1];
					sole[0] = candidate;
					return sole;
				}
			}
			else
			{
				lengths = new int[16];
				for (int i = 0; i < Length; ++i)
				{
					for (int j = 0; j != separators!.Length; ++j)
					{
						string? candidate = separators[j];
						if (candidate == null || candidate.Length == 0) continue;
						if (candidate.Length > Length - i || !StartsWithAt(candidate, i)) continue;

						if (found == lengths.Length) Array.Resize(ref lengths, found * 2);
						lengths[found] = candidate.Length;
						AddPosition(ref positions, ref found, i);
						i += candidate.Length - 1;
						break;
					}
				}

				if (found == 0) return SplitToSelf(1, options);
			}

			return options != StringSplitOptions.None
				? SplitWithPostProcessing(positions, lengths, found, defaultLength, count, options)
				: SplitWithoutPostProcessing(positions, lengths, found, defaultLength, count);
		}

		private string[] SplitWithoutPostProcessing(int[] positions, int[]? lengths, int found, int defaultLength, int count)
		{
			int current = 0;
			int index = 0;

			--count;
			int replaces = found < count ? found : count;

			// one more for what follows the last separator
			string[] result = new string[replaces + 1];

			for (int i = 0; i < replaces && current < Length; ++i)
			{
				result[index++] = Substring(current, positions[i] - current);
				current = positions[i] + (lengths == null ? defaultLength : lengths[i]);
			}

			if (current < Length && replaces >= 0)
			{
				result[index] = Substring(current);
			}
			else if (index == replaces)
			{
				// a separator at the end of the string
				result[index] = Empty;
			}

			return result;
		}

		private string[] SplitWithPostProcessing(int[] positions, int[]? lengths, int found, int defaultLength, int count, StringSplitOptions options)
		{
			bool trim = (options & StringSplitOptions.TrimEntries) != 0;
			bool removeEmpty = (options & StringSplitOptions.RemoveEmptyEntries) != 0;

			// the array may turn out to be too long
			int maximum = found < count ? found + 1 : count;
			string[] result = new string[maximum];

			int current = 0;
			int index = 0;
			int first;
			int length;

			for (int i = 0; i < found; ++i)
			{
				first = current;
				length = positions[i] - current;
				if (trim) TrimRange(ref first, ref length, null, true, true);
				if (length != 0 || !removeEmpty) result[index++] = length == 0 ? Empty : Range(first, first + length);

				current = positions[i] + (lengths == null ? defaultLength : lengths[i]);
				if (index == count - 1)
				{
					// the next entry is the last one: skip the empty entries before it
					if (removeEmpty)
					{
						while (++i < found)
						{
							first = current;
							length = positions[i] - current;
							if (trim) TrimRange(ref first, ref length, null, true, true);
							if (length != 0) break;

							current = positions[i] + (lengths == null ? defaultLength : lengths[i]);
						}
					}
					break;
				}
			}

			// what follows the last separator, which can be empty
			first = current;
			length = Length - current;
			if (trim) TrimRange(ref first, ref length, null, true, true);
			if (length != 0 || !removeEmpty) result[index++] = length == 0 ? Empty : Range(first, first + length);

			if (index != maximum) Array.Resize(ref result, index);
			return result;
		}

		// ---- concatenation and joining ----

		public static string Concat(object? arg0) => arg0?.ToString() ?? Empty;
		public static string Concat(object? arg0, object? arg1) => Concat(arg0?.ToString(), arg1?.ToString());
		public static string Concat(object? arg0, object? arg1, object? arg2) => Concat(arg0?.ToString(), arg1?.ToString(), arg2?.ToString());

		public static string Concat(params object?[] args)
		{
			if (args is null) throw new ArgumentNullException("args");
			var result = new StringBuilder();
			for (int i = 0; i != args.Length; ++i) result.Append(args[i]?.ToString());
			return result.ToString();
		}

		public static string Concat(IEnumerable<string?> values)
		{
			if (values is null) throw new ArgumentNullException("values");
			var result = new StringBuilder();
			foreach (string? value in values) result.Append(value);
			return result.ToString();
		}

		public static string Concat<T>(IEnumerable<T> values)
		{
			if (values is null) throw new ArgumentNullException("values");
			var result = new StringBuilder();
			foreach (T value in values) result.Append(value?.ToString());
			return result.ToString();
		}

		public static string Join(char separator, params string?[] value) => Join(separator.ToString(), value);
		public static string Join(string? separator, params ReadOnlySpan<string?> value) => Join(separator, value.ToArray());
		public static string Join(char separator, params ReadOnlySpan<string?> value) => Join(separator.ToString(), value.ToArray());
		public static string Join(string? separator, params ReadOnlySpan<object?> values) => Join(separator, values.ToArray());
		public static string Join(char separator, params ReadOnlySpan<object?> values) => Join(separator.ToString(), values.ToArray());
		public static string Concat(params ReadOnlySpan<string?> values) => Concat(values.ToArray());
		public static string Concat(params ReadOnlySpan<object?> args) => Concat(args.ToArray());
		public static string Format(string format, params ReadOnlySpan<object?> args) => Format(format, args.ToArray());
		public static string Format(IFormatProvider? provider, string format, params ReadOnlySpan<object?> args) => Format(provider, format, args.ToArray());
		public static string Join(char separator, params object?[] values) => Join(separator.ToString(), values);
		public static string Join(char separator, string?[] value, int startIndex, int count) => Join(separator.ToString(), value, startIndex, count);

		public static string Join(string? separator, params string?[] value)
		{
			if (value is null) throw new ArgumentNullException("value");
			return Join(separator, value, 0, value.Length);
		}

		public static string Join(string? separator, string?[] value, int startIndex, int count)
		{
			if (value is null) throw new ArgumentNullException("value");
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (startIndex > value.Length - count) throw new ArgumentOutOfRangeException("startIndex", "Index and count must refer to a location within the buffer.");
			if (count == 0) return Empty;
			if (count == 1) return value[startIndex] ?? Empty;

			var result = new StringBuilder();
			for (int i = 0; i != count; ++i)
			{
				if (i != 0) result.Append(separator);
				result.Append(value[startIndex + i]);
			}
			return result.ToString();
		}

		public static string Join(string? separator, params object?[] values)
		{
			if (values is null) throw new ArgumentNullException("values");
			if (values.Length == 0) return Empty;

			string?[] strings = new string?[values.Length];
			for (int i = 0; i != values.Length; ++i) strings[i] = values[i]?.ToString();
			return Join(separator, strings, 0, strings.Length);
		}

		public static string Join(string? separator, IEnumerable<string?> values)
		{
			if (values is null) throw new ArgumentNullException("values");

			using (IEnumerator<string?> enumerator = values.GetEnumerator())
			{
				if (!enumerator.MoveNext()) return Empty;

				string? first = enumerator.Current;
				if (!enumerator.MoveNext()) return first ?? Empty;

				StringBuilder result = new StringBuilder();
				result.Append(first);
				do
				{
					result.Append(separator);
					result.Append(enumerator.Current);
				}
				while (enumerator.MoveNext());
				return result.ToString();
			}
		}

		public static string Join<T>(char separator, IEnumerable<T> values) => Join<T>(separator.ToString(), values);

		public static string Join<T>(string? separator, IEnumerable<T> values)
		{
			if (values is null) throw new ArgumentNullException("values");

			using (IEnumerator<T> enumerator = values.GetEnumerator())
			{
				if (!enumerator.MoveNext()) return Empty;

				T current = enumerator.Current;
				string? first = current?.ToString();
				if (!enumerator.MoveNext()) return first ?? Empty;

				StringBuilder result = new StringBuilder();
				result.Append(first);
				do
				{
					result.Append(separator);
					current = enumerator.Current;
					result.Append(current?.ToString());
				}
				while (enumerator.MoveNext());
				return result.ToString();
			}
		}

		// ---- composite formatting ----

		public static string Format(string format, object? arg0) => FormatCore(null, format, new object?[] { arg0 });
		public static string Format(string format, object? arg0, object? arg1) => FormatCore(null, format, new object?[] { arg0, arg1 });
		public static string Format(string format, object? arg0, object? arg1, object? arg2) => FormatCore(null, format, new object?[] { arg0, arg1, arg2 });

		public static string Format(string format, params object?[] args)
		{
			if (args is null) throw new ArgumentNullException(format is null ? "format" : "args");
			return FormatCore(null, format, args);
		}

		public static string Format(IFormatProvider? provider, string format, object? arg0) => FormatCore(provider, format, new object?[] { arg0 });
		public static string Format(IFormatProvider? provider, string format, object? arg0, object? arg1) => FormatCore(provider, format, new object?[] { arg0, arg1 });
		public static string Format(IFormatProvider? provider, string format, object? arg0, object? arg1, object? arg2) => FormatCore(provider, format, new object?[] { arg0, arg1, arg2 });

		public static string Format(IFormatProvider? provider, string format, params object?[] args)
		{
			if (args is null) throw new ArgumentNullException(format is null ? "format" : "args");
			return FormatCore(provider, format, args);
		}

		private static void ThrowFormat(int position, string reason)
		{
			throw new FormatException("Input string was not in a correct format. Failure to parse near offset " + position.ToString() + ". " + reason);
		}

		private static char NextFormatChar(string format, ref int position)
		{
			++position;
			if ((uint)position >= (uint)format.Length) ThrowFormat(position, "Format item ends prematurely.");
			return format[position];
		}

		/// <summary>
		/// A composite format string: text with items of the form {index[,alignment][:format]} that are
		/// replaced by the arguments, and {{ and }} for braces. The syntax and the errors are those of .NET 8.
		/// An argument that is IFormattable gets the format of its item, the others are converted with ToString().
		/// </summary>
		internal static string FormatCore(IFormatProvider? provider, string format, object?[] args)
		{
			if (format is null) throw new ArgumentNullException("format");

			// exclusive limits of the index and the alignment, like in .NET
			const int IndexLimit = 1000000;
			const int WidthLimit = 1000000;

			var result = new StringBuilder();
			int position = 0;
			char c;
			while (true)
			{
				// the text up to the next item, with escaped braces
				while (true)
				{
					if ((uint)position >= (uint)format.Length) return result.ToString();

					int brace = position;
					while (brace != format.Length && format[brace] != '{' && format[brace] != '}') ++brace;

					result.Append(format, position, brace - position);
					position = brace;
					if (position == format.Length) return result.ToString();

					char braceChar = format[position];
					c = NextFormatChar(format, ref position);
					if (braceChar == c)
					{
						result.Append(c);
						++position;
						continue;
					}

					if (braceChar != '{') ThrowFormat(position, "Unexpected closing brace without a corresponding opening brace.");
					break;
				}

				// just after the opening brace: the index
				int width = 0;
				bool leftJustify = false;
				string? itemFormat = null;

				int index = c - '0';
				if ((uint)index >= 10u) ThrowFormat(position, "Expected an ASCII digit.");

				c = NextFormatChar(format, ref position);
				if (c != '}')
				{
					while (c >= '0' && c <= '9' && index < IndexLimit)
					{
						index = index * 10 + c - '0';
						c = NextFormatChar(format, ref position);
					}

					while (c == ' ') c = NextFormatChar(format, ref position);

					// the alignment
					if (c == ',')
					{
						do
						{
							c = NextFormatChar(format, ref position);
						}
						while (c == ' ');

						if (c == '-')
						{
							leftJustify = true;
							c = NextFormatChar(format, ref position);
						}

						width = c - '0';
						if ((uint)width >= 10u) ThrowFormat(position, "Expected an ASCII digit.");

						c = NextFormatChar(format, ref position);
						while (c >= '0' && c <= '9' && width < WidthLimit)
						{
							width = width * 10 + c - '0';
							c = NextFormatChar(format, ref position);
						}

						while (c == ' ') c = NextFormatChar(format, ref position);
					}

					// the format: everything up to the closing brace
					if (c != '}')
					{
						if (c != ':') ThrowFormat(position, "Format item ends prematurely.");

						int start = position + 1;
						while (true)
						{
							c = NextFormatChar(format, ref position);
							if (c == '}') break;
							if (c == '{') ThrowFormat(position, "Format item ends prematurely.");
						}

						if (position != start) itemFormat = format.Substring(start, position - start);
					}
				}

				// on the closing brace
				++position;

				if ((uint)index >= (uint)args.Length)
				{
					throw new FormatException("Index (zero based) must be greater than or equal to zero and less than the size of the argument list.");
				}

				object? arg = args[index];
				string? text;
				if (arg is IFormattable formattable) text = formattable.ToString(itemFormat, provider);
				else text = arg?.ToString();
				if (text == null) text = Empty;

				if (width <= text.Length)
				{
					result.Append(text);
				}
				else if (leftJustify)
				{
					result.Append(text);
					result.Append(' ', width - text.Length);
				}
				else
				{
					result.Append(' ', width - text.Length);
					result.Append(text);
				}
			}
		}
	}
}
