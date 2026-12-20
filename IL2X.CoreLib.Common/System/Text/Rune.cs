using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Text
{
	/// <summary>
	/// A Unicode scalar value: a code point from U+0000 to U+10FFFF that is not a surrogate (U+D800 to U+DFFF).
	/// One Rune is one or two chars of a string and one to four bytes of UTF-8.
	///
	/// Deviations from .NET:
	/// - No Unicode tables are linked in. Classification and case mapping are those of <see cref="char"/>:
	///   exact for ASCII and Latin-1, see there. Above the Basic Multilingual Plane only the private use planes
	///   are classified, everything else reports UnicodeCategory.OtherNotAssigned, and case mapping leaves
	///   such a Rune unchanged. Cultures are ignored.
	/// - IUtf8SpanFormattable is not implemented; the core library does not have the interface.
	/// </summary>
	public readonly struct Rune : IComparable, IComparable<Rune>, IEquatable<Rune>, ISpanFormattable
	{
		private const int MaxUtf16CharsPerRune = 2;
		private const int MaxUtf8BytesPerRune = 4;

		private readonly uint value;

		/// <summary>The Rune of a char, which must not be a surrogate.</summary>
		public Rune(char ch)
		{
			if (char.IsSurrogate(ch)) throw new ArgumentOutOfRangeException("ch");
			value = ch;
		}

		/// <summary>The Rune a high and a low surrogate stand for together.</summary>
		public Rune(char highSurrogate, char lowSurrogate)
		{
			if (!char.IsHighSurrogate(highSurrogate)) throw new ArgumentOutOfRangeException("highSurrogate");
			if (!char.IsLowSurrogate(lowSurrogate)) throw new ArgumentOutOfRangeException("lowSurrogate");
			value = FromSurrogates(highSurrogate, lowSurrogate);
		}

		public Rune(int value) : this((uint)value)
		{
		}

		public Rune(uint value)
		{
			if (!IsValid(value)) throw new ArgumentOutOfRangeException("value");
			this.value = value;
		}

		// for values that are known to be valid
		private Rune(uint value, bool _)
		{
			this.value = value;
		}

		private static uint FromSurrogates(char highSurrogate, char lowSurrogate) =>
			(((uint)highSurrogate - 0xD800u) << 10) + ((uint)lowSurrogate - 0xDC00u) + 0x10000u;

		public static bool operator ==(Rune left, Rune right) => left.value == right.value;
		public static bool operator !=(Rune left, Rune right) => left.value != right.value;
		public static bool operator <(Rune left, Rune right) => left.value < right.value;
		public static bool operator <=(Rune left, Rune right) => left.value <= right.value;
		public static bool operator >(Rune left, Rune right) => left.value > right.value;
		public static bool operator >=(Rune left, Rune right) => left.value >= right.value;

		public static explicit operator Rune(char ch) => new Rune(ch);
		public static explicit operator Rune(uint value) => new Rune(value);
		public static explicit operator Rune(int value) => new Rune(value);

		/// <summary>True for U+0000 to U+007F.</summary>
		public bool IsAscii => value <= 0x7Fu;

		/// <summary>True for a Rune of the Basic Multilingual Plane, which is one char in a string.</summary>
		public bool IsBmp => value <= 0xFFFFu;

		/// <summary>The plane of the Rune, 0 to 16.</summary>
		public int Plane => (int)(value >> 16);

		/// <summary>U+FFFD, which stands for what could not be read.</summary>
		public static Rune ReplacementChar => new Rune(0xFFFDu, false);

		/// <summary>How many chars the Rune is in a string: 1 or 2.</summary>
		public int Utf16SequenceLength => value <= 0xFFFFu ? 1 : 2;

		/// <summary>How many bytes the Rune is in UTF-8: 1 to 4.</summary>
		public int Utf8SequenceLength => value <= 0x7Fu ? 1 : value <= 0x7FFu ? 2 : value <= 0xFFFFu ? 3 : 4;

		public int Value => (int)value;

		public int CompareTo(Rune other) => Value - other.Value;

		int IComparable.CompareTo(object? obj)
		{
			if (obj == null) return 1;
			if (obj is Rune other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Rune.");
		}

		public override bool Equals([NotNullWhen(true)] object? obj) => obj is Rune other && Equals(other);
		public bool Equals(Rune other) => value == other.value;
		public override int GetHashCode() => Value;

		public static bool IsValid(int value) => IsValid((uint)value);

		/// <summary>True for a code point that is a scalar value: at most U+10FFFF and not a surrogate.</summary>
		public static bool IsValid(uint value) => value < 0xD800u || (value > 0xDFFFu && value <= 0x10FFFFu);

		// ---- creating ----

		public static bool TryCreate(char ch, out Rune result)
		{
			if (char.IsSurrogate(ch))
			{
				result = default;
				return false;
			}

			result = new Rune(ch, false);
			return true;
		}

		public static bool TryCreate(char highSurrogate, char lowSurrogate, out Rune result)
		{
			if (!char.IsHighSurrogate(highSurrogate) || !char.IsLowSurrogate(lowSurrogate))
			{
				result = default;
				return false;
			}

			result = new Rune(FromSurrogates(highSurrogate, lowSurrogate), false);
			return true;
		}

		public static bool TryCreate(int value, out Rune result) => TryCreate((uint)value, out result);

		public static bool TryCreate(uint value, out Rune result)
		{
			if (!IsValid(value))
			{
				result = default;
				return false;
			}

			result = new Rune(value, false);
			return true;
		}

		/// <summary>The Rune that begins at a char of a string; the char must not be the second half of one.</summary>
		public static Rune GetRuneAt(string input, int index)
		{
			if (!TryGetRuneAt(input, index, out Rune result))
			{
				throw new ArgumentException("Cannot extract a Unicode scalar value from the specified index in the input.", "index");
			}
			return result;
		}

		public static bool TryGetRuneAt(string input, int index, out Rune value)
		{
			if (input == null) throw new ArgumentNullException("input");
			if ((uint)index >= (uint)input.Length) throw new ArgumentOutOfRangeException("index");

			char first = input[index];
			if (TryCreate(first, out value)) return true;
			return index + 1 < input.Length && TryCreate(first, input[index + 1], out value);
		}

		// ---- reading from text ----

		/// <summary>
		/// Reads the Rune at the start of UTF-16 text. When the text does not start with one, the result is
		/// <see cref="ReplacementChar"/>, and charsConsumed says how many chars to skip.
		/// </summary>
		public static OperationStatus DecodeFromUtf16(ReadOnlySpan<char> source, out Rune result, out int charsConsumed)
		{
			if (!source.IsEmpty)
			{
				char first = source[0];
				if (TryCreate(first, out result))
				{
					charsConsumed = 1;
					return OperationStatus.Done;
				}

				if (source.Length > 1)
				{
					if (TryCreate(first, source[1], out result))
					{
						charsConsumed = 2;
						return OperationStatus.Done;
					}

					// a low surrogate first, or no low surrogate second
					charsConsumed = 1;
					result = ReplacementChar;
					return OperationStatus.InvalidData;
				}

				if (!char.IsHighSurrogate(first))
				{
					// a low surrogate alone: nothing that follows makes it valid
					charsConsumed = 1;
					result = ReplacementChar;
					return OperationStatus.InvalidData;
				}
			}

			// nothing, or a high surrogate at the end
			charsConsumed = source.Length;
			result = ReplacementChar;
			return OperationStatus.NeedMoreData;
		}

		/// <summary>Reads the Rune at the end of UTF-16 text; see <see cref="DecodeFromUtf16"/>.</summary>
		public static OperationStatus DecodeLastFromUtf16(ReadOnlySpan<char> source, out Rune result, out int charsConsumed)
		{
			int index = source.Length - 1;
			if (index >= 0)
			{
				char last = source[index];
				if (TryCreate(last, out result))
				{
					charsConsumed = 1;
					return OperationStatus.Done;
				}

				if (char.IsLowSurrogate(last))
				{
					if (index > 0 && TryCreate(source[index - 1], last, out result))
					{
						charsConsumed = 2;
						return OperationStatus.Done;
					}

					charsConsumed = 1;
					result = ReplacementChar;
					return OperationStatus.InvalidData;
				}
			}

			// nothing, or a high surrogate at the end
			charsConsumed = source.Length == 0 ? 0 : 1;
			result = ReplacementChar;
			return OperationStatus.NeedMoreData;
		}

		private static bool IsUtf8Continuation(byte value) => (value & 0xC0) == 0x80;

		/// <summary>
		/// Reads the Rune at the start of UTF-8 text. When the text does not start with one, the result is
		/// <see cref="ReplacementChar"/>, and bytesConsumed says how many bytes to skip: the longest run of
		/// bytes that could have begun a Rune.
		/// </summary>
		public static OperationStatus DecodeFromUtf8(ReadOnlySpan<byte> source, out Rune result, out int bytesConsumed)
		{
			int index = 0;
			if (source.IsEmpty) goto NeedMoreData;

			uint first = source[0];
			if (first <= 0x7Fu)
			{
				bytesConsumed = 1;
				result = new Rune(first, false);
				return OperationStatus.Done;
			}

			index = 1;
			if (first < 0xC2u || first > 0xF4u) goto Invalid; // a continuation byte, an overlong form or more than U+10FFFF

			if (first < 0xE0u)
			{
				// two bytes
				if (source.Length < 2) goto NeedMoreData;
				if (!IsUtf8Continuation(source[1])) goto Invalid;

				bytesConsumed = 2;
				result = new Rune(((first & 0x1Fu) << 6) | (source[1] & 0x3Fu), false);
				return OperationStatus.Done;
			}

			if (source.Length < 2) goto NeedMoreData;
			uint second = source[1];

			if (first < 0xF0u)
			{
				// three bytes; no overlong forms (E0 80..9F) and no surrogates (ED A0..BF)
				if (!IsUtf8Continuation((byte)second) || (first == 0xE0u && second < 0xA0u) || (first == 0xEDu && second > 0x9Fu)) goto Invalid;

				index = 2;
				if (source.Length < 3) goto NeedMoreData;
				if (!IsUtf8Continuation(source[2])) goto Invalid;

				bytesConsumed = 3;
				result = new Rune(((first & 0x0Fu) << 12) | ((second & 0x3Fu) << 6) | (source[2] & 0x3Fu), false);
				return OperationStatus.Done;
			}

			// four bytes; no overlong forms (F0 80..8F) and nothing above U+10FFFF (F4 90..BF)
			if (!IsUtf8Continuation((byte)second) || (first == 0xF0u && second < 0x90u) || (first == 0xF4u && second > 0x8Fu)) goto Invalid;

			index = 2;
			if (source.Length < 3) goto NeedMoreData;
			if (!IsUtf8Continuation(source[2])) goto Invalid;

			index = 3;
			if (source.Length < 4) goto NeedMoreData;
			if (!IsUtf8Continuation(source[3])) goto Invalid;

			bytesConsumed = 4;
			result = new Rune(((first & 0x07u) << 18) | ((second & 0x3Fu) << 12) | ((source[2] & 0x3Fu) << 6) | (source[3] & 0x3Fu), false);
			return OperationStatus.Done;

		NeedMoreData:
			bytesConsumed = index;
			result = ReplacementChar;
			return OperationStatus.NeedMoreData;

		Invalid:
			bytesConsumed = index;
			result = ReplacementChar;
			return OperationStatus.InvalidData;
		}

		/// <summary>Reads the Rune at the end of UTF-8 text; see <see cref="DecodeFromUtf8"/>.</summary>
		public static OperationStatus DecodeLastFromUtf8(ReadOnlySpan<byte> source, out Rune value, out int bytesConsumed)
		{
			int index = source.Length - 1;
			if (index < 0)
			{
				value = ReplacementChar;
				bytesConsumed = 0;
				return OperationStatus.NeedMoreData;
			}

			byte last = source[index];
			if (last <= 0x7F)
			{
				bytesConsumed = 1;
				value = new Rune(last, false);
				return OperationStatus.Done;
			}

			// a byte that begins a Rune (or cannot be part of one): what a read from here says is the answer
			if ((last & 0x40) != 0) return DecodeFromUtf8(source.Slice(index), out value, out bytesConsumed);

			// A continuation byte: the byte that begins its Rune is at most three bytes before it.
			for (int i = 3; i > 0; i--)
			{
				index--;
				if (index < 0) break;

				// not a continuation byte
				if ((sbyte)source[index] >= -64)
				{
					ReadOnlySpan<byte> tail = source.Slice(index);
					OperationStatus status = DecodeFromUtf8(tail, out Rune read, out int consumed);
					if (consumed == tail.Length)
					{
						bytesConsumed = consumed;
						value = read;
						return status;
					}
					break;
				}
			}

			// the last byte belongs to nothing before it
			value = ReplacementChar;
			bytesConsumed = 1;
			return OperationStatus.InvalidData;
		}

		// ---- writing as text ----

		/// <summary>Writes the Rune as one or two chars and returns how many.</summary>
		public int EncodeToUtf16(Span<char> destination)
		{
			if (!TryEncodeToUtf16(destination, out int charsWritten)) throw new ArgumentException("Destination is too short.", "destination");
			return charsWritten;
		}

		public bool TryEncodeToUtf16(Span<char> destination, out int charsWritten)
		{
			if (value <= 0xFFFFu)
			{
				if (destination.Length >= 1)
				{
					destination[0] = (char)value;
					charsWritten = 1;
					return true;
				}
			}
			else if (destination.Length >= 2)
			{
				uint rest = value - 0x10000u;
				destination[0] = (char)(0xD800u + (rest >> 10));
				destination[1] = (char)(0xDC00u + (rest & 0x3FFu));
				charsWritten = 2;
				return true;
			}

			charsWritten = 0;
			return false;
		}

		/// <summary>Writes the Rune as one to four bytes of UTF-8 and returns how many.</summary>
		public int EncodeToUtf8(Span<byte> destination)
		{
			if (!TryEncodeToUtf8(destination, out int bytesWritten)) throw new ArgumentException("Destination is too short.", "destination");
			return bytesWritten;
		}

		public bool TryEncodeToUtf8(Span<byte> destination, out int bytesWritten)
		{
			int length = Utf8SequenceLength;
			if (destination.Length < length)
			{
				bytesWritten = 0;
				return false;
			}

			switch (length)
			{
				case 1:
					destination[0] = (byte)value;
					break;

				case 2:
					destination[0] = (byte)(0xC0u | (value >> 6));
					destination[1] = (byte)(0x80u | (value & 0x3Fu));
					break;

				case 3:
					destination[0] = (byte)(0xE0u | (value >> 12));
					destination[1] = (byte)(0x80u | ((value >> 6) & 0x3Fu));
					destination[2] = (byte)(0x80u | (value & 0x3Fu));
					break;

				default:
					destination[0] = (byte)(0xF0u | (value >> 18));
					destination[1] = (byte)(0x80u | ((value >> 12) & 0x3Fu));
					destination[2] = (byte)(0x80u | ((value >> 6) & 0x3Fu));
					destination[3] = (byte)(0x80u | (value & 0x3Fu));
					break;
			}

			bytesWritten = length;
			return true;
		}

		/// <summary>The Rune as a string of one or two chars.</summary>
		public override string ToString()
		{
			if (value <= 0xFFFFu) return new string((char)value, 1);

			Span<char> pair = stackalloc char[MaxUtf16CharsPerRune];
			TryEncodeToUtf16(pair, out _);
			return new string(pair);
		}

		string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString();

		bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
			TryEncodeToUtf16(destination, out charsWritten);

		// ---- classification ----

		/// <summary>
		/// The category of the Rune: the one of its char in the Basic Multilingual Plane. Above it IL2X only
		/// knows the two private use planes.
		/// </summary>
		public static UnicodeCategory GetUnicodeCategory(Rune value)
		{
			if (value.IsBmp) return char.GetUnicodeCategory((char)value.value);
			return value.value >= 0xF0000u && (value.value & 0xFFFFu) <= 0xFFFDu ? UnicodeCategory.PrivateUse : UnicodeCategory.OtherNotAssigned;
		}

		public static double GetNumericValue(Rune value) => value.IsBmp ? char.GetNumericValue((char)value.value) : -1;

		public static bool IsControl(Rune value) => value.IsBmp && char.IsControl((char)value.value);
		public static bool IsDigit(Rune value) => value.IsBmp && char.IsDigit((char)value.value);
		public static bool IsLetter(Rune value) => value.IsBmp && char.IsLetter((char)value.value);
		public static bool IsLetterOrDigit(Rune value) => value.IsBmp && char.IsLetterOrDigit((char)value.value);
		public static bool IsLower(Rune value) => value.IsBmp && char.IsLower((char)value.value);
		public static bool IsNumber(Rune value) => value.IsBmp && char.IsNumber((char)value.value);
		public static bool IsPunctuation(Rune value) => value.IsBmp && char.IsPunctuation((char)value.value);
		public static bool IsSeparator(Rune value) => value.IsBmp && char.IsSeparator((char)value.value);
		public static bool IsSymbol(Rune value) => value.IsBmp && char.IsSymbol((char)value.value);
		public static bool IsUpper(Rune value) => value.IsBmp && char.IsUpper((char)value.value);

		/// <summary>All the white space characters of Unicode, like in .NET; they are in the Basic Multilingual Plane.</summary>
		public static bool IsWhiteSpace(Rune value) => value.IsBmp && char.IsWhiteSpace((char)value.value);

		// ---- case mapping ----

		public static Rune ToLowerInvariant(Rune value) => value.IsBmp ? new Rune(char.ToLowerInvariant((char)value.value), false) : value;
		public static Rune ToUpperInvariant(Rune value) => value.IsBmp ? new Rune(char.ToUpperInvariant((char)value.value), false) : value;

		public static Rune ToLower(Rune value, CultureInfo culture)
		{
			if (culture == null) throw new ArgumentNullException("culture");
			return ToLowerInvariant(value);
		}

		public static Rune ToUpper(Rune value, CultureInfo culture)
		{
			if (culture == null) throw new ArgumentNullException("culture");
			return ToUpperInvariant(value);
		}
	}

	/// <summary>
	/// The Runes of a string, one after the other (string.EnumerateRunes). A surrogate that is not half of a
	/// pair is given as <see cref="Rune.ReplacementChar"/>.
	/// </summary>
	public struct StringRuneEnumerator : System.Collections.Generic.IEnumerable<Rune>, System.Collections.Generic.IEnumerator<Rune>
	{
		private readonly string text;
		private Rune current;
		private int nextIndex;

		internal StringRuneEnumerator(string value)
		{
			text = value;
			current = default;
			nextIndex = 0;
		}

		public Rune Current => current;

		public StringRuneEnumerator GetEnumerator() => this;

		public bool MoveNext()
		{
			if ((uint)nextIndex >= (uint)text.Length)
			{
				current = default;
				return false;
			}

			if (!Rune.TryGetRuneAt(text, nextIndex, out current)) current = Rune.ReplacementChar;

			// the replacement is one char long, like the surrogate it stands for
			nextIndex += current.Utf16SequenceLength;
			return true;
		}

		object? System.Collections.IEnumerator.Current => current;

		void IDisposable.Dispose()
		{
		}

		System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => this;

		System.Collections.Generic.IEnumerator<Rune> System.Collections.Generic.IEnumerable<Rune>.GetEnumerator() => this;

		void System.Collections.IEnumerator.Reset()
		{
			current = default;
			nextIndex = 0;
		}
	}

	/// <summary>
	/// The Runes of a span of chars, one after the other (MemoryExtensions.EnumerateRunes). A surrogate that is
	/// not half of a pair is given as <see cref="Rune.ReplacementChar"/>.
	/// </summary>
	public ref struct SpanRuneEnumerator
	{
		private ReadOnlySpan<char> remaining;
		private Rune current;

		internal SpanRuneEnumerator(ReadOnlySpan<char> buffer)
		{
			remaining = buffer;
			current = default;
		}

		public Rune Current => current;

		public SpanRuneEnumerator GetEnumerator() => this;

		public bool MoveNext()
		{
			if (remaining.IsEmpty)
			{
				current = default;
				return false;
			}

			// what cannot be read is given as the replacement, and one char is skipped
			Rune.DecodeFromUtf16(remaining, out current, out int charsConsumed);
			remaining = remaining.Slice(charsConsumed);
			return true;
		}
	}
}

namespace System
{
	public static partial class MemoryExtensions
	{
		/// <summary>The Runes of the chars, one after the other.</summary>
		public static System.Text.SpanRuneEnumerator EnumerateRunes(this ReadOnlySpan<char> span) => new System.Text.SpanRuneEnumerator(span);

		/// <summary>The Runes of the chars, one after the other.</summary>
		public static System.Text.SpanRuneEnumerator EnumerateRunes(this Span<char> span) => new System.Text.SpanRuneEnumerator(span);
	}
}
