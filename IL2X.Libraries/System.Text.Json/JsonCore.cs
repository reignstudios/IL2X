using System.Globalization;
using System.Text.Encodings.Web;

namespace System.Text.Json
{
	/// <summary>
	/// JSON text that is not valid, or a value that does not fit the type it is read as.
	/// Like in .NET the message ends with where: the path of the value (for the serializer), the number of
	/// the line and the position in it, both counted from 0 in bytes of UTF-8.
	/// </summary>
	public class JsonException : Exception
	{
		private string? _text;
		private StringBuilder? _segments;
		private string? _path;

		public JsonException()
		{
		}

		public JsonException(string? message) : base(message)
		{
			_text = message;
		}

		public JsonException(string? message, Exception? innerException) : base(message, innerException)
		{
			_text = message;
		}

		public JsonException(string? message, string? path, long? lineNumber, long? bytePositionInLine) : base(message)
		{
			_text = message;
			_path = path;
			LineNumber = lineNumber;
			BytePositionInLine = bytePositionInLine;
		}

		public JsonException(string? message, string? path, long? lineNumber, long? bytePositionInLine, Exception? innerException) : base(message, innerException)
		{
			_text = message;
			_path = path;
			LineNumber = lineNumber;
			BytePositionInLine = bytePositionInLine;
		}

		/// <summary>An exception of the readers and the serializer themselves: its message ends with the place of the error.</summary>
		internal static JsonException Create(string message, Exception? innerException = null)
		{
			var error = new JsonException(message, innerException);
			error.AppendPathInformation = true;
			return error;
		}

		/// <summary>
		/// Whether the place (path, line, position) is added to the message. Like in .NET that is so for the
		/// exceptions of the readers and the serializer, and for exceptions of converters that have no
		/// message; the message of a converter of the program stays as it is.
		/// </summary>
		internal bool AppendPathInformation;

		/// <summary>The number of line feeds before the place of the error.</summary>
		public long? LineNumber { get; internal set; }

		/// <summary>The number of bytes between the start of the line and the place of the error.</summary>
		public long? BytePositionInLine { get; internal set; }

		/// <summary>Where the value is in the JSON text, like "$.items[2].name".</summary>
		public string? Path
		{
			get => _path;
			internal set => _path = value;
		}

		public override string Message
		{
			get
			{
				if (!AppendPathInformation) return _text ?? base.Message;
				if (_path == null && LineNumber == null) return _text ?? string.Empty;

				var message = new StringBuilder(_text ?? string.Empty);
				if (message.Length != 0 && message[message.Length - 1] != ' ') message.Append(' ');
				if (_path != null) message.Append("Path: ").Append(_path).Append(" | ");
				message.Append("LineNumber: ").Append(LineNumber ?? 0).Append(" | BytePositionInLine: ").Append(BytePositionInLine ?? 0).Append('.');
				return message.ToString();
			}
		}

		/// <summary>An exception without a message gets the one of a value that could not be converted.</summary>
		internal void EnsureMessage(Type type)
		{
			if (!string.IsNullOrEmpty(_text)) return;
			_text = "The JSON value could not be converted to " + type.ToString() + ".";
			AppendPathInformation = true;
		}

		/// <summary>Puts a property or an element in front of the path while the exception travels outwards.</summary>
		internal void PrependProperty(string name)
		{
			if (_path != null) return;
			_segments ??= new StringBuilder();

			bool plain = name.Length != 0;
			for (int i = 0; i != name.Length && plain; ++i)
			{
				char c = name[i];
				plain = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
			}
			_segments.Insert(0, plain ? "." + name : "['" + name + "']");
		}

		internal void PrependIndex(int index)
		{
			if (_path != null) return;
			_segments ??= new StringBuilder();
			_segments.Insert(0, "[" + index.ToString() + "]");
		}

		/// <summary>The serializer is done with the exception: it has a path from the root from here on.</summary>
		internal void CompletePath()
		{
			if (_path != null) return;
			_path = _segments != null ? "$" + _segments.ToString() : "$";
		}
	}

