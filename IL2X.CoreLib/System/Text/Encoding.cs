using IL2X.Runtime;

namespace System.Text
{
	/// <summary>
	/// Converts between text and bytes.
	///
	/// Deviation from .NET: only ASCII and UTF-8 exist, there are no encoders, decoders, fallbacks, preambles or
	/// code pages, and the encodings are not configurable: characters that cannot be converted become '?'
	/// (ASCII) or U+FFFD, which is what the encodings of .NET do by default.
	/// </summary>
	public abstract unsafe class Encoding
	{
		private static Encoding? s_ascii;
		private static Encoding? s_utf8;

		// Created on first use. Two threads may both create one; the instances have no state, so either will do.
		public static Encoding ASCII => s_ascii ??= new ASCIIEncoding();
		public static Encoding UTF8 => s_utf8 ??= new UTF8Encoding();

		/// <summary>UTF-8, like on .NET (Core).</summary>
		public static Encoding Default => UTF8;

		public abstract string EncodingName { get; }
		public abstract string WebName { get; }

		/// <summary>The largest number of bytes the given number of characters can need.</summary>
		public abstract int GetMaxByteCount(int charCount);

		/// <summary>The largest number of characters the given number of bytes can decode to.</summary>
		public abstract int GetMaxCharCount(int byteCount);

		// ---- what an encoding implements ----

		public abstract int GetByteCount(char* chars, int count);

		/// <summary>Encodes the characters; the destination must have room for GetByteCount bytes.</summary>
		public abstract int GetBytes(char* chars, int charCount, byte* bytes, int byteCount);

		public abstract int GetCharCount(byte* bytes, int count);

		/// <summary>Decodes the bytes; the destination must have room for GetCharCount characters.</summary>
		public abstract int GetChars(byte* bytes, int byteCount, char* chars, int charCount);

		// ---- text to bytes ----

		public int GetByteCount(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			fixed (char* chars = &s.GetRawStringData()) return GetByteCount(chars, s.Length);
		}

		public int GetByteCount(char[] chars)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			return GetByteCount(chars, 0, chars.Length);
		}

