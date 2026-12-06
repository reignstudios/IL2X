using IL2X.Runtime;

namespace System.Text
{
	/// <summary>
	/// Converts between text and bytes.
	///
	/// Deviation from .NET: only ASCII, Latin-1, UTF-8, UTF-16 and UTF-32 exist, there are no encoders, decoders,
	/// fallbacks or other code pages, and the encodings cannot be made to throw: characters that cannot be
	/// converted become '?' (ASCII, Latin-1) or U+FFFD, which is what the encodings of .NET do by default.
	/// </summary>
	public abstract unsafe class Encoding
	{
		private static Encoding? s_ascii;
		private static Encoding? s_latin1;
		private static Encoding? s_utf8;
		private static Encoding? s_unicode;
		private static Encoding? s_bigEndianUnicode;
		private static Encoding? s_utf32;
		private static Encoding? s_bigEndianUtf32;

		// Created on first use. Two threads may both create one; the instances have no state, so either will do.
		public static Encoding ASCII => s_ascii ??= new ASCIIEncoding();
		public static Encoding Latin1 => s_latin1 ??= new Latin1Encoding();

		/// <summary>UTF-8; its preamble is the byte order mark, like in .NET.</summary>
		public static Encoding UTF8 => s_utf8 ??= new UTF8Encoding(true);

		/// <summary>UTF-16 with the least significant byte first.</summary>
		public static Encoding Unicode => s_unicode ??= new UnicodeEncoding(false, true);

		/// <summary>UTF-16 with the most significant byte first.</summary>
		public static Encoding BigEndianUnicode => s_bigEndianUnicode ??= new UnicodeEncoding(true, true);

		/// <summary>UTF-32 with the least significant byte first.</summary>
		public static Encoding UTF32 => s_utf32 ??= new UTF32Encoding(false, true);

		private static Encoding BigEndianUTF32 => s_bigEndianUtf32 ??= new UTF32Encoding(true, true);

		/// <summary>UTF-8 without a preamble, like on .NET (Core).</summary>
		public static Encoding Default => s_default ??= new UTF8Encoding(false);

		private static Encoding? s_default;

		/// <summary>The encoding with a name like "utf-8", "us-ascii", "utf-16", "utf-16BE", "utf-32" or "iso-8859-1".</summary>
		public static Encoding GetEncoding(string name)
		{
			if (name == null) throw new ArgumentNullException("name");

			string lower = name.ToLowerInvariant();
			switch (lower)
			{
				case "utf-8":
				case "utf8":
					return UTF8;
				case "us-ascii":
				case "ascii":
					return ASCII;
				case "utf-16":
				case "utf-16le":
				case "unicode":
					return Unicode;
				case "utf-16be":
				case "unicodefffe":
					return BigEndianUnicode;
				case "utf-32":
				case "utf-32le":
					return UTF32;
				case "utf-32be":
					return BigEndianUTF32;
				case "iso-8859-1":
				case "latin1":
					return Latin1;
			}

			throw new ArgumentException("'" + name + "' is not a supported encoding name.", "name");
		}

		/// <summary>The encoding of a code page: 65001, 20127, 1200, 1201, 12000, 12001 or 28591; 0 is the default encoding.</summary>
		public static Encoding GetEncoding(int codepage)
		{
			switch (codepage)
			{
				case 0: return Default;
				case 65001: return UTF8;
				case 20127: return ASCII;
				case 1200: return Unicode;
				case 1201: return BigEndianUnicode;
				case 12000: return UTF32;
				case 12001: return BigEndianUTF32;
				case 28591: return Latin1;
			}

			if (codepage < 0 || codepage > 65535) throw new ArgumentOutOfRangeException("codepage", "Valid values are between 0 and 65535, inclusive.");
			throw new NotSupportedException("No data is available for encoding " + codepage.ToString() + ".");
		}

		/// <summary>Converts bytes from one encoding to another.</summary>
		public static byte[] Convert(Encoding srcEncoding, Encoding dstEncoding, byte[] bytes)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			return Convert(srcEncoding, dstEncoding, bytes, 0, bytes.Length);
		}

