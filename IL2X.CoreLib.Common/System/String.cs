using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Immutable UTF-16 string. The characters are stored inline after <see cref="_firstChar"/>
	/// and are always followed by a terminating zero.
	///
	/// Deviations from .NET:
	/// - Only the invariant culture exists and no collation tables are linked in: the culture sensitive
	///   comparisons (StringComparison.CurrentCulture and InvariantCulture, and the members that use them by
	///   default like Compare, CompareTo, IndexOf(string), StartsWith(string) and EndsWith(string)) compare the
	///   UTF-16 code units, like the ordinal ones. This is what .NET does with InvariantGlobalization enabled.
	/// - Case mapping (ToUpper, ToLower and the comparisons that ignore case) covers ASCII and Latin-1, see Char.
	/// - Format providers are ignored, see IFormatProvider.
	/// - GetHashCode is not randomized.
	/// - Missing: normalization, Intern, Create with a SpanAction, CompositeFormat.
	/// </summary>
	public sealed unsafe partial class String : IEquatable<string>, IComparable, IComparable<string>, IEnumerable<char>
	{
		// The compiler relies on these two fields (name and order) to lay out string literals.
		private readonly int _length;
		private char _firstChar;

		public static readonly string Empty = "";

		// String constructors are never called: 'newobj' on them is redirected to the matching Ctor method.
		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char[]? value);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char[] value, int startIndex, int length);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char c, int count);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char* value);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(char* value, int startIndex, int length);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(sbyte* value);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(sbyte* value, int startIndex, int length);

		[MethodImpl(MethodImplOptions.InternalCall)]
		public extern String(ReadOnlySpan<char> value);

		private static string Ctor(char[]? value)
		{
			if (value == null || value.Length == 0) return Empty;
			return Ctor(value, 0, value.Length);
		}

		private static string Ctor(char[] value, int startIndex, int length)
		{
			if (value == null) throw new ArgumentNullException("value");
			if (startIndex < 0 || length < 0 || startIndex > value.Length - length) throw new ArgumentOutOfRangeException("startIndex");
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			fixed (char* source = &value[startIndex])
			{
				RuntimeNative.MemoryCopy(destination, source, (nuint)length * sizeof(char));
			}
			return result;
		}

		private static string Ctor(char c, int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (count == 0) return Empty;

			string result = FastAllocateString(count);
			fixed (char* destination = &result._firstChar)
			{
				for (int i = 0; i != count; ++i) destination[i] = c;
			}
			return result;
		}

		private static string Ctor(char* value)
		{
			if (value == null) return Empty;
			int length = 0;
			while (value[length] != '\0') ++length;
			return Ctor(value, 0, length);
		}

		private static string Ctor(char* value, int startIndex, int length)
		{
			if (startIndex < 0 || length < 0) throw new ArgumentOutOfRangeException("startIndex");
			if (length == 0) return Empty;
			if (value == null) throw new ArgumentNullException("value");

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			{
				RuntimeNative.MemoryCopy(destination, value + startIndex, (nuint)length * sizeof(char));
			}
			return result;
		}

		/// <summary>Decodes a zero terminated UTF-8 string, like .NET (Core) does.</summary>
		private static string Ctor(sbyte* value) => CreateFromUtf8((byte*)value);

		/// <summary>Decodes UTF-8, like .NET (Core) does.</summary>
		private static string Ctor(sbyte* value, int startIndex, int length)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex");
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (value == null)
			{
				if (length == 0) return Empty;
				throw new ArgumentNullException("value");
			}

			return Encoding.UTF8.GetString((byte*)value + startIndex, length);
		}

		private static string Ctor(ReadOnlySpan<char> value)
		{
			int length = value.Length;
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			fixed (char* source = value)
			{
				RuntimeNative.MemoryCopy(destination, source, (nuint)length * sizeof(char));
			}
			return result;
		}

		[RuntimeIntrinsic(RuntimeIntrinsics.StringAllocate)]
		internal static extern string FastAllocateString(int length);

		/// <summary>Decodes a zero terminated UTF-8 string. Invalid sequences decode to U+FFFD.</summary>
		internal static string CreateFromUtf8(byte* value)
		{
			if (value == null) return Empty;

			// first pass: count UTF-16 code units
			int length = 0;
			byte* cursor = value;
			while (*cursor != 0)
			{
				uint codePoint = DecodeUtf8(ref cursor);
				length += codePoint >= 0x10000u ? 2 : 1;
			}
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			{
				int position = 0;
				cursor = value;
				while (*cursor != 0)
				{
					uint codePoint = DecodeUtf8(ref cursor);
					if (codePoint >= 0x10000u)
					{
						codePoint -= 0x10000u;
						destination[position++] = (char)(0xD800u + (codePoint >> 10));
						destination[position++] = (char)(0xDC00u + (codePoint & 0x3FFu));
					}
					else
					{
						destination[position++] = (char)codePoint;
					}
				}
			}
			return result;
		}

		private static uint DecodeUtf8(ref byte* cursor)
		{
			uint first = *cursor++;
			if (first < 0x80u) return first;

			int continuationCount;
			uint codePoint;
			if ((first & 0xE0u) == 0xC0u) { continuationCount = 1; codePoint = first & 0x1Fu; }
			else if ((first & 0xF0u) == 0xE0u) { continuationCount = 2; codePoint = first & 0x0Fu; }
			else if ((first & 0xF8u) == 0xF0u) { continuationCount = 3; codePoint = first & 0x07u; }
			else return 0xFFFDu;

			for (int i = 0; i != continuationCount; ++i)
			{
				uint next = *cursor;
				if ((next & 0xC0u) != 0x80u) return 0xFFFDu;
				++cursor;
				codePoint = (codePoint << 6) | (next & 0x3Fu);
			}
			return codePoint > 0x10FFFFu ? 0xFFFDu : codePoint;
		}

		public int Length => _length;

		[IndexerName("Chars")]
		public char this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_length) throw new IndexOutOfRangeException();
				fixed (char* chars = &_firstChar) return chars[index];
			}
		}

		/// <summary>Reference to the first character, for pinning.</summary>
		public ref readonly char GetPinnableReference() => ref _firstChar;

		internal ref char GetRawStringData() => ref _firstChar;

		public static implicit operator ReadOnlySpan<char>(string? value)
		{
			if (value == null || value._length == 0) return default;
			return new ReadOnlySpan<char>(ref value._firstChar, value._length);
		}

		public static bool IsNullOrEmpty([System.Diagnostics.CodeAnalysis.NotNullWhen(false)] string? value) => value == null || value._length == 0;

		public static bool IsNullOrWhiteSpace([System.Diagnostics.CodeAnalysis.NotNullWhen(false)] string? value)
		{
			if (value == null) return true;

			fixed (char* chars = &value._firstChar)
			{
				for (int i = 0; i != value._length; ++i)
				{
					if (!char.IsWhiteSpace(chars[i])) return false;
				}
			}
			return true;
		}

		// 'foreach' over a string is compiled to an index loop; the enumerator is only used through the interfaces
		public CharEnumerator GetEnumerator() => new CharEnumerator(this);

		IEnumerator<char> IEnumerable<char>.GetEnumerator() => new CharEnumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new CharEnumerator(this);

		/// <summary>The Unicode scalar values of the string, one after the other; a char is one or half of one.</summary>
		public System.Text.StringRuneEnumerator EnumerateRunes() => new System.Text.StringRuneEnumerator(this);

		public override string ToString() => this;
		public string ToString(IFormatProvider? provider) => this;

		/// <summary>Strings are immutable, so this is the string itself, like in .NET.</summary>
		public object Clone() => this;

		/// <summary>A new string with the same characters.</summary>
		public static string Copy(string str)
		{
			if (str == null) throw new ArgumentNullException("str");
			if (str._length == 0) return Empty;
			fixed (char* chars = &str._firstChar) return Ctor(chars, 0, str._length);
		}

		/// <summary>A new string of the given length; the action writes its characters before anything else sees it.</summary>
		public static string Create<TState>(int length, TState state, System.Buffers.SpanAction<char, TState> action)
		{
			if (action == null) throw new ArgumentNullException("action");
			if (length <= 0)
			{
				if (length == 0) return Empty;
				throw new ArgumentOutOfRangeException("length");
			}

			string result = FastAllocateString(length);
			action(new Span<char>(ref result._firstChar, length), state);
			return result;
		}

		public static string Create(IFormatProvider? provider, [InterpolatedStringHandlerArgument("provider")] ref DefaultInterpolatedStringHandler handler)
		{
			return handler.ToStringAndClear();
		}

		public static string Create(IFormatProvider? provider, Span<char> initialBuffer, [InterpolatedStringHandlerArgument("provider", "initialBuffer")] ref DefaultInterpolatedStringHandler handler)
		{
			return handler.ToStringAndClear();
		}

		// ---- equality and comparison ----

		/// <summary>Checks the value, and tells whether the comparison ignores case (the culture is ignored, see the class).</summary>
		private static bool IgnoresCase(StringComparison comparisonType)
		{
			if ((uint)comparisonType > (uint)StringComparison.OrdinalIgnoreCase)
			{
				throw new ArgumentException("The string comparison type passed in is currently not supported.", "comparisonType");
			}
			return ((int)comparisonType & 1) != 0;
		}

		private static bool EqualsCore(char* a, char* b, int length, bool ignoreCase)
		{
			if (ignoreCase)
			{
				for (int i = 0; i != length; ++i)
				{
					char charA = a[i];
					char charB = b[i];
					if (charA != charB && char.ToUpperInvariant(charA) != char.ToUpperInvariant(charB)) return false;
				}
			}
			else
			{
				for (int i = 0; i != length; ++i)
				{
					if (a[i] != b[i]) return false;
				}
			}
			return true;
		}

		private static int CompareCore(char* a, int lengthA, char* b, int lengthB, bool ignoreCase)
		{
			int count = lengthA < lengthB ? lengthA : lengthB;
			if (ignoreCase)
			{
				for (int i = 0; i != count; ++i)
				{
					char charA = a[i];
					char charB = b[i];
					if (charA == charB) continue;

					int difference = char.ToUpperInvariant(charA) - char.ToUpperInvariant(charB);
					if (difference != 0) return difference;
				}
			}
			else
			{
				for (int i = 0; i != count; ++i)
				{
					int difference = a[i] - b[i];
					if (difference != 0) return difference;
				}
			}
			return lengthA - lengthB;
		}

		private static int IndexOfCore(char* text, int textLength, char* value, int valueLength, bool ignoreCase)
		{
			if (valueLength == 0) return 0;

			int last = textLength - valueLength;
			if (ignoreCase)
			{
				for (int i = 0; i <= last; ++i)
				{
					if (EqualsCore(text + i, value, valueLength, true)) return i;
				}
			}
			else
			{
				char first = value[0];
				for (int i = 0; i <= last; ++i)
				{
					if (text[i] == first && EqualsCore(text + i + 1, value + 1, valueLength - 1, false)) return i;
				}
			}
			return -1;
		}

		private static int LastIndexOfCore(char* text, int textLength, char* value, int valueLength, bool ignoreCase)
		{
			if (valueLength == 0) return textLength;

			for (int i = textLength - valueLength; i >= 0; --i)
			{
				if (EqualsCore(text + i, value, valueLength, ignoreCase)) return i;
			}
			return -1;
		}

		// ---- the same for texts that are not strings (MemoryExtensions) ----

		internal static bool SpanEquals(ReadOnlySpan<char> a, ReadOnlySpan<char> b, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if (a.Length != b.Length) return false;

			fixed (char* charsA = a)
			fixed (char* charsB = b)
			{
				return EqualsCore(charsA, charsB, a.Length, ignoreCase);
			}
		}

		internal static int SpanCompare(ReadOnlySpan<char> a, ReadOnlySpan<char> b, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			fixed (char* charsA = a)
			fixed (char* charsB = b)
			{
				return CompareCore(charsA, a.Length, charsB, b.Length, ignoreCase);
			}
		}

		internal static int SpanIndexOf(ReadOnlySpan<char> text, ReadOnlySpan<char> value, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			fixed (char* textChars = text)
			fixed (char* valueChars = value)
			{
				return IndexOfCore(textChars, text.Length, valueChars, value.Length, ignoreCase);
			}
		}

		internal static int SpanLastIndexOf(ReadOnlySpan<char> text, ReadOnlySpan<char> value, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			fixed (char* textChars = text)
			fixed (char* valueChars = value)
			{
				return LastIndexOfCore(textChars, text.Length, valueChars, value.Length, ignoreCase);
			}
		}

		public override bool Equals(object? obj) => obj is string other && Equals(this, other);

		public bool Equals(string? value) => Equals(this, value);

		public bool Equals(string? value, StringComparison comparisonType) => Equals(this, value, comparisonType);

		public static bool Equals(string? a, string? b)
		{
			if ((object?)a == (object?)b) return true;
			if (a is null || b is null || a._length != b._length) return false;

			fixed (char* charsA = &a._firstChar)
			fixed (char* charsB = &b._firstChar)
			{
				return EqualsCore(charsA, charsB, a._length, false);
			}
		}

		public static bool Equals(string? a, string? b, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if ((object?)a == (object?)b) return true;
			if (a is null || b is null || a._length != b._length) return false;

			fixed (char* charsA = &a._firstChar)
			fixed (char* charsB = &b._firstChar)
			{
				return EqualsCore(charsA, charsB, a._length, ignoreCase);
			}
		}

		public static bool operator ==(string? a, string? b) => Equals(a, b);
		public static bool operator !=(string? a, string? b) => !Equals(a, b);

		public override int GetHashCode()
		{
			// FNV-1a over the UTF-16 code units
			uint hash = 2166136261u;
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != _length; ++i) hash = (hash ^ chars[i]) * 16777619u;
			}
			return (int)hash;
		}

		/// <summary>A hash code that is the same for strings that are equal under the comparison.</summary>
		public int GetHashCode(StringComparison comparisonType)
		{
			if (!IgnoresCase(comparisonType)) return GetHashCode();

			uint hash = 2166136261u;
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != _length; ++i) hash = (hash ^ char.ToUpperInvariant(chars[i])) * 16777619u;
			}
			return (int)hash;
		}

		/// <summary>The hash code a string with these characters has.</summary>
		public static int GetHashCode(ReadOnlySpan<char> value)
		{
			uint hash = 2166136261u;
			for (int i = 0; i != value.Length; ++i) hash = (hash ^ value[i]) * 16777619u;
			return (int)hash;
		}

		public int CompareTo(string? strB) => Compare(this, strB, StringComparison.CurrentCulture);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is string other) return Compare(this, other, StringComparison.CurrentCulture);
			throw new ArgumentException("Object must be of type String.");
		}

		public static int Compare(string? strA, string? strB) => Compare(strA, strB, StringComparison.CurrentCulture);

		public static int Compare(string? strA, string? strB, bool ignoreCase)
		{
			return Compare(strA, strB, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
		}

		public static int Compare(string? strA, string? strB, bool ignoreCase, CultureInfo? culture)
		{
			return Compare(strA, strB, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
		}

		public static int Compare(string? strA, string? strB, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if ((object?)strA == (object?)strB) return 0;
			if (strA is null) return -1;
			if (strB is null) return 1;

			fixed (char* charsA = &strA._firstChar)
			fixed (char* charsB = &strB._firstChar)
			{
				return CompareCore(charsA, strA._length, charsB, strB._length, ignoreCase);
			}
		}

		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length)
		{
			return Compare(strA, indexA, strB, indexB, length, StringComparison.CurrentCulture);
		}

		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, bool ignoreCase)
		{
			return Compare(strA, indexA, strB, indexB, length, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
		}

		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, bool ignoreCase, CultureInfo? culture)
		{
			return Compare(strA, indexA, strB, indexB, length, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
		}

		public static int Compare(string? strA, int indexA, string? strB, int indexB, int length, StringComparison comparisonType)
		{
			bool ignoreCase = IgnoresCase(comparisonType);
			if (strA is null || strB is null)
			{
				if ((object?)strA == (object?)strB) return 0;
				return strA is null ? -1 : 1;
			}

			if (length < 0) throw new ArgumentOutOfRangeException("length", "Length cannot be less than zero.");
			if (indexA < 0 || indexB < 0) throw new ArgumentOutOfRangeException(indexA < 0 ? "indexA" : "indexB", "Index was out of range. Must be non-negative and less than the size of the collection.");

			int lengthA = strA._length - indexA;
			int lengthB = strB._length - indexB;
			if (lengthA < 0 || lengthB < 0) throw new ArgumentOutOfRangeException(lengthA < 0 ? "indexA" : "indexB", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (lengthA > length) lengthA = length;
			if (lengthB > length) lengthB = length;

			if (length == 0 || ((object)strA == (object)strB && indexA == indexB)) return 0;

			fixed (char* charsA = &strA._firstChar)
			fixed (char* charsB = &strB._firstChar)
			{
				return CompareCore(charsA + indexA, lengthA, charsB + indexB, lengthB, ignoreCase);
			}
		}

		public static int CompareOrdinal(string? strA, string? strB)
		{
			if ((object?)strA == (object?)strB) return 0;
			if (strA is null) return -1;
			if (strB is null) return 1;

			fixed (char* charsA = &strA._firstChar)
			fixed (char* charsB = &strB._firstChar)
			{
				return CompareCore(charsA, strA._length, charsB, strB._length, false);
			}
		}

		public static int CompareOrdinal(string? strA, int indexA, string? strB, int indexB, int length)
		{
			return Compare(strA, indexA, strB, indexB, length, StringComparison.Ordinal);
		}

		// ---- searching ----

		public bool Contains(char value) => IndexOf(value) >= 0;
		public bool Contains(char value, StringComparison comparisonType) => IndexOf(value, comparisonType) >= 0;

		public bool Contains(string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return IndexOf(value, 0, _length, StringComparison.Ordinal) >= 0;
		}

		public bool Contains(string value, StringComparison comparisonType) => IndexOf(value, 0, _length, comparisonType) >= 0;

		public bool StartsWith(char value) => _length != 0 && _firstChar == value;

		public bool StartsWith(string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return StartsWith(value, StringComparison.CurrentCulture);
		}

		public bool StartsWith(string value, bool ignoreCase, CultureInfo? culture)
		{
			return StartsWith(value, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
		}

		public bool StartsWith(string value, StringComparison comparisonType)
		{
			if (value == null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);
			if (value._length > _length) return false;

			fixed (char* chars = &_firstChar)
			fixed (char* valueChars = &value._firstChar)
			{
				return EqualsCore(chars, valueChars, value._length, ignoreCase);
			}
		}

		public bool EndsWith(char value)
		{
			if (_length == 0) return false;
			fixed (char* chars = &_firstChar) return chars[_length - 1] == value;
		}

		public bool EndsWith(string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return EndsWith(value, StringComparison.CurrentCulture);
		}

		public bool EndsWith(string value, bool ignoreCase, CultureInfo? culture)
		{
			return EndsWith(value, ignoreCase ? StringComparison.CurrentCultureIgnoreCase : StringComparison.CurrentCulture);
		}

		public bool EndsWith(string value, StringComparison comparisonType)
		{
			if (value == null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);
			if (value._length > _length) return false;

			fixed (char* chars = &_firstChar)
			fixed (char* valueChars = &value._firstChar)
			{
				return EqualsCore(chars + (_length - value._length), valueChars, value._length, ignoreCase);
			}
		}

		public int IndexOf(char value)
		{
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != _length; ++i)
				{
					if (chars[i] == value) return i;
				}
			}
			return -1;
		}

		public int IndexOf(char value, int startIndex) => IndexOf(value, startIndex, _length - startIndex);

		public int IndexOf(char value, int startIndex, int count)
		{
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(_length - startIndex)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");

			int end = startIndex + count;
			fixed (char* chars = &_firstChar)
			{
				for (int i = startIndex; i != end; ++i)
				{
					if (chars[i] == value) return i;
				}
			}
			return -1;
		}

		public int IndexOf(char value, StringComparison comparisonType)
		{
			if (!IgnoresCase(comparisonType)) return IndexOf(value);

			char upper = char.ToUpperInvariant(value);
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != _length; ++i)
				{
					if (char.ToUpperInvariant(chars[i]) == upper) return i;
				}
			}
			return -1;
		}

		public int IndexOf(string value) => IndexOf(value, 0, _length, StringComparison.CurrentCulture);
		public int IndexOf(string value, int startIndex) => IndexOf(value, startIndex, _length - startIndex, StringComparison.CurrentCulture);
		public int IndexOf(string value, int startIndex, int count) => IndexOf(value, startIndex, count, StringComparison.CurrentCulture);
		public int IndexOf(string value, StringComparison comparisonType) => IndexOf(value, 0, _length, comparisonType);
		public int IndexOf(string value, int startIndex, StringComparison comparisonType) => IndexOf(value, startIndex, _length - startIndex, comparisonType);

		public int IndexOf(string value, int startIndex, int count, StringComparison comparisonType)
		{
			if (value == null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(_length - startIndex)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");

			fixed (char* chars = &_firstChar)
			fixed (char* valueChars = &value._firstChar)
			{
				int index = IndexOfCore(chars + startIndex, count, valueChars, value._length, ignoreCase);
				return index < 0 ? index : index + startIndex;
			}
		}

		public int IndexOfAny(char[] anyOf)
		{
			if (anyOf == null) throw new ArgumentNullException("anyOf");
			return IndexOfAny(anyOf, 0, _length);
		}

		public int IndexOfAny(char[] anyOf, int startIndex)
		{
			if (anyOf == null) throw new ArgumentNullException("anyOf");
			return IndexOfAny(anyOf, startIndex, _length - startIndex);
		}

		public int IndexOfAny(char[] anyOf, int startIndex, int count)
		{
			if (anyOf == null) throw new ArgumentNullException("anyOf");
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
			if ((uint)count > (uint)(_length - startIndex)) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");

			int end = startIndex + count;
			fixed (char* chars = &_firstChar)
			{
				for (int i = startIndex; i != end; ++i)
				{
					char c = chars[i];
					for (int j = 0; j != anyOf.Length; ++j)
					{
						if (anyOf[j] == c) return i;
					}
				}
			}
			return -1;
		}

		public int LastIndexOf(char value)
		{
			fixed (char* chars = &_firstChar)
			{
				for (int i = _length - 1; i >= 0; --i)
				{
					if (chars[i] == value) return i;
				}
			}
			return -1;
		}

		public int LastIndexOf(char value, int startIndex) => LastIndexOf(value, startIndex, startIndex + 1);

		/// <summary>Searches backwards from startIndex over count characters.</summary>
		public int LastIndexOf(char value, int startIndex, int count)
		{
			if (_length == 0) return -1;
			if ((uint)startIndex >= (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if ((uint)count > (uint)startIndex + 1) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");

			int end = startIndex - count;
			fixed (char* chars = &_firstChar)
			{
				for (int i = startIndex; i != end; --i)
				{
					if (chars[i] == value) return i;
				}
			}
			return -1;
		}

		public int LastIndexOf(string value) => LastIndexOf(value, _length - 1, _length, StringComparison.CurrentCulture);
		public int LastIndexOf(string value, int startIndex) => LastIndexOf(value, startIndex, startIndex + 1, StringComparison.CurrentCulture);
		public int LastIndexOf(string value, int startIndex, int count) => LastIndexOf(value, startIndex, count, StringComparison.CurrentCulture);
		public int LastIndexOf(string value, StringComparison comparisonType) => LastIndexOf(value, _length - 1, _length, comparisonType);
		public int LastIndexOf(string value, int startIndex, StringComparison comparisonType) => LastIndexOf(value, startIndex, startIndex + 1, comparisonType);

		/// <summary>
		/// Searches backwards from startIndex over count characters. Like in .NET (5 and later) an empty value is
		/// found after the last character that is searched.
		/// </summary>
		public int LastIndexOf(string value, int startIndex, int count, StringComparison comparisonType)
		{
			if (value == null) throw new ArgumentNullException("value");
			bool ignoreCase = IgnoresCase(comparisonType);

			if ((uint)startIndex >= (uint)_length)
			{
				if (startIndex == -1 && _length == 0)
				{
					count = 0;
				}
				else if (startIndex == _length)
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
			if (count < 0 || startIndex < 0 || startIndex > _length - count)
			{
				throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");
			}

			fixed (char* chars = &_firstChar)
			fixed (char* valueChars = &value._firstChar)
			{
				int index = LastIndexOfCore(chars + startIndex, count, valueChars, value._length, ignoreCase);
				return index < 0 ? index : index + startIndex;
			}
		}

		public int LastIndexOfAny(char[] anyOf)
		{
			if (anyOf == null) throw new ArgumentNullException("anyOf");
			return LastIndexOfAny(anyOf, _length - 1, _length);
		}

		public int LastIndexOfAny(char[] anyOf, int startIndex)
		{
			if (anyOf == null) throw new ArgumentNullException("anyOf");
			return LastIndexOfAny(anyOf, startIndex, startIndex + 1);
		}

		public int LastIndexOfAny(char[] anyOf, int startIndex, int count)
		{
			if (anyOf == null) throw new ArgumentNullException("anyOf");
			if (_length == 0) return -1;
			if ((uint)startIndex >= (uint)_length) throw new ArgumentOutOfRangeException("startIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count < 0 || count - 1 > startIndex) throw new ArgumentOutOfRangeException("count", "Count must be positive and count must refer to a location within the string/array/collection.");

			int end = startIndex - count;
			fixed (char* chars = &_firstChar)
			{
				for (int i = startIndex; i != end; --i)
				{
					char c = chars[i];
					for (int j = 0; j != anyOf.Length; ++j)
					{
						if (anyOf[j] == c) return i;
					}
				}
			}
			return -1;
		}

		// ---- parts ----

		public string Substring(int startIndex) => Substring(startIndex, _length - startIndex);

		public string Substring(int startIndex, int length)
		{
			if (startIndex < 0 || startIndex > _length) throw new ArgumentOutOfRangeException("startIndex");
			if (length < 0 || startIndex > _length - length) throw new ArgumentOutOfRangeException("length");
			if (length == 0) return Empty;
			if (length == _length) return this;

			fixed (char* chars = &_firstChar) return Ctor(chars, startIndex, length);
		}

		public char[] ToCharArray()
		{
			char[] result = new char[_length];
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != _length; ++i) result[i] = chars[i];
			}
			return result;
		}

		public char[] ToCharArray(int startIndex, int length)
		{
			if (startIndex < 0 || startIndex > _length || startIndex > _length - length) throw new ArgumentOutOfRangeException("startIndex");
			if (length < 0) throw new ArgumentOutOfRangeException("length");

			char[] result = new char[length];
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != length; ++i) result[i] = chars[startIndex + i];
			}
			return result;
		}

		public void CopyTo(int sourceIndex, char[] destination, int destinationIndex, int count)
		{
			if (destination == null) throw new ArgumentNullException("destination");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (sourceIndex < 0) throw new ArgumentOutOfRangeException("sourceIndex", "Index was out of range. Must be non-negative and less than the size of the collection.");
			if (count > _length - sourceIndex) throw new ArgumentOutOfRangeException("sourceIndex", "Index and count must refer to a location within the string.");
			if (destinationIndex < 0 || destinationIndex > destination.Length - count) throw new ArgumentOutOfRangeException("destinationIndex", "Destination array is not long enough to copy all the items in the collection. Check array index and length.");
			if (count == 0) return;

			fixed (char* chars = &_firstChar)
			fixed (char* target = &destination[destinationIndex])
			{
				RuntimeNative.MemoryCopy(target, chars + sourceIndex, (nuint)count * sizeof(char));
			}
		}

		public void CopyTo(Span<char> destination)
		{
			if (_length > destination.Length) throw new ArgumentException("Destination is too short.", "destination");
			TryCopyTo(destination);
		}

		public bool TryCopyTo(Span<char> destination)
		{
			if (_length > destination.Length) return false;
			if (_length == 0) return true;

			fixed (char* chars = &_firstChar)
			fixed (char* target = destination)
			{
				RuntimeNative.MemoryCopy(target, chars, (nuint)_length * sizeof(char));
			}
			return true;
		}

		// ---- changes ----

		public string Insert(int startIndex, string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex");
			if (value._length == 0) return this;
			if (_length == 0) return value;

			string result = FastAllocateString(_length + value._length);
			fixed (char* destination = &result._firstChar)
			fixed (char* chars = &_firstChar)
			fixed (char* valueChars = &value._firstChar)
			{
				RuntimeNative.MemoryCopy(destination, chars, (nuint)startIndex * sizeof(char));
				RuntimeNative.MemoryCopy(destination + startIndex, valueChars, (nuint)value._length * sizeof(char));
				RuntimeNative.MemoryCopy(destination + startIndex + value._length, chars + startIndex, (nuint)(_length - startIndex) * sizeof(char));
			}
			return result;
		}

		public string Remove(int startIndex)
		{
			if ((uint)startIndex > (uint)_length) throw new ArgumentOutOfRangeException("startIndex", startIndex < 0 ? "StartIndex cannot be less than zero." : "startIndex must be less than length of string.");
			return Substring(0, startIndex);
		}

		public string Remove(int startIndex, int count)
		{
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (count > _length - startIndex) throw new ArgumentOutOfRangeException("count", "Index and count must refer to a location within the string.");
			if (count == 0) return this;

			int length = _length - count;
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			fixed (char* chars = &_firstChar)
			{
				RuntimeNative.MemoryCopy(destination, chars, (nuint)startIndex * sizeof(char));
				RuntimeNative.MemoryCopy(destination + startIndex, chars + startIndex + count, (nuint)(length - startIndex) * sizeof(char));
			}
			return result;
		}

		public string Replace(char oldChar, char newChar)
		{
			if (oldChar == newChar) return this;

			int first = IndexOf(oldChar);
			if (first < 0) return this;

			string result = FastAllocateString(_length);
			fixed (char* destination = &result._firstChar)
			fixed (char* chars = &_firstChar)
			{
				RuntimeNative.MemoryCopy(destination, chars, (nuint)first * sizeof(char));
				for (int i = first; i != _length; ++i)
				{
					char c = chars[i];
					destination[i] = c == oldChar ? newChar : c;
				}
			}
			return result;
		}

		public string Replace(string oldValue, string? newValue) => ReplaceCore(oldValue, newValue, false);

		public string Replace(string oldValue, string? newValue, StringComparison comparisonType)
		{
			return ReplaceCore(oldValue, newValue, IgnoresCase(comparisonType));
		}

		public string Replace(string oldValue, string? newValue, bool ignoreCase, CultureInfo? culture)
		{
			return ReplaceCore(oldValue, newValue, ignoreCase);
		}

		private string ReplaceCore(string oldValue, string? newValue, bool ignoreCase)
		{
			if (oldValue == null) throw new ArgumentNullException("oldValue");
			if (oldValue._length == 0) throw new ArgumentException("The value cannot be an empty string.", "oldValue");
			if (newValue == null) newValue = Empty;

			fixed (char* chars = &_firstChar)
			fixed (char* oldChars = &oldValue._firstChar)
			fixed (char* newChars = &newValue._firstChar)
			{
				// where the value occurs
				int[] positions = new int[8];
				int count = 0;
				int position = 0;
				while (position <= _length - oldValue._length)
				{
					int index = IndexOfCore(chars + position, _length - position, oldChars, oldValue._length, ignoreCase);
					if (index < 0) break;

					if (count == positions.Length) Array.Resize(ref positions, count * 2);
					positions[count++] = position + index;
					position += index + oldValue._length;
				}
				if (count == 0) return this;

				long length = _length + (long)(newValue._length - oldValue._length) * count;
				if (length > int.MaxValue) throw new OutOfMemoryException();
				if (length == 0) return Empty;

				string result = FastAllocateString((int)length);
				fixed (char* destination = &result._firstChar)
				{
					char* target = destination;
					position = 0;
					for (int i = 0; i != count; ++i)
					{
						int unchanged = positions[i] - position;
						RuntimeNative.MemoryCopy(target, chars + position, (nuint)unchanged * sizeof(char));
						target += unchanged;
						RuntimeNative.MemoryCopy(target, newChars, (nuint)newValue._length * sizeof(char));
						target += newValue._length;
						position = positions[i] + oldValue._length;
					}
					RuntimeNative.MemoryCopy(target, chars + position, (nuint)(_length - position) * sizeof(char));
				}
				return result;
			}
		}

		public string PadLeft(int totalWidth) => PadLeft(totalWidth, ' ');

		public string PadLeft(int totalWidth, char paddingChar)
		{
			if (totalWidth < 0) throw new ArgumentOutOfRangeException("totalWidth", "Non-negative number required.");

			int padding = totalWidth - _length;
			if (padding <= 0) return this;

			string result = FastAllocateString(totalWidth);
			fixed (char* destination = &result._firstChar)
			{
				for (int i = 0; i != padding; ++i) destination[i] = paddingChar;
				CopyChars(destination + padding, this);
			}
			return result;
		}

		public string PadRight(int totalWidth) => PadRight(totalWidth, ' ');

		public string PadRight(int totalWidth, char paddingChar)
		{
			if (totalWidth < 0) throw new ArgumentOutOfRangeException("totalWidth", "Non-negative number required.");

			int padding = totalWidth - _length;
			if (padding <= 0) return this;

			string result = FastAllocateString(totalWidth);
			fixed (char* destination = &result._firstChar)
			{
				CopyChars(destination, this);
				for (int i = _length; i != totalWidth; ++i) destination[i] = paddingChar;
			}
			return result;
		}

		public string ToLower() => ChangeCase(false);
		public string ToLower(CultureInfo? culture) => ChangeCase(false);
		public string ToLowerInvariant() => ChangeCase(false);
		public string ToUpper() => ChangeCase(true);
		public string ToUpper(CultureInfo? culture) => ChangeCase(true);
		public string ToUpperInvariant() => ChangeCase(true);

		private string ChangeCase(bool upper)
		{
			fixed (char* chars = &_firstChar)
			{
				// the string itself when nothing changes, like in .NET
				int first = 0;
				for (; first != _length; ++first)
				{
					char c = chars[first];
					if ((upper ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c)) != c) break;
				}
				if (first == _length) return this;

				string result = FastAllocateString(_length);
				fixed (char* destination = &result._firstChar)
				{
					RuntimeNative.MemoryCopy(destination, chars, (nuint)first * sizeof(char));
					if (upper)
					{
						for (int i = first; i != _length; ++i) destination[i] = char.ToUpperInvariant(chars[i]);
					}
					else
					{
						for (int i = first; i != _length; ++i) destination[i] = char.ToLowerInvariant(chars[i]);
					}
				}
				return result;
			}
		}

		// ---- trimming ----

		public string Trim() => TrimCore(null, 0, true, true);
		public string Trim(char trimChar) => TrimCore(&trimChar, 1, true, true);
		public string TrimStart() => TrimCore(null, 0, true, false);
		public string TrimStart(char trimChar) => TrimCore(&trimChar, 1, true, false);
		public string TrimEnd() => TrimCore(null, 0, false, true);
		public string TrimEnd(char trimChar) => TrimCore(&trimChar, 1, false, true);

		/// <summary>Removes the characters at both ends; white space when there are none.</summary>
		public string Trim(params char[]? trimChars) => TrimCore(trimChars, true, true);
		public string TrimStart(params char[]? trimChars) => TrimCore(trimChars, true, false);
		public string TrimEnd(params char[]? trimChars) => TrimCore(trimChars, false, true);

		private string TrimCore(char[]? trimChars, bool start, bool end)
		{
			if (trimChars == null || trimChars.Length == 0) return TrimCore(null, 0, start, end);
			fixed (char* characters = &trimChars[0]) return TrimCore(characters, trimChars.Length, start, end);
		}

		private string TrimCore(char* trimChars, int trimCharCount, bool start, bool end)
		{
			int first = 0;
			int length = _length;
			fixed (char* chars = &_firstChar)
			{
				TrimRange(chars, ref first, ref length, trimChars, trimCharCount, start, end);
				if (length == _length) return this;
				return length == 0 ? Empty : Ctor(chars, first, length);
			}
		}

		/// <summary>Shrinks a range of characters by the ones to trim (white space when there are none) at its ends.</summary>
		private static void TrimRange(char* chars, ref int first, ref int length, char* trimChars, int trimCharCount, bool start, bool end)
		{
			int last = first + length - 1;
			if (start)
			{
				while (first <= last && IsTrimmed(chars[first], trimChars, trimCharCount)) ++first;
			}
			if (end)
			{
				while (last >= first && IsTrimmed(chars[last], trimChars, trimCharCount)) --last;
			}
			length = last - first + 1;
		}

		private static bool IsTrimmed(char c, char* trimChars, int trimCharCount)
		{
			if (trimCharCount == 0) return char.IsWhiteSpace(c);
			for (int i = 0; i != trimCharCount; ++i)
			{
				if (trimChars[i] == c) return true;
			}
			return false;
		}

		// ---- splitting: the behavior of .NET, including how count and the options interact ----

		public string[] Split(char separator, StringSplitOptions options = StringSplitOptions.None) => SplitCore(&separator, 1, int.MaxValue, options);
		public string[] Split(char separator, int count, StringSplitOptions options = StringSplitOptions.None) => SplitCore(&separator, 1, count, options);

		/// <summary>Splits at every one of the characters; at white space when there are none.</summary>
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
			if ((options & StringSplitOptions.RemoveEmptyEntries) != 0 && candidate._length == 0) count = 0;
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
			if (separators == null || separators.Length == 0) return SplitCore(null, 0, count, options);
			fixed (char* characters = &separators[0]) return SplitCore(characters, separators.Length, count, options);
		}

		private string[] SplitCore(char* separators, int separatorCount, int count, StringSplitOptions options)
		{
			CheckSplitArguments(count, options);
			if (count <= 1 || _length == 0) return SplitToSelf(count, options);

			// splitting at white space trims the entries already, when all of the string is looked at
			if (separatorCount == 0 && count > _length) options &= ~StringSplitOptions.TrimEntries;

			int[] positions = new int[16];
			int found = 0;
			fixed (char* chars = &_firstChar)
			{
				for (int i = 0; i != _length; ++i)
				{
					if (IsTrimmed(chars[i], separators, separatorCount)) AddPosition(ref positions, ref found, i);
				}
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
			if (separator == null && (separators == null || separators.Length == 0)) return SplitCore(null, 0, count, options);

			if (count <= 1 || _length == 0) return SplitToSelf(count, options);

			int[] positions = new int[16];
			int[]? lengths = null;
			int found = 0;
			int defaultLength = 0;

			fixed (char* chars = &_firstChar)
			{
				if (separator != null)
				{
					if (separator._length == 0) return SplitToSelf(1, options);

					defaultLength = separator._length;
					fixed (char* separatorChars = &separator._firstChar)
					{
						int position = 0;
						while (position <= _length - defaultLength)
						{
							int index = IndexOfCore(chars + position, _length - position, separatorChars, defaultLength, false);
							if (index < 0) break;
							AddPosition(ref positions, ref found, position + index);
							position += index + defaultLength;
						}
					}

					if (found == 0)
					{
						// the string itself, even when count is larger than one
						string candidate = this;
						if ((options & StringSplitOptions.TrimEntries) != 0) candidate = candidate.Trim();
						if (candidate._length == 0 && (options & StringSplitOptions.RemoveEmptyEntries) != 0) return Array.Empty<string>();

						string[] sole = new string[1];
						sole[0] = candidate;
						return sole;
					}
				}
				else
				{
					lengths = new int[16];
					for (int i = 0; i < _length; ++i)
					{
						for (int j = 0; j != separators!.Length; ++j)
						{
							string? candidate = separators[j];
							if (candidate == null || candidate._length == 0) continue;
							if (chars[i] != candidate._firstChar || candidate._length > _length - i) continue;

							bool matches;
							fixed (char* candidateChars = &candidate._firstChar)
							{
								matches = EqualsCore(chars + i, candidateChars, candidate._length, false);
							}
							if (!matches) continue;

							if (found == lengths.Length) Array.Resize(ref lengths, found * 2);
							lengths[found] = candidate._length;
							AddPosition(ref positions, ref found, i);
							i += candidate._length - 1;
							break;
						}
					}

					if (found == 0) return SplitToSelf(1, options);
				}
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

			for (int i = 0; i < replaces && current < _length; ++i)
			{
				result[index++] = Substring(current, positions[i] - current);
				current = positions[i] + (lengths == null ? defaultLength : lengths[i]);
			}

			if (current < _length && replaces >= 0)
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

			fixed (char* chars = &_firstChar)
			{
				int first;
				int length;

				for (int i = 0; i < found; ++i)
				{
					first = current;
					length = positions[i] - current;
					if (trim) TrimRange(chars, ref first, ref length, null, 0, true, true);
					if (length != 0 || !removeEmpty) result[index++] = length == 0 ? Empty : Ctor(chars, first, length);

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
								if (trim) TrimRange(chars, ref first, ref length, null, 0, true, true);
								if (length != 0) break;

								current = positions[i] + (lengths == null ? defaultLength : lengths[i]);
							}
						}
						break;
					}
				}

				// what follows the last separator, which can be empty
				first = current;
				length = _length - current;
				if (trim) TrimRange(chars, ref first, ref length, null, 0, true, true);
				if (length != 0 || !removeEmpty) result[index++] = length == 0 ? Empty : Ctor(chars, first, length);
			}

			if (index != maximum) Array.Resize(ref result, index);
			return result;
		}

		// ---- concatenation ----

		public static string Concat(string? str0, string? str1)
		{
			if (IsNullOrEmpty(str0)) return str1 ?? Empty;
			if (IsNullOrEmpty(str1)) return str0!;

			string result = FastAllocateString(str0!._length + str1!._length);
			fixed (char* destination = &result._firstChar)
			{
				CopyChars(destination, str0);
				CopyChars(destination + str0._length, str1);
			}
			return result;
		}

		public static string Concat(string? str0, string? str1, string? str2)
		{
			if (IsNullOrEmpty(str0)) return Concat(str1, str2);
			if (IsNullOrEmpty(str1)) return Concat(str0, str2);
			if (IsNullOrEmpty(str2)) return Concat(str0, str1);

			string result = FastAllocateString(str0!._length + str1!._length + str2!._length);
			fixed (char* destination = &result._firstChar)
			{
				CopyChars(destination, str0);
				CopyChars(destination + str0._length, str1);
				CopyChars(destination + str0._length + str1._length, str2);
			}
			return result;
		}

		public static string Concat(string? str0, string? str1, string? str2, string? str3)
		{
			if (IsNullOrEmpty(str0)) return Concat(str1, str2, str3);
			if (IsNullOrEmpty(str1)) return Concat(str0, str2, str3);
			if (IsNullOrEmpty(str2)) return Concat(str0, str1, str3);
			if (IsNullOrEmpty(str3)) return Concat(str0, str1, str2);

			string result = FastAllocateString(str0!._length + str1!._length + str2!._length + str3!._length);
			fixed (char* destination = &result._firstChar)
			{
				char* target = destination;
				CopyChars(target, str0);
				target += str0._length;
				CopyChars(target, str1);
				target += str1._length;
				CopyChars(target, str2);
				target += str2._length;
				CopyChars(target, str3);
			}
			return result;
		}

		public static string Concat(params string?[] values)
		{
			if (values == null) throw new ArgumentNullException("values");
			return JoinCore(null, 0, values, 0, values.Length);
		}

		public static string Concat(params ReadOnlySpan<string?> values)
		{
			string?[] strings = values.ToArray();
			return JoinCore(null, 0, strings, 0, strings.Length);
		}

		public static string Concat(params ReadOnlySpan<object?> args) => Concat(args.ToArray());

		public static string Concat(object? arg0) => arg0?.ToString() ?? Empty;

		public static string Concat(object? arg0, object? arg1) => Concat(arg0?.ToString(), arg1?.ToString());

		public static string Concat(object? arg0, object? arg1, object? arg2) => Concat(arg0?.ToString(), arg1?.ToString(), arg2?.ToString());

		public static string Concat(params object?[] args)
		{
			if (args == null) throw new ArgumentNullException("args");
			if (args.Length <= 1) return args.Length == 0 ? Empty : args[0]?.ToString() ?? Empty;

			string?[] strings = new string?[args.Length];
			for (int i = 0; i != args.Length; ++i) strings[i] = args[i]?.ToString();
			return JoinCore(null, 0, strings, 0, strings.Length);
		}

		public static string Concat(IEnumerable<string?> values)
		{
			if (values == null) throw new ArgumentNullException("values");

			StringBuilder result = new StringBuilder();
			using (IEnumerator<string?> enumerator = values.GetEnumerator())
			{
				while (enumerator.MoveNext()) result.Append(enumerator.Current);
			}
			return result.ToString();
		}

		public static string Concat<T>(IEnumerable<T> values)
		{
			if (values == null) throw new ArgumentNullException("values");

			StringBuilder result = new StringBuilder();
			using (IEnumerator<T> enumerator = values.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					T current = enumerator.Current;
					result.Append(current?.ToString());
				}
			}
			return result.ToString();
		}

		public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1)
		{
			int length = str0.Length + str1.Length;
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			{
				CopyChars(destination, str0);
				CopyChars(destination + str0.Length, str1);
			}
			return result;
		}

		public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1, ReadOnlySpan<char> str2)
		{
			int length = str0.Length + str1.Length + str2.Length;
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			{
				CopyChars(destination, str0);
				CopyChars(destination + str0.Length, str1);
				CopyChars(destination + str0.Length + str1.Length, str2);
			}
			return result;
		}

		public static string Concat(ReadOnlySpan<char> str0, ReadOnlySpan<char> str1, ReadOnlySpan<char> str2, ReadOnlySpan<char> str3)
		{
			int length = str0.Length + str1.Length + str2.Length + str3.Length;
			if (length == 0) return Empty;

			string result = FastAllocateString(length);
			fixed (char* destination = &result._firstChar)
			{
				CopyChars(destination, str0);
				CopyChars(destination + str0.Length, str1);
				CopyChars(destination + str0.Length + str1.Length, str2);
				CopyChars(destination + str0.Length + str1.Length + str2.Length, str3);
			}
			return result;
		}

		private static void CopyChars(char* destination, string source)
		{
			fixed (char* chars = &source._firstChar)
			{
				RuntimeNative.MemoryCopy(destination, chars, (nuint)source._length * sizeof(char));
			}
		}

		private static void CopyChars(char* destination, ReadOnlySpan<char> source)
		{
			if (source.Length == 0) return;
			fixed (char* chars = source)
			{
				RuntimeNative.MemoryCopy(destination, chars, (nuint)source.Length * sizeof(char));
			}
		}

		// ---- joining ----

		public static string Join(char separator, params string?[] value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return JoinCore(&separator, 1, value, 0, value.Length);
		}

		public static string Join(char separator, string?[] value, int startIndex, int count)
		{
			CheckJoinArguments(value, startIndex, count);
			return JoinCore(&separator, 1, value, startIndex, count);
		}

		public static string Join(string? separator, params string?[] value)
		{
			if (value == null) throw new ArgumentNullException("value");
			return Join(separator, value, 0, value.Length);
		}

		public static string Join(string? separator, params ReadOnlySpan<string?> value) => Join(separator, value.ToArray());
		public static string Join(char separator, params ReadOnlySpan<string?> value) => Join(separator, value.ToArray());
		public static string Join(string? separator, params ReadOnlySpan<object?> values) => JoinObjects(separator, values.ToArray());
		public static string Join(char separator, params ReadOnlySpan<object?> values) => JoinObjects(new string(separator, 1), values.ToArray());

		public static string Join(string? separator, string?[] value, int startIndex, int count)
		{
			CheckJoinArguments(value, startIndex, count);
			if (separator == null) return JoinCore(null, 0, value, startIndex, count);
			fixed (char* separatorChars = &separator._firstChar) return JoinCore(separatorChars, separator._length, value, startIndex, count);
		}

		private static void CheckJoinArguments(string?[] value, int startIndex, int count)
		{
			if (value == null) throw new ArgumentNullException("value");
			if (startIndex < 0) throw new ArgumentOutOfRangeException("startIndex", "StartIndex cannot be less than zero.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Count cannot be less than zero.");
			if (startIndex > value.Length - count) throw new ArgumentOutOfRangeException("startIndex", "Index and count must refer to a location within the buffer.");
		}

		private static string JoinCore(char* separator, int separatorLength, string?[] values, int startIndex, int count)
		{
			if (count == 0) return Empty;

			long total = (long)separatorLength * (count - 1);
			for (int i = 0; i != count; ++i)
			{
				string? value = values[startIndex + i];
				if (value != null) total += value._length;
			}
			if (total > int.MaxValue) throw new OutOfMemoryException();
			if (total == 0) return Empty;

			string result = FastAllocateString((int)total);
			fixed (char* destination = &result._firstChar)
			{
				char* target = destination;
				for (int i = 0; i != count; ++i)
				{
					if (i != 0 && separatorLength != 0)
					{
						if (separatorLength == 1) *target = *separator;
						else RuntimeNative.MemoryCopy(target, separator, (nuint)separatorLength * sizeof(char));
						target += separatorLength;
					}

					string? value = values[startIndex + i];
					if (value == null) continue;
					CopyChars(target, value);
					target += value._length;
				}
			}
			return result;
		}

		public static string Join(char separator, params object?[] values) => JoinObjects(new string(separator, 1), values);
		public static string Join(string? separator, params object?[] values) => JoinObjects(separator, values);

		private static string JoinObjects(string? separator, object?[] values)
		{
			if (values == null) throw new ArgumentNullException("values");
			if (values.Length == 0) return Empty;

			string?[] strings = new string?[values.Length];
			for (int i = 0; i != values.Length; ++i) strings[i] = values[i]?.ToString();
			return Join(separator, strings, 0, strings.Length);
		}

		public static string Join(string? separator, IEnumerable<string?> values)
		{
			if (values == null) throw new ArgumentNullException("values");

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

		public static string Join<T>(char separator, IEnumerable<T> values) => Join<T>(new string(separator, 1), values);

		public static string Join<T>(string? separator, IEnumerable<T> values)
		{
			if (values == null) throw new ArgumentNullException("values");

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

		// ---- composite formatting, see StringBuilder.AppendFormat ----

		public static string Format(string format, object? arg0) => FormatCore(null, format, new object?[] { arg0 });
		public static string Format(string format, object? arg0, object? arg1) => FormatCore(null, format, new object?[] { arg0, arg1 });
		public static string Format(string format, object? arg0, object? arg1, object? arg2) => FormatCore(null, format, new object?[] { arg0, arg1, arg2 });

		public static string Format(string format, params object?[] args)
		{
			if (args == null) throw new ArgumentNullException(format == null ? "format" : "args");
			return FormatCore(null, format, args);
		}

		public static string Format(IFormatProvider? provider, string format, object? arg0) => FormatCore(provider, format, new object?[] { arg0 });
		public static string Format(IFormatProvider? provider, string format, object? arg0, object? arg1) => FormatCore(provider, format, new object?[] { arg0, arg1 });
		public static string Format(IFormatProvider? provider, string format, object? arg0, object? arg1, object? arg2) => FormatCore(provider, format, new object?[] { arg0, arg1, arg2 });

		public static string Format(IFormatProvider? provider, string format, params object?[] args)
		{
			if (args == null) throw new ArgumentNullException(format == null ? "format" : "args");
			return FormatCore(provider, format, args);
		}

		// what the C# compiler calls for more than three arguments since C# 13
		public static string Format(string format, params ReadOnlySpan<object?> args) => FormatCore(null, format, args.ToArray());
		public static string Format(IFormatProvider? provider, string format, params ReadOnlySpan<object?> args) => FormatCore(provider, format, args.ToArray());

		private static string FormatCore(IFormatProvider? provider, string format, object?[] args)
		{
			if (format == null) throw new ArgumentNullException("format");

			StringBuilder result = new StringBuilder(format._length + args.Length * 8);
			result.AppendFormatCore(provider, format, args);
			return result.ToString();
		}
	}
}
