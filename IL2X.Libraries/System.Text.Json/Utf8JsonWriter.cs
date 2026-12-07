using System.Buffers;
using System.IO;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;

namespace System.Text.Json
{
	/// <summary>
	/// Writes JSON text as UTF-8, value by value, to a stream or to an <see cref="IBufferWriter{T}"/>.
	/// The text is collected in memory until <see cref="Flush"/> (or Dispose) hands it on.
	///
	/// Deviations from .NET:
	/// - There are no overloads for Decimal (IL2X has no Decimal) and none that write a string in pieces
	///   (WriteStringValueSegment, WriteBase64StringSegment).
	/// - Strings given as UTF-8 are decoded and encoded again; bytes that are not UTF-8 become U+FFFD instead
	///   of an ArgumentException.
	/// - The messages of the InvalidOperationExceptions for values at places where JSON allows none are shorter.
	/// The overloads that write a property with its value are in Utf8JsonWriter.Properties.cs.
	/// </summary>
	public sealed partial class Utf8JsonWriter : IDisposable, IAsyncDisposable
	{
		private const int DefaultMaxDepth = 1000;

		private JsonBuffer _buffer;
		private Stream? _stream;
		private IBufferWriter<byte>? _output;
		private JsonWriterOptions _options;
		private JavaScriptEncoder _encoder;

		/// <summary>For each open object or array whether it is an object.</summary>
		private bool[] _isObject = new bool[16];
		private int _depth;
		private bool _needComma;
		private JsonTokenType _tokenType;
		private long _committed;
		private bool _disposed;

		public Utf8JsonWriter(Stream utf8Json, JsonWriterOptions options = default)
		{
			if (utf8Json == null) throw new ArgumentNullException("utf8Json");
			if (!utf8Json.CanWrite) throw new ArgumentException("Stream is not writable.");
			_stream = utf8Json;
			_options = options;
			_encoder = options.Encoder ?? JavaScriptEncoder.Default;
			_buffer = new JsonBuffer(256);
		}

		public Utf8JsonWriter(IBufferWriter<byte> bufferWriter, JsonWriterOptions options = default)
		{
			if (bufferWriter == null) throw new ArgumentNullException("bufferWriter");
			_output = bufferWriter;
			_options = options;
			_encoder = options.Encoder ?? JavaScriptEncoder.Default;
			_buffer = new JsonBuffer(256);
		}

		/// <summary>A writer that only collects: the serializer takes the bytes itself.</summary>
		internal Utf8JsonWriter(JsonWriterOptions options)
		{
			_options = options;
			_encoder = options.Encoder ?? JavaScriptEncoder.Default;
			_buffer = new JsonBuffer(256);
		}

		public JsonWriterOptions Options => _options;

		/// <summary>The bytes written but not handed on yet.</summary>
		public int BytesPending => _buffer.Count;

		/// <summary>The bytes handed on so far.</summary>
		public long BytesCommitted => _committed;

		public int CurrentDepth => _depth;

		/// <summary>What was written since the last flush.</summary>
		internal ReadOnlySpan<byte> Pending => _buffer.Written;

		internal byte[] PendingToArray() => _buffer.Written.ToArray();

		internal JavaScriptEncoder Encoder => _encoder;

		// ---- handing on ----

		private void CheckNotDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("Utf8JsonWriter");
		}

		public void Flush()
		{
			CheckNotDisposed();
			if (_stream != null)
			{
				if (_buffer.Count != 0) _stream.Write(_buffer.Bytes, 0, _buffer.Count);
				_committed += _buffer.Count;
				_buffer.Count = 0;
				_stream.Flush();
			}
			else if (_output != null)
			{
				if (_buffer.Count != 0)
				{
					Span<byte> target = _output.GetSpan(_buffer.Count);
					_buffer.Written.CopyTo(target);
					_output.Advance(_buffer.Count);
				}
				_committed += _buffer.Count;
				_buffer.Count = 0;
			}
		}