		public static byte[] Convert(Encoding srcEncoding, Encoding dstEncoding, byte[] bytes, int index, int count)
		{
			if (srcEncoding == null) throw new ArgumentNullException("srcEncoding");
			if (dstEncoding == null) throw new ArgumentNullException("dstEncoding");
			if (bytes == null) throw new ArgumentNullException("bytes");
			return dstEncoding.GetBytes(srcEncoding.GetChars(bytes, index, count));
		}

		public abstract string EncodingName { get; }
		public abstract string WebName { get; }
		public virtual string BodyName => WebName;
		public virtual string HeaderName => WebName;
		public abstract int CodePage { get; }

		/// <summary>Every character is one byte.</summary>
		public virtual bool IsSingleByte => false;

		/// <summary>The bytes that mark the encoding at the start of a file (the byte order mark); empty when it has none.</summary>
		public virtual byte[] GetPreamble() => Array.Empty<byte>();

		public virtual ReadOnlySpan<byte> Preamble => GetPreamble();

		public override string ToString() => EncodingName;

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

		public int GetByteCount(string s, int index, int count)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (index < 0 || count < 0 || index > s.Length - count) throw new ArgumentOutOfRangeException("index");
			fixed (char* chars = &s.GetRawStringData()) return GetByteCount(chars + index, count);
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

		public int GetByteCount(ReadOnlySpan<char> chars)
		{
			if (chars.Length == 0) return 0;
			fixed (char* start = chars) return GetByteCount(start, chars.Length);
		}

		public byte[] GetBytes(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			fixed (char* chars = &s.GetRawStringData()) return GetBytes(chars, s.Length);
		}

		public byte[] GetBytes(string s, int index, int count)
		{
			if (s == null) throw new ArgumentNullException("s");
			if (index < 0 || count < 0 || index > s.Length - count) throw new ArgumentOutOfRangeException("index");
			fixed (char* chars = &s.GetRawStringData()) return GetBytes(chars + index, count);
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

		/// <summary>Encodes the characters into a span and returns the number of bytes written.</summary>
		public int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes)
		{
			if (!TryGetBytes(chars, bytes, out int bytesWritten)) throw new ArgumentException("The output byte buffer is too small to contain the encoded data.", "bytes");
			return bytesWritten;
		}