	public enum JsonTokenType : byte
	{
		None = 0,
		StartObject = 1,
		EndObject = 2,
		StartArray = 3,
		EndArray = 4,
		PropertyName = 5,
		Comment = 6,
		String = 7,
		Number = 8,
		True = 9,
		False = 10,
		Null = 11
	}

	public enum JsonValueKind : byte
	{
		Undefined = 0,
		Object = 1,
		Array = 2,
		String = 3,
		Number = 4,
		True = 5,
		False = 6,
		Null = 7
	}

	public enum JsonCommentHandling : byte
	{
		/// <summary>A comment is an error.</summary>
		Disallow = 0,
		/// <summary>Comments are read over.</summary>
		Skip = 1,
		/// <summary>Comments are tokens of their own (readers only).</summary>
		Allow = 2
	}

	public enum JsonSerializerDefaults
	{
		General = 0,
		/// <summary>What web APIs use: camel case names, names read without regard to case, numbers read from strings too.</summary>
		Web = 1
	}

	public struct JsonReaderOptions
	{
		private int _maxDepth;

		public bool AllowTrailingCommas { get; set; }
		public JsonCommentHandling CommentHandling { get; set; }

		/// <summary>The deepest nesting of objects and arrays that is read; 0 stands for 64.</summary>
		public int MaxDepth
		{
			readonly get => _maxDepth;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Max depth must be positive.");
				_maxDepth = value;
			}
		}

