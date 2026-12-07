namespace System.Buffers.Text
{
	/// <summary>
	/// Base64 with the alphabet for URLs and file names (RFC 4648, section 5): '-' and '_' instead of '+' and
	/// '/', and no padding at the end. It is what the parts of a JSON Web Token are written in.
	///
	/// Like .NET, decoding accepts text with or without padding ('=' or '%') and skips white space.
	/// </summary>
	public static class Base64Url
	{
		private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

		/// <summary>The number of characters the given number of bytes is written as.</summary>
		public static int GetEncodedLength(int bytesLength)
		{
			if (bytesLength < 0) throw new ArgumentOutOfRangeException("bytesLength");
			return (int)(((long)bytesLength * 4 + 2) / 3);
		}

		/// <summary>The largest number of bytes the given number of characters can stand for.</summary>
		public static int GetMaxDecodedLength(int base64Length)
		{
			if (base64Length < 0) throw new ArgumentOutOfRangeException("base64Length");
			return (int)((long)base64Length * 3 / 4);
		}

		// ---- encoding ----

		public static string EncodeToString(ReadOnlySpan<byte> source)
		{
			char[] chars = EncodeToChars(source);
			return new string(chars);
		}

		public static char[] EncodeToChars(ReadOnlySpan<byte> source)
		{
			char[] chars = new char[GetEncodedLength(source.Length)];
			EncodeToChars(source, chars);
			return chars;
		}

		/// <summary>Writes the characters and returns their number. The destination must have room for them.</summary>
		public static int EncodeToChars(ReadOnlySpan<byte> source, Span<char> destination)
		{
			if (!TryEncodeToChars(source, destination, out int written)) throw new ArgumentException("Destination is too short.", "destination");
			return written;
		}

		public static bool TryEncodeToChars(ReadOnlySpan<byte> source, Span<char> destination, out int charsWritten)
		{
			// like .NET, a destination that is too short gets the groups of three bytes it has room for
			bool fits = destination.Length >= GetEncodedLength(source.Length);
			if (!fits) source = source.Slice(0, Math.Min(source.Length / 3, destination.Length / 4) * 3);

			string alphabet = Alphabet;
			int position = 0;
			int i = 0;
			for (; i + 2 < source.Length; i += 3)
			{
				int bits = source[i] << 16 | source[i + 1] << 8 | source[i + 2];
				destination[position++] = alphabet[bits >> 18];
				destination[position++] = alphabet[(bits >> 12) & 63];
				destination[position++] = alphabet[(bits >> 6) & 63];
				destination[position++] = alphabet[bits & 63];
			}

			int rest = source.Length - i;
			if (rest == 1)
			{
				int bits = source[i] << 16;
				destination[position++] = alphabet[bits >> 18];
				destination[position++] = alphabet[(bits >> 12) & 63];
			}
			else if (rest == 2)
			{
				int bits = source[i] << 16 | source[i + 1] << 8;
				destination[position++] = alphabet[bits >> 18];
				destination[position++] = alphabet[(bits >> 12) & 63];
				destination[position++] = alphabet[(bits >> 6) & 63];
			}

			charsWritten = position;
			return fits;
		}

		/// <summary>The characters as bytes of ASCII text.</summary>
		public static byte[] EncodeToUtf8(ReadOnlySpan<byte> source)
		{
			char[] chars = EncodeToChars(source);
			byte[] bytes = new byte[chars.Length];
			for (int i = 0; i != chars.Length; ++i) bytes[i] = (byte)chars[i];
			return bytes;
		}

		// ---- decoding ----

		private static int Value(char c)
		{
			if (c >= 'A' && c <= 'Z') return c - 'A';
			if (c >= 'a' && c <= 'z') return c - 'a' + 26;
			if (c >= '0' && c <= '9') return c - '0' + 52;
			if (c == '-') return 62;
			if (c == '_') return 63;
			return -1;
		}

		private static bool IsWhiteSpace(char c) => c == ' ' || c == '\t' || c == '\r' || c == '\n';

		/// <summary>
		/// Decodes into the destination (or only counts when there is none). Returns the number of bytes, -1 for
		/// text that is not base64url, -2 when the destination is too short.
		/// </summary>
		private static int Decode(ReadOnlySpan<char> source, Span<byte> destination, bool store)
		{
			int bits = 0;
			int count = 0;
			int written = 0;
			int padding = 0;

			for (int i = 0; i != source.Length; ++i)
			{
				char c = source[i];
				if (IsWhiteSpace(c)) continue;

				if (c == '=' || c == '%')
				{
					++padding;
					continue;
				}

				int value = Value(c);
				if (value < 0 || padding != 0) return -1;

				bits = bits << 6 | value;
				if (++count == 4)
				{
					if (store)
					{
						if (destination.Length - written < 3) return -2;
						destination[written] = (byte)(bits >> 16);
						destination[written + 1] = (byte)(bits >> 8);
						destination[written + 2] = (byte)bits;
					}
					written += 3;
					bits = 0;
					count = 0;
				}
			}

			// what is left: two characters are one byte, three are two; one alone is nothing a byte can be made of
			if (count == 1) return -1;
			// like .NET, padding may be shorter than base64 asks for, but not longer
			if (padding != 0 && (count < 2 || padding > 4 - count)) return -1;

			if (count == 2)
			{
				if ((bits & 0xF) != 0) return -1;
				if (store)
				{
					if (destination.Length - written < 1) return -2;
					destination[written] = (byte)(bits >> 4);
				}
				written += 1;
			}
			else if (count == 3)
			{
				if ((bits & 0x3) != 0) return -1;
				if (store)
				{
					if (destination.Length - written < 2) return -2;
					destination[written] = (byte)(bits >> 10);
					destination[written + 1] = (byte)(bits >> 2);
				}
				written += 2;
			}
			return written;
		}

		/// <summary>Whether the text is base64url.</summary>
		public static bool IsValid(ReadOnlySpan<char> base64UrlText) => Decode(base64UrlText, default, false) >= 0;

		public static bool IsValid(ReadOnlySpan<char> base64UrlText, out int decodedLength)
		{
			int length = Decode(base64UrlText, default, false);
			decodedLength = length >= 0 ? length : 0;
			return length >= 0;
		}

		/// <summary>The bytes the text stands for. Throws FormatException for text that is not base64url.</summary>
		public static byte[] DecodeFromChars(ReadOnlySpan<char> source)
		{
			int length = Decode(source, default, false);
			if (length < 0) throw new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");

			byte[] bytes = new byte[length];
			Decode(source, bytes, true);
			return bytes;
		}

		/// <summary>Decodes into the destination and returns the number of bytes. The destination must have room for them.</summary>
		public static int DecodeFromChars(ReadOnlySpan<char> source, Span<byte> destination)
		{
			int length = Decode(source, destination, true);
			if (length == -2) throw new ArgumentException("Destination is too short.", "destination");
			if (length < 0) throw new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");
			return length;
		}

		/// <summary>Like <see cref="DecodeFromChars(ReadOnlySpan{char}, Span{byte})"/>, but false when the destination is too short.</summary>
		public static bool TryDecodeFromChars(ReadOnlySpan<char> source, Span<byte> destination, out int bytesWritten)
		{
			int length = Decode(source, destination, true);
			if (length == -1) throw new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");
			bytesWritten = length >= 0 ? length : 0;
			return length >= 0;
		}

		/// <summary>The bytes that ASCII text in base64url stands for.</summary>
		public static byte[] DecodeFromUtf8(ReadOnlySpan<byte> source)
		{
			char[] chars = new char[source.Length];
			for (int i = 0; i != source.Length; ++i) chars[i] = (char)source[i];
			return DecodeFromChars(chars);
		}
	}
}