		public async Task FlushAsync(CancellationToken cancellationToken = default)
		{
			CheckNotDisposed();
			if (_stream != null)
			{
				if (_buffer.Count != 0) await _stream.WriteAsync(_buffer.Bytes, 0, _buffer.Count, cancellationToken).ConfigureAwait(false);
				_committed += _buffer.Count;
				_buffer.Count = 0;
				await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
			}
			else
			{
				Flush();
			}
		}

		public void Dispose()
		{
			if (_disposed) return;
			Flush();
			_disposed = true;
			_stream = null;
			_output = null;
		}

		public async ValueTask DisposeAsync()
		{
			if (_disposed) return;
			await FlushAsync().ConfigureAwait(false);
			_disposed = true;
			_stream = null;
			_output = null;
		}

		/// <summary>Forgets everything written and not handed on, so that a new value can be written to the same target.</summary>
		public void Reset()
		{
			CheckNotDisposed();
			_buffer.Count = 0;
			_depth = 0;
			_needComma = false;
			_tokenType = JsonTokenType.None;
			_committed = 0;
		}

		public void Reset(Stream utf8Json)
		{
			if (utf8Json == null) throw new ArgumentNullException("utf8Json");
			if (!utf8Json.CanWrite) throw new ArgumentException("Stream is not writable.");
			Reset();
			_stream = utf8Json;
			_output = null;
		}

		public void Reset(IBufferWriter<byte> bufferWriter)
		{
			if (bufferWriter == null) throw new ArgumentNullException("bufferWriter");
			Reset();
			_output = bufferWriter;
			_stream = null;
		}

		// ---- structure ----

		private bool InObject => _depth != 0 && _isObject[_depth - 1];

		private void NewLineAndIndent(int depth)
		{
			_buffer.AddAscii(_options.NewLine);
			_buffer.AddRepeated((byte)_options.IndentCharacter, depth * _options.IndentSize);
		}

		/// <summary>What comes before a value: the comma, the line and the checks.</summary>
		private void BeforeValue()
		{
			if (!_options.SkipValidation)
			{
				if (InObject)
				{
					if (_tokenType != JsonTokenType.PropertyName)
					{
						throw new InvalidOperationException("Cannot write a JSON value within an object without a property name. Current token type is '" + _tokenType.ToString() + "'.");
					}
				}
				else if (_depth == 0 && _tokenType != JsonTokenType.None)
				{
					throw new InvalidOperationException("Cannot write a JSON value after a single JSON value has been written. Current token type is '" + _tokenType.ToString() + "'.");
				}
			}

			if (_tokenType == JsonTokenType.PropertyName) return;

			if (_needComma) _buffer.Add((byte)',');
			if (_options.Indented && _tokenType != JsonTokenType.None) NewLineAndIndent(_depth);
		}

		private void AfterValue(JsonTokenType tokenType)
		{
			_needComma = true;
			_tokenType = tokenType;
		}

		private void Start(bool isObject)
		{
			int maxDepth = _options.MaxDepth == 0 ? DefaultMaxDepth : _options.MaxDepth;
			if (_depth >= maxDepth)
			{
				throw new InvalidOperationException("The JSON writer has reached the maximum depth of " + maxDepth
					+ ". Consider increasing JsonWriterOptions.MaxDepth; a cycle in the object graph is a possible cause.");
			}

			BeforeValue();
			_buffer.Add((byte)(isObject ? '{' : '['));

			if (_depth == _isObject.Length) Array.Resize(ref _isObject, _depth * 2);
			_isObject[_depth++] = isObject;
			_needComma = false;
			_tokenType = isObject ? JsonTokenType.StartObject : JsonTokenType.StartArray;
		}

