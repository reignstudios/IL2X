namespace IL2X.Runtime
{
	/// <summary>
	/// Encodes UTF-16 text as UTF-8. Like the encoder of .NET, surrogates that are not part of a pair are
	/// replaced by U+FFFD. The text is a part of an array: positions are indexes of the array.
	/// </summary>
	internal static class Utf8
	{
		/// <summary>The most bytes one call of <see cref="Encode"/> writes.</summary>
		internal const int MaxBytesPerCodePoint = 4;

		/// <summary>The number of bytes the text from <paramref name="index"/> up to <paramref name="end"/> needs.</summary>
		internal static int ByteCount(char[] chars, int index, int end)
		{
			int bytes = 0;
			while (index != end)
			{
				uint codePoint = ReadCodePoint(chars, end, ref index);
				bytes += codePoint < 0x80u ? 1 : (codePoint < 0x800u ? 2 : (codePoint < 0x10000u ? 3 : 4));
			}
			return bytes;
		}

		/// <summary>
		/// Encodes the character at <paramref name="index"/>, which is moved behind it (two code units for a surrogate
		/// pair), into <paramref name="bytes"/> at <paramref name="offset"/>. Returns the number of bytes written.
		/// </summary>
		internal static int Encode(char[] chars, int end, ref int index, byte[] bytes, int offset)
		{
			uint codePoint = ReadCodePoint(chars, end, ref index);
			if (codePoint < 0x80u)
			{
				bytes[offset] = (byte)codePoint;
				return 1;
			}
			if (codePoint < 0x800u)
			{
				bytes[offset] = (byte)(0xC0u | (codePoint >> 6));
				bytes[offset + 1] = (byte)(0x80u | (codePoint & 0x3Fu));
				return 2;
			}
			if (codePoint < 0x10000u)
			{
				bytes[offset] = (byte)(0xE0u | (codePoint >> 12));
				bytes[offset + 1] = (byte)(0x80u | ((codePoint >> 6) & 0x3Fu));
				bytes[offset + 2] = (byte)(0x80u | (codePoint & 0x3Fu));
				return 3;
			}

			bytes[offset] = (byte)(0xF0u | (codePoint >> 18));
			bytes[offset + 1] = (byte)(0x80u | ((codePoint >> 12) & 0x3Fu));
			bytes[offset + 2] = (byte)(0x80u | ((codePoint >> 6) & 0x3Fu));
			bytes[offset + 3] = (byte)(0x80u | (codePoint & 0x3Fu));
			return 4;
		}

		/// <summary>The number of bytes the character at <paramref name="index"/> is encoded with.</summary>
		internal static int EncodedSize(char[] chars, int end, int index)
		{
			uint codePoint = ReadCodePoint(chars, end, ref index);
			return codePoint < 0x80u ? 1 : (codePoint < 0x800u ? 2 : (codePoint < 0x10000u ? 3 : 4));
		}

		private static uint ReadCodePoint(char[] chars, int end, ref int index)
		{
			uint codePoint = chars[index++];
			if (codePoint < 0xD800u || codePoint > 0xDFFFu) return codePoint;

			if (codePoint <= 0xDBFFu && index != end)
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
	}
}