		/// <summary>Several values may follow each other, separated by white space.</summary>
		public bool AllowMultipleValues { get; set; }
	}

	public struct JsonDocumentOptions
	{
		private int _maxDepth;

		public bool AllowTrailingCommas { get; set; }
		public JsonCommentHandling CommentHandling { get; set; }
		public bool AllowDuplicateProperties { get; set; }

		public int MaxDepth
		{
			readonly get => _maxDepth;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Max depth must be positive.");
				_maxDepth = value;
			}
		}

		internal JsonReaderOptions ReaderOptions
		{
			get
			{
				if (CommentHandling == JsonCommentHandling.Allow) throw new ArgumentOutOfRangeException("value", "Comments cannot be stored in a JsonDocument, only the Skip and Disallow comment handling modes are supported.");
				return new JsonReaderOptions { AllowTrailingCommas = AllowTrailingCommas, CommentHandling = CommentHandling, MaxDepth = MaxDepth };
			}
		}
	}

	public struct JsonWriterOptions
	{
		private int _maxDepth;
		private int _indentSize;
		private char _indentCharacter;
		private string? _newLine;

		/// <summary>Which characters are escaped; null stands for <see cref="JavaScriptEncoder.Default"/>.</summary>
		public JavaScriptEncoder? Encoder { get; set; }

		/// <summary>Every value on a line of its own, indented by its depth.</summary>
		public bool Indented { get; set; }

		/// <summary>A space (the default) or a tab.</summary>
		public char IndentCharacter
		{
			readonly get => _indentCharacter == 0 ? ' ' : _indentCharacter;
			set
			{
				if (value != ' ' && value != '\t') throw new ArgumentOutOfRangeException("value", "Supported indentation characters are space and horizontal tab.");
				_indentCharacter = value;
			}
		}

		/// <summary>The number of indentation characters for each level; 2 by default.</summary>
		public int IndentSize
		{
			readonly get => _indentSize == 0 ? 2 : _indentSize - 1;
			set
			{
				if (value < 0 || value > 127) throw new ArgumentOutOfRangeException("value", "Indentation size must be between 0 and 127.");
				_indentSize = value + 1;
			}
		}

		/// <summary>The deepest nesting that is written; 0 stands for 1000.</summary>
		public int MaxDepth
		{
			readonly get => _maxDepth;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Max depth must be positive.");
				_maxDepth = value;
			}
		}

		/// <summary>The end of a line of indented text: "\n" or "\r\n". The default is Environment.NewLine, which is "\n" in IL2X on every platform.</summary>
		public string NewLine
		{
			readonly get => _newLine ?? Environment.NewLine;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				if (value != "\n" && value != "\r\n") throw new ArgumentOutOfRangeException("value", "New line can be only \"\\n\" or \"\\r\\n\".");
				_newLine = value;
			}
		}

		/// <summary>The writer does not check that what is written is a JSON value.</summary>
		public bool SkipValidation { get; set; }
	}

	/// <summary>A piece of text that is already escaped for JSON: property names that are written again and again.</summary>
	public readonly struct JsonEncodedText : IEquatable<JsonEncodedText>
	{
		private readonly byte[]? _utf8;
		private readonly string? _value;

		private JsonEncodedText(byte[] utf8)
		{
			_utf8 = utf8;
			_value = Encoding.UTF8.GetString(utf8);
		}

		/// <summary>The escaped text as UTF-8, without quotes.</summary>
		public ReadOnlySpan<byte> EncodedUtf8Bytes => _utf8;

		/// <summary>The escaped text.</summary>
		public string Value => _value ?? string.Empty;

		public static JsonEncodedText Encode(string value, JavaScriptEncoder? encoder = null)
		{
			if (value == null) throw new ArgumentNullException("value");
			return Encode(value.AsSpan(), encoder);
		}

		public static JsonEncodedText Encode(ReadOnlySpan<char> value, JavaScriptEncoder? encoder = null)
		{
			var buffer = new JsonBuffer(value.Length + 8);
			buffer.AddEscaped(value, encoder ?? JavaScriptEncoder.Default);
			return new JsonEncodedText(buffer.Written.ToArray());
		}

		public static JsonEncodedText Encode(ReadOnlySpan<byte> utf8Value, JavaScriptEncoder? encoder = null) => Encode(Encoding.UTF8.GetString(utf8Value).AsSpan(), encoder);

		public bool Equals(JsonEncodedText other) => Value == other.Value;
		public override bool Equals(object? obj) => obj is JsonEncodedText other && Equals(other);
		public override int GetHashCode() => Value.GetHashCode();
		public override string ToString() => Value;
	}

	/// <summary>Turns the name of a property of a type into the name it has in JSON.</summary>
	public abstract class JsonNamingPolicy
	{
		private static readonly JsonNamingPolicy s_camelCase = new CamelCasePolicy();
		private static readonly JsonNamingPolicy s_snakeLower = new SeparatorPolicy('_', true);
		private static readonly JsonNamingPolicy s_snakeUpper = new SeparatorPolicy('_', false);
		private static readonly JsonNamingPolicy s_kebabLower = new SeparatorPolicy('-', true);
		private static readonly JsonNamingPolicy s_kebabUpper = new SeparatorPolicy('-', false);

		protected JsonNamingPolicy() { }

		/// <summary>"FirstName" becomes "firstName".</summary>
		public static JsonNamingPolicy CamelCase => s_camelCase;
		/// <summary>"FirstName" becomes "first_name".</summary>
		public static JsonNamingPolicy SnakeCaseLower => s_snakeLower;
		/// <summary>"FirstName" becomes "FIRST_NAME".</summary>
		public static JsonNamingPolicy SnakeCaseUpper => s_snakeUpper;
		/// <summary>"FirstName" becomes "first-name".</summary>
		public static JsonNamingPolicy KebabCaseLower => s_kebabLower;
		/// <summary>"FirstName" becomes "FIRST-NAME".</summary>
		public static JsonNamingPolicy KebabCaseUpper => s_kebabUpper;

		public abstract string ConvertName(string name);

		private sealed class CamelCasePolicy : JsonNamingPolicy
		{
			public override string ConvertName(string name)
			{
				if (string.IsNullOrEmpty(name) || !char.IsUpper(name[0])) return name;

				// like .NET: the capitals at the start become small, except the last one of several when a small letter follows it ("URLValue" is "urlValue")
				char[] chars = name.ToCharArray();
				for (int i = 0; i != chars.Length; ++i)
				{
					if (i == 1 && !char.IsUpper(chars[i])) break;

					bool hasNext = i + 1 < chars.Length;
					if (i > 0 && hasNext && !char.IsUpper(chars[i + 1]))
					{
						if (chars[i + 1] == ' ') chars[i] = char.ToLowerInvariant(chars[i]);
						break;
					}
					chars[i] = char.ToLowerInvariant(chars[i]);
				}
				return new string(chars);
			}
		}

		private sealed class SeparatorPolicy : JsonNamingPolicy
		{
			private readonly char _separator;
			private readonly bool _lower;

			internal SeparatorPolicy(char separator, bool lower)
			{
				_separator = separator;
				_lower = lower;
			}

			public override string ConvertName(string name)
			{
				if (name == null) throw new ArgumentNullException("name");

				// 0 nothing yet, 1 after a capital, 2 after a small letter or a digit, 3 after a space
				int state = 0;
				var result = new StringBuilder(name.Length + 8);
				for (int i = 0; i != name.Length; ++i)
				{
					char c = name[i];
					if (char.IsUpper(c))
					{
						if (state == 2 || state == 3) result.Append(_separator);
						else if (state == 1 && i + 1 < name.Length && char.IsLower(name[i + 1])) result.Append(_separator);

						result.Append(_lower ? char.ToLowerInvariant(c) : c);
						state = 1;
					}
					else if (char.IsLower(c) || char.IsDigit(c))
					{
						if (state == 3) result.Append(_separator);
						result.Append(_lower ? c : char.ToUpperInvariant(c));
						state = 2;
					}
					else if (c == ' ' || c == '\u00A0')
					{
						if (state != 0) state = 3;
					}
					else
					{
						result.Append(c);
						state = 0;
					}
				}
				return result.ToString();
			}
		}
	}

	/// <summary>The bytes of JSON text while it is written: an array that grows.</summary>
	internal sealed class JsonBuffer
	{
		internal byte[] Bytes;
		internal int Count;

		internal JsonBuffer(int capacity)
		{
			Bytes = new byte[capacity < 16 ? 16 : capacity];
		}

		internal ReadOnlySpan<byte> Written => new ReadOnlySpan<byte>(Bytes, 0, Count);

		internal void Ensure(int more)
		{
			if (Count + more <= Bytes.Length) return;

			int size = Bytes.Length * 2;
			if (size < Count + more) size = Count + more;
			var grown = new byte[size];
			Buffer.BlockCopy(Bytes, 0, grown, 0, Count);
			Bytes = grown;
		}

		internal void Add(byte value)
		{
			if (Count == Bytes.Length) Ensure(1);
			Bytes[Count++] = value;
		}

		internal void Add(ReadOnlySpan<byte> values)
		{
			Ensure(values.Length);
			values.CopyTo(new Span<byte>(Bytes, Count, values.Length));
			Count += values.Length;
		}

		/// <summary>Text that is ASCII: numbers, literals.</summary>
		internal void AddAscii(string text)
		{
			Ensure(text.Length);
			for (int i = 0; i != text.Length; ++i) Bytes[Count++] = (byte)text[i];
		}

		internal void AddRepeated(byte value, int count)
		{
			Ensure(count);
			for (int i = 0; i != count; ++i) Bytes[Count++] = value;
		}

		internal void AddInt64(long value)
		{
			if (value < 0)
			{
				Add((byte)'-');
				AddUInt64((ulong)(-(value + 1)) + 1);
			}
			else
			{
				AddUInt64((ulong)value);
			}
		}

		internal void AddUInt64(ulong value)
		{
			Ensure(20);
			int digits = 1;
			for (ulong rest = value; rest >= 10; rest /= 10) ++digits;

			int end = Count + digits;
			for (int i = end - 1; i >= Count; --i)
			{
				Bytes[i] = (byte)('0' + (int)(value % 10));
				value /= 10;
			}
			Count = end;
		}

		private static byte Hex(int digit) => (byte)(digit < 10 ? '0' + digit : 'A' + digit - 10);

		private void AddUnicodeEscape(int unit)
		{
			Ensure(6);
			Bytes[Count++] = (byte)'\\';
			Bytes[Count++] = (byte)'u';
			Bytes[Count++] = Hex(unit >> 12);
			Bytes[Count++] = Hex((unit >> 8) & 15);
			Bytes[Count++] = Hex((unit >> 4) & 15);
			Bytes[Count++] = Hex(unit & 15);
		}

		/// <summary>The text as the content of a JSON string: UTF-8, with the characters escaped the encoder does not let through.</summary>
		internal void AddEscaped(ReadOnlySpan<char> text, JavaScriptEncoder encoder)
		{
			Ensure(text.Length + 2);
			for (int i = 0; i != text.Length; ++i)
			{
				char c = text[i];
				if (c >= 0xD800 && c <= 0xDFFF)
				{
					// a pair is written as two escapes, like .NET does; half a pair is not a character
					if (c <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF)
					{
						AddUnicodeEscape(c);
						AddUnicodeEscape(text[++i]);
					}
					else
					{
						AddUnicodeEscape(0xFFFD);
					}
				}
				else if (!encoder.MustEscape(c))
				{
					if (c < 0x80)
					{
						Add((byte)c);
					}
					else if (c < 0x800)
					{
						Ensure(2);
						Bytes[Count++] = (byte)(0xC0 | (c >> 6));
						Bytes[Count++] = (byte)(0x80 | (c & 0x3F));
					}
					else
					{
						Ensure(3);
						Bytes[Count++] = (byte)(0xE0 | (c >> 12));
						Bytes[Count++] = (byte)(0x80 | ((c >> 6) & 0x3F));
						Bytes[Count++] = (byte)(0x80 | (c & 0x3F));
					}
				}
				else
				{
					int shortForm = encoder.ShortForm(c);
					if (shortForm != 0)
					{
						Ensure(2);
						Bytes[Count++] = (byte)'\\';
						Bytes[Count++] = (byte)shortForm;
					}
					else
					{
						AddUnicodeEscape(c);
					}
				}
			}
		}
	}

	/// <summary>What readers, documents and converters share: the content of strings and the forms of values in JSON.</summary>
	internal static class JsonHelpers
	{
		/// <summary>
		/// The Source of the exceptions a reader throws when it is asked for a value the token is not
		/// (InvalidOperationException, FormatException): the serializer turns these into JsonExceptions that
		/// say where, and no other exceptions of those types. .NET marks them the same way.
		/// </summary>
		internal const string Rethrowable = "System.Text.Json.Rethrowable";

		internal static InvalidOperationException InvalidOperation(string message)
		{
			var error = new InvalidOperationException(message);
			error.Source = Rethrowable;
			return error;
		}

		internal static FormatException Format(string message)
		{
			var error = new FormatException(message);
			error.Source = Rethrowable;
			return error;
		}

		private static int HexValue(byte c)
		{
			if (c >= '0' && c <= '9') return c - '0';
			if (c >= 'a' && c <= 'f') return c - 'a' + 10;
			if (c >= 'A' && c <= 'F') return c - 'A' + 10;
			return -1;
		}

		/// <summary>The four hexadecimal digits at an index, or -1.</summary>
		internal static int HexUnit(ReadOnlySpan<byte> text, int index)
		{
			if (index + 4 > text.Length) return -1;
			int unit = 0;
			for (int i = 0; i != 4; ++i)
			{
				int digit = HexValue(text[index + i]);
				if (digit < 0) return -1;
				unit = unit << 4 | digit;
			}
			return unit;
		}

		/// <summary>Whether bytes are UTF-8 as the standard wants it: no stray or missing bytes, nothing longer than needed, no halves of pairs.</summary>
		internal static bool IsUtf8(ReadOnlySpan<byte> bytes)
		{
			int i = 0;
			while (i < bytes.Length)
			{
				int first = bytes[i];
				if (first < 0x80)
				{
					++i;
					continue;
				}

				int more;
				int smallest;
				int code;
				if (first >= 0xC2 && first <= 0xDF)
				{
					more = 1;
					smallest = 0x80;
					code = first & 0x1F;
				}
				else if (first >= 0xE0 && first <= 0xEF)
				{
					more = 2;
					smallest = 0x800;
					code = first & 0x0F;
				}
				else if (first >= 0xF0 && first <= 0xF4)
				{
					more = 3;
					smallest = 0x10000;
					code = first & 0x07;
				}
				else
				{
					return false;
				}

				if (i + more >= bytes.Length) return false;
				for (int k = 1; k <= more; ++k)
				{
					int next = bytes[i + k];
					if ((next & 0xC0) != 0x80) return false;
					code = code << 6 | (next & 0x3F);
				}
				if (code < smallest || code > 0x10FFFF || (code >= 0xD800 && code <= 0xDFFF)) return false;
				i += more + 1;
			}
			return true;
		}

		/// <summary>The text of UTF-8 of a JSON string; like .NET, bytes that are not UTF-8 are an error and not replaced.</summary>
		private static string Utf8Text(ReadOnlySpan<byte> bytes)
		{
			if (!IsUtf8(bytes)) throw new InvalidOperationException("Cannot transcode invalid UTF-8 JSON text to UTF-16 string.");
			return Encoding.UTF8.GetString(bytes);
		}

		/// <summary>The text of the content of a JSON string (what is between the quotes).</summary>
		internal static string GetString(ReadOnlySpan<byte> content, bool hasEscapes)
		{
			if (!hasEscapes) return Utf8Text(content);

			// the pieces between escape sequences are UTF-8; the sequences are characters of UTF-16
			var text = new StringBuilder(content.Length);
			int start = 0;
			int i = 0;
			while (i < content.Length)
			{
				if (content[i] != (byte)'\\')
				{
					++i;
					continue;
				}

				if (i != start) text.Append(Utf8Text(content.Slice(start, i - start)));
				if (i + 1 >= content.Length) throw new InvalidOperationException("Cannot read incomplete escape sequence in JSON text.");

				byte kind = content[i + 1];
				i += 2;
				switch (kind)
				{
					case (byte)'"': text.Append('"'); break;
					case (byte)'\\': text.Append('\\'); break;
					case (byte)'/': text.Append('/'); break;
					case (byte)'b': text.Append('\b'); break;
					case (byte)'f': text.Append('\f'); break;
					case (byte)'n': text.Append('\n'); break;
					case (byte)'r': text.Append('\r'); break;
					case (byte)'t': text.Append('\t'); break;
					case (byte)'u':
					{
						int unit = HexUnit(content, i);
						if (unit < 0) throw new InvalidOperationException("Cannot read invalid escape sequence in JSON text.");
						i += 4;

						if (unit >= 0xD800 && unit <= 0xDFFF)
						{
							// half of a pair: the other half has to follow as an escape sequence
							int low = unit <= 0xDBFF && i + 1 < content.Length && content[i] == (byte)'\\' && content[i + 1] == (byte)'u' ? HexUnit(content, i + 2) : -1;
							if (low < 0xDC00 || low > 0xDFFF) throw new InvalidOperationException("Cannot read invalid UTF-16 JSON text as string. Invalid surrogate value: '" + unit.ToString("X4") + "'.");
							text.Append((char)unit).Append((char)low);
							i += 6;
						}
						else
						{
							text.Append((char)unit);
						}
						break;
					}
					default:
						throw new InvalidOperationException("Cannot read invalid escape sequence in JSON text.");
				}
				start = i;
			}

			if (start != content.Length) text.Append(Utf8Text(content.Slice(start)));
			return text.ToString();
		}

		/// <summary>An integer as JSON writes it: no fraction and no exponent.</summary>
		internal static bool TryParseInt64(ReadOnlySpan<byte> text, out long value)
		{
			value = 0;
			int i = 0;
			bool negative = false;
			if (text.Length != 0 && text[0] == (byte)'-')
			{
				negative = true;
				i = 1;
			}
			if (i == text.Length) return false;

			ulong magnitude = 0;
			for (; i != text.Length; ++i)
			{
				int digit = text[i] - '0';
				if (digit < 0 || digit > 9) return false;
				if (magnitude > (ulong.MaxValue - (ulong)digit) / 10) return false;
				magnitude = magnitude * 10 + (ulong)digit;
			}

			if (negative)
			{
				if (magnitude > 9223372036854775808UL) return false;
				value = (long)(0 - magnitude);
			}
			else
			{
				if (magnitude > long.MaxValue) return false;
				value = (long)magnitude;
			}
			return true;
		}

		internal static bool TryParseUInt64(ReadOnlySpan<byte> text, out ulong value)
		{
			value = 0;
			if (text.Length == 0) return false;
			for (int i = 0; i != text.Length; ++i)
			{
				int digit = text[i] - '0';
				if (digit < 0 || digit > 9) return false;
				if (value > (ulong.MaxValue - (ulong)digit) / 10) return false;
				value = value * 10 + (ulong)digit;
			}
			return true;
		}

		internal static bool TryParseDouble(ReadOnlySpan<byte> text, out double value)
		{
			char[] chars = new char[text.Length];
			for (int i = 0; i != text.Length; ++i) chars[i] = (char)text[i];
			return double.TryParse(new string(chars), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
		}

		/// <summary>A number as JSON has it; NaN and the infinities have no such form.</summary>
		internal static string FormatDouble(double value)
		{
			if (double.IsNaN(value) || double.IsInfinity(value))
			{
				throw new ArgumentException("'" + NamedDouble(value) + "' is not a valid JSON number. Either enable 'JsonNumberHandling.AllowNamedFloatingPointLiterals' or write the value as a string.");
			}
			return value.ToString(CultureInfo.InvariantCulture);
		}

		internal static string FormatSingle(float value)
		{
			if (float.IsNaN(value) || float.IsInfinity(value))
			{
				throw new ArgumentException("'" + NamedDouble(value) + "' is not a valid JSON number. Either enable 'JsonNumberHandling.AllowNamedFloatingPointLiterals' or write the value as a string.");
			}
			return value.ToString(CultureInfo.InvariantCulture);
		}

		internal static string NamedDouble(double value) => double.IsNaN(value) ? "NaN" : value > 0 ? "Infinity" : "-Infinity";

		/// <summary>A DateTime as System.Text.Json writes it: "Z" for UTC, the offset for local time, nothing for a time of no kind.</summary>
		internal static string FormatDateTime(DateTime value)
		{
			if (value.Kind == DateTimeKind.Utc) return Iso8601.Format(value.Ticks, Iso8601.ZoneUtc, 0, false);
			if (value.Kind == DateTimeKind.Local) return Iso8601.Format(value.Ticks, Iso8601.ZoneOffset, Iso8601.LocalOffsetMinutes(value), false);
			return Iso8601.Format(value.Ticks, Iso8601.ZoneNone, 0, false);
		}

		internal static string FormatDateTimeOffset(DateTimeOffset value) => Iso8601.Format(value.Ticks, Iso8601.ZoneOffset, (int)(value.Offset.Ticks / 600000000), false);

		/// <summary>Like System.Text.Json: "Z" makes a time in UTC, an offset a local time, neither a time of no kind.</summary>
		internal static bool TryParseDateTime(string text, out DateTime value)
		{
			value = default;
			if (!Iso8601.TryParse(text.AsSpan(), out long ticks, out int zone, out int offsetMinutes)) return false;

			if (zone == Iso8601.ZoneNone)
			{
				value = new DateTime(ticks, DateTimeKind.Unspecified);
				return true;
			}

			long utc = ticks - offsetMinutes * 600000000L;
			if (utc < 0 || utc > DateTime.MaxValue.Ticks) return false;
			value = new DateTime(utc, DateTimeKind.Utc);
			if (zone == Iso8601.ZoneOffset) value = value.ToLocalTime();
			return true;
		}

		internal static bool TryParseDateTimeOffset(string text, out DateTimeOffset value)
		{
			value = default;
			if (!Iso8601.TryParse(text.AsSpan(), out long ticks, out int zone, out int offsetMinutes)) return false;

			// without an offset the time is local, like for DateTimeOffset.Parse
			if (zone == Iso8601.ZoneNone) offsetMinutes = Iso8601.LocalOffsetMinutes(new DateTime(ticks, DateTimeKind.Local));
			long utc = ticks - offsetMinutes * 600000000L;
			if (utc < 0 || utc > DateTime.MaxValue.Ticks) return false;
			value = new DateTimeOffset(ticks, new TimeSpan(offsetMinutes * 600000000L));
			return true;
		}

		/// <summary>The line and the position in it of an offset in JSON text, both counted from 0.</summary>
		internal static void GetPosition(ReadOnlySpan<byte> text, int offset, out long line, out long positionInLine)
		{
			line = 0;
			int lineStart = 0;
			if (offset > text.Length) offset = text.Length;
			for (int i = 0; i < offset; ++i)
			{
				if (text[i] == (byte)'\n')
				{
					++line;
					lineStart = i + 1;
				}
			}
			positionInLine = offset - lineStart;
		}
	}
}