		private void End(bool isObject)
		{
			if (!_options.SkipValidation)
			{
				if (_depth == 0 || _isObject[_depth - 1] != isObject || _tokenType == JsonTokenType.PropertyName)
				{
					throw new InvalidOperationException("Cannot write the end of " + (isObject ? "an object" : "an array") + " here. Current token type is '" + _tokenType.ToString() + "'.");
				}
			}

			if (_depth != 0) --_depth;
			JsonTokenType start = isObject ? JsonTokenType.StartObject : JsonTokenType.StartArray;
			if (_options.Indented && _tokenType != start) NewLineAndIndent(_depth);

			_buffer.Add((byte)(isObject ? '}' : ']'));
			AfterValue(isObject ? JsonTokenType.EndObject : JsonTokenType.EndArray);
		}

		public void WriteStartObject() => Start(true);
		public void WriteStartArray() => Start(false);
		public void WriteEndObject() => End(true);
		public void WriteEndArray() => End(false);

		// ---- property names ----

		private void BeforePropertyName()
		{
			if (!_options.SkipValidation && (!InObject || _tokenType == JsonTokenType.PropertyName))
			{
				throw new InvalidOperationException("Cannot write a JSON property name here. Current token type is '" + _tokenType.ToString() + "'.");
			}

			if (_needComma) _buffer.Add((byte)',');
			if (_options.Indented) NewLineAndIndent(_depth);
			_buffer.Add((byte)'"');
		}

		private void AfterPropertyName()
		{
			_buffer.Add((byte)'"');
			_buffer.Add((byte)':');
			if (_options.Indented) _buffer.Add((byte)' ');
			_needComma = false;
			_tokenType = JsonTokenType.PropertyName;
		}

		public void WritePropertyName(string propertyName)
		{
			if (propertyName == null) throw new ArgumentNullException("propertyName");
			WritePropertyName(propertyName.AsSpan());
		}

		public void WritePropertyName(ReadOnlySpan<char> propertyName)
		{
			BeforePropertyName();
			_buffer.AddEscaped(propertyName, _encoder);
			AfterPropertyName();
		}

		public void WritePropertyName(ReadOnlySpan<byte> utf8PropertyName) => WritePropertyName(Encoding.UTF8.GetString(utf8PropertyName).AsSpan());

		public void WritePropertyName(JsonEncodedText propertyName)
		{
			BeforePropertyName();
			_buffer.Add(propertyName.EncodedUtf8Bytes);
			AfterPropertyName();
		}

		// ---- values ----

		public void WriteNullValue()
		{
			BeforeValue();
			_buffer.AddAscii("null");
			AfterValue(JsonTokenType.Null);
		}

		public void WriteBooleanValue(bool value)
		{
			BeforeValue();
			_buffer.AddAscii(value ? "true" : "false");
			AfterValue(value ? JsonTokenType.True : JsonTokenType.False);
		}

		public void WriteStringValue(string? value)
		{
			if (value == null) WriteNullValue();
			else WriteStringValue(value.AsSpan());
		}

		public void WriteStringValue(ReadOnlySpan<char> value)
		{
			BeforeValue();
			_buffer.Add((byte)'"');
			_buffer.AddEscaped(value, _encoder);
			_buffer.Add((byte)'"');
			AfterValue(JsonTokenType.String);
		}

		public void WriteStringValue(ReadOnlySpan<byte> utf8Value) => WriteStringValue(Encoding.UTF8.GetString(utf8Value).AsSpan());

		public void WriteStringValue(JsonEncodedText value)
		{
			BeforeValue();
			_buffer.Add((byte)'"');
			_buffer.Add(value.EncodedUtf8Bytes);
			_buffer.Add((byte)'"');
			AfterValue(JsonTokenType.String);
		}

		/// <summary>Text that needs no escaping: dates, numbers as strings.</summary>
		private void WriteAsciiString(string value)
		{
			BeforeValue();
			_buffer.Add((byte)'"');
			_buffer.AddAscii(value);
			_buffer.Add((byte)'"');
			AfterValue(JsonTokenType.String);
		}

		/// <summary>ISO 8601, like "2024-05-17T08:30:00Z"; a fraction of the second is written without the zeros at its end.</summary>
		public void WriteStringValue(DateTime value) => WriteAsciiString(JsonHelpers.FormatDateTime(value));

