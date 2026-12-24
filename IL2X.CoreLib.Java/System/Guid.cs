using System.Diagnostics.CodeAnalysis;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// A globally unique identifier: 128 bits, laid out like in .NET (an int, two shorts and eight bytes).
	///
	/// Deviations from .NET:
	/// - NewGuid does not ask the operating system for random numbers. It returns version 4 identifiers from a
	///   pseudo random generator that is seeded with the clocks and the address of an object when it is first
	///   used. They are fine as unique names but must not be used where they have to be unpredictable.
	/// - Parsing is strict: the forms that ToString produces are accepted ("N", "D", "B", "P" and "X", in upper
	///   or lower case and surrounded by white space), but not the variations .NET tolerates beyond them.
	/// </summary>
	public readonly struct Guid : IEquatable<Guid>, IComparable, IComparable<Guid>, IFormattable, ISpanFormattable
	{
		public static readonly Guid Empty;

		private readonly int _a;
		private readonly short _b;
		private readonly short _c;
		private readonly byte _d;
		private readonly byte _e;
		private readonly byte _f;
		private readonly byte _g;
		private readonly byte _h;
		private readonly byte _i;
		private readonly byte _j;
		private readonly byte _k;

		// state of the generator of NewGuid; zero until it is seeded
		private static ulong s_state0;
		private static ulong s_state1;

		/// <summary>From 16 bytes: the first three fields with the least significant byte first, like ToByteArray writes them.</summary>
		public Guid(byte[] b)
		{
			if (b == null) throw new ArgumentNullException("b");
			if (b.Length != 16) throw new ArgumentException("Byte array for Guid must be exactly 16 bytes long.", "b");

			_a = b[0] | (b[1] << 8) | (b[2] << 16) | (b[3] << 24);
			_b = (short)(b[4] | (b[5] << 8));
			_c = (short)(b[6] | (b[7] << 8));
			_d = b[8];
			_e = b[9];
			_f = b[10];
			_g = b[11];
			_h = b[12];
			_i = b[13];
			_j = b[14];
			_k = b[15];
		}

		public Guid(ReadOnlySpan<byte> b)
		{
			if (b.Length != 16) throw new ArgumentException("Byte array for Guid must be exactly 16 bytes long.", "b");

			_a = b[0] | (b[1] << 8) | (b[2] << 16) | (b[3] << 24);
			_b = (short)(b[4] | (b[5] << 8));
			_c = (short)(b[6] | (b[7] << 8));
			_d = b[8];
			_e = b[9];
			_f = b[10];
			_g = b[11];
			_h = b[12];
			_i = b[13];
			_j = b[14];
			_k = b[15];
		}

		public Guid(int a, short b, short c, byte[] d)
		{
			if (d == null) throw new ArgumentNullException("d");
			if (d.Length != 8) throw new ArgumentException("Byte array for Guid must be exactly 8 bytes long.", "d");

			_a = a;
			_b = b;
			_c = c;
			_d = d[0];
			_e = d[1];
			_f = d[2];
			_g = d[3];
			_h = d[4];
			_i = d[5];
			_j = d[6];
			_k = d[7];
		}

		public Guid(int a, short b, short c, byte d, byte e, byte f, byte g, byte h, byte i, byte j, byte k)
		{
			_a = a;
			_b = b;
			_c = c;
			_d = d;
			_e = e;
			_f = f;
			_g = g;
			_h = h;
			_i = i;
			_j = j;
			_k = k;
		}

		public Guid(uint a, ushort b, ushort c, byte d, byte e, byte f, byte g, byte h, byte i, byte j, byte k)
		{
			_a = (int)a;
			_b = (short)b;
			_c = (short)c;
			_d = d;
			_e = e;
			_f = f;
			_g = g;
			_h = h;
			_i = i;
			_j = j;
			_k = k;
		}

		/// <summary>Parses the text of an identifier, see Parse.</summary>
		public Guid(string g)
		{
			if (g == null) throw new ArgumentNullException("g");
			if (!TryParseCore(g.AsSpan(), '\0', out this)) throw new FormatException("Unrecognized Guid format.");
		}

		/// <summary>The two halves of the identifier, most significant digits first.</summary>
		private Guid(ulong high, ulong low)
		{
			_a = (int)(high >> 32);
			_b = (short)(high >> 16);
			_c = (short)high;
			_d = (byte)(low >> 56);
			_e = (byte)(low >> 48);
			_f = (byte)(low >> 40);
			_g = (byte)(low >> 32);
			_h = (byte)(low >> 24);
			_i = (byte)(low >> 16);
			_j = (byte)(low >> 8);
			_k = (byte)low;
		}

		private ulong High => ((ulong)(uint)_a << 32) | ((ulong)(ushort)_b << 16) | (ushort)_c;

		private ulong Low => ((ulong)_d << 56) | ((ulong)_e << 48) | ((ulong)_f << 40) | ((ulong)_g << 32) | ((ulong)_h << 24) | ((ulong)_i << 16) | ((ulong)_j << 8) | _k;

		// ---- new identifiers ----

		/// <summary>A new version 4 (random) identifier; see the type for how random it is.</summary>
		public static Guid NewGuid()
		{
			ulong state0 = s_state0;
			ulong state1 = s_state1;
			if ((state0 | state1) == 0)
			{
				// seeds: the wall clock, the clock of the stopwatch, and the hash code of an object and the clock of the JVM
				object marker = new object();
				ulong seed = (ulong)DateTime.UtcNow.Ticks;
				state0 = Mix(seed ^ ((ulong)RuntimeNative.TimeTicks() << 20));
				state1 = Mix(state0 ^ (ulong)(uint)RuntimeNative.ObjectHashCode(marker) ^ ((ulong)IL2X.Java.Lang.JavaSystem.NanoTime() << 16));
				if ((state0 | state1) == 0) state1 = 0x9E3779B97F4A7C15UL;
			}

			ulong high = Next(ref state0, ref state1);
			ulong low = Next(ref state0, ref state1);
			s_state0 = state0;
			s_state1 = state1;

			// version 4 in the highest digit of the third field, variant 1 in the highest bits of the fourth
			high = (high & 0xFFFFFFFFFFFF0FFFUL) | 0x0000000000004000UL;
			low = (low & 0x3FFFFFFFFFFFFFFFUL) | 0x8000000000000000UL;
			return new Guid(high, low);
		}

		/// <summary>The finalizer of the splitmix64 generator: spreads the bits of a seed.</summary>
		private static ulong Mix(ulong value)
		{
			value += 0x9E3779B97F4A7C15UL;
			value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
			value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
			return value ^ (value >> 31);
		}

		/// <summary>The next number of the xorshift128+ generator.</summary>
		private static ulong Next(ref ulong state0, ref ulong state1)
		{
			ulong x = state0;
			ulong y = state1;
			state0 = y;
			x ^= x << 23;
			state1 = x ^ y ^ (x >> 17) ^ (y >> 26);
			return state1 + y;
		}

		// ---- bytes ----

		/// <summary>The 16 bytes: the first three fields with the least significant byte first, the rest in order.</summary>
		public byte[] ToByteArray()
		{
			byte[] bytes = new byte[16];
			TryWriteBytes(new Span<byte>(bytes));
			return bytes;
		}

		public bool TryWriteBytes(Span<byte> destination)
		{
			if (destination.Length < 16) return false;

			destination[0] = (byte)_a;
			destination[1] = (byte)(_a >> 8);
			destination[2] = (byte)(_a >> 16);
			destination[3] = (byte)(_a >> 24);
			destination[4] = (byte)_b;
			destination[5] = (byte)(_b >> 8);
			destination[6] = (byte)_c;
			destination[7] = (byte)(_c >> 8);
			destination[8] = _d;
			destination[9] = _e;
			destination[10] = _f;
			destination[11] = _g;
			destination[12] = _h;
			destination[13] = _i;
			destination[14] = _j;
			destination[15] = _k;
			return true;
		}

		// ---- equality and order ----

		public override int GetHashCode()
		{
			// the four 32 bit halves of the bytes, like in .NET
			int second = ((ushort)_c << 16) | (ushort)_b;
			int third = _d | (_e << 8) | (_f << 16) | (_g << 24);
			int fourth = _h | (_i << 8) | (_j << 16) | (_k << 24);
			return _a ^ second ^ third ^ fourth;
		}

		public override bool Equals([NotNullWhen(true)] object? o) => o is Guid other && Equals(other);

		public bool Equals(Guid g) => High == g.High && Low == g.Low;

		public int CompareTo(Guid value)
		{
			ulong high = High;
			ulong otherHigh = value.High;
			if (high != otherHigh) return high < otherHigh ? -1 : 1;

			ulong low = Low;
			ulong otherLow = value.Low;
			if (low != otherLow) return low < otherLow ? -1 : 1;
			return 0;
		}

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is Guid other) return CompareTo(other);
			throw new ArgumentException("Object must be of type GUID.", "value");
		}

		public static bool operator ==(Guid a, Guid b) => a.Equals(b);
		public static bool operator !=(Guid a, Guid b) => !a.Equals(b);
		public static bool operator <(Guid left, Guid right) => left.CompareTo(right) < 0;
		public static bool operator <=(Guid left, Guid right) => left.CompareTo(right) <= 0;
		public static bool operator >(Guid left, Guid right) => left.CompareTo(right) > 0;
		public static bool operator >=(Guid left, Guid right) => left.CompareTo(right) >= 0;

		// ---- text ----

		/// <summary>The "D" format: 32 lower case digits in groups separated by hyphens.</summary>
		public override string ToString() => ToString("D", null);

		public string ToString(string? format) => ToString(format, null);

		/// <summary>
		/// "N": 32 digits. "D": groups separated by hyphens. "B": like D in braces. "P": like D in parentheses.
		/// "X": four hexadecimal values in braces, the last one a group of eight bytes.
		/// </summary>
		public string ToString(string? format, IFormatProvider? provider)
		{
			if (string.IsNullOrEmpty(format)) format = "D";
			if (format.Length != 1) throw new FormatException("Format string can be only \"D\", \"d\", \"N\", \"n\", \"P\", \"p\", \"B\", \"b\", \"X\" or \"x\".");

			char[] chars = new char[68];
			int length = 0;
			ulong high = High;
			ulong low = Low;

			switch (format[0])
			{
				case 'N':
				case 'n':
					AppendHex(chars, ref length, high, 16);
					AppendHex(chars, ref length, low, 16);
					break;

				case 'D':
				case 'd':
					AppendGroups(chars, ref length, high, low);
					break;

				case 'B':
				case 'b':
					chars[length++] = '{';
					AppendGroups(chars, ref length, high, low);
					chars[length++] = '}';
					break;

				case 'P':
				case 'p':
					chars[length++] = '(';
					AppendGroups(chars, ref length, high, low);
					chars[length++] = ')';
					break;

				case 'X':
				case 'x':
					chars[length++] = '{';
					AppendPrefixedHex(chars, ref length, high >> 32, 8);
					chars[length++] = ',';
					AppendPrefixedHex(chars, ref length, (high >> 16) & 0xFFFF, 4);
					chars[length++] = ',';
					AppendPrefixedHex(chars, ref length, high & 0xFFFF, 4);
					chars[length++] = ',';
					chars[length++] = '{';
					for (int i = 0; i != 8; ++i)
					{
						if (i != 0) chars[length++] = ',';
						AppendPrefixedHex(chars, ref length, (low >> (56 - i * 8)) & 0xFF, 2);
					}
					chars[length++] = '}';
					chars[length++] = '}';
					break;

				default:
					throw new FormatException("Format string can be only \"D\", \"d\", \"N\", \"n\", \"P\", \"p\", \"B\", \"b\", \"X\" or \"x\".");
			}

			return new string(chars, 0, length);
		}

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format), null), destination, out charsWritten);
		}

		bool ISpanFormattable.TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
		{
			return TryFormat(destination, out charsWritten, format);
		}

		private static void AppendHex(char[] chars, ref int length, ulong value, int digits)
		{
			for (int shift = (digits - 1) * 4; shift >= 0; shift -= 4)
			{
				chars[length++] = "0123456789abcdef"[(int)((value >> shift) & 0xF)];
			}
		}

		private static void AppendPrefixedHex(char[] chars, ref int length, ulong value, int digits)
		{
			chars[length++] = '0';
			chars[length++] = 'x';
			AppendHex(chars, ref length, value, digits);
		}

		private static void AppendGroups(char[] chars, ref int length, ulong high, ulong low)
		{
			AppendHex(chars, ref length, high >> 32, 8);
			chars[length++] = '-';
			AppendHex(chars, ref length, (high >> 16) & 0xFFFF, 4);
			chars[length++] = '-';
			AppendHex(chars, ref length, high & 0xFFFF, 4);
			chars[length++] = '-';
			AppendHex(chars, ref length, low >> 48, 4);
			chars[length++] = '-';
			AppendHex(chars, ref length, low & 0xFFFFFFFFFFFFUL, 12);
		}

		// ---- parsing ----

		public static Guid Parse(string input)
		{
			if (input == null) throw new ArgumentNullException("input");
			return Parse(input.AsSpan());
		}

		public static Guid Parse(ReadOnlySpan<char> input)
		{
			if (!TryParseCore(input, '\0', out Guid result)) throw new FormatException("Unrecognized Guid format.");
			return result;
		}

		public static Guid Parse(string s, IFormatProvider? provider) => Parse(s);
		public static Guid Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s);

		public static bool TryParse([NotNullWhen(true)] string? input, out Guid result)
		{
			if (input == null)
			{
				result = default;
				return false;
			}
			return TryParseCore(input.AsSpan(), '\0', out result);
		}

		public static bool TryParse(ReadOnlySpan<char> input, out Guid result) => TryParseCore(input, '\0', out result);
		public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Guid result) => TryParse(s, out result);
		public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Guid result) => TryParseCore(s, '\0', out result);

		/// <summary>Parses text that has to be in one format: "N", "D", "B", "P" or "X".</summary>
		public static Guid ParseExact(string input, string format)
		{
			if (input == null) throw new ArgumentNullException("input");
			if (format == null) throw new ArgumentNullException("format");
			return ParseExact(input.AsSpan(), format.AsSpan());
		}

		public static Guid ParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format)
		{
			char specifier = CheckFormat(format);
			if (!TryParseCore(input, specifier, out Guid result)) throw new FormatException("Unrecognized Guid format.");
			return result;
		}

		public static bool TryParseExact([NotNullWhen(true)] string? input, [NotNullWhen(true)] string? format, out Guid result)
		{
			if (input == null || format == null)
			{
				result = default;
				return false;
			}
			return TryParseExact(input.AsSpan(), format.AsSpan(), out result);
		}

		public static bool TryParseExact(ReadOnlySpan<char> input, ReadOnlySpan<char> format, out Guid result)
		{
			if (format.Length != 1)
			{
				result = default;
				return false;
			}

			char specifier = (char)(format[0] | 0x20);
			if (specifier != 'n' && specifier != 'd' && specifier != 'b' && specifier != 'p' && specifier != 'x')
			{
				result = default;
				return false;
			}
			return TryParseCore(input, specifier, out result);
		}

		private static char CheckFormat(ReadOnlySpan<char> format)
		{
			if (format.Length == 1)
			{
				char specifier = (char)(format[0] | 0x20);
				if (specifier == 'n' || specifier == 'd' || specifier == 'b' || specifier == 'p' || specifier == 'x') return specifier;
			}
			throw new FormatException("Format string can be only \"D\", \"d\", \"N\", \"n\", \"P\", \"p\", \"B\", \"b\", \"X\" or \"x\".");
		}

		/// <summary>Reads hexadecimal digits into a value; false when one of the characters is no digit.</summary>
		private static bool TryReadHex(ReadOnlySpan<char> text, int start, int digits, ref ulong value)
		{
			for (int i = 0; i != digits; ++i)
			{
				int digit = Number.HexDigitValue(text[start + i]);
				if (digit < 0) return false;
				value = (value << 4) | (uint)digit;
			}
			return true;
		}

		/// <param name="format">The lower case format the text has to be in, or zero for any of them.</param>
		private static bool TryParseCore(ReadOnlySpan<char> text, char format, out Guid result)
		{
			result = default;

			int start = 0;
			int end = text.Length;
			while (start < end && char.IsWhiteSpace(text[start])) ++start;
			while (end > start && char.IsWhiteSpace(text[end - 1])) --end;
			text = text.Slice(start, end - start);
			if (text.Length == 0) return false;

			ulong high = 0;
			ulong low = 0;

			// which format it is shows at the start and in the length
			char first = text[0];
			if (first == '{' && text.Length > 2 && text[1] == '0' && (text[2] | 0x20) == 'x')
			{
				if (format != '\0' && format != 'x') return false;
				return TryParseValues(text, out result);
			}

			if (first == '{' || first == '(')
			{
				if (format != '\0' && format != (first == '{' ? 'b' : 'p')) return false;
				if (text.Length != 38 || text[37] != (first == '{' ? '}' : ')')) return false;
				text = text.Slice(1, 36);
			}
			else if (text.Length == 32)
			{
				if (format != '\0' && format != 'n') return false;
				if (!TryReadHex(text, 0, 16, ref high) || !TryReadHex(text, 16, 16, ref low)) return false;
				result = new Guid(high, low);
				return true;
			}
			else if (format != '\0' && format != 'd')
			{
				return false;
			}

			if (text.Length != 36 || text[8] != '-' || text[13] != '-' || text[18] != '-' || text[23] != '-') return false;
			if (!TryReadHex(text, 0, 8, ref high) || !TryReadHex(text, 9, 4, ref high) || !TryReadHex(text, 14, 4, ref high)) return false;
			if (!TryReadHex(text, 19, 4, ref low) || !TryReadHex(text, 24, 12, ref low)) return false;

			result = new Guid(high, low);
			return true;
		}

		/// <summary>The "X" format: {0xdddddddd,0xdddd,0xdddd,{0xdd,0xdd,0xdd,0xdd,0xdd,0xdd,0xdd,0xdd}}, values without leading zeros are accepted.</summary>
		private static bool TryParseValues(ReadOnlySpan<char> text, out Guid result)
		{
			result = default;

			int position = 0;
			if (!Expect(text, ref position, '{')) return false;

			ulong high = 0;
			if (!TryReadValue(text, ref position, 8, ref high) || !Expect(text, ref position, ',')) return false;
			if (!TryReadValue(text, ref position, 4, ref high) || !Expect(text, ref position, ',')) return false;
			if (!TryReadValue(text, ref position, 4, ref high) || !Expect(text, ref position, ',')) return false;
			if (!Expect(text, ref position, '{')) return false;

			ulong low = 0;
			for (int i = 0; i != 8; ++i)
			{
				if (i != 0 && !Expect(text, ref position, ',')) return false;
				if (!TryReadValue(text, ref position, 2, ref low)) return false;
			}

			if (!Expect(text, ref position, '}') || !Expect(text, ref position, '}') || position != text.Length) return false;

			result = new Guid(high, low);
			return true;
		}

		private static bool Expect(ReadOnlySpan<char> text, ref int position, char c)
		{
			if (position >= text.Length || text[position] != c) return false;
			++position;
			return true;
		}

		/// <summary>Reads "0x" and up to the given number of hexadecimal digits, which are appended to the value as that many digits.</summary>
		private static bool TryReadValue(ReadOnlySpan<char> text, ref int position, int maximumDigits, ref ulong value)
		{
			if (position + 1 >= text.Length || text[position] != '0' || (text[position + 1] | 0x20) != 'x') return false;
			position += 2;

			ulong part = 0;
			int digits = 0;
			while (position < text.Length)
			{
				int digit = Number.HexDigitValue(text[position]);
				if (digit < 0) break;
				if (++digits > maximumDigits) return false;

				part = (part << 4) | (uint)digit;
				++position;
			}
			if (digits == 0) return false;

			value = (value << (maximumDigits * 4)) | part;
			return true;
		}
	}
}