		public bool TryGetBytes(ReadOnlySpan<char> chars, Span<byte> bytes, out int bytesWritten)
		{
			bytesWritten = 0;
			if (chars.Length == 0) return true;

			fixed (char* source = chars)
			{
				int byteCount = GetByteCount(source, chars.Length);
				if (byteCount > bytes.Length) return false;
				if (byteCount == 0) return true;

				fixed (byte* destination = bytes) bytesWritten = GetBytes(source, chars.Length, destination, byteCount);
				return true;
			}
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

		public int GetCharCount(ReadOnlySpan<byte> bytes)
		{
			if (bytes.Length == 0) return 0;
			fixed (byte* start = bytes) return GetCharCount(start, bytes.Length);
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

		/// <summary>Decodes part of a byte array into an existing array and returns the number of characters written.</summary>
		public int GetChars(byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
		{
			if (bytes == null) throw new ArgumentNullException("bytes");
			if (chars == null) throw new ArgumentNullException("chars");
			if (byteIndex < 0 || byteCount < 0 || byteIndex > bytes.Length - byteCount) throw new ArgumentOutOfRangeException("bytes");
			if (charIndex < 0 || charIndex > chars.Length) throw new ArgumentOutOfRangeException("charIndex");
			if (byteCount == 0) return 0;

			fixed (byte* start = &bytes[byteIndex])
			{
				int charCount = GetCharCount(start, byteCount);
				if (charCount > chars.Length - charIndex) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");
				if (charCount == 0) return 0;

				fixed (char* destination = &chars[charIndex]) return GetChars(start, byteCount, destination, charCount);
			}
		}

		/// <summary>Decodes the bytes into a span and returns the number of characters written.</summary>
		public int GetChars(ReadOnlySpan<byte> bytes, Span<char> chars)
		{
			if (!TryGetChars(bytes, chars, out int charsWritten)) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");
			return charsWritten;
		}

		public bool TryGetChars(ReadOnlySpan<byte> bytes, Span<char> chars, out int charsWritten)
		{
			charsWritten = 0;
			if (bytes.Length == 0) return true;

			fixed (byte* source = bytes)
			{
				int charCount = GetCharCount(source, bytes.Length);
				if (charCount > chars.Length) return false;
				if (charCount == 0) return true;

				fixed (char* destination = chars) charsWritten = GetChars(source, bytes.Length, destination, charCount);
				return true;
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

		public string GetString(ReadOnlySpan<byte> bytes)
		{
			if (bytes.Length == 0) return string.Empty;
			fixed (byte* start = bytes) return GetString(start, bytes.Length);
		}
	}

	/// <summary>One byte per character. Characters above U+007F are written as '?' and bytes above 0x7F read as '?', like in .NET.</summary>
	public unsafe class ASCIIEncoding : Encoding
	{
		public override string EncodingName => "US-ASCII";
		public override string WebName => "us-ascii";
		public override int CodePage => 20127;
		public override bool IsSingleByte => true;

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

	/// <summary>ISO 8859-1: one byte per character, the first 256 characters of Unicode. Characters above U+00FF are written as '?'.</summary>
	internal sealed unsafe class Latin1Encoding : Encoding
	{
		public override string EncodingName => "Western European (ISO)";
		public override string WebName => "iso-8859-1";
		public override int CodePage => 28591;
		public override bool IsSingleByte => true;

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
				bytes[i] = c < 0x100 ? (byte)c : (byte)'?';
			}
			return charCount;
		}

		public override int GetCharCount(byte* bytes, int count) => count;

		public override int GetChars(byte* bytes, int byteCount, char* chars, int charCount)
		{
			if (charCount < byteCount) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");
			for (int i = 0; i != byteCount; ++i) chars[i] = (char)bytes[i];
			return byteCount;
		}
	}

	/// <summary>
	/// UTF-8. Surrogates that are not part of a pair are written as U+FFFD; every invalid sequence of bytes
	/// reads as one U+FFFD, split the way .NET and the Unicode standard do it.
	///
	/// Deviation from .NET: an encoding that throws on invalid bytes cannot be created, the argument is ignored.
	/// </summary>
	public unsafe class UTF8Encoding : Encoding
	{
		private readonly bool _emitIdentifier;

		/// <summary>UTF-8 without a preamble.</summary>
		public UTF8Encoding()
		{
		}

		/// <summary>UTF-8 whose preamble is the byte order mark when it is asked for.</summary>
		public UTF8Encoding(bool encoderShouldEmitUTF8Identifier)
		{
			_emitIdentifier = encoderShouldEmitUTF8Identifier;
		}

		public UTF8Encoding(bool encoderShouldEmitUTF8Identifier, bool throwOnInvalidBytes)
		{
			_emitIdentifier = encoderShouldEmitUTF8Identifier;
		}

		public override string EncodingName => "Unicode (UTF-8)";
		public override string WebName => "utf-8";
		public override int CodePage => 65001;

		public override byte[] GetPreamble()
		{
			if (!_emitIdentifier) return Array.Empty<byte>();

			byte[] preamble = new byte[3];
			preamble[0] = 0xEF;
			preamble[1] = 0xBB;
			preamble[2] = 0xBF;
			return preamble;
		}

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

	/// <summary>
	/// UTF-16, with the least or the most significant byte first. Surrogates that are not part of a pair are
	/// written and read as U+FFFD, and so is a single byte that is left over at the end.
	///
	/// Deviation from .NET: an encoding that throws on invalid bytes cannot be created, the argument is ignored.
	/// </summary>
	public unsafe class UnicodeEncoding : Encoding
	{
		public const int CharSize = 2;

		private readonly bool _bigEndian;
		private readonly bool _byteOrderMark;

		/// <summary>Little endian with a byte order mark.</summary>
		public UnicodeEncoding() : this(false, true)
		{
		}

		public UnicodeEncoding(bool bigEndian, bool byteOrderMark)
		{
			_bigEndian = bigEndian;
			_byteOrderMark = byteOrderMark;
		}

		public UnicodeEncoding(bool bigEndian, bool byteOrderMark, bool throwOnInvalidBytes) : this(bigEndian, byteOrderMark)
		{
		}

		public override string EncodingName => _bigEndian ? "Unicode (Big-Endian)" : "Unicode";
		public override string WebName => _bigEndian ? "utf-16BE" : "utf-16";
		public override int CodePage => _bigEndian ? 1201 : 1200;

		public override byte[] GetPreamble()
		{
			if (!_byteOrderMark) return Array.Empty<byte>();

			byte[] preamble = new byte[2];
			preamble[0] = _bigEndian ? (byte)0xFE : (byte)0xFF;
			preamble[1] = _bigEndian ? (byte)0xFF : (byte)0xFE;
			return preamble;
		}

		public override int GetMaxByteCount(int charCount)
		{
			if (charCount < 0 || charCount > (int.MaxValue / 2) - 1) throw new ArgumentOutOfRangeException("charCount");
			return (charCount + 1) * 2;
		}

		public override int GetMaxCharCount(int byteCount)
		{
			if (byteCount < 0) throw new ArgumentOutOfRangeException("byteCount");
			return (byteCount >> 1) + (byteCount & 1) + 1;
		}

		public override int GetByteCount(char* chars, int count)
		{
			if (count > int.MaxValue / 2) throw new ArgumentOutOfRangeException("count");
			return count * 2;
		}

		/// <summary>The character at an index of UTF-16 text, or U+FFFD for a surrogate without its counterpart.</summary>
		private static char Validate(char c, bool hasPrevious, char previous, bool hasNext, char next)
		{
			if (c < 0xD800 || c > 0xDFFF) return c;
			if (c <= 0xDBFF) return hasNext && next >= 0xDC00 && next <= 0xDFFF ? c : '\uFFFD';
			return hasPrevious && previous >= 0xD800 && previous <= 0xDBFF ? c : '\uFFFD';
		}

		public override int GetBytes(char* chars, int charCount, byte* bytes, int byteCount)
		{
			if (byteCount / 2 < charCount) throw new ArgumentException("The output byte buffer is too small to contain the encoded data.", "bytes");

			for (int i = 0; i != charCount; ++i)
			{
				char c = chars[i];
				if (c >= 0xD800 && c <= 0xDFFF)
				{
					c = Validate(c, i != 0, i != 0 ? chars[i - 1] : '\0', i + 1 != charCount, i + 1 != charCount ? chars[i + 1] : '\0');
				}

				if (_bigEndian)
				{
					bytes[i * 2] = (byte)(c >> 8);
					bytes[i * 2 + 1] = (byte)c;
				}
				else
				{
					bytes[i * 2] = (byte)c;
					bytes[i * 2 + 1] = (byte)(c >> 8);
				}
			}
			return charCount * 2;
		}

		public override int GetCharCount(byte* bytes, int count) => (count >> 1) + (count & 1);

		private char Read(byte* bytes, int index)
		{
			return _bigEndian ? (char)((bytes[index * 2] << 8) | bytes[index * 2 + 1]) : (char)(bytes[index * 2] | (bytes[index * 2 + 1] << 8));
		}

		public override int GetChars(byte* bytes, int byteCount, char* chars, int charCount)
		{
			int whole = byteCount >> 1;
			int needed = whole + (byteCount & 1);
			if (charCount < needed) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");

			for (int i = 0; i != whole; ++i)
			{
				char c = Read(bytes, i);
				if (c >= 0xD800 && c <= 0xDFFF)
				{
					c = Validate(c, i != 0, i != 0 ? Read(bytes, i - 1) : '\0', i + 1 != whole, i + 1 != whole ? Read(bytes, i + 1) : '\0');
				}
				chars[i] = c;
			}

			if (needed != whole) chars[whole] = '\uFFFD';
			return needed;
		}
	}

	/// <summary>
	/// UTF-32, with the least or the most significant byte first. Surrogates that are not part of a pair are
	/// written as U+FFFD; values that are no characters and bytes that are left over at the end read as U+FFFD.
	///
	/// Deviation from .NET: an encoding that throws on invalid data cannot be created, the argument is ignored.
	/// </summary>
	public sealed unsafe class UTF32Encoding : Encoding
	{
		private readonly bool _bigEndian;
		private readonly bool _byteOrderMark;

		/// <summary>Little endian with a byte order mark.</summary>
		public UTF32Encoding() : this(false, true)
		{
		}

		public UTF32Encoding(bool bigEndian, bool byteOrderMark)
		{
			_bigEndian = bigEndian;
			_byteOrderMark = byteOrderMark;
		}

		public UTF32Encoding(bool bigEndian, bool byteOrderMark, bool throwOnInvalidCharacters) : this(bigEndian, byteOrderMark)
		{
		}

		public override string EncodingName => _bigEndian ? "Unicode (UTF-32 Big-Endian)" : "Unicode (UTF-32)";
		public override string WebName => _bigEndian ? "utf-32BE" : "utf-32";
		public override int CodePage => _bigEndian ? 12001 : 12000;

		public override byte[] GetPreamble()
		{
			if (!_byteOrderMark) return Array.Empty<byte>();

			byte[] preamble = new byte[4];
			if (_bigEndian)
			{
				preamble[2] = 0xFE;
				preamble[3] = 0xFF;
			}
			else
			{
				preamble[0] = 0xFF;
				preamble[1] = 0xFE;
			}
			return preamble;
		}

		public override int GetMaxByteCount(int charCount)
		{
			if (charCount < 0 || charCount > (int.MaxValue / 4) - 1) throw new ArgumentOutOfRangeException("charCount");
			return (charCount + 1) * 4;
		}

		public override int GetMaxCharCount(int byteCount)
		{
			if (byteCount < 0) throw new ArgumentOutOfRangeException("byteCount");
			return byteCount / 2 + 2;
		}

		/// <summary>The code point at an index of UTF-16 text, which is moved behind it; U+FFFD for a surrogate without its counterpart.</summary>
		private static uint ReadCodePoint(char* chars, int count, ref int index)
		{
			uint codePoint = chars[index++];
			if (codePoint < 0xD800u || codePoint > 0xDFFFu) return codePoint;

			if (codePoint <= 0xDBFFu && index != count)
			{
				uint low = chars[index];
				if (low >= 0xDC00u && low <= 0xDFFFu)
				{
					++index;
					return 0x10000u + ((codePoint - 0xD800u) << 10) + (low - 0xDC00u);
				}
			}
			return 0xFFFDu;
		}

		public override int GetByteCount(char* chars, int count)
		{
			long bytes = 0;
			int index = 0;
			while (index != count)
			{
				ReadCodePoint(chars, count, ref index);
				bytes += 4;
			}
			if (bytes > int.MaxValue) throw new ArgumentOutOfRangeException("count");
			return (int)bytes;
		}

		public override int GetBytes(char* chars, int charCount, byte* bytes, int byteCount)
		{
			int written = 0;
			int index = 0;
			while (index != charCount)
			{
				if (byteCount - written < 4) throw new ArgumentException("The output byte buffer is too small to contain the encoded data.", "bytes");

				uint codePoint = ReadCodePoint(chars, charCount, ref index);
				if (_bigEndian)
				{
					bytes[written] = 0;
					bytes[written + 1] = (byte)(codePoint >> 16);
					bytes[written + 2] = (byte)(codePoint >> 8);
					bytes[written + 3] = (byte)codePoint;
				}
				else
				{
					bytes[written] = (byte)codePoint;
					bytes[written + 1] = (byte)(codePoint >> 8);
					bytes[written + 2] = (byte)(codePoint >> 16);
					bytes[written + 3] = 0;
				}
				written += 4;
			}
			return written;
		}

		/// <summary>The code point of four bytes, or U+FFFD when they are no character.</summary>
		private uint Read(byte* bytes)
		{
			uint codePoint = _bigEndian
				? ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3]
				: bytes[0] | ((uint)bytes[1] << 8) | ((uint)bytes[2] << 16) | ((uint)bytes[3] << 24);
			return codePoint > 0x10FFFFu || (codePoint >= 0xD800u && codePoint <= 0xDFFFu) ? 0xFFFDu : codePoint;
		}

		public override int GetCharCount(byte* bytes, int count)
		{
			int chars = 0;
			int whole = count & ~3;
			for (int i = 0; i != whole; i += 4) chars += Read(bytes + i) >= 0x10000u ? 2 : 1;
			return whole == count ? chars : chars + 1;
		}

		public override int GetChars(byte* bytes, int byteCount, char* chars, int charCount)
		{
			int written = 0;
			int whole = byteCount & ~3;
			for (int i = 0; i != whole; i += 4)
			{
				uint codePoint = Read(bytes + i);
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

			if (whole != byteCount)
			{
				if (charCount == written) throw new ArgumentException("The output char buffer is too small to contain the decoded characters.", "chars");
				chars[written++] = '\uFFFD';
			}
			return written;
		}
	}
}