		public void WriteStringValue(DateTimeOffset value) => WriteAsciiString(JsonHelpers.FormatDateTimeOffset(value));

		public void WriteStringValue(Guid value) => WriteAsciiString(value.ToString());

		public void WriteNumberValue(int value) => WriteNumberValue((long)value);

		public void WriteNumberValue(long value)
		{
			BeforeValue();
			_buffer.AddInt64(value);
			AfterValue(JsonTokenType.Number);
		}

		public void WriteNumberValue(uint value) => WriteNumberValue((ulong)value);

		public void WriteNumberValue(ulong value)
		{
			BeforeValue();
			_buffer.AddUInt64(value);
			AfterValue(JsonTokenType.Number);
		}

		/// <summary>The shortest text that reads back as the same number. NaN and the infinities are not JSON: ArgumentException.</summary>
		public void WriteNumberValue(double value)
		{
			string text = JsonHelpers.FormatDouble(value);
			BeforeValue();
			_buffer.AddAscii(text);
			AfterValue(JsonTokenType.Number);
		}

		public void WriteNumberValue(float value)
		{
			string text = JsonHelpers.FormatSingle(value);
			BeforeValue();
			_buffer.AddAscii(text);
			AfterValue(JsonTokenType.Number);
		}

		/// <summary>A number that is already text (the serializer, for numbers written as strings and back).</summary>
		internal void WriteNumberText(string text)
		{
			BeforeValue();
			_buffer.AddAscii(text);
			AfterValue(JsonTokenType.Number);
		}

		public void WriteBase64StringValue(ReadOnlySpan<byte> bytes) => WriteAsciiString(Convert.ToBase64String(bytes));

		/// <summary>
		/// Writes JSON text as it is. Unless told otherwise the text is checked to be one JSON value
		/// (JsonException when it is not).
		/// </summary>
		public void WriteRawValue(string json, bool skipInputValidation = false)
		{
			if (json == null) throw new ArgumentNullException("json");
			WriteRawValue(Encoding.UTF8.GetBytes(json), skipInputValidation);
		}

		public void WriteRawValue(ReadOnlySpan<char> json, bool skipInputValidation = false) => WriteRawValue(Encoding.UTF8.GetBytes(json.ToString()), skipInputValidation);

		public void WriteRawValue(ReadOnlySpan<byte> utf8Json, bool skipInputValidation = false)
		{
			if (utf8Json.Length == 0) throw new ArgumentException("Expected a JSON value but the input was empty.", "utf8Json");

			JsonTokenType tokenType = JsonTokenType.String;
			if (!skipInputValidation)
			{
				// the reader throws for text that is not one value
				var reader = new Utf8JsonReader(utf8Json);
				reader.Read();
				tokenType = reader.TokenType;
				reader.Skip();
				tokenType = tokenType == JsonTokenType.StartObject ? JsonTokenType.EndObject : tokenType == JsonTokenType.StartArray ? JsonTokenType.EndArray : tokenType;
				reader.Read();
			}

			BeforeValue();
			_buffer.Add(utf8Json);
			AfterValue(tokenType);
		}

		/// <summary>A comment between "/*" and "*/"; JSON itself has no comments.</summary>
		public void WriteCommentValue(string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			if (value.Contains("*/")) throw new ArgumentException("The JSON comment cannot contain the end of a comment '*/'.", "value");

			if (_options.Indented && _tokenType != JsonTokenType.None && _tokenType != JsonTokenType.PropertyName) NewLineAndIndent(_depth);
			_buffer.AddAscii("/*");
			_buffer.Add(Encoding.UTF8.GetBytes(value));
			_buffer.AddAscii("*/");
			if (_tokenType == JsonTokenType.None) _tokenType = JsonTokenType.Comment;
		}

		public void WriteCommentValue(ReadOnlySpan<char> value) => WriteCommentValue(value.ToString());
	}
}