		public int GetByteCount(char[] chars, int index, int count)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			if (index < 0 || count < 0 || index > chars.Length - count) throw new ArgumentOutOfRangeException("chars");
			if (count == 0) return 0;
			fixed (char* start = &chars[index]) return GetByteCount(start, count);
		}

		public byte[] GetBytes(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			fixed (char* chars = &s.GetRawStringData()) return GetBytes(chars, s.Length);
		}

		public byte[] GetBytes(char[] chars)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			return GetBytes(chars, 0, chars.Length);
		}

		public byte[] GetBytes(char[] chars, int index, int count)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			if (index < 0 || count < 0 || index > chars.Length - count) throw new ArgumentOutOfRangeException("chars");
			if (count == 0) return Array.Empty<byte>();
			fixed (char* start = &chars[index]) return GetBytes(start, count);
		}

		private byte[] GetBytes(char* chars, int count)
		{
			int byteCount = GetByteCount(chars, count);
			if (byteCount == 0) return Array.Empty<byte>();

			byte[] bytes = new byte[byteCount];
			fixed (byte* destination = &bytes[0]) GetBytes(chars, count, destination, byteCount);
			return bytes;
		}

		/// <summary>Encodes part of a string into an existing array and returns the number of bytes written.</summary>
		public int GetBytes(string s, int charIndex, int charCount, byte[] bytes, int byteIndex)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (charIndex < 0 || charCount < 0 || charIndex > s.Length - charCount) throw new ArgumentOutOfRangeException("s");
			fixed (char* chars = &s.GetRawStringData()) return GetBytes(chars + charIndex, charCount, bytes, byteIndex);
		}

		/// <summary>Encodes part of a character array into an existing array and returns the number of bytes written.</summary>
		public int GetBytes(char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
		{
			if (chars == null) throw new ArgumentNullException("chars");
			if (charIndex < 0 || charCount < 0 || charIndex > chars.Length - charCount) throw new ArgumentOutOfRangeException("chars");
			if (charCount == 0) return GetBytes((char*)null, 0, bytes, byteIndex);
			fixed (char* start = &chars[charIndex]) return GetBytes(start, charCount, bytes, byteIndex);
		}

		private int GetBytes(char* chars, int charCount, byte[] bytes, int byteIndex)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			if (byteIndex < 0 || byteIndex > bytes.Length) throw new ArgumentOutOfRangeException("byteIndex");

			int byteCount = GetByteCount(chars, charCount);
			if (byteCount > bytes.Length - byteIndex) throw new ArgumentException("The output byte buffer is too small to contain the encoded data.", "bytes");
			if (byteCount == 0) return 0;

			fixed (byte* destination = &bytes[byteIndex]) return GetBytes(chars, charCount, destination, byteCount);
		}

		// ---- bytes to text ----

		public int GetCharCount(byte[] bytes)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			return GetCharCount(bytes, 0, bytes.Length);
		}

		public int GetCharCount(byte[] bytes, int index, int count)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			if (index < 0 || count < 0 || index > bytes.Length - count) throw new ArgumentOutOfRangeException("bytes");
			if (count == 0) return 0;
			fixed (byte* start = &bytes[index]) return GetCharCount(start, count);
		}

		public char[] GetChars(byte[] bytes)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			return GetChars(bytes, 0, bytes.Length);
		}

		public char[] GetChars(byte[] bytes, int index, int count)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			if (index < 0 || count < 0 || index > bytes.Length - count) throw new ArgumentOutOfRangeException("bytes");
			if (count == 0) return Array.Empty<char>();

			fixed (byte* start = &bytes[index])
			{
				int charCount = GetCharCount(start, count);
				if (charCount == 0) return Array.Empty<char>();

				char[] chars = new char[charCount];
				fixed (char* destination = &chars[0]) GetChars(start, count, destination, charCount);
				return chars;
			}
		}

		public string GetString(byte[] bytes)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			return GetString(bytes, 0, bytes.Length);
		}

		public string GetString(byte[] bytes, int index, int count)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			if (index < 0 || count < 0 || index > bytes.Length - count) throw new ArgumentOutOfRangeException("bytes");
			if (count == 0) return string.Empty;
			fixed (byte* start = &bytes[index]) return GetString(start, count);
		}

		public string GetString(byte* bytes, int byteCount)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			if (byteCount < 0) throw new ArgumentOutOfRangeException("byteCount");

			int charCount = GetCharCount(bytes, byteCount);
			if (charCount == 0) return string.Empty;

			string result = string.FastAllocateString(charCount);
			fixed (char* destination = &result.GetRawStringData()) GetChars(bytes, byteCount, destination, charCount);
			return result;
		}
	}

	/// <summary>One byte per character. Characters above U+007F are written as '?' and bytes above 0x7F read as '?', like in .NET.</summary>
	public unsafe class ASCIIEncoding : Encoding
	{
		public override string EncodingName => "US-ASCII";
		public override string WebName => "us-ascii";

		public override int GetMaxByteCount(int charCount)
		{
			if (charCount < 0 || charCount == int.MaxValue) throw new ArgumentOutOfRangeException("charCount");
			return charCount + 1;
		}

		public override int GetMaxCharCount(int byteCount)
		{
			if (byteCount < 0) throw new ArgumentOutOfRangeException("byteCount");
			return byteCount;
		}

		public override int GetByteCount(char* chars, int count) => count;

		public override int GetBytes(char* chars, int charCount, byte* bytes, int byteCount)
		{
			if (byteCount < charCount) throw new ArgumentException("The output byte buffer is too small to contain the encoded data.", "bytes");
			for (int i = 0; i != charCount; ++i)
			{
				char c = chars[i];
				bytes[i] = c < 0x80 ? (byte)c : (byte)'?';
			}
			return charCount;
		}

		public override int GetCharCount(byte* bytes, int count) => count;

		public override int GetChars(byte* bytes, int byteCount, char* chars, int charCount)
		{
			if (charCount < byteCount) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");
			for (int i = 0; i != byteCount; ++i)
			{
				byte b = bytes[i];
				chars[i] = b < 0x80 ? (char)b : '?';
			}
			return byteCount;
		}
	}

	/// <summary>
	/// UTF-8 without a byte order mark. Surrogates that are not part of a pair are written as U+FFFD; every
	/// invalid sequence of bytes reads as one U+FFFD, split the way .NET and the Unicode standard do it.
	/// </summary>
	public unsafe class UTF8Encoding : Encoding
	{
		public override string EncodingName => "Unicode (UTF-8)";
		public override string WebName => "utf-8";

		public override int GetMaxByteCount(int charCount)
		{
			if (charCount < 0 || charCount > (int.MaxValue / 3) - 1) throw new ArgumentOutOfRangeException("charCount");
			return (charCount + 1) * 3;
		}

		public override int GetMaxCharCount(int byteCount)
		{
			if (byteCount < 0 || byteCount == int.MaxValue) throw new ArgumentOutOfRangeException("byteCount");
			return byteCount + 1;
		}

		public override int GetByteCount(char* chars, int count) => Utf8.ByteCount(chars, count);

		public override int GetBytes(char* chars, int charCount, byte* bytes, int byteCount)
		{
			int written = 0;
			int index = 0;
			while (index != charCount)
			{
				// close to the end: find out how much the next character really needs
				if (byteCount - written < Utf8.MaxBytesPerCodePoint && Utf8.EncodedSize(chars, charCount, index) > byteCount - written)
				{
					throw new ArgumentException("The output byte buffer is too small to contain the encoded data.", "bytes");
				}
				written += Utf8.Encode(chars, charCount, ref index, bytes + written);
			}
			return written;
		}

		public override int GetCharCount(byte* bytes, int count)
		{
			int chars = 0;
			int index = 0;
			while (index != count) chars += Decode(bytes, count, ref index) >= 0x10000u ? 2 : 1;
			return chars;
		}

		public override int GetChars(byte* bytes, int byteCount, char* chars, int charCount)
		{
			int written = 0;
			int index = 0;
			while (index != byteCount)
			{
				uint codePoint = Decode(bytes, byteCount, ref index);
				if (charCount - written < (codePoint >= 0x10000u ? 2 : 1)) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");

				if (codePoint >= 0x10000u)
				{
					codePoint -= 0x10000u;
					chars[written++] = (char)(0xD800u + (codePoint >> 10));
					chars[written++] = (char)(0xDC00u + (codePoint & 0x3FFu));
				}
				else
				{
					chars[written++] = (char)codePoint;
				}
			}
			return written;
		}

		/// <summary>
		/// Decodes the character at index, which is moved behind it. An invalid sequence ends in front of the
		/// first byte that cannot continue it, and that byte starts the next character.
		/// </summary>
		private static uint Decode(byte* bytes, int count, ref int index)
		{
			uint first = bytes[index++];
			if (first < 0x80u) return first;

			// each first byte allows its own range for the second byte: that excludes overlong encodings,
			// surrogates and everything past U+10FFFF
			int continuationCount;
			uint codePoint;
			uint lowest = 0x80u;
			uint highest = 0xBFu;

			if (first < 0xC2u) return 0xFFFDu;
			if (first < 0xE0u)
			{
				continuationCount = 1;
				codePoint = first & 0x1Fu;
			}
			else if (first < 0xF0u)
			{
				continuationCount = 2;
				codePoint = first & 0x0Fu;
				if (first == 0xE0u) lowest = 0xA0u;
				if (first == 0xEDu) highest = 0x9Fu;
			}
			else if (first < 0xF5u)
			{
				continuationCount = 3;
				codePoint = first & 0x07u;
				if (first == 0xF0u) lowest = 0x90u;
				if (first == 0xF4u) highest = 0x8Fu;
			}
			else
			{
				return 0xFFFDu;
			}

			for (; continuationCount != 0; --continuationCount)
			{
				if (index == count) return 0xFFFDu;
				uint next = bytes[index];
				if (next < lowest || next > highest) return 0xFFFDu;
				++index;
				codePoint = (codePoint << 6) | (next & 0x3Fu);
				lowest = 0x80u;
				highest = 0xBFu;
			}
			return codePoint;
		}
	}
}
