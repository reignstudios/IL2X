using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace System.Text.Json
{
	/// <summary>
	/// JSON text that was read and checked once and can then be looked at value by value, without types to
	/// deserialize to. The values are <see cref="JsonElement"/>s; they stay tied to their document.
	///
	/// The document keeps the text as UTF-8 and a table with one row for each token (kind, place in the
	/// text, and for objects and arrays where they end and how many members they have).
	///
	/// Deviations from .NET: the memory of a document is not rented from a pool, so Dispose only marks the
	/// document as disposed. There is no JsonNode (the mutable document model of System.Text.Json.Nodes).
	/// </summary>
	public sealed class JsonDocument : IDisposable
	{
		private const int RowSize = 4;

		private readonly byte[] _utf8;
		private int[] _rows;
		private int _rowCount;
		private readonly bool _disposable;
		private bool _disposed;

		private JsonDocument(byte[] utf8, JsonReaderOptions options, bool disposable)
		{
			_utf8 = utf8;
			_rows = new int[RowSize * (utf8.Length / 12 + 4)];
			_disposable = disposable;
			Build(options);
		}

		/// <summary>The value the text consists of.</summary>
		public JsonElement RootElement
		{
			get
			{
				CheckNotDisposed();
				return new JsonElement(this, 0);
			}
		}

		internal bool IsDisposable => _disposable;

		public void Dispose()
		{
			if (_disposable) _disposed = true;
		}

		internal void CheckNotDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("JsonDocument");
		}

		// ---- parsing ----

		public static JsonDocument Parse([StringSyntax(StringSyntaxAttribute.Json)] string json, JsonDocumentOptions options = default)
		{
			if (json == null) throw new ArgumentNullException("json");
			return new JsonDocument(Encoding.UTF8.GetBytes(json), options.ReaderOptions, true);
		}

		public static JsonDocument Parse(ReadOnlyMemory<char> json, JsonDocumentOptions options = default)
		{
			return new JsonDocument(Encoding.UTF8.GetBytes(json.ToString()), options.ReaderOptions, true);
		}

		public static JsonDocument Parse(ReadOnlyMemory<byte> utf8Json, JsonDocumentOptions options = default)
		{
			return new JsonDocument(utf8Json.ToArray(), options.ReaderOptions, true);
		}

		/// <summary>Reads the stream to its end and parses what it holds.</summary>
		public static JsonDocument Parse(Stream utf8Json, JsonDocumentOptions options = default)
		{
			if (utf8Json == null) throw new ArgumentNullException("utf8Json");
			return new JsonDocument(JsonSerializer.ReadToEnd(utf8Json), options.ReaderOptions, true);
		}

		public static async Task<JsonDocument> ParseAsync(Stream utf8Json, JsonDocumentOptions options = default, CancellationToken cancellationToken = default)
		{
			if (utf8Json == null) throw new ArgumentNullException("utf8Json");
			byte[] bytes = await JsonSerializer.ReadToEndAsync(utf8Json, cancellationToken).ConfigureAwait(false);
			return new JsonDocument(bytes, options.ReaderOptions, true);
		}

		/// <summary>Reads one value from a reader: the one it is at, or the next one when it is at a property name or at nothing yet.</summary>
		public static JsonDocument ParseValue(ref Utf8JsonReader reader)
		{
			return new JsonDocument(ReadValueBytes(ref reader), default, true);
		}

		public static bool TryParseValue(ref Utf8JsonReader reader, [NotNullWhen(true)] out JsonDocument? document)
		{
			Utf8JsonReader saved = reader;
			try
			{
				document = ParseValue(ref reader);
				return true;
			}
			catch (JsonException)
			{
				reader = saved;
				document = null;
				return false;
			}
		}

		/// <summary>The bytes of the value at the reader; the reader ends at the last token of the value.</summary>
		internal static byte[] ReadValueBytes(ref Utf8JsonReader reader)
		{
			if (reader.TokenType == JsonTokenType.None || reader.TokenType == JsonTokenType.PropertyName)
			{
				if (!reader.Read()) throw reader.ErrorHere("Expected a value, but instead reached end of data.");
			}

			JsonTokenType tokenType = reader.TokenType;
			if (tokenType == JsonTokenType.EndObject || tokenType == JsonTokenType.EndArray) throw reader.ErrorHere("'" + (tokenType == JsonTokenType.EndObject ? "}" : "]") + "' is an invalid start of a value.");

			int start = (int)reader.TokenStartIndex;
			if (tokenType == JsonTokenType.StartObject || tokenType == JsonTokenType.StartArray) reader.Skip();
			return reader.Slice(start, (int)reader.BytesConsumed).ToArray();
		}

		/// <summary>A document of its own for a value, that needs no disposing.</summary>
		internal static JsonDocument ParseDetached(byte[] utf8) => new JsonDocument(utf8, default, false);

		private int AddRow(JsonTokenType tokenType, bool escaped, int start, int length)
		{
			if (_rowCount * RowSize == _rows.Length) Array.Resize(ref _rows, _rows.Length * 2);
			int row = _rowCount++;
			int at = row * RowSize;
			_rows[at] = (int)tokenType | (escaped ? 0x100 : 0);
			_rows[at + 1] = start;
			_rows[at + 2] = length;
			_rows[at + 3] = 0;
			return row;
		}

		private void Build(JsonReaderOptions options)
		{
			var reader = new Utf8JsonReader(_utf8, options);
			int[] open = new int[16];
			int[] counts = new int[16];
			int depth = 0;

			while (reader.Read())
			{
				JsonTokenType tokenType = reader.TokenType;
				int start = (int)reader.TokenStartIndex;
				switch (tokenType)
				{
					case JsonTokenType.StartObject:
					case JsonTokenType.StartArray:
					{
						if (depth != 0 && _rows[open[depth - 1] * RowSize] == (int)JsonTokenType.StartArray) ++counts[depth - 1];
						if (depth == open.Length)
						{
							Array.Resize(ref open, depth * 2);
							Array.Resize(ref counts, depth * 2);
						}
						open[depth] = AddRow(tokenType, false, start, 0);
						counts[depth] = 0;
						++depth;
						break;
					}

					case JsonTokenType.EndObject:
					case JsonTokenType.EndArray:
					{
						--depth;
						int startRow = open[depth];
						int endRow = AddRow(tokenType, false, start, 1);
						_rows[endRow * RowSize + 3] = counts[depth];
						_rows[startRow * RowSize + 2] = start + 1 - _rows[startRow * RowSize + 1];
						_rows[startRow * RowSize + 3] = endRow;
						break;
					}

					case JsonTokenType.PropertyName:
						++counts[depth - 1];
						AddRow(tokenType, reader.ValueIsEscaped, start + 1, reader.ValueSpan.Length);
						break;

					case JsonTokenType.String:
						if (depth != 0 && _rows[open[depth - 1] * RowSize] == (int)JsonTokenType.StartArray) ++counts[depth - 1];
						AddRow(tokenType, reader.ValueIsEscaped, start + 1, reader.ValueSpan.Length);
						break;

					default:
						if (depth != 0 && _rows[open[depth - 1] * RowSize] == (int)JsonTokenType.StartArray) ++counts[depth - 1];
						AddRow(tokenType, false, start, reader.ValueSpan.Length);
						break;
				}
			}
		}

		// ---- what elements ask ----

		internal JsonTokenType TokenType(int row) => (JsonTokenType)(_rows[row * RowSize] & 0xFF);
		internal bool IsEscaped(int row) => (_rows[row * RowSize] & 0x100) != 0;
		internal ReadOnlySpan<byte> Text(int row) => new ReadOnlySpan<byte>(_utf8, _rows[row * RowSize + 1], _rows[row * RowSize + 2]);

		/// <summary>The row of the end of an object or array.</summary>
		internal int EndRow(int row) => _rows[row * RowSize + 3];

		/// <summary>The number of properties of an object or of elements of an array.</summary>
		internal int Count(int row) => _rows[EndRow(row) * RowSize + 3];

		/// <summary>The row after a value.</summary>
		internal int Next(int row)
		{
			JsonTokenType tokenType = TokenType(row);
			return tokenType == JsonTokenType.StartObject || tokenType == JsonTokenType.StartArray ? EndRow(row) + 1 : row + 1;
		}

		internal string GetString(int row) => JsonHelpers.GetString(Text(row), IsEscaped(row));

		/// <summary>The value as it is in the text, strings with their quotes.</summary>
		internal ReadOnlySpan<byte> RawText(int row)
		{
			int start = _rows[row * RowSize + 1];
			int length = _rows[row * RowSize + 2];
			if (TokenType(row) == JsonTokenType.String || TokenType(row) == JsonTokenType.PropertyName) return new ReadOnlySpan<byte>(_utf8, start - 1, length + 2);
			return new ReadOnlySpan<byte>(_utf8, start, length);
		}

		internal bool NameEquals(int row, ReadOnlySpan<char> name)
		{
			ReadOnlySpan<byte> text = Text(row);
			if (!IsEscaped(row))
			{
				bool ascii = text.Length == name.Length;
				for (int i = 0; i != text.Length && ascii; ++i)
				{
					if (text[i] >= 0x80) ascii = false;
					else if (text[i] != name[i]) return false;
				}
				if (ascii) return true;
			}
			return JsonHelpers.GetString(text, IsEscaped(row)).AsSpan().SequenceEqual(name);
		}

		/// <summary>Writes the value of a row, and everything in it, to a writer.</summary>
		internal void WriteTo(int row, Utf8JsonWriter writer)
		{
			int end = Next(row);
			for (int i = row; i != end; ++i)
			{
				switch (TokenType(i))
				{
					case JsonTokenType.StartObject: writer.WriteStartObject(); break;
					case JsonTokenType.EndObject: writer.WriteEndObject(); break;
					case JsonTokenType.StartArray: writer.WriteStartArray(); break;
					case JsonTokenType.EndArray: writer.WriteEndArray(); break;
					case JsonTokenType.PropertyName: writer.WritePropertyName(GetString(i)); break;
					case JsonTokenType.String: writer.WriteStringValue(GetString(i)); break;
					case JsonTokenType.Number: writer.WriteNumberText(Encoding.UTF8.GetString(Text(i))); break;
					case JsonTokenType.True: writer.WriteBooleanValue(true); break;
					case JsonTokenType.False: writer.WriteBooleanValue(false); break;
					default: writer.WriteNullValue(); break;
				}
			}
		}

		/// <summary>Writes the whole document.</summary>
		public void WriteTo(Utf8JsonWriter writer)
		{
			if (writer == null) throw new ArgumentNullException("writer");
			CheckNotDisposed();
			WriteTo(0, writer);
		}
	}

	/// <summary>A property of a JSON object: its name and its value.</summary>
	public readonly struct JsonProperty
	{
		private readonly JsonDocument _document;
		private readonly int _nameRow;

		internal JsonProperty(JsonDocument document, int nameRow)
		{
			_document = document;
			_nameRow = nameRow;
		}

		public string Name => _document.GetString(_nameRow);
		public JsonElement Value => new JsonElement(_document, _nameRow + 1);

		public bool NameEquals(string? text) => _document.NameEquals(_nameRow, text.AsSpan());
		public bool NameEquals(ReadOnlySpan<char> text) => _document.NameEquals(_nameRow, text);
		public bool NameEquals(ReadOnlySpan<byte> utf8Text) => _document.NameEquals(_nameRow, Encoding.UTF8.GetString(utf8Text).AsSpan());

		public void WriteTo(Utf8JsonWriter writer)
		{
			if (writer == null) throw new ArgumentNullException("writer");
			writer.WritePropertyName(Name);
			Value.WriteTo(writer);
		}

		/// <summary>The property as JSON text: "name": value.</summary>
		public override string ToString() => Encoding.UTF8.GetString(_document.RawText(_nameRow)) + ": " + Value.GetRawText();
	}

	/// <summary>
	/// A value of a <see cref="JsonDocument"/>: an object, an array, a string, a number, true, false or null.
	/// Asking a value for something its kind does not have throws InvalidOperationException; a number that
	/// does not fit the asked type throws FormatException (the TryGet methods return false).
	/// </summary>
	public readonly struct JsonElement
	{
		private readonly JsonDocument? _document;
		private readonly int _row;

		internal JsonElement(JsonDocument document, int row)
		{
			_document = document;
			_row = row;
		}

		private JsonDocument Document
		{
			get
			{
				if (_document == null) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
				_document.CheckNotDisposed();
				return _document;
			}
		}

		public JsonValueKind ValueKind
		{
			get
			{
				if (_document == null) return JsonValueKind.Undefined;
				switch (_document.TokenType(_row))
				{
					case JsonTokenType.StartObject: return JsonValueKind.Object;
					case JsonTokenType.StartArray: return JsonValueKind.Array;
					case JsonTokenType.String: return JsonValueKind.String;
					case JsonTokenType.Number: return JsonValueKind.Number;
					case JsonTokenType.True: return JsonValueKind.True;
					case JsonTokenType.False: return JsonValueKind.False;
					case JsonTokenType.Null: return JsonValueKind.Null;
					default: return JsonValueKind.Undefined;
				}
			}
		}

		private JsonDocument Require(JsonValueKind kind)
		{
			JsonDocument document = Document;
			JsonValueKind actual = ValueKind;
			if (actual != kind)
			{
				throw new InvalidOperationException("The requested operation requires an element of type '" + kind.ToString() + "', but the target element has type '" + actual.ToString() + "'.");
			}
			return document;
		}

		// ---- arrays ----

		public int GetArrayLength() => Require(JsonValueKind.Array).Count(_row);

		/// <summary>The element of an array at an index.</summary>
		public JsonElement this[int index]
		{
			get
			{
				JsonDocument document = Require(JsonValueKind.Array);
				if (index < 0 || index >= document.Count(_row)) throw new IndexOutOfRangeException();

				int row = _row + 1;
				for (int i = 0; i != index; ++i) row = document.Next(row);
				return new JsonElement(document, row);
			}
		}

		public ArrayEnumerator EnumerateArray() => new ArrayEnumerator(Require(JsonValueKind.Array), _row);

		// ---- objects ----

		public int GetPropertyCount() => Require(JsonValueKind.Object).Count(_row);

		public ObjectEnumerator EnumerateObject() => new ObjectEnumerator(Require(JsonValueKind.Object), _row);

		/// <summary>The value of a property of an object; of the last one when the name occurs several times.</summary>
		public bool TryGetProperty(ReadOnlySpan<char> propertyName, out JsonElement value)
		{
			JsonDocument document = Require(JsonValueKind.Object);
			int end = document.EndRow(_row);
			int found = -1;
			for (int row = _row + 1; row != end; row = document.Next(row + 1))
			{
				if (document.NameEquals(row, propertyName)) found = row + 1;
			}

			value = found < 0 ? default : new JsonElement(document, found);
			return found >= 0;
		}

		public bool TryGetProperty(string propertyName, out JsonElement value)
		{
			if (propertyName == null) throw new ArgumentNullException("propertyName");
			return TryGetProperty(propertyName.AsSpan(), out value);
		}

		public bool TryGetProperty(ReadOnlySpan<byte> utf8PropertyName, out JsonElement value) => TryGetProperty(Encoding.UTF8.GetString(utf8PropertyName).AsSpan(), out value);

		public JsonElement GetProperty(string propertyName)
		{
			if (propertyName == null) throw new ArgumentNullException("propertyName");
			if (!TryGetProperty(propertyName.AsSpan(), out JsonElement value)) throw new KeyNotFoundException("The given key was not present in the dictionary.");
			return value;
		}

		public JsonElement GetProperty(ReadOnlySpan<char> propertyName)
		{
			if (!TryGetProperty(propertyName, out JsonElement value)) throw new KeyNotFoundException("The given key was not present in the dictionary.");
			return value;
		}

		public JsonElement GetProperty(ReadOnlySpan<byte> utf8PropertyName)
		{
			if (!TryGetProperty(utf8PropertyName, out JsonElement value)) throw new KeyNotFoundException("The given key was not present in the dictionary.");
			return value;
		}

		// ---- values ----

		/// <summary>The text of a string; null for the value null.</summary>
		public string? GetString()
		{
			JsonDocument document = Document;
			JsonTokenType tokenType = document.TokenType(_row);
			if (tokenType == JsonTokenType.Null) return null;
			if (tokenType != JsonTokenType.String) Require(JsonValueKind.String);
			return document.GetString(_row);
		}

		public bool GetBoolean()
		{
			JsonTokenType tokenType = Document.TokenType(_row);
			if (tokenType == JsonTokenType.True) return true;
			if (tokenType == JsonTokenType.False) return false;
			throw new InvalidOperationException("The requested operation requires an element of type 'Boolean', but the target element has type '" + ValueKind.ToString() + "'.");
		}

		private ReadOnlySpan<byte> NumberText => Require(JsonValueKind.Number).Text(_row);

		public bool TryGetInt64(out long value) => JsonHelpers.TryParseInt64(NumberText, out value);
		public bool TryGetUInt64(out ulong value) => JsonHelpers.TryParseUInt64(NumberText, out value);
		public bool TryGetDouble(out double value) => JsonHelpers.TryParseDouble(NumberText, out value);

		public bool TryGetInt32(out int value)
		{
			bool fits = JsonHelpers.TryParseInt64(NumberText, out long wide) && wide >= int.MinValue && wide <= int.MaxValue;
			value = fits ? (int)wide : 0;
			return fits;
		}

		public bool TryGetUInt32(out uint value)
		{
			bool fits = JsonHelpers.TryParseUInt64(NumberText, out ulong wide) && wide <= uint.MaxValue;
			value = fits ? (uint)wide : 0;
			return fits;
		}

		public bool TryGetInt16(out short value)
		{
			bool fits = JsonHelpers.TryParseInt64(NumberText, out long wide) && wide >= short.MinValue && wide <= short.MaxValue;
			value = fits ? (short)wide : (short)0;
			return fits;
		}

		public bool TryGetUInt16(out ushort value)
		{
			bool fits = JsonHelpers.TryParseUInt64(NumberText, out ulong wide) && wide <= ushort.MaxValue;
			value = fits ? (ushort)wide : (ushort)0;
			return fits;
		}

		public bool TryGetByte(out byte value)
		{
			bool fits = JsonHelpers.TryParseUInt64(NumberText, out ulong wide) && wide <= byte.MaxValue;
			value = fits ? (byte)wide : (byte)0;
			return fits;
		}

		public bool TryGetSByte(out sbyte value)
		{
			bool fits = JsonHelpers.TryParseInt64(NumberText, out long wide) && wide >= sbyte.MinValue && wide <= sbyte.MaxValue;
			value = fits ? (sbyte)wide : (sbyte)0;
			return fits;
		}

		public bool TryGetSingle(out float value)
		{
			bool parsed = JsonHelpers.TryParseDouble(NumberText, out double wide);
			value = (float)wide;
			return parsed;
		}

		public long GetInt64() => TryGetInt64(out long value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public ulong GetUInt64() => TryGetUInt64(out ulong value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public int GetInt32() => TryGetInt32(out int value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public uint GetUInt32() => TryGetUInt32(out uint value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public short GetInt16() => TryGetInt16(out short value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public ushort GetUInt16() => TryGetUInt16(out ushort value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public byte GetByte() => TryGetByte(out byte value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public sbyte GetSByte() => TryGetSByte(out sbyte value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public double GetDouble() => TryGetDouble(out double value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public float GetSingle() => TryGetSingle(out float value) ? value : throw new FormatException("One of the identified items was in an invalid format.");

		private string StringText => Require(JsonValueKind.String).GetString(_row);

		public bool TryGetDateTime(out DateTime value) => JsonHelpers.TryParseDateTime(StringText, out value);
		public bool TryGetDateTimeOffset(out DateTimeOffset value) => JsonHelpers.TryParseDateTimeOffset(StringText, out value);

		public bool TryGetGuid(out Guid value)
		{
			string text = StringText;
			value = default;
			return text.Length == 36 && Guid.TryParse(text, out value);
		}

		public bool TryGetBytesFromBase64([NotNullWhen(true)] out byte[]? value)
		{
			string text = StringText;
			var bytes = new byte[text.Length / 4 * 3 + 3];
			if (!Convert.TryFromBase64String(text, bytes, out int written))
			{
				value = null;
				return false;
			}

			value = new byte[written];
			Buffer.BlockCopy(bytes, 0, value, 0, written);
			return true;
		}

		public DateTime GetDateTime() => TryGetDateTime(out DateTime value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public DateTimeOffset GetDateTimeOffset() => TryGetDateTimeOffset(out DateTimeOffset value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public Guid GetGuid() => TryGetGuid(out Guid value) ? value : throw new FormatException("One of the identified items was in an invalid format.");
		public byte[] GetBytesFromBase64() => TryGetBytesFromBase64(out byte[]? value) ? value : throw new FormatException("One of the identified items was in an invalid format.");

		// ---- text ----

		/// <summary>The value as it is written in the JSON text.</summary>
		public string GetRawText() => Encoding.UTF8.GetString(Document.RawText(_row));

		internal ReadOnlySpan<byte> RawUtf8 => Document.RawText(_row);

		/// <summary>Whether a string is this text; false for null unless the text is null too.</summary>
		public bool ValueEquals(string? text)
		{
			JsonDocument document = Document;
			if (document.TokenType(_row) == JsonTokenType.Null) return text == null;
			return text != null && Require(JsonValueKind.String).NameEquals(_row, text.AsSpan());
		}

		public bool ValueEquals(ReadOnlySpan<char> text)
		{
			JsonDocument document = Document;
			if (document.TokenType(_row) == JsonTokenType.Null) return false;
			return Require(JsonValueKind.String).NameEquals(_row, text);
		}

		public bool ValueEquals(ReadOnlySpan<byte> utf8Text) => ValueEquals(Encoding.UTF8.GetString(utf8Text).AsSpan());

		/// <summary>
		/// Like .NET: the text of a string, "True" and "False", nothing for null, and for numbers, objects and
		/// arrays the JSON text.
		/// </summary>
		public override string ToString()
		{
			if (_document == null) return string.Empty;
			switch (_document.TokenType(_row))
			{
				case JsonTokenType.Null: return string.Empty;
				case JsonTokenType.True: return "True";
				case JsonTokenType.False: return "False";
				case JsonTokenType.String: return Document.GetString(_row);
				default: return GetRawText();
			}
		}

		public void WriteTo(Utf8JsonWriter writer)
		{
			if (writer == null) throw new ArgumentNullException("writer");
			Document.WriteTo(_row, writer);
		}

		/// <summary>A copy of the value that does not depend on its document any more (which may be disposed).</summary>
		public JsonElement Clone()
		{
			JsonDocument document = Document;
			if (!document.IsDisposable) return this;
			return JsonDocument.ParseDetached(document.RawText(_row).ToArray()).RootElement;
		}

		/// <summary>Reads one value from a reader, like <see cref="JsonDocument.ParseValue"/>; the element needs no disposing.</summary>
		public static JsonElement ParseValue(ref Utf8JsonReader reader) => JsonDocument.ParseDetached(JsonDocument.ReadValueBytes(ref reader)).RootElement;

		public static JsonElement Parse([StringSyntax(StringSyntaxAttribute.Json)] string json, JsonDocumentOptions options = default)
		{
			if (json == null) throw new ArgumentNullException("json");
			using (JsonDocument document = JsonDocument.Parse(json, options)) return document.RootElement.Clone();
		}

		public static bool TryParseValue(ref Utf8JsonReader reader, [NotNullWhen(true)] out JsonElement? element)
		{
			Utf8JsonReader saved = reader;
			try
			{
				element = ParseValue(ref reader);
				return true;
			}
			catch (JsonException)
			{
				reader = saved;
				element = null;
				return false;
			}
		}

		/// <summary>Whether two values are the same JSON: objects whatever the order of their properties, numbers by their value as text or as double.</summary>
		public static bool DeepEquals(JsonElement element1, JsonElement element2)
		{
			JsonValueKind kind = element1.ValueKind;
			if (kind != element2.ValueKind) return false;

			switch (kind)
			{
				case JsonValueKind.Object:
				{
					if (element1.GetPropertyCount() != element2.GetPropertyCount()) return false;
					foreach (JsonProperty property in element1.EnumerateObject())
					{
						if (!element2.TryGetProperty(property.Name, out JsonElement other) || !DeepEquals(property.Value, other)) return false;
					}
					return true;
				}

				case JsonValueKind.Array:
				{
					if (element1.GetArrayLength() != element2.GetArrayLength()) return false;
					ArrayEnumerator others = element2.EnumerateArray();
					foreach (JsonElement item in element1.EnumerateArray())
					{
						others.MoveNext();
						if (!DeepEquals(item, others.Current)) return false;
					}
					return true;
				}

				case JsonValueKind.String:
					return element1.GetString() == element2.GetString();

				case JsonValueKind.Number:
					if (element1.GetRawText() == element2.GetRawText()) return true;
					return element1.TryGetDouble(out double first) && element2.TryGetDouble(out double second) && first == second;

				default:
					return true;
			}
		}

		/// <summary>Goes through the elements of an array.</summary>
		public struct ArrayEnumerator : IEnumerable<JsonElement>, IEnumerator<JsonElement>
		{
			private readonly JsonDocument _document;
			private readonly int _start;
			private readonly int _end;
			private int _row;

			internal ArrayEnumerator(JsonDocument document, int arrayRow)
			{
				_document = document;
				_start = arrayRow;
				_end = document.EndRow(arrayRow);
				_row = -1;
			}

			public JsonElement Current => _row < 0 || _row >= _end ? default : new JsonElement(_document, _row);
			object IEnumerator.Current => Current;

			public ArrayEnumerator GetEnumerator()
			{
				ArrayEnumerator copy = this;
				copy._row = -1;
				return copy;
			}

			IEnumerator<JsonElement> IEnumerable<JsonElement>.GetEnumerator() => GetEnumerator();
			IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

			public bool MoveNext()
			{
				if (_row >= _end) return false;
				_row = _row < 0 ? _start + 1 : _document.Next(_row);
				return _row < _end;
			}

			public void Reset() => _row = -1;

			public void Dispose() => _row = _end;
		}

		/// <summary>Goes through the properties of an object, in the order of the text.</summary>
		public struct ObjectEnumerator : IEnumerable<JsonProperty>, IEnumerator<JsonProperty>
		{
			private readonly JsonDocument _document;
			private readonly int _start;
			private readonly int _end;
			private int _row;

			internal ObjectEnumerator(JsonDocument document, int objectRow)
			{
				_document = document;
				_start = objectRow;
				_end = document.EndRow(objectRow);
				_row = -1;
			}

			public JsonProperty Current => _row < 0 || _row >= _end ? default : new JsonProperty(_document, _row);
			object IEnumerator.Current => Current;

			public ObjectEnumerator GetEnumerator()
			{
				ObjectEnumerator copy = this;
				copy._row = -1;
				return copy;
			}

			IEnumerator<JsonProperty> IEnumerable<JsonProperty>.GetEnumerator() => GetEnumerator();
			IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

			public bool MoveNext()
			{
				if (_row >= _end) return false;
				_row = _row < 0 ? _start + 1 : _document.Next(_row + 1);
				return _row < _end;
			}

			public void Reset() => _row = -1;

			public void Dispose() => _row = _end;
		}
	}
}
