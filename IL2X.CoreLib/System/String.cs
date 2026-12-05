using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Immutable UTF-16 string. The characters are stored inline after <see cref="_firstChar"/>
	/// and are always followed by a terminating zero.
	/// </summary>
	public sealed unsafe class String : IEquatable<string>, IComparable<string>, IEnumerable<char>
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

		public static bool IsNullOrEmpty(string? value) => value == null || value._length == 0;

		// 'foreach' over a string is compiled to an index loop; the enumerator is only used through the interfaces
		public CharEnumerator GetEnumerator() => new CharEnumerator(this);

		IEnumerator<char> IEnumerable<char>.GetEnumerator() => new CharEnumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new CharEnumerator(this);

		public override string ToString() => this;

		public override bool Equals(object? obj) => obj is string other && Equals(this, other);

		public bool Equals(string? value) => Equals(this, value);

		public static bool Equals(string? a, string? b)
		{
			if ((object?)a == (object?)b) return true;
			if (a is null || b is null || a._length != b._length) return false;

			fixed (char* charsA = &a._firstChar)
			fixed (char* charsB = &b._firstChar)
			{
				for (int i = 0; i != a._length; ++i)
				{
					if (charsA[i] != charsB[i]) return false;
				}
			}
			return true;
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

		public int CompareTo(string? other) => CompareOrdinal(this, other);

		public static int CompareOrdinal(string? strA, string? strB)
		{
			if ((object?)strA == (object?)strB) return 0;
			if (strA is null) return -1;
			if (strB is null) return 1;

			int count = strA._length < strB._length ? strA._length : strB._length;
			fixed (char* charsA = &strA._firstChar)
			fixed (char* charsB = &strB._firstChar)
			{
				for (int i = 0; i != count; ++i)
				{
					int difference = charsA[i] - charsB[i];
					if (difference != 0) return difference;
				}
			}
			return strA._length - strB._length;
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
			return Concat(Concat(str0, str1), str2);
		}

		public static string Concat(string? str0, string? str1, string? str2, string? str3)
		{
			return Concat(Concat(str0, str1), Concat(str2, str3));
		}

		public static string Concat(params string?[] values)
		{
			if (values == null) throw new ArgumentNullException("values");

			int totalLength = 0;
			for (int i = 0; i != values.Length; ++i)
			{
				string? value = values[i];
				if (value != null) totalLength += value._length;
			}
			if (totalLength == 0) return Empty;

			string result = FastAllocateString(totalLength);
			fixed (char* destination = &result._firstChar)
			{
				int position = 0;
				for (int i = 0; i != values.Length; ++i)
				{
					string? value = values[i];
					if (value == null) continue;
					CopyChars(destination + position, value);
					position += value._length;
				}
			}
			return result;
		}

		public static string Concat(object? arg0) => arg0?.ToString() ?? Empty;

		public static string Concat(object? arg0, object? arg1) => Concat(arg0?.ToString(), arg1?.ToString());

		public static string Concat(object? arg0, object? arg1, object? arg2) => Concat(arg0?.ToString(), arg1?.ToString(), arg2?.ToString());

		private static void CopyChars(char* destination, string source)
		{
			fixed (char* chars = &source._firstChar)
			{
				RuntimeNative.MemoryCopy(destination, chars, (nuint)source._length * sizeof(char));
			}
		}
	}
}
